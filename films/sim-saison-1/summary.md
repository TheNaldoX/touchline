# Simulation `saison-1`

## CoreTests

1584/1584 tests réussis en 43s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.59 | 2.59 / 2.28 / 2.52 / 2.50 / 2.51 / 2.87 / 2.86 / 2.56 | 2,5 – 3,0 | OK |
| xG | 2.56 | 2.57 / 2.52 / 2.58 / 2.46 / 2.49 / 2.71 / 2.64 / 2.51 | ~2,6 |  |
| Tirs | 23.19 | 23.36 / 22.66 / 23.20 / 22.05 / 23.01 / 24.74 / 24.14 / 22.39 | 22 – 28 | OK |
| Tirs cadrés | 7.63 | 7.45 / 7.32 / 7.28 / 7.24 / 7.66 / 8.50 / 8.18 / 7.40 | 7 – 10 | OK |
| Corners | 8.38 | 7.69 / 8.33 / 8.99 / 8.22 / 8.07 / 8.89 / 8.74 / 8.10 | 8 – 11 | OK |
| Fautes | 21.21 | 21.68 / 21.36 / 20.68 / 21.85 / 20.77 / 21.52 / 20.35 / 21.44 | 20 – 26 | OK |
| Cartons jaunes | 3.81 | 3.64 / 3.69 / 3.73 / 3.94 / 3.93 / 3.99 / 3.80 / 3.79 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.08 / 0.11 / 0.10 / 0.08 / 0.09 / 0.11 / 0.11 / 0.12 | ~0,1 |  |
| Penalties | 0.27 | 0.33 / 0.28 / 0.24 / 0.30 / 0.26 / 0.21 / 0.25 / 0.30 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.30 | 4.28 / 4.19 / 4.21 / 4.35 / 4.35 / 4.38 / 4.55 / 4.06 | 3 – 5 | OK |
| Touches | 48.55 | 48.70 / 48.19 / 48.45 / 47.03 / 50.92 / 47.13 / 48.24 / 49.71 | 35 – 50 | OK |
| Sorties de but | 16.05 | 16.12 / 15.91 / 16.34 / 15.28 / 16.25 / 16.13 / 16.47 / 15.92 | 14 – 20 | OK |
| Coups francs | 25.23 | 25.63 / 25.27 / 24.65 / 25.90 / 24.86 / 25.69 / 24.65 / 25.20 | 20 – 26 | OK |
| Passes | 849.15 | 847.69 / 853.06 / 849.27 / 864.54 / 840.79 / 844.85 / 845.12 / 847.90 | 800 – 1000 | OK |
| Réussite passes % | 77.07 | 77.07 / 77.36 / 76.80 / 77.37 / 76.88 / 76.99 / 77.21 / 76.88 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.6 | 64.7 / 43.2 / 54.8 / 56.2 / 54.0 / 69.8 / 62.5 / 55.3 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 55.0 / 54.5 / 53.9 / 54.6 / 54.4 / 56.4 / 55.5 / 55.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 41.2 | 25.4 | 1.29 | 1.07 |
| 3–6 | 243 | 55.6 | 20.6 | 1.74 | 0.85 |
| 6–10 | 104 | 55.8 | 26.9 | 2.18 | 1.02 |
| 10–+ | 36 | 80.6 | 5.6 | 2.56 | 0.85 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 9 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2029 : fortune 3,0 M€, parts 0 %, abonnés 996,356, humeur 59, capacité 27,549, trésorerie 28,1 M€, dette 0,0 M€, confiance 49, statut employed
141 matchs joués par le club, 264 s
  Front Office 2029 : fortune 3,0 M€, parts 0 %, abonnés 996,356, humeur 59, capacité 27,549, trésorerie 28,1 M€, dette 0,0 M€, confiance 49, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 62 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,8 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 2, ger.3>ger.2 2, ita.
```
