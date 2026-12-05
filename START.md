# Start

Frühe Entwicklungsfassung, kein Release. Voraussetzungen: Windows und .NET 10 SDK. Im Projektverzeichnis PowerShell starten und `powershell -ExecutionPolicy Bypass -File scripts/build.ps1` ausführen. Tests: `powershell -ExecutionPolicy Bypass -File scripts/test.ps1`. Start nach erfolgreichem Build: `dotnet run --project src/Kodimans.App --configuration Release --no-build`. Der Test-Harness ist kein xUnit-Projekt und wird durch das Testskript ausdrücklich ausgeführt.

Projektstand und Einschränkungen stehen in FORTSETZUNG.md; Sicherheitsgrenzen in SECURITY.md.
