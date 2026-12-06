using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace Kodimans.App;

/// <summary>
/// Statusfeld, das seinen Text ausdrücklich als Live-Region meldet. WPF wertet
/// <c>AutomationProperties.LiveSetting</c> nicht aus — die Abnahme A8 empfing nach einem
/// Statustextwechsel 0 <c>LiveRegionChanged</c>-Ereignisse —, deshalb löst dieses Feld das
/// Ereignis nach jeder Textänderung selbst über seinen Automationspeer aus.
/// </summary>
public sealed class LiveRegionTextBlock : TextBlock
{
    static LiveRegionTextBlock()
    {
        // TextBlock.OnPropertyChanged ist versiegelt, deshalb wird die Textänderung über einen
        // zusätzlichen Metadaten-Callback beobachtet. WPF verkettet beim Zusammenführen der
        // Metadaten Basis- und abgeleiteten Callback, und Standardwert, Flags
        // (AffectsMeasure/AffectsRender) sowie Koersion werden unverändert übernommen.
        var textMetadata = (FrameworkPropertyMetadata)TextProperty.GetMetadata(typeof(TextBlock));
        TextProperty.OverrideMetadata(
            typeof(LiveRegionTextBlock),
            new FrameworkPropertyMetadata(
                textMetadata.DefaultValue,
                ToOptions(textMetadata),
                OnTextValueChanged,
                textMetadata.CoerceValueCallback));
    }

    /// <summary>
    /// Die Metadatenflags sind nur als Einzelabfragen öffentlich und werden deshalb vollständig auf
    /// <see cref="FrameworkPropertyMetadataOptions"/> abgebildet, damit das Statusfeld exakt wie ein
    /// <see cref="TextBlock"/> gemessen, angeordnet und gezeichnet wird.
    /// </summary>
    private static FrameworkPropertyMetadataOptions ToOptions(FrameworkPropertyMetadata metadata)
    {
        var options = FrameworkPropertyMetadataOptions.None;
        if (metadata.AffectsMeasure) options |= FrameworkPropertyMetadataOptions.AffectsMeasure;
        if (metadata.AffectsArrange) options |= FrameworkPropertyMetadataOptions.AffectsArrange;
        if (metadata.AffectsRender) options |= FrameworkPropertyMetadataOptions.AffectsRender;
        if (metadata.AffectsParentMeasure) options |= FrameworkPropertyMetadataOptions.AffectsParentMeasure;
        if (metadata.AffectsParentArrange) options |= FrameworkPropertyMetadataOptions.AffectsParentArrange;
        if (metadata.BindsTwoWayByDefault) options |= FrameworkPropertyMetadataOptions.BindsTwoWayByDefault;
        if (metadata.Journal) options |= FrameworkPropertyMetadataOptions.Journal;
        if (metadata.SubPropertiesDoNotAffectRender) options |= FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender;
        if (metadata.Inherits) options |= FrameworkPropertyMetadataOptions.Inherits;
        return options;
    }

    private static void OnTextValueChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is LiveRegionTextBlock block && !Equals(e.OldValue, e.NewValue)) block.RaiseLiveRegionChanged();
    }

    /// <summary>
    /// Meldet den aktuellen Text als Änderung der Live-Region. Nicht geladene oder ausgeblendete
    /// Felder melden nichts, und ein Fehler der Automationsschicht erreicht nie die Oberfläche.
    /// </summary>
    private void RaiseLiveRegionChanged()
    {
        if (!IsLoaded || !IsVisible) return;
        try
        {
            var peer = UIElementAutomationPeer.FromElement(this) ?? UIElementAutomationPeer.CreatePeerForElement(this);
            peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ElementNotAvailableException)
        {
            // Eine nicht bedienbare Sprachausgabe darf die Oberfläche nicht stören.
        }
    }
}
