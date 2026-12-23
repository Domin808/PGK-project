# Frostline Outpost

Survival z budowaniem na bezludnej wyspie, 3D, z kamerą patrzącą z góry pod stałym kątem. Tytuł jest roboczy.

Rozbitek budzi się na plaży i znajduje skrzynię z ekwipunkiem. Zbiera drewno, kamień i włókno, stawia warsztat, wytwarza narzędzia i buduje schronienie, które potem ulepsza. Na wyspie są dwa biomy: śnieżny i przedwiosenny.

Projekt na studia, tworzony w Unity przez trzyosobowy zespół. Gra jest na wczesnym etapie: wersja 0.1.0 prowadzi od skrzyni na plaży do drewnianej chaty.

## Czego potrzebujesz
- **Unity 6000.6.6f1**, dokładnie ta wersja.
- **Git LFS**, bo modele, tekstury i dźwięki nie leżą w zwykłej historii gita.

## Jak otworzyć projekt
1. Zainstaluj [Git LFS](https://git-lfs.com) i uruchom raz `git lfs install`.
2. Sklonuj repo. Jeśli było sklonowane wcześniej, uruchom w nim `git lfs pull`.
3. W Unity Hub wybierz **Add project from disk** i wskaż główny katalog repo.
4. Otwórz scenę `Assets/_Project/Scenes/Island.unity` i naciśnij Play.

Pierwsze otwarcie trwa kilka minut, bo Unity pobiera pakiety i importuje zasoby.

## Jak zbudować grę
Gra powstaje na Windows (64 bity). Folder `Builds/` nie trafia do repo.

**W edytorze:** otwórz **File > Build Profiles**, wybierz **Windows**, naciśnij **Build** i zapisz plik jako `Builds/Windows/PGK.exe`.

**Z wiersza poleceń:** zamknij projekt w edytorze i uruchom w głównym katalogu repo:

```
unity build . --target StandaloneWindows64 --output Builds/Windows/PGK.exe
```

Potrzebne jest do tego narzędzie `unity` (Unity CLI). Gdy w repo są zmiany bez commita, przerywa ono build. Żeby zbudować grę mimo to, dodaj `--allow-dirty-build`.

Grę uruchamia `Builds/Windows/PGK.exe`. Przekazując ją komuś, skopiuj cały folder `Builds/Windows/` oprócz podfolderu z dopiskiem `DontShipItWithYourGame`.

## Sterowanie
LPM to lewy, a PPM prawy przycisk myszy.

| Wejście | Działanie |
|---|---|
| LPM na bohaterze | zaznacza bohatera |
| LPM w teren | odznacza bohatera |
| PPM w teren | bohater idzie w to miejsce |
| PPM na drzewie, skale, łowisku, skrzyni | bohater podchodzi i wykonuje akcję |
| PPM na budynku | bohater podchodzi i otwiera okno budynku albo kończy budowę |
| PPM przy wybranym budynku do postawienia | stawia plac budowy i wysyła do niego bohatera |
| WASD, strzałki, krawędź ekranu | przesuwa kamerę |
| Kółko myszy | przybliża i oddala |
| Spacja | wraca kamerą do bohatera |
| Esc | przerywa stawianie, zamyka okno, a na końcu włącza pauzę |
| H | chowa i pokazuje podpowiedzi sterowania |

- Najpierw zaznacz bohatera. Bez tego PPM tylko o tym przypomina.
- Budynek do postawienia wybiera się na pasku na dole ekranu.
- Żeby zjeść rybę, kliknij ją na liście surowców.

## Dokumenty
- [Historia zmian](CHANGELOG.md): co jest w której wersji
- [Projekt gry](docs/GDD.md): zasady, sterowanie, świat i decyzje techniczne
- [Backlog](docs/BACKLOG.md): zadania i ich stan
