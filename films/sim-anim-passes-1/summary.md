# Simulation `anim-passes-1`

## CoreTests

1901/1904 tests réussis en 106s ; 3 échec(s)

- ÉCHEC PreparedDeliveryCommitmentTests.PreparedPassIsPlayedInsteadOfCarryingAway(0,-9) : attendu "carry", obtenu "pass"
- ÉCHEC PreparedDeliveryCommitmentTests.PreparedPassIsPlayedInsteadOfCarryingAway(0,9) : attendu "carry", obtenu "pass"
- ÉCHEC PreparedDeliveryCommitmentTests.PreparedPassIsPlayedInsteadOfCarryingAway(1,9) : attendu "carry", obtenu "pass"

## Calibration (8 graines, 800 matchs, 0 erreurs)

| Stat par match | Moyenne | Par graine | Cible AGENTS.md | |
|---|---:|---|---|---|
| Buts | 2.99 | 3.07 / 2.69 / 2.76 / 3.18 / 3.02 / 3.05 / 3.19 / 2.96 | 2,5 – 3,0 | OK |
| xG | 2.87 | 2.96 / 2.84 / 2.86 / 3.04 / 2.79 / 2.74 / 2.85 / 2.88 | ~2,6 |  |
| Tirs | 25.77 | 25.76 / 25.69 / 25.74 / 25.95 / 25.36 / 25.70 / 25.82 / 26.17 | 22 – 28 | OK |
| Tirs cadrés | 8.88 | 8.76 / 8.54 / 8.83 / 8.85 / 8.82 / 8.88 / 9.17 / 9.21 | 7 – 10 | OK |
| Corners | 8.14 | 8.65 / 8.03 / 8.26 / 7.97 / 8.53 / 7.45 / 7.74 / 8.48 | 8 – 11 | OK |
| Fautes | 20.91 | 20.91 / 21.28 / 20.29 / 21.37 / 20.56 / 21.58 / 20.68 / 20.59 | 20 – 26 | OK |
| Cartons jaunes | 3.12 | 3.28 / 3.07 / 2.96 / 3.18 / 3.06 / 3.45 / 3.00 / 2.93 | 3 – 5 | OK |
| Cartons rouges | 0.05 | 0.06 / 0.04 / 0.06 / 0.05 / 0.06 / 0.07 / 0.04 / 0.05 | ~0,1 |  |
| Penalties | 0.25 | 0.34 / 0.25 / 0.22 / 0.33 / 0.23 / 0.25 / 0.18 / 0.18 | 0,20 – 0,35 | OK |
| Hors-jeu | 4.19 | 4.13 / 4.18 / 3.97 / 3.85 / 4.33 / 4.17 / 4.28 / 4.59 | 3 – 5 | OK |
| Touches | 46.38 | 45.34 / 46.37 / 46.54 / 46.64 / 46.91 / 46.85 / 46.05 / 46.32 | 35 – 50 | OK |
| Sorties de but | 17.41 | 16.57 / 17.46 / 17.63 / 18.05 / 17.19 / 17.90 / 17.37 / 17.13 | 14 – 20 | OK |
| Coups francs | 24.85 | 24.70 / 25.21 / 24.04 / 24.89 / 24.66 / 25.50 / 24.78 / 25.00 | 20 – 26 | OK |
| Passes | 952.75 | 960.18 / 958.43 / 957.20 / 938.51 / 954.15 / 943.30 / 957.26 / 952.93 | 800 – 1000 | OK |
| Réussite passes % | 77.70 | 77.96 / 77.81 / 77.72 / 77.36 / 77.87 / 77.47 / 77.80 / 77.62 | 75 – 87 | OK |
| Victoires du favori (écart >= 3 pts) % | 59.5 | 50.0 / 55.8 / 58.7 / 56.1 / 70.5 / 66.1 / 53.3 / 65.3 | 52 – 62 | OK |
| Possession du favori % | 53.8 | 54.7 / 53.6 / 52.4 / 54.4 / 54.0 / 53.4 / 53.2 / 54.9 | 52 – 62 | OK |

### Courbe force vers résultat (cumul des graines)

| Écart (pts) | Matchs | V fav % | Nuls % | Buts fav | Buts out |
|---|---:|---:|---:|---:|---:|
| 0–3 | 392 | 43.4 | 26.0 | 1.62 | 1.28 |
| 3–6 | 225 | 51.6 | 23.6 | 1.68 | 1.18 |
| 6–10 | 124 | 64.5 | 20.2 | 2.16 | 0.83 |
| 10–+ | 59 | 83.1 | 10.2 | 3.26 | 0.77 |

## SeasonSim (2 saisons)

```
Base : 64 ligues, 1034 clubs, 28298 joueurs (0 générés en 6 ms)
Club : Marseille — 3 saison(s), matchs du club tirés au sort
  Front Office 2027 : fortune 1,7 M€, parts 0 %, abonnés 902,756, humeur 82, capacité 27,549, trésorerie 15,7 M€, dette 0,0 M€, confiance 95, statut employed
  Front Office 2028 : fortune 2,2 M€, parts 0 %, abonnés 965,092, humeur 72, capacité 27,549, trésorerie 24,4 M€, dette 0,0 M€, confiance 86, statut employed
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
128 matchs joués par le club, 220 s
  Front Office 2029 : fortune 2,7 M€, parts 0 %, abonnés 978,768, humeur 58, capacité 27,549, trésorerie 32,1 M€, dette 0,0 M€, confiance 50, statut employed
Clubs jouables : 714. Taille d'effectif en fin de simulation : min 16, médiane 29, max 38 (début : médiane 27).
Clubs sous 18 joueurs : 1 ; au-dessus de 40 : 0.
Clubs jouables avec une ligne sous son minimum : GK 10, DF 72, MF 283, FW 1.
Clubs IA endettés : 103 / 714 (clubs jouables ; début 0), dette médiane des endettés 0,5 M€.
Changements de division : eng.1>eng.2 3, eng.2>eng.1 3, eng.2>eng.3 3, eng.3>eng.2 3, eng.3>eng.4 7, eng.4>eng.3 7, esp.1>esp.2 3, esp.2>esp.1 3, fra.1>fra.2 4, fra.2>fra.1 4, fra.2>fra.3 4, fra.3>fra.2 4, ger.1>ger.2 4, ger.2>ger.1 4, ger.
```
