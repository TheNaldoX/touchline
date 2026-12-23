# Audit d'ergonomie Touchline, tailles réelles

Formats : Téléphone paysage 2400×1080 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 77 · constats : **2 graves, 65 majeurs, 32 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 10 · exceptions obsolètes : 5.

## Régressions (échec du contrôle)
- telpaysage|Centre de formation|chrome : 1 constat(s) hors baseline
- telpaysage|Centre de formation > Encadrement|tactile : 1 constat(s) hors baseline
- telpaysage|Mercato > Observation|tactile : 1 constat(s) hors baseline
- telpaysage|Direction > Stade et revenus|tactile : 1 constat(s) hors baseline
- telpaysage|Direction > Supporteurs|tactile : 1 constat(s) hors baseline
- telpaysage|Direction > Club|tactile : 1 constat(s) hors baseline
- telpaysage|Boîte de réception > message|tactile : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|chrome : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|tactile : 1 constat(s) hors baseline
- telpaysage|Match > Banc|contenu : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- telpaysage|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Match en direct (pause)|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Mercato > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Sélection|chrome : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (2)
- [telpaysage] Match > Banc · chrome : en-tête et barres fixes = 70 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Match > Banc · contenu : zone de contenu principale = 30 % de la hauteur (122 dp ; alerte < 50 %, règle ≥ 55 %)

### majeur (65)
- [telpaysage] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [telpaysage] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de formation · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de gestion · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Négociation de transfert · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Vestiaire > liste déroulante · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Accueil · tactile : 6 cible(s) < 48 dp (réels), ex. #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Jusqu’au prochain événement » 164×31, « Préparer le match » 98×31
- [telpaysage] Boîte de réception > message · tactile : 12 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Tout marquer comme lu » 139×34
- [telpaysage] Calendrier · tactile : 42 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Rencontres » 79×34
- [telpaysage] Calendrier > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Mon club » 374×37, « Ligue 1 » 374×37, « Premier League » 374×37, « LaLiga » 374×37
- [telpaysage] Calendrier > Préparation · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Rencontres » 79×34
- [telpaysage] Centre de formation · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Aperçu » 58×34
- [telpaysage] Centre de formation > Aperçu · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Aperçu » 58×34
- [telpaysage] Centre de formation > Encadrement · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Aperçu » 58×34
- [telpaysage] Centre de formation > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous » 385×37, « U19 » 385×37, « Réserve » 385×37, « Professionnels » 385×37
- [telpaysage] Centre de formation > Prêts · tactile : 8 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Aperçu » 58×34
- [telpaysage] Centre de gestion · tactile : 13 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Accueil » 197×37, « Messages » 197×37, « Changer de club » 197×37
- [telpaysage] Changer de club · tactile : 6 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Préparer le onze » 107×31
- [telpaysage] Direction · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Conseil » 59×34
- [telpaysage] Direction > Club · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Conseil » 59×34
- [telpaysage] Direction > Stade et revenus · tactile : 8 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Conseil » 59×34
- [telpaysage] Direction > Supporteurs · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Conseil » 59×34
- [telpaysage] Données · tactile : 15 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Équipe » 103×34
- [telpaysage] Effectif · tactile : 19 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Comparer » 62×34
- [telpaysage] Effectif > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous les postes » 385×37, « Gardien » 385×37, « Défenseur » 385×37, « Milieu » 385×37
- [telpaysage] Équipes · tactile : 11 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Première » 60×34
- [telpaysage] Fiche entraînement · tactile : 7 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #individual-411418.unity-base-field.unity-base-field--no-label 88×37, #individual-384005.unity-base-field.unity-base-field--no-label 88×38, #individual-421851.unity-base-field.unity-base-field--no-label 88×37
- [telpaysage] Fiche entraînement > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Aucun » 385×37, « Finition » 385×37, « Passes » 385×37, « Défense » 385×37
- [telpaysage] Finances & partenaires · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Budget » 57×34
- [telpaysage] Finances & partenaires > Billetterie · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Budget » 57×34
- [telpaysage] Finances & partenaires > Comptabilité · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Budget » 57×34
- [telpaysage] Finances & partenaires > Partenaires · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Budget » 57×34
- [telpaysage] Fins de contrat · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Mes joueurs » 217×34
- [telpaysage] Histoire du club · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Histoire du club > Cérémonies · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Histoire du club > Entraîneur · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Histoire du club > Légendes · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Histoire du club > Records · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Histoire du club > Saisons · tactile : 9 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Trophées » 69×34
- [telpaysage] Infrastructures · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Demander au propriétaire » 376×32
- [telpaysage] Lancement > Accueil · tactile : 6 cible(s) < 48 dp (réels), ex. « Reprendre la carrière  → » 400×34, #launch-new.unity-text-element.unity-button 421×39, #launch-challenges.unity-text-element.unity-button 421×39, #launch-saves.unity-text-element.unity-button 421×38
- [telpaysage] Lancement > Défis > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 385×37, « Partie 2 · vide » 385×37, « Partie 3 · vide » 385×37, « Partie 4 · vide » 385×37
- [telpaysage] Lancement > Nouvelle carrière > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 385×37, « Partie 2 · vide » 385×37, « Partie 3 · vide » 385×37, « Partie 4 · vide » 385×37
- [telpaysage] Lancement > Réglages · tactile : 7 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #settings-render-profile.unity-base-field.unity-base-popup-field 854×38, #settings-perf-overlay.unity-base-field.unity-toggle 860×34, #settings-weather-effects.unity-base-field.unity-toggle 860×34
- [telpaysage] Match (avant-match) · tactile : 11 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Rassurer » 110×34
- [telpaysage] Match > Banc · tactile : 16 cible(s) < 48 dp (réels), ex. « Fermer » 61×34, « de Lange / 100 % » 61×34, « Emerson / 100 % » 62×34, « Aguerd / 100 % » 62×34
- [telpaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 61×36, « Composition et rôles » 250×36, « Mesuré » 72×36, « Normal » 72×36
- [telpaysage] Match > Régie · tactile : 9 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #match-camera-choice.unity-base-field.unity-base-popup-field 525×38, « Éloigner » 66×31, « Rapprocher » 84×31
- [telpaysage] Match terminé (analyse) · tactile : 13 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 107×34, « ×1 » 35×34, « Noms : ballon » 89×34, « Passer » 56×34
- [telpaysage] Mercato · tactile : 23 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Marché » 59×34
- [telpaysage] Mercato > Dossiers · tactile : 8 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Marché » 59×34
- [telpaysage] Mercato > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Valeur » 385×37, « Salaire » 385×37, « Âge » 385×37, « Nom » 385×37
- [telpaysage] Mercato > Observation · tactile : 14 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Marché » 59×34
- [telpaysage] Mercato > Suivis · tactile : 8 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Marché » 59×34
- [telpaysage] Messages · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Tout marquer comme lu » 139×34
- [telpaysage] Négociation de transfert · tactile : 9 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « 1 · Club » 170×34, « 2 · Joueur » 169×34, « 3 · Récapitulatif » 170×34
- [telpaysage] Négociation de transfert > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Titulaire indiscutable » 385×37, « Titulaire » 385×37, « Remplaçant » 385×37, « Super sub » 385×37
- [telpaysage] Réglages · tactile : 10 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, #settings-render-profile.unity-base-field.unity-base-popup-field 803×37
- [telpaysage] Sélection · tactile : 16 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Poste » 124×34
- [telpaysage] Staff & délégation · tactile : 13 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Postes » 275×34
- [telpaysage] Vestiaire · tactile : 20 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Bureau » 137×34
- [telpaysage] Vestiaire > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Technique » 374×37, « Physique » 374×37, « Tactique » 374×37, « Coups arrêtés » 374×37
- [telpaysage] Vie du match · tactile : 7 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Adversaire » 81×31
- [telpaysage] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [telpaysage] Accueil · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « 9e », « Strasbourg », « 11e »

### mineur (32)
- [telpaysage] Carrière · tactile : 4 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Démissionner » 809×31
- [telpaysage] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 61×31
- [telpaysage] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Sources et finances publiées » 531×32
- [telpaysage] Lancement > Défis · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #launch-slot.unity-base-field.unity-base-popup-field 854×38, #launch-challenge-league.unity-base-field.unity-base-popup-field 854×37, « Quitter » 59×31
- [telpaysage] Lancement > Nouvelle carrière · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #launch-slot.unity-base-field.unity-base-popup-field 833×38, #launch-reveal-attributes.unity-base-field.unity-toggle 833×34, « Quitter » 59×31
- [telpaysage] Lancement > Réglages > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Auto · s'adapte à l'appareil » 385×37, « Performance · 30 images/s » 385×37, « Équilibré · 60 images/s » 385×37, « Qualité · 60 images/s » 385×37
- [telpaysage] Lancement > Sauvegardes · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, « Charger » 56×34, « Nouvelle carrière ici » 112×34, « Quitter » 59×31
- [telpaysage] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Copier le diagnostic » 125×32, « Reprendre » 89×32
- [telpaysage] Match > Régie > liste déroulante · tactile : 3 cible(s) < 48 dp (réels), ex. « Vue TV » 385×37, « Vue tactique » 385×37, « Annuler » 385×37
- [telpaysage] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 61×31
- [telpaysage] Presse · tactile : 3 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34
- [telpaysage] Réglages > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Auto · s'adapte à l'appareil » 385×37, « Performance · 30 images/s » 385×37, « Équilibré · 60 images/s » 385×37, « Qualité · 60 images/s » 385×37
- [telpaysage] Réseaux · tactile : 3 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34
- [telpaysage] Santé · tactile : 3 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34
- [telpaysage] Staff & délégation > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Tous » 385×37, « Libres » 385×37, « Sous contrat » 385×37, « Réels » 385×37
- [telpaysage] Stage d'été · tactile : 4 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #calendar-camp-kind.unity-base-field.unity-base-popup-field 496×38, #calendar-camp-date.unity-base-field.unity-base-popup-field 496×38, « Réserver le stage » 512×32
- [telpaysage] Stage d'été > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Centre du club » 385×37, « Altitude » 385×37, « Tournée » 385×37, « Annuler » 385×37
- [telpaysage] Statistiques · tactile : 4 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « 2026–2027 » 821×34
- [telpaysage] Succès · tactile : 3 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34
- [telpaysage] Zone grise · tactile : 5 cible(s) < 48 dp (réels), ex. #history-back.unity-text-element.unity-button 34×34, #header-search.unity-text-element.unity-button 34×34, « Continuer  → » 90×34, « Financer un contrôle indépendant · 8 43… » 783×31
- [telpaysage] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Recruteur »
- [telpaysage] Centre de formation > Prêts · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Aucun jeune prêté », « Un prêt se prépare depuis un jeune inté… »
- [telpaysage] Centre de gestion · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Tous les menus »
- [telpaysage] Direction > Club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Clubs satellites et élections »
- [telpaysage] Fiche entraînement · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Nouhoum Kamissoko · 21 ans · marge 4 », « Jelle Van Neck · 22 ans · progression t… »
- [telpaysage] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « limite : Trésorerie après engagements », « Marge salariale / mois », « 0 € »
- [telpaysage] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 5 € »
- [telpaysage] Finances & partenaires > Comptabilité · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Décaissé », « 0 € », « 30 derniers jours »
- [telpaysage] Finances & partenaires > Partenaires · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 5 M€ »
- [telpaysage] Match en direct (pause) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Préparation du match »
- [telpaysage] Mercato · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Valeur estimée »
- [telpaysage] Négociation de transfert · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « 370 000 € », « 0 € », « 2 M€ »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| telpaysage | Accueil | 16 % | 84 % | 0 / 2 / 0 | ![](telpaysage--001-accueil.jpg) |
| telpaysage | Messages | 55 % | 45 % (tient) | 0 / 1 / 0 | ![](telpaysage--002-messages.jpg) |
| telpaysage | Calendrier | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--003-calendrier.jpg) |
| telpaysage | Calendrier > liste déroulante | 38 % | 62 % | 0 / 2 / 0 | ![](telpaysage--004-calendrier-liste-deroulante.jpg) |
| telpaysage | Calendrier > Préparation | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--005-calendrier-preparation.jpg) |
| telpaysage | Match (avant-match) | 25 % | 75 % | 0 / 1 / 0 | ![](telpaysage--006-match-avant-match.jpg) |
| telpaysage | Presse | 14 % | 86 % | 0 / 0 / 1 | ![](telpaysage--007-presse.jpg) |
| telpaysage | Réseaux | 14 % | 86 % (tient) | 0 / 0 / 1 | ![](telpaysage--008-reseaux.jpg) |
| telpaysage | Effectif | 27 % | 73 % | 0 / 1 / 0 | ![](telpaysage--009-effectif.jpg) |
| telpaysage | Effectif > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--010-effectif-liste-deroulante.jpg) |
| telpaysage | Vestiaire | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--011-vestiaire.jpg) |
| telpaysage | Vestiaire > liste déroulante | 38 % | 62 % | 0 / 2 / 0 | ![](telpaysage--012-vestiaire-liste-deroulante.jpg) |
| telpaysage | Staff & délégation | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--013-staff-delegation.jpg) |
| telpaysage | Staff & délégation > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 1 | ![](telpaysage--014-staff-delegation-liste-deroulante.jpg) |
| telpaysage | Centre de formation | 38 % | 62 % | 0 / 2 / 0 | ![](telpaysage--015-centre-de-formation.jpg) |
| telpaysage | Centre de formation > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--016-centre-de-formation-liste-deroulante.jpg) |
| telpaysage | Centre de formation > Aperçu | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--017-centre-de-formation-apercu.jpg) |
| telpaysage | Centre de formation > Prêts | - | - | 0 / 1 / 1 | ![](telpaysage--018-centre-de-formation-prets.jpg) |
| telpaysage | Centre de formation > Encadrement | 23 % | 77 % | 0 / 1 / 1 | ![](telpaysage--019-centre-de-formation-encadrement.jpg) |
| telpaysage | Santé | 14 % | 86 % (tient) | 0 / 0 / 1 | ![](telpaysage--020-sante.jpg) |
| telpaysage | Équipes | 29 % | 71 % | 0 / 1 / 0 | ![](telpaysage--021-equipes.jpg) |
| telpaysage | Statistiques | 29 % | 71 % | 0 / 0 / 1 | ![](telpaysage--022-statistiques.jpg) |
| telpaysage | Données | 32 % | 68 % (tient) | 0 / 1 / 0 | ![](telpaysage--023-donnees.jpg) |
| telpaysage | Mercato | 31 % | 69 % | 0 / 1 / 1 | ![](telpaysage--024-mercato.jpg) |
| telpaysage | Mercato > liste déroulante | 41 % | 59 % (tient) | 0 / 1 / 0 | ![](telpaysage--025-mercato-liste-deroulante.jpg) |
| telpaysage | Mercato > Suivis | 23 % | 77 % (tient) | 0 / 1 / 0 | ![](telpaysage--026-mercato-suivis.jpg) |
| telpaysage | Mercato > Observation | 32 % | 68 % | 0 / 1 / 0 | ![](telpaysage--027-mercato-observation.jpg) |
| telpaysage | Mercato > Dossiers | 23 % | 77 % | 0 / 1 / 0 | ![](telpaysage--028-mercato-dossiers.jpg) |
| telpaysage | Fins de contrat | 23 % | 77 % (tient) | 0 / 1 / 0 | ![](telpaysage--029-fins-de-contrat.jpg) |
| telpaysage | Finances & partenaires | 22 % | 78 % | 0 / 1 / 1 | ![](telpaysage--030-finances-partenaires.jpg) |
| telpaysage | Finances & partenaires > Billetterie | 22 % | 78 % | 0 / 1 / 1 | ![](telpaysage--031-finances-partenaires-billetterie.jpg) |
| telpaysage | Finances & partenaires > Partenaires | 22 % | 78 % | 0 / 1 / 1 | ![](telpaysage--032-finances-partenaires-partenaires.jpg) |
| telpaysage | Finances & partenaires > Comptabilité | 22 % | 78 % | 0 / 1 / 1 | ![](telpaysage--033-finances-partenaires-comptabilite.jpg) |
| telpaysage | Direction | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--034-direction.jpg) |
| telpaysage | Direction > Stade et revenus | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--035-direction-stade-et-revenus.jpg) |
| telpaysage | Direction > Supporteurs | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--036-direction-supporteurs.jpg) |
| telpaysage | Direction > Club | 26 % | 74 % | 0 / 1 / 1 | ![](telpaysage--037-direction-club.jpg) |
| telpaysage | Infrastructures | 14 % | 86 % | 0 / 1 / 0 | ![](telpaysage--038-infrastructures.jpg) |
| telpaysage | Vie du match | 29 % | 71 % | 0 / 1 / 0 | ![](telpaysage--039-vie-du-match.jpg) |
| telpaysage | Sélection | 23 % | 77 % (tient) | 0 / 1 / 0 | ![](telpaysage--040-selection.jpg) |
| telpaysage | Histoire du club | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](telpaysage--041-histoire-du-club.jpg) |
| telpaysage | Histoire du club > Records | 14 % | 86 % | 0 / 1 / 0 | ![](telpaysage--042-histoire-du-club-records.jpg) |
| telpaysage | Histoire du club > Légendes | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](telpaysage--043-histoire-du-club-legendes.jpg) |
| telpaysage | Histoire du club > Saisons | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](telpaysage--044-histoire-du-club-saisons.jpg) |
| telpaysage | Histoire du club > Cérémonies | 14 % | 86 % (tient) | 0 / 1 / 0 | ![](telpaysage--045-histoire-du-club-ceremonies.jpg) |
| telpaysage | Histoire du club > Entraîneur | 14 % | 86 % | 0 / 1 / 0 | ![](telpaysage--046-histoire-du-club-entraineur.jpg) |
| telpaysage | Carrière | 14 % | 86 % | 0 / 0 / 1 | ![](telpaysage--047-carriere.jpg) |
| telpaysage | Succès | 14 % | 86 % | 0 / 0 / 1 | ![](telpaysage--048-succes.jpg) |
| telpaysage | Zone grise | 14 % | 86 % | 0 / 0 / 1 | ![](telpaysage--049-zone-grise.jpg) |
| telpaysage | Réglages | 14 % | 86 % | 0 / 1 / 0 | ![](telpaysage--050-reglages.jpg) |
| telpaysage | Réglages > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 1 | ![](telpaysage--051-reglages-liste-deroulante.jpg) |
| telpaysage | Changer de club | 14 % | 86 % | 0 / 1 / 0 | ![](telpaysage--052-changer-de-club.jpg) |
| telpaysage | Boîte de réception > message | 45 % | 55 % (tient) | 0 / 1 / 0 | ![](telpaysage--053-boite-de-reception-message.jpg) |
| telpaysage | Centre de gestion | 36 % | 64 % | 0 / 2 / 1 | ![](telpaysage--054-centre-de-gestion.jpg) |
| telpaysage | Fiche club (autre club) | 16 % | 84 % | 0 / 0 / 1 | ![](telpaysage--055-fiche-club-autre-club.jpg) |
| telpaysage | Fiche entraînement | 16 % | 84 % | 0 / 1 / 1 | ![](telpaysage--056-fiche-entrainement.jpg) |
| telpaysage | Fiche entraînement > liste déroulante | 41 % | 59 % (tient) | 0 / 1 / 0 | ![](telpaysage--057-fiche-entrainement-liste-deroulante.jpg) |
| telpaysage | Négociation de transfert | 42 % | 58 % | 0 / 2 / 1 | ![](telpaysage--058-negociation-de-transfert.jpg) |
| telpaysage | Négociation de transfert > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--059-negociation-de-transfert-liste-deroulante.jpg) |
| telpaysage | Stage d'été | 25 % | 75 % | 0 / 0 / 1 | ![](telpaysage--060-stage-d-ete.jpg) |
| telpaysage | Stage d'été > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 1 | ![](telpaysage--061-stage-d-ete-liste-deroulante.jpg) |
| telpaysage | Crédits photos | 16 % | 84 % | 0 / 2 / 1 | ![](telpaysage--062-credits-photos.jpg) |
| telpaysage | Lancement > Accueil | 24 % | 76 % (tient) | 0 / 1 / 0 | ![](telpaysage--063-lancement-accueil.jpg) |
| telpaysage | Lancement > Nouvelle carrière | 34 % | 66 % | 0 / 0 / 1 | ![](telpaysage--064-lancement-nouvelle-carriere.jpg) |
| telpaysage | Lancement > Nouvelle carrière > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--065-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| telpaysage | Lancement > Défis | 34 % | 66 % | 0 / 0 / 1 | ![](telpaysage--066-lancement-defis.jpg) |
| telpaysage | Lancement > Défis > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--067-lancement-defis-liste-deroulante.jpg) |
| telpaysage | Lancement > Sauvegardes | 34 % | 66 % | 0 / 0 / 1 | ![](telpaysage--068-lancement-sauvegardes.jpg) |
| telpaysage | Lancement > Réglages | 34 % | 66 % | 0 / 1 / 0 | ![](telpaysage--069-lancement-reglages.jpg) |
| telpaysage | Lancement > Réglages > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 1 | ![](telpaysage--070-lancement-reglages-liste-deroulante.jpg) |
| telpaysage | Match en direct (pause) | - | - | 0 / 0 / 2 | ![](telpaysage--071-match-en-direct-pause.jpg) |
| telpaysage | Match > Consignes rapides | 24 % | 76 % | 0 / 1 / 0 | ![](telpaysage--072-match-consignes-rapides.jpg) |
| telpaysage | Match > Banc | 70 % | 30 % | 2 / 1 / 0 | ![](telpaysage--073-match-banc.jpg) |
| telpaysage | Match > Régie | 34 % | 66 % | 0 / 1 / 0 | ![](telpaysage--074-match-regie.jpg) |
| telpaysage | Match > Régie > liste déroulante | 80 % | 20 % (tient) | 0 / 0 / 1 | ![](telpaysage--075-match-regie-liste-deroulante.jpg) |
| telpaysage | Match > Fluidité | - | - | 0 / 0 / 1 | ![](telpaysage--076-match-fluidite.jpg) |
| telpaysage | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](telpaysage--077-match-termine-analyse.jpg) |
