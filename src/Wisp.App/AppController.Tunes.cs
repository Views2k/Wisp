using System.IO;
using Wisp.App.Runs;
using Wisp.App.Tunes;
using Wisp.Core.Runs;
using Wisp.Core.Tunes;
using Wisp.App.Supplementary;

namespace Wisp.App;

public sealed partial class AppController
{
    private TuneCaptureService? _tuneCapture;
    private TuneStore _tuneStore = null!;
    private int _observedTuneCar;
    private bool? _observedTuneGameRunning;
    public TuneViewModel Tunes { get; private set; } = null!;

    private void InitializeTunes(string? directory, bool enableCapture)
    {
        // Preview and test hosts have an isolated library and never open the game.
        if (enableCapture) _tuneCapture = new TuneCaptureService();
        directory ??= Path.Combine(Path.GetTempPath(), "Wisp", "TuneReview", Guid.NewGuid().ToString("N"));
        _tuneStore = new TuneStore(directory);
        Tunes = new TuneViewModel(_tuneStore, CaptureTuneAsync,
            snapshot => _tuneCapture?.IsCurrent(snapshot) == true, _dispatcher, () => Settings.SpeedUnit);
        if (_tuneCapture is not null) _tuneCapture.Invalidated += TuneCaptureInvalidated;
        Runs.LoadTuneChoices = async token => FeatureAllowed("tune-library") ? (await _tuneStore.ListAsync(token)).Select(saved =>
            new RunTuneChoice($"{saved.Name} · {TunePresentation.Car(saved.Snapshot)} · {saved.SavedAtUtc.ToLocalTime():g}", SavedTuneId: saved.Id)).ToArray() : [];
        Runs.PrepareTune = PrepareRunTuneAsync;
        Runs.ValidatePreparedTune = attachment => FeatureAllowed("tune-read") &&
            (attachment.Kind != RunTuneAttachmentKind.SavedMatchedAtStart || FeatureAllowed("tune-library")) &&
            _tuneCapture?.IsCurrent(attachment.Snapshot) == true;
        Runs.AttachedTuneRequested += OpenAttachedTune;
        Runs.AttachedTuneComparisonRequested += CompareAttachedTunes;
    }

    private async Task<TuneCaptureResult> CaptureTuneAsync(CancellationToken token)
    {
        if (!FeatureAllowed("tune-read"))
            return new(null, TuneCaptureStatus.Cancelled, FeatureControls.Reason("tune-read") ?? "Tune reading is temporarily paused.");
        using var observation = SupplementaryObservations.Begin("feature", "tune", "capture");
        DebugLogging.HealthContextRecorder.Current.RecordBreadcrumb(DebugLogging.HealthEventCode.TuneReadStarted);
        try
        {
            var result = _tuneCapture is { } capture ? await capture.RequestSnapshotAsync(token)
                : new TuneCaptureResult(null, TuneCaptureStatus.Unavailable,
                    "Current-car reading is unavailable in this preview. Saved tunes can still be opened.");
            if (_tuneCapture is not null && _compatibilityUpdates.IsConfigured)
            {
                void ObserveCapture()
                {
                    if (!_disposed && !token.IsCancellationRequested)
                        _compatibilitySchedule.ObserveTuneCapture(result);
                }

                if (_dispatcher.CheckAccess()) ObserveCapture();
                else if (!_dispatcher.HasShutdownStarted) _ = _dispatcher.InvokeAsync(ObserveCapture);
            }
            var outcome = _tuneCapture is null || result.Incident?.Reason == "not_ready" ? "idle" :
                result.Success && result.Snapshot is { IsComplete: true } ? "success" : result.Success ? "unknown" : result.Status switch
                {
                    TuneCaptureStatus.Cancelled => "cancelled",
                    TuneCaptureStatus.UnsupportedBuild => "unsupported",
                    TuneCaptureStatus.GameNotRunning => "idle",
                    _ => "failure"
                };
            observation?.Complete(outcome, outcome is "failure" or "unsupported" or "unknown" ? result.Incident : null, result.GameVerification);
            return result;
        }
        catch (OperationCanceledException) { observation?.Complete("cancelled"); throw; }
        catch (Exception error)
        {
            observation?.Complete("failure", TuneCaptureService.TuneIncident(TuneCaptureStage.ReadTune, "tune-read-failed", error));
            throw;
        }
    }

    private async Task<RunTunePreparation> PrepareRunTuneAsync(RunTuneChoice choice, CancellationToken token)
    {
        if (choice.SavedTuneId is not null && !FeatureAllowed("tune-library"))
            return new(null, FeatureControls.Reason("tune-library") ?? "Saved tunes are temporarily paused.");
        SavedTune? saved = choice.SavedTuneId is { } id ? await _tuneStore.LoadAsync(id, token) : null;
        var result = await CaptureTuneAsync(token);
        token.ThrowIfCancellationRequested();
        if (result.Snapshot is not { IsComplete: true } snapshot || _tuneCapture?.IsCurrent(snapshot) != true)
            return new(null, result.Message.Length > 0 ? result.Message : "The current tune could not be verified.");
        if (saved is not null && !TuneComparison.HaveSameSetupIdentity(saved.Snapshot, snapshot))
            return new(null, "The selected saved tune does not match this car's current setup.");
        var attachment = new RunTuneAttachment(snapshot, saved?.Name ?? "Current car", saved?.Description ?? "",
            DateTimeOffset.UtcNow, saved is null ? RunTuneAttachmentKind.CurrentAtStart : RunTuneAttachmentKind.SavedMatchedAtStart,
            saved?.Id);
        return new(attachment);
    }

    private void OpenAttachedTune(RunTuneAttachment attachment)
    {
        if (FeatureAllowed("tune-library")) ControlPanel?.OpenTuneSnapshot(attachment.Snapshot, attachment.Name, attachment.Description);
    }

    private void CompareAttachedTunes(RunTuneAttachment a, RunTuneAttachment? b)
    {
        if (FeatureAllowed("tune-library")) ControlPanel?.OpenTuneComparison(a.Snapshot, a.Name, a.Description, b?.Snapshot, b?.Name ?? "", b?.Description ?? "");
    }

    private void TuneCaptureInvalidated(object? sender, EventArgs e) => Tunes.InvalidateCurrent(invalidateRefresh: false);

    private void ObserveTuneCar(int carOrdinal)
    {
        if (carOrdinal <= 0 || carOrdinal == _observedTuneCar) return;
        var hadCar = _observedTuneCar > 0;
        _observedTuneCar = carOrdinal;
        if (hadCar) _tuneCapture?.Invalidate();
    }

    private void ObserveTuneGame(bool running)
    {
        if (_observedTuneGameRunning == running) return;
        var wasRunning = _observedTuneGameRunning;
        _observedTuneGameRunning = running;
        if (!running && wasRunning is not false) _tuneCapture?.Invalidate();
    }

    private async ValueTask DisposeTunesAsync()
    {
        Runs.AttachedTuneRequested -= OpenAttachedTune;
        Runs.AttachedTuneComparisonRequested -= CompareAttachedTunes;
        Tunes.Dispose();
        if (_tuneCapture is not { } capture) return;
        capture.Invalidated -= TuneCaptureInvalidated;
        await capture.DisposeAsync().ConfigureAwait(false);
    }
}
