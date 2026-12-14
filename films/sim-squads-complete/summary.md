# Simulation `squads-complete`

## CoreTests

1495/1495 tests réussis en 51s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.78 | 2.95 / 2.58 / 2.89 / 2.68 | 2,5 – 3,0 | OK |
| xG | 2.66 | 2.65 / 2.60 / 2.77 / 2.63 | ~2,6 |  |
| Tirs | 24.81 | 24.93 / 24.65 / 25.45 / 24.21 | 22 – 28 | OK |
| Tirs cadrés | 7.96 | 8.03 / 7.81 / 8.08 / 7.92 | 7 – 10 | OK |
| Corners | 8.64 | 8.18 / 8.27 / 9.13 / 9.00 | 8 – 11 | OK |
| Fautes | 20.73 | 21.42 / 20.68 / 20.50 / 20.30 | 20 – 26 | OK |
| Cartons jaunes | 3.67 | 3.75 / 3.64 / 3.60 / 3.69 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.09 / 0.09 / 0.08 / 0.05 | ~0,1 |  |
| Penalties | 0.27 | 0.30 / 0.17 / 0.33 / 0.28 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.92 | 5.21 / 4.76 / 5.06 / 4.67 | 3 – 5 | OK |
| Touches | 47.20 | 48.27 / 47.31 / 47.11 / 46.13 | 35 – 50 | OK |
| Sorties de but | 16.32 | 16.30 / 16.61 / 16.26 / 16.11 | 14 – 20 | OK |
| Coups francs | 25.38 | 26.33 / 25.27 / 25.23 / 24.69 | 20 – 26 | OK |
| Passes | 785.93 | 774.90 / 789.49 / 781.04 / 798.30 | 800 – 1000 | BAS |
| Réussite passes % | 76.39 | 76.24 / 76.49 / 76.15 / 76.68 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.7 | 56.0 / 54.5 / 61.9 / 62.5 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 55.6 / 54.9 / 54.8 / 54.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 216 | 42.1 | 22.2 | 1.38 | 1.19 |
| 3–6 | 121 | 54.5 | 23.2 | 1.74 | 1.16 |
| 6–10 | 47 | 63.8 | 23.4 | 2.10 | 0.79 |
| 10–+ | 16 | 75.0 | 18.7 | 3.08 | 1.27 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24265 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 895,497, humeur 74, capacité 27,549, trésorerie 3,2 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
97 matchs joués par le club, 278 s
  Front Office 2028 : fortune 2,5 M€, parts 0 %, abonnés 955,519, humeur 72, capacité 27,549, trésorerie 15,5 M€, dette 0,0 M€, confiance 99, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 18, médiane 29, max 48 (début : médiane 29).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 39 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,2 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 5, eng.4>eng.3 5, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 4, ger.3>ger.2 4, ita.
```
