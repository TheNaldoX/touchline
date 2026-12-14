# Simulation `ment2-v2`

## CoreTests

1540/1540 tests réussis en 57s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 3.13 | 3.00 / 3.00 / 3.36 / 2.91 / 3.06 / 3.18 / 3.27 / 3.27 | 2,5 – 3,0 | HAUT |
| xG | 2.58 | 2.51 / 2.48 / 2.71 / 2.53 / 2.55 / 2.64 / 2.61 / 2.59 | ~2,6 |  |
| Tirs | 23.07 | 23.01 / 22.67 / 23.84 / 22.31 / 22.97 / 23.43 / 23.23 / 23.06 | 22 – 28 | OK |
| Tirs cadrés | 7.41 | 7.48 / 7.24 / 7.72 / 7.04 / 7.42 / 7.50 / 7.55 / 7.36 | 7 – 10 | OK |
| Corners | 8.00 | 7.95 / 8.01 / 8.01 / 7.65 / 7.99 / 8.18 / 7.83 / 8.38 | 8 – 11 | OK |
| Fautes | 21.04 | 21.11 / 20.63 / 21.04 / 21.42 / 20.88 / 20.82 / 21.29 / 21.15 | 20 – 26 | OK |
| Cartons jaunes | 3.83 | 3.75 / 3.88 / 3.92 / 4.05 / 3.90 / 3.81 / 3.73 / 3.56 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.10 / 0.10 / 0.10 / 0.10 / 0.11 / 0.10 / 0.10 / 0.11 | ~0,1 |  |
| Penalties | 0.25 | 0.24 / 0.25 / 0.27 / 0.26 / 0.25 / 0.23 / 0.25 / 0.26 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.43 | 4.43 / 4.45 / 4.38 / 4.41 / 4.68 / 4.37 / 4.46 / 4.29 | 3 – 5 | OK |
| Touches | 48.98 | 49.62 / 48.55 / 49.39 / 48.73 / 48.57 / 49.00 / 49.31 / 48.63 | 35 – 50 | OK |
| Sorties de but | 14.93 | 14.97 / 15.06 / 15.27 / 14.52 / 14.94 / 15.11 / 14.69 / 14.89 | 14 – 20 | OK |
| Coups francs | 25.23 | 25.30 / 24.83 / 25.16 / 25.57 / 25.31 / 24.96 / 25.50 / 25.18 | 20 – 26 | OK |
| Passes | 847.49 | 844.61 / 853.56 / 839.67 / 857.30 / 850.44 / 844.48 / 845.75 / 844.11 | 800 – 1000 | OK |
| Réussite passes % | 76.99 | 76.91 / 77.11 / 76.87 / 77.14 / 77.04 / 76.86 / 77.04 / 76.98 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.5 | 57.5 / 56.6 / 63.2 / 49.2 / 60.9 / 64.5 / 56.7 / 67.4 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 55.0 / 54.9 / 54.8 / 54.8 / 55.8 / 55.5 / 55.3 / 54.7 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 43.0 | 23.1 | 1.61 | 1.32 |
| 3–6 | 661 | 53.1 | 21.5 | 1.96 | 1.23 |
| 6–10 | 312 | 66.0 | 17.9 | 2.58 | 0.97 |
| 10–+ | 104 | 82.7 | 10.6 | 3.43 | 0.78 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 296 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
