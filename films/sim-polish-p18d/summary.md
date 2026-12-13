# Simulation `polish-p18d`

## CoreTests

Aucun résultat (voir coretests.txt)

## Calibration (4 graines, 400 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.61 | 2.72 / 2.74 / 2.49 / 2.48 | 2,5 – 3,0 | OK |
| xG | 2.33 | 2.38 / 2.28 / 2.38 / 2.30 | ~2,6 |  |
| Tirs | 22.54 | 23.24 / 21.55 / 23.28 / 22.08 | 22 – 28 | OK |
| Tirs cadrés | 7.78 | 7.75 / 7.61 / 7.98 / 7.78 | 7 – 10 | OK |
| Corners | 8.11 | 7.69 / 7.93 / 8.62 / 8.19 | 8 – 11 | OK |
| Fautes | 20.32 | 20.50 / 21.05 / 19.45 / 20.26 | 20 – 26 | OK |
| Cartons jaunes | 3.59 | 3.50 / 3.65 / 3.58 / 3.63 | 3 – 5 | OK |
| Cartons rouges | 0.05 | 0.04 / 0.07 / 0.05 / 0.04 | ~0,1 |  |
| Penalties | 0.21 | 0.12 / 0.23 / 0.24 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 5.04 | 5.21 / 5.00 / 5.13 / 4.84 | 3 – 5 | HAUT |
| Touches | 49.40 | 49.86 / 49.99 / 49.67 / 48.07 | 35 – 50 | OK |
| Sorties de but | 14.75 | 15.03 / 14.76 / 14.85 / 14.38 | 14 – 20 | OK |
| Coups francs | 25.14 | 25.59 / 25.82 / 24.34 / 24.83 | 20 – 26 | OK |
| Passes | 821.81 | 815.96 / 815.96 / 825.61 / 829.69 | 800 – 1000 | OK |
| Réussite passes % | 76.62 | 76.78 / 76.32 / 76.45 / 76.93 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.8 | 54.9 / 65.9 / 58.1 / 56.2 | 52 – 62 | OK |
| Possession du favori % | 55.0 | 56.0 / 56.1 / 53.6 / 54.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 214 | 42.5 | 28.5 | 1.38 | 1.12 |
| 3–6 | 126 | 51.6 | 28.6 | 1.61 | 1.00 |
| 6–10 | 44 | 77.3 | 9.1 | 2.30 | 0.59 |
| 10–+ | 16 | 62.5 | 12.5 | 2.19 | 1.09 |

## SeasonSim (2 saisons)

```
Base : 50 ligues, 855 clubs, 24226 joueurs (0 générés en 1 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 898,480, humeur 75, capacité 27,549, trésorerie 17,3 M€, dette 0,0 M€, confiance 100, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
89 matchs joués par le club, 71 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 937,984, humeur 67, capacité 27,549, trésorerie 29,9 M€, dette 0,0 M€, confiance 97, statut employed
Clubs jouables : 515. Taille d'effectif en fin de simulation : min 16, médiane 29, max 37 (début : médiane 28).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs IA endettés : 89 / 515 (clubs jouables ; début 0), dette médiane des endettés 2,5 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 2, fra.2>fra.1 2, ger.1>ger.2 2, ger.2>ger.1 2, ger.2>ger.3 3, ger.3>ger.2 3, ita.
```
