# Bilder und GIFs anpassen, eigene Namen bleiben und Release 1.25.0

**Datum:** 28-12-2026

## Thema
- Bei GIFs sollen Geschwindigkeit, Helligkeit, Kontrast, Farbtemperatur usw. einstellbar sein.
- Eine selbst „Lautsprecher“ genannte Taste hieß bei englischer Oberfläche „Speakers“.

## Bilder und GIFs
- Regler für Geschwindigkeit, Helligkeit, Kontrast, Sättigung und Farbtemperatur, dazu „Bild zurücksetzen“. Am PC unter „Bild anpassen“, am Handy unter „Anpassen“. Gilt für GIF-Kacheln und Hintergrundbilder.
- Gespeichert als `fx` neben `crop`, nur Werte, die vom Normalen abweichen. `Config.Fx` begrenzt sie.
- Für das Tempo ändert `picOf` in `web/app.html` die Bilddauern in einer Kopie der Datei (GIF und animiertes WebP). Das Original bleibt gleich.
- **Grenze:** Browser zeigen jedes Einzelbild mindestens 20 ms, schnelle GIFs lassen sich deshalb kaum weiter beschleunigen. Animierte PNGs haben keinen Tempo-Regler.

## Übersetzte Namen
- **Ursache:** `stockName` verglich nur den Text mit einer Liste von Standardnamen, egal, wer ihn vergeben hat und was die Taste tut. Bei Layouts („Alltag“) und beim ersten Profil („Standard“) passierte beim Start dasselbe.
- **Lösung:** Selbst eingetippte Namen bekommen das Kennzeichen `named` und werden nie übersetzt. Ohne Kennzeichen wird nur übersetzt, was genau dem Vorschlag für die Funktion der Taste entspricht.

## Geänderte Dateien
`src/Config.cs`, `web/app.html`, `web/pc.html`, `web/lang.js`, READMEs, `WEBSEITE.md`, dazu die Dateien für das Release

## Tests
- Tempo: Bilddauern von GIFs mit 20, 30 und 100 ms und eines animierten WebP nachgemessen.
- Farben: GIF-Kachel, Hintergrund einer Taste und aller Tasten, „Füllen“ und „Strecken“. Speichern, Zurücksetzen und falsche Werte.
- Namen: am PC und in der Handyansicht eingetippt, Layout und Profil nach einem Neustart.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.24.0 hat 1.25.0 gefunden und installiert (lokale Quelle).
- Nicht geprüft: echtes Handy oder iPad, Update einer normal installierten Version.

## Schritte für Nils
- In der installierten Version nach Updates suchen.
- Heißt eine alte Taste noch „Speakers“, den Namen einmal neu eintippen.
- Offene Einträge in `WEBSEITE.md` auf der Webseite einbauen.

## Commits
- `857d1ad` Bilder und GIFs anpassen
- `0ba40c1` Eigene Namen nie übersetzen
- `403f94f` Version 1.25.0 (Release `v1.25.0`)
