# iPhone im Querformat, ausgeblendete Leiste und Release 1.25.2

**Datum:** 30-12-2026

## Verschobene Tasten im Querformat
- **Problem:** Auf dem iPhone (App vom Home-Bildschirm) saß im Querformat alles zu tief. Oben war ein leerer Streifen, unten fehlte ein Teil der Tasten.
- **Ursache (sehr wahrscheinlich):** Fehler in iOS, WebKit 336512. Quer geöffnete Home-Bildschirm-Apps beginnen um die Höhe der Statusleiste zu tief, `100dvh` meint trotzdem das ganze Display.
- **Lösung:** `fitHigh()` in `web/app.html` misst die wirklich sichtbare Höhe und begrenzt das Deck darauf (`--high`), auch nach Drehen und Zurückkehren in die App.
- **Grenze:** Den leeren Streifen oben erzeugt iOS selbst. Laut Fehlerbericht verschwindet er, wenn man einmal ins Hochformat und zurück dreht.

## Leiste mit „Auto“
- **Problem:** Die ausgeblendete Layout-Leiste kam nach einem langen Wisch nach oben oder unten für ein paar Sekunden zurück.
- **Ursache:** Das war so eingebaut, aber nicht gewünscht.
- **Lösung:** Der Wisch ist entfernt, die Leiste lässt sich nur noch am PC einblenden. Wischen nach links oder rechts wechselt weiter das Layout. Zurück auf dem gerade passenden Layout ist „Auto“ wieder an.

## Geänderte Dateien
`web/app.html`, `web/pc.html`, `web/lang.js`, `README.md`, `README.de.md`, `WEBSEITE.md`, dazu die Dateien für das Release

## Tests
- Internes Browserfenster in 874 × 402 und 402 × 812, hin und her gedreht: Deck füllt immer genau die Höhe.
- iOS-Fehler nachgestellt (sichtbare Höhe 340 statt 402): alle Reihen vollständig, danach wieder volle Höhe.
- Lange Wische nach oben und unten: Leiste bleibt weg. Wischen nach links und rechts wechselt das Layout und kehrt zu „Auto“ zurück.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.25.1 hat 1.25.2 gefunden und installiert (lokale Quelle).
- Nicht geprüft: echtes iPhone oder iPad, Update einer normal installierten Version.

## Schritte für Nils
- In der installierten Version nach Updates suchen, danach am iPhone im Querformat ansehen.

## Commits
- `447bde6` iPhone-Höhe und Leiste
- `7af1b63` Version 1.25.2 (Release `v1.25.2`)
