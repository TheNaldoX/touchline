# Simulation `tactics-depth`

## CoreTests

1475/1475 tests réussis en 50s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 3.04 | 3.35 / 3.03 / 2.82 / 2.94 | 2,5 – 3,0 | HAUT |
| xG | 2.75 | 2.95 / 2.69 / 2.73 / 2.61 | ~2,6 |  |
| Tirs | 25.43 | 26.31 / 25.21 / 25.43 / 24.78 | 22 – 28 | OK |
| Tirs cadrés | 8.79 | 9.24 / 8.62 / 8.43 / 8.85 | 7 – 10 | OK |
| Corners | 8.84 | 8.61 / 8.85 / 9.55 / 8.35 | 8 – 11 | OK |
| Fautes | 20.98 | 20.87 / 20.51 / 20.96 / 21.59 | 20 – 26 | OK |
| Cartons jaunes | 3.56 | 3.48 / 3.75 / 3.33 / 3.67 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.09 / 0.15 / 0.06 / 0.09 | ~0,1 |  |
| Penalties | 0.23 | 0.33 / 0.18 / 0.19 / 0.22 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.71 | 4.68 / 4.82 / 4.73 / 4.63 | 3 – 5 | OK |
| Touches | 46.12 | 47.57 / 46.06 / 46.15 / 44.69 | 35 – 50 | OK |
| Sorties de but | 16.38 | 16.14 / 17.05 / 16.41 / 15.91 | 14 – 20 | OK |
| Coups francs | 25.47 | 25.22 / 25.15 / 25.50 / 26.00 | 20 – 26 | OK |
| Passes | 788.78 | 782.75 / 780.56 / 786.86 / 804.94 | 800 – 1000 | BAS |
| Réussite passes % | 76.59 | 76.54 / 76.60 / 76.29 / 76.93 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 61.1 | 64.2 / 63.6 / 54.8 / 61.7 | 52 – 62 | OK |
| Possession du favori % | 54.8 | 56.1 / 53.9 / 54.1 / 55.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 43.9 | 18.7 | 1.52 | 1.26 |
| 3–6 | 122 | 55.7 | 22.9 | 2.08 | 1.13 |
| 6–10 | 45 | 73.3 | 8.9 | 2.70 | 0.89 |
| 10–+ | 19 | 68.4 | 15.8 | 2.85 | 0.92 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 23463 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,5 M€, parts 0 %, abonnés 883,330, humeur 73, capacité 27,549, trésorerie 7,8 M€, dette 0,0 M€, confiance 51, statut employed
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 920,203, humeur 68, capacité 27,549, trésorerie 23,9 M€, dette 0,0 M€, confiance 33, statut employed
82 matchs joués par le club, 79 s
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 920,203, humeur 68, capacité 27,549, trésorerie 23,9 M€, dette 0,0 M€, confiance 33, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 28, max 35 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 40 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 8, eng.4>eng.3 8, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.06 | 0.09 | 0.03 ± 0.05 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.53 | 1.48 | -0.05 ± 0.24 | non concluant |
| Buts contre | 1.35 | 1.10 | -0.25 ± 0.25 | non concluant |
| Différence de buts | 0.18 | 0.38 | 0.20 ± 0.33 | non concluant |
| xG pour | 1.44 | 1.37 | -0.07 ± 0.12 | non concluant |
| xG contre | 1.16 | 1.12 | -0.04 ± 0.11 | non concluant |
| Tirs pour | 13.03 | 12.95 | -0.08 ± 0.74 | non concluant |
| Tirs contre | 10.66 | 11.22 | 0.56 ± 0.71 | non concluant |
| Possession % | 49.73 | 49.97 | 0.24 ± 0.74 | non concluant |
| Passes réussies % | 76.50 | 76.43 | -0.07 ± 0.47 | non concluant |
| Centres | 24.45 | 24.60 | 0.15 ± 1.09 | non concluant |
| Passes profondeur subies | 6.35 | 6.78 | 0.43 ± 0.68 | non concluant |
| Hors-jeu adverses | 2.04 | 2.00 | -0.04 ± 0.36 | non concluant |
| Récupérations | 99.53 | 99.07 | -0.46 ± 1.48 | non concluant |
| Récupérations hautes | 15.18 | 15.13 | -0.05 ± 0.84 | non concluant |
| Fautes | 10.36 | 10.55 | 0.19 ± 0.75 | non concluant |
| Condition finale % | 92.05 | 92.09 | 0.04 ± 0.12 | non concluant |
| Distance courue km | 100.53 | 99.78 | -0.74 ± 1.12 | non concluant |
| Contre-attaques subies | 0.54 | 0.51 | -0.03 ± 0.15 | non concluant |
| Tirs sur contre subis | 0.06 | 0.10 | 0.04 ± 0.06 | non concluant |
Systèmes contre l'IA, 100 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.53 | 1.35 | 0.18 | 0.27 | 1.33 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.38 | 1.06 | 0.32 | 0.11 | 1.50 | 0.17 ± 0.35 | ok |
| 4-2-3-1 | 2.49 | 1.59 | 0.90 | 0.61 | 1.78 | 0.45 ± 0.30 | domine ? |
| 3-4-2-1 | 1.60 | 1.44 | 0.16 | 0.18 | 1.39 | 0.06 ± 0.32 | ok |
| 4-1-4-1 | 1.18 | 0.90 | 0.28 | 0.39 | 1.53 | 0.20 ± 0.33 | ok |
| 4-3-1-2 | 2.05 | 1.32 | 0.73 | 0.87 | 1.72 | 0.39 ± 0.33 | domine ? |
| 4-4-1-1 | 1.47 | 1.03 | 0.44 | 0.40 | 1.73 | 0.40 ± 0.32 | domine ? |
| 4-1-2-1-2 | 2.13 | 1.31 | 0.82 | 0.42 | 1.81 | 0.48 ± 0.35 | domine ? |
| 4-2-2-2 | 2.14 | 1.60 | 0.54 | 0.68 | 1.57 | 0.24 ± 0.34 | ok |
| 3-5-2 | 1.47 | 1.43 | 0.04 | 0.12 | 1.27 | -0.06 ± 0.32 | ok |
| 3-4-3 | 1.74 | 1.71 | 0.03 | 0.06 | 1.50 | 0.17 ± 0.33 | ok |
| 5-3-2 | 0.89 | 1.03 | -0.14 | -0.21 | 1.23 | -0.10 ± 0.32 | ok |
| 5-4-1 | 0.65 | 1.05 | -0.40 | -0.32 | 1.02 | -0.31 ± 0.33 | ok |
```
