# Simulation `round-t1`

## CoreTests

1494/1495 tests réussis en 55s ; 1 échec(s)

- ÉCHEC LooseBallRollTests.GroundBallRollsAboutVSquaredOverTwoA : Un ballon libre à 8 m/s ne doit pas mourir en moins de 28 m. — 21.734987 n'est pas > 28

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.79 | 2.82 / 2.80 / 2.64 / 2.75 / 2.92 / 3.02 / 2.96 / 2.45 | 2,5 – 3,0 | OK |
| xG | 2.59 | 2.56 / 2.51 / 2.42 / 2.49 / 2.80 / 2.75 / 2.63 / 2.55 | ~2,6 |  |
| Tirs | 24.66 | 24.34 / 24.32 / 24.26 / 23.80 / 25.83 / 25.39 / 24.98 / 24.38 | 22 – 28 | OK |
| Tirs cadrés | 8.05 | 8.08 / 7.62 / 7.56 / 8.09 / 8.59 / 8.67 / 8.25 / 7.54 | 7 – 10 | OK |
| Corners | 7.86 | 8.22 / 7.63 / 8.14 / 7.66 / 7.55 / 7.71 / 8.00 / 7.97 | 8 – 11 | BAS |
| Fautes | 21.19 | 21.62 / 21.52 / 21.07 / 21.33 / 20.53 / 21.13 / 21.27 / 21.05 | 20 – 26 | OK |
| Cartons jaunes | 3.78 | 3.90 / 3.81 / 3.75 / 3.65 / 3.56 / 4.05 / 3.80 / 3.69 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.12 / 0.10 / 0.07 / 0.09 / 0.08 / 0.16 / 0.08 / 0.09 | ~0,1 |  |
| Penalties | 0.23 | 0.24 / 0.22 / 0.22 / 0.21 / 0.29 / 0.23 / 0.22 / 0.22 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.40 | 4.23 / 4.09 / 4.49 / 4.33 / 4.47 / 4.28 / 4.63 / 4.70 | 3 – 5 | OK |
| Touches | 47.78 | 47.10 / 47.67 / 47.13 / 46.53 / 50.54 / 46.40 / 48.63 / 48.24 | 35 – 50 | OK |
| Sorties de but | 15.68 | 15.87 / 16.15 / 15.52 / 14.94 / 15.69 / 16.41 / 15.57 / 15.28 | 14 – 20 | OK |
| Coups francs | 25.36 | 25.61 / 25.39 / 25.34 / 25.45 / 24.71 / 25.18 / 25.68 / 25.53 | 20 – 26 | OK |
| Passes | 857.64 | 854.25 / 859.70 / 854.81 / 881.38 / 849.45 / 858.64 / 848.96 / 853.97 | 800 – 1000 | OK |
| Réussite passes % | 77.02 | 77.10 / 77.08 / 77.07 / 77.29 / 76.71 / 77.31 / 76.82 / 76.81 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 54.3 | 68.0 / 59.1 / 50.0 / 35.4 / 56.0 / 55.8 / 56.2 / 54.2 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.9 / 54.9 / 54.6 / 54.9 / 55.8 / 55.8 / 54.4 / 55.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 45.7 | 24.4 | 1.47 | 1.11 |
| 3–6 | 242 | 48.3 | 28.5 | 1.73 | 1.17 |
| 6–10 | 104 | 63.5 | 24.0 | 2.36 | 0.90 |
| 10–+ | 36 | 69.4 | 8.3 | 2.70 | 0.86 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24265 joueurs (0 générés en 12 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 895,497, humeur 74, capacité 27,549, trésorerie 3,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
97 matchs joués par le club, 275 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 48 (début : médiane 29).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,2 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.06 | 0.06 | 0.00 ± 0.05 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.36 | 1.40 | 0.04 ± 0.24 | non concluant |
| Buts contre | 1.04 | 1.09 | 0.05 ± 0.20 | non concluant |
| Différence de buts | 0.32 | 0.31 | -0.01 ± 0.31 | non concluant |
| xG pour | 1.49 | 1.40 | -0.09 ± 0.13 | non concluant |
| xG contre | 1.09 | 1.07 | -0.02 ± 0.10 | non concluant |
| Tirs pour | 13.77 | 13.44 | -0.33 ± 0.85 | non concluant |
| Tirs contre | 10.22 | 10.46 | 0.24 ± 0.61 | non concluant |
| Possession % | 49.94 | 50.23 | 0.29 ± 0.83 | non concluant |
| Passes réussies % | 77.42 | 77.79 | 0.37 ± 0.46 | non concluant |
| Centres | 22.45 | 22.36 | -0.09 ± 1.03 | non concluant |
| Passes profondeur subies | 6.88 | 7.07 | 0.19 ± 0.61 | non concluant |
| Hors-jeu adverses | 1.91 | 2.03 | 0.12 ± 0.32 | non concluant |
| Récupérations | 103.69 | 103.65 | -0.04 ± 2.14 | non concluant |
| Récupérations hautes | 16.97 | 16.74 | -0.23 ± 1.15 | non concluant |
| Fautes | 10.66 | 10.90 | 0.24 ± 0.70 | non concluant |
| Condition finale % | 91.94 | 91.96 | 0.02 ± 0.16 | non concluant |
| Distance courue km | 101.14 | 101.35 | 0.22 ± 1.59 | non concluant |
| Contre-attaques subies | 0.51 | 0.68 | 0.17 ± 0.18 | non concluant |
| Tirs sur contre subis | 0.06 | 0.05 | -0.01 ± 0.05 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.26 | 1.08 | 0.18 | 0.33 | 1.44 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.08 | 0.97 | 0.11 | 0.17 | 1.43 | -0.01 ± 0.22 | ok |
| 4-2-3-1 | 1.74 | 1.56 | 0.17 | 0.32 | 1.35 | -0.08 ± 0.25 | ok |
| 3-4-2-1 | 1.54 | 1.47 | 0.07 | 0.13 | 1.40 | -0.04 ± 0.24 | ok |
| 4-1-4-1 | 1.08 | 0.91 | 0.18 | 0.51 | 1.41 | -0.03 ± 0.23 | ok |
| 4-3-1-2 | 1.82 | 1.23 | 0.59 | 0.93 | 1.67 | 0.23 ± 0.23 | ok |
| 4-4-1-1 | 1.55 | 1.02 | 0.53 | 0.60 | 1.61 | 0.18 ± 0.25 | ok |
| 4-1-2-1-2 | 1.34 | 0.94 | 0.41 | 0.83 | 1.53 | 0.10 ± 0.22 | ok |
| 4-2-2-2 | 1.95 | 1.30 | 0.64 | 0.45 | 1.79 | 0.36 ± 0.22 | domine ? |
| 3-5-2 | 1.12 | 1.21 | -0.09 | -0.09 | 1.25 | -0.18 ± 0.25 | ok |
| 3-4-3 | 1.39 | 1.43 | -0.04 | -0.05 | 1.28 | -0.16 ± 0.23 | ok |
| 5-3-2 | 0.57 | 0.99 | -0.42 | -0.24 | 1.01 | -0.43 ± 0.24 | faible ? |
| 5-4-1 | 0.55 | 0.80 | -0.26 | -0.20 | 1.12 | -0.31 ± 0.23 | ok |
```
