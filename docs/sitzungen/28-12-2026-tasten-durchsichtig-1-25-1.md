# Pfeil bei „Bild anpassen“, durchsichtige Tasten mit Bild und Release 1.25.1

**Datum:** 28-12-2026

## Pfeil bei „Bild anpassen“
- **Problem:** Der Pfeil zeigte immer nach oben, egal ob der Bereich offen war.
- **Ursache:** „Bild anpassen“ liegt in den „Feinheiten“. Die Regel `details[open] summary svg` galt auch für den inneren Pfeil.
- **Lösung:** `details[open]>summary svg`.

## „Tasten durchsichtig“
- **Wunsch:** Der Regler soll direkt unter „Abdunkeln“ stehen.
- **Lösung:** `ground()` in `web/pc.html` nimmt einen weiteren Regler auf. Ohne Bild steht er unter „Hintergrund aller Tasten“.
- **Dabei gefunden:** Der Regler wirkte nur bei Farben. Bilder liegen bei durchsichtigen Tasten jetzt als eigene Ebene hinter dem Inhalt (wie schon bei gedrehten Bildern) und bekommen die Durchsichtigkeit. Tasten mit eigenem Hintergrund bleiben kräftig.

## Geänderte Dateien
`web/pc.html`, `web/app.html`, dazu die Dateien für das Release

## Tests
- Pfeil zu, offen und wieder zu.
- Regler im PC-Fenster und in der Handyansicht: Bild über alle Tasten, Bild und GIF in jeder Taste, „Füllen“ und „Strecken“, zurück auf 0 %.
- Setup im Testordner installiert, gestartet und entfernt. Portable 1.25.0 hat 1.25.1 gefunden und installiert (lokale Quelle).
- Nicht geprüft: echtes Handy oder iPad, Update einer normal installierten Version.

## Schritte für Nils
- In der installierten Version nach Updates suchen.

## Commits
- `d380048` Pfeil
- `cf56517` Durchsichtige Tasten
- `d64106d` Version 1.25.1 (Release `v1.25.1`)
