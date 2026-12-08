using System.Globalization;

namespace Kodimans.Core.FireTv;

/// <summary>
/// Remote control arguments. Keys come from the closed <see cref="AdbKey"/> list, text is limited to
/// printable ASCII without <c>%</c> and at most <see cref="MaximumInputTextLength"/> characters.
/// Spaces become <c>%s</c>, because <c>adb shell input text</c> expects that placeholder; rejecting
/// <c>%</c> keeps that replacement unambiguous.
/// </summary>
public static partial class AdbCommands
{
    public const int MaximumInputTextLength = 64;

    public static bool IsValidInputText(string? text) =>
        text is { Length: > 0 and <= MaximumInputTextLength } &&
        text.All(character => character is >= (char)0x20 and <= (char)0x7E && character != '%');

    public static string RequireInputText(string? text) =>
        IsValidInputText(text)
            ? text!
            : throw new ArgumentException("Ungültiger Text für die Geräteeingabe.", nameof(text));

    public static string EncodeInputText(string? text) =>
        RequireInputText(text).Replace(" ", "%s", StringComparison.Ordinal);

    /// <summary>One key press: exactly one command, no sequence, no repeat and no hold.</summary>
    public static IReadOnlyList<string> KeyEvent(string serial, AdbKey key)
    {
        var validated = RequireSerial(serial);
        var code = AdbKeys.ToKeyCode(key).ToString(CultureInfo.InvariantCulture);
        return Array.AsReadOnly(new[] { "-s", validated, "shell", "input", "keyevent", code });
    }

    /// <summary>One short text input; the text is a single argument and is never journaled.</summary>
    public static IReadOnlyList<string> TextInput(string serial, string text)
    {
        var validated = RequireSerial(serial);
        var encoded = EncodeInputText(text);
        return Array.AsReadOnly(new[] { "-s", validated, "shell", "input", "text", encoded });
    }
}
