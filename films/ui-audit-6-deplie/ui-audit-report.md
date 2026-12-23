# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold déplié 2448×1848, interface normale · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 79 · constats : **0 graves, 20 majeurs, 19 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 6 · exceptions obsolètes : 6.

## Régressions (échec du contrôle)
- deplie|Staff & délégation|chrome : 1 constat(s) hors baseline
- deplie|Centre de formation|chrome : 1 constat(s) hors baseline
- deplie|Centre de formation > Encadrement|tronque : 1 constat(s) hors baseline
- deplie|Histoire du club > Records|tronque : 1 constat(s) hors baseline
- deplie|Histoire du club > Entraîneur|chrome : 1 constat(s) hors baseline
- deplie|Réglages|tronque : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- deplie|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- deplie|Match > Banc|chrome : 0 < 1 (retirer ou baisser l'exception)
- deplie|Match > Banc|contenu : 0 < 1 (retirer ou baisser l'exception)
- deplie|Match > Consignes rapides|chrome : 0 < 1 (retirer ou baisser l'exception)
- deplie|Mercato > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- deplie|Sélection|chrome : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (20)
- [deplie] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [deplie] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Centre de formation · chrome : en-tête et barres fixes = 43 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Centre de gestion · chrome : en-tête et barres fixes = 46 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Histoire du club > Entraîneur · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Lancement > Défis · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Lancement > Nouvelle carrière · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Lancement > Réglages · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Lancement > Sauvegardes · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Match > Régie · chrome : en-tête et barres fixes = 44 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Négociation de transfert · chrome : en-tête et barres fixes = 44 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Staff & délégation · chrome : en-tête et barres fixes = 48 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Stage d'été · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [deplie] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [deplie] Centre de formation > Encadrement · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « Entraîneur des jeunes », « Délégation », « Clubs affiliés », « AJ Auxerre »
- [deplie] Finances & partenaires · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « trésorerie », « salaires / mois », « transferts », « Marge salariale / mois »
- [deplie] Finances & partenaires > Billetterie · tronque : 6 texte(s) tronqué(s) ou coupé(s), ex. « trésorerie », « salaires / mois », « transferts », « 22 € »
- [deplie] Finances & partenaires > Partenaires · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « trésorerie », « salaires / mois », « transferts », « 1,01 M€ »
- [deplie] Histoire du club > Records · tronque : 8 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes », « Aucun », « Aucun »
- [deplie] Réglages · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « Affichage », « Match », « Son », « Notifications »

### mineur (19)
- [deplie] Accueil · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « 11e »
- [deplie] Calendrier · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Notre forme »
- [deplie] Centre de formation > Aperçu · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Formés au club », « Installations », « Arrivée prévue »
- [deplie] Centre de formation > Prêts · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Aucun jeune prêté »
- [deplie] Direction > Club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [deplie] Finances & partenaires > Comptabilité · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « trésorerie », « salaires / mois », « transferts »
- [deplie] Histoire du club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes »
- [deplie] Histoire du club > Cérémonies · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes »
- [deplie] Histoire du club > Entraîneur · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes », « Saisons dirigées »
- [deplie] Histoire du club > Légendes · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes »
- [deplie] Histoire du club > Saisons · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Saisons », « Légendes », « Champions de votre division »
- [deplie] Lancement > Défis · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Défis »
- [deplie] Lancement > Réglages · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Réglages »
- [deplie] Match > Consignes rapides · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Consignes »
- [deplie] Match > Fluidité · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Fluidité du match »
- [deplie] Match en direct (pause) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Préparation du match »
- [deplie] Réseaux · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Supporter »
- [deplie] Santé · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « 2 / 5 », « pôle médical »
- [deplie] Succès · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 5 », « 0 / 10 »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| deplie | Accueil | 15 % | 85 % | 0 / 0 / 1 | ![](deplie--001-accueil.jpg) |
| deplie | Messages | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](deplie--002-messages.jpg) |
| deplie | Calendrier | 22 % | 78 % | 0 / 0 / 1 | ![](deplie--003-calendrier.jpg) |
| deplie | Calendrier > liste déroulante | 36 % | 64 % | 0 / 1 / 0 | ![](deplie--004-calendrier-liste-deroulante.jpg) |
| deplie | Calendrier > Préparation | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--005-calendrier-preparation.jpg) |
| deplie | Match (avant-match) | 24 % | 76 % | 0 / 0 / 0 | ![](deplie--006-match-avant-match.jpg) |
| deplie | Presse | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--007-presse.jpg) |
| deplie | Réseaux | 13 % | 87 % (tient) | 0 / 0 / 1 | ![](deplie--008-reseaux.jpg) |
| deplie | Effectif | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--009-effectif.jpg) |
| deplie | Effectif > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--010-effectif-liste-deroulante.jpg) |
| deplie | Vestiaire | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--011-vestiaire.jpg) |
| deplie | Vestiaire > liste déroulante | 37 % | 63 % (tient) | 0 / 0 / 0 | ![](deplie--012-vestiaire-liste-deroulante.jpg) |
| deplie | Staff & délégation | 48 % | 52 % | 0 / 1 / 0 | ![](deplie--013-staff-delegation.jpg) |
| deplie | Staff & délégation > liste déroulante | 64 % | 36 % (tient) | 0 / 0 / 0 | ![](deplie--014-staff-delegation-liste-deroulante.jpg) |
| deplie | Centre de formation | 43 % | 57 % | 0 / 1 / 0 | ![](deplie--015-centre-de-formation.jpg) |
| deplie | Centre de formation > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--016-centre-de-formation-liste-deroulante.jpg) |
| deplie | Centre de formation > Aperçu | 22 % | 78 % | 0 / 0 / 1 | ![](deplie--017-centre-de-formation-apercu.jpg) |
| deplie | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](deplie--018-centre-de-formation-prets.jpg) |
| deplie | Centre de formation > Encadrement | 22 % | 78 % | 0 / 1 / 0 | ![](deplie--019-centre-de-formation-encadrement.jpg) |
| deplie | Santé | 13 % | 87 % (tient) | 0 / 0 / 1 | ![](deplie--020-sante.jpg) |
| deplie | Équipes | 28 % | 72 % | 0 / 0 / 0 | ![](deplie--021-equipes.jpg) |
| deplie | Statistiques | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--022-statistiques.jpg) |
| deplie | Données | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--023-donnees.jpg) |
| deplie | Mercato | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--024-mercato.jpg) |
| deplie | Mercato > liste déroulante | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](deplie--025-mercato-liste-deroulante.jpg) |
| deplie | Mercato > Suivis | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--026-mercato-suivis.jpg) |
| deplie | Mercato > Observation | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--027-mercato-observation.jpg) |
| deplie | Mercato > Dossiers | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--028-mercato-dossiers.jpg) |
| deplie | Fins de contrat | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--029-fins-de-contrat.jpg) |
| deplie | Finances & partenaires | 30 % | 70 % | 0 / 1 / 0 | ![](deplie--030-finances-partenaires.jpg) |
| deplie | Finances & partenaires > Billetterie | 30 % | 70 % | 0 / 1 / 0 | ![](deplie--031-finances-partenaires-billetterie.jpg) |
| deplie | Finances & partenaires > Partenaires | 30 % | 70 % | 0 / 1 / 0 | ![](deplie--032-finances-partenaires-partenaires.jpg) |
| deplie | Finances & partenaires > Comptabilité | 30 % | 70 % | 0 / 0 / 1 | ![](deplie--033-finances-partenaires-comptabilite.jpg) |
| deplie | Direction | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--034-direction.jpg) |
| deplie | Direction > Stade et revenus | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--035-direction-stade-et-revenus.jpg) |
| deplie | Direction > Supporteurs | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--036-direction-supporteurs.jpg) |
| deplie | Direction > Club | 27 % | 73 % | 0 / 0 / 1 | ![](deplie--037-direction-club.jpg) |
| deplie | Infrastructures | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--038-infrastructures.jpg) |
| deplie | Vie du match | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--039-vie-du-match.jpg) |
| deplie | Sélection | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--040-selection.jpg) |
| deplie | Histoire du club | 36 % | 64 % (tient) | 0 / 0 / 1 | ![](deplie--041-histoire-du-club.jpg) |
| deplie | Histoire du club > Records | 36 % | 64 % (tient) | 0 / 1 / 0 | ![](deplie--042-histoire-du-club-records.jpg) |
| deplie | Histoire du club > Légendes | 36 % | 64 % (tient) | 0 / 0 / 1 | ![](deplie--043-histoire-du-club-legendes.jpg) |
| deplie | Histoire du club > Saisons | 36 % | 64 % (tient) | 0 / 0 / 1 | ![](deplie--044-histoire-du-club-saisons.jpg) |
| deplie | Histoire du club > Cérémonies | 36 % | 64 % (tient) | 0 / 0 / 1 | ![](deplie--045-histoire-du-club-ceremonies.jpg) |
| deplie | Histoire du club > Entraîneur | 36 % | 64 % | 0 / 1 / 1 | ![](deplie--046-histoire-du-club-entraineur.jpg) |
| deplie | Carrière | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--047-carriere.jpg) |
| deplie | Carrière > Vie du club | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--048-carriere-vie-du-club.jpg) |
| deplie | Carrière > Archives | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--049-carriere-archives.jpg) |
| deplie | Succès | 13 % | 87 % | 0 / 0 / 1 | ![](deplie--050-succes.jpg) |
| deplie | Zone grise | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--051-zone-grise.jpg) |
| deplie | Réglages | 23 % | 77 % | 0 / 1 / 0 | ![](deplie--052-reglages.jpg) |
| deplie | Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--053-reglages-liste-deroulante.jpg) |
| deplie | Changer de club | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--054-changer-de-club.jpg) |
| deplie | Boîte de réception > message | 42 % | 58 % (tient) | 0 / 0 / 0 | ![](deplie--055-boite-de-reception-message.jpg) |
| deplie | Centre de gestion | 46 % | 54 % | 0 / 1 / 0 | ![](deplie--056-centre-de-gestion.jpg) |
| deplie | Fiche club (autre club) | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--057-fiche-club-autre-club.jpg) |
| deplie | Fiche entraînement | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--058-fiche-entrainement.jpg) |
| deplie | Fiche entraînement > liste déroulante | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](deplie--059-fiche-entrainement-liste-deroulante.jpg) |
| deplie | Négociation de transfert | 44 % | 56 % | 0 / 1 / 0 | ![](deplie--060-negociation-de-transfert.jpg) |
| deplie | Négociation de transfert > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--061-negociation-de-transfert-liste-deroulante.jpg) |
| deplie | Stage d'été | 35 % | 65 % | 0 / 1 / 0 | ![](deplie--062-stage-d-ete.jpg) |
| deplie | Stage d'été > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--063-stage-d-ete-liste-deroulante.jpg) |
| deplie | Crédits photos | 27 % | 73 % | 0 / 2 / 0 | ![](deplie--064-credits-photos.jpg) |
| deplie | Lancement > Accueil | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--065-lancement-accueil.jpg) |
| deplie | Lancement > Nouvelle carrière | 39 % | 61 % | 0 / 1 / 0 | ![](deplie--066-lancement-nouvelle-carriere.jpg) |
| deplie | Lancement > Nouvelle carrière > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| deplie | Lancement > Défis | 39 % | 61 % | 0 / 1 / 1 | ![](deplie--068-lancement-defis.jpg) |
| deplie | Lancement > Défis > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--069-lancement-defis-liste-deroulante.jpg) |
| deplie | Lancement > Sauvegardes | 39 % | 61 % | 0 / 1 / 0 | ![](deplie--070-lancement-sauvegardes.jpg) |
| deplie | Lancement > Réglages | 39 % | 61 % | 0 / 1 / 1 | ![](deplie--071-lancement-reglages.jpg) |
| deplie | Lancement > Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--072-lancement-reglages-liste-deroulante.jpg) |
| deplie | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](deplie--073-match-en-direct-pause.jpg) |
| deplie | Match > Consignes rapides | 22 % | 78 % | 0 / 0 / 1 | ![](deplie--074-match-consignes-rapides.jpg) |
| deplie | Match > Banc | 18 % | 82 % | 0 / 0 / 0 | ![](deplie--075-match-banc.jpg) |
| deplie | Match > Régie | 44 % | 56 % | 0 / 1 / 0 | ![](deplie--076-match-regie.jpg) |
| deplie | Match > Régie > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](deplie--077-match-regie-liste-deroulante.jpg) |
| deplie | Match > Fluidité | - | - | 0 / 0 / 1 | ![](deplie--078-match-fluidite.jpg) |
| deplie | Match terminé (analyse) | - | - | 0 / 0 / 0 | ![](deplie--079-match-termine-analyse.jpg) |
