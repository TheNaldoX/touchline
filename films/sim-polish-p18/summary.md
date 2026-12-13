# Simulation `polish-p18`

## CoreTests

1490/1490 tests réussis en 34s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.50 | 2.72 / 2.32 / 2.44 / 2.52 | 2,5 – 3,0 | OK |
| xG | 2.39 | 2.49 / 2.25 / 2.52 / 2.29 | ~2,6 |  |
| Tirs | 23.22 | 24.74 / 22.57 / 23.51 / 22.06 | 22 – 28 | OK |
| Tirs cadrés | 7.50 | 8.29 / 7.26 / 7.55 / 6.90 | 7 – 10 | OK |
| Corners | 8.02 | 8.20 / 7.55 / 8.74 / 7.58 | 8 – 11 | OK |
| Fautes | 20.31 | 20.55 / 20.66 / 19.66 / 20.38 | 20 – 26 | OK |
| Cartons jaunes | 3.64 | 3.71 / 3.73 / 3.55 / 3.56 | 3 – 5 | OK |
| Cartons rouges | 0.14 | 0.14 / 0.12 / 0.15 / 0.15 | ~0,1 |  |
| Penalties | 0.23 | 0.27 / 0.13 / 0.32 / 0.21 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.29 | 5.40 / 5.30 / 5.15 / 5.31 | 3 – 5 | HAUT |
| Touches | 48.56 | 48.35 / 49.41 / 48.73 / 47.77 | 35 – 50 | OK |
| Sorties de but | 15.64 | 15.86 / 15.84 / 15.71 / 15.17 | 14 – 20 | OK |
| Coups francs | 25.37 | 25.68 / 25.83 / 24.49 / 25.48 | 20 – 26 | OK |
| Passes | 824.32 | 815.71 / 817.98 / 823.92 / 839.68 | 800 – 1000 | OK |
| Réussite passes % | 76.76 | 76.61 / 76.59 / 76.73 / 77.11 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 53.6 | 58.8 / 50.0 / 53.5 / 52.1 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 56.2 / 55.4 / 54.3 / 54.3 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 37.4 | 26.2 | 1.22 | 1.22 |
| 3–6 | 126 | 48.4 | 28.6 | 1.55 | 1.00 |
| 6–10 | 44 | 61.4 | 22.7 | 1.79 | 0.81 |
| 10–+ | 16 | 75.0 | 18.8 | 2.09 | 0.83 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 75 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
