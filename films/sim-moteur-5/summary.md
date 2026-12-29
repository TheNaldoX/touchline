# Simulation `moteur-5`

## CoreTests

1984/1984 tests réussis en 83s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.69 | 2.66 / 2.71 / 2.56 / 2.69 / 2.74 / 2.83 / 2.73 / 2.63 | 2,5 – 3,0 | OK |
| xG | 2.65 | 2.65 / 2.52 / 2.57 / 2.58 / 2.65 / 2.85 / 2.71 / 2.64 | ~2,6 |  |
| Tirs | 23.23 | 22.66 / 22.78 / 22.82 / 23.07 / 23.13 / 24.25 / 23.79 / 23.36 | 22 – 28 | OK |
| Tirs cadrés | 7.81 | 7.80 / 7.62 / 7.87 / 7.81 / 7.92 / 7.96 / 7.68 / 7.82 | 7 – 10 | OK |
| Corners | 8.45 | 8.38 / 8.58 / 8.69 / 8.61 / 7.85 / 8.37 / 8.39 / 8.74 | 8 – 11 | OK |
| Fautes | 23.09 | 23.45 / 23.37 / 22.91 / 23.06 / 23.05 / 22.68 / 22.96 / 23.26 | 20 – 26 | OK |
| Cartons jaunes | 3.53 | 3.57 / 3.33 / 3.53 / 3.51 / 3.56 / 3.73 / 3.51 / 3.52 | 3 – 5 | OK |
| Cartons rouges | 0.12 | 0.08 / 0.12 / 0.15 / 0.10 / 0.09 / 0.12 / 0.12 / 0.17 | ~0,1 |  |
| Penalties | 0.26 | 0.32 / 0.19 / 0.22 / 0.26 / 0.19 / 0.29 / 0.31 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 3.52 | 3.60 / 3.58 / 3.55 / 3.58 / 3.49 / 3.40 / 3.33 / 3.60 | 3 – 5 | OK |
| Touches | 41.17 | 40.44 / 40.04 / 41.45 / 41.31 / 40.70 / 41.65 / 41.93 / 41.82 | 35 – 50 | OK |
| Sorties de but | 16.29 | 16.14 / 16.26 / 15.95 / 16.37 / 16.31 / 16.48 / 16.46 / 16.31 | 14 – 20 | OK |
| Coups francs | 26.35 | 26.73 / 26.76 / 26.24 / 26.38 / 26.35 / 25.79 / 25.98 / 26.59 | 20 – 26 | HAUT |
| Passes | 981.37 | 990.34 / 984.58 / 984.92 / 971.59 / 992.31 / 980.51 / 976.46 / 970.25 | 800 – 1000 | OK |
| Réussite passes % | 80.25 | 80.68 / 80.29 / 80.19 / 79.96 / 80.22 / 80.35 / 80.15 / 80.13 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.8 | 57.1 / 53.9 / 65.2 / 56.1 / 60.7 / 66.1 / 40.0 / 55.1 | 52 – 62 | OK |
| Possession du favori % | 53.8 | 54.5 / 53.2 / 53.2 / 54.3 / 53.9 / 52.7 / 53.4 / 55.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 43.1 | 24.0 | 1.43 | 1.14 |
| 3–6 | 225 | 51.1 | 25.8 | 1.63 | 0.95 |
| 6–10 | 124 | 59.7 | 25.0 | 1.94 | 0.89 |
| 10–+ | 59 | 74.6 | 17.0 | 2.96 | 0.86 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 5 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 189 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
