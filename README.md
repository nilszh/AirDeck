<div align="center">

<img src="bilder/logo.svg" width="112" height="112" alt="">

# AirDeck

**English** | [Deutsch](README.de.md)

[![Build](https://github.com/nilszh/AirDeck/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/nilszh/AirDeck/actions/workflows/build.yml)
[![Release](https://raw.githubusercontent.com/nilszh/AirDeck/badges/release.svg)](https://github.com/nilszh/AirDeck/releases/latest)
[![Downloads](https://raw.githubusercontent.com/nilszh/AirDeck/badges/downloads.svg)](https://github.com/nilszh/AirDeck/releases)
[![License: all rights reserved](https://img.shields.io/badge/license-all%20rights%20reserved-64748b)](LICENSE)
[![Windows 11](https://img.shields.io/badge/Windows-11-0078d4)](#get-started)
[![C#](https://img.shields.io/badge/C%23-.NET%20Framework%204.8-512bd4)](src)

[**Download**](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Setup.exe) · [All versions](https://github.com/nilszh/AirDeck/releases) · [**Website**](https://airdeck.nilszh.de) · [Report a bug or suggest an idea](https://github.com/nilszh/AirDeck/issues/new)

Turns your phone or tablet into a button panel for your Windows PC, much like a Stream Deck: start programs, games, and websites with one tap. Free and without an account. In English and German.

</div>

---

![AirDeck in landscape with buttons for programs, PC load, and volume](bilder/deck-quer.jpg)

## Get started

1. Download and start [`AirDeck-Setup.exe`](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Setup.exe). It installs AirDeck for your user account and needs no administrator rights.
2. If Windows asks about the firewall at the first start, allow access. Otherwise your phone can't reach the PC.
3. In AirDeck, click **Pair phone** on the left and scan the QR code with your phone's camera. Phone and PC have to be on the same network.
4. On an iPhone, choose **Share → Add to Home Screen** in the browser. The deck then opens like an app.

**Portable:** if you don't want to install anything, download [`AirDeck-Portable.zip`](https://github.com/nilszh/AirDeck/releases/latest/download/AirDeck-Portable.zip), unpack it into a folder of your own, and start `AirDeck.exe`. Layouts, pictures, and settings stay in that folder. Updates work there too.

The setup is not signed, so Windows SmartScreen may warn you the first time you start it.

If you close the window, AirDeck keeps running next to the clock. To quit, right-click its icon there.

**Updating:** when you open AirDeck and there is a new version, it asks whether to install it. To check yourself, click the version number at the bottom left. **Older version …** there takes you back, down to 1.18.0. From version 1.17.0 or older, including those still called Handy-Deck, install the new setup over the old one once. Your settings stay.

**Removing:** Windows settings, Apps, AirDeck. For the portable version, turn off **Start with Windows**, quit AirDeck, and delete the folder.

## Features

- **Buttons:** programs, games (Steam, Epic Games, Riot, Roblox, Battle.net, Ubisoft, EA, Rockstar, GOG, and Minecraft), websites, folders, and commands such as lock, shut down, restart, hibernate, and screenshot (saved to your Pictures folder). AirDeck finds programs and games by itself. If a program is already running, the button brings it to the front.
- **Sequences:** one button runs up to ten steps in a row.
- **Layouts:** up to eight, each with several profiles. On request, they switch automatically, for example when a game is running or a certain program is in front.
- **Widgets:** time, timer, stopwatch, music, PC load, volume, batteries, and GIFs. A finished timer flashes and beeps on your phone or tablet as long as the deck is open there. Each volume control can have its own target: the default device, all output devices, single ones such as the game and voice outputs of a headset, or just certain programs. Graphics card values are only available with NVIDIA.
- **Discord:** toggle microphone and sound, stream your screen, switch the voice channel or server, jump straight to a fixed channel, and disconnect. This needs your own free Discord app once, and AirDeck guides you through it.
- **OBS:** switch scenes, show and hide sources, and start or stop recording and streaming. The buttons show what is currently active. For this, the WebSocket server has to be enabled in OBS under “Tools”, “WebSocket Server Settings”.
- **Appearance:** your own colors, pictures, and GIFs, for the whole deck or single buttons. You can also set the opacity of colors. Move, zoom, and rotate them until they fit, and adjust brightness, contrast, saturation, color temperature, and the speed of GIFs. Portrait and landscape each have their own arrangement and crop.
- **Batteries (optional):** a widget shows the battery levels of your wireless mouse, headset, keyboard, controller, or phone, all of them or just one on a single tile, as a list, with bars, or as rings. The free program [BatteryHub](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor) reads them, so it has to be installed as well.
- **Audio devices:** switch the Windows default device and the default communication device, for speakers and microphones. Choose from a list, or set up a button that always switches to the same device. **Sound** and **Mic** buttons mute the default device, certain speakers or microphones, or all of them. **Sound** also works for a single program.
- **Icons:** give any button, such as a game, your own picture, the icon from an .exe file, or one of the built-in icons.
- **Safety prompt:** AirDeck asks before a button ends a game or a stream, starts an OBS stream, or turns off the PC.
- **Editing:** click a button in the preview on the PC and change it next to it, or edit right on the phone. Right-click a button to copy, paste, or delete it, or use **Ctrl + C**, **Ctrl + V**, and **Del**. This also works between layouts.
- **Only for pressing:** turn off editing on phones and tablets under **Devices**. Without the layout bar, the buttons fill the whole display. Swipe left or right to switch the layout.
- **Display stays on:** while the deck is open, the display of your phone or tablet doesn't turn off by itself, just like when watching a video. This starts after the first tap and uses more battery. You can turn it off under **Devices**.
- **Backup:** save layouts, pictures, rules, and settings to a file and restore them, even on a new PC.
- **Size:** make the PC window smaller or larger in the settings, from 80% to 200%, or with **Ctrl** and plus, minus, or the mouse wheel. AirDeck remembers where the window was, how large it was, and whether you last looked at portrait or landscape.
- **Language:** English or German. Switch in the settings (gear at the bottom left), on the phone under **Edit**, or by right-clicking the icon next to the clock. New installations start in English.

![AirDeck on the PC: a preview of the deck in the middle with the right-click menu of a button, its settings on the right](bilder/pc-en.jpg)

![AirDeck on the PC: the deck in landscape with the battery of a headset, the number of buttons and the colors on the right](bilder/pc-quer-en.jpg)

![AirDeck on the PC: one picture across all buttons, with crop, darkening, and transparency on the right](bilder/pc-bild-en.jpg)

![AirDeck on the PC: choosing an icon for a button, with your own pictures, the icon from an .exe file, and the built-in icons](bilder/pc-symbol-en.jpg)

## Security

- Only paired devices can trigger anything. Pairing only works while the pairing window is open on the PC.
- The phone can only choose programs and games that the PC found itself or that you added on the PC, plus web addresses, fixed folders, and fixed commands.
- The connection on your home network is not encrypted. Don't use it on other people's Wi-Fi.
- AirDeck loads its font from Google Fonts, on the phone too, and fetches website icons once, directly from each site. If you connect Discord, it also talks to Discord. It talks to OBS only on this PC. To look for updates and older versions, it asks GitHub.
- A backup contains your layouts, pictures, rules, and settings, including web addresses and paths to programs. Paired devices and the access to Discord and OBS are not included.

## Files

Layouts, paired devices, GIFs (up to 50, 20 MB each), and error messages are in `%APPDATA%\AirDeck`. When you restore a backup, the previous state is kept there in `config.vorher.json`.

## Building

Windows 11 comes with everything you need, so there is nothing to install:

```powershell
.\build.cmd
```

This builds the program, the setup, and the portable ZIP from `src`, `web`, and `setup` into the `fertig` folder.

## Legal

AirDeck is a private project and is not affiliated with Elgato, Discord, or Microsoft. Stream Deck is a product of Elgato. All other names and trademarks belong to their owners.

All rights reserved, see [LICENSE](LICENSE). You may use the program free of charge, but not copy, distribute, or sell it.
