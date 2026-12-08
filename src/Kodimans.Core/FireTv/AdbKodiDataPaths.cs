namespace Kodimans.Core.FireTv;

/// <summary>
/// Fixed, documented Kodi user data locations on Android-based Fire TV devices. The order is the
/// probe order; nothing outside this list is searched and no recursive listing is performed.
/// </summary>
public static class AdbKodiDataPaths
{
    public static string PrimaryUserData { get; } =
        "/sdcard/Android/data/org.xbmc.kodi/files/.kodi/userdata";

    public static IReadOnlyList<string> UserDataCandidates { get; } = Array.AsReadOnly(new[]
    {
        PrimaryUserData,
        "/storage/emulated/0/Android/data/org.xbmc.kodi/files/.kodi/userdata",
        "/sdcard/.kodi/userdata"
    });

    /// <summary>Returns the folder that contains the user data folder, or null for an unknown layout.</summary>
    public static string? ProfileRootOf(string userDataPath)
    {
        if (!AdbCommands.IsValidRemotePath(userDataPath)) return null;
        var trimmed = userDataPath.TrimEnd('/');
        var index = trimmed.LastIndexOf('/');
        return index > 0 ? trimmed[..index] : null;
    }
}
