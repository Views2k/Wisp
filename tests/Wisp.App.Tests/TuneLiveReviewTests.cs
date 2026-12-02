using Wisp.App.Supplementary;
using Wisp.App.Tunes;
using Wisp.UiReview;
using Xunit;

namespace Wisp.App.Tests;

public sealed class TuneLiveReviewTests
{
    [Fact]
    public void VersionPinIsOptionalAndRequiresFourCanonicalComponents()
    {
        string[] args = ["--tune-live-check", "--output", "review"];
        var original = TuneLiveReview.ParseArguments(args);
        Assert.Equal("review", original.Output);
        Assert.Null(original.ExpectedGameVersion);
        Assert.Equal("3.498.592.0", TuneLiveReview.ParseArguments([.. args, "--expect-game-version", "3.498.592.0"]).ExpectedGameVersion);
        foreach (var invalid in new[] { "3.498.592", "03.498.592.0", "3.498.592.0 suffix" })
            Assert.Throws<ArgumentException>(() => TuneLiveReview.ParseArguments([.. args, "--expect-game-version", invalid]));
        Assert.Throws<ArgumentException>(() => TuneLiveReview.ParseArguments([.. args, "--expect-game-version"]));
    }

    [Theory]
    [InlineData("first")]
    [InlineData("confirmation")]
    public void EachReadUsesItsOwnValidatedSnapshotForThePin(string read)
    {
        var snapshot = TuneUiFixture.Read();
        var capture = new TuneCaptureResult(snapshot, TuneCaptureStatus.Ready, "");
        Assert.Equal(snapshot.Identity.GameVersion, TuneLiveReview.CaptureGameVersion(capture));
        Assert.Same(snapshot, TuneLiveReview.Validate(capture, read, null));
        Assert.Same(snapshot, TuneLiveReview.Validate(capture, read, snapshot.Identity.GameVersion));
        var wrong = Assert.Throws<TuneLiveReview.ReviewFailure>(() => TuneLiveReview.Validate(capture, read, "1.0.0.0"));
        Assert.Equal($"{read}-game-version-mismatch", wrong.Code);
    }

    [Fact]
    public void FailureCanReportAnAdmittedVersionButCannotSatisfyThePin()
    {
        var pack = NativeHudBuildContract.StoreBuiltIn;
        var capture = new TuneCaptureResult(null, TuneCaptureStatus.UnsupportedBuild, "",
            TuneCaptureDetails.Create(TuneCaptureStage.ReadTune, pack));
        Assert.Equal(pack.GameVersion, TuneLiveReview.CaptureGameVersion(capture));
        var rejected = Assert.Throws<TuneLiveReview.ReviewFailure>(() => TuneLiveReview.Validate(capture, "first", pack.GameVersion));
        Assert.Equal("first-capture-UnsupportedBuild", rejected.Code);
        Assert.Null(TuneLiveReview.CaptureGameVersion(capture with { Details = TuneCaptureDetails.Create(TuneCaptureStage.OpenGame) }));
        Assert.Null(TuneLiveReview.CaptureGameVersion(capture with { Details = "Wisp Tune read details\nGame version: 3.498.592.0 private" }));
    }

    [Theory]
    [InlineData("Adaptive reader role unavailable: /tune/providerSlots/private/value", "role-unavailable", "provider-slot")]
    [InlineData("Adaptive reader guard changed: /tune/codeGuards/7/rva", "guard-changed", "code-guard")]
    [InlineData("Adaptive reader region changed: /tune/rvas/private", "region-changed", "tune-data")]
    [InlineData("Adaptive table changed: /gauge/providerSlots/1", null, null)]
    [InlineData("Adaptive table changed: /tune/unknown/1", null, null)]
    [InlineData("Unknown failure: /tune/rvas/private", null, null)]
    public void OnlyFixedTuneReasonAndRoleCategoriesAreReported(string message, string? reason, string? role)
    {
        var failure = TuneLiveReview.GetTuneValidationFailure(message);
        Assert.Equal(reason is null ? null : new TuneLiveReview.TuneValidationFailure(reason, role!), failure);
    }

    [Theory]
    [InlineData("tune-read", "compatibility-unavailable", true)]
    [InlineData("tune-open", "compatibility-unavailable", false)]
    [InlineData("tune-read", "layout-unverified", false)]
    public void OnlyAnOptionalTuneRejectionReceivesTheObservedReason(string stage, string reason, bool reported)
    {
        var observed = new TuneLiveReview.TuneValidationFailure("guard-changed", "code-guard");
        var result = new TuneCaptureResult(null, TuneCaptureStatus.UnsupportedBuild, "")
        {
            Incident = SupplementaryIncidentSchema.Create("tune", reason, stage)
        };
        Assert.Equal(reported ? observed : null, TuneLiveReview.ReportedValidation(result, observed));
        Assert.Null(TuneLiveReview.ReportedValidation(result with { Status = TuneCaptureStatus.Ready }, observed));
    }
}
