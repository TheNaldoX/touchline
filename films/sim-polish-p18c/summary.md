# Simulation `polish-p18c`

## CoreTests

1490/1490 tests réussis en 39s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.60 | 2.74 / 2.40 / 2.56 / 2.72 | 2,5 – 3,0 | OK |
| xG | 2.31 | 2.60 / 2.11 / 2.36 / 2.19 | ~2,6 |  |
| Tirs | 22.49 | 23.98 / 21.67 / 22.91 / 21.41 | 22 – 28 | OK |
| Tirs cadrés | 7.79 | 8.39 / 7.55 / 7.58 / 7.63 | 7 – 10 | OK |
| Corners | 7.84 | 7.84 / 7.59 / 8.04 / 7.91 | 8 – 11 | BAS |
| Fautes | 20.23 | 20.55 / 20.41 / 19.17 / 20.79 | 20 – 26 | OK |
| Cartons jaunes | 3.60 | 3.57 / 3.67 / 3.45 / 3.72 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.06 / 0.09 / 0.10 / 0.10 | ~0,1 |  |
| Penalties | 0.21 | 0.24 / 0.20 / 0.20 / 0.20 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.30 | 5.24 / 5.43 / 5.49 / 5.04 | 3 – 5 | HAUT |
| Touches | 48.91 | 48.69 / 49.30 / 48.90 / 48.73 | 35 – 50 | OK |
| Sorties de but | 15.20 | 15.38 / 14.68 / 15.88 / 14.86 | 14 – 20 | OK |
| Coups francs | 25.32 | 25.55 / 25.64 / 24.46 / 25.63 | 20 – 26 | OK |
| Passes | 825.46 | 817.40 / 828.14 / 826.00 / 830.29 | 800 – 1000 | OK |
| Réussite passes % | 76.55 | 76.65 / 76.37 / 76.46 / 76.72 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.9 | 51.0 / 56.8 / 69.8 / 54.2 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 55.6 / 55.3 / 54.8 / 55.8 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 45.3 | 25.2 | 1.40 | 1.02 |
| 3–6 | 126 | 57.1 | 21.4 | 1.73 | 1.13 |
| 6–10 | 44 | 52.3 | 27.3 | 1.70 | 1.00 |
| 10–+ | 16 | 75.0 | 6.2 | 2.72 | 0.57 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 23 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 68 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
