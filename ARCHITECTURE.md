# Architektur

Zielplattform ist Windows 11 x64, UI WPF und .NET 10 LTS. Die Oberfläche soll die Geschäftslogik über getrennte, testbare Dienste ansprechen. JSON-RPC und Dateizugriff sind separate Vertrauensgrenzen: Eine erfolgreiche RPC-Verbindung erlaubt keine Annahme über Dateizugriff. Verfügbarkeiten müssen durch tatsächliche Prüfungen belegt werden.

Der Aufbau erfolgt inkrementell. Noch nicht implementierte Dienste und UI-Funktionen dürfen nicht als verfügbar dargestellt werden. Bibliotheken und ihre Lizenzen werden vor ihrer Aufnahme geprüft; mögliche Abweichungen vom bevorzugten Stack werden hier bei ihrer Einführung begründet.
