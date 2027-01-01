---
title: Linux
description: Glossover for Linux translates games, films and apps on the screen. One AppImage file for the COSMIC desktop, without an account.
head:
  - tag: title
    content: Screen translator for Linux (COSMIC, Wayland) | Glossover
---

The Linux version is new and works on the **COSMIC** desktop for now, for example on Pop!_OS or
Fedora COSMIC. GNOME and KDE Plasma are next.

You need a 64-bit computer (x86-64) and a system not older than Ubuntu 24.04, Debian 13 or
Fedora 39.

## Install

1. [Download the AppImage](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App.AppImage).
2. Put it where it can stay, for example in `~/Applications`.
3. Allow it to run: in the properties of the file, or with
   `chmod +x ~/Applications/Glossover.App.AppImage`.
4. Open it.

Nothing else has to be installed. The [tutorial](/glossover/start/first-steps/) that opens at the
first start can also add the shortcuts, an entry in the app menu and starting at login. All three
are off until you turn them on, and you can change them later in the **Settings**.

## Shortcuts

Wayland does not let programs listen to the keyboard, so the shortcuts are added to those of
COSMIC. Turn on **Add shortcuts to COSMIC** in the tutorial or in the settings. You will also see
them in the settings of COSMIC, under **Keyboard**.

Every shortcut runs a command, which you can also use in scripts or for a button of a mouse:

| Command | What it does |
|---|---|
| `area` | Translates a place once |
| `again` | Translates the same place again |
| `live` | Starts or stops the live translation |
| `original` | Shows the original during the live translation |
| `reply` | Opens the window for a reply |
| `panel` | Opens the panel |
| `quit` | Closes Glossover |

For example: `~/Applications/Glossover.App.AppImage area`

## What is different from Windows

- Live translation follows one window. When you mark a place, it belongs to the window under it,
  so it does not work on an empty desktop.
- Games can run on the full screen, in a window or without borders.
- If you do not see the icon in the panel, open the app once more. The panel of Glossover opens.
- If the app closes by itself, the note about the error is in `~/.local/share/Glossover/error.txt`.

## Update

A new version is downloaded in the background and replaces the AppImage. Install it with the
button in the panel, or just start the app again later. The file has to be in a folder where you can
write.

If you move the file, open it once from the new place and turn on the entry in the app menu and
starting at login again. The shortcuts are corrected by themselves.

## Uninstall

1. In the settings of Glossover, turn off the shortcuts, the entry in the app menu and starting at
   login.
2. Close Glossover and delete the AppImage.
3. Delete `~/.local/share/Glossover`, where the settings and the downloaded models are, and
   `/var/tmp/velopack/Glossover.App` with downloaded updates.
