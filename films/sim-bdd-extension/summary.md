# Simulation `bdd-extension`

## CoreTests

1605/1605 tests réussis en 50s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.36 | 2.63 / 2.09 / 2.45 / 2.45 / 2.27 / 2.62 / 2.59 / 1.80 | 2,5 – 3,0 | BAS |
| xG | 2.29 | 2.28 / 2.40 / 2.27 / 2.35 / 2.23 / 2.49 / 2.22 / 2.08 | ~2,6 |  |
| Tirs | 21.22 | 20.76 / 21.43 / 20.78 / 21.86 / 21.01 / 22.38 / 21.46 / 20.06 | 22 – 28 | BAS |
| Tirs cadrés | 7.16 | 7.14 / 6.88 / 7.10 / 7.01 / 7.05 / 7.20 / 7.84 / 7.04 | 7 – 10 | OK |
| Corners | 8.29 | 9.15 / 8.13 / 7.82 / 8.43 / 7.59 / 8.49 / 8.14 / 8.57 | 8 – 11 | OK |
| Fautes | 20.50 | 20.06 / 20.29 / 20.62 / 20.55 / 20.87 / 20.60 / 21.03 / 20.00 | 20 – 26 | OK |
| Cartons jaunes | 3.57 | 3.50 / 3.49 / 3.54 / 3.38 / 3.79 / 3.60 / 3.83 / 3.44 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.10 / 0.08 / 0.08 / 0.10 / 0.11 / 0.06 / 0.07 | ~0,1 |  |
| Penalties | 0.20 | 0.23 / 0.27 / 0.20 / 0.17 / 0.20 / 0.23 / 0.16 / 0.16 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.53 | 4.69 / 4.28 / 4.30 / 4.42 / 4.57 / 4.72 / 4.57 / 4.67 | 3 – 5 | OK |
| Touches | 49.21 | 49.20 / 48.86 / 48.75 / 48.79 / 49.83 / 48.53 / 48.80 / 50.94 | 35 – 50 | OK |
| Sorties de but | 15.63 | 15.27 / 16.14 / 15.69 / 15.93 / 15.11 / 16.41 / 15.05 / 15.42 | 14 – 20 | OK |
| Coups francs | 24.83 | 24.52 / 24.30 / 24.72 / 24.80 / 25.24 / 25.09 / 25.44 / 24.51 | 20 – 26 | OK |
| Passes | 864.99 | 859.43 / 869.12 / 867.20 / 862.99 / 874.50 / 855.62 / 868.19 / 862.83 | 800 – 1000 | OK |
| Réussite passes % | 76.89 | 77.10 / 76.78 / 76.74 / 76.83 / 76.99 / 76.93 / 77.10 / 76.66 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 54.6 | 56.4 / 51.8 / 49.1 / 53.9 / 51.9 / 56.0 / 63.6 / 54.4 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 56.1 / 54.8 / 53.6 / 54.3 / 56.2 / 55.0 / 55.5 / 56.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 379 | 41.2 | 28.0 | 1.24 | 1.00 |
| 3–6 | 241 | 49.0 | 26.1 | 1.48 | 0.94 |
| 6–10 | 131 | 58.8 | 26.7 | 1.86 | 0.60 |
| 10–+ | 49 | 71.4 | 22.5 | 2.30 | 0.55 |

## SeasonSim (2 saisons)

```
Base : 70 ligues, 1194 clubs, 33970 joueurs (0 générés en 6 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,5 M€, parts 0 %, abonnés 885,794, humeur 65, capacité 27,549, trésorerie 8,2 M€, dette 0,0 M€, confiance 78, statut employed
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 919,140, humeur 70, capacité 27,549, trésorerie 14,6 M€, dette 0,0 M€, confiance 62, statut employed
82 matchs joués par le club, 265 s
  Front Office 2028 : fortune 1,9 M€, parts 0 %, abonnés 919,140, humeur 70, capacité 27,549, trésorerie 14,6 M€, dette 0,0 M€, confiance 62, statut employed
Clubs jouables : 886. Taille d'effectif en fin de simulation : min 18, médiane 29, max 50 (début : médiane 28).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 2.
Clubs IA endettés : 56 / 886 (clubs jouables ; début 0), dette médiane des endettés 1,0 M€.
Changements de division : eng.1>eng.2 1, eng.2>eng.1 1, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 4, eng.4>eng.3 4, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 2, fra.2>fra.1 2, fra.2>fra.3 2, fra.3>fra.2 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.
```
