# Änderungen für die Webseite

Hier steht, was auf https://airdeck.nilszh.de noch fehlt. Die Webseite liegt in einem eigenen Repo, das nur nilszh ändern kann.

**Webseite ist auf dem Stand von:** 1.27.0

## Offen

### 1.28.0: Deckkraft von Farben

- **Art:** neu
- **Was ist anders:** Farben haben einen Regler „Deckkraft“ von 0 bis 100 %: die Farbe und der Hintergrund einer einzelnen Taste, der Hintergrund des Decks und die Farbe zwischen den Tasten.
- **Stelle auf der Webseite:** Funktionen, beim Aussehen
- **Text Deutsch:** Lass Farben durchscheinen: Die Deckkraft stellst du für jede Taste einzeln ein.
- **Text Englisch:** Let colors shine through: set the opacity for each button.
- **Bild:** keins

## So kommt ein Eintrag dazu

Im selben Commit wie die Änderung am Programm, neueste Version oben. Steht unter „Offen“ noch „Zurzeit nichts.“, das dabei entfernen. Jeder Eintrag muss ohne Nachfragen verständlich sein:

```markdown
### X.Y.Z: kurzer Titel

- **Art:** neu, geändert oder entfernt
- **Was ist anders:** was Nutzer davon merken, in ein bis drei Sätzen
- **Stelle auf der Webseite:** Startbereich, Funktionen, Einrichten, Gut zu wissen, Datenschutz oder „unklar“
- **Text Deutsch:** fertiger Vorschlag
- **Text Englisch:** fertiger Vorschlag
- **Bild:** Pfad in `bilder/`, falls sich das Aussehen geändert hat, sonst „keins“
```

Wird eine offene Änderung noch einmal geändert oder zurückgenommen, den vorhandenen Eintrag anpassen oder löschen.

## So wird ein Eintrag erledigt

Das macht nur nilszh: Änderung auf der Webseite einbauen und veröffentlichen, danach den Eintrag hier löschen und oben die Version anpassen. Ist nichts mehr offen, kommt dort „Zurzeit nichts.“ hin. Alte Einträge bleiben im Git-Verlauf.
