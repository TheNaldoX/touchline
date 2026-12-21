# Photos : joueurs, stades, villes

Fiche joueur : photo du joueur. Fiche club : bandeau de la ville et photo du stade. Tout est embarqué dans l'APK, affichage automatique,
aucun import manuel. Sans photo : initiales et insigne habituels, aucun cadre vide, aucune erreur.

## Sources et licences
- Wikidata (CC0) : image (P18) du joueur, du stade (P115 du club, puis P18) et de la ville (P131 du stade, sinon P159 du club, sinon P131 de P131 ; bannière P948 d'abord, sinon P18).
- Wikimedia Commons : licence, auteur et page lus par l'API (`extmetadata`). Retenues : CC0, domaine public, CC BY, CC BY-SA. NC, ND, « non libre » et licence illisible sont écartées
  (`fetch_photos.py` à la récupération, `Core/PhotoLicense` à la lecture de l'index).
- Crédits : écran **Paramètres > Crédits des photos** (pages, recherche) ; légende discrète sous chaque photo ; liste complète : `docs/PHOTO_CREDITS.md` et `ATTRIBUTIONS.md`.

## Identification (aucune donnée inventée)
- Joueurs : identifiant Transfermarkt `tmId` -> Wikidata (la propriété est retrouvée par son libellé « Transfermarkt player ID », jamais codée en dur) ; identifiants `wp-Q…` ; sinon libellé anglais + date de naissance exacts, résultat unique.
  Un `tmId` partagé par plusieurs éléments, ou un homonyme exact, ne reçoit pas de photo.
- Clubs : table `clubs` de `data/open-data:open-players.json`, puis noms de `stadiums/wikidata-stadiums.json` (égalité normalisée, ou similarité >= 0,85 confirmée par le nom du stade), puis libellé anglais unique d'un club de football.

## Format
`Resources/Data/photos-index.txt` (TextAsset, tabulations) : `#touchline-photos<TAB>1`, lignes `B<TAB>archive<TAB>octets`, puis
`P|S|C<TAB>idJeu<TAB>QID<TAB>archive<TAB>offset<TAB>longueur<TAB>auteur<TAB>licence<TAB>titre Commons[<TAB>lieu]` (P joueur, S stade, C ville ; `lieu` obligatoire pour S et C).
Les JPEG sont concaténés dans `StreamingAssets/Photos/players-N.bin` et `venues-N.bin` (chaque fichier < 50 Mo). Un élément partagé (même ville pour plusieurs clubs) n'est stocké qu'une fois.
Joueurs : carré 160 px (recadrage haut des portraits), JPEG qualité 70. Stades et villes : 640 x 360, qualité 66.

## Lecture (Runtime)
`PhotoArchive` + `PortraitStore` : accès aléatoire (offset, longueur), une texture à la fois par photo demandée, cache LRU (24 joueurs, 4 lieux), libération des lieux à la fermeture de la fiche.
Android : StreamingAssets est dans l'APK, lisible par `UnityWebRequest` seulement (doc Unity) ; chaque archive est copiée une fois dans `persistentDataPath/photos` (`DownloadHandlerFile`, sans passer par la mémoire),
puis lue par `FileStream`. Tant que la copie n'est pas finie (premier lancement), les photos sont absentes (repli). Espace disque : la taille des archives en plus de celle de l'APK.

## Régénérer
1. Pousser une branche `photos/<nom>` (ou lancer le workflow `photos`) : `tools/OpenData/fetch_photos.py` (un seul workflow Wikimedia à la fois, groupe de concurrence `wikimedia-api`, agent descriptif, cache) publie `data/photos-<run>` :
   `photos-index.txt`, `players-N.bin`, `venues-N.bin`, `report.md`, `entities.json`.
2. Copier `*.bin` dans `unity/Touchline/Assets/StreamingAssets/Photos/` et `photos-index.txt` dans `unity/Touchline/Assets/Touchline/Resources/Data/`, puis
   `python3 tools/OpenData/make_photo_credits.py <index> docs/PHOTO_CREDITS.md`.
3. Tests : `python3 -m unittest test_fetch_photos` (dans `tools/OpenData`) et `PhotoIndexTests` (Core).

## Limites
- Les photos sont ce que Wikidata fournit : couverture inégale (joueurs peu connus, petits clubs), cadrage variable, quelques images anciennes.
- Aucune photo n'est ajoutée si l'identification n'est pas certaine.
