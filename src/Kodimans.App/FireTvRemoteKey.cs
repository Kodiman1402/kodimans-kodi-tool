using System.Windows.Input;
using Kodimans.Core.FireTv;

namespace Kodimans.App;

/// <summary>
/// Eine Taste der Fernbedienung für die Anzeige. Der Keycode kommt ausschließlich aus der festen
/// Aufzählung <see cref="AdbKey"/>; die Beschriftung ist Text, der Befehl sendet genau einen
/// Tastendruck. <see cref="ToString"/> liefert die Beschriftung, weil WPF den Namen eines
/// Eintrags-Containers daraus bildet — sonst läse eine Sprachausgabe den technischen Datensatz vor.
/// </summary>
public sealed record FireTvRemoteKey(AdbKey Key, string Label, string AccessibleName, ICommand SendCommand)
{
    public override string ToString() => Label;
}
