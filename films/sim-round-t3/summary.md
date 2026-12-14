# Simulation `round-t3`

## CoreTests

1495/1495 tests réussis en 37s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.56 | 2.54 / 2.65 / 2.35 / 2.07 / 2.67 / 2.71 / 2.73 / 2.74 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.46 / 2.41 / 2.53 / 2.32 / 2.58 / 2.58 / 2.53 / 2.41 | ~2,6 |  |
| Tirs | 23.98 | 24.86 / 23.26 / 23.92 / 22.93 / 24.05 / 24.22 / 24.70 / 23.87 | 22 – 28 | OK |
| Tirs cadrés | 7.69 | 7.56 / 7.85 / 7.68 / 7.49 / 7.35 / 7.93 / 8.14 / 7.55 | 7 – 10 | OK |
| Corners | 8.38 | 8.99 / 8.14 / 8.24 / 8.55 / 7.93 / 8.33 / 8.03 / 8.79 | 8 – 11 | OK |
| Fautes | 20.94 | 21.14 / 20.88 / 21.10 / 21.77 / 20.33 / 20.68 / 20.67 / 20.98 | 20 – 26 | OK |
| Cartons jaunes | 3.72 | 3.88 / 3.66 / 3.66 / 3.72 / 3.89 / 3.69 / 3.62 / 3.64 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.13 / 0.07 / 0.05 / 0.12 / 0.05 / 0.09 / 0.05 / 0.06 | ~0,1 |  |
| Penalties | 0.23 | 0.15 / 0.25 / 0.19 / 0.23 / 0.26 / 0.21 / 0.22 / 0.30 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.51 | 4.44 / 4.57 / 4.39 / 4.43 / 4.69 / 4.55 / 4.58 / 4.43 | 3 – 5 | OK |
| Touches | 48.92 | 48.08 / 48.44 / 49.08 / 48.12 / 50.66 / 48.05 / 50.43 / 48.49 | 35 – 50 | OK |
| Sorties de but | 15.33 | 15.57 / 15.21 / 15.19 / 14.70 / 15.49 / 15.08 / 15.21 / 16.20 | 14 – 20 | OK |
| Coups francs | 25.23 | 25.43 / 25.20 / 25.30 / 25.97 / 24.76 / 25.02 / 25.03 / 25.11 | 20 – 26 | OK |
| Passes | 850.76 | 847.25 / 858.41 / 852.18 / 865.04 / 848.21 / 850.80 / 845.59 / 838.60 | 800 – 1000 | OK |
| Réussite passes % | 77.11 | 77.24 / 77.26 / 77.06 / 77.36 / 76.92 / 77.39 / 76.65 / 76.98 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.2 | 64.0 / 61.4 / 47.6 / 54.2 / 66.0 / 57.7 / 60.4 / 54.2 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 56.1 / 55.2 / 54.6 / 55.0 / 55.6 / 55.5 / 55.0 / 55.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 42.6 | 30.4 | 1.34 | 1.01 |
| 3–6 | 242 | 51.2 | 24.0 | 1.74 | 0.94 |
| 6–10 | 104 | 70.2 | 16.4 | 2.15 | 0.62 |
| 10–+ | 36 | 72.2 | 8.3 | 2.68 | 0.89 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24265 joueurs (0 générés en 8 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 895,497, humeur 74, capacité 27,549, trésorerie 3,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
97 matchs joués par le club, 230 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 48 (début : médiane 29).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,2 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.05 | 0.06 | 0.01 ± 0.06 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.46 | 1.55 | 0.09 ± 0.25 | non concluant |
| Buts contre | 0.98 | 1.10 | 0.12 ± 0.23 | non concluant |
| Différence de buts | 0.48 | 0.45 | -0.03 ± 0.34 | non concluant |
| xG pour | 1.37 | 1.40 | 0.03 ± 0.14 | non concluant |
| xG contre | 1.06 | 1.10 | 0.04 ± 0.13 | non concluant |
| Tirs pour | 13.79 | 13.20 | -0.59 ± 0.89 | non concluant |
| Tirs contre | 9.92 | 10.16 | 0.24 ± 0.82 | non concluant |
| Possession % | 50.20 | 50.64 | 0.44 ± 0.82 | non concluant |
| Passes réussies % | 77.63 | 77.50 | -0.13 ± 0.44 | non concluant |
| Centres | 23.02 | 22.09 | -0.93 ± 1.31 | non concluant |
| Passes profondeur subies | 7.09 | 6.62 | -0.47 ± 0.66 | non concluant |
| Hors-jeu adverses | 1.83 | 1.66 | -0.17 ± 0.31 | non concluant |
| Récupérations | 103.79 | 102.92 | -0.87 ± 1.79 | non concluant |
| Récupérations hautes | 16.59 | 16.33 | -0.26 ± 1.18 | non concluant |
| Fautes | 10.97 | 10.80 | -0.17 ± 0.71 | non concluant |
| Condition finale % | 91.96 | 92.01 | 0.05 ± 0.12 | non concluant |
| Distance courue km | 101.68 | 100.80 | -0.88 ± 1.10 | non concluant |
| Contre-attaques subies | 0.72 | 0.60 | -0.12 ± 0.21 | non concluant |
| Tirs sur contre subis | 0.05 | 0.06 | 0.01 ± 0.06 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.35 | 1.02 | 0.34 | 0.34 | 1.55 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.15 | 0.91 | 0.23 | 0.10 | 1.47 | -0.08 ± 0.23 | ok |
| 4-2-3-1 | 1.93 | 1.50 | 0.42 | 0.36 | 1.59 | 0.04 ± 0.24 | ok |
| 3-4-2-1 | 1.44 | 1.37 | 0.07 | 0.20 | 1.34 | -0.21 ± 0.22 | ok |
| 4-1-4-1 | 1.14 | 0.89 | 0.24 | 0.53 | 1.55 | 0.00 ± 0.23 | ok |
| 4-3-1-2 | 1.70 | 1.17 | 0.53 | 0.95 | 1.58 | 0.03 ± 0.24 | ok |
| 4-4-1-1 | 1.38 | 1.13 | 0.25 | 0.49 | 1.50 | -0.06 ± 0.25 | ok |
| 4-1-2-1-2 | 1.35 | 1.09 | 0.26 | 0.73 | 1.60 | 0.05 ± 0.23 | ok |
| 4-2-2-2 | 1.98 | 1.54 | 0.44 | 0.41 | 1.67 | 0.11 ± 0.24 | ok |
| 3-5-2 | 1.27 | 1.22 | 0.06 | -0.02 | 1.32 | -0.23 ± 0.23 | ok |
| 3-4-3 | 1.38 | 1.51 | -0.14 | -0.07 | 1.27 | -0.28 ± 0.24 | ok |
| 5-3-2 | 0.62 | 0.91 | -0.28 | -0.24 | 1.07 | -0.48 ± 0.24 | faible ? |
| 5-4-1 | 0.39 | 0.79 | -0.40 | -0.34 | 0.85 | -0.70 ± 0.21 | faible ? |
```
