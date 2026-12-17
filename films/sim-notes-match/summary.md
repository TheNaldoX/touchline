# Simulation `notes-match`

## CoreTests

1681/1681 tests réussis en 64s

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.66 | 2.72 / 2.58 / 2.67 / 2.84 / 2.69 / 2.47 / 2.53 / 2.80 | 2,5 – 3,0 | OK |
| xG | 2.53 | 2.33 / 2.41 / 2.52 / 2.62 / 2.52 / 2.52 / 2.62 / 2.69 | ~2,6 |  |
| Tirs | 23.25 | 21.92 / 22.54 / 23.23 / 23.55 / 22.86 / 23.85 / 23.73 / 24.32 | 22 – 28 | OK |
| Tirs cadrés | 7.68 | 7.33 / 7.64 / 7.77 / 7.93 / 7.63 / 7.54 / 7.72 / 7.92 | 7 – 10 | OK |
| Corners | 8.57 | 7.98 / 8.16 / 8.77 / 8.86 / 9.00 / 9.11 / 8.25 / 8.42 | 8 – 11 | OK |
| Fautes | 20.70 | 20.73 / 20.94 / 20.67 / 20.27 / 20.15 / 20.94 / 21.12 / 20.74 | 20 – 26 | OK |
| Cartons jaunes | 3.65 | 3.69 / 3.83 / 3.35 / 3.59 / 3.35 / 3.91 / 3.80 / 3.66 | 3 – 5 | OK |
| Cartons rouges | 0.08 | 0.05 / 0.11 / 0.05 / 0.08 / 0.04 / 0.09 / 0.15 / 0.08 | ~0,1 |  |
| Penalties | 0.24 | 0.23 / 0.24 / 0.25 / 0.27 / 0.25 / 0.16 / 0.21 / 0.27 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.36 | 4.63 / 4.90 / 4.19 / 4.19 / 4.15 / 4.17 / 4.44 / 4.24 | 3 – 5 | OK |
| Touches | 49.24 | 49.34 / 48.12 / 49.20 / 51.48 / 49.97 / 50.01 / 47.76 / 48.03 | 35 – 50 | OK |
| Sorties de but | 16.35 | 15.78 / 16.00 / 16.33 / 16.63 / 16.06 / 16.69 / 16.28 / 17.04 | 14 – 20 | OK |
| Coups francs | 24.82 | 25.13 / 25.60 / 24.61 / 24.19 / 24.05 / 24.95 / 25.35 / 24.71 | 20 – 26 | OK |
| Passes | 841.15 | 853.74 / 853.77 / 843.37 / 824.79 / 836.73 / 827.46 / 845.14 / 844.19 | 800 – 1000 | OK |
| Réussite passes % | 76.84 | 77.23 / 76.88 / 76.76 / 76.35 / 76.70 / 76.78 / 77.21 / 76.83 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 60.1 | 53.5 / 60.8 / 52.2 / 64.9 / 60.7 / 62.5 / 68.9 / 57.1 | 52 – 62 | OK |
| Possession du favori % | 55.3 | 56.0 / 55.2 / 54.6 / 54.8 / 55.2 / 55.7 / 55.2 / 56.0 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 46.9 | 25.5 | 1.33 | 1.06 |
| 3–6 | 226 | 53.5 | 20.3 | 1.70 | 0.91 |
| 6–10 | 123 | 66.7 | 13.0 | 2.22 | 0.88 |
| 10–+ | 59 | 72.9 | 18.6 | 2.96 | 0.73 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28195 joueurs (0 générés en 10 ms)
Club : Marseille — 2 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 884,726, humeur 71, capacité 27,549, trésorerie 6,4 M€, dette 0,0 M€, confiance 91, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 913,558, humeur 66, capacité 27,549, trésorerie 11,8 M€, dette 0,0 M€, confiance 63, statut employed
79 matchs joués par le club, 297 s
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 913,558, humeur 66, capacité 27,549, trésorerie 11,8 M€, dette 0,0 M€, confiance 63, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 18, médiane 28, max 50 (début : médiane 27).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 3.
Clubs jouables avec une ligne sous son minimum : GK 18, DF 89, MF 282, FW 2.
Clubs IA endettés : 45 / 714 (clubs jouables ; début 0), dette médiane des endettés 1,8 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 4, eng.4>eng.3 4, esp.1>esp.2 5, esp.2>esp.1 5, fra.1>fra.2 3, fra.2>fra.1 3, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 3, ger.2>ger.1 3, ger.
```
