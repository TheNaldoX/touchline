# Données ouvertes (joueurs, clubs, portraits)

Sources : Wikidata (CC0) pour identité, naissance, nationalité, poste, taille, carrière ; Wikimedia Commons pour les portraits
(CC0, domaine public, CC BY, CC BY-SA ; NC et ND exclues). Les portraits et les données ajoutées par ce lot n'utilisent ni EA, ni SoFIFA, ni Transfermarkt. Les notes existantes sont conservées, sauf remplacement par les notes EFEM.club (voir plus bas). Auteurs et licences : `ATTRIBUTIONS.md` (racine) et ligne « Photo : auteur, licence » du profil.

Chaîne : `.github/workflows/open-data.yml` (`tools/OpenData/fetch_open_data.py`, agent utilisateur descriptif, limité en débit,
mis en cache) publie `data/open-data` ; `tools/OpenData/Importer` (`dotnet run -c Release -- <dossier données> unity/Touchline/Assets/Touchline`)
fusionne via `Core/OpenDataImporter.cs` puis note tous les joueurs via `Core/OpenDataRatings.cs`.

Modèle de notes ouvert (v1, utilisé seulement pour les joueurs ajoutés ou sans note ; déterministe, graine = hachage de l'id joueur) : note = moyenne du championnat (constantes) + écart de richesse du club
(rang des revenus, ±5) + 4,5 × écart réduit du score (50 % niveau de carrière Wikidata : sélections, clubs de D1, clubs ; 50 % bruit) + courbe d'âge ;
potentiel = note + croissance par âge ; attributs = note + profil de poste (8 archétypes) + bruit, âge (physique), taille (jeu aérien), recentrés
sur la note ; valeur exponentielle de la note ; salaire hérité du jeu (voir limites).

## Notes EFEM.club

Notes EFEM.club utilisées avec l'accord de l'auteur du site (accord reçu par e-mail par le propriétaire du projet, décembre 2026).

Chaîne : `tools/OpenData/fetch_efem.py` (workflow `efem-fetch.yml`, agent utilisateur avec l'URL du dépôt et « permission granted by site author », 1 requête/s, cache, reprise,
robots.txt respecté : pas de `/api/`) cherche chaque joueur des ligues du jeu par nom via `/.well-known/search`, confirme par club, âge (±1 an) et nom, puis lit la page joueur.
Résultats sur la branche `data/open-data` (`efem/efem-players.json`). `Core/EfemRatings.cs` convertit : note du jeu = droite CA EFEM -> note (moyenne et écart-type des joueurs appariés conservés) ;
chaque attribut du jeu = moyenne pondérée d'attributs EFEM (0-100), conservé relativement à la CA autour de la nouvelle note (pente 0,9) ; potentiel = moyenne des potentiels EFEM max et prédit.
Les joueurs non appariés gardent leur note actuelle ; les 15 joueurs ajoutés sans note sont notés par le modèle ouvert (`OpenDataRatings`), qui n'est plus appliqué globalement.
Crédit : `ATTRIBUTIONS.md` et libellé d'évaluation du profil (« Notes : EFEM.club (avec autorisation) »).
