# Simulation `mentalite-avant-300`

## CoreTests

1522/1522 tests réussis en 44s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.69 | 2.62 / 2.78 / 2.70 / 2.60 / 2.73 / 2.63 / 2.66 / 2.77 | 2,5 – 3,0 | OK |
| xG | 2.51 | 2.57 / 2.50 / 2.51 / 2.37 / 2.51 / 2.55 / 2.58 / 2.48 | ~2,6 |  |
| Tirs | 24.11 | 24.56 / 24.07 / 24.21 / 22.95 / 24.12 / 24.24 / 24.62 / 24.11 | 22 – 28 | OK |
| Tirs cadrés | 7.88 | 7.88 / 7.92 / 8.10 / 7.57 / 7.67 / 7.75 / 8.20 / 7.93 | 7 – 10 | OK |
| Corners | 8.36 | 8.79 / 8.30 / 8.63 / 7.99 / 8.27 / 8.30 / 7.98 / 8.63 | 8 – 11 | OK |
| Fautes | 20.85 | 20.58 / 20.75 / 20.54 / 21.44 / 20.58 / 20.84 / 20.90 / 21.16 | 20 – 26 | OK |
| Cartons jaunes | 3.72 | 3.67 / 3.84 / 3.53 / 3.81 / 3.80 / 3.75 / 3.59 / 3.75 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.09 / 0.09 / 0.11 / 0.10 / 0.12 / 0.07 / 0.07 | ~0,1 |  |
| Penalties | 0.23 | 0.23 / 0.25 / 0.23 / 0.21 / 0.22 / 0.24 / 0.20 / 0.28 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.44 | 4.39 / 4.45 / 4.46 / 4.53 / 4.28 / 4.45 / 4.48 / 4.51 | 3 – 5 | OK |
| Touches | 49.06 | 49.21 / 48.94 / 49.09 / 48.01 / 49.96 / 50.28 / 48.43 / 48.58 | 35 – 50 | OK |
| Sorties de but | 15.40 | 15.51 / 15.53 / 15.39 / 14.97 / 15.49 / 15.35 / 15.48 / 15.51 | 14 – 20 | OK |
| Coups francs | 25.06 | 24.73 / 24.95 / 24.77 / 25.76 / 24.64 / 25.04 / 25.19 / 25.39 | 20 – 26 | OK |
| Passes | 846.14 | 842.51 / 849.04 / 842.16 / 860.28 / 846.23 / 839.89 / 851.48 / 837.54 | 800 – 1000 | OK |
| Réussite passes % | 76.93 | 76.82 / 77.12 / 76.81 / 77.13 / 76.97 / 76.76 / 76.91 / 76.93 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.9 | 57.5 / 64.0 / 52.8 / 56.7 / 61.7 / 61.0 / 58.3 / 59.3 | 52 – 62 | OK |
| Possession du favori % | 55.6 | 56.1 / 54.7 / 54.6 / 55.5 / 55.6 / 56.4 / 55.9 / 55.8 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 41.8 | 27.4 | 1.37 | 1.13 |
| 3–6 | 661 | 51.9 | 24.5 | 1.72 | 0.99 |
| 6–10 | 312 | 68.6 | 17.3 | 2.40 | 0.79 |
| 10–+ | 104 | 74.0 | 15.4 | 2.88 | 0.87 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 7,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 19,7 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 187 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 19,7 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
