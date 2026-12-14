# Simulation `polish-z1`

## CoreTests

1490/1490 tests réussis en 43s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.59 | 2.63 / 2.47 / 2.33 / 2.39 / 2.48 / 3.09 / 2.63 / 2.72 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.47 / 2.40 / 2.38 / 2.34 / 2.59 / 2.60 / 2.52 / 2.51 | ~2,6 |  |
| Tirs | 23.46 | 23.45 / 23.23 / 23.31 / 22.53 / 23.95 / 24.05 / 24.04 / 23.11 | 22 – 28 | OK |
| Tirs cadrés | 7.61 | 7.77 / 7.46 / 7.40 / 7.21 / 7.27 / 8.30 / 7.82 / 7.67 | 7 – 10 | OK |
| Corners | 8.09 | 8.17 / 8.02 / 8.23 / 7.79 / 7.77 / 8.23 / 8.06 / 8.47 | 8 – 11 | OK |
| Fautes | 20.29 | 20.24 / 21.05 / 19.60 / 20.89 / 19.86 / 20.21 / 20.29 / 20.21 | 20 – 26 | OK |
| Cartons jaunes | 3.68 | 3.52 / 3.92 / 3.70 / 3.93 / 3.38 / 3.61 / 3.71 / 3.66 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.15 / 0.17 / 0.10 / 0.07 / 0.09 / 0.03 / 0.07 / 0.06 | ~0,1 |  |
| Penalties | 0.26 | 0.29 / 0.19 / 0.21 / 0.26 / 0.28 / 0.33 / 0.26 / 0.25 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.36 | 4.39 / 4.02 / 4.03 / 4.63 / 4.60 / 4.57 / 4.26 / 4.35 | 3 – 5 | OK |
| Touches | 51.38 | 52.38 / 50.80 / 52.18 / 50.36 / 51.27 / 50.91 / 51.56 / 51.58 | 35 – 50 | HAUT |
| Sorties de but | 15.67 | 15.51 / 15.85 / 15.81 / 15.37 / 16.44 / 14.93 / 15.74 / 15.74 | 14 – 20 | OK |
| Coups francs | 24.39 | 24.34 / 24.88 / 23.42 / 25.26 / 24.18 / 24.45 / 24.29 / 24.31 | 20 – 26 | OK |
| Passes | 836.44 | 832.97 / 840.09 / 844.96 / 848.52 / 832.99 / 822.25 / 835.65 / 834.11 | 800 – 1000 | OK |
| Réussite passes % | 76.87 | 76.84 / 76.98 / 76.78 / 77.21 / 76.76 / 76.99 / 76.84 / 76.54 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.9 | 49.0 / 63.6 / 51.2 / 47.9 / 58.0 / 63.5 / 61.7 / 60.4 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 55.0 / 55.0 / 54.0 / 54.5 / 55.6 / 55.2 / 55.0 / 55.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 43.4 | 27.8 | 1.36 | 0.96 |
| 3–6 | 248 | 54.4 | 23.8 | 1.75 | 0.99 |
| 6–10 | 99 | 56.6 | 24.2 | 2.17 | 1.00 |
| 10–+ | 36 | 75.0 | 19.5 | 2.42 | 0.73 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 8 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 55 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
