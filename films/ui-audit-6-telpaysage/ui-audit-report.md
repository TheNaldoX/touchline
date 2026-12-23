# Audit d'ergonomie Touchline, tailles réelles

Formats : Téléphone paysage 2400×1080 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 79 · constats : **0 graves, 59 majeurs, 43 mineurs** · erreurs de parcours : 0.
Baseline : 324 exception(s) dans docs/ui-audit-baseline.txt · hors baseline : 13 · exceptions obsolètes : 16.

## Régressions (échec du contrôle)
- telpaysage|Centre de formation|chrome : 1 constat(s) hors baseline
- telpaysage|Centre de formation > Encadrement|tactile : 1 constat(s) hors baseline
- telpaysage|Mercato > Observation|chrome : 1 constat(s) hors baseline
- telpaysage|Mercato > Observation|tactile : 1 constat(s) hors baseline
- telpaysage|Direction > Club|tactile : 1 constat(s) hors baseline
- telpaysage|Succès|tronque : 1 constat(s) hors baseline
- telpaysage|Boîte de réception > message|tactile : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|chrome : 1 constat(s) hors baseline
- telpaysage|Négociation de transfert|tactile : 1 constat(s) hors baseline
- telpaysage|Lancement > Nouvelle carrière|chrome : 1 constat(s) hors baseline
- telpaysage|Lancement > Défis|chrome : 1 constat(s) hors baseline
- telpaysage|Lancement > Sauvegardes|chrome : 1 constat(s) hors baseline
- telpaysage|Lancement > Réglages|chrome : 1 constat(s) hors baseline

## Exceptions obsolètes (à retirer de la baseline)
- telpaysage|Accueil|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Centre de formation > Prêts|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Direction|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Effectif|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires > Comptabilité|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Finances & partenaires|tronque : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Fins de contrat|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Infrastructures|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Match > Banc|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Match en direct (pause)|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Mercato > Dossiers|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Mercato > Suivis|tactile : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Mercato > liste déroulante|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Sélection|chrome : 0 < 1 (retirer ou baisser l'exception)
- telpaysage|Vie du match|tactile : 0 < 1 (retirer ou baisser l'exception)

## Constats par gravité

### grave (0)

### majeur (59)
- [telpaysage] Crédits photos · anglais : 3 chaîne(s) en anglais, ex. « "Smart Destinations", GoSeattleCard.com, and Go… » (and) ; « Kevin Wimmer (LASK Linz) - Austria U-21 (01).jpg » (Austria) ; « Michael Sollbauer (Wolfsberger AC) - Austria U-… » (Austria)
- [telpaysage] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de formation · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Centre de gestion · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Lancement > Défis · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Lancement > Nouvelle carrière · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Lancement > Réglages · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Lancement > Sauvegardes · chrome : en-tête et barres fixes = 35 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Mercato > Observation · chrome : en-tête et barres fixes = 36 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Négociation de transfert · chrome : en-tête et barres fixes = 42 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Vestiaire > liste déroulante · chrome : en-tête et barres fixes = 38 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telpaysage] Boîte de réception > message · tactile : 9 cible(s) < 48 dp (réels), ex. « Tout marquer comme lu » 139×34, « Contacter un joueur » 119×34, « Tous » 162×34, « À traiter » 162×34
- [telpaysage] Calendrier · tactile : 39 cible(s) < 48 dp (réels), ex. « Rencontres » 79×34, « Préparation » 80×34, « Organiser un stage » 101×34, « Proposer un amical » 102×34
- [telpaysage] Calendrier > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Mon club » 374×37, « Ligue 1 » 374×37, « Premier League » 374×37, « LaLiga » 374×37
- [telpaysage] Calendrier > Préparation · tactile : 6 cible(s) < 48 dp (réels), ex. « Rencontres » 79×34, « Préparation » 80×34, « Organiser un stage » 101×34, « Proposer un amical » 102×34
- [telpaysage] Centre de formation · tactile : 10 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [telpaysage] Centre de formation > Aperçu · tactile : 7 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [telpaysage] Centre de formation > Encadrement · tactile : 6 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [telpaysage] Centre de formation > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous » 385×37, « U19 » 385×37, « Réserve » 385×37, « Professionnels » 385×37
- [telpaysage] Centre de gestion · tactile : 13 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Accueil » 197×37, « Messages » 197×37, « Changer de club » 197×37
- [telpaysage] Changer de club · tactile : 7 cible(s) < 48 dp (réels), ex. « Préparer le onze » 384×34, « Préparer une rencontre » 419×34, #new-career-reveal-attributes.unity-base-field.unity-toggle 809×34, « Choisir » 57×34
- [telpaysage] Direction > Club · tactile : 7 cible(s) < 48 dp (réels), ex. « Conseil » 59×34, « Stade et revenus » 107×34, « Supporteurs » 85×34, « Club » 44×34
- [telpaysage] Données · tactile : 12 cible(s) < 48 dp (réels), ex. « Équipe » 103×34, « Joueur » 104×34, « Santé » 103×34, « Adversaire » 103×34
- [telpaysage] Effectif · tactile : 16 cible(s) < 48 dp (réels), ex. « Comparer » 62×34, « Préparer le onze » 90×34, #squad-position.unity-base-field.unity-base-field--no-label 122×34, #squad-group.unity-base-field.unity-base-field--no-label 121×34
- [telpaysage] Effectif > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Tous les postes » 385×37, « Gardien » 385×37, « Défenseur » 385×37, « Milieu » 385×37
- [telpaysage] Équipes · tactile : 7 cible(s) < 48 dp (réels), ex. « Première » 60×34, « Réserve U21 » 78×34, « U19 » 34×34, « ☆ » 34×34
- [telpaysage] Fiche entraînement · tactile : 7 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #individual-411418.unity-base-field.unity-base-field--no-label 88×37, #individual-384005.unity-base-field.unity-base-field--no-label 88×38, #individual-421851.unity-base-field.unity-base-field--no-label 88×37
- [telpaysage] Fiche entraînement > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Aucun » 385×37, « Finition » 385×37, « Passes » 385×37, « Défense » 385×37
- [telpaysage] Finances & partenaires > Billetterie · tactile : 7 cible(s) < 48 dp (réels), ex. « Budget » 57×34, « Billetterie » 69×34, « Partenaires » 79×34, « Comptabilité » 86×34
- [telpaysage] Finances & partenaires > Partenaires · tactile : 13 cible(s) < 48 dp (réels), ex. « Budget » 57×34, « Billetterie » 69×34, « Partenaires » 79×34, « Comptabilité » 86×34
- [telpaysage] Histoire du club · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Histoire du club > Cérémonies · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Histoire du club > Entraîneur · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Histoire du club > Légendes · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Histoire du club > Records · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Histoire du club > Saisons · tactile : 6 cible(s) < 48 dp (réels), ex. « Trophées » 136×34, « Records » 130×34, « Légendes » 138×34, « Saisons » 129×34
- [telpaysage] Lancement > Accueil · tactile : 6 cible(s) < 48 dp (réels), ex. « Reprendre la carrière  → » 400×34, #launch-new.unity-text-element.unity-button 421×34, #launch-challenges.unity-text-element.unity-button 421×34, #launch-saves.unity-text-element.unity-button 421×34
- [telpaysage] Lancement > Défis > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 385×37, « Partie 2 · vide » 385×37, « Partie 3 · vide » 385×37, « Partie 4 · vide » 385×37
- [telpaysage] Lancement > Nouvelle carrière > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Partie 1 · occupé » 385×37, « Partie 2 · vide » 385×37, « Partie 3 · vide » 385×37, « Partie 4 · vide » 385×37
- [telpaysage] Lancement > Réglages · tactile : 8 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #.unity-base-field.unity-base-field--no-label 866×34, #.unity-base-field.unity-base-popup-field 833×34, #.unity-base-field.unity-toggle 845×34
- [telpaysage] Match (avant-match) · tactile : 8 cible(s) < 48 dp (réels), ex. « Rassurer » 110×34, « Encourager » 110×34, « Exiger plus » 110×34, « Féliciter » 110×34
- [telpaysage] Match > Banc · tactile : 19 cible(s) < 48 dp (réels), ex. « Fermer » 61×34, « de Lange / 100 % » 46×34, « Emerson / 100 % » 46×34, « Aguerd / 100 % » 47×34
- [telpaysage] Match > Consignes rapides · tactile : 8 cible(s) < 48 dp (réels), ex. « Fermer » 61×36, « Composition et rôles » 250×36, « Mesuré » 72×36, « Normal » 72×36
- [telpaysage] Match > Régie · tactile : 9 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #match-camera-choice.unity-base-field.unity-base-popup-field 525×38, « Éloigner » 66×31, « Rapprocher » 84×31
- [telpaysage] Match terminé (analyse) · tactile : 13 cible(s) < 48 dp (réels), ex. « Vue : Temps forts » 107×34, « ×1 » 35×34, « Noms : ballon » 89×34, « Passer » 56×34
- [telpaysage] Mercato · tactile : 20 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [telpaysage] Mercato > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Valeur » 385×37, « Salaire » 385×37, « Âge » 385×37, « Nom » 385×37
- [telpaysage] Mercato > Observation · tactile : 11 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [telpaysage] Messages · tactile : 13 cible(s) < 48 dp (réels), ex. « Tout marquer comme lu » 139×34, « Contacter un joueur » 119×34, « Tous » 162×34, « À traiter » 162×34
- [telpaysage] Négociation de transfert · tactile : 9 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « 1 · Club » 170×34, « 2 · Joueur » 169×34, « 3 · Récapitulatif » 170×34
- [telpaysage] Négociation de transfert > liste déroulante · tactile : 6 cible(s) < 48 dp (réels), ex. « Titulaire indiscutable » 385×37, « Titulaire » 385×37, « Remplaçant » 385×37, « Super sub » 385×37
- [telpaysage] Réglages · tactile : 9 cible(s) < 48 dp (réels), ex. #.unity-base-field.unity-base-field--no-label 815×34, #.unity-base-field.unity-base-popup-field 782×34, #.unity-base-field.unity-toggle 794×34, #.unity-base-field.unity-base-field--no-label 815×34
- [telpaysage] Sélection · tactile : 12 cible(s) < 48 dp (réels), ex. « Poste » 124×34, « Liste » 125×34, « Calendrier » 145×34, « Classements » 156×34
- [telpaysage] Staff & délégation · tactile : 10 cible(s) < 48 dp (réels), ex. « Postes » 275×34, « Délégation » 275×34, « Suivi » 275×34, « Contrat / agent » 91×34
- [telpaysage] Vestiaire · tactile : 14 cible(s) < 48 dp (réels), ex. « Bureau » 137×34, « Entraînement » 138×34, « Humeur » 137×34, « Groupe » 138×34
- [telpaysage] Vestiaire > liste déroulante · tactile : 7 cible(s) < 48 dp (réels), ex. « Technique » 374×37, « Physique » 374×37, « Tactique » 374×37, « Coups arrêtés » 374×37
- [telpaysage] Crédits photos · technique : 1 texte(s) technique(s) (URL, source brute) visible(s), ex. « Photos de joueurs, de stades et de villes : Wik… »
- [telpaysage] Accueil · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Marseille », « 9e », « Strasbourg », « 11e »
- [telpaysage] Succès · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « 0 / 5 », « 0 / 10 », « 0 / 200 », « 0 / 100 »

### mineur (43)
- [telpaysage] Accueil · tactile : 4 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 164×32, « Préparer le match » 98×32, « Préparer la tactique » 105×32, « Rapport sur l’adversaire » 379×31
- [telpaysage] Carrière · tactile : 3 cible(s) < 48 dp (réels), ex. « Poste » 261×34, « Vie du club » 288×34, « Archives » 277×34
- [telpaysage] Carrière > Archives · tactile : 4 cible(s) < 48 dp (réels), ex. « Poste » 261×34, « Vie du club » 288×34, « Archives » 277×34, « Partager le bilan de saison (image) » 809×34
- [telpaysage] Carrière > Vie du club · tactile : 5 cible(s) < 48 dp (réels), ex. « Poste » 261×34, « Vie du club » 288×34, « Archives » 277×34, « 15 juin · Objectifs de la saison » 793×34
- [telpaysage] Centre de formation > Prêts · tactile : 5 cible(s) < 48 dp (réels), ex. « Aperçu » 58×34, « Joueurs » 62×34, « Prêts » 47×34, « Encadrement » 89×34
- [telpaysage] Crédits photos · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 61×31
- [telpaysage] Direction · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 59×34, « Stade et revenus » 107×34, « Supporteurs » 85×34, « Club » 44×34
- [telpaysage] Direction > Stade et revenus · tactile : 5 cible(s) < 48 dp (réels), ex. « Conseil » 59×34, « Stade et revenus » 107×34, « Supporteurs » 85×34, « Club » 44×34
- [telpaysage] Direction > Supporteurs · tactile : 4 cible(s) < 48 dp (réels), ex. « Conseil » 59×34, « Stade et revenus » 107×34, « Supporteurs » 85×34, « Club » 44×34
- [telpaysage] Fiche club (autre club) · tactile : 2 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Sources et finances publiées » 531×32
- [telpaysage] Finances & partenaires · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 57×34, « Billetterie » 69×34, « Partenaires » 79×34, « Comptabilité » 86×34
- [telpaysage] Finances & partenaires > Comptabilité · tactile : 4 cible(s) < 48 dp (réels), ex. « Budget » 57×34, « Billetterie » 69×34, « Partenaires » 79×34, « Comptabilité » 86×34
- [telpaysage] Fins de contrat · tactile : 4 cible(s) < 48 dp (réels), ex. « Mes joueurs » 217×34, « À approcher » 205×34, « Libres » 174×34, « Reconversions » 217×34
- [telpaysage] Infrastructures · tactile : 4 cible(s) < 48 dp (réels), ex. « Demander au propriétaire » 376×31, « Financer avec le club » 376×32, « Demander au propriétaire » 376×31, « Financer avec le club » 376×32
- [telpaysage] Lancement > Défis · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #launch-slot.unity-base-field.unity-base-popup-field 854×34, #launch-challenge-league.unity-base-field.unity-base-popup-field 854×34, « Quitter » 59×34
- [telpaysage] Lancement > Nouvelle carrière · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, #launch-slot.unity-base-field.unity-base-popup-field 833×34, #launch-reveal-attributes.unity-base-field.unity-toggle 833×34, « Quitter » 59×34
- [telpaysage] Lancement > Réglages > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Compacte » 385×37, « Standard » 385×37, « Grande » 385×37, « Annuler » 385×37
- [telpaysage] Lancement > Sauvegardes · tactile : 4 cible(s) < 48 dp (réels), ex. « ‹  Menu principal » 110×34, « Charger » 56×34, « Nouvelle carrière ici » 112×34, « Quitter » 59×34
- [telpaysage] Match > Fluidité · tactile : 3 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, « Copier le diagnostic » 125×32, « Reprendre » 89×32
- [telpaysage] Match > Régie > liste déroulante · tactile : 3 cible(s) < 48 dp (réels), ex. « Vue TV » 385×37, « Vue tactique » 385×37, « Annuler » 385×37
- [telpaysage] Match en direct (pause) · tactile : 1 cible(s) < 48 dp (réels), ex. « Fermer » 61×31
- [telpaysage] Mercato > Dossiers · tactile : 5 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [telpaysage] Mercato > Suivis · tactile : 5 cible(s) < 48 dp (réels), ex. « Marché » 59×34, « Suivis » 51×34, « Observation » 84×34, « Dossiers » 66×34
- [telpaysage] Réglages > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Compacte » 385×37, « Standard » 385×37, « Grande » 385×37, « Annuler » 385×37
- [telpaysage] Staff & délégation > liste déroulante · tactile : 5 cible(s) < 48 dp (réels), ex. « Tous » 385×37, « Libres » 385×37, « Sous contrat » 385×37, « Réels » 385×37
- [telpaysage] Stage d'été · tactile : 4 cible(s) < 48 dp (réels), ex. « Fermer » 61×31, #calendar-camp-kind.unity-base-field.unity-base-popup-field 496×38, #calendar-camp-date.unity-base-field.unity-base-popup-field 496×38, « Réserver le stage » 512×32
- [telpaysage] Stage d'été > liste déroulante · tactile : 4 cible(s) < 48 dp (réels), ex. « Centre du club » 385×37, « Altitude » 385×37, « Tournée » 385×37, « Annuler » 385×37
- [telpaysage] Statistiques · tactile : 1 cible(s) < 48 dp (réels), ex. « 2026–2027 » 821×34
- [telpaysage] Vie du match · tactile : 4 cible(s) < 48 dp (réels), ex. « Adversaire » 81×31, « Inscriptions » 83×31, « Clôture » 62×31, « Médias » 62×31
- [telpaysage] Zone grise · tactile : 2 cible(s) < 48 dp (réels), ex. « Financer un contrôle indépendant · 8 43… » 783×34, #.unity-base-field.unity-toggle 809×34
- [telpaysage] Centre de formation > Encadrement · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Recruteur »
- [telpaysage] Centre de formation > Prêts · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Aucun jeune prêté », « Un prêt se prépare depuis un jeune inté… »
- [telpaysage] Changer de club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Afficher tous les attributs sans observ… »
- [telpaysage] Direction > Club · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Clubs satellites et élections »
- [telpaysage] Fiche entraînement · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Nouhoum Kamissoko · 21 ans · marge 4 », « Jelle Van Neck · 22 ans · progression t… »
- [telpaysage] Finances & partenaires · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « limite : Trésorerie après engagements », « Marge salariale / mois », « 0 € »
- [telpaysage] Finances & partenaires > Billetterie · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « 5 € »
- [telpaysage] Finances & partenaires > Comptabilité · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Décaissé », « 0 € », « 30 derniers jours »
- [telpaysage] Match en direct (pause) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Préparation du match »
- [telpaysage] Mercato · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Valeur estimée »
- [telpaysage] Négociation de transfert · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « 370 000 € », « 0 € », « 2 M€ »
- [telpaysage] Réglages · tronque : 2 texte(s) tronqué(s) ou coupé(s), ex. « Réduire les animations de l’interface », « Son »
- [telpaysage] Zone grise · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « Activer les scénarios de pratiques inte… »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| telpaysage | Accueil | 19 % | 81 % | 0 / 1 / 1 | ![](telpaysage--001-accueil.jpg) |
| telpaysage | Messages | 58 % | 42 % (tient) | 0 / 1 / 0 | ![](telpaysage--002-messages.jpg) |
| telpaysage | Calendrier | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--003-calendrier.jpg) |
| telpaysage | Calendrier > liste déroulante | 38 % | 62 % | 0 / 2 / 0 | ![](telpaysage--004-calendrier-liste-deroulante.jpg) |
| telpaysage | Calendrier > Préparation | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--005-calendrier-preparation.jpg) |
| telpaysage | Match (avant-match) | 29 % | 71 % | 0 / 1 / 0 | ![](telpaysage--006-match-avant-match.jpg) |
| telpaysage | Presse | 17 % | 83 % | 0 / 0 / 0 | ![](telpaysage--007-presse.jpg) |
| telpaysage | Réseaux | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--008-reseaux.jpg) |
| telpaysage | Effectif | 31 % | 69 % | 0 / 1 / 0 | ![](telpaysage--009-effectif.jpg) |
| telpaysage | Effectif > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--010-effectif-liste-deroulante.jpg) |
| telpaysage | Vestiaire | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--011-vestiaire.jpg) |
| telpaysage | Vestiaire > liste déroulante | 38 % | 62 % | 0 / 2 / 0 | ![](telpaysage--012-vestiaire-liste-deroulante.jpg) |
| telpaysage | Staff & délégation | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--013-staff-delegation.jpg) |
| telpaysage | Staff & délégation > liste déroulante | 61 % | 39 % (tient) | 0 / 0 / 1 | ![](telpaysage--014-staff-delegation-liste-deroulante.jpg) |
| telpaysage | Centre de formation | 42 % | 58 % | 0 / 2 / 0 | ![](telpaysage--015-centre-de-formation.jpg) |
| telpaysage | Centre de formation > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--016-centre-de-formation-liste-deroulante.jpg) |
| telpaysage | Centre de formation > Aperçu | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--017-centre-de-formation-apercu.jpg) |
| telpaysage | Centre de formation > Prêts | - | - | 0 / 0 / 2 | ![](telpaysage--018-centre-de-formation-prets.jpg) |
| telpaysage | Centre de formation > Encadrement | 26 % | 74 % | 0 / 1 / 1 | ![](telpaysage--019-centre-de-formation-encadrement.jpg) |
| telpaysage | Santé | 17 % | 83 % (tient) | 0 / 0 / 0 | ![](telpaysage--020-sante.jpg) |
| telpaysage | Équipes | 33 % | 67 % | 0 / 1 / 0 | ![](telpaysage--021-equipes.jpg) |
| telpaysage | Statistiques | 32 % | 68 % | 0 / 0 / 1 | ![](telpaysage--022-statistiques.jpg) |
| telpaysage | Données | 35 % | 65 % (tient) | 0 / 1 / 0 | ![](telpaysage--023-donnees.jpg) |
| telpaysage | Mercato | 35 % | 65 % | 0 / 1 / 1 | ![](telpaysage--024-mercato.jpg) |
| telpaysage | Mercato > liste déroulante | 41 % | 59 % (tient) | 0 / 1 / 0 | ![](telpaysage--025-mercato-liste-deroulante.jpg) |
| telpaysage | Mercato > Suivis | 26 % | 74 % (tient) | 0 / 0 / 1 | ![](telpaysage--026-mercato-suivis.jpg) |
| telpaysage | Mercato > Observation | 36 % | 64 % | 0 / 2 / 0 | ![](telpaysage--027-mercato-observation.jpg) |
| telpaysage | Mercato > Dossiers | 26 % | 74 % | 0 / 0 / 1 | ![](telpaysage--028-mercato-dossiers.jpg) |
| telpaysage | Fins de contrat | 26 % | 74 % (tient) | 0 / 0 / 1 | ![](telpaysage--029-fins-de-contrat.jpg) |
| telpaysage | Finances & partenaires | 26 % | 74 % | 0 / 0 / 2 | ![](telpaysage--030-finances-partenaires.jpg) |
| telpaysage | Finances & partenaires > Billetterie | 26 % | 74 % | 0 / 1 / 1 | ![](telpaysage--031-finances-partenaires-billetterie.jpg) |
| telpaysage | Finances & partenaires > Partenaires | 26 % | 74 % | 0 / 1 / 0 | ![](telpaysage--032-finances-partenaires-partenaires.jpg) |
| telpaysage | Finances & partenaires > Comptabilité | 26 % | 74 % | 0 / 0 / 2 | ![](telpaysage--033-finances-partenaires-comptabilite.jpg) |
| telpaysage | Direction | 30 % | 70 % | 0 / 0 / 1 | ![](telpaysage--034-direction.jpg) |
| telpaysage | Direction > Stade et revenus | 30 % | 70 % | 0 / 0 / 1 | ![](telpaysage--035-direction-stade-et-revenus.jpg) |
| telpaysage | Direction > Supporteurs | 30 % | 70 % | 0 / 0 / 1 | ![](telpaysage--036-direction-supporteurs.jpg) |
| telpaysage | Direction > Club | 30 % | 70 % | 0 / 1 / 1 | ![](telpaysage--037-direction-club.jpg) |
| telpaysage | Infrastructures | 17 % | 83 % | 0 / 0 / 1 | ![](telpaysage--038-infrastructures.jpg) |
| telpaysage | Vie du match | 32 % | 68 % | 0 / 0 / 1 | ![](telpaysage--039-vie-du-match.jpg) |
| telpaysage | Sélection | 26 % | 74 % (tient) | 0 / 1 / 0 | ![](telpaysage--040-selection.jpg) |
| telpaysage | Histoire du club | 33 % | 67 % (tient) | 0 / 1 / 0 | ![](telpaysage--041-histoire-du-club.jpg) |
| telpaysage | Histoire du club > Records | 33 % | 67 % | 0 / 1 / 0 | ![](telpaysage--042-histoire-du-club-records.jpg) |
| telpaysage | Histoire du club > Légendes | 33 % | 67 % (tient) | 0 / 1 / 0 | ![](telpaysage--043-histoire-du-club-legendes.jpg) |
| telpaysage | Histoire du club > Saisons | 33 % | 67 % (tient) | 0 / 1 / 0 | ![](telpaysage--044-histoire-du-club-saisons.jpg) |
| telpaysage | Histoire du club > Cérémonies | 33 % | 67 % (tient) | 0 / 1 / 0 | ![](telpaysage--045-histoire-du-club-ceremonies.jpg) |
| telpaysage | Histoire du club > Entraîneur | 33 % | 67 % | 0 / 1 / 0 | ![](telpaysage--046-histoire-du-club-entraineur.jpg) |
| telpaysage | Carrière | 26 % | 74 % | 0 / 0 / 1 | ![](telpaysage--047-carriere.jpg) |
| telpaysage | Carrière > Vie du club | 26 % | 74 % (tient) | 0 / 0 / 1 | ![](telpaysage--048-carriere-vie-du-club.jpg) |
| telpaysage | Carrière > Archives | 26 % | 74 % | 0 / 0 / 1 | ![](telpaysage--049-carriere-archives.jpg) |
| telpaysage | Succès | 17 % | 83 % | 0 / 1 / 0 | ![](telpaysage--050-succes.jpg) |
| telpaysage | Zone grise | 17 % | 83 % | 0 / 0 / 2 | ![](telpaysage--051-zone-grise.jpg) |
| telpaysage | Réglages | 28 % | 72 % | 0 / 1 / 1 | ![](telpaysage--052-reglages.jpg) |
| telpaysage | Réglages > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 1 | ![](telpaysage--053-reglages-liste-deroulante.jpg) |
| telpaysage | Changer de club | 17 % | 83 % | 0 / 1 / 1 | ![](telpaysage--054-changer-de-club.jpg) |
| telpaysage | Boîte de réception > message | 48 % | 52 % (tient) | 0 / 1 / 0 | ![](telpaysage--055-boite-de-reception-message.jpg) |
| telpaysage | Centre de gestion | 36 % | 64 % | 0 / 2 / 0 | ![](telpaysage--056-centre-de-gestion.jpg) |
| telpaysage | Fiche club (autre club) | 16 % | 84 % | 0 / 0 / 1 | ![](telpaysage--057-fiche-club-autre-club.jpg) |
| telpaysage | Fiche entraînement | 16 % | 84 % | 0 / 1 / 1 | ![](telpaysage--058-fiche-entrainement.jpg) |
| telpaysage | Fiche entraînement > liste déroulante | 41 % | 59 % (tient) | 0 / 1 / 0 | ![](telpaysage--059-fiche-entrainement-liste-deroulante.jpg) |
| telpaysage | Négociation de transfert | 42 % | 58 % | 0 / 2 / 1 | ![](telpaysage--060-negociation-de-transfert.jpg) |
| telpaysage | Négociation de transfert > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--061-negociation-de-transfert-liste-deroulante.jpg) |
| telpaysage | Stage d'été | 25 % | 75 % | 0 / 0 / 1 | ![](telpaysage--062-stage-d-ete.jpg) |
| telpaysage | Stage d'été > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 1 | ![](telpaysage--063-stage-d-ete-liste-deroulante.jpg) |
| telpaysage | Crédits photos | 16 % | 84 % | 0 / 2 / 1 | ![](telpaysage--064-credits-photos.jpg) |
| telpaysage | Lancement > Accueil | 25 % | 75 % (tient) | 0 / 1 / 0 | ![](telpaysage--065-lancement-accueil.jpg) |
| telpaysage | Lancement > Nouvelle carrière | 35 % | 65 % | 0 / 1 / 1 | ![](telpaysage--066-lancement-nouvelle-carriere.jpg) |
| telpaysage | Lancement > Nouvelle carrière > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--067-lancement-nouvelle-carriere-liste-deroulante.jpg) |
| telpaysage | Lancement > Défis | 35 % | 65 % | 0 / 1 / 1 | ![](telpaysage--068-lancement-defis.jpg) |
| telpaysage | Lancement > Défis > liste déroulante | 51 % | 49 % (tient) | 0 / 1 / 0 | ![](telpaysage--069-lancement-defis-liste-deroulante.jpg) |
| telpaysage | Lancement > Sauvegardes | 35 % | 65 % | 0 / 1 / 1 | ![](telpaysage--070-lancement-sauvegardes.jpg) |
| telpaysage | Lancement > Réglages | 35 % | 65 % | 0 / 2 / 0 | ![](telpaysage--071-lancement-reglages.jpg) |
| telpaysage | Lancement > Réglages > liste déroulante | 71 % | 29 % (tient) | 0 / 0 / 1 | ![](telpaysage--072-lancement-reglages-liste-deroulante.jpg) |
| telpaysage | Match en direct (pause) | - | - | 0 / 0 / 2 | ![](telpaysage--073-match-en-direct-pause.jpg) |
| telpaysage | Match > Consignes rapides | 24 % | 76 % | 0 / 1 / 0 | ![](telpaysage--074-match-consignes-rapides.jpg) |
| telpaysage | Match > Banc | 20 % | 80 % | 0 / 1 / 0 | ![](telpaysage--075-match-banc.jpg) |
| telpaysage | Match > Régie | 34 % | 66 % | 0 / 1 / 0 | ![](telpaysage--076-match-regie.jpg) |
| telpaysage | Match > Régie > liste déroulante | 80 % | 20 % (tient) | 0 / 0 / 1 | ![](telpaysage--077-match-regie-liste-deroulante.jpg) |
| telpaysage | Match > Fluidité | - | - | 0 / 0 / 1 | ![](telpaysage--078-match-fluidite.jpg) |
| telpaysage | Match terminé (analyse) | - | - | 0 / 1 / 0 | ![](telpaysage--079-match-termine-analyse.jpg) |
