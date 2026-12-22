# Audit d'ergonomie Touchline, tailles réelles

Formats : Téléphone portrait 1080×2400, Téléphone paysage 2400×1080 · 1 unité d'interface = échelle ÷ 2.625 dp · cible tactile minimale 48 dp.
Écrans mesurés : 11 · constats : **4 graves, 19 majeurs, 8 mineurs** · erreurs de parcours : 0.
Baseline : absente (aucun contrôle bloquant) · hors baseline : 0 · exceptions obsolètes : 0.

## Constats par gravité

### grave (4)
- [telportrait] Boîte de réception · chrome : en-tête et barres fixes = 57 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Effectif · chrome : en-tête et barres fixes = 68 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Effectif · contenu : zone de contenu principale = 32 % de la hauteur (295 dp ; alerte < 50 %, règle ≥ 55 %)
- [telportrait] Effectif · coupe : 1 élément(s) coupé(s), ex. « ↑ » au bord de l'écran

### majeur (19)
- [telportrait] Accueil · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Boîte de réception · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Calendrier · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Calendrier > Préparation · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Effectif · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Match (avant-match) · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Presse · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Réseaux · chevauchement : 1 paire(s) de textes qui se recouvrent, ex. « ‹ » × « ✉ »
- [telportrait] Calendrier > liste déroulante · chrome : en-tête et barres fixes = 41 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête)
- [telportrait] Boîte de réception · contenu : zone de contenu principale = 43 % de la hauteur (392 dp ; alerte < 50 %, règle ≥ 55 %)
- [telportrait] Réseaux · doublon : titre affiché en double : « réseaux »
- [telportrait] Accueil · tactile : 6 cible(s) < 48 dp (réels), ex. « Jusqu’au prochain événement » 316×44, « Préparer le match » 149×44, « Préparer la tactique » 159×44, « Rapport sur l’adversaire » 191×44
- [telportrait] Match (avant-match) · tactile : 6 cible(s) < 48 dp (réels), ex. « Composition » 123×44, « Conférence » 117×44, « Entrer sur le terrain » 186×44, « Déléguer à l’adjoint » 169×44
- [telportrait] Accueil · tronque : 5 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « Marseille », « 11e »
- [telportrait] Boîte de réception · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « lun. 15 juin · Marseille », « Boîte de réception »
- [telportrait] Calendrier · tronque : 7 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « Centre de formation », « défaites »
- [telportrait] Calendrier > Préparation · tronque : 7 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « Centre de formation », « défaites »
- [telportrait] Effectif · tronque : 12 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « condition », « âge moyen »
- [telportrait] Réseaux · tronque : 4 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « lun. 15 juin · Marseille », « Réseaux »

### mineur (8)
- [telportrait] Boîte de réception · tactile : 1 cible(s) < 48 dp (réels), ex. « Continuer  → » 117×44
- [telportrait] Calendrier · tactile : 4 cible(s) < 48 dp (réels), ex. « Revoir le tirage · Coupe de France · To… » 320×44, « Calendrier » 104×47, « Préparation » 112×47, « Continuer  → » 117×44
- [telportrait] Calendrier > Préparation · tactile : 4 cible(s) < 48 dp (réels), ex. « Revoir le tirage · Coupe de France · To… » 320×44, « Calendrier » 104×47, « Préparation » 112×47, « Continuer  → » 117×44
- [telportrait] Effectif · tactile : 1 cible(s) < 48 dp (réels), ex. « Continuer  → » 117×44
- [telportrait] Presse · tactile : 1 cible(s) < 48 dp (réels), ex. « Continuer  → » 117×44
- [telportrait] Réseaux · tactile : 1 cible(s) < 48 dp (réels), ex. « Continuer  → » 117×44
- [telportrait] Match (avant-match) · tronque : 1 texte(s) tronqué(s) ou coupé(s), ex. « lun. 15 juin · Marseille »
- [telportrait] Presse · tronque : 3 texte(s) tronqué(s) ou coupé(s), ex. « Finances & partenaires », « Statistiques », « lun. 15 juin · Marseille »

## Écrans (chrome = part de la hauteur hors zone principale ; contenu = zone défilante principale ; constats grave / majeur / mineur)

| Format | Écran | Chrome | Contenu | G / M / m | Vignette |
|---|---|---|---|---|---|
| telportrait | Accueil | 26 % | 74 % | 0 / 3 / 0 | ![](telportrait--001-accueil.jpg) |
| telportrait | Accueil > liste déroulante | 82 % | 18 % (tient) | 0 / 0 / 0 | ![](telportrait--002-accueil-liste-deroulante.jpg) |
| telportrait | Boîte de réception | 57 % | 43 % | 1 / 3 / 1 | ![](telportrait--003-boite-de-reception.jpg) |
| telportrait | Calendrier | 24 % | 76 % | 0 / 2 / 1 | ![](telportrait--004-calendrier.jpg) |
| telportrait | Calendrier > liste déroulante | 41 % | 59 % | 0 / 1 / 0 | ![](telportrait--005-calendrier-liste-deroulante.jpg) |
| telportrait | Calendrier > Préparation | 24 % | 76 % | 0 / 2 / 1 | ![](telportrait--006-calendrier-preparation.jpg) |
| telportrait | Match (avant-match) | 18 % | 82 % (tient) | 0 / 2 / 1 | ![](telportrait--007-match-avant-match.jpg) |
| telportrait | Presse | 24 % | 76 % (tient) | 0 / 1 / 2 | ![](telportrait--008-presse.jpg) |
| telportrait | Réseaux | 24 % | 76 % (tient) | 0 / 3 / 1 | ![](telportrait--009-reseaux.jpg) |
| telportrait | Effectif | 68 % | 32 % | 3 / 2 / 1 | ![](telportrait--010-effectif.jpg) |
| telportrait | Effectif > liste déroulante | 70 % | 31 % (tient) | 0 / 0 / 0 | ![](telportrait--011-effectif-liste-deroulante.jpg) |
