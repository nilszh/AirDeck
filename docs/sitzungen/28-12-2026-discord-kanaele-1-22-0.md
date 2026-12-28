# Discord-Kanäle und Release 1.22.0

**Datum:** 28-12-2026

## Thema
Discord-Sprachkanäle vom Deck aus wechseln und verlassen.

## Lösung
- Vier neue Discord-Tasten: Kanal wechseln, Server und Kanal wechseln, fester Kanal, Verbindung trennen.
- Die Auswahl zeigt, wer in welchem Kanal ist. Läuft ein Stream, fragt AirDeck vor dem Wechseln und Trennen nach.
- Ein fester Kanal steht als `dcroom:Nummer` in der Taste und geht auch in einem Ablauf.
- Neue Startoption `--discord`: Der Testbetrieb spricht mit dem echten Discord statt mit einem nachgebauten.
- Regel zur Zustimmung vor dem Veröffentlichen aus `CLAUDE.md` entfernt, laut nilszh mit Hxze420 abgeklärt.

## Geänderte Dateien
`src/Discord.cs`, `src/Program.cs`, `src/Config.cs`, `src/Paths.cs`, `src/Picker.cs`, `src/Lang.cs`, `web/app.html`, `web/pc.html`, `web/lang.js`, READMEs, `WEBSEITE.md`, `CLAUDE.md`, dazu die Dateien für das Release

## Tests
- Alle Tasten mit einem nachgebauten Discord, am PC und in Handybreite, Deutsch und Englisch.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.21.0 hat 1.22.0 gefunden und installiert (lokale Quelle).
- GitHub Actions `Build` und `release` grün, Downloads stimmen mit dem Repo überein.
- Nicht geprüft: echtes Discord, Update einer normal installierten Version.

## Schritte für Nils
- Tasten mit dem echten Discord ausprobieren.
- Ist noch die Version aus dem gemeinsamen Repo installiert (bis 1.20.1), einmal das neue Setup ausführen.
- Offene Einträge in `WEBSEITE.md` auf der Webseite einbauen.

## Commits
- `9368385` Kanal und Server wechseln, trennen
- `a633a4f` fester Kanal
- `7f66929` Version 1.22.0
