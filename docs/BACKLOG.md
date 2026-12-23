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

Główną scenę `Assets/_Project/Scenes/Island.unity` zmienia teraz: Domin808.

## Teraz: wspólna podstawa (wersja 0.1)

Robi ją jedna osoba, żeby pozostałe miały na czym budować. Zasady i liczby są w `docs/GDD.md`.

### T-001 Odpowiedzi na pytania z GDD
Osoba: Domin808 | Obszar: projekt | Stan: gotowe | Zależy od: brak
Gatunek, kamera, świat i technologia są opisane w GDD. Pytania, które nie blokują podstawy, zostają w sekcji „Do ustalenia”.
- [x] Każde pytanie z sekcji „Do ustalenia” ma odpowiedź albo jest świadomie odłożone

### T-002 Projekt Unity w repo
Osoba: Domin808 | Obszar: wydanie | Stan: w toku | Zależy od: T-001
Pusty projekt w głównym katalogu repo. Cały zespół używa tej samej wersji edytora: 6000.6.6f1.
- [ ] `Assets/`, `Packages/` i `ProjectSettings/` są w głównym katalogu repo
- [ ] Projekt otwiera się bez błędów w konsoli u każdej z 3 osób
- [ ] `Library/`, `Temp/` i `Logs/` nie są śledzone przez gita
- [ ] Duże pliki binarne obsługuje Git LFS, ustawiony w `.gitattributes`
- [ ] Przykładowy test EditMode przechodzi

### T-003 Plan pierwszej grywalnej wersji
Osoba: Domin808 | Obszar: projekt | Stan: gotowe | Zależy od: T-001
Wspólna podstawa od plaży do ulepszonego budynku, a po niej kolejne funkcje podzielone na 3 osoby.
- [x] Każda osoba ma własną część, którą może robić bez czekania na pozostałe
- [x] Każde zadanie ma zależności i kryteria akceptacji

### T-004 Szkielet kodu i dane gry
Osoba: Domin808 | Obszar: kod, testy | Stan: do zrobienia | Zależy od: T-002
Wspólne klasy, zdarzenia i pliki danych, na których stoją wszystkie funkcje.
- [ ] Przedmioty, przepisy, budynki, miejsca zbierania i cele z GDD istnieją jako pliki danych
- [ ] Nowy plik danych jest widoczny w grze bez zmiany kodu
- [ ] Ekwipunek i zdrowie mają testy

### T-005 Bohater i kamera
Osoba: Domin808 | Obszar: grafika, kod, testy | Stan: w toku | Zależy od: T-002, T-004
Rozbitek z karty postaci, którego zaznacza się i wysyła myszą, oraz kamera pod stałym kątem.
- [ ] Bohatera da się rozpoznać jako postać z karty
- [ ] LPM zaznacza bohatera, a PPM w teren wysyła go w to miejsce
- [ ] Marsz, ścinanie, kopanie, zbieranie, łowienie i budowanie mają własne animacje
- [ ] Kamera przesuwa się i przybliża, ale nie zmienia kąta

### T-006 Wyspa i dwa biomy
Osoba: Domin808 | Obszar: grafika | Stan: do zrobienia | Zależy od: T-004
Wyspa z plażą, łąką, wzgórzami, urwiskami i górą, w połowie przedwiosenna, w połowie śnieżna.
- [ ] Biomy da się odróżnić na pierwszy rzut oka
- [ ] Z plaży startowej da się dojść do biomu śnieżnego
- [ ] Bohater nie wchodzi do wody ani na urwiska

### T-007 Zbieranie surowców i skrzynia
Osoba: Domin808 | Obszar: kod, grafika, testy | Stan: do zrobienia | Zależy od: T-004
Drewno, kamień, włókno, ryby i skrzynia z ekwipunkiem na plaży.
- [ ] Skrzynia daje siekierę, starą wędkę i torbę z posłaniem
- [ ] Drzewo daje 5 drewna, przewraca się i po czasie odrasta
- [ ] Próba bez narzędzia mówi, czego brakuje

### T-008 Narzędzia i wytwarzanie
Osoba: Domin808 | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-004
Kilof, solidna wędka i solidna siekiera powstają w warsztacie.
- [ ] Gracz przed wytworzeniem widzi koszt i to, czego brakuje
- [ ] Kilof pozwala rozbijać skały
- [ ] Narzędzie w użyciu widać w ręce bohatera

### T-009 Budowanie i ulepszanie
Osoba: Domin808 | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-004
Warsztat z 2 poziomami i schronienie z 3 poziomami.
- [ ] Gracz wybiera budynek, a PPM stawia go i wysyła bohatera do pracy
- [ ] Każdy poziom budynku wygląda inaczej
- [ ] Budynku nie da się postawić na wodzie, na urwisku ani na zajętym miejscu

### T-010 Interfejs gry
Osoba: Domin808 | Obszar: UI | Stan: do zrobienia | Zależy od: T-002, T-004
Pasek zdrowia, surowce, komunikaty, lista celów i pauza w jednym motywie.
- [ ] Zdrowie i surowce są widoczne przez całą grę
- [ ] Każda odmowa podaje powód
- [ ] Kliknięcie w okno nie wydaje rozkazu bohaterowi

### T-011 Grywalna wersja 0.1
Osoba: Domin808 | Obszar: kod, grafika, testy, wydanie | Stan: do zrobienia | Zależy od: T-005, T-006, T-007, T-008, T-009, T-010
Wszystko złożone w jednej scenie i zbudowane na Windows.
- [ ] Da się przejść wszystkie cele od skrzyni do drewnianej chaty
- [ ] Automatyczny test przechodzi tę samą drogę
- [ ] Nowy surowiec, narzędzie, przepis i budynek z poziomami działają po dodaniu samych plików danych
- [ ] Wersja na Windows uruchamia się i działa bez edytora

## Następne: trzy części do podziału

Propozycja po wersji 0.1. Każda część to trzy całe funkcje podobnej wielkości, z własnymi danymi, wyglądem, interfejsem i testami. Części można robić równolegle. Kto bierze którą, ustala zespół.

### Część A: przetrwanie

#### T-012 Zimno i ciepło
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Biom śnieżny staje się wyzwaniem, na które trzeba się przygotować.
- [ ] W śniegu bohater marznie, a wychłodzony traci zdrowie
- [ ] Ognisko i schronienie ogrzewają w swoim promieniu
- [ ] Interfejs pokazuje poziom ciepła i ostrzega, zanim zacznie spadać zdrowie

#### T-013 Głód i gotowanie
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Jedzenie jest stałą potrzebą, a nie tylko leczeniem.
- [ ] Sytość spada z czasem, a przy zerze bohater traci zdrowie
- [ ] Rybę da się upiec, a upieczona daje więcej niż surowa
- [ ] Na wyspie jest drugie źródło jedzenia oprócz ryb

#### T-014 Dzień, noc i porażka
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Rytm dnia, sen w schronieniu i to, co się dzieje przy zerowym zdrowiu.
- [ ] Światło zmienia się płynnie między dniem a nocą
- [ ] Sen w schronieniu przenosi grę do rana
- [ ] Zerowe zdrowie kończy próbę według zasady ustalonej w GDD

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
- [ ] Budynek da się rozebrać, a gracz odzyskuje część surowców
- [ ] Wytwarzanie ma kolejkę, którą można skrócić lub anulować

### Część C: świat i całość gry

#### T-018 Menu główne i zapis gry
Osoba: – | Obszar: kod, grafika, UI, testy | Stan: do zrobienia | Zależy od: T-011
Grę można przerwać i wrócić do niej później.
- [ ] Zapis obejmuje bohatera, ekwipunek, budynki, zebrane miejsca i cele
- [ ] Po wczytaniu stan jest taki sam jak przed zapisem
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
