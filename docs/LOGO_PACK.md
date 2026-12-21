# Pack de logos

Le dépôt ne contient et ne télécharge aucun logo pour l'habillage TV. Vous pouvez y ajouter vos propres images,
comme un « logo pack » de Football Manager. Les images servent sur votre appareil seulement.

Dossier (affiché dans **Réglages > Pack de logos**, qui crée aussi les sous-dossiers) :
`<Application.persistentDataPath>/logos/` (Android : `Android/data/fr.personal.touchline.unity/files/logos/`).

| Sous-dossier  | Nom du fichier                                   | Exemples                               |
|---------------|--------------------------------------------------|----------------------------------------|
| `ligues/`     | identifiant de la compétition                    | `fra.1.png`, `eng.1.png`, `ucl.png`, `cup-fra.png`, `national.png` |
| `diffuseurs/` | nom du diffuseur en minuscules, `+` -> `plus`, autres signes -> `-` | `canal-plus.png`, `bein-sports.png`, `ligue-1-plus.png`, `dazn.png`, `tf1.png` |
| `clubs/`      | identifiant du club, ou nom de `ClubData.logo` sans dossier ni extension | `172.png` ou `team-172.png` |
| `sponsors/`   | nom du partenaire tel qu'affiché sur les panneaux, même règle que les diffuseurs | `cma-cgm.png`, `uber-eats.png`, `puma.png` |

- Formats : `.png`, `.jpg`, `.jpeg` ; 4 Mo maximum ; image carrée conseillée (affichée en « ajuster »).
- Ordre de recherche : identifiant, puis alias (`ClubData.logo`), puis extensions dans l'ordre ci-dessus.
- Panneau de l'interview 3D : logos du club, du diffuseur, de la compétition et des partenaires en mosaïque ; chaque case sans image garde le nom en lettres. Le micro porte le logo du diffuseur s'il existe.
- Sans image : blason original généré livré pour certains clubs (`Resources/Logos`, `tools/OpenData/make_crests.py`), sinon insigne généré (initiales et couleur du club, ou teinte tirée du nom). Les logos officiels (clubs, compétitions) sont de retour dans `Resources/Logos` sur décision du propriétaire ; les droits des tiers restent inchangés. Ordre de chargement des blasons de club : pack du joueur, puis `Resources/Logos`, puis insigne généré.
- Après ajout d'images : **Relire le dossier** dans l'écran, ou relancer le jeu.
- Règles de nommage et repli : `Core/Original/LogoPack.cs` (testé dans `BroadcastIdentityTests`).
