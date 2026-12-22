# Audit d'ergonomie (tailles réelles)

Source : films `ui-audit-4-<format>` (branche `films` : `ui-audit-report.md`, `ui-audit-findings.tsv`, vignettes JPG), 90 écrans par format, aucune erreur de parcours.

**Ces mesures et la liste d'exceptions précèdent la fusion de `feat/ux-mercato` et `feat/ux-effectif`** : les écrans Mercato et Effectif changeront. Après leur fusion, relancer les films et ne garder que les exceptions encore constatées (ne pas relever les plafonds).

## Bilan par format

| Format | Graves | Majeurs | Mineurs |
|---|---|---|---|
| deplie | 2 | 24 | 48 |
| depliepetit | 1 | 19 | 63 |
| plie | 0 | 86 | 75 |
| pliepaysage | 1 | 92 | 33 |
| telportrait | 2 | 24 | 124 |
| telpaysage | 0 | 80 | 31 |

## Graves

| Format | Écran | Règle | Mesure |
|---|---|---|---|
| deplie | Mercato > Marché | chrome | en-tête et barres fixes = 56 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête) |
| deplie | Match > Banc | chrome | en-tête et barres fixes = 59 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête) |
| depliepetit | Match > Banc | chrome | en-tête et barres fixes = 54 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête) |
| pliepaysage | Effectif | chrome | en-tête et barres fixes = 51 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête) |
| telportrait | Effectif | chrome | en-tête et barres fixes = 51 % de la hauteur (alerte > 35 %, règle ≤ 25 % d'en-tête) |
| telportrait | Changer de club | coupe | 1 élément(s) coupé(s), ex. « Saison 2026–2027 · laboratoire de match… » au bord de l'écran |

## Graves et majeurs par règle

| Règle | deplie | depliepetit | plie | pliepaysage | telportrait | telpaysage |
|---|---|---|---|---|---|---|
| anglais | 1 | 1 | 1 | 1 | 1 | 1 |
| chevauchement | 1 | 0 | 0 | 0 | 1 | 0 |
| chrome | 16 | 6 | 13 | 16 | 8 | 8 |
| contenu | 2 | 1 | 0 | 1 | 1 | 0 |
| coupe | 0 | 0 | 0 | 0 | 1 | 0 |
| tactile | 0 | 3 | 65 | 74 | 5 | 68 |
| technique | 1 | 1 | 1 | 1 | 1 | 1 |
| tronque | 5 | 8 | 6 | 0 | 8 | 2 |

## Écrans les plus touchés (graves et majeurs, tous formats)

- Effectif : 13 (chrome 6, tactile 3, tronque 2, contenu 2)
- Crédits photos : 13 (anglais 6, technique 6, chrome 1)
- Mercato > Marché : 12 (chrome 5, tactile 3, tronque 2, contenu 1, chevauchement 1)
- Match > Banc : 11 (chrome 6, tactile 3, contenu 2)
- Centre de gestion : 9 (chrome 6, tactile 3)
- Finances & partenaires : 8 (tronque 5, tactile 3)
- Finances & partenaires > Partenaires : 8 (tronque 4, tactile 4)
- Calendrier > liste déroulante : 7 (chrome 5, tactile 2)
- Mercato > liste déroulante : 7 (chrome 5, tactile 2)
- Sélection : 7 (tactile 4, chrome 3)
- Match > Banc > liste déroulante : 7 (chrome 5, tactile 2)
- Match > Régie : 7 (chrome 4, tactile 3)

## Comparaison avec le premier passage

Le paysage bas comptait 33 constats graves par format (films `ui-audit-2-*`, barres fixes jusqu'à 89 % de la hauteur) ; il en reste 0 ou 1. Depuis : liste de choix sombre à la place du menu natif, nouvelle coquille (#370), saisie de nombres (#373), corrections Recrutement, Effectif, Boîte de réception et fiche club.

## Ouvert

- Cibles tactiles sur le plié (904 px de large) : avec l'hypothèse de 2,625 px par dp, 1 unité d'interface vaut 0,84 dp. La densité réelle de l'écran de couverture n'est pas confirmée ; à vérifier sur l'appareil avant d'agrandir l'interface pliée.
- Résolution de l'écran de couverture (904×2316) reprise des captures, non confirmée. Formats téléphone choisis par convention (1080×2400).
- Non couverts : fiche joueur, Tactique, générique et présentations 3D (l'audit ne les ouvre pas).
