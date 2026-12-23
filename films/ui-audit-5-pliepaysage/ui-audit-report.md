# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold plié paysage 2316×904 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 77 · constats : **2 graves, 79 majeurs, 29 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 11 · exceptions obsolètes : 4.

## Régressions (échec du contrôle)
- pliepaysage|Messages|chrome : 1 constat(s) hors baseline
- pliepaysage|Centre de formation|chrome : 1 constat(s) hors baseline
- pliepaysage|Centre de formation > Encadrement|tactile : 1 constat(s) hors baseline
- pliepaysage|Mercato|chrome : 1 constat(s) hors baseline
- pliepaysage|Mercato > Observation|chrome : 1 constat(s) hors baseline
- pliepaysage|Mercato > Observation|tactile : 1 constat(s) hors baseline
- pliepaysage|Direction > Stade et revenus|tactile : 1 constat(s) hors baseline
- pliepaysage|Direction > Supporteurs|tactile : 1 constat(s) hors baseline
- pliepaysage|Direction > Club|tactile : 1 constat(s) hors baseline
- pliepaysage|Boîte de réception > message|tactile : 1 constat(s) hors baseline
- pliepaysage|Match > Banc|contenu : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- pliepaysage|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Effectif|contenu : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Match en direct (pause)|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Sélection|chrome : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (2)
- [pliepaysage] Match > Banc · chrome : en-tête et barres fixes = 82 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Match > Banc · contenu : zone de contenu principale = 18 % de la hauteur (62 dp ; alerte < 50 %, règle ≥ 55 %)

### majeur (79)
- [pliepaysage] Crédits photos · anglais : 2 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria)
- [pliepaysage] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Centre de formation · chrome : en-tête et barres fixes = 44 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Centre de gestion · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Fiche entraînement > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Défis · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Nouvelle carrière · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Réglages · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Sauvegardes · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Match > Régie · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato > Observation · chrome : en-tête et barres fixes = 37 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Messages · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Négociation de transfert · chrome : en-tête et barres fixes = 48 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Vestiaire > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Accueil · tactile : 13 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Boîte de réception > message · tactile : 23 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Calendrier · tactile : 49 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Calendrier > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Mon club » 360×36, « Ligue 1 » 360×36, « Premier League » 360×36, « LaLiga » 360×36
- [pliepaysage] Calendrier > Préparation · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Carrière · tactile : 11 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Centre de formation · tactile : 19 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Centre de formation > Aperçu · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Centre de formation > Encadrement · tactile : 15 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Centre de formation > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous » 370×36, « U19 » 370×36, « Réserve » 370×36, « Professionnels » 370×36
- [pliepaysage] Centre de formation > Prêts · tactile : 15 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Centre de gestion · tactile : 10 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Accueil » 190×36, « Messages » 190×36, « Changer de club » 190×36
- [pliepaysage] Changer de club · tactile : 13 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Direction · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Direction > Club · tactile : 17 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Direction > Stade et revenus · tactile : 15 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Direction > Supporteurs · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Données · tactile : 22 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Effectif · tactile : 24 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Effectif > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous les postes » 370×36, « Gardien » 370×36, « Défenseur » 370×36, « Milieu » 370×36
- [pliepaysage] Équipes · tactile : 17 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Fiche entraînement · tactile : 6 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #individual-411418.unity-base-field.unity-base-field--no-label 85×37, #individual-384005.unity-base-field.unity-base-field--no-label 85×37, #individual-421851.unity-base-field.unity-base-field--no-label 85×37
- [pliepaysage] Fiche entraînement > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Aucun » 360×36, « Finition » 360×36, « Passes » 360×36, « Défense » 360×36
- [pliepaysage] Finances & partenaires · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Finances & partenaires > Billetterie · tactile : 17 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Finances & partenaires > Comptabilité · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Finances & partenaires > Partenaires · tactile : 23 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Fins de contrat · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club > Cérémonies · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club > Entraîneur · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club > Légendes · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club > Records · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Histoire du club > Saisons · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Infrastructures · tactile : 12 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Lancement > Défis > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 370×36, « Partie 2 · vide » 370×36, « Partie 3 · vide » 370×36, « Partie 4 · vide » 370×36
- [pliepaysage] Lancement > Nouvelle carrière > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 370×36, « Partie 2 · vide » 370×36, « Partie 3 · vide » 370×36, « Partie 4 · vide » 370×36
- [pliepaysage] Lancement > Réglages · tactile : 6 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #settings-render-profile.unity-base-field.unity-base-popup-field 827×37, #settings-perf-overlay.unity-base-field.unity-toggle 831×34, #settings-weather-effects.unity-base-field.unity-toggle 831×33
- [pliepaysage] Match (avant-match) · tactile : 18 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Match > Banc · tactile : 15 cible(s) < 48 dp (réels), ex. « Fermer » 59×33, « de Lange / 100 % » 59×34, « Emerson / 100 % » 59×34, « Aguerd / 100 % » 59×34
- [pliepaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 59×34, « Composition et rôles » 241×34, « Mesuré » 69×35, « Normal » 69×35
- [pliepaysage] Match > Régie · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #match-camera-choice.unity-base-field.unity-base-popup-field 508×36, « Éloigner » 64×30, « Rapprocher » 82×30
- [pliepaysage] Match terminé (analyse) · tactile : 13 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 106×33, « ×1 » 34×33, « Noms : ballon » 88×33, « Passer » 55×33
- [pliepaysage] Mercato · tactile : 28 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Mercato > Dossiers · tactile : 15 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Mercato > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Valeur » 360×36, « Salaire » 360×36, « Âge » 360×36, « Nom » 360×36
- [pliepaysage] Mercato > Observation · tactile : 19 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Mercato > Suivis · tactile : 15 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Messages · tactile : 27 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Négociation de transfert > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Titulaire indiscutable » 370×36, « Titulaire » 370×36, « Remplaçant » 370×36, « Super sub » 370×36
- [pliepaysage] Presse · tactile : 10 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Réglages · tactile : 16 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Réseaux · tactile : 10 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Santé · tactile : 10 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Sélection · tactile : 21 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Staff & délégation · tactile : 19 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Statistiques · tactile : 11 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Succès · tactile : 10 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Vestiaire · tactile : 24 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Vestiaire > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Technique » 360×36, « Physique » 360×36, « Tactique » 360×36, « Coups arrêtés » 360×36
- [pliepaysage] Vie du match · tactile : 14 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Zone grise · tactile : 12 cible(s) < 48 dp (réels), ex. #manager-nav-Club.unity-text-element.unity-button 50×46, #manager-nav-Messages.unity-text-element.unity-button 50×45, #manager-nav-Effectif.unity-text-element.unity-button 50×46, #manager-nav-Tactique.unity-text-element.unity-button 50×46
- [pliepaysage] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »

### mineur (29)
- [pliepaysage] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 59×30
- [pliepaysage] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Sources et finances publiées » 513×30
- [pliepaysage] Lancement > Accueil · tactile : 5 cible(s) < 48 dp (réels), ex. « Reprendre la carrière  → » 386×33, #launch-new.unity-text-element.unity-button 407×37, #launch-challenges.unity-text-element.unity-button 407×37, #launch-saves.unity-text-element.unity-button 407×37
- [pliepaysage] Lancement > Défis · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #launch-slot.unity-base-field.unity-base-popup-field 827×37, #launch-challenge-league.unity-base-field.unity-base-popup-field 827×37, « Quitter » 57×30
- [pliepaysage] Lancement > Nouvelle carrière · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #launch-slot.unity-base-field.unity-base-popup-field 805×37, #launch-reveal-attributes.unity-base-field.unity-toggle 805×34, « Quitter » 57×30
- [pliepaysage] Lancement > Réglages > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Auto · s'adapte à l'appareil » 370×36, « Performance · 30 images/s » 370×36, « Équilibré · 60 images/s » 370×37, « Qualité · 60 images/s » 370×36
- [pliepaysage] Lancement > Sauvegardes · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, « Charger » 56×34, « Nouvelle carrière ici » 112×34, « Quitter » 57×30
- [pliepaysage] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Copier le diagnostic » 123×30, « Reprendre » 88×30
- [pliepaysage] Match > Régie > liste déroulante · tactile : 3 cible(s) < 48 dp (réels), ex. « Vue TV » 370×36, « Vue tactique » 370×37, « Annuler » 370×36
- [pliepaysage] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 59×30
- [pliepaysage] Négociation de transfert · tactile : 5 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « 1 · Club » 164×34, « 2 · Joueur » 165×34, « 3 · Récapitulatif » 164×34
- [pliepaysage] Réglages > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Auto · s'adapte à l'appareil » 370×36, « Performance · 30 images/s » 370×36, « Équilibré · 60 images/s » 370×37, « Qualité · 60 images/s » 370×36
- [pliepaysage] Staff & délégation > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Tous » 370×36, « Libres » 370×36, « Sous contrat » 370×37, « Réels » 370×36
- [pliepaysage] Stage d'été · tactile : 4 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #calendar-camp-kind.unity-base-field.unity-base-popup-field 481×36, #calendar-camp-date.unity-base-field.unity-base-popup-field 481×37, « Réserver le stage » 495×30
- [pliepaysage] Stage d'été > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Centre du club » 370×36, « Altitude » 370×36, « Tournée » 370×36, « Annuler » 370×36
- [pliepaysage] Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 9e »
- [pliepaysage] Centre de formation > Aperçu · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Arrivée prévue »
- [pliepaysage] Centre de formation > Encadrement · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Encadrement », « Délégation »
- [pliepaysage] Centre de formation > Prêts · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Un prêt se prépare depuis un jeune inté… »
- [pliepaysage] Direction > Club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [pliepaysage] Fiche entraînement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Tochukwu Nnadi · 22 ans · progression t… »
- [pliepaysage] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Encaissé / décaissé », « Partenariat (2) », « Marge salariale / mois »
- [pliepaysage] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Toucher pour saisir »
- [pliepaysage] Finances & partenaires > Comptabilité · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Décaissé », « 30 derniers jours »
- [pliepaysage] Finances & partenaires > Partenaires · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 1 005 246 € »
- [pliepaysage] Histoire du club > Records · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Meilleur buteur »
- [pliepaysage] Lancement > Nouvelle carrière · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Nouvelle carrière »
- [pliepaysage] Match terminé (analyse) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Marseille »
- [pliepaysage] Négociation de transfert · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 0 € »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| pliepaysage | Accueil | 17 % | 83 % | 0 / 1 / 1 | ![](pliepaysage--001-accueil.jpg) |
| pliepaysage | Messages | 36 % | 64 % | 0 / 2 / 0 | ![](pliepaysage--002-messages.jpg) |
| pliepaysage | Calendrier | 25 % | 75 % | 0 / 1 / 0 | ![](pliepaysage--003-calendrier.jpg) |
| pliepaysage | Calendrier > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--004-calendrier-liste-deroulante.jpg) |
| pliepaysage | Calendrier > Préparation | 25 % | 75 % | 0 / 1 / 0 | ![](pliepaysage--005-calendrier-preparation.jpg) |
| pliepaysage | Match (avant-match) | 28 % | 72 % | 0 / 1 / 0 | ![](pliepaysage--006-match-avant-match.jpg) |
| pliepaysage | Presse | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--007-presse.jpg) |
| pliepaysage | Réseaux | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--008-reseaux.jpg) |
| pliepaysage | Effectif | 31 % | 69 % | 0 / 1 / 0 | ![](pliepaysage--009-effectif.jpg) |
| pliepaysage | Effectif > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--010-effectif-liste-deroulante.jpg) |
| pliepaysage | Vestiaire | 25 % | 75 % | 0 / 1 / 0 | ![](pliepaysage--011-vestiaire.jpg) |
| pliepaysage | Vestiaire > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--012-vestiaire-liste-deroulante.jpg) |
| pliepaysage | Staff & délégation | 25 % | 75 % | 0 / 1 / 0 | ![](pliepaysage--013-staff-delegation.jpg) |
| pliepaysage | Staff & délégation > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 1 | ![](pliepaysage--014-staff-delegation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation | 44 % | 56 % | 0 / 2 / 0 | ![](pliepaysage--015-centre-de-formation.jpg) |
| pliepaysage | Centre de formation > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--016-centre-de-formation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation > Aperçu | 26 % | 74 % | 0 / 1 / 1 | ![](pliepaysage--017-centre-de-formation-apercu.jpg) |
| pliepaysage | Centre de formation > Prêts | - | - | 0 / 1 / 1 | ![](pliepaysage--018-centre-de-formation-prets.jpg) |
| pliepaysage | Centre de formation > Encadrement | 26 % | 74 % | 0 / 1 / 1 | ![](pliepaysage--019-centre-de-formation-encadrement.jpg) |
| pliepaysage | Santé | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--020-sante.jpg) |
| pliepaysage | Équipes | 33 % | 67 % | 0 / 1 / 0 | ![](pliepaysage--021-equipes.jpg) |
| pliepaysage | Statistiques | 32 % | 68 % | 0 / 1 / 0 | ![](pliepaysage--022-statistiques.jpg) |
| pliepaysage | Données | 36 % | 64 % (tient) | 0 / 1 / 0 | ![](pliepaysage--023-donnees.jpg) |
| pliepaysage | Mercato | 35 % | 65 % | 0 / 2 / 0 | ![](pliepaysage--024-mercato.jpg) |
| pliepaysage | Mercato > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--025-mercato-liste-deroulante.jpg) |
| pliepaysage | Mercato > Suivis | 26 % | 74 % (tient) | 0 / 1 / 0 | ![](pliepaysage--026-mercato-suivis.jpg) |
| pliepaysage | Mercato > Observation | 37 % | 63 % | 0 / 2 / 0 | ![](pliepaysage--027-mercato-observation.jpg) |
| pliepaysage | Mercato > Dossiers | 26 % | 74 % | 0 / 1 / 0 | ![](pliepaysage--028-mercato-dossiers.jpg) |
| pliepaysage | Fins de contrat | 25 % | 75 % (tient) | 0 / 1 / 0 | ![](pliepaysage--029-fins-de-contrat.jpg) |
| pliepaysage | Finances & partenaires | 25 % | 75 % | 0 / 1 / 1 | ![](pliepaysage--030-finances-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Billetterie | 25 % | 75 % | 0 / 1 / 1 | ![](pliepaysage--031-finances-partenaires-billetterie.jpg) |
| pliepaysage | Finances & partenaires > Partenaires | 25 % | 75 % | 0 / 1 / 1 | ![](pliepaysage--032-finances-partenaires-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Comptabilité | 25 % | 75 % | 0 / 1 / 1 | ![](pliepaysage--033-finances-partenaires-comptabilite.jpg) |
| pliepaysage | Direction | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--034-direction.jpg) |
| pliepaysage | Direction > Stade et revenus | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--035-direction-stade-et-revenus.jpg) |
| pliepaysage | Direction > Supporteurs | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--036-direction-supporteurs.jpg) |
| pliepaysage | Direction > Club | 30 % | 70 % | 0 / 1 / 1 | ![](pliepaysage--037-direction-club.jpg) |
| pliepaysage | Infrastructures | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--038-infrastructures.jpg) |
| pliepaysage | Vie du match | 32 % | 68 % | 0 / 1 / 0 | ![](pliepaysage--039-vie-du-match.jpg) |
| pliepaysage | Sélection | 26 % | 74 % (tient) | 0 / 1 / 0 | ![](pliepaysage--040-selection.jpg) |
| pliepaysage | Histoire du club | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--041-histoire-du-club.jpg) |
| pliepaysage | Histoire du club > Records | 15 % | 85 % | 0 / 1 / 1 | ![](pliepaysage--042-histoire-du-club-records.jpg) |
| pliepaysage | Histoire du club > Légendes | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--043-histoire-du-club-legendes.jpg) |
| pliepaysage | Histoire du club > Saisons | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--044-histoire-du-club-saisons.jpg) |
| pliepaysage | Histoire du club > Cérémonies | 15 % | 85 % (tient) | 0 / 1 / 0 | ![](pliepaysage--045-histoire-du-club-ceremonies.jpg) |
| pliepaysage | Histoire du club > Entraîneur | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--046-histoire-du-club-entraineur.jpg) |
| pliepaysage | Carrière | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--047-carriere.jpg) |
| pliepaysage | Succès | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--048-succes.jpg) |
| pliepaysage | Zone grise | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--049-zone-grise.jpg) |
| pliepaysage | Réglages | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--050-reglages.jpg) |
| pliepaysage | Réglages > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 1 | ![](pliepaysage--051-reglages-liste-deroulante.jpg) |
| pliepaysage | Changer de club | 15 % | 85 % | 0 / 1 / 0 | ![](pliepaysage--052-changer-de-club.jpg) |
| pliepaysage | Boîte de réception > message | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](pliepaysage--053-boite-de-reception-message.jpg) |
| pliepaysage | Centre de gestion | 42 % | 58 % | 0 / 2 / 0 | ![](pliepaysage--054-centre-de-gestion.jpg) |
| pliepaysage | Fiche club (autre club) | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--055-fiche-club-autre-club.jpg) |
| pliepaysage | Fiche entraînement | 19 % | 81 % | 0 / 1 / 1 | ![](pliepaysage--056-fiche-entrainement.jpg) |
| pliepaysage | Fiche entraînement > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--057-fiche-entrainement-liste-deroulante.jpg) |
| pliepaysage | Négociation de transfert | 48 % | 52 % | 0 / 1 / 2 | ![](pliepaysage--058-negociation-de-transfert.jpg) |
| pliepaysage | Négociation de transfert > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--059-negociation-de-transfert-liste-deroulante.jpg) |
| pliepaysage | Stage d'été | 29 % | 71 % | 0 / 0 / 1 | ![](pliepaysage--060-stage-d-ete.jpg) |
| pliepaysage | Stage d'été > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 1 | ![](pliepaysage--061-stage-d-ete-liste-deroulante.jpg) |
| pliepaysage | Crédits photos | 19 % | 81 % | 0 / 2 / 1 | ![](pliepaysage--062-credits-photos.jpg) |
| pliepaysage | Lancement > Accueil | 27 % | 73 % | 0 / 0 / 1 | ![](pliepaysage--063-lancement-accueil.jpg) |
| pliepaysage | Lancement > Nouvelle carrière | 39 % | 61 % | 0 / 1 / 2 | ![](pliepaysage--064-lancement-nouvelle-carriere.jpg) |
| pliepaysage | Lancement > Nouvelle carrière > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--065-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| pliepaysage | Lancement > Défis | 39 % | 61 % | 0 / 1 / 1 | ![](pliepaysage--066-lancement-defis.jpg) |
| pliepaysage | Lancement > Défis > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--067-lancement-defis-liste-deroulante.jpg) |
| pliepaysage | Lancement > Sauvegardes | 39 % | 61 % | 0 / 1 / 1 | ![](pliepaysage--068-lancement-sauvegardes.jpg) |
| pliepaysage | Lancement > Réglages | 39 % | 61 % | 0 / 2 / 0 | ![](pliepaysage--069-lancement-reglages.jpg) |
| pliepaysage | Lancement > Réglages > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 1 | ![](pliepaysage--070-lancement-reglages-liste-deroulante.jpg) |
| pliepaysage | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](pliepaysage--071-match-en-direct-pause.jpg) |
| pliepaysage | Match > Consignes rapides | 28 % | 72 % | 0 / 1 / 0 | ![](pliepaysage--072-match-consignes-rapides.jpg) |
| pliepaysage | Match > Banc | 82 % | 18 % | 2 / 1 / 0 | ![](pliepaysage--073-match-banc.jpg) |
| pliepaysage | Match > Régie | 40 % | 60 % | 0 / 2 / 0 | ![](pliepaysage--074-match-regie.jpg) |
| pliepaysage | Match > Régie > liste déroulante | 77 % | 23 % (tient) | 0 / 0 / 1 | ![](pliepaysage--075-match-regie-liste-deroulante.jpg) |
| pliepaysage | Match > Fluidité | - | - | 0 / 0 / 1 | ![](pliepaysage--076-match-fluidite.jpg) |
| pliepaysage | Match terminé (analyse) | - | - | 0 / 1 / 1 | ![](pliepaysage--077-match-termine-analyse.jpg) |
