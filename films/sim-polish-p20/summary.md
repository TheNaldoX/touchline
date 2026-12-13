# Simulation `polish-p20`

## CoreTests

1490/1490 tests réussis en 39s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.44 | 2.30 / 2.33 / 2.63 / 2.48 | 2,5 – 3,0 | BAS |
| xG | 2.24 | 2.24 / 2.24 / 2.35 / 2.12 | ~2,6 |  |
| Tirs | 22.25 | 22.50 / 22.25 / 23.06 / 21.20 | 22 – 28 | OK |
| Tirs cadrés | 7.24 | 7.50 / 7.07 / 7.44 / 6.96 | 7 – 10 | OK |
| Corners | 7.43 | 7.43 / 7.22 / 7.12 / 7.97 | 8 – 11 | BAS |
| Fautes | 20.36 | 20.17 / 20.69 / 19.86 / 20.71 | 20 – 26 | OK |
| Cartons jaunes | 3.62 | 3.63 / 3.63 / 3.47 / 3.75 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.05 / 0.10 / 0.07 / 0.10 | ~0,1 |  |
| Penalties | 0.20 | 0.19 / 0.27 / 0.16 / 0.19 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.35 | 5.44 / 5.58 / 5.21 / 5.15 | 3 – 5 | HAUT |
| Touches | 49.13 | 48.62 / 49.33 / 49.84 / 48.72 | 35 – 50 | OK |
| Sorties de but | 14.99 | 15.43 / 15.40 / 14.78 / 14.34 | 14 – 20 | OK |
| Coups francs | 25.50 | 25.42 / 26.00 / 24.91 / 25.67 | 20 – 26 | OK |
| Passes | 836.38 | 823.87 / 829.57 / 844.31 / 847.79 | 800 – 1000 | OK |
| Réussite passes % | 76.76 | 76.67 / 76.51 / 76.75 / 77.10 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 55.8 | 52.9 / 56.8 / 69.8 / 43.8 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.4 / 55.9 / 55.1 / 54.5 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 38.3 | 29.5 | 1.22 | 1.13 |
| 3–6 | 126 | 55.6 | 24.6 | 1.67 | 0.85 |
| 6–10 | 44 | 59.1 | 27.3 | 1.70 | 0.68 |
| 10–+ | 16 | 43.8 | 18.8 | 2.06 | 1.32 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 80 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
