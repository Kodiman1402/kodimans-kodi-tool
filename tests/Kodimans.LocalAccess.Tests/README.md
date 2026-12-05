# LocalAccess-Tests

Offline ausführbarer Test-Harness ohne externe Testpakete; xUnit ist in dieser Umgebung nicht im NuGet-Cache verfügbar. Start: `dotnet run --project tests/Kodimans.LocalAccess.Tests --configuration Release`. Rückgabecode 0 bedeutet, dass alle aufgeführten Prüfungen bestanden haben; sonst 1. Es werden ausschließlich synthetische temporäre Fixtures angelegt und anschließend entfernt. Die Tests injizieren ausschließlich synthetische Suchpfade und ein synthetisches globales Profil. Dies ersetzt weder einen Test an echter Kodi-Software noch GUI-, Berechtigungs- oder vollständige Integrationstests.

