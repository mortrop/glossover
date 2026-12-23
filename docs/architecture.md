# Architecture

This describes the planned design. It will change as the prototypes show what
works. Nothing here is implemented yet.

## Pipeline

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
| `Translator.Core` | Pipeline, text blocks, translation memory, glossaries, profiles. No Windows APIs. |
| `Translator.Engines` | OCR and translation engines, model downloads |
| `Translator.Windows` | Screen capture, overlay window, hotkeys, DPI |
| `Translator.App` | WPF tray app and settings |

`Core` takes images as input, so the whole pipeline can be tested on saved
screenshots without a display.

## Main choices

**Capture: Windows.Graphics.Capture, one window at a time.** The overlay is a
separate window, so it never appears in the captured image and the app cannot
end up translating its own output.

**Overlay: a transparent, click-through, topmost window.** Nothing is injected
into other programs. The cost is that it cannot appear over games running in
exclusive fullscreen, which need to be switched to borderless mode.

**OCR: PP-OCRv6 through ONNX.** One small model covers Latin scripts, Chinese
and Japanese. Korean and Cyrillic use separate models. The OCR built into
Windows is the fallback.

**Translation: Firefox Translations models on the Bergamot engine.** They run
offline on an ordinary CPU and need about 25 MB per direction. Every pair goes
through English, which costs some quality for pairs such as Japanese to Polish.
Other engines can be added behind the same interface.

## Privacy

- Frames stay in memory and are never written to disk or sent anywhere.
- Online engines are off by default. When enabled, they receive text only.
- Logs contain timings and error codes, not text from the screen.
- Downloaded models are checked against known SHA-256 hashes before loading.
