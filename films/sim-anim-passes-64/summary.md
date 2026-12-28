# Simulation `anim-passes-64`

## CoreTests

Aucun résultat (voir coretests.txt)

## Calibration (8 graines, 6400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.98 | 3.00 / 2.90 / 2.99 / 2.96 / 3.04 / 2.90 / 3.07 / 2.94 | 2,5 – 3,0 | OK |
| xG | 2.84 | 2.85 / 2.82 / 2.82 / 2.86 / 2.92 / 2.80 / 2.83 / 2.86 | ~2,6 |  |
| Tirs | 25.67 | 25.52 / 25.84 / 25.63 / 25.43 / 25.85 / 25.66 / 25.72 / 25.70 | 22 – 28 | OK |
| Tirs cadrés | 8.96 | 8.84 / 8.91 / 9.05 / 8.85 / 9.01 / 9.02 / 9.03 / 8.94 | 7 – 10 | OK |
| Corners | 8.03 | 8.09 / 7.97 / 8.10 / 8.02 / 8.10 / 8.01 / 7.87 / 8.08 | 8 – 11 | OK |
| Fautes | 21.19 | 21.06 / 21.32 / 21.23 / 21.54 / 21.17 / 21.02 / 21.35 / 20.80 | 20 – 26 | OK |
| Cartons jaunes | 3.20 | 3.18 / 3.19 / 3.12 / 3.35 / 3.18 / 3.23 / 3.26 / 3.06 | 3 – 5 | OK |
| Cartons rouges | 0.07 | 0.06 / 0.07 / 0.06 / 0.09 / 0.06 / 0.07 / 0.07 / 0.06 | ~0,1 |  |
| Penalties | 0.27 | 0.29 / 0.22 / 0.27 / 0.28 / 0.27 / 0.26 / 0.26 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.21 | 4.21 / 4.21 / 4.15 / 4.16 / 4.16 / 4.35 / 4.08 / 4.35 | 3 – 5 | OK |
| Touches | 46.28 | 46.14 / 46.40 / 46.14 / 46.23 / 46.25 / 46.56 / 46.19 / 46.32 | 35 – 50 | OK |
| Sorties de but | 17.43 | 17.52 / 17.56 / 17.46 / 17.13 / 17.44 / 17.49 / 17.28 / 17.53 | 14 – 20 | OK |
| Coups francs | 25.13 | 24.98 / 25.31 / 25.11 / 25.42 / 25.07 / 25.10 / 25.17 / 24.88 | 20 – 26 | OK |
| Passes | 951.03 | 949.89 / 948.18 / 950.39 / 951.39 / 949.28 / 951.85 / 953.26 / 953.97 | 800 – 1000 | OK |
| Réussite passes % | 77.75 | 77.73 / 77.65 / 77.82 / 77.73 / 77.71 / 77.69 / 77.88 / 77.81 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.7 | 60.0 / 64.2 / 62.0 / 55.2 / 59.9 / 58.5 / 59.0 / 59.2 | 52 – 62 | OK |
| Possession du favori % | 53.9 | 53.9 / 54.0 / 53.6 / 53.9 / 54.2 / 53.9 / 53.3 / 54.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 3149 | 43.1 | 24.4 | 1.55 | 1.26 |
| 3–6 | 1758 | 53.3 | 22.1 | 1.81 | 1.11 |
| 6–10 | 977 | 63.0 | 18.6 | 2.23 | 1.00 |
| 10–+ | 516 | 75.4 | 16.1 | 2.79 | 0.76 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 0 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 178 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
