# Simulation `ment2-v3`

## CoreTests

1540/1540 tests réussis en 39s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.83 | 2.77 / 2.74 / 2.86 / 2.82 / 2.79 / 2.92 / 2.84 / 2.89 | 2,5 – 3,0 | OK |
| xG | 2.58 | 2.57 / 2.54 / 2.67 / 2.47 / 2.52 / 2.57 / 2.69 / 2.60 | ~2,6 |  |
| Tirs | 23.11 | 23.42 / 22.62 / 23.35 / 22.22 / 23.13 / 23.40 / 23.58 / 23.14 | 22 – 28 | OK |
| Tirs cadrés | 7.31 | 7.33 / 7.04 / 7.45 / 7.18 / 7.34 / 7.32 / 7.47 / 7.33 | 7 – 10 | OK |
| Corners | 8.00 | 7.69 / 7.98 / 7.92 / 8.14 / 8.17 / 8.14 / 7.97 / 7.98 | 8 – 11 | BAS |
| Fautes | 21.24 | 21.56 / 21.07 / 21.19 / 21.47 / 20.98 / 21.28 / 21.03 / 21.36 | 20 – 26 | OK |
| Cartons jaunes | 3.77 | 3.76 / 3.67 / 3.78 / 3.78 / 3.87 / 3.65 / 3.86 / 3.77 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.12 / 0.08 / 0.08 / 0.09 / 0.10 / 0.09 / 0.11 / 0.08 | ~0,1 |  |
| Penalties | 0.25 | 0.24 / 0.25 / 0.27 / 0.25 / 0.22 / 0.21 / 0.29 / 0.24 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.41 | 4.41 / 4.48 / 4.47 / 4.13 / 4.48 / 4.41 / 4.67 / 4.21 | 3 – 5 | OK |
| Touches | 49.07 | 49.10 / 48.79 / 49.19 / 48.73 / 49.73 / 49.31 / 48.80 / 48.89 | 35 – 50 | OK |
| Sorties de but | 15.22 | 15.45 / 15.20 / 15.33 / 14.64 / 15.35 / 15.49 / 15.17 / 15.10 | 14 – 20 | OK |
| Coups francs | 25.40 | 25.72 / 25.30 / 25.39 / 25.36 / 25.24 / 25.48 / 25.41 / 25.33 | 20 – 26 | OK |
| Passes | 847.42 | 839.60 / 850.98 / 843.54 / 855.14 / 846.56 / 844.43 / 852.39 / 846.74 | 800 – 1000 | OK |
| Réussite passes % | 76.97 | 76.90 / 77.08 / 76.95 / 76.98 / 76.81 / 76.94 / 77.09 / 77.01 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.9 | 56.2 / 60.3 / 58.3 / 59.2 / 53.1 / 56.7 / 60.6 / 58.5 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.0 / 55.4 / 54.8 / 55.0 / 55.1 / 56.0 / 55.0 / 55.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 43.7 | 24.0 | 1.46 | 1.21 |
| 3–6 | 661 | 51.0 | 22.4 | 1.73 | 1.10 |
| 6–10 | 312 | 65.1 | 23.4 | 2.35 | 0.82 |
| 10–+ | 104 | 79.8 | 12.5 | 3.00 | 0.70 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 276 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
