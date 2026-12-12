# Gestion approfondie (Vestiaire)

Entraînement planifié, staff spécialisé, humeur et promesses, presse, contrats. Logique pure dans `Core/Management/`, état unique `Career.management` (`ManagementState`, absent des anciennes sauvegardes : `EnsureManagement` le crée), écran `Runtime/ManagementDepthUI.cs` (page « Vestiaire », 4 onglets) et onglet Progression de la fiche joueur. Aucun nouveau tirage du générateur de carrière : les décisions variables utilisent `MixedIdentity` (graine stable par joueur et jour).

## Entraînement (`TrainingSessions`, `ManagementTraining`)
- 7 séances types (technique, physique, tactique, coups arrêtés, préparation du match, récupération, repos), 3 intensités (x0,6 / 1 / 1,4). Planning par jour de semaine (lundi = 0), activable : désactivé, le thème collectif historique agit comme avant (aucun changement).
- Effets : condition par jour, risque de blessure, familiarité tactique (`PreparationDay`), préparation physique et coups arrêtés collectifs, progression quotidienne (`GrowthSessionFactor`).
- Progression d'attributs par catégorie (physique, technique, mental, défense, coups arrêtés, gardien) : points accumulés selon séance, qualité du coach de la catégorie, âge, marge de potentiel et moral ; appliqués à la fin de saison (plafond 1,5 point par catégorie et par an). Le travail individuel (PR #184) alimente sa catégorie.
- Historique : un point par mois et par joueur (36 maximum) ; `ProgressDelta` donne la tendance sur 6 mois (+, -, =), barres et mini-graphique dans l'écran.

## Staff (`StaffDepth`)
- Rôles ajoutés : coach attaque/technique, coach défense, entraîneur des gardiens, kinésithérapeute ; compétences propres (`attacking`, `defending`, `goalkeeping`, `physio`, `judgingPotential`, à 0 pour une ancienne sauvegarde). Candidats libres déterministes (4 par rôle).
- Effets : qualité d'entraînement de la catégorie (0,8 à 1,25), risque de blessure (-1,2 % par point de soin), blessure raccourcie d'un jour (jusqu'à 30 % des jours), `judgingPotential` du recruteur pour le brouillard de potentiel (modèle existant de `ScoutingNetwork`), conseils de l'adjoint hors match (`ManagementAdvice`).
- Budget : enveloppe hebdomadaire = max(1 500, recettes/52/40) x confiance du conseil (0,8 à 1,2) x relèvement accordé ; `RequestStaffBudgetRaise` passe par `FrontOfficeBoard.Review` (+10 %, 50 % au plus, un essai par 60 jours). Les salaires de staff réduisent aussi le plafond salarial des joueurs (existant).

## Humeur, entretiens, promesses, presse (`PlayerMood`, `PrivateChats`, `Promises`, `PressDepth`)
- Humeur = 65 + raisons (temps de jeu face au rôle, contrat face au marché, 5 derniers résultats, promesses), chacune pondérée par la personnalité existante (`CareerPersonality`). Le moral dérive de 3 % par jour vers l'humeur après 5 matchs joués (rien en pré-saison).
- Entretiens : féliciter, critiquer, temps de jeu ; résultat selon personnalité et mérite (note moyenne de `PlayerStats`). Sept jours de délai commun avec les autres entretiens.
- Registre de promesses (apparitions, renfort à un poste, renouvellement), vérifié chaque jour ; tenue +6 confiance, rupture -12 (et les « collectifs » du groupe perdent 1 de moral). La promesse historique de temps de jeu (`promiseUntil`) reste gérée telle quelle.
- Presse : deux réponses s'ajoutent aux trois tons (féliciter l'adversaire, critiquer l'arbitrage) ; chaque réponse a un effet équipe, conseil (`life.boardTrust`) et supporteurs (`PressDepth.Effect`).

## Contrats (`ContractDepth`)
- `ContractModel` : salaire demandé = salaire historique x (1 + écart de niveau avec l'effectif, petite réputation de club, statut, âge, humeur au renouvellement). Valeur hebdomadaire équivalente de l'offre (salaire, primes de présence/but/clean sheet pondérées, hausse annuelle, prime de signature). Accepte, contre (salaire réclamé abaissé de la valeur des primes) ou refuse (< 60 % ou contrat trop long après 34 ans : statut `withdrawn`).
- Clauses : `ContractExtras` sur l'offre, copiées dans `ClauseRecord` à la signature ; primes de but et de clean sheet payées par match (`PayMatchClauseBonuses`), hausse annuelle à l'anniversaire, prime de signature et commission d'agent (5/7/10 % du salaire sur la durée selon le niveau, moitié en renouvellement) débitées à la signature (sans extras : deux semaines de salaire comme avant), clause libératoire activée par un club plus riche en fenêtre (`ReleaseClauseDay`, plafonnée par l'humeur du joueur), indemnité minimale vers une division supérieure appliquée aux offres de vente.
- Le plafond de masse salariale (`WageBudget`) reste vérifié à la proposition et à la signature.

## Limites
- Écrans compilés par la CI Unity, non vus sur appareil.
- Le repère de salaire du marché (valeur / 190) est une approximation de la base, pas une donnée sourcée.
- L'IA adverse n'utilise pas ces systèmes.
