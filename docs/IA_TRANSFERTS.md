# IA des transferts : liste des transferts et liste des prêts

Les chiffres de ce document sont des cibles de conception du jeu, pas des données réelles.

## 1. Inventaire de l'existant (avant ce chantier)

Aucune liste des transferts ni liste des prêts n'existait pour les clubs IA.

- **Transferts IA entre clubs** : trois mécanismes, aucun n'écrit d'état persistant de mise en vente.
  - `Career.AiSummerEconomy` (`Core/CareerAiEconomy.cs`) : un lot unique au changement de saison (15 juin). Chaque club IA, par ordre de recettes, comble ses postes faibles (minimum par ligne `AiMinKeepers/Defenders/Midfielders/Forwards`) avec un budget fonction de l'ambition (`AiAmbition`), de la trésorerie et des engagements (`AiCommittedByClub`). Un vendeur n'accepte de lâcher que : un non-titulaire, un effectif au-dessus de sa cible (28 max), un club endetté, un joueur « listé » ou un acheteur nettement plus gros (`Releases`). Le jeu local `listed` y était un `HashSet` éphémère (surplus d'un acheteur au-dessus de sa taille), prix 0,8 x valeur, jamais sauvegardé ni visible.
  - `Career.AiReleaseClauseWeek` (`Core/AiDepth/AiDepthCareer.cs`) : un club plus riche active une clause libératoire d'un autre club IA, pendant la fenêtre.
  - `DeadlineDay` (`Core/MatchLife/DeadlineDay.cs`) : achats de panique et ventes forcées le jour de clôture (31 janvier, 1er septembre), clubs sous 5 % de trésorerie.
  - `RecruitmentRivals` : clubs rivaux sur les cibles du joueur.
- **Statuts joueur** : `PlayerData` (rating, development, potential, age, wage, value, morale, unavailableDays), `Employment` (`world.contracts` : club, until, wage, aiRelease = non-renouvellement annoncé, parent/loanUntil/terms pour les prêts), `PlayerLife` (club géré : morale, trust, temps de jeu), `DepartureRequest` (`Core/ClubRelationships.cs`, club géré seulement). Pas de temps de jeu mesuré pour les joueurs IA : le rang dans l'effectif sert de proxy.
- **Finances des clubs IA** : `AiClubAccount` (cash, operatingDebt, politique), plafond salarial `AiGrossWageCeiling`, projection annuelle de masse salariale. Le fair-play financier (`Management/FinancialFairPlay.cs`) ne concerne que le club géré.
- **Effectifs** : `ClubDevelopmentReference.squadSize`, cible `AiSquadTargetMax = 28`, minimum 22 hors partants. Enregistrement/listes de compétition (`MatchLife/SquadRegistration.cs`) pour le club géré.
- **Fenêtres** : `Career.WindowOpen` : du 15 juin au 1er septembre, et en janvier ; clôture `WindowCloseDay`, `DeadlinePeriod` (7 derniers jours), `CloseDayOfWindow`. Rollover de saison : `NewSeason` au 15 juin.
- **Prêts** : `Employment.IsLoan`, `MarketTerms` (part de salaire, frais, option, obligation), `ResolveLoans` quotidien (retour ou achat), `OutgoingLoans.cs` (prêts proposés par le club géré, accord en deux jours), `LoanProspects.cs` (`AssessLoan` : niveau compatible, minutes estimées, capacité financière). Aucun prêt entre clubs IA n'était créé, hors prêts initiaux de la base importée (`ApplyInitialLoans`).
- **Offres au club géré** : `ListForSale` (Core/ProfessionalManagement.cs) ne produit qu'une offre unique d'un club acheteur (statut `sale`), sans liste persistante.
- **UI Recrutement** : menu du marché « Tous / Libres / Bientôt libres / Fin de contrat / Ma sélection / Favoris / Observés / Pépites » (`Runtime/RecruitmentWorkspaceUI.cs`), lignes `BindRecruitmentRow`, fiche `RecruitmentDetailCard`, fiche joueur `PlayerProfileUI.cs`.
- **Boîte de réception** : `Career.Mail`. **Sauvegarde** : `CompactSave`/`BinarySave` (réflexion sur les champs publics sérialisables : tout nouveau champ de `CareerWorld` est sauvegardé sans code de format ; un ancien fichier charge des listes vides).
- **SeasonSim** : `tools/SeasonSim`, options `--world --report --dump --savesize --savecheck`.

## 2. Règles livrées

Code : `Core/TransferListings.cs` (règles, marché IA), `Core/TransferListingsHuman.cs` (club géré). Données : `CareerWorld.transferListings`, `listingStats`, `listingDone`.

Tout est déterministe : aucun tirage `Roll()`, uniquement `MixedIdentity(clé)` (graine par joueur, club, jour, saison). Une sauvegarde reprise donne les mêmes listes.

### Moments d'évaluation (`TransferListDay`, appelé chaque jour par `ManagementDay`)
Chaque étape est étalée sur 5 jours (un cinquième des clubs par jour). Plafond propre à chaque club et fenêtre : 1 à 3 transferts, 1 ou 2 prêts.
- **Ouverture de fenêtre** : au plus `cap - 1` joueurs par type.
- **Mi-fenêtre** : complète jusqu'au plafond, après l'arrivée des remplaçants (le surnombre est réévalué).
- **Fin de fenêtre « panique »** (7 derniers jours) : contrats et contraintes financières, prix demandé -10 %.
- **Hors fenêtre** : 1er mars et 1er octobre, motif contrat seulement (liste valable jusqu'à la fenêtre suivante).
- Plafonds par club et par fenêtre : 3 transferts, 2 prêts, jamais sous 22 joueurs, jamais sous le minimum d'un poste.

### Liste des transferts (motifs et priorité)
1. Contraintes financières (90) : dette > 15 % des recettes, trésorerie < 5 % ou salaires > 72 % des recettes ; les plus gros salaires hors cadres (2 max, 3 en panique).
2. Contrat court sans prolongation (80) : dernière année (45 à 300 jours), non-renouvellement annoncé (`aiRelease`) ou tirage stable selon rang et âge. Un joueur des onze premiers n'est listé que si le non-renouvellement est déjà décidé et le contrat sous 240 jours.
3. Surnombre à un poste (70) : au-delà de 4 gardiens, 10 défenseurs, 10 milieux, 7 attaquants, (un par poste et par étape) ou effectif au-dessus de 30 (68).
4. Fin de carrière (60) : 32 ans (34 gardiens) hors cadres, salaire >= 1,2 x médiane ou rang > 16.
5. Malheureux (55) : hors du groupe des 14 mais proche du niveau du club, ou moral < 45 ; un seul par club.
6. Trop cher pour son utilité (50) : salaire >= 1,8 x médiane et > 50 % de la valeur par an.
- Jamais listés : les 5 meilleurs du club, les 3 plus grosses valeurs, tout joueur à +4 du niveau du club. Les 14 premiers ne le sont que pour un motif financier sévère (dette > 50 %) ou contrat décidé.

### Liste des prêts
- Jeune bloqué (45) : 18 à 22 ans, potentiel >= note + 6 et >= niveau du club - 2, rang >= 13 : accueil payant 40 à 60 % du salaire, option d'achat 1,2 x valeur.
- Retour de blessure (40) : rétabli depuis 50 jours max, rang >= 8 : 100 % du salaire pris en charge, jusqu'à 120 jours, frais 2 % de la valeur au-delà d'un million.
- Joueur moyen en surnombre (70) : 25 % des surnombres jeunes sous contrat long, 70 ou 100 % du salaire, option (25 %) ou obligation d'achat 0,85 x valeur (25 %).
- Fin du prêt : fin de saison (15 juin) au plus tard, au moins 28 jours, avant l'échéance du contrat parent.
- Club d'accueil : niveau du joueur entre -2 et +5 (jeunes) ou +8 du niveau du club, minutes estimées >= 45 (`AssessLoan`), capacité financière et salariale, club d'accueil pas plus riche de 20 % que le prêteur, pas le même championnat (exception rare : 3 % si l'accueil est 6 points plus faible), pas plus que le maximum de joueurs au poste.

### Évolution
- Tous les trois jours (chaque jour en fin de fenêtre), un dossier est examiné avec une probabilité calée pour que 90 % des listés le soient dans la fenêtre (x2,5 en panique, modulée par le prix demandé). La vente exige un besoin (poste sous le minimum ou entrée dans le onze), le niveau (note du joueur entre niveau du club - 4 et + 6), le budget et la masse salariale de l'acheteur.
- Prix demandé : valeur x remise contrat court (jusqu'à -65 %), âge (-5, -15, -30 %), salaire lourd (-12 %), club sous contrainte (-8 %), x (1 + 0,1 x demande des clubs échantillonnés). Baisse de 7 % toutes les deux semaines, plancher 30 % de la valeur.
- Un dossier est retiré si le joueur part, prend sa retraite, ou à la fin de la fenêtre (non vendu). Les listés sont aussi les cibles du lot d'été (`AiSummerEconomy`) au prix demandé.
- Option d'achat : levée par le club d'accueil dans les 9 derniers jours si le joueur est à son niveau (55 %) et le budget le permet.

### Club géré
- L'adjoint suggère au plus 3 joueurs par étape (message « Joueurs à proposer »), mêmes règles, jamais un titulaire clé.
- `Career.ListMyPlayer / UnlistMyPlayer`, boutons sur la fiche joueur. Chaque semaine de mercato, 45 % de chances qu'un club IA fasse une offre (existant : `ListForSale`, avec le prix demandé comme plancher) ou une demande de prêt (existant : `OutgoingLoanOffer` accepté, 7 jours pour signer).
- Boîte de réception : un message par étape au plus (« Nouveaux joueurs sur les listes »), 3 joueurs max, ceux que l'entraîneur suit d'abord.

### UI
- Marché : entrées « Liste des transferts » et « Disponibles au prêt » (le composant du menu n'est pas modifié, seules des entrées sont ajoutées).
- Lignes du marché : mention « Transférable x M€ » ou « Prêt possible ». Fiche du marché : lignes Liste et Motif. Fiche joueur : étiquette détaillée (prix, durée, part de salaire, option) et boutons pour le club géré.

## 3. Rapport avant/après

SeasonSim `3 176 --world --report --listings --daytimes` (3 saisons, 714 clubs jouables), même machine. Machine partagée : les temps varient d’environ 15 % d’un passage à l’autre.

| Mesure | Avant (graines 77 / 78) | Après (graines 77 / 78) |
|---|---|---|
| Joueurs listés par fenêtre d’été | 0 | 1 720 à 1 910 (dont environ 540 à 640 en prêt), soit 2 à 3 par club |
| Listés en janvier | 0 | 1 420 à 1 530 |
| Vendus par la liste, été | 0 | environ 280 à 290 (janvier 50 à 100) |
| Prêtés, été | 0 | 120 à 160 (janvier 80 à 90) |
| Transferts IA, 2e et 3e saisons | 1 303, 1 352 / 1 277, 1 348 | 1 231, 1 196 / 1 212, 1 177 |
| dont via la liste (3 saisons) | 0 | 958 / 1 018 (environ un quart) |
| Clubs IA endettés en fin (sur 714) | 80 / 83 | 98 / 101 |
| Clubs IA en perte | 163 / 161 | 186 / 184 |
| Salaires / recettes, médiane | 37 % | 38 % |

Sauvegarde (format compact réel, `--savecheck`, 2 saisons) : 17,33 Mo avant, 18,31 Mo après (+5,7 %, surtout les conditions des prêts en cours). Format complet : 149,0 puis 150,0 Mo. Rechargement identique vérifié. `--savecheck` s’arrête ensuite, avant comme après, sur « Club joueur invalide après reprise : 124288 / am-fra-12 » (défaut préexistant de la base, identique sur `main`).

Temps d’un jour simulé (machine de développement, pas un téléphone) : jour de mercato médiane 55 ms avant, 77 à 91 ms après ; p95 128 ms avant, 190 à 245 ms après ; hors mercato inchangé (médiane 46 à 55 ms). Le passage de saison (19 à 33 s dans les deux cas) n’est pas modifié de façon mesurable.

Calibration du moteur de match (`tools/Calibration -- 100 1`) : identique à `main` (diff vide).

Tests : `TransferListingsTests` (12 : déterminisme, rechargement, plafonds, aucune étoile, surnombre, contrainte financière, prêt jeune, prix, vente et équilibre des comptes, prêt au niveau adapté et hors championnat, expiration, JSON, club géré) ; suite Core complète 1758/1758.

## 4. Limites connues
- Taux de conclusion faible (environ un listé sur quatre en été, un sur huit en janvier) : les clubs IA ont peu de trésorerie disponible après le lot d’été.
- Les joueurs de 1re division sont sur-représentés ; les divisions inférieures concluent très peu.
- Des joueurs du onze (rang < 11, environ 1 % des listés) sont listés seulement quand le non-renouvellement est acté ou la dette sévère.
- Léger surcroît d’endettement des clubs IA (98 contre 80).
- Pas de temps de jeu mesuré pour les joueurs IA : le rang dans l’effectif sert de proxy.
- Le film UI et la compilation Unity passent par la CI.

## 5. Listes du marché, clause de temps de jeu, rappels (feat/gestion-prets)

Code : `Core/MarketBoard.cs` (lecture seule), `Core/LoanClauses.cs`, écran `Runtime/MarketListsUI.cs` (Recrutement, onglet Listes), film `ui-refonte-listes-N` (`Editor/CiUiLists.cs`), tests `MarketBoardTests`.

- **Écran Listes** : quatre vues. À vendre et En prêt (tous les clubs, club géré compris) avec recherche par nom de joueur ou de club, tri (prix, valeur, âge, récents) et une feuille de filtres à choix fixes : poste, âge, prix ou frais (dont « Dans mon budget »), championnat (dont « Mon championnat »), motif. Mouvements : transferts de la saison (clubs de l'IA et club géré) et prêts en cours, ceux du club d'abord. Mes prêts et listes : prêts entrants et sortants (part de salaire, option ou obligation, rappel, clause de temps de jeu et son suivi), joueurs du club listés, conseils de l'adjoint. Aucun nombre à saisir.
- **Conditions affichées respectées** : pour une offre du club géré, le vendeur ne demande pas plus que le prix de sa liste ; un prêt demandé aux conditions de la liste (une touche, `RequestListedLoan`) est accepté sans surcoût (`ListedLoanTermsMet` : part de salaire, fin, obligation, option).
- **Clause de temps de jeu** (`MarketTerms.minutesClause`, 0, 45 ou 70 minutes par match) :
  - Listes de prêts de l'IA : 45 minutes (jeune bloqué, surnombre), 70 minutes (retour de blessure). Le club d'accueil de l'IA doit prévoir au moins ce temps de jeu (`AssessLoan`).
  - Prêt entrant pris sur la liste : la clause et le droit de rappel du prêteur entrent au contrat à la signature. Après 8 matchs officiels (hors absences médicales), le joueur doit en avoir disputé un tiers (45 min) ou la moitié (70 min). Sinon : avertissement du prêteur, puis rappel au mercato d'hiver si rien n'a changé 14 jours plus tard.
  - Prêt sortant : choix « Temps de jeu garanti » dans la fenêtre de prêt. Le club d'accueil refuse s'il prévoit moins de minutes. Après 4 matchs sous la clause, il paie tout le salaire et le rappel devient possible (sauf obligation d'achat).
- **Rappel entre clubs de l'IA** : du 2 au 6 janvier, un prêteur tombé au minimum de joueurs disponibles à un poste rappelle son joueur si le club d'accueil garde plus de 22 joueurs et plus que le minimum à ce poste.
- **Sauvegardes** : champs ajoutés `TransferListing.minutes`, `MarketTerms.minutesClause`, `Employment.clauseBreached/clauseShort/clauseWarnDay`, `AiTransferRecord.day`, `ListingWindowStats.recalled` ; une ancienne sauvegarde les charge à zéro (test `OlderSaveWithoutClauseFieldsLoadsAndRuns`) : pas de clause sur les prêts déjà signés, mouvements anciens sans date.
- **Équilibre** (SeasonSim `3 176 --world --report --listings --worldseed 77`, avant / après) : listés par fenêtre d'été 1 730 et 1 910 / 1 705 et 1 922 ; prêtés 143 et 120 / 140 et 112 ; vendus par la liste 290 et 275 / 286 et 286 ; effectifs en fin de simulation min 23, médiane 29, max 36 dans les deux cas ; clubs endettés 98 / 104 sur 714 ; clubs en perte 186 / 189 ; 37 prêts rappelés en trois hivers.
- **Limites** : le temps de jeu d'un joueur prêté entre clubs de l'IA n'est pas mesuré (estimation à la signature seulement) ; les mouvements d'une ancienne sauvegarde n'ont pas de date ; rendu vérifié par film CI, pas sur le Fold.

## 6. Échanges de joueurs (feat/gestion-echanges, empilée sur feat/gestion-prets)

Code : `Core/PlayerExchange.cs`, tests `ExchangeMarketTests` (et `PlayerExchangeTests` pour la règle d'origine).

- **Achat avec échange (club géré)** : dans la négociation d'un transfert définitif, liste « Joueur proposé en échange » (20 joueurs au plus, ceux que le vendeur accepte : `ExchangeCandidates`). Le vendeur reconnaît 85 % de la valeur du joueur donné ; le complément en argent attendu (`ExchangeComplement`, même règle que sa réponse à l'offre, prix de la liste compris) est reporté dans l'indemnité. La règle de fond existait (`ProposeTransfer(..., exchange)`), sans écran.
- **Offre avec échange d'un club de l'IA** : chaque semaine de mercato, pour un joueur que le club géré a mis sur la liste des transferts, 30 % des offres sont un échange (`ProposeSaleExchange`) : un club qui a besoin du joueur donne un des siens (hors de ses 14 meilleurs, autre poste, 18 à 31 ans, au plus 6 points sous le niveau du onze du club géré, salaire dans le plafond) plus un complément ; le joueur donné couvre au plus 70 % du prix demandé. Réponses : accepter (les deux joueurs changent de club, le joueur reçu garde son contrat, un an au moins), demander une offre tout en argent (`RequestCashSale`, refusée si l'acheteur ne peut pas payer), négocier le complément, refuser.
- **Échange entre clubs de l'IA** : quand un dossier de la liste ne trouve pas d'acheteur en argent, un club qui a besoin du joueur peut donner un de ses propres joueurs listés que le vendeur recherche (`TrySwapListing`) : postes différents, besoin des deux côtés (`BuyerNeeds`), complément au plus à 60 % du prix le plus élevé, plafonds de salaires et enveloppes respectés. Les deux transferts sont inscrits à leur prix de liste, marqués `AiTransferRecord.swap` ; seule la différence et les honoraires d'agent sortent des caisses.
- **Affichage** : mouvements marqués « Échange » avec le nom du joueur échangé ; fiche d'offre de vente avec le joueur proposé, sa valeur reconnue, le complément et son salaire.
- **Sauvegardes** : champs ajoutés `TransferOffer.exchangeCredit`, `AiTransferRecord.swap`, `ListingWindowStats.swaps` ; une ancienne sauvegarde les charge vides (test `OlderSaveWithoutExchangeFieldsLoads`).
- **Équilibre** (SeasonSim `3 176 --world --report --listings --worldseed 77`, main / avec échanges) : 24 échanges entre clubs de l'IA en trois saisons (48 joueurs sur environ 3 600 transferts) ; vendus par la liste en été 290 et 275 / 297 et 283 ; effectifs en fin de simulation min 23, médiane 29, max 36 / min 23, médiane 28, max 37 ; clubs endettés 98 / 103 sur 714 ; clubs en perte 186 / 182.
- **Limites** : un seul joueur donné par échange ; pas de prêt en échange ; le joueur reçu par le club géré garde son salaire et son contrat (pas de renégociation à l'arrivée) ; écrans compilés par la CI, non filmés ni essayés sur le Fold.
