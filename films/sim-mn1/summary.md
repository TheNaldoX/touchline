# Simulation `mn1`

## CoreTests

1737/1737 tests réussis en 51s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.71 | 2.86 / 2.39 / 2.48 / 2.87 / 2.70 / 3.01 / 2.69 / 2.67 | 2,5 – 3,0 | OK |
| xG | 2.47 | 2.44 / 2.28 / 2.40 / 2.51 / 2.49 / 2.64 / 2.55 / 2.43 | ~2,6 |  |
| Tirs | 23.21 | 23.51 / 22.02 / 22.66 / 23.03 / 23.82 / 24.40 / 22.59 / 23.64 | 22 – 28 | OK |
| Tirs cadrés | 7.63 | 7.85 / 6.75 / 7.40 / 7.65 / 7.71 / 8.32 / 7.61 / 7.74 | 7 – 10 | OK |
| Corners | 8.50 | 8.86 / 8.16 / 8.27 / 8.46 / 8.83 / 8.40 / 8.71 / 8.32 | 8 – 11 | OK |
| Fautes | 20.63 | 20.94 / 21.19 / 20.55 / 20.39 / 19.38 / 20.53 / 21.31 / 20.73 | 20 – 26 | OK |
| Cartons jaunes | 3.71 | 3.90 / 3.68 / 3.87 / 3.59 / 3.51 / 3.63 / 3.65 / 3.88 | 3 – 5 | OK |
| Cartons rouges | 0.07 | 0.08 / 0.05 / 0.13 / 0.04 / 0.07 / 0.08 / 0.05 / 0.09 | ~0,1 |  |
| Penalties | 0.23 | 0.23 / 0.22 / 0.16 / 0.22 / 0.21 / 0.29 / 0.34 / 0.14 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.49 | 4.52 / 4.56 / 4.56 / 4.45 / 4.17 / 4.57 / 4.53 / 4.55 | 3 – 5 | OK |
| Touches | 48.73 | 47.97 / 47.52 / 48.39 / 49.80 / 50.06 / 49.55 / 48.58 / 47.97 | 35 – 50 | OK |
| Sorties de but | 16.65 | 16.42 / 16.38 / 16.14 / 16.53 / 17.61 / 16.76 / 16.26 / 17.12 | 14 – 20 | OK |
| Coups francs | 24.89 | 25.23 / 25.53 / 24.95 / 24.62 / 23.34 / 24.81 / 25.50 / 25.14 | 20 – 26 | OK |
| Passes | 842.72 | 845.65 / 861.15 / 847.48 / 834.60 / 839.71 / 833.58 / 838.04 / 841.52 | 800 – 1000 | OK |
| Réussite passes % | 76.92 | 77.16 / 77.25 / 76.93 / 76.78 / 76.73 / 76.75 / 76.82 / 76.90 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.8 | 54.8 / 63.5 / 50.0 / 57.9 / 57.4 / 62.5 / 48.9 / 59.2 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 55.5 / 55.2 / 55.0 / 54.7 / 55.5 / 55.0 / 55.5 / 56.6 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 40.8 | 28.1 | 1.36 | 1.15 |
| 3–6 | 225 | 48.0 | 29.3 | 1.70 | 1.02 |
| 6–10 | 124 | 66.9 | 16.9 | 2.15 | 0.87 |
| 10–+ | 59 | 71.2 | 18.7 | 2.80 | 0.57 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 1 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,5 M€, parts 0 %, abonnés 878,140, humeur 63, capacité 27,549, trésorerie 14,6 M€, dette 0,0 M€, confiance 57, statut employed
  Front Office 2028 : fortune 2,0 M€, parts 0 %, abonnés 918,676, humeur 66, capacité 27,549, trésorerie 7,3 M€, dette 0,0 M€, confiance 69, statut employed
  Front Office 2029 : fortune 3,5 M€, parts 0 %, abonnés 1,018,143, humeur 61, capacité 27,549, trésorerie 27,8 M€, dette 0,0 M€, confiance 22, statut dismissed
122 matchs joués par le club, 467 s
  Front Office 2029 : fortune 3,5 M€, parts 0 %, abonnés 1,018,143, humeur 61, capacité 27,549, trésorerie 27,8 M€, dette 0,0 M€, confiance 22, statut dismissed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 23, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 14, DF 100, MF 289, FW 2.
Clubs IA endettés : 81 / 714 (clubs jouables ; début 0), dette médiane des endettés 1,0 M€.
Changements de division : eng.1>eng.2 2, eng.2>eng.1 2, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 2, fra.2>fra.1 2, fra.2>fra.3 5, fra.3>fra.2 5, ger.1>ger.2 1, ger.2>ger.1 1, ger.
```
