# Simulation `original-2`

## CoreTests

1502/1503 tests réussis en 57s ; 1 échec(s)

- ÉCHEC DataProvenanceTests.SidecarCoversEveryBundledPlayerAndClubWithoutNumericAbilities :  — collections non équivalentes : ["100531", "101029", "101127", "101277", "101307", "101451", "101537", "101731", "10176", "101760", "101762", "101934"] / ["159312", "345926", "409261", "252136", "302862", "30

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.53 | 2.71 / 2.50 / 2.26 / 2.31 / 2.58 / 2.66 / 2.72 / 2.53 | 2,5 – 3,0 | OK |
| xG | 2.46 | 2.49 / 2.34 / 2.45 / 2.34 / 2.58 / 2.57 / 2.51 / 2.42 | ~2,6 |  |
| Tirs | 23.43 | 24.02 / 22.97 / 22.90 / 22.48 / 23.64 / 24.40 / 24.10 / 22.97 | 22 – 28 | OK |
| Tirs cadrés | 7.53 | 7.70 / 7.16 / 7.28 / 7.15 / 7.72 / 7.83 / 8.01 / 7.41 | 7 – 10 | OK |
| Corners | 8.06 | 8.15 / 7.77 / 7.64 / 8.19 / 7.62 / 8.62 / 8.33 / 8.15 | 8 – 11 | OK |
| Fautes | 20.21 | 20.24 / 20.44 / 20.18 / 20.50 / 20.34 / 19.90 / 20.36 / 19.76 | 20 – 26 | OK |
| Cartons jaunes | 3.58 | 3.26 / 3.74 / 3.79 / 3.72 / 3.34 / 3.59 / 3.60 / 3.56 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.08 / 0.17 / 0.11 / 0.11 / 0.06 / 0.10 / 0.08 / 0.07 | ~0,1 |  |
| Penalties | 0.27 | 0.31 / 0.18 / 0.30 / 0.22 / 0.27 / 0.32 / 0.28 / 0.25 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.30 | 4.45 / 4.16 / 4.14 / 4.12 / 4.50 / 4.27 / 4.35 / 4.41 | 3 – 5 | OK |
| Touches | 51.96 | 52.24 / 52.02 / 51.79 / 50.77 / 52.62 / 52.25 / 51.70 / 52.29 | 35 – 50 | HAUT |
| Sorties de but | 15.65 | 15.79 / 15.33 / 15.74 / 15.71 / 16.00 / 15.21 / 15.70 / 15.73 | 14 – 20 | OK |
| Coups francs | 24.25 | 24.38 / 24.42 / 24.02 / 24.40 / 24.57 / 23.85 / 24.43 / 23.92 | 20 – 26 | OK |
| Passes | 832.29 | 831.10 / 839.23 / 837.35 / 845.49 / 825.73 / 825.23 / 826.46 / 827.75 | 800 – 1000 | OK |
| Réussite passes % | 76.73 | 76.84 / 77.04 / 76.56 / 77.07 / 76.56 / 76.78 / 76.72 / 76.27 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.0 | 58.0 / 65.9 / 59.5 / 52.1 / 50.0 / 56.6 / 56.2 / 57.5 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 55.7 / 55.5 / 54.4 / 54.1 / 56.1 / 56.6 / 54.7 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 42.8 | 23.5 | 1.32 | 0.96 |
| 3–6 | 242 | 50.4 | 26.8 | 1.64 | 1.03 |
| 6–10 | 104 | 63.5 | 18.3 | 2.16 | 0.85 |
| 10–+ | 36 | 80.6 | 16.7 | 2.71 | 0.66 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,068,004, humeur 74, capacité 27,549, trésorerie 21,2 M€, dette 0,0 M€, confiance 100, statut employed
100 matchs joués par le club, 275 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,068,004, humeur 74, capacité 27,549, trésorerie 21,2 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 4, ger.2>ger.1 3, ger.2>ger.3 4, ger.3>ger.1 1, ger.
```

## Matchup (fin de sortie)

```
| Tirs sur contre subis | 0.07 | 0.11 | 0.04 ± 0.07 | non concluant |
### DefenseCornerMixte 0.2 → 0.8
| Mesure | Bas | Haut | Différence ± IC95 | Sens |
|---|---:|---:|---:|---|
| Buts pour | 1.32 | 1.35 | 0.03 ± 0.25 | non concluant |
| Buts contre | 0.81 | 0.92 | 0.11 ± 0.23 | non concluant |
| Différence de buts | 0.51 | 0.43 | -0.08 ± 0.32 | non concluant |
| xG pour | 1.32 | 1.25 | -0.06 ± 0.12 | non concluant |
| xG contre | 0.97 | 0.98 | 0.01 ± 0.10 | non concluant |
| Tirs pour | 12.63 | 12.11 | -0.52 ± 0.79 | non concluant |
| Tirs contre | 10.03 | 9.84 | -0.19 ± 0.65 | non concluant |
| Possession % | 50.89 | 50.95 | 0.06 ± 0.96 | non concluant |
| Passes réussies % | 77.33 | 76.98 | -0.35 ± 0.47 | non concluant |
| Centres | 21.37 | 21.73 | 0.36 ± 1.18 | non concluant |
| Passes profondeur subies | 6.88 | 7.31 | 0.43 ± 0.70 | non concluant |
| Hors-jeu adverses | 1.88 | 2.08 | 0.20 ± 0.30 | non concluant |
| Récupérations | 104.26 | 103.78 | -0.48 ± 1.87 | non concluant |
| Récupérations hautes | 16.79 | 16.53 | -0.26 ± 0.98 | non concluant |
| Fautes | 10.42 | 10.28 | -0.14 ± 0.67 | non concluant |
| Condition finale % | 92.14 | 92.14 | 0.01 ± 0.15 | non concluant |
| Distance courue km | 100.31 | 99.08 | -1.23 ± 1.52 | non concluant |
| Contre-attaques subies | 0.55 | 0.63 | 0.08 ± 0.17 | non concluant |
| Tirs sur contre subis | 0.07 | 0.05 | -0.02 ± 0.06 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.26 | 0.92 | 0.35 | 0.25 | 1.56 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.10 | 0.91 | 0.20 | 0.13 | 1.49 | -0.07 ± 0.24 | ok |
| 4-2-3-1 | 1.58 | 1.49 | 0.10 | 0.25 | 1.47 | -0.09 ± 0.26 | ok |
| 3-4-2-1 | 1.48 | 1.58 | -0.10 | 0.13 | 1.27 | -0.29 ± 0.22 | ok |
| 4-1-4-1 | 1.01 | 0.77 | 0.25 | 0.44 | 1.54 | -0.02 ± 0.22 | ok |
| 4-3-1-2 | 1.71 | 0.96 | 0.75 | 0.84 | 1.77 | 0.21 ± 0.24 | ok |
| 4-4-1-1 | 1.36 | 1.00 | 0.36 | 0.53 | 1.60 | 0.04 ± 0.23 | ok |
| 4-1-2-1-2 | 1.30 | 0.98 | 0.32 | 0.72 | 1.53 | -0.03 ± 0.25 | ok |
| 4-2-2-2 | 2.00 | 1.42 | 0.58 | 0.50 | 1.65 | 0.08 ± 0.25 | ok |
| 3-5-2 | 1.11 | 1.24 | -0.13 | 0.01 | 1.21 | -0.36 ± 0.22 | faible ? |
| 3-4-3 | 1.56 | 1.46 | 0.10 | -0.10 | 1.47 | -0.09 ± 0.25 | ok |
| 5-3-2 | 0.65 | 0.84 | -0.20 | -0.20 | 1.12 | -0.44 ± 0.23 | faible ? |
| 5-4-1 | 0.38 | 0.90 | -0.52 | -0.29 | 0.84 | -0.72 ± 0.22 | faible ? |
```
