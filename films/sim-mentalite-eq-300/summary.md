# Simulation `mentalite-eq-300`

## CoreTests

1514/1514 tests réussis en 39s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.73 | 2.73 / 2.79 / 2.72 / 2.54 / 2.63 / 2.82 / 2.87 / 2.70 | 2,5 – 3,0 | OK |
| xG | 2.57 | 2.62 / 2.55 / 2.56 / 2.47 / 2.56 / 2.60 / 2.63 / 2.60 | ~2,6 |  |
| Tirs | 23.21 | 23.33 / 22.93 / 23.21 / 22.45 / 23.74 / 23.10 / 23.62 / 23.31 | 22 – 28 | OK |
| Tirs cadrés | 7.66 | 7.59 / 7.66 / 7.71 / 7.49 / 7.73 / 7.56 / 7.88 / 7.69 | 7 – 10 | OK |
| Corners | 8.35 | 8.39 / 8.21 / 8.60 / 8.05 / 8.42 / 8.10 / 8.30 / 8.71 | 8 – 11 | OK |
| Fautes | 20.91 | 20.96 / 20.93 / 20.78 / 21.28 / 20.52 / 21.32 / 20.58 / 20.94 | 20 – 26 | OK |
| Cartons jaunes | 3.70 | 3.65 / 3.80 / 3.46 / 4.01 / 3.69 / 3.78 / 3.59 / 3.61 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.10 / 0.06 / 0.11 / 0.10 / 0.09 / 0.07 / 0.10 | ~0,1 |  |
| Penalties | 0.25 | 0.29 / 0.22 / 0.26 / 0.22 / 0.21 / 0.24 / 0.29 / 0.26 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.52 | 4.55 / 4.48 / 4.41 / 4.55 / 4.58 / 4.52 / 4.51 / 4.56 | 3 – 5 | OK |
| Touches | 49.13 | 49.29 / 49.00 / 49.56 / 48.58 / 49.19 / 49.44 / 49.11 / 48.89 | 35 – 50 | OK |
| Sorties de but | 14.93 | 15.16 / 14.87 / 15.04 / 14.50 / 15.02 / 14.79 / 15.04 / 15.05 | 14 – 20 | OK |
| Coups francs | 25.18 | 25.22 / 25.19 / 24.92 / 25.61 / 24.90 / 25.59 / 24.80 / 25.24 | 20 – 26 | OK |
| Passes | 848.58 | 844.06 / 850.57 / 843.49 / 863.09 / 849.73 / 843.10 / 850.06 / 844.57 | 800 – 1000 | OK |
| Réussite passes % | 76.95 | 76.81 / 76.96 / 76.89 / 77.17 / 77.03 / 76.83 / 76.99 / 76.96 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.6 | 52.4 / 59.6 / 56.2 / 52.5 / 63.3 / 70.2 / 62.2 / 60.7 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 55.0 / 54.9 / 55.1 / 55.4 / 55.8 / 56.0 / 55.2 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1324 | 43.2 | 26.3 | 1.43 | 1.14 |
| 3–6 | 660 | 51.1 | 23.5 | 1.70 | 1.00 |
| 6–10 | 312 | 70.8 | 15.7 | 2.33 | 0.76 |
| 10–+ | 104 | 80.8 | 15.4 | 2.88 | 0.60 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 2 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
98 matchs joués par le club, 271 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 5, ger.2>ger.1 5, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
