namespace Kodimans.Core.FireTv;

/// <summary>File transfer commands. The local path is validated and made absolute, the remote path must be POSIX-like.</summary>
public static partial class AdbCommands
{
    public static IReadOnlyList<string> Install(string serial, string apkPath)
    {
        var path = RequireLocalFile(apkPath, nameof(apkPath));
        return Array.AsReadOnly(new[] { "-s", RequireSerial(serial), "install", "-r", path });
    }

    public static IReadOnlyList<string> Pull(string serial, string remotePath, string localPath) =>
        Array.AsReadOnly(new[]
        {
            "-s", RequireSerial(serial), "pull", RequireRemotePath(remotePath), RequireLocalPath(localPath, nameof(localPath))
        });

    public static IReadOnlyList<string> Push(string serial, string localPath, string remotePath) =>
        Array.AsReadOnly(new[]
        {
            "-s", RequireSerial(serial), "push", RequireLocalPath(localPath, nameof(localPath)), RequireRemotePath(remotePath)
        });
}
