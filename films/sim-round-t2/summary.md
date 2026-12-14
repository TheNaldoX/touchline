# Simulation `round-t2`

## CoreTests

1493/1495 tests réussis en 59s ; 2 échec(s)

- ÉCHEC DecisionAuditTests.MentalityShiftsPassRiskAndSparesCrosses : 0.25 n'est pas <= 0.15
- ÉCHEC LooseBallRollTests.GroundBallRollsAboutVSquaredOverTwoA : Un ballon libre à 8 m/s ne doit pas mourir en moins de 28 m. — 21.734987 n'est pas > 28

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.78 | 2.88 / 2.76 / 2.51 / 2.66 / 2.85 / 3.05 / 2.97 / 2.54 | 2,5 – 3,0 | OK |
| xG | 2.61 | 2.59 / 2.53 / 2.41 / 2.51 / 2.80 / 2.76 / 2.71 / 2.58 | ~2,6 |  |
| Tirs | 24.94 | 24.30 / 24.41 / 24.29 / 24.03 / 26.23 / 26.02 / 25.59 / 24.64 | 22 – 28 | OK |
| Tirs cadrés | 8.09 | 8.26 / 7.72 / 7.49 / 7.99 / 8.52 / 8.79 / 8.23 / 7.69 | 7 – 10 | OK |
| Corners | 7.95 | 8.42 / 7.52 / 8.08 / 7.56 / 7.52 / 8.28 / 8.16 / 8.09 | 8 – 11 | BAS |
| Fautes | 20.99 | 21.64 / 21.31 / 20.48 / 21.36 / 20.18 / 21.21 / 20.84 / 20.89 | 20 – 26 | OK |
| Cartons jaunes | 3.79 | 3.95 / 3.83 / 3.72 / 3.78 / 3.67 / 3.94 / 3.82 / 3.63 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.11 / 0.08 / 0.07 / 0.15 / 0.08 / 0.14 / 0.11 / 0.04 | ~0,1 |  |
| Penalties | 0.23 | 0.27 / 0.26 / 0.20 / 0.19 / 0.23 / 0.19 / 0.27 / 0.20 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.46 | 4.23 / 4.37 / 4.49 / 4.48 / 4.58 / 4.24 / 4.56 / 4.73 | 3 – 5 | OK |
| Touches | 47.61 | 46.90 / 47.59 / 47.47 / 46.64 / 50.15 / 45.88 / 47.79 / 48.46 | 35 – 50 | OK |
| Sorties de but | 15.92 | 16.16 / 15.92 / 15.91 / 15.19 / 15.86 / 16.53 / 16.24 / 15.54 | 14 – 20 | OK |
| Coups francs | 25.22 | 25.60 / 25.42 / 24.77 / 25.65 / 24.53 / 25.26 / 25.13 / 25.42 | 20 – 26 | OK |
| Passes | 858.15 | 849.82 / 863.02 / 858.35 / 878.03 / 854.90 / 857.70 / 845.90 / 857.45 | 800 – 1000 | OK |
| Réussite passes % | 77.10 | 77.14 / 77.11 / 77.23 / 77.51 / 76.81 / 77.29 / 76.94 / 76.80 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 55.2 | 56.0 / 61.4 / 54.8 / 39.6 / 58.0 / 59.6 / 56.2 / 56.2 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.4 / 55.4 / 55.3 / 54.9 / 55.8 / 55.3 / 54.7 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 46.2 | 25.4 | 1.49 | 1.08 |
| 3–6 | 242 | 49.2 | 26.0 | 1.68 | 1.10 |
| 6–10 | 104 | 64.4 | 26.9 | 2.38 | 0.79 |
| 10–+ | 36 | 69.4 | 8.3 | 2.72 | 1.14 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24265 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 895,497, humeur 74, capacité 27,549, trésorerie 3,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
97 matchs joués par le club, 299 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 48 (début : médiane 29).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,2 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```
