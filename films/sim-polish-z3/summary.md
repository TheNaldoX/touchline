# Simulation `polish-z3`

## CoreTests

1490/1490 tests réussis en 43s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.59 | 2.60 / 2.58 / 2.49 / 2.42 / 2.63 / 2.78 / 2.65 / 2.60 | 2,5 – 3,0 | OK |
| xG | 2.49 | 2.50 / 2.43 / 2.46 / 2.34 / 2.55 / 2.59 / 2.56 / 2.47 | ~2,6 |  |
| Tirs | 23.60 | 23.83 / 23.56 / 23.62 / 22.55 / 23.83 / 23.97 / 24.28 / 23.13 | 22 – 28 | OK |
| Tirs cadrés | 7.64 | 7.83 / 7.52 / 7.50 / 7.22 / 7.25 / 8.15 / 7.98 / 7.65 | 7 – 10 | OK |
| Corners | 8.18 | 8.43 / 8.24 / 8.23 / 8.02 / 7.86 / 8.12 / 8.05 / 8.45 | 8 – 11 | OK |
| Fautes | 20.34 | 20.18 / 20.67 / 19.81 / 20.91 / 19.96 / 20.19 / 20.68 / 20.32 | 20 – 26 | OK |
| Cartons jaunes | 3.66 | 3.51 / 3.73 / 3.80 / 3.93 / 3.36 / 3.67 / 3.59 / 3.68 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.13 / 0.18 / 0.10 / 0.08 / 0.07 / 0.05 / 0.05 / 0.07 | ~0,1 |  |
| Penalties | 0.27 | 0.27 / 0.23 / 0.23 / 0.29 / 0.28 / 0.34 / 0.27 / 0.22 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.38 | 4.47 / 4.05 / 4.12 / 4.53 / 4.50 / 4.55 / 4.23 / 4.56 | 3 – 5 | OK |
| Touches | 51.11 | 51.27 / 51.01 / 51.19 / 49.97 / 51.27 / 51.26 / 51.03 / 51.90 | 35 – 50 | HAUT |
| Sorties de but | 15.80 | 15.66 / 16.03 / 15.91 / 15.77 / 16.20 / 15.24 / 16.09 / 15.47 | 14 – 20 | OK |
| Coups francs | 24.45 | 24.38 / 24.49 / 23.70 / 25.15 / 24.18 / 24.40 / 24.64 / 24.66 | 20 – 26 | OK |
| Passes | 834.99 | 828.79 / 836.92 / 847.19 / 844.35 / 832.92 / 822.19 / 834.10 / 833.46 | 800 – 1000 | OK |
| Réussite passes % | 76.86 | 76.97 / 76.89 / 76.95 / 77.07 / 76.65 / 76.94 / 76.90 / 76.49 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.4 | 56.9 / 61.4 / 65.1 / 58.3 / 50.0 / 63.5 / 59.6 / 60.4 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 55.2 / 55.0 / 53.9 / 53.9 / 55.5 / 56.2 / 54.9 / 54.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 44.1 | 26.6 | 1.33 | 0.95 |
| 3–6 | 248 | 54.8 | 24.6 | 1.77 | 1.00 |
| 6–10 | 99 | 64.7 | 17.2 | 2.26 | 0.98 |
| 10–+ | 36 | 75.0 | 19.4 | 2.54 | 0.75 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 8 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 58 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
