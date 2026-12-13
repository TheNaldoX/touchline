# Simulation `polish-p18b`

## CoreTests

1490/1490 tests réussis en 50s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.38 | 2.50 / 2.25 / 2.54 / 2.24 | 2,5 – 3,0 | BAS |
| xG | 2.29 | 2.37 / 2.15 / 2.51 / 2.15 | ~2,6 |  |
| Tirs | 22.18 | 22.84 / 21.36 / 23.06 / 21.44 | 22 – 28 | OK |
| Tirs cadrés | 7.18 | 7.59 / 6.99 / 7.31 / 6.85 | 7 – 10 | OK |
| Corners | 8.04 | 7.85 / 8.23 / 8.43 / 7.65 | 8 – 11 | OK |
| Fautes | 20.26 | 20.65 / 20.05 / 19.90 / 20.45 | 20 – 26 | OK |
| Cartons jaunes | 3.65 | 3.55 / 3.76 / 3.72 / 3.56 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.08 / 0.10 / 0.08 / 0.10 | ~0,1 |  |
| Penalties | 0.21 | 0.25 / 0.14 / 0.31 / 0.13 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.05 | 5.02 / 4.90 / 5.17 / 5.13 | 3 – 5 | HAUT |
| Touches | 49.61 | 50.00 / 49.78 / 49.98 / 48.67 | 35 – 50 | OK |
| Sorties de but | 15.37 | 15.32 / 15.25 / 15.73 / 15.19 | 14 – 20 | OK |
| Coups francs | 25.11 | 25.42 / 24.81 / 24.76 / 25.45 | 20 – 26 | OK |
| Passes | 826.17 | 825.02 / 820.74 / 817.09 / 841.82 | 800 – 1000 | OK |
| Réussite passes % | 76.42 | 76.44 / 76.45 / 76.20 / 76.58 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.8 | 60.8 / 68.2 / 60.5 / 45.8 | 52 – 62 | OK |
| Possession du favori % | 55.0 | 54.7 / 55.6 / 55.1 / 54.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 34.1 | 35.5 | 1.17 | 1.07 |
| 3–6 | 126 | 55.5 | 20.6 | 1.49 | 0.82 |
| 6–10 | 44 | 63.7 | 22.7 | 1.85 | 0.75 |
| 10–+ | 16 | 68.7 | 18.7 | 3.01 | 1.25 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 84 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
