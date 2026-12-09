# Vor der Veröffentlichung: keine echten Geräteangaben

**Entscheidung (Kodiman_Himself, 08.12.2026; ausgeführt am 09.12.2026):** Solange das Repository
privat war, durften echte Geräteangaben in Messprotokollen und Release-Notes stehen — sie belegten
die Läufe. Mit der Veröffentlichung am 09.12.2026 wurden sie aus dem Arbeitsstand **und** aus der
Historie entfernt. Dieses Dokument ist die Regel dafür, nicht nur eine einmalige Notiz.

## Regeln (gelten dauerhaft)

- Dokumentation und Tests nennen ausschließlich reservierte Werte: `192.0.2.0/24` (RFC 5737,
  TEST-NET-1) und `kodi-beispiel.invalid` (RFC 2606). Beide sind für Beispiele reserviert und
  garantieren, dass nichts davon auf echte Geräte zeigt.
- Benutzerpfade erscheinen als `C:\Users\<Benutzer>` beziehungsweise `/Users/<Benutzer>`.
- Commit-Metadaten (Autor und Committer) nutzen die GitHub-noreply-Adresse; eine private
  Mailadresse gehört weder in Commits noch in die Konfiguration dieses Repositories. Das gilt auch
  für `git config user.email` — sonst trägt der nächste Commit sie wieder hinein.
- Live-Werkzeuge unter `scripts/live/` nehmen Ziel, Port und Zugangsdaten ausschließlich als
  Pflichtparameter an; es gibt keine Vorgabewerte und keine Klartext-Geheimnisse im Repository.
- Echte Werte gehören in lokale, nicht versionierte Dateien oder in die Zwischenablage — nie in
  versionierte Dateien, Protokolle oder Commit-Nachrichten.

## Gate: ein Befehl entscheidet

```powershell
pwsh -File scripts/check-publication.ps1 -IncludeHistory
```

- **Exitcode 0** = keine Treffer im Arbeitsstand **und** in der veröffentlichten Historie → veröffentlichungsreif.
- **Exitcode 1** = Treffer; die Ausgabe nennt Datei, Anzahl und Zeilen.
- **Exitcode 2** = kein Git-Repository gefunden.
- `-WarnOnly` liefert nur einen Bericht mit Exitcode 0 (für Zwischenstände).

Geprüft werden die Referenzen, die tatsächlich veröffentlicht werden: Zweige, Tags und Remote-Zweige.
Lokale Werkzeug-Refs (etwa Editor-Checkpoints unter `refs/cline/…`) werden nicht gepusht und bleiben
außen vor; ihr Inhalt liegt ausschließlich in der lokalen Kopie.

Die Vorgabemuster des Skripts erkennen die privaten IPv4-Bereiche nach RFC 1918, typische
Router-Standarddomains und Windows-Benutzerpfade. Sie nennen bewusst **keine** Werte dieses Projekts und sind damit selbst
veröffentlichbar. Eigene Angaben (etwa der eigene Rechnername) übergibt man lokal per `-Muster`;
sie werden nicht in das Skript geschrieben.

## Stand 09.12.2026: was entfernt wurde

| Kategorie | Umfang | Ersetzt durch |
| --- | --- | --- |
| private IPv4-Adressen (RFC 1918) | 122 Vorkommen in Doku, Release-Notes und Tests | `192.0.2.<letztes Oktett>` |
| Rechnername und lokale Domain | 15 Vorkommen mit Domain, 14 Nennungen des Kurznamens | `kodi-beispiel.invalid` |
| private E-Mail-Adresse | 164 Commit-Metadaten (Autor und Committer) | `29462188+Kodiman1402@users.noreply.github.com` |
| Benutzerpfade | 2 Stellen in `FORTSETZUNG.md` | `<Benutzer>` |

Bewusst **nicht** ersetzt: `kodi` als Kodi-Standardbenutzername, fiktive Gerätekennungen
(`R51TESTDEVICE`), die reservierten Beispieladressen selbst. Die Messergebnisse in den
Release-Notes bleiben inhaltlich unverändert — ersetzt wurden nur Adressen, Namen und Pfade.

## Vorgehen bei einer solchen Bereinigung (nachvollziehbar)

1. Sicherung des vollständigen Repositorys als Bundle (nicht versioniert, unter `artifacts/`).
2. Arbeitsstand bereinigen und committen; das Gate im Arbeitsstand muss sauber sein.
3. Historie mit `git filter-repo` umschreiben: `--replace-text` (Dateiinhalte),
   `--replace-message` (Commit-Nachrichten) und `--mailmap` (Autor-/Committer-Adressen).
4. Force-Push aller Zweige und Tags. Jeder andere Klon ist danach veraltet und muss neu geklont
   werden; fremde Forken bleiben auf dem alten Stand.
5. Nachweis: `check-publication.ps1 -IncludeHistory` → Exitcode 0, `dotnet build` und
   `dotnet test` grün, Sichtprüfung der Release-Notes und Messprotokolle.

## Grenzen und Restrisiko

- **GitHub liefert alte Commits weiter aus:** Beim Umschreiben am 09.12.2026 belegt — nach einem
  Force-Push antwortete die API auf den alten Commit weiterhin mit `200` und nannte die private
  Mailadresse in den Metadaten. Ein Force-Push entfernt Referenzen, aber keine Objekte. Deshalb
  wurde die alte Historie in ein **privates** Archiv-Repository verschoben und das öffentliche
  Repository **neu angelegt**; dort existieren die alten Objekte nicht. Ein reiner Force-Push ist
  für eine Veröffentlichung also **nicht** ausreichend.
- Ein Force-Push bricht bestehende Klone und offene Pull-Requests.
- Das Gate ist musterbasiert. Es findet private Adressbereiche, typische Routernamen und
  Benutzerpfade — **keine** beliebigen personenbezogenen Angaben. Vor jeder Veröffentlichung
  bleibt eine Sichtprüfung nötig, besonders bei neuen Messprotokollen.
- Ohne Zugriff auf echte Hardware lässt sich nicht belegen, dass eine veröffentlichte Adresse
  tatsächlich harmlos ist; deshalb gilt die Regel „nur reservierte Werte“ und nicht „prüfen, ob
  die Adresse noch vergeben ist“.

## Ablauf vor jeder weiteren Freigabe

- [ ] `pwsh -File scripts/check-publication.ps1 -IncludeHistory` → Trefferliste gesichtet
- [ ] Ersetzungen nach der Tabelle oben durchgeführt
- [ ] Messprotokolle inhaltlich unverändert gültig (nur Adressen, Namen und Pfade ersetzt)
- [ ] Historie bereinigt (Force-Push) und lokale Klone als veraltet gekennzeichnet
- [ ] `pwsh -File scripts/check-publication.ps1 -IncludeHistory` → **Exitcode 0**
- [ ] `dotnet build` und `dotnet test` grün
- [ ] Release-Artefakte (MSI, ZIP) **aus dem bereinigten Stand** neu gebaut und Packungsinhalt geprüft (`msiexec /a`, keine alten Werte)
- [ ] Alpha-Kennzeichnung stimmt überein: Repo-Beschreibung nennt Spendenlink zuerst, Release ist **Pre-Release**, Fenstertitel endet auf „– Alpha“, Seitenleiste zeigt „ALPHA · <Version>“
- [ ] GitHub: Secret Scanning und Push Protection aktiviert
- [ ] Entscheidung dokumentiert (wer, wann) — diese Datei fortschreiben, nicht löschen

## Protokoll

- **08.12.2026:** Entscheidung, die echten Angaben bis zur Veröffentlichung zu behalten; Gate und
  erste Fassung dieser Checkliste angelegt (Prüfung: 80 Vorkommen in 15 Dateien, 16 Commits).
- **09.12.2026:** Repository veröffentlicht. Vorher bereinigt: 122 private IPv4-Vorkommen,
  15 Rechnernamen-Vorkommen mit Domain und 14 Nennungen des Kurznamens, zwei Benutzerpfade,
  164 Commit-Metadaten mit privater Mailadresse. Historie mit `git filter-repo` umgeschrieben,
  Gate mit `-IncludeHistory` → Exitcode 0, Build und Tests grün. Weil GitHub alte Commits trotz
  Force-Push weiter über ihre SHA auslieferte, wurde die alte Historie als **privates** Archiv
  (`kodimans-kodi-tool-archiv`) gesichert und das öffentliche Repository neu angelegt; dort ist der
  alte Stand über keine SHA mehr erreichbar (geprüft: `422 No commit found`). Ein dabei mit der
  lokalen Git-Konfiguration erzeugter Doku-Commit trug die private Adresse erneut in den Metadaten;
  deshalb wurde die Konfiguration auf die noreply-Adresse umgestellt, die Historie erneut
  umgeschrieben und der Zwischenstand als `kodimans-kodi-tool-zwischenstand` **privat** gestellt.
  Protokoll der Messwerte in `FORTSETZUNG.md`.
