# Profondeur du club : réserve et U19, fin de contrat, secondes carrières, mobile

Logique pure dans `Core/ClubDepth/`, état `CareerWorld.clubDepth` (`ClubDepthState`, instance vide dans les anciennes sauvegardes) et `Career.challenge`. Aucun tirage du générateur de carrière : les décisions passent par `Career.DepthUnit(clé)` (hachage stable), donc le moteur, la calibration et les saisons du reste du monde ne bougent pas. Écrans : `Runtime/ClubDepthUI.cs`, `MobileClubUI.cs`, `MobileNotifier.cs`, `LaunchMenuUI.cs`.

## Réserve et U19 (`ReserveTeams.cs`)
- Effectifs : académie < 19 ans = U19, 19 ans et plus = réserve, professionnels = première équipe, sauf affectation explicite (`DepthAssignment`, une entrée seulement si différente du défaut). `MoveToDepthTeam` : un jeune d'académie ne rejoint la première équipe que par l'intégration existante ; la première équipe garde 16 joueurs dont 2 gardiens ; U19 jusqu'à 21 ans (3 joueurs de 19 ans et plus au maximum). Un professionnel en réserve reste disponible pour la première équipe.
- Championnats : division du club, aller-retour (`DepthRounds`, méthode du cercle), journées étalées du 1er août sur 280 jours (U19 +1 j, réserve +2 j). Résultats tirés en bloc (Poisson comme `SimulateFixture`, force du onze contre force adverse = première équipe du club x0,80 réserve / x0,72 U19, +-3 pts par club et saison) : pas le moteur de match. Seuls les résultats sont conservés (pas de calendrier persistant) ; bilan de saison dans la messagerie et `seasons`.
- Statistiques estimées par joueur (`DepthStat`) : onze de 11 + 3 changements, minutes, buts et passes pondérés par poste, note estimée. Signalées « estimé » à l'écran.
- Développement : minutes jouées -> `YouthPath.progress` (+0,0003 par minute, une séance d'entraînement vaut ~0,01) pour l'académie, `PlayerLife.growth` (+0,00004 par minute, jusqu'à 23 ans) pour un professionnel ; condition -5 par 90 min, moral +0,4.

## Fin de contrat (`ContractWatch.cs`)
- Six derniers mois : un joueur de niveau >= 62 peut être approché par un club étranger (pays différent, recettes suffisantes). Chance hebdomadaire = (niveau-62)/180 plafonnée à 18 %, x0,4 à 33 ans et plus, x1,4 si moral < 60 ; 14 jours pour prolonger. À l'échéance : signature du précontrat (`TransferOffer` programmé, activé par `ActivatePrecontracts` le lendemain de l'expiration) ou refus, selon moral, personnalité et écart salarial. Prolonger, partir ou prendre sa retraite annule l'approche. Deux approches au plus par contrat, trois ouvertes en même temps.
- Rappels de renouvellement à 90 et 30 jours (le message des 180 jours existait déjà), une fois par échéance.
- `ExpiringOwn`, `ApproachableExpiring` (joueurs approchables, `CanPrecontract` existant), `FreeAgentMarket` (libres après expiration, salaire demandé = dernier salaire, au moins 250). Page « Fins de contrat » : mes joueurs, à approcher, libres, reconversions.

## Retraites et secondes carrières (`SecondCareers.cs`)
- Retraite : l'âge et le niveau existaient ; ajout de la condition (x1,25 sous 70 % de condition, 50 % à 33 ans et plus après 180 jours d'indisponibilité).
- À la retraite, 10 % + 0,5 % par point au-dessus de 55 (35 % au plus) deviennent coach (50 %), recruteur (30 %) ou futur manager (20 %, niveau >= 65, pas « Réservé »). Entrée de marché du staff avec `formerClub`, `personality`, `secondCareer`, compétences selon la personnalité (`CareerPersonality`) ; rôle du coach selon le poste (gardiens, défense, attaque, adjoint, formation). 60 entrées libres au plus.
- Légende du club (150 matchs, 60 buts ou 8 ans de contrat jusqu'à la retraite chez nous) : +50 points de chance, message de la présidence, salaire x0,85.

## Mobile
- Notifications (`MobileSupport.cs`, `MobileNotifier.cs`) : le paquet Mobile Notifications n'est pas dans le projet, donc `NotificationManager` via `AndroidJavaObject` (canal, `PendingIntent` vers le jeu, permission Android 13 déclarée par `OfflineAndroidManifest`). Types réglables dans Réglages : match prêt, offre reçue, joueur blessé, contrat qui expire. Envoi quand l'application passe en arrière-plan (messages non lus + match du jour) ; « aussi application ouverte » en option. Pas d'alarme programmée : une notification n'arrive pas pendant que le jeu est fermé.
- Match rapide (`QuickMatch.Extract`, `MobileClubUI.QuickMatchRun`) : simulation complète du moteur, affichage progressif des buts, grosses occasions (xG >= 0,12), arrêts qui les suivent, poteaux, rouges, blessures ; « Passer » termine immédiatement, puis compte rendu habituel.
- Emplacements (`SaveSlots.cs`) : 5 emplacements, le premier garde le fichier historique, noms dans `touchline-slots.json` (format texte). Créer, charger, renommer, supprimer (sauf la carrière ouverte), résumé par emplacement. La carrière ouverte s'enregistre dans son emplacement (`loadedSlot`) même si le menu en parcourt un autre.
- Défis (`Challenges.cs`) : maintien avec l'effectif le plus faible (1 saison), titre sans budget de transfert (`TransferBudget` = 0, 3 saisons), relève (5 joueurs formés au club dans le onze de départ sur 8 matchs officiels, 2 saisons). Évaluation à la fin de chaque saison (`RecordBook`) et après chaque match ; limogeage = échec ; écran de fin puis poursuite libre.

## Limites
- Écrans et notifications compilés par la CI Unity, non vus sur appareil ni sur Fold.
- Les adversaires réserve/U19 n'ont pas d'effectif : seule leur force est estimée. Pas de blessures, de cartons ni de joueurs de première équipe prêtés à la réserve de l'adversaire.
- Les secondes carrières ne remplacent pas encore les entraîneurs IA ; les managers restent des entrées d'adjoint ambitieux.
