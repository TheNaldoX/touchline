# Simulation `ment2-v5`

## CoreTests

1556/1556 tests réussis en 40s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.69 | 2.77 / 2.63 / 2.70 / 2.72 / 2.48 / 2.78 / 2.82 / 2.63 | 2,5 – 3,0 | OK |
| xG | 2.55 | 2.60 / 2.50 / 2.63 / 2.47 / 2.44 / 2.60 / 2.59 / 2.56 | ~2,6 |  |
| Tirs | 22.91 | 23.20 / 22.62 / 23.10 / 22.01 / 22.52 / 23.08 / 23.48 / 23.25 | 22 – 28 | OK |
| Tirs cadrés | 7.33 | 7.43 / 7.27 / 7.28 / 7.21 / 7.04 / 7.41 / 7.56 / 7.40 | 7 – 10 | OK |
| Corners | 8.29 | 8.08 / 8.13 / 8.40 / 8.64 / 8.23 / 7.84 / 8.67 / 8.31 | 8 – 11 | OK |
| Fautes | 21.05 | 21.26 / 21.10 / 21.00 / 21.03 / 20.83 / 20.95 / 21.15 / 21.05 | 20 – 26 | OK |
| Cartons jaunes | 3.70 | 3.65 / 3.75 / 3.75 / 3.74 / 3.73 / 3.64 / 3.66 / 3.67 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.13 / 0.10 / 0.09 / 0.10 / 0.10 / 0.08 / 0.08 / 0.10 | ~0,1 |  |
| Penalties | 0.26 | 0.30 / 0.26 / 0.26 / 0.25 / 0.22 / 0.28 / 0.28 / 0.23 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.42 | 4.49 / 4.55 / 4.41 / 4.32 / 4.28 / 4.58 / 4.46 / 4.26 | 3 – 5 | OK |
| Touches | 48.81 | 48.53 / 48.48 / 49.97 / 47.83 / 49.33 / 49.15 / 47.63 / 49.59 | 35 – 50 | OK |
| Sorties de but | 16.01 | 16.50 / 15.98 / 15.96 / 15.58 / 16.16 / 15.88 / 16.21 / 15.83 | 14 – 20 | OK |
| Coups francs | 25.20 | 25.45 / 25.38 / 25.15 / 25.10 / 24.89 / 25.25 / 25.32 / 25.08 | 20 – 26 | OK |
| Passes | 844.88 | 838.94 / 849.76 / 836.67 / 856.67 / 842.06 / 847.42 / 842.23 / 845.26 | 800 – 1000 | OK |
| Réussite passes % | 77.01 | 76.97 / 77.06 / 76.84 / 77.09 / 77.06 / 77.11 / 77.04 / 76.88 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 60.4 | 61.6 / 56.6 / 63.2 / 60.8 / 57.0 / 63.1 / 59.1 / 61.5 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.1 / 55.2 / 55.1 / 54.8 / 55.0 / 56.1 / 54.7 / 55.3 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 45.2 | 24.0 | 1.41 | 1.13 |
| 3–6 | 661 | 54.3 | 21.0 | 1.69 | 0.97 |
| 6–10 | 312 | 66.3 | 17.9 | 2.28 | 0.92 |
| 10–+ | 104 | 81.7 | 12.5 | 2.81 | 0.59 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 7 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 314 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.22 | 1.56 | +0.342 ± 0.050 |
| Buts contre | 1.13 | 1.22 | +0.091 ± 0.045 |
| Différence de buts | 0.09 | 0.34 | +0.251 ± 0.067 |
| xG pour | 1.16 | 1.56 | +0.403 ± 0.026 |
| xG contre | 1.07 | 1.15 | +0.082 ± 0.022 |
| Tirs pour | 10.06 | 14.62 | +4.551 ± 0.158 |
| Tirs contre | 9.84 | 11.68 | +1.842 ± 0.147 |
| Possession % | 52.65 | 53.54 | +0.891 ± 0.172 |
| Passes réussies % | 78.77 | 76.91 | -1.857 ± 0.090 |
| Centres | 19.77 | 24.22 | +4.446 ± 0.256 |
| Passes profondeur subies | 6.65 | 14.29 | +7.639 ± 0.174 |
| Hors-jeu adverses | 1.84 | 2.79 | +0.947 ± 0.067 |
| Récupérations | 100.46 | 106.77 | +6.317 ± 0.349 |
| Récupérations hautes | 14.47 | 19.75 | +5.280 ± 0.217 |
| Fautes | 10.77 | 9.08 | -1.690 ± 0.131 |
| Condition finale % | 91.92 | 92.54 | +0.627 ± 0.026 |
| Distance courue km | 101.51 | 94.80 | -6.711 ± 0.260 |
| Tirs >20 m | 1.92 | 4.73 | +2.812 ± 0.084 |
| xG >20 m | 0.07 | 0.14 | +0.071 ± 0.003 |
| Buts >20 m | 0.08 | 0.14 | +0.060 ± 0.015 |
| xG <=20 m | 1.09 | 1.43 | +0.332 ± 0.026 |
| Buts <=20 m | 1.01 | 1.26 | +0.245 ± 0.045 |
| Contre-attaques subies | 0.72 | 0.62 | -0.104 ± 0.037 |
| Tirs sur contre subis | 0.05 | 0.05 | -0.001 ± 0.010 |
| Profondeur adv. contrôlées | 3.26 | 7.53 | +4.267 ± 0.114 |
| Profondeur adv. hors-jeu | 0.64 | 1.38 | +0.737 ± 0.045 |
| Profondeur adv. coupées | 1.94 | 3.38 | +1.442 ± 0.078 |
| Profondeur adv. puis tir 5 s | 0.21 | 0.76 | +0.546 ± 0.032 |
| Profondeur adv. contrôlées loin | 2.89 | 7.00 | +4.112 ± 0.109 |

Différence de buts par graine : +0.43 / +0.09 / +0.42 / +0.06 / +0.30 / +0.46 / +0.14 / +0.34 / +0.30 / +0.01 / +0.28 / +0.17 / +0.08 / +0.39 / +0.24 / +0.34 / +0.32 / +0.33 / +0.29 / +0.03
