# Simulation `ci-speed-2`

## CoreTests

1371/1371 tests réussis en 106s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.85 | 3.13 / 2.61 / 2.77 / 2.89 | 2,5 – 3,0 | OK |
| xG | 2.71 | 2.78 / 2.64 / 2.71 / 2.71 | ~2,6 |  |
| Tirs | 24.83 | 25.92 / 24.33 / 25.11 / 23.97 | 22 – 28 | OK |
| Tirs cadrés | 8.12 | 8.93 / 7.93 / 7.84 / 7.80 | 7 – 10 | OK |
| Corners | 8.56 | 8.53 / 8.48 / 8.68 / 8.57 | 8 – 11 | OK |
| Fautes | 20.87 | 21.33 / 20.93 / 20.53 / 20.68 | 20 – 26 | OK |
| Cartons jaunes | 3.63 | 3.76 / 3.60 / 3.55 / 3.61 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.10 / 0.08 / 0.09 / 0.07 | ~0,1 |  |
| Penalties | 0.28 | 0.29 / 0.27 / 0.26 / 0.31 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.75 | 5.00 / 4.76 / 4.72 / 4.50 | 3 – 5 | OK |
| Touches | 47.84 | 48.73 / 47.24 / 47.78 / 47.60 | 35 – 50 | OK |
| Sorties de but | 16.17 | 15.86 / 16.47 / 16.58 / 15.77 | 14 – 20 | OK |
| Coups francs | 25.33 | 26.04 / 25.42 / 24.99 / 24.87 | 20 – 26 | OK |
| Passes | 783.26 | 770.90 / 782.50 / 786.12 / 793.51 | 800 – 1000 | BAS |
| Réussite passes % | 76.40 | 76.37 / 76.35 / 76.28 / 76.59 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 61.9 | 62.3 / 63.6 / 64.3 / 57.5 | 52 – 62 | OK |
| Possession du favori % | 54.6 | 55.8 / 54.2 / 54.6 / 53.7 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 41.6 | 19.6 | 1.37 | 1.26 |
| 3–6 | 122 | 58.2 | 19.7 | 1.90 | 1.05 |
| 6–10 | 45 | 71.1 | 17.8 | 2.28 | 0.95 |
| 10–+ | 19 | 63.1 | 26.3 | 2.72 | 1.01 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 23463 joueurs (0 générés en 2 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 877,129, humeur 75, capacité 27,549, trésorerie 7,7 M€, dette 0,0 M€, confiance 53, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 928,345, humeur 69, capacité 27,549, trésorerie 23,7 M€, dette 0,0 M€, confiance 27, statut employed
84 matchs joués par le club, 104 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 928,345, humeur 69, capacité 27,549, trésorerie 23,7 M€, dette 0,0 M€, confiance 27, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 28, max 37 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,2 M€.
Changements de division : eng.1>eng.2 2, eng.2>eng.1 2, eng.2>eng.3 2, eng.2>eng.4 1, eng.3>eng.2 3, eng.3>eng.4 4, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 2, ger.
```
