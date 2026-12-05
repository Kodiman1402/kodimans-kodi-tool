# Theme-Tests

Offline ausführbarer Konsolen-Test-Harness für Windows/.NET 10. Das Projekt kompiliert die interne Produktionsdatei `ThemeSettings.cs` als verlinkte Quelldatei und verwendet ausschließlich temporäre Testpfade. Es greift weder auf echte Anwendungseinstellungen noch Kodi-Daten zu.

```powershell
dotnet run --project tests/Kodimans.Theme.Tests --configuration Release
```

Für die zentrale Ausführung muss der Harness explizit in `scripts/test.ps1` gestartet werden; `dotnet test` führt ihn nicht aus. Er prüft Persistenz und Fehlerfälle, aber weder die tatsächliche WPF-Darstellung noch die Integration des Fensterereignisses.
