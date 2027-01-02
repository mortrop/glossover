---
title: Tłumaczenie online
description: Tłumacz ekran przez OpenAI, Gemini, OpenRouter albo lokalny model w Ollamie. To opcja, która działa na Twój własny klucz.
head:
  - tag: title
    content: Tłumaczenie ekranu przez OpenAI, Gemini lub Ollamę | Glossover
---

Modele wbudowane w Glossover są szybkie i działają bez internetu, ale nie rozumieją żartów,
postaci ani sceny. Model językowy radzi sobie z tym lepiej. Ta funkcja jest wyłączona, dopóki
nie włączysz jej w oknie **Tłumaczenie online**, które otwiera się z panelu przy zegarze.

1. Wybierz usługę i wklej swój **klucz API**. **Skąd wziąć klucz** otwiera właściwą stronę.
2. Włącz **Tłumacz online**. Program przetłumaczy krótkie zdanie i powie, czy wszystko działa.

Od tej chwili tekst znaleziony na ekranie trafia do usługi, także w programach, w których
tłumaczenie na żywo włącza się samo. Obraz nigdy nie jest wysyłany. Sprawdź, co usługa robi z
tekstami: Google może na przykład używać tych z darmowego planu do ulepszania swoich produktów.

![Okno z usługą, kluczem i liczbą zużytych tokenów](../../../../../../assets/pl/online.png)

## Usługi

| Usługa | Czego potrzebujesz |
|---|---|
| OpenAI, Google Gemini | Klucza. Tani i szybki model jest już wybrany. |
| OpenRouter | Klucza i nazwy modelu z listy tej usługi |
| Ollama | Nazwy pobranego modelu. Bez klucza, a tekst nie opuszcza komputera. |
| Inna | Adresu usługi lub programu, który rozumie format OpenAI, na przykład LM Studio |

Adres musi zaczynać się od `https`. Tylko programy na tym komputerze mogą używać `http`.

## Wyjaśnij idiom albo żart

Gdy tłumaczenie online jest włączone, obok
[znaczenia słowa](/glossover/pl/guide/translate/#sprawdź-co-znaczy-słowo) widać znak zapytania. Kliknij
go, a model wyjaśni w Twoim języku, co wybrane słowa znaczą w tym tekście. Przeciągnij przez cały idiom,
żeby zapytać o niego w całości. Jeśli nie wybierzesz żadnego słowa, model wyjaśni cały tekst.

Wysyłany jest tylko ten tekst i tylko po kliknięciu. Model może się mylić, zwłaszcza mały.

## Koszt

Usługa pobiera opłaty z Twojego konta. Okno pokazuje, ile tokenów poszło w tym miesiącu,
według odpowiedzi usługi. Token to kawałek słowa, a liczy się i tekst, i tłumaczenie. W tłumaczeniu na żywo z
każdym nowym napisem idzie jeszcze raz kilka ostatnich, żeby model wiedział, kto mówi. Po
przekroczeniu **limitu miesięcznego** do końca miesiąca tłumaczą modele na tym komputerze. Ustaw
też limit po stronie usługi, bo Glossover nie widzi, ile zużywają inne programy.

## Gdy usługa nie działa

Tłumaczenie idzie dalej na modelach offline, a panel pokazuje powód, na przykład **Offline: zły
klucz**. Po pół minuty program próbuje ponownie.

Jeden napis trwa zwykle dłużej niż offline, od ułamka sekundy do kilku sekund. Przy szybkich
dialogach modele offline mogą być lepszym wyborem.
