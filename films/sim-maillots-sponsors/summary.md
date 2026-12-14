# Simulation `maillots-sponsors`

## CoreTests

1529/1529 tests réussis en 42s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.58 | 2.67 / 2.65 / 2.28 / 2.38 / 2.44 / 2.71 / 2.57 / 2.97 | 2,5 – 3,0 | OK |
| xG | 2.47 | 2.57 / 2.46 / 2.41 / 2.32 / 2.46 / 2.61 / 2.42 / 2.51 | ~2,6 |  |
| Tirs | 23.82 | 25.03 / 23.15 / 23.47 / 22.13 / 23.58 / 24.46 / 24.48 / 24.25 | 22 – 28 | OK |
| Tirs cadrés | 7.74 | 8.03 / 7.49 / 7.89 / 7.28 / 7.05 / 7.86 / 8.26 / 8.05 | 7 – 10 | OK |
| Corners | 8.43 | 8.71 / 8.01 / 8.82 / 8.63 / 7.84 / 8.57 / 8.21 / 8.61 | 8 – 11 | OK |
| Fautes | 20.81 | 20.66 / 21.09 / 20.72 / 21.38 / 19.83 / 20.75 / 20.75 / 21.30 | 20 – 26 | OK |
| Cartons jaunes | 3.67 | 3.70 / 3.76 / 3.39 / 3.49 / 3.88 / 3.83 / 3.56 / 3.77 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.08 / 0.10 / 0.07 / 0.11 / 0.07 / 0.12 / 0.06 / 0.08 | ~0,1 |  |
| Penalties | 0.23 | 0.25 / 0.23 / 0.19 / 0.23 / 0.20 / 0.32 / 0.11 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.54 | 4.42 / 4.43 / 4.56 / 4.40 / 4.57 / 4.56 / 4.66 / 4.76 | 3 – 5 | OK |
| Touches | 49.30 | 48.95 / 50.19 / 48.34 / 48.53 / 51.81 / 48.89 / 49.41 / 48.27 | 35 – 50 | OK |
| Sorties de but | 15.21 | 15.59 / 15.14 / 15.19 / 14.51 / 15.62 / 15.07 / 15.01 / 15.58 | 14 – 20 | OK |
| Coups francs | 25.13 | 24.83 / 25.29 / 25.09 / 25.55 / 24.20 / 24.99 / 25.30 / 25.79 | 20 – 26 | OK |
| Passes | 847.10 | 847.64 / 848.68 / 845.69 / 862.87 / 846.09 / 840.43 / 848.34 / 837.04 | 800 – 1000 | OK |
| Réussite passes % | 76.98 | 77.13 / 76.94 / 76.82 / 77.32 / 76.86 / 76.96 / 76.75 / 77.08 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 55.4 | 64.7 / 61.4 / 45.2 / 50.0 / 58.0 / 58.5 / 47.9 / 57.5 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 56.6 / 54.7 / 53.9 / 54.9 / 55.5 / 56.0 / 55.1 / 56.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 42.9 | 28.8 | 1.31 | 1.05 |
| 3–6 | 243 | 49.8 | 28.0 | 1.79 | 0.94 |
| 6–10 | 104 | 64.4 | 21.2 | 2.05 | 0.67 |
| 10–+ | 36 | 69.4 | 16.7 | 2.69 | 0.98 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 9 ms)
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
