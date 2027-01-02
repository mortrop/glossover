<img src="assets/icon.svg" width="64" height="64" alt="">

# Glossover

Glossover is a free, open-source screen translator for Windows and Linux. It translates text on your
screen and puts the translation where the original was. It works offline and with anything you
can see: games, films, desktop apps, scanned documents, websites. Nothing has to be installed in
the program you are translating, and the text stays on your computer unless you choose an online
service.

[![Release](https://img.shields.io/github/v/release/mortrop/glossover?color=2563eb)](https://github.com/mortrop/glossover/releases/latest)
[![CI](https://github.com/mortrop/glossover/actions/workflows/ci.yml/badge.svg)](https://github.com/mortrop/glossover/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-2563eb)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-2563eb)
![Linux with GNOME, KDE Plasma and COSMIC](https://img.shields.io/badge/Linux-GNOME%20%7C%20KDE%20%7C%20COSMIC-2563eb)

| Original | Translated live |
|---|---|
| ![A game with an English menu, letter and subtitles](assets/original.png) | ![The same game with everything in Polish](assets/live.png) |

**[Download for Windows](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App-win-Setup.exe)** ·
[ZIP without installing](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App-win-Portable.zip) ·
[AppImage for Linux](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App.AppImage) ·
[Try it in the browser](https://mortrop.github.io/glossover/#try-it-here) ·
[User guide](https://mortrop.github.io/glossover/start/first-steps/) ·
[What is new](CHANGELOG.md)

How to translate [a PC game](https://mortrop.github.io/glossover/how-to/translate-pc-games/),
[subtitles in a film](https://mortrop.github.io/glossover/how-to/translate-video-subtitles/) or
[text that you cannot copy](https://mortrop.github.io/glossover/how-to/translate-text-in-images/),
also [in Polish](https://mortrop.github.io/glossover/pl/).

## Features

- **Translate a place once.** Press a shortcut and drag over the text, or click a
  window. The translation takes the colours and the size of the original.
- **Translate live.** Subtitles, dialogues and menus are translated as they
  change, in a window, on the full screen or in several chosen places at the same time.
- **Read on another monitor.** Live translations can go to a separate window, with the
  original below each of them.
- **Learn the words.** Click a word of the original to see what it means in this sentence and to
  hear it.
- **Remembers your games.** The translation can start by itself in chosen apps, with
  their own languages and places on the screen.
- **Write back.** Write a reply in your own language and paste the translation into a
  game or a chat.
- **Your own words.** A glossary keeps names and terms the way you want them, also
  inside sentences. It can be shared as a CSV file.
- **Offline.** Text recognition and translation run on your processor. No
  graphics card, account or subscription is needed.
- **Online if you want.** With your own key it can use OpenAI, Gemini, OpenRouter or a
  language model on your own computer instead. It can also explain idioms and jokes.
- **Many languages.** It reads about 45 languages, also Japanese in columns as in manga, and
  translates into almost 60.
- **Detects the language.** Leave the choice to the app and read everything in your own
  language. This works for most languages in Latin script and for Chinese.
- **Speaks your language.** The app itself comes in 14 languages, among them English,
  Chinese, Spanish, Russian, German, Japanese and Polish.
- **Safe for games.** It only looks at the picture on the screen. It does not
  inject code or read the memory of a game.

## Installing

### Windows

You need 64-bit Windows 10 (version 2004) or newer and an internet connection for
the first use of each language.

- **[Installer](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App-win-Setup.exe)** adds Glossover to the Start menu. It installs
  only for your account and does not ask for administrator rights.
- **[ZIP](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App-win-Portable.zip)** needs no installing. Unpack it
  anywhere, also on a USB drive, and open `Glossover.exe`. The settings stay in the same folder.

Both update themselves. They are not signed yet, so Windows may show a warning: choose
**More info** and then **Run anyway**.

### Linux

The [AppImage](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App.AppImage)
works on GNOME, KDE Plasma 6, COSMIC and desktops with X11. Allow the file to run and open it. The
tutorial can add the shortcuts and an entry in the app menu.
[More about Linux](https://mortrop.github.io/glossover/start/linux/)

To build it yourself, see [Contributing](CONTRIBUTING.md).

## Quick start

1. Click the Glossover icon in the tray, next to the clock, and choose the
   languages. The app downloads the models for them, usually 40 to 80 MB.
2. Press **Alt+Q** and drag over some text. **Esc** closes the translation.
3. For subtitles or a game, press **Alt+W** and mark the place, click a window or
   choose the full screen. Press **Alt+W** again to stop.

On Windows, games have to run in windowed or borderless mode.

The tutorial that opens at the first start lets you try all of this on a practice text.

The [user guide](https://mortrop.github.io/glossover/start/first-steps/) covers the
rest: shortcuts, settings, the list of languages and what to do when something does
not work. It is also [in Polish](https://mortrop.github.io/glossover/pl/start/first-steps/).

## Privacy

Pictures of the screen stay in memory and are never saved or sent. The app goes
online only to download models and to look for updates. Text is sent only if you turn
on online translation with your own key. There is no telemetry.
[Details](https://mortrop.github.io/glossover/reference/privacy/)

## Roadmap

- [x] Translating a marked place, a window and the full screen
- [x] Live translation
- [x] Settings, installer and automatic updates
- [x] Languages and place remembered for each app
- [x] Glossaries
- [x] Correcting translations
- [x] History of translations and translating replies
- [x] Optional online translation with your own key or a larger local model
- [x] Release 1.0
- [x] Linux with GNOME, KDE Plasma, COSMIC and X11
- [ ] Signed installer

## Documentation

- [User guide](https://mortrop.github.io/glossover/)
- [Architecture](docs/architecture.md): how it works and why
- [Contributing](CONTRIBUTING.md): building, tests and pull requests

## License

[MIT](LICENSE). The models and libraries have their own licenses, listed in
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
