# Simulation `base`

## CoreTests

1490/1490 tests réussis en 39s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.80 | 3.01 / 2.47 / 2.91 / 2.80 | 2,5 – 3,0 | OK |
| xG | 2.64 | 2.63 / 2.55 / 2.72 / 2.67 | ~2,6 |  |
| Tirs | 24.73 | 24.73 / 24.51 / 25.32 / 24.36 | 22 – 28 | OK |
| Tirs cadrés | 8.01 | 8.09 / 7.86 / 8.18 / 7.92 | 7 – 10 | OK |
| Corners | 8.68 | 8.34 / 8.17 / 9.20 / 9.03 | 8 – 11 | OK |
| Fautes | 20.75 | 21.40 / 20.53 / 20.67 / 20.40 | 20 – 26 | OK |
| Cartons jaunes | 3.75 | 3.77 / 3.72 / 3.79 / 3.73 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.09 / 0.10 / 0.10 / 0.03 | ~0,1 |  |
| Penalties | 0.27 | 0.28 / 0.15 / 0.32 / 0.32 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.84 | 4.97 / 4.78 / 5.06 / 4.54 | 3 – 5 | OK |
| Touches | 47.27 | 48.39 / 47.51 / 47.27 / 45.91 | 35 – 50 | OK |
| Sorties de but | 16.14 | 16.03 / 16.42 / 16.26 / 15.85 | 14 – 20 | OK |
| Coups francs | 25.32 | 26.09 / 25.16 / 25.41 / 24.62 | 20 – 26 | OK |
| Passes | 787.17 | 775.83 / 792.95 / 779.34 / 800.55 | 800 – 1000 | BAS |
| Réussite passes % | 76.44 | 76.35 / 76.54 / 76.14 / 76.74 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.1 | 58.8 / 56.8 / 60.5 / 60.4 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 55.7 / 54.9 / 54.8 / 54.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 43.0 | 22.0 | 1.43 | 1.21 |
| 3–6 | 126 | 54.0 | 22.2 | 1.82 | 1.10 |
| 6–10 | 44 | 68.2 | 22.7 | 1.99 | 0.71 |
| 10–+ | 16 | 75.0 | 18.7 | 3.08 | 1.27 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 10 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 85 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
