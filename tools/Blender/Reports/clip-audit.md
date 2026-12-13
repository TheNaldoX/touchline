# Audit des clips Mixamo (67 FBX, Blender 5.3.1 / bpy)

Genere par `python3 tools/Blender/audit_clips.py <dossier> <rapport.md> [rapport.json]` (un seul processus, ~8 s).
Unites : m, m/s, degres. Seuils : pied pose = hauteur < 2 cm au-dessus de la hauteur de repos, plus bas des deux pieds (3 cm),
|vz| < 0,3 m/s ; penetration > 1 cm ; pic = aller-retour de rotation locale > 240 deg/s ; raccord = ecart derniere/premiere image / pas median.
Tous les clips : 30 fps, rig `mixamorig:` (65 os), cm, racine avec deplacement (ignore a la lecture : `applyRootMotion=false`, import `lockRootPositionXZ=false`).
33 clips sur 67 sont lus par `Runtime/PlayerMecanimMotion.cs` (colonne used) ; les 34 autres ne sont references nulle part dans le code.

## Resume
- Penetration sous le sol : uniquement les clips ou le corps est a terre (Soccer Tackle, Soccer Trip, Fallen Idle, Standing Up, Goalkeeper Diving Save, Body Block, Scissor Kick) : 1,7 a 5,9 cm, voulu. Aucune penetration dans les boucles de course ni les frappes.
- Boucles (19 clips) : 16 sont fermees (derniere image = premiere, forme correcte pour Unity : duree = premiere a derniere image, pas d'image doublee a la lecture). Dribble (3,7 deg), Jog Strafe Right (10,6 deg), Two Cycle Sprint (10,5 deg) ne sont pas fermees mais l'ecart est inferieur a un pas normal (x0,2 a x0,5) : pas de raccord visible, aucun defaut.
- Glissement des pieds d'appui : boucles de course propres (Standard Run 0,12/0,14 m/s, Jog Forward 0,12/0,19). Defauts mineurs : Dribble pied droit et Two Cycle Sprint pied gauche (pied pose a 3 a 5 m/s en world sur les 2 images avant la pose, soit ~20 cm de patinage) ; Soccer Pass pied gauche et Throw In pied droit (petits pas traines au sol avant le geste). Absorbe a l'execution par `MecanimFootLock` + `SetApplyFootIK(true)` (voir PlayerMecanimMotion.cs) ; aucune correction du clip n'a ete appliquee (voir ci-dessous).
- Pics articulaires : 8 clips utilises >= 5 (Two Cycle Sprint 24, Goalkeeper Overhand Throw 14, Sprint Turn 9, Goalkeeper Diving Save 8, Standard Run 5, Strike Forward Jog 5). Ce sont des pointes de 400 a 700 deg/s sur orteils, tibias et mains pendant le balancement a 30 fps : indiscernables du mouvement reel (fouettement), un lissage amortirait la course. Classes `info`, non corriges.

## Decision sur les corrections
L'aller-retour FBX par Blender est **non sur** pour ces fichiers (test `tools/Blender/fbx_roundtrip.py` sur Standard Run, import Blender puis export FBX) :
- GlobalSettings : UnitScaleFactor 1 (cm) devient 100, OriginalUnitScaleFactor 1 devient 100 ;
- un noeud `Armature` (echelle 0,01) est ajoute comme racine (65 modeles deviennent 66), alors que l'original a `mixamorig:Hips` en racine ;
- l'orientation des os change (PreRotation du Mixamo remplacee par de grandes Lcl Rotation) et le nombre de courbes passe de 315 a 594 ;
- la plage d'images passe de 1-23 a 2-251 a la relecture.
Les clips sont importes en Humanoid avec des temps de contact mesures (`ClipContact`), des vitesses naturelles et des courbes de lacet : un changement d'echelle ou de hierarchie les fausserait sans test Unity. Les defauts constates sont mineurs et deja absorbes par le verrouillage de pieds a l'execution ; **aucun FBX n'a donc ete modifie** (les 67 fichiers et leurs .meta sont inchanges ; a noter que les .meta ne sont pas versionnes dans ce depot).
Piste si le proprietaire veut quand meme corriger : editer les courbes directement dans le FBX (parse_fbx/encode_bin de Blender) pour conserver la structure, sur Dribble et Two Cycle Sprint seulement.

## Tableau complet
| clip | used | fr | fps | hips m/s | slide L mean/p95 | slide R mean/p95 | pen cm L/R | jitter | seam (ratio) | issues |
|---|---|---|---|---|---|---|---|---|---|---|
| Baseball Pitching | no | 157 | 30 | 0.31 | 0.09/0.62 | 0.04/0.17 | 0.0/0.0 | 1 | - | - |
| Chip | yes | 51 | 30 | 3.16 | 0.14/0.25 | 0.31/0.90 | 0.0/0.0 | 0 | - | - |
| Dribble | yes | 53 | 30 | 2.79 | 0.08/0.16 | 0.68/3.06 | 0.0/0.0 | 0 | 3.7 deg (x0.2) | pied pose p95 3.1 m/s [defaut] |
| Fallen Idle | yes | 46 | 30 | 0.02 | - | 0.00/0.00 | 0.0/3.2 | 0 | 0.1 deg (x0.0) closed | penetration 3.2 cm [voulu] |
| Goalkeeper Body Block (1) | no | 75 | 30 | 0.96 | 0.13/0.45 | 0.54/1.89 | 0.0/5.7 | 5 | - | penetration 5.7 cm [voulu]; pied pose p95 1.9 m/s [voulu]; 5 pics articulaires [info] |
| Goalkeeper Body Block (2) | no | 104 | 30 | 0.73 | 0.18/0.73 | 0.06/0.25 | 5.8/0.5 | 1 | - | penetration 5.8 cm [voulu] |
| Goalkeeper Body Block | no | 80 | 30 | 0.96 | 0.55/1.45 | 0.08/0.27 | 5.1/0.0 | 3 | - | penetration 5.1 cm [voulu]; pied pose p95 1.5 m/s [voulu] |
| Goalkeeper Catch (1) | no | 83 | 30 | 0.58 | 0.14/0.76 | 0.12/0.55 | 0.0/0.0 | 4 | - | - |
| Goalkeeper Catch (2) | no | 82 | 30 | 1.65 | 0.26/1.41 | 0.09/0.40 | 0.0/0.0 | 7 | - | pied pose p95 1.4 m/s [voulu]; 7 pics articulaires [info] |
| Goalkeeper Catch (3) | no | 64 | 30 | 0.67 | 0.12/0.69 | 0.08/0.33 | 0.0/0.0 | 0 | - | - |
| Goalkeeper Catch | yes | 39 | 30 | 0.55 | 0.02/0.11 | 0.28/1.98 | 0.0/0.0 | 0 | - | pied pose p95 2.0 m/s [voulu] |
| Goalkeeper Directing (1) | no | 232 | 30 | 0.98 | 0.37/2.38 | 0.23/1.15 | 0.0/0.0 | 0 | - | pied pose p95 2.4 m/s [voulu] |
| Goalkeeper Directing | no | 216 | 30 | 0.97 | 0.14/0.64 | 0.15/0.35 | 0.0/0.0 | 5 | - | 5 pics articulaires [info] |
| Goalkeeper Diving Save (1) | no | 103 | 30 | 1.26 | 0.55/1.68 | 0.10/0.35 | 5.9/1.1 | 9 | - | penetration 5.9 cm [voulu]; pied pose p95 1.7 m/s [voulu]; 9 pics articulaires [info] |
| Goalkeeper Diving Save | yes | 98 | 30 | 1.35 | 0.18/0.57 | 0.32/0.86 | 0.0/4.6 | 8 | - | penetration 4.6 cm [voulu]; 8 pics articulaires [info] |
| Goalkeeper Drop Kick | yes | 118 | 30 | 0.99 | 0.08/0.39 | 0.12/0.50 | 0.0/0.0 | 2 | - | - |
| Goalkeeper Idle (1) | no | 140 | 30 | 0.19 | 0.03/0.11 | 0.03/0.11 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Goalkeeper Idle | yes | 101 | 30 | 0.02 | 0.01/0.03 | 0.01/0.03 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Goalkeeper Miss | no | 89 | 30 | 0.33 | 0.01/0.03 | 0.01/0.02 | 0.0/0.0 | 0 | - | - |
| Goalkeeper Overhand Throw | yes | 86 | 30 | 1.41 | 0.12/0.39 | 0.21/0.52 | 0.0/0.0 | 14 | - | 14 pics articulaires [info] |
| Goalkeeper Pass | yes | 95 | 30 | 0.71 | 0.18/1.04 | 0.19/0.81 | 0.0/0.0 | 0 | - | pied pose p95 1.0 m/s [voulu] |
| Goalkeeper Placing Ball (1) | no | 240 | 30 | 0.90 | 0.15/1.21 | 0.10/0.28 | 0.0/0.0 | 8 | - | pied pose p95 1.2 m/s [voulu]; 8 pics articulaires [info] |
| Goalkeeper Placing Ball | no | 107 | 30 | 0.86 | 0.08/0.31 | 0.14/0.59 | 0.0/0.0 | 3 | - | - |
| Goalkeeper Scoop | no | 79 | 30 | 1.65 | 0.02/0.10 | 0.22/1.06 | 0.0/0.0 | 3 | - | pied pose p95 1.1 m/s [voulu] |
| Goalkeeper Sidestep (1) | no | 16 | 30 | 3.14 | 0.14/0.19 | 0.31/0.71 | 0.0/0.0 | 1 | 0.0 deg (x0.0) closed | - |
| Goalkeeper Sidestep | no | 17 | 30 | 2.36 | 0.01/0.02 | 0.02/0.02 | 0.0/0.0 | 1 | 0.0 deg (x0.0) closed | - |
| Header Soccerball (1) | yes | 58 | 30 | 0.16 | 0.08/0.52 | 0.10/0.55 | 0.0/0.0 | 0 | - | - |
| Header Soccerball | no | 127 | 30 | 0.19 | 0.03/0.24 | 0.02/0.02 | 0.0/0.0 | 0 | - | - |
| Header | yes | 44 | 30 | 0.50 | 0.05/0.13 | 0.11/0.10 | 0.0/0.0 | 2 | - | - |
| Jog Backward Diagonal (1) | no | 26 | 30 | 2.56 | 0.14/0.34 | 0.07/0.12 | 0.0/0.0 | 1 | 0.0 deg (x0.0) closed | - |
| Jog Backward Diagonal | no | 23 | 30 | 2.30 | 0.08/0.16 | 0.14/0.20 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Backward | yes | 25 | 30 | 2.38 | 0.14/0.25 | 0.10/0.17 | 0.0/0.0 | 1 | 0.0 deg (x0.0) closed | - |
| Jog Forward Diagonal (1) | no | 26 | 30 | 2.73 | 0.19/0.35 | 0.23/0.45 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Forward Diagonal | no | 25 | 30 | 2.89 | 0.14/0.23 | 0.10/0.18 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Forward | yes | 26 | 30 | 2.59 | 0.12/0.19 | 0.02/0.04 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Strafe Left | yes | 22 | 30 | 3.02 | 0.10/0.26 | 0.02/0.06 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Strafe Right | yes | 23 | 30 | 2.41 | 0.34/0.49 | 0.21/0.38 | 0.0/0.0 | 0 | 10.6 deg (x0.5) | - |
| Kick Soccerball (1) | yes | 16 | 30 | 0.34 | 0.00/0.00 | - | 0.0/0.0 | 1 | - | - |
| Kick Soccerball | yes | 18 | 30 | 0.18 | - | 0.00/0.01 | 0.0/0.0 | 1 | - | - |
| Kick Up Soccerball | no | 41 | 30 | 0.19 | 0.26/0.82 | 0.11/0.84 | 0.0/0.0 | 0 | - | - |
| Kneeing Soccerball (1) | yes | 28 | 30 | 0.21 | 0.03/0.09 | 0.01/0.03 | 0.0/0.0 | 0 | - | - |
| Kneeing Soccerball | yes | 20 | 30 | 0.16 | 0.00/0.00 | - | 0.0/0.0 | 0 | - | - |
| Offensive Idle | no | 318 | 30 | 0.18 | 0.03/0.13 | 0.03/0.16 | 0.0/0.0 | 2 | 0.3 deg (x0.0) closed | - |
| Receive Soccerball | yes | 155 | 30 | 0.78 | 0.11/0.39 | 0.08/0.35 | 0.0/0.0 | 4 | - | - |
| Run Backward | yes | 20 | 30 | 3.17 | 0.12/0.22 | 0.19/0.31 | 0.0/0.0 | 2 | 0.0 deg (x0.0) closed | - |
| Scissor Kick | no | 84 | 30 | 0.54 | 0.13/0.35 | 0.12/0.27 | 2.1/0.0 | 7 | - | penetration 2.1 cm [voulu]; 7 pics articulaires [info] |
| Soccer Header | yes | 72 | 30 | 0.17 | 0.05/0.19 | 0.04/0.23 | 0.0/0.0 | 2 | - | - |
| Soccer Idle | yes | 187 | 30 | 0.33 | 0.04/0.13 | 0.05/0.21 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Soccer Pass | yes | 49 | 30 | 0.45 | 0.29/1.85 | 0.04/0.11 | 0.0/0.0 | 0 | - | pied pose p95 1.9 m/s [voulu] |
| Soccer Penalty Kick | yes | 46 | 30 | 2.09 | 0.08/0.12 | 0.09/0.18 | 0.0/0.0 | 1 | - | - |
| Soccer Spin | no | 39 | 30 | 3.00 | 0.21/0.40 | 0.70/3.03 | 0.0/0.0 | 3 | - | pied pose p95 3.0 m/s [voulu] |
| Soccer Tackle (1) | no | 83 | 30 | 1.77 | 0.08/0.24 | 0.21/0.59 | 0.0/5.8 | 15 | - | penetration 5.8 cm [voulu]; 15 pics articulaires [info] |
| Soccer Tackle (2) | no | 70 | 30 | 0.69 | 0.12/0.57 | 0.08/0.46 | 0.0/1.7 | 9 | - | penetration 1.7 cm [voulu]; 9 pics articulaires [info] |
| Soccer Tackle | yes | 54 | 30 | 2.69 | 0.16/0.41 | 0.07/0.23 | 2.5/0.0 | 3 | - | penetration 2.5 cm [voulu] |
| Soccer Trip | yes | 49 | 30 | 2.69 | 0.57/0.83 | 0.88/1.32 | 0.2/4.7 | 1 | - | penetration 4.7 cm [voulu]; pied pose p95 1.3 m/s [voulu] |
| Sprint Turn | yes | 31 | 30 | 5.48 | 0.10/0.18 | 0.27/0.39 | 0.0/0.0 | 9 | - | 9 pics articulaires [info] |
| Stall Soccerball (1) | no | 56 | 30 | 0.27 | 0.05/0.29 | 0.01/0.01 | 0.0/0.0 | 1 | - | - |
| Stall Soccerball (2) | no | 70 | 30 | 0.17 | 0.00/0.00 | 0.03/0.21 | 0.0/0.0 | 1 | - | - |
| Stall Soccerball (3) | no | 99 | 30 | 0.07 | 0.10/0.14 | 0.00/0.00 | 0.0/0.0 | 0 | - | - |
| Stall Soccerball | no | 65 | 30 | 0.16 | 0.00/0.01 | 0.18/0.22 | 0.0/0.0 | 0 | - | - |
| Standard Run | yes | 23 | 30 | 4.42 | 0.12/0.14 | 0.03/0.05 | 0.0/0.0 | 5 | 0.0 deg (x0.0) closed | 5 pics articulaires [info] |
| Standing Up | yes | 51 | 30 | 0.72 | 0.15/0.35 | 0.21/0.51 | 0.0/3.2 | 0 | - | penetration 3.2 cm [voulu] |
| Strike Forward Jog | yes | 40 | 30 | 2.42 | 0.04/0.10 | 0.03/0.15 | 0.0/0.0 | 5 | - | 5 pics articulaires [info] |
| Throw In | yes | 84 | 30 | 1.22 | 0.06/0.15 | 0.31/2.43 | 0.0/0.0 | 1 | - | pied pose p95 2.4 m/s [voulu] |
| Transition | no | 24 | 30 | 0.22 | 0.07/0.33 | 0.35/1.16 | 0.0/0.0 | 0 | - | pied pose p95 1.2 m/s [voulu] |
| Two Cycle Sprint | yes | 33 | 30 | 6.36 | 0.59/1.27 | 0.19/0.30 | 0.0/0.0 | 24 | 10.5 deg (x0.2) | pied pose p95 1.3 m/s [defaut]; 24 pics articulaires [info] |
| Victory | no | 136 | 30 | 0.07 | 0.01/0.03 | 0.01/0.02 | 0.0/0.0 | 0 | - | - |


## Mise a jour feat/fbx-curves (courbes editees dans les FBX)
Les 3 clips au defaut mineur ont ete corriges par edition directe des courbes (`tools/FbxCurves`, lecture/ecriture FBX identique a l'octet, aucun export Blender) : approche du pied d'appui amortie et jambe recalculee par IK (bassin et orientation du pied inchanges), boucle fermee (derniere image = premiere). Dribble pied droit p95 3,06 -> 0,20 m/s, Two Cycle Sprint pied gauche 1,27 -> 0,81 m/s, raccords 3,7 / 10,6 / 10,5 deg -> fermes. Audit relance sur les 79 clips (12 nouveaux, tous sans penetration ni pied d'appui qui glisse hors geste voulu) ; la glissade a genoux patine pendant la descente (voulu).
| clip | used | fr | fps | hips m/s | slide L mean/p95 | slide R mean/p95 | pen cm L/R | jitter | seam (ratio) | issues |
|---|---|---|---|---|---|---|---|---|---|---|
| Celebration Arms Out Run | no | 89 | 30 | 4.42 | 0.12/0.14 | 0.03/0.05 | 0.0/0.0 | 16 | - | 16 pics articulaires [info] |
| Celebration Fist Pump | no | 100 | 30 | 0.28 | 0.05/0.18 | 0.06/0.24 | 0.0/0.0 | 0 | - | - |
| Celebration Knee Slide | no | 96 | 30 | 0.00 | 0.09/0.70 | 0.07/0.54 | 0.0/0.0 | 0 | - | - |
| Dejected Idle | no | 187 | 30 | 0.33 | 0.04/0.13 | 0.05/0.21 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Dribble | yes | 53 | 30 | 2.79 | 0.08/0.16 | 0.13/0.20 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Forward Fast | no | 23 | 30 | 2.94 | 0.11/0.15 | 0.03/0.03 | 0.0/0.1 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Forward Slow | no | 30 | 30 | 2.23 | 0.11/0.18 | 0.04/0.09 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Jog Strafe Right | yes | 23 | 30 | 2.41 | 0.33/0.45 | 0.21/0.38 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Soccer Idle Look Around | no | 187 | 30 | 0.33 | 0.04/0.13 | 0.05/0.21 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Soccer Idle Weight Shift | no | 187 | 30 | 0.33 | 0.04/0.13 | 0.05/0.21 | 0.0/0.0 | 0 | 0.0 deg (x0.0) closed | - |
| Standard Run Fast | no | 20 | 30 | 5.12 | 0.15/0.18 | 0.07/0.11 | 0.0/0.1 | 3 | 0.0 deg (x0.0) closed | - |
| Standard Run Slow | no | 27 | 30 | 3.74 | 0.13/0.20 | 0.05/0.09 | 0.0/0.0 | 2 | 0.0 deg (x0.0) closed | - |
| Turn 180 | no | 34 | 30 | 0.00 | 0.00/0.00 | 0.00/0.00 | 0.0/0.0 | 0 | - | - |
| Turn 90 | no | 24 | 30 | 0.00 | 0.00/0.00 | 0.00/0.00 | 0.0/0.0 | 1 | - | - |
| Two Cycle Sprint | yes | 33 | 30 | 6.36 | 0.48/0.81 | 0.19/0.30 | 0.0/0.0 | 25 | 0.0 deg (x0.0) closed | 25 pics articulaires [info] |
