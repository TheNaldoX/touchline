# Simulation `moteur-5b`

## CoreTests

1984/1984 tests réussis en 111s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.64 | 2.63 / 2.71 / 2.60 / 2.64 / 2.57 / 2.64 / 2.77 / 2.59 | 2,5 – 3,0 | OK |
| xG | 2.65 | 2.57 / 2.58 / 2.56 / 2.62 / 2.70 / 2.73 / 2.73 / 2.74 | ~2,6 |  |
| Tirs | 23.33 | 23.04 / 22.71 / 22.83 / 23.04 / 23.51 / 24.30 / 23.65 / 23.58 | 22 – 28 | OK |
| Tirs cadrés | 7.79 | 7.74 / 7.55 / 7.89 / 7.77 / 7.86 / 8.11 / 7.67 / 7.72 | 7 – 10 | OK |
| Corners | 8.55 | 8.31 / 8.88 / 8.83 / 8.14 / 8.48 / 8.46 / 8.83 / 8.45 | 8 – 11 | OK |
| Fautes | 22.43 | 23.12 / 22.87 / 22.07 / 22.60 / 22.10 / 22.26 / 21.72 / 22.69 | 20 – 26 | OK |
| Cartons jaunes | 3.45 | 3.57 / 3.28 / 3.24 / 3.63 / 3.50 / 3.56 / 3.52 / 3.30 | 3 – 5 | OK |
| Cartons rouges | 0.12 | 0.11 / 0.16 / 0.11 / 0.15 / 0.12 / 0.07 / 0.12 / 0.08 | ~0,1 |  |
| Penalties | 0.24 | 0.24 / 0.24 / 0.16 / 0.24 / 0.26 / 0.26 / 0.27 / 0.23 | 0,20 – 0,35 | OK |
| Hors-jeu | 3.54 | 3.56 / 3.56 / 3.34 / 3.60 / 3.46 / 3.58 / 3.46 / 3.72 | 3 – 5 | OK |
| Touches | 41.09 | 39.39 / 40.34 / 41.08 / 42.18 / 41.07 / 41.40 / 41.89 / 41.40 | 35 – 50 | OK |
| Sorties de but | 16.33 | 16.27 / 16.66 / 16.23 / 16.04 / 16.36 / 16.52 / 16.41 / 16.15 | 14 – 20 | OK |
| Coups francs | 25.73 | 26.44 / 26.19 / 25.25 / 25.96 / 25.30 / 25.58 / 24.91 / 26.18 | 20 – 26 | OK |
| Passes | 985.62 | 1001.10 / 979.64 / 989.85 / 978.41 / 991.08 / 980.44 / 980.99 / 983.43 | 800 – 1000 | OK |
| Réussite passes % | 80.27 | 80.87 / 80.33 / 80.20 / 80.06 / 80.11 / 80.24 / 80.08 / 80.29 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.0 | 64.3 / 51.9 / 60.9 / 57.9 / 54.1 / 69.6 / 42.2 / 55.1 | 52 – 62 | OK |
| Possession du favori % | 53.8 | 55.5 / 53.4 / 52.2 / 54.5 / 53.8 / 53.0 / 53.4 / 54.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 46.2 | 21.9 | 1.45 | 1.11 |
| 3–6 | 225 | 50.2 | 23.6 | 1.62 | 0.96 |
| 6–10 | 124 | 59.7 | 21.8 | 1.81 | 0.84 |
| 10–+ | 59 | 78.0 | 13.6 | 2.90 | 0.62 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 1 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 206 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
