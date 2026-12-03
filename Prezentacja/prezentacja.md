---
title: "Boidy: replikacja modelu stada"
subtitle: "Separacja, wyrównanie, spójność i zwiadowcy (bias) w Unity"
author: "Imię Nazwisko"
institute: "Fizyka systemów złożonych, F2: projekt replikacji"
date: "grudzień 2026"
lang: pl
aspectratio: 169
theme: Madrid
colortheme: default
navigation: horizontal
header-includes:
  - \setbeamertemplate{navigation symbols}{}
  - \setbeamertemplate{caption}{\raggedright\insertcaption\par}
---

# Wstęp

## Czym są boidy?

:::: {.columns}
::: {.column width="45%"}
- Reynolds (1987): *bird-oid objects*
- każdy agent widzi **tylko sąsiadów**
- 3 lokalne reguły $\Rightarrow$ globalne stado
- emergencja: nikt nie steruje stadem
:::
::: {.column width="55%"}
![](img/src_flock.png){width=100%}
:::
::::

::: notes
Boidy to klasyczny model agentowy. Nie ma lidera ani globalnej informacji: każdy boid reaguje tylko na sąsiadów w swoim zasięgu widzenia. Mimo to powstaje zachowanie przypominające ławice ryb i murmuracje szpaków.
:::

## Źródło replikacji

- **V. Hunter Adams**, *Boids algorithm, augmented for distributed consensus*,
  Cornell ECE 4760/5730
  \newline {\small\url{https://vanhunteradams.com/Pico/Animal_Movement/Boids-algorithm.html}}
- algorytm + **konkretne wartości parametrów** + film z symulacji (RP2040, VGA)
- rozszerzenie o **zwiadowców** wg Couzin i in., *Nature* 433 (2005):
  część osobników „wie”, dokąd lecieć

::: notes
Wybraliśmy to źródło, bo podaje kompletny pseudokod i wartości parametrów użyte w filmie, więc można porównać wynik 1:1. Bias pochodzi z pracy Couzina o podejmowaniu decyzji w grupach zwierząt.
:::

# Model

## Stan i sąsiedztwo

:::: {.columns}
::: {.column width="50%"}
- stan boida: $\mathbf{x}_i,\ \mathbf{v}_i$
- **zasięg widzenia** $r_v$: wyrównanie + spójność
- **strefa ochronna** $r_p < r_v$: separacja
- boid w $r_p$ nie liczy się do średnich
:::
::: {.column width="50%"}
![](img/src_separation.png){height=65%}
:::
::::

::: notes
Dwa okręgi: wewnętrzny to przestrzeń osobista, zewnętrzny to zasięg widzenia. Ważny szczegół z pseudokodu: sąsiad w strefie ochronnej wpływa tylko na separację, nie wchodzi do średniej pozycji ani prędkości.
:::

## Reguła 1: separacja

:::: {.columns}
::: {.column width="50%"}
$$
\mathbf{v}_i \mathrel{+}= k_{avoid}\sum_{|\mathbf{x}_i-\mathbf{x}_j|<r_p} (\mathbf{x}_i-\mathbf{x}_j)
$$

„odsuń się od zbyt bliskich”
:::
::: {.column width="50%"}
![](img/src_separation.png){height=60%}
:::
::::

## Reguła 2: wyrównanie (alignment)

:::: {.columns}
::: {.column width="50%"}
$$
\mathbf{v}_i \mathrel{+}= k_{match}\,\big(\bar{\mathbf{v}}_{r_v} - \mathbf{v}_i\big)
$$

„leć jak sąsiedzi”
:::
::: {.column width="50%"}
![](img/src_alignment.png){height=60%}
:::
::::

## Reguła 3: spójność (cohesion)

:::: {.columns}
::: {.column width="50%"}
$$
\mathbf{v}_i \mathrel{+}= k_{center}\,\big(\bar{\mathbf{x}}_{r_v} - \mathbf{x}_i\big)
$$

„leć do środka grupy”
:::
::: {.column width="50%"}
![](img/src_cohesion.png){height=60%}
:::
::::

## Wewnętrzny margines i limity prędkości

:::: {.columns}
::: {.column width="55%"}
\small
```
if x < leftmargin:   vx += turnfactor
if x > rightmargin:  vx -= turnfactor
if y > bottommargin: vy -= turnfactor
if y < topmargin:    vy += turnfactor
```

- margines: prostokąt **wewnątrz** obszaru (100 px od krawędzi)
- poza nim: co klatkę stała poprawka $\Rightarrow$ zawracanie po łuku
- $v_{min} \le |\mathbf{v}_i| \le v_{max}$ (clamp)
:::
::: {.column width="45%"}
![](img/src_edges.png){height=60%}
:::
::::

::: notes
Margines to wewnętrzny prostokąt, a nie krawędź obszaru. Dopóki boid jest poza nim, co klatkę dostaje stałą poprawkę prędkości turnfactor w stronę środka, niezależnie w każdej osi. Dlatego nie odbija się, tylko zawraca łukiem, a promień skrętu zależy od turnfactor. Minimalna prędkość odpowiada temu, że ptaki w locie nigdy się nie zatrzymują.
:::

## Bias: zwiadowcy (Couzin 2005)

- dwie grupy zwiadowców: **prawo** ($s=+1$) i **lewo** ($s=-1$)
$$
v_x \leftarrow (1-b)\,v_x + b\,s
$$
- $b$ = `biasval` (mały, np. $0{,}001$ na klatkę)
- wersja ECE 5730: $b$ rośnie o `bias_increment`, gdy zwiadowca leci „w swoją stronę”, do `maxbias`
- pytanie: czy **mała grupa poinformowanych** poprowadzi całe stado?


# Implementacja

## Nasza implementacja (Unity, C#)

- `BoidsManager`: jeden krok = `FixedUpdate`, $\Delta t = 0{,}02$ s
- **migawka stanu**: wszystkie boidy liczą krok z tych samych danych
- **KD-drzewo**: sąsiedzi w promieniu zamiast $O(N^2)$
- 3D lub 2D (`boundsSize.y = 0` blokuje oś)
- **presety** (`ScriptableObject`): zapis/wczytanie zestawu parametrów

::: notes
W źródle boidy aktualizowane są po kolei w miejscu, więc późniejsze boidy widzą już zaktualizowane pozycje wcześniejszych. U nas jest aktualizacja synchroniczna, co jest czystsze fizycznie. KD-drzewo przebudowywane jest co krok.
:::

## Scena 1: akwarium 3D

![](img/akwarium_3d.png){width=85%}

::: notes
100 ryb, zbiornik 20x20x20, preset Akwarium. Kolorowe ryby to zwiadowcy: pomarańczowe ciągną w prawo, niebieskie w lewo. Strzałki pokazują kierunki biasu.
:::

## Scena 2: klucz F-16

![](img/f16_szyk.png){width=85%}

::: notes
Ten sam BoidsManager, tylko inny prefab i preset: 20 samolotów, większa strefa ochronna i silniejsze wyrównanie, więc powstaje coś na kształt szyku.
:::

# Replikacja

## Przeliczenie jednostek: piksele/klatkę $\to$ jednostki/s

- źródło: $\Delta t = 1$ klatka
- my: $\Delta t = 0{,}02$
::: notes
U nas prędkość zmienia się o przyspieszenie razy dt, a w źródle o samą wartość na klatkę. Stąd współczynniki działające na odległości dzielimy przez dt kwadrat, a działające na prędkości przez dt. Preset nazywa się Replikacja2D-Adams.
:::

## Oryginał vs nasza replikacja

:::: {.columns}
::: {.column width="50%"}
[![](img/src_video_thumb.jpg){width=100%}](https://www.youtube.com/watch?v=Yqq5_NW-YZs)

\centering\small Adams, RP2040 + VGA \newline
\url{https://youtu.be/Yqq5_NW-YZs}
:::
::: {.column width="50%"}
![](img/replikacja_2d.png){width=100%}

\centering\small Unity, 300 boidów, te same parametry
:::
::::

::: notes
Tu puszczamy film z oryginału, kliknięcie w miniaturę go otwiera. Biała ramka to margines, w którym działa turnfactor, w obu przypadkach. Widać to samo zachowanie: zwarta, wydłużona ławica zawraca łukiem w marginesie, a część boidów wylatuje za ramkę.
:::

## Ta sama dynamika w czasie

:::: {.columns}
::: {.column width="50%"}
![](img/replikacja_2d.png){width=100%}

\centering\small $t$
:::
::: {.column width="50%"}
![](img/replikacja_2d_b.png){width=100%}

\centering\small $t + 4$ s
:::
::::


# Weryfikacja

## Sanity check: wyłączamy wyrównanie i spójność

:::: {.columns}
::: {.column width="50%"}
![](img/replikacja_2d.png){width=100%}

\centering pełny model: $\varphi = 0{,}97$
:::
::: {.column width="50%"}
![](img/test_tylko_separacja.png){width=100%}

\centering tylko separacja: $\varphi = 0{,}06$
:::
::::

$\Rightarrow$ stado znika, zostaje „gaz” boidów, czyli reguły działają tak, jak powinny

## Wpływ jednego parametru: zasięg widzenia $r_v$

:::: {.columns}
::: {.column width="50%"}
![](img/akwarium_3d.png){width=100%}

\centering $r_v = 10$: duże ławice
:::
::: {.column width="50%"}
![](img/akwarium_maly_range.png){width=100%}

\centering $r_v = 1$: wiele małych grup
:::
::::

::: notes
Presety Akwarium i Akwarium-MalyRange różnią się tylko zasięgiem widzenia i strefą ochronną. Przy mniejszym zasięgu boidy nie widzą dalszych grup, więc stado rozpada się na wiele małych klastrów.
:::

## Zwiadowcy: 10% stada zna kierunek

:::: {.columns}
::: {.column width="55%"}
![](img/replikacja_2d_bias.png){width=100%}
:::
::: {.column width="45%"}
- 60 z 300 boidów ciągnie w **prawo**, 60 w **lewo**
- $b = 12$.
- niebieskie zbieraja sie po lewej, pomaranczowe po prawej 
:::
::::


## Źródła

\small

- V. H. Adams, *Boids algorithm, augmented for distributed consensus*, Cornell ECE 4760/5730,
  \url{https://vanhunteradams.com/Pico/Animal_Movement/Boids-algorithm.html}
- V. H. Adams, *Boids animation on VGA using RP2040* (film),
  \url{https://www.youtube.com/watch?v=Yqq5_NW-YZs}
- C. W. Reynolds, *Flocks, herds and schools: a distributed behavioral model*, SIGGRAPH (1987)
- I. D. Couzin, J. Krause, N. R. Franks, S. A. Levin, *Effective leadership and decision-making in animal groups on the move*, Nature 433, 513–516 (2005)
