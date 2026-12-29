# Simulation `moteur-5c`

## CoreTests

1984/1984 tests réussis en 70s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.72 | 2.76 / 2.59 / 2.81 / 2.68 / 2.69 / 2.95 / 2.44 / 2.83 | 2,5 – 3,0 | OK |
| xG | 2.67 | 2.59 / 2.61 / 2.78 / 2.68 / 2.68 / 2.62 / 2.67 / 2.75 | ~2,6 |  |
| Tirs | 23.12 | 22.90 / 21.96 / 23.70 / 23.54 / 23.30 / 23.56 / 22.61 / 23.37 | 22 – 28 | OK |
| Tirs cadrés | 8.00 | 8.19 / 7.40 / 8.18 / 8.16 / 8.13 / 8.14 / 7.58 / 8.22 | 7 – 10 | OK |
| Corners | 8.61 | 9.16 / 8.35 / 8.32 / 7.95 / 8.65 / 8.92 / 8.62 / 8.88 | 8 – 11 | OK |
| Fautes | 22.57 | 22.75 / 22.10 / 23.10 / 21.86 / 22.78 / 21.95 / 23.52 / 22.47 | 20 – 26 | OK |
| Cartons jaunes | 3.56 | 3.61 / 3.39 / 3.66 / 3.41 / 3.69 / 3.74 / 3.61 / 3.40 | 3 – 5 | OK |
| Cartons rouges | 0.12 | 0.17 / 0.11 / 0.12 / 0.11 / 0.12 / 0.13 / 0.12 / 0.09 | ~0,1 |  |
| Penalties | 0.27 | 0.34 / 0.27 / 0.28 / 0.27 / 0.22 / 0.26 / 0.32 / 0.18 | 0,20 – 0,35 | OK |
| Hors-jeu | 3.56 | 3.35 / 3.83 / 3.47 / 3.95 / 3.39 / 3.49 / 3.29 / 3.74 | 3 – 5 | OK |
| Touches | 41.54 | 41.13 / 41.17 / 41.41 / 43.57 / 40.23 / 41.95 / 41.68 / 41.19 | 35 – 50 | OK |
| Sorties de but | 16.25 | 15.90 / 16.32 / 16.29 / 16.43 / 16.19 / 16.34 / 15.92 / 16.63 | 14 – 20 | OK |
| Coups francs | 25.86 | 25.76 / 25.66 / 26.29 / 25.54 / 25.95 / 25.18 / 26.49 / 26.03 | 20 – 26 | OK |
| Passes | 976.35 | 978.26 / 988.42 / 974.35 / 965.73 / 988.52 / 966.33 / 976.55 / 972.63 | 800 – 1000 | OK |
| Réussite passes % | 79.96 | 80.20 / 80.02 / 79.86 / 79.70 / 80.08 / 79.79 / 80.09 / 79.97 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 54.9 | 52.4 / 53.9 / 43.5 / 56.1 / 60.7 / 62.5 / 48.9 / 61.2 | 52 – 62 | OK |
| Possession du favori % | 53.9 | 53.9 / 54.1 / 52.1 / 54.0 / 53.5 / 53.8 / 54.5 / 55.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 39.0 | 29.3 | 1.41 | 1.22 |
| 3–6 | 225 | 47.6 | 20.9 | 1.59 | 1.14 |
| 6–10 | 124 | 58.9 | 18.5 | 1.95 | 0.97 |
| 10–+ | 59 | 78.0 | 13.6 | 2.26 | 0.43 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 1 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 198 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
