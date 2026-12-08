using System.Windows.Input;
using Kodimans.Core.FireTv;

namespace Kodimans.App;

/// <summary>
/// Eine Taste der Fernbedienung für die Anzeige. Der Keycode kommt ausschließlich aus der festen
/// Aufzählung <see cref="AdbKey"/>; die Beschriftung ist Text, der Befehl sendet genau einen
/// Tastendruck.
/// </summary>
public sealed record FireTvRemoteKey(AdbKey Key, string Label, string AccessibleName, ICommand SendCommand);
