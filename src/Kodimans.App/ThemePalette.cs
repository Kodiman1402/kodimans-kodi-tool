using System.Windows.Media;

namespace Kodimans.App;

/// <summary>Ein semantischer Farbschlüssel mit Hexwert; beide Designs führen dieselben Schlüssel.</summary>
internal sealed class ThemeColor
{
    public ThemeColor(string key, string hex)
    {
        Key = key;
        Hex = hex;
    }

    public string Key { get; }

    public string Hex { get; }

    public Color Color => (Color)ColorConverter.ConvertFromString(Hex);
}

/// <summary>
/// Einzige Quelle der Designfarben. <see cref="ThemeSettings"/> wendet sie an, die Oberfläche
/// verwendet die Schlüssel als Ressourcen, und die Theme-Tests prüfen Kontrast sowie den Gleichlauf
/// mit den XAML-Standardwerten des Fensters.
/// </summary>
internal static class ThemePalette
{
    public static IReadOnlyList<ThemeColor> Dark { get; } = new[]
    {
        new ThemeColor("PageBrush", "#101722"),
        new ThemeColor("TextBrush", "#E9F0F6"),
        new ThemeColor("SidebarBrush", "#172334"),
        new ThemeColor("ButtonBrush", "#243247"),
        new ThemeColor("MutedBrush", "#AAB9C9"),
        new ThemeColor("AccentBrush", "#54D9C1"),
        new ThemeColor("CardBrush", "#1D2B3C"),
        new ThemeColor("DetailBrush", "#C6D3DF"),
        new ThemeColor("BorderBrush", "#70869B")
    };

    public static IReadOnlyList<ThemeColor> Light { get; } = new[]
    {
        new ThemeColor("PageBrush", "#F4F7FA"),
        new ThemeColor("TextBrush", "#172435"),
        new ThemeColor("SidebarBrush", "#E1E9F1"),
        new ThemeColor("ButtonBrush", "#CCD9E7"),
        new ThemeColor("MutedBrush", "#354B60"),
        new ThemeColor("AccentBrush", "#006B5F"),
        new ThemeColor("CardBrush", "#FFFFFF"),
        new ThemeColor("DetailBrush", "#354B60"),
        new ThemeColor("BorderBrush", "#65798C")
    };

    public static IReadOnlyList<ThemeColor> For(AppTheme theme) => theme == AppTheme.Light ? Light : Dark;
}
