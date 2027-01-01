# Match reel : le moteur compare a des donnees de suivi

Demande : s'inspirer de vrais matchs entiers. Ce document compare le moteur a des positions reelles des 22 joueurs et du ballon, avec les memes mesures des deux cotes, et sert de reference avant / apres pour les lots qui touchent le mouvement et les decisions.

## Source reelle
- Metrica Sports, `sample-data` (https://github.com/metrica-sports/sample-data) : matchs 1 et 2, suivi a 25 Hz et evenements, anonymises (equipes et competition inconnues). Le depot ne porte pas de licence ; son README demande un usage responsable et la mention de la source pour tout usage public. Les fichiers ne sont pas copies ici : seuls des chiffres agreges en sont tires.
- SkillCorner `opendata` existe aussi (suivi tire de la retransmission, sans evenements, joueurs hors champ extrapoles) : non utilise, moins fiable pour des vitesses et des accelerations.
- Limites : deux matchs d'un meme fournisseur, positions deja filtrees par lui. Les ecarts de un a deux points ne veulent rien dire ; les ecarts d'un facteur 2 ou plus, si.

## Outil
```
git clone --depth 1 https://github.com/metrica-sports/sample-data   # a cote du depot, jamais dedans
cd tools/Calibration && dotnet run -c Release -- --track 4 1 /tmp/suivi-main
python3 tools/RealCompare/compare.py --real sample-data/data --engine /tmp/suivi-main
```
- `--track n graine dossier` : positions des 22 joueurs et du ballon de n matchs entiers (memes affiches que la calibration), un fichier par match. Observateur passif.
- `--pace-by n graine` : part du temps, vitesse et part des accelerations fortes par intention du joueur. `--pace graine acteur debut duree` : trace d'un joueur.
- `compare.py` ramene les deux sources a 5 Hz (moyenne de position par fenetre de 0,2 s), terrain 105 x 68 m, jeu en cours seulement. Possession : camp du dernier joueur a moins de 1,5 m du ballon.

## Mesures (main, 702572e4)
| Mesure | Reel (2 matchs) | Reel match 1 | Reel match 2 | Moteur, main (4 matchs) |
|---|---:|---:|---:|---:|
| jeu en cours (min) | 57.17 | 58.85 | 55.50 | 49.34 |
| vitesse, part du temps marche <2 m/s (%) | 50.82 | 51.37 | 50.27 | 37.36 |
| vitesse, part du temps trot 2-4 m/s (%) | 36.71 | 35.62 | 37.80 | 31.44 |
| vitesse, part du temps course 4-5,5 m/s (%) | 9.23 | 9.53 | 8.94 | 16.60 |
| vitesse, part du temps rapide 5,5-7 m/s (%) | 2.61 | 2.73 | 2.50 | 10.73 |
| vitesse, part du temps sprint >7 m/s (%) | 0.62 | 0.75 | 0.49 | 3.88 |
| vitesse moyenne joueur de champ (m/s) | 2.29 | 2.28 | 2.30 | 3.06 |
| vitesse p95 (m/s) | 5.03 | 5.11 | 4.96 | 6.75 |
| vitesse max p99,9 (m/s) | 8.09 | 8.19 | 7.99 | 7.94 |
| distance par joueur de champ sur 90 min (km) | 9.85 | 9.86 | 9.85 | 10.77 |
| acceleration p95 (m/s2) | 1.66 | 1.62 | 1.69 | 5.82 |
| acceleration p99 (m/s2) | 2.75 | 2.71 | 2.80 | 7.11 |
| freinage p95 (m/s2) | 1.65 | 1.63 | 1.67 | 6.16 |
| freinage p99 (m/s2) | 2.91 | 2.87 | 2.94 | 8.01 |
| part du temps a plus de 3 m/s2, acceleration ou freinage (%) | 1.59 | 1.50 | 1.68 | 26.63 |
| changements d allure >= 3 m/s en < 2,5 s, par joueur et 90 min de jeu en cours | 100.49 | 93.76 | 107.21 | 1364.08 |
| possession d equipe : duree mediane (s) | 2.00 | 2.20 | 1.80 | 3.05 |
| possession d equipe : duree moyenne (s) | 4.83 | 5.15 | 4.51 | 5.96 |
| possession d equipe : p90 (s) | 12.50 | 13.20 | 11.80 | 15.81 |
| possessions d equipe par 10 min de jeu | 125.66 | 117.25 | 134.06 | 101.89 |
| ballon au pied d un joueur : duree mediane (s) | 1.40 | 1.40 | 1.40 | 1.80 |
| ballon au pied : p90 (s) | 3.80 | 4.20 | 3.40 | 4.20 |
| sans ballon : longueur du bloc (m) | 30.84 | 31.60 | 30.07 | 38.60 |
| sans ballon : largeur du bloc (m) | 37.84 | 38.62 | 37.05 | 41.55 |
| sans ballon : ecart defense-milieu (m) | 12.47 | 12.75 | 12.18 | 16.56 |
| sans ballon : ecart milieu-attaque (m) | 13.24 | 13.77 | 12.70 | 17.98 |
| sans ballon : hauteur de la ligne de 4 (m du but) | 35.79 | 36.73 | 34.86 | 26.65 |
| avec ballon : longueur du bloc (m) | 33.70 | 33.73 | 33.67 | 44.57 |
| avec ballon : largeur du bloc (m) | 46.40 | 46.65 | 46.15 | 48.93 |
| avec ballon : ecart defense-milieu (m) | 15.16 | 15.42 | 14.89 | 21.52 |
| avec ballon : ecart milieu-attaque (m) | 11.43 | 11.59 | 11.28 | 14.77 |
| avec ballon : hauteur de la ligne de 4 (m du but) | 40.89 | 39.80 | 41.98 | 37.81 |
| courses sans ballon > 5,5 m/s d au moins 1 s, par coequipier et 10 min de possession | 5.77 | 6.38 | 5.16 | 19.43 |
| dont sprints > 7 m/s | 1.81 | 2.28 | 1.35 | 10.75 |
| equipe avec ballon : vitesse moyenne (m/s) | 2.23 | 2.23 | 2.24 | 2.72 |
| equipe avec ballon : part a l arret < 0,6 m/s (%) | 7.79 | 9.18 | 6.40 | 10.08 |
| equipe sans ballon : vitesse moyenne (m/s) | 2.35 | 2.34 | 2.36 | 3.41 |
| equipe sans ballon : part a l arret < 0,6 m/s (%) | 7.58 | 9.00 | 6.15 | 6.64 |
| pressing : adversaire le plus proche du porteur, mediane (m) | 5.05 | 5.33 | 4.78 | 2.02 |
| pressing : porteur avec un adversaire a moins de 2 m (%) | 16.43 | 14.92 | 17.93 | 49.74 |
| pressing : adversaires a moins de 5 m du porteur | 0.64 | 0.58 | 0.70 | 1.15 |
| pressing : adversaires a moins de 10 m du porteur | 1.67 | 1.58 | 1.76 | 1.80 |
| passes reussies par 10 min de jeu | 154.22 | 135.10 | 173.34 | 130.85 |
| passes reussies (%) (ratees : pertes sur passe) | 81.23 | 78.33 | 84.12 | 78.35 |
| passe : longueur mediane (m) | 13.74 | 14.18 | 13.30 | 19.78 |
| passes courtes < 10 m (%) | 26.67 | 24.03 | 29.31 | 6.77 |
| passes moyennes 10-25 m (%) | 59.64 | 60.13 | 59.15 | 73.99 |
| passes longues > 25 m (%) | 13.69 | 15.85 | 11.54 | 19.24 |
| passes vers l avant, moins de 45 deg (%) | 22.10 | 22.89 | 21.31 | 26.84 |
| passes laterales 45-135 deg (%) | 58.80 | 58.24 | 59.36 | 58.88 |
| passes en retrait (%) | 19.10 | 18.87 | 19.33 | 14.28 |
| passe : vitesse moyenne du ballon, mediane (m/s) | 11.69 | 11.91 | 11.46 | 16.37 |
| reception -> passe suivante : mediane (s) | 1.20 | 1.20 | 1.20 | 1.75 |
| reception -> passe : p25 (s) | 0.50 | 0.60 | 0.40 | 0.80 |
| reception -> passe : p75 (s) | 2.30 | 2.40 | 2.20 | 2.50 |
| passes en une touche, moins de 0,6 s (%) | 25.60 | 22.64 | 28.57 | 1.11 |
| conservation de plus de 4 s avant la passe (%) | 7.56 | 8.95 | 6.16 | 11.99 |

## Lecture : les plus gros ecarts
1. Accelerations. Un joueur reel passe 1,6 % du temps de jeu a plus de 3 m/s2 ; celui du moteur 27 %. Changements d'allure d'au moins 3 m/s en moins de 2,5 s : 100 par joueur et match en reel, 1 364 dans le moteur. C'est la cause mesuree du mouvement « robotique » : tout changement d'allure se fait a l'acceleration maximale du joueur (3 a 8,5 m/s2), meme un replacement a 30 m du ballon.
2. Allures. Le moteur court trop : 14,6 % du temps au-dessus de 5,5 m/s contre 3,2 % ; marche 37 % contre 51 %.
3. Pressing. L'adversaire le plus proche du porteur est a 2,0 m en mediane contre 5,1 m ; le porteur a un adversaire a moins de 2 m la moitie du temps (16 % en reel).
4. Passes. Trop peu de passes courtes (7 % sous 10 m contre 27 %), presque aucune passe en une touche (1 % contre 26 %), ballon trop rapide (16,4 m/s de moyenne sur la passe contre 11,7), delai reception-passe plus long (1,75 s contre 1,2 s).
5. Bloc. Equipe sans ballon trop etiree (38,6 m contre 30,8 m) et ligne de quatre trop basse (26,7 m du but contre 35,8 m).
6. Proche du reel : distance parcourue, vitesse maximale, largeur avec ballon, part des passes laterales, reussite des passes, duree des possessions.

## Essais sans suite
- Lissage a l'affichage (ressort amorti sur la position affichee, exact pres du ballon), prototype sur les memes fichiers : avec avance de vitesse, accelerations et changements d'allure augmentent (1 364 -> 1 510) ; sans avance, l'ecart entre joueur affiche et joueur simule atteint 4,4 m au 95e centile. Le defaut doit etre corrige dans la simulation.

## Lot 1 : acceleration par role et vitesse de passe (feat/anim-allure)
Cause : `MoveActor` appliquait a tout changement d'allure l'acceleration maximale du joueur (3 a 8,5 m/s2), et les passes au sol allaient 1,4 fois plus vite qu'en reel. Les deux exces se compensaient dans la calibration ; ils sont reduits ensemble.
- `Core/MatchPace.cs` : part de l'acceleration selon ce que fait le joueur (deplacement ordinaire 0,6 ; receveur 0,78 ; pressing, couverture, poursuite 0,75 ; defense de sa zone de but 0,9 ; entiere pour le gardien, le ballon libre, le centre a couper, le retour d'un hors-jeu et l'evitement d'un corps), puis retenue supplementaire loin du ballon pour un replacement (0,35 avec ballon, 0,55 sans, de 8 a 16 m du ballon).
- Passes au sol a 85 % de leur vitesse (`PassSpeedScale`). Reequilibrage : part des duels de pression siffles 0,19 -> 0,26, fautes tactiques 0,7 -> 1 par seconde, prime de centre 1,5 -> 2,5 (les centres baissaient de 10 %, et les corners avec).
- Correctif trouve en route : une tete reprise sur la ligne de but donnait une cible de tir a l'infini et un ballon NaN (`ShotLineMargin`).

| Mesure | Reel | Avant (main) | Apres |
|---|---:|---:|---:|
| part du temps a plus de 3 m/s2, acceleration ou freinage (%) | 1.59 | 26.63 | 13.87 |
| acceleration p95 (m/s2) | 1.66 | 5.82 | 3.49 |
| acceleration p99 (m/s2) | 2.75 | 7.11 | 5.20 |
| freinage p95 (m/s2) | 1.65 | 6.16 | 3.67 |
| freinage p99 (m/s2) | 2.91 | 8.01 | 5.71 |
| changements d allure >= 3 m/s en < 2,5 s, par joueur et 90 min de jeu en cours | 100.49 | 1364.08 | 716.02 |
| vitesse, part du temps marche <2 m/s (%) | 50.82 | 37.36 | 36.44 |
| vitesse, part du temps trot 2-4 m/s (%) | 36.71 | 31.44 | 35.22 |
| vitesse, part du temps course 4-5,5 m/s (%) | 9.23 | 16.60 | 18.11 |
| vitesse, part du temps rapide 5,5-7 m/s (%) | 2.61 | 10.73 | 8.53 |
| vitesse, part du temps sprint >7 m/s (%) | 0.62 | 3.88 | 1.71 |
| vitesse moyenne joueur de champ (m/s) | 2.29 | 3.06 | 2.94 |
| distance par joueur de champ sur 90 min (km) | 9.85 | 10.77 | 10.72 |
| courses sans ballon > 5,5 m/s d au moins 1 s, par coequipier et 10 min de possession | 5.77 | 19.43 | 15.73 |
| dont sprints > 7 m/s | 1.81 | 10.75 | 6.58 |
| passe : vitesse moyenne du ballon, mediane (m/s) | 11.69 | 16.37 | 14.26 |
| reception -> passe suivante : mediane (s) | 1.20 | 1.75 | 1.65 |
| passes en une touche, moins de 0,6 s (%) | 25.60 | 1.11 | 2.20 |
| passes courtes < 10 m (%) | 26.67 | 6.77 | 7.24 |
| passes reussies (%) (ratees : pertes sur passe) | 81.23 | 78.35 | 73.73 |
| pressing : adversaire le plus proche du porteur, mediane (m) | 5.05 | 2.02 | 2.08 |
| pressing : porteur avec un adversaire a moins de 2 m (%) | 16.43 | 49.74 | 48.34 |
| sans ballon : longueur du bloc (m) | 30.84 | 38.60 | 38.84 |
| sans ballon : hauteur de la ligne de 4 (m du but) | 35.79 | 26.65 | 28.19 |
| possession d equipe : duree moyenne (s) | 4.83 | 5.96 | 5.37 |

Memes 4 matchs (graine 1) avant et apres. Autres mesures :
| Mesure | Avant | Apres | Cible |
|---|---:|---:|---|
| Variations de vitesse par joueur et match (`--trajectory 60 1`) | 167 | 36 | 60 |
| Pompage de vitesse (`--natural 40 1`) | 143 | 33 | 60 |
| Part des pas a plus de 3 m/s2 (`--pace-by 8 1`, 10 Hz) | 28,2 % | 14,8 % | reel 1,6 % |
| Score naturel composite | 76,9 | 78,9 | |
| Chocs entre joueurs par match (`--trajectory`) | 272 | 345 | |

Calibration 8 graines x 100 (memes affiches) :
| Stat | Avant (main) | Apres | Fourchette |
|---|---:|---:|---|
| Buts | 2,92 | 2,79 | 2,5 a 3,0 |
| Tirs | 25,06 | 25,89 | 22 a 28 |
| Tirs cadres | 8,49 | 9,11 | 7 a 10 |
| Corners | 9,60 | 8,75 | 8 a 11 |
| Fautes | 20,63 | 21,15 | 20 a 26 |
| Jaunes | 3,64 | 3,24 | 3 a 5 |
| Penaltys | 0,24 | 0,24 | 0,20 a 0,35 |
| Hors-jeu | 3,91 | 4,50 | 3 a 5 |
| Touches | 42,79 | 44,13 | 35 a 50 |
| Passes | 888,7 | 833,5 | |
| Reussite des passes % | 78,25 | 76,10 | 75 a 87 |
| Victoire du favori % | 62,3 | 60,5 | 52 a 62 |
| Possession du favori % | 55,9 | 53,9 | 52 a 62 |

Limites : les accelerations restent loin du reel (14 % du temps a plus de 3 m/s2 contre 1,6 %) ; les chocs entre joueurs montent de 272 a 345 par match (des joueurs moins vifs s'evitent moins bien ; le test `BodyAvoidanceTests` reste vert) ; pressing, passes courtes et en une touche, longueur du bloc ne bougent pas : lots suivants.
Essais retires pendant ce lot : retenue du marquage (buts 4,0), retenue selon la seule distance au ballon (buts 3,4, hors-jeu 5,4), anticipation de la vitesse de la destination (tirs 33), acceleration decroissante avec la vitesse seule (fautes 17,7), receveur a pleine acceleration (tirs 38, touches 24).

## Lot 2 : jeu en une touche et passes plus courtes (feat/anim-passes)
Cause : la premiere decision d'un receveur attendait toujours 55 % de son intervalle de decision (0,8 s environ), donc aucune passe ne repartait en moins de 0,6 s ; la longueur de passe preferee valait 8 + 26 x directness (21 m a 0,5).
- `Core/MatchOneTouch.cs` : un joueur de champ qui recoit une passe au sol d'un partenaire peut decider des la fin de son controle (`OneTouchChance` 0,55 pour un joueur moyen, plus avec la vision, les passes courtes, le tempo et un adversaire a moins de 4 m). Cette decision rapide ne favorise qu'une passe au sol de 22 m au plus, jouable sans se retourner (`OneTouchBonus`), avec une erreur d'execution de 1,25 ; sinon il garde le ballon et decide au delai habituel.
- Longueur preferee : 5 + 18 x directness (14 m a 0,5), `PreferredPassBase`, `PreferredPassPerDirectness`.
- Reequilibrage : part des duels de pression siffles 0,26 -> 0,30 (les fautes baissaient d'un point : le ballon est tenu moins longtemps).

| Mesure (8 matchs, graine 1) | Reel | Avant (main) | Apres |
|---|---:|---:|---:|
| passes en une touche, moins de 0,6 s (%) | 25.60 | 2.10 | 25.96 |
| reception -> passe suivante : mediane (s) | 1.20 | 1.62 | 1.19 |
| reception -> passe : p25 (s) | 0.50 | 0.80 | 0.45 |
| reception -> passe : p75 (s) | 2.30 | 2.44 | 2.11 |
| conservation de plus de 4 s avant la passe (%) | 7.56 | 12.00 | 9.68 |
| passes courtes < 10 m (%) | 26.67 | 7.50 | 11.64 |
| passe : longueur mediane (m) | 13.74 | 18.94 | 15.94 |
| passes longues > 25 m (%) | 13.69 | 18.30 | 11.07 |
| passes reussies par 10 min de jeu | 154.22 | 117.37 | 134.48 |
| ballon au pied d un joueur : duree mediane (s) | 1.40 | 1.70 | 1.43 |
| pressing : adversaire le plus proche du porteur, mediane (m) | 5.05 | 2.12 | 2.14 |
| pressing : porteur avec un adversaire a moins de 2 m (%) | 16.43 | 47.96 | 47.66 |
| sans ballon : longueur du bloc (m) | 30.84 | 39.03 | 39.40 |
| avec ballon : longueur du bloc (m) | 33.70 | 44.20 | 44.06 |
| Chocs entre joueurs par match (`--trajectory 40 1`) | | 335 | 327 |

Calibration 8 graines x 100 (`films/sim-an4-main`, `films/sim-anim-passes-1`) :
| Stat | Avant (main) | Apres | Fourchette |
|---|---:|---:|---|
| Buts | 2,83 | 2,99 | 2,5 a 3,0 |
| Tirs | 25,84 | 25,77 | 22 a 28 |
| Tirs cadres | 9,24 | 8,88 | 7 a 10 |
| Corners | 8,83 | 8,14 | 8 a 11 |
| Fautes | 21,04 | 20,91 | 20 a 26 |
| Jaunes | 3,16 | 3,12 | 3 a 5 |
| Penaltys | 0,28 | 0,25 | 0,20 a 0,35 |
| Hors-jeu | 4,51 | 4,19 | 3 a 5 |
| Touches | 43,30 | 46,38 | 35 a 50 |
| Passes | 835,6 | 952,8 | 800 a 1000 |
| Reussite des passes % | 76,05 | 77,70 | 75 a 87 |
| Victoire du favori % | 62,4 | 59,5 | 52 a 62 |
| Possession du favori % | 53,8 | 53,8 | 52 a 62 |

Controle sur 64 x 100 (`films/sim-anim-passes-64`, 6 400 matchs) : buts 2,98, tirs 25,67, corners 8,03, fautes 21,19, jaunes 3,20, hors-jeu 4,21, touches 46,28, passes 951, reussite 77,75 %, victoire du favori 59,7 %, tout dans les plages.

Limites : buts a 2,99 et corners a 8,14, au bord de leur plage. Les passes courtes restent a 12 % (reel 27 %) : les partenaires sont trop loin du porteur (bloc avec ballon de 44 m contre 34 m).

Essais sans suite (3 essais par sujet, 200 matchs graine 1, reglages gardes inactifs dans `MatchDefensiveShape.cs` : `BlockDepthScale`, `BlockDepthOffset`, `AttackDepthScale`) :
- Bloc sans ballon plus court. Ligne arriere remontee (.45, -5,9) : bloc 35,9 m mais hors-jeu 6,5, buts 3,08, corners 6,8. Attaquants replies (.45, -13,6) : bloc 34,4 m mais buts 2,38, tirs 20,6, passes 1 053. Entre les deux (.45, -9,6) : bloc 35,1 m, buts 2,48, corners 7,5, passes 1 001. Aucun des trois ne tient la calibration : il faudrait reequilibrer hors-jeu, tirs et corners en meme temps.
- Bloc avec ballon plus court (`AttackDepthScale` .7) : 40,8 m, mais corners 7,1 et passes 1 018.
- Presseur qui cadre le porteur a 3 m avant d'aller au contact : adversaire le plus proche 2,15 -> 2,38 m, part a moins de 2 m 47 -> 42 %. Effet trop faible, retire : la proximite vient aussi du marquage du porteur et de la couverture.

## Lot 3 : cadrage du porteur, soutien proche, partenaire au ballon contourne (feat/moteur-5)
Diagnostic (`tools/Calibration --press 8 1`, et les memes fichiers de suivi decoupes par duree de conservation) :
- A la reception le moteur est proche du reel (adversaire le plus proche a 4,4 m contre 4,8 m). L'ecart se creuse ensuite : apres 1 s de conservation 1,8 m contre 4,8 m, apres 2 s 1,6 m contre 4,4 m. Le presseur visait un point a 0,65 m du ballon et y restait : intentions `press` et `delay`, 72 % des cas, mediane 1,6 m.
- Passes courtes : le choix du receveur est deja celui du reel (le partenaire le plus proche 32 % contre 33 %, le deuxieme 27 % contre 23 %, le troisieme 16 % contre 16 %). Ce sont les partenaires qui sont trop loin : les trois plus proches a 11,0, 15,8 et 20,7 m du passeur contre 9,3, 12,6 et 15,9 m.

Regles :
- `Core/MatchJockey.cs` : a plus de 36 m de son but, le presseur cadre le porteur a 4 m (3 m a pressing 1, 5 m a pressing 0), cote but, et recule avec lui ; la distance tombe au contact entre 36 et 25,5 m du but. Il s'engage au contact par sequences de 1,5 s (0,2 par seconde, 2,5 fois plus sur un porteur dos au but), sur un controle a moins de 1,6 m, en contre-pressing et sur un porteur a moins de 3 m de la touche. Un presseur engage joue le ballon : risque de perte et rythme de tacle multiplies par 5,5 (`JockeyCommitHazard`), ce qui garde les fautes et les ballons gagnes malgre un temps de contact plus court. Le couvreur recule d'autant et se decale vers l'axe. Etat : `Actor.pressCommit`, enregistre avec le match.
- `Core/MatchCloseSupport.cs` : les deux partenaires de champ les plus proches du porteur (ou du receveur pendant la passe), hors ligne arriere, en soutien, rapprochent leur destination de lui de 4 m au plus, sans passer sous 7 m.
- `Core/MatchBodyAvoidance.cs` : un joueur contourne aussi son partenaire qui porte, frappe ou recoit le ballon (seuls les adversaires au ballon restent hors evitement), et un partenaire qui arme sa frappe compte comme un corps a l'arret.
- Carton sur faute de pression : 6 % -> 10 % (les jaunes passaient sous 3). Part des duels de pression siffles : 0,30 -> 0,27.

| Mesure (8 matchs, graine 1) | Reel | Avant (main) | Apres |
|---|---:|---:|---:|
| vitesse moyenne joueur de champ (m/s) | 2.29 | 2.87 | 2.81 |
| part du temps a plus de 3 m/s2, acceleration ou freinage (%) | 1.59 | 13.71 | 14.03 |
| possession d equipe : duree moyenne (s) | 4.83 | 5.38 | 6.14 |
| ballon au pied d un joueur : duree mediane (s) | 1.40 | 1.40 | 1.52 |
| sans ballon : longueur du bloc (m) | 30.84 | 39.43 | 39.55 |
| avec ballon : longueur du bloc (m) | 33.70 | 44.19 | 44.76 |
| pressing : adversaire le plus proche du porteur, mediane (m) | 5.05 | 2.13 | 2.99 |
| pressing : porteur avec un adversaire a moins de 2 m (%) | 16.43 | 47.71 | 34.09 |
| pressing : adversaires a moins de 5 m du porteur | 0.64 | 1.10 | 0.99 |
| pressing : adversaires a moins de 10 m du porteur | 1.67 | 1.82 | 1.88 |
| passes reussies par 10 min de jeu | 154.22 | 134.25 | 140.90 |
| passes reussies (%) (ratees : pertes sur passe) | 81.23 | 75.98 | 78.66 |
| passe : longueur mediane (m) | 13.74 | 15.97 | 14.60 |
| passes courtes < 10 m (%) | 26.67 | 10.74 | 19.96 |
| passes moyennes 10-25 m (%) | 59.64 | 78.94 | 70.62 |
| passes longues > 25 m (%) | 13.69 | 10.31 | 9.42 |
| reception -> passe suivante : mediane (s) | 1.20 | 1.21 | 1.30 |
| passes en une touche, moins de 0,6 s (%) | 25.60 | 26.41 | 25.44 |
| Chocs entre joueurs par match (`--trajectory 40 1`) | | 343 | 301 |
| dont a plus de 2 m du ballon | | 200 | 186 |

Calibration 8 graines x 200 matchs, memes affiches (main be055439 puis ce lot) :
| Stat | Avant (main) | Apres | Fourchette |
|---|---:|---:|---|
| Buts | 2,95 | 2,74 | 2,5 a 3,0 |
| Buts, par graine | 2,81 a 3,11 | 2,63 a 2,93 | |
| Tirs | 25,76 | 23,17 | 22 a 28 |
| Tirs cadres | 9,04 | 7,95 | 7 a 10 |
| Corners | 8,11 | 8,67 | 8 a 11 |
| Fautes | 21,10 | 22,38 | 20 a 26 |
| Jaunes | 3,17 | 3,60 | 3 a 5 |
| Penaltys | 0,27 | 0,25 | 0,20 a 0,35 |
| Hors-jeu | 4,24 | 3,59 | 3 a 5 |
| Touches | 46,38 | 41,57 | 35 a 50 |
| Passes | 947,8 | 977,2 | 800 a 1000 |
| Reussite des passes % | 77,70 | 79,94 | 75 a 87 |
| Victoire du favori % | 58,1 | 57,0 | 52 a 62 |
| Possession du favori % | 54,0 | 54,0 | 52 a 62 |

Meme reglage en CI, 8 graines x 100 (`films/sim-moteur-5c`) : buts 2,72, tirs 23,12, corners 8,61, fautes 22,57, coups francs 25,86, passes 976,4 (988 au plus sur une graine), victoire du favori 54,9 %, tout dans les plages ; CoreTests 1984 sur 1984. Tests EditMode Unity : 3639 reussis, 0 echec (`films/compile-moteur-5-final`).

Limites : le pressing reste plus proche que le reel (3,0 m contre 5,1 m ; 34 % du temps a moins de 2 m contre 16 %) : un tiers du temps le presseur est engage, dans la zone de but ou le long de la touche. Passes a 977 par match, pres du plafond de 1 000, et tirs a 23,2, pres du plancher de 22. La possession d'equipe s'allonge (6,14 s de moyenne contre 4,83 en reel) et les passes longues baissent (9 % contre 14 %). Le bloc ne bouge pas (39 m et 45 m).
Essais de ce lot, chiffres sur 200 matchs graine 1 sauf mention :
- Cadrage a 5 m, engagement a 0,15 par seconde, sans le facteur d'engagement : adversaire le plus proche 3,85 m, mais buts 3,59, fautes 10,9, corners 12,4.
- Cadrage sans le facteur d'engagement : fautes 13,9, jaunes 2,2. Facteur 2,5 : fautes 18,3. Facteur 4 : fautes 20,2 et buts 3,05 sur 4 graines.
- Zone de but de 34 a 24 m : buts 3,02 sur 8 graines. De 40 a 28 m : buts 2,67 sur 2 graines. Retenu : 36 a 25,5 m (2,88 sur 8 graines avant le soutien proche).
- Avec un rapprochement de 5 m et une part sifflee de 0,30 : passes courtes 21 %, mais coups francs 26,35 (plage 20 a 26) et passes 981 avec une graine a 1 001 (`films/sim-moteur-5`, `sim-moteur-5b`). Retenu : 4 m et 0,27.
- Outil : `TUNE=Nom=0` ou `=1` pour un reglage booleen (`true` et `false` sont lus comme faux).

## Lot 4 : etat des lieux « robotique » et essais sans suite (feat/moteur-6)
Retour sur l'APK 1.05 : « le game engine est robotique ». Mesures sur main a9bab537 : `--natural 24 1`, `--pace-by 8 1`, `--trajectory 24 1`, audit d'affichage d'un match entier (`films/audit-m6-base`).

Defauts les plus visibles, du plus lourd au plus leger :
1. Accelerations : 14,8 % des pas a plus de 3 m/s2 (reel 1,6 %). Le marquage en porte 31 % (40 % de ses pas), la couverture 10 %, le pressing 7 %.
2. Tacle debout : 76 sauts de vitesse par match (freinage de 20 m/s2 au retrait, choisi pour que l'appui ne glisse pas), glissade 35.
3. Enchainements d'animation : 641 a-coups articulaires de plus de 1500 degres/s par match en transition ; clips les plus heurtes hors transition : « Sprint Turn » (p95 3219 degres/s sur 6446 images-joueur), « Soccer Tackle » (2535), « Chip » (1508), « Throw In » (1455) ; course ordinaire 543.
4. Controle du pied : saut du pied jusqu'a 1,06 m en une image par rapport au corps (voir `docs/ANIMATION.md`).
5. Decisions : 15,3 decisions peu logiques par match (defenseur statique qui perd son coureur 5,2 ; joueurs agglutines 4,0 ; pressing a trois 1,7), diversite des sequences de 4 passes 0,59 (cible 0,85), reussite des passes sans lien avec la qualite de passe (90 / 89 / 91 % par tiers).
6. Joueur lent avec les deux pieds en l'air : 152 par match.

Diagnostic du marquage (compteur temporaire dans `MoveActor`, 8 matchs) : 75 % des pas d'un marqueur demandent plus de 3 m/s2. Parmi eux : 40 % accelerent vers la destination (vitesse voulue = 2 x distance, saturee par l'acceleration), 19 % sont a moins de 1,5 m de la destination (oscillation), 17 % des virages, 11 % des sauts de destination de plus de 6 m/s, 6 % des freinages, 3 % des esquives, 3 % pres du porteur.

Essais sans suite (`--pace-by 8 1`, part des pas du marqueur a plus de 3 m/s2 ; calibration 200 matchs graine 1) :
- Vitesse de l'adversaire marque ajoutee a celle du marqueur : 40,2 -> 39,7 %. Buts 2,71 -> 2,62, tirs 22,7 -> 23,5, corners 9,10 -> 8,25.
- Destination du marqueur lissee (0,3 s puis 0,6 s, recul jamais retarde) : 39,0 % et 39,3 %. Buts 2,84 et 2,98.
Aucun effet sur la mesure : ni le retard sur l'adversaire ni les sauts de destination ne sont la cause principale. La cause est la commande elle-meme (vitesse voulue proportionnelle a la distance, suivie a l'acceleration maximale). La changer ralentit les defenseurs (deux essais anterieurs : buts 3,29 et 4,0) : il faudrait une commande amortie pour le marquage et un reequilibrage complet, hors de portee de ce lot. Bloc trop long : non repris (trois essais deja rates).

