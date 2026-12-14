# Simulation `orig-merge`

## CoreTests

1510/1511 tests réussis en 53s ; 1 échec(s)

- ÉCHEC DataProvenanceTests.SidecarCoversEveryBundledPlayerAndClubWithoutNumericAbilities :  — collections non équivalentes : ["100531", "101029", "101127", "101277", "101307", "101451", "101537", "101731", "10176", "101760", "101762", "101934"] / ["159312", "345926", "409261", "252136", "302862", "30

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.59 | 2.70 / 2.63 / 2.28 / 2.38 / 2.47 / 2.71 / 2.57 / 2.95 | 2,5 – 3,0 | OK |
| xG | 2.47 | 2.54 / 2.46 / 2.41 / 2.32 / 2.49 / 2.61 / 2.39 / 2.52 | ~2,6 |  |
| Tirs | 23.82 | 24.91 / 23.20 / 23.47 / 22.13 / 23.72 / 24.46 / 24.40 / 24.28 | 22 – 28 | OK |
| Tirs cadrés | 7.76 | 8.07 / 7.49 / 7.89 / 7.28 / 7.07 / 7.86 / 8.30 / 8.10 | 7 – 10 | OK |
| Corners | 8.43 | 8.83 / 7.93 / 8.82 / 8.63 / 7.79 / 8.57 / 8.25 / 8.58 | 8 – 11 | OK |
| Fautes | 20.81 | 20.58 / 21.16 / 20.72 / 21.38 / 19.83 / 20.75 / 20.73 / 21.32 | 20 – 26 | OK |
| Cartons jaunes | 3.67 | 3.74 / 3.77 / 3.39 / 3.49 / 3.87 / 3.83 / 3.56 / 3.73 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.08 / 0.10 / 0.07 / 0.11 / 0.07 / 0.12 / 0.06 / 0.09 | ~0,1 |  |
| Penalties | 0.23 | 0.24 / 0.23 / 0.19 / 0.23 / 0.21 / 0.32 / 0.12 / 0.29 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.52 | 4.27 / 4.39 / 4.56 / 4.40 / 4.54 / 4.56 / 4.66 / 4.76 | 3 – 5 | OK |
| Touches | 49.32 | 48.79 / 50.25 / 48.34 / 48.53 / 51.84 / 48.89 / 49.52 / 48.39 | 35 – 50 | OK |
| Sorties de but | 15.21 | 15.50 / 15.21 / 15.19 / 14.51 / 15.67 / 15.07 / 15.00 / 15.57 | 14 – 20 | OK |
| Coups francs | 25.10 | 24.61 / 25.32 / 25.09 / 25.55 / 24.16 / 24.99 / 25.27 / 25.79 | 20 – 26 | OK |
| Passes | 846.99 | 847.99 / 849.34 / 845.69 / 862.87 / 845.65 / 840.43 / 846.99 / 836.96 | 800 – 1000 | OK |
| Réussite passes % | 76.97 | 77.11 / 76.96 / 76.82 / 77.32 / 76.86 / 76.96 / 76.70 / 77.05 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 55.8 | 66.0 / 61.4 / 45.2 / 50.0 / 58.0 / 58.5 / 50.0 / 57.5 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 56.7 / 54.7 / 53.9 / 54.9 / 55.5 / 56.0 / 55.0 / 56.2 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 418 | 43.0 | 29.0 | 1.31 | 1.07 |
| 3–6 | 242 | 50.0 | 28.1 | 1.79 | 0.94 |
| 6–10 | 104 | 65.4 | 20.2 | 2.05 | 0.66 |
| 10–+ | 36 | 69.4 | 16.7 | 2.74 | 0.98 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24276 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 2,8 M€, parts 0 %, abonnés 984,175, humeur 89, capacité 27,549, trésorerie 8,7 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
98 matchs joués par le club, 222 s
  Front Office 2028 : fortune 3,6 M€, parts 0 %, abonnés 1,060,997, humeur 74, capacité 27,549, trésorerie 20,7 M€, dette 0,0 M€, confiance 95, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 37 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,1 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 5, ger.2>ger.1 5, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
