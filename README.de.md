<div align="center">

<img src="bilder/logo.svg" width="112" height="112" alt="">

# AirDeck

[English](README.md) | **Deutsch**

[![Build](https://github.com/nilszh/AirDeck/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/nilszh/AirDeck/actions/workflows/build.yml)
[![Release](https://raw.githubusercontent.com/nilszh/AirDeck/badges/release.svg)](https://github.com/nilszh/AirDeck/releases/latest)
[![Downloads](https://raw.githubusercontent.com/nilszh/AirDeck/badges/downloads.svg)](https://github.com/nilszh/AirDeck/releases)
[![Lizenz: alle Rechte vorbehalten](https://img.shields.io/badge/license-all%20rights%20reserved-64748b)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078d4)](#starten)
[![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4)](src)

[**Download**](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Setup.exe) · [Alle Versionen](https://github.com/nilszh/AirDeck/releases) · [**Webseite**](https://airdeck.nilszh.de/de) · [Fehler melden oder Idee vorschlagen](https://github.com/nilszh/AirDeck/issues/new)

Macht dein Handy oder Tablet zum Tastenfeld für den Windows-PC, ähnlich wie ein Stream Deck: Programme, Spiele und Webseiten per Tipp starten. Kostenlos und ohne Konto. Auf Deutsch und Englisch.

</div>

---

![AirDeck im Querformat mit Tasten für Programme, PC-Leistung und Lautstärke](bilder/deck-quer.jpg)

## Starten

1. [`AirDeck-Setup.exe`](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Setup.exe) laden und starten. Es installiert AirDeck für dein Benutzerkonto und braucht keine Administratorrechte.
2. Fragt Windows beim ersten Start nach der Firewall, klick auf „Zulassen“. Sonst erreicht das Handy den PC nicht.
3. Klick in AirDeck links auf **Handy koppeln** und scanne den QR-Code mit der Handy-Kamera. Handy und PC müssen im selben Netzwerk sein.
4. Am iPhone im Browser **Teilen → Zum Home-Bildschirm** wählen. So startet das Deck wie eine App.

**Portabel:** Willst du nichts installieren, lade [`AirDeck-Portable.zip`](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Portable.zip), entpack es in einen eigenen Ordner und starte `AirDeck.exe`. Layouts, Bilder und Einstellungen bleiben in diesem Ordner. Updates gehen dort genauso.

Das Setup ist nicht signiert, deshalb kann Windows SmartScreen beim ersten Start warnen.

Schließt du das Fenster, läuft AirDeck neben der Uhr weiter. Beenden kannst du es dort mit einem Rechtsklick auf das Symbol.

**Aktualisieren:** Gibt es beim Öffnen eine neue Version, fragt AirDeck, ob es sie installieren soll. Selbst suchen: unten links auf die Versionsnummer klicken. Mit **Ältere Version …** kommst du dort auch zurück, bis 1.18.0. Von Version 1.17.0 oder älter, auch wenn sie noch Handy-Deck heißt, einmal das neue Setup darüber installieren. Die Einstellungen bleiben.

**Entfernen:** Windows-Einstellungen, Apps, AirDeck. Bei der portablen Version „Mit Windows starten“ ausschalten, AirDeck beenden und den Ordner löschen.

## Funktionen

- **Tasten:** Programme, Spiele (Steam, Epic Games, Riot, Roblox, Battle.net, Ubisoft, EA, Rockstar, GOG und Minecraft), Webseiten, Ordner und Befehle wie „PC sperren“, „Herunterfahren“, „Neustart“, „Ruhezustand“ und „Screenshot“ (landet im Ordner „Bilder“). Programme und Spiele findet AirDeck selbst. Läuft ein Programm schon, holt die Taste es nach vorne.
- **Abläufe:** Eine Taste führt bis zu zehn Schritte nacheinander aus.
- **Layouts:** bis zu acht, jedes mit mehreren Profilen. Auf Wunsch wechseln sie automatisch, zum Beispiel wenn ein Spiel läuft oder ein bestimmtes Programm vorne ist.
- **Widgets:** Uhrzeit, Timer, Stoppuhr, Musik, PC-Leistung, Lautstärke, Akkus und GIFs. Ein abgelaufener Timer blinkt und piept am Handy oder Tablet, solange das Deck dort offen ist. Jeder Lautstärkeregler kann etwas anderes regeln: das Standardgerät, alle Ausgabegeräte, einzelne wie Game und Voice eines Headsets oder nur bestimmte Programme. Werte zur Grafikkarte gibt es nur bei NVIDIA.
- **Discord:** Mikro und Sound umschalten, den Bildschirm streamen, Sprachkanal oder Server wechseln, mit einer Taste direkt in einen festen Kanal gehen und die Verbindung trennen. Einmalig brauchst du dafür eine eigene kostenlose Discord-App, AirDeck führt dich durch.
- **OBS:** Szenen wechseln, Quellen ein- und ausblenden, Aufnahme und Stream starten oder beenden. Die Tasten zeigen, was gerade läuft. In OBS muss dafür unter „Werkzeuge“, „WebSocket-Servereinstellungen“ der WebSocket-Server eingeschaltet sein.
- **Aussehen:** eigene Farben, Bilder und GIFs, für das ganze Deck oder einzelne Tasten. Bei Farben stellst du auch die Deckkraft ein. Verschieb, zoom und dreh sie, bis sie passen, und stell Helligkeit, Kontrast, Sättigung, Farbtemperatur und das Tempo von GIFs ein. Hoch- und Querformat haben ihre eigene Anordnung und ihren eigenen Ausschnitt.
- **Akkus (optional):** ein Widget zeigt die Akkustände von Maus, Headset, Tastatur, Controller oder Handy, alle zusammen oder ein einzelnes Gerät auf einer Kachel, als Liste, mit Balken oder als Ring. Ausgelesen werden sie vom kostenlosen Programm [BatteryHub](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor), das dafür zusätzlich installiert sein muss.
- **Audiogeräte:** das Standardgerät und das Standard-Kommunikationsgerät von Windows wechseln, für Lautsprecher und Mikrofone. Mit einer Auswahl oder mit einer Taste, die immer auf dasselbe Gerät umschaltet. Die Tasten **Sound** und **Mikro** schalten das Standardgerät stumm, bestimmte Lautsprecher oder Mikrofone oder alle. **Sound** geht auch für ein einzelnes Programm.
- **Symbole:** gib jeder Taste, zum Beispiel einem Spiel, ein eigenes Bild, das Symbol aus einer .exe oder eins der eingebauten Symbole.
- **Sicherheitsfrage:** AirDeck fragt nach, bevor eine Taste ein Spiel oder einen Stream beendet, einen OBS-Stream startet oder den PC ausschaltet.
- **Bearbeiten:** am PC eine Taste in der Vorschau anklicken und daneben ändern oder direkt am Handy. Mit einem Rechtsklick kopierst, löschst oder fügst du Tasten ein, oder mit **Strg + C**, **Strg + V** und **Entf**. Das geht auch zwischen Layouts.
- **Nur zum Drücken:** unter **Geräte** das Bearbeiten am Handy und Tablet abschalten. Ohne Layout-Leiste füllen die Tasten das ganze Display. Wischen nach links oder rechts wechselt das Layout.
- **Display bleibt an:** Solange das Deck offen ist, geht das Display am Handy oder Tablet nicht von selbst aus, wie beim Anschauen eines Videos. Das beginnt nach dem ersten Tippen und braucht mehr Akku. Abschalten geht unter **Geräte**.
- **Sicherung:** Layouts, Bilder, Regeln und Einstellungen in eine Datei sichern und wieder zurückholen, auch auf einem neuen PC.
- **Größe:** das PC-Fenster in den Einstellungen kleiner oder größer stellen, von 80 bis 200 %, oder mit **Strg** und Plus, Minus oder Mausrad. AirDeck merkt sich, wo das Fenster war, wie groß es war und ob du zuletzt Hoch- oder Querformat angesehen hast.
- **Sprache:** Deutsch oder Englisch. Umschalten in den Einstellungen (Zahnrad unten links), am Handy unter **Bearbeiten** oder per Rechtsklick auf das Symbol neben der Uhr. Neue Installationen starten auf Englisch.

![AirDeck am PC: in der Mitte die Vorschau des Decks mit dem Rechtsklick-Menü einer Taste, rechts ihre Einstellungen](bilder/pc.jpg)

![AirDeck am PC: das Deck im Querformat mit dem Akku eines Headsets, rechts die Anzahl der Tasten und die Farben](bilder/pc-quer.jpg)

![AirDeck am PC: ein Bild über alle Tasten, rechts Ausschnitt, Abdunkeln und Durchsichtigkeit](bilder/pc-bild.jpg)

![AirDeck am PC: das Symbol einer Taste wählen, mit eigenen Bildern, dem Symbol aus einer .exe und den eingebauten Symbolen](bilder/pc-symbol.jpg)

## Sicherheit

- Nur gekoppelte Geräte dürfen etwas auslösen. Koppeln geht nur, solange das Fenster „Handy koppeln“ am PC offen ist.
- Das Handy kann nur Programme und Spiele wählen, die der PC selbst gefunden hat oder die du am PC eingetragen hast, dazu Webadressen, feste Ordner und feste Befehle.
- Die Verbindung ist im Heimnetz unverschlüsselt. Nicht in fremden WLANs verwenden.
- Die Schrift lädt AirDeck von Google Fonts, auch am Handy. Symbole von Webseiten holt es einmal direkt von der jeweiligen Seite. Verbindest du Discord, spricht es auch mit Discord. Mit OBS spricht es nur auf diesem PC. Für Updates und ältere Versionen fragt es GitHub ab.
- Eine Sicherung enthält deine Layouts, Bilder, Regeln und Einstellungen, auch Webadressen und Pfade zu Programmen. Gekoppelte Geräte und die Zugänge zu Discord und OBS sind nicht dabei.

## Dateien

Layouts, gekoppelte Geräte, GIFs (höchstens 50 mit je 20 MB) und Fehlermeldungen liegen in `%APPDATA%\AirDeck`. Holst du eine Sicherung zurück, steht der Stand davor dort in `config.vorher.json`.

## Bauen

Windows 11 bringt alles mit, du musst nichts installieren:

```powershell
.\build.cmd
```

Das baut Programm, Setup und portables ZIP aus `src`, `web` und `setup` in den Ordner `fertig`.

## Rechtliches

AirDeck ist ein privates Projekt und gehört nicht zu Elgato, Discord oder Microsoft. Stream Deck ist ein Produkt von Elgato, die übrigen Namen und Marken gehören ihren Inhabern.

Alle Rechte vorbehalten, siehe [LICENSE](LICENSE) (auf Englisch). Du darfst das Programm kostenlos nutzen, aber nicht kopieren, weitergeben oder verkaufen.
