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

- Formats : `.png`, `.jpg`, `.jpeg` ; 4 Mo maximum ; image carrée conseillée (affichée en « ajuster »).
- Ordre de recherche : identifiant, puis alias (`ClubData.logo`), puis extensions dans l'ordre ci-dessus.
- Sans image : insigne généré (initiales et couleur du club, ou teinte tirée du nom).
- Après ajout d'images : **Relire le dossier** dans l'écran, ou relancer le jeu.
- Règles de nommage et repli : `Core/Original/LogoPack.cs` (testé dans `BroadcastIdentityTests`).
