# Simulation `squads-current`

## CoreTests

1476/1476 tests réussis en 36s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.78 | 2.96 / 2.64 / 2.84 / 2.68 | 2,5 – 3,0 | OK |
| xG | 2.67 | 2.73 / 2.70 / 2.65 / 2.62 | ~2,6 |  |
| Tirs | 24.78 | 25.27 / 24.94 / 24.80 / 24.10 | 22 – 28 | OK |
| Tirs cadrés | 7.93 | 8.29 / 8.01 / 7.86 / 7.58 | 7 – 10 | OK |
| Corners | 8.52 | 8.19 / 8.32 / 8.88 / 8.67 | 8 – 11 | OK |
| Fautes | 20.80 | 21.47 / 20.86 / 20.48 / 20.41 | 20 – 26 | OK |
| Cartons jaunes | 3.78 | 3.97 / 3.61 / 3.75 / 3.79 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.08 / 0.08 / 0.07 / 0.08 | ~0,1 |  |
| Penalties | 0.26 | 0.31 / 0.19 / 0.32 / 0.20 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.74 | 4.87 / 4.53 / 5.01 / 4.55 | 3 – 5 | OK |
| Touches | 47.77 | 48.49 / 47.72 / 47.92 / 46.96 | 35 – 50 | OK |
| Sorties de but | 16.25 | 16.34 / 16.48 / 16.09 / 16.07 | 14 – 20 | OK |
| Coups francs | 25.29 | 26.03 / 25.20 / 25.17 / 24.76 | 20 – 26 | OK |
| Passes | 784.52 | 775.58 / 783.46 / 784.04 / 794.99 | 800 – 1000 | BAS |
| Réussite passes % | 76.37 | 76.33 / 76.36 / 76.11 / 76.69 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 61.1 | 64.2 / 54.5 / 65.1 / 60.4 | 52 – 62 | OK |
| Possession du favori % | 54.6 | 55.9 / 54.7 / 53.7 / 53.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 212 | 41.0 | 24.1 | 1.41 | 1.17 |
| 3–6 | 126 | 53.9 | 23.0 | 1.81 | 1.15 |
| 6–10 | 47 | 74.5 | 12.8 | 2.00 | 0.65 |
| 10–+ | 15 | 80.0 | 13.3 | 3.35 | 1.27 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 23634 joueurs (0 générés en 20 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 904,783, humeur 82, capacité 27,549, trésorerie 18,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,3 M€, parts 0 %, abonnés 1,050,213, humeur 67, capacité 27,549, trésorerie 31,7 M€, dette 0,0 M€, confiance 81, statut employed
93 matchs joués par le club, 94 s
  Front Office 2028 : fortune 3,3 M€, parts 0 %, abonnés 1,050,213, humeur 67, capacité 27,549, trésorerie 31,7 M€, dette 0,0 M€, confiance 81, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 75 / 515 (clubs jouables ; début 0), dette médiane des endettés 3,0 M€.
Changements de division : eng.2>eng.3 2, eng.2>eng.4 1, eng.3>eng.2 3, eng.3>eng.4 4, eng.4>eng.3 5, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 1, ger.3>ger.2 1, ita.1>ita.2 3, ita.
```
