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

## Live mode (planned)

```mermaid
flowchart LR
  A[Window or region] --> B[Capture frame]
  B --> C{Pixels changed?}
  C -- no --> B
  C -- yes --> D[Read text in changed areas]
  D --> E{Text settled?}
  E -- no --> B
  E -- yes --> F[Group lines into blocks]
  F --> G{In translation memory?}
  G -- yes --> I[Draw overlay]
  G -- no --> H[Translate]
  H --> I
```

Reading a dense 1440p screen takes hundreds of milliseconds, while a subtitle
strip takes a few dozen at most. So the app reads only the areas that changed,
and always works on the newest frame. Results that arrive for an older version
of a region are dropped.

## Projects

| Project | Contents |
|---|---|
| `Glossover.Core` | Pipeline, text blocks, phrase book, cache, colours and font sizes. No Windows APIs. |
| `Glossover.Engines` | OCR and translation engines, model downloads |
| `Glossover.Windows` | Screen capture, hotkeys, window placement |
| `Glossover.App` | WPF tray app, selection and overlay |

`Core` takes images as input, so the whole pipeline can be tested on saved
screenshots without a display.

## Main choices

**Capture: GDI for a single picture, Windows.Graphics.Capture for live mode
(planned).** In live mode the overlay is a separate window, so it never appears in the captured image and the app cannot
end up translating its own output.

**Overlay: an ordinary topmost window.** Nothing is injected
into other programs. The cost is that it cannot appear over games running in
exclusive fullscreen, which need to be switched to borderless mode.

**OCR: PP-OCRv6 through ONNX Runtime, on the processor.** The two smallest
models take 6 MB and read a dense 1080p screen in about 0.25 s. Lines are read
in parallel. Text on a screen is level, so plain rectangles replace the usual
rotated boxes, and no image library is needed.

**Translation: Firefox Translations models on the Bergamot engine.** They run
offline on an ordinary CPU and need 30 to 70 MB per direction. Pairs without a
direct model go through English, which costs some quality for pairs such as Japanese to Polish.
Other engines can be added behind the same interface.

## Privacy

- Frames stay in memory and are never written to disk or sent anywhere.
- Online engines are off by default. When enabled, they receive text only.
- The app keeps no logs. Translations are remembered in memory only.
- Downloaded models are checked against known SHA-256 hashes before loading.
