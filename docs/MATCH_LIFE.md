# Vie du match

Quatre chantiers autour du match : inscriptions de joueurs, jour de clôture du mercato, rapport d'adversaire, médias. Logique pure dans `Core/MatchLife/` (sans Unity), état unique `CareerWorld.matchLife` (`MatchLifeState`, instance vide pour une ancienne sauvegarde). Écran `Runtime/MatchLifeUI.cs` (page « Vie du match », menu VIE DU MANAGER, 4 onglets). Aucun tirage du générateur de carrière : les choix variables utilisent `MixedIdentity` (graine stable par clé), donc le moteur de match et `life.seed` ne bougent pas.

## Inscriptions (`SquadRegistration.cs`)
- Règles simplifiées, inspirées des règlements réels, par clé de compétition : `europe` (ucl/uel/uecl) 25 joueurs dont 8 formés localement dont 4 formés au club ; `league` selon le pays du championnat (Italie 25/8/4, Angleterre 25/8/0, Allemagne sans plafond, 8 dont 4, Espagne 25/3/0 ; autres pays : aucune liste, tous qualifiés). Un quota manquant réduit le plafond d'autant (comme à l'UEFA).
- Formé au club / dans la nation : années passées entre 15 et 21 ans, 3 ans minimum (`TrainedYearsRequired`). Formé localement = l'un ou l'autre. Liste B : joueur de 21 ans ou moins avec 2 ans au club dans la fenêtre, inscrit d'office, hors plafond.
- Parcours : la base n'a pas d'historique de clubs. Un joueur sans mouvement observé a un parcours dérivé de son identifiant (86 % formés dans leur nation, 75 % des moins de 22 ans formés dans leur club actuel, etc.), stable et jamais sauvegardé. Dès qu'un joueur change de club (suivi quotidien `TrainingScan`), son parcours est figé dans `matchLife.paths` et cumule les années par club et par pays. Limite : l'âge est approché par `age + 0,5`, et deux changements entre deux jours ne sont pas distingués.
- Calendrier : les listes ne se modifient que pendant le mercato (`WindowOpen`) ; rappels du secrétariat à 7 jours et 1 jour de la clôture ; à la clôture (`FinalizeRegistration`) le secrétariat répare une liste invalide et complète les places libres avec les meilleurs, puis elle est close jusqu'au mercato suivant.
- Effet : `Career.Available` refuse un joueur non inscrit à la compétition de la prochaine rencontre (amicaux et compétitions sans règle : aucun effet). La composition est donc corrigée comme pour une blessure.
- Clubs IA : `AiRegistration` calcule la liste à la demande (aucun état) ; elle n'agit pas sur la force des clubs IA, seulement sur les joueurs clés du rapport d'adversaire.

## Jour de clôture (`DeadlineDay.cs`)
- Dernier jour de chaque fenêtre (31 janvier, 1er septembre) : horloge 8 h à 23 h, `DeadlineStep` avance d'une heure. À 23 h `WindowOpen` devient faux. « Continuer » termine la journée automatiquement (`DeadlineFinish`).
- Négociation jusqu'à la clôture : les offres d'achat du manager ont une échéance le jour même (réponse à l'heure suivante, extraction de `ResolvePendingOffers`), les contre-propositions de vente aussi. Signer après 23 h est impossible.
- Offres de dernière minute pour les joueurs du club (30 % par heure à partir de 10 h, 4 au plus, 100 à 140 % de la valeur, échéance le jour même) ; achats de panique entre clubs IA (valeur x1,25, comptes et contrats comme une clause libératoire IA) et ventes forcées d'un club IA dont la trésorerie passe sous 5 % des recettes (valeur x0,85) ; activité croissante, ruée de la dernière heure ; échecs de dossier (texte seul).
- Fil d'actualité en direct (`DeadlineTicker`, 60 lignes) : transferts, offres, rumeurs, signatures et ventes du club.

## Rapport d'adversaire (`OppositionReport.cs`)
- Système et style : tactique que l'IA adverse jouerait contre notre onze (`MatchSimulation.OpponentTactic`, rendue publique, comportement inchangé). Joueurs clés : titulaires les mieux notés (but et passes de la saison, note moyenne de `SeasonStatLines`), filtrés par la liste inscrite pour une compétition à règle.
- Forces et faiblesses : aérien, vitesse, coups arrêtés, discipline (cartons de la saison et agressivité), comparés à notre onze ; ligne haute et pressing selon la tactique.
- Qualité = 0,6 x `assistant.tactics` + 0,4 x `scout.judging` (sur 20) : erreur maximale 12 points par indicateur à qualité nulle (stable par adversaire et saison), 3 à 5 joueurs clés, 2 à 4 forces et faiblesses.
- Conseils (au plus 2 à 4) appliqués en une touche via `MatchInstructionShortcuts` (pressing, ligne, largeur, rythme, jeu direct).

## Médias (`MediaReputation.cs`)
- Cinq journalistes (titres fictifs), position de -100 à +100 envers le manager, portée 2 à 5, goût sensationnaliste ou mesuré. Chaque réponse de conférence (calme, ambition, protéger, féliciter, critiquer l'arbitrage) déplace les positions selon ce goût (`ToneAppeal`, `PressDepth` inchangé) ; chaque semaine les résultats et un lent retour vers la neutralité les font bouger.
- Rumeurs : chaque semaine, les 8 meilleurs joueurs peuvent être cités à partir des clubs réellement intéressés (`InterestedClubs`, même filtre que `RecruitmentRival`) ; plus fréquent pendant le mercato et avec un journaliste sensationnaliste ; 21 jours. Effet : une raison « Rumeurs de transfert » dans l'humeur (`MoodBreakdown`, jusqu'à -6, pondérée par l'ambition du joueur), pas de choc immédiat sur le moral. Au-delà de -2,5 le joueur est « perturbé » (message de l'agent). Démenti public possible si la presse n'est pas hostile.
- Fil d'actualité de 80 entrées : conférences, rumeurs, bilan hebdomadaire.

## Limites
- Écran compilé par la CI Unity, non essayé sur appareil ; captures par une branche `film/ui-match-life`.
- Les règles d'inscription sont une approximation (pas de liste B continentale détaillée, pas de remplacement pour blessure longue, pas de règle de formation par âge de naissance).
- Aucun effet de la liste inscrite sur les clubs IA ; pas de clôture séparée pour les prêts ou précontrats.
