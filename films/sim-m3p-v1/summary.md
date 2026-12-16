# Simulation `m3p-v1`

## CoreTests

1571/1571 tests réussis en 39s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.58 | 2.70 / 2.45 / 2.50 / 2.48 / 2.55 / 2.59 / 2.78 / 2.61 | 2,5 – 3,0 | OK |
| xG | 2.55 | 2.59 / 2.48 / 2.64 / 2.49 / 2.51 / 2.57 / 2.66 / 2.49 | ~2,6 |  |
| Tirs | 23.20 | 23.33 / 23.07 / 23.69 / 22.50 / 23.01 / 23.42 / 24.00 / 22.56 | 22 – 28 | OK |
| Tirs cadrés | 7.69 | 7.76 / 7.58 / 7.73 / 7.37 / 7.61 / 7.79 / 8.01 / 7.67 | 7 – 10 | OK |
| Corners | 8.47 | 8.18 / 8.81 / 8.80 / 8.40 / 8.43 / 8.69 / 8.29 / 8.15 | 8 – 11 | OK |
| Fautes | 21.20 | 21.29 / 20.90 / 21.02 / 21.65 / 21.43 / 20.81 / 20.90 / 21.61 | 20 – 26 | OK |
| Cartons jaunes | 3.78 | 3.74 / 3.63 / 3.76 / 3.85 / 3.85 / 3.83 / 3.87 / 3.70 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.08 / 0.11 / 0.10 / 0.09 / 0.11 / 0.09 / 0.09 / 0.11 | ~0,1 |  |
| Penalties | 0.26 | 0.30 / 0.22 / 0.25 / 0.27 / 0.28 / 0.21 / 0.25 / 0.26 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.35 | 4.40 / 4.26 / 4.28 / 4.23 / 4.19 / 4.51 / 4.59 / 4.32 | 3 – 5 | OK |
| Touches | 48.43 | 48.58 / 47.77 / 49.07 / 47.59 / 48.58 / 49.17 / 47.93 / 48.74 | 35 – 50 | OK |
| Sorties de but | 16.16 | 16.27 / 16.24 / 16.61 / 15.70 / 16.28 / 16.11 / 16.00 / 16.07 | 14 – 20 | OK |
| Coups francs | 25.30 | 25.39 / 24.94 / 25.06 / 25.61 / 25.35 / 25.11 / 25.24 / 25.67 | 20 – 26 | OK |
| Passes | 846.82 | 844.15 / 851.13 / 837.99 / 857.49 / 846.43 / 841.25 / 848.78 / 847.32 | 800 – 1000 | OK |
| Réussite passes % | 77.01 | 76.90 / 77.17 / 76.66 / 77.26 / 77.04 / 76.80 / 77.19 / 77.07 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.6 | 56.9 / 55.1 / 56.2 / 55.0 / 53.9 / 56.7 / 66.1 / 68.9 | 52 – 62 | OK |
| Possession du favori % | 55.0 | 54.9 / 54.5 / 54.5 / 54.6 / 55.2 / 56.0 / 55.3 / 54.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 40.0 | 26.2 | 1.30 | 1.09 |
| 3–6 | 661 | 53.1 | 22.2 | 1.70 | 0.95 |
| 6–10 | 312 | 64.7 | 19.9 | 2.17 | 0.84 |
| 10–+ | 104 | 75.0 | 14.4 | 2.54 | 0.72 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 238 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.20 | 1.55 | +0.349 ± 0.049 |
| Buts contre | 1.06 | 1.24 | +0.184 ± 0.044 |
| Différence de buts | 0.14 | 0.31 | +0.165 ± 0.065 |
| xG pour | 1.16 | 1.56 | +0.402 ± 0.026 |
| xG contre | 1.07 | 1.17 | +0.098 ± 0.022 |
| Tirs pour | 10.01 | 14.74 | +4.733 ± 0.163 |
| Tirs contre | 9.98 | 11.84 | +1.861 ± 0.141 |
| Possession % | 52.68 | 53.48 | +0.800 ± 0.174 |
| Passes réussies % | 78.79 | 76.87 | -1.920 ± 0.089 |
| Centres | 19.97 | 24.41 | +4.439 ± 0.252 |
| Passes profondeur subies | 6.53 | 14.17 | +7.631 ± 0.173 |
| Hors-jeu adverses | 1.84 | 2.80 | +0.956 ± 0.067 |
| Récupérations | 98.97 | 105.16 | +6.195 ± 0.357 |
| Récupérations hautes | 13.99 | 19.29 | +5.295 ± 0.209 |
| Fautes | 10.83 | 9.07 | -1.762 ± 0.130 |
| Condition finale % | 91.92 | 92.55 | +0.630 ± 0.025 |
| Distance courue km | 101.42 | 94.66 | -6.761 ± 0.253 |
| Tirs >20 m | 1.91 | 4.80 | +2.885 ± 0.084 |
| xG >20 m | 0.07 | 0.14 | +0.072 ± 0.003 |
| Buts >20 m | 0.08 | 0.14 | +0.056 ± 0.015 |
| xG <=20 m | 1.09 | 1.42 | +0.330 ± 0.026 |
| Buts <=20 m | 1.05 | 1.33 | +0.277 ± 0.046 |
| Contre-attaques subies | 0.74 | 0.61 | -0.128 ± 0.037 |
| Tirs sur contre subis | 0.06 | 0.04 | -0.017 ± 0.010 |
| Profondeur adv. contrôlées | 3.21 | 7.49 | +4.279 ± 0.112 |
| Profondeur adv. hors-jeu | 0.63 | 1.37 | +0.738 ± 0.044 |
| Profondeur adv. coupées | 1.89 | 3.37 | +1.477 ± 0.077 |
| Profondeur adv. puis tir 5 s | 0.23 | 0.77 | +0.548 ± 0.033 |
| Profondeur adv. contrôlées loin | 2.83 | 6.97 | +4.143 ± 0.108 |

Différence de buts par graine : +0.18 / +0.26 / +0.38 / -0.04 / +0.28 / +0.32 / +0.12 / +0.21 / +0.24 / +0.33 / -0.12 / +0.10 / -0.15 / +0.17 / +0.23 / -0.01 / +0.35 / +0.14 / +0.09 / +0.23
