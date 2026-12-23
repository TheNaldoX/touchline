# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold plié portrait 904×2316 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 77 · constats : **1 graves, 67 majeurs, 43 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 7 · exceptions obsolètes : 7.

## Régressions (échec du contrôle)
- plie|Calendrier > Mois|tactile : 1 constat(s) hors baseline
- plie|Centre de formation > Encadrement|tactile : 1 constat(s) hors baseline
- plie|Mercato > Observation|tactile : 1 constat(s) hors baseline
- plie|Direction > Stade et revenus|tactile : 1 constat(s) hors baseline
- plie|Direction > Supporteurs|tactile : 1 constat(s) hors baseline
- plie|Direction > Club|tactile : 1 constat(s) hors baseline
- plie|Match > Banc|contenu : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- plie|Calendrier|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- plie|Effectif|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Finances & partenaires > Partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Histoire du club > Entraîneur|tronque : 0 < 1 (retirer ou baisser l'exception)
- plie|Match en direct (pause)|tactile : 0 < 1 (retirer ou baisser l'exception)
- plie|Mercato > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (1)
- [plie] Match > Banc · chrome : en-tête et barres fixes = 63 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)

### majeur (67)
- [plie] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [plie] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Centre de gestion · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Crédits photos · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Fiche club (autre club) · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Fiche entraînement · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Match > Consignes rapides · chrome : en-tête et barres fixes = 45 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Match > Régie · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Négociation de transfert · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [plie] Match > Banc · contenu : zone de contenu principale = 37 % de la hauteur (328 dp ; alerte < 50 %, règle ≥ 55 %)
- [plie] Accueil · tactile : 12 cible(s) < 48 dp (réels), ex. #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40, « Jusqu’au prochain événement » 163×37
- [plie] Calendrier · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Calendrier > Mois · tactile : 48 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Calendrier > Préparation · tactile : 17 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Carrière · tactile : 12 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Centre de formation · tactile : 23 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Centre de formation > Aperçu · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Centre de formation > Encadrement · tactile : 15 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Centre de formation > Prêts · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Centre de gestion · tactile : 21 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Accueil » 138×43, « Messages » 137×43, « Changer de club » 138×43
- [plie] Changer de club · tactile : 15 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Direction · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Direction > Club · tactile : 18 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Direction > Stade et revenus · tactile : 15 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Direction > Supporteurs · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Données · tactile : 21 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Effectif · tactile : 24 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Équipes · tactile : 21 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Fiche entraînement · tactile : 6 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, #individual-411418.unity-base-field.unity-base-field--no-label 102×44, #individual-384005.unity-base-field.unity-base-field--no-label 102×44, #individual-421851.unity-base-field.unity-base-field--no-label 102×44
- [plie] Finances & partenaires · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Finances & partenaires > Billetterie · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Finances & partenaires > Comptabilité · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Finances & partenaires > Partenaires · tactile : 15 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Fins de contrat · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club > Cérémonies · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club > Entraîneur · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club > Légendes · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club > Records · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Histoire du club > Saisons · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Infrastructures · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Lancement > Sauvegardes · tactile : 6 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 126×40, « Charger » 73×40, « Nouvelle carrière ici » 137×40, « Nouvelle carrière » 122×40
- [plie] Match (avant-match) · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Match > Banc · tactile : 19 cible(s) < 48 dp (réels), ex. « Fermer » 70×40, « de Lange / 100 % » 78×40, « Emerson / 100 % » 78×40, « Aguerd / 100 % » 78×40
- [plie] Match > Consignes rapides · tactile : 11 cible(s) < 48 dp (réels), ex. « Fermer » 70×41, « Composition et rôles » 320×42, « Mesuré » 93×42, « Normal » 93×42
- [plie] Match > Régie · tactile : 6 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Éloigner » 76×37, « Rapprocher » 97×37, #match-tactical-overlay.unity-base-field.unity-toggle 274×40
- [plie] Match terminé (analyse) · tactile : 12 cible(s) < 48 dp (réels), ex. « ×1 » 40×40, « Noms : ballon » 82×40, « Passer » 47×40, « Prudente » 106×40
- [plie] Mercato · tactile : 29 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Mercato > Dossiers · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Mercato > Observation · tactile : 20 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Mercato > Suivis · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Messages · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Négociation de transfert · tactile : 10 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « 1 · Club » 93×40, « 2 · Joueur » 93×40, « 3 · Récapitulatif » 93×40
- [plie] Presse · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Réglages · tactile : 12 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Réseaux · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Santé · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Sélection · tactile : 25 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Staff & délégation · tactile : 12 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Statistiques · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Succès · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Vestiaire · tactile : 27 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Vie du match · tactile : 12 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Zone grise · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 40×40, #header-search.unity-text-element.unity-button 40×40, #manager-nav-Messages.unity-text-element.unity-button 40×40, « Continuer  → » 96×40
- [plie] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [plie] Finances & partenaires · tronque : 6 texte(s) tronqué(s) ou coupé(s), ex. « dette », « 8,22 M€ », « 0 € », « 8,22 M€ »
- [plie] Finances & partenaires > Comptabilité · tronque : 7 texte(s) tronqué(s) ou coupé(s), ex. « dette », « 212 491 € », « 30 derniers jours », « Décaissé »

### mineur (43)
- [plie] Histoire du club · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Histoire du club > Cérémonies · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Histoire du club > Entraîneur · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Histoire du club > Légendes · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Histoire du club > Records · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Histoire du club > Saisons · onglets : bandeau d'onglets plus large que l'écran (1) : dernier onglet coupé tant qu'on ne défile pas
- [plie] Boîte de réception > message · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Épingler » 60×40, « Finances & partenaires » 134×40
- [plie] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 70×37
- [plie] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Sources et finances publiées » 281×37
- [plie] Lancement > Accueil · tactile : 2 cible(s) < 48 dp (réels), ex. « Reprendre la carrière  → » 279×43, « Quitter » 69×37
- [plie] Lancement > Défis · tactile : 2 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 126×40, « Quitter » 69×37
- [plie] Lancement > Nouvelle carrière · tactile : 3 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 126×40, « Démarrer la carrière  → » 269×37, « Quitter » 69×37
- [plie] Lancement > Réglages · tactile : 5 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 126×40, « Pack de logos (habillage TV) » 293×37, « Crédits des photos (joueurs, stades, vi… » 293×37, « Éditeur de données (joueurs, clubs, mai… » 293×37
- [plie] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Copier le diagnostic » 144×37, « Reprendre » 101×37
- [plie] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 70×37
- [plie] Stage d'été · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 70×37, « Réserver le stage » 296×37
- [plie] Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 11e »
- [plie] Calendrier > Mois · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « victoires », « nuls », « Revoir le tirage · Coupe de France · To… »
- [plie] Carrière · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 15 juin · Politique financière du propr… »
- [plie] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Tuteurs »
- [plie] Centre de formation > Prêts · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Aucun jeune prêté »
- [plie] Changer de club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Saison 2026–2027 · laboratoire de match… »
- [plie] Direction > Stade et revenus · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Revenus, réseaux et boutique »
- [plie] Fiche entraînement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Jelle Van Neck · 22 ans · progression t… »
- [plie] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « dette »
- [plie] Finances & partenaires > Partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « dette », « Équipementier », « Résilier (7,34 M€) »
- [plie] Histoire du club · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [plie] Histoire du club > Cérémonies · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [plie] Histoire du club > Entraîneur · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres », « Parcours »
- [plie] Histoire du club > Légendes · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [plie] Histoire du club > Records · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [plie] Histoire du club > Saisons · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Légendes », « Vos titres »
- [plie] Lancement > Accueil · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Choisir un club et votre expérience de … », « 5 emplacements nommés · principale et s… », « HORS CONNEXION · ANDROID »
- [plie] Lancement > Défis · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « HORS CONNEXION · ANDROID »
- [plie] Lancement > Nouvelle carrière · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « HORS CONNEXION · ANDROID »
- [plie] Lancement > Réglages · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « HORS CONNEXION · ANDROID »
- [plie] Lancement > Sauvegardes · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Sauvegardes », « HORS CONNEXION · ANDROID »
- [plie] Match en direct (pause) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Préparation du match »
- [plie] Réglages · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Afficher les mesures de fluidité (FPS, … », « Immersion d’avant-match (caméra bord te… »
- [plie] Santé · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « à décider »
- [plie] Stage d'été · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Organiser un stage »
- [plie] Vestiaire · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 85 % »
- [plie] Zone grise · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Financer un contrôle indépendant · 8 43… »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| plie | Accueil | 15 % | 85 % | 0 / 1 / 1 | ![](plie--001-accueil.jpg) |
| plie | Messages | 24 % | 76 % | 0 / 1 / 0 | ![](plie--002-messages.jpg) |
| plie | Calendrier | 32 % | 68 % | 0 / 1 / 0 | ![](plie--003-calendrier.jpg) |
| plie | Calendrier > liste déroulante | 39 % | 61 % | 0 / 1 / 0 | ![](plie--004-calendrier-liste-deroulante.jpg) |
| plie | Calendrier > Mois | 24 % | 76 % | 0 / 1 / 1 | ![](plie--005-calendrier-mois.jpg) |
| plie | Calendrier > Préparation | 24 % | 76 % | 0 / 1 / 0 | ![](plie--006-calendrier-preparation.jpg) |
| plie | Match (avant-match) | 25 % | 75 % | 0 / 1 / 0 | ![](plie--007-match-avant-match.jpg) |
| plie | Presse | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](plie--008-presse.jpg) |
| plie | Réseaux | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](plie--009-reseaux.jpg) |
| plie | Effectif | 26 % | 74 % | 0 / 1 / 0 | ![](plie--010-effectif.jpg) |
| plie | Effectif > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--011-effectif-liste-deroulante.jpg) |
| plie | Vestiaire | 23 % | 77 % | 0 / 1 / 1 | ![](plie--012-vestiaire.jpg) |
| plie | Vestiaire > liste déroulante | 59 % | 41 % (tient) | 0 / 0 / 0 | ![](plie--013-vestiaire-liste-deroulante.jpg) |
| plie | Staff & délégation | 19 % | 81 % (tient) | 0 / 1 / 0 | ![](plie--014-staff-delegation.jpg) |
| plie | Centre de formation | 31 % | 69 % | 0 / 1 / 0 | ![](plie--015-centre-de-formation.jpg) |
| plie | Centre de formation > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--016-centre-de-formation-liste-deroulante.jpg) |
| plie | Centre de formation > Aperçu | 19 % | 81 % | 0 / 1 / 0 | ![](plie--017-centre-de-formation-apercu.jpg) |
| plie | Centre de formation > Prêts | - | - | 0 / 1 / 1 | ![](plie--018-centre-de-formation-prets.jpg) |
| plie | Centre de formation > Encadrement | 19 % | 81 % | 0 / 1 / 1 | ![](plie--019-centre-de-formation-encadrement.jpg) |
| plie | Santé | 14 % | 86 % (tient) | 0 / 1 / 1 | ![](plie--020-sante.jpg) |
| plie | Équipes | 22 % | 78 % | 0 / 1 / 0 | ![](plie--021-equipes.jpg) |
| plie | Statistiques | 22 % | 78 % | 0 / 1 / 0 | ![](plie--022-statistiques.jpg) |
| plie | Données | 28 % | 72 % (tient) | 0 / 1 / 0 | ![](plie--023-donnees.jpg) |
| plie | Mercato | 28 % | 72 % | 0 / 1 / 0 | ![](plie--024-mercato.jpg) |
| plie | Mercato > liste déroulante | 65 % | 35 % (tient) | 0 / 0 / 0 | ![](plie--025-mercato-liste-deroulante.jpg) |
| plie | Mercato > Suivis | 19 % | 81 % (tient) | 0 / 1 / 0 | ![](plie--026-mercato-suivis.jpg) |
| plie | Mercato > Observation | 24 % | 76 % | 0 / 1 / 0 | ![](plie--027-mercato-observation.jpg) |
| plie | Mercato > Dossiers | 19 % | 81 % (tient) | 0 / 1 / 0 | ![](plie--028-mercato-dossiers.jpg) |
| plie | Fins de contrat | 19 % | 81 % (tient) | 0 / 1 / 0 | ![](plie--029-fins-de-contrat.jpg) |
| plie | Finances & partenaires | 24 % | 76 % | 0 / 2 / 0 | ![](plie--030-finances-partenaires.jpg) |
| plie | Finances & partenaires > Billetterie | 24 % | 76 % (tient) | 0 / 1 / 1 | ![](plie--031-finances-partenaires-billetterie.jpg) |
| plie | Finances & partenaires > Partenaires | 24 % | 76 % | 0 / 1 / 1 | ![](plie--032-finances-partenaires-partenaires.jpg) |
| plie | Finances & partenaires > Comptabilité | 24 % | 76 % | 0 / 2 / 0 | ![](plie--033-finances-partenaires-comptabilite.jpg) |
| plie | Direction | 22 % | 78 % | 0 / 1 / 0 | ![](plie--034-direction.jpg) |
| plie | Direction > Stade et revenus | 22 % | 78 % | 0 / 1 / 1 | ![](plie--035-direction-stade-et-revenus.jpg) |
| plie | Direction > Supporteurs | 22 % | 78 % | 0 / 1 / 0 | ![](plie--036-direction-supporteurs.jpg) |
| plie | Direction > Club | 22 % | 78 % | 0 / 1 / 0 | ![](plie--037-direction-club.jpg) |
| plie | Infrastructures | 14 % | 86 % | 0 / 1 / 0 | ![](plie--038-infrastructures.jpg) |
| plie | Vie du match | 22 % | 78 % | 0 / 1 / 0 | ![](plie--039-vie-du-match.jpg) |
| plie | Sélection | 19 % | 81 % (tient) | 0 / 1 / 0 | ![](plie--040-selection.jpg) |
| plie | Histoire du club | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--041-histoire-du-club.jpg) |
| plie | Histoire du club > Records | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--042-histoire-du-club-records.jpg) |
| plie | Histoire du club > Légendes | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--043-histoire-du-club-legendes.jpg) |
| plie | Histoire du club > Saisons | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--044-histoire-du-club-saisons.jpg) |
| plie | Histoire du club > Cérémonies | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--045-histoire-du-club-ceremonies.jpg) |
| plie | Histoire du club > Entraîneur | 14 % | 86 % (tient) | 0 / 1 / 2 | ![](plie--046-histoire-du-club-entraineur.jpg) |
| plie | Carrière | 14 % | 86 % | 0 / 1 / 1 | ![](plie--047-carriere.jpg) |
| plie | Succès | 14 % | 86 % | 0 / 1 / 0 | ![](plie--048-succes.jpg) |
| plie | Zone grise | 14 % | 86 % (tient) | 0 / 1 / 1 | ![](plie--049-zone-grise.jpg) |
| plie | Réglages | 14 % | 86 % | 0 / 1 / 1 | ![](plie--050-reglages.jpg) |
| plie | Réglages > liste déroulante | 77 % | 23 % (tient) | 0 / 0 / 0 | ![](plie--051-reglages-liste-deroulante.jpg) |
| plie | Changer de club | 14 % | 86 % | 0 / 1 / 1 | ![](plie--052-changer-de-club.jpg) |
| plie | Boîte de réception > message | 19 % | 81 % (tient) | 0 / 0 / 1 | ![](plie--053-boite-de-reception-message.jpg) |
| plie | Centre de gestion | 38 % | 62 % | 0 / 2 / 0 | ![](plie--054-centre-de-gestion.jpg) |
| plie | Fiche club (autre club) | 38 % | 62 % | 0 / 1 / 1 | ![](plie--055-fiche-club-autre-club.jpg) |
| plie | Fiche entraînement | 38 % | 62 % | 0 / 2 / 1 | ![](plie--056-fiche-entrainement.jpg) |
| plie | Fiche entraînement > liste déroulante | 65 % | 35 % (tient) | 0 / 0 / 0 | ![](plie--057-fiche-entrainement-liste-deroulante.jpg) |
| plie | Négociation de transfert | 36 % | 64 % | 0 / 2 / 0 | ![](plie--058-negociation-de-transfert.jpg) |
| plie | Négociation de transfert > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--059-negociation-de-transfert-liste-deroulante.jpg) |
| plie | Stage d'été | 49 % | 51 % (tient) | 0 / 0 / 2 | ![](plie--060-stage-d-ete.jpg) |
| plie | Stage d'été > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](plie--061-stage-d-ete-liste-deroulante.jpg) |
| plie | Crédits photos | 38 % | 62 % | 0 / 3 / 1 | ![](plie--062-credits-photos.jpg) |
| plie | Lancement > Accueil | 18 % | 82 % (tient) | 0 / 0 / 2 | ![](plie--063-lancement-accueil.jpg) |
| plie | Lancement > Nouvelle carrière | 28 % | 72 % | 0 / 0 / 2 | ![](plie--064-lancement-nouvelle-carriere.jpg) |
| plie | Lancement > Nouvelle carrière > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--065-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| plie | Lancement > Défis | 28 % | 72 % | 0 / 0 / 2 | ![](plie--066-lancement-defis.jpg) |
| plie | Lancement > Défis > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 0 | ![](plie--067-lancement-defis-liste-deroulante.jpg) |
| plie | Lancement > Sauvegardes | 28 % | 72 % | 0 / 1 / 1 | ![](plie--068-lancement-sauvegardes.jpg) |
| plie | Lancement > Réglages | 28 % | 72 % | 0 / 0 / 2 | ![](plie--069-lancement-reglages.jpg) |
| plie | Lancement > Réglages > liste déroulante | 77 % | 23 % (tient) | 0 / 0 / 0 | ![](plie--070-lancement-reglages-liste-deroulante.jpg) |
| plie | Match en direct (pause) | - | - | 0 / 0 / 2 | ![](plie--071-match-en-direct-pause.jpg) |
| plie | Match > Consignes rapides | 45 % | 55 % | 0 / 2 / 0 | ![](plie--072-match-consignes-rapides.jpg) |
| plie | Match > Banc | 63 % | 37 % | 1 / 2 / 0 | ![](plie--073-match-banc.jpg) |
| plie | Match > Régie | 38 % | 62 % | 0 / 2 / 0 | ![](plie--074-match-regie.jpg) |
| plie | Match > Régie > liste déroulante | 88 % | 12 % (tient) | 0 / 0 / 0 | ![](plie--075-match-regie-liste-deroulante.jpg) |
| plie | Match > Fluidité | - | - | 0 / 0 / 1 | ![](plie--076-match-fluidite.jpg) |
| plie | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](plie--077-match-termine-analyse.jpg) |
