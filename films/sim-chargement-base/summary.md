# Simulation `chargement-base`

## CoreTests

1650/1650 tests réussis en 48s

## Calibration (8 graines, 160 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.76 | 2.80 / 2.45 / 2.85 / 3.00 / 3.15 / 2.30 / 2.45 / 3.05 | 2,5 – 3,0 | OK |
| xG | 2.48 | 2.46 / 2.48 / 2.43 / 2.99 / 2.39 / 2.32 / 2.38 / 2.43 | ~2,6 |  |
| Tirs | 22.04 | 21.45 / 22.10 / 21.75 / 24.10 / 22.05 / 21.75 / 20.90 / 22.25 | 22 – 28 | OK |
| Tirs cadrés | 7.57 | 7.00 / 8.15 / 8.05 / 7.60 / 8.35 / 6.75 / 6.90 / 7.75 | 7 – 10 | OK |
| Corners | 8.18 | 7.60 / 8.05 / 8.25 / 9.40 / 8.35 / 6.75 / 8.10 / 8.95 | 8 – 11 | OK |
| Fautes | 21.20 | 22.65 / 22.45 / 20.25 / 20.05 / 22.05 / 20.10 / 21.05 / 21.00 | 20 – 26 | OK |
| Cartons jaunes | 3.69 | 4.10 / 3.80 / 3.35 / 2.90 / 3.95 / 3.35 / 4.15 / 3.95 | 3 – 5 | OK |
| Cartons rouges | 0.09 | 0.05 / 0.10 / 0.05 / 0.00 / 0.15 / 0.05 / 0.15 / 0.15 | ~0,1 |  |
| Penalties | 0.33 | 0.25 / 0.40 / 0.40 / 0.50 / 0.40 / 0.15 / 0.35 / 0.15 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.35 | 4.25 / 3.55 / 4.80 / 4.50 / 4.90 / 4.70 / 3.85 / 4.25 | 3 – 5 | OK |
| Touches | 49.06 | 50.20 / 50.00 / 51.20 / 52.05 / 47.80 / 47.10 / 46.70 / 47.40 | 35 – 50 | OK |
| Sorties de but | 15.72 | 15.65 / 16.10 / 15.05 / 16.35 / 15.65 / 15.70 / 15.10 / 16.15 | 14 – 20 | OK |
| Coups francs | 25.23 | 26.65 / 25.60 / 24.65 / 24.05 / 26.55 / 24.65 / 24.55 / 25.10 | 20 – 26 | OK |
| Passes | 852.31 | 838.25 / 849.10 / 840.20 / 817.55 / 842.00 / 898.05 / 884.25 / 849.05 | 800 – 1000 | OK |
| Réussite passes % | 76.98 | 76.37 / 76.81 / 76.70 / 76.26 / 77.01 / 77.88 / 77.21 / 77.62 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 58.6 | 63.6 / 46.7 / 72.7 / 58.3 / 63.6 / 75.0 / 25.0 / 63.6 | 52 – 62 | OK |
| Possession du favori % | 54.9 | 53.8 / 55.0 / 55.7 / 55.3 / 55.7 / 53.7 / 54.6 / 55.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 73 | 49.3 | 21.9 | 1.39 | 1.04 |
| 3–6 | 52 | 59.6 | 9.6 | 1.89 | 1.02 |
| 6–10 | 22 | 40.9 | 22.7 | 1.47 | 1.31 |
| 10–+ | 13 | 84.6 | 7.7 | 3.15 | 0.85 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28195 joueurs (0 générés en 58 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 884,726, humeur 71, capacité 27,549, trésorerie 6,4 M€, dette 0,0 M€, confiance 91, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 892,148, humeur 60, capacité 27,549, trésorerie 11,0 M€, dette 0,0 M€, confiance 43, statut employed
81 matchs joués par le club, 388 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 892,148, humeur 60, capacité 27,549, trésorerie 11,0 M€, dette 0,0 M€, confiance 43, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 18, médiane 28, max 50 (début : médiane 27).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs IA endettés : 46 / 714 (clubs jouables ; début 0), dette médiane des endettés 1,9 M€.
Changements de division : eng.1>eng.2 4, eng.2>eng.1 4, eng.2>eng.3 4, eng.3>eng.2 4, eng.3>eng.4 4, eng.4>eng.3 4, esp.1>esp.2 4, esp.2>esp.1 4, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 2, fra.3>fra.2 2, ger.1>ger.2 3, ger.2>ger.1 3, ger.
```
