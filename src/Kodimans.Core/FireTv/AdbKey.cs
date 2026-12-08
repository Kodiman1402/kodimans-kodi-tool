namespace Kodimans.Core.FireTv;

/// <summary>
/// Closed list of keys the remote control may send. The list is deliberately short: every entry is
/// safe to press remotely. <c>Power</c>, factory reset, unlocking and coordinate taps are missing by
/// design, because they switch the device off, destroy data or act on positions the tool cannot see.
/// </summary>
public enum AdbKey
{
    Back,
    Home,
    Up,
    Down,
    Left,
    Right,
    /// <summary>The centre of the direction pad (OK/select).</summary>
    Center,
    Menu,
    PlayPause,
    MediaNext,
    MediaPrevious,
    VolumeUp,
    VolumeDown,
    VolumeMute
}

/// <summary>
/// Maps the closed key list to fixed Android key codes. There is no way to pass an arbitrary number:
/// an undefined value throws instead of becoming an argument.
/// </summary>
public static class AdbKeys
{
    public static IReadOnlyList<AdbKey> All { get; } = Array.AsReadOnly(Enum.GetValues<AdbKey>());

    public static int ToKeyCode(AdbKey key) => key switch
    {
        AdbKey.Back => 4,
        AdbKey.Home => 3,
        AdbKey.Up => 19,
        AdbKey.Down => 20,
        AdbKey.Left => 21,
        AdbKey.Right => 22,
        AdbKey.Center => 23,
        AdbKey.Menu => 82,
        AdbKey.PlayPause => 85,
        AdbKey.MediaNext => 87,
        AdbKey.MediaPrevious => 88,
        AdbKey.VolumeUp => 24,
        AdbKey.VolumeDown => 25,
        AdbKey.VolumeMute => 164,
        _ => throw new ArgumentOutOfRangeException(nameof(key), "Unbekannte Taste.")
    };
}
