# User guide

- [First start](#first-start)
- [Translating a place once](#translating-a-place-once)
- [Translating live](#translating-live)
- [Glossary](#glossary)
- [Writing a reply](#writing-a-reply)
- [History](#history)
- [Settings](#settings)
- [Languages](#languages)
- [When something does not work](#when-something-does-not-work)
- [Privacy](#privacy)
- [Updating and uninstalling](#updating-and-uninstalling)

## First start

Glossover has no main window. It lives in the tray, next to the clock. If you
cannot see its icon, click the arrow that shows hidden icons. Starting the app
again from the Start menu also opens its panel.

Choose the language you read **from** and the language you want it translated
**to**. The models for the pair are downloaded once and work offline after that.
Pairs without English go through it, so they need two models and take up to
150 MB.

The panel shows **Ready** when you can start.

## Translating a place once

Press **Alt+Q**. The screen freezes, and you can:

- drag over the text,
- click a window to translate all of it,
- press **Enter** or the full screen button to translate the whole monitor.

![A translated part of the screen with a small toolbar under it](../assets/area.png)

| Key | Button | What it does |
|---|---|---|
| Hold **Space** | Original | Shows the original text |
| **Ctrl+C** | Copy | Copies the translation |
| | Live | Keeps translating this place live |
| **Esc** | Close | Closes the translation |

To correct a translation, click it, write your own and press **Enter**. It goes to
the [glossary](#glossary), so the same text will be translated your way next time.

## Translating live

Press **Alt+W** and mark a place in the same way. The translation appears over
the original and follows it when it changes.

- For **subtitles**, mark the whole strip where they appear, with some space for
  longer lines.
- For a **game**, click its window or choose the full screen. The game has to run
  in windowed or borderless mode.
- A **window** is followed when you move it, and the translation hides while
  another window covers it.

A small bar at the top of the screen shows the original or stops the translation.
You can drag it out of the way. **Alt+W** stops the translation as well. Clicks go
through the translation to the program under it.

### Remembering an app

Press **Remember** on the bar, and the live translation will start by itself
whenever you open or switch to this app. Glossover remembers the languages and the
part of the window, so a Japanese game and an English one can both be ready.

- **Alt+W** turns the translation off and on again in the same place. After you
  turn it off, it stays off until you turn it on or open the app again.
- To choose another place, press **Alt+Q**, mark it and press **Live**.
- To change the languages of the app, open the tray panel while the translation is
  on.
- To forget the app, press **Remembered** on the bar or remove it in the settings.

The button is missing for folders and some apps from the Microsoft Store, because
Windows shows many of them as one program.

### Good to know

A smaller place is translated faster and uses less of the processor. The overlay
is hidden from screenshots, recordings and screen sharing.

## Glossary

Open it from the tray panel to choose your own translations of names and words.
They are used in whole sentences too, and the ending is often adjusted to the
sentence: with the entry *Shrine → Kapliczka*, "Go to the Shrine" becomes "Idź do
Kapliczki".

- To keep a name in the original, enter the same text twice, for example *Hollow
  Knight → Hollow Knight*.
- Letter case does not matter, except for abbreviations such as *US*.
- Other forms of a word, such as the plural, need their own entries.
- Every pair of languages has its own glossary.

**Import** and **Export** use CSV files, which open in Excel and other
spreadsheets: the original in the first column and the translation in the second.
Imported entries are added to the ones you have.

## Writing a reply

Press **Alt+E** to answer someone in a game or a chat. Write in your own language,
the one you translate **to**. The translation appears while you write. **Enter**
copies it and closes the window, so you can paste it with **Ctrl+V**. **Esc**
closes the window without copying.

The first time, the app downloads a model for the opposite direction, usually 30 to
70 MB. Entries of your glossary work here too.

## History

**History** in the tray panel lists the last 500 translations, from the newest.
Use it to go back to a dialogue that disappeared too fast, to search and to copy.

The history is kept in memory only. It is gone when you quit the app, and **Clear**
empties it at any time.

## Settings

Open them from the tray panel.

![The settings window and the tray panel](../assets/settings.png)

- **Shortcuts.** Click a shortcut and press the new keys. **Delete** removes it
  and **Esc** keeps the old one. A shortcut that belongs to Windows or to another
  program cannot be used.
- **More accurate.** A larger model for text recognition. It copes better with
  decorative fonts, but takes about three times longer. It applies to languages in
  Latin script and to simplified Chinese.
- **Remembered apps.** Apps in which the live translation starts by itself. The
  list appears after you remember the first one.
- **App language.** English or Polish.
- **Start with Windows.** The app starts quietly in the tray.
- **Automatic updates.** Looks for a new version once a day.

## Languages

Glossover can translate **from** these languages:

| Script | Languages |
|---|---|
| Latin | Afrikaans, Albanian, Basque, Catalan, Croatian, Czech, Danish, Dutch, English, Estonian, Filipino, Finnish, French, Galician, German, Hungarian, Icelandic, Indonesian, Italian, Latvian, Lithuanian, Malay, Norwegian, Polish, Portuguese, Romanian, Slovak, Slovenian, Spanish, Swedish, Turkish |
| Cyrillic | Belarusian, Bulgarian, Russian, Ukrainian |
| East Asian | Chinese (simplified and traditional), Japanese, Korean |
| Other | Greek, Hindi, Marathi, Tamil, Telugu, Thai |

It can translate **to** all of them and also to Arabic, Azerbaijani, Bengali,
Bosnian, Gujarati, Hebrew, Kannada, Malayalam, Persian, Serbian, Urdu, Uyghur and
Vietnamese.

Croatian, Serbian and Bosnian share one entry in the list of source languages,
Srpskohrvatski. It reads Latin script only.

Translations from or to English are the best. Other pairs go through English,
which can lose details such as the gender or the level of politeness.

## When something does not work

**The shortcut does nothing.** Another program may be using it. The panel then
says that the shortcut is in use. Choose another one in the settings.

**Nothing appears over a game.** Switch the game from full screen to borderless
or windowed mode. In exclusive full screen Windows does not let other programs
draw over a game.

**"No text to translate here".** Check that the language in the panel matches the
text on the screen. Numbers, links and single letters are left alone. Vertical
text cannot be read yet.

**Words are read wrong.** Turn on **More accurate** in the settings, or make the
text larger. Handwriting and heavily decorated fonts are the hardest.

**The translation is wrong.** The offline models know nothing about the game or
the film, so names, jokes and single words can come out strange. Marking whole
sentences instead of single lines helps. Names and words that come back often can
be added to the [glossary](#glossary).

**Live translation is slow.** Mark a smaller place, and turn off **More
accurate**. Text is translated only when it stops changing, so dialogues that
appear letter by letter are translated when they are complete.

**"No connection".** The models for a new pair of languages could not be
downloaded. Languages that you have used before still work.

**Windows warns about an unknown publisher.** The installer is not signed yet. If
you have built it yourself, or downloaded it from this repository, choose **More
info** and **Run anyway**.

## Privacy

- Pictures of the screen are kept in memory only. They are never saved or sent.
- Recognition and translation run on your computer. The translated text is not
  written to disk.
- Settings, glossaries and the list of remembered apps are kept only on your computer, in
  `%LocalAppData%\Glossover`.
- The app goes online for two things: to download models from the servers of
  Mozilla (`storage.googleapis.com`) and ModelScope (`modelscope.cn`), and to look
  for updates on GitHub. These servers see your IP address, as with any download.
  They do not get any text from your screen.
- Updates can be turned off in the settings.
- There is no telemetry, advertising or account.

## Updating and uninstalling

A new version is downloaded in the background. Install it with the button in the
tray panel, or just start the app again later.

Uninstall Glossover in the Windows settings, like any other app. This also deletes
the downloaded models. Your settings stay in `%LocalAppData%\Glossover`, and you
can delete that folder yourself.
