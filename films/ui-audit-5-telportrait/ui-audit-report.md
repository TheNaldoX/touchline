# Audit d'ergonomie Touchline, tailles réelles

Formats : Téléphone portrait 1080×2400 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 77 · constats : **3 graves, 11 majeurs, 78 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 5 · exceptions obsolètes : 12.

## Régressions (échec du contrôle)
- telportrait|Calendrier|chrome : 1 constat(s) hors baseline
- telportrait|Calendrier > Préparation|tactile : 1 constat(s) hors baseline
- telportrait|Centre de formation|chrome : 1 constat(s) hors baseline
- telportrait|Match > Consignes rapides|chrome : 1 constat(s) hors baseline
- telportrait|Match > Banc|contenu : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- telportrait|Direction|tactile : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Effectif|contenu : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Effectif|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Finances & partenaires > Partenaires|tactile : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Finances & partenaires > Partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Histoire du club > Cérémonies|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Histoire du club > Légendes|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Histoire du club > Records|tronque : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Mercato > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Messages|chevauchement : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (3)
- [telportrait] Match > Banc · chrome : en-tête et barres fixes = 68 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Match > Banc · contenu : zone de contenu principale = 32 % de la hauteur (293 dp ; alerte < 50 %, règle ≥ 55 %)
- [telportrait] Changer de club · coupe : 1 élément(s) coupé(s), ex. « Saison 2026–2027 · laboratoire de match… » au bord de l'écran

### majeur (11)
- [telportrait] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [telportrait] Calendrier · chrome : en-tête et barres fixes = 37 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Centre de formation · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Centre de gestion · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Match > Consignes rapides · chrome : en-tête et barres fixes = 47 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Négociation de transfert · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Calendrier > Préparation · tactile : 7 cible(s) < 48 dp (réels), ex. « Rencontres » 112×47, « Mois » 63×47, « Préparation » 114×47, « Organiser un stage » 180×47
- [telportrait] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [telportrait] Finances & partenaires > Billetterie · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « 22 € », « 5 € »
- [telportrait] Finances & partenaires > Comptabilité · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Décaissé », « 30 derniers jours »

### mineur (78)
- [telportrait] Histoire du club · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Histoire du club > Cérémonies · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Histoire du club > Entraîneur · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Histoire du club > Légendes · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Histoire du club > Records · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Histoire du club > Saisons · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [telportrait] Accueil · tactile : 4 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 325×43, « Préparer le match » 153×44, « Préparer la tactique » 164×44, « Rapport sur l’adversaire » 325×44
- [telportrait] Boîte de réception > message · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×43
- [telportrait] Calendrier · tactile : 5 cible(s) < 48 dp (réels), ex. « Rencontres » 112×47, « Mois » 63×47, « Préparation » 114×47, « Organiser un stage » 180×47
- [telportrait] Calendrier > Mois · tactile : 5 cible(s) < 48 dp (réels), ex. « Rencontres » 112×47, « Mois » 63×47, « Préparation » 114×47, « Organiser un stage » 180×47
- [telportrait] Carrière · tactile : 2 cible(s) < 48 dp (réels), ex. « Démissionner » 350×43, « 15 juin · Objectifs de la saison » 315×44
- [telportrait] Centre de formation > Aperçu · tactile : 3 cible(s) < 48 dp (réels), ex. « U19 » 75×43, « Réserve U21 » 123×43, « Équipes » 62×44
- [telportrait] Centre de formation > Encadrement · tactile : 1 cible(s) < 48 dp (réels), ex. « Staff et délégation » 317×43
- [telportrait] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Voir les joueurs » 162×43
- [telportrait] Centre de gestion · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×43, « Menu principal » 141×43
- [telportrait] Changer de club · tactile : 3 cible(s) < 48 dp (réels), ex. « Préparer le onze » 152×43, « Préparer une rencontre » 201×44, « Choisir » 85×44
- [telportrait] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [telportrait] Direction · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 68×47, « Stade et revenus » 136×47, « Supporteurs » 104×47, « Club » 46×47
- [telportrait] Direction > Club · tactile : 5 cible(s) < 48 dp (réels), ex. « Conseil » 68×47, « Stade et revenus » 136×47, « Supporteurs » 104×47, « Club » 46×47
- [telportrait] Direction > Stade et revenus · tactile : 5 cible(s) < 48 dp (réels), ex. « Conseil » 68×47, « Stade et revenus » 136×47, « Supporteurs » 104×47, « Club » 46×47
- [telportrait] Direction > Supporteurs · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 68×47, « Stade et revenus » 136×47, « Supporteurs » 104×47, « Club » 46×47
- [telportrait] Données · tactile : 3 cible(s) < 48 dp (réels), ex. « Adversaire » 124×47, « Après-match » 123×47, « Recrutement » 124×47
- [telportrait] Effectif · tactile : 4 cible(s) < 48 dp (réels), ex. #squad-position.unity-base-field.unity-base-field--no-label 104×47, #squad-group.unity-base-field.unity-base-field--no-label 104×47, #squad-sort.unity-base-field.unity-base-field--no-label 104×47, « ↑ » 48×47
- [telportrait] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Sources et finances publiées » 335×43
- [telportrait] Fiche entraînement · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [telportrait] Finances & partenaires · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 66×47, « Billetterie » 82×47, « Partenaires » 97×47, « Comptabilité » 106×47
- [telportrait] Finances & partenaires > Billetterie · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 66×47, « Billetterie » 82×47, « Partenaires » 97×47, « Comptabilité » 106×47
- [telportrait] Finances & partenaires > Comptabilité · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 66×47, « Billetterie » 82×47, « Partenaires » 97×47, « Comptabilité » 106×47
- [telportrait] Finances & partenaires > Partenaires · tactile : 5 cible(s) < 48 dp (réels), ex. « Budget » 66×47, « Billetterie » 82×47, « Partenaires » 97×47, « Comptabilité » 106×47
- [telportrait] Histoire du club · tactile : 4 cible(s) < 48 dp (réels), ex. « Trophées » 98×47, « Records » 88×47, « Légendes » 101×47, « Saisons » 86×47
- [telportrait] Histoire du club > Cérémonies · tactile : 4 cible(s) < 48 dp (réels), ex. « Records » 88×47, « Légendes » 101×47, « Saisons » 86×47, « Cérémonies » 117×47
- [telportrait] Histoire du club > Entraîneur · tactile : 4 cible(s) < 48 dp (réels), ex. « Légendes » 101×47, « Saisons » 86×47, « Cérémonies » 117×47, « Entraîneur » 104×47
- [telportrait] Histoire du club > Légendes · tactile : 4 cible(s) < 48 dp (réels), ex. « Trophées » 98×47, « Records » 88×47, « Légendes » 101×47, « Saisons » 86×47
- [telportrait] Histoire du club > Records · tactile : 4 cible(s) < 48 dp (réels), ex. « Trophées » 98×47, « Records » 88×47, « Légendes » 101×47, « Saisons » 86×47
- [telportrait] Histoire du club > Saisons · tactile : 4 cible(s) < 48 dp (réels), ex. « Trophées » 98×47, « Records » 88×47, « Légendes » 101×47, « Saisons » 86×47
- [telportrait] Infrastructures · tactile : 2 cible(s) < 48 dp (réels), ex. « Demander au propriétaire » 315×44, « Financer avec le club » 315×43
- [telportrait] Lancement > Accueil · tactile : 1 cible(s) < 48 dp (réels), ex. « Quitter » 83×43
- [telportrait] Lancement > Défis · tactile : 1 cible(s) < 48 dp (réels), ex. « Quitter » 83×43
- [telportrait] Lancement > Nouvelle carrière · tactile : 2 cible(s) < 48 dp (réels), ex. « Démarrer la carrière  → » 322×44, « Quitter » 83×43
- [telportrait] Lancement > Réglages · tactile : 3 cible(s) < 48 dp (réels), ex. « Pack de logos (habillage TV) » 350×44, « Crédits des photos (joueurs, stades, vi… » 350×43, « Quitter » 83×43
- [telportrait] Lancement > Sauvegardes · tactile : 1 cible(s) < 48 dp (réels), ex. « Quitter » 83×43
- [telportrait] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Copier le diagnostic » 178×43, « Reprendre » 124×43
- [telportrait] Match > Régie · tactile : 5 cible(s) < 48 dp (réels), ex. « Fermer » 85×43, « Éloigner » 92×44, « Rapprocher » 118×44, « Signaler un problème » 350×43
- [telportrait] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [telportrait] Mercato · tactile : 2 cible(s) < 48 dp (réels), ex. « Filtres » 66×47, #recruit-order.unity-base-field.unity-base-field--no-label 136×47
- [telportrait] Mercato > Dossiers · tactile : 1 cible(s) < 48 dp (réels), ex. #.unity-base-field.unity-base-field--no-label 364×47
- [telportrait] Mercato > Observation · tactile : 3 cible(s) < 48 dp (réels), ex. « Missions » 78×47, « Rapports » 79×47, « Détection » 84×47
- [telportrait] Messages · tactile : 5 cible(s) < 48 dp (réels), ex. « Tous » 70×47, « À traiter » 69×47, « Transferts / 2 » 70×47, « Joueurs / 1 » 69×47
- [telportrait] Négociation de transfert · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [telportrait] Réglages · tactile : 3 cible(s) < 48 dp (réels), ex. « Pack de logos (habillage TV) » 350×44, « Crédits des photos (joueurs, stades, vi… » 350×43, « Éditeur de données (joueurs, clubs, mai… » 350×44
- [telportrait] Sélection · tactile : 1 cible(s) < 48 dp (réels), ex. « Belgique · 10e · exigence 85 » 372×47
- [telportrait] Stage d'été · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Réserver le stage » 354×44
- [telportrait] Vestiaire · tactile : 4 cible(s) < 48 dp (réels), ex. « Groupe » 124×47, « Presse » 123×47, « Contrats » 124×47, « Santé » 62×47
- [telportrait] Vie du match · tactile : 3 cible(s) < 48 dp (réels), ex. « Adversaire » 114×43, « Inscriptions » 117×43, « Clôture » 86×43
- [telportrait] Zone grise · tactile : 1 cible(s) < 48 dp (réels), ex. « Financer un contrôle indépendant · 8 43… » 329×43
- [telportrait] Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Marseille »
- [telportrait] Calendrier > Mois · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « nuls », « défaites »
- [telportrait] Centre de formation > Aperçu · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Jeunes suivis », « Arrivée prévue »
- [telportrait] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Recruteur »
- [telportrait] Changer de club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « Saison 2026–2027 · laboratoire de match… »
- [telportrait] Fiche entraînement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Jelle Van Neck · 22 ans · progression t… »
- [telportrait] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Solde des 30 derniers jours »
- [telportrait] Finances & partenaires > Partenaires · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts »
- [telportrait] Histoire du club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [telportrait] Histoire du club > Cérémonies · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Ballon d'Or mondial »
- [telportrait] Histoire du club > Entraîneur · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Meilleur classement »
- [telportrait] Histoire du club > Légendes · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Comment on devient une légende »
- [telportrait] Histoire du club > Records · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Plus large victoire »
- [telportrait] Histoire du club > Saisons · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [telportrait] Lancement > Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Choisir un club et votre expérience de … »
- [telportrait] Lancement > Réglages · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Éditeur de données (joueurs, clubs, mai… »
- [telportrait] Match terminé (analyse) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Strasbourg »
- [telportrait] Négociation de transfert · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 0 € »
- [telportrait] Réglages · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Afficher les mesures de fluidité (FPS, … », « Immersion d’avant-match (caméra bord te… », « Éditeur de données (joueurs, clubs, mai… »
- [telportrait] Santé · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dossiers actifs », « à décider », « 2 / 5 »
- [telportrait] Stage d'été · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Organiser un stage »
- [telportrait] Vestiaire · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « La charge du groupe »
- [telportrait] Zone grise · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Financer un contrôle indépendant · 8 43… »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| telportrait | Accueil | 17 % | 83 % | 0 / 0 / 2 | ![](telportrait--001-accueil.jpg) |
| telportrait | Messages | 27 % | 73 % | 0 / 0 / 1 | ![](telportrait--002-messages.jpg) |
| telportrait | Calendrier | 37 % | 63 % | 0 / 1 / 1 | ![](telportrait--003-calendrier.jpg) |
| telportrait | Calendrier > liste déroulante | 41 % | 59 % | 0 / 1 / 0 | ![](telportrait--004-calendrier-liste-deroulante.jpg) |
| telportrait | Calendrier > Mois | 27 % | 73 % | 0 / 0 / 2 | ![](telportrait--005-calendrier-mois.jpg) |
| telportrait | Calendrier > Préparation | 27 % | 73 % | 0 / 1 / 0 | ![](telportrait--006-calendrier-preparation.jpg) |
| telportrait | Match (avant-match) | 29 % | 71 % | 0 / 0 / 0 | ![](telportrait--007-match-avant-match.jpg) |
| telportrait | Presse | 16 % | 84 % (tient) | 0 / 0 / 0 | ![](telportrait--008-presse.jpg) |
| telportrait | Réseaux | 16 % | 84 % (tient) | 0 / 0 / 0 | ![](telportrait--009-reseaux.jpg) |
| telportrait | Effectif | 30 % | 70 % | 0 / 0 / 1 | ![](telportrait--010-effectif.jpg) |
| telportrait | Effectif > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--011-effectif-liste-deroulante.jpg) |
| telportrait | Vestiaire | 27 % | 73 % | 0 / 0 / 2 | ![](telportrait--012-vestiaire.jpg) |
| telportrait | Vestiaire > liste déroulante | 52 % | 48 % (tient) | 0 / 0 / 0 | ![](telportrait--013-vestiaire-liste-deroulante.jpg) |
| telportrait | Staff & délégation | 22 % | 78 % | 0 / 0 / 0 | ![](telportrait--014-staff-delegation.jpg) |
| telportrait | Centre de formation | 36 % | 64 % | 0 / 1 / 0 | ![](telportrait--015-centre-de-formation.jpg) |
| telportrait | Centre de formation > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--016-centre-de-formation-liste-deroulante.jpg) |
| telportrait | Centre de formation > Aperçu | 22 % | 78 % | 0 / 0 / 2 | ![](telportrait--017-centre-de-formation-apercu.jpg) |
| telportrait | Centre de formation > Prêts | - | - | 0 / 0 / 1 | ![](telportrait--018-centre-de-formation-prets.jpg) |
| telportrait | Centre de formation > Encadrement | 22 % | 78 % | 0 / 0 / 2 | ![](telportrait--019-centre-de-formation-encadrement.jpg) |
| telportrait | Santé | 16 % | 84 % (tient) | 0 / 0 / 1 | ![](telportrait--020-sante.jpg) |
| telportrait | Équipes | 26 % | 75 % | 0 / 0 / 0 | ![](telportrait--021-equipes.jpg) |
| telportrait | Statistiques | 25 % | 75 % | 0 / 0 / 0 | ![](telportrait--022-statistiques.jpg) |
| telportrait | Données | 38 % | 62 % (tient) | 0 / 0 / 1 | ![](telportrait--023-donnees.jpg) |
| telportrait | Mercato | 32 % | 68 % | 0 / 0 / 1 | ![](telportrait--024-mercato.jpg) |
| telportrait | Mercato > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](telportrait--025-mercato-liste-deroulante.jpg) |
| telportrait | Mercato > Suivis | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](telportrait--026-mercato-suivis.jpg) |
| telportrait | Mercato > Observation | 27 % | 73 % | 0 / 0 / 1 | ![](telportrait--027-mercato-observation.jpg) |
| telportrait | Mercato > Dossiers | 22 % | 78 % (tient) | 0 / 0 / 1 | ![](telportrait--028-mercato-dossiers.jpg) |
| telportrait | Fins de contrat | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](telportrait--029-fins-de-contrat.jpg) |
| telportrait | Finances & partenaires | 28 % | 73 % | 0 / 0 / 2 | ![](telportrait--030-finances-partenaires.jpg) |
| telportrait | Finances & partenaires > Billetterie | 28 % | 73 % | 0 / 1 / 1 | ![](telportrait--031-finances-partenaires-billetterie.jpg) |
| telportrait | Finances & partenaires > Partenaires | 28 % | 73 % | 0 / 0 / 2 | ![](telportrait--032-finances-partenaires-partenaires.jpg) |
| telportrait | Finances & partenaires > Comptabilité | 28 % | 73 % | 0 / 1 / 1 | ![](telportrait--033-finances-partenaires-comptabilite.jpg) |
| telportrait | Direction | 25 % | 75 % | 0 / 0 / 1 | ![](telportrait--034-direction.jpg) |
| telportrait | Direction > Stade et revenus | 25 % | 75 % | 0 / 0 / 1 | ![](telportrait--035-direction-stade-et-revenus.jpg) |
| telportrait | Direction > Supporteurs | 25 % | 75 % | 0 / 0 / 1 | ![](telportrait--036-direction-supporteurs.jpg) |
| telportrait | Direction > Club | 25 % | 75 % | 0 / 0 / 1 | ![](telportrait--037-direction-club.jpg) |
| telportrait | Infrastructures | 16 % | 84 % | 0 / 0 / 1 | ![](telportrait--038-infrastructures.jpg) |
| telportrait | Vie du match | 25 % | 75 % | 0 / 0 / 1 | ![](telportrait--039-vie-du-match.jpg) |
| telportrait | Sélection | 22 % | 78 % (tient) | 0 / 0 / 1 | ![](telportrait--040-selection.jpg) |
| telportrait | Histoire du club | 16 % | 84 % (tient) | 0 / 0 / 3 | ![](telportrait--041-histoire-du-club.jpg) |
| telportrait | Histoire du club > Records | 16 % | 84 % (tient) | 0 / 0 / 3 | ![](telportrait--042-histoire-du-club-records.jpg) |
| telportrait | Histoire du club > Légendes | 16 % | 84 % (tient) | 0 / 0 / 3 | ![](telportrait--043-histoire-du-club-legendes.jpg) |
| telportrait | Histoire du club > Saisons | 16 % | 84 % (tient) | 0 / 0 / 3 | ![](telportrait--044-histoire-du-club-saisons.jpg) |
| telportrait | Histoire du club > Cérémonies | 16 % | 84 % (tient) | 0 / 0 / 3 | ![](telportrait--045-histoire-du-club-ceremonies.jpg) |
| telportrait | Histoire du club > Entraîneur | 16 % | 84 % | 0 / 0 / 3 | ![](telportrait--046-histoire-du-club-entraineur.jpg) |
| telportrait | Carrière | 16 % | 84 % | 0 / 0 / 1 | ![](telportrait--047-carriere.jpg) |
| telportrait | Succès | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--048-succes.jpg) |
| telportrait | Zone grise | 16 % | 84 % (tient) | 0 / 0 / 2 | ![](telportrait--049-zone-grise.jpg) |
| telportrait | Réglages | 16 % | 84 % | 0 / 0 / 2 | ![](telportrait--050-reglages.jpg) |
| telportrait | Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](telportrait--051-reglages-liste-deroulante.jpg) |
| telportrait | Changer de club | 16 % | 84 % | 1 / 0 / 2 | ![](telportrait--052-changer-de-club.jpg) |
| telportrait | Boîte de réception > message | 21 % | 79 % (tient) | 0 / 0 / 1 | ![](telportrait--053-boite-de-reception-message.jpg) |
| telportrait | Centre de gestion | 36 % | 64 % | 0 / 1 / 1 | ![](telportrait--054-centre-de-gestion.jpg) |
| telportrait | Fiche club (autre club) | 29 % | 71 % | 0 / 0 / 1 | ![](telportrait--055-fiche-club-autre-club.jpg) |
| telportrait | Fiche entraînement | 29 % | 71 % | 0 / 0 / 2 | ![](telportrait--056-fiche-entrainement.jpg) |
| telportrait | Fiche entraînement > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](telportrait--057-fiche-entrainement-liste-deroulante.jpg) |
| telportrait | Négociation de transfert | 40 % | 60 % | 0 / 1 / 2 | ![](telportrait--058-negociation-de-transfert.jpg) |
| telportrait | Négociation de transfert > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--059-negociation-de-transfert-liste-deroulante.jpg) |
| telportrait | Stage d'été | 41 % | 59 % (tient) | 0 / 0 / 2 | ![](telportrait--060-stage-d-ete.jpg) |
| telportrait | Stage d'été > liste déroulante | 79 % | 21 % (tient) | 0 / 0 / 0 | ![](telportrait--061-stage-d-ete-liste-deroulante.jpg) |
| telportrait | Crédits photos | 29 % | 71 % | 0 / 2 / 1 | ![](telportrait--062-credits-photos.jpg) |
| telportrait | Lancement > Accueil | 21 % | 79 % (tient) | 0 / 0 / 2 | ![](telportrait--063-lancement-accueil.jpg) |
| telportrait | Lancement > Nouvelle carrière | 32 % | 68 % | 0 / 0 / 1 | ![](telportrait--064-lancement-nouvelle-carriere.jpg) |
| telportrait | Lancement > Nouvelle carrière > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--065-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| telportrait | Lancement > Défis | 32 % | 68 % | 0 / 0 / 1 | ![](telportrait--066-lancement-defis.jpg) |
| telportrait | Lancement > Défis > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--067-lancement-defis-liste-deroulante.jpg) |
| telportrait | Lancement > Sauvegardes | 32 % | 68 % | 0 / 0 / 1 | ![](telportrait--068-lancement-sauvegardes.jpg) |
| telportrait | Lancement > Réglages | 32 % | 68 % | 0 / 0 / 2 | ![](telportrait--069-lancement-reglages.jpg) |
| telportrait | Lancement > Réglages > liste déroulante | 73 % | 27 % (tient) | 0 / 0 / 0 | ![](telportrait--070-lancement-reglages-liste-deroulante.jpg) |
| telportrait | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](telportrait--071-match-en-direct-pause.jpg) |
| telportrait | Match > Consignes rapides | 47 % | 53 % | 0 / 1 / 0 | ![](telportrait--072-match-consignes-rapides.jpg) |
| telportrait | Match > Banc | 68 % | 32 % | 2 / 0 / 0 | ![](telportrait--073-match-banc.jpg) |
| telportrait | Match > Régie | 31 % | 69 % | 0 / 0 / 1 | ![](telportrait--074-match-regie.jpg) |
| telportrait | Match > Régie > liste déroulante | 86 % | 14 % (tient) | 0 / 0 / 0 | ![](telportrait--075-match-regie-liste-deroulante.jpg) |
| telportrait | Match > Fluidité | - | - | 0 / 0 / 1 | ![](telportrait--076-match-fluidite.jpg) |
| telportrait | Match terminé (analyse) | - | - | 0 / 0 / 1 | ![](telportrait--077-match-termine-analyse.jpg) |
