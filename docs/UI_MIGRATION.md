# Briefs de migration par groupe d'écrans

À lire d'abord : `docs/UI_REFONTE.md`, `docs/UI_REGLES.md`, `docs/UI_AUDIT.md` (constats par écran, s'ils sont sur main), `CLAUDE.md`, `AGENTS.md`.

## Commun à tous les briefs
- Branche `feat/ux-<groupe>` depuis `main` à jour, un groupe par PR, rebasage par fusion de `main` (jamais de force-push).
- Avant de toucher un écran : lister ses actions et leurs `name`. Après : toutes présentes, mêmes `name`.
- Acceptation, à tous les formats de `UxFormats` (`Editor/CiUiScroll.cs` : déplié 2448 x 1848 et 2212 x 1670 en interface normale et petite, plié, paysage) :
  1. contenu défilant >= 55 % de la hauteur dès l'ouverture, bandeau de chiffres et filtres compris dans le reste ;
  2. aucune action coupée en bas : `KitScreen` pour tout formulaire ou toute fiche avec actions ;
  3. aucun texte tronqué, superposé, en anglais, ni URL ou date ISO ;
  4. cibles >= 48 unités ; aucune liste qui bouge après une action sur une ligne ;
  5. onglet et filtre mettent à jour la zone concernée sans `Build()`.
- Tests : ajouter l'écran à `BuildRefonteSteps` (capture et `CheckShell`) et à `BuildScrollKeeperSteps` s'il a une liste ; logique nouvelle dans `Core/` avec test EditMode. Lire les captures avant et après.
- Livraison : CI `compile` avec tests, film `film/ui-refonte-<groupe>-N`, une ligne de CHANGELOG, PR.

## A. Mercato
Fichiers : `RecruitmentWorkspaceUI`, `RecruitmentHubUI`, `RecruitmentTrackingUI`, `RecruitmentIntelligenceUI`, `ScoutingWorkspaceUI`, `ScoutingDepartmentUI`, `ProfessionalUI` (TransferDialog, SaleNegotiationDialog).
- **Marché** : onglet d'ouverture à la place de Synthèse. Une seule ligne d'outils : recherche, « Filtres (n) », ordre. Postes, marché, pays, championnat, nationalité, âge, budgets dans une feuille « Filtres » avec `KitScreen` et barre « Réinitialiser / Voir N joueurs ». Budgets et suivis dans la ligne de résumé, plus de bandeau séparé.
- **Ligne de joueur** : portrait, nom, poste et âge, club, valeur, connaissance. Étoile et « Offre » seulement ; toucher la ligne sélectionne (deux volets) ou ouvre la fiche.
- **Détail** : `KitMasterDetail` ; le socle a déjà mis les actions en barre fixe et fait défiler les informations ; reste à remplacer les initiales par le portrait et à renommer les actions « Faire une offre », « Observer », « Suivre », « Fiche » en barre fixe, le reste défile.
- **8 onglets vers 4** : Marché, Suivis, Observation (Missions, Rapports, Détection), Dossiers ; Synthèse et Analyse deviennent des cartes repliables d'Observation.
- **Négociation** : étapes visibles (Club, Joueur, Récapitulatif), champs de nombre du composant commun, coût total toujours affiché dans la barre d'actions, brouillon conservé si on ferme.
- Mesures : offre en 3 touches depuis l'accueil, observation en 2 ; 5 lignes visibles au moins sur le Fold déplié normal.

## B. Effectif, fiche joueur, contrats
Fichiers : `SquadUI`, `PlayerProfileUI`, `PlayerCareerUI`, `PlayerStatsUI`, `PlayerNotesUI`, `PlayerComparisonUI`, `ClubDepthUI` (ContractsPage). Partir du résultat de fix/fiche-joueur-fold.
- **Effectif** : outils sur une ligne ; volet détail avec forme, contrat, moral et barre « Fiche, Prolonger, Discuter, Comparer ».
- **Fiche** : 9 onglets vers 5 : Aperçu, Attributs, Saison (Statistiques, Notes), Carrière, Contrat et relations. Progression dans Aperçu ; Sources dans un lien discret. Précédent / Suivant pour parcourir la liste d'origine sans refermer.
- **Fins de contrat** : trier par échéance, bouton « Prolonger » sur la ligne.
- Mesures : prolonger en 3 touches ; fermer la fiche rend la liste au pixel près.

## T. Tactique
Fichiers : `TacticsLayoutUI`, `TacticalBoardUI`, `TacticsDepthUI`, `TacticsExtrasUI`. Partir de fix/tactique-fold.
- Terrain entier visible sans défiler à tous les formats ; volet droit = remplaçants du poste choisi, note et écart.
- Remplacer : toucher le poste, toucher le remplaçant ; `ToastUndo` après chaque changement.
- Consignes par thème (Avec ballon, Sans ballon, Transitions) sans reconstruire l'écran (11 `Build()` aujourd'hui).
- Mesures : 0 étiquette superposée ; remplacement en 3 touches depuis l'accueil.

## C. Messages et conversations
Fichiers : `MessagesWorkspaceUI`, `PlayerDiscussionWorkspaceUI`, `AgreementReviewUI`, `ClubRelationshipsUI` (presse).
- `KitMasterDetail` : fils à gauche, conversation à droite ; en plié la conversation s'ouvre en fenêtre.
- Puces de filtre : Tous, À traiter, Transferts, Joueurs, Club. « Tout marquer comme lu » dans la ligne de recherche.
- La décision (Accepter, Refuser, Négocier) en barre fixe ; après décision, le message à traiter suivant s'affiche.
- Mesures : traiter trois messages sans revenir à la liste ; 5 fils visibles au moins.

## D. Calendrier et parcours de match
Fichiers : `CalendarWorkspaceUI`, `CalendarPlanningUI`, `ProfessionalUI` (ProfessionalMatchLobby), `PrematchPresentationUI`, `MatchBroadcastUI`, `MatchBenchUI`, `MatchInstructionsUI`, `MatchAnalysisUI`, `MatchStoryUI`, `MatchLifeUI`.
- **Calendrier** : liste des rencontres centrée sur aujourd'hui, mois à droite en deux volets.
- **Avant-match** : un seul écran (adversaire, onze, causerie) et « Coup d'envoi » en barre fixe ; le programme devient facultatif.
- **En direct** : commandes sur une ligne ; Consignes et Banc en feuille latérale, le terrain reste visible.
- **Après-match** : résultat, notes, faits marquants, puis « Continuer ».
- Mesures : match du jour en 2 touches ; remplacement en 3 touches pendant le match. Ne pas modifier le rendu 3D.

## E. Finances, partenaires, direction, infrastructures
Fichiers : `ProfessionalUI` (FinancePage), `SponsorshipUI`, `CommercialCareerReviewUI`, `FrontOfficeUI`, `BoardObjectiveUI`, `ManagementUI` (Facilities).
- Quatre chiffres clés, puis « ce qui a changé ce mois-ci » ; comptabilité repliée.
- **Partenaires** : une carte par emplacement (partenaire, montant, échéance) ; la proposition s'ouvre dans le volet droit, champs de nombre communs, « Accepter / Contre-proposer » en barre fixe. Retirer l'adresse Wikipédia affichée sous les maillots.
- **Direction** : 7 onglets vers 4 (Conseil, Stade et revenus, Supporteurs, Club).
- Mesures : aucune URL ; proposition signée ou refusée en 3 touches.

## F. Vestiaire, staff, santé
Fichiers : `ManagementDepthUI`, `CoachOfficeUI`, `StaffUI`, `ManagementUI` (Medical), `CareerStoriesUI`.
- Entraînement : semaine en grille lisible, charge et thème en choix segmentés ; déplacer ici la carte « charge du groupe » de l'accueil et n'y laisser qu'un résumé.
- Staff : postes à gauche, candidats du poste à droite ; pagination remplacée par une `ListView`.
- Santé : blessés triés par retour, décision médicale en une touche avec conséquences écrites.
- Mesures : changer la charge en 2 touches.

## G. Formation, équipes
Fichiers : `AcademyHubUI`, `AcademyWorkspaceUI`, `ClubDepthUI` (TeamsPage), `SeasonPlanningUI`.
- 7 onglets vers 4 (Aperçu, Joueurs, Prêts, Encadrement) ; mêmes lignes de joueur et même volet détail que l'Effectif.
- Mesures : promouvoir un jeune en 3 touches ; une seule présentation de joueur dans tout le jeu.

## H. Données, statistiques
Fichiers : `DataCenterUI`, `PlayerStatsUI`, `DataChartElement`, `RadarChartElement`.
- Choix du sujet (équipe, joueur, adversaire) dans une ligne ; graphique au-dessus de la ligne de flottaison ; phrase de lecture sous chaque graphique.
- Sept `Build()` remplacés par la mise à jour du panneau.
- Mesures : graphique >= 45 % de la hauteur ; légende >= 12.

## I. Sélection nationale
Fichier : `NationalTeamUI` (12 `Build()`).
- Liste des 23 en `KitMasterDetail` avec compteur « 21 / 23 » dans la barre fixe ; `ListView` au lieu de « Afficher plus ».
- Mesures : retenir un joueur ne déplace jamais la liste ; noms de pays en français.

## J. Carrière, histoire, succès, réglages, lancement
Fichiers : `ProfessionalUI` (ManagerPage, SettingsPage), `SeasonStoryUI`, `ClubHistoryUI`, `MobileClubUI`, `SocialUI`, `ManagementUI` (Club, Integrity), `LaunchMenuUI`, `DataEditorUI`, `DataProvenanceUI`, `PerformanceUI`.
- Réglages par sections repliables (Affichage, Match, Son, Données, Crédits) ; sources et liens dans Crédits seulement.
- Lancement : « Reprendre » en premier et visible sans défiler.
- « Changer de club » efface une carrière : le dire dans le titre et garder la confirmation.
- Mesures : reprendre en 1 touche ; aucun texte technique hors Crédits.
