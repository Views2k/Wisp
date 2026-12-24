using System.Text.Json;
using Wisp.App.DebugLogging;
using Wisp.App.Supplementary;
using Wisp.Core;
using Xunit;

namespace Wisp.App.Tests;

public sealed class BuildFeaturesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FeatureEvidenceMatchesTheBuildAndDoesNotInferUnobservedResults(bool store)
    {
        var pack = store ? NativeHudBuildContract.StoreBuiltIn : NativeHudBuildContract.BuiltIn;
        var platform = store ? "store" : "steam";
        var proof = NativeGameVerification.Detailed(store ? NativeGameVerification.Store : NativeGameVerification.Steam);
        var identity = new NativeGameIdentityObservation(Now, pack.GameVersion, platform, proof);
        var sample = new HealthContextSample
        {
            TimestampUtc = Now,
            NativeGameVersion = pack.GameVersion,
            NativeStatus = NativeAssistProviderStatus.Ready,
            NativeAgeMs = 42,
            GameVerification = proof
        };
        var observation = new TuneObservation(platform, pack.GameVersion, Now, true, false);
        var report = BuildFeatures.Collect(identity, sample, Now, pack, true, true, true, _ => true, observation);
        Assert.Equal(new BuildFeatures(true, true, !store, true, false), report);
        foreach (var age in new double?[] { null, 2001 })
            Assert.Null(BuildFeatures.Collect(identity, sample with { NativeAgeMs = age },
                Now, pack, true, false, false, _ => null, null));
        Assert.Null(BuildFeatures.Collect(identity, sample, Now, pack, false, false, false,
            _ => throw new InvalidOperationException(), null));
        Assert.Null(BuildFeatures.Collect(identity, sample, Now, pack, false, true, false,
            _ => null, observation with { Build = "1.2.3.0" }));
        Assert.Null(BuildFeatures.Collect(identity, sample, Now.AddMinutes(3), pack, true, true, true,
            _ => true, observation));
        Assert.Null(BuildFeatures.Collect(identity with { Verification = NativeGameVerification.Unavailable },
            sample, Now, pack, true, true, true, _ => true, observation));
        Assert.Null(BuildFeatures.Collect(identity, sample with { NativeStatus = NativeAssistProviderStatus.AccessDenied },
            Now, null, true, true, true, _ => true, null));
        var unsupported = BuildFeatures.Collect(identity, sample with { NativeStatus = NativeAssistProviderStatus.UnsupportedBuild },
            Now, null, true, true, true, _ => true, observation with { Read = false, Performance = null });
        Assert.Equal(new BuildFeatures(false, false, false, false, null), unsupported);
    }

    [Fact]
    public void HeartbeatRoundTripsFalseAndOmitsUnknownsAndUnverifiedEvidence()
    {
        var e = new SupplementaryEvent(1, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Now, "2.7.9",
            "test-source", "stable", "heartbeat", "app", "idle", "steam", GameBuild: "6.483.970.0",
            GameVerification: NativeGameVerification.Detailed(NativeGameVerification.Steam),
            BuildFeatures: new(DriftZone: false, TuneRead: true));
        var bytes = JsonSerializer.SerializeToUtf8Bytes(e, SupplementarySchema.Json);
        var decoded = JsonSerializer.Deserialize<SupplementaryEvent>(bytes, SupplementarySchema.Json);
        Assert.True(SupplementarySchema.Valid(decoded, Now));
        Assert.Equal(e, decoded);
        using var json = JsonDocument.Parse(bytes);
        var data = json.RootElement.GetProperty("buildFeatures");
        Assert.Equal(2, data.EnumerateObject().Count());
        Assert.False(data.GetProperty("driftZone").GetBoolean());
        Assert.True(SupplementarySchema.Valid(e with { BuildFeatures = null }, Now));
        Assert.False(SupplementarySchema.Valid(e with { Platform = "store" }, Now));
        Assert.False(SupplementarySchema.Valid(e with { GameBuild = null }, Now));
        Assert.False(SupplementarySchema.Valid(e with { Kind = "feature" }, Now));
        Assert.False(SupplementarySchema.Valid(e with { BuildFeatures = new() }, Now));
        Assert.False(SupplementarySchema.Valid(e with { BuildFeatures = new(TunePerformance: true) }, Now));
    }
}
