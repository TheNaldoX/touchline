# Centre des données

Écran « Données » (menu Équipe) : l'analyse d'un département data de club, calculée uniquement depuis les données réelles du jeu. Ce document liste l'existant (audit du 2026-12-21), les manques et le plan de lots, puis chaque formule.

## Contraintes

- Le moteur de match ne change pas : l'enregistrement passe par un observateur passif (`MatchDataCapture.Sample`, appelé après chaque pas de `MatchSimulation.Advance`). Il lit `MatchState`, n'appelle jamais `Roll()`. Preuve : `tools/Calibration -- 100 1` identique avant et après (`diff` vide).
- Seuls les matchs du club dirigé passent par le moteur. Les autres clubs n'ont que des scores et des lignes joueurs estimées (`AiMatchStats`) : aucune donnée détaillée (xG, pressing, chaleur) n'existe pour eux. L'écran le dit.
- Données dérivées et compactes. Les anciennes sauvegardes se chargent sans erreur (champs ajoutés avec valeur par défaut, `CareerWorld.dataCenter`, `MatchState.data`).

## Existant (audit)

| Domaine | Où | Contenu | Limite |
|---|---|---|---|
| Stats de match d'équipe | `TeamMetrics` (`MatchState.metrics`), `MatchAnalysisUI.MatchStatistics` | possession, tirs, xG, passes, largeur, ligne, récupérations hautes, centres, corners, fautes, contre-attaques | perdu à la fin du match, sauf `MatchSummary` |
| Résumé de match | `MatchSummary` (40 derniers) | buts, tirs, cadrés, possession, xG, buteurs, homme du match | pas de zones, pressing, phases arrêtées, une saison environ |
| Carte des tirs et chaleur d'un match | `MatchMaps`, `MatchStoryUI` (onglet Cartes) | tirs avec issue et xG ; chaleur par actions marquantes (événements) | un seul match, jamais conservé ; chaleur sans les passes |
| Notes de match | `PlayerStats.Rating`, `MatchNotes` | note 0-10 par poste, journal du club géré, agrégats par compétition | pas de lecture par 90 min ni percentiles |
| Statistiques joueurs | `PlayerStatLine`, `AiMatchStats`, `LeagueLeaders` | matchs, minutes, buts, passes, passes clés, tacles, notes ; autres clubs estimés | pas de xG/xA individuel, pas de par 90 |
| Historique joueur | `PlayerStatHistory`, `RealCareerHistory` | saisons du jeu et saisons réelles importées | |
| Radar de scouting | `PlayerRadar`, `RadarChartElement`, `PlayerComparisonUI` | huit axes d'attributs, fourchettes du recruteur | attributs, pas rendement en match |
| Rapport d'adversaire | `OppositionReport`, `PrematchBriefing` | style, formation, forces/faiblesses, joueurs clés, conseils | n'utilise pas les matchs passés contre lui |
| Après-match | `MatchAssistant.ChanceReview`, `MatchStoryUI` | revue des occasions, homme du match | pas de courbe d'xG, pas de comparaison à la moyenne |
| Santé | `Injuries`, `InjuryProneness`, `RelapseFactor`, `Medical()` | blessures, rechutes, fragilité | pas de charge ni de fatigue cumulée lisibles |
| Recrutement | `RecruitmentIntelligence`, `UndervaluedTargets`, `SearchByAttribute` | cibles sous-évaluées, recherche par attribut, comparateur | pas de rendement par prix |
| Objectifs et saison | `BoardObjectives`, `SeasonStory`, `ClubHistory` | objectifs du conseil, archive des saisons | pas de projection |
| Outils d'audit moteur | `tools/Calibration` (`DecisionAuditObserver`, `CounterObserver`, ...) | observateurs lecture seule hors jeu | non embarqués dans le jeu |
| Export | `ShareImage`, `ShareCardsUI` | planche PNG 1080x1350 et feuille de partage Android | pas de CSV |

## Manques par rapport à un département data

- Analystes de performance : historique d'équipe sur plusieurs saisons, xPoints, PPDA, inclinaison, réseau de passes, chaleur positionnelle, phases arrêtées.
- Scouts data : métriques par 90 min, percentiles par poste, rendement par prix, joueurs similaires.
- Préparation physique et santé : charge de match et d'entraînement, fatigue cumulée, risque estimé, rotation.
- Aide à la décision : rapport d'adversaire nourri par les confrontations, rapport d'après-match, projection de fin de saison.

## Plan de lots (une branche `feat/centre-donnees-N`, une PR chacun)

1. Socle et section Équipe : observateur passif, lignes de match, xG/xPoints, PPDA, inclinaison, tirs par zone, phases arrêtées, chaleur d'équipe, réseau de passes (duos), filtres saison / compétition / période.
2. Section Joueur : par 90 min, percentiles vs poste et championnat, charge de jeu, régularité, rendement, similaires, chaleur individuelle.
3. Préparation physique et santé.
4. Adversaire et après-match.
5. Recrutement data, comparateur.
6. Tendances saison, projection, export (image via `ShareImage` ; CSV seulement si une API d'écriture existe).

## Formules (lot 1)

Toutes les valeurs sont vues du club dirigé (côté 0). Repère d'équipe : x vers le but adverse, z retourné pour le camp qui attaque vers -x, inversion à la seconde période (`MatchDataCapture.Direction`).

- **xG** : somme des xG des tirs du moteur (`TeamMetrics.xg`). Ce xG sous-estime les buts : buts/xG = 1,18 sur 100 matchs (calibration, graine 1).
- **Points attendus (xPoints)** : par match, deux lois de Poisson indépendantes de moyennes `xG x 1,18` (`EngineXgScale`), tronquées à 10 buts ; `xPts = 3 x P(victoire) + P(nul)`. Chance = points réels - xPoints, cumulés.
- **Passe réussie observée** : le ballon passe d'un joueur à un coéquipier en moins de 8 s. Remises en jeu longues (touches, six mètres) non comptées. Environ 94 % des passes réussies du moteur sur un match test.
- **PPDA** : passes réussies de l'adversaire parties de ses 60 % de terrain côté son but (x <= +10,5 m dans son repère) divisées par nos actions défensives (tacles, interceptions, fautes) dont la position est dans ces mêmes 60 % (u >= 0,4). Indéfini sans action défensive. Plus bas = pressing plus intense.
- **Inclinaison du terrain** : passes réussies parties du dernier tiers (x >= 17,5 m) de l'équipe / (les siennes + celles de l'adversaire).
- **Passe progressive** : réussie et gagnant au moins 10 m vers le but adverse.
- **Hauteur du bloc** : `AverageLine + 52,5` du moteur, distance moyenne des défenseurs à leur propre but.
- **Tirs par zone** : distance au but et décalage latéral : petite surface (<= 5,5 m, <= 9,16 m), surface axe (<= 16,5 m, <= 9,16 m), surface côtés (<= 16,5 m, <= 20,16 m), hors surface proche (<= 25 m), loin.
- **Phases arrêtées** : tir pris dans les 12 s suivant le début d'un corner, coup franc ou touche du même camp ; penalties exclus.
- **Chaleur** : un relevé par seconde de jeu, balle en jeu, case d'une grille 8 x 6 dans le repère de l'équipe ; cumul saisonnier par joueur.
- **Réseau de passes** : compte des passes réussies par duo (30 duos les plus fréquents par match conservés).
- **Transitions** : `TeamMetrics.counters` compte les ballons récupérés par une équipe dont la consigne de contre-attaque est active ; ce n'est pas un compte de contre-attaques abouties. L'écran le libelle ainsi.
- **Forme** : lettres V/N/D des 5 et 10 derniers matchs du filtre.

## Formules (lot 2, section Joueur)

- **Par 90 min** : `compte x 90 / minutes`. Buts, passes décisives, passes clés, tacles et interceptions, arrêts viennent de `PlayerStatLine` ; xG = somme des xG des tirs du joueur, xA = somme des xG des tirs qu'il a servis (`MatchEvent.keyPass`), passes progressives depuis `DataPlayerSeason`. xG, xA et progressives n'existent que pour le club dirigé, mesurés par le moteur ; ils sont absents des anciennes lignes.
- **Percentile** : (joueurs strictement inférieurs + moitié des égaux) / effectif de la population x 100. Populations : joueurs du même poste (GK, DF, MF, FW) avec au moins 450 minutes ; championnat de la saison en cours (lignes des autres clubs estimées à partir des scores, signalé à l'écran) et effectif du club. Pas de rang sous 450 minutes.
- **Régularité** : écart-type des notes de match de la saison (au moins 4 notes) ; sous 0,6 très régulier, sous 0,9 régulier.
- **Charge de jeu** : minutes sur les 28 derniers jours (journal de notes) ; au moins 540 min charge lourde, au plus 180 min légère.
- **Rendement contre prix** : percentile de la note moyenne moins percentile de la valeur marchande parmi les joueurs du même poste du championnat ; +20 ou plus rend plus qu'il ne coûte, -20 ou moins l'inverse.
- **Joueurs similaires** : distance euclidienne entre profils (buts, passes, passes clés, tacles, note par 90 min, selon le poste), chaque axe centré réduit sur la population ; 5 plus proches.

## Formules (lot 3, section Santé)

Indices de jeu calculés depuis les règles et les données du jeu ; aucun diagnostic médical.

- **Risque estimé** : le jeu tire une blessure après chaque match joué avec une probabilité `0,009 x (1 + (100 - condition) / 35) x fragilité x rechute` (`Career.MatchInjuryBase`, `MatchInjuryFitnessScale`, `InjuryProneness.Factor`, `RelapseFactor`). L'écran affiche cette probabilité en % : 0,9 % pour un joueur à 100 de condition sans fragilité.
- **Charge** : minutes des 7 derniers jours (aiguë) et des 28 derniers jours (chronique) d'après le journal des notes de match officiels.
- **Rapport charge aiguë / chronique** : `minutes 7 j / (minutes 28 j / 4)` ; au-dessus de 1,5 la charge récente est brutale. Indéfini sans charge chronique.
- **Fatigue cumulée** : condition actuelle du joueur (`PlayerData.fitness`) et jours de repos depuis son dernier match.
- **Conseil** : indisponible si blessé ; ménager si risque >= 2 % ou condition < 60 ; faire tourner si rapport > 1,5 ou >= 540 min sur 28 j ; à surveiller si risque >= 1,3 % ; frais si condition >= 90 et <= 180 min sur 28 j.
- **Bilan entraînement** : somme des effets de condition de la semaine planifiée (`WeekFitnessBalance`).

## Formules (lot 4, Adversaire et Après-match)

- **Adversaire** : rapport existant de l'adjoint (`OppositionReport`) présenté avec des cartes ; ajout de l'historique des confrontations : fixtures jouées (championnat et coupes, amicaux exclus) de `world.history` et du calendrier en cours, avec les xG du Centre quand le match a été analysé. Les xG et phases arrêtées des confrontations viennent de `DataMatchRecord` ; sans confrontation, l'écran le dit.
- **Courbe d'xG cumulé** : somme des xG des tirs de chaque camp jusqu'à la minute m (0-90) ; les tirs au-delà de la 90e comptent à la 90e.
- **Moments clés** : buts et occasions de xG >= 0,3, dans l'ordre.
- **Comparaison à la saison** : valeur du match contre la moyenne des autres matchs analysés de la même saison ; vert si meilleur (PPDA : plus bas est meilleur), absent sans autre match.
- **Joueurs marquants** : notes du journal de match du jour (`MatchNote`), 5 meilleures.

## Formules (lot 5, Recrutement)

- **Niveau d'un championnat** : moyenne des notes (0-100) des joueurs de la base dont le club en fait partie.
- **Note ajustée** : `6 + (note moyenne - 6) x r`, avec `r = niveau du championnat du joueur / niveau de votre championnat` borné entre 0,7 et 1,3 ; sans niveau connu, pas d'ajustement.
- **Rendement contre prix** : percentile de la note ajustée moins percentile de la valeur marchande, parmi les joueurs du même poste ayant au moins 450 minutes (hors votre club). Positif : rend plus qu'il ne coûte.
- **Classement** : joueurs des autres clubs, filtrables par poste, âge maximal et valeur maximale, triés par rendement/prix, note ajustée, buts, passes clés ou tacles par 90 min ; 30 lignes. Lignes des autres clubs estimées à partir des scores (pas du moteur), signalé à l'écran. Suivi par `ToggleFavourite`, passage au mercato par l'écran Recrutement existant.
- **Comparateur** : deux joueurs du classement côte à côte, meilleure valeur de chaque ligne en vert.

## Formules (lot 6, Tendances et Export)

- **Séries cumulées** : points réels, points attendus (voir lot 1), différence de buts et différence de xG, match après match, championnat de la saison choisie ; le point 0 précède le premier match.
- **Projection de fin de saison** : `points actuels + matchs restants x rythme`. Les points et matchs restants viennent du classement et du calendrier du championnat. Rythme = points par match réels ; dès 5 matchs de championnat analysés, moyenne à parts égales des points réels et des points attendus par match.
- **Fourchette** : `projection +- 1,28 x ecart-type x racine(matchs restants)`, bornée entre les points actuels et le maximum possible. Écart-type des points par match mesuré sur vos matchs (dès 8 matchs), sinon 1,2. La fourchette suppose des matchs indépendants et ne simule pas les autres clubs.
- **Comparaison à l'objectif** : total du club classé à la place visée par le conseil, rapporté à une saison complète au rythme actuel de ce club (`points / matchs joués x (matchs joués + vos matchs restants)`). L'objectif lui-même est lu, jamais créé.
- **Domicile et extérieur** : points par match réels et attendus, xG pour et contre moyens, séparés selon le lieu.
- **Export** : image PNG 1080x1350 du bilan filtré (ShareImage, feuille de partage Android) ; CSV d'un match par ligne (séparateur point-virgule, décimale virgule, UTF-8 avec marque), copié dans le presse-papiers ou enregistré dans le dossier de partage de l'application.

## Taille de sauvegarde

Par match : environ 40 entiers et deux courtes chaînes (tirs, duos). Détail des tirs et duos conservé pour 2 saisons, cumuls joueurs pour 3 saisons, 400 lignes au plus. Mesures dans la PR.

## Remplacer un joueur (ScoutStats.cs, ScoutFinder.cs, ScoutUI.cs)

Une ligne par joueur pour la saison en cours et la précédente (`AiDepthState.scout`, `scoutPrevious`).

- **Matchs joués par le moteur** (club dirigé et adversaire) : tirs, xG et xA hors penalty, passes et passes progressives réussies, dribbles (adversaire qui faisait face au porteur, à 1,6 m au plus, puis dépassé de 1,2 m sans perte du ballon ; observateur passif).
- **Autres matchs** : estimés à partir du score, des buteurs et passeurs déjà tirés, du poste, du temps de jeu et des attributs ; repères par 90 min calés sur le moteur. Aucun tirage du générateur de carrière : scores et notes inchangés. La part estimée est affichée sur l'écran.
- **Rangs des radars** : parmi les joueurs du poste ayant le temps de jeu demandé, référence exclue (100 = meilleur, 50 = médiane).
- **Seuil** : 270 minutes. En dessous en début de saison, la saison précédente est proposée, sinon un message.
- Les minutes jouées avant cette version ne sont pas suivies : aucune valeur n'est reconstituée.

## Marché (RecruitmentDesk.cs, MarketDataUI.cs) et joueurs similaires

Section « Marché » : cinq vues. Population : joueurs des autres clubs ayant au moins 450 minutes cette saison dans leur club actuel (`Career.MarketPool`). Note ajustée et rangs comme au lot 5.

- **Prix** : prix demandé de la liste des transferts si le joueur y est (`ListingFor`) ; sinon prix estimé = `TransferListRules.AskingPrice` (valeur, âge, jours de contrat, salaire), sans prime de demande. L'écran dit lequel des deux. Échéances : celles des contrats de la partie.
- **Ressemblance** (Remplacer, carte « Joueurs similaires et leur prix », dix joueurs) : `100 - écart quadratique moyen des rangs` avec la référence sur les axes du radar ; 100 = mêmes rangs partout.
- **Pépites** : 20 ans ou moins, rang de la note ajustée supérieur d'au moins 20 points au rang de la valeur (parmi les joueurs du poste, tous âges) ; 15 au plus.
- **Bonnes affaires** : rang de note au moins médian et l'une des raisons : sur une liste des transferts, contrat de douze mois ou moins, ou sous-coté (21 ans et plus, écart note/valeur d'au moins 20). Classées par rang de note moins rang du prix. Filtre « dans le budget » : prix au plus égal à `TransferBudget`. Filtre « championnats de votre niveau » (actif par défaut) : niveau moyen du championnat du joueur au moins égal à 90 % du vôtre.
- **Comparateur** : deux ou trois joueurs du même poste (le premier le fixe) sur un radar, en rangs parmi les joueurs suivis du poste ayant au moins 270 minutes ; tableau des valeurs par 90 minutes. Statistiques de `ScoutLine` (mesurées ou estimées, part affichée).
- **Besoins de l'effectif** : par ligne (gardiens, défenseurs, milieux, attaquants). Titulaires = les meilleurs par note, autant que de places dans le onze (`TransferListRules.Slots`). Alertes : effectif sous `MinByGroup` ; la moitié des titulaires ou plus a 30 ans ou plus (le jeu baisse la note chaque été après 31 ans) ; niveau moyen des titulaires dans le dernier tiers du championnat ; contrat d'un titulaire finissant sous 180 jours. Pistes : 29 ans au plus, championnat de votre niveau (90 % au moins), note ajustée supérieure à la note de saison des titulaires, prix dans le budget, trois par ligne ; sans piste dans le budget, joueurs en fin de contrat (signalé).
- **Vente conseillée** : prix estimé aujourd'hui contre prix estimé dans un an (même valeur, un an de plus, 365 jours de contrat en moins). Contrat de douze mois ou moins : « libre dans N mois ». Baisse d'au moins 20 % : « vendre avant la baisse » si l'âge y contribue, « prolonger ou vendre » si elle ne vient que du contrat. Sinon, 31 ans ou plus : « déclin proche ». La valeur marchande elle-même n'est pas projetée.
- **Historique joueur** : `AnyPlayerStatHistory` ne compte plus deux fois les saisons passées du club dirigé (présentes dans `playerStats` et dans l'archive de fin de saison).


## Lot match (MatchInsights.cs, OpponentInsights.cs, MatchDataUI.cs)

Après-match a cinq vues pour le match choisi : Rapport (existant), Tirs, Passes, Chaleur, Momentum. Équipe reçoit le réseau dessiné de la saison, Adversaire un rapport chiffré. Tout vient de l'observateur passif ou des résultats de la partie ; `tools/Calibration -- 100 1` identique avant et après.

- **Tirs** : les tirs des deux camps sur un terrain, xG du moteur pour chaque frappe (liste par camp : minute, tireur, xG, issue, origine ; toucher un point donne la même ligne et le passeur). Résumé : tirs, xG, xG par tir, meilleure occasion.
- **Positions moyennes** : moyenne des relevés (un par seconde, ballon en jeu) dans le repère de l'équipe, pour les deux camps (`DataMatchRecord.spots`, décimètres). Saison : `DataPlayerSeason.sx/sz/n`.
- **Réseau de passes** : les 11 joueurs les plus présents à leur position moyenne ; un trait par duo, passes réussies des deux sens additionnées (parmi les 30 duos conservés par match), épaisseur proportionnelle au duo le plus utilisé. Les passes adverses ne sont pas conservées : positions seules.
- **Chaleur par joueur d'un match** : grille 8 x 6 du joueur, chaque case sur 36 niveaux rapportés à sa case la plus occupée (`DataMatchRecord.heat`, un caractère par case) ; carte relative, la part « camp adverse » est donc dite « environ ». Gardée pour les 10 derniers matchs (`HeatDetailMatches`) ; la chaleur de saison reste exacte (section Joueur).
- **Momentum** : pression d'un camp sur une minute = temps pendant lequel le dernier camp à avoir touché le ballon l'a dans le dernier tiers adverse (x >= 17,5 m), ballon en jeu (`MatchDataCapture.pressure`, pas de 0,1 s). Enregistrée en secondes ramenées à une minute de 60 s (0 à 60, `DataMatchRecord.momentum`, deux caractères par minute). Courbe : pression du club moins pression adverse, moyenne glissante centrée sur 5 minutes. Quart d'heure à l'avantage d'un camp au-delà de 15 s d'écart. C'est une mesure de territoire, sans xG ni pondération.
- **Rapport adverse chiffré** (carte « Ce que disent les chiffres », à côté du rapport de l'adjoint fondé sur les attributs) : chaque ligne affiche son chiffre et sa source.
  - Résultats de la partie (matchs de championnat joués cette saison, au moins 5) : buts marqués et encaissés par match contre la moyenne de son championnat (écart d'au moins 15 %) ; cage inviolée ou attaque muette dans 40 % des matchs ; points par match sur le lieu du prochain match (au moins 3 matchs ; 2,0 et plus : fort, 1,0 et moins : en difficulté) ; 5 derniers matchs (10 points et plus, 4 et moins) ; buteur à 5 buts ou plus, dépendance si un joueur a marqué 40 % des buts (dès 8 buts).
  - Mesuré dans vos confrontations jouées par le moteur : écart moyen de xG d'au moins 0,3 ; part de xG sur phases arrêtées d'au moins 35 % (et 0,3 xG) ; quart d'heure où la pression d'un camp dépasse l'autre de plus de 15 s par match.
  - Tactique conseillée : rythme haut si la défense adverse est perméable, posé si elle est solide ; ligne basse si l'attaque adverse est prolifique, haute si elle marque peu ; lignes de texte pour le buteur, les phases arrêtées et le temps fort. Un réglage déjà commenté par l'adjoint n'a pas de bouton « Appliquer ». Sans écart net, la carte le dit.
- **Sauvegarde** : par match, environ 500 caractères de positions, 180 de momentum (2 saisons, comme les tirs) et 850 de chaleur (10 derniers matchs seulement). Anciennes lignes : champs vides, les vues disent que le relevé manque.
- **Limites** : pas de réseau ni de chaleur pour l'adversaire ; les matchs joués avant cette version n'ont ni positions, ni momentum, ni chaleur par match ; les résultats adverses lus sont ceux du championnat (coupes exclues).
