# Audit d'ergonomie (tailles réelles)

Source : films `ui-audit-1-*` (branche `films`, dossiers `films/ui-audit-1-<format>/` : `ui-audit-report.md`, `ui-audit-findings.tsv`, vignettes JPG) et captures du Fold déplié fournies par Victor. Le premier passage a été interrompu par le délai après 11 écrans par film (Accueil, Boîte de réception, Calendrier, Match avant-match, Presse, Réseaux, Effectif) : les autres écrans restent à mesurer (films `ui-audit-2-*`). « Corrigé » signifie modifié dans le code ; à confirmer par le film suivant.

## Graves
| Écran | Format | Défaut mesuré | État |
|---|---|---|---|
| Menus déroulants (tous) | tous | popup natif blanc, libellés coupés, défilement horizontal (capture Recrutement) | corrigé : liste sombre commune |
| Effectif | déplié (ancien, compact) | en-tête 81 %, liste 19 % (134 dp) | corrigé : recherche et actions sur une ligne |
| Effectif | plié, téléphone portrait | en-tête 60 à 68 %, liste 32 à 40 % ; bouton de tri coupé au bord | corrigé : titre, résumé, bandeau retirés ; filtres sur deux lignes |
| Boîte de réception | déplié | en-tête 70 %, liste 30 % | corrigé : filtres dans la zone défilante |
| Boîte de réception | plié, téléphone portrait | en-tête 50 à 57 % | corrigé (idem) |
| Recrutement, marché | déplié | nom, âge et poste superposés, boutons coupés en bas, « Spain » en anglais (captures) | corrigé |

## Majeurs
| Écran | Format | Défaut | État |
|---|---|---|---|
| En-tête commun | plié, téléphone portrait | retour caché sous la boîte de réception, titres « Acc… », « Cale… » | corrigé |
| Accès rapides | plié | puces superposées, « Finances & partenaires » coupé | corrigé : libellés courts |
| Barre du bas | tous (compact) | repère d'onglet actif en travers du libellé | corrigé |
| Listes de choix (nouveau composant) | tous | « fra.1 », « eng.1 » au lieu des noms de compétition | corrigé |
| Finances, partenaires | déplié | URL Wikipédia encodée affichée, titre « Finances & parten… » (capture) | corrigé |
| Finances, partenaires | déplié | champs numériques bruts, curseur de durée minuscule (capture) | traité par le chantier de saisie (NumberField) |
| Réseaux | tous | titre affiché deux fois | à vérifier |
| Accueil | déplié (ancien) | en-tête 38 % | à vérifier avec le menu latéral |
| Calendrier, Presse | compact | en-tête 36 % | à vérifier |
| Plié : presque tous les boutons | plié | cibles de 37 à 44 dp (1 unité = 0,84 dp sur 904 px de large) | ouvert : densité réelle de l'écran de couverture à confirmer avant d'agrandir l'interface pliée |

## Non couverts
Fiche joueur et Tactique (chantier séparé), générique et présentations 3D. Écran de couverture du Fold : 904×2316 repris des captures, non confirmé.
