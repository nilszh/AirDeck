# OBS, Timer, Sicherung, PC-Befehle und Release 1.27.0

**Datum:** 30-12-2026

## Thema
Gewünscht waren OBS-Steuerung, Timer und Stoppuhr, eine Sicherung aller Einstellungen, Befehle zum Ausschalten, ein Screenshot, Stummschalten einzelner Programme und ein Display, das am Handy anbleibt.

## Lösung
- **OBS:** eigener Client für obs-websocket 5, nur auf `127.0.0.1`. Port und Passwort liest AirDeck aus den Einstellungen von OBS, von Hand geht auch. Von Hand Eingetragenes liegt verschlüsselt in `obs.dat`.
- **Stream in OBS:** fragt vor dem Starten und Beenden. Das Handy schickt den gewünschten Stand mit, damit nie das Gegenteil passiert.
- **Herunterfahren, Neustart, Ruhezustand:** gehen nur mit bestätigter Rückfrage (`sure`), auch in Abläufen. Im Testmodus steht der Befehl nur im Protokoll.
- **Timer und Stoppuhr:** laufen auf dem Gerät selbst (`localStorage`), auch auf einem anderen Layout. Ein abgelaufener Timer piept eine Minute und blinkt, bis man ihn ausschaltet.
- **Display bleibt an:** Der offizielle Weg braucht HTTPS. Im Heimnetz läuft deshalb ein winziges eigenes Video (`web/wach.mp4`). Es hat eine lautlose Tonspur, ist nicht stummgeschaltet und keine Schleife, sonst zählt es in Safari nicht. Beginnt nach dem ersten Tippen.
- **Sicherung:** ZIP mit Layouts, Profilen, Bildern, Regeln und Einstellungen. Geräte und Zugänge sind nicht dabei. Vor dem Zurückholen wird der alte Stand als `config.vorher.json` aufgehoben.
- **Sound-Taste:** nimmt auch einzelne Programme an.
- Spätere Ideen stehen in `docs/ideen.md`.

## Geänderte Dateien
Neu: `src/Obs.cs`, `src/Power.cs`, `src/Backup.cs`, `web/wach.mp4`, `docs/ideen.md`. Geändert: `src/Config.cs`, `src/Program.cs`, `src/Sound.cs`, `src/Gifs.cs`, `src/Pictures.cs`, `src/Lang.cs`, `web/app.html`, `web/pc.html`, `web/lang.js`, `build.cmd`, READMEs, `WEBSEITE.md`, dazu die Dateien für das Release

## Tests
- 66 neue und 29 bestehende Prüfungen grün, OBS dabei gegen einen nachgebauten Server (auch falsches Passwort, Abbruch, gelöschte Szene).
- Ein laufendes Programm ging stumm und wieder an.
- Ansichten im internen Browser: Handy hoch und quer, PC-Seite, Deutsch und Englisch.
- Actions grün, Prüfsummen im Release stimmen.
- Nicht geprüft: echtes OBS, Display am echten iPhone oder iPad, wirkliches Herunterfahren, Neustart und Ruhezustand, Update einer installierten Version.

## Schritte für Nils
- In der installierten Version nach Updates suchen.
- Am iPhone das Deck öffnen, einmal tippen und warten, ob das Display anbleibt.

## Commits
- `138a4ea` Version 1.27.0 (Release `v1.27.0`)
