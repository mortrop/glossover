# Contributing

## Building

You need Windows 10 (2004) or newer and the .NET SDK version from
[global.json](global.json).

```
dotnet build
dotnet test
dotnet run --project src/Glossover.App
```

Some tests use the real models and download them on the first run. They are kept
in the temporary folder, or in the one that `GLOSSOVER_MODELS` points to.

`tools/pack.ps1` builds the installer into `artifacts/releases`.

## Where things are

The [architecture](docs/architecture.md) page describes the projects and the
reasons behind the main choices. Code that does not need Windows belongs in
`Glossover.Core`, where it can be tested without a display.

## Website

The user guide is in `website`, made with [Starlight](https://starlight.astro.build).
It needs Node.js 24.

```
cd website
npm ci
npm run dev
```

Every page has an English version in `src/content/docs` and a Polish one with the same
name in `src/content/docs/pl`. The site is published after a change reaches `main`.

## Pull requests

- Keep a pull request to one change, and add a test when the behaviour changes.
- Run `dotnet format` first. The build treats warnings as errors.
- Start the title with `feat:`, `fix:`, `perf:`, `docs:`, `test:`, `ci:` or
  `chore:`. It becomes the commit message on `main`.
- Texts in the interface need an English and a Polish version, both in
  `Strings.cs`.
- For a larger change, open an issue first, so that nobody works in vain.
