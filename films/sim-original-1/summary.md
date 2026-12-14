# Simulation `original-1`

## CoreTests

1502/1503 tests réussis en 55s ; 1 échec(s)

- ÉCHEC DataProvenanceTests.SidecarCoversEveryBundledPlayerAndClubWithoutNumericAbilities :  — collections non équivalentes : ["100531", "101029", "101127", "101277", "101307", "101451", "101537", "101731", "10176", "101760", "101762", "101934"] / ["159312", "345926", "409261", "252136", "302862", "30

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.52 | 2.46 / 2.53 / 2.26 / 2.44 / 2.45 / 2.76 / 2.64 / 2.60 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.49 / 2.41 / 2.42 / 2.38 / 2.53 / 2.58 / 2.57 / 2.48 | ~2,6 |  |
| Tirs | 23.70 | 24.01 / 23.76 / 23.20 / 22.48 / 23.88 / 24.29 / 24.76 / 23.22 | 22 – 28 | OK |
| Tirs cadrés | 7.63 | 7.68 / 7.43 / 7.24 / 7.25 / 7.53 / 8.19 / 8.14 / 7.60 | 7 – 10 | OK |
| Corners | 8.13 | 8.26 / 8.26 / 8.21 / 7.84 / 7.81 / 8.16 / 8.01 / 8.49 | 8 – 11 | OK |
| Fautes | 20.30 | 20.15 / 20.64 / 19.88 / 20.68 / 20.08 / 20.16 / 20.68 / 20.10 | 20 – 26 | OK |
| Cartons jaunes | 3.63 | 3.43 / 3.77 / 3.70 / 3.85 / 3.38 / 3.76 / 3.50 / 3.65 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.12 / 0.16 / 0.10 / 0.08 / 0.07 / 0.05 / 0.07 / 0.08 | ~0,1 |  |
| Penalties | 0.27 | 0.29 / 0.19 / 0.22 / 0.31 / 0.27 / 0.34 / 0.28 / 0.23 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.41 | 4.57 / 3.92 / 4.12 / 4.56 / 4.63 / 4.53 / 4.24 / 4.73 | 3 – 5 | OK |
| Touches | 51.23 | 51.76 / 51.60 / 51.54 / 49.83 / 51.96 / 50.97 / 50.82 / 51.32 | 35 – 50 | HAUT |
| Sorties de but | 15.85 | 15.76 / 16.08 / 15.61 / 15.89 / 16.32 / 15.11 / 16.17 / 15.83 | 14 – 20 | OK |
| Coups francs | 24.44 | 24.43 / 24.37 / 23.78 / 24.93 / 24.44 / 24.35 / 24.64 / 24.60 | 20 – 26 | OK |
| Passes | 834.16 | 827.10 / 831.05 / 851.07 / 843.27 / 828.46 / 823.81 / 835.22 / 833.27 | 800 – 1000 | OK |
| Réussite passes % | 76.85 | 76.82 / 76.77 / 76.98 / 77.19 / 76.64 / 76.94 / 76.96 / 76.49 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.9 | 56.0 / 61.4 / 59.5 / 52.1 / 46.0 / 64.2 / 54.2 / 61.7 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 55.6 / 55.1 / 53.6 / 53.8 / 55.5 / 56.7 / 54.6 / 55.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 43.1 | 27.5 | 1.30 | 0.92 |
| 3–6 | 242 | 52.1 | 25.2 | 1.63 | 0.95 |
| 6–10 | 104 | 60.6 | 19.2 | 2.15 | 1.00 |
| 10–+ | 36 | 77.8 | 16.7 | 2.67 | 0.79 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,068,004, humeur 74, capacité 27,549, trésorerie 21,2 M€, dette 0,0 M€, confiance 100, statut employed
100 matchs joués par le club, 192 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,068,004, humeur 74, capacité 27,549, trésorerie 21,2 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 4, ger.2>ger.1 3, ger.2>ger.3 4, ger.3>ger.1 1, ger.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.06 | 0.11 | 0.05 ± 0.08 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.45 | 1.49 | 0.04 ± 0.25 | non concluant |
| Buts contre | 1.04 | 1.02 | -0.02 ± 0.22 | non concluant |
| Différence de buts | 0.41 | 0.47 | 0.06 ± 0.32 | non concluant |
| xG pour | 1.28 | 1.25 | -0.02 ± 0.13 | non concluant |
| xG contre | 1.02 | 1.03 | 0.01 ± 0.11 | non concluant |
| Tirs pour | 12.22 | 12.06 | -0.16 ± 0.86 | non concluant |
| Tirs contre | 10.14 | 10.23 | 0.09 ± 0.72 | non concluant |
| Possession % | 51.07 | 51.25 | 0.18 ± 0.95 | non concluant |
| Passes réussies % | 77.30 | 76.97 | -0.33 ± 0.53 | non concluant |
| Centres | 21.52 | 21.78 | 0.26 ± 1.41 | non concluant |
| Passes profondeur subies | 7.07 | 7.38 | 0.31 ± 0.79 | non concluant |
| Hors-jeu adverses | 1.72 | 1.73 | 0.01 ± 0.32 | non concluant |
| Récupérations | 103.10 | 102.75 | -0.35 ± 1.86 | non concluant |
| Récupérations hautes | 16.93 | 16.70 | -0.23 ± 1.01 | non concluant |
| Fautes | 10.27 | 10.76 | 0.49 ± 0.76 | non concluant |
| Condition finale % | 92.16 | 92.26 | 0.10 ± 0.16 | non concluant |
| Distance courue km | 99.52 | 98.04 | -1.48 ± 1.59 | non concluant |
| Contre-attaques subies | 0.49 | 0.55 | 0.06 ± 0.17 | non concluant |
| Tirs sur contre subis | 0.06 | 0.03 | -0.03 ± 0.05 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.39 | 1.05 | 0.34 | 0.28 | 1.54 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.15 | 0.92 | 0.23 | 0.13 | 1.46 | -0.09 ± 0.24 | ok |
| 4-2-3-1 | 1.61 | 1.53 | 0.07 | 0.18 | 1.46 | -0.09 ± 0.23 | ok |
| 3-4-2-1 | 1.48 | 1.46 | 0.01 | 0.08 | 1.27 | -0.27 ± 0.23 | ok |
| 4-1-4-1 | 1.10 | 0.83 | 0.27 | 0.46 | 1.53 | -0.01 ± 0.22 | ok |
| 4-3-1-2 | 1.73 | 0.94 | 0.79 | 0.83 | 1.75 | 0.21 ± 0.25 | ok |
| 4-4-1-1 | 1.40 | 1.02 | 0.38 | 0.44 | 1.58 | 0.04 ± 0.22 | ok |
| 4-1-2-1-2 | 1.34 | 1.01 | 0.34 | 0.71 | 1.54 | -0.00 ± 0.26 | ok |
| 4-2-2-2 | 1.92 | 1.30 | 0.61 | 0.48 | 1.67 | 0.12 ± 0.24 | ok |
| 3-5-2 | 1.11 | 1.17 | -0.06 | 0.02 | 1.27 | -0.27 ± 0.22 | ok |
| 3-4-3 | 1.48 | 1.58 | -0.10 | -0.07 | 1.31 | -0.23 ± 0.24 | ok |
| 5-3-2 | 0.63 | 0.93 | -0.30 | -0.25 | 1.06 | -0.48 ± 0.22 | faible ? |
| 5-4-1 | 0.47 | 0.90 | -0.42 | -0.28 | 0.99 | -0.55 ± 0.21 | faible ? |
```
