# Rendu photoréaliste : lots, mesures, limites

Méthode : films de comparaison `film/pr0-court-start1-haute[-night]` (référence = main) puis `film/pr1<lettre>-…` (même graine 731, même début, qualité haute). Planches lues image par image (`broadcast-sheet.jpg`, `follow-sheet.jpg`). Aucune mesure sur Fold : seuls les films CI (rendu logiciel) et le comptage `budget-decor.txt` existent.

## Lot A/B 1 : pelouse et étalonnage (feat/photoreal-1)
Constat sur la référence : vert fluorescent, bandes de tonte tranchées (écart ~27 % en linéaire), les bandes vues de biais (plans de suivi) donnent des zones sombres à bord net.
Changements :
- `MatchArena.LightStripe/DarkStripe` : vert moins saturé, écart ~14 %.
- `BroadcastTurf.shader` : `TURF_GAIN` 1,14 à 1,06, `TURF_RICHNESS` 1,12 à 1,0, `TURF_MOW` 0,09 à 0,06.
- `BroadcastGrade.DaySaturation` 20 à 8.
- `MatchArenaBowl` : plus d'ombre portée de la coque le soir (film pr1b : aucune différence visible, -1 appel de rendu 42 à 41 ; la zone sombre de nuit venait des bandes, pas de la coque).
Résultat (films pr1a vs pr0) : jour, herbe naturelle (plus de fluo), bandes discrètes, joueurs et lignes inchangés ; nuit, même gain de couleur. Les bords de bande vus de biais restent tranchés (TURF_MOW) : à adoucir au lot suivant. Tests : compile + 3339/3371 EditMode verts, 0 échec (films/compile-photoreal-1, commit 3173414).
Coût : aucune passe ni appel en plus. Budget décor (qualité 2) : jour 79 872 triangles / 45 appels, nuit 76 928 / 42, identiques avant et après. Économie : matières et grading inchangés en structure (stripes et saturation plus sobres seulement).
Reste distinguable d'une vraie photo : joueurs sans peau ni tissu réalistes à courte distance, foule en cartes, pas de profondeur de champ en plan large, bords de l'ombre du toit.

## Lot 2 : plaques de pelouse, aberration, grain (feat/photoreal-2)
- `BroadcastTurf.shader` : lecture supplémentaire du détail à ~35 m (`TURF_PLAQUE_*`, force 0,35), `TURF_MACRO_STRENGTH` 0,4, `TURF_MOW` 0,045 : plan large plus naturel, gain modeste mais visible (films pr2a vs pr1a).
- `BroadcastGrade` (qualité haute seulement) : grain fin `FilmGrain` Thin2 0,14, aberration chromatique. Essai 1 : 0,12, franges jaune/bleu visibles aux coins et sur la foule, rejeté. Essai 2 : 0,05, franges discrètes (film pr2b). Le grain n'est pas distinguable sur les planches (JPEG) : effet subtil non démontré, gardé à faible intensité.
- Coût : 1 lecture de texture par pixel de pelouse, 2 passes post légères en qualité haute ; aucune en Économie/Normal. Budget décor inchangé : jour 79 872 tri / 45 appels, nuit 76 796 / 41. Tests : 3339/3371 verts, 0 échec (films/compile-photoreal-2, commit c688bc3 ; le commit suivant ne change qu'une constante).

## Foule : banque de sprites Blender (feat/photoreal-6)
- `tools/Blender/make_crowd_bank.py` : 32 spectateurs assis modélisés par script (ellipsoïdes, cylindres ; poses repos, applaudissements, bras levés, un bras, téléphone, mains au visage ; coiffures courtes, longues, bouclées, chauve, casquette ; écharpe), rendus par Cycles CPU en deux passes (masque tissu/cheveux/peau + ombrage avec occlusion ambiante). Sortie : `Resources/Rendering/CrowdBank/crowd_bank.bytes` (~124 Ko, gzip). `Runtime/CrowdBank.cs` recompose chaque place de l'atlas de `CrowdCards` aux couleurs du jeu (club, peau, cheveux) ; absent ou invalide : dessin procédural d'avant.
- Régénérer : `python3 -m venv v && v/bin/pip install bpy numpy && v/bin/python tools/Blender/make_crowd_bank.py unity/Touchline/Assets/Touchline/Resources/Rendering/CrowdBank/crowd_bank.bytes --samples 16 --preview apercu.png` (25 s sur 2 coeurs, bpy 5.3.1, graine fixe).
- Résultat (films hd2 vs hd0, jour et nuit) : supporters avec ombrage, têtes, poses variées, couleurs plus variées que les silhouettes plates d'avant ; gain visible mais modeste à l'échelle d'une tribune entière. Coût : aucun appel de rendu ni triangle en plus (atlas 1024x256 identique, composé au lancement du match, ~4 M échantillons). Budget décor inchangé. Tests 3366/3398, 0 échec (films/compile-photoreal-6).
- Essai sans gain, retiré : atlas des panneaux x4 (1024 px, +3 Mo de texture) : texte des panneaux indiscernable de l'atlas 256 px sur les films HD (hd3 vs hd2).
- Non retenus sans essai de code, déjà couverts ou invisibles : normal maps de maillot et ballon (maille, plis et panneaux du ballon existent déjà), herbe au plan serré (Grass004 photo déjà en place), décor d'horizon (hors champ des caméras du jeu).
## Outil de film HD et essais sans gain (feat/photoreal-5)
- `film/<nom>-hd…` : rendu 1920x1080, 2 s au plus (`CiMatchFilm`), pour juger les textures ; les films par défaut font 960x540. Référence HD de main : `film/hd0-court-hd-start1-haute[-night]` (images extraites avec `ffmpeg -ss 0.5 -i broadcast.mp4 -frames:v 1`).
- Essais jugés sans gain visible (aucun fusionné) : exposition de la tribune d'en face 1,45 à 1,2 et cartes de foule .92 à .78 (films pr3a), flou de fond 76-150 puis 55-120 m (pr3a, pr3b), dégradé vertical par supporter via texture de variation à 8 lignes (hd1 vs hd0 : foule identique à l'œil ; compile 3354/3386 verts). Les rectangles pâles de la tribune sont les dossiers de sièges vides (couleur du club recevant, ici blanc), pas des supporters.
- Ce qui reste distinguable d'une vraie photo (films HD) : foule faite de silhouettes en cartes et de torses simples, sièges vides très contrastés, peau et tissus des joueurs en matériaux lisses (pas de pores ni de tricot visibles), pelouse sans brins individuels au plan serré, panneaux LED plats, aucun décor d'horizon. Pistes non tentées faute de gain démontrable à ce stade : sprites de spectateurs rendus sous Blender (bpy 5.3.1 s'installe par pip), normal maps de maillot, décor d'horizon.

## Joueurs : tenue, ombrage cuit, albedo (feat/gfx-joueur-tenue)
Constat sur `hd0`/`gfx-j0` (pixels lus) : peau 246/207/164 et short blanc 229/227/216 au soleil comme a l'ombre. Sous l'exposition du match (+1,7 IL, ACES) un albedo de 0,5 a 0,9 sort sature : aucun modele d'ombre sur la peau claire ni sur les tenues claires, d'ou l'aspect plat.
- `tools/Blender/make_player_look.py` (bpy, ~1 min, puis `make_player_lods.py`) : short de football (ourlet 0,70 -> 0,635 m, evase) au lieu d'un cuissard, bord des chaussettes nivele, bords coupes de la peau rentres sous le tissu (deplacements de sommets seulement : indices, poids et formes de melange inchanges) ; occlusion ambiante Cycles multipliee dans `skin-*.png` et `hair-short.png`, et ecrite dans `kit-shade.png` (atlas commun maillot, short, chaussettes).
- Jeu : `KitTexture.Tone` (albedo L -> L/(1+2L) : blanc 0,9 -> 0,32, couleurs sombres presque inchangees) sur maillot, short, chaussettes ; `PlayerView.SkinTone` (peau claire x0,73 sRGB, moyenne x0,66, foncee x0,96) ; `KitTexture.Shade` multiplie l'ombrage cuit dans la texture de maillot, `kit-shade` sert de texture au short et aux chaussettes.
- Cout de rendu : aucun (memes shaders, memes passes, memes appels ; le short et les chaussettes echantillonnaient deja une texture blanche ; textures de peau de meme taille ; +1 texture 512 px non compressee, ~1 Mo).
