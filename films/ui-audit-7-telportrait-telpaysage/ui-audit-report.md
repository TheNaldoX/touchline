# Audit d'ergonomie Touchline, tailles réelles

Formats : Téléphone portrait 1080×2400, Téléphone paysage 2400×1080 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 157 · constats : **1 graves, 29 majeurs, 52 mineurs** · erreurs de parcours : 0.
Baseline : 189 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 15 · exceptions obsolètes : 36.

## Régressions (échec du contrôle)
- telportrait|Calendrier|chrome : 1 constat(s) hors baseline
- telportrait|Centre de formation|chrome : 1 constat(s) hors baseline
- telportrait|Histoire du club > Entraîneur|chrome : 1 constat(s) hors baseline
- telpaysage|Staff & délégation|chrome : 1 constat(s) hors baseline
- telpaysage|Centre de formation|chrome : 1 constat(s) hors baseline
- telpaysage|Équipes|chrome : 1 constat(s) hors baseline
- telpaysage|Statistiques|chrome : 1 constat(s) hors baseline
- telpaysage|Finances & partenaires|tronque : 1 constat(s) hors baseline
- telpaysage|Vie du match|chrome : 1 constat(s) hors baseline
- telpaysage|Histoire du club > Records|tronque : 1 constat(s) hors baseline
- telpaysage|Succès|tronque : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|chrome : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|contenu : 1 constat(s) hors baseline
- telportrait|Match > Consignes rapides|chrome : 1 constat(s) hors baseline
- telpaysage|Match en direct (pause)|tactile : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- telpaysage|Calendrier|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Centre de formation > Aperçu|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Centre de formation > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Centre de formation|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Centre de gestion|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Changer de club|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Crédits photos|technique : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Données|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Effectif > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Fiche entraînement > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Fiche entraînement|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires > Billetterie|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires > Partenaires|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Histoire du club > Cérémonies|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Histoire du club > Légendes|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Histoire du club > Records|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Histoire du club > Saisons|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Histoire du club|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Lancement > Accueil|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Lancement > Défis > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Lancement > Nouvelle carrière > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Lancement > Réglages|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Match (avant-match)|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Mercato > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Messages|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Négociation de transfert > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Réglages|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Staff & délégation|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Sélection|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Vestiaire > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Vestiaire > liste déroulante|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Vestiaire|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Équipes|tactile : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Calendrier > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Centre de gestion|chrome : 0 < 1 (retirer ou baisser l'exception)
- telportrait|Crédits photos|technique : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (1)
- [telpaysage] Négociation de transfert · chrome : en-tête et barres fixes = 54 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)

### majeur (29)
- [telpaysage] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [telportrait] Crédits photos · anglais : 1 chaîne(s) en anglais, ex. « Auteur : "Smart Destinations", GoSeattleCard.co… » (and)
- [telportrait] Calendrier · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de formation · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Centre de formation · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de gestion · chrome : en-tête et barres fixes = 49 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Équipes · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Histoire du club > Entraîneur · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Match > Banc · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Match > Consignes rapides · chrome : en-tête et barres fixes = 47 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Négociation de transfert · chrome : en-tête et barres fixes = 43 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Staff & délégation · chrome : en-tête et barres fixes = 43 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Statistiques · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Vie du match · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Négociation de transfert · contenu : zone de contenu principale = 46 % de la hauteur (188 dp ; alerte < 50 %, règle ≥ 55 %)
- [telpaysage] Effectif · tactile : 9 cible(s) < 48 dp (réels), ex. « ↑ » 34×50, « ☆ » 34×50, « Fiche » 40×50, « ☆ » 34×50
- [telpaysage] Match > Banc · tactile : 19 cible(s) < 48 dp (réels), ex. « Fermer » 61×34, « de Lange / 100 % » 62×34, « Emerson / 100 % » 62×34, « Aguerd / 100 % » 62×34
- [telpaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 61×36, « Composition et rôles » 250×36, « Mesuré » 72×36, « Normal » 72×36
- [telpaysage] Match > Régie · tactile : 9 cible(s) < 48 dp (réels), ex. « Fermer » 61×32, #match-camera-choice.unity-base-field.unity-base-popup-field 525×38, « Éloigner » 66×31, « Rapprocher » 84×31
- [telpaysage] Match en direct (pause) · tactile : 14 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 107×34, « ×1 » 35×34, « Noms : ballon » 89×34, « Avant-match » 85×34
- [telpaysage] Match terminé (analyse) · tactile : 13 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 107×34, « ×1 » 35×34, « Noms : ballon » 89×34, « Passer » 56×34
- [telpaysage] Mercato · tactile : 11 cible(s) < 48 dp (réels), ex. « Filtres » 46×50, « ☆ » 34×50, « Offre » 43×50, « ☆ » 34×50
- [telpaysage] Accueil · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « 9e », « Strasbourg », « 11e »
- [telpaysage] Finances & partenaires · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « limite : Trésorerie après engagements », « Marge salariale / mois », « 0 € », « 10,20 M€ »
- [telportrait] Finances & partenaires > Billetterie · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « 22 € », « 5 € »
- [telportrait] Finances & partenaires > Comptabilité · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Décaissé », « 30 derniers jours »
- [telpaysage] Histoire du club > Records · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Aucun », « Aucun », « Aucun », « Aucun »
- [telportrait] Histoire du club > Records · tronque : 7 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Plus large victoire », « Aucun »
- [telpaysage] Succès · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 5 », « 0 / 10 », « 0 / 200 », « 0 / 100 »

### mineur (52)
- [telpaysage] Calendrier > Rencontres · tactile : 2 cible(s) < 48 dp (réels), ex. « ‹ » 34×50, « › » 34×50
- [telpaysage] Centre de formation · tactile : 5 cible(s) < 48 dp (réels), ex. « Prêts » 47×50, « ☆ » 34×50, « ☆ » 34×50, « ☆ » 34×50
- [telpaysage] Centre de formation > Aperçu · tactile : 2 cible(s) < 48 dp (réels), ex. « Prêts » 47×50, « Équipes » 45×50
- [telpaysage] Centre de formation > Encadrement · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 47×50
- [telpaysage] Centre de formation > Prêts · tactile : 1 cible(s) < 48 dp (réels), ex. « Prêts » 47×50
- [telpaysage] Direction · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×50
- [telportrait] Direction · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 46×58
- [telportrait] Direction > Club · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 46×58
- [telpaysage] Direction > Conseil · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×50
- [telpaysage] Direction > Stade et revenus · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×50
- [telportrait] Direction > Stade et revenus · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 46×58
- [telpaysage] Direction > Supporteurs · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 44×50
- [telportrait] Direction > Supporteurs · tactile : 1 cible(s) < 48 dp (réels), ex. « Club » 46×58
- [telpaysage] Équipes · tactile : 5 cible(s) < 48 dp (réels), ex. « U19 » 34×50, « ☆ » 34×50, « ☆ » 34×50, « ☆ » 34×50
- [telpaysage] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Copier le diagnostic » 125×32, « Reprendre » 89×32
- [telportrait] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×44, « Copier le diagnostic » 178×43, « Reprendre » 124×43
- [telportrait] Match > Régie · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 85×43, « Éloigner » 92×44, « Rapprocher » 118×44
- [telpaysage] Match > Régie > liste déroulante · tactile : 3 cible(s) < 48 dp (réels), ex. « Vue TV » 385×37, « Vue tactique » 385×37, « Annuler » 385×37
- [telportrait] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 85×44
- [telportrait] Mercato > Observation · tactile : 3 cible(s) < 48 dp (réels), ex. « Missions » 78×47, « Rapports » 79×47, « Détection » 84×47
- [telportrait] Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Marseille »
- [telportrait] Centre de formation > Aperçu · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Jeunes suivis », « Arrivée prévue »
- [telpaysage] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Recruteur »
- [telportrait] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Recruteur »
- [telpaysage] Centre de formation > Prêts · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Aucun jeune prêté », « Un prêt se prépare depuis un jeune inté… »
- [telpaysage] Changer de club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Afficher tous les attributs sans observ… »
- [telpaysage] Direction · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Clubs satellites et élections »
- [telpaysage] Fiche entraînement · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Nouhoum Kamissoko · 21 ans · marge 4 », « Jelle Van Neck · 22 ans · progression t… »
- [telportrait] Fiche entraînement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Jelle Van Neck · 22 ans · progression t… »
- [telportrait] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts », « Solde des 30 derniers jours »
- [telpaysage] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 5 € »
- [telpaysage] Finances & partenaires > Comptabilité · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Décaissé », « 0 € », « 30 derniers jours »
- [telpaysage] Finances & partenaires > Partenaires · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 5 M€ »
- [telportrait] Finances & partenaires > Partenaires · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « dette », « transferts »
- [telportrait] Histoire du club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [telportrait] Histoire du club > Cérémonies · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Ballon d'Or mondial »
- [telportrait] Histoire du club > Entraîneur · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Meilleur classement »
- [telportrait] Histoire du club > Légendes · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Comment on devient une légende »
- [telportrait] Histoire du club > Saisons · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [telportrait] Lancement > Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Choisir un club et votre expérience de … »
- [telportrait] Match > Régie · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Signaler un problème », « Reprendre le match »
- [telportrait] Match terminé (analyse) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Strasbourg »
- [telpaysage] Mercato · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Valeur estimée »
- [telpaysage] Négociation de transfert · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « 370 000 € », « 0 € », « 2 M€ »
- [telportrait] Négociation de transfert · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 0 € »
- [telpaysage] Réglages · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Réduire les animations de l’interface », « Son »
- [telportrait] Réglages · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Match »
- [telportrait] Réseaux · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Supporter »
- [telportrait] Santé · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dossiers actifs », « à décider », « 2 / 5 »
- [telportrait] Succès · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 10 », « 0 / 10 »
- [telportrait] Vestiaire · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « La charge du groupe »
- [telpaysage] Zone grise · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Activer les scénarios de pratiques inte… »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| telportrait | Accueil | 18 % | 83 % | 0 / 0 / 1 | ![](telportrait--001-accueil.jpg) |
| telportrait | Messages | 30 % | 70 % | 0 / 0 / 0 | ![](telportrait--002-messages.jpg) |
| telportrait | Calendrier | 41 % | 59 % | 0 / 1 / 0 | ![](telportrait--003-calendrier.jpg) |
| telportrait | Calendrier > liste déroulante | 21 % | 79 % | 0 / 0 / 0 | ![](telportrait--004-calendrier-liste-deroulante.jpg) |
| telportrait | Calendrier > Mois | 30 % | 70 % | 0 / 0 / 0 | ![](telportrait--005-calendrier-mois.jpg) |
| telportrait | Calendrier > Préparation | 30 % | 70 % | 0 / 0 / 0 | ![](telportrait--006-calendrier-preparation.jpg) |
| telportrait | Match (avant-match) | 31 % | 69 % | 0 / 0 / 0 | ![](telportrait--007-match-avant-match.jpg) |
| telportrait | Presse | 16 % | 84 % (tient) | 0 / 0 / 0 | ![](telportrait--008-presse.jpg) |
| telportrait | Réseaux | 16 % | 84 % (tient) | 0 / 0 / 1 | ![](telportrait--009-reseaux.jpg) |
| telportrait | Effectif | 33 % | 67 % | 0 / 0 / 0 | ![](telportrait--010-effectif.jpg) |
| telportrait | Effectif > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--011-effectif-liste-deroulante.jpg) |
| telportrait | Vestiaire | 29 % | 71 % | 0 / 0 / 1 | ![](telportrait--012-vestiaire.jpg) |
| telportrait | Vestiaire > liste déroulante | 52 % | 48 % (tient) | 0 / 0 / 0 | ![](telportrait--013-vestiaire-liste-deroulante.jpg) |
| telportrait | Staff & délégation | 23 % | 77 % | 0 / 0 / 0 | ![](telportrait--014-staff-delegation.jpg) |
| telportrait | Centre de formation | 38 % | 62 % | 0 / 1 / 0 | ![](telportrait--015-centre-de-formation.jpg) |
| telportrait | Centre de formation > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--016-centre-de-formation-liste-deroulante.jpg) |
| telportrait | Centre de formation > Aperçu | 22 % | 78 % | 0 / 0 / 1 | ![](telportrait--017-centre-de-formation-apercu.jpg) |
| telportrait | Centre de formation > Prêts | - | - | 0 / 0 / 0 | ![](telportrait--018-centre-de-formation-prets.jpg) |
| telportrait | Centre de formation > Encadrement | 22 % | 78 % | 0 / 0 / 1 | ![](telportrait--019-centre-de-formation-encadrement.jpg) |
| telportrait | Santé | 16 % | 84 % (tient) | 0 / 0 / 1 | ![](telportrait--020-sante.jpg) |
| telportrait | Équipes | 27 % | 73 % | 0 / 0 / 0 | ![](telportrait--021-equipes.jpg) |
| telportrait | Statistiques | 26 % | 74 % | 0 / 0 / 0 | ![](telportrait--022-statistiques.jpg) |
| telportrait | Données | 42 % | 58 % (tient) | 0 / 0 / 0 | ![](telportrait--023-donnees.jpg) |
| telportrait | Mercato | 33 % | 67 % | 0 / 0 / 0 | ![](telportrait--024-mercato.jpg) |
| telportrait | Mercato > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](telportrait--025-mercato-liste-deroulante.jpg) |
| telportrait | Mercato > Suivis | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](telportrait--026-mercato-suivis.jpg) |
| telportrait | Mercato > Observation | 28 % | 72 % | 0 / 0 / 1 | ![](telportrait--027-mercato-observation.jpg) |
| telportrait | Mercato > Dossiers | 22 % | 78 % (tient) | 0 / 0 / 0 | ![](telportrait--028-mercato-dossiers.jpg) |
| telportrait | Fins de contrat | 23 % | 77 % (tient) | 0 / 0 / 0 | ![](telportrait--029-fins-de-contrat.jpg) |
| telportrait | Finances & partenaires | 29 % | 71 % | 0 / 0 / 1 | ![](telportrait--030-finances-partenaires.jpg) |
| telportrait | Finances & partenaires > Billetterie | 29 % | 71 % | 0 / 1 / 0 | ![](telportrait--031-finances-partenaires-billetterie.jpg) |
| telportrait | Finances & partenaires > Partenaires | 29 % | 71 % | 0 / 0 / 1 | ![](telportrait--032-finances-partenaires-partenaires.jpg) |
| telportrait | Finances & partenaires > Comptabilité | 29 % | 71 % | 0 / 1 / 0 | ![](telportrait--033-finances-partenaires-comptabilite.jpg) |
| telportrait | Direction | 26 % | 74 % | 0 / 0 / 1 | ![](telportrait--034-direction.jpg) |
| telportrait | Direction > Stade et revenus | 26 % | 74 % | 0 / 0 / 1 | ![](telportrait--035-direction-stade-et-revenus.jpg) |
| telportrait | Direction > Supporteurs | 26 % | 74 % | 0 / 0 / 1 | ![](telportrait--036-direction-supporteurs.jpg) |
| telportrait | Direction > Club | 26 % | 74 % | 0 / 0 / 1 | ![](telportrait--037-direction-club.jpg) |
| telportrait | Infrastructures | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--038-infrastructures.jpg) |
| telportrait | Vie du match | 27 % | 73 % | 0 / 0 / 0 | ![](telportrait--039-vie-du-match.jpg) |
| telportrait | Sélection | 23 % | 77 % | 0 / 0 / 0 | ![](telportrait--040-selection.jpg) |
| telportrait | Histoire du club | 39 % | 62 % (tient) | 0 / 0 / 1 | ![](telportrait--041-histoire-du-club.jpg) |
| telportrait | Histoire du club > Records | 39 % | 62 % (tient) | 0 / 1 / 0 | ![](telportrait--042-histoire-du-club-records.jpg) |
| telportrait | Histoire du club > Légendes | 39 % | 62 % (tient) | 0 / 0 / 1 | ![](telportrait--043-histoire-du-club-legendes.jpg) |
| telportrait | Histoire du club > Saisons | 39 % | 62 % (tient) | 0 / 0 / 1 | ![](telportrait--044-histoire-du-club-saisons.jpg) |
| telportrait | Histoire du club > Cérémonies | 39 % | 62 % (tient) | 0 / 0 / 1 | ![](telportrait--045-histoire-du-club-ceremonies.jpg) |
| telportrait | Histoire du club > Entraîneur | 39 % | 62 % | 0 / 1 / 1 | ![](telportrait--046-histoire-du-club-entraineur.jpg) |
| telportrait | Carrière | 23 % | 77 % (tient) | 0 / 0 / 0 | ![](telportrait--047-carriere.jpg) |
| telportrait | Carrière > Vie du club | 23 % | 77 % (tient) | 0 / 0 / 0 | ![](telportrait--048-carriere-vie-du-club.jpg) |
| telportrait | Carrière > Archives | 23 % | 77 % (tient) | 0 / 0 / 0 | ![](telportrait--049-carriere-archives.jpg) |
| telportrait | Succès | 16 % | 84 % | 0 / 0 / 1 | ![](telportrait--050-succes.jpg) |
| telportrait | Zone grise | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--051-zone-grise.jpg) |
| telportrait | Réglages | 24 % | 76 % (tient) | 0 / 0 / 1 | ![](telportrait--052-reglages.jpg) |
| telportrait | Réglages > liste déroulante | 79 % | 21 % (tient) | 0 / 0 / 0 | ![](telportrait--053-reglages-liste-deroulante.jpg) |
| telportrait | Changer de club | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--054-changer-de-club.jpg) |
| telportrait | Boîte de réception > message | 23 % | 77 % (tient) | 0 / 0 / 0 | ![](telportrait--055-boite-de-reception-message.jpg) |
| telportrait | Centre de gestion | 30 % | 70 % | 0 / 0 / 0 | ![](telportrait--056-centre-de-gestion.jpg) |
| telportrait | Fiche club (autre club) | 13 % | 87 % | 0 / 0 / 0 | ![](telportrait--057-fiche-club-autre-club.jpg) |
| telportrait | Fiche entraînement | 13 % | 87 % | 0 / 0 / 1 | ![](telportrait--058-fiche-entrainement.jpg) |
| telportrait | Fiche entraînement > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](telportrait--059-fiche-entrainement-liste-deroulante.jpg) |
| telportrait | Négociation de transfert | 43 % | 57 % | 0 / 1 / 1 | ![](telportrait--060-negociation-de-transfert.jpg) |
| telportrait | Négociation de transfert > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--061-negociation-de-transfert-liste-deroulante.jpg) |
| telportrait | Stage d'été | 42 % | 59 % (tient) | 0 / 0 / 0 | ![](telportrait--062-stage-d-ete.jpg) |
| telportrait | Stage d'été > liste déroulante | 79 % | 21 % (tient) | 0 / 0 / 0 | ![](telportrait--063-stage-d-ete-liste-deroulante.jpg) |
| telportrait | Crédits photos | 13 % | 87 % | 0 / 1 / 0 | ![](telportrait--064-credits-photos.jpg) |
| telportrait | Lancement > Accueil | 22 % | 78 % (tient) | 0 / 0 / 1 | ![](telportrait--065-lancement-accueil.jpg) |
| telportrait | Lancement > Nouvelle carrière | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--066-lancement-nouvelle-carriere.jpg) |
| telportrait | Lancement > Nouvelle carrière > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| telportrait | Lancement > Défis | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--068-lancement-defis.jpg) |
| telportrait | Lancement > Défis > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 0 | ![](telportrait--069-lancement-defis-liste-deroulante.jpg) |
| telportrait | Lancement > Sauvegardes | 16 % | 84 % | 0 / 0 / 0 | ![](telportrait--070-lancement-sauvegardes.jpg) |
| telportrait | Lancement > Réglages | 16 % | 84 % (tient) | 0 / 0 / 0 | ![](telportrait--071-lancement-reglages.jpg) |
| telportrait | Lancement > Réglages > liste déroulante | 79 % | 21 % (tient) | 0 / 0 / 0 | ![](telportrait--072-lancement-reglages-liste-deroulante.jpg) |
| telpaysage | Accueil | 19 % | 81 % | 0 / 1 / 0 | ![](telpaysage--073-accueil.jpg) |
| telpaysage | Messages | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](telpaysage--074-messages.jpg) |
| telpaysage | Calendrier | 30 % | 70 % | 0 / 0 / 0 | ![](telpaysage--075-calendrier.jpg) |
| telpaysage | Calendrier > Rencontres | 30 % | 70 % | 0 / 0 / 1 | ![](telpaysage--076-calendrier-rencontres.jpg) |
| telpaysage | Match (avant-match) | 32 % | 68 % | 0 / 0 / 0 | ![](telpaysage--077-match-avant-match.jpg) |
| telpaysage | Presse | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--078-presse.jpg) |
| telpaysage | Réseaux | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--079-reseaux.jpg) |
| telpaysage | Effectif | 35 % | 65 % | 0 / 1 / 0 | ![](telpaysage--080-effectif.jpg) |
| telpaysage | Effectif > liste déroulante | 36 % | 64 % (tient) | 0 / 0 / 0 | ![](telpaysage--081-effectif-liste-deroulante.jpg) |
| telpaysage | Vestiaire | 30 % | 70 % | 0 / 0 / 0 | ![](telpaysage--082-vestiaire.jpg) |
| telpaysage | Vestiaire > liste déroulante | 27 % | 73 % | 0 / 0 / 0 | ![](telpaysage--083-vestiaire-liste-deroulante.jpg) |
| telpaysage | Staff & délégation | 43 % | 57 % | 0 / 1 / 0 | ![](telpaysage--084-staff-delegation.jpg) |
| telpaysage | Staff & délégation > liste déroulante | 48 % | 52 % (tient) | 0 / 0 / 0 | ![](telpaysage--085-staff-delegation-liste-deroulante.jpg) |
| telpaysage | Centre de formation | 36 % | 64 % | 0 / 1 / 1 | ![](telpaysage--086-centre-de-formation.jpg) |
| telpaysage | Centre de formation > liste déroulante | 36 % | 64 % (tient) | 0 / 0 / 0 | ![](telpaysage--087-centre-de-formation-liste-deroulante.jpg) |
| telpaysage | Centre de formation > Aperçu | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--088-centre-de-formation-apercu.jpg) |
| telpaysage | Centre de formation > Prêts | - | - | 0 / 0 / 2 | ![](telpaysage--089-centre-de-formation-prets.jpg) |
| telpaysage | Centre de formation > Encadrement | 17 % | 83 % | 0 / 0 / 2 | ![](telpaysage--090-centre-de-formation-encadrement.jpg) |
| telpaysage | Santé | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--091-sante.jpg) |
| telpaysage | Équipes | 36 % | 64 % | 0 / 1 / 1 | ![](telpaysage--092-equipes.jpg) |
| telpaysage | Statistiques | 36 % | 64 % | 0 / 1 / 0 | ![](telpaysage--093-statistiques.jpg) |
| telpaysage | Données | 43 % | 57 % (tient) | 0 / 0 / 0 | ![](telpaysage--094-donnees.jpg) |
| telpaysage | Mercato | 29 % | 71 % | 0 / 1 / 1 | ![](telpaysage--095-mercato.jpg) |
| telpaysage | Mercato > liste déroulante | 27 % | 73 % | 0 / 0 / 0 | ![](telpaysage--096-mercato-liste-deroulante.jpg) |
| telpaysage | Mercato > Suivis | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--097-mercato-suivis.jpg) |
| telpaysage | Mercato > Observation | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--098-mercato-observation.jpg) |
| telpaysage | Mercato > Dossiers | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--099-mercato-dossiers.jpg) |
| telpaysage | Fins de contrat | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](telpaysage--100-fins-de-contrat.jpg) |
| telpaysage | Finances & partenaires | 17 % | 83 % | 0 / 1 / 0 | ![](telpaysage--101-finances-partenaires.jpg) |
| telpaysage | Finances & partenaires > Billetterie | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--102-finances-partenaires-billetterie.jpg) |
| telpaysage | Finances & partenaires > Partenaires | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--103-finances-partenaires-partenaires.jpg) |
| telpaysage | Finances & partenaires > Comptabilité | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--104-finances-partenaires-comptabilite.jpg) |
| telpaysage | Direction | 21 % | 79 % | 0 / 0 / 2 | ![](telpaysage--105-direction.jpg) |
| telpaysage | Direction > Conseil | 21 % | 79 % | 0 / 0 / 1 | ![](telpaysage--106-direction-conseil.jpg) |
| telpaysage | Direction > Stade et revenus | 21 % | 79 % | 0 / 0 / 1 | ![](telpaysage--107-direction-stade-et-revenus.jpg) |
| telpaysage | Direction > Supporteurs | 21 % | 79 % | 0 / 0 / 1 | ![](telpaysage--108-direction-supporteurs.jpg) |
| telpaysage | Infrastructures | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--109-infrastructures.jpg) |
| telpaysage | Vie du match | 36 % | 64 % | 0 / 1 / 0 | ![](telpaysage--110-vie-du-match.jpg) |
| telpaysage | Sélection | 30 % | 70 % (tient) | 0 / 0 / 0 | ![](telpaysage--111-selection.jpg) |
| telpaysage | Histoire du club | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--112-histoire-du-club.jpg) |
| telpaysage | Histoire du club > Trophées | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--113-histoire-du-club-trophees.jpg) |
| telpaysage | Histoire du club > Records | 17 % | 83 % (tient) | 0 / 1 / 0 | ![](telpaysage--114-histoire-du-club-records.jpg) |
| telpaysage | Histoire du club > Légendes | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--115-histoire-du-club-legendes.jpg) |
| telpaysage | Histoire du club > Saisons | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--116-histoire-du-club-saisons.jpg) |
| telpaysage | Histoire du club > Cérémonies | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--117-histoire-du-club-ceremonies.jpg) |
| telpaysage | Carrière | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--118-carriere.jpg) |
| telpaysage | Carrière > Poste | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--119-carriere-poste.jpg) |
| telpaysage | Carrière > Vie du club | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--120-carriere-vie-du-club.jpg) |
| telpaysage | Succès | 17 % | 83 % | 0 / 1 / 0 | ![](telpaysage--121-succes.jpg) |
| telpaysage | Zone grise | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--122-zone-grise.jpg) |
| telpaysage | Réglages | 32 % | 68 % | 0 / 0 / 1 | ![](telpaysage--123-reglages.jpg) |
| telpaysage | Réglages > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 0 | ![](telpaysage--124-reglages-liste-deroulante.jpg) |
| telpaysage | Changer de club | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--125-changer-de-club.jpg) |
| telpaysage | Boîte de réception > message | 46 % | 54 % (tient) | 0 / 0 / 0 | ![](telpaysage--126-boite-de-reception-message.jpg) |
| telpaysage | Centre de gestion | 49 % | 51 % | 0 / 1 / 0 | ![](telpaysage--127-centre-de-gestion.jpg) |
| telpaysage | Fiche club (autre club) | 21 % | 79 % | 0 / 0 / 0 | ![](telpaysage--128-fiche-club-autre-club.jpg) |
| telpaysage | Fiche entraînement | 21 % | 79 % | 0 / 0 / 1 | ![](telpaysage--129-fiche-entrainement.jpg) |
| telpaysage | Fiche entraînement > liste déroulante | 27 % | 73 % | 0 / 0 / 0 | ![](telpaysage--130-fiche-entrainement-liste-deroulante.jpg) |
| telpaysage | Négociation de transfert | 54 % | 46 % | 1 / 1 / 1 | ![](telpaysage--131-negociation-de-transfert.jpg) |
| telpaysage | Négociation de transfert > liste déroulante | 36 % | 64 % (tient) | 0 / 0 / 0 | ![](telpaysage--132-negociation-de-transfert-liste-deroulante.jpg) |
| telpaysage | Stage d'été | 35 % | 65 % | 0 / 0 / 0 | ![](telpaysage--133-stage-d-ete.jpg) |
| telpaysage | Stage d'été > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 0 | ![](telpaysage--134-stage-d-ete-liste-deroulante.jpg) |
| telpaysage | Crédits photos | 21 % | 79 % | 0 / 1 / 0 | ![](telpaysage--135-credits-photos.jpg) |
| telpaysage | Lancement > Accueil | 29 % | 71 % | 0 / 0 / 0 | ![](telpaysage--136-lancement-accueil.jpg) |
| telpaysage | Lancement > Nouvelle carrière | 19 % | 81 % | 0 / 0 / 0 | ![](telpaysage--137-lancement-nouvelle-carriere.jpg) |
| telpaysage | Lancement > Nouvelle carrière > liste déroulante | 36 % | 64 % (tient) | 0 / 0 / 0 | ![](telpaysage--138-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| telpaysage | Lancement > Défis | 19 % | 81 % | 0 / 0 / 0 | ![](telpaysage--139-lancement-defis.jpg) |
| telpaysage | Lancement > Défis > liste déroulante | 36 % | 64 % (tient) | 0 / 0 / 0 | ![](telpaysage--140-lancement-defis-liste-deroulante.jpg) |
| telpaysage | Lancement > Sauvegardes | 19 % | 81 % | 0 / 0 / 0 | ![](telpaysage--141-lancement-sauvegardes.jpg) |
| telpaysage | Lancement > Réglages | 19 % | 81 % | 0 / 0 / 0 | ![](telpaysage--142-lancement-reglages.jpg) |
| telpaysage | Lancement > Réglages > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 0 | ![](telpaysage--143-lancement-reglages-liste-deroulante.jpg) |
| telportrait | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](telportrait--144-match-en-direct-pause.jpg) |
| telportrait | Match > Consignes rapides | 47 % | 53 % | 0 / 1 / 0 | ![](telportrait--145-match-consignes-rapides.jpg) |
| telportrait | Match > Banc | 36 % | 64 % | 0 / 1 / 0 | ![](telportrait--146-match-banc.jpg) |
| telportrait | Match > Régie | 18 % | 82 % | 0 / 0 / 2 | ![](telportrait--147-match-regie.jpg) |
| telportrait | Match > Régie > liste déroulante | 86 % | 14 % (tient) | 0 / 0 / 0 | ![](telportrait--148-match-regie-liste-deroulante.jpg) |
| telportrait | Match > Fluidité | - | - | 0 / 0 / 1 | ![](telportrait--149-match-fluidite.jpg) |
| telpaysage | Match en direct (pause) | - | - | 0 / 1 / 0 | ![](telpaysage--150-match-en-direct-pause.jpg) |
| telpaysage | Match > Consignes rapides | 24 % | 76 % | 0 / 1 / 0 | ![](telpaysage--151-match-consignes-rapides.jpg) |
| telpaysage | Match > Banc | 20 % | 80 % | 0 / 1 / 0 | ![](telpaysage--152-match-banc.jpg) |
| telpaysage | Match > Régie | 27 % | 73 % | 0 / 1 / 0 | ![](telpaysage--153-match-regie.jpg) |
| telpaysage | Match > Régie > liste déroulante | 80 % | 20 % (tient) | 0 / 0 / 1 | ![](telpaysage--154-match-regie-liste-deroulante.jpg) |
| telpaysage | Match > Fluidité | - | - | 0 / 0 / 1 | ![](telpaysage--155-match-fluidite.jpg) |
| telportrait | Match terminé (analyse) | - | - | 0 / 0 / 1 | ![](telportrait--156-match-termine-analyse.jpg) |
| telpaysage | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](telpaysage--157-match-termine-analyse.jpg) |
