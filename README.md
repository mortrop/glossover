<img src="assets/icon.svg" width="64" height="64" alt="">

# Glossover

A Windows app that translates whatever text is on your screen, in any program:
browser, desktop app or game. It reads the text from the screen and draws the
translation over the original, so nothing has to be installed inside the
program you are translating.

**Status:** planning and first prototypes. There is nothing to download yet.

## Goals

- Pick a target language once and use it everywhere, not only in the browser.
- Put the translation where the original text was, not in a separate window.
- Work offline by default. Text leaves the computer only if you turn on an
  online translation service.
- Stay out of the way of games: no code injection, no reading game memory.

## Roadmap

- [ ] Prototypes: overlay over a game, OCR speed, offline translation quality
- [ ] Select an area and see it translated in place
- [ ] Live mode for subtitles, and whole windows (first release, 0.1)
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

## License

[MIT](LICENSE)
