---
title: Privacy
description: What the screen translator Glossover stores and when it goes online. No account, no ads and no tracking.
---

- Pictures of the screen are kept in memory only. They are never saved or sent.
- Recognition and translation run on your computer. The translated text is not
  written to disk.
- [Online translation](/glossover/guide/online/) is off until you turn it on. Then the text
  found on the screen is sent to the service that you have chosen, straight from your computer.
  The key is encrypted by Windows for your account. On Linux it is encrypted with a second key, kept
  in a file that only you can read.
- Settings, glossaries and the list of remembered apps are kept only on your computer, in
  `%LocalAppData%\Glossover`, in `Data` next to the app if you use the ZIP file, or in
  `~/.local/share/Glossover` on Linux.
- On GNOME, the same folder has a code by which GNOME remembers that you let Glossover see the screen. To
  take the permission back, delete the file `screen-permission`.
- If the app closes because of an error, it leaves a note in `error.txt` in the same folder: the
  version, the time and the place in the program. There is no text from the screen in it, and it is
  never sent.
- Otherwise the app goes online for two things: to download models from the servers of
  Mozilla (`storage.googleapis.com`), ModelScope (`modelscope.cn`) and, for Japanese, Hugging Face
  (`huggingface.co`), and to look for updates on GitHub. These servers see your IP address, as with any download.
  They do not get any text from your screen.
- Updates can be turned off in the settings.
- There is no telemetry, advertising or account.
