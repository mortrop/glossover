---
title: Prywatność
description: Co tłumacz ekranu Glossover przechowuje i kiedy łączy się z internetem. Bez konta, reklam i śledzenia.
---

- Obrazy ekranu są tylko w pamięci. Program nigdy ich nie zapisuje ani nie wysyła.
- Odczyt i tłumaczenie działają na Twoim komputerze. Przetłumaczone teksty nie trafiają na dysk.
- [Tłumaczenie online](/glossover/pl/guide/online/) jest wyłączone, dopóki go nie włączysz. Wtedy
  tekst znaleziony na ekranie trafia do wybranej przez Ciebie usługi, prosto z Twojego komputera.
  Klucz jest zaszyfrowany przez Windows dla Twojego konta. Na Linuksie szyfruje go drugi klucz,
  zapisany w pliku, który tylko Ty możesz odczytać.
- Ustawienia, słowniki i lista zapamiętanych programów są tylko na Twoim komputerze, w folderze
  `%LocalAppData%\Glossover`, w wersji z pliku ZIP w folderze `Data` obok programu, a na Linuksie w
  `~/.local/share/Glossover`.
- W GNOME jest tam też kod, po którym GNOME pamięta, że Glossover może widzieć ekran. Żeby cofnąć
  zgodę, skasuj plik `screen-permission`.
- Jeśli program zamknie się z powodu błędu, zostawi w tym samym folderze notatkę `error.txt`: wersję,
  czas i miejsce w programie. Nie ma w niej tekstów z ekranu i nigdzie nie jest wysyłana.
- Poza tym program łączy się z internetem w dwóch celach: żeby pobrać modele z serwerów Mozilli
  (`storage.googleapis.com`), ModelScope (`modelscope.cn`) i, dla japońskiego, Hugging Face
  (`huggingface.co`) oraz żeby sprawdzić aktualizacje na GitHubie. Te serwery widzą Twój adres IP, jak przy każdym pobieraniu. Nie dostają żadnego tekstu z
  Twojego ekranu.
- Aktualizacje można wyłączyć w ustawieniach.
- Nie ma śledzenia, reklam ani konta.
