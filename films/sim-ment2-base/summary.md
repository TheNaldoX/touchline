# Simulation `ment2-base`

## CoreTests

1536/1536 tests réussis en 43s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.73 | 2.73 / 2.81 / 2.71 / 2.54 / 2.63 / 2.82 / 2.87 / 2.70 | 2,5 – 3,0 | OK |
| xG | 2.57 | 2.63 / 2.54 / 2.55 / 2.48 / 2.55 / 2.59 / 2.63 / 2.60 | ~2,6 |  |
| Tirs | 23.22 | 23.43 / 22.90 / 23.20 / 22.45 / 23.69 / 23.10 / 23.66 / 23.33 | 22 – 28 | OK |
| Tirs cadrés | 7.67 | 7.61 / 7.66 / 7.70 / 7.48 / 7.73 / 7.57 / 7.91 / 7.69 | 7 – 10 | OK |
| Corners | 8.36 | 8.39 / 8.22 / 8.64 / 8.06 / 8.42 / 8.06 / 8.34 / 8.73 | 8 – 11 | OK |
| Fautes | 20.91 | 20.94 / 20.98 / 20.79 / 21.29 / 20.55 / 21.31 / 20.52 / 20.92 | 20 – 26 | OK |
| Cartons jaunes | 3.69 | 3.63 / 3.79 / 3.46 / 4.00 / 3.70 / 3.79 / 3.58 / 3.61 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.10 / 0.06 / 0.11 / 0.10 / 0.09 / 0.07 / 0.10 | ~0,1 |  |
| Penalties | 0.24 | 0.29 / 0.21 / 0.25 / 0.22 / 0.21 / 0.24 / 0.27 / 0.25 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.51 | 4.54 / 4.48 / 4.41 / 4.54 / 4.59 / 4.51 / 4.49 / 4.56 | 3 – 5 | OK |
| Touches | 49.13 | 49.33 / 48.90 / 49.55 / 48.59 / 49.13 / 49.41 / 49.17 / 48.97 | 35 – 50 | OK |
| Sorties de but | 14.93 | 15.15 / 14.83 / 15.07 / 14.49 / 14.99 / 14.82 / 15.05 / 15.05 | 14 – 20 | OK |
| Coups francs | 25.19 | 25.20 / 25.26 / 24.94 / 25.61 / 24.93 / 25.58 / 24.74 / 25.23 | 20 – 26 | OK |
| Passes | 848.54 | 844.19 / 850.60 / 842.98 / 862.87 / 850.10 / 843.79 / 849.76 / 844.06 | 800 – 1000 | OK |
| Réussite passes % | 76.97 | 76.81 / 76.98 / 76.90 / 77.17 / 77.05 / 76.88 / 77.00 / 76.96 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.7 | 52.0 / 59.6 / 56.2 / 52.5 / 63.3 / 70.2 / 63.0 / 60.7 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 55.0 / 54.9 / 55.0 / 55.4 / 55.8 / 55.9 / 55.0 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 43.1 | 26.3 | 1.43 | 1.15 |
| 3–6 | 661 | 51.1 | 23.7 | 1.71 | 1.00 |
| 6–10 | 312 | 70.8 | 16.0 | 2.33 | 0.76 |
| 10–+ | 104 | 80.8 | 15.4 | 2.88 | 0.61 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 317 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.30 | 1.59 | +0.296 ± 0.051 |
| Buts contre | 1.16 | 1.23 | +0.064 ± 0.045 |
| Différence de buts | 0.13 | 0.37 | +0.232 ± 0.067 |
| xG pour | 1.19 | 1.59 | +0.401 ± 0.027 |
| xG contre | 1.10 | 1.19 | +0.091 ± 0.022 |
| Tirs pour | 10.24 | 14.77 | +4.524 ± 0.165 |
| Tirs contre | 10.07 | 11.98 | +1.909 ± 0.147 |
| Possession % | 52.69 | 53.53 | +0.845 ± 0.175 |
| Passes réussies % | 78.73 | 76.89 | -1.840 ± 0.091 |
| Centres | 20.05 | 24.25 | +4.199 ± 0.259 |
| Passes profondeur subies | 6.67 | 14.43 | +7.758 ± 0.175 |
| Hors-jeu adverses | 1.88 | 2.92 | +1.036 ± 0.068 |
| Récupérations | 100.85 | 107.24 | +6.388 ± 0.369 |
| Récupérations hautes | 14.56 | 19.89 | +5.336 ± 0.218 |
| Fautes | 10.87 | 9.19 | -1.675 ± 0.134 |
| Condition finale % | 91.87 | 92.50 | +0.624 ± 0.027 |
| Distance courue km | 101.97 | 95.35 | -6.620 ± 0.268 |
| Tirs >20 m | 1.92 | 4.66 | +2.743 ± 0.084 |
| xG >20 m | 0.07 | 0.14 | +0.068 ± 0.003 |
| Buts >20 m | 0.04 | 0.06 | +0.013 ± 0.010 |
| xG <=20 m | 1.12 | 1.45 | +0.332 ± 0.027 |
| Buts <=20 m | 1.02 | 1.25 | +0.233 ± 0.045 |
| Contre-attaques subies | 0.71 | 0.62 | -0.092 ± 0.037 |
| Tirs sur contre subis | 0.06 | 0.06 | -0.002 ± 0.010 |
| Profondeur adv. contrôlées | 3.25 | 7.61 | +4.357 ± 0.113 |
| Profondeur adv. hors-jeu | 0.65 | 1.41 | +0.769 ± 0.044 |
| Profondeur adv. coupées | 1.95 | 3.40 | +1.453 ± 0.079 |
| Profondeur adv. puis tir 5 s | 0.23 | 0.79 | +0.561 ± 0.033 |
| Profondeur adv. contrôlées loin | 2.86 | 7.07 | +4.205 ± 0.109 |

Différence de buts par graine : +0.33 / +0.12 / +0.17 / +0.28 / +0.19 / +0.41 / +0.22 / +0.21 / +0.20 / +0.10 / +0.10 / +0.23 / +0.31 / +0.14 / +0.47 / +0.24 / +0.21 / +0.32 / +0.23 / +0.17
