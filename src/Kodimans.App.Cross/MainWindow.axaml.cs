using Avalonia.Controls;

namespace Kodimans.App.Cross;

/// <summary>
/// Fenster der plattformübergreifenden Fassung. Das Datenmodell wird von außen gesetzt
/// (<see cref="App"/>); hier steht keine Logik, damit die Phase-1-Oberfläche ohne
/// Code-Behind-Abhängigkeit testbar bleibt.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
}
