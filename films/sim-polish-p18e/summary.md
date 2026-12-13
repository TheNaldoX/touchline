# Simulation `polish-p18e`

## CoreTests

Aucun résultat (voir coretests.txt)

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.52 | 2.83 / 2.39 / 2.30 / 2.56 | 2,5 – 3,0 | OK |
| xG | 2.23 | 2.31 / 2.04 / 2.35 / 2.23 | ~2,6 |  |
| Tirs | 22.79 | 23.18 / 22.09 / 23.68 / 22.21 | 22 – 28 | OK |
| Tirs cadrés | 7.71 | 7.80 / 7.13 / 7.97 / 7.92 | 7 – 10 | OK |
| Corners | 7.99 | 8.64 / 7.31 / 8.03 / 7.99 | 8 – 11 | BAS |
| Fautes | 20.34 | 20.36 / 20.36 / 19.63 / 21.01 | 20 – 26 | OK |
| Cartons jaunes | 3.65 | 3.33 / 3.61 / 3.80 / 3.86 | 3 – 5 | OK |
| Cartons rouges | 0.11 | 0.11 / 0.11 / 0.12 / 0.12 | ~0,1 |  |
| Penalties | 0.15 | 0.18 / 0.16 / 0.14 / 0.11 | 0,20 – 0,35 | BAS |
| Hors-jeu | 4.92 | 5.33 / 4.68 / 5.00 / 4.69 | 3 – 5 | OK |
| Touches | 49.27 | 49.03 / 50.28 / 49.53 / 48.25 | 35 – 50 | OK |
| Sorties de but | 15.02 | 14.99 / 15.25 / 14.89 / 14.95 | 14 – 20 | OK |
| Coups francs | 25.12 | 25.51 / 24.88 / 24.49 / 25.59 | 20 – 26 | OK |
| Passes | 828.83 | 814.94 / 835.53 / 834.53 / 830.31 | 800 – 1000 | OK |
| Réussite passes % | 76.64 | 76.54 / 76.64 / 76.71 / 76.69 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 61.7 | 66.7 / 63.6 / 58.1 / 58.3 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 55.7 / 55.9 / 54.4 / 55.7 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 44.4 | 24.8 | 1.37 | 1.02 |
| 3–6 | 126 | 56.3 | 24.6 | 1.68 | 0.82 |
| 6–10 | 44 | 68.2 | 13.6 | 2.00 | 0.75 |
| 10–+ | 16 | 87.5 | 0.0 | 2.56 | 1.01 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 11 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 82 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
