# tools/Blender/cine : cinematiques pre-calculees

Images rendues par Cycles (CPU, module `bpy` 5.3.1 installe par pip), jouees en video dans le match a la place de la vue 3D.
Tout est genere par script : aucune ressource externe, aucun logo, aucun visage.

## Ce qui passe pour une photo, et ce qui ne passe pas (essais du 2026-12-27)
- Passe : ballon, filet, poteaux, brins de pelouse, tribune et public dans le flou de profondeur, points lumineux flous.
- Ne passe pas : un personnage net. Essai fait avec le joueur du jeu (MakeHuman, CC0) rendu par Cycles avec sa texture de peau
  et de la diffusion sous la peau, plan poitrine : peau lisse, visage de mannequin, cheveux en casque, maillot sans plis
  (`tools/Blender/Previews/cine-essai-humain.jpg`). Sans scan de peau ni capture de visage sous licence libre, aucun plan ne
  montre donc de joueur net. Les plans sont cadres sur ce qui passe ; le public n'existe que flou (volumes simples).

## Fichiers
| Fichier | Role |
|---|---|
| `cine_scene.py` | Scene : cage aux cotes reglementaires, filet en polylignes deforme par image (pas de simulation de tissu), ballon a 32 panneaux, pelouse en brins, tribune, public anime, eclairage de nuit (rampes) ou de jour (ciel Nishita). |
| `render_goal.py` | Plans de la cinematique de but (`SHOTS`) et rendu : `still` (une image) ou `frames` (toutes, reprise possible : une image deja ecrite est sautee). `--mask` rend le masque de teinte. |
| `assemble.sh` | Video VP8 `.webm` : rendu a gauche, masque a droite ; affiche la ligne a mettre dans `Resources/Data/cine-index.txt`. |

## Refaire la cinematique de but (nuit)
```
python3 -m venv v && v/bin/pip install bpy numpy
v/bin/python tools/Blender/cine/render_goal.py frames images --samples 40
v/bin/python tools/Blender/cine/render_goal.py frames images --samples 40 --mask --no-hair
tools/Blender/cine/assemble.sh images unity/Touchline/Assets/StreamingAssets/Cine/but-nuit.webm
```
Un seul rendu a la fois : la pelouse en brins prend environ 4 Go de memoire, deux rendus ensemble sont tues par le systeme.

## Cout mesure (2 coeurs, sans carte graphique, 960 x 540, 40 echantillons, debruitage)
| Plan | Par image |
|---|---|
| a : impact dans le filet, ralenti x5 (48 images) | 46 s |
| b : derriere le but au ras de la pelouse, avec brins (40 images) | 65 a 80 s |
| c : lucarne et tribune (36 images) | 55 s |
| masque de teinte, sans brins | 9 s |

Total de la cinematique (124 images) : environ 2 h de rendu et 20 min de masques. Les brins de pelouse ne sont calcules que
pour le plan qui les montre (`hair=True` dans `SHOTS`).

## Couleurs des equipes
Les objets a teinter sont rendus en gris neutre et portent la propriete `tint` (1 = couleur principale, 2 = secondaire ;
public : attribut `teinte` par sommet). La passe `--mask` les rend en rouge et en vert sur fond noir, avec le meme flou.
Dans le jeu, `Rendering/CineTint` multiplie le rendu par la couleur du maillot de l'equipe qui marque (rouge) et par celle
de son lisere (vert). Une seule video sert donc a tous les clubs.

## Ajouter une cinematique
1. Ajouter ses plans dans `render_goal.py` (ou un script voisin) ; garder tout personnage hors de la zone nette.
2. Rendre, assembler, poser le `.webm` dans `StreamingAssets/Cine/` et sa ligne dans `Resources/Data/cine-index.txt`.
3. Le jeu choisit le fichier par son nom (`GoalCinematic.ClipName`) : `but-nuit`, `but-jour`.
