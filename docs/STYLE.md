# Styl gry

Wzór to karta postaci „Starter settler”: figurka z miękkich, zaokrąglonych brył, matowe materiały, ciepłe brązy na chłodnym tle. Wszystko w grze ma wyglądać jak z tej samej półki z zabawkami.

Kolory do modeli są też w `ArtSource/lib/palette.py`. Zmiana tutaj oznacza zmianę tam.

## Zasady
- **Najpierw czytelność.** Bohater, surowiec i budynek różnią się sylwetką i jasnością, nie samym kolorem. Sprawdzaj na zrzucie z 26 m.
- **Kształty:** grube, krótkie, lekko napompowane. Krawędzie zaokrąglone, bez ostrych kantów i cienkich elementów. Rzecz cieńsza niż 4 cm znika z 26 m.
- **Bohater jest najbogatszy w szczegóły.** Teren i ozdoby mają spokojne, płaskie kolory i mniejszy kontrast.
- **Jasne futro i ciemna czapka** to znak rozpoznawczy bohatera. Nie używaj kremowego obok brązu w ozdobach.
- **Nie do przejścia** (woda, urwisko) jest zawsze wyraźnie ciemniejsze niż teren obok, z jasną krawędzią u góry lub pianą.
- **Efekty** są krótkie, małe i nie zasłaniają bohatera.

## Skala
1 jednostka = 1 m. Punkt zero modelu leży na ziemi pośrodku, a przód patrzy w +Z.

| Obiekt | Wysokość | Trójkąty |
|---|---|---|
| Bohater z czapką | 1,8 m (sama głowa to około 45%) | do 10 000 z torbą |
| Drzewo, świerk | 5–6 m | do 1200 |
| Skała / luźne kamienie | 1,2–1,8 m / do 0,4 m | do 800 |
| Trawa, krzak, ozdoba | 0,3–1 m | do 800 |
| Skrzynia | 0,8 m | do 800 |
| Szałas / chata / kamienny dom | 2,5 / 4 / 5 m (założenie) | do 4000 |
| Warsztat | około 3 m (założenie) | do 4000 |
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
| Kamień | jasny `#A9AEB1`, zwykły `#7F868B`, ciemny `#565D64`, mech `#77854B`, urwisko `#6D645C` |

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

- Tekst na panelu ma kontrast co najmniej 4,5:1. Kolor nigdy nie jest jedyną informacją: obok stoi znak, ikona lub liczba.
- Font: domyślny font Unity, dopóki nie wybierzemy innego (założenie). Nagłówki pogrubione.

## Światło (założenie, do dostrojenia na wyspie)
- Słońce: ciepłe `#FFF6E7`, około 45° nad horyzontem, pada zza lewego ramienia kamery, więc cienie idą na ekranie w prawo i w głąb. Cienie miękkie.
- Światło otoczenia: chłodne `#C3D3ED`, wyraźnie słabsze od słońca. Cienie są niebieskawe, nigdy czarne.

## Materiały i modele
- Przyroda, budynki i narzędzia używają jednego materiału `M_Palette` z teksturą palety. Kolor to miejsce w teksturze, więc nie ma osobnych materiałów na kolor.
- Tylko bohater ma własny materiał `M_Hero` i malowane tekstury (dzianina, pikowanie, futro), bo gracz patrzy na niego cały czas.
- Materiały są matowe: gładkość do 0,3, metaliczność 0. Wyjątki: oczy, klamra, lód i woda.
- Modele powstają ze skryptów w `ArtSource/`, a wspólne funkcje są w `ArtSource/lib/`. Uruchomienie, na przykładzie bohatera:
  `blender -b --factory-startup -P ArtSource/Characters/hero.py -- --out <folder> --previews <folder>`

## Dźwięk
Krótkie, miękkie, naturalne odgłosy: drewno, kamień, śnieg, woda. Uderzenie słychać w tej samej chwili, w której widać trafienie. Muzyka spokojna i cichsza od odgłosów (założenie).
