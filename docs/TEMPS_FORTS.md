# Temps forts : calage du direct

Retour sur l'APK 1.05 : « les temps forts sont souvent mal timés, on rate le début ». Ce document donne la cause, la correction et les mesures.

## Cause
`Runtime/MatchBroadcast.cs` choisissait ce qui est montré en réagissant à l'état courant du match : le direct s'ouvrait quand le ballon partait déjà vers la surface, quand un joueur était déjà en position de tir, ou sur l'événement « tir » lui-même. Entre deux fenêtres le match avance à x60 (tableau de bord) ; rien ne regardait en avant. Mesuré sur 24 matchs : le tir arrive 1,3 s (médiane) après l'ouverture, 68,5 % des tirs moins de 3 s après, 9 % des fenêtres s'ouvrent ballon déjà frappé. Second défaut trouvé en mesurant : 45 retours au tableau de bord par match duraient moins de 0,75 s réelle (une coupure de 30 s de match à x60 dure une demi-seconde), soit un flash entre deux séquences.

L'affichage n'était pas en cause : à l'ouverture, `MatchArena` remet déjà à zéro les poses et coupe la caméra sur l'action (pas de rattrapage).

## Correction
- `MatchSimulation.Fork()` (Core) : copie indépendante du match (état copié en profondeur par `SaveClone`, même effectif). Avancée seule, elle joue exactement la suite.
- `MatchBroadcast` fait jouer cette copie en avance (13 s de match à x1 : 8 s de contexte, 4 s d'enchaînement, 1 s de marge) avec les mêmes règles de sélection. Quand la copie ouvre un temps fort à l'instant T, le match affiché ouvre le direct avant :
  - début = récupération du ballon moins 1,5 s, ou remise en jeu moins 1,5 s, borné entre T - 8 s et T - 3 s ;
  - coup de pied arrêté (corner, coup franc dangereux, penalty, engagement) : pas de retour en arrière, la mise en place déjà montrée est le début ;
  - le contexte suit la vitesse du direct jusqu'à x3 (24 s de match à x3, soit 8 s réelles).
- Deux temps forts séparés de moins de 4 s de match s'enchaînent sans repasser par le tableau de bord.
- Le tableau de bord reste au moins 1 s réelle avant un temps fort connu d'avance : l'horloge attend, rien n'est sauté.
- La copie est vérifiée à chaque pas (empreinte : graine, ballon, joueurs, score, événements). Une consigne, un remplacement ou la reprise de la seconde période la font repartir du match affiché ; pendant ce court rattrapage l'ancienne sélection réactive sert de repli.
- Vue « Match complet » : aucune copie.

Le match joué ne change pas : la copie ne touche ni l'état ni la graine du match affiché (tests `WatchingHighlightsPlaysTheSameMatchAsTheFullView`, `FullMatchDurationTests`). Coût : un second pas de simulation par pas affiché (environ 50 µs sur PC), une copie d'état de 0,4 ms à chaque reprise.

## Mesures
`tools/Calibration -- --highlights 24 1` (24 matchs entiers, graine 1, temps forts, x1, chrono calme x60, images de 1/60 s).

| Mesure | Avant (main a9bab537) | Après |
|---|---:|---:|
| ouverture -> tir, médiane (s) | 1,30 | 9,20 |
| ouverture -> tir, p10 / p90 (s) | 0,00 / 6,00 | 5,00 / 17,90 |
| tirs moins de 3 s après l'ouverture (%) | 68,52 | 0,00 |
| tirs dont l'action a commencé avant l'ouverture (%) | 82,78 | 0,00 |
| début d'action manqué par tir (s, contexte plafonné à 8 s) | 4,71 | 0,00 |
| ouvertures ballon déjà frappé (%) | 9,14 | 0,00 |
| ouverture -> but, moyenne (s) | 3,83 | 11,26 |
| dernier tir -> fermeture, moyenne (s) | 6,27 | 6,29 |
| fenêtres par match | 85,71 | 73,33 |
| retours au tableau de bord de moins de 0,75 s réelle, par match | 45,46 | 0,08 |
| durée réelle du match à l'écran (min) | 10,36 | 17,01 |

Autres réglages (12 matchs, avant -> après) :

| Réglage | ouverture -> tir, médiane (s) | tirs < 3 s (%) | flashs par match | durée à l'écran (min) |
|---|---:|---:|---:|---:|
| Moments clés, x1 | 1,90 -> 8,90 | 64,79 -> 1,25 | 3,50 -> 0,00 | 3,19 -> 5,64 |
| Temps forts étendus, x1 | 6,80 -> 18,20 | 22,22 -> 0,00 | 115,17 -> 0,25 | 31,94 -> 42,96 |
| Temps forts, x3, chrono x120 | 1,30 -> 17,50 | 66,30 -> 0,00 | 63,83 -> 0,00 | 3,81 -> 8,54 |

Le 1,25 % restant en moments clés : tirs faibles (non retenus) suivis d'un montant, la fenêtre s'ouvre 3 s avant le montant.

## Limites
- Un match en temps forts dure 17 min au lieu de 10 à x1 : c'est le prix du contexte. Réglages : `MaxContext`, `MinContext`, `BridgeGap` dans `MatchBroadcast`.
- Après une consigne du manager, le temps fort qui tombe dans les 13 s suivantes peut encore s'ouvrir sans contexte.
- La fin d'une fenêtre n'a pas changé (5 s après un tir, 7 s après un but, puis replay et cérémonie).
