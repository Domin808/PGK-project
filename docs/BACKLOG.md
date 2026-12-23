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

## Teraz

### T-001 Odpowiedzi na pytania z GDD
Osoba: – | Obszar: projekt | Stan: do zrobienia | Zależy od: brak
Bez wyboru 2D/3D i platformy nie da się utworzyć właściwego projektu Unity.
- [ ] Każde pytanie z sekcji „Do ustalenia” ma odpowiedź albo jest świadomie odłożone

### T-002 Projekt Unity w repo
Osoba: – | Obszar: wydanie | Stan: do zrobienia | Zależy od: T-001
Pusty projekt w głównym katalogu repo. Cały zespół używa tej samej wersji edytora.
- [ ] `Assets/`, `Packages/` i `ProjectSettings/` są w głównym katalogu repo
- [ ] Projekt otwiera się bez błędów w konsoli u każdej z 3 osób
- [ ] `Library/`, `Temp/` i `Logs/` nie są śledzone przez gita
- [ ] Duże pliki binarne obsługuje Git LFS, ustawiony w `.gitattributes`
- [ ] Przykładowy test EditMode przechodzi

### T-003 Plan pierwszej grywalnej wersji
Osoba: – | Obszar: projekt | Stan: do zrobienia | Zależy od: T-001
Jedna mapa, jedna wieża, jeden wróg, kilka fal, wygrana i przegrana, podzielone na 3 osoby.
- [ ] Każda osoba ma własną część, którą może robić bez czekania na pozostałe
- [ ] Każde zadanie ma zależności i kryteria akceptacji

## Później

_Na razie brak._
