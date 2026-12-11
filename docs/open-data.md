# Données ouvertes (joueurs, clubs, portraits)

Sources : Wikidata (CC0) pour identité, naissance, nationalité, poste, taille, carrière ; Wikimedia Commons pour les portraits
(CC0, domaine public, CC BY, CC BY-SA ; NC et ND exclues). Les portraits restent issus de Wikidata/Commons. Depuis le lot EA + Transfermarkt (section « EA SPORTS FC 27 et Transfermarkt » ci-dessous), les notes viennent d'abord d'EA, puis d'EFEM.club, puis du modèle ouvert. Auteurs et licences : `ATTRIBUTIONS.md` (racine) et ligne « Photo : auteur, licence » du profil.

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

## Notes FMInside

Notes FMInside utilisées avec l'accord de l'auteur du site (accord reçu par e-mail par le propriétaire du projet, décembre 2026).

État : https://fminside.net répond HTTP 403 (page « Sorry, you have been blocked » de Cloudflare) aux requêtes automatisées issues des exécuteurs GitHub Actions, avec un agent utilisateur descriptif ;
robots.txt n'interdit pas les chemins mais déclare `ai-train=no, use=reference`. Aucun contournement n'est tenté : l'intégration attend un export fourni par l'auteur
(CSV ou JSON, par exemple `tools/OpenData/fminside-export.*`) ou une exemption Cloudflare pour l'agent utilisateur `TouchlineOpenData`. Règle de fusion prévue : FMInside d'abord pour attributs et potentiel s'il est plus riche, sinon EFEM ; écarts > 5 points journalisés.

Crédit : « Notes : EFEM.club / FMInside (avec autorisation) ».

## EA SPORTS FC 27 et Transfermarkt (v2, projet personnel)

Touchline est un projet personnel, hors ligne, non distribué. Le propriétaire a décidé de fonder la base sur deux jeux de données qu'il fournit (non versionnés dans le dépôt, jamais committés) :
`players.csv` (EA SPORTS FC 27, jeu de données communautaire, 17 849 joueurs masculins ; aucune colonne de potentiel) et `datalake/transfermarkt/*.csv` (jeu de données salimt/football-datasets, instantané de septembre 2025).
Notes : EA SPORTS FC 27 (jeu de données communautaire), valeurs et carrières : Transfermarkt (jeu de données salimt/football-datasets).

Chaîne : `tools/DbImport` (`dotnet run -c Release -- <players.csv> <dossier transfermarkt> unity/Touchline/Assets/Touchline [rapport.md]`) ; à relancer sur la base de `feat/open-data-db` (l'importeur est déterministe). Logique testée dans `Core/EaFcMapping.cs`, `Core/EaTmMatching.cs`.
Le rapport (clubs appariés, clubs sans équivalent, moyennes par championnat, échantillon) est `tools/DbImport/Reports/ea-tm-report.md`.

Précédence : EA d'abord ; EFEM (ou le modèle ouvert) seulement pour les joueurs absents d'EA ; photos Wikidata et crédits conservés (portraits rattachés à l'identifiant conservé du joueur).
- Clubs : appariement un pour un par joueurs communs (nom compatible + date de naissance) et similarité du nom (jetons, abréviations, préfixes), rapport complet. Les clubs EA sans équivalent sont ajoutés dans de nouveaux championnats au calendrier généré (section « Championnats ajoutés » ci-dessous) ; ceux qui n'en forment pas un restent listés dans le rapport.
- Effectifs : pour un club apparié, effectif = joueurs EA (36 maximum, 3 gardiens au moins) ; un joueur existant apparié (identifiant, photo, numéro conservés, même s'il change de club) garde son identifiant ; les nouveaux ont l'identifiant `ea-<player_id>`. Les anciens joueurs non appariés ne sont gardés que pour atteindre 22 joueurs, couvrir un poste (gardien, défense, milieu, attaque), ou s'ils portent un portrait, une référence salariale ou une référence de joueur libre. Les clubs sans équivalent EA gardent leur effectif.
- Note = note EA (30-94) : l'échelle du jeu est l'échelle EA, sur laquelle le moteur a été calibré. Attributs : les 34 attributs détaillés EA et les 6 notes de carte (`pac sho pas dri def phy`) sont repris tels quels (table `EaFcMapping.Direct`), soit les 40 clés du jeu. `AttributeSlope` (1 = valeurs EA brutes) permet d'aplatir le profil si la calibration l'exigeait ; il vaut 1 (voir les rapports de calibration).
- Postes : voir « Postes et familiarité » ci-dessous ; groupe GB/DEF/MIL/ATT du poste principal. Pied : EA. Naissance : EA.
- Transfermarkt : fusion par date de naissance exacte et nom compatible (ou club proche + nationalité). Apporte valeur de marché (dernière cotation), échéance de contrat (`contractUntil`, retenue seulement si >= 2027 : un contrat plus ancien est un instantané périmé ; utilisée à l'initialisation des contrats IA), sélections et buts en équipe nationale (`caps`, `capGoals` : plus grand nombre de matchs d'une équipe nationale, approximation), propension aux blessures (`injuryProneness` : jours manqués par an sur 21/22-25/26, 25 j/an = 1,0, borné 0,6-1,6 ; donnée enregistrée, pas encore lue par le moteur), taille. Les fichiers `transfer_history` et `player_performances` sont des pointeurs Git LFS dans le dossier fourni : l'historique est obtenu par le workflow `career-history` (section « Historique réel »).
- Valeur : cotation Transfermarkt si le joueur est apparié ; sinon régression `ln(valeur) = a + b*note + c*max(0,age-29) + d*max(0,22-age)` ajustée sur les joueurs EA appariés (coefficients dans le rapport).
- Potentiel (aucune source) : `PotentialModel` (v1). `potentiel = note + marge(age) * facteur_championnat * (0,35 + 0,30 * u) + bonus_valeur`, plafonné à note + 22 et 94 ; marge = croissance par âge de `OpenDataRatings.AgeGrowth` (14 à 18 ans, 0 après 27 ans) ; facteur_championnat 1 pour les cinq grands championnats, 0,92 autres D1, 0,85 D2, 0,8 en dessous ; u = aléa déterministe (hachage de l'identifiant) ; bonus_valeur = 0,8 * min(14, max(0, note impliquée par la valeur - note)) * poids d'âge (1 jusqu'à 21 ans, nul à partir de 27 ans), la note impliquée étant l'inverse de la courbe de valeur. 30 ans et plus : potentiel = note. Un jeune cher obtient donc un potentiel élevé.
- Salaires (hebdomadaires) : `WageModel`. Brut = moyenne géométrique d'une courbe de note (7 850 * exp(0,23 * (note - 70))) et du salaire déduit de la valeur ; puis l'effectif du club est mis à l'échelle pour que la masse salariale annuelle vaille 35 % des revenus du club (facteur borné 0,4 à 2,5), ce qui donne la richesse du club. Les références salariales publiées (MLSPA, estimations Capology) sont conservées.
- Provenance : `ratingProvider` « EA SPORTS » / « FC 27 », `valueUrl` Transfermarkt ; libellé d'évaluation : « Notes : EA SPORTS FC 27 (jeu de données communautaire), valeurs et carrières : Transfermarkt (jeu de données salimt/football-datasets) ».

## Championnats ajoutés (feat/db-complete)

Le moteur sait générer un aller-retour (`Career.ScheduleLeague`) quand un championnat n'a aucun calendrier publié ; un championnat ajouté n'a donc ni `publishedFixtures` ni fixtures dans `database.json`.
Neuf championnats, 119 clubs (115 EA sans équivalent, 4 clubs du groupe « europe » rattachés à leur championnat réel) : `ger.3` 3. Liga (20, formats double), `swe.1` Allsvenskan (16), `nor.1` Eliteserien (16), `pol.1` Ekstraklasa (18),
`den.1` Superliga danoise (12, `split22`), `rou.1` SuperLiga roumaine (16), `kor.1` K League 1 (12, `split33`), `ind.1` Indian Super League (11, nombre impair : un exempt par journée), `irl.1` Premier Division irlandaise (10, `quadruple`).
Composition = celle du jeu de données EA (instantané du 12/09/2026), pas la saison réelle. Les clubs « europe » (AGF, FC København, FC Midtjylland, FC Nordsjælland, Bodø/Glimt, Lillestrøm, Brann, Viking, Jagiellonia, Lech, Mjällby, Craiova) deviennent jouables dans leur championnat.
- Niveau : revenu médian du championnat (M€) 3. Liga 6, Allsvenskan 11, Eliteserien 12, Ekstraklasa 10, Superliga 14, SuperLiga 8, K League 1 12, ISL 4, Irlande 2,5 (repères du jeu : bel.1 20, por.1 19, ger.2 12, aut.1 9, ita.2 8, sco.1 7, eng.3 5). Revenu du club = médiane x 6^(0,5 - rang/(n-1)) selon la force des 14 meilleurs EA (`LeagueRevenueModel`, testé) : de ~2,45x à ~0,41x ; équipes réserves 0,4x. La richesse suit : la masse salariale est mise à 35 % des revenus (`WageModel`). La « réputation » d'un club n'existe pas comme champ : elle découle du niveau du championnat (`tier`, potentiel) et du revenu.
- Promotion et relégation : seulement dans une pyramide existante, `ger.2` / `ger.3` (2 montées directes, le 3e contre le 16e de 2. Bundesliga, règle `provisionalRules`, les réserves ne montent pas). Les autres championnats sont à une division : pas de montée ni de descente. Coupes nationales `cup-<pays>` créées automatiquement (noms dans `DomesticCups.cs`).
- `LeagueData.outsideEurope` (K League, ISL) : ces championnats ne qualifient aucun club aux compétitions européennes générées (saisons 2027 et suivantes).
- Données manquantes : pas de stade ni de capacité (champ « non documenté »), pas de logo (initiales), couleur et sigle générés.
- Non ajoutés (EA : un seul club ou championnats trop petits) : HJK (Finlande), PAOK (Grèce), Qarabağ, Ludogorets, APOEL, Buriram United, Dynamo Kyiv, Al Ain ; CONMEBOL (Bolivie, Paraguay, Venezuela) : Always Ready, Bolívar, Cerro Porteño, Deportivo La Guaira, Libertad, UCV FC, Blooming, Carabobo, Caracas, Independiente Petrolero, Olimpia, Puerto Cabello, Recoleta.

## Effectifs et corrections de cohérence

- Clubs sans EA dont l'effectif dépasse 36 (ESPN : clubs brésiliens, japonais, chiliens, équatoriens, sud-africains, 2 clubs « europe ») : réduits à 30 par `SquadTrim` (portraits, références salariales et joueurs libres conservés, 3 gardiens, 8 défenseurs, 8 milieux, 5 attaquants au moins, 5 meilleurs jeunes par potentiel, puis les mieux notés) : 43 clubs, 558 joueurs retirés.
- Un club EA avec moins de 2 attaquants (EA classe les ailiers en RM/LM/CAM) reçoit ses meilleurs joueurs ayant ST/CF/LW/RW parmi leurs postes, jusqu'à 3 (17 joueurs, 6 clubs dont Leicester City : Burns, Chaplin, Mavididi). Aucun joueur généré.
- Doublons de nom et d'année de naissance dans un club : on garde le joueur EA, sinon la meilleure note, et le portrait suit.
- Contrôles du rapport : 29 -> 0 problème.

## Historique réel (transferts et saisons)

Workflow `.github/workflows/career-history.yml` : télécharge `transfer_history.csv` et `player_performances.csv` (Git LFS, `media.githubusercontent.com`, dépôt public salimt/football-datasets), `tools/OpenData/build_career_history.py` les réduit aux joueurs du jeu (identifiant `tmId`), publie `career/career-history.json.gz` sur `data/open-data` (2,7 Mo : 13 849 joueurs, 111 834 transferts, 160 198 saisons-clubs). `tools/DbImport` (4e argument : dossier contenant ce fichier) écrit `Resources/Data/career-history.bytes` (texte tabulé gzip, `Core/RealCareerHistory.cs`).
Transferts : date, club de départ et d'arrivée, frais (0 = libre ou inconnu), type. Saisons : une ligne par saison et club, toutes compétitions cumulées (matchs = apparitions sur le terrain, buts, passes, minutes) ; les équipes nationales sont écartées en ne gardant que les clubs présents dans les transferts du joueur.
Affichage : carte « HISTORIQUE RÉEL » de l'onglet « Sources et fiabilité » du profil joueur, en lecture seule. Il n'alimente pas d'historique de statistiques de carrière (aucun modèle compatible dans cette branche) ; il ne change ni contrat ni valeur. Données de septembre 2025.

## Postes et familiarité (feat/positions)

Modèle : `PlayerData.positions` (ordonné, le premier est le poste principal) + `PlayerData.positionLevels` (une lettre par poste : N naturel, A accompli, C compétent ; vide = ancien format, principal naturel et autres accomplis). `PlayerData.Familiarity(role)` donne la lettre, `Fit(role)` le multiplicateur : `PositionFamiliarity.FitNatural` 1, `FitAccomplished` 0,95, `FitCompetent` 0,9 (hors répertoire : 0,86 même ligne, 0,65 sinon, 0,25 gardien). Le moteur applique `0,86 + Fit * 0,14` aux attributs en match ; la composition automatique, le remplacement par l'entraîneur délégué et l'IA adverse classent par `note * Fit`.
Attribution (`Core/PositionFamiliarity.Assign`, `tools/DbImport`) : poste principal = poste Transfermarkt détaillé (`player_profiles.position`, plus fiable pour ailiers et latéraux) s'il est apparié, sinon poste EA ; poste principal EA s'il diffère et alternatifs EA = accomplis ; voisins directs du poste principal = compétents (RB-RWB, LB-LWB, RWB-RM, LWB-LM, CDM-CM, CM-CAM, CAM-CF, CF-ST, RM-RW, LM-LW, CAM-RM/LM) ; un défenseur central reçoit LB (pied gauche) ou RB (pied droit) en compétent. Maximum 7 postes.
Garde-fous : un club avec moins de 3 attaquants (6 défenseurs) rattache ses meilleurs joueurs ayant un poste d'attaque (de défense) parmi leurs postes. Rapport : ligne « Composition des clubs EA » de `tools/DbImport/Reports/ea-tm-report.md`.
Interface : pastilles vertes, jaunes et orange du profil joueur ; liste de remplaçants de l'onglet tactique et du banc en match indiquent « Poste : naturel / accompli / compétent ».
