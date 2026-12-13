# tools/FbxCurves

Edition des courbes d'animation directement dans les FBX binaires Mixamo (Python 3, numpy, scipy ; Blender seulement pour auditer).
Pourquoi : l'aller-retour Blender change l'echelle, la hierarchie et les orientations (voir `tools/Blender/Reports/clip-audit.md`).

| Fichier | Role |
|---|---|
| `fbxbin.py` | Lecteur/ecrivain FBX binaire 7.x. Les tableaux non modifies gardent leurs octets : lire puis ecrire redonne le fichier identique. |
| `test_roundtrip.py <dossier>` | Prouve l'identite octet pour octet (79/79 clips). |
| `fbxanim.py` | Clip : courbes T/R par os, cinematique directe (cm, Y haut, Euler XYZ + PreRotation), ecriture des valeurs, redimensionnement des cles. |
| `edits.py` | IK a deux os (jambes, bras), pied d'appui amorti (`plant_blend`), raccord de boucle (`close_seam`), rotations monde, `ground_fix`. |
| `fix_clips.py <dossier>` | Corrige Dribble, Jog Strafe Right, Two Cycle Sprint (une seule fois sur les originaux ; ignore un clip deja ferme). |
| `build_variants.py <dossier> [speed idle turn celebrations dejected]` | Ecrit les 12 nouveaux clips depuis les originaux (deterministe). |
| `test_clips.py <dossier>` | Boucles fermees, pas de penetration, pieds des virages fixes. |
| `preview.py <clip> <png> [pas] [face/cote]` | Planche filaire (verification visuelle). |

Les nouveaux fichiers n'ont pas de `.meta` : comme les 67 clips d'origine (et les modules de stade), Unity les cree a l'import et
`Editor/MixamoImportSettings` fixe Humanoid, boucle (mots-cles du nom) et miroirs. Les noms respectent ces mots-cles
(`Turn` = geste unique, `Celebration` = geste unique, `Idle`/`Jog`/`Run` = boucle).
Audit : `python3 tools/Blender/audit_clips.py <dossier> <rapport.md>` (relit les FBX dans Blender, ne les ecrit jamais).
