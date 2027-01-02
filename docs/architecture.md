# Architecture

## Translating a selected area

```mermaid
flowchart LR
  A[Alt+Q] --> B[Picture of the monitor]
  B --> C[User marks an area]
  C --> D[Find and read lines]
  D --> E[Group lines into blocks]
  E --> F[Phrase book, cache, model]
  F --> G[Draw over the picture]
```

The app shows a frozen picture of the monitor and draws on it. This way the
text cannot change or disappear while the user is selecting, and the app never
captures its own window. Models are loaded when the key is pressed, so they are
usually ready before the selection is, and freed after two idle minutes.

The meaning of a word comes from the translation model, not from a dictionary. The
free dictionaries have few words and no inflected forms, and each pair of languages
would need its own. The model puts a tag around the same words in the translation,
which also shows the meaning that fits the sentence. ICU, a part of both systems,
finds words in languages without spaces.

The original is read aloud by the voices of the system: SAPI on Windows and Speech
Dispatcher on Linux. Good voices of our own would add tens of megabytes for every language.

## Live mode

```mermaid
flowchart LR
  A[Capture the place] --> B{Pixels changed?}
  B -- no --> A
  B -- yes --> C[Move or hide translations]
  C --> A
  C -. in the background .-> D[Read the changed parts]
  D --> E{Letters still there?}
  E -- yes --> F[Translate a few texts at a time]
  F --> A
```

- Reading and translating run in the background. Meanwhile the app still takes
  pictures and moves every translation with its text.
- Only the changed parts are read, without the texts whose letters all look the
  same as before. The app rests between readings in proportion to how long the
  last one took.
- When most of the screen moves, as in a game, the app looks for text in a
  picture of half the size. That takes a fifth of the processor time and misses
  only small letters over a busy background. Those are read when the picture
  stops, or every five seconds.
- Behind subtitles the picture changes all the time, so the app compares just
  the pixels in the colour of the letters.
- The app remembers the places of about 240 points of the letters of each text.
  When they are gone, it looks for the same points up to 160 pixels around, and
  first where other texts have moved. This finds names over the heads of
  characters and scrolled pages without reading them again.
- A translation on the screen does not change while its letters are there. Over a
  moving picture each reading can give a slightly different text, so another one
  has to repeat before it is shown. Sizes, colours and places are not worked out
  again when only something nearby has changed.
- A text is translated when its letters are still there after 0.1 s and no new
  ones have appeared next to them. This skips fades and dialogues that appear
  letter by letter.
- Text on one colour is covered with that colour. Text over a picture gets a
  dark plate.
- Windows leaves the overlay out of screen captures, so the app never reads its
  own translations.

## Remembered apps

Windows tells the app when another window comes to the front. If its program is
remembered, live translation starts there. A program is recognised by its full
path, because many games have a file called `Game.exe`. The place is kept as
fractions of the window, so it survives a change of resolution.

## Projects

| Project | Contents |
|---|---|
| `Glossover.Core` | Pipeline, text blocks, phrase book, cache, colours and font sizes. No system APIs. |
| `Glossover.Engines` | OCR and translation engines, model downloads |
| `Glossover.Services` | Settings, languages of the app, glossaries, remembered apps and updates, the same on both systems |
| `Glossover.Windows` | Screen capture, hotkeys, window placement, voices |
| `Glossover.App` | WPF tray app, selection, overlay and settings |
| `Glossover.Linux` | Capture on each kind of desktop, X11 windows, shortcuts of the desktop, voices, commands from outside |
| `Glossover.Linux.App` | The same app for Linux, made with Avalonia |
| `Glossover.Linux.Launcher` | The small program that starts first and passes commands on |

`Core` takes images as input, so the whole pipeline can be tested on saved
screenshots without a display.

## Linux

Wayland keeps programs apart, so the app does some things in another way than on Windows. Every
kind of desktop has its own ways, which are behind `IDesktop`.

| Desktop | Pictures of monitors | Pictures of windows | Shortcuts |
|---|---|---|---|
| COSMIC | `ext-image-copy-capture` | the same protocol | its settings file |
| KDE Plasma | `ScreenShot2` of KWin | `ScreenShot2` of KWin | `kglobalaccel` |
| GNOME | ScreenCast portal and PipeWire | XComposite, only X11 windows | custom shortcuts in GSettings |
| X11 | the root window | XComposite | `XGrabKey` in the app |

- **Pictures of windows** do not contain what lies over them, so live translation follows a window
  and never reads its own output.
- **Permissions.** GNOME asks the user once and gives a code that opens the next session without a
  question. A session lasts for one picture, so the sign of screen sharing does not stay on. KWin before
  6.8 trusts only programs with an entry in the app menu that names the interfaces, so the app writes a
  hidden one at the start and removes it at the end.
- **Windows on GNOME.** Mutter does not tell where native Wayland windows are. Live translation
  therefore works only for X11 windows there, and hides while a native one is in use.
- **Overlays are X11 windows**, shown through XWayland. Wayland does not let a program choose the place
  of its window or lay it over a full screen. X11 windows that no window manager controls can do both.
  Without a compositor on X11, the live overlay is cut out to the places of its translations.
- **Keys.** An overlay takes the focus of X11 and gives it back when it closes. Over a native Wayland
  window of COSMIC or KDE Plasma the app first has to get the keys from the compositor, with an invisible
  surface of the layer shell. It passes them on to the overlay. GNOME does this by itself.
- **Shortcuts** are entries in the settings of the desktop that run the app with a command such as
  `area`. They are added only when the user agrees. The launcher sends the command to
  the running app through a socket. It is compiled ahead of time, so this takes about 0.03 s.
- **Language detection** uses CLD3, because the service of Windows is not there.

## Main choices

**Capture on Windows: GDI.** It is simple and takes a few milliseconds for a subtitle strip.
In live mode the overlay is excluded from captures, so the app cannot end up
translating its own output.

**Overlay: an ordinary topmost window.** Nothing is injected into other
programs. The cost is that it cannot appear over games running in exclusive
fullscreen, which need to be switched to borderless mode on Windows.

**OCR: PP-OCRv6 through ONNX Runtime, on the processor.** The two smallest
models take 6 MB and read a dense 1080p screen in about 0.25 s. Lines are read
in parallel. Text on a screen is level, so plain rectangles replace the usual
rotated boxes, and no image library is needed. A larger recognition model can be
turned on in the settings. It is about three times slower. Cyrillic, Greek, Korean, Thai
and some Indian scripts have models of their own, chosen by the source language.
The model for Arabic and Persian gives letters in the order in which they are seen, from the left,
and leaves out many numbers and Latin words inside a sentence. So the order is restored afterwards, and
suspicious gaps in a line are read once more on their own.
Japanese has a model trained further on manga. It reads rows as well as the ordinary one (0.2% wrong
characters in our test), and columns much better (0.3% instead of 4.4%). Columns are turned to the left
before reading, then joined from the right into speech bubbles.
Languages that no model reads well, such as Urdu or Hebrew, are not offered.

**Translation: Firefox Translations models on the Bergamot engine.** They run
offline on an ordinary CPU and need 30 to 70 MB per direction. Pairs without a
direct model go through English, which costs some quality for pairs such as Japanese to Polish.
Other engines can be added behind the same interface.

**Online translation: the chat format of OpenAI.** Most services and programs that run
models on the user's own computer understand it, so one engine covers them all. The texts go
as a numbered JSON object, which even small models return complete, and a text that
is missing is asked for again. Thinking is turned off, because it makes a translation of one
subtitle take seconds. The last four short exchanges are sent along with a new text, because
the gender of the speaker decides about many endings. When the service fails, the offline models translate and the
service is tried again after half a minute.
The same service explains idioms, but only when the user asks. The offline models can only translate.

**Language detection on Windows: its own service.** It answers in a fraction of a millisecond and adds nothing
to the size of the app. It needs a sentence, so shorter texts keep the last language, and similar
languages do not replace each other. The recognition model has to be chosen
before anything is read, which limits detection to languages that share one model.

**Glossary: own words inside the source text.** The engine has a dictionary, but it
replaces words by alignment, which leaves remains of longer names. The models copy
words that they do not know and often inflect them correctly, so the translation
chosen by the user is put into the source sentence. If it is missing in the result,
the sentence is translated again with a code such as `X7` in its place, which the
models leave alone.

**Installing and updating: Velopack.** It installs for one user, without
administrator rights. The app comes with its own copy of .NET and of the Visual C++
libraries. The same package is also a ZIP file that needs no installing. Once a day the
app looks for a new release on GitHub and downloads only the differences. The update is
installed from the tray panel or at the next start. Settings and models are kept outside
of the install folder.
Uninstalling removes downloaded models from the default folder and keeps settings.
A copy from the ZIP file has them in `Data`, next to the folder that updates replace.
On Linux the app is one AppImage file, which an update replaces as a whole.

## Releasing

1. Set the version in `Directory.Build.props`, describe it in `CHANGELOG.md` and merge both.
2. Push a tag with the same version, for example `v1.0.0`.
3. The release workflow runs the tests, builds the installer, the ZIP file and the AppImage and prepares a draft
   release with the description from the changelog. Try them and publish the draft.

## Privacy

- Frames stay in memory and are never written to disk or sent anywhere.
- The app connects to the internet to download models and to look for updates,
  which can be turned off.
- Online translation is off by default. When enabled, the service receives text only, over
  https. Keys are encrypted, on Windows by the system, and tied to the address of the service, so a changed
  address never gets the key of another one.
- The app keeps no logs. Translations are remembered in memory only. An error that closes the app
  leaves `error.txt` with the version and the stack trace, without messages, which could contain a path.
- Downloaded models are checked against known SHA-256 hashes before loading.
