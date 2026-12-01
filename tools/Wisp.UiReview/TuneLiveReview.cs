using System.Diagnostics;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Wisp.App;
using Wisp.App.Tunes;
using Wisp.Core.Tunes;

namespace Wisp.UiReview;

// Explicit live opt-in only. This path never constructs WPF or changes foreground focus.
internal static class TuneLiveReview
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static (string Output, string? ExpectedGameVersion) ParseArguments(string[] args) => args switch
    {
        ["--tune-live-check", "--output", var output] => (output, null),
        ["--tune-live-check", "--output", var output, "--expect-game-version", var version] when IsGameVersion(version) => (output, version),
        _ => throw new ArgumentException("Invalid Tune live review arguments.")
    };

    private static bool IsGameVersion(string value) => value.Length <= 32 && Version.TryParse(value, out var version) &&
        version.Revision >= 0 && version.ToString() == value;

    internal static async Task<int> RunAsync(string output, string? expectedGameVersion = null)
    {
        var report = new LiveReport { ExpectedGameVersion = expectedGameVersion };
        TuneValidationFailure? tuneValidationFailure = null;
        void ObserveReadFailure(object? sender, FirstChanceExceptionEventArgs args)
        {
            if (args.Exception is not (IOException or InvalidDataException or UnauthorizedAccessException or
                System.ComponentModel.Win32Exception or DllNotFoundException or EntryPointNotFoundException or
                ArgumentException or OverflowException)) return;
            var stack = new StackTrace(true).GetFrames();
            if (args.Exception is InvalidDataException invalid && GetTuneValidationFailure(invalid.Message) is { } failure &&
                stack.Any(frame => frame.GetMethod() is { Name: nameof(NativeAdaptiveResolver.Resolve) } method &&
                    method.DeclaringType == typeof(NativeAdaptiveResolver)))
                Interlocked.CompareExchange(ref tuneValidationFailure, failure, null);
            var frames = stack
                .Where(frame => frame.GetMethod()?.DeclaringType?.Namespace == "Wisp.App.Tunes")
                .Take(12)
                .Select(frame => new ReadFailureFrame(frame.GetMethod()!.DeclaringType!.Name,
                    frame.GetMethod()!.Name, frame.GetFileLineNumber()))
                .ToArray();
            if (frames.Length != 0)
                report.ReadFailure = new(args.Exception.GetType().Name, args.Exception.HResult, frames);
            if (args.Exception is TuneAssetStreamValidationException stream)
                report.AssetStream = new(stream.Flag, stream.ChunkSize, stream.Allocated, stream.Length, stream.VectorBytes);
        }
        AppDomain.CurrentDomain.FirstChanceException += ObserveReadFailure;
        var reportPath = Path.Combine(output, "tune-live-check.json");
        var started = Stopwatch.GetTimestamp();
        using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        // Hard termination must not wait for a file write or the main thread's cleanup.
        using var watchdog = new System.Threading.Timer(_ => Environment.Exit(124), null,
            TimeSpan.FromSeconds(30), Timeout.InfiniteTimeSpan);

        TuneCaptureService? service = null;
        try
        {
            report.Phase = "foreground-before";
            report.ForegroundAtStart = ShiftCaptureSession.IsForzaForeground();
            if (report.ForegroundAtStart != true)
                Fail("forza-not-foreground", "Forza must already be foreground; no capture was requested.");

            service = new TuneCaptureService();
            report.Phase = "first-capture";
            var first = await CaptureAsync(service, budget.Token).ConfigureAwait(false);
            report.FirstCaptureMilliseconds = first.ElapsedMilliseconds;
            report.FirstStatus = first.Result.Status;
            report.FirstGameVersion = CaptureGameVersion(first.Result);
            var snapshot = Validate(first.Result, "first", expectedGameVersion);
            report.Snapshot = snapshot;
            Require(snapshot.IsComplete, "incomplete-tune", "One or more tuning controls are unavailable; inspect the field statuses.");
            report.FirstWasCurrent = service.IsCurrent(snapshot);
            Require(report.FirstWasCurrent, "first-identity-expired", "The accepted car or game session changed after the first read.");

            report.Phase = "foreground-between";
            report.ForegroundBetweenReads = ShiftCaptureSession.IsForzaForeground();
            Require(report.ForegroundBetweenReads == true, "foreground-changed", "Forza lost foreground before the confirmation read.");

            report.Phase = "confirmation-capture";
            var confirmation = await CaptureAsync(service, budget.Token).ConfigureAwait(false);
            report.ConfirmationCaptureMilliseconds = confirmation.ElapsedMilliseconds;
            report.ConfirmationStatus = confirmation.Result.Status;
            report.ConfirmationGameVersion = CaptureGameVersion(confirmation.Result);
            var confirmed = Validate(confirmation.Result, "confirmation", expectedGameVersion);
            Require(confirmed.IsComplete, "incomplete-confirmation", "The confirmation read contains unavailable tuning controls.");
            report.SessionStillCurrent = service.IsCurrent(snapshot) && service.IsCurrent(confirmed);
            Require(report.SessionStillCurrent, "session-changed", "The car or game session changed between the two reads.");
            report.SetupMatched = TuneComparison.HaveSameSetupIdentity(snapshot, confirmed);
            Require(report.SetupMatched, "setup-changed", "The supported tuning values or installed-part context changed between reads.");
            budget.Token.ThrowIfCancellationRequested();
            report.Passed = true;
        }
        catch (ReviewFailure error)
        {
            report.Passed = false;
            report.FailurePhase = report.Phase;
            report.Failure = error.Code;
            report.Reason = error.Message; // Only fixed, local review text enters this exception.
        }
        catch (OperationCanceledException)
        {
            report.Passed = false;
            report.FailurePhase = report.Phase;
            report.Failure = "capture-timeout";
            report.Reason = "The live check exceeded its 15-second cancellation budget.";
        }
        catch (Exception error)
        {
            report.Passed = false;
            report.FailurePhase = report.Phase;
            report.Failure = "unexpected-read-failure";
            report.Reason = "The production reader could not complete this check.";
            report.ExceptionType = error.GetType().Name;
            report.ExceptionHResult = error.HResult;
        }
        finally
        {
            report.Phase = "dispose";
            if (service is not null)
            {
                try
                {
                    await service.DisposeAsync().ConfigureAwait(false);
                    report.DisposalCompleted = true;
                }
                catch (Exception error)
                {
                    report.Passed = false;
                    report.FailurePhase = report.Phase;
                    report.Failure = "cleanup-failed";
                    report.Reason = "Production capture cleanup did not complete successfully.";
                    report.ExceptionType = error.GetType().Name;
                    report.ExceptionHResult = error.HResult;
                }
            }
            report.ForegroundAtCompletion = ShiftCaptureSession.IsForzaForeground();
            if (report.Passed && report.ForegroundAtCompletion != true)
            {
                report.Passed = false;
                report.FailurePhase = "foreground-after";
                report.Failure = "foreground-changed";
                report.Reason = "Forza was no longer foreground at completion; this check is invalid.";
            }
            report.Phase = "complete";
            report.ElapsedMilliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            AppDomain.CurrentDomain.FirstChanceException -= ObserveReadFailure;
        }

        File.WriteAllText(reportPath, JsonSerializer.Serialize(report, JsonOptions));
        Console.WriteLine(report.Passed ? "Tune live check passed; no game writes or visible windows."
            : $"Tune live check failed: {report.Failure}. {report.Reason}");
        return report.Passed ? 0 : report.Failure == "capture-timeout" ? 124 : 2;

        async Task<(TuneCaptureResult Result, double ElapsedMilliseconds)> CaptureAsync(
            TuneCaptureService capture, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            report.CaptureRequests++;
            Interlocked.Exchange(ref tuneValidationFailure, null);
            var captureStarted = Stopwatch.GetTimestamp();
            var result = await capture.RequestSnapshotAsync(token).ConfigureAwait(false);
            report.TuneValidation = ReportedValidation(result, Volatile.Read(ref tuneValidationFailure));
            token.ThrowIfCancellationRequested();
            return (result, Stopwatch.GetElapsedTime(captureStarted).TotalMilliseconds);
        }
    }

    internal static TuneValidationFailure? ReportedValidation(TuneCaptureResult result, TuneValidationFailure? failure) =>
        result.Status == TuneCaptureStatus.UnsupportedBuild &&
        result.Incident is { Reason: "compatibility-unavailable", FailureStage: "tune-read" } ? failure : null;

    internal static TuneValidationFailure? GetTuneValidationFailure(string message)
    {
        var separator = message.IndexOf(": /tune/", StringComparison.Ordinal);
        if (separator < 0) return null;
        var reason = message[..separator] switch
        {
            "Adaptive reader role unavailable" => "role-unavailable",
            "Adaptive reader region changed" => "region-changed",
            "Adaptive reader guard changed" => "guard-changed",
            "Adaptive table changed" => "table-changed",
            _ => null
        };
        var role = message[(separator + ": /tune/".Length)..].Split('/')[0] switch
        {
            "codeGuards" => "code-guard",
            "providerSlots" => "provider-slot",
            "rvas" => "tune-data",
            _ => null
        };
        return reason is not null && role is not null ? new(reason, role) : null;
    }

    internal static string? CaptureGameVersion(TuneCaptureResult result)
    {
        if (result.Snapshot is { } snapshot)
            return snapshot.Identity?.GameVersion is { } observed && IsGameVersion(observed) ? observed : null;
        using var details = new StringReader(result.Details);
        if (details.ReadLine() != "Wisp Tune read details") return null;
        const string label = "Game version: ";
        while (details.ReadLine() is { } line)
        {
            if (!line.StartsWith(label, StringComparison.Ordinal)) continue;
            var value = line[label.Length..];
            return IsGameVersion(value) ? value : null;
        }
        return null;
    }

    internal static TuneSnapshot Validate(TuneCaptureResult result, string read, string? expectedGameVersion)
    {
        if (!result.Success || result.Snapshot is null)
        {
            var reason = result.Status switch
            {
                TuneCaptureStatus.GameNotRunning => "The production reader did not find a running Forza process.",
                TuneCaptureStatus.UnsupportedBuild => "The running game build is not supported by this tune reader.",
                TuneCaptureStatus.Changed => "The car, tune or game changed during the read.",
                TuneCaptureStatus.Cancelled => "The production tune read was cancelled.",
                _ => "The production reader could not verify this tune or its required metadata."
            };
            Fail($"{read}-capture-{result.Status}", reason);
        }
        if (!TuneSnapshotValidator.TryValidate(result.Snapshot, out _))
            Fail($"{read}-snapshot-invalid", "The captured snapshot failed the production consistency validator.");
        if (expectedGameVersion is not null && result.Snapshot!.Identity.GameVersion != expectedGameVersion)
            Fail($"{read}-game-version-mismatch", "The captured tune belongs to a different game version than requested.");
        return result.Snapshot!;
    }

    private static void Require(bool condition, string code, string reason)
    {
        if (!condition) Fail(code, reason);
    }

    private static void Fail(string code, string reason) => throw new ReviewFailure(code, reason);
    internal sealed class ReviewFailure(string code, string reason) : Exception(reason)
    {
        internal string Code { get; } = code;
    }

    private sealed class LiveReport
    {
        public bool Passed { get; set; }
        public string Phase { get; set; } = "initialize";
        public string? Failure { get; set; }
        public string? FailurePhase { get; set; }
        public string? Reason { get; set; }
        public string? ExceptionType { get; set; }
        public ReadFailureDetails? ReadFailure { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TuneValidationFailure? TuneValidation { get; set; }
        public AssetStreamDetails? AssetStream { get; set; }
        public int? ExceptionHResult { get; set; }
        public bool? ForegroundAtStart { get; set; }
        public bool? ForegroundBetweenReads { get; set; }
        public bool? ForegroundAtCompletion { get; set; }
        public int CaptureRequests { get; set; }
        public TuneCaptureStatus? FirstStatus { get; set; }
        public TuneCaptureStatus? ConfirmationStatus { get; set; }
        public string? ExpectedGameVersion { get; set; }
        public string? FirstGameVersion { get; set; }
        public string? ConfirmationGameVersion { get; set; }
        public bool FirstWasCurrent { get; set; }
        public bool SessionStillCurrent { get; set; }
        public bool SetupMatched { get; set; }
        public bool DisposalCompleted { get; set; }
        public double? FirstCaptureMilliseconds { get; set; }
        public double? ConfirmationCaptureMilliseconds { get; set; }
        public double ElapsedMilliseconds { get; set; }
        public TuneSnapshot? Snapshot { get; set; }
        public int CancellationBudgetSeconds => 15;
        public int HardProcessLimitSeconds => 30;
        public int VisibleWindows => 0;
        public int RequestedFocusChanges => 0;
        public int GameWrites => 0;
        public int UserLibraryWrites => 0;
        public string Scope => "Two read-only production captures with foreground checks at their boundaries. Does not verify menu screenshot values, continuous foreground, every car/build, driving performance or the performance panel.";
    }

    private sealed record ReadFailureFrame(string Type, string Method, int Line);
    internal sealed record TuneValidationFailure(string Reason, string Role);
    private sealed record ReadFailureDetails(string Type, int HResult, ReadFailureFrame[] Frames);
    private sealed record AssetStreamDetails(byte Flag, uint ChunkSize, uint Allocated, ulong Length, long VectorBytes);
}
