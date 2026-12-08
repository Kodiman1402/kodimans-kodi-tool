namespace Kodimans.Core.FireTv;

/// <summary>File transfer over the injected runner with the long transfer time limit.</summary>
public sealed partial class AdbSession
{
    public Task<AdbProcessResult> PullAsync(string serial, string remotePath, string localPath,
        CancellationToken cancellationToken = default) =>
        _runner.RunAsync(ExecutablePath, AdbCommands.Pull(serial, remotePath, localPath), _timeouts.Transfer, cancellationToken);

    public Task<AdbProcessResult> PushAsync(string serial, string localPath, string remotePath,
        CancellationToken cancellationToken = default) =>
        _runner.RunAsync(ExecutablePath, AdbCommands.Push(serial, localPath, remotePath), _timeouts.Transfer, cancellationToken);
}
