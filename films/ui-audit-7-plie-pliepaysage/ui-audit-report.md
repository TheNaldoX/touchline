# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold plié portrait 904×2316, Fold plié paysage 2316×904 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 157 · constats : **0 graves, 20 majeurs, 31 mineurs** · erreurs de parcours : 0.
Baseline : 57 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 4 · exceptions obsolètes : 7.

## Régressions (échec du contrôle)
- plie|Calendrier > Mois|tactile : 1 constat(s) hors baseline
- pliepaysage|Match (avant-match)|chrome : 1 constat(s) hors baseline
- pliepaysage|Réglages|chrome : 1 constat(s) hors baseline
- pliepaysage|Match en direct (pause)|tactile : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- pliepaysage|Centre de gestion|chrome : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Match > Banc|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Match > Régie|tactile : 0 < 1 (retirer ou baisser l'exception)
- plie|Finances & partenaires > Comptabilité|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Match > Consignes rapides|chrome : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (20)
- [plie] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [pliepaysage] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [pliepaysage] Match (avant-match) · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Négociation de transfert · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Négociation de transfert · chrome : en-tête et barres fixes = 43 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Réglages · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Calendrier > Mois · tactile : 30 cible(s) < 48 dp (réels), ex. « 1 /  » 43×48, « 2 /  » 43×48, « 3 /  » 43×48, « 4 /  » 43×48
- [plie] Centre de formation · tactile : 9 cible(s) < 48 dp (réels), ex. « Prêts » 45×48, « ☆ » 40×48, « ☆ » 40×49, « ☆ » 40×48
- [plie] Effectif · tactile : 10 cible(s) < 48 dp (réels), ex. « ↑ » 40×49, « ☆ » 40×49, « ☆ » 40×49, « ☆ » 40×49
- [pliepaysage] Effectif · tactile : 9 cible(s) < 48 dp (réels), ex. « ↑ » 33×48, « ☆ » 33×48, « Fiche » 38×48, « ☆ » 33×49
- [plie] Équipes · tactile : 10 cible(s) < 48 dp (réels), ex. « U19 » 40×48, « ☆ » 40×49, « ☆ » 40×49, « ☆ » 40×48
- [plie] Match > Banc · tactile : 23 cible(s) < 48 dp (réels), ex. « Fermer » 70×40, « de Lange / 100 % » 78×40, « Emerson / 100 % » 78×40, « Aguerd / 100 % » 78×40
- [plie] Match > Consignes rapides · tactile : 17 cible(s) < 48 dp (réels), ex. « Fermer » 70×42, « Composition et rôles » 309×42, « Mesuré » 93×42, « Normal » 93×42
- [pliepaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 59×34, « Composition et rôles » 231×34, « Mesuré » 69×35, « Normal » 69×35
- [plie] Match > Régie · tactile : 6 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Éloigner » 76×37, « Rapprocher » 97×37, #match-tactical-overlay.unity-base-field.unity-toggle 274×40
- [pliepaysage] Match en direct (pause) · tactile : 7 cible(s) < 48 dp (réels), ex. « Noms : ballon » 88×33, « Reprendre » 84×33, « Consignes » 85×33, « Banc » 85×33
- [plie] Match terminé (analyse) · tactile : 12 cible(s) < 48 dp (réels), ex. « ×1 » 40×40, « Noms : ballon » 82×40, « Passer » 47×40, « Prudente » 106×40
- [pliepaysage] Match terminé (analyse) · tactile : 8 cible(s) < 48 dp (réels), ex. « Noms : ballon » 88×33, « Passer » 55×33, « Retour au club » 84×33, « Consignes » 85×33
- [plie] Mercato · tactile : 8 cible(s) < 48 dp (réels), ex. « Suivis » 46×48, « ☆ » 40×48, « ☆ » 40×49, « ☆ » 40×49
- [pliepaysage] Mercato · tactile : 9 cible(s) < 48 dp (réels), ex. « Filtres » 46×48, « ☆ » 34×48, « Offre » 41×48, « ☆ » 34×49

### mineur (31)
- [pliepaysage] Calendrier > Rencontres · tactile : 2 cible(s) < 48 dp (réels), ex. « ‹ » 34×49, « › » 33×49
- [pliepaysage] Centre de formation · tactile : 5 cible(s) < 48 dp (réels), ex. « Prêts » 47×48, « ☆ » 33×48, « ☆ » 33×49, « ☆ » 33×48
- [plie] Centre de formation > Aperçu · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 45×48
- [pliepaysage] Centre de formation > Aperçu · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 47×48
- [plie] Centre de formation > Encadrement · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 45×48
- [pliepaysage] Centre de formation > Encadrement · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 47×48
- [plie] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 45×48
- [pliepaysage] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 47×48
- [plie] Direction · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 38×48
- [pliepaysage] Direction · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×48
- [plie] Direction > Club · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 38×48
- [pliepaysage] Direction > Conseil · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×48
- [plie] Direction > Stade et revenus · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 38×48
- [pliepaysage] Direction > Stade et revenus · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×48
- [plie] Direction > Supporteurs · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 38×48
- [pliepaysage] Direction > Supporteurs · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×48
- [pliepaysage] Équipes · tactile : 5 cible(s) < 48 dp (réels), ex. « U19 » 34×48, « ☆ » 33×49, « ☆ » 33×48, « ☆ » 33×48
- [plie] Finances & partenaires · tactile : 1 cible(s) < 48 dp (réels), ex. #.unity-base-field.unity-base-field--no-label 267×40
- [pliepaysage] Match > Banc · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 59×33, « Revoir la tactique » 184×34, « Reprendre le match » 184×33
- [plie] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Copier le diagnostic » 144×37, « Reprendre » 101×37
- [pliepaysage] Match > Régie · tactile : 3 cible(s) < 48 dp (réels), ex. #match-camera-choice.unity-base-field.unity-base-popup-field 508×37, #match-live-speed.unity-base-field.unity-base-popup-field 508×37, #match-player-names.unity-base-field.unity-base-popup-field 508×37
- [plie] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 70×37
- [plie] Mercato > Dossiers · tactile : 1 cible(s) < 48 dp (réels), ex. « Suivis » 46×48
- [plie] Mercato > Observation · tactile : 1 cible(s) < 48 dp (réels), ex. « Suivis » 46×48
- [pliepaysage] Mercato > Observation · tactile : 3 cible(s) < 48 dp (réels), ex. « Missions » 66×34, « Rapports » 67×34, « Détection » 70×34
- [plie] Mercato > Suivis · tactile : 1 cible(s) < 48 dp (réels), ex. « Suivis » 46×48
- [pliepaysage] Négociation de transfert · tactile : 3 cible(s) < 48 dp (réels), ex. « 1 · Club » 46×48, « 2 · Joueur » 46×48, « 3 · Récapitulatif » 46×48
- [plie] Sélection · tactile : 3 cible(s) < 48 dp (réels), ex. « Poste » 46×48, « Liste » 46×48, « Tournoi » 46×48
- [plie] Calendrier · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « Tous »
- [plie] Calendrier > Mois · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Revoir le tirage · Coupe de France · To… »
- [plie] Match > Régie · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Signaler un problème », « Reprendre le match »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| plie | Accueil | 15 % | 85 % | 0 / 0 / 0 | ![](plie--001-accueil.jpg) |
| plie | Messages | 26 % | 74 % | 0 / 0 / 0 | ![](plie--002-messages.jpg) |
| plie | Calendrier | 30 % | 70 % | 0 / 0 / 1 | ![](plie--003-calendrier.jpg) |
| plie | Calendrier > liste déroulante | 20 % | 80 % | 0 / 0 / 0 | ![](plie--004-calendrier-liste-deroulante.jpg) |
| plie | Calendrier > Mois | 26 % | 74 % | 0 / 1 / 1 | ![](plie--005-calendrier-mois.jpg) |
| plie | Calendrier > Préparation | 26 % | 74 % | 0 / 0 / 0 | ![](plie--006-calendrier-preparation.jpg) |
| plie | Match (avant-match) | 27 % | 73 % | 0 / 0 / 0 | ![](plie--007-match-avant-match.jpg) |
| plie | Presse | 14 % | 86 % (tient) | 0 / 0 / 0 | ![](plie--008-presse.jpg) |
| plie | Réseaux | 14 % | 86 % (tient) | 0 / 0 / 0 | ![](plie--009-reseaux.jpg) |
| plie | Effectif | 28 % | 72 % | 0 / 1 / 0 | ![](plie--010-effectif.jpg) |
| plie | Effectif > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--011-effectif-liste-deroulante.jpg) |
| plie | Vestiaire | 25 % | 75 % | 0 / 0 / 0 | ![](plie--012-vestiaire.jpg) |
| plie | Vestiaire > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](plie--013-vestiaire-liste-deroulante.jpg) |
| plie | Staff & délégation | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](plie--014-staff-delegation.jpg) |
| plie | Centre de formation | 32 % | 68 % | 0 / 1 / 0 | ![](plie--015-centre-de-formation.jpg) |
| plie | Centre de formation > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--016-centre-de-formation-liste-deroulante.jpg) |
| plie | Centre de formation > Aperçu | 20 % | 80 % | 0 / 0 / 1 | ![](plie--017-centre-de-formation-apercu.jpg) |
| plie | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](plie--018-centre-de-formation-prets.jpg) |
| plie | Centre de formation > Encadrement | 20 % | 80 % | 0 / 0 / 1 | ![](plie--019-centre-de-formation-encadrement.jpg) |
| plie | Santé | 14 % | 86 % (tient) | 0 / 0 / 0 | ![](plie--020-sante.jpg) |
| plie | Équipes | 23 % | 77 % | 0 / 1 / 0 | ![](plie--021-equipes.jpg) |
| plie | Statistiques | 23 % | 77 % | 0 / 0 / 0 | ![](plie--022-statistiques.jpg) |
| plie | Données | 31 % | 69 % (tient) | 0 / 0 / 0 | ![](plie--023-donnees.jpg) |
| plie | Mercato | 30 % | 70 % | 0 / 1 / 0 | ![](plie--024-mercato.jpg) |
| plie | Mercato > liste déroulante | 65 % | 35 % (tient) | 0 / 0 / 0 | ![](plie--025-mercato-liste-deroulante.jpg) |
| plie | Mercato > Suivis | 20 % | 80 % (tient) | 0 / 0 / 1 | ![](plie--026-mercato-suivis.jpg) |
| plie | Mercato > Observation | 26 % | 74 % | 0 / 0 / 1 | ![](plie--027-mercato-observation.jpg) |
| plie | Mercato > Dossiers | 20 % | 80 % (tient) | 0 / 0 / 1 | ![](plie--028-mercato-dossiers.jpg) |
| plie | Fins de contrat | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](plie--029-fins-de-contrat.jpg) |
| plie | Finances & partenaires | 25 % | 75 % | 0 / 0 / 1 | ![](plie--030-finances-partenaires.jpg) |
| plie | Finances & partenaires > Billetterie | 25 % | 75 % (tient) | 0 / 0 / 0 | ![](plie--031-finances-partenaires-billetterie.jpg) |
| plie | Finances & partenaires > Partenaires | 25 % | 75 % | 0 / 0 / 0 | ![](plie--032-finances-partenaires-partenaires.jpg) |
| plie | Finances & partenaires > Comptabilité | 25 % | 75 % | 0 / 0 / 0 | ![](plie--033-finances-partenaires-comptabilite.jpg) |
| plie | Direction | 23 % | 77 % | 0 / 0 / 1 | ![](plie--034-direction.jpg) |
| plie | Direction > Stade et revenus | 23 % | 77 % | 0 / 0 / 1 | ![](plie--035-direction-stade-et-revenus.jpg) |
| plie | Direction > Supporteurs | 23 % | 77 % | 0 / 0 / 1 | ![](plie--036-direction-supporteurs.jpg) |
| plie | Direction > Club | 23 % | 77 % | 0 / 0 / 1 | ![](plie--037-direction-club.jpg) |
| plie | Infrastructures | 14 % | 86 % | 0 / 0 / 0 | ![](plie--038-infrastructures.jpg) |
| plie | Vie du match | 23 % | 77 % | 0 / 0 / 0 | ![](plie--039-vie-du-match.jpg) |
| plie | Sélection | 20 % | 80 % (tient) | 0 / 0 / 1 | ![](plie--040-selection.jpg) |
| plie | Histoire du club | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--041-histoire-du-club.jpg) |
| plie | Histoire du club > Records | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--042-histoire-du-club-records.jpg) |
| plie | Histoire du club > Légendes | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--043-histoire-du-club-legendes.jpg) |
| plie | Histoire du club > Saisons | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--044-histoire-du-club-saisons.jpg) |
| plie | Histoire du club > Cérémonies | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--045-histoire-du-club-ceremonies.jpg) |
| plie | Histoire du club > Entraîneur | 24 % | 76 % (tient) | 0 / 0 / 0 | ![](plie--046-histoire-du-club-entraineur.jpg) |
| plie | Carrière | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](plie--047-carriere.jpg) |
| plie | Carrière > Vie du club | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](plie--048-carriere-vie-du-club.jpg) |
| plie | Carrière > Archives | 20 % | 80 % (tient) | 0 / 0 / 0 | ![](plie--049-carriere-archives.jpg) |
| plie | Succès | 14 % | 86 % | 0 / 0 / 0 | ![](plie--050-succes.jpg) |
| plie | Zone grise | 14 % | 86 % (tient) | 0 / 0 / 0 | ![](plie--051-zone-grise.jpg) |
| plie | Réglages | 21 % | 79 % (tient) | 0 / 0 / 0 | ![](plie--052-reglages.jpg) |
| plie | Réglages > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](plie--053-reglages-liste-deroulante.jpg) |
| plie | Changer de club | 14 % | 86 % | 0 / 0 / 0 | ![](plie--054-changer-de-club.jpg) |
| plie | Boîte de réception > message | 21 % | 79 % (tient) | 0 / 0 / 0 | ![](plie--055-boite-de-reception-message.jpg) |
| plie | Centre de gestion | 27 % | 73 % | 0 / 0 / 0 | ![](plie--056-centre-de-gestion.jpg) |
| plie | Fiche club (autre club) | 12 % | 88 % | 0 / 0 / 0 | ![](plie--057-fiche-club-autre-club.jpg) |
| plie | Fiche entraînement | 12 % | 88 % | 0 / 0 / 0 | ![](plie--058-fiche-entrainement.jpg) |
| plie | Fiche entraînement > liste déroulante | 65 % | 35 % (tient) | 0 / 0 / 0 | ![](plie--059-fiche-entrainement-liste-deroulante.jpg) |
| plie | Négociation de transfert | 38 % | 62 % | 0 / 1 / 0 | ![](plie--060-negociation-de-transfert.jpg) |
| plie | Négociation de transfert > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--061-negociation-de-transfert-liste-deroulante.jpg) |
| plie | Stage d'été | 49 % | 51 % (tient) | 0 / 0 / 0 | ![](plie--062-stage-d-ete.jpg) |
| plie | Stage d'été > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](plie--063-stage-d-ete-liste-deroulante.jpg) |
| plie | Crédits photos | 12 % | 88 % | 0 / 1 / 0 | ![](plie--064-credits-photos.jpg) |
| plie | Lancement > Accueil | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](plie--065-lancement-accueil.jpg) |
| plie | Lancement > Nouvelle carrière | 14 % | 86 % | 0 / 0 / 0 | ![](plie--066-lancement-nouvelle-carriere.jpg) |
| plie | Lancement > Nouvelle carrière > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| plie | Lancement > Défis | 14 % | 86 % | 0 / 0 / 0 | ![](plie--068-lancement-defis.jpg) |
| plie | Lancement > Défis > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--069-lancement-defis-liste-deroulante.jpg) |
| plie | Lancement > Sauvegardes | 14 % | 86 % | 0 / 0 / 0 | ![](plie--070-lancement-sauvegardes.jpg) |
| plie | Lancement > Réglages | 14 % | 86 % (tient) | 0 / 0 / 0 | ![](plie--071-lancement-reglages.jpg) |
| plie | Lancement > Réglages > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](plie--072-lancement-reglages-liste-deroulante.jpg) |
| pliepaysage | Accueil | 21 % | 79 % | 0 / 0 / 0 | ![](pliepaysage--073-accueil.jpg) |
| pliepaysage | Messages | 52 % | 48 % (tient) | 0 / 0 / 0 | ![](pliepaysage--074-messages.jpg) |
| pliepaysage | Calendrier | 34 % | 66 % | 0 / 0 / 0 | ![](pliepaysage--075-calendrier.jpg) |
| pliepaysage | Calendrier > Rencontres | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--076-calendrier-rencontres.jpg) |
| pliepaysage | Match (avant-match) | 36 % | 64 % | 0 / 1 / 0 | ![](pliepaysage--077-match-avant-match.jpg) |
| pliepaysage | Presse | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--078-presse.jpg) |
| pliepaysage | Réseaux | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--079-reseaux.jpg) |
| pliepaysage | Effectif | 34 % | 66 % | 0 / 1 / 0 | ![](pliepaysage--080-effectif.jpg) |
| pliepaysage | Effectif > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--081-effectif-liste-deroulante.jpg) |
| pliepaysage | Vestiaire | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--082-vestiaire.jpg) |
| pliepaysage | Vestiaire > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--083-vestiaire-liste-deroulante.jpg) |
| pliepaysage | Staff & délégation | 34 % | 66 % | 0 / 0 / 0 | ![](pliepaysage--084-staff-delegation.jpg) |
| pliepaysage | Staff & délégation > liste déroulante | 40 % | 60 % (tient) | 0 / 0 / 0 | ![](pliepaysage--085-staff-delegation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--086-centre-de-formation.jpg) |
| pliepaysage | Centre de formation > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--087-centre-de-formation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation > Aperçu | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--088-centre-de-formation-apercu.jpg) |
| pliepaysage | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](pliepaysage--089-centre-de-formation-prets.jpg) |
| pliepaysage | Centre de formation > Encadrement | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--090-centre-de-formation-encadrement.jpg) |
| pliepaysage | Santé | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--091-sante.jpg) |
| pliepaysage | Équipes | 27 % | 73 % | 0 / 0 / 1 | ![](pliepaysage--092-equipes.jpg) |
| pliepaysage | Statistiques | 24 % | 76 % | 0 / 0 / 0 | ![](pliepaysage--093-statistiques.jpg) |
| pliepaysage | Données | 34 % | 66 % (tient) | 0 / 0 / 0 | ![](pliepaysage--094-donnees.jpg) |
| pliepaysage | Mercato | 33 % | 67 % | 0 / 1 / 0 | ![](pliepaysage--095-mercato.jpg) |
| pliepaysage | Mercato > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--096-mercato-liste-deroulante.jpg) |
| pliepaysage | Mercato > Suivis | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--097-mercato-suivis.jpg) |
| pliepaysage | Mercato > Observation | 30 % | 70 % | 0 / 0 / 1 | ![](pliepaysage--098-mercato-observation.jpg) |
| pliepaysage | Mercato > Dossiers | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--099-mercato-dossiers.jpg) |
| pliepaysage | Fins de contrat | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--100-fins-de-contrat.jpg) |
| pliepaysage | Finances & partenaires | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--101-finances-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Billetterie | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--102-finances-partenaires-billetterie.jpg) |
| pliepaysage | Finances & partenaires > Partenaires | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--103-finances-partenaires-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Comptabilité | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--104-finances-partenaires-comptabilite.jpg) |
| pliepaysage | Direction | 24 % | 76 % | 0 / 0 / 1 | ![](pliepaysage--105-direction.jpg) |
| pliepaysage | Direction > Conseil | 24 % | 76 % | 0 / 0 / 1 | ![](pliepaysage--106-direction-conseil.jpg) |
| pliepaysage | Direction > Stade et revenus | 24 % | 76 % | 0 / 0 / 1 | ![](pliepaysage--107-direction-stade-et-revenus.jpg) |
| pliepaysage | Direction > Supporteurs | 24 % | 76 % | 0 / 0 / 1 | ![](pliepaysage--108-direction-supporteurs.jpg) |
| pliepaysage | Infrastructures | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--109-infrastructures.jpg) |
| pliepaysage | Vie du match | 24 % | 76 % | 0 / 0 / 0 | ![](pliepaysage--110-vie-du-match.jpg) |
| pliepaysage | Sélection | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--111-selection.jpg) |
| pliepaysage | Histoire du club | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--112-histoire-du-club.jpg) |
| pliepaysage | Histoire du club > Trophées | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--113-histoire-du-club-trophees.jpg) |
| pliepaysage | Histoire du club > Records | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--114-histoire-du-club-records.jpg) |
| pliepaysage | Histoire du club > Légendes | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--115-histoire-du-club-legendes.jpg) |
| pliepaysage | Histoire du club > Saisons | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--116-histoire-du-club-saisons.jpg) |
| pliepaysage | Histoire du club > Cérémonies | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--117-histoire-du-club-ceremonies.jpg) |
| pliepaysage | Carrière | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--118-carriere.jpg) |
| pliepaysage | Carrière > Poste | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--119-carriere-poste.jpg) |
| pliepaysage | Carrière > Vie du club | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--120-carriere-vie-du-club.jpg) |
| pliepaysage | Succès | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--121-succes.jpg) |
| pliepaysage | Zone grise | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--122-zone-grise.jpg) |
| pliepaysage | Réglages | 36 % | 64 % | 0 / 1 / 0 | ![](pliepaysage--123-reglages.jpg) |
| pliepaysage | Réglages > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](pliepaysage--124-reglages-liste-deroulante.jpg) |
| pliepaysage | Changer de club | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--125-changer-de-club.jpg) |
| pliepaysage | Boîte de réception > message | 52 % | 48 % (tient) | 0 / 0 / 0 | ![](pliepaysage--126-boite-de-reception-message.jpg) |
| pliepaysage | Centre de gestion | 34 % | 66 % | 0 / 0 / 0 | ![](pliepaysage--127-centre-de-gestion.jpg) |
| pliepaysage | Fiche club (autre club) | 18 % | 82 % | 0 / 0 / 0 | ![](pliepaysage--128-fiche-club-autre-club.jpg) |
| pliepaysage | Fiche entraînement | 18 % | 82 % | 0 / 0 / 0 | ![](pliepaysage--129-fiche-entrainement.jpg) |
| pliepaysage | Fiche entraînement > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--130-fiche-entrainement-liste-deroulante.jpg) |
| pliepaysage | Négociation de transfert | 43 % | 57 % | 0 / 1 / 1 | ![](pliepaysage--131-negociation-de-transfert.jpg) |
| pliepaysage | Négociation de transfert > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--132-negociation-de-transfert-liste-deroulante.jpg) |
| pliepaysage | Stage d'été | 34 % | 66 % | 0 / 0 / 0 | ![](pliepaysage--133-stage-d-ete.jpg) |
| pliepaysage | Stage d'été > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](pliepaysage--134-stage-d-ete-liste-deroulante.jpg) |
| pliepaysage | Crédits photos | 18 % | 82 % | 0 / 1 / 0 | ![](pliepaysage--135-credits-photos.jpg) |
| pliepaysage | Lancement > Accueil | 32 % | 68 % | 0 / 0 / 0 | ![](pliepaysage--136-lancement-accueil.jpg) |
| pliepaysage | Lancement > Nouvelle carrière | 22 % | 78 % | 0 / 0 / 0 | ![](pliepaysage--137-lancement-nouvelle-carriere.jpg) |
| pliepaysage | Lancement > Nouvelle carrière > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--138-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| pliepaysage | Lancement > Défis | 22 % | 78 % | 0 / 0 / 0 | ![](pliepaysage--139-lancement-defis.jpg) |
| pliepaysage | Lancement > Défis > liste déroulante | 31 % | 69 % | 0 / 0 / 0 | ![](pliepaysage--140-lancement-defis-liste-deroulante.jpg) |
| pliepaysage | Lancement > Sauvegardes | 22 % | 78 % | 0 / 0 / 0 | ![](pliepaysage--141-lancement-sauvegardes.jpg) |
| pliepaysage | Lancement > Réglages | 22 % | 78 % | 0 / 0 / 0 | ![](pliepaysage--142-lancement-reglages.jpg) |
| pliepaysage | Lancement > Réglages > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 0 | ![](pliepaysage--143-lancement-reglages-liste-deroulante.jpg) |
| plie | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](plie--144-match-en-direct-pause.jpg) |
| plie | Match > Consignes rapides | 11 % | 89 % | 0 / 1 / 0 | ![](plie--145-match-consignes-rapides.jpg) |
| plie | Match > Banc | 31 % | 69 % | 0 / 1 / 0 | ![](plie--146-match-banc.jpg) |
| plie | Match > Régie | 16 % | 84 % | 0 / 1 / 1 | ![](plie--147-match-regie.jpg) |
| plie | Match > Régie > liste déroulante | 88 % | 12 % (tient) | 0 / 0 / 0 | ![](plie--148-match-regie-liste-deroulante.jpg) |
| plie | Match > Fluidité | - | - | 0 / 0 / 1 | ![](plie--149-match-fluidite.jpg) |
| pliepaysage | Match en direct (pause) | - | - | 0 / 1 / 0 | ![](pliepaysage--150-match-en-direct-pause.jpg) |
| pliepaysage | Match > Consignes rapides | 16 % | 84 % | 0 / 1 / 0 | ![](pliepaysage--151-match-consignes-rapides.jpg) |
| pliepaysage | Match > Banc | 23 % | 77 % | 0 / 0 / 1 | ![](pliepaysage--152-match-banc.jpg) |
| pliepaysage | Match > Régie | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--153-match-regie.jpg) |
| pliepaysage | Match > Régie > liste déroulante | 70 % | 30 % (tient) | 0 / 0 / 0 | ![](pliepaysage--154-match-regie-liste-deroulante.jpg) |
| pliepaysage | Match > Fluidité | - | - | 0 / 0 / 0 | ![](pliepaysage--155-match-fluidite.jpg) |
| plie | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](plie--156-match-termine-analyse.jpg) |
| pliepaysage | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](pliepaysage--157-match-termine-analyse.jpg) |
