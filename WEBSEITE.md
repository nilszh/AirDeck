# Änderungen für die Webseite

Hier steht, was auf https://airdeck.nilszh.de noch fehlt. Die Webseite liegt in einem eigenen Repo, das nur nilszh ändern kann.

**Webseite ist auf dem Stand von:** 1.25.2

## Offen

### 1.27.0: OBS steuern

- **Art:** neu
- **Was ist anders:** Tasten wechseln in OBS die Szene, blenden Quellen ein und aus und starten oder beenden Aufnahme und Stream. Sie zeigen den aktuellen Stand. AirDeck spricht dafür nur auf demselben PC mit OBS. In OBS muss der WebSocket-Server eingeschaltet sein.
- **Stelle auf der Webseite:** Funktionen und Datenschutz
- **Text Deutsch:** Steuere OBS vom Handy aus: Szenen, Quellen, Aufnahme und Stream. Jede Taste zeigt, was gerade läuft.
- **Text Englisch:** Control OBS from your phone: scenes, sources, recording, and stream. Each button shows what is currently active.
- **Bild:** keins

### 1.27.0: Timer und Stoppuhr

- **Art:** neu
- **Was ist anders:** Zwei neue Widgets. Ein abgelaufener Timer blinkt und piept am Gerät, solange das Deck offen ist.
- **Stelle auf der Webseite:** Funktionen, bei den Widgets
- **Text Deutsch:** Timer und Stoppuhr direkt auf dem Deck. Ist die Zeit um, blinkt und piept dein Handy.
- **Text Englisch:** Timer and stopwatch right on the deck. When time is up, your phone flashes and beeps.
- **Bild:** keins

### 1.27.0: Display bleibt an

- **Art:** neu
- **Was ist anders:** Solange das Deck offen ist, geht das Display am Handy oder Tablet nicht von selbst aus. Das beginnt nach dem ersten Tippen, braucht mehr Akku und ist unter „Geräte“ abschaltbar.
- **Stelle auf der Webseite:** Funktionen
- **Text Deutsch:** Dein Deck bleibt sichtbar: Das Display geht nicht von selbst aus, solange es offen ist.
- **Text Englisch:** Your deck stays visible: the display does not turn off by itself while it is open.
- **Bild:** keins

### 1.27.0: Sichern und Wiederherstellen

- **Art:** neu
- **Was ist anders:** Layouts, Bilder, Regeln und Einstellungen lassen sich in eine Datei sichern und zurückholen. Gekoppelte Geräte und Zugänge sind nicht dabei.
- **Stelle auf der Webseite:** Funktionen
- **Text Deutsch:** Sichere Layouts, Bilder und Einstellungen in einer Datei und hol sie zurück, auch auf einem neuen PC.
- **Text Englisch:** Save your layouts, pictures, and settings to a file and restore them, even on a new PC.
- **Bild:** keins

### 1.27.0: PC ausschalten und Screenshot

- **Art:** neu
- **Was ist anders:** Neue Befehle: Herunterfahren, Neustart, Ruhezustand (jeweils mit Rückfrage) und Screenshot in den Ordner „Bilder“.
- **Stelle auf der Webseite:** Funktionen
- **Text Deutsch:** Fahr den PC vom Sofa aus herunter oder mach einen Screenshot. Vor dem Ausschalten fragt AirDeck nach.
- **Text Englisch:** Shut down your PC from the couch or take a screenshot. AirDeck asks before turning anything off.
- **Bild:** keins

### 1.27.0: einzelnes Programm stummschalten

- **Art:** neu
- **Was ist anders:** Die Taste „Sound an / aus“ schaltet auf Wunsch nur ein bestimmtes Programm stumm.
- **Stelle auf der Webseite:** Funktionen, bei den Audiogeräten
- **Text Deutsch:** Schalte nur ein Programm stumm, zum Beispiel die Musik.
- **Text Englisch:** Mute just one program, such as your music.
- **Bild:** keins

### 1.26.0: bestimmte Geräte stummschalten

- **Art:** neu
- **Was ist anders:** Die Tasten „Sound an / aus“ und „Mikro an / aus“ schalten auf Wunsch nicht nur das Standardgerät, sondern bestimmte Lautsprecher oder Mikrofone oder alle.
- **Stelle auf der Webseite:** Funktionen, bei den Audiogeräten
- **Text Deutsch:** Schalte einzelne Lautsprecher und Mikrofone stumm oder alle auf einmal.
- **Text Englisch:** Mute individual speakers and microphones, or all of them at once.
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
