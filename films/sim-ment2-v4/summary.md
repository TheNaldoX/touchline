# Simulation `ment2-v4`

## CoreTests

1540/1540 tests réussis en 36s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.70 | 2.62 / 2.70 / 2.72 / 2.63 / 2.68 / 2.73 / 2.88 / 2.62 | 2,5 – 3,0 | OK |
| xG | 2.57 | 2.54 / 2.58 / 2.60 / 2.45 / 2.58 / 2.59 / 2.68 / 2.55 | ~2,6 |  |
| Tirs | 23.09 | 22.70 / 22.90 / 23.29 / 22.38 / 23.49 / 23.63 / 23.50 / 22.83 | 22 – 28 | OK |
| Tirs cadrés | 7.18 | 6.87 / 7.12 / 7.36 / 7.00 / 7.27 / 7.47 / 7.37 / 6.98 | 7 – 10 | OK |
| Corners | 7.97 | 8.18 / 7.61 / 8.01 / 7.76 / 8.20 / 7.97 / 8.08 / 7.97 | 8 – 11 | BAS |
| Fautes | 21.05 | 21.35 / 20.94 / 20.92 / 21.61 / 20.74 / 20.91 / 20.98 / 20.93 | 20 – 26 | OK |
| Cartons jaunes | 3.70 | 3.62 / 3.75 / 3.79 / 3.76 / 3.68 / 3.68 / 3.67 / 3.65 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.10 / 0.12 / 0.06 / 0.07 / 0.09 / 0.10 / 0.07 | ~0,1 |  |
| Penalties | 0.25 | 0.26 / 0.28 / 0.22 / 0.24 / 0.20 / 0.24 / 0.35 / 0.19 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.42 | 4.48 / 4.55 / 4.39 / 4.31 / 4.37 / 4.38 / 4.53 / 4.35 | 3 – 5 | OK |
| Touches | 49.01 | 48.47 / 48.43 / 49.55 / 48.44 / 50.21 / 49.57 / 48.38 / 49.02 | 35 – 50 | OK |
| Sorties de but | 15.35 | 15.30 / 15.67 / 15.41 / 14.83 / 15.40 / 15.34 / 15.55 / 15.32 | 14 – 20 | OK |
| Coups francs | 25.22 | 25.57 / 25.21 / 25.09 / 25.68 / 24.91 / 25.05 / 25.17 / 25.10 | 20 – 26 | OK |
| Passes | 848.76 | 846.19 / 852.01 / 845.79 / 862.13 / 843.12 / 844.38 / 849.80 / 846.64 | 800 – 1000 | OK |
| Réussite passes % | 77.00 | 76.99 / 77.08 / 76.91 / 77.18 / 76.99 / 76.95 / 77.04 / 76.85 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.7 | 58.9 / 57.4 / 50.0 / 55.8 / 58.6 / 61.7 / 55.1 / 56.3 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 54.9 / 55.3 / 55.3 / 54.5 / 55.9 / 55.8 / 55.3 / 55.3 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 42.2 | 26.2 | 1.40 | 1.15 |
| 3–6 | 661 | 49.5 | 25.0 | 1.68 | 1.05 |
| 6–10 | 312 | 65.7 | 17.6 | 2.20 | 0.82 |
| 10–+ | 104 | 76.0 | 14.4 | 2.72 | 0.86 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 14 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 304 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
