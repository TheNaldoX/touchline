# Simulation `polish-p18g`

## CoreTests

1490/1490 tests réussis en 57s

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.47 | 2.81 / 2.28 / 2.29 / 2.49 | 2,5 – 3,0 | BAS |
| xG | 2.28 | 2.39 / 2.16 / 2.37 / 2.19 | ~2,6 |  |
| Tirs | 23.25 | 23.62 / 23.28 / 23.52 / 22.58 | 22 – 28 | OK |
| Tirs cadrés | 7.89 | 8.15 / 7.53 / 7.82 / 8.06 | 7 – 10 | OK |
| Corners | 7.87 | 8.06 / 7.50 / 7.95 / 7.97 | 8 – 11 | BAS |
| Fautes | 20.09 | 20.03 / 19.69 / 20.27 / 20.35 | 20 – 26 | OK |
| Cartons jaunes | 3.57 | 3.38 / 3.56 / 3.67 / 3.68 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.11 / 0.12 / 0.10 / 0.08 | ~0,1 |  |
| Penalties | 0.20 | 0.25 / 0.17 / 0.25 / 0.14 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.10 | 5.71 / 4.89 / 4.92 / 4.89 | 3 – 5 | HAUT |
| Touches | 49.37 | 49.15 / 50.74 / 48.64 / 48.96 | 35 – 50 | OK |
| Sorties de but | 15.12 | 15.26 / 15.20 / 15.16 / 14.86 | 14 – 20 | OK |
| Coups francs | 24.98 | 25.49 / 24.41 / 24.94 / 25.10 | 20 – 26 | OK |
| Passes | 828.12 | 821.09 / 835.84 / 822.67 / 832.87 | 800 – 1000 | OK |
| Réussite passes % | 76.66 | 76.55 / 76.58 / 76.76 / 76.76 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 60.8 | 72.5 / 63.6 / 48.8 / 58.3 | 52 – 62 | OK |
| Possession du favori % | 55.5 | 55.6 / 55.9 / 54.3 / 56.1 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 43.0 | 27.6 | 1.37 | 1.04 |
| 3–6 | 126 | 56.3 | 22.2 | 1.60 | 0.85 |
| 6–10 | 44 | 70.5 | 18.2 | 1.84 | 0.70 |
| 10–+ | 16 | 75.0 | 18.8 | 2.21 | 0.88 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 9 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 90 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
