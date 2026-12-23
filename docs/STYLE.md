# Styl gry

Wzór to karta postaci „Starter settler”: figurka z miękkich, zaokrąglonych brył, matowe materiały, ciepłe brązy na chłodnym tle. Wszystko w grze ma wyglądać jak z tej samej półki z zabawkami.

Kolory do modeli są też w `ArtSource/lib/palette.py`. Zmiana tutaj oznacza zmianę tam.

## Zasady
- **Najpierw czytelność.** Bohater, surowiec i budynek różnią się sylwetką i jasnością, nie samym kolorem. Sprawdzaj na zrzucie z 26 m.
- **Kształty:** grube, krótkie, lekko napompowane. Krawędzie zaokrąglone, bez ostrych kantów i cienkich elementów. Rzecz cieńsza niż 4 cm znika z 26 m.
- **Bohater jest najbogatszy w szczegóły.** Teren i ozdoby mają spokojne, płaskie kolory i mniejszy kontrast.
- **Jasne futro i ciemna czapka** to znak rozpoznawczy bohatera. Nie używaj kremowego obok brązu w ozdobach.
- **Zasłonięty bohater** jest widoczny jako jednolita niebieska sylwetka `#2E9BF0`. Tego koloru nie używaj do niczego innego w świecie gry.
- **Surowiec jest jaśniejszy lub żywszy od ozdoby.** Drzewo ma jasne liście, trawa do zbierania jest złota, skała ma rudą żyłę. Krzak i kępa kwiatów mają przygaszoną zieleń, a kwiaty są drobne.
- **Nie do przejścia** (woda, urwisko) jest zawsze wyraźnie ciemniejsze niż teren obok. Wzdłuż wody biegnie biała piana, a wzdłuż górnej krawędzi urwiska wąski szary kamień, bo urwiska odwróconego od kamery inaczej nie widać.
- **Efekty** są krótkie, małe i nie zasłaniają bohatera.
- **Skała do kopania** jest kanciasta i ma rudą żyłę, a **luźne kamienie** do zbierania są okrągłe. Tej różnicy nie zacieraj.

## Skala
1 jednostka = 1 m. Punkt zero modelu leży na ziemi pośrodku, a przód patrzy w +Z. Wyjątek: budynki mają wejście od strony −Z, czyli przy obrocie 0 widać je z kamery.

| Obiekt | Wysokość | Trójkąty |
|---|---|---|
| Bohater z czapką | 1,8 m (sama głowa to około 45%) | do 10 000 z torbą |
| Drzewo, świerk | 5–6 m | do 1200 |
| Skała / luźne kamienie | 1,2–1,8 m / do 0,4 m | do 800 |
| Trawa, krzak, ozdoba | 0,3–1 m | do 800 |
| Skrzynia | 0,8 m | do 800 |
| Szałas / chata / kamienny dom | 2,5 / 4 / 5 m | do 4000 |
| Warsztat | około 3 m | do 4000 |
| Narzędzie w dłoni | 0,9–1,3 m, trzonek 4–5 cm | do 600 |

Kamera: FOV 35°, 50° w dół, obrót 45°, odległość 14–45 m, zwykle 26 m. Bohater ma wtedy około 100 pikseli wysokości na ekranie 1080p.

## Paleta świata

| Grupa | Kolory |
|---|---|
| Bohater | czapka `#A06B4A`, jej cień `#6B3F2A`, skóra `#FAC49C`, rumieniec `#E58F70`, włosy `#573624`, oczy `#130E0C`, kożuch `#C78642`, szwy `#83502A`, futro `#E8D3B2`, cień futra `#AE9374`, koszula `#2F5458`, rękawice `#744836`, spodnie `#4B4135`, buty `#8E563A`, podeszwy `#4A3628`, pas `#784530` |
| Ekwipunek | paski `#84503A`, torba `#965A39`, płótno `#B79C75`, posłanie `#D2BA94`, lina `#B98D5E`, metal `#D2D4D3`, ciemny metal `#5F656C`, spławik `#D8412F` |
| Przedwiośnie | trawa `#9CA768`, sucha trawa `#C3B67F`, ciemna trawa `#66763F`, ziemia `#7C6148`, błoto `#5E4A39`, pąki `#B7C46A`, kora `#6B5140`, topniejący śnieg `#DDE5E8`, ścieżka `#A58A67` |
| Śnieg | śnieg `#EEF3F6`, śnieg w cieniu `#BFD0DE`, świerk `#3F6354`, ciemny świerk `#2C4A41`, lód `#A9D3E2`, głęboki lód `#6FA9C4`, zmarznięta ziemia `#7F8790` |
| Plaża i woda | piasek `#E2CB9C`, mokry piasek `#B99C70`, piana `#F4F8F6`, płytka woda `#5DB0B5`, woda `#2F7F95`, głęboka woda `#1D5470` |
| Drewno | jasne `#D0A06A`, zwykłe `#A26C3F`, ciemne `#6A4329`, świeże cięcie `#E3C08D`, strzecha `#C9A95C` |
| Światło | świecące okna, latarnie i iskry `#FFD98A` |
| Kamień | jasny `#A9AEB1`, zwykły `#7F868B`, ciemny `#565D64`, mech `#77854B`, urwisko `#6D645C` |
| Sylwetka zasłoniętego bohatera | `#2E9BF0`, krycie 95% (tylko materiał, nie ma go w `palette.py`) |

Grunt pod bohaterem jest jaśniejszy od jego czapki i kożucha. Dlatego duże powierzchnie to trawa, sucha trawa, piasek i śnieg, a ziemia i błoto tylko w plamach.

## Paleta interfejsu
Granat z karty postaci, jasny tekst, ciepły brąz jako akcent, zaokrąglone rogi.

| Rola | Kolor | Rola | Kolor |
|---|---|---|---|
| Tło panelu | `#16233A` | Ostrzeżenie | `#FFD166` |
| Panel podniesiony, kafelek | `#22344F` | Błąd, brak surowca | `#F0705A` |
| Ramka | `#3C5374` | Gotowe, wystarczy | `#7DBB5A` |
| Tekst | `#F3EFE6` | Zdrowie | `#E2513F` |
| Tekst drugorzędny | `#AEBBCB` | Tło paska zdrowia | `#4A2230` |
| Akcent, przycisk główny | `#D9944A` | Przycisk niedostępny | `#33415A` |
| Tekst na akcencie | `#1B1411` | Tekst na niedostępnym | `#9AA6B8` |
| Błąd na podniesionym tle (`--color-error-on-raised`) | `#FF9E8A` | | |

- Tekst na panelu ma kontrast co najmniej 4,5:1. Kolor nigdy nie jest jedyną informacją: obok stoi znak, ikona lub liczba.
- Na podniesionym tle `#22344F` zwykły kolor błędu ma tylko 4,29:1, dlatego tekst błędu ma tam kolor `#FF9E8A` (6,29:1).
- Pierścień wyboru i znacznik celu na ziemi używają kolorów interfejsu: `#FFD166` z obrysem `#16233A`.
- Font: domyślny font Unity, dopóki nie wybierzemy innego (założenie). Nagłówki pogrubione.

## Wyspa
Teren tworzy generator: menu `PGK/Generate Island`, ustawienia w `Assets/_Project/Art/Environment/IslandShape.asset`. Te same ustawienia dają zawsze tę samą wyspę. Granicę biomów wyznacza `IslandLayout`, a nie generator.

- **Dwa biomy widać od razu:** na południu trawa i piasek, na północy śnieg i lód. Rozdziela je urwisko, a przejścia zaznacza ścieżka z odsłoniętej ziemi.
- **Skała na terenie oznacza, że nie da się przejść.** Szary lub brązowy kolor urwiska dostaje tylko stok bardziej stromy niż 41°. Przejścia mają do 35°, a urwiska ponad 50°.
- **Brzeg:** suchy piasek, pas mokrego piasku, biała piana, a dalej coraz ciemniejsza woda. Fale są półprzezroczyste i słabsze od białych kręgów łowiska, bo tylko ono jest na wodzie ważne.
- **Kolory terenu** to mieszanki dwóch sąsiednich kolorów z palety świata, zapisane w `TerrainColors.png`. Po zmianie palety wygeneruj wyspę ponownie.
- Plamy ziemi i suchej trawy są duże i przechodzą w siebie stopniowo. Sąsiednie trójkąty różnią się tylko trochę, bo ostre różnice robią z terenu maskowanie, w którym ginie bohater i surowce.
- **Krawędź urwiska** (`CliffRims`) to cienki pasek bez kolidera, więc nie zmienia dróg. Pomija odcinki krótsze niż 8 m.

## Światło
Gotowe światło to prefab `Assets/_Project/Art/Environment/EnvironmentLight.prefab`. W scenie nie może być drugiego słońca. Światło otoczenia i mgłę ustawia się w każdej scenie osobno (Window > Rendering > Lighting > Environment).

| Ustawienie | Wartość |
|---|---|
| Słońce | `#FFF6E7`, siła 1,0, obrót (45, 72, 0), cienie miękkie o sile 0,8 |
| Światło otoczenia | tryb Color, `#C3D3ED` × 0,85, czyli `#A6B3C9` |
| Mgła | liniowa, `#A9C6D6`, od 50 do 320 m |
| Skybox i odbicia | brak |
| Obróbka obrazu | poświata 0,1 od progu 1,1, winieta 0,2, kontrast +3, nasycenie +8, bez tonemappingu |

- Słońce świeci zza lewego ramienia kamery, więc cienie idą na ekranie w prawo i w głąb, a ściana budynku z wejściem też dostaje światło.
- Cienie są niebieskawe, nigdy czarne. Przy pełnej sile cienie drzew były równie wyraźne jak same drzewa.
- Przy słońcu mocniejszym niż 1,0 śnieg traci odcienie i robi się biały.
- Mgła jest dobrana do kamery gry (14–45 m). Do widoku całej wyspy z daleka ją wyłącz.

## Materiały i modele
- Przyroda, budynki i narzędzia używają jednego materiału `M_Palette` z teksturą palety. Kolor to miejsce w teksturze, więc nie ma osobnych materiałów na kolor.
- Bohater ma własny materiał `M_Hero` i malowane tekstury (dzianina, pikowanie, futro), bo gracz patrzy na niego cały czas. Świeci własnym kolorem z siłą 0,14, dzięki czemu w cieniu jest jaśniejszy od otoczenia.
- Sylwetkę rysuje `M_HeroSilhouette` przez dwie funkcje Render Objects w `PGK_Renderer.asset`: `HeroVisibleMark` zaznacza widoczne części bohatera, a `HeroSilhouette` maluje resztę. Zasłona bliższa niż 0,6 m się nie liczy, więc sylwetka nie miga przy stopach ani w trawie.
- Modele bohatera leżą na warstwie `Hero`, a narzędzia na `Ignore Raycast`. Narzędzie w dłoni nie zasłania bohatera, ale samo nie ma sylwetki, żeby kilof nie prześwitywał przez skałę przy każdym uderzeniu.
- Pozostałe wyjątki: `M_Terrain` (teren z mieszankami kolorów), `M_Water` (ruchoma woda), `M_WarmGlow` (świecące okna i latarnie), `M_BuildSpark` (iskry przy budowie) oraz półprzezroczyste oznaczenia: podgląd budynku i znaczniki na ziemi.
- Materiały są matowe: gładkość do 0,3, metaliczność 0. Wyjątki: oczy, klamra, lód i woda.
- Korony drzew i zaspy mają ciemniejszy spód i jasny wierzch, a czapy śniegu na świerkach cień przy krawędzi. Dzięki temu bryłę widać także na tle w tym samym kolorze.
- Nowy model statyczny zapisz w podfolderze `Models/` w `Assets/_Project/Art/`. Ustawienia importu i materiał `M_Palette` dostanie wtedy sam.
- Modele powstają ze skryptów w `ArtSource/`, a wspólne funkcje są w `ArtSource/lib/`. Uruchomienie, na przykładzie bohatera:
  `blender -b --factory-startup -P ArtSource/Characters/hero.py -- --out <folder> --previews <folder>`

## Dźwięk
Krótkie, miękkie, naturalne odgłosy: drewno, kamień, śnieg, woda. Uderzenie słychać w tej samej chwili, w której widać trafienie. Muzyka spokojna i cichsza od odgłosów (założenie).
