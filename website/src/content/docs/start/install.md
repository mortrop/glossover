---
title: Installing
description: How to install, update and uninstall Glossover.
---

You need 64-bit Windows 10 (version 2004) or newer, and an internet connection for the
first use of each language.

:::note
Glossover is still in development. The first public release will be 1.0. Until then you
can build the installer yourself, as described below.
:::

## Build the installer

1. Install [Git](https://git-scm.com) and the .NET SDK in the version from
   [global.json](https://github.com/mortrop/glossover/blob/main/global.json).
2. Run this in PowerShell:

   ```powershell
   git clone https://github.com/mortrop/glossover
   cd glossover
   .\tools\pack.ps1
   ```

3. Open `artifacts\releases\Glossover.App-win-Setup.exe`.

Glossover is installed for your account only and appears in the Start menu.

### Windows warns about an unknown publisher

The installer is not signed yet, so Windows may show a blue warning. If you have built it
yourself, choose **More info** and then **Run anyway**.

## Update

A new version is downloaded in the background. Install it with the button in the tray
panel, or just start the app again later. Updates can be turned off in the
[settings](/glossover/guide/settings/).

## Uninstall

Uninstall Glossover in the Windows settings, like any other app. This also deletes the
downloaded models. Your settings stay in `%LocalAppData%\Glossover`, and you can delete
that folder yourself.
