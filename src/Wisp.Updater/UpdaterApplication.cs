namespace Wisp.Updater;

internal interface IUpdateReadySignal
{
    void Signal(string eventName);
}

internal sealed class WindowsUpdateReadySignal : IUpdateReadySignal
{
    public void Signal(string eventName)
    {
        try
        {
            using var readyEvent = EventWaitHandle.OpenExisting(eventName);
            readyEvent.Set();
        }
        catch (Exception exception) when (exception is WaitHandleCannotBeOpenedException or
                                           UnauthorizedAccessException or IOException)
        {
            throw new UpdateFailureException(
                UpdaterExitCode.ParentProcessFailure,
                "UPDATE_READY_SIGNAL",
                "Wisp did not accept the prepared update.",
                exception);
        }
    }
}

internal sealed class UpdaterApplication
{
    internal int Run(string[] args, string? localApplicationDataPath = null)
    {
        localApplicationDataPath ??= Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);
        var resultFile = new UpdateResultFile(localApplicationDataPath);
        ValidatedUpdateRequest? request = null;
        UpdaterWorkflow? workflow = null;
        var parentExited = false;

        try
        {
            var requestPath = CommandLine.ParseApplyRequestPath(args);
            var stagingRoot = Path.Combine(localApplicationDataPath, "Wisp", "Updates");
            var updaterExecutablePath = Environment.ProcessPath
                ?? Path.Combine(AppContext.BaseDirectory, "Wisp.Updater.exe");
            var requestReader = new ApplyRequestReader(
                stagingRoot,
                updaterExecutablePath,
                Environment.ProcessId);
            request = requestReader.Read(requestPath);
            var executableInspector = new WindowsPortableExecutableInspector();
            workflow = new UpdaterWorkflow(
                new InstallerArtifactValidator(executableInspector),
                new InstalledApplicationValidator(executableInspector),
                new InstalledApplicationRegistrationValidator(
                    new WindowsInstallationRegistrationReader()),
                new WindowsUpdaterProcessHost());
            using var installer = workflow.Prepare(request);
            new WindowsUpdateReadySignal().Signal(request.ReadyEventName);
            workflow.Apply(request, installer, () => parentExited = true);
            resultFile.TryWriteSuccess(request.SourceVersion, request.TargetVersion);
            try
            {
                workflow.Restart(request);
            }
            catch (UpdateFailureException exception) when (exception.ExitCode == UpdaterExitCode.RestartFailure)
            {
                // The update is installed and its record says so; the next manual launch runs the
                // new version. Overwriting the record would report a failed update that succeeded.
                return (int)exception.ExitCode;
            }
            return (int)UpdaterExitCode.Success;
        }
        catch (UpdateFailureException exception) when (exception.ErrorCode == "UPDATE_ARGUMENTS")
        {
            // No update was requested. Leave any previous install result for Wisp to consume.
            try { Console.Error.WriteLine(exception.ErrorCode); }
            catch (IOException) { }
            return (int)exception.ExitCode;
        }
        catch (UpdateFailureException exception)
        {
            var recoveryState = RecoverIfSafe(
                request,
                workflow,
                parentExited,
                exception.RecoveryIsSafe);
            resultFile.TryWriteFailure(
                request?.SourceVersion,
                request?.TargetVersion,
                exception.ErrorCode,
                exception.SafeMessage,
                recoveryState, NativeError(exception.InnerException), exception.InstallerExitCode);
            return (int)exception.ExitCode;
        }
        catch (Exception exception)
        {
            var recoveryState = RecoverIfSafe(
                request,
                workflow,
                parentExited,
                recoveryIsSafe: false);
            resultFile.TryWriteFailure(
                request?.SourceVersion,
                request?.TargetVersion,
                "UPDATE_UNEXPECTED_FAILURE",
                "The update helper stopped because of an unexpected error.",
                recoveryState, NativeError(exception));
            return (int)UpdaterExitCode.UnexpectedFailure;
        }
    }

    private static uint? NativeError(Exception? error) => error switch
    {
        System.ComponentModel.Win32Exception native => unchecked((uint)native.NativeErrorCode),
        not null => unchecked((uint)error.HResult),
        _ => null
    };

    private static UpdateRecoveryState RecoverIfSafe(
        ValidatedUpdateRequest? request,
        UpdaterWorkflow? workflow,
        bool parentExited,
        bool recoveryIsSafe)
    {
        if (!parentExited || request is null || workflow is null)
        {
            return UpdateRecoveryState.ApplicationStillRunning;
        }

        if (!recoveryIsSafe)
        {
            return UpdateRecoveryState.Deferred;
        }

        try
        {
            if (!workflow.CanRestart(request))
            {
                return UpdateRecoveryState.NoVerifiedInstallation;
            }

            workflow.Restart(request);
            return UpdateRecoveryState.Restarted;
        }
        catch
        {
            return UpdateRecoveryState.RestartFailed;
        }
    }
}
