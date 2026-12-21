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

## Resultats mesures
Calque regard et respiration (film `court-start1-night`, graine 731, memes images avec et sans calque) :
| | sans | avec |
|---|---|---|
| ecart tete-ballon, moyenne / mediane / p95 | 68,2 / 60,1 / 155,3 deg | 40,0 / 25,3 / 115,8 deg |
| vitesse de la tete relative au corps, moyenne / p95 / max | 72,5 / 218,6 / 595,9 deg/s | 85,7 / 230,6 / 482,9 deg/s |
| glissement du pied pose, a-coup, rotation | p95 2,17 m/s, 113,48 m/s3, 210,00 deg/s | identiques au chiffre pres |

## Budget des joueurs (lot D, mesure avant modification)
Film `court-start1-night` (graine 731, camera de diffusion, 22 joueurs, 120 images), `budget-joueurs.txt` et `timing.txt` :
- Triangles par joueur : LOD0 27 124, LOD1 9 867, LOD2 3 481. Part d'ecran des seuils : `PlayerView.LodCameras`, hysteresis, mode Economie plus tot (`PlayerAppearance.UpdateLod`).
- Images-joueur par niveau en plan large : LOD0 0, LOD1 494, LOD2 2 146. Triangles par image : moyenne 102 871, max 108 512 (596 728 si tout etait en LOD0).
- Appels de rendu : 202 par image pour les joueurs, autant pour la passe d'ombre.
- Editeur CI (rendu logiciel, pas Android) : simulation et poses 9,4 ms/image, figeage des maillages (BakeMesh) 10,8 ms/image.
- Changement de LOD : echange de maillage avec hysteresis, sans fondu (pas de saut de position, mais un changement de silhouette possible). Fondu par tramage non tente.
- gpuSkinning reste a 0 (`ProjectSettings.asset`) : le gain n'est pas mesurable sans appareil (rendu logiciel en CI) et les formes de melange (visage, morphologie) passent par le CPU ; non active.
- Le calque regard/respiration et les correctifs de pieds n'ajoutent aucune allocation par image (champs de la vue, pas de liste ni de chaine).

## Essai non garde : pores de peau (lot C, 1 essai)
Hauteur de pores generee sous Blender (`bpy` 5.3.1 en venv, Cycles CPU, Voronoi + bruit, rendue repetable), normales de detail dans `PlayerSkin.shader`. Compilation et 3400 tests verts (`compile-an3-1`), mais film `court-start1` avant/apres : visage de quelques pixels en plan serre de diffusion, difference d'image moyenne 1,6/255 sans detail de peau perceptible. Retire (aucun gain visible). Pour qu'une peau plus fine se voie, il faut un plan beaucoup plus rapproche ou un autre modele de tete (retopologie), pas une texture de detail.
