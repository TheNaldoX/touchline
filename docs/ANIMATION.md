# Animation et rendu des joueurs

Mesures reproductibles pour juger une modification des joueurs. Toute technique est gardee seulement si le film avant/apres et ces metriques montrent un gain, et si les tests EditMode restent verts.

## Mesurer (CI, sans appareil)
- Film : pousser `film/<nom>` (voir `docs/CI.md`). Graine 731, 22 joueurs, 30 i/s. `-court` = 4 s, `-start1` = engagement, `-night` = soir, `arret` = premier arret du gardien, sans suffixe = duel de 15 s. Le nom `sans-vie` coupe le calque regard/respiration (film temoin).
- `metrics.txt` : glissement des pieds au sol (`pied pose`, m/s), a-coup de trajectoire (m/s3), rotation (deg/s), par action. Un pied qui balaie le sol (hauteur de cheville < 0,12 m) compte comme « pose » : un pied en train de glisser et un pied qui passe au ras du sol ne se distinguent que par `foot-trace.txt`.
- `gaze.txt` : ecart tete-ballon (deg, joueurs de champ a moins de 35 m) et vitesse de la tete relative au corps.
- `foot-events.txt` (pieds au sol allant a plus de 4 m/s, avec vitesse de l'acteur et etat du verrou), `foot-trace.txt` (position des deux pieds de chaque joueur, 130 premieres images), `jerk-spikes.txt`, `budget-joueurs.txt` (triangles par niveau de detail, appels de rendu), `timing.txt` (editeur, rendu logiciel : pas une mesure Android).
- Tests : `gh workflow run compile.yml --ref <branche> -f name=<n> -f tests=true`, resultat dans `films/compile-<n>/{status,failures}.txt`.

## Couches de presentation (apres la capture, jamais sur les positions du moteur)
- `PlayerLifeMotion.cs` : regard (nuque 40 %, tete 60 %, vitesse max 210 deg/s, amplitude 50 deg en lacet, fondu en sprint) et respiration (haut du buste et epaules, amplitude et cadence selon l'effort et la fatigue, dephasage par joueur). Joueurs de champ en `idle`/`run` uniquement. Calque coupe par `LifeMotion.Enabled`.
- Existaient deja : inclinaison du buste a l'acceleration (`LocomotionAcceleration`) et dans les virages (`LocomotionTurnLean`), variete de posture (`PlayerVariety`), pas d'arret (`PlayerStopStepMotion`), degagement du pied qui balance (`LocomotionSwingClearance`), regard du gardien.

## Transitions entre clips (feat/anim-transitions, mesure seulement)
`audit.txt` donne l'a-coup articulaire : variation de vitesse angulaire d'une image a la suivante (cuisses, bras, buste, orientation monde), classee par transition (geste precedent > geste) pendant 0,3 s apres un changement de geste, sinon « hors transition ».
Match entier (`film/audit-an5-base`, graine 731) : toutes transitions p95 562 °/s par image, hors transition p95 539. Les transitions ne sont donc pas pires en moyenne que le mouvement courant. Cas a part : « Turn 180 > run » p95 3450, max 5139 (n=489, saut du bras sur une image a la sortie du demi-tour) ; puis « idle > Soccer Pass » p95 2349, entree dans « Chip » mediane 620 a 720. Aucun correctif tente.

## Resultats mesures
Calque regard et respiration (film `court-start1-night`, graine 731, memes images avec et sans calque) :
| | sans | avec |
|---|---|---|
| ecart tete-ballon, moyenne / mediane / p95 | 68,2 / 60,1 / 155,3 deg | 40,0 / 25,3 / 115,8 deg |
| vitesse de la tete relative au corps, moyenne / p95 / max | 72,5 / 218,6 / 595,9 deg/s | 85,7 / 230,6 / 482,9 deg/s |
| glissement du pied pose, a-coup, rotation | p95 2,17 m/s, 113,48 m/s3, 210,00 deg/s | identiques au chiffre pres |

## Marche (feat/anim-marche)
Constat : il n'y avait aucun clip de marche. Sous 2,3 m/s le joueur jouait le trot (« Jog Forward ») ralenti jusqu'a 70 % de sa cadence, melange a l'attente sous 1,3 m/s : coudes plies a 90 degres, jambe arriere levee haut, phase de vol a l'allure du pas. Un joueur de champ passe 36 % du temps de jeu sous 2 m/s (51 % en reel).
- Clip : `Resources/Animations/CMU/Walk Forward.fbx`, cycle de marche de la base CMU (sujet 35, essai 01, images 144 a 278, foulee de 1,44 m en 1,117 s soit 1,29 m/s), converti par `tools/Blender/make_walk.py` (bpy 5.3.1) depuis la conversion BVH de Bruce Hahne. Licence : « free for use in research and commercial projects worldwide » (`Resources/Animations/CMU-terms.txt`). Meme source et meme fichier (sha256 91d947f8...) que `walk.json`, deja dans le depot. Importe en Humanoid par `MixamoImportSettings` (dossier CMU ajoute).
- `PlayerMecanimMotion.cs` : entree `WalkInput` du melangeur. Sous 1,75 m/s le joueur marche, au-dessus de 2,05 m/s il trotte, entre les deux il garde son allure (pas de melange durable de deux foulees) ; fondu de 0,2 s ; l'allure de fond ne change pas pendant un geste. Les pas chasses, la course arriere et la conduite de balle gardent leurs clips.
- Trouve en route : l'appui d'une frappe, une fois pose, pouvait refaire un pas de replacement avant l'impact ; il reste en place jusqu'a 0,22 s (`StrikeSupportHold`).
- Films : `film/…marche…` suit de pres un joueur qui marche, `…controle…` un controle en course, `…arret…` le gardien qui plonge ; `sans-marche` dans le nom coupe le clip (temoin).

Audit d'un match entier (`film/audit-an4-base` contre `film/audit-an4-apres`, graine 731, memes trajectoires) :
| | avant | apres |
|---|---|---|
| joueur lent (moins de 1 m/s), deux pieds en l'air (images-joueur) | 700 | 165 |
| glissement du pied pose en course, p95 (m/s) | 0,55 | 0,59 |
| glissement du pied d'appui en course, p95 (m/s) | 0,10 | 0,10 |
| rotation en course, p95 (deg/s) | 270 | 270 |
Images, meme instant (graine 731, 712,1 s, joueur 240233) : `films/an4-base-marche` contre `films/an4-apres-marche`.

## Plongeon du gardien (feat/anim-plongeon)
Constat : le clip « Goalkeeper Diving Save » dure 3,23 s (contact a 1,25 s, au sol a 1,4 s, allonge jusqu'a 2,1 s, debout a 3,2 s), mais le plongeon du moteur durait 1,2 s : les 2 s de clip apres le contact etaient jouees en 0,9 s et le gardien se relevait en 0,5 s environ.
- `MatchSimulation.KeeperDiveDuration` = 2 s (avant 1,2 s en dur a huit endroits). Le clip joue sa fin a une allure proche de la capture (1,15 fois) : au sol 0,5 s, releve 0,8 s. C'est un changement du moteur : le gardien reste hors jeu 0,8 s de plus apres un arret.
- Les appuis du releve (paume d'une parade, pieds) restent cales sur les memes images du clip (`LegacyDiveElapsed`).
- Calibration, 3 x 200 matchs (graines 1, 2, 3), avant puis apres : buts 2,95 / 2,90 / 2,75 puis 3,05 / 3,01 / 2,88 (moyenne 2,87 puis 2,98, fourchette 2,5 a 3,0) ; tirs 25,95 puis 26,03. Ecart dans le bruit d'une serie (0,12) mais de meme signe sur les trois graines.
- Images : `films/an4-base-arret-court` (avant) et `films/an5-plongeon-arret-court` (apres). Le moteur change, donc le match aussi : ce n'est pas le meme arret (meme gardien, 1403,1 s avant, 936,1 s apres).
- Tests (3 essais, `compile-an5-3`) : 3589 sur 3596. Restent 6 cas de `AnimationGroundSurfaceTests` (parade : bout des doigts de la main libre 1,3 a 1,9 cm sous la pelouse a 1,2 s, gardien allonge ; tolerance 2 mm) et `FullMatchReloadRetainsDurationAndExactContinuation` (voir ligne suivante). Le clip passait deja par ces images, mais en 0,1 s : le test, qui mesure toutes les 0,1 s, ne les voyait pas. Non corrige.
- Corrige (`compile-an5-4`, run cible, 107 sur 107) : `KeeperFreeHandClearance` (PlayerKeeperMotion.cs) pose un plancher sur le poignet de la main libre en parade ; tolerance du test inchangee (2 mm). Calibration apres mise a jour sur main, 3 x 200 matchs (graines 1, 2, 3) : buts 3,05 / 3,01 / 2,88 (moyenne 2,98), favori net 60,6 / 59,2 / 59,3 %.
- Trouve en route : un match recharge pendant un controle divergeait (3 sauvegardes sur 141 essayees) ; le receveur en attente de jeu en une touche est maintenant dans l'etat sauvegarde (`MatchState.oneTouchId`). Reste un cas (1 sur 564) dans `MatchDataCapture` (dribble en cours non sauvegarde).

## Budget des joueurs (lot D, mesure avant modification)
Film `court-start1-night` (graine 731, camera de diffusion, 22 joueurs, 120 images), `budget-joueurs.txt` et `timing.txt` :
- Triangles par joueur : LOD0 27 124, LOD1 9 867, LOD2 3 481. Part d'ecran des seuils : `PlayerView.LodCameras`, hysteresis, mode Economie plus tot (`PlayerAppearance.UpdateLod`).
- Images-joueur par niveau en plan large : LOD0 0, LOD1 494, LOD2 2 146. Triangles par image : moyenne 102 871, max 108 512 (596 728 si tout etait en LOD0).
- Appels de rendu : 202 par image pour les joueurs, autant pour la passe d'ombre.
- Editeur CI (rendu logiciel, pas Android) : simulation et poses 9,4 ms/image, figeage des maillages (BakeMesh) 10,8 ms/image.
- Changement de LOD : echange de maillage avec hysteresis, sans fondu (pas de saut de position, mais un changement de silhouette possible). Fondu par tramage non tente.
- gpuSkinning reste a 0 (`ProjectSettings.asset`) : le gain n'est pas mesurable sans appareil (rendu logiciel en CI) et les formes de melange (visage, morphologie) passent par le CPU ; non active.
- Le calque regard/respiration et les correctifs de pieds n'ajoutent aucune allocation par image (champs de la vue, pas de liste ni de chaine).

## Celebration en marchant (feat/anim-fete)
Constat : entre 0,7 et 1,5 m/s le buteur n'avait aucun geste (les gestes a l'arret font des pas sur place, la course bras ecartes glisse a cette allure).
- `PlayerWalkingCelebration.cs` : le haut du corps de « Celebration Fist Pump » (buste, tete, bras, doigts) est pose sur les jambes de la locomotion par un calque masque (`AnimationLayerMixerPlayable`, `AvatarMask`). Le calque n'existe que pendant le geste. Le choix n'est pas garde : a l'arret ou en course, le geste habituel prend la suite.
- Film : `film/proto-…fete…` ne joue que le scenario `fete-marche` (1,1 m/s, reaction de 0,5 a 3,5 s). Avant `films/proto-an5-base-fete`, apres `films/proto-an5-apres-fete`, memes images : poing leve de 1 a 3 s, glissement du pied pose inchange (p95 0,22 m/s).
- `film/…fete…goal…` commence 0,5 s avant le but (celebration dans un film court).

## Essai non garde : pores de peau (lot C, 1 essai)
Hauteur de pores generee sous Blender (`bpy` 5.3.1 en venv, Cycles CPU, Voronoi + bruit, rendue repetable), normales de detail dans `PlayerSkin.shader`. Compilation et 3400 tests verts (`compile-an3-1`), mais film `court-start1` avant/apres : visage de quelques pixels en plan serre de diffusion, difference d'image moyenne 1,6/255 sans detail de peau perceptible. Retire (aucun gain visible). Pour qu'une peau plus fine se voie, il faut un plan beaucoup plus rapproche ou un autre modele de tete (retopologie), pas une texture de detail.

## Controle du pied (feat/anim-controle)
Constat (film `an4-base-controle`, image 33) : en course, le ballon est souvent a plus de 0,85 m du joueur quand le controle commence ; rien ne bougeait, puis le pied sautait au ballon en une image (0,87 m, 26 m/s) quand il entrait a portee.
- `MecanimFootReceptionContact` : la portee s'ouvre progressivement entre 1,25 et 0,85 m, la montee du poids est bornee a la duree de l'approche (0,12 s) et la levee du pied suit le poids applique.
- Audit d'un match entier (`film/audit-an5-base` contre `film/audit-an5-ctl`, graine 731, memes trajectoires, memes images de controle) :
| | avant | apres |
|---|---|---|
| pied cote ballon en course, deplacement par image, p95 / max (m) | 0,51 / 1,05 | 0,37 / 0,69 |
| pied cote ballon a l'arret, deplacement par image, p95 / max (m) | 0,53 / 1,04 | 0,28 / 0,82 |
| glissement du pied au sol pendant un controle du pied, moyenne / p95 / max (m/s) | 1,16 / 4,85 / 25,84 | 1,03 / 4,59 / 16,13 |
| pied oppose a l'arret, glissement p95 (m/s) | 2,31 | 1,55 |
| pied oppose en course, glissement p95 (m/s) | 3,97 | 3,91 |
Les sauts d'une image disparaissent ; le p95 du glissement au sol bouge peu (4,85 puis 4,59 m/s) : le pied rejoint toujours le ballon en 0,12 s et en revient en 0,11 s, au ras du sol. Pour le baisser il faudrait connaitre le controle plus tot (anticipation du vol du ballon, comme `BodyReceptionAnticipation` pour la poitrine et la cuisse). Non tente.
- Un premier essai affichait p95 2,12 m/s : faux gain, la portee progressive etait mal ecrite (`Mathf.SmoothStep(a,b,t)` interpole entre a et b) et le pied n'allait plus au ballon au-dela de 0,4 m ; huit tests de `FullBodyMotionTests` l'ont montre. Corrige ; 3596 tests, 0 echec (`compile-an5-ctl-5`).

## Frappes capturees pour le tireur en mouvement lent (feat/mouvements-cmu)
Constat : un tir part soit de « Kick Soccerball » (frappe a l'arret, sous 2,5 m/s), soit de « Strike Forward Jog » (au-dessus). Entre 0,7 et 2,5 m/s le tireur jouait donc une frappe a l'arret en avancant.
- Source : base CMU, sujets 10 et 11, « soccer - kick ball » (seules frappes de football de la base). `tools/Blender/make_cmu_clips.py` garde 0,9 s avant et 1 s apres le pic de vitesse du pied droit (12,8 a 15,6 m/s) : `Resources/Animations/CMU/Shot Instep A` a `E`, elan de 1,1 m/s (A) et de 1,5 a 1,8 m/s (B a E) au contact, version miroir pour les gauchers (`MixamoImportSettings`).
- `PlayerMecanimMotion.CmuShot` : tir au sol (ballon sous 0,3 m), joueur de champ entre 0,7 et 2,5 m/s ; clip A sous 1,3 m/s, sinon B a E selon le numero du geste. Affichage seulement, le moteur ne change pas.
- Film : `film/…tir-elan…` suit un tireur qui avance entre 1 et 2,2 m/s au debut de sa frappe ; `sans-cmu` dans le nom coupe ces clips (temoin).
- Images, meme tir (graine 731, 1493,2 s, tireur a 1,4 m/s) : `films/mv2-tir-elan-sans-cmu` (avant : « Kick Soccerball », buste droit, jambe reposee aussitot) et `films/mv2-tir-elan` (apres : « Shot Instep A (miroir) », armé, buste penche, bras en balancier, jambe qui traverse). Pied a 0,03 m du ballon a l'image du contact. Glissement du pied pose pendant la frappe : p95 4,84 m/s avant, 5,68 apres (n=27 et 18, meme ordre). Tests EditMode : 3635 reussis, 0 echec (`films/compile-mv-1`).
- Autres sources de mouvement examinees et capture depuis une video : `ATTRIBUTIONS.md` (Sources d'animation examinees) et `tools/PoseCapture/README.md`.

## Gestes ecrits a la main et sortie de demi-tour (feat/mouvements-cmu)
Outils : `tools/FbxCurves/build_football.py` (nouveaux gestes sur les clips Mixamo, IK a deux os, comme `build_variants.py`) ; film `film/proto-…main…` (scenarios `passe-trot`, `demi-tour`, `demi-tour-arret`, `passe-droite-contact`, un joueur, vues de face et de cote ; `sans-main` = temoin) ; `joint-trace.txt` (rotation de chaque os d'une image a la suivante, lacet du joueur et du bassin).

- Sortie de demi-tour (adopte). Cause du « saut du bras » de l'audit : pendant le fondu de sortie de « Turn 180 », le corps entier faisait un tour complet en six images (bassin a -143, -102, -58, -11, 37 puis 168 degres, 45 degres par image), parce que le melange de deux poses opposees ne donne pas « poids x lacet du clip ». `MecanimTurnYaw` mesure maintenant le lacet du bassin obtenu apres le melange et l'annule. Rotation la plus forte d'un os en une image a la sortie : 143 degres avant (`films/proto-mv4-sans-main`), 29 apres (`films/proto-mv6-main`), bassin fixe a 180 degres. Deux essais (le premier laissait un saut de 32 degres a la premiere image du fondu).
- Demi-tours, clip (adopte) : dans `build_variants.py`, la direction du genou est imposee ; le genou droit de « Turn 180 » basculait de 38 a 41 degres en une image au depart du premier pas (10 a 12 apres, mesure sur le clip). « Turn 90 » garde son clip d'origine (pas de bascule, et `SlidingRunHandoffTests` echouait de 0,2 % avec le clip regenere). Demi-tour entier, rotation la plus forte d'un os en une image : 143 degres avant, 29 apres (`films/proto-mv7-main`). Tests EditMode : 3635 reussis, 0 echec (`films/compile-mv-4`).
- Passe dans la foulee du trot, « Pass Jog » (adopte) : passeur entre 1,7 et 3,4 m/s, passe au sol. La foulee droite du trot devient la passe (cheville ouverte, contact au ras du sol sous le bassin a 0,533 s, accompagnement bas, appui repose 9 cm plus loin) ; miroir pour les gauchers. Avant : « Soccer Pass », une frappe a l'arret jouee en courant, genou a hauteur de hanche et bras ecartes. Images : `films/proto-mv4-sans-main` et `films/proto-mv4-main` (scenario `passe-trot`), et en match `films/mv3-passe-elan-sans-main` et `films/mv3-passe-elan` (films interrompus a 106 images, la passe y est).
- Passe courte a l'arret, « Pass Stand » (non adoptee, 2 essais) : plus sobre que « Soccer Pass » mais buste raide ; pas visiblement meilleure. Generateur garde (`build_football.py … stand`), clip retire.
- Non faits : controle du pied (un clip doit commencer avant le contact, or l'action `control` du moteur commence au contact : il faut d'abord une anticipation du vol du ballon, comme pour la poitrine et la cuisse) ; tetes et plongeons (clips captures existants ; un geste aerien ecrit par script n'a pas ete tente).

## Deplacements captures CMU (feat/cmu-deplacements)
Demande : integrer les captures CMU non utilisees (arrets de course, virages a 90 degres, pas chasses, releves). Affichage seulement, trois essais au plus par geste, garde seulement si le film compare est visiblement meilleur et si l'audit n'ajoute ni glissement ni saut.
Outils : `tools/Blender/make_cmu_clips.py` (liste `MOVES` : extrait borne par indices, cap mis vers l'avant, pose de reference en T) ; film `film/proto-…dep…` (scenarios `arret-course`, `virage-trot-gauche`, `virage-trot-droite`, `pas-chasses` ; `sans-dep` ou `sans-virage` = temoin) ; `audit.txt` donne maintenant le glissement par geste de deplacement (`déplacement <clip>`, `déplacement pas chassés`).

- Virage a 90 degres en course, « Run Turn 90 » (adopte). Sujet 16, essai 51, virage a gauche a 2,3-3,6 m/s, 1,35 s ; miroir pour la droite. Joue a la place de « Sprint Turn » quand le coureur va de 2,5 a 4,5 m/s et tourne de 60 degres ou plus (`TurnClipFor`) ; au-dela, « Sprint Turn » reste. Le sens du clip est lu sur sa courbe de lacet. Avant : virage de sprint (60 degres, foulees de sprinter, jambes en grand ecart a 3,2 m/s). Apres : appuis courts, buste incline dans le virage.
  - Films, memes images (scenarios `virage-trot-*`, 3,2 m/s, 90 degres) : `films/proto-dep1-sans-dep` puis `films/proto-dep6`. Rotation la plus forte d'un os en une image : 126 degres avant, 46 apres ; moyenne 21 puis 14.
  - Audit d'un match entier (`films/audit-dep3-sans-dep` puis `films/audit-dep6`, graine 731, memes trajectoires) :

| | avant | apres |
|---|---|---|
| glissement du pied pose en course, p95 (m/s) | 0,68 | 0,68 |
| glissement du pied d'appui en course, moyenne / p95 (m/s) | 0,06 / 0,10 | 0,06 / 0,11 |
| glissement du pied pose a l'arret, p95 (m/s) | 0,08 | 0,08 |
| a-coups articulaires en transition (plus de 1500 deg/s par image) | 637 | 641 |
| a-coup articulaire, toutes transitions, p95 (deg/s par image) | 533 | 526 |
| pendant le virage : a-coup p95, « Sprint Turn » puis « Run Turn 90 » | 3225 | 605 |
| pendant le virage : glissement du pied d'appui p95 (m/s), idem | 5,13 (n=79) | 2,79 (n=1185) |
| joueur lent, deux pieds en l'air (images-joueur) | 179 | 152 |

  Le virage capture garde ses pieds pres du sol (1185 images d'appui mesurees contre 79), d'ou le p95 d'appui en course a 0,11 au lieu de 0,10 ; la moyenne ne bouge pas.
- Arret de course, « Run Stop » (abandonne, 3 essais). Sujet 104, essai 56 (course a 4,2 m/s, arret en petits pas, 2 s). Le clip etait lu a l'instant ou la capture allait a la vitesse reelle du joueur, declenche par un freinage de 3,5 m/s2 au-dessus de 2,2 m/s. Film du dernier essai (`films/proto-dep5-arret` contre `films/proto-dep1-sans-dep`, scenario `arret-course`) : buste bascule en arriere et pieds en avant du corps pendant 1,5 s, glissement du pied pose p95 2,87 m/s contre 0,56. Audit du dernier essai (`films/audit-dep5`) : glissement du pied d'appui pendant le geste p95 1,19 m/s, en course 0,10 -> 0,21, pied pose a l'arret 0,08 -> 0,30, a-coups en transition 637 -> 817. Cause : le moteur arrete un joueur en 0,5 a 1 s (vitesse = 2 x distance restante), la capture en 2 s ; lue jusqu'a 2,6 fois plus vite, ses pas ne suivent plus le corps. Le geste occupait aussi 6 % des images d'un match (12 % au premier essai). Clip et code retires.
- Pas chasses, « Shuffle Strafe » (abandonne, 3 essais). Sujet 78, essai 30 (deplacement defensif lateral, 2,6 m/s). Mesure sur l'avatar (test de diagnostic, retire) : pieds pointes de 50 degres vers le sol et bassin 6 a 16 cm trop haut, que l'orientation ou la pose de reference du fichier changent ou non. Hypothese non verifiee : la cheville Humanoid n'a que deux axes (flexion, torsion), et une garde basse jambes ecartees demande le troisieme. A l'audit (`films/audit-dep3-sans-arret-sans-virage`) : images de pied pose en pas chasses 221 811 -> 45 833, glissement du pied d'appui p95 0,11 -> 0,28 m/s, joueur lent deux pieds en l'air 179 -> 294. Clip et code retires ; les clips Mixamo restent.
- Releves (abandonne sans film). Sujet 140 : 3 a 3,5 s du sol a debout, fin en posture flechie (tete a 1,15 m). Le releve du jeu dure 1 s (chute de 2,2 s du moteur, `ContactFallDuration`, non modifiable ici) et « Standing Up » le fait en 1 s : il aurait fallu accelerer la capture trois fois.
- Deux pieges de conversion, corriges dans `make_cmu_clips.py` et `MixamoImportSettings` : Unity redresse par defaut l'orientation du corps a la premiere image (un clip qui commence penche doit garder son orientation d'origine, cap mis vers l'avant avant l'export) ; Blender ecrit comme pose par defaut du fichier celle de l'image courante (on exporte depuis la pose en T, posee au sol). Sur l'avatar Touchline, ni l'un ni l'autre n'a change les poses mesurees.

## Essai non garde : pied du receveur pendant le vol de la passe (feat/moteur-6, 2 essais)
Demande : le moteur commence l'action `control` au contact, le geste du pied part donc trop tard ; anticiper a l'affichage.
- Essai 1 (35ea7e5) : lecture du vol d'une passe basse adressee au joueur (`FootReceptionAnticipationSample`, horizon 0,4 s, portee 0,85 m, hors duel), pied cote ballon amene a 60 % du trajet avant le contact, puis reprise par `MecanimFootReceptionContact`. Compilation et 3731 tests verts (`films/compile-moteur-6a`). Audit d'un match entier (`films/audit-m6-base` contre `films/audit-m6-ctl1`) : pied cote ballon pendant le controle inchange (p95 0,37 m par image en course, 0,27 a l'arret). Film `m6-controle-ctl1` contre `m6-controle-base` : un receveur voit son pied partir de 0,41 m en une image au debut de la preparation (0,15 sans) : le point vise etait celui du terrain, hors de portee du joueur en course, et le poids s'accumulait sans effet avant de s'appliquer d'un coup.
- Essai 2 (37d07135) : point vise exprime par rapport au joueur a l'arrivee, poids toujours borne, temoin `sans-prepa` sur les memes images (`films/audit-m6-sans-prepa` contre `films/audit-m6-ctl2`, pied le plus rapide par rapport au corps, m par image) :

| | sans preparation | avec |
|---|---|---|
| controle du pied en course, moyenne / p95 / max | 0,16 / 0,31 / 1,06 | 0,16 / 0,31 / 1,06 |
| controle du pied a l'arret, moyenne / p95 / max | 0,14 / 0,27 / 0,90 | 0,14 / 0,27 / 0,90 |
| passe en vol vers le joueur en course, moyenne / p95 | 0,12 / 0,24 | 0,13 / 0,25 |
| passe en vol vers le joueur a l'arret, moyenne / p95 | 0,07 / 0,14 | 0,08 / 0,16 |
| controle a l'arret, pied oppose, glissement p95 (m/s) | 1,26 | 1,05 |
| joueur lent, deux pieds en l'air (par match) | 152 | 188 |
| a-coup articulaire en transition, plus de 1500 degres/s (par match) | 641 | 653 |

Le pied bouge un peu plus tot, mais le geste de controle lui-meme ne change pas (memes chiffres a deux decimales) et deux anomalies augmentent. Retire. Piste pour un troisieme essai : les sauts de plus de 0,9 m en une image pendant le controle (max 1,06 m par rapport au corps) ne viennent pas du retard du geste ; il faut d'abord les tracer image par image (test EditMode filtre, `-f filter=…`) avant de changer le geste. Les deux commits restent dans l'historique de la branche.

## A-coups articulaires et saut du pied au controle (feat/anim-fluide)
Mesure : `audit.txt` compte les a-coups de plus de 1500 degres/s d'une image a la suivante (cuisses, bras, buste), en transition (0,3 s apres un changement de geste) et hors transition. L'audit detaille maintenant chaque a-coup (`a-coups.txt` : geste, os, image apres le changement, melangeur) et dit d'ou il vient grace a deux sondes de pose : sortie du graphe, fin de `MecanimRender`, pose finale. `clips.txt` lit quelques clips seuls sur le squelette du jeu ; `controle-sauts.txt` liste les images ou le pied cote ballon bouge de plus de 0,5 m pendant un controle.
Temoin : un nom de film ou d'audit contenant `sans-fluide` coupe toutes les corrections (`PlayerView.FluidLayers`) ; `films/audit-af-fin-sans-fluide` redonne les chiffres d'avant a l'unite pres (578 / 2617 / 28).

Causes trouvees (audit de base `films/audit-af-base`, 3195 a-coups par match dont 578 en transition) et correctifs :
| Cause | A-coups par match | Correctif |
|---|---:|---|
| Bras du gardien qui trottine : `SolveArm` vers un point intermediaire replace le coude dans son plan par defaut des que le poids quitte zero | 579 + 59 au depart et a la fin d'un degagement | `SolveArmWeighted` : la cible entiere est resolue puis melangee a la pose (poids 1 : meme resultat) ; bras d'attente rendus et repris en 0,2 s |
| « Sprint Turn » : importe en Humanoid, la cuisse gauche fait 300 degres en trois images au milieu du clip (3800 degres/s ; 870 dans le FBX, `tools/FbxCurves`) | 666 | le virage CMU « Run Turn 90 » sert a toute allure et des 40 degres |
| Poids trot / course / sprint recalcules sur une vitesse qui saute (jusqu'a 2 m/s en une image) entre des boucles qui ne sont pas en phase | 543 | vitesse d'allure lissee (6 par seconde), la cadence de chaque boucle suit toujours la vitesse reelle |
| Porteur lance : boucle de conduite (1,8 m/s) lue jusqu'a 2,6 fois plus vite, rattrapee par le verrou des pieds | 250 | au-dela de 2,4 a 3,6 m/s, foulee ordinaire ; le pied touche toujours le ballon |
| Jambe de contact (passe longue, centre, controle, conduite, tacle debout) : `SolveLeg` sans plan de flexion donne ramene le genou « vers l'avant » a correction nulle | 127 (centres et longues balles), partie des controles | `SolveLegInPlane` : plan de flexion de la pose, meme cible pour le pied |
| Touche : bras leves en 0,10 s, mains amenees vers un point intermediaire | 170 | entree du geste en 0,24 s, `SolveArmWeighted` |
| Fondus de geste lineaires (vitesse qui change d'un coup aux deux bouts) | diffus | poids lisses (depart et arrivee a vitesse nulle) |

Saut du pied au controle : les plus grands (0,6 a 0,95 m en une image par rapport au corps) venaient d'un tacle debout gagne : le controle commence pendant le retrait et la jambe tendue revenait d'un coup. Le pied repart maintenant de la ou il etait affiche et rejoint la pose en 0,2 s (`DuelHandback`).

Resultats, meme match, meme graine, memes trajectoires (`films/audit-af-fin-sans-fluide` contre `films/audit-af-fin-sans-foulee`, score 0-5 dans les deux) :
| Mesure (par match) | Avant | Apres |
|---|---:|---:|
| a-coups en transition, plus de 1500 degres/s | 578 | 306 |
| a-coups hors transition, plus de 1500 degres/s | 2617 | 512 |
| a-coup hors transition, moyenne / p95 (degres/s par image) | 181 / 491 | 155 / 411 |
| a-coup toutes transitions, moyenne / p95 | 156 / 513 | 148 / 467 |
| controle : pied cote ballon deplace de plus de 0,5 m en une image | 28 | 10 |
| controle en course, pied cote ballon, p95 / max (m par image) | 0,37 / 0,81 | 0,35 / 0,57 |
| controle a l'arret, pied cote ballon, p95 / max | 0,28 / 0,74 | 0,27 / 0,55 |
| joueur lent, deux pieds en l'air | 113 | 83 |
| glissement du pied au sol en course, p95 (m/s) ; pied d'appui | 0,64 ; 0,10 | 0,62 ; 0,10 |
| frappe : pied-ballon a la derniere image avant le depart, p95 (m) | 0,10 | 0,09 |
| controle en course, pied oppose au ballon, glissement moyenne / p95 (m/s, n=347 puis 295) | 0,86 / 4,85 | 1,32 / 7,47 |

La derniere ligne se degrade. Elle vient de la foulee ordinaire du porteur (temoin `films/audit-af-fin-sans-conduite-sans-foulee` : 0,89 / 5,11 sans elle, mais 784 a-coups hors transition au lieu de 512 et 322 en transition au lieu de 306) : pendant un controle en course (environ 300 images par match) le pied oppose au ballon avance plus vite au ras du sol. Gardee pour le gain d'a-coups ; sur tout le controle du pied, le glissement du pied au sol bouge peu (p95 4,52 -> 4,57 m/s, pied d'appui 3,97 -> 4,13). Non verifie a l'image si c'est un glissement ou un pied qui passe au ras du sol (la mesure ne les distingue pas).

Restent (818 par match) : glissade (« Soccer Tackle », 110, couche du contact au sol), appuis pendant « Run Turn 90 » (135 hors transition, 44 en sortie), verrou des pieds en course (93), pied du controle en course (les 10 sauts restants suivent la foulee : 0,25 a 0,45 m par rapport au corps, racine a 0,1 a 0,25 m par image), jambe au debut d'une touche (26). Non traites.
Film scenarise : `film/proto-…fluide…` (scenarios conduite-rapide, acceleration, virage-sprint, touche, tacle-controle, gardien-trot dans `MecanimPrototypeFilm`), temoin `…sans-fluide…`. SUITE_FILM

