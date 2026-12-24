using Wisp.App.DebugLogging;
using Wisp.Core;

namespace Wisp.App.Supplementary;

// A missing result means this feature was not evaluated. It is never a failure.
internal sealed record BuildFeatures(bool? NativeGauge = null, bool? DriftZone = null,
    bool? ShiftGuidance = null, bool? TuneRead = null, bool? TunePerformance = null)
{
    internal bool HasEvidence => NativeGauge.HasValue || DriftZone.HasValue ||
        ShiftGuidance.HasValue || TuneRead.HasValue || TunePerformance.HasValue;

    internal static bool Verified(string platform, NativeGameVerification? verification) =>
        verification is { Status: "verified", Inspection: "complete", IsValid: true } &&
        platform is "steam" or "store" && verification.Storefront == platform;

    internal static BuildFeatures? Collect(NativeGameIdentityObservation identity, HealthContextSample? sample,
        DateTimeOffset now, NativeHudCompatibilityPack? pack, bool native, bool drift, bool shift,
        Func<NativeHudCompatibilityPack, bool?> driftResult, TuneObservation? tune)
    {
        if (identity.GameBuild is not { } build || !Verified(identity.Platform, identity.Verification))
            return null;
        bool? gauge = null, zone = null, cue = null;
        if (sample is not null && sample.TimestampUtc <= now && now - sample.TimestampUtc <= TimeSpan.FromSeconds(10)
            && sample.NativeGameVersion == build && Verified(identity.Platform, sample.GameVerification))
        {
            if (sample.NativeStatus == NativeAssistProviderStatus.UnsupportedBuild && pack is null)
            {
                if (native) gauge = false;
                if (drift) zone = false;
                if (shift) cue = false;
            }
            else if (sample.NativeStatus == NativeAssistProviderStatus.Ready &&
                pack?.GameVersion == build && (pack.StoreIdentity is null ? "steam" : "store") == identity.Platform)
            {
                if (native && sample.NativeAgeMs is >= 0 and <= 2000) gauge = true;
                if (drift) zone = driftResult(pack);
                if (shift) cue = NativeShiftPerformanceReader.Supported(pack);
            }
        }
        if (tune is not null && (tune.Build != build || tune.Platform != identity.Platform ||
            tune.At > now || now - tune.At > TimeSpan.FromMinutes(2))) tune = null;
        var report = new BuildFeatures(gauge, zone, cue, tune?.Read, tune?.Performance);
        return report.HasEvidence ? report : null;
    }
}

internal sealed record TuneObservation(string Platform, string Build, DateTimeOffset At, bool Read, bool? Performance);
