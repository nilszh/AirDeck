# Erstes eigenes Release: 1.21.0

**Datum:** 27-12-2026

## Problem
Die Update-Suche in `nilszh/AirDeck` fand nichts.

## Ursache
Das Repo war privat, und es gab noch kein Release. AirDeck fragt GitHub ohne Anmeldung ab.

## Lösung
- Repo öffentlich gestellt. Vorher den ganzen Verlauf auf Zugangsdaten und persönliche Daten geprüft, nichts gefunden.
- Version 1.21.0 veröffentlicht. Die Nummer liegt über dem gemeinsamen Repo (dort zuletzt 1.20.1).

## Geänderte Dateien
`src/Paths.cs`, `src/Info.cs`, `setup/Setup.cs`, `version.json`, `AirDeck-Setup.exe`, `AirDeck-Portable.zip` (neu), `CLAUDE.md`, `WEBSEITE.md`

## Tests
- Setup im Testordner installiert, gestartet und wieder entfernt.
- Portable 1.19.2 hat 1.21.0 gefunden und installiert, erst lokal, dann direkt von GitHub.
- GitHub Actions `Build` und `release` grün, Download-Links erreichbar.
- Nicht geprüft: Update einer normal installierten Version, echter USB-Stick, zweiter PC.

## Schritte für Nils
- Die normale Installation sucht noch im gemeinsamen Repo. Einmal das neue Setup ausführen, dann kommen Updates aus dem eigenen.
- Offene Einträge in `WEBSEITE.md` auf der Webseite einbauen.

## Commits
- `b8ff669` Version 1.21.0
