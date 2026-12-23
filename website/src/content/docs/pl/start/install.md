---
title: Instalacja
description: Jak zainstalować, zaktualizować i odinstalować Glossover.
---

Potrzebujesz 64-bitowego Windows 10 (wersja 2004) lub nowszego. Internet jest potrzebny
tylko przy pierwszym użyciu każdego języka.

:::note
Glossover jest jeszcze w budowie. Pierwszym publicznym wydaniem będzie 1.0. Do tego czasu
możesz zbudować instalator samodzielnie, tak jak niżej.
:::

## Zbuduj instalator

1. Zainstaluj [Git](https://git-scm.com) i .NET SDK w wersji podanej w pliku
   [global.json](https://github.com/mortrop/glossover/blob/main/global.json).
2. Uruchom w PowerShellu:

   ```powershell
   git clone https://github.com/mortrop/glossover
   cd glossover
   .\tools\pack.ps1
   ```

3. Otwórz `artifacts\releases\Glossover.App-win-Setup.exe`.

Glossover zainstaluje się tylko na Twoim koncie i pojawi się w menu Start.

### Windows ostrzega o nieznanym wydawcy

Instalator nie ma jeszcze podpisu, więc Windows może pokazać niebieskie ostrzeżenie. Jeśli
to Twój własny plik, wybierz **Więcej informacji**, a potem **Uruchom mimo to**.

## Aktualizacja

Nowa wersja pobiera się w tle. Zainstalujesz ją przyciskiem w panelu przy zegarze albo po
prostu przy następnym uruchomieniu. Aktualizacje można wyłączyć w
[ustawieniach](/glossover/pl/guide/settings/).

## Odinstalowanie

Odinstaluj Glossover w ustawieniach Windows, jak każdy inny program. Usunie to też pobrane
modele. Twoje ustawienia zostaną w folderze `%LocalAppData%\Glossover`, który możesz
skasować samodzielnie.
