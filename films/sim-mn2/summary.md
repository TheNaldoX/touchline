# Simulation `mn2`

## CoreTests

1738/1740 tests réussis en 61s ; 2 échec(s)

- ÉCHEC KeeperDistributionTurnTests.SaveDuringTurnResumesIdentically : attendu "{"home":"a","away":"b","homeSquad":[],"awaySquad":[],"seed":3646857555,"homeForm":-0.08862,"awayForm":0.026676007,"homeCountry":"","awayCountry":"","weather":{"kind":"clear","temperature":15,"wind":3,"pitch":"sec"},"venueS
- ÉCHEC StandingDuelTests.ReleasedPassCancelsTheCommittedTarget : attendu "{"home":"a","away":"b","homeSquad":[],"awaySquad":[],"seed":2230671998,"homeForm":-0.08862,"awayForm":0.026676007,"homeCountry":"","awayCountry":"","weather":{"kind":"clear","temperature":15,"wind":3,"pitch":"sec"},"venueSide":

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.65 | 2.64 / 2.56 / 2.58 / 2.75 / 2.78 / 2.64 / 2.50 / 2.71 | 2,5 – 3,0 | OK |
| xG | 2.63 | 2.55 / 2.59 / 2.51 / 2.61 / 2.72 / 2.75 / 2.63 / 2.70 | ~2,6 |  |
| Tirs | 24.93 | 23.90 / 23.80 / 24.72 / 24.69 / 25.58 / 26.26 / 25.39 / 25.06 | 22 – 28 | OK |
| Tirs cadrés | 8.01 | 7.79 / 7.43 / 8.17 / 7.97 / 8.37 / 8.40 / 8.00 / 7.93 | 7 – 10 | OK |
| Corners | 8.95 | 9.52 / 8.14 / 9.09 / 9.42 / 9.40 / 8.59 / 8.73 / 8.69 | 8 – 11 | OK |
| Fautes | 20.18 | 20.54 / 20.57 / 19.89 / 19.81 / 19.65 / 20.43 / 20.01 / 20.51 | 20 – 26 | OK |
| Cartons jaunes | 3.53 | 3.65 / 3.53 / 3.58 / 3.40 / 3.40 / 3.51 / 3.55 / 3.60 | 3 – 5 | OK |
| Cartons rouges | 0.07 | 0.10 / 0.08 / 0.11 / 0.05 / 0.04 / 0.04 / 0.10 / 0.08 | ~0,1 |  |
| Penalties | 0.22 | 0.24 / 0.30 / 0.10 / 0.22 / 0.28 / 0.21 / 0.16 / 0.28 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.04 | 4.26 / 3.96 / 4.14 / 3.96 / 3.82 / 4.08 / 3.93 / 4.13 | 3 – 5 | OK |
| Touches | 46.36 | 44.88 / 46.35 / 46.34 / 47.64 / 47.15 / 47.16 / 46.39 / 44.94 | 35 – 50 | OK |
| Sorties de but | 16.90 | 16.00 / 16.25 / 16.72 / 17.26 / 16.97 / 17.17 / 17.29 / 17.56 | 14 – 20 | OK |
| Coups francs | 23.99 | 24.56 / 24.23 / 23.93 / 23.55 / 23.19 / 24.30 / 23.78 / 24.36 | 20 – 26 | OK |
| Passes | 858.91 | 859.36 / 865.63 / 867.41 / 845.01 / 855.84 / 849.05 / 868.77 / 860.23 | 800 – 1000 | OK |
| Réussite passes % | 77.79 | 77.77 / 77.95 / 77.80 / 77.32 / 77.84 / 77.86 / 77.97 / 77.81 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 56.0 | 64.3 / 53.9 / 45.6 / 56.1 / 65.6 / 55.4 / 60.0 / 46.9 | 52 – 62 | OK |
| Possession du favori % | 55.4 | 56.0 / 56.0 / 53.7 / 55.3 / 55.2 / 55.0 / 56.0 / 56.4 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 44.6 | 23.7 | 1.35 | 1.03 |
| 3–6 | 225 | 50.7 | 24.9 | 1.67 | 1.02 |
| 6–10 | 124 | 57.2 | 23.4 | 2.03 | 0.96 |
| 10–+ | 59 | 74.6 | 11.9 | 2.65 | 0.63 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 3 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,5 M€, parts 0 %, abonnés 878,140, humeur 63, capacité 27,549, trésorerie 14,6 M€, dette 0,0 M€, confiance 57, statut employed
  Front Office 2028 : fortune 2,0 M€, parts 0 %, abonnés 918,676, humeur 66, capacité 27,549, trésorerie 7,3 M€, dette 0,0 M€, confiance 69, statut employed
  Front Office 2029 : fortune 3,5 M€, parts 0 %, abonnés 1,018,143, humeur 61, capacité 27,549, trésorerie 27,8 M€, dette 0,0 M€, confiance 22, statut dismissed
122 matchs joués par le club, 301 s
  Front Office 2029 : fortune 3,5 M€, parts 0 %, abonnés 1,018,143, humeur 61, capacité 27,549, trésorerie 27,8 M€, dette 0,0 M€, confiance 22, statut dismissed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 23, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 0 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 14, DF 100, MF 289, FW 2.
Clubs IA endettés : 81 / 714 (clubs jouables ; début 0), dette médiane des endettés 1,0 M€.
Changements de division : eng.1>eng.2 2, eng.2>eng.1 2, eng.2>eng.3 5, eng.3>eng.2 5, eng.3>eng.4 6, eng.4>eng.3 6, esp.1>esp.2 2, esp.2>esp.1 2, fra.1>fra.2 2, fra.2>fra.1 2, fra.2>fra.3 5, fra.3>fra.2 5, ger.1>ger.2 1, ger.2>ger.1 1, ger.
```
