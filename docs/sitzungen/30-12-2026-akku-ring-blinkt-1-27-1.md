# Akku-Ringe blinken rot, Release 1.27.1

**Datum:** 30-12-2026

## Problem
Seit 1.27.0 blinkte das Akku-Widget im Stil „Ring“ rot. Die Nummern der Schritte in einem Ablauf konnten am PC in die Breite gezogen werden.

## Ursache
Zwei neue CSS-Klassen hießen wie schon vorhandene: `ring` (abgelaufener Timer und Akku-Stil) und `num` (Zeitfelder und Schrittnummern).

## Lösung
Die neuen Klassen heißen jetzt `due` und `times`. Vor einer neuen Klasse prüfen, ob es den Namen schon gibt.

## Geänderte Dateien
`web/app.html`, `web/pc.html`, dazu die Dateien für das Release

## Tests
- 66 neue und 29 bestehende Prüfungen grün.
- Im internen Browser: Stil „Ring“ mit drei Geräten neben einem abgelaufenen Timer, am Handy und am PC. Nur der Timer blinkt. Schrittnummern sind 24 × 24 Pixel.
- Nicht geprüft: Update einer installierten Version.

## Schritte für Nils
- In AirDeck nach Updates suchen.

## Commits
- `410a606` Version 1.27.1 (Release `v1.27.1`)
