# Simulation `ia-coh-1`

## CoreTests

1627/1627 tests réussis en 39s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.65 | 2.75 / 2.60 / 2.52 / 2.56 / 2.60 / 3.01 / 2.60 / 2.59 | 2,5 – 3,0 | OK |
| xG | 2.59 | 2.65 / 2.56 / 2.51 / 2.48 / 2.58 / 2.73 / 2.72 / 2.52 | ~2,6 |  |
| Tirs | 23.61 | 24.26 / 22.39 / 23.21 / 22.51 / 23.99 / 24.76 / 24.78 / 22.95 | 22 – 28 | OK |
| Tirs cadrés | 7.83 | 7.97 / 7.34 / 7.78 / 7.10 / 7.78 / 8.52 / 8.33 / 7.81 | 7 – 10 | OK |
| Corners | 8.56 | 7.64 / 8.64 / 8.21 / 8.69 / 8.93 / 8.24 / 9.05 / 9.11 | 8 – 11 | OK |
| Fautes | 20.96 | 20.61 / 20.89 / 21.26 / 20.86 / 21.21 / 21.09 / 21.16 / 20.61 | 20 – 26 | OK |
| Cartons jaunes | 3.88 | 3.87 / 4.05 / 3.70 / 3.77 / 3.90 / 4.06 / 3.88 / 3.79 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.05 / 0.12 / 0.05 / 0.07 / 0.05 / 0.14 / 0.11 / 0.07 | ~0,1 |  |
| Penalties | 0.26 | 0.29 / 0.28 / 0.16 / 0.31 / 0.22 / 0.30 / 0.20 / 0.29 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.32 | 4.58 / 4.16 / 4.37 / 4.45 / 4.28 / 3.87 / 4.28 / 4.53 | 3 – 5 | OK |
| Touches | 48.49 | 48.69 / 48.66 / 48.87 / 47.87 / 49.26 / 48.38 / 47.80 / 48.38 | 35 – 50 | OK |
| Sorties de but | 16.32 | 16.54 / 16.09 / 16.17 / 15.93 / 16.37 / 16.34 / 16.90 / 16.25 | 14 – 20 | OK |
| Coups francs | 25.02 | 24.90 / 24.77 / 25.47 / 25.00 / 25.27 / 24.66 / 25.24 / 24.85 | 20 – 26 | OK |
| Passes | 843.74 | 846.21 / 846.07 / 848.48 / 853.75 / 830.44 / 846.90 / 837.93 / 840.17 | 800 – 1000 | OK |
| Réussite passes % | 77.14 | 77.22 / 76.86 / 77.46 / 77.40 / 76.91 / 77.19 / 77.18 / 76.94 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 55.0 | 56.9 / 59.1 / 54.8 / 52.1 / 50.0 / 62.3 / 54.2 / 51.1 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 54.9 / 55.4 / 54.9 / 54.0 / 55.8 / 55.7 / 54.1 / 54.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 417 | 44.6 | 25.7 | 1.34 | 1.07 |
| 3–6 | 243 | 51.4 | 22.6 | 1.73 | 1.04 |
| 6–10 | 104 | 58.7 | 21.1 | 2.26 | 0.92 |
| 10–+ | 36 | 69.4 | 16.7 | 2.54 | 0.91 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 888,293, humeur 73, capacité 27,549, trésorerie 10,7 M€, dette 0,0 M€, confiance 99, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 945,286, humeur 72, capacité 27,549, trésorerie 22,7 M€, dette 0,0 M€, confiance 100, statut employed
90 matchs joués par le club, 334 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 945,286, humeur 72, capacité 27,549, trésorerie 22,7 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 42 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 1, eng.3>eng.2 1, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 3, fra.2>fra.1 3, ger.1>ger.2 4, ger.2>ger.1 4, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```

## Matchup (fin de sortie)

```
| Tirs contre | 10.27 | 10.06 | -0.21 ± 0.73 | non concluant |
| Possession % | 51.45 | 50.93 | -0.52 ± 0.77 | non concluant |
| Passes réussies % | 77.75 | 77.60 | -0.15 ± 0.49 | non concluant |
| Centres | 23.47 | 23.59 | 0.12 ± 1.46 | non concluant |
| Passes profondeur subies | 6.91 | 6.96 | 0.05 ± 0.59 | non concluant |
| Hors-jeu adverses | 1.93 | 1.95 | 0.02 ± 0.32 | non concluant |
| Récupérations | 101.53 | 100.09 | -1.44 ± 1.77 | non concluant |
| Récupérations hautes | 16.08 | 15.67 | -0.41 ± 0.94 | non concluant |
| Fautes | 10.55 | 10.55 | 0.00 ± 0.78 | non concluant |
| Condition finale % | 92.07 | 92.08 | 0.01 ± 0.14 | non concluant |
| Distance courue km | 100.15 | 100.00 | -0.15 ± 1.29 | non concluant |
| Tirs >20 m | 3.53 | 3.25 | -0.28 ± 0.34 | non concluant |
| xG >20 m | 0.11 | 0.10 | -0.01 ± 0.01 | non concluant |
| Buts >20 m | 0.07 | 0.14 | 0.07 ± 0.08 | non concluant |
| xG <=20 m | 1.34 | 1.33 | -0.01 ± 0.14 | non concluant |
| Buts <=20 m | 1.29 | 1.20 | -0.09 ± 0.25 | non concluant |
| Contre-attaques subies | 0.62 | 0.60 | -0.02 ± 0.17 | non concluant |
| Tirs sur contre subis | 0.04 | 0.02 | -0.02 ± 0.05 | non concluant |
| Profondeur adv. contrôlées | 3.33 | 3.29 | -0.04 ± 0.39 | non concluant |
| Profondeur adv. hors-jeu | 0.54 | 0.65 | 0.11 ± 0.17 | non concluant |
| Profondeur adv. coupées | 2.09 | 2.03 | -0.06 ± 0.33 | non concluant |
| Profondeur adv. puis tir 5 s | 0.28 | 0.20 | -0.08 ± 0.12 | non concluant |
| Profondeur adv. contrôlées loin | 2.87 | 2.96 | 0.09 ± 0.38 | non concluant |
Systèmes contre l'IA, 200 affiches équilibrées (écart < 1.5 pts), graine 1. Écart apparié au 4-3-3, IC95 indicatif.

| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |
|---|---:|---:|---:|---:|---:|---:|---|
| 4-3-3 | 1.41 | 1.15 | 0.26 | 0.26 | 1.54 | 0.00 ± 0.00 | référence |
| 4-4-2 | 1.07 | 0.99 | 0.08 | 0.16 | 1.37 | -0.17 ± 0.24 | ok |
| 4-2-3-1 | 1.59 | 1.37 | 0.22 | 0.32 | 1.47 | -0.07 ± 0.24 | ok |
| 3-4-2-1 | 1.68 | 1.33 | 0.34 | 0.21 | 1.55 | 0.01 ± 0.24 | ok |
| 4-1-4-1 | 1.23 | 0.78 | 0.45 | 0.47 | 1.70 | 0.15 ± 0.24 | ok |
| 4-3-1-2 | 2.12 | 1.08 | 1.03 | 0.79 | 1.94 | 0.39 ± 0.23 | domine ? |
| 4-4-1-1 | 1.66 | 1.13 | 0.53 | 0.52 | 1.71 | 0.17 ± 0.24 | ok |
| 4-1-2-1-2 | 1.92 | 0.97 | 0.95 | 0.65 | 2.03 | 0.48 ± 0.23 | domine ? |
| 4-2-2-2 | 1.97 | 1.42 | 0.56 | 0.48 | 1.73 | 0.19 ± 0.25 | ok |
| 3-5-2 | 1.04 | 1.09 | -0.05 | -0.17 | 1.35 | -0.19 ± 0.25 | ok |
| 3-4-3 | 1.29 | 1.35 | -0.06 | -0.14 | 1.30 | -0.24 ± 0.25 | ok |
| 5-3-2 | 0.63 | 1.04 | -0.41 | -0.38 | 1.04 | -0.50 ± 0.23 | faible ? |
| 5-4-1 | 0.60 | 0.98 | -0.39 | -0.34 | 1.04 | -0.50 ± 0.23 | faible ? |
```
