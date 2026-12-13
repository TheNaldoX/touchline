# Simulation `polish-p18f`

## CoreTests

Aucun résultat (voir coretests.txt)

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.44 | 2.60 / 2.45 / 2.37 / 2.32 | 2,5 – 3,0 | BAS |
| xG | 2.21 | 2.32 / 2.05 / 2.35 / 2.11 | ~2,6 |  |
| Tirs | 22.15 | 22.71 / 21.40 / 22.76 / 21.72 | 22 – 28 | OK |
| Tirs cadrés | 7.52 | 7.51 / 7.38 / 7.69 / 7.49 | 7 – 10 | OK |
| Corners | 7.72 | 7.93 / 7.54 / 7.98 / 7.43 | 8 – 11 | BAS |
| Fautes | 20.29 | 20.04 / 20.36 / 20.01 / 20.76 | 20 – 26 | OK |
| Cartons jaunes | 3.61 | 3.45 / 3.42 / 3.82 / 3.76 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.09 / 0.04 / 0.11 / 0.10 | ~0,1 |  |
| Penalties | 0.16 | 0.17 / 0.21 / 0.15 / 0.12 | 0,20 – 0,35 | BAS |
| Hors-jeu | 5.06 | 5.52 / 4.85 / 5.10 / 4.76 | 3 – 5 | HAUT |
| Touches | 49.34 | 48.88 / 49.92 / 49.91 / 48.66 | 35 – 50 | OK |
| Sorties de but | 14.92 | 15.27 / 14.73 / 14.66 / 15.02 | 14 – 20 | OK |
| Coups francs | 25.19 | 25.39 / 25.00 / 24.96 / 25.40 | 20 – 26 | OK |
| Passes | 833.19 | 825.41 / 836.84 / 833.80 / 836.70 | 800 – 1000 | OK |
| Réussite passes % | 76.65 | 76.67 / 76.64 / 76.46 / 76.82 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 57.5 | 60.8 / 59.1 / 55.8 / 54.2 | 52 – 62 | OK |
| Possession du favori % | 55.2 | 55.5 / 55.8 / 54.6 / 54.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 47.6 | 24.3 | 1.32 | 0.97 |
| 3–6 | 126 | 50.0 | 27.8 | 1.53 | 0.95 |
| 6–10 | 44 | 72.7 | 11.4 | 1.99 | 0.74 |
| 10–+ | 16 | 75.0 | 25.0 | 2.44 | 0.57 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 10 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 81 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
