using System.Windows.Input;

namespace Kodimans.App;

/// <summary>
/// Eine Zeile der Startübersicht. Sie zeigt ausschließlich den zuletzt erreichten Stand eines
/// Moduls und den Befehl, der die zugehörige Seite öffnet; die Übersicht selbst prüft und verändert
/// nichts.
/// </summary>
public sealed record DashboardItem(string Title, string Status, string Hint, ICommand OpenCommand);
