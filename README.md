# boid-my-richard

Symulacja stada (boidy) w Unity, oparta na
[Boids algorithm – V. Hunter Adams, Cornell ECE 4760](https://vanhunteradams.com/Pico/Animal_Movement/Boids-algorithm.html).
Separacja, wyrównanie, spójność, wewnętrzny margines, limity prędkości i zwiadowcy (bias, Couzin 2005).
Działa w 3D i 2D (`boundsSize.y = 0`).

## Uruchomienie

1. Unity **6000.3.29f1** (Unity Hub → *Add project from disk* → ten folder).
2. Otwórz scenę z `Assets/Scenes/`:
   - `AquariumScene` – ryby w akwarium,
   - `F16Scene` – klucz F-16.
3. **Play**.

## Sterowanie

| | |
|---|---|
| PPM + mysz | obrót kamery |
| ŚPM + mysz | przesuwanie |
| kółko | zoom |
| WASD / QE | ruch / góra-dół |
| F | reset kamery |
| suwak | prędkość symulacji 1–100× |

## Presety

Obiekt `BoidsManager` → sekcja **Presety** w Inspectorze → wybierz preset (`Assets/Boids/Presets/`).
`Replikacja2D-Adams` to parametry ze źródła przeliczone na jednostki Unity
(1 px = 0,1 j, 1 klatka = 0,02 s). Do porównania z
[oryginalnym filmem](https://www.youtube.com/watch?v=Yqq5_NW-YZs) wyłącz obiekt `Aquarium`.

## Struktura

- `Assets/Boids/` – `BoidsManager` (model, KD-drzewo), presety, edytor
- `Assets/Aquarium/`, `Assets/Simulation/` – otoczenie, kamera, suwak prędkości
- `Prezentacja/` – slajdy (Beamer, motyw NewPwr; `pdflatex prezentacja.tex`) i screenshoty
