# Données ouvertes (joueurs, clubs, portraits)

Sources : Wikidata (CC0) pour identité, naissance, nationalité, poste, taille, carrière ; Wikimedia Commons pour les portraits
(CC0, domaine public, CC BY, CC BY-SA ; NC et ND exclues). Rien d'EA, SoFIFA, Transfermarkt ou Football Manager n'entre dans les
notes, valeurs ou portraits produits. Auteurs et licences : `ATTRIBUTIONS.md` (racine) et ligne « Photo : auteur, licence » du profil.

Chaîne : `.github/workflows/open-data.yml` (`tools/OpenData/fetch_open_data.py`, agent utilisateur descriptif, limité en débit,
mis en cache) publie `data/open-data` ; `tools/OpenData/Importer` (`dotnet run -c Release -- <dossier données> unity/Touchline/Assets/Touchline`)
fusionne via `Core/OpenDataImporter.cs` puis note tous les joueurs via `Core/OpenDataRatings.cs`.

Modèle de notes (v1, déterministe, graine = hachage de l'id joueur) : note = moyenne du championnat (constantes) + écart de richesse du club
(rang des revenus, ±5) + 4,5 × écart réduit du score (50 % niveau de carrière Wikidata : sélections, clubs de D1, clubs ; 50 % bruit) + courbe d'âge ;
potentiel = note + croissance par âge ; attributs = note + profil de poste (8 archétypes) + bruit, âge (physique), taille (jeu aérien), recentrés
sur la note ; valeur exponentielle de la note ; salaire hérité du jeu (voir limites).
