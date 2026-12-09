namespace Kodimans.Core.FireTv;

public enum AdbToolState { Found, NotConfigured, NotFound, InvalidPath }

/// <summary>Fixed state of the ADB executable lookup; <c>ExecutablePath</c> is only set for <see cref="AdbToolState.Found"/>.</summary>
public sealed record AdbToolLocation(AdbToolState State, string? ExecutablePath);

/// <summary>
/// Locates <c>adb.exe</c> by fixed rules: an explicitly configured path wins and is validated
/// strictly, otherwise a copy shipped next to the program (<c>platform-tools</c> beside the
/// executable, if the installer was built with one), known Android SDK locations and the PATH
/// variable are probed. Only real executables are accepted; batch files and relative paths are
/// rejected so that no shell is involved. Nothing is executed, downloaded or installed here.
/// </summary>
public static class AdbToolLocator
{
    public const string ExecutableName = "adb.exe";

    /// <summary>Folder beside the program that an installer may fill with platform-tools.</summary>
    public const string BundledDirectoryName = "platform-tools";

    public static AdbToolLocation Locate(string? configuredPath = null, string? localApplicationData = null,
        string? pathVariable = null, Func<string, bool>? fileExists = null, string? applicationDirectory = null)
    {
        var exists = fileExists ?? File.Exists;
        if (configuredPath is not null)
        {
            var candidate = configuredPath.Trim().Trim('"');
            if (!IsAcceptableExecutable(candidate) || !exists(candidate)) return new(AdbToolState.InvalidPath, null);
            return new(AdbToolState.Found, Path.GetFullPath(candidate));
        }

        foreach (var directory in CandidateDirectories(localApplicationData, applicationDirectory))
        {
            var candidate = Path.Combine(directory, ExecutableName);
            if (IsAcceptableExecutable(candidate) && exists(candidate)) return new(AdbToolState.Found, Path.GetFullPath(candidate));
        }

        foreach (var directory in SplitPathVariable(pathVariable))
        {
            var candidate = Path.Combine(directory, ExecutableName);
            if (IsAcceptableExecutable(candidate) && exists(candidate)) return new(AdbToolState.Found, Path.GetFullPath(candidate));
        }

        return new(AdbToolState.NotFound, null);
    }

    /// <summary>Fixed search order without directory walking: bounded and predictable.</summary>
    public static IReadOnlyList<string> CandidateDirectories(string? localApplicationData = null,
        string? applicationDirectory = null)
    {
        var local = string.IsNullOrWhiteSpace(localApplicationData)
            ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            : localApplicationData;
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var directories = new List<string>(6);
        if (!string.IsNullOrWhiteSpace(applicationDirectory))
            directories.Add(Path.Combine(applicationDirectory, BundledDirectoryName));
        if (!string.IsNullOrWhiteSpace(local)) directories.Add(Path.Combine(local, "Android", "Sdk", "platform-tools"));
        if (!string.IsNullOrWhiteSpace(programFiles)) directories.Add(Path.Combine(programFiles, "Android", "platform-tools"));
        if (!string.IsNullOrWhiteSpace(programFilesX86)) directories.Add(Path.Combine(programFilesX86, "Android", "platform-tools"));
        return directories.AsReadOnly();
    }

    public static bool IsAcceptableExecutable(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (!Path.IsPathFullyQualified(path)) return false;
        if (!string.Equals(Path.GetFileName(path), ExecutableName, StringComparison.OrdinalIgnoreCase)) return false;
        return !path.Contains('\r') && !path.Contains('\n') && !path.Contains('\0');
    }

    private static IEnumerable<string> SplitPathVariable(string? pathVariable)
    {
        var value = pathVariable ?? Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(value)) yield break;
        foreach (var entry in value.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!Path.IsPathFullyQualified(entry)) continue;
            yield return entry.Trim('"');
        }
    }
}
