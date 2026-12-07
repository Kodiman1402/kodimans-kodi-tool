using System.Windows.Media;

namespace Kodimans.App;

/// <summary>
/// Relative Leuchtdichte und Kontrastverhältnis nach WCAG 2.1 für undurchsichtige Farben.
/// Reine Rechnung ohne Fenster, Ressourcen oder Seiteneffekte.
/// </summary>
internal static class ContrastRatio
{
    public static double RelativeLuminance(Color color)
    {
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    public static double Between(Color first, Color second)
    {
        var firstLuminance = RelativeLuminance(first);
        var secondLuminance = RelativeLuminance(second);
        var brighter = Math.Max(firstLuminance, secondLuminance);
        var darker = Math.Min(firstLuminance, secondLuminance);
        return (brighter + 0.05) / (darker + 0.05);
    }

    private static double Linear(byte channelValue)
    {
        var channel = channelValue / 255.0;
        return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }
}
