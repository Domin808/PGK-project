# Frostline Outpost

Survival z budowaniem na bezludnej wyspie, 3D, z kamerą patrzącą z góry pod stałym kątem. Tytuł jest roboczy.

Rozbitek budzi się na plaży i znajduje skrzynię z ekwipunkiem. Zbiera drewno, kamień i włókno, stawia warsztat, wytwarza narzędzia i buduje schronienie, które potem ulepsza. Na wyspie są dwa biomy: śnieżny i przedwiosenny.

Projekt na studia, tworzony w Unity przez trzyosobowy zespół. Gra jest na wczesnym etapie.

## Czego potrzebujesz
- **Unity 6000.6.6f1**, dokładnie ta wersja.
- **Git LFS**, bo modele, tekstury i dźwięki nie leżą w zwykłej historii gita.

## Jak otworzyć projekt
1. Zainstaluj [Git LFS](https://git-lfs.com) i uruchom raz `git lfs install`.
2. Sklonuj repo. Jeśli było sklonowane wcześniej, uruchom w nim `git lfs pull`.
3. W Unity Hub wybierz **Add project from disk** i wskaż główny katalog repo.
4. Otwórz scenę `Assets/_Project/Scenes/Island.unity` i naciśnij Play.

Pierwsze otwarcie trwa kilka minut, bo Unity pobiera pakiety i importuje zasoby.

## Dokumenty
- [Projekt gry](docs/GDD.md): zasady, sterowanie, świat i decyzje techniczne
- [Backlog](docs/BACKLOG.md): zadania i ich stan
