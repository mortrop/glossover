<img src="assets/icon.svg" width="64" height="64" alt="">

# Glossover

A Windows app that translates whatever text is on your screen, in any program:
browser, desktop app or game. It reads the text from the screen and draws the
translation over the original, so nothing has to be installed inside the
program you are translating.

![A game menu and a letter translated from English to Polish](assets/screenshot.png)

**Status:** early development. The first release, 0.1, is being prepared. Until it
is out, you can build the app or the installer yourself.

## Usage

1. Click the icon in the tray and choose the languages. The first time, the app
   downloads about 40 MB of models for the pair.
2. Press **Alt+Q** and drag over the text. You can also click a whole window, or
   the full screen button.
3. Hold **Space** to see the original, press **Ctrl+C** to copy the
   translation, and **Esc** to close it.

For subtitles, dialogues and anything else that changes, press **Alt+W** and
choose a place in the same way. The translation then follows the text. A small
bar stays on the screen to show the original or to stop, and pressing **Alt+W**
again stops it too. You can drag the bar out of the way. A chosen window is followed when it moves, and the
translation hides while another window covers it.

Both shortcuts can be changed in **Settings**, which open from the tray panel. The
same window has more accurate text recognition (slower, but better for
decorative fonts), the language of the app, starting with Windows and automatic
updates.

The live translation does not appear in screenshots and recordings. Games have
to run in windowed or borderless mode.

## Goals

- Pick a target language once and use it everywhere, not only in the browser.
- Put the translation where the original text was, not in a separate window.
- Work offline by default. Text leaves the computer only if you turn on an
  online translation service.
- Stay out of the way of games: no code injection, no reading game memory.

## Roadmap

- [x] Prototypes: OCR speed, offline translation quality
- [x] Select an area and see it translated in place
- [x] Live mode for subtitles, and whole windows
- [x] Changeable shortcuts
- [ ] First release with an installer (0.1)
- [ ] Per-app profiles, glossaries, history
- [ ] Optional online engines and larger local models
- [ ] Signed installer and Microsoft Store release (1.0)

See [docs/architecture.md](docs/architecture.md) for the planned design.

## Building

You need Windows 10 (2004) or newer and the .NET SDK version from
[global.json](global.json).

```
dotnet build
dotnet test
dotnet run --project src/Glossover.App
```

To make an installer, run `tools/pack.ps1`. It ends up in `artifacts/releases`.

## License

[MIT](LICENSE)
