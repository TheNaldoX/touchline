# Simulation `ment3-v7`

## CoreTests

1541/1541 tests réussis en 61s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.92 | 2.89 / 2.86 / 2.89 / 2.94 / 3.00 / 2.98 / 3.00 / 2.83 | 2,5 – 3,0 | OK |
| xG | 2.60 | 2.56 / 2.51 / 2.69 / 2.54 / 2.63 / 2.63 / 2.69 / 2.56 | ~2,6 |  |
| Tirs | 23.19 | 22.97 / 23.14 / 23.77 / 22.74 / 23.36 / 23.30 / 23.52 / 22.69 | 22 – 28 | OK |
| Tirs cadrés | 7.84 | 7.56 / 7.73 / 8.11 / 7.76 / 7.87 / 8.16 / 8.00 / 7.56 | 7 – 10 | OK |
| Corners | 7.95 | 8.05 / 7.89 / 7.82 / 7.57 / 8.45 / 7.92 / 7.92 / 7.96 | 8 – 11 | BAS |
| Fautes | 20.96 | 20.91 / 21.04 / 20.89 / 21.54 / 20.61 / 20.73 / 21.10 / 20.83 | 20 – 26 | OK |
| Cartons jaunes | 3.75 | 3.57 / 3.84 / 3.86 / 3.68 / 3.91 / 3.65 / 3.79 / 3.69 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.08 / 0.10 / 0.11 / 0.08 / 0.09 / 0.10 / 0.11 / 0.09 | ~0,1 |  |
| Penalties | 0.26 | 0.27 / 0.24 / 0.24 / 0.29 / 0.24 / 0.26 / 0.33 / 0.24 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.40 | 4.43 / 4.51 / 4.44 / 4.34 / 4.48 / 4.35 / 4.42 / 4.22 | 3 – 5 | OK |
| Touches | 49.35 | 49.23 / 48.21 / 49.95 / 48.29 / 50.14 / 50.04 / 49.54 / 49.41 | 35 – 50 | OK |
| Sorties de but | 14.76 | 14.59 / 15.08 / 15.08 / 14.19 / 14.62 / 14.61 / 14.97 / 14.93 | 14 – 20 | OK |
| Coups francs | 25.09 | 25.07 / 25.32 / 25.09 / 25.59 / 24.85 / 24.83 / 25.19 / 24.81 | 20 – 26 | OK |
| Passes | 849.64 | 850.74 / 854.53 / 845.28 / 862.28 / 843.04 / 844.19 / 844.56 / 852.48 | 800 – 1000 | OK |
| Réussite passes % | 76.93 | 76.80 / 77.08 / 76.85 / 77.25 / 76.87 / 76.86 / 76.79 / 76.91 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 60.6 | 59.6 / 61.0 / 57.6 / 65.8 / 62.5 / 61.7 / 56.7 / 60.0 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 54.7 / 55.2 / 55.2 / 55.0 / 55.7 / 56.0 / 55.1 / 54.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 43.7 | 23.7 | 1.51 | 1.20 |
| 3–6 | 661 | 55.8 | 20.6 | 1.87 | 1.08 |
| 6–10 | 312 | 66.7 | 14.7 | 2.42 | 0.96 |
| 10–+ | 104 | 72.1 | 15.4 | 3.00 | 0.82 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 12 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 319 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.33 | 1.67 | +0.347 ± 0.052 |
| Buts contre | 1.21 | 1.35 | +0.142 ± 0.047 |
| Différence de buts | 0.12 | 0.32 | +0.204 ± 0.070 |
| xG pour | 1.19 | 1.59 | +0.402 ± 0.027 |
| xG contre | 1.08 | 1.20 | +0.116 ± 0.022 |
| Tirs pour | 10.26 | 14.78 | +4.525 ± 0.164 |
| Tirs contre | 10.03 | 11.96 | +1.923 ± 0.147 |
| Possession % | 52.84 | 53.40 | +0.562 ± 0.173 |
| Passes réussies % | 78.84 | 76.88 | -1.961 ± 0.088 |
| Centres | 19.63 | 24.25 | +4.617 ± 0.250 |
| Passes profondeur subies | 6.73 | 14.43 | +7.694 ± 0.178 |
| Hors-jeu adverses | 1.84 | 2.89 | +1.047 ± 0.067 |
| Récupérations | 101.39 | 107.56 | +6.165 ± 0.358 |
| Récupérations hautes | 14.68 | 19.96 | +5.284 ± 0.217 |
| Fautes | 10.87 | 9.18 | -1.694 ± 0.133 |
| Condition finale % | 91.84 | 92.47 | +0.634 ± 0.026 |
| Distance courue km | 102.44 | 95.72 | -6.719 ± 0.257 |
| Tirs >20 m | 1.95 | 4.70 | +2.757 ± 0.084 |
| xG >20 m | 0.07 | 0.14 | +0.068 ± 0.003 |
| Buts >20 m | 0.06 | 0.10 | +0.032 ± 0.012 |
| xG <=20 m | 1.12 | 1.46 | +0.333 ± 0.027 |
| Buts <=20 m | 1.03 | 1.30 | +0.267 ± 0.046 |
| Contre-attaques subies | 0.74 | 0.65 | -0.097 ± 0.038 |
| Tirs sur contre subis | 0.06 | 0.05 | -0.004 ± 0.010 |
| Profondeur adv. contrôlées | 3.32 | 7.59 | +4.269 ± 0.114 |
| Profondeur adv. hors-jeu | 0.64 | 1.42 | +0.780 ± 0.045 |
| Profondeur adv. coupées | 1.95 | 3.39 | +1.436 ± 0.078 |
| Profondeur adv. puis tir 5 s | 0.22 | 0.76 | +0.537 ± 0.033 |
| Profondeur adv. contrôlées loin | 2.93 | 7.08 | +4.151 ± 0.110 |

Différence de buts par graine : -0.24 / +0.14 / -0.02 / +0.56 / +0.09 / +0.31 / +0.12 / +0.03 / +0.35 / +0.27 / +0.20 / +0.30 / +0.34 / +0.17 / +0.04 / +0.04 / +0.56 / +0.23 / +0.36 / +0.23
