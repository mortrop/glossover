# Changelog

## 1.4.0

New:

- **Live translations in a separate window**, for example on another monitor. Press **Window** on the
  bar. Nothing covers the game then, the original is below each translation, and you can scroll back to
  a dialogue that you have missed. On Windows, recordings show this window.
- **A shortcut on the controller.** L3 + R3 can translate the last area again or switch the live
  translation. Turn it on in the settings.
- **Export the history** to a spreadsheet or to cards for Anki.

## 1.3.0

New:

- **Glossover for Linux**, as one AppImage file for GNOME, KDE Plasma 6, COSMIC and desktops with X11.
  It does the same as on Windows, and
  [the guide](https://mortrop.github.io/glossover/start/linux/) describes the few differences.
- Japanese and Chinese **written in columns**, as in manga. The columns of a bubble are translated
  together, and the small furigana next to them are left out.
- **Several places live at the same time.** **Add** on the bar marks one more place, for example a list
  of tasks next to the dialogues. Remembered programs keep all of them.
- A new model reads Japanese. The app downloads it (21 MB) the next time you translate from Japanese.

Fixed:

- The bar of the live translation stays on the screen when the marked place is at its edge.

## 1.2.0

New:

- **Alt+Shift+W** hides the live translation and shows it again. Hold the keys to only take a look at
  the original.
- **Pin** on the bar after **Alt+Q** leaves the translation on the screen, for example a map or a list
  of tasks.
- Choose larger letters, or always light on dark or dark on light, under **Look of translations** in the
  settings.
- **Ctrl+Shift+C** after **Alt+Q** copies the original text, for example to look it up in a dictionary.
- **Report a problem** in the settings opens a form with the version and the system already filled in.

Fixed:

- Texts in crowded lists no longer become very small when only a little space is missing.
- After translating a full screen, the bar moves to the top when there is a translation under it.
- Bold subtitles on a picture no longer get a white or black box in place of the picture's colour.
- ONNX Runtime, which reads the text, no longer gives Windows events about its own use.

## 1.1.0

New:

- **Alt+Shift+Q** translates the same place again, for example the next page of a dialogue. It also
  finds a window that you have moved.
- There is a ZIP file for people who do not want to install anything. Its settings and models stay
  in the same folder, and it updates itself too.

Fixed:

- **Enter**, **Esc**, **Space** and **Ctrl+C** work right after **Alt+Q**. In 1.0.0 they could do nothing.
- Sentences translated from Japanese and Chinese have a space between them, and short exclamations
  and questions are translated better.

## 1.0.0

The first public release.

- Translate a marked place, a window or the full screen with **Alt+Q**. The translation is drawn over
  the original in its colours and size.
- Translate subtitles, dialogues and menus as they change with **Alt+W**. It can start by itself in
  the games and programs that you choose.
- Write a reply in your own language with **Alt+E** and paste its translation.
- Keep names and terms the way you want them in a glossary, or click a translation to correct it.
- Look back at the last translations in the history, which is never written to disk.
- Read about 45 languages and translate into almost 60, offline and without a graphics card.
- Detect the language of texts in Latin script and in Chinese.
- Use OpenAI, Gemini, OpenRouter or a model on your own computer instead, with your own key.
- Learn all of this in a tutorial that opens at the first start.
- Use the app in 14 languages: Chinese (simplified and traditional), English, French, German, Italian,
  Japanese, Korean, Polish, Portuguese (Brazil), Russian, Spanish, Turkish and Ukrainian.

The installer is not signed yet, so Windows may warn about an unknown publisher. Choose **More info**
and then **Run anyway**.
