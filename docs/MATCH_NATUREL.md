# Match naturel : mesure du « robotique » et correctifs

Demande de Victor : le match, les choix et le mouvement des joueurs font trop robotiques. Ce document fixe des mesures, les chiffre sur `main` avant toute modification, puis tient le journal des lots (garder seulement ce qui améliore le score ET garde la calibration).

## Outil

`cd tools/Calibration && dotnet run -c Release -- --natural 400 1 etiquette` : observateur passif (`NaturalnessAudit.cs`, aucun tirage du hasard, lit l'état toutes les 0,1 s), mêmes affiches que la calibration pour une graine donnée. `TUNE=Champ=valeur,...` règle un champ statique public de `MatchSimulation` pour un essai (aussi pour la calibration ordinaire). `AUDIT_DBG=1` ajoute le détail du DecisionAuditObserver.

## Limites de la mesure (à lire avant les chiffres)

- Les cibles sont des **hypothèses de conception posées avant la première mesure** (jamais ajustées sur les résultats), pas des données de suivi réelles. Un score de 100 ne prouve pas la ressemblance à un vrai match, il dit seulement que la mesure ne trouve pas de défaut.
- Le score composite est la moyenne des 7 familles, chacune moyenne de scores 0 à 100 (1 dans la bande cible, décroissance linéaire jusqu'à 0 à une distance de tolérance). Il est sensible au choix des cibles : il sert à comparer avant/après sur les mêmes matchs, pas à noter le jeu.
- Mesures par tick de 0,1 s sur le jeu ouvert (hors arrêts de jeu). L'écart entre échantillons de 40, 100 et 400 matchs d'une même configuration atteint 1 à 2 points : une variation du composite inférieure à 2 points est du bruit.
- La métrique « écart de réussite selon la qualité de passe » est confondue par les postes (gardiens et défenseurs à faible attribut font des passes faciles) ; elle est standardisée par distance et pression mais reste imparfaite.

## Diagnostic sur `main` (dd615005), 400 matchs, graine 1

Famille, mesure, valeur avant, valeur après le lot 1, cible, score avant -> après.

| F | Mesure | Avant | Après lot 1 | Cible | Score |
|---|---|---:|---:|---|---|
| a | virages instantanés (>360°/s à >2,5 m/s) | 0,03 % des ticks | 0,03 % des ticks | <= 0,5 | 100 -> 100 |
| a | décélération p99,9 | 16,00 m/s² | 16,00 m/s² | <= 8 | 0 -> 0 |
| a | profil de vitesses (distance à la référence : 35/24/23/14/4 %) | 0,23 écart | 0,23 écart | <= 0,10 | 56 -> 56 |
| a | distance par joueur de champ et match (km) | 9,43 km | 9,33 km | 9 à 12 | 100 -> 100 |
| a | inversions de cap consécutives (tremblement) | 3,94 % des ticks tournants | 3,93 % des ticks tournants | <= 10 | 100 -> 100 |
| b | ligne défensive parfaitement plate (écart < 1 m) | 3,47 % des ticks | 3,51 % des ticks | <= 10 | 100 -> 100 |
| b | respiration de la ligne (écart-type de son écart) | 4,56 m | 4,55 m | >= 1,2 (moyenne 6,5 m) | 100 -> 100 |
| b | irrégularité des intervalles latéraux de la ligne (CV) | 0,35 CV | 0,35 CV | >= 0,25 | 100 -> 100 |
| b | équipe au pas (70 % des mobiles à ±0,35 m/s de la médiane) | 10,61 % des ticks | 10,64 % des ticks | <= 15 | 100 -> 100 |
| b | alignement moyen des vitesses entre coéquipiers (cosinus) | 0,56 cos | 0,56 cos | <= 0,45 | 72 -> 72 |
| c | dispersion du délai de réaction après une perte (écart-type par événement) | 0,33 s | 0,33 s | >= 0,35 | 95 -> 95 |
| c | joueurs réagissant dès le premier tick (<= 0,1 s) | 0,19 % | 0,18 % | <= 25 | 100 -> 100 |
| c | variation du temps de conservation du ballon (CV) | 0,45 CV | 0,45 CV | >= 0,70 (moyenne 3,4 s) | 51 -> 51 |
| d | écart de réussite des passes libre (>8 m) / pressé (<2 m) (78 / 80 / 85 / 88 %) | 10,50 points | 10,15 points | >= 12 | 88 -> 85 |
| d | écart de réussite selon la qualité de passe (passes de 8 à 25 m, adversaire à >= 3 m ; tiers bas / milieu / haut : 93 / 90 / 90 %) | -2,08 points | -2,10 points | >= 6 | 0 -> 0 |
| d | mauvais contrôles par match | 38,83 par match | 38,36 par match | 15 à 45 | 100 -> 100 |
| e | décisions peu logiques (DecisionAuditObserver) | 21,64 par match | 21,59 par match | <= 4 | 0 -> 0 |
| e | part du critère le plus répétitif | 37,90 % | 36,98 % | <= 40 | 100 -> 100 |
| f | diversité des séquences de 4 passes (distincts / total, par match) | 0,80 ratio | 0,81 ratio | >= 0,85 | 84 -> 85 |
| f | entropie des types de passes | 0,80 bits | 0,81 bits | >= 0,9 | 80 -> 83 |
| f | variation du rythme (CV des passes par neuvième de match, par match) | 0,14 CV | 0,15 CV | >= 0,08 | 100 -> 100 |
| g | orientation des joueurs lents vers le ballon (écart moyen) | 76,09 degrés | 17,99 degrés | <= 55 | 58 -> 100 |
| g | coéquipiers du porteur immobiles (< 0,6 m/s) | 12,17 % | 12,11 % | <= 25 | 100 -> 100 |
| g | porteur avec >= 3 options de passe dégagées | 47,06 % des ticks | 47,04 % des ticks | >= 55 | 80 -> 80 |
| a | pompage de vitesse (demi-cycles >= 3 m/s en < 2,5 s sans changement d'intention) par joueur de champ et match | 355,72 par joueur | 350,12 par joueur | <= 60 | 0 -> 0 |
| g | départs en course (> 5 m/s après >= 0,5 s sous 2 m/s) | 43,72 par match | 43,72 par match | 150 à 450 | 47 -> 47 |

Composite : **72,5 / 100 avant** (famille a trajectoires 59,4 ; b synchronisation 94,4 ; c réaction 81,8 ; d erreurs 62,5 ; e décisions 50,0 ; f variété 88,1 ; g hors ballon 71,2).

### Ce que le diagnostic montre

1. **Pompage de vitesse** (famille a) : un joueur sans ballon alterne accélération et freinage (par exemple 6,3 puis 1,5 puis 5,9 puis 2,2 m/s en 3 s en « repli », trace relevée sur un match) car son point de destination saute (changement d'intention, déplacement du bloc) et le contrôleur proportionnel `vitesse = min(2 x distance, vitesse max)` s'arrête sur le point puis repart. 356 demi-cycles d'au moins 3 m/s par joueur de champ et par match, dont 141 en intention « support ». La vitesse de croisière est aussi constante (plateaux à 6,02 ou 4,83 m/s pendant plus d'une seconde : vitesse max par intention).
2. **Décélérations irréalistes** : p99,9 à 16 m/s² (freinage de tacle à 20 m/s², `StandingDuelRecoverBrake`).
3. **Profil de vitesses** : 35/24/23/14/4 % (marche, trot, course, course rapide, sprint) contre une référence de conception 50/32/11/5/2 : trop de course rapide et de sprint, trop peu de marche.
4. **Regard** : les joueurs lents regardent dans le sens de leur déplacement : écart moyen de 76 degrés au ballon.
5. **Décisions** : 21,6 décisions peu logiques par match selon `DecisionAuditObserver`, dominées par « défenseur statique qui perd son coureur » (8,2) et « pressing désordonné, 3 presseurs ou plus » (6,6), puis « joueurs agglutinés » (3,5).
6. **Erreurs humaines** : la réussite des passes ne dépend presque pas de la qualité de passe du joueur (93/90/90 % pour les tiers bas/milieu/haut sur des passes comparables) ni de sa fatigue. La pression joue (78 % pressé contre 88 % libre).
7. **Rythme de décision** : le temps de conservation du ballon varie peu (CV 0,45 contre 0,70 visé).
8. Déjà satisfaisant selon ces mesures : alignement des lignes (3,5 % de lignes parfaitement plates, respiration 4,6 m), dispersion des réactions (0,33 s), mauvais contrôles (38,8 par match), variété des passes.

## Journal des lots

### Lot 1 : regard et mesure (feat/match-naturel-1)
- Outil de mesure et ce document.
- Gardé : les joueurs lents (moins de 2 m/s), sans ballon, à 12 à 45 m du ballon regardent le jeu (`MatchFacing.cs`). Écart au ballon 76 -> 18 degrés. Sous 12 m on garde le comportement historique : essayé jusqu'au contact, l'orientation change les « blocs préparés » de `MatchBall` (dégagements vers l'extérieur) et fait monter les corners de 8,6 à 11,5 et baisser les touches de 48,7 à 44,2.
- Essayé et retiré (3 essais, mesurés puis supprimés) :
  1. Délai de réaction individuel (0,10 s + vision + fatigue + tempérament tiré de l'identifiant, 0 à 0,5 s) puis lissage du premier ordre du point de destination (constante 0,12 s + 0,003 par point de vision manquant) sur tous les déplacements sans ballon : pompage 356 -> 325 par joueur, score composite 70,2 -> 71,3 (même échantillon de 40 matchs), tirs 23,3 -> 26,2.
  2. Même mécanisme avec constantes plus grandes (0,35 s ; 0,6 s avec effort 0,9 s) : pompage 230 puis 176, mais tirs 28,0 puis 29,9 et passes 785 puis 769 : calibration hors fourchette (les défenseurs en retard concèdent trop de tirs).
  3. Lissage limité aux déplacements offensifs (facteur 2,2 à 4 sur le lissage, effort 0,7 à 0,9 s) : pompage 292 puis 261, composite 69,9 à 71,0 (pas mieux que le bruit), tirs 21,5 à 26,0.
  Conclusion : un lissage du but suivi ne règle pas le pompage tant que le contrôleur de vitesse reste proportionnel ; à traiter dans le lot mouvement (profil de vitesse, pas seulement la cible).
- Essayé et retiré : oscillation d'allure par joueur (+-7 % de la vitesse visée, deux sinusoïdes de phase propre) et gigue du délai entre décisions (facteur 0,6 à 1,8 de moyenne 1). Aucune mesure n'a bougé (CV de conservation 0,45 -> 0,46) et les fautes baissent à 19,7 (fourchette 20 à 26).
- Calibration 8 graines x 100 (matchs identiques avant/après) :

| Stat | Avant | Après lot 1 | Fourchette |
|---|---:|---:|---|
| Buts | 2,71 | 2,71 | 2,5 à 3,0 |
| xG | 2,52 | 2,47 | |
| Tirs | 23,18 | 23,21 | 22 à 28 |
| Tirs cadrés | 7,72 | 7,63 | 7 à 10 |
| Corners | 8,58 | 8,50 | 8 à 11 |
| Fautes | 20,83 | 20,63 | 20 à 26 |
| Jaunes | 3,68 | 3,71 | 3 à 5 |
| Penaltys | 0,23 | 0,23 | 0,20 à 0,35 |
| Hors-jeu | 4,37 | 4,49 | 3 à 5 |
| Touches | 48,80 | 48,73 | 35 à 50 |
| Passes | 842,5 | 842,7 | |
| Réussite passes % | 76,89 | 76,92 | 75 à 87 |
| Victoire du favori % | 60,71 | 56,76 | 52 à 62 |
| Possession du favori % | 55,00 | 55,40 | 52 à 62 |

Composite 72,5 -> 74,0 (famille g 71,2 -> 81,7, le reste dans le bruit).

### Essais suivants, tous retirés (mesurés sur la même base, aucun code conservé)
- Poids de la qualité de passe dans l'erreur de passe (écart à 70 multiplié par 1,6 puis par 3, fatigue 0,3 point par point de condition manquant), 150 matchs : écart de réussite haut/bas tiers -1,8 -> +0,9 puis +2,4 points (cible 6), mais passes 841 -> 805, réussite 77,3 % -> 75,6 % et buts 2,89 -> 2,47. La réussite d'une passe tient surtout à l'interception géométrique et à la course du receveur, pas à l'erreur d'exécution : le levier est ailleurs (lot technique à reprendre par la réception).
- Zone morte du point de soutien (2,5 m) : pompage 356 -> 483 par joueur (pire).
- Vitesse visée des déplacements de soutien et de forme à 80 % (400 matchs) : profil de vitesses 56 -> 69 sur 100, famille a 59,3 -> 61,6, mais variété 89,4 -> 80,0 (passes 843 -> 899, séquences plus courtes), composite 74,0 -> 73,0.
- Constat sur les décisions peu logiques : « défenseur statique » (8,0 par match, surtout CD en intention de suivi de coureur à moins de 2 m/s) et « pressing désordonné » (6,4, surtout presseur + couvreur + marquage qui convergent sur un dribbleur qui fonce dans le bloc) sont des heuristiques de l'observateur ; une correction du comportement demande de revoir la vitesse de suivi du coureur (P-contrôleur sans anticipation) et la convergence des marquages, non traité.

### Lot 2 : soutien sans pompage, plafond de trot, porteur laissé aux presseurs (feat/match-naturel-2)
Gardé (`MatchArrival.cs`, 3 changements dans `MatchMovement.cs`) :
- Destination de soutien lissée (constante 0,9 s) ; le lissage retarde l'avancée, jamais le recul (sans cela le hors-jeu monte à 6,0 par match : les soutiens restaient au-delà de la ligne).
- Plafond de vitesse des déplacements de position et de soutien : 3 m/s + 0,25 m/s par mètre de distance à la destination (trot près, course loin) ; les appels, replis, marquages et pressings ne sont pas touchés.
- Vitesse de croisière propre à chaque joueur (plus ou moins 5 %, tempérament tiré de l'identifiant, aucun tirage).
- Seuls le presseur et le couvreur désignés marquent le porteur (`CarrierLeftToPressers`) : « pressing désordonné » 6,6 -> 4,5 par match.
- Mesures (400 matchs, graine 1) : pompage 356 -> 236 par joueur et match, profil de vitesses 35/24/23/14/4 -> 36/29/19/11/4 % (écart 0,23 -> 0,17), famille a 59,4 -> 64,9, composite 72,5 -> 74,2 (même niveau que le lot 1, 74,0 : le gain de la famille a est compensé par une famille d de 61,8 et une variété légèrement plus basse). Le pompage reste loin de la cible (60).
- Calibration 8 x 100 : buts 2,65, tirs 24,93, tirs cadrés 8,01, corners 8,95, fautes 20,18, jaunes 3,53, penaltys 0,22, hors-jeu 4,04, touches 46,36, passes 858,9, réussite 77,8 %, victoire du favori 56,0 %, possession 55,4 % : tout dans les fourchettes.

Essayé et retiré (3 essais maximum par amélioration) :
- Profil d'arrivée sqrt(2 x freinage x distance) avec anticipation de la vitesse de la destination et lissage 0,25 s sur tous les déplacements : pompage 356 -> 411 (pire), profil de vitesses 0,26 (pire).
- Plafond de trot seul (3,5 puis 3 m/s) : pompage 315 puis 273 ; avec lissage 0,5 s puis 0,9 s : 197 puis 153 mais les mêmes lissages appliqués aux appels et à la défense font tomber les buts à 2,02 à 2,45 et augmentent les décisions peu logiques (famille e 40,9) : restreint au soutien.
- Portée de réception selon le contrôle de balle du receveur (pente 0,12 et 0,25) et perte de qualité de passe par fatigue (0,3 point par point de condition) : écart de réussite selon la qualité du passeur -0,4 et -1,4 points (cible 6), composite 74,0 et 74,3 : aucun effet mesurable, retiré.
- Non traités : technique (premier toucher, dribbles, une touche), gardien et arbitre, « défenseur statique qui perd son coureur » (8,3 par match).

Film CI avant/apres (film/mn2-avant-start300 sur main, film/mn2-apres-start300 sur le lot 2, planches lues) : jeu lisible dans les deux, pas de saut ni de pose cassée visibles. Les deux films ne montrent pas la même séquence (la trajectoire du match diverge dès les premières secondes), donc les métriques ne se comparent qu'à titre indicatif : à-coup de trajectoire moyen 37,4 -> 38,1 m/s3 (p95 122,8 -> 120,8, max 854 -> 645), rotation moyenne 51 -> 62 degrés/s, glissement du pied posé moyen 0,12 -> 0,15 m/s (p95 0,67 -> 1,16 avec un mélange d'actions différent). Verdict : non dégradé, pas de gain visible à cette échelle.

### Lot 3 : suivi du coureur par le défenseur (essai retiré, doc seule)
Anticipation de la vitesse du coureur suivi (`desired += vitesse du coureur x k`, coureur le plus proche à moins de 9 m, plafonnée à la vitesse max du défenseur), 3 essais, 8 x 100 matchs :

| k | défenseur statique | composite | buts | fautes | victoire du favori % | verdict |
|---|---:|---:|---:|---:|---:|---|
| 0 (lot 2) | 8,28 | 74,2 | 2,65 | 20,18 | 56,0 | référence |
| 1,5 | 6,85 | 75,5 | 3,00 | 19,49 | 64,3 | fautes et favori hors fourchette |
| 0,6 | 7,70 | 75,0 | 2,85 | 19,99 | 60,1 | fautes à 19,99 (fourchette 20 à 26) |
| 0,4 | 8,06 | 74,7 | 2,76 | 20,14 | 63,1 | favori hors fourchette (bruit de 3 points sur ce sous-ensemble) |

Gain de composite de 0,5 à 1,3 point (bruit), baisse des fautes dès que le gain existe : retiré.

### Lot 4 : loi de déplacement par enjeu, rôles tenus (feat/moteur-fluide, 2027-01-01)
Demande : « le game engine est robotique », livrer une correction de la loi de commande (diagnostic : `docs/MATCH_REEL.md`, lot 4).

Gardé :
- `Core/MatchMotion.cs` : l'accélération d'un joueur libre dépend de l'enjeu. Sans enjeu (ballon et point de chute de la passe à plus de 14 m) : 2,4 m/s² et arrivée à l'allure qui permet de freiner à 2,5 m/s². Enjeu entier (moins de 6 m, ou sa zone de but quand le ballon y est) : plafond de 2,9 m/s² pour le marquage, la forme, le soutien, le repli, les appels, le couvreur et le porteur. Presseur, temporisateur, receveur, ballon libre, centre à couper, suivi d'un coureur, gardien, retour de hors-jeu, évitement d'un corps et défenseurs à moins de 15 m du ballon dans leurs 30 derniers mètres gardent l'accélération entière.
- Porteur : il ne freine plus à l'approche de son point de conduite (allure tenue, au moins 3 m/s) : part des pas du porteur lancé qui freinent à plus de 3 m/s² 28 % -> 0,2 % (match du test `MatchMotionTests`).
- `Core/MatchCommitment.cs` : le presseur, le couvreur, l'adversaire marqué et le coureur suivi sont gardés tant qu'un autre candidat n'est pas nettement mieux placé (2 m, 1 m, 2,5 m, 1,2 s).
- Freinage du tacle debout 20 -> 15 m/s², sans la majoration de 25 % du demi-tour (le test « un sprinteur s'arrête avant la fin du retrait » impose au moins 14,6).
- Recalibrage : écart latéral minimal d'un tir cadré 1,4 -> 1,2 m (`ShotSpreadBase`), part des duels de pression sifflés 0,27 -> 0,31 et cartons sur ces fautes 0,10 -> 0,15, prime des centres 2,5 -> 3,2.

Mesures avant -> après (24 matchs, graine 1, mêmes affiches ; `--pace-by`, `--natural`, `--trajectory`) :

| Mesure | Avant | Après | Réel ou cible |
|---|---:|---:|---|
| pas à plus de 3 m/s² (joueurs de champ) | 15,2 % | 7,3 % | 1,6 % (réel) |
| dont marquage (part de ses pas) | 41,1 % | 6,5 % | |
| dont couverture | 47,8 % | 16,0 % | |
| dont porteur | 57,9 % | 12,2 % | |
| pompage de vitesse par joueur et match | 37,2 | 14,1 | <= 60 |
| changements d'avis par match (retour à l'intention quittée depuis moins de 1,5 s) | 3 289 | 2 300 | |
| sauts de destination de plus de 3 m en un pas, par match | 25 885 | 23 510 | |
| sauts de vitesse au tacle (plus de 16 m/s²) par match | 75,9 | 1,9 | |
| sauts de vitesse au contrôle par match | 25,5 | 15,2 | |
| décisions peu logiques par match | 15,3 | 15,1 | <= 4 |
| distance par joueur de champ | 8,09 km | 7,73 km | 9 à 12 |
| score naturel composite | 74,6 | 76,1 | |

Audit d'affichage d'un match entier, même affiche et même graine (`films/audit-m6-base` contre `films/audit-fluide-apres`, ce dernier avant le freinage du tacle) : variations de vitesse affichées par joueur 49 -> 17, à-coups articulaires en transition 641 -> 589, joueur lent deux pieds en l'air 152 -> 129, joueur téléporté à l'écran 15 -> 8.

Calibration 4 graines x 200 matchs (mêmes affiches) :

| Stat | Avant | Après | Fourchette |
|---|---:|---:|---|
| Buts | 2,75 | 2,69 | 2,5 à 3,0 |
| xG | 2,68 | 2,95 | |
| Tirs | 23,32 | 24,81 | 22 à 28 |
| Tirs cadrés | 7,81 | 8,54 | 7 à 10 |
| Corners | 8,65 | 8,95 | 8 à 11 |
| Fautes | 22,52 | 21,43 | 20 à 26 |
| Jaunes | 3,55 | 3,63 | 3 à 5 |
| Penaltys | 0,26 | 0,27 | 0,20 à 0,35 |
| Hors-jeu | 3,67 | 3,19 | 3 à 5 |
| Touches | 41,52 | 43,84 | 35 à 50 |
| Passes | 975,1 | 954,6 | < 1 000 |
| Réussite passes % | 79,94 | 80,26 | 75 à 87 |
| Victoire du favori % (398 matchs) | 55,0 | 55,8 | 52 à 62 |
| Possession du favori % | 54,1 | 54,0 | 52 à 62 |

Les occasions sont un peu meilleures (xG 2,68 -> 2,95, défenseurs moins vifs) ; les buts sont tenus par le placement des tirs, pas par la défense : buts / xG 1,03 -> 0,91. Une moyenne sur 200 matchs bouge de 0,2 but entre deux builds presque identiques (les matchs divergent) : juger sur 4 graines.

Essayé et retiré (mesuré, aucun code conservé) :
- Freinage progressif sur tous les déplacements (allure d'arrivée sqrt(2 x 3 x distance)) : 15,0 -> 14,1 % seulement, buts 1,87, tirs 18,6, passes 1 062. Gardé seulement sans enjeu.
- Réponse du premier ordre (0,45 s) sur les petites corrections : touches 29, passes 1 128, réussite 83 %.
- Urgence selon l'écart de vitesse à combler : 9,2 à 7,4 % mais buts 3,25 à 3,59, passes 1 150, touches 27.
- Anticipation (vitesse de la destination ajoutée à celle du joueur, marquage, suivi, couverture) : aucun effet sur les accélérations, hors-jeu 2,4 à 2,6 (les défenseurs suivent les coureurs au lieu de les laisser hors-jeu).
- Cible tenue (destination rejointe à 12 ou 8 m/s au lieu de sauter) : 8,6 -> 8,3 %, hors-jeu 4,7 à 5,8.
- Inertie de virage (accélération latérale plafonnée à 4,5 m/s² au-dessus de 3 m/s) : aucun effet mesuré (virages instantanés déjà à 0,01 %).
- Plafond à 2,9 m/s² pour le presseur : 3,9 % mais buts 3,98, tirs 31, fautes 16,9. Le presseur reste vif.
- Suivi du coureur plafonné : « défenseur statique » 5,2 -> 7,6 par match. Il reste vif (34 % de ses pas à plus de 3 m/s²).
- Hystérésis du démarquage (« show-for-pass »), portée du troisième presseur 8 -> 11 m, avance du marquage 2,5 -> 4 m : changements d'avis et décisions peu logiques inchangés (bruit).
- Freinage du tacle à 12 m/s² : sauts 69 -> 2 mais un sprinteur ne s'arrête plus avant la fin du retrait (test existant) ; 15 m/s² seul : 62 sauts (la majoration du demi-tour le portait à 18,75).

Restent : pressing, réception, ballon libre et suivi du coureur à pleine accélération (34 à 55 % de leurs pas à plus de 3 m/s²) ; destinations recalculées sans mémoire (23 500 sauts par match) ; décisions peu logiques inchangées ; receveur qui s'arrête pour contrôler puis passe à l'arrêt (geste de frappe joué sur place) ; glissade 31 sauts de vitesse par match.

### Lot 5 : passe dans la foulée (feat/anim-fluide, 2027-01-02)
Constat (`tools/Calibration -- --stride 24 1`, nouveau) : pendant tout geste de frappe la destination du joueur était sa propre position. Un passeur lancé (plus de 2 m/s au début du geste) tombait sous 1 m/s pendant le geste dans 78,6 % des cas et repartait ensuite.
Gardé (`MatchMovement.StrideDelivery`) : pour une passe au sol (passe, passe en profondeur, passe en retrait) d'un joueur de champ lancé, en jeu, il garde son cap pendant le geste à son allure ramenée au trot (3,4 m/s au plus, sans accélérer). Centres, longues balles, tirs, coups de pied arrêtés et joueurs lents : inchangés. Affichage : la passe dans la foulée (« Pass Jog ») sert alors à toute allure.

| Mesure (24 matchs, graine 1, mêmes affiches) | Avant | Après |
|---|---:|---:|
| passes au sol par match, dont passeur lancé | 789, dont 124 | 773, dont 140 |
| passeur lancé qui s'arrête pendant le geste | 78,6 % | 0,2 % |
| allure du passeur lancé : début du geste / fin / 1 s après le début (m/s) | 3,14 / 0,48 / 1,00 | 3,13 / 2,75 / 2,52 |
| contrôles du pied lancés qui s'arrêtent pendant le geste | 13,9 % | 13,6 % |

Calibration, mêmes affiches (4 graines x 200 comme demandé, puis 8 graines x 200 parce que la victoire du favori sortait de la fourchette sur 4) :

| Stat | Avant (4) | Après (4) | Avant (8) | Après (8) | Fourchette |
|---|---:|---:|---:|---:|---|
| Buts | 2,69 | 2,64 | 2,71 | 2,70 | 2,5 à 3,0 |
| xG | 2,95 | 2,89 | 2,94 | 2,94 | |
| Tirs | 24,81 | 24,43 | 24,65 | 24,52 | 22 à 28 |
| Tirs cadrés | 8,54 | 8,51 | 8,48 | 8,55 | 7 à 10 |
| Corners | 8,95 | 9,21 | 9,10 | 9,12 | 8 à 11 |
| Fautes | 21,43 | 21,55 | 21,40 | 21,54 | 20 à 26 |
| Jaunes | 3,63 | 3,54 | 3,63 | 3,57 | 3 à 5 |
| Penaltys | 0,27 | 0,25 | 0,26 | 0,27 | 0,20 à 0,35 |
| Hors-jeu | 3,19 | 3,23 | 3,12 | 3,14 | 3 à 5 |
| Touches | 43,84 | 43,81 | 43,79 | 43,65 | 35 à 50 |
| Passes | 954,6 | 951,3 | 954,4 | 954,3 | < 1 000 |
| Réussite passes % | 80,26 | 80,15 | 80,23 | 80,23 | 75 à 87 |
| Victoire du favori % | 55,8 (222/398) | 50,8 (202/398) | 56,0 (449/802) | 53,5 (429/802) | 52 à 62 |
| Possession du favori % | 53,96 | 54,03 | 53,96 | 53,85 | 52 à 62 |

Sur 4 graines la victoire du favori est à 50,8 %, sous la fourchette ; sur 8 graines elle est à 53,5 %, dedans. L'écart avec la base (2,5 points sur 802 matchs) est de l'ordre de l'erreur d'échantillonnage (environ 2,5 points) : ni confirmé ni écarté. Le reste ne bouge pas.
Non traité : 84 % des passes au sol partent d'un joueur déjà sous 2 m/s (le receveur attend le ballon à l'arrêt, puis joue en une ou deux touches) ; la règle ne change que les 16 % de passeurs lancés. Le contrôle lui-même n'est pas touché (13,9 % d'arrêts pendant le geste, mais l'allure retombe à 1,7 m/s une seconde après : préparation de la passe). Faire courir le receveur vers le ballon et le laisser jouer en mouvement touche au choix de la destination de réception et à la préparation de frappe : non tenté.

