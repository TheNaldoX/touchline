# Simulation `tactics-depth2`

## CoreTests

1475/1475 tests réussis en 56s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.86 | 3.15 / 2.58 / 2.83 / 2.89 | 2,5 – 3,0 | OK |
| xG | 2.71 | 2.79 / 2.64 / 2.70 / 2.71 | ~2,6 |  |
| Tirs | 24.82 | 25.90 / 24.32 / 25.09 / 23.97 | 22 – 28 | OK |
| Tirs cadrés | 8.14 | 8.93 / 7.91 / 7.91 / 7.80 | 7 – 10 | OK |
| Corners | 8.59 | 8.45 / 8.61 / 8.74 / 8.57 | 8 – 11 | OK |
| Fautes | 20.85 | 21.34 / 20.86 / 20.51 / 20.68 | 20 – 26 | OK |
| Cartons jaunes | 3.61 | 3.75 / 3.55 / 3.55 / 3.61 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.10 / 0.08 / 0.09 / 0.07 | ~0,1 |  |
| Penalties | 0.28 | 0.30 / 0.27 / 0.25 / 0.31 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.75 | 5.03 / 4.79 / 4.69 / 4.50 | 3 – 5 | OK |
| Touches | 47.80 | 48.87 / 47.23 / 47.51 / 47.60 | 35 – 50 | OK |
| Sorties de but | 16.18 | 15.85 / 16.53 / 16.59 / 15.77 | 14 – 20 | OK |
| Coups francs | 25.32 | 26.07 / 25.38 / 24.95 / 24.87 | 20 – 26 | OK |
| Passes | 783.32 | 770.68 / 782.24 / 786.85 / 793.51 | 800 – 1000 | BAS |
| Réussite passes % | 76.41 | 76.38 / 76.36 / 76.30 / 76.59 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 61.9 | 62.3 / 63.6 / 64.3 / 57.5 | 52 – 62 | OK |
| Possession du favori % | 54.6 | 55.9 / 54.2 / 54.6 / 53.7 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 42.5 | 19.6 | 1.37 | 1.23 |
| 3–6 | 122 | 58.2 | 19.7 | 1.90 | 1.05 |
| 6–10 | 45 | 71.1 | 17.8 | 2.31 | 0.95 |
| 10–+ | 19 | 63.1 | 26.3 | 2.72 | 1.01 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 23463 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,5 M€, parts 0 %, abonnés 883,330, humeur 73, capacité 27,549, trésorerie 7,8 M€, dette 0,0 M€, confiance 51, statut employed
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 920,203, humeur 68, capacité 27,549, trésorerie 23,9 M€, dette 0,0 M€, confiance 33, statut employed
82 matchs joués par le club, 88 s
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 920,203, humeur 68, capacité 27,549, trésorerie 23,9 M€, dette 0,0 M€, confiance 33, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 28, max 35 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 40 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 8, eng.4>eng.3 8, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.04 | 0.06 | 0.02 ± 0.05 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.32 | 1.42 | 0.10 ± 0.24 | non concluant |
| Buts contre | 1.30 | 1.24 | -0.06 ± 0.24 | non concluant |
| Différence de buts | 0.02 | 0.18 | 0.16 ± 0.34 | non concluant |
| xG pour | 1.44 | 1.39 | -0.06 ± 0.12 | non concluant |
| xG contre | 1.24 | 1.18 | -0.06 ± 0.11 | non concluant |
| Tirs pour | 13.63 | 13.46 | -0.17 ± 0.73 | non concluant |
| Tirs contre | 10.33 | 10.69 | 0.36 ± 0.75 | non concluant |
| Possession % | 50.10 | 49.87 | -0.23 ± 0.70 | non concluant |
| Passes réussies % | 76.56 | 76.40 | -0.16 ± 0.47 | non concluant |
| Centres | 24.48 | 23.96 | -0.52 ± 1.04 | non concluant |
| Passes profondeur subies | 7.04 | 7.35 | 0.31 ± 0.60 | non concluant |
| Hors-jeu adverses | 2.09 | 2.12 | 0.03 ± 0.29 | non concluant |
| Récupérations | 101.45 | 100.32 | -1.13 ± 1.56 | non concluant |
| Récupérations hautes | 16.87 | 16.23 | -0.64 ± 1.03 | non concluant |
| Fautes | 10.48 | 10.32 | -0.16 ± 0.72 | non concluant |
| Condition finale % | 92.09 | 92.05 | -0.05 ± 0.13 | non concluant |
| Distance courue km | 99.95 | 99.67 | -0.28 ± 1.14 | non concluant |
| Contre-attaques subies | 0.48 | 0.49 | 0.01 ± 0.15 | non concluant |
| Tirs sur contre subis | 0.04 | 0.07 | 0.03 ± 0.06 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.34 | 1.25 | 0.10 | 0.28 | 1.31 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.30 | 1.06 | 0.23 | 0.13 | 1.53 | 0.22 ± 0.24 | ok |
| 4-2-3-1 | 2.30 | 1.66 | 0.64 | 0.39 | 1.65 | 0.33 ± 0.22 | ok |
| 3-4-2-1 | 1.57 | 1.59 | -0.02 | 0.12 | 1.26 | -0.05 ± 0.23 | ok |
| 4-1-4-1 | 1.30 | 0.84 | 0.46 | 0.56 | 1.61 | 0.30 ± 0.25 | ok |
| 4-3-1-2 | 2.06 | 1.32 | 0.74 | 0.90 | 1.71 | 0.39 ± 0.24 | domine ? |
| 4-4-1-1 | 1.65 | 1.20 | 0.45 | 0.56 | 1.59 | 0.28 ± 0.24 | ok |
| 4-1-2-1-2 | 2.02 | 1.25 | 0.77 | 0.40 | 1.78 | 0.47 ± 0.24 | domine ? |
| 4-2-2-2 | 2.19 | 1.77 | 0.41 | 0.54 | 1.56 | 0.25 ± 0.21 | ok |
| 3-5-2 | 1.35 | 1.36 | -0.01 | 0.02 | 1.24 | -0.08 ± 0.22 | ok |
| 3-4-3 | 1.69 | 1.66 | 0.03 | 0.02 | 1.39 | 0.07 ± 0.22 | ok |
| 5-3-2 | 0.74 | 1.10 | -0.35 | -0.26 | 1.06 | -0.25 ± 0.21 | ok |
| 5-4-1 | 0.72 | 1.04 | -0.33 | -0.28 | 1.07 | -0.24 ± 0.22 | ok |
```
