# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold déplié 2448×1848, interface petite (réglage de Victor) · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 79 · constats : **0 graves, 14 majeurs, 36 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 5 · exceptions obsolètes : 6.

## Régressions (échec du contrôle)
- depliepetit|Staff & délégation|chrome : 1 constat(s) hors baseline
- depliepetit|Centre de formation|chrome : 1 constat(s) hors baseline
- depliepetit|Centre de formation > Aperçu|tronque : 1 constat(s) hors baseline
- depliepetit|Histoire du club > Records|tronque : 1 constat(s) hors baseline
- depliepetit|Réglages|tronque : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- depliepetit|Direction|tactile : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Match > Banc|chrome : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Match > Banc|contenu : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Sélection|tactile : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Vestiaire|tactile : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (14)
- [depliepetit] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [depliepetit] Centre de formation · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Centre de gestion · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Match > Régie · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Négociation de transfert · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Staff & délégation · chrome : en-tête et barres fixes = 43 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [depliepetit] Centre de formation > Aperçu · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Réputation », « Jeunes suivis », « Championnat U19 · Ligue 1 », « 0 j · 0 pts · +0 »
- [depliepetit] Fiche entraînement · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Tadjidine Mmadi · 19 ans · marge 5 », « Keyliane Abdallah · 20 ans · marge 4 », « Jelle Van Neck · 22 ans · progression t… », « CJ Egan-Riley · 23 ans · marge 7 »
- [depliepetit] Finances & partenaires · tronque : 9 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Partenariat (2) », « 8,22 M€ »
- [depliepetit] Finances & partenaires > Comptabilité · tronque : 9 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Encaissé », « 212 491 € »
- [depliepetit] Finances & partenaires > Partenaires · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Résilier (2,77 M€) », « 1 k€ »
- [depliepetit] Histoire du club > Records · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Aucun », « Aucun », « Aucun »
- [depliepetit] Réglages · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Affichage », « Match », « Son », « Crédits »

### mineur (36)
- [depliepetit] Accueil · tactile : 4 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 216×44, « Préparer le match » 132×44, « Préparer la tactique » 162×44, « Rapport sur l’adversaire » 186×44
- [depliepetit] Calendrier > Préparation · tactile : 2 cible(s) < 48 dp (réels), ex. « Régler la charge » 349×44, « Délégation » 349×45
- [depliepetit] Centre de formation > Aperçu · tactile : 5 cible(s) < 48 dp (réels), ex. « U19 » 76×44, « Réserve U21 » 123×44, « Équipes » 62×45, « Appliquer » 235×44
- [depliepetit] Centre de formation > Encadrement · tactile : 4 cible(s) < 48 dp (réels), ex. « Staff et délégation » 427×44, « Proposer l’affiliation » 271×44, « Journée de détection » 271×45, « Infrastructures » 271×44
- [depliepetit] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Voir les joueurs » 163×44
- [depliepetit] Centre de gestion · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Menu principal » 141×44
- [depliepetit] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Sources et finances publiées » 735×44
- [depliepetit] Fiche entraînement · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Infrastructures · tactile : 4 cible(s) < 48 dp (réels), ex. « Demander au propriétaire » 352×44, « Financer avec le club » 352×45, « Demander au propriétaire » 353×44, « Financer avec le club » 353×45
- [depliepetit] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×45, « Copier le diagnostic » 178×45, « Reprendre » 126×45
- [depliepetit] Match > Régie · tactile : 5 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Éloigner » 92×45, « Rapprocher » 118×45, « Signaler un problème » 750×45
- [depliepetit] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×45
- [depliepetit] Négociation de transfert · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Stage d'été · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Réserver le stage » 709×44
- [depliepetit] Vie du match · tactile : 4 cible(s) < 48 dp (réels), ex. « Adversaire » 114×45, « Inscriptions » 117×45, « Clôture » 86×45, « Médias » 86×45
- [depliepetit] Accueil · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « 9e », « Strasbourg », « 11e »
- [depliepetit] Calendrier · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « aucun match joué »
- [depliepetit] Centre de formation > Encadrement · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Entraîneur des jeunes », « Recruteur », « AJ Auxerre »
- [depliepetit] Fiche club (autre club) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « AJ Auxerre »
- [depliepetit] Finances & partenaires > Billetterie · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « 22 € »
- [depliepetit] Histoire du club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Salle des trophées »
- [depliepetit] Histoire du club > Cérémonies · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [depliepetit] Histoire du club > Entraîneur · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Palmarès de l'entraîneur »
- [depliepetit] Histoire du club > Légendes · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [depliepetit] Histoire du club > Saisons · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [depliepetit] Lancement > Accueil · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Choisir un club et votre expérience de … », « Sauvegardes »
- [depliepetit] Lancement > Nouvelle carrière · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Nouvelle carrière »
- [depliepetit] Match > Consignes rapides · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Consignes »
- [depliepetit] Match terminé (analyse) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Marseille »
- [depliepetit] Mercato · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Valeur estimée », « Faire une offre »
- [depliepetit] Négociation de transfert · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « 370 000 € », « 0 € »
- [depliepetit] Réseaux · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Supporter »
- [depliepetit] Santé · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « à décider », « 2 / 5 »
- [depliepetit] Succès · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 10 »
- [depliepetit] Vestiaire · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « La charge du groupe », « +2.8 », « familiarité 4-3-3 »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| depliepetit | Accueil | 14 % | 86 % | 0 / 0 / 2 | ![](depliepetit--001-accueil.jpg) |
| depliepetit | Messages | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](depliepetit--002-messages.jpg) |
| depliepetit | Calendrier | 19 % | 81 % | 0 / 0 / 1 | ![](depliepetit--003-calendrier.jpg) |
| depliepetit | Calendrier > liste déroulante | 34 % | 66 % | 0 / 0 / 0 | ![](depliepetit--004-calendrier-liste-deroulante.jpg) |
| depliepetit | Calendrier > Préparation | 19 % | 81 % | 0 / 0 / 1 | ![](depliepetit--005-calendrier-preparation.jpg) |
| depliepetit | Match (avant-match) | 21 % | 79 % | 0 / 0 / 0 | ![](depliepetit--006-match-avant-match.jpg) |
| depliepetit | Presse | 12 % | 88 % (tient) | 0 / 0 / 0 | ![](depliepetit--007-presse.jpg) |
| depliepetit | Réseaux | 12 % | 88 % (tient) | 0 / 0 / 1 | ![](depliepetit--008-reseaux.jpg) |
| depliepetit | Effectif | 31 % | 69 % | 0 / 0 / 0 | ![](depliepetit--009-effectif.jpg) |
| depliepetit | Effectif > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--010-effectif-liste-deroulante.jpg) |
| depliepetit | Vestiaire | 19 % | 81 % | 0 / 0 / 1 | ![](depliepetit--011-vestiaire.jpg) |
| depliepetit | Vestiaire > liste déroulante | 43 % | 57 % (tient) | 0 / 0 / 0 | ![](depliepetit--012-vestiaire-liste-deroulante.jpg) |
| depliepetit | Staff & délégation | 43 % | 57 % | 0 / 1 / 0 | ![](depliepetit--013-staff-delegation.jpg) |
| depliepetit | Staff & délégation > liste déroulante | 68 % | 32 % (tient) | 0 / 0 / 0 | ![](depliepetit--014-staff-delegation-liste-deroulante.jpg) |
| depliepetit | Centre de formation | 38 % | 62 % | 0 / 1 / 0 | ![](depliepetit--015-centre-de-formation.jpg) |
| depliepetit | Centre de formation > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--016-centre-de-formation-liste-deroulante.jpg) |
| depliepetit | Centre de formation > Aperçu | 20 % | 80 % | 0 / 1 / 1 | ![](depliepetit--017-centre-de-formation-apercu.jpg) |
| depliepetit | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](depliepetit--018-centre-de-formation-prets.jpg) |
| depliepetit | Centre de formation > Encadrement | 20 % | 80 % | 0 / 0 / 2 | ![](depliepetit--019-centre-de-formation-encadrement.jpg) |
| depliepetit | Santé | 12 % | 88 % (tient) | 0 / 0 / 1 | ![](depliepetit--020-sante.jpg) |
| depliepetit | Équipes | 25 % | 75 % | 0 / 0 / 0 | ![](depliepetit--021-equipes.jpg) |
| depliepetit | Statistiques | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--022-statistiques.jpg) |
| depliepetit | Données | 27 % | 73 % (tient) | 0 / 0 / 0 | ![](depliepetit--023-donnees.jpg) |
| depliepetit | Mercato | 31 % | 69 % | 0 / 0 / 1 | ![](depliepetit--024-mercato.jpg) |
| depliepetit | Mercato > liste déroulante | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](depliepetit--025-mercato-liste-deroulante.jpg) |
| depliepetit | Mercato > Suivis | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--026-mercato-suivis.jpg) |
| depliepetit | Mercato > Observation | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--027-mercato-observation.jpg) |
| depliepetit | Mercato > Dossiers | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--028-mercato-dossiers.jpg) |
| depliepetit | Fins de contrat | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](depliepetit--029-fins-de-contrat.jpg) |
| depliepetit | Finances & partenaires | 27 % | 73 % | 0 / 1 / 0 | ![](depliepetit--030-finances-partenaires.jpg) |
| depliepetit | Finances & partenaires > Billetterie | 27 % | 73 % | 0 / 0 / 1 | ![](depliepetit--031-finances-partenaires-billetterie.jpg) |
| depliepetit | Finances & partenaires > Partenaires | 27 % | 73 % | 0 / 1 / 0 | ![](depliepetit--032-finances-partenaires-partenaires.jpg) |
| depliepetit | Finances & partenaires > Comptabilité | 27 % | 73 % | 0 / 1 / 0 | ![](depliepetit--033-finances-partenaires-comptabilite.jpg) |
| depliepetit | Direction | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--034-direction.jpg) |
| depliepetit | Direction > Stade et revenus | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--035-direction-stade-et-revenus.jpg) |
| depliepetit | Direction > Supporteurs | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--036-direction-supporteurs.jpg) |
| depliepetit | Direction > Club | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--037-direction-club.jpg) |
| depliepetit | Infrastructures | 12 % | 88 % | 0 / 0 / 1 | ![](depliepetit--038-infrastructures.jpg) |
| depliepetit | Vie du match | 24 % | 76 % | 0 / 0 / 1 | ![](depliepetit--039-vie-du-match.jpg) |
| depliepetit | Sélection | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--040-selection.jpg) |
| depliepetit | Histoire du club | 32 % | 68 % (tient) | 0 / 0 / 1 | ![](depliepetit--041-histoire-du-club.jpg) |
| depliepetit | Histoire du club > Records | 32 % | 68 % (tient) | 0 / 1 / 0 | ![](depliepetit--042-histoire-du-club-records.jpg) |
| depliepetit | Histoire du club > Légendes | 32 % | 68 % (tient) | 0 / 0 / 1 | ![](depliepetit--043-histoire-du-club-legendes.jpg) |
| depliepetit | Histoire du club > Saisons | 32 % | 68 % (tient) | 0 / 0 / 1 | ![](depliepetit--044-histoire-du-club-saisons.jpg) |
| depliepetit | Histoire du club > Cérémonies | 32 % | 68 % (tient) | 0 / 0 / 1 | ![](depliepetit--045-histoire-du-club-ceremonies.jpg) |
| depliepetit | Histoire du club > Entraîneur | 32 % | 68 % | 0 / 0 / 1 | ![](depliepetit--046-histoire-du-club-entraineur.jpg) |
| depliepetit | Carrière | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--047-carriere.jpg) |
| depliepetit | Carrière > Vie du club | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--048-carriere-vie-du-club.jpg) |
| depliepetit | Carrière > Archives | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--049-carriere-archives.jpg) |
| depliepetit | Succès | 12 % | 88 % | 0 / 0 / 1 | ![](depliepetit--050-succes.jpg) |
| depliepetit | Zone grise | 12 % | 88 % | 0 / 0 / 0 | ![](depliepetit--051-zone-grise.jpg) |
| depliepetit | Réglages | 21 % | 79 % (tient) | 0 / 1 / 0 | ![](depliepetit--052-reglages.jpg) |
| depliepetit | Réglages > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--053-reglages-liste-deroulante.jpg) |
| depliepetit | Changer de club | 12 % | 88 % | 0 / 0 / 0 | ![](depliepetit--054-changer-de-club.jpg) |
| depliepetit | Boîte de réception > message | 37 % | 63 % (tient) | 0 / 0 / 0 | ![](depliepetit--055-boite-de-reception-message.jpg) |
| depliepetit | Centre de gestion | 42 % | 58 % | 0 / 1 / 1 | ![](depliepetit--056-centre-de-gestion.jpg) |
| depliepetit | Fiche club (autre club) | 25 % | 75 % | 0 / 0 / 2 | ![](depliepetit--057-fiche-club-autre-club.jpg) |
| depliepetit | Fiche entraînement | 25 % | 75 % | 0 / 1 / 1 | ![](depliepetit--058-fiche-entrainement.jpg) |
| depliepetit | Fiche entraînement > liste déroulante | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](depliepetit--059-fiche-entrainement-liste-deroulante.jpg) |
| depliepetit | Négociation de transfert | 40 % | 60 % | 0 / 1 / 2 | ![](depliepetit--060-negociation-de-transfert.jpg) |
| depliepetit | Négociation de transfert > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--061-negociation-de-transfert-liste-deroulante.jpg) |
| depliepetit | Stage d'été | 34 % | 66 % (tient) | 0 / 0 / 1 | ![](depliepetit--062-stage-d-ete.jpg) |
| depliepetit | Stage d'été > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--063-stage-d-ete-liste-deroulante.jpg) |
| depliepetit | Crédits photos | 25 % | 75 % | 0 / 2 / 1 | ![](depliepetit--064-credits-photos.jpg) |
| depliepetit | Lancement > Accueil | 26 % | 74 % | 0 / 0 / 1 | ![](depliepetit--065-lancement-accueil.jpg) |
| depliepetit | Lancement > Nouvelle carrière | 35 % | 65 % | 0 / 0 / 1 | ![](depliepetit--066-lancement-nouvelle-carriere.jpg) |
| depliepetit | Lancement > Nouvelle carrière > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| depliepetit | Lancement > Défis | 35 % | 65 % | 0 / 0 / 0 | ![](depliepetit--068-lancement-defis.jpg) |
| depliepetit | Lancement > Défis > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--069-lancement-defis-liste-deroulante.jpg) |
| depliepetit | Lancement > Sauvegardes | 35 % | 65 % | 0 / 0 / 0 | ![](depliepetit--070-lancement-sauvegardes.jpg) |
| depliepetit | Lancement > Réglages | 35 % | 65 % | 0 / 0 / 0 | ![](depliepetit--071-lancement-reglages.jpg) |
| depliepetit | Lancement > Réglages > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--072-lancement-reglages-liste-deroulante.jpg) |
| depliepetit | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](depliepetit--073-match-en-direct-pause.jpg) |
| depliepetit | Match > Consignes rapides | 19 % | 81 % | 0 / 0 / 1 | ![](depliepetit--074-match-consignes-rapides.jpg) |
| depliepetit | Match > Banc | 16 % | 84 % | 0 / 0 / 0 | ![](depliepetit--075-match-banc.jpg) |
| depliepetit | Match > Régie | 40 % | 60 % | 0 / 1 / 1 | ![](depliepetit--076-match-regie.jpg) |
| depliepetit | Match > Régie > liste déroulante | 84 % | 16 % (tient) | 0 / 0 / 0 | ![](depliepetit--077-match-regie-liste-deroulante.jpg) |
| depliepetit | Match > Fluidité | - | - | 0 / 0 / 1 | ![](depliepetit--078-match-fluidite.jpg) |
| depliepetit | Match terminé (analyse) | - | - | 0 / 0 / 1 | ![](depliepetit--079-match-termine-analyse.jpg) |
