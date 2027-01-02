---
title: Gdy coś nie działa
description: Tłumaczenie nie pojawia się nad grą, obraz jest czarny albo słowa są źle odczytane? Częste problemy i rozwiązania.
head:
  - tag: title
    content: Tłumaczenie ekranu nie działa nad grą | Glossover
---

## Skrót nic nie robi

Może go używać inny program. W panelu jest wtedy napisane, że skrót jest zajęty. Wybierz inny
w ustawieniach.

## Nad grą nic się nie pojawia

Przełącz grę z pełnego ekranu na tryb bez ramki albo okno. Przy wyłącznym pełnym ekranie
Windows nie pozwala innym programom rysować nad grą.

## Obraz jest czarny

Niektórych gier w pełnym ekranie na wyłączność nie da się przechwycić. Przełącz grę w tryb okna bez
ramki albo w okno. Filmy chronione przed kopiowaniem, na przykład w serwisach streamingowych, zawsze są czarne.

## „Nie znaleziono tekstu do przetłumaczenia”

Sprawdź, czy język w panelu zgadza się z tekstem na ekranie. Liczby, linki i pojedyncze litery
zostają bez zmian. Pionowego tekstu Glossover jeszcze nie czyta.

## Słowa są źle odczytane

Włącz w ustawieniach **Dokładniejszy odczyt** albo powiększ tekst. Najtrudniejsze jest pismo
odręczne i mocno ozdobne czcionki.

## Tłumaczenie jest złe

Modele nie znają gry ani filmu, więc nazwy, żarty i pojedyncze słowa mogą wyjść dziwnie. Pomaga
zaznaczanie całych zdań zamiast pojedynczych wierszy. Nazwy i słowa, które często wracają, możesz
dodać do [słownika](/glossover/pl/guide/glossary/). Można też użyć modelu językowego:
[tłumaczenie online](/glossover/pl/guide/online/).

## Tłumaczenie na żywo jest wolne

Zaznacz mniejsze miejsce i wyłącz **Dokładniejszy odczyt**. Tekst jest tłumaczony dopiero, gdy
przestaje się zmieniać, więc dialogi pisane litera po literze pojawiają się, gdy są całe.

## Nie ma przycisku z głośnikiem

System nie ma głosu dla języka oryginału. Dodaj go i uruchom Glossover ponownie.

- **Windows:** w ustawieniach systemu otwórz **Czas i język**, a potem **Mowa**, i kliknij
  **Dodaj głosy**.
- **Linux:** zainstaluj `speech-dispatcher` i jego moduł eSpeak NG. W wielu środowiskach oba już są.
  eSpeak zbyt słabo czyta japoński i hebrajski, więc dla nich przycisku nie widać. Do japońskiego dodaj
  moduł Open JTalk.

## „Brak połączenia”

Nie udało się pobrać modeli dla nowej pary języków. Wcześniej pobrane języki nadal działają.
Gdy połączenie wróci, Glossover spróbuje jeszcze raz.

## „Brak miejsca na dysku”

Nowa para języków zajmuje do 150 MB. Zwolnij trochę miejsca na dysku z Windowsem i uruchom
tłumaczenie jeszcze raz.

## Glossover sam się zamknął

Zostawia wtedy krótką notatkę w `%LocalAppData%\Glossover\error.txt`: wersję i miejsce w programie,
w którym to się stało, bez tekstów z ekranu. W wersji z pliku ZIP notatka jest w folderze `Data` obok
programu. Dołącz ją do zgłoszenia.

## Windows ostrzega o nieznanym wydawcy

Glossover nie ma jeszcze podpisu. Jeśli plik pochodzi z naszego
repozytorium lub z Twojego komputera, wybierz **Więcej informacji**, a potem **Uruchom mimo to**.

## Coś innego

Kliknij **Zgłoś problem** w ustawieniach albo
[zgłoś to na GitHubie](https://github.com/mortrop/glossover/issues/new/choose) samodzielnie, może być po polsku.
Najbardziej pomagają zrzut ekranu i opis, jak to powtórzyć.
