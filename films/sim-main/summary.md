# Simulation `main`

## CoreTests

1502/1502 tests réussis en 42s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.55 | 2.55 / 2.58 / 2.32 / 2.42 / 2.53 / 2.85 / 2.65 / 2.53 | 2,5 – 3,0 | OK |
| xG | 2.50 | 2.52 / 2.44 / 2.41 / 2.42 / 2.57 / 2.59 / 2.58 / 2.48 | ~2,6 |  |
| Tirs | 23.67 | 23.79 / 23.67 / 23.28 / 22.82 / 23.84 / 24.23 / 24.58 / 23.17 | 22 – 28 | OK |
| Tirs cadrés | 7.65 | 7.68 / 7.55 / 7.26 / 7.43 / 7.38 / 8.24 / 8.12 / 7.51 | 7 – 10 | OK |
| Corners | 8.13 | 8.25 / 8.33 / 8.21 / 8.03 / 7.79 / 7.90 / 8.10 / 8.40 | 8 – 11 | OK |
| Fautes | 20.30 | 19.97 / 20.76 / 19.88 / 20.45 / 20.04 / 20.36 / 20.60 / 20.30 | 20 – 26 | OK |
| Cartons jaunes | 3.63 | 3.51 / 3.74 / 3.68 / 3.83 / 3.34 / 3.81 / 3.52 / 3.65 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.14 / 0.17 / 0.08 / 0.08 / 0.07 / 0.06 / 0.06 / 0.09 | ~0,1 |  |
| Penalties | 0.28 | 0.31 / 0.24 / 0.24 / 0.32 / 0.30 / 0.35 / 0.28 / 0.23 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.41 | 4.59 / 3.91 / 4.22 / 4.48 / 4.62 / 4.56 / 4.23 / 4.66 | 3 – 5 | OK |
| Touches | 51.15 | 51.35 / 51.41 / 51.91 / 49.88 / 51.55 / 50.55 / 50.97 / 51.59 | 35 – 50 | HAUT |
| Sorties de but | 15.84 | 15.71 / 15.94 / 15.71 / 15.99 / 16.34 / 15.01 / 16.26 / 15.77 | 14 – 20 | OK |
| Coups francs | 24.42 | 24.25 / 24.43 / 23.86 / 24.61 / 24.36 / 24.57 / 24.55 / 24.73 | 20 – 26 | OK |
| Passes | 834.57 | 826.06 / 833.84 / 845.81 / 846.00 / 829.81 / 827.02 / 833.84 / 834.16 | 800 – 1000 | OK |
| Réussite passes % | 76.85 | 76.86 / 76.81 / 76.89 / 77.11 / 76.59 / 77.16 / 76.85 / 76.50 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.4 | 58.0 / 63.6 / 59.5 / 56.2 / 48.0 / 61.5 / 56.2 / 56.2 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 55.5 / 55.1 / 54.2 / 54.0 / 55.5 / 56.5 / 55.1 / 55.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 43.5 | 26.6 | 1.31 | 0.92 |
| 3–6 | 242 | 52.9 | 24.4 | 1.70 | 1.00 |
| 6–10 | 104 | 60.6 | 20.2 | 2.15 | 1.01 |
| 10–+ | 36 | 77.8 | 16.7 | 2.71 | 0.79 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24265 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 895,497, humeur 74, capacité 27,549, trésorerie 3,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 968,451, humeur 73, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 100, statut employed
99 matchs joués par le club, 221 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 968,451, humeur 73, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 48 (début : médiane 29).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
