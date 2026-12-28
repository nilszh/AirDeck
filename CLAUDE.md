# Regeln für AirDeck

Gelten für alle, die hier mitarbeiten, und für ihr Claude. Das ist das eigene Repo von nilszh, abgezweigt vom gemeinsamen Repo `Hxze420/AirDeck`. Dort nichts hochladen, wenn es um dieses Projekt geht.

## Git

- Vor jeder Änderung `git pull --ff-only`. Die andere Person kann inzwischen etwas hochgeladen haben.
- Direkt auf `main` committen, ohne Pull Request. Erst hochladen, wenn der Nutzer es möchte.
- Wird der Push abgelehnt: neuen Stand holen, zusammenführen, neu bauen und prüfen. Nie `--force` auf `main`.
- Nur Dateien committen, die zur Änderung gehören, kein `git add -A`. Fremde lokale Dateien nicht löschen.
- Das Repo ist privat, soll aber jederzeit öffentlich werden können. Keine Zugangsdaten, persönlichen Daten, privaten Adressen oder Inhalte aus `%APPDATA%\AirDeck` hineinschreiben, auch nicht in Screenshots.

## Neue Version veröffentlichen

Die Update-Suche im Programm liest `version.json` und lädt `AirDeck-Setup.exe` aus dem neuesten Release. Versionen bis 1.19.1 holen beide noch aus dem Hauptordner von `main`. Beide Dateien müssen deshalb immer zusammenpassen.

1. Neue Nummer `X.Y.Z` an allen Stellen eintragen: `src/Paths.cs` (`Version`), `src/Info.cs` und `setup/Setup.cs` (jeweils `AssemblyVersion`, als `X.Y.Z.0`).
2. `.\build.cmd` ausführen und das Ergebnis testen, siehe unten.
3. `fertig\AirDeck-Setup.exe` und `fertig\AirDeck-Portable.zip` in den Hauptordner kopieren, beide aus demselben Bauen.
4. `version.json` anpassen: `version`, `sha256`, `notes` (kurze Sätze auf Deutsch, was für Nutzer neu ist) und `notes_en` (dieselben Sätze auf Englisch, für die Update-Frage). Die Prüfsumme liefert `(Get-FileHash AirDeck-Setup.exe -Algorithm SHA256).Hash.ToLower()`. Nach jedem neuen Bauen neu berechnen.
5. Prüfen, ob die Änderung in `WEBSEITE.md` gehört, siehe „README und Webseite“. Dann Code, Setup und `version.json` in einem gemeinsamen Commit hochladen.
6. Prüfen, ob die GitHub Actions `Build` und `release` grün sind und das Release `vX.Y.Z` das Setup, `AirDeck-Portable.zip` und `version.json` enthält.

- Das Release legt `.github/workflows/release.yml` selbst an, nicht von Hand. Passt die Prüfsumme nicht, bricht die Action ab.
- Eine veröffentlichte Nummer nie noch einmal verwenden. Auch eine kleine Korrektur am Programm bekommt eine neue.
- Name und Ort von `AirDeck-Setup.exe` und `version.json` nicht ändern und beide nicht aus dem Hauptordner löschen. Das Release wird daraus erstellt, und Versionen bis 1.19.1 laden ihre Updates von dort.
- Änderungen nur an README oder Bildern brauchen keine neue Version.
- Das Programm sucht Updates nur in den Releases von `nilszh/AirDeck`. Die erste eigene Version ist 1.21.0, damit sich die Nummern nicht mit dem gemeinsamen Repo überschneiden (dort zuletzt 1.20.1).
- Vor dem Veröffentlichen muss Hxze420 zustimmen, siehe `LICENSE`.

## Bauen und testen

- `.\build.cmd` baut in den Ordner `fertig` und braucht keine zusätzliche Software. Der Compiler von .NET Framework 4.8 kennt nur C# 5, also kein `$"…"`, `?.` oder `nameof`.
- Immer mit eigenem Datenordner testen, nie mit der echten Installation: `.\fertig\AirDeck.exe "--test=C:\Pfad\zum\Testordner"`. Der Testbetrieb nutzt Port 8766 statt 8765. Im Testbetrieb ist AirDeck nur auf diesem PC erreichbar, für ein echtes Handy zusätzlich `--lan` angeben. Weitere Optionen: `--port=`, `--no-open`, `--feed=` für eine eigene Update-Quelle und `--discord` für das echte Discord statt eines nachgebauten.
- Änderungen an `web/app.html` und `web/pc.html` in Hoch- und Querformat und in Handybreite (375 Pixel) ansehen.

## Sprache

- AirDeck gibt es auf Deutsch und Englisch. Im Code stehen die deutschen Texte, jeder neue oder geänderte Text braucht im selben Commit seine englische Fassung.
- Programm und Setup: `Lang.T("…")` im Code, Übersetzung in `src/Lang.cs`. Webseiten im Programm: `T('…')` im Code, Übersetzung in `web/lang.js`. Fester Text im HTML braucht nur den Eintrag in `web/lang.js`. Der deutsche Text muss dort Zeichen für Zeichen gleich stehen, sonst bleibt er deutsch.
- Namen, die Nutzer selbst vergeben haben, nie übersetzen.
- Neue Texte in beiden Sprachen ansehen. Zum Testen startet `--lang=en` oder `--lang=de` in der jeweiligen Sprache.

## README und Webseite

- `README.md` ist Englisch, `README.de.md` Deutsch. Jede Änderung in beiden machen. Neue Funktionen dort ergänzen, wenn sie für Nutzer wichtig sind.
- Download-Links zeigen auf `https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Setup.exe`.
- Die Schilder „release“ und „downloads“ zeichnet `.github/workflows/badges.yml` in den Zweig `badges`, alle 6 Stunden und nach jedem Release. Den Zweig nicht löschen und nicht zusammenführen.
- Die Webseite https://airdeck.nilszh.de liegt in einem eigenen Repo, das nur nilszh ändern kann. Jede Änderung, die dort etwas betrifft, deshalb in `WEBSEITE.md` eintragen, im selben Commit und ohne Nachfrage. Das gilt für neue, geänderte oder entfernte Funktionen, Einrichtung, Voraussetzungen, Aussehen, Updates, Sicherheit und jede neue Verbindung ins Internet (Datenschutz). Reine Fehlerbehebungen brauchen keinen Eintrag.
- Einträge in `WEBSEITE.md` erst löschen, wenn die Änderung auf der Webseite online ist.

## Sicherheit

- Nur gekoppelte Geräte dürfen etwas auslösen. Das Handy darf keine eigenen Programmpfade oder Befehle schicken, sondern nur wählen, was der PC anbietet.
- Vor allem, was ein Spiel oder einen Stream beendet, fragt AirDeck nach.
- Updates nur nach einem Ja und nur mit passender Prüfsumme installieren.
- Spricht das Programm mit einem neuen Dienst im Internet, gehört das in beide READMEs unter „Sicherheit“.
