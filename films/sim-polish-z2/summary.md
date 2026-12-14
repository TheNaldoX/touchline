# Simulation `polish-z2`

## CoreTests

1490/1490 tests réussis en 33s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.72 | 2.91 / 2.47 / 2.72 / 2.81 / 2.80 / 2.69 / 2.71 / 2.63 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.58 / 2.24 / 2.60 / 2.43 / 2.56 / 2.62 / 2.47 / 2.36 | ~2,6 |  |
| Tirs | 23.52 | 24.01 / 22.56 / 24.30 / 22.42 / 24.23 / 24.39 / 23.40 / 22.87 | 22 – 28 | OK |
| Tirs cadrés | 7.70 | 8.01 / 7.16 / 7.63 / 7.21 / 7.93 / 8.41 / 7.60 / 7.65 | 7 – 10 | OK |
| Corners | 8.38 | 8.30 / 8.12 / 8.28 / 8.51 / 8.41 / 8.61 / 8.44 / 8.39 | 8 – 11 | OK |
| Fautes | 20.38 | 20.72 / 19.84 / 19.37 / 21.35 / 19.68 / 20.15 / 20.66 / 21.28 | 20 – 26 | OK |
| Cartons jaunes | 3.73 | 3.82 / 3.93 / 3.52 / 3.46 / 3.78 / 3.53 / 3.96 / 3.87 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.10 / 0.07 / 0.09 / 0.09 / 0.08 / 0.13 / 0.07 | ~0,1 |  |
| Penalties | 0.25 | 0.32 / 0.26 / 0.19 / 0.19 / 0.30 / 0.34 / 0.23 / 0.19 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.21 | 4.30 / 4.43 / 4.42 / 4.14 / 4.24 / 4.25 / 3.94 / 4.00 | 3 – 5 | OK |
| Touches | 50.86 | 51.39 / 51.55 / 52.35 / 48.97 / 51.76 / 50.98 / 49.85 / 50.03 | 35 – 50 | HAUT |
| Sorties de but | 15.66 | 16.19 / 15.92 / 15.83 / 15.04 / 15.93 / 15.22 / 15.42 / 15.77 | 14 – 20 | OK |
| Coups francs | 24.34 | 24.70 / 24.01 / 23.60 / 25.30 / 23.62 / 24.06 / 24.37 / 25.09 | 20 – 26 | OK |
| Passes | 823.60 | 819.01 / 824.30 / 824.35 / 836.34 / 817.23 / 823.62 / 821.47 / 822.50 | 800 – 1000 | OK |
| Réussite passes % | 76.72 | 76.71 / 76.71 / 76.74 / 77.16 / 76.25 / 76.85 / 76.93 / 76.44 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.8 | 58.8 / 56.8 / 55.8 / 43.8 / 56.0 / 71.2 / 55.3 / 64.6 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 56.3 / 56.0 / 54.2 / 54.7 / 54.9 / 55.3 / 55.3 / 55.3 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 41.2 | 27.3 | 1.38 | 1.17 |
| 3–6 | 248 | 55.2 | 23.0 | 1.72 | 1.03 |
| 6–10 | 99 | 61.6 | 22.2 | 2.21 | 0.91 |
| 10–+ | 36 | 66.7 | 25.0 | 2.77 | 0.85 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 72 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
