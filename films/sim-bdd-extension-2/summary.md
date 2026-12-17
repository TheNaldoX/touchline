# Simulation `bdd-extension-2`

## CoreTests

1625/1625 tests réussis en 49s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.59 | 2.44 / 2.48 / 2.36 / 2.54 / 2.78 / 2.87 / 2.47 / 2.78 | 2,5 – 3,0 | OK |
| xG | 2.50 | 2.34 / 2.45 / 2.43 / 2.55 / 2.38 / 2.72 / 2.49 / 2.65 | ~2,6 |  |
| Tirs | 22.55 | 21.41 / 22.46 / 22.40 / 22.22 / 21.97 / 24.30 / 22.40 / 23.28 | 22 – 28 | OK |
| Tirs cadrés | 7.53 | 6.91 / 7.72 / 7.75 / 7.06 / 7.51 / 8.06 / 7.64 / 7.62 | 7 – 10 | OK |
| Corners | 8.45 | 8.38 / 8.37 / 7.69 / 9.23 / 8.83 / 8.76 / 8.38 / 7.93 | 8 – 11 | OK |
| Fautes | 20.88 | 21.40 / 21.35 / 20.64 / 20.20 / 20.65 / 20.45 / 21.32 / 21.07 | 20 – 26 | OK |
| Cartons jaunes | 3.65 | 3.87 / 3.82 / 3.31 / 3.30 / 3.45 / 3.62 / 3.87 / 3.95 | 3 – 5 | OK |
| Cartons rouges | 0.10 | 0.07 / 0.10 / 0.07 / 0.10 / 0.11 / 0.10 / 0.11 / 0.11 | ~0,1 |  |
| Penalties | 0.28 | 0.25 / 0.28 / 0.27 / 0.24 / 0.28 / 0.27 / 0.32 / 0.29 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.33 | 4.21 / 4.19 / 4.39 / 4.31 / 4.50 / 4.64 / 4.24 / 4.19 | 3 – 5 | OK |
| Touches | 48.91 | 48.69 / 48.80 / 49.03 / 51.00 / 49.05 / 48.52 / 47.69 / 48.48 | 35 – 50 | OK |
| Sorties de but | 16.11 | 15.96 / 15.37 / 15.78 / 16.53 / 16.07 / 16.71 / 15.73 / 16.72 | 14 – 20 | OK |
| Coups francs | 24.94 | 25.36 / 25.26 / 24.76 / 24.27 / 24.87 / 24.82 / 25.24 / 24.97 | 20 – 26 | OK |
| Passes | 848.80 | 853.52 / 860.71 / 866.10 / 829.17 / 846.96 / 842.72 / 851.85 / 839.35 | 800 – 1000 | OK |
| Réussite passes % | 76.95 | 77.07 / 76.99 / 77.34 / 76.40 / 76.88 / 76.98 / 77.07 / 76.89 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.4 | 62.8 / 60.8 / 60.9 / 56.1 / 50.8 / 67.9 / 48.9 / 67.3 | 52 – 62 | OK |
| Possession du favori % | 55.7 | 56.3 / 55.6 / 55.1 / 55.2 / 55.5 / 55.2 / 56.4 / 56.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 44.4 | 23.0 | 1.30 | 1.03 |
| 3–6 | 226 | 54.4 | 18.6 | 1.62 | 0.91 |
| 6–10 | 123 | 60.2 | 20.3 | 2.10 | 0.92 |
| 10–+ | 59 | 76.3 | 13.6 | 2.97 | 0.68 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28195 joueurs (0 générés en 8 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 884,726, humeur 71, capacité 27,549, trésorerie 6,4 M€, dette 0,0 M€, confiance 89, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 892,148, humeur 60, capacité 27,549, trésorerie 11,1 M€, dette 0,0 M€, confiance 43, statut employed
81 matchs joués par le club, 224 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 892,148, humeur 60, capacité 27,549, trésorerie 11,1 M€, dette 0,0 M€, confiance 43, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 18, médiane 28, max 50 (début : médiane 27).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 46 / 714 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 4, eng.4>eng.3 4, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 2, fra.3>fra.2 2, ger.1>ger.2 3, ger.2>ger.1 3, ger.
```
