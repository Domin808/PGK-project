# Projekt gry

Zapisujemy tu tylko to, co ustaliliśmy. Pomysły trafiają do backlogu. Rzeczy przyjęte bez wyraźnego ustalenia są oznaczone „(założenie)” albo stoją w sekcji „Założenia” i można je zmienić w każdej chwili.

Tytuł roboczy: **Frostline Outpost** (z karty postaci, założenie).

## Ustalone
- Gatunek: survival z budowaniem na bezludnej wyspie, 3D. Wcześniejszy pomysł na tower defence jest nieaktualny.
- Silnik: Unity 6000.6.6f1, ta sama wersja u całego zespołu.
- Zespół: 3 osoby, projekt na studia.
- Kamera 3D patrzy z góry pod stałym kątem, jak w Age of Empires i Anno.
- Grafika prosta, ale estetyczna.
- Otwarty świat: średniej wielkości wyspa ze zróżnicowanym terenem i dwoma biomami, śnieżnym i przedwiosennym.
- Jedna główna postać, sterowana myszą. Można ją zaznaczyć i wysłać w wybrane miejsce. Ma pasek zdrowia.
- Postać wygląda jak na karcie „Starter settler”: duża głowa, brązowa czapka z pomponem, pikowany kożuch z jasnym futrem, pas z klamrą, rękawice, sznurowane buty, torba przez ramię i plecak ze zwiniętym posłaniem.
- Gracz zaczyna jako rozbitek na brzegu plaży. Ekwipunek z karty (siekiera, wędka, torba z posłaniem) leży w skrzyni na plaży.
- Gracz zbiera surowce, stawia podstawowy warsztat, wytwarza narzędzia (kilof, wędki i kolejne) i buduje. Zbieranie ma proste animacje.
- Wszystkie akcje bohatera uruchamia prawy przycisk myszy (PPM), gdy bohater jest zaznaczony.
- Postęp polega na zbieraniu surowców i stawianiu coraz bardziej zaawansowanych, ulepszanych budynków.

## Pierwsza grywalna wersja (0.1)
Rozbitek budzi się na plaży, otwiera skrzynię, ścina drzewa, stawia warsztat, zbiera kamienie, wytwarza kilof i lepszą wędkę, stawia szałas i ulepsza go do chaty. Kolejność podpowiada lista celów na ekranie (założenie).

1. Otwórz skrzynię na plaży.
2. Zbierz 10 drewna.
3. Postaw podstawowy warsztat.
4. Zbierz 5 kamieni.
5. Wytwórz kilof.
6. Postaw szałas.
7. Wytwórz solidną wędkę.
8. Ulepsz szałas do drewnianej chaty.

Po ostatnim celu gra trwa dalej, bez ekranu końca.

## Sterowanie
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

- PPM bez zaznaczonego bohatera nic nie robi, tylko podpowiada, że trzeba go zaznaczyć.
- Nowy rozkaz zawsze przerywa poprzedni.
- Przyciski w oknach działają pod LPM i PPM, więc „wszystko pod PPM” jest prawdą także w oknach (założenie).

## Zasady

### Bohater i zdrowie
- Zdrowie: 100. Rozbitek zaczyna z 60, bo właśnie przeżył katastrofę (założenie).
- Zdrowie wraca po zjedzeniu ryby i w pobliżu gotowego schronienia (założenie).
- W wersji 0.1 nic nie odbiera zdrowia. Zagrożenia (zimno, głód) to osobne funkcje w backlogu.
- Prędkość marszu: 4,5 m/s.
- Bohatera zasłoniętego drzewem, skałą lub budynkiem widać jako niebieską sylwetkę (założenie).

### Ekwipunek
- Bez torby bohater niesie do 10 sztuk każdego surowca, z torbą do 50 (założenie).
- Narzędzia i torba są pojedyncze: można mieć najwyżej jedną sztukę każdego.
- Zebranie torby i narzędzi widać na modelu bohatera.

### Sprzeczność rozstrzygnięta: wędka ze skrzyni i wędka z warsztatu
W skrzyni leżą siekiera i **stara wędka**, które działają od razu. W warsztacie powstają **kilof**, którego w skrzyni nie ma, oraz **solidna wędka** i **solidna siekiera**, które pracują 2 razy szybciej. Dzięki temu skrzynia pomaga na starcie, a wytwarzanie nadal ma sens (założenie).

### Przedmioty
| Przedmiot | Skąd | Działanie |
|---|---|---|
| Drewno | drzewa, siekierą | surowiec |
| Kamień | luźne kamienie ręką, skały kilofem | surowiec |
| Włókno | sucha trawa, ręką | surowiec |
| Ryba | łowisko, wędką | zjedzona oddaje 15 zdrowia |
| Siekiera | skrzynia | ścina drzewa, moc 1 |
| Stara wędka | skrzynia | łowi ryby, moc 1 |
| Torba z posłaniem | skrzynia | limit surowców rośnie z 10 do 50 |
| Kilof | warsztat | rozbija skały, moc 1 |
| Solidna wędka | warsztat | łowi ryby, moc 2 |
| Solidna siekiera | warsztat, poziom 2 | ścina drzewa, moc 2 |

### Zbieranie
Czas jednej sztuki to czas z tabeli podzielony przez moc narzędzia. Po wyczerpaniu miejsca bohater sam szuka takiego samego w promieniu 12 m i idzie do tego, do którego ma najkrótszą drogę pieszo. Gdy każda droga jest dłuższa niż 24 m, zostaje na miejscu (założenie).

| Miejsce | Daje | Narzędzie | Sztuk | Czas sztuki | Odrasta po | Biom |
|---|---|---|---|---|---|---|
| Drzewo | drewno | siekiera | 5 | 1,2 s | 180 s | przedwiośnie |
| Świerk | drewno | siekiera | 6 | 1,2 s | 180 s | śnieg |
| Kamienie | kamień | brak | 2 | 1,0 s | 120 s | oba |
| Skała | kamień | kilof | 15 | 1,5 s | 300 s | oba, głównie śnieg |
| Sucha trawa | włókno | brak | 3 | 0,8 s | 120 s | przedwiośnie |
| Łowisko | ryba | wędka | bez limitu | 6,0 s | – | brzeg w obu |

### Wytwarzanie
Koszt znika dopiero po ukończeniu, więc przerwanie nic nie kosztuje. Przerywa każdy nowy rozkaz, także ponowny PPM na tym samym budynku.

| Przedmiot | Koszt | Gdzie | Czas |
|---|---|---|---|
| Kilof | 5 drewna, 5 kamienia | warsztat, poziom 1 | 4 s |
| Solidna wędka | 4 drewna, 6 włókna | warsztat, poziom 1 | 4 s |
| Solidna siekiera | 6 drewna, 8 kamienia | warsztat, poziom 2 | 6 s |

### Budowanie
- Koszt znika w chwili postawienia placu budowy albo rozpoczęcia ulepszenia. Przerwana budowa zachowuje postęp z dokładnością do 1 s pracy i można ją dokończyć.
- Budynek stoi na suchym, w miarę równym i wolnym miejscu. Gdy się nie da, gra mówi dlaczego.
- Wyczerpane miejsca, np. pnie, nie przeszkadzają w budowie. Te pod budynkiem i do 1 m od jego ścian znikają na stałe, żeby nic w nie nie wrosło (założenie).
- Każdy budynek można postawić więcej niż raz.

| Budynek | Poziom | Koszt | Czas | Działanie |
|---|---|---|---|---|
| Warsztat | 1. Podstawowy warsztat | 10 drewna | 6 s | kilof, solidna wędka |
| Warsztat | 2. Ulepszony warsztat | 20 drewna, 15 kamienia | 10 s | także solidna siekiera |
| Schronienie | 1. Szałas | 8 drewna, 6 włókna | 6 s | w promieniu 8 m oddaje 1 zdrowia na sekundę |
| Schronienie | 2. Drewniana chata | 25 drewna, 10 kamienia | 12 s | 2 zdrowia na sekundę |
| Schronienie | 3. Kamienny dom | 20 drewna, 35 kamienia | 18 s | 4 zdrowia na sekundę |

## Świat
- Wyspa ma około 220 m średnicy (założenie dla „średnich rozmiarów”). Bohater przechodzi ją w niecałą minutę.
- Południe to przedwiośnie: plaża startowa, łąka, wzgórza, resztki śniegu, drzewa z pierwszymi pąkami.
- Północ to śnieg: świerki, skały, zamarznięte jezioro i góra.
- Biomy łączą co najmniej dwa przejścia. Woda i urwiska zatrzymują bohatera.

## Technologia
| Decyzja | Wybór | Dlaczego |
|---|---|---|
| Render pipeline | Universal Render Pipeline (URP) | To główny pipeline Unity 6: lekki, z cieniami i efektami, które wystarczą prostej, ładnej grafice. |
| Interfejs | UI Toolkit (UXML i USS) | Układ i style to zwykły tekst, więc trzy osoby łatwo je łączą w gicie, a jeden motyw zmienia wygląd całej gry. |
| Nawigacja | AI Navigation (NavMesh) | Gotowe szukanie drogi omija wodę, urwiska, drzewa i budynki bez pisania własnego algorytmu. |
| Teren | Siatka low-poly generowana skryptem w edytorze | Pasuje stylem do modeli, a wyspę można odtworzyć i zmienić kilkoma liczbami zamiast malować od nowa. |
| Wejście | Input System | Wszystkie klawisze są w jednym pliku, a zmiana przycisku nie wymaga zmiany kodu. |
| Kamera | Własny mały skrypt | Stały kąt, przesuwanie i zoom są na tyle proste, że dodatkowy pakiet tylko by komplikował. |
| Dane gry | ScriptableObjects wczytywane z folderu `Resources` | Każda rzecz to osobny plik, więc nowa nie wymaga kodu, a trzy osoby nie zmieniają wspólnej listy. |
| Modele i animacje | Skrypty Blendera, eksport FBX | Modele są nasze, w jednym stylu, i da się je poprawić oraz wygenerować ponownie. |
| Testy | Unity Test Framework | Reguły gry są zwykłymi klasami C#, więc testy sprawdzają je w kilka sekund. |
| Duże pliki | Git LFS | Modele i tekstury nie powiększają historii repo. |
| Platforma | Windows (założenie) | Tu powstaje i jest sprawdzana gra. Przeglądarka zostaje możliwością na później. |

## Rozbudowa przez dane
Nowy surowiec, narzędzie, przepis, budynek i jego poziom powstają przez dodanie lub zmianę pliku danych, bez zmiany kodu.

| Chcę dodać | Plik w `Assets/_Project/Data/Resources/` |
|---|---|
| surowiec lub narzędzie | `Items/`, a rodzaj narzędzia w `ToolKinds/` |
| miejsce zbierania | `Nodes/` |
| przepis | `Recipes/` |
| budynek | `Buildings/` |
| poziom budynku | kolejna pozycja na liście poziomów w pliku budynku |
| cel | `Objectives/` |

Sprawdzian: nowy surowiec z miejscem zbierania, nowy rodzaj narzędzia, przepis i budynek z dwoma poziomami, dodane wyłącznie jako dane, działają w grze i pojawiają się w interfejsie. Nowe pliki korzystają z istniejących animacji pracy. Nowy ruch bohatera wymaga animacji.

## Założenia
Drobne decyzje przyjęte na start, oprócz tych oznaczonych wyżej.

- „Zablokowana kamera” oznacza stały kąt (50° w dół, obrót 45°). Można ją przesuwać i przybliżać, ale nie obracać.
- Wszystkie liczby w tabelach to wartości startowe do strojenia.
- Budynki stoją na siatce co 1 m i na razie się nie obracają.
- Teksty w grze są po polsku, nazwy w kodzie i plikach po angielsku.
- Gra zaczyna się od razu na plaży. Menu główne, zapis i dźwięk są w backlogu.
- Cel wydajności: 60 klatek na sekundę w 1920×1080.

## Do ustalenia
- Kto bierze którą z trzech części z backlogu.
- Termin oddania i wymagania uczelni wobec gry i repo.
- Co ma się dziać, gdy zdrowie spadnie do zera? Potrzebne przed zadaniem T-012, bo zimno jako pierwsze odbiera zdrowie.
- Skąd wziąć dźwięki i muzykę: z darmowych paczek na wolnej licencji czy z własnych nagrań? Potrzebne przed zadaniem T-019.
- Czy obrona osady (wrogowie, wieże) ma się kiedyś pojawić?
- Czy „Frostline Outpost” to ostateczny tytuł?
- Czy potrzebna jest wersja w przeglądarce?
