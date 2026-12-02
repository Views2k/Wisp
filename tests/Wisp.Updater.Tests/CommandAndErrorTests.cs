using System.Text;
using Xunit;

namespace Wisp.Updater.Tests;

public sealed class CommandAndErrorTests
{
    [Fact]
    public void ReadySignalAcknowledgesOnlyTheNamedPerAttemptEvent()
    {
        var eventName = Wisp.Update.UpdateApplyContract.CreateReadyEventName(
            Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))
                .ToLowerInvariant());
        using var readyEvent = new EventWaitHandle(
            false,
            EventResetMode.ManualReset,
            eventName,
            out var createdNew);
        Assert.True(createdNew);

        new WindowsUpdateReadySignal().Signal(eventName);

        Assert.True(readyEvent.WaitOne(TimeSpan.Zero));
    }

    [Fact]
    public void CommandLineRequiresApplySwitchAndSingleRequestPath()
    {
        Assert.Equal("C:\\stage\\apply.json", CommandLine.ParseApplyRequestPath(
            ["--apply", "C:\\stage\\apply.json"]));

        var missingSwitch = Assert.Throws<UpdateFailureException>(
            () => CommandLine.ParseApplyRequestPath(["C:\\stage\\apply.json"]));
        var extraArgument = Assert.Throws<UpdateFailureException>(
            () => CommandLine.ParseApplyRequestPath(["--apply", "C:\\stage\\apply.json", "/ALLUSERS"]));

        Assert.Equal("UPDATE_ARGUMENTS", missingSwitch.ErrorCode);
        Assert.Equal("UPDATE_ARGUMENTS", extraArgument.ErrorCode);
        Assert.Equal(UpdaterExitCode.InvalidRequest, missingSwitch.ExitCode);
    }

    [Fact]
    public void InvalidRequestExitCodeIsTheSharedContractValue()
    {
        // Wisp reads this exit code when the helper exits before it is ready and stops automatic
        // update attempts for the session, because the same request is rejected the same way again.
        Assert.Equal(Wisp.Update.UpdateApplyContract.InvalidRequestExitCode, (int)UpdaterExitCode.InvalidRequest);
        Assert.Equal(2, (int)UpdaterExitCode.InvalidRequest);
    }

    [Fact]
    public void InvalidInvocationLeavesThePendingInstallationResultAlone()
    {
        var directory = Directory.CreateTempSubdirectory("wisp-updater-arguments-");
        try
        {
            var application = new UpdaterApplication();
            var result = Path.Combine(directory.FullName, "Wisp", "update-result.json");
            Assert.Equal((int)UpdaterExitCode.InvalidRequest, application.Run([], directory.FullName));
            Assert.False(File.Exists(result));
            Directory.CreateDirectory(Path.GetDirectoryName(result)!);
            File.WriteAllText(result, """{"schemaVersion":1,"state":"installed","targetVersion":"2.7.7"}""");
            var original = File.ReadAllBytes(result);
            Assert.Equal((int)UpdaterExitCode.InvalidRequest, application.Run(["--invalid"], directory.FullName));
            Assert.Equal(original, File.ReadAllBytes(result));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void ResultFileIsAtomicLocalConciseAndHasNoUtf8Bom()
    {
        var root = Path.Combine(Path.GetTempPath(), "Wisp.Updater.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var resultFile = new UpdateResultFile(root);

            resultFile.TryWriteFailure(
                new StableVersion(1, 0, 0),
                new StableVersion(1, 2, 3),
                "UPDATE_INSTALLER_HASH_MISMATCH",
                "The staged installer did not match metadata.",
                UpdateRecoveryState.Restarted, nativeErrorCode: 32, installerExitCode: 5);

            Assert.Equal(Path.Combine(root, "Wisp", "update-result.json"), resultFile.ResultPath);
            var bytes = File.ReadAllBytes(resultFile.ResultPath);
            Assert.False(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble));
            var text = File.ReadAllText(resultFile.ResultPath);
            Assert.Contains("UPDATE_INSTALLER_HASH_MISMATCH", text, StringComparison.Ordinal);
            Assert.Contains("\"recoveryState\":\"restarted\"", text, StringComparison.Ordinal);
            Assert.DoesNotContain(root, text, StringComparison.OrdinalIgnoreCase);
            using (var document = System.Text.Json.JsonDocument.Parse(text))
            {
                Assert.Equal(32u, document.RootElement.GetProperty("nativeErrorCode").GetUInt32());
                Assert.Equal(5u, document.RootElement.GetProperty("installerExitCode").GetUInt32());
                // Wisp matches the record to the handoff that produced it by this timestamp.
                var recordedAt = document.RootElement.GetProperty("recordedAtUtc").GetDateTimeOffset();
                Assert.InRange(DateTimeOffset.UtcNow - recordedAt, TimeSpan.Zero, TimeSpan.FromMinutes(1));
            }

            resultFile.TryWriteSuccess(new StableVersion(1, 0, 0), new StableVersion(1, 2, 3));

            var installedText = File.ReadAllText(resultFile.ResultPath);
            Assert.Contains("\"state\":\"installed\"", installedText, StringComparison.Ordinal);
            Assert.DoesNotContain("UPDATE_INSTALLER_HASH_MISMATCH", installedText, StringComparison.Ordinal);
            Assert.DoesNotContain("installerExitCode", installedText, StringComparison.Ordinal);
            Assert.DoesNotContain("nativeErrorCode", installedText, StringComparison.Ordinal);
            Assert.Empty(Directory.EnumerateFiles(
                Path.GetDirectoryName(resultFile.ResultPath)!,
                "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
