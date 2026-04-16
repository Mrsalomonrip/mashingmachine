# Brewery Game — Design Document
**Data:** 2026-04-16  
**Silnik:** MonoGame 3.8+ (C#)  
**Styl graficzny:** Pixel art, widok z góry, podobny do Stardew Valley

---

## 1. Koncept i główna pętla rozgrywki

Gra o prowadzeniu browaru — od małego browaru rzemieślniczego do wielkiego koncernu. Gracz warzy piwo, zarządza sprzętem i pracownikami, buduje reputację i sieć dystrybucji.

**Główna pętla:**
1. Kup składniki → Zaplanuj recepturę
2. Przeprowadź proces warzenia (wieloetapowy, opcjonalne decyzje)
3. Sprzedaj gotowe piwo przez kanały dystrybucji
4. Inwestuj zyski w rozbudowę browaru i zatrudnienie pracowników
5. Reaguj na trendy rynkowe i eventy

---

## 2. Architektura techniczna

### Stack technologiczny
- **MonoGame 3.8+** — silnik gry
- **MonoGame.Extended** — tilemap, kamera, animacje sprite
- **Tiled** — edytor map, format `.tmx`
- **JSON (System.Text.Json)** — pliki danych: receptury, maszyny, NPC, eventy

### Podejście architektoniczne
Tradycyjna architektura warstwowa + dane w JSON:
- Logika w C#, treść (receptury, maszyny, parametry) w plikach JSON
- Elastyczna bez przedwczesnej złożoności

### Struktura projektu
```
BreweryGame/
├── Content/
│   ├── Maps/           # Mapy .tmx
│   ├── Sprites/        # Tekstury, animacje
│   └── Data/           # JSON: recipes.json, machines.json, npcs.json
├── Core/               # GameLoop, SceneManager, InputManager
├── Scenes/             # BreweryScene, TownScene, UIScene
├── Entities/           # Player, NPC, Machine, Item
├── Systems/            # BrewingSystem, TimeSystem, EconomySystem, WorkerSystem
├── UI/                 # HUD, panele, dialogi
└── Data/               # Modele C# mapowane z JSON
```

### Główne systemy
| System | Odpowiedzialność |
|---|---|
| `SceneManager` | Przełączanie między scenami |
| `TimeSystem` | Czas gry, skalowanie, sezonowość |
| `BrewingSystem` | Etapy produkcji, timery, zdarzenia decyzyjne |
| `EconomySystem` | Ceny, sprzedaż, reputacja, trendy |
| `WorkerSystem` | AI pracowników, przydzielanie zadań |

### Przepływ scen
```
MainMenu → NewGame / Load
    → BreweryScene ←→ TownScene
          ↓
       UIOverlay (HUD, panele produkcji)
```

---

## 3. Proces warzenia

### Kolejność etapów

```
[Mash Tun]      Zacieranie
     ↓
[Kettle]        Gotowanie + Chmielenie
     ↓
[Fermentator]   Fermentacja (z drożdżami)
     ↓
                ── opcja: Dodatek owoców (przed wirowaniem)
                   efekt: mniej gęste, subtelny smak owocowy
     ↓
[Whirlpool]     Wirowanie → usunięcie drożdży
     ↓
                ── opcja: Dodatek owoców (po wirowaniu)
                   efekt: intensywniejszy smak, więcej ekstraktu
     ↓
[Bright Beer]   Leżakowanie
     ↓
                ── opcja: Filtracja
                ── opcja: Pasteryzacja (lub tunel po rozlewie — upgrade)
     ↓
[Rozlew]        Butelki / Puszki / Kegi / Beczki
```

### Punkty decyzyjne
Każdy etap ma timer (skalowany czas gry). Podczas etapu mogą pojawić się opcjonalne zdarzenia decyzyjne:
- Gracz może reagować lub ignorować
- Dobra reakcja = nagroda (bonus do parametru)
- Zła reakcja = kara (pogorszenie parametru)
- Brak reakcji = niewielka negatywna zmiana lub brak efektu

Przykład: "Temperatura fermentacji wzrosła — schłodzić? [Tak / Nie / Zignoruj]"

---

## 4. Parametry piwa (Beer Profile)

Każda partia piwa ma profil budowany przez cały proces:

| Parametr | Opis | Źródło wpływu |
|---|---|---|
| `IBU` | Goryczka | Rodzaj i ilość chmielu, czas chmielenia |
| `ABV` | Zawartość alkoholu | Drożdże, temperatura fermentacji |
| `SRM` | Kolor (jasne↔ciemne) | Słód, dodatki |
| `Clarity` | Klarowność (0–100) | Filtracja, wirowanie, dodatek owoców |
| `FlavourNotes[]` | Nuty smakowe | Składniki, decyzje procesowe |
| `Consistency` | Powtarzalność partii | Precyzja procesu, poziom pracownika |
| `Contamination` | Ryzyko skażenia (ukryte) | Brudne tanki, skrócone etapy |

### Mechanika skażenia (Spoilage)
`Contamination` narasta przez zaniedbania:
- Zbyt krótkie gotowanie
- Użycie brudnego tanku
- Błędy temperaturowe

Gracz nie widzi liczby — widzi sygnały wizualne (brudny tank, ikonka ostrzeżenia). Gdy `Contamination` przekroczy próg → partia zepsuta. Sprzedaż zepsutego piwa = poważna kara reputacyjna.

### Przykład wpływu składnika na profil
```json
{ "ingredient": "oats",   "effects": { "Clarity": -20, "FlavourNotes": ["creamy", "smooth"] } }
{ "ingredient": "orange", "effects": { "FlavourNotes": ["citrus"], "SRM": -1, "IBU": -2 } }
{ "action": "filter",     "effects": { "Clarity": 30 } }
```

---

## 5. Zarządzanie tankami

### Stan tanku
```
[Pusty-Czysty] → [W użyciu] → [Pusty-Brudny] → [W myciu] → [Pusty-Czysty]
```

### Transfer A → B → C
- Gracz wskazuje skąd i dokąd
- Tank docelowy musi być czysty — brudny = `+Contamination`
- Mycie to zadanie z timerem (manualne lub przypisane pracownikowi)
- Gracz może zdecydować się użyć brudnego tanku — gra wyświetla ostrzeżenie, ale nie blokuje

### Typy tanków
| Tank | Rola |
|---|---|
| Mash Tun | Zacieranie |
| Kettle / Copper | Gotowanie, chmielenie |
| Whirlpool | Wirowanie, opcjonalny dodatek owoców |
| Fermentator | Fermentacja (może być kilka równolegle) |
| Bright Beer Tank | Leżakowanie, filtracja, pasteryzacja |
| Linia rozlewu | Butelki / puszki / kegi / beczki |

### Skalowanie sprzętu i wąskie gardła
Każdy element sprzętu ma **pojemność** i **wydajność na godzinę**. Niedopasowanie tworzy wąskie gardła:

| Sytuacja | Efekt |
|---|---|
| Mała warzelnia + duże fermentatory | Długi czas zapełniania, dłuższy cykl |
| Mała wirowarka + duża partia | Wirowanie wielokrotnie wolniejsze |
| Wąska linia rozlewu + duże zapasy | Kolejka, zablokowane tanki |
| Duży kocioł + mały fermentator | Trzeba dzielić partię lub czekać |

Skalowanie fizyczne browaru:
- Etap 1-2: małe tanki wewnątrz (50–500L)
- Etap 3: średnie tanki, zajmują więcej miejsca
- Etap 4-5: wielkie cylindrokoniczne zbiorniki **na zewnątrz** budynku, widoczne na mapie

---

## 6. Ekonomia i reputacja

### Przepływ gotówki
**Koszty:** składniki, mycie/utilities, wypłaty pracowników, sprzęt i ulepszenia, licencje  
**Przychody:** sprzedaż bezpośrednia, kontrakty, festiwale/eventy, eksport (późna gra)

### Kanały sprzedaży
| Etap browaru | Dostępne kanały |
|---|---|
| Startowy | Sprzedaż bezpośrednia z browaru |
| Mały | Lokalny bar, restauracja — kontrakt tygodniowy |
| Średni | Sklepy, dystrybucja, festiwale |
| Duży | Eksport regionalny, sieci handlowe |
| Moloch | Przejęcia browarów, white-label |

### Reputacja
Budowana przez:
- **Consistency** — ta sama receptura, ten sam profil partia po partii
- **Dopasowanie** profilu piwa do preferencji klienta i aktywnego trendu
- **Eventy** — medal na festiwalu = duży skok reputacji
- **Wpadki** — sprzedaż skażonej partii = poważny spadek, trudny do odrobienia

Wyższa reputacja = lepsze kontrakty i wyższe ceny.

### Trendy rynkowe
Zmieniają się co kilka sezonów. Gracz dowiaduje się przez:
- **Aplikację social media** w UI (posty, hasztagi, komentarze)
- **NPC-barman** w miasteczku ("klienci ostatnio pytają o ciemne piwa")
- **Własna analiza sprzedaży**

Ignorowanie trendu = mniejszy wolumen sprzedaży (nie niższa cena). Gracz może świadomie nie reagować.

---

## 7. Mapy i świat

### Dwa typy map

**Mapa browaru:**
- Wnętrze + teren zewnętrzny
- Fizyczne obiekty: tanki, linia rozlewu, magazyn składników, magazyn gotowego piwa, biuro
- Rozbudowa = dokupienie terenu, postawienie nowego sprzętu

**Mapa miasteczka:**
- Bar / restauracja — klienci, kontrakty, plotki o trendach
- Sklep ze składnikami — zakupy surowców, okazje sezonowe
- Urząd — licencje, pozwolenia
- Targi / festiwal — sezonowe eventy
- Biuro pośrednika — duże kontrakty, dystrybucja

### Lokalizacje (scenerie)
Gracz wybiera lokalizację browaru przy starcie gry:
- **Wieś** — tanie składniki, mała baza klientów, spokojne tempo
- **Miasto** — duży rynek, silna konkurencja, drogie nieruchomości
- **Ekstremalne** (np. tundra) — drogie składniki, premium ceny za rzadkie style

---

## 8. NPC

| NPC | Rola |
|---|---|
| Barman | Plotki o trendach, mały kontrakt tygodniowy |
| Dostawca składników | Ceny, dostępność, okazje sezonowe |
| Inspektor | Losowe kontrole — brudne tanki = kara |
| Klient-kontrahent | Negocjacja kontraktów, preferencje profilowe |

NPC mają funkcję, nie głębokie relacje — social sim jest uproszczony.

---

## 9. Pracownicy

### Poziomy kompetencji

| Poziom | Nazwa | Rozlew | Warzelnia | Fermentownia | Uwagi |
|---|---|---|---|---|---|
| 1 | Pakowacz | 100% | ❌* | ❌* | Specjalista wąski |
| 2 | Rozlewnik | 120% | ❌* | ❌* | Bonus szybkości i jakości |
| 3 | Młodszy piwowar | 70% | ✅ (błędy) | ✅ (błędy) | Wyższy % błędu |
| 4 | Piwowar | 80% | ✅ | ✅ | Może podejmować decyzje procesowe |
| ⭐ | Nadpracownik | 120% | ✅ | ✅ | Wyrósł z poziomu 1 — pełne kompetencje |

*Gracz może przypisać pakowacza/rozlewnika do warzelni — gra wyświetla ostrzeżenie, ale nie blokuje. Konsekwencje są poważne (wysoki % błędu, ryzyko zepsutej partii).

### Mechanika błędów
- Każdy pracownik wykonuje zadanie z prawdopodobieństwem błędu zależnym od poziomu
- Błąd = zmiana parametru piwa lub opóźnienie
- Poziom 4 może reagować na zdarzenia decyzyjne zamiast gracza, ale rzadziej osiąga bonus

### Zatrudnianie i rozwój
- Ogłoszenie przez tablicę w mieście lub social media in-game
- Wypłata tygodniowa — wyższy poziom = wyższa kwota
- **Awans organiczny** — długi staż = szansa na awans o poziom
- **Kurs** — jednorazowy koszt, gwarantowany awans
- Pakowacz awansujący przez wszystkie poziomy = Nadpracownik

---

## 10. Postęp i endgame

### Skala browaru (5 etapów)

| Etap | Nazwa | Charakterystyka |
|---|---|---|
| 1 | Browar domowy | 1 fermentator, sprzedaż bezpośrednia, wszystko ręcznie |
| 2 | Browar rzemieślniczy | 2-3 fermentatory, lokalny bar/restauracja, pierwszy pracownik |
| 3 | Browar regionalny | Pełna linia rozlewu, dystrybucja, kilku pracowników |
| 4 | Browar przemysłowy | Automatyzacja, eksport, kilkanaście tanków równolegle |
| 5 | Koncern | Przejęcia, white-label, browar działa bez gracza |

### System odblokowania
Gracz sam decyduje co kupić za zyski:
- **Sprzęt** — nowe tanki (i ich wydajność), lepsza linia rozlewu, pasteryzator tunelowy
- **Przestrzeń** — rozbudowa terenu browaru
- **Licencje** — wyższe ABV, eksport, sieci handlowe
- **Receptury** — nowe style odkrywane przez eksperymenty lub kupowane od NPC

### Pętle czasu
- **Dzień** — zarządzanie operacyjne (tanki, pracownicy, dostawy)
- **Tydzień** — wypłaty, kontrakty, trendy social media
- **Sezon** — trendy rynkowe, festiwale, dostępność składników
- **Rok** — nowe licencje, eventy cykliczne, przegląd postępu

### Endgame — "Samograj"
Na etapie 5 browar może działać bez ciągłego udziału gracza:
- Piwowar (poziom 4 lub nadpracownik) prowadzi produkcję autonomicznie
- Gracz zarządza strategicznie — kontrakty, przejęcia, nowe rynki
- Możliwość otwarcia drugiego browaru w innej lokalizacji

### New Game+ — "Nowy Rozdział"
Po endgame gracz wybiera nową lokalizację i startuje od zera z jednym bonusem:

| Bonus | Opis |
|---|---|
| Kapitał | Startowe pieniądze z poprzedniej gry |
| Doświadczenie | Odblokowane receptury, ulepszone umiejętności gracza |
| Reputacja | Rozpoznawalna marka — klienci od razu ufają produktom |

---

## 11. Zakres MVP (rdzeń gry)

Poniższe elementy stanowią rdzeń — reszta dodawana w kolejnych iteracjach:

- [ ] Jeden kompletny cykl warzenia z parametrami
- [ ] System tanków z myciem i transferem
- [ ] Mapa browaru z fizycznymi obiektami
- [ ] Mapa miasteczka z podstawowymi NPC
- [ ] Ekonomia: zakup składników, sprzedaż piwa, jeden kanał dystrybucji
- [ ] System pracowników (poziomy 1-4)
- [ ] Trendy rynkowe (social media in-game)
- [ ] Jedna lokalizacja startowa
- [ ] Postęp przez 3 etapy skali browaru
