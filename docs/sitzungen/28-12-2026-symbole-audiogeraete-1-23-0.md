# Eigene Symbole, Audiogeräte und Release 1.23.0

**Datum:** 28-12-2026

## Thema
- Symbole von Tasten ändern, zum Beispiel bei Spielen.
- Standardgerät und Standard-Kommunikationsgerät von Windows wechseln, für Lautsprecher und Mikrofon.
- Fehler: Am Handy ging die ausgeblendete Layout-Leiste beim Tippen auf leere Felder auf.

## Ursache des Fehlers
Schon 14 Pixel Bewegung nach oben oder unten galten als Wisch. So viel wackelt ein Finger auch beim Tippen.

## Lösung
- Die Leiste kommt erst nach einem langen Wisch (mindestens 120 Pixel oder 35 % der Höhe).
- Symbole: neues Feld `own` in der Taste, mit dem Namen eines eingebauten Symbols oder der Nummer eines Bildes. Bilder kommen nur vom PC und liegen im Ordner `profile`. Unbenutzte werden frühestens nach einem Tag gelöscht.
- Audiogeräte: Befehle `audioout` und `audioin` öffnen eine Auswahl. Ein festes Gerät steht als `snd` + `o`/`i` + `d`/`c`/`b` + `:Geräte-ID` in der Taste und geht auch in einem Ablauf.
- Zum Umschalten gibt es in Windows keine offizielle Schnittstelle. AirDeck nutzt `IPolicyConfig` wie die Systemsteuerung. Ändert Microsoft sie, muss das hier angepasst werden.

## Geänderte Dateien
`src/Sound.cs`, `src/Pictures.cs`, `src/Config.cs`, `src/Program.cs`, `src/Uninstall.cs`, `src/Lang.cs`, `web/app.html`, `web/pc.html`, `web/lang.js`, READMEs, `WEBSEITE.md`, dazu die Dateien für das Release

## Tests
- Symbole: Bild und eingebautes Symbol wählen, zurücksetzen, kopieren, am Handy speichern, Neustart.
- Audiogeräte: Auswahl, festes Gerät und Ablauf am PC und in Handybreite. Ein unbekanntes Gerät wird abgelehnt.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.22.0 hat 1.23.0 gefunden und installiert (lokale Quelle).
- Nicht geprüft: Wechsel auf ein anderes als das eingestellte Gerät, echtes Handy, Update einer normal installierten Version.

## Schritte für Nils
- Einmal auf ein anderes Audiogerät und zurück wechseln.
- In der installierten Version nach Updates suchen.
- Offene Einträge in `WEBSEITE.md` auf der Webseite einbauen.

## Commits
- `7aa4f8a` Layout-Leiste nur nach langem Wisch
- `1ffc186` eigene Symbole
- `905d90c` Audiogeräte
- `ee9b552` Version 1.23.0
