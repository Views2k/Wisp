using System.IO;
using System.Runtime.CompilerServices;
using Wisp.Core;
using Wisp.Core.Tunes;
using Wisp.App.Supplementary;
using Wisp.App.DebugLogging;

namespace Wisp.App.Tunes;

public enum TuneCaptureStatus { Ready, GameNotRunning, UnsupportedBuild, Unavailable, Changed, Cancelled }
public sealed record TuneCaptureResult(TuneSnapshot? Snapshot, TuneCaptureStatus Status, string Message, string Details = "")
{
    public bool Success => Snapshot is not null && Status == TuneCaptureStatus.Ready;
    internal SupplementaryIncident? Incident { get; init; }
    internal NativeGameVerification? GameVerification { get; init; }
}

public sealed class TuneCaptureService : IAsyncDisposable
{
    internal const string CompatibilityUnavailableMessage = "Tune reading isn't ready for this Forza update. Wisp checks for compatibility updates automatically.";
    internal const string LayoutUnavailableMessage = "Wisp could not verify this game's tune data. Copy details to report the problem.";
    internal const string NotReadyMessage = "The current car's tune isn't ready yet. Refresh and try again.";
    internal const string CarNotReadyMessage = "No current car is available yet. Drive in the open world, then refresh.";
    // A "not ready" state that outlasts this many reads over this long in one game session is no longer a
    // transition the player waits out; it is reported as the read failure it has become.
    internal const int PersistentNotReadyReads = 3;
    internal static readonly TimeSpan PersistentNotReadySpan = TimeSpan.FromSeconds(30);
    private readonly object _gate = new();
    private readonly INativeHudProcessMemoryFactory _factory;
    private readonly Func<INativeHudProcessMemory, CancellationToken, TuneDecodeInput> _capture;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly SemaphoreSlim _captureGate = new(1, 1);
    private readonly ConditionalWeakTable<TuneSnapshot, SnapshotStamp> _stamps = new();
    private readonly HashSet<Flight> _activeFlights = [];
    private TuneAssetMetadata? _metadata;
    private string _metadataSession = string.Empty;
    private string _metadataLayout = string.Empty;
    private string _metadataPack = string.Empty;
    private long _metadataCompatibility = -1;
    private Flight? _flight;
    private long _generation;
    private long _compatibilityGeneration = -1;
    private long _observedCompatibilityGeneration;
    private string _session = string.Empty;
    private int _carOrdinal;
    private string? _performanceSetupKey;
    private TunePerformance? _verifiedPerformance;
    private TuneObservation? _lastObservation;
    internal TuneObservation? LastObservation => Volatile.Read(ref _lastObservation);
    internal void Acknowledge(TuneObservation observation) =>
        Interlocked.CompareExchange(ref _lastObservation, null, observation);
    private bool _disposed;
    private bool _featureAvailable = true;
    private Task? _disposeTask;
    private NotReadyStreak? _notReady;

    public TuneCaptureService() : this(new NativeHudProcessMemoryFactory(), null) { }
    internal TuneCaptureService(INativeHudProcessMemoryFactory factory,
        Func<INativeHudProcessMemory, CancellationToken, TuneDecodeInput>? capture, TimeProvider? time = null)
    {
        _factory = factory;
        _observedCompatibilityGeneration = factory.CompatibilityGeneration;
        _capture = capture ?? Read;
        _time = time ?? TimeProvider.System;
    }

    public event EventHandler? Invalidated;

    public bool NeedsGameObservation
    {
        get { lock (_gate) return !_disposed && (_session.Length != 0 || _activeFlights.Any(flight => !flight.Task.IsCompleted)); }
    }

    public void ObserveCompatibilityGeneration()
    {
        var changed = false;
        lock (_gate)
        {
            var compatibility = _factory.CompatibilityGeneration;
            if (!_disposed && _observedCompatibilityGeneration != compatibility)
            {
                _observedCompatibilityGeneration = compatibility;
                _generation++;
                _session = string.Empty;
                _carOrdinal = 0;
                if (_flight is { Task.IsCompleted: false }) _flight.Cancellation.Cancel();
                changed = true;
            }
        }
        if (changed) Invalidated?.Invoke(this, EventArgs.Empty);
    }

    // Calls share one operation. A cancelled caller does not cancel another caller's request.
    public async Task<TuneCaptureResult> RequestSnapshotAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Flight flight;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_featureAvailable) return new(null, TuneCaptureStatus.Cancelled, "Tune reading is temporarily paused.");
            if (_flight is null || _flight.Task.IsCompleted || _flight.Generation != _generation)
            {
                flight = new Flight(_generation, CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token));
                _flight = flight;
                _activeFlights.Add(flight);
                flight.Task = Task.Run(() => CaptureAsync(flight.Generation, flight.Cancellation.Token));
                _ = flight.Task.ContinueWith(completed =>
                {
                    _ = completed.Exception; // Observe faults even when every caller cancelled its wait.
                    lock (_gate)
                    {
                        _activeFlights.Remove(flight);
                        if (flight.Waiters == 0) flight.Cancellation.Dispose();
                    }
                }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
            else flight = _flight;
            flight.Waiters++;
        }
        try { return await flight.Task.WaitAsync(cancellationToken).ConfigureAwait(false); }
        finally
        {
            lock (_gate)
            {
                flight.Waiters--;
                if (flight.Waiters == 0 && !flight.Task.IsCompleted) flight.Cancellation.Cancel();
                if (flight.Waiters == 0 && flight.Task.IsCompleted) flight.Cancellation.Dispose();
            }
        }
    }

    // This validates known lifecycle state. Save/start still require a fresh capture and
    // exact setup comparison; an on-demand reader cannot observe every in-game edit.
    public bool IsCurrent(TuneSnapshot snapshot)
    {
        lock (_gate)
            return !_disposed && _featureAvailable && _stamps.TryGetValue(snapshot, out var stamp) &&
                stamp.Generation == _generation && stamp.CompatibilityGeneration == _factory.CompatibilityGeneration &&
                stamp.Session == _session && snapshot.Identity.CarOrdinal == _carOrdinal;
    }

    internal void SetFeatureAvailable(bool available)
    {
        lock (_gate)
        {
            if (_disposed || _featureAvailable == available) return;
            _featureAvailable = available;
            _generation++;
            _session = string.Empty;
            _carOrdinal = 0;
            if (!available)
                foreach (var flight in _activeFlights.Where(f => !f.Task.IsCompleted)) flight.Cancellation.Cancel();
        }
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    public void Invalidate()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _generation++;
            _session = string.Empty;
            _carOrdinal = 0;
            if (_flight is { Task.IsCompleted: false }) _flight.Cancellation.Cancel();
        }
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    private TuneDecodeInput Read(INativeHudProcessMemory memory, CancellationToken cancellationToken)
    {
        var layout = NativeTuneLayout.Resolve(memory, cancellationToken);
        var compatibility = _factory.CompatibilityGeneration;
        if (_metadata is null || _metadataSession != memory.SessionIdentity ||
            _metadataLayout != layout.Digest || _metadataPack != memory.CompatibilityPack.Fingerprint ||
            _metadataCompatibility != compatibility)
        {
            var decoded = TuneAssetCapture.ReadDecoded(memory, cancellationToken, layout);
            try
            {
                _metadata = TuneAssetSqlite.Extract(decoded, cancellationToken, layout.Descriptor?.Asset);
                _metadataSession = memory.SessionIdentity;
                _metadataLayout = layout.Digest;
                _metadataPack = memory.CompatibilityPack.Fingerprint;
                _metadataCompatibility = compatibility;
            }
            finally { Array.Clear(decoded); }
        }
        var input = NativeTuneCapture.Read(memory, _metadata, cancellationToken, layout);
        if (memory.GameDirectory is { } directory && _metadata.CarNameKey(input.CarOrdinal) is { } car)
            input = input with
            {
                CarName = TuneCarNameResolver.TryResolve(
                Path.Combine(directory, "Media", "Stripped", "StringTables", "EN.zip"),
                car.Year, car.ModelToken, car.MakeToken, cancellationToken)
            };
        layout.Verify(memory, cancellationToken);
        return input;
    }

    private async Task<TuneCaptureResult> CaptureAsync(long generation, CancellationToken cancellationToken)
    {
        var verification = NativeGameVerification.Unavailable;
        NativeHudCompatibilityPack? capturedPack = null;
        string? observedBuild = null;
        var result = await Capture().ConfigureAwait(false);
        var evidence = NativeGameVerification.Detailed(verification);
        if (observedBuild is not null && evidence.Storefront is { } platform &&
            BuildFeatures.Verified(platform, evidence) && (result.Success || result.Status == TuneCaptureStatus.UnsupportedBuild))
        {
            // An empty benchmark page on a supported build is inconclusive.
            bool? performance = result.Snapshot?.Performance is not null ? true :
                result.Success && capturedPack is not null && (capturedPack.GameplayVisibility is null ||
                NativeTunePerformanceProfiles.Resolve(capturedPack) is null) ? false : null;
            Volatile.Write(ref _lastObservation, new(platform, observedBuild, DateTimeOffset.UtcNow, result.Success, performance));
        }
        return result with { GameVerification = verification };

        async Task<TuneCaptureResult> Capture()
        {
            var entered = false;
            var stage = TuneCaptureStage.OpenGame;
            NativeHudCompatibilityPack? build = null;
            var session = string.Empty;
            try
            {
                await _captureGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                entered = true;
                var compatibility = _factory.CompatibilityGeneration;
                var attached = _factory.TryOpen(cancellationToken, out var opened, out var status);
                var rejected = status == NativeAssistProviderStatus.UnsupportedBuild ? _factory.RejectedGame : null;
                capturedPack = opened?.CompatibilityPack;
                observedBuild = capturedPack?.GameVersion ?? rejected?.GameVersion;
                verification = opened?.GameVerification ?? rejected?.Verification ?? NativeGameVerification.FromStatus(status);
                if (!attached || opened is null)
                    return Fail(status == NativeAssistProviderStatus.GameNotRunning ? TuneCaptureStatus.GameNotRunning :
                        status == NativeAssistProviderStatus.UnsupportedBuild ? TuneCaptureStatus.UnsupportedBuild : TuneCaptureStatus.Unavailable,
                        status == NativeAssistProviderStatus.GameNotRunning ? "Open Forza to read the current car." :
                        status == NativeAssistProviderStatus.UnsupportedBuild ? CompatibilityUnavailableMessage :
                        "The current car could not be read. Refresh and try again.", generation,
                        TuneCaptureDetails.Create(TuneCaptureStage.OpenGame, providerStatus: status),
                        status == NativeAssistProviderStatus.GameNotRunning ? null : TuneIncident(stage,
                            status == NativeAssistProviderStatus.UnsupportedBuild ? "compatibility-unavailable" :
                            status == NativeAssistProviderStatus.AccessDenied ? "access-denied" : "session-unverified"));
                using var memory = opened;
                build = memory.CompatibilityPack;
                session = memory.SessionIdentity;
                stage = TuneCaptureStage.VerifySession;
                if (string.IsNullOrEmpty(memory.SessionIdentity))
                    return Fail(TuneCaptureStatus.Unavailable, "The current game session could not be verified.", generation,
                        TuneCaptureDetails.Create(stage, build), TuneIncident(stage, "session-unverified"));
                stage = TuneCaptureStage.ReadTune;
                var input = _capture(memory, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                stage = TuneCaptureStage.DecodeTune;
                if (!TuneDecoder.TryDecode(input, out var snapshot, out var decodeFailure) || snapshot is null)
                    return Fail(TuneCaptureStatus.Unavailable, "The current tune could not be verified. Refresh and try again.", generation,
                        TuneCaptureDetails.Create(stage, build, decodeFailure: decodeFailure), TuneIncident(stage, "tune-decode-failed"));
                stage = TuneCaptureStage.VerifyCurrent;
                var changed = false;
                lock (_gate)
                {
                    if (_disposed || generation != _generation || compatibility != _factory.CompatibilityGeneration)
                        return new(null, TuneCaptureStatus.Changed, "The car or game changed. Refresh the current tune.",
                            TuneCaptureDetails.Create(stage, build))
                        { Incident = TuneIncident(stage, "session-changed") };
                    if (_session.Length != 0 && (_session != memory.SessionIdentity || _carOrdinal != snapshot.Identity.CarOrdinal ||
                        _compatibilityGeneration != compatibility ||
                        (_performanceSetupKey is not null && _performanceSetupKey != input.PerformanceSetupKey)))
                    {
                        _generation++;
                        changed = true;
                    }
                    if (!changed && _session.Length != 0 && input.PerformanceSetupKey is not null &&
                        input.PerformanceSetupKey == _performanceSetupKey && snapshot.Performance is null && _verifiedPerformance is not null)
                        snapshot = snapshot with { Performance = _verifiedPerformance };
                    _performanceSetupKey = input.PerformanceSetupKey;
                    _verifiedPerformance = _performanceSetupKey is null ? null : snapshot.Performance;
                    _session = memory.SessionIdentity;
                    _carOrdinal = snapshot.Identity.CarOrdinal;
                    _compatibilityGeneration = compatibility;
                    _stamps.Add(snapshot, new SnapshotStamp(_generation, compatibility, _session));
                    _notReady = null;
                }
                if (changed) Invalidated?.Invoke(this, EventArgs.Empty);
                return new(snapshot, TuneCaptureStatus.Ready, snapshot.IsComplete ? string.Empty : "Some settings are unavailable for this tune.");
            }
            catch (OperationCanceledException) { return new(null, TuneCaptureStatus.Cancelled, "Tune reading was cancelled."); }
            catch (TuneLayoutException exception) when (exception.Failure == TuneLayoutFailure.UnsupportedIdentity)
            {
                // No verified tune layout exists for this game build yet; a compatibility update declares
                // one. That is the expected state after a game update, not a verification failure.
                return Fail(TuneCaptureStatus.UnsupportedBuild, CompatibilityUnavailableMessage, generation,
                    TuneCaptureDetails.Create(stage, build, exception), TuneIncident(stage, "compatibility-unavailable", exception));
            }
            catch (TuneLayoutException exception)
            {
                return Fail(TuneCaptureStatus.UnsupportedBuild, LayoutUnavailableMessage, generation,
                    TuneCaptureDetails.Create(stage, build, exception), TuneIncident(stage, "layout-unverified", exception));
            }
            catch (TuneChangedException exception)
            {
                return Fail(TuneCaptureStatus.Changed, "The car or tune changed while reading. Refresh and try again.", generation,
                    TuneCaptureDetails.Create(stage, build, exception), TuneIncident(stage, "session-changed", exception));
            }
            catch (TuneNotReadyException exception)
            {
                // The car is there but the game has not finished setting up what the reader needs. A
                // transition is idle for the player and for Tools; the same stable state read after read
                // in one game session is a read failure, reported with the check that rejected it.
                var details = TuneCaptureDetails.Create(stage, build, exception);
                if (ObserveNotReady(session, exception.Check))
                    return Fail(TuneCaptureStatus.Unavailable, "The current tune could not be read. Refresh and try again.", generation,
                        details, TuneIncident(stage, "tune-read-failed", exception));
                return Fail(TuneCaptureStatus.Unavailable, exception.Check == TuneReadCheck.CarProvider ? CarNotReadyMessage : NotReadyMessage,
                    generation, details, TuneIncident(stage, "not_ready", exception), retainNotReady: true);
            }
            catch (TuneCarSelectionException exception)
            {
                return Fail(TuneCaptureStatus.Unavailable, exception.Failure == TuneCarSelectionFailure.NoCar
                    ? "No current car is available. Drive in the open world, then refresh."
                    : "Wisp could not identify one current car. Drive in the open world, then refresh.", generation,
                    TuneCaptureDetails.Create(stage, build, exception), TuneIncident(stage,
                        exception.Failure == TuneCarSelectionFailure.NoCar ? "not_ready" : "validation", exception));
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or
                System.ComponentModel.Win32Exception or DllNotFoundException or EntryPointNotFoundException or
                ArgumentException or OverflowException)
            {
                return Fail(TuneCaptureStatus.Unavailable, "The current tune could not be read. Refresh and try again.", generation,
                    TuneCaptureDetails.Create(stage, build, exception), TuneIncident(stage,
                        exception is UnauthorizedAccessException || exception is System.ComponentModel.Win32Exception { NativeErrorCode: 5 }
                            ? "access-denied" : "tune-read-failed", exception));
            }
            finally { if (entered) _captureGate.Release(); }
        }
    }

    // The methods on the failing stack say which of the reader's checks failed; the message stays local.
    internal static SupplementaryIncident TuneIncident(TuneCaptureStage stage, string reason, Exception? error = null) =>
        SupplementaryIncidentSchema.Create("tune", reason, stage switch
        {
            TuneCaptureStage.OpenGame => "tune-open",
            TuneCaptureStage.VerifySession => "tune-session",
            TuneCaptureStage.ReadTune => "tune-read",
            TuneCaptureStage.DecodeTune => "tune-decode",
            _ => "tune-current"
        }, error is System.ComponentModel.Win32Exception native ? unchecked((uint)native.NativeErrorCode) :
            error is not null ? unchecked((uint)error.HResult) : null,
        error is null ? null : SupplementaryIncidentCapture.Exceptions(CrashDiagnostics.CrashReport.DescribeExceptions(error)),
        SupplementaryIncidentCapture.Context(HealthContextRecorder.Current.Snapshot(), DateTimeOffset.UtcNow));

    private bool ObserveNotReady(string session, TuneReadCheck check)
    {
        var now = _time.GetTimestamp();
        lock (_gate)
        {
            var streak = _notReady is { } current && current.Session == session && current.Check == check
                ? current with { Reads = current.Reads + 1 }
                : new NotReadyStreak(session, check, 1, now);
            _notReady = streak;
            return streak.Reads >= PersistentNotReadyReads && _time.GetElapsedTime(streak.First, now) >= PersistentNotReadySpan;
        }
    }

    private TuneCaptureResult Fail(TuneCaptureStatus status, string message, long generation, string details,
        SupplementaryIncident? incident = null, bool retainNotReady = false)
    {
        var changed = false;
        lock (_gate)
        {
            if (!retainNotReady) _notReady = null;
            if (generation == _generation && _session.Length != 0)
            {
                _generation++;
                _session = string.Empty;
                _carOrdinal = 0;
                changed = true;
            }
        }
        if (changed) Invalidated?.Invoke(this, EventArgs.Empty);
        return new(null, status, message, details) { Incident = incident };
    }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposeTask is not null) return new ValueTask(_disposeTask);
            _disposed = true;
            _generation++;
            _lifetime.Cancel();
            var pending = _activeFlights.Select(flight => (Task)flight.Task).ToArray();
            _disposeTask = CompleteDisposalAsync(pending);
            return new ValueTask(_disposeTask);
        }
    }

    private async Task CompleteDisposalAsync(Task[] pending)
    {
        try { await Task.WhenAll(pending).ConfigureAwait(false); }
        finally
        {
            _metadata = null;
            _captureGate.Dispose();
            _lifetime.Dispose();
        }
    }

    private sealed record SnapshotStamp(long Generation, long CompatibilityGeneration, string Session);
    private sealed record NotReadyStreak(string Session, TuneReadCheck Check, int Reads, long First);
    private sealed class Flight(long generation, CancellationTokenSource cancellation)
    {
        internal long Generation { get; } = generation;
        internal CancellationTokenSource Cancellation { get; } = cancellation;
        internal Task<TuneCaptureResult> Task { get; set; } = null!;
        internal int Waiters { get; set; }
    }
}
