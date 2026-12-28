# Simulation `an4-main`

## CoreTests

1904/1904 tests réussis en 61s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.83 | 2.98 / 2.70 / 2.70 / 3.02 / 2.91 / 2.75 / 2.60 / 3.02 | 2,5 – 3,0 | OK |
| xG | 2.68 | 2.51 / 2.58 / 2.66 / 2.78 / 2.66 / 2.75 / 2.74 / 2.79 | ~2,6 |  |
| Tirs | 25.84 | 24.58 / 25.60 / 25.59 / 26.70 / 25.49 / 26.80 / 25.45 / 26.50 | 22 – 28 | OK |
| Tirs cadrés | 9.24 | 8.86 / 8.85 / 9.20 / 9.59 / 9.59 / 9.49 / 8.90 / 9.42 | 7 – 10 | OK |
| Corners | 8.83 | 9.54 / 8.90 / 8.22 / 8.78 / 8.38 / 9.30 / 8.91 / 8.62 | 8 – 11 | OK |
| Fautes | 21.04 | 22.21 / 21.03 / 20.64 / 19.86 / 21.02 / 20.99 / 21.64 / 20.94 | 20 – 26 | OK |
| Cartons jaunes | 3.16 | 3.28 / 3.34 / 3.05 / 3.05 / 3.21 / 3.12 / 3.12 / 3.13 | 3 – 5 | OK |
| Cartons rouges | 0.06 | 0.05 / 0.07 / 0.04 / 0.03 / 0.05 / 0.08 / 0.06 / 0.08 | ~0,1 |  |
| Penalties | 0.28 | 0.38 / 0.19 / 0.28 / 0.30 / 0.29 / 0.21 / 0.31 / 0.30 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.51 | 4.76 / 4.36 / 4.39 / 4.82 / 4.54 / 4.18 / 4.23 / 4.84 | 3 – 5 | OK |
| Touches | 43.30 | 43.11 / 43.07 / 43.52 / 43.43 / 43.59 / 43.83 / 43.16 / 42.70 | 35 – 50 | OK |
| Sorties de but | 18.31 | 17.59 / 18.50 / 18.17 / 18.75 / 17.58 / 18.61 / 18.29 / 18.98 | 14 – 20 | OK |
| Coups francs | 25.27 | 26.59 / 25.20 / 24.75 / 24.38 / 25.27 / 24.96 / 25.56 / 25.48 | 20 – 26 | OK |
| Passes | 835.63 | 823.92 / 840.71 / 847.94 / 832.72 / 846.03 / 825.29 / 837.41 / 831.05 | 800 – 1000 | OK |
| Réussite passes % | 76.05 | 76.36 / 76.25 / 76.09 / 75.76 / 76.28 / 75.78 / 76.03 / 75.88 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 62.4 | 83.3 / 69.2 / 54.4 / 64.9 / 57.4 / 62.5 / 62.2 / 44.9 | 52 – 62 | HAUT |
| Possession du favori % | 53.8 | 54.1 / 54.4 / 53.2 / 53.5 / 54.8 / 53.7 / 53.4 / 53.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 44.9 | 23.2 | 1.48 | 1.19 |
| 3–6 | 225 | 54.7 | 22.2 | 1.89 | 1.05 |
| 6–10 | 124 | 65.3 | 19.4 | 2.24 | 0.81 |
| 10–+ | 59 | 83.0 | 13.6 | 2.50 | 0.66 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 4 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 200 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
