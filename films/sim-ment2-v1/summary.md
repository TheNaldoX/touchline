# Simulation `ment2-v1`

## CoreTests

1540/1540 tests réussis en 56s

## Calibration (8 graines, 2400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.93 | 2.83 / 2.77 / 2.89 / 2.88 / 3.00 / 2.97 / 3.03 / 3.10 | 2,5 – 3,0 | OK |
| xG | 2.62 | 2.59 / 2.56 / 2.67 / 2.52 / 2.62 / 2.60 / 2.76 / 2.65 | ~2,6 |  |
| Tirs | 23.35 | 23.40 / 23.21 / 23.69 / 22.49 / 23.21 / 23.13 / 24.39 / 23.28 | 22 – 28 | OK |
| Tirs cadrés | 7.74 | 7.79 / 7.60 / 7.93 / 7.44 / 7.71 / 7.54 / 8.01 / 7.86 | 7 – 10 | OK |
| Corners | 8.26 | 8.40 / 8.47 / 8.40 / 7.92 / 8.16 / 7.90 / 8.43 / 8.39 | 8 – 11 | OK |
| Fautes | 21.00 | 20.79 / 20.86 / 20.76 / 21.46 / 21.15 / 20.93 / 20.89 / 21.20 | 20 – 26 | OK |
| Cartons jaunes | 3.70 | 3.55 / 3.55 / 3.64 / 3.91 / 3.75 / 3.57 / 3.80 / 3.84 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.07 / 0.08 / 0.06 / 0.12 / 0.06 / 0.09 / 0.13 / 0.07 | ~0,1 |  |
| Penalties | 0.28 | 0.28 / 0.24 / 0.25 / 0.29 / 0.29 / 0.26 / 0.31 / 0.32 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.43 | 4.66 / 4.50 / 4.51 / 4.29 / 4.33 / 4.35 / 4.58 / 4.26 | 3 – 5 | OK |
| Touches | 48.92 | 49.44 / 48.51 / 49.14 / 48.65 / 49.82 / 49.53 / 48.00 / 48.28 | 35 – 50 | OK |
| Sorties de but | 15.00 | 15.30 / 15.08 / 15.08 / 14.46 / 14.93 / 14.77 / 15.57 / 14.82 | 14 – 20 | OK |
| Coups francs | 25.16 | 25.18 / 25.12 / 25.02 / 25.46 / 25.19 / 25.01 / 25.16 / 25.14 | 20 – 26 | OK |
| Passes | 846.15 | 841.60 / 846.48 / 845.29 / 858.19 / 842.15 / 845.86 / 842.45 / 847.18 | 800 – 1000 | OK |
| Réussite passes % | 76.92 | 76.81 / 77.05 / 76.81 / 77.04 / 76.80 / 76.94 / 77.00 / 76.89 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.9 | 53.4 / 58.1 / 52.8 / 55.8 / 64.8 / 54.6 / 67.7 / 63.7 | 52 – 62 | OK |
| Possession du favori % | 55.5 | 55.5 / 55.6 / 54.9 / 54.6 / 56.1 / 56.1 / 55.4 / 55.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 1323 | 42.3 | 24.3 | 1.52 | 1.28 |
| 3–6 | 661 | 53.7 | 20.1 | 1.86 | 1.13 |
| 6–10 | 312 | 63.2 | 19.9 | 2.22 | 0.85 |
| 10–+ | 104 | 76.9 | 12.5 | 2.95 | 0.70 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24256 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 910,816, humeur 82, capacité 27,549, trésorerie 9,4 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
98 matchs joués par le club, 293 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 986,392, humeur 79, capacité 27,549, trésorerie 18,8 M€, dette 0,0 M€, confiance 100, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```

## Mentalité 0.2 vers 0.8 (20 graines, 4000 affiches appariées)

| Mesure | Bas | Haut | Différence ± IC95 |
|---|---:|---:|---:|
| Buts pour | 1.33 | 1.64 | +0.313 ± 0.052 |
| Buts contre | 1.24 | 1.33 | +0.094 ± 0.047 |
| Différence de buts | 0.09 | 0.31 | +0.219 ± 0.068 |
| xG pour | 1.18 | 1.59 | +0.402 ± 0.027 |
| xG contre | 1.09 | 1.20 | +0.107 ± 0.022 |
| Tirs pour | 10.21 | 14.75 | +4.532 ± 0.165 |
| Tirs contre | 10.05 | 11.96 | +1.909 ± 0.147 |
| Possession % | 52.53 | 53.53 | +0.995 ± 0.174 |
| Passes réussies % | 78.78 | 76.89 | -1.892 ± 0.090 |
| Centres | 19.73 | 24.27 | +4.540 ± 0.254 |
| Passes profondeur subies | 6.67 | 14.47 | +7.806 ± 0.175 |
| Hors-jeu adverses | 1.85 | 2.85 | +0.999 ± 0.067 |
| Récupérations | 100.94 | 107.06 | +6.120 ± 0.357 |
| Récupérations hautes | 14.55 | 19.84 | +5.288 ± 0.214 |
| Fautes | 10.89 | 9.08 | -1.811 ± 0.133 |
| Condition finale % | 91.87 | 92.50 | +0.636 ± 0.026 |
| Distance courue km | 102.11 | 95.33 | -6.786 ± 0.261 |
| Tirs >20 m | 1.92 | 4.74 | +2.822 ± 0.085 |
| xG >20 m | 0.07 | 0.14 | +0.069 ± 0.003 |
| Buts >20 m | 0.05 | 0.05 | +0.009 ± 0.010 |
| xG <=20 m | 1.12 | 1.45 | +0.333 ± 0.027 |
| Buts <=20 m | 1.04 | 1.31 | +0.262 ± 0.047 |
| Contre-attaques subies | 0.71 | 0.62 | -0.086 ± 0.037 |
| Tirs sur contre subis | 0.05 | 0.05 | -0.004 ± 0.010 |
| Profondeur adv. contrôlées | 3.27 | 7.61 | +4.341 ± 0.114 |
| Profondeur adv. hors-jeu | 0.63 | 1.39 | +0.763 ± 0.045 |
| Profondeur adv. coupées | 1.96 | 3.42 | +1.462 ± 0.081 |
| Profondeur adv. puis tir 5 s | 0.20 | 0.75 | +0.559 ± 0.032 |
| Profondeur adv. contrôlées loin | 2.90 | 7.07 | +4.173 ± 0.109 |

Différence de buts par graine : -0.01 / +0.04 / +0.12 / +0.29 / +0.31 / +0.43 / +0.27 / +0.05 / +0.34 / +0.20 / +0.16 / +0.38 / -0.06 / +0.40 / +0.18 / +0.35 / +0.35 / +0.21 / +0.26 / +0.07
