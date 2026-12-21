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
