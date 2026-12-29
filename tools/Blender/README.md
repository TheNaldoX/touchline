# tools/Blender

Outils Blender (module Python `bpy` 5.x, aucun GPU requis). Un seul processus a la fois.

| Script | Role |
|---|---|
| `audit_clips.py <dossier> <rapport.md> [rapport.json]` | Audit des 67 clips Mixamo (images/fps, vitesse du bassin, glissement des pieds d'appui, penetration, raccord de boucle, pics articulaires). Rapport : `Reports/clip-audit.md`. |
| `../FbxCurves/` | Edition des courbes dans les FBX (sans export Blender), voir son README. |
| `fbx_roundtrip.py <in.fbx> <out.fbx>` | Test d'aller-retour FBX (import puis export Blender). Resultat : non sur pour les clips Mixamo, voir le rapport. |
| `make_stadium_bowl.py <Resources/Models/StadiumBowl> [rapport.md] [--samples N] [--size N] [--only petit]` | Stade complet précalculé (petit/moyen/grand) : maillages LOD0/LOD1 `.bytes` (TLBW, gzip), lightmaps Cycles jour/couvert/nuit (`<variante>_<ambiance>.jpg`), sondes `_probes.json`, motif des sièges. ~18 min par variante (CPU, 64 échantillons, 1024 px). Rapport : `Reports/stadium-bowl.md`. |
| `preview_stadium_bowl.py <dossier> <variante> <ambiance> <sortie.png> [lod]` | Aperçu d'une variante exportée (relit le `.bytes` comme le jeu, texture × lightmap). |
| `make_stadium_modules.py <dossier>` | Genere les modules de stade (FBX + `manifest.json`) dans `unity/Touchline/Assets/Touchline/Resources/Models/Stadium/`. |
| `render_previews.py <dossier>` | Apercus Workbench (`Previews/`). |
| `make_player_variants.py <mpfb2/src/mpfb/data> <Resources/Models>` | Formes de mélange du joueur (carrure, visage, coiffures, barbe) depuis les cibles MakeHuman/MPFB2 (CC0, dépôt makehumancommunity/mpfb2) : `footballer-shapes.json`. |
| `make_player_look.py <Resources/Models>` | Tenue et ombrage cuits du joueur : short de football, bords de peau rentres, occlusion ambiante Cycles dans `skin-*.png`, `hair-short.png` et `kit-shade.png` (pillow requis). Refuse un modele deja traite (`look` dans footballer.json) ; relancer `make_player_lods.py` ensuite. |
| `make_player_lods.py <Resources/Models>` | Niveaux de détail du joueur (réduction Blender, mêmes os) : `footballer-lod1.json`, `footballer-lod2.json`. |

## Modules de stade

Metres, origine = centre du bord cote terrain au sol, partie haute a l'arriere (le jeu mesure l'orientation et l'echelle a l'import, `Runtime/StadiumModules.cs`).
6 emplacements de matiere remplis par le jeu, sans texture : 0 beton, 1 sieges, 2 toit, 3 acier, 4 panneau, 5 lampe.

| Module | Triangles | Budget | Emprise L x P x H (m) | Usage |
|---|---|---|---|---|
| StandSingle | 100 | 150 | 22 x 8 x 5,4 | tribune un anneau (kit, non place pour l'instant) |
| StandDouble | 220 | 300 | 22 x 10,4 x 12,6 | second anneau derriere les virages, palier 3 |
| StandCorner | 250 | 350 | secteur 90 deg, 8,7 x 8,7 x 4,9 | angles, paliers 1 a 3 |
| RoofCantilever | 72 | 100 | 22 x 11,5 x 12,5 | toit sur les virages, palier 3 |
| RoofOpen | 108 | 150 | 22,3 x 11,9 x 12,7 | toit ouvert sur les virages, palier 2 |
| FloodlightMast | 88 | 120 | 9,6 x 3 x 37 | remplace les pylones procéduraux, paliers 1 a 3 |
| Tunnel | 72 | 100 | 4,5 x 4,2 x 3,6 | tunnel des joueurs, côté opposé à la caméra, tous paliers |
| Dugout | 72 | 100 | 8,4 x 2,4 x 2,4 | abri de banc (kit, non place : un toit côté caméra cacherait la ligne de touche et les remplaçants) |
| AdBoard | 24 | 30 | 6 x 0,3 x 0,9 | panneau publicitaire (kit, non place : les panneaux procéduraux portent l'atlas des clubs) |

Palier du stade (`Core/StadiumPlan.cs`) : capacité < 15 000 / 30 000 / 50 000 donne 0 / 1 / 2 / 3 ; les recettes annuelles (8 M / 25 M / 100 M EUR) relèvent d'un palier au plus ; sans capacité documentee (plus de la moitié des clubs), les recettes decident seules. Palier 0 : stade actuel + tunnel ; 1 : + 4 tribunes d'angle, pylônes ; 2 : + toits ouverts sur les virages ; 3 : toits en porte-à-faux + second anneau derrière les virages. Réglage `stadium-modules` (PlayerPrefs, 0 = stade procédural seul, repli identique à avant).
Les apercus ne montrent que les modules (tribunes procédurales en beige approximatif, terrain en vert).
