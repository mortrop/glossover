---
title: Linux
description: Glossover na Linuksa tłumaczy gry, filmy i programy na ekranie. Jeden plik AppImage dla GNOME, KDE Plasma i COSMIC, bez konta.
head:
  - tag: title
    content: Tłumacz ekranu na Linuksa (GNOME, KDE, COSMIC) | Glossover
---

Wersja na Linuksa jest nowa. Działa w **GNOME**, **KDE Plasma 6** i **COSMIC** oraz na pulpitach,
które nadal używają X11, na przykład Xfce, Cinnamon albo MATE. Inne pulpity z Waylandem, takie jak
Sway i Hyprland, nie są jeszcze obsługiwane.

Potrzebujesz 64-bitowego komputera (x86-64) i systemu nie starszego niż Ubuntu 24.04, Debian 13
albo Fedora 39.

## Instalacja

1. [Pobierz plik AppImage](https://github.com/mortrop/glossover/releases/latest/download/Glossover.App.AppImage).
2. Przenieś go tam, gdzie może zostać, na przykład do `~/Applications`.
3. Pozwól go uruchamiać: we właściwościach pliku albo poleceniem
   `chmod +x ~/Applications/Glossover.App.AppImage`.
4. Otwórz go.

Nic więcej nie trzeba instalować. [Samouczek](/glossover/pl/start/first-steps/), który otwiera się
za pierwszym razem, może też dodać skróty klawiszowe, pozycję w menu aplikacji i uruchamianie po
zalogowaniu. Wszystkie trzy są wyłączone, dopóki ich nie włączysz, i zmienisz je później w
**Ustawieniach**.

## Skróty klawiszowe

Wayland nie pozwala programom nasłuchiwać klawiatury, dlatego skróty trafiają do skrótów pulpitu.
Włącz **Dodaj skróty do GNOME**, **KDE Plasma** albo **COSMIC** w samouczku lub w ustawieniach.
Zobaczysz je też w ustawieniach pulpitu, w sekcji **Klawiatura**. Na pulpitach z X11 nie trzeba nic
włączać, a skróty działają, dopóki Glossover jest uruchomiony.

Każdy skrót uruchamia polecenie, którego możesz też użyć w skrypcie albo pod przyciskiem myszy:

| Polecenie | Co robi |
|---|---|
| `area` | Tłumaczy fragment ekranu |
| `again` | Tłumaczy ten sam fragment jeszcze raz |
| `live` | Włącza lub wyłącza tłumaczenie na żywo |
| `original` | Pokazuje oryginał w czasie tłumaczenia na żywo |
| `reply` | Otwiera okno odpowiedzi |
| `panel` | Otwiera panel |
| `quit` | Zamyka Glossover |

Na przykład: `~/Applications/Glossover.App.AppImage area`

## GNOME

- **Zgoda.** Przy pierwszym tłumaczeniu GNOME pyta, czy program może udostępniać ekran. Chodzi o
  Glossovera. Zaznacz wszystkie monitory, zostaw włączone zapamiętanie wyboru i potwierdź. GNOME nie
  zapyta drugi raz, chyba że podłączysz kolejny monitor. Obraz zostaje na Twoim komputerze i jest
  pobierany tylko wtedy, gdy tłumaczysz.
- **Tłumaczenie na żywo** działa w grach i programach, które używają X11, czyli w większości gier,
  także tych ze Steama. GNOME nie podaje, gdzie są okna pozostałych programów, więc w nich tłumacz
  fragment skrótem **Alt+Q**.
- **Brak ikony.** GNOME pokazuje ikony działających programów tylko z rozszerzeniem, na przykład
  AppIndicator, które Ubuntu ma od razu. Bez niego otwórz Glossovera jeszcze raz z menu aplikacji, a
  pokaże się panel.

## Pulpity z X11

Glossover wygląda najlepiej z kompozycją włączoną w ustawieniach menedżera okien. Bez niej też
działa, ale jego ramki i przyciski nie są przezroczyste.

## Co działa inaczej niż w Windows

- Tłumaczenie na żywo podąża za jednym oknem. Zaznaczone miejsce należy do okna, które jest pod
  nim, więc na pustym pulpicie nie zadziała.
- Gra może działać na pełnym ekranie, w oknie albo bez ramki.
- Jeśli nie widać ikony na panelu, otwórz program jeszcze raz. Pokaże się wtedy panel Glossovera.
- Jeśli program sam się zamknie, notatka o błędzie jest w `~/.local/share/Glossover/error.txt`.

## Aktualizacja

Nowa wersja pobiera się w tle i zastępuje plik AppImage. Zainstalujesz ją przyciskiem w panelu albo
po prostu przy następnym uruchomieniu. Plik musi leżeć w folderze, w którym możesz zapisywać.

Jeśli przeniesiesz plik, otwórz go raz z nowego miejsca i ponownie włącz pozycję w menu aplikacji
oraz uruchamianie po zalogowaniu. Skróty poprawią się same.

## Odinstalowanie

1. W ustawieniach Glossovera wyłącz skróty, pozycję w menu aplikacji i uruchamianie po zalogowaniu.
2. Zamknij Glossover i skasuj plik AppImage.
3. Skasuj folder `~/.local/share/Glossover`, w którym są ustawienia i pobrane modele, oraz
   `/var/tmp/velopack/Glossover.App` z pobranymi aktualizacjami.
