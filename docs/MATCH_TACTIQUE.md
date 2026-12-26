# Cohérence tactique et choix d'IA en match

Mesure sans film : `dotnet run -c Release -- --shape 400 1 titre [formation]` (dans `tools/Calibration`), observateur passif `ShapeAudit.cs`. Positions en mètres depuis la ligne de but de l'équipe.

## Diagnostic avant (main, 400 matchs, graine 1)

Ce qui tient : bloc plus haut et plus large avec le ballon (ligne défensive 41,2 m, largeur 49,6 m) que sans (24,6 m, 41,2 m) ; 9,5 m d'écart moyen au poste de base ; 1,8 % de tirs de plus de 25 m ; à niveau égal (même équipe, après 60 min contre ses 60 premières minutes), l'équipe menée monte et celle qui mène recule.

Incohérences classées par visibilité :

1. Variations de vitesse : 236 demi-cycles de 3 m/s ou plus par joueur et match (cible 60).
2. Défenseur à l'arrêt qui laisse partir son coureur : 8,1 par match.
3. Pressing désordonné (3 presseurs ou plus) : 4,3 à 4,9 par match ; à l'inverse aucun presseur à moins de 12 m pendant 18 % du temps.
4. Adaptation au score très faible : -0,5 m de ligne défensive quand l'équipe mène, +0,9 m quand elle est menée.
5. Touches : 1,1 partenaire à moins de 25 m.
6. Repli : 61 % des joueurs de champ derrière le ballon 3 s après la perte, et pas davantage à 6 s.

Ne pas lire « ligne 33,8 m quand l'équipe mène contre 32,3 m quand elle est menée » comme une adaptation inversée : les meneurs sont en moyenne les équipes les plus fortes.

## Lot 1 : course lue dès son départ, allure de soutien tenue

- Un coureur en intention `run-behind` est suivi dès 0,8 m/s vers le but (au lieu de 3,5 m/s).
- Soutien et forme : montée en allure et freinage limités à 1,5 m/s² sous 25 m de la destination.
- Fautes compensées : faute tactique 0,6 -> 0,7 par seconde, part des duels de pression sifflés 0,18 -> 0,19.

| Mesure | Avant | Après |
|---|---:|---:|
| Variations de vitesse par joueur et match | 236 | 147 |
| Défenseur statique par match | 8,1 | 5,6 |
| Pressing désordonné par match | 4,9 | 4,4 |
| Score naturel composite (bruit ±1) | 73,9 | 75,4 |
| Passes en arrière | 33,9 % | 32,3 % |
| Tirs de plus de 25 m | 1,8 % | 1,3 % |

Calibration 8x100 après : buts 2,91, tirs 25,2, cadrés 8,3, corners 9,8, fautes 20,2, jaunes 3,6, penalties 0,28, hors-jeu 3,7, touches 44, passes 878, réussite 78,8 %, victoire du favori 58,8 %, possession 56,0 %.

Essais retirés :
- Seuil de course abaissé à 1 m/s pour tous les attaquants : victoire du favori 66,5 %, fautes 19,25.
- Allure tenue aussi en marquage et repli : variations 59 par joueur (cible atteinte) mais buts 3,29, corners 11,1, favori 63 %. La cible de 60 n'est pas atteignable ainsi sans sortir des plages.

## Lot 2 : troisième homme au pressing, coach IA plus réactif au score

- Quand deux partenaires (presseur, couvreur) sont à moins de 8 m du porteur, un troisième ne se rapproche plus de lui.
- Coach IA : ligne +0,22 quand il est mené, -0,14 quand il mène (avant +0,12 / -0,08), à proportion du temps écoulé.

| Mesure | Lot 1 | Lot 2 |
|---|---:|---:|
| Pressing désordonné par match | 4,4 | 1,4 |
| Ligne défensive après 60 min, équipe menée (même équipe) | +0,8 m | +1,3 m |
| Ligne défensive après 60 min, équipe qui mène | -0,4 m | -0,8 m |

Calibration 8x100 après : buts 2,83, tirs 25,3, corners 9,8, fautes 20,1, hors-jeu 3,65, victoire du favori 60,1 %, possession 56,1 %, passes 880.

Reste : variations de vitesse (147, cible 60), aucun presseur à moins de 12 m pendant 19 % du temps, touches (1,2 partenaire à moins de 25 m), glissement des pieds (couche d'animation).

## Lot 3 : soutien sur les touches

- Trois partenaires se proposent (en retrait, le long de la ligne, à l'intérieur), deux adversaires marquent les deux premières solutions.

Partenaires à moins de 25 m : 1,2 -> 3,0 (démarqués : 1,2 -> 1,0). Calibration 8x100 : buts 2,90, tirs 24,9, corners 9,1, fautes 20,5, hors-jeu 3,67, victoire du favori 61,6 %, possession 56,3 %, passes 882.

Pressing : « aucun presseur à moins de 12 m » (18 à 19 % du temps) n'est pas corrigé à dessein. Dans le dernier tiers adverse ce n'est que 4,8 % : le reste est la relance adverse face à un bloc qui n'a pas déclenché son pressing (réglage tactique).

## Lot 4 : reprises de jeu, et variations de vitesse (non atteint)

Reprises (`MatchRestartPosture.cs`, mesures dans `QA_MATCH_COMPLET.md`) :
- Tireur tourne vers sa cible : affichage seulement, la simulation est identique.
- Places ecartees d'au moins 1,2 m (`RestartSpreadEnabled`) : change la simulation, livre coupe.

Calibration des places ecartees, 32 graines x 100 matchs (main entre parentheses) : buts 2,92 (2,90), tirs 24,8 (24,9), corners 9,2 (9,1), fautes 20,6 (20,5), hors-jeu 3,76 (3,7), penalties 0,25 (0,27), touches 44,4 (44,6), passes 885 (883), possession du favori 56,0 % (56,0). Victoire du favori : 62,8 % +- 2,3 (61,4 % +- 2,4), au-dessus de la plage de 52 a 62. L'ecart avec main n'est pas etabli statistiquement ; dans le doute le reglage reste coupe.

A savoir : sur 8 x 100 matchs, la victoire du favori porte sur environ 400 matchs, soit +- 4,7 points. Ce protocole ne peut pas departager deux versions a 1 ou 2 points pres.

Variations de vitesse (cible 60) : trois approches differentes, toutes retirees. Avec `--trajectory` la base est de 170 par joueur et match.
1. Suivi a inertie cote affichage (acceleration bornee) : 270 a 360, le rattrapage cree plus de variations qu'il n'en retire. Un premier reglage semblait donner 87 a 113, mais il remettait le joueur a sa place par un saut de 4 m, vu par l'audit d'affichage.
2. Filtre a retard constant cote affichage : 140 avec 1,7 m d'ecart entre joueur affiche et joueur simule (p95), 111 avec 2,5 m.
3. Freinage retenu pour toutes les intentions, sans limiter la montee en allure : 156.
Impossible par l'affichage : lisser ces variations demande plus de 2 m d'ecart avec la simulation, et 54 sur 170 ont lieu a moins de 14 m du ballon, ou l'ecart doit etre nul.

## Lot 5 : les joueurs ne se percutent plus loin du ballon

Constat (`--trajectory 60 1`, main) : 980 sauts de vitesse par match (plus de 1,6 m/s en 0,1 s). 843 sont des chocs entre joueurs, dont 716 à plus de 2 m du ballon : marqueur lancé sur son attaquant, courses croisées, replis. La résolution des contacts annulait la vitesse de rapprochement en un pas, et un joueur arrêté était poussé sans vitesse.

Règle (`MatchBodyAvoidance.cs`) : en jeu, un joueur de champ sans ballon regarde les corps à moins de 3,5 m sur sa route. Il freine à temps pour s'arrêter à 0,81 m du corps qui occupe sa destination, ou le contourne si sa destination est plus loin (75 % de la vitesse freinée passe sur le côté). Pas d'évitement pour les duels pour le ballon (porteur, réception, ballon libre, centre, tacle) ni pendant les arrêts de jeu.

| Mesure (60 matchs, graine 1) | Avant | Après |
|---|---:|---:|
| Chocs entre joueurs par match | 843 | 274 |
| dont à plus de 2 m du ballon | 716 | 165 |
| Sauts de vitesse par match | 980 | 402 |
| Variations de vitesse par joueur et match | 171 | 167 |

Les sauts restants sont des gestes (tacle 75, tacle glissé 38, contrôle 31) et des duels pour le ballon.

Calibration (main entre parenthèses) :
- 8x100 : buts 2,97 (2,90), tirs 25,07 (24,90), cadrés 8,52 (8,36), corners 9,28 (9,13), fautes 20,39 (20,52), jaunes 3,65 (3,43), penalties 0,29 (0,29), hors-jeu 3,88 (3,67), touches 44,4 (44,5), passes 881 (882), réussite 78,5 % (78,6), possession du favori 56,3 % (56,2). Victoire du favori 62,2 % (61,6), plage 52 à 62.
- 16x100 : buts 3,00 (2,90), victoire du favori 63,9 % (61,6).

Non résolu : la victoire du favori sort de la plage. Trois réglages de la part reportée sur le côté, aucun dans toutes les plages :
- 1 : buts 3,06 sur 8x100 (favori 58,5 %) ;
- 0,5 : favori 62,5 % sur 8x100 et 65,4 % sur 16x100 (buts 2,93) ;
- 0,75 (retenu dans le code) : ci-dessus.
Lecture probable : sans les chocs, qui ralentissaient tout le monde au hasard, la vitesse et l'accélération des meilleurs joueurs pèsent davantage.

Essais retirés :
- Évitement pendant les arrêts de jeu : un tireur freiné devant un corps arrêté sur sa place bloquait la reprise (passes 806 par match, écart-type doublé).
- Joueur immobile qui s'écarte d'un corps qui arrive : les joueurs du mur bougeaient après la frappe.
