using System.Collections.Immutable;
using System.IO;
using Wisp.App;
using Wisp.App.Tunes;
using Wisp.Core;
using Wisp.Core.Tunes;
using Xunit;

namespace Wisp.App.Tests;

public sealed class NativeTuneCaptureTests
{
    [Fact]
    public async Task FeaturePauseCancelsAnActiveReadRejectsNewReadsAndPreservesRestore()
    {
        var factory = new Factory();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = true;
        await using var service = new TuneCaptureService(factory, (_, token) =>
        {
            if (first)
            {
                first = false;
                entered.SetResult();
                token.WaitHandle.WaitOne(TimeSpan.FromSeconds(5));
                token.ThrowIfCancellationRequested();
            }
            return Input();
        });
        var pending = service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        service.SetFeatureAvailable(false);
        Assert.Equal(TuneCaptureStatus.Cancelled, (await pending).Status);
        Assert.Equal(TuneCaptureStatus.Cancelled, (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Status);
        Assert.Equal(1, factory.Opens);
        service.SetFeatureAvailable(true);
        Assert.NotNull((await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot);
        Assert.Equal(2, factory.Opens);
    }


    [Fact]
    public async Task AcknowledgingAnEarlierTuneReadPreservesTheLatestVerifiedResult()
    {
        var factory = new Factory { Verification = NativeGameVerification.Steam };
        await using var service = new TuneCaptureService(factory, (_, _) => Input());
        var token = TestContext.Current.CancellationToken;
        Assert.True((await service.RequestSnapshotAsync(token)).Success);
        var first = service.LastObservation;
        Assert.NotNull(first);
        Assert.Equal(("steam", NativeHudBuildContract.BuiltIn.GameVersion, true, (bool?)false),
            (first.Platform, first.Build, first.Read, first.Performance));
        Assert.True((await service.RequestSnapshotAsync(token)).Success);
        var next = service.LastObservation;
        Assert.NotNull(next);
        Assert.NotSame(first, next);
        service.Acknowledge(first);
        Assert.Same(next, service.LastObservation);
        service.Acknowledge(next);
        Assert.Null(service.LastObservation);
        factory.Available = false;
        Assert.False((await service.RequestSnapshotAsync(token)).Success);
        Assert.Null(service.LastObservation);
    }

    [Fact]
    public async Task TuneResultsUseTheirOwnAdmissionEvidenceEvenWhenReadFails()
    {
        var factory = new Factory { Verification = NativeGameVerification.Steam };
        var fail = false;
        await using var service = new TuneCaptureService(factory, (_, _) => fail ? throw new IOException("fixture") : Input());
        Assert.Equal(NativeGameVerification.Steam, (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).GameVerification);
        fail = true;
        var failed = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(NativeGameVerification.Steam, failed.GameVerification);
        Assert.Equal("tune-read-failed", failed.Incident!.Reason);
        factory.Available = false;
        var unavailable = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal("identity-unverified", unavailable.GameVerification!.Reason);
    }
    [Fact]
    public async Task TuneDataThatCannotBeReadIsAReadFailureNotAnExportCheck()
    {
        // Tools groups "validation" with clip export checks; a current car whose data cannot be
        // read is a tune read failure.
        var factory = new Factory { Verification = NativeGameVerification.Steam };
        await using var service = new TuneCaptureService(factory,
            (_, _) => throw new InvalidDataException("The current car's tune is not available yet."));
        var failed = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(TuneCaptureStatus.Unavailable, failed.Status);
        Assert.Equal("tune-read-failed", failed.Incident!.Reason);
        Assert.Equal("tune-read", failed.Incident.FailureStage);
        Assert.Equal("InvalidDataException", failed.Incident.Exceptions!.Value[0].Type);
    }

    [Fact]
    public void TuneFailureCarriesStructuredStageAndCodeWithoutPrivateText()
    {
        var incident = TuneCaptureService.TuneIncident(TuneCaptureStage.OpenGame, "access-denied",
            new System.ComponentModel.Win32Exception(5, "PRIVATE_PATH"));
        Assert.Equal("tune", incident.Category);
        Assert.Equal("tune-open", incident.FailureStage);
        Assert.Equal(5u, incident.Code);
        Assert.True(Supplementary.SupplementaryIncidentSchema.Valid(incident));
        Assert.DoesNotContain("PRIVATE_PATH", System.Text.Json.JsonSerializer.Serialize(incident), StringComparison.Ordinal);
    }

    [Fact]
    public void KnownTuneBuildsIncludeVerifiedSteamAndStore()
    {
        Assert.True(NativeTuneCapture.Supports(NativeHudBuildContract.BuiltIn));
        Assert.False(NativeTuneCapture.Supports(NativeHudBuildContract.PreviousSteamBuiltIn));
        Assert.True(NativeTuneCapture.Supports(NativeHudBuildContract.StoreBuiltIn));
    }

    [Fact]
    public void ReadBudgetAndCancellationStopBeforeCallingMemory()
    {
        var memory = new Memory();
        var read = new NativeTuneRead(memory, CancellationToken.None, maximumBytes: 4);
        _ = read.Bytes(0x10000, 4);
        Assert.Throws<InvalidDataException>(() => read.Bytes(0x10000, 1));
        Assert.Equal(1, memory.Reads);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => new NativeTuneRead(memory, cancellation.Token).Bytes(0x10000, 1));
        Assert.Equal(1, memory.Reads);
    }

    [Fact]
    public void ChangedBytesRejectTheSnapshot()
    {
        var memory = new Memory();
        var read = new NativeTuneRead(memory, CancellationToken.None);
        _ = read.Bytes(0x10000, 4);
        memory.Fill = 1;
        Assert.Throws<TuneChangedException>(read.VerifyStable);
    }

    [Fact]
    public void FailedRequirementIsATransitionWhileBytesChangeAndAReadFailureOnceStable()
    {
        // Tools showed tune reads failing on structures that were mid-change (car or session change,
        // loading); the reader reports those as the transition they are and keeps "could not be
        // read" for a stable mismatch.
        var memory = new Memory();
        var read = new NativeTuneRead(memory, CancellationToken.None);
        _ = read.Bytes(0x10000, 4);
        read.Require(true, TuneReadCheck.CarOrdinal);
        Assert.Throws<InvalidDataException>(() => read.Require(false, TuneReadCheck.CarOrdinal));
        memory.Fill = 1;
        Assert.Throws<TuneChangedException>(() => read.Require(false, TuneReadCheck.CarOrdinal));
    }

    [Fact]
    public void AssetDecoderRejectsUnexpectedBytesBeforeOpeningSQLite()
    {
        Assert.Equal(TuneAssetFailureCode.DecodeLength, Assert.Throws<TuneAssetValidationException>(() =>
            TuneAssetCapture.Decode(new byte[4], new byte[1024], new byte[256], TestContext.Current.CancellationToken)).FailureCode);
    }

    [Fact]
    public void LookupUsesOrdinalAndParentRatherThanPartIdSuffix()
    {
        var metadata = new TuneAssetMetadata([
            new(TunePartId.Brakes, 1229, 123000, 3, null),
            new(TunePartId.Brakes, 999, 123000, 1, null),
            new(TunePartId.Drivetrain, 1229, 44, 4, 77),
            new(TunePartId.Transmission, 77, 99, 3, null),
            new(TunePartId.Transmission, 88, 99, 1, null)]);
        var resolved = metadata.Resolve(1229, [new(TunePartId.Brakes, 123000, null),
            new(TunePartId.Drivetrain, 44, null), new(TunePartId.Transmission, 99, null)]);
        Assert.Equal(3, resolved[0].Level);
        Assert.Equal(3, resolved[2].Level);
        Assert.Null(metadata.Resolve(1229, [new(TunePartId.Brakes, 123001, null)])[0].Level);
        Assert.Equal(-1, metadata.Resolve(1229, [new(TunePartId.Brakes, -1, null)])[0].Level);
    }

    [Fact]
    public void DuplicatePartLookupIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new TuneAssetMetadata([
            new(TunePartId.Brakes, 1, 2, 3, null), new(TunePartId.Brakes, 1, 2, 4, null)]));
    }

    [Fact]
    public void OptionalNameKeysUseExactOrdinalAndVerifiedTokenDomains()
    {
        var key = new TuneCarNameKey(4197, 1994, 4847093599797921720, 8687362392245618592);
        var metadata = new TuneAssetMetadata([], [key]);
        Assert.Equal(key, metadata.CarNameKey(4197));
        Assert.Null(metadata.CarNameKey(4198));
        Assert.Equal(key.ModelToken, TuneAssetSqlite.NameToken("_&4847093599797921720", 0x434455F2));
        Assert.Throws<InvalidDataException>(() => TuneAssetSqlite.NameToken("4847093599797921720", 0x434455F2));
        Assert.Throws<InvalidDataException>(() => TuneAssetSqlite.NameToken("_&4847093599797921720", 0x788FB611));
    }

    [Fact]
    public async Task ConcurrentRequestsCoalesceAndOneCancelledWaiterDoesNotCancelTheOther()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var factory = new Factory();
        await using var service = new TuneCaptureService(factory, (_, token) =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5), token));
            return Input();
        });
        using var caller = new CancellationTokenSource();
        var first = service.RequestSnapshotAsync(caller.Token);
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        var second = service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        release.Set();
        Assert.True((await second).Success);
        Assert.Equal(1, factory.Opens);
    }

    [Fact]
    public async Task SameSessionRefreshRetainsReviewedSnapshotButRestartAndInvalidationDoNot()
    {
        var factory = new Factory();
        await using var service = new TuneCaptureService(factory, (_, _) => Input());
        var first = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.True(service.IsCurrent(first));
        var refresh = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.True(service.IsCurrent(first));
        Assert.True(service.IsCurrent(refresh));
        factory.Session = "another-session";
        var restarted = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.False(service.IsCurrent(first));
        Assert.True(service.IsCurrent(restarted));
        service.Invalidate();
        Assert.False(service.IsCurrent(restarted));
    }

    [Theory]
    [InlineData("setup")]
    [InlineData("unverified")]
    [InlineData("session")]
    [InlineData("generation")]
    [InlineData("compatibility")]
    public async Task UnverifiedOrDifferentSetupDoesNotInheritBenchmarks(string change)
    {
        var factory = new Factory();
        var performance = new TunePerformance(32f, 90f, 1.1f, 1.2f, 4.5f, 10.5f, 85f, 0.5f, 0.5f, 12f);
        var input = Input() with { Performance = performance, PerformanceSetupKey = "first" };
        await using var service = new TuneCaptureService(factory, (_, _) => input);
        var first = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.Equal(performance, first.Performance);
        input = input with { Performance = null };
        switch (change)
        {
            case "setup": input = input with { PerformanceSetupKey = "different" }; break;
            case "unverified": input = input with { PerformanceSetupKey = null }; break;
            case "session": factory.Session = "next-session"; break;
            case "generation": service.Invalidate(); break;
            case "compatibility": factory.Generation++; break;
        }
        var current = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.Null(current.Performance);
        Assert.False(service.IsCurrent(first));
        Assert.True(service.IsCurrent(current));
    }

    [Fact]
    public async Task CarChangeAndCompatibilityChangeInvalidateOldSnapshots()
    {
        var factory = new Factory();
        var ordinal = 1;
        await using var service = new TuneCaptureService(factory, (_, _) => Input() with { CarOrdinal = ordinal });
        var first = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        ordinal = 2;
        var second = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.False(service.IsCurrent(first));
        Assert.True(service.IsCurrent(second));
        factory.Generation++;
        Assert.False(service.IsCurrent(second));
    }

    [Fact]
    public async Task CompatibilityObservationNotifiesOnceAndReleasesObservationDemand()
    {
        var factory = new Factory();
        await using var service = new TuneCaptureService(factory, (_, _) => Input());
        var notifications = 0;
        service.Invalidated += (_, _) => notifications++;
        Assert.False(service.NeedsGameObservation);
        var accepted = (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Snapshot!;
        Assert.True(service.NeedsGameObservation);
        factory.Generation++;
        service.ObserveCompatibilityGeneration();
        service.ObserveCompatibilityGeneration();
        Assert.False(service.IsCurrent(accepted));
        Assert.False(service.NeedsGameObservation);
        Assert.Equal(1, notifications);
        Assert.Equal(1, factory.Opens);
    }

    [Fact]
    public async Task CompatibilityChangeAfterFirstUnsupportedReadNotifiesOnceWithoutGamePolling()
    {
        var factory = new Factory { Available = false };
        await using var service = new TuneCaptureService(factory, (_, _) => Input());
        var notifications = 0;
        service.Invalidated += (_, _) => notifications++;
        Assert.Equal(TuneCaptureStatus.UnsupportedBuild,
            (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Status);
        Assert.False(service.NeedsGameObservation);
        service.ObserveCompatibilityGeneration();
        Assert.Equal(0, notifications);
        factory.Available = true;
        factory.Generation++;
        service.ObserveCompatibilityGeneration();
        service.ObserveCompatibilityGeneration();
        Assert.Equal(1, notifications);
        Assert.Equal(1, factory.Opens);
        Assert.False(service.NeedsGameObservation);
        var result = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.True(result.Success);
        Assert.True(service.IsCurrent(result.Snapshot!));
        service.ObserveCompatibilityGeneration();
        Assert.Equal(1, notifications);
        Assert.Equal(2, factory.Opens);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CatalogRejectionAndAdmittedLayoutFailureHaveDifferentMessages(bool admitted)
    {
        await using var service = new TuneCaptureService(new Factory { Available = admitted },
            (_, _) => throw new TuneLayoutException());
        var result = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Null(result.Snapshot);
        Assert.Equal(TuneCaptureStatus.UnsupportedBuild, result.Status);
        Assert.Equal(admitted
            ? "Wisp could not verify this game's tune data. Copy details to report the problem."
            : "Tune reading isn't ready for this Forza update. Wisp checks for compatibility updates automatically.", result.Message);
    }

    [Fact]
    public async Task ActiveCaptureRequestsGameObservationUntilItFinishes()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        await using var service = new TuneCaptureService(new Factory(), (_, token) =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5), token));
            throw new InvalidDataException("Fixture verification failed.");
        });
        var pending = service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.True(service.NeedsGameObservation);
        release.Set();
        Assert.Equal(TuneCaptureStatus.Unavailable, (await pending).Status);
        Assert.False(service.NeedsGameObservation);
    }

    [Fact]
    public async Task FailedVerificationInvalidatesThePreviouslyAcceptedSnapshot()
    {
        var fail = false;
        await using var service = new TuneCaptureService(new Factory(), (_, _) =>
            fail ? throw new InvalidDataException("Fixture verification failed.") : Input());
        var first = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(first.Snapshot);
        Assert.True(service.IsCurrent(first.Snapshot));
        fail = true;
        var rejected = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(TuneCaptureStatus.Unavailable, rejected.Status);
        Assert.Null(rejected.Snapshot);
        Assert.False(service.IsCurrent(first.Snapshot));
    }

    [Fact]
    public async Task LateReadAfterInvalidationCannotPublishASnapshot()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        await using var service = new TuneCaptureService(new Factory(), (_, _) =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            return Input();
        });
        var pending = service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        service.Invalidate();
        release.Set();
        Assert.Null((await pending).Snapshot);
    }

    [Fact]
    public async Task NotReadyStateIsIdleUntilItPersistsAcrossReadsAndTime()
    {
        // One Steam PC read its tune 22 times in ten minutes with the same stable unit-profile state while
        // others saw it once between successful reads: the first reads are idle, the persistent state is
        // the read failure Tools should show, with the check that rejected it.
        var time = new TestTime();
        var factory = new Factory();
        var ready = false;
        await using var service = new TuneCaptureService(factory,
            (_, _) => ready ? Input() : throw new TuneNotReadyException(TuneReadCheck.UnitProfile, -1), time);
        var first = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal(TuneCaptureStatus.Unavailable, first.Status);
        Assert.Null(first.Snapshot);
        Assert.Equal("not_ready", first.Incident!.Reason);
        Assert.Equal(TuneCaptureService.NotReadyMessage, first.Message);
        Assert.Contains("Error type: TuneNotReadyException", first.Details, StringComparison.Ordinal);
        Assert.Contains("Tune check: UnitProfile", first.Details, StringComparison.Ordinal);
        Assert.Contains("Observed value: -1", first.Details, StringComparison.Ordinal);
        time.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal("not_ready", (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Incident!.Reason);
        var third = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
        Assert.Equal("tune-read-failed", third.Incident!.Reason);
        Assert.Equal((uint)TuneReadCheck.UnitProfile, third.Incident.Code);
        Assert.Equal("The current tune could not be read. Refresh and try again.", third.Message);
        Assert.True(Supplementary.SupplementaryIncidentSchema.Valid(third.Incident));
        ready = true;
        Assert.True((await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Success);
        ready = false;
        Assert.Equal("not_ready", (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Incident!.Reason);
    }

    [Fact]
    public async Task RapidNotReadyReadsStayIdleUntilTheStateHasLastedHalfAMinute()
    {
        var time = new TestTime();
        await using var service = new TuneCaptureService(new Factory(),
            (_, _) => throw new TuneNotReadyException(TuneReadCheck.CarProvider, 1), time);
        for (var read = 0; read < 5; read++)
        {
            var result = await service.RequestSnapshotAsync(TestContext.Current.CancellationToken);
            Assert.Equal("not_ready", result.Incident!.Reason);
            Assert.Equal(TuneCaptureService.CarNotReadyMessage, result.Message);
            Assert.Contains("Tune check: CarProvider", result.Details, StringComparison.Ordinal);
            time.Advance(TimeSpan.FromSeconds(5));
        }
        time.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal("tune-read-failed", (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Incident!.Reason);
    }

    [Fact]
    public async Task NotReadyStreakRestartsWithANewGameSessionADifferentCheckOrAnotherFailure()
    {
        var time = new TestTime();
        var factory = new Factory();
        Exception error = new TuneNotReadyException(TuneReadCheck.UnitProfile, -1);
        await using var service = new TuneCaptureService(factory, (_, _) => throw error, time);
        async Task<string> Read() => (await service.RequestSnapshotAsync(TestContext.Current.CancellationToken)).Incident!.Reason;
        Assert.Equal("not_ready", await Read());
        time.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal("not_ready", await Read());
        factory.Session = "next-session";
        Assert.Equal("not_ready", await Read());
        time.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal("not_ready", await Read());
        error = new TuneNotReadyException(TuneReadCheck.CarProvider, 1);
        Assert.Equal("not_ready", await Read());
        time.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal("not_ready", await Read());
        error = new TuneChangedException();
        Assert.Equal("session-changed", await Read());
        error = new TuneNotReadyException(TuneReadCheck.CarProvider, 1);
        Assert.Equal("not_ready", await Read());
        time.Advance(TimeSpan.FromSeconds(40));
        Assert.Equal("not_ready", await Read());
        Assert.Equal("tune-read-failed", await Read());
    }

    private sealed class TestTime : TimeProvider
    {
        private long _timestamp = TimeSpan.TicksPerSecond;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _timestamp;
        internal void Advance(TimeSpan span) => _timestamp += span.Ticks;
    }

    internal static TuneDecodeInput Input()
    {
        var words = Enumerable.Repeat(BitConverter.SingleToUInt32Bits(.5f), 46).ToImmutableArray();
        var range = new TuneRange(1, 2);
        return new TuneDecodeInput
        {
            CapturedAtUtc = DateTimeOffset.UtcNow,
            GameVersion = TuneDecoder.SupportedGameVersion,
            ExecutableSha256 = TuneDecoder.SupportedExecutableSha256,
            ExecutableVerified = true,
            CaptureComplete = true,
            Coherent = true,
            LocalProviderCount = 1,
            CarOrdinal = 1,
            Drivetrain = TuneDrivetrain.AllWheelDrive,
            ObservedGearEntryCount = 7,
            UnitPreference = 0,
            NormalizedCopies = [words, words, words],
            Bounds = new(range, range, range, range, range, range),
            Conversions = new Dictionary<TuneQuantity, TuneConversion>
            {
                [TuneQuantity.Number] = new(0, 1, false),
                [TuneQuantity.Percentage] = new(1, 1, false),
                [TuneQuantity.Pressure] = new(41, 1, false),
                [TuneQuantity.Angle] = new(47, 1, false),
                [TuneQuantity.SpringRate] = new(54, 1, false),
                [TuneQuantity.RideHeight] = new(14, 1, false),
                [TuneQuantity.Downforce] = new(60, 1, false)
            }.ToImmutableDictionary(),
            Format = new(.017453292f, .5, -.5, .1, 10),
            CarRanges = Enum.GetValues<TuneFieldId>().ToImmutableDictionary(id => id, _ => range),
            SpringScale = 1,
            PartLevelsResolved = true,
            Parts = Enum.GetValues<TunePartId>().Select(kind => new TunePart(kind, 1, 3)).ToImmutableArray()
        };
    }

    internal sealed class Factory : INativeHudProcessMemoryFactory
    {
        internal NativeGameVerification Verification = NativeGameVerification.Unavailable;
        internal int Opens;
        internal string Session = "test-session";
        internal long Generation;
        internal bool Available = true;
        public long CompatibilityGeneration => Generation;
        public bool TryOpen(out INativeHudProcessMemory? memory, out NativeAssistProviderStatus status)
        {
            Interlocked.Increment(ref Opens);
            if (!Available) { memory = null; status = NativeAssistProviderStatus.UnsupportedBuild; return false; }
            memory = new Memory { SessionIdentity = Session, GameVerification = Verification };
            status = NativeAssistProviderStatus.Ready;
            return true;
        }
    }
    private sealed class Memory : INativeHudProcessMemory
    {
        public NativeGameVerification GameVerification { get; init; } = NativeGameVerification.Unavailable;
        internal int Reads;
        internal byte Fill;
        public ulong ModuleBase => 0x140000000;
        public string SessionIdentity { get; init; } = "test-session";
        public bool TryReadByte(ulong address, out byte value) { value = 0; return false; }
        public bool TryReadUInt32(ulong address, out uint value) { value = 0; return false; }
        public bool TryReadUInt64(ulong address, out ulong value) { value = 0; return false; }
        public bool TryReadSingle(ulong address, out float value) { value = 0; return false; }
        public bool TryReadBytes(ulong address, Span<byte> destination) { Reads++; destination.Fill(Fill); return true; }
        public void Dispose() { }
    }
}
