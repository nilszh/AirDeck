# Bestimmte Geräte stummschalten und Release 1.26.0

**Datum:** 30-12-2026

## Thema
„Sound an / aus“ und „Mikro an / aus“ schalteten nur das Standardgerät von Windows. Gewünscht war eine Auswahl: ein bestimmter Lautsprecher, ein bestimmtes Mikrofon oder alle.

## Lösung
- Die Auswahl steht als `vol` an der Taste (`all` oder `dev:` und die Geräte-ID). Ohne Auswahl bleibt es beim Standardgerät.
- Ist eins der gewählten Geräte an, schaltet die Taste alle stumm. Sonst schaltet sie alle wieder an.
- Jede Taste mit Auswahl zeigt ihren eigenen Stand (`mute:<Taste>` in `Switches()`).
- Einstellen am PC rechts unter „Welches Gerät?“, am Handy unter „Bearbeiten“ mit „Gerät“.
- Das Handy schickt beim Drücken nur die Kennung der Taste. Eine Sound-Taste nimmt keine Mikrofone an und umgekehrt.
- In einem Ablauf gilt weiter das Standardgerät.

## Geänderte Dateien
`src/Sound.cs`, `src/Config.cs`, `src/Program.cs`, `web/app.html`, `web/pc.html`, `web/lang.js`, `README.md`, `README.de.md`, `WEBSEITE.md`, dazu die Dateien für das Release

## Tests
- Ein einzelner Lautsprecher und ein einzelnes Mikrofon gingen aus und wieder an, das Standardgerät blieb an.
- Nicht angeschlossenes Gerät: Taste grau, klare Meldung. Unpassende Ziele werden beim Speichern entfernt.
- Auswahl am PC und in Handybreite angesehen, Deutsch und Englisch.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.25.2 hat 1.26.0 gefunden und installiert (lokale Quelle).
- Actions grün, Prüfsummen im Release stimmen.
- Nicht geprüft: „Alle“ und mehrere Geräte zugleich wirklich geschaltet, echtes Handy, Update einer normal installierten Version.

## Schritte für Nils
- In der installierten Version nach Updates suchen.

## Commits
- `14d74e6` Auswahl der Geräte
- `225bec0` Version 1.26.0 (Release `v1.26.0`)
