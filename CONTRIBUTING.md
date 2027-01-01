# Contributing

## Building

You need Windows 10 (2004) or newer, or Linux, and the .NET SDK version from
[global.json](global.json).

On Windows:

```
dotnet build
dotnet test
dotnet run --project src/Glossover.App
```

On Linux:

```
dotnet test --project tests/Glossover.Linux.Tests
dotnet run --project src/Glossover.Linux.App
```

To check on Linux that the Windows projects still build, use
`dotnet build -p:EnableWindowsTargeting=true`.

Some tests use the real models and download them on the first run. They are kept
in the temporary folder, or in the one that `GLOSSOVER_MODELS` points to.

`tools/pack.ps1` builds the installer and the ZIP file into `artifacts/releases`. On Linux
`tools/pack-linux.sh` builds the AppImage there. It needs `squashfs-tools`, and `clang` or `gcc`.

## Where things are

The [architecture](docs/architecture.md) page describes the projects and the
reasons behind the main choices. Code that needs neither Windows nor Linux
belongs in `Glossover.Core`, where it can be tested without a display.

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
- Texts in the interface are in `src/Glossover.Services/Languages`, one file for each
  language. See below.
- For a larger change, open an issue first, so that nobody works in vain.

## Versions

The number says what to expect from an update:

| Version | What it brings |
|---|---|
| **2**.0.0 | A big change in what the app does or how it is used |
| 1.**2**.0 | New features, together with the fixes made so far |
| 1.1.**1** | Only fixes |

A release is a tag such as `v1.1.0`. Its version is in `Directory.Build.props`, and
`CHANGELOG.md` lists what is new and what is fixed, in words that mean something to users.

## Translating the app

Every file in `src/Glossover.Services/Languages` holds the texts in one language, for example
`de.json`. English and Polish are kept by the author. The other languages have not been
checked by native speakers yet, so corrections are very welcome.

- **To correct a text**, change it in the file and open a pull request. An issue is fine
  too.
- **To add a language**, copy `en.json`, name it after the
  [code of the language](https://learn.microsoft.com/globalization/locale/standard-locale-names)
  and translate the texts on the right. The app finds the file by itself.
- Keep `{0}` where it is needed. The app puts a name or a number there.
- **A new text** needs a member in `Strings.cs` and an entry in every file. A test checks
  that nothing is missing.
