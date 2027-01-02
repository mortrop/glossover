---
title: When something does not work
description: The translation does not appear over a game, the picture is black or words are read wrong? Common problems and how to solve them.
head:
  - tag: title
    content: Screen translation does not work over a game | Glossover
---

## The shortcut does nothing

Another program may be using it. The panel then
says that the shortcut is in use. Choose another one in the settings.

## Nothing appears over a game

Switch the game from full screen to borderless
or windowed mode. In exclusive full screen Windows does not let other programs
draw over a game.

## The picture is black

Some games in exclusive full screen cannot be captured. Switch the game to borderless
or windowed mode. Films protected from copying, for example in streaming services, are always black.

## No text to translate here

Check that the language in the panel matches the
text on the screen. Numbers, links and single letters are left alone. Vertical
text cannot be read yet.

## Words are read wrong

Turn on **More accurate** in the settings, or make the
text larger. Handwriting and heavily decorated fonts are the hardest.

## The translation is wrong

The offline models know nothing about the game or
the film, so names, jokes and single words can come out strange. Marking whole
sentences instead of single lines helps. Names and words that come back often can
be added to the [glossary](/glossover/guide/glossary/). A language model can be used
instead in [online translation](/glossover/guide/online/).

## Live translation is slow

Mark a smaller place, and turn off **More
accurate**. Text is translated only when it stops changing, so dialogues that
appear letter by letter are translated when they are complete.

## There is no speaker button

Your system has no voice for the language of the original. Add one and open Glossover again.

- **Windows:** open **Time & language** and **Speech** in the settings of Windows, and press
  **Add voices**.
- **Linux:** install `speech-dispatcher` and its eSpeak NG module. Many desktops already have both.
  eSpeak cannot read Japanese and Hebrew well enough, so the button is hidden for them. For Japanese, add the
  Open JTalk module.

## No connection

The models for a new pair of languages could not be
downloaded. Languages that you have used before still work.
Glossover tries again when the connection is back.

## The disk is full

A new pair of languages needs up to 150 MB. Free some space on the disk with Windows, and start the
translation again.

## Glossover has closed by itself

It leaves a short note in `%LocalAppData%\Glossover\error.txt`: the version and the place in the
program where it happened, without any text from your screen. If you use the ZIP file, the note is in
the `Data` folder next to the app. Please attach it to a report.

## Windows warns about an unknown publisher

Glossover is not signed yet. If
you have built it yourself, or downloaded it from this repository, choose **More
info** and **Run anyway**.

## Something else

Press **Report a problem** in the settings, or
[report it on GitHub](https://github.com/mortrop/glossover/issues/new/choose) yourself. A screenshot
and the steps to repeat it help the most.
