# Backlog

Stan zadania: `do zrobienia` → `w toku` → `w testach` → `gotowe`.
Zanim zaczniesz zadanie, wpisz się w pole „Osoba”, zmień stan na `w toku` i wypchnij tę zmianę, żeby dwie osoby nie robiły tego samego.

Format zadania:

```
### T-000 Krótki tytuł
Osoba: – | Obszar: projekt / kod / grafika / UI / testy / wydanie | Stan: do zrobienia | Zależy od: brak
Co i po co, w jednym lub dwóch zdaniach.
- [ ] Kryterium, na które można odpowiedzieć „tak” albo „nie”
```

Zadanie może mieć kilka obszarów, np. `kod, UI, testy`.

Główną scenę `Assets/_Project/Scenes/Island.unity` zmienia teraz: nikt. Wpisz się tu, zanim zaczniesz ją zmieniać.

## Wspólna podstawa (wersja 0.1)

Gra jest gotowa i zbudowana. Zostało sprawdzić, czy projekt otwiera się na komputerach pozostałych osób (T-002). Zasady i liczby są w `docs/GDD.md`.

### T-001 Odpowiedzi na pytania z GDD
Osoba: Domin808 | Obszar: projekt | Stan: gotowe | Zależy od: brak
Gatunek, kamera, świat i technologia są opisane w GDD. Pytania, które nie blokują podstawy, zostają w sekcji „Do ustalenia”.
- [x] Każde pytanie z sekcji „Do ustalenia” ma odpowiedź albo jest świadomie odłożone

### T-002 Projekt Unity w repo
Osoba: Domin808 | Obszar: wydanie | Stan: w testach | Zależy od: T-001
Pusty projekt w głównym katalogu repo. Cały zespół używa tej samej wersji edytora: 6000.6.6f1.
- [x] `Assets/`, `Packages/` i `ProjectSettings/` są w głównym katalogu repo
- [ ] Projekt otwiera się bez błędów w konsoli u każdej z 3 osób
- [x] `Library/`, `Temp/` i `Logs/` nie są śledzone przez gita
- [x] Duże pliki binarne obsługuje Git LFS, ustawiony w `.gitattributes`
- [x] Przykładowy test EditMode przechodzi

### T-003 Plan pierwszej grywalnej wersji
Osoba: Domin808 | Obszar: projekt | Stan: gotowe | Zależy od: T-001
Wspólna podstawa od plaży do ulepszonego budynku, a po niej kolejne funkcje podzielone na 3 osoby.
- [x] Każda osoba ma własną część, którą może robić bez czekania na pozostałe
- [x] Każde zadanie ma zależności i kryteria akceptacji

### T-004 Szkielet kodu i dane gry
Osoba: Domin808 | Obszar: kod, testy | Stan: gotowe | Zależy od: T-002
Wspólne klasy, zdarzenia i pliki danych, na których stoją wszystkie funkcje.
- [x] Przedmioty, przepisy, budynki, miejsca zbierania i cele z GDD istnieją jako pliki danych
- [x] Nowy plik danych jest widoczny w grze bez zmiany kodu
- [x] Ekwipunek i zdrowie mają testy

### T-005 Bohater i kamera
Osoba: Domin808 | Obszar: grafika, kod, testy | Stan: gotowe | Zależy od: T-002, T-004
Rozbitek z karty postaci, którego zaznacza się i wysyła myszą, oraz kamera pod stałym kątem.
- [x] Bohatera da się rozpoznać jako postać z karty
- [x] LPM zaznacza bohatera, a PPM w teren wysyła go w to miejsce
- [x] Marsz, ścinanie, kopanie, zbieranie, łowienie i budowanie mają własne animacje
- [x] Kamera przesuwa się i przybliża, ale nie zmienia kąta

### T-006 Wyspa i dwa biomy
Osoba: Domin808 | Obszar: grafika | Stan: gotowe | Zależy od: T-004
Wyspa z plażą, łąką, wzgórzami, urwiskami i górą, w połowie przedwiosenna, w połowie śnieżna.
- [x] Biomy da się odróżnić na pierwszy rzut oka
- [x] Z plaży startowej da się dojść do biomu śnieżnego
- [x] Bohater nie wchodzi do wody ani na urwiska

### T-007 Zbieranie surowców i skrzynia
Osoba: Domin808 | Obszar: kod, grafika, testy | Stan: gotowe | Zależy od: T-004
Drewno, kamień, włókno, ryby i skrzynia z ekwipunkiem na plaży.
- [x] Skrzynia daje siekierę, starą wędkę i torbę z posłaniem
- [x] Drzewo daje 5 drewna, przewraca się i po czasie odrasta
- [x] Próba bez narzędzia mówi, czego brakuje

### T-008 Narzędzia i wytwarzanie
Osoba: Domin808 | Obszar: kod, grafika, UI, testy | Stan: gotowe | Zależy od: T-004
Kilof, solidna wędka i solidna siekiera powstają w warsztacie.
- [x] Gracz przed wytworzeniem widzi koszt i to, czego brakuje
- [x] Kilof pozwala rozbijać skały
- [x] Narzędzie w użyciu widać w ręce bohatera

### T-009 Budowanie i ulepszanie
Osoba: Domin808 | Obszar: kod, grafika, UI, testy | Stan: gotowe | Zależy od: T-004
Warsztat z 2 poziomami i schronienie z 3 poziomami.
- [x] Gracz wybiera budynek, a PPM stawia go i wysyła bohatera do pracy
- [x] Każdy poziom budynku wygląda inaczej
- [x] Budynku nie da się postawić na wodzie, na urwisku ani na zajętym miejscu

### T-010 Interfejs gry
Osoba: Domin808 | Obszar: UI | Stan: gotowe | Zależy od: T-002, T-004
Pasek zdrowia, surowce, komunikaty, lista celów i pauza w jednym motywie.
- [x] Zdrowie i surowce są widoczne przez całą grę
- [x] Każda odmowa podaje powód
- [x] Kliknięcie w okno nie wydaje rozkazu bohaterowi

### T-011 Grywalna wersja 0.1
Osoba: Domin808 | Obszar: kod, grafika, testy, wydanie | Stan: gotowe | Zależy od: T-005, T-006, T-007, T-008, T-009, T-010
Wszystko złożone w jednej scenie i zbudowane na Windows.
- [x] Da się przejść wszystkie cele od skrzyni do drewnianej chaty
- [x] Automatyczny test przechodzi tę samą drogę
- [x] Nowy surowiec, narzędzie, przepis i budynek z poziomami działają po dodaniu samych plików danych
- [x] Wersja na Windows uruchamia się i działa bez edytora

## Najpierw: krótka poprawka

### T-021 Ikony poziomów i nazwa akcji w danych
Osoba: – | Obszar: grafika, kod, UI, testy | Stan: do zrobienia | Zależy od: T-011
Szałas i kamienny dom mają dziś ikonę drewnianej chaty, a słowo „otwórz” przy skrzyni jest wyjątkiem w kodzie interfejsu. Najlepiej zrobić to przed częściami A i B, bo one też rozbudowują dane budynków.
- [ ] Na pasku budowania i w oknie budynku ikona przypomina ten poziom, którego dotyczy, dla wszystkich 5 poziomów
- [ ] Ikonę poziomu ustawia się w pliku danych budynku, bez zmiany kodu
- [ ] Skrzynia nadal ma podpowiedź „otwórz”, ale słowo pochodzi z danych obiektu, a kod interfejsu nie wspomina o skrzyni

## Następne: trzy części do podziału

Propozycja po wersji 0.1. Każda część to trzy całe funkcje podobnej wielkości, z własnymi danymi, wyglądem, interfejsem i testami. Części można robić równolegle, a zadania w części w podanej kolejności. Kto bierze którą, ustala zespół.

T-013, T-015 i T-020 dodają coś do głównej sceny. Róbcie to po kolei, małymi zmianami. Nowe miejsca zbierania dostawia menu `PGK/Populate Island`.

### Część A: przetrwanie

#### T-012 Zimno i ciepło
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Biom śnieżny staje się wyzwaniem, na które trzeba się przygotować.
- [ ] W śniegu bohater marznie, a wychłodzony traci zdrowie
- [ ] Ognisko i schronienie ogrzewają w swoim promieniu
- [ ] Interfejs pokazuje poziom ciepła i ostrzega, zanim zacznie spadać zdrowie
- [ ] Zerowe zdrowie kończy próbę według zasady ustalonej w GDD

#### T-013 Głód i gotowanie
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011, T-012
Jedzenie jest stałą potrzebą, a nie tylko leczeniem.
- [ ] Sytość spada z czasem, a przy zerze bohater traci zdrowie
- [ ] Rybę da się upiec, a upieczona daje więcej niż surowa
- [ ] Na wyspie jest drugie źródło jedzenia oprócz ryb

#### T-014 Dzień, noc i sen
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Rytm dnia i powód, żeby wracać na noc do schronienia.
- [ ] Światło zmienia się płynnie między dniem a nocą, a bohatera i surowce widać także w nocy
- [ ] Sen w schronieniu przenosi grę do rana
- [ ] Interfejs pokazuje porę dnia

### Część B: rozwój osady

#### T-015 Metal i piec
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Nowy stopień postępu: ruda z biomu śnieżnego, wytop i metalowe narzędzia.
- [ ] Ruda żelaza występuje tylko w śniegu i wymaga kilofa
- [ ] Piec zamienia rudę i paliwo w metal, także gdy bohater robi coś innego
- [ ] Metalowe narzędzia są szybsze od solidnych

#### T-016 Magazyn i większa osada
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Miejsce na zapasy i kolejne budynki z poziomami.
- [ ] Surowce da się odłożyć do magazynu i z niego zabrać
- [ ] Budowanie i wytwarzanie korzysta także z zapasów w magazynie
- [ ] Dochodzą co najmniej dwa nowe budynki, każdy z dwoma poziomami

#### T-017 Zarządzanie budynkami
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Wygoda, bez której większa osada zaczyna męczyć.
- [ ] Budynek da się obrócić przed postawieniem
- [ ] Budynek da się rozebrać: przestaje działać, a gracz odzyskuje część surowców
- [ ] Wytwarzanie ma kolejkę, którą można skrócić lub anulować

### Część C: świat i całość gry

#### T-018 Menu główne i zapis gry
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Grę można przerwać i wrócić do niej później.
- [ ] Zapis obejmuje bohatera, ekwipunek, budynki, zebrane miejsca i cele
- [ ] Po wczytaniu stan jest taki sam jak przed zapisem
- [ ] Funkcje z pozostałych części dopisują swój stan do zapisu we własnych plikach, bez zmiany wspólnego kodu zapisu
- [ ] Menu ma nową grę, kontynuację, ustawienia i wyjście

#### T-019 Dźwięk i muzyka
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Odgłosy pracy, otoczenia i spokojna muzyka, osobna dla każdego biomu.
- [ ] Każda praca bohatera ma własny odgłos
- [ ] Muzyka i otoczenie zmieniają się przy przejściu między biomami
- [ ] Głośność muzyki i efektów reguluje się osobno

#### T-020 Odkrywanie wyspy
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Powód, żeby zajrzeć w każdy zakątek.
- [ ] Mapa wyspy odsłania się w miarę chodzenia
- [ ] Na wyspie jest co najmniej 5 znalezisk, a każde daje przepis, przedmiot albo wskazówkę
- [ ] W każdym biomie jest miejsce, do którego trzeba mieć odpowiednie narzędzie

## Później

Bez decyzji albo poza najbliższymi częściami:
- Obrona osady przed wrogami. Najpierw trzeba ustalić, czy ma być w grze.
- Wersja w przeglądarce.
- Zwierzęta i polowanie.
- Zmiana klawiszy w ustawieniach.
