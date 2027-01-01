---
title: Linux
description: Glossover for Linux translates games, films and apps on the screen. One AppImage file for GNOME, KDE Plasma and COSMIC, without an account.
head:
  - tag: title
    content: Screen translator for Linux (GNOME, KDE, COSMIC) | Glossover
---

The Linux version is new. It works on **GNOME**, **KDE Plasma 6** and **COSMIC**, and on desktops
that still use X11, such as Xfce, Cinnamon or MATE. Other Wayland desktops, such as Sway or Hyprland, are not
supported yet.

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

Wayland does not let programs listen to the keyboard, so the shortcuts are added to those of your
desktop. Turn on **Add shortcuts to GNOME**, **KDE Plasma** or **COSMIC** in the tutorial or in the
settings. You will also see them in the settings of the desktop, under **Keyboard**. On X11 there is
nothing to turn on, and the shortcuts work while Glossover is running.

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

## GNOME

- **Permission.** At the first translation GNOME asks if an app may share your screen. This is
  Glossover. Mark all your monitors, leave **Remember this selection** on and choose **Share**. GNOME
  does not ask again until you connect another monitor. The picture stays on your computer, and it is
  taken only when you translate.
- **Live translation** works in games and in programs that use X11, which is most games, also those
  from Steam. GNOME does not say where the windows of other programs are, so translate a place in
  them with **Alt+Q**.
- **No icon.** GNOME shows icons of running apps only with an extension, such as AppIndicator, which
  Ubuntu already has. Without it, open Glossover once more from the app menu to see its panel.

## Desktops with X11

Glossover looks best with compositing turned on in the settings of the window manager. It also works
without it, but its frames and buttons are not transparent then.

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
