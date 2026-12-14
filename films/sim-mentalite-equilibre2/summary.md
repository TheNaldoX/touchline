# Simulation `mentalite-equilibre2`

## CoreTests

1514/1514 tests réussis en 51s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.68 | 2.76 / 2.81 / 2.33 / 2.48 / 2.70 / 2.96 / 2.82 / 2.60 | 2,5 – 3,0 | OK |
| xG | 2.58 | 2.70 / 2.62 / 2.41 / 2.50 / 2.59 / 2.59 / 2.60 / 2.59 | ~2,6 |  |
| Tirs | 22.93 | 24.16 / 22.48 / 22.38 / 21.62 / 23.60 / 22.59 / 23.63 / 22.96 | 22 – 28 | OK |
| Tirs cadrés | 7.54 | 7.84 / 7.59 / 7.00 / 7.08 / 7.79 / 7.60 / 8.04 / 7.41 | 7 – 10 | OK |
| Corners | 8.48 | 8.61 / 7.87 / 9.15 / 8.14 / 8.48 / 8.42 / 8.59 / 8.58 | 8 – 11 | OK |
| Fautes | 20.75 | 20.85 / 20.53 / 20.50 / 21.34 / 19.97 / 20.66 / 21.02 / 21.14 | 20 – 26 | OK |
| Cartons jaunes | 3.58 | 3.83 / 3.64 / 3.18 / 3.64 / 3.40 / 3.86 / 3.57 / 3.53 | 3 – 5 | OK |
| Cartons rouges | 0.07 | 0.08 / 0.06 / 0.06 / 0.05 / 0.10 / 0.14 / 0.04 / 0.06 | ~0,1 |  |
| Penalties | 0.25 | 0.33 / 0.25 / 0.22 / 0.24 / 0.22 / 0.23 / 0.29 / 0.22 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.51 | 4.59 / 4.76 / 4.53 / 4.23 / 4.81 / 4.40 / 4.22 / 4.52 | 3 – 5 | OK |
| Touches | 49.17 | 49.31 / 48.92 / 48.55 / 48.58 / 50.17 / 48.64 / 50.08 / 49.15 | 35 – 50 | OK |
| Sorties de but | 14.75 | 15.22 / 14.90 / 14.93 / 13.90 / 14.65 / 14.69 / 14.63 / 15.08 | 14 – 20 | OK |
| Coups francs | 25.01 | 25.11 / 25.04 / 24.81 / 25.33 / 24.56 / 24.83 / 24.95 / 25.44 | 20 – 26 | OK |
| Passes | 848.26 | 843.26 / 851.65 / 850.12 / 870.25 / 843.93 / 841.18 / 839.73 / 845.98 | 800 – 1000 | OK |
| Réussite passes % | 76.95 | 76.77 / 77.02 / 76.94 / 77.38 / 76.92 / 76.92 / 76.78 / 76.86 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 60.2 | 56.0 / 65.9 / 52.4 / 47.9 / 66.0 / 75.5 / 62.5 / 55.3 | 52 – 62 | OK |
| Possession du favori % | 55.1 | 55.4 / 55.0 / 54.1 / 55.7 / 55.1 / 55.6 / 54.2 / 55.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 45.2 | 25.1 | 1.43 | 1.09 |
| 3–6 | 242 | 52.5 | 22.7 | 1.69 | 1.05 |
| 6–10 | 104 | 71.2 | 14.4 | 2.22 | 0.74 |
| 10–+ | 36 | 83.3 | 11.1 | 2.62 | 0.68 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
98 matchs joués par le club, 252 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 5, ger.2>ger.1 5, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
