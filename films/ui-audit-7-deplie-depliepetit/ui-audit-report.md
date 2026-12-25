# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold déplié 2448×1848, interface normale, Fold déplié 2448×1848, interface petite (réglage de Victor) · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 157 · constats : **0 graves, 4 majeurs, 18 mineurs** · erreurs de parcours : 0.
Baseline : 57 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 0 · exceptions obsolètes : 7.

## Exceptions obsolètes (à retirer de la baseline)
- depliepetit|Fiche entraînement|tronque : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Finances & partenaires > Comptabilité|tronque : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Finances & partenaires > Partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- depliepetit|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- deplie|Finances & partenaires > Billetterie|tronque : 0 < 1 (retirer ou baisser l'exception)
- deplie|Finances & partenaires > Partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- deplie|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (4)
- [deplie] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [depliepetit] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [deplie] Négociation de transfert · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [depliepetit] Négociation de transfert · chrome : en-tête et barres fixes = 37 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)

### mineur (18)
- [depliepetit] Accueil · tactile : 4 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 216×44, « Préparer le match » 132×44, « Préparer la tactique » 162×44, « Rapport sur l’adversaire » 186×44
- [depliepetit] Calendrier · tactile : 2 cible(s) < 48 dp (réels), ex. « Régler la charge » 349×44, « Délégation » 349×45
- [depliepetit] Centre de formation > Aperçu · tactile : 5 cible(s) < 48 dp (réels), ex. « U19 » 76×44, « Réserve U21 » 123×44, « Équipes » 62×45, « Appliquer » 235×44
- [depliepetit] Centre de formation > Encadrement · tactile : 4 cible(s) < 48 dp (réels), ex. « Staff et délégation » 427×44, « Proposer l’affiliation » 271×44, « Journée de détection » 271×45, « Infrastructures » 271×44
- [depliepetit] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Voir les joueurs » 163×44
- [depliepetit] Centre de gestion · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Menu principal » 141×44
- [depliepetit] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Fiche club (autre club) · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Sources et finances publiées » 735×44, « Fiche » 73×44
- [depliepetit] Fiche entraînement · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Infrastructures · tactile : 4 cible(s) < 48 dp (réels), ex. « Demander au propriétaire » 352×44, « Financer avec le club » 352×45, « Demander au propriétaire » 353×44, « Financer avec le club » 353×45
- [depliepetit] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×45, « Copier le diagnostic » 178×45, « Reprendre » 126×45
- [depliepetit] Match > Régie · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Éloigner » 92×44, « Rapprocher » 118×44
- [depliepetit] Négociation de transfert · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [depliepetit] Stage d'été · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Réserver le stage » 709×44
- [depliepetit] Vie du match · tactile : 4 cible(s) < 48 dp (réels), ex. « Adversaire » 114×45, « Inscriptions » 117×45, « Clôture » 86×45, « Médias » 86×45
- [deplie] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « AJ Auxerre »
- [depliepetit] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « AJ Auxerre »
- [depliepetit] Mercato · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Faire une offre »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| deplie | Accueil | 15 % | 85 % | 0 / 0 / 0 | ![](deplie--001-accueil.jpg) |
| deplie | Messages | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](deplie--002-messages.jpg) |
| deplie | Calendrier | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--003-calendrier.jpg) |
| deplie | Calendrier > liste déroulante | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--004-calendrier-liste-deroulante.jpg) |
| deplie | Calendrier > Préparation | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--005-calendrier-preparation.jpg) |
| deplie | Match (avant-match) | 24 % | 76 % | 0 / 0 / 0 | ![](deplie--006-match-avant-match.jpg) |
| deplie | Presse | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--007-presse.jpg) |
| deplie | Réseaux | 13 % | 87 % (tient) | 0 / 0 / 0 | ![](deplie--008-reseaux.jpg) |
| deplie | Effectif | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--009-effectif.jpg) |
| deplie | Effectif > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--010-effectif-liste-deroulante.jpg) |
| deplie | Vestiaire | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--011-vestiaire.jpg) |
| deplie | Vestiaire > liste déroulante | 37 % | 63 % (tient) | 0 / 0 / 0 | ![](deplie--012-vestiaire-liste-deroulante.jpg) |
| deplie | Staff & délégation | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--013-staff-delegation.jpg) |
| deplie | Staff & délégation > liste déroulante | 64 % | 36 % (tient) | 0 / 0 / 0 | ![](deplie--014-staff-delegation-liste-deroulante.jpg) |
| deplie | Centre de formation | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--015-centre-de-formation.jpg) |
| deplie | Centre de formation > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--016-centre-de-formation-liste-deroulante.jpg) |
| deplie | Centre de formation > Aperçu | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--017-centre-de-formation-apercu.jpg) |
| deplie | Centre de formation > Prêts | - | - | 0 / 0 / 0 | ![](deplie--018-centre-de-formation-prets.jpg) |
| deplie | Centre de formation > Encadrement | 22 % | 78 % | 0 / 0 / 1 | ![](deplie--019-centre-de-formation-encadrement.jpg) |
| deplie | Santé | 13 % | 87 % (tient) | 0 / 0 / 0 | ![](deplie--020-sante.jpg) |
| deplie | Équipes | 28 % | 72 % | 0 / 0 / 0 | ![](deplie--021-equipes.jpg) |
| deplie | Statistiques | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--022-statistiques.jpg) |
| deplie | Données | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--023-donnees.jpg) |
| deplie | Mercato | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--024-mercato.jpg) |
| deplie | Mercato > liste déroulante | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](deplie--025-mercato-liste-deroulante.jpg) |
| deplie | Mercato > Suivis | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--026-mercato-suivis.jpg) |
| deplie | Mercato > Observation | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--027-mercato-observation.jpg) |
| deplie | Mercato > Dossiers | 22 % | 78 % | 0 / 0 / 0 | ![](deplie--028-mercato-dossiers.jpg) |
| deplie | Fins de contrat | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--029-fins-de-contrat.jpg) |
| deplie | Finances & partenaires | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--030-finances-partenaires.jpg) |
| deplie | Finances & partenaires > Billetterie | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--031-finances-partenaires-billetterie.jpg) |
| deplie | Finances & partenaires > Partenaires | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--032-finances-partenaires-partenaires.jpg) |
| deplie | Finances & partenaires > Comptabilité | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--033-finances-partenaires-comptabilite.jpg) |
| deplie | Direction | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--034-direction.jpg) |
| deplie | Direction > Stade et revenus | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--035-direction-stade-et-revenus.jpg) |
| deplie | Direction > Supporteurs | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--036-direction-supporteurs.jpg) |
| deplie | Direction > Club | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--037-direction-club.jpg) |
| deplie | Infrastructures | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--038-infrastructures.jpg) |
| deplie | Vie du match | 27 % | 73 % | 0 / 0 / 0 | ![](deplie--039-vie-du-match.jpg) |
| deplie | Sélection | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--040-selection.jpg) |
| deplie | Histoire du club | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--041-histoire-du-club.jpg) |
| deplie | Histoire du club > Records | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--042-histoire-du-club-records.jpg) |
| deplie | Histoire du club > Légendes | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--043-histoire-du-club-legendes.jpg) |
| deplie | Histoire du club > Saisons | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--044-histoire-du-club-saisons.jpg) |
| deplie | Histoire du club > Cérémonies | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](deplie--045-histoire-du-club-ceremonies.jpg) |
| deplie | Histoire du club > Entraîneur | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--046-histoire-du-club-entraineur.jpg) |
| deplie | Carrière | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--047-carriere.jpg) |
| deplie | Carrière > Vie du club | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--048-carriere-vie-du-club.jpg) |
| deplie | Carrière > Archives | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](deplie--049-carriere-archives.jpg) |
| deplie | Succès | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--050-succes.jpg) |
| deplie | Zone grise | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--051-zone-grise.jpg) |
| deplie | Réglages | 23 % | 77 % | 0 / 0 / 0 | ![](deplie--052-reglages.jpg) |
| deplie | Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--053-reglages-liste-deroulante.jpg) |
| deplie | Changer de club | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--054-changer-de-club.jpg) |
| deplie | Boîte de réception > message | 42 % | 58 % (tient) | 0 / 0 / 0 | ![](deplie--055-boite-de-reception-message.jpg) |
| deplie | Centre de gestion | 35 % | 65 % | 0 / 0 / 0 | ![](deplie--056-centre-de-gestion.jpg) |
| deplie | Fiche club (autre club) | 16 % | 84 % | 0 / 0 / 0 | ![](deplie--057-fiche-club-autre-club.jpg) |
| deplie | Fiche entraînement | 16 % | 84 % | 0 / 0 / 0 | ![](deplie--058-fiche-entrainement.jpg) |
| deplie | Fiche entraînement > liste déroulante | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](deplie--059-fiche-entrainement-liste-deroulante.jpg) |
| deplie | Négociation de transfert | 40 % | 60 % | 0 / 1 / 0 | ![](deplie--060-negociation-de-transfert.jpg) |
| deplie | Négociation de transfert > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--061-negociation-de-transfert-liste-deroulante.jpg) |
| deplie | Stage d'été | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](deplie--062-stage-d-ete.jpg) |
| deplie | Stage d'été > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--063-stage-d-ete-liste-deroulante.jpg) |
| deplie | Crédits photos | 16 % | 84 % | 0 / 1 / 0 | ![](deplie--064-credits-photos.jpg) |
| deplie | Lancement > Accueil | 30 % | 70 % | 0 / 0 / 0 | ![](deplie--065-lancement-accueil.jpg) |
| deplie | Lancement > Nouvelle carrière | 17 % | 83 % | 0 / 0 / 0 | ![](deplie--066-lancement-nouvelle-carriere.jpg) |
| deplie | Lancement > Nouvelle carrière > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| deplie | Lancement > Défis | 17 % | 83 % | 0 / 0 / 0 | ![](deplie--068-lancement-defis.jpg) |
| deplie | Lancement > Défis > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](deplie--069-lancement-defis-liste-deroulante.jpg) |
| deplie | Lancement > Sauvegardes | 17 % | 83 % | 0 / 0 / 0 | ![](deplie--070-lancement-sauvegardes.jpg) |
| deplie | Lancement > Réglages | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](deplie--071-lancement-reglages.jpg) |
| deplie | Lancement > Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](deplie--072-lancement-reglages-liste-deroulante.jpg) |
| depliepetit | Accueil | 14 % | 86 % | 0 / 0 / 1 | ![](depliepetit--073-accueil.jpg) |
| depliepetit | Messages | 37 % | 63 % (tient) | 0 / 0 / 0 | ![](depliepetit--074-messages.jpg) |
| depliepetit | Calendrier | 19 % | 81 % | 0 / 0 / 1 | ![](depliepetit--075-calendrier.jpg) |
| depliepetit | Calendrier > Rencontres | 19 % | 81 % | 0 / 0 / 0 | ![](depliepetit--076-calendrier-rencontres.jpg) |
| depliepetit | Match (avant-match) | 21 % | 79 % | 0 / 0 / 0 | ![](depliepetit--077-match-avant-match.jpg) |
| depliepetit | Presse | 12 % | 88 % (tient) | 0 / 0 / 0 | ![](depliepetit--078-presse.jpg) |
| depliepetit | Réseaux | 12 % | 88 % (tient) | 0 / 0 / 0 | ![](depliepetit--079-reseaux.jpg) |
| depliepetit | Effectif | 31 % | 69 % | 0 / 0 / 0 | ![](depliepetit--080-effectif.jpg) |
| depliepetit | Effectif > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--081-effectif-liste-deroulante.jpg) |
| depliepetit | Vestiaire | 19 % | 81 % | 0 / 0 / 0 | ![](depliepetit--082-vestiaire.jpg) |
| depliepetit | Vestiaire > liste déroulante | 43 % | 57 % (tient) | 0 / 0 / 0 | ![](depliepetit--083-vestiaire-liste-deroulante.jpg) |
| depliepetit | Staff & délégation | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--084-staff-delegation.jpg) |
| depliepetit | Staff & délégation > liste déroulante | 68 % | 32 % (tient) | 0 / 0 / 0 | ![](depliepetit--085-staff-delegation-liste-deroulante.jpg) |
| depliepetit | Centre de formation | 31 % | 69 % | 0 / 0 / 0 | ![](depliepetit--086-centre-de-formation.jpg) |
| depliepetit | Centre de formation > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--087-centre-de-formation-liste-deroulante.jpg) |
| depliepetit | Centre de formation > Aperçu | 20 % | 80 % | 0 / 0 / 1 | ![](depliepetit--088-centre-de-formation-apercu.jpg) |
| depliepetit | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](depliepetit--089-centre-de-formation-prets.jpg) |
| depliepetit | Centre de formation > Encadrement | 20 % | 80 % | 0 / 0 / 2 | ![](depliepetit--090-centre-de-formation-encadrement.jpg) |
| depliepetit | Santé | 12 % | 88 % (tient) | 0 / 0 / 0 | ![](depliepetit--091-sante.jpg) |
| depliepetit | Équipes | 25 % | 75 % | 0 / 0 / 0 | ![](depliepetit--092-equipes.jpg) |
| depliepetit | Statistiques | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--093-statistiques.jpg) |
| depliepetit | Données | 27 % | 73 % (tient) | 0 / 0 / 0 | ![](depliepetit--094-donnees.jpg) |
| depliepetit | Mercato | 31 % | 69 % | 0 / 0 / 1 | ![](depliepetit--095-mercato.jpg) |
| depliepetit | Mercato > liste déroulante | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](depliepetit--096-mercato-liste-deroulante.jpg) |
| depliepetit | Mercato > Suivis | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--097-mercato-suivis.jpg) |
| depliepetit | Mercato > Observation | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--098-mercato-observation.jpg) |
| depliepetit | Mercato > Dossiers | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--099-mercato-dossiers.jpg) |
| depliepetit | Fins de contrat | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](depliepetit--100-fins-de-contrat.jpg) |
| depliepetit | Finances & partenaires | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--101-finances-partenaires.jpg) |
| depliepetit | Finances & partenaires > Billetterie | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--102-finances-partenaires-billetterie.jpg) |
| depliepetit | Finances & partenaires > Partenaires | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--103-finances-partenaires-partenaires.jpg) |
| depliepetit | Finances & partenaires > Comptabilité | 27 % | 73 % | 0 / 0 / 0 | ![](depliepetit--104-finances-partenaires-comptabilite.jpg) |
| depliepetit | Direction | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--105-direction.jpg) |
| depliepetit | Direction > Conseil | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--106-direction-conseil.jpg) |
| depliepetit | Direction > Stade et revenus | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--107-direction-stade-et-revenus.jpg) |
| depliepetit | Direction > Supporteurs | 24 % | 76 % | 0 / 0 / 0 | ![](depliepetit--108-direction-supporteurs.jpg) |
| depliepetit | Infrastructures | 12 % | 88 % | 0 / 0 / 1 | ![](depliepetit--109-infrastructures.jpg) |
| depliepetit | Vie du match | 24 % | 76 % | 0 / 0 / 1 | ![](depliepetit--110-vie-du-match.jpg) |
| depliepetit | Sélection | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--111-selection.jpg) |
| depliepetit | Histoire du club | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--112-histoire-du-club.jpg) |
| depliepetit | Histoire du club > Trophées | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--113-histoire-du-club-trophees.jpg) |
| depliepetit | Histoire du club > Records | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--114-histoire-du-club-records.jpg) |
| depliepetit | Histoire du club > Légendes | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--115-histoire-du-club-legendes.jpg) |
| depliepetit | Histoire du club > Saisons | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--116-histoire-du-club-saisons.jpg) |
| depliepetit | Histoire du club > Cérémonies | 26 % | 74 % (tient) | 0 / 0 / 0 | ![](depliepetit--117-histoire-du-club-ceremonies.jpg) |
| depliepetit | Carrière | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--118-carriere.jpg) |
| depliepetit | Carrière > Poste | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--119-carriere-poste.jpg) |
| depliepetit | Carrière > Vie du club | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](depliepetit--120-carriere-vie-du-club.jpg) |
| depliepetit | Succès | 12 % | 88 % | 0 / 0 / 0 | ![](depliepetit--121-succes.jpg) |
| depliepetit | Zone grise | 12 % | 88 % | 0 / 0 / 0 | ![](depliepetit--122-zone-grise.jpg) |
| depliepetit | Réglages | 21 % | 79 % (tient) | 0 / 0 / 0 | ![](depliepetit--123-reglages.jpg) |
| depliepetit | Réglages > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--124-reglages-liste-deroulante.jpg) |
| depliepetit | Changer de club | 12 % | 88 % | 0 / 0 / 0 | ![](depliepetit--125-changer-de-club.jpg) |
| depliepetit | Boîte de réception > message | 37 % | 63 % (tient) | 0 / 0 / 0 | ![](depliepetit--126-boite-de-reception-message.jpg) |
| depliepetit | Centre de gestion | 31 % | 69 % | 0 / 0 / 1 | ![](depliepetit--127-centre-de-gestion.jpg) |
| depliepetit | Fiche club (autre club) | 15 % | 85 % | 0 / 0 / 1 | ![](depliepetit--128-fiche-club-autre-club.jpg) |
| depliepetit | Fiche entraînement | 15 % | 85 % | 0 / 0 / 1 | ![](depliepetit--129-fiche-entrainement.jpg) |
| depliepetit | Fiche entraînement > liste déroulante | 51 % | 49 % (tient) | 0 / 0 / 0 | ![](depliepetit--130-fiche-entrainement-liste-deroulante.jpg) |
| depliepetit | Négociation de transfert | 37 % | 63 % | 0 / 1 / 1 | ![](depliepetit--131-negociation-de-transfert.jpg) |
| depliepetit | Négociation de transfert > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--132-negociation-de-transfert-liste-deroulante.jpg) |
| depliepetit | Stage d'été | 34 % | 66 % (tient) | 0 / 0 / 1 | ![](depliepetit--133-stage-d-ete.jpg) |
| depliepetit | Stage d'été > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--134-stage-d-ete-liste-deroulante.jpg) |
| depliepetit | Crédits photos | 15 % | 85 % | 0 / 1 / 1 | ![](depliepetit--135-credits-photos.jpg) |
| depliepetit | Lancement > Accueil | 26 % | 74 % | 0 / 0 / 0 | ![](depliepetit--136-lancement-accueil.jpg) |
| depliepetit | Lancement > Nouvelle carrière | 15 % | 85 % | 0 / 0 / 0 | ![](depliepetit--137-lancement-nouvelle-carriere.jpg) |
| depliepetit | Lancement > Nouvelle carrière > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--138-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| depliepetit | Lancement > Défis | 15 % | 85 % | 0 / 0 / 0 | ![](depliepetit--139-lancement-defis.jpg) |
| depliepetit | Lancement > Défis > liste déroulante | 60 % | 40 % (tient) | 0 / 0 / 0 | ![](depliepetit--140-lancement-defis-liste-deroulante.jpg) |
| depliepetit | Lancement > Sauvegardes | 15 % | 85 % | 0 / 0 / 0 | ![](depliepetit--141-lancement-sauvegardes.jpg) |
| depliepetit | Lancement > Réglages | 15 % | 85 % (tient) | 0 / 0 / 0 | ![](depliepetit--142-lancement-reglages.jpg) |
| depliepetit | Lancement > Réglages > liste déroulante | 76 % | 24 % (tient) | 0 / 0 / 0 | ![](depliepetit--143-lancement-reglages-liste-deroulante.jpg) |
| deplie | Match en direct (pause) | - | - | 0 / 0 / 0 | ![](deplie--144-match-en-direct-pause.jpg) |
| deplie | Match > Consignes rapides | 13 % | 87 % | 0 / 0 / 0 | ![](deplie--145-match-consignes-rapides.jpg) |
| deplie | Match > Banc | 18 % | 82 % | 0 / 0 / 0 | ![](deplie--146-match-banc.jpg) |
| deplie | Match > Régie | 25 % | 75 % | 0 / 0 / 0 | ![](deplie--147-match-regie.jpg) |
| deplie | Match > Régie > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](deplie--148-match-regie-liste-deroulante.jpg) |
| deplie | Match > Fluidité | - | - | 0 / 0 / 0 | ![](deplie--149-match-fluidite.jpg) |
| depliepetit | Match en direct (pause) | - | - | 0 / 0 / 0 | ![](depliepetit--150-match-en-direct-pause.jpg) |
| depliepetit | Match > Consignes rapides | 11 % | 89 % | 0 / 0 / 0 | ![](depliepetit--151-match-consignes-rapides.jpg) |
| depliepetit | Match > Banc | 16 % | 84 % | 0 / 0 / 0 | ![](depliepetit--152-match-banc.jpg) |
| depliepetit | Match > Régie | 23 % | 77 % | 0 / 0 / 1 | ![](depliepetit--153-match-regie.jpg) |
| depliepetit | Match > Régie > liste déroulante | 84 % | 16 % (tient) | 0 / 0 / 0 | ![](depliepetit--154-match-regie-liste-deroulante.jpg) |
| depliepetit | Match > Fluidité | - | - | 0 / 0 / 1 | ![](depliepetit--155-match-fluidite.jpg) |
| deplie | Match terminé (analyse) | - | - | 0 / 0 / 0 | ![](deplie--156-match-termine-analyse.jpg) |
| depliepetit | Match terminé (analyse) | - | - | 0 / 0 / 0 | ![](depliepetit--157-match-termine-analyse.jpg) |
