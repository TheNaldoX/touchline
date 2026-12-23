# Audit d'ergonomie Touchline, tailles réelles

Formats : Fold plié paysage 2316×904 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 79 · constats : **0 graves, 64 majeurs, 49 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 13 · exceptions obsolètes : 23.

## Régressions (échec du contrôle)
- pliepaysage|Messages|chrome : 1 constat(s) hors baseline
- pliepaysage|Centre de formation|chrome : 1 constat(s) hors baseline
- pliepaysage|Équipes|chrome : 1 constat(s) hors baseline
- pliepaysage|Statistiques|chrome : 1 constat(s) hors baseline
- pliepaysage|Mercato|chrome : 1 constat(s) hors baseline
- pliepaysage|Mercato > Observation|chrome : 1 constat(s) hors baseline
- pliepaysage|Mercato > Observation|tactile : 1 constat(s) hors baseline
- pliepaysage|Direction > Club|tactile : 1 constat(s) hors baseline
- pliepaysage|Vie du match|chrome : 1 constat(s) hors baseline
- pliepaysage|Histoire du club > Records|chrome : 1 constat(s) hors baseline
- pliepaysage|Histoire du club > Records|tronque : 1 constat(s) hors baseline
- pliepaysage|Histoire du club > Entraîneur|chrome : 1 constat(s) hors baseline
- pliepaysage|Boîte de réception > message|tactile : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- pliepaysage|Accueil|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Carrière|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Centre de formation > Prêts|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Changer de club|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Direction|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Effectif|contenu : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Finances & partenaires > Billetterie|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Finances & partenaires > Comptabilité|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Finances & partenaires|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Fins de contrat|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Infrastructures|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Match > Banc|chrome : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Match en direct (pause)|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Mercato > Dossiers|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Mercato > Suivis|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Presse|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Réseaux|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Santé|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Statistiques|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Succès|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Sélection|chrome : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Vie du match|tactile : 0 < 1 (retirer ou baisser l'exception)
- pliepaysage|Zone grise|tactile : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (64)
- [pliepaysage] Crédits photos · anglais : 2 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria)
- [pliepaysage] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Centre de formation · chrome : en-tête et barres fixes = 48 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Centre de gestion · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Effectif · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Équipes · chrome : en-tête et barres fixes = 37 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Fiche entraînement > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Histoire du club > Entraîneur · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Histoire du club > Records · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Défis · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Nouvelle carrière · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Réglages · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Lancement > Sauvegardes · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Match > Régie · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato · chrome : en-tête et barres fixes = 39 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Mercato > Observation · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Messages · chrome : en-tête et barres fixes = 40 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Négociation de transfert · chrome : en-tête et barres fixes = 48 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Statistiques · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Vestiaire > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Vie du match · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [pliepaysage] Boîte de réception > message · tactile : 13 cible(s) < 48 dp (réels), ex. « Tout marquer comme lu » 139×34, « Contacter un joueur » 119×34, « Tous » 156×33, « À traiter » 156×33
- [pliepaysage] Calendrier · tactile : 39 cible(s) < 48 dp (réels), ex. « Rencontres » 79×33, « Préparation » 80×33, « Organiser un stage » 101×34, « Proposer un amical » 102×34
- [pliepaysage] Calendrier > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Mon club » 360×36, « Ligue 1 » 360×36, « Premier League » 360×36, « LaLiga » 360×36
- [pliepaysage] Calendrier > Préparation · tactile : 6 cible(s) < 48 dp (réels), ex. « Rencontres » 79×33, « Préparation » 80×33, « Organiser un stage » 101×34, « Proposer un amical » 102×34
- [pliepaysage] Centre de formation · tactile : 9 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [pliepaysage] Centre de formation > Aperçu · tactile : 6 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [pliepaysage] Centre de formation > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous » 370×36, « U19 » 370×36, « Réserve » 370×36, « Professionnels » 370×36
- [pliepaysage] Centre de gestion · tactile : 10 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Accueil » 190×36, « Messages » 190×36, « Changer de club » 190×36
- [pliepaysage] Direction > Club · tactile : 7 cible(s) < 48 dp (réels), ex. « Conseil » 59×33, « Stade et revenus » 107×33, « Supporteurs » 85×33, « Club » 44×33
- [pliepaysage] Données · tactile : 12 cible(s) < 48 dp (réels), ex. « Équipe » 100×34, « Joueur » 99×34, « Santé » 100×34, « Adversaire » 100×34
- [pliepaysage] Effectif · tactile : 14 cible(s) < 48 dp (réels), ex. « Comparer » 62×34, « Préparer le onze » 90×34, #squad-position.unity-base-field.unity-base-field--no-label 117×34, #squad-group.unity-base-field.unity-base-field--no-label 117×34
- [pliepaysage] Effectif > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous les postes » 370×36, « Gardien » 370×36, « Défenseur » 370×36, « Milieu » 370×36
- [pliepaysage] Équipes · tactile : 7 cible(s) < 48 dp (réels), ex. « Première » 60×34, « Réserve U21 » 78×34, « U19 » 34×34, « ☆ » 33×33
- [pliepaysage] Fiche entraînement · tactile : 6 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #individual-411418.unity-base-field.unity-base-field--no-label 85×37, #individual-384005.unity-base-field.unity-base-field--no-label 85×37, #individual-421851.unity-base-field.unity-base-field--no-label 85×37
- [pliepaysage] Fiche entraînement > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Aucun » 360×36, « Finition » 360×36, « Passes » 360×36, « Défense » 360×36
- [pliepaysage] Finances & partenaires > Partenaires · tactile : 13 cible(s) < 48 dp (réels), ex. « Budget » 57×33, « Billetterie » 69×33, « Partenaires » 79×33, « Comptabilité » 86×33
- [pliepaysage] Histoire du club · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Histoire du club > Cérémonies · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Histoire du club > Entraîneur · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Histoire du club > Légendes · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Histoire du club > Records · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Histoire du club > Saisons · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 132×34, « Records » 125×34, « Légendes » 134×34, « Saisons » 124×34
- [pliepaysage] Lancement > Défis > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 370×36, « Partie 2 · vide » 370×36, « Partie 3 · vide » 370×36, « Partie 4 · vide » 370×36
- [pliepaysage] Lancement > Nouvelle carrière > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 370×36, « Partie 2 · vide » 370×36, « Partie 3 · vide » 370×36, « Partie 4 · vide » 370×36
- [pliepaysage] Lancement > Réglages · tactile : 7 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #.unity-base-field.unity-base-field--no-label 837×34, #.unity-base-field.unity-base-popup-field 806×33, #.unity-base-field.unity-toggle 817×34
- [pliepaysage] Match (avant-match) · tactile : 8 cible(s) < 48 dp (réels), ex. « Rassurer » 106×34, « Encourager » 107×34, « Exiger plus » 106×34, « Féliciter » 106×33
- [pliepaysage] Match > Banc · tactile : 18 cible(s) < 48 dp (réels), ex. « Fermer » 59×33, « de Lange / 100 % » 45×33, « Emerson / 100 % » 45×33, « Aguerd / 100 % » 45×33
- [pliepaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 59×34, « Composition et rôles » 241×34, « Mesuré » 69×35, « Normal » 69×35
- [pliepaysage] Match > Régie · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #match-camera-choice.unity-base-field.unity-base-popup-field 508×36, « Éloigner » 64×30, « Rapprocher » 82×30
- [pliepaysage] Match terminé (analyse) · tactile : 13 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 106×33, « ×1 » 34×33, « Noms : ballon » 88×33, « Passer » 55×33
- [pliepaysage] Mercato · tactile : 18 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [pliepaysage] Mercato > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Valeur » 360×36, « Salaire » 360×36, « Âge » 360×36, « Nom » 360×36
- [pliepaysage] Mercato > Observation · tactile : 9 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [pliepaysage] Messages · tactile : 17 cible(s) < 48 dp (réels), ex. « Tout marquer comme lu » 139×34, « Contacter un joueur » 119×34, « Tous » 156×33, « À traiter » 156×33
- [pliepaysage] Négociation de transfert > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Titulaire indiscutable » 370×36, « Titulaire » 370×36, « Remplaçant » 370×36, « Super sub » 370×36
- [pliepaysage] Réglages · tactile : 8 cible(s) < 48 dp (réels), ex. #.unity-base-field.unity-base-field--no-label 787×34, #.unity-base-field.unity-base-popup-field 756×33, #.unity-base-field.unity-toggle 766×33, #.unity-base-field.unity-base-field--no-label 787×34
- [pliepaysage] Sélection · tactile : 11 cible(s) < 48 dp (réels), ex. « Poste » 120×34, « Liste » 119×34, « Calendrier » 140×34, « Classements » 152×34
- [pliepaysage] Staff & délégation · tactile : 9 cible(s) < 48 dp (réels), ex. « Postes » 266×34, « Délégation » 265×34, « Suivi » 266×34, « Contrat / agent » 91×33
- [pliepaysage] Vestiaire · tactile : 14 cible(s) < 48 dp (réels), ex. « Bureau » 133×34, « Entraînement » 133×34, « Humeur » 133×34, « Groupe » 133×34
- [pliepaysage] Vestiaire > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Technique » 360×36, « Physique » 360×36, « Tactique » 360×36, « Coups arrêtés » 360×36
- [pliepaysage] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [pliepaysage] Histoire du club > Records · tronque : 6 texte(s) tronqué(s) ou coupé(s), ex. « Aucun », « Aucun », « Aucune », « Meilleur buteur »

### mineur (49)
- [pliepaysage] Accueil · tactile : 4 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 158×30, « Préparer le match » 95×30, « Préparer la tactique » 102×30, « Rapport sur l’adversaire » 366×30
- [pliepaysage] Carrière · tactile : 3 cible(s) < 48 dp (réels), ex. « Poste » 251×34, « Vie du club » 280×34, « Archives » 267×34
- [pliepaysage] Carrière > Archives · tactile : 4 cible(s) < 48 dp (réels), ex. « Poste » 251×34, « Vie du club » 280×34, « Archives » 267×34, « Partager le bilan de saison (image) » 781×33
- [pliepaysage] Carrière > Vie du club · tactile : 5 cible(s) < 48 dp (réels), ex. « Poste » 251×34, « Vie du club » 280×34, « Archives » 267×34, « 15 juin · Objectifs de la saison » 766×33
- [pliepaysage] Centre de formation > Encadrement · tactile : 5 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [pliepaysage] Centre de formation > Prêts · tactile : 5 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [pliepaysage] Changer de club · tactile : 5 cible(s) < 48 dp (réels), ex. « Préparer le onze » 370×34, « Préparer une rencontre » 405×34, #new-career-reveal-attributes.unity-base-field.unity-toggle 781×33, « Choisir » 57×34
- [pliepaysage] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 59×30
- [pliepaysage] Direction · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 59×33, « Stade et revenus » 107×33, « Supporteurs » 85×33, « Club » 44×33
- [pliepaysage] Direction > Stade et revenus · tactile : 5 cible(s) < 48 dp (réels), ex. « Conseil » 59×33, « Stade et revenus » 107×33, « Supporteurs » 85×33, « Club » 44×33
- [pliepaysage] Direction > Supporteurs · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 59×33, « Stade et revenus » 107×33, « Supporteurs » 85×33, « Club » 44×33
- [pliepaysage] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Sources et finances publiées » 513×30
- [pliepaysage] Finances & partenaires · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 57×33, « Billetterie » 69×33, « Partenaires » 79×33, « Comptabilité » 86×33
- [pliepaysage] Finances & partenaires > Billetterie · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 57×33, « Billetterie » 69×33, « Partenaires » 79×33, « Comptabilité » 86×33
- [pliepaysage] Finances & partenaires > Comptabilité · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 57×33, « Billetterie » 69×33, « Partenaires » 79×33, « Comptabilité » 86×33
- [pliepaysage] Fins de contrat · tactile : 4 cible(s) < 48 dp (réels), ex. « Mes joueurs » 210×34, « À approcher » 197×34, « Libres » 167×34, « Reconversions » 210×34
- [pliepaysage] Infrastructures · tactile : 2 cible(s) < 48 dp (réels), ex. « Demander au propriétaire » 362×30, « Demander au propriétaire » 363×30
- [pliepaysage] Lancement > Accueil · tactile : 5 cible(s) < 48 dp (réels), ex. « Reprendre la carrière  → » 386×33, #launch-new.unity-text-element.unity-button 407×34, #launch-challenges.unity-text-element.unity-button 407×33, #launch-saves.unity-text-element.unity-button 407×34
- [pliepaysage] Lancement > Défis · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #launch-slot.unity-base-field.unity-base-popup-field 827×33, #launch-challenge-league.unity-base-field.unity-base-popup-field 827×34, « Quitter » 57×33
- [pliepaysage] Lancement > Nouvelle carrière · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, #launch-slot.unity-base-field.unity-base-popup-field 805×34, #launch-reveal-attributes.unity-base-field.unity-toggle 805×34, « Quitter » 57×33
- [pliepaysage] Lancement > Réglages > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Compacte » 370×36, « Standard » 370×36, « Grande » 370×36, « Annuler » 370×36
- [pliepaysage] Lancement > Sauvegardes · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 108×33, « Charger » 56×33, « Nouvelle carrière ici » 112×33, « Quitter » 57×33
- [pliepaysage] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « Copier le diagnostic » 123×30, « Reprendre » 88×30
- [pliepaysage] Match > Régie > liste déroulante · tactile : 3 cible(s) < 48 dp (réels), ex. « Vue TV » 370×36, « Vue tactique » 370×37, « Annuler » 370×36
- [pliepaysage] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 59×30
- [pliepaysage] Mercato > Dossiers · tactile : 5 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [pliepaysage] Mercato > Suivis · tactile : 5 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [pliepaysage] Négociation de transfert · tactile : 5 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, « 1 · Club » 164×34, « 2 · Joueur » 165×34, « 3 · Récapitulatif » 164×34
- [pliepaysage] Réglages > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Compacte » 370×36, « Standard » 370×36, « Grande » 370×36, « Annuler » 370×36
- [pliepaysage] Staff & délégation > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Tous » 370×36, « Libres » 370×36, « Sous contrat » 370×37, « Réels » 370×36
- [pliepaysage] Stage d'été · tactile : 4 cible(s) < 48 dp (réels), ex. « Fermer » 59×30, #calendar-camp-kind.unity-base-field.unity-base-popup-field 481×36, #calendar-camp-date.unity-base-field.unity-base-popup-field 481×37, « Réserver le stage » 495×30
- [pliepaysage] Stage d'été > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Centre du club » 370×36, « Altitude » 370×36, « Tournée » 370×36, « Annuler » 370×36
- [pliepaysage] Statistiques · tactile : 1 cible(s) < 48 dp (réels), ex. « 2026–2027 » 793×34
- [pliepaysage] Vie du match · tactile : 4 cible(s) < 48 dp (réels), ex. « Adversaire » 79×30, « Inscriptions » 82×30, « Clôture » 60×30, « Médias » 60×30
- [pliepaysage] Zone grise · tactile : 2 cible(s) < 48 dp (réels), ex. « Financer un contrôle indépendant · 8 43… » 756×34, #.unity-base-field.unity-toggle 781×33
- [pliepaysage] Accueil · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 9e »
- [pliepaysage] Centre de formation > Aperçu · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Arrivée prévue »
- [pliepaysage] Centre de formation > Encadrement · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Encadrement », « Délégation »
- [pliepaysage] Centre de formation > Prêts · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Un prêt se prépare depuis un jeune inté… »
- [pliepaysage] Direction > Club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Légendes »
- [pliepaysage] Fiche entraînement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Tochukwu Nnadi · 22 ans · progression t… »
- [pliepaysage] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Encaissé / décaissé », « Partenariat (2) », « Marge salariale / mois »
- [pliepaysage] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Toucher pour saisir »
- [pliepaysage] Finances & partenaires > Comptabilité · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Décaissé », « 30 derniers jours »
- [pliepaysage] Lancement > Nouvelle carrière · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Nouvelle carrière »
- [pliepaysage] Match terminé (analyse) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Marseille »
- [pliepaysage] Négociation de transfert · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 0 € »
- [pliepaysage] Réglages · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Affichage », « Match », « Son »
- [pliepaysage] Succès · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 5 », « 0 / 10 », « 0 / 200 »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| pliepaysage | Accueil | 21 % | 79 % | 0 / 0 / 2 | ![](pliepaysage--001-accueil.jpg) |
| pliepaysage | Messages | 40 % | 60 % | 0 / 2 / 0 | ![](pliepaysage--002-messages.jpg) |
| pliepaysage | Calendrier | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--003-calendrier.jpg) |
| pliepaysage | Calendrier > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--004-calendrier-liste-deroulante.jpg) |
| pliepaysage | Calendrier > Préparation | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--005-calendrier-preparation.jpg) |
| pliepaysage | Match (avant-match) | 32 % | 68 % | 0 / 1 / 0 | ![](pliepaysage--006-match-avant-match.jpg) |
| pliepaysage | Presse | 19 % | 81 % | 0 / 0 / 0 | ![](pliepaysage--007-presse.jpg) |
| pliepaysage | Réseaux | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--008-reseaux.jpg) |
| pliepaysage | Effectif | 35 % | 65 % | 0 / 2 / 0 | ![](pliepaysage--009-effectif.jpg) |
| pliepaysage | Effectif > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--010-effectif-liste-deroulante.jpg) |
| pliepaysage | Vestiaire | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--011-vestiaire.jpg) |
| pliepaysage | Vestiaire > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--012-vestiaire-liste-deroulante.jpg) |
| pliepaysage | Staff & délégation | 30 % | 70 % | 0 / 1 / 0 | ![](pliepaysage--013-staff-delegation.jpg) |
| pliepaysage | Staff & délégation > liste déroulante | 55 % | 45 % (tient) | 0 / 0 / 1 | ![](pliepaysage--014-staff-delegation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation | 48 % | 52 % | 0 / 2 / 0 | ![](pliepaysage--015-centre-de-formation.jpg) |
| pliepaysage | Centre de formation > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--016-centre-de-formation-liste-deroulante.jpg) |
| pliepaysage | Centre de formation > Aperçu | 30 % | 70 % | 0 / 1 / 1 | ![](pliepaysage--017-centre-de-formation-apercu.jpg) |
| pliepaysage | Centre de formation > Prêts | - | - | 0 / 0 / 2 | ![](pliepaysage--018-centre-de-formation-prets.jpg) |
| pliepaysage | Centre de formation > Encadrement | 30 % | 70 % | 0 / 0 / 2 | ![](pliepaysage--019-centre-de-formation-encadrement.jpg) |
| pliepaysage | Santé | 19 % | 81 % (tient) | 0 / 0 / 0 | ![](pliepaysage--020-sante.jpg) |
| pliepaysage | Équipes | 37 % | 63 % | 0 / 2 / 0 | ![](pliepaysage--021-equipes.jpg) |
| pliepaysage | Statistiques | 36 % | 64 % | 0 / 1 / 1 | ![](pliepaysage--022-statistiques.jpg) |
| pliepaysage | Données | 40 % | 60 % (tient) | 0 / 1 / 0 | ![](pliepaysage--023-donnees.jpg) |
| pliepaysage | Mercato | 39 % | 61 % | 0 / 2 / 0 | ![](pliepaysage--024-mercato.jpg) |
| pliepaysage | Mercato > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--025-mercato-liste-deroulante.jpg) |
| pliepaysage | Mercato > Suivis | 30 % | 70 % (tient) | 0 / 0 / 1 | ![](pliepaysage--026-mercato-suivis.jpg) |
| pliepaysage | Mercato > Observation | 40 % | 60 % | 0 / 2 / 0 | ![](pliepaysage--027-mercato-observation.jpg) |
| pliepaysage | Mercato > Dossiers | 30 % | 70 % | 0 / 0 / 1 | ![](pliepaysage--028-mercato-dossiers.jpg) |
| pliepaysage | Fins de contrat | 30 % | 70 % (tient) | 0 / 0 / 1 | ![](pliepaysage--029-fins-de-contrat.jpg) |
| pliepaysage | Finances & partenaires | 29 % | 71 % | 0 / 0 / 2 | ![](pliepaysage--030-finances-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Billetterie | 29 % | 71 % | 0 / 0 / 2 | ![](pliepaysage--031-finances-partenaires-billetterie.jpg) |
| pliepaysage | Finances & partenaires > Partenaires | 29 % | 71 % | 0 / 1 / 0 | ![](pliepaysage--032-finances-partenaires-partenaires.jpg) |
| pliepaysage | Finances & partenaires > Comptabilité | 29 % | 71 % | 0 / 0 / 2 | ![](pliepaysage--033-finances-partenaires-comptabilite.jpg) |
| pliepaysage | Direction | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--034-direction.jpg) |
| pliepaysage | Direction > Stade et revenus | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--035-direction-stade-et-revenus.jpg) |
| pliepaysage | Direction > Supporteurs | 34 % | 66 % | 0 / 0 / 1 | ![](pliepaysage--036-direction-supporteurs.jpg) |
| pliepaysage | Direction > Club | 34 % | 66 % | 0 / 1 / 1 | ![](pliepaysage--037-direction-club.jpg) |
| pliepaysage | Infrastructures | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--038-infrastructures.jpg) |
| pliepaysage | Vie du match | 36 % | 64 % | 0 / 1 / 1 | ![](pliepaysage--039-vie-du-match.jpg) |
| pliepaysage | Sélection | 30 % | 70 % (tient) | 0 / 1 / 0 | ![](pliepaysage--040-selection.jpg) |
| pliepaysage | Histoire du club | 38 % | 62 % (tient) | 0 / 1 / 0 | ![](pliepaysage--041-histoire-du-club.jpg) |
| pliepaysage | Histoire du club > Records | 38 % | 62 % | 0 / 3 / 0 | ![](pliepaysage--042-histoire-du-club-records.jpg) |
| pliepaysage | Histoire du club > Légendes | 38 % | 62 % (tient) | 0 / 1 / 0 | ![](pliepaysage--043-histoire-du-club-legendes.jpg) |
| pliepaysage | Histoire du club > Saisons | 38 % | 62 % (tient) | 0 / 1 / 0 | ![](pliepaysage--044-histoire-du-club-saisons.jpg) |
| pliepaysage | Histoire du club > Cérémonies | 38 % | 62 % (tient) | 0 / 1 / 0 | ![](pliepaysage--045-histoire-du-club-ceremonies.jpg) |
| pliepaysage | Histoire du club > Entraîneur | 38 % | 62 % | 0 / 2 / 0 | ![](pliepaysage--046-histoire-du-club-entraineur.jpg) |
| pliepaysage | Carrière | 30 % | 70 % | 0 / 0 / 1 | ![](pliepaysage--047-carriere.jpg) |
| pliepaysage | Carrière > Vie du club | 30 % | 70 % (tient) | 0 / 0 / 1 | ![](pliepaysage--048-carriere-vie-du-club.jpg) |
| pliepaysage | Carrière > Archives | 30 % | 70 % | 0 / 0 / 1 | ![](pliepaysage--049-carriere-archives.jpg) |
| pliepaysage | Succès | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--050-succes.jpg) |
| pliepaysage | Zone grise | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--051-zone-grise.jpg) |
| pliepaysage | Réglages | 31 % | 69 % | 0 / 1 / 1 | ![](pliepaysage--052-reglages.jpg) |
| pliepaysage | Réglages > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 1 | ![](pliepaysage--053-reglages-liste-deroulante.jpg) |
| pliepaysage | Changer de club | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--054-changer-de-club.jpg) |
| pliepaysage | Boîte de réception > message | 55 % | 45 % (tient) | 0 / 1 / 0 | ![](pliepaysage--055-boite-de-reception-message.jpg) |
| pliepaysage | Centre de gestion | 42 % | 58 % | 0 / 2 / 0 | ![](pliepaysage--056-centre-de-gestion.jpg) |
| pliepaysage | Fiche club (autre club) | 19 % | 81 % | 0 / 0 / 1 | ![](pliepaysage--057-fiche-club-autre-club.jpg) |
| pliepaysage | Fiche entraînement | 19 % | 81 % | 0 / 1 / 1 | ![](pliepaysage--058-fiche-entrainement.jpg) |
| pliepaysage | Fiche entraînement > liste déroulante | 41 % | 59 % | 0 / 2 / 0 | ![](pliepaysage--059-fiche-entrainement-liste-deroulante.jpg) |
| pliepaysage | Négociation de transfert | 48 % | 52 % | 0 / 1 / 2 | ![](pliepaysage--060-negociation-de-transfert.jpg) |
| pliepaysage | Négociation de transfert > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--061-negociation-de-transfert-liste-deroulante.jpg) |
| pliepaysage | Stage d'été | 29 % | 71 % | 0 / 0 / 1 | ![](pliepaysage--062-stage-d-ete.jpg) |
| pliepaysage | Stage d'été > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 1 | ![](pliepaysage--063-stage-d-ete-liste-deroulante.jpg) |
| pliepaysage | Crédits photos | 19 % | 81 % | 0 / 2 / 1 | ![](pliepaysage--064-credits-photos.jpg) |
| pliepaysage | Lancement > Accueil | 28 % | 72 % | 0 / 0 / 1 | ![](pliepaysage--065-lancement-accueil.jpg) |
| pliepaysage | Lancement > Nouvelle carrière | 40 % | 60 % | 0 / 1 / 2 | ![](pliepaysage--066-lancement-nouvelle-carriere.jpg) |
| pliepaysage | Lancement > Nouvelle carrière > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| pliepaysage | Lancement > Défis | 40 % | 60 % | 0 / 1 / 1 | ![](pliepaysage--068-lancement-defis.jpg) |
| pliepaysage | Lancement > Défis > liste déroulante | 44 % | 56 % (tient) | 0 / 1 / 0 | ![](pliepaysage--069-lancement-defis-liste-deroulante.jpg) |
| pliepaysage | Lancement > Sauvegardes | 40 % | 60 % | 0 / 1 / 1 | ![](pliepaysage--070-lancement-sauvegardes.jpg) |
| pliepaysage | Lancement > Réglages | 40 % | 60 % | 0 / 2 / 0 | ![](pliepaysage--071-lancement-reglages.jpg) |
| pliepaysage | Lancement > Réglages > liste déroulante | 66 % | 34 % (tient) | 0 / 0 / 1 | ![](pliepaysage--072-lancement-reglages-liste-deroulante.jpg) |
| pliepaysage | Match en direct (pause) | - | - | 0 / 0 / 1 | ![](pliepaysage--073-match-en-direct-pause.jpg) |
| pliepaysage | Match > Consignes rapides | 28 % | 72 % | 0 / 1 / 0 | ![](pliepaysage--074-match-consignes-rapides.jpg) |
| pliepaysage | Match > Banc | 23 % | 77 % | 0 / 1 / 0 | ![](pliepaysage--075-match-banc.jpg) |
| pliepaysage | Match > Régie | 40 % | 60 % | 0 / 2 / 0 | ![](pliepaysage--076-match-regie.jpg) |
| pliepaysage | Match > Régie > liste déroulante | 77 % | 23 % (tient) | 0 / 0 / 1 | ![](pliepaysage--077-match-regie-liste-deroulante.jpg) |
| pliepaysage | Match > Fluidité | - | - | 0 / 0 / 1 | ![](pliepaysage--078-match-fluidite.jpg) |
| pliepaysage | Match terminé (analyse) | - | - | 0 / 1 / 1 | ![](pliepaysage--079-match-termine-analyse.jpg) |
