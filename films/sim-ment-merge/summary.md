# Simulation `ment-merge`

## CoreTests

1525/1525 tests réussis en 37s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.68 | 2.76 / 2.82 / 2.33 / 2.48 / 2.69 / 2.96 / 2.83 / 2.60 | 2,5 – 3,0 | OK |
| xG | 2.58 | 2.71 / 2.62 / 2.41 / 2.50 / 2.57 / 2.59 / 2.62 / 2.58 | ~2,6 |  |
| Tirs | 22.95 | 24.29 / 22.45 / 22.38 / 21.62 / 23.48 / 22.59 / 23.83 / 22.99 | 22 – 28 | OK |
| Tirs cadrés | 7.54 | 7.82 / 7.59 / 7.00 / 7.08 / 7.80 / 7.60 / 8.07 / 7.36 | 7 – 10 | OK |
| Corners | 8.49 | 8.57 / 7.92 / 9.15 / 8.14 / 8.48 / 8.42 / 8.63 / 8.63 | 8 – 11 | OK |
| Fautes | 20.76 | 20.86 / 20.62 / 20.50 / 21.34 / 20.03 / 20.66 / 20.94 / 21.10 | 20 – 26 | OK |
| Cartons jaunes | 3.57 | 3.78 / 3.63 / 3.18 / 3.64 / 3.42 / 3.86 / 3.52 / 3.51 | 3 – 5 | OK |
| Cartons rouges | 0.07 | 0.08 / 0.06 / 0.06 / 0.05 / 0.10 / 0.14 / 0.04 / 0.05 | ~0,1 |  |
| Penalties | 0.24 | 0.33 / 0.25 / 0.22 / 0.24 / 0.22 / 0.23 / 0.26 / 0.21 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.50 | 4.56 / 4.74 / 4.53 / 4.23 / 4.83 / 4.40 / 4.19 / 4.49 | 3 – 5 | OK |
| Touches | 49.19 | 49.47 / 48.71 / 48.55 / 48.58 / 50.19 / 48.64 / 49.98 / 49.38 | 35 – 50 | OK |
| Sorties de but | 14.74 | 15.29 / 14.86 / 14.93 / 13.90 / 14.53 / 14.69 / 14.66 / 15.09 | 14 – 20 | OK |
| Coups francs | 25.01 | 25.09 / 25.11 / 24.81 / 25.33 / 24.64 / 24.83 / 24.87 / 25.38 | 20 – 26 | OK |
| Passes | 848.32 | 843.41 / 852.09 / 850.12 / 870.25 / 844.42 / 841.18 / 840.40 / 844.71 | 800 – 1000 | OK |
| Réussite passes % | 76.97 | 76.81 / 77.05 / 76.94 / 77.38 / 76.93 / 76.92 / 76.82 / 76.87 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.8 | 54.9 / 65.9 / 52.4 / 47.9 / 66.0 / 75.5 / 60.4 / 55.3 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 55.3 / 55.0 / 54.1 / 55.7 / 55.1 / 55.6 / 54.3 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 45.1 | 24.9 | 1.43 | 1.10 |
| 3–6 | 243 | 52.3 | 23.0 | 1.68 | 1.05 |
| 6–10 | 104 | 70.2 | 15.4 | 2.20 | 0.74 |
| 10–+ | 36 | 83.3 | 11.1 | 2.65 | 0.71 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 7,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 19,7 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 195 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 19,7 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
