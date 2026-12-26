# Audit d'ergonomie (tailles réelles)

Source : films `ui-audit-6-<format>` (branche `films` : `ui-audit-report.md`, `ui-audit-findings.tsv`, vignettes JPG), code `281a0a84` (lot J inclus).

## Bilan par format

| Format | Graves | Majeurs | Mineurs |
|---|---|---|---|
| deplie | 0 | 20 | 19 |
| depliepetit | 0 | 14 | 36 |
| plie | 0 | 70 | 34 |
| pliepaysage | 0 | 64 | 49 |
| telportrait | 0 | 14 | 66 |
| telpaysage | 0 | 59 | 43 |

## Majeurs par règle

| Règle | deplie | depliepetit | plie | pliepaysage | telportrait | telpaysage |
|---|---|---|---|---|---|---|
| anglais | 1 | 1 | 1 | 1 | 1 | 1 |
| chrome | 12 | 5 | 8 | 21 | 8 | 10 |
| tactile | 0 | 0 | 57 | 40 | 1 | 45 |
| technique | 1 | 1 | 1 | 1 | 1 | 1 |
| tronque | 6 | 7 | 3 | 1 | 3 | 2 |

## Majeurs hors baseline (à corriger, ne pas les ajouter aux exceptions)

Le contrôle de non-régression des films d'audit reste en échec tant qu'ils existent.

| Règle | Écran (formats) |
|---|---|
| chrome | Centre de formation (tous sauf plie) ; Staff & délégation (deplie, depliepetit) ; Histoire du club > Entraîneur (deplie, pliepaysage, telportrait) ; Mercato > Observation (pliepaysage, telpaysage) ; Messages, Équipes, Statistiques, Mercato, Vie du match, Histoire du club > Records (pliepaysage) ; Calendrier, Match > Consignes rapides (telportrait) ; Négociation de transfert, Lancement > Nouvelle carrière, Défis, Sauvegardes, Réglages (telpaysage) |
| tactile | Calendrier > Mois, Direction > Stade et revenus et Supporteurs, Carrière > Vie du club et Archives, Lancement > Réglages (plie) ; Centre de formation > Encadrement (plie, telpaysage) ; Mercato > Observation, Direction > Club (plie, pliepaysage, telpaysage) ; Boîte de réception > message (pliepaysage, telpaysage) ; Calendrier > Préparation (telportrait) ; Négociation de transfert (telpaysage) |
| tronque | Réglages (deplie, depliepetit) ; Histoire du club > Records (deplie, depliepetit, pliepaysage) ; Centre de formation > Encadrement (deplie), > Aperçu (depliepetit) ; Succès (plie, telpaysage) |

## Depuis ui-audit-5

- Plus aucun défaut grave. Match > Banc : deux colonnes sur grand écran, pleine hauteur sur écran étroit (la liste était à 18 à 43 % de la hauteur). « Changer de club » (lot J) n'est plus coupé.
- Baseline : 324 exceptions ramenées à 189, aucune ajoutée. La liste ne peut que diminuer (`UiAuditBaselineTests`).

## Ouvert

- Cibles tactiles en plié et téléphone paysage (coquille, onglets, puces du banc à 40 ou 34 dp). En plié (904 px de large), l'hypothèse de 2,625 px par dp donne 0,84 dp par unité d'interface ; la densité réelle de l'écran de couverture n'est pas confirmée, à vérifier sur l'appareil avant d'agrandir l'interface.
- Résolution de l'écran de couverture (904×2316) reprise des captures, non confirmée. Formats téléphone choisis par convention (1080×2400).
- La capture « Match en direct (pause) » peut montrer la fenêtre de préparation du match au lieu du terrain (vu en telpaysage).
- Non couverts : fiche joueur, Tactique, générique et présentations 3D (l'audit ne les ouvre pas).

## ui-audit-7 (20f5c40e), puis correctifs non encore filmés

- Les trois films ont fini « failure » sans dépassement de temps : le contrôle de non-régression a échoué (37 constats hors baseline : 6 déplié, 16 plié, 15 téléphone). Captures et rapports publiés dans la branche `films`.
- Baseline : 189 exceptions ramenées à 57 (132 devenues obsolètes), aucune ajoutée.
- Faux positif de l'audit corrigé : un texte tenant sur une ligne à l'arrondi près (« Aucun », « Match ») était compté tronqué.
- Correctifs à vérifier au prochain film : tous les bandeaux d'onglets remontent dans l'en-tête en paysage (un sous-niveau ne remplace plus le niveau principal) ; titre et outils sur une ligne pour « Tous les menus » et la négociation ; résumés de liste masqués sur écran bas ; cibles du direct à 70 en paysage ; calendrier plié (actions sur la ligne des filtres, cases de 58) ; onglets de l'histoire du club sur une ligne en plié.

## ui-audit-7 (2d5c6f6a), second passage, non encore filmé

- 9 régressions (4 en plié, 5 sur téléphone, 0 en déplié) et 21 exceptions obsolètes. Aucune exception ajoutée.
- Correctifs à vérifier au prochain film : largeur minimale de 48 dp des boutons en écran bas ; dock et « Noms » du direct à 70 unités ; marges réduites en écran bas ; négociation sur toute la hauteur ; calendrier plié sur toute la largeur, sans barre de défilement ; recherche et filtres de la formation sur une ligne à l'écran étroit.
- Baseline : 57 exceptions ramenées à 29. 21 étaient obsolètes au film ; 7 autres sont retirées par anticipation (Effectif, Mercato et Match terminé en paysage, négociation en Fold plié paysage) : le film doit le confirmer.

## ui-audit-8 (78b10cd7), puis correctif non encore filmé

- Déplié et téléphone verts. Plié : 1 régression (chrome de la négociation en paysage, 47 %, étapes sur deux lignes) et listes du calendrier plié illisibles (mineur).
- Correctifs à vérifier au prochain film : feuille élargie, étapes sur une ligne et barres sans marge en écran bas ; listes du calendrier plié élargies. Baseline inchangée (29).
