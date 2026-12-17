# Simulation `ia-coh-ment`

## CoreTests

1629/1629 tests réussis en 41s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.68 | 2.84 / 2.59 / 2.70 / 2.48 / 2.62 / 2.71 / 2.79 / 2.71 | 2,5 – 3,0 | OK |
| xG | 2.58 | 2.63 / 2.56 / 2.61 / 2.48 / 2.53 / 2.60 / 2.65 / 2.61 | ~2,6 |  |
| Tirs | 23.58 | 23.93 / 23.10 / 23.61 / 22.78 / 23.46 / 23.63 / 24.21 / 23.89 | 22 – 28 | OK |
| Tirs cadrés | 7.84 | 8.02 / 7.62 / 7.85 / 7.42 / 7.68 / 8.06 / 8.09 / 7.96 | 7 – 10 | OK |
| Corners | 8.60 | 8.10 / 8.77 / 8.56 / 8.55 / 8.74 / 8.46 / 8.93 / 8.65 | 8 – 11 | OK |
| Fautes | 20.92 | 20.73 / 21.06 / 21.18 / 21.00 / 20.97 / 20.63 / 20.77 / 21.02 | 20 – 26 | OK |
| Cartons jaunes | 3.80 | 3.69 / 3.87 / 3.77 / 3.93 / 3.75 / 3.83 / 3.73 / 3.82 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.05 / 0.08 / 0.07 / 0.10 / 0.06 / 0.08 / 0.09 / 0.08 | ~0,1 |  |
| Penalties | 0.25 | 0.27 / 0.29 / 0.26 / 0.27 / 0.23 / 0.22 / 0.22 / 0.25 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.34 | 4.45 / 4.45 / 4.33 / 4.33 / 4.26 / 4.20 / 4.45 / 4.26 | 3 – 5 | OK |
| Touches | 48.15 | 47.86 / 47.80 / 49.12 / 47.75 / 48.42 / 48.76 / 47.55 / 47.97 | 35 – 50 | OK |
| Sorties de but | 16.50 | 16.68 / 16.37 / 16.27 / 16.08 / 16.73 / 16.37 / 16.75 / 16.71 | 14 – 20 | OK |
| Coups francs | 25.01 | 24.91 / 25.22 / 25.26 / 25.06 / 25.00 / 24.60 / 25.00 / 25.04 | 20 – 26 | OK |
| Passes | 843.04 | 844.32 / 845.39 / 835.44 / 853.70 / 841.15 / 840.08 / 841.77 / 842.50 | 800 – 1000 | OK |
| Réussite passes % | 77.13 | 77.17 / 77.10 / 77.15 / 77.28 / 77.13 / 77.00 / 77.17 / 77.06 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.2 | 64.4 / 53.7 / 52.1 / 63.3 / 58.6 / 60.3 / 61.4 / 51.9 | 52 – 62 | OK |
| Possession du favori % | 55.0 | 54.6 / 54.8 / 54.9 / 54.4 / 56.1 / 56.0 / 55.0 / 54.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 44.2 | 25.2 | 1.36 | 1.11 |
| 3–6 | 661 | 52.5 | 24.5 | 1.66 | 0.98 |
| 6–10 | 312 | 64.8 | 19.9 | 2.32 | 0.84 |
| 10–+ | 104 | 74.0 | 16.3 | 2.95 | 0.76 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 888,293, humeur 73, capacité 27,549, trésorerie 10,7 M€, dette 0,0 M€, confiance 99, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 927,121, humeur 69, capacité 27,549, trésorerie 22,3 M€, dette 0,0 M€, confiance 80, statut employed
88 matchs joués par le club, 348 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 927,121, humeur 69, capacité 27,549, trésorerie 22,3 M€, dette 0,0 M€, confiance 80, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs jouables avec une ligne sous son minimum : GK 9, DF 31, MF 203, FW 1.
Clubs IA endettés : 40 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 2, eng.3>eng.2 2, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.18 | 1.54 | +0.360 ± 0.048 |
| Buts contre | 1.09 | 1.23 | +0.138 ± 0.045 |
| Différence de buts | 0.09 | 0.31 | +0.223 ± 0.065 |
| xG pour | 1.18 | 1.56 | +0.381 ± 0.026 |
| xG contre | 1.09 | 1.19 | +0.096 ± 0.022 |
| Tirs pour | 10.40 | 15.18 | +4.780 ± 0.170 |
| Tirs contre | 10.23 | 12.12 | +1.895 ± 0.147 |
| Possession % | 52.59 | 53.27 | +0.681 ± 0.167 |
| Passes réussies % | 78.84 | 76.91 | -1.925 ± 0.091 |
| Centres | 20.53 | 24.72 | +4.189 ± 0.259 |
| Passes profondeur subies | 6.29 | 13.79 | +7.498 ± 0.166 |
| Hors-jeu adverses | 1.85 | 2.79 | +0.945 ± 0.066 |
| Récupérations | 97.69 | 104.14 | +6.446 ± 0.351 |
| Récupérations hautes | 13.75 | 19.03 | +5.283 ± 0.212 |
| Fautes | 10.72 | 8.99 | -1.733 ± 0.132 |
| Condition finale % | 91.95 | 92.56 | +0.607 ± 0.025 |
| Distance courue km | 100.97 | 94.53 | -6.440 ± 0.247 |
| Tirs >20 m | 2.02 | 5.20 | +3.180 ± 0.089 |
| xG >20 m | 0.07 | 0.15 | +0.080 ± 0.003 |
| Buts >20 m | 0.07 | 0.15 | +0.073 ± 0.014 |
| xG <=20 m | 1.11 | 1.41 | +0.300 ± 0.026 |
| Buts <=20 m | 1.04 | 1.30 | +0.259 ± 0.045 |
| Contre-attaques subies | 0.73 | 0.59 | -0.140 ± 0.037 |
| Tirs sur contre subis | 0.05 | 0.06 | +0.005 ± 0.010 |
| Profondeur adv. contrôlées | 3.09 | 7.26 | +4.168 ± 0.109 |
| Profondeur adv. hors-jeu | 0.63 | 1.35 | +0.720 ± 0.044 |
| Profondeur adv. coupées | 1.82 | 3.25 | +1.423 ± 0.076 |
| Profondeur adv. puis tir 5 s | 0.22 | 0.81 | +0.591 ± 0.034 |
| Profondeur adv. contrôlées loin | 2.72 | 6.74 | +4.019 ± 0.104 |

Différence de buts par graine : +0.00 / +0.07 / +0.33 / +0.19 / +0.07 / +0.42 / +0.35 / +0.12 / +0.12 / +0.23 / +0.04 / +0.28 / +0.23 / +0.38 / +0.22 / +0.19 / +0.28 / +0.41 / +0.14 / +0.40
