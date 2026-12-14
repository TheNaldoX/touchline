# Simulation `mentalite-equilibre`

## CoreTests

1512/1512 tests réussis en 37s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.62 | 2.78 / 2.70 / 2.33 / 2.38 / 2.47 / 2.77 / 2.60 / 2.93 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.56 / 2.50 / 2.37 / 2.38 / 2.49 / 2.63 / 2.41 / 2.53 | ~2,6 |  |
| Tirs | 23.93 | 25.00 / 23.37 / 23.43 / 22.49 / 23.70 / 24.44 / 24.48 / 24.51 | 22 – 28 | OK |
| Tirs cadrés | 7.81 | 8.23 / 7.55 / 7.92 / 7.37 / 7.02 / 8.03 / 8.24 / 8.16 | 7 – 10 | OK |
| Corners | 8.49 | 9.02 / 8.04 / 8.60 / 8.56 / 7.90 / 8.77 / 8.42 / 8.58 | 8 – 11 | OK |
| Fautes | 20.91 | 20.71 / 21.17 / 20.86 / 21.45 / 19.89 / 20.92 / 20.86 / 21.45 | 20 – 26 | OK |
| Cartons jaunes | 3.67 | 3.77 / 3.84 / 3.47 / 3.43 / 3.87 / 3.81 / 3.48 / 3.69 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.08 / 0.09 / 0.07 / 0.10 / 0.09 / 0.10 / 0.04 / 0.07 | ~0,1 |  |
| Penalties | 0.22 | 0.24 / 0.21 / 0.17 / 0.25 / 0.21 / 0.31 / 0.13 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.56 | 4.39 / 4.46 / 4.68 / 4.50 / 4.70 / 4.44 / 4.56 / 4.79 | 3 – 5 | OK |
| Touches | 49.18 | 48.58 / 49.94 / 48.48 / 48.33 / 51.51 / 48.57 / 49.57 / 48.48 | 35 – 50 | OK |
| Sorties de but | 15.25 | 15.54 / 15.26 / 15.09 / 14.60 / 15.78 / 15.01 / 15.14 / 15.60 | 14 – 20 | OK |
| Coups francs | 25.25 | 24.86 / 25.42 / 25.37 / 25.70 / 24.38 / 25.05 / 25.29 / 25.97 | 20 – 26 | OK |
| Passes | 846.02 | 844.92 / 848.53 / 845.05 / 863.21 / 845.28 / 839.75 / 844.93 / 836.46 | 800 – 1000 | OK |
| Réussite passes % | 76.98 | 77.14 / 76.97 / 76.86 / 77.38 / 76.80 / 76.99 / 76.68 / 77.03 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 54.7 | 66.0 / 54.5 / 45.2 / 47.9 / 54.0 / 60.4 / 50.0 / 59.6 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 56.3 / 54.8 / 53.9 / 54.8 / 55.3 / 55.8 / 54.9 / 56.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 43.0 | 29.6 | 1.33 | 1.06 |
| 3–6 | 242 | 49.2 | 30.2 | 1.80 | 0.95 |
| 6–10 | 104 | 65.4 | 21.2 | 2.17 | 0.68 |
| 10–+ | 36 | 63.9 | 19.4 | 2.83 | 0.99 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
98 matchs joués par le club, 228 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 5, ger.2>ger.1 5, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
