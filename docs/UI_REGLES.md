# Règles de conception de l'interface Touchline

À respecter pour tout écran, onglet, fiche ou fenêtre. Elles sont mesurées à la taille réelle par le harnais `film/ui-audit-N` (voir `docs/UI_AUDIT.md` et `docs/CI.md`).

## Tailles réelles à tenir
| Format | Pixels | Remarque |
|---|---|---|
| Fold déplié | 2448×1848 (aperçu des captures : 2212×1670) | interface « petite » (réglage de Victor) et « normale » |
| Fold plié, portrait | 904×2316 | relevé sur l'appareil |
| Fold plié, paysage | 2316×904 | hauteur logique d'environ 500 unités : la plus contraignante |
| Téléphone | 1080×2400 et 2400×1080 | |

1 unité d'interface = échelle ÷ 2,625 dp. Ne jamais valider un écran à la seule échelle de l'émulateur.

## Budget de hauteur
1. En-tête et barres fixes (titre, date, boutons d'état, bandeau de chiffres, onglets, barre du bas) : 25 % de la hauteur au plus. Alerte automatique au-delà de 35 % (grave au-delà de 50 %).
2. Zone de contenu principale (la liste ou la page défilante) : 55 % au moins. Alerte sous 50 %, grave sous 35 %.
3. Toute zone défilante secondaire fait au moins 25 % de la hauteur de l'écran ; sinon elle s'agrandit, s'ouvre en page ou se replie.
4. Un titre n'apparaît qu'une fois : l'en-tête de l'application donne le nom de la page, le contenu ne le répète pas.
5. Les bandeaux de chiffres clés se réduisent à une ligne en écran bas (paysage plié, téléphone paysage) et s'écrasent après le défilement.

## Flux et navigation
6. Une action courante se fait en 1 à 2 touches, une action rare en 3 au plus. Aucun écran n'est à plus de 3 touches de l'accueil.
7. Les actions principales restent visibles sans défilement (barre d'actions fixe en bas de fenêtre) et ne masquent jamais du contenu.
8. Toute fenêtre a un bouton Fermer ou Annuler visible et le retour système la ferme ; l'annulation ne perd pas les saisies déjà faites si on revient.
9. Un état vide dit pourquoi c'est vide et propose l'action suivante (bouton).
10. Les choix se font par une liste sombre (`PickerSheetUI`, feuille du bas en écran étroit) : aucun menu natif blanc, aucune barre de défilement horizontale, libellés complets.
11. Jamais de champ numérique brut : voir la section « Saisie des nombres » ci-dessous et `docs/UI_SAISIE.md`.

## Lisibilité
12. Cibles tactiles : 48 dp réels au moins (largeur et hauteur) ; texte : 12 sp au moins.
13. Aucun texte tronqué sur un élément clé (nom, montant, titre, bouton) : les libellés longs passent à la ligne ou se raccourcissent par un libellé court choisi, jamais par « … » sur une information.
14. Aucun chevauchement de textes (nom, âge, poste d'un joueur sur des lignes séparées et lisibles ; noms de joueurs sur le terrain masqués plutôt que superposés).
15. Rien n'est coupé par le bord d'un cadre ou de l'écran. Les onglets qui débordent défilent avec un indice visible (dernier onglet entamé, pas coupé net).
16. Les listes défilantes gardent une hauteur minimale utile (au moins 3 lignes visibles).

## Contenu
17. Tout est en français : noms de pays et de nations (table `NationalData.NationLabel`), positions, statuts, messages d'erreur. Les noms propres de clubs et de joueurs restent tels quels.
18. Aucune URL, adresse encodée, identifiant technique ni note de source brute dans un écran de jeu : une mention courte (« Source : Wikipédia, 14/12/2026 ») ou la page Réglages, Sources.
19. Photo si elle existe, sinon initiales : la même représentation dans la liste et dans la fiche du même joueur.

## Formes pliée / dépliée
20. Dépliée : menu latéral + contenu, deux colonnes (liste / détail). Pliée et téléphone : une colonne, détail en fenêtre, barre du bas à 5 onglets.
21. Tout écran est conçu pour la hauteur logique la plus basse (paysage plié, environ 500 unités), pas pour la plus haute.

## Contrôle automatique
`film/ui-audit-N` (ou `-deplie`, `-depliepetit`, `-plie`, `-pliepaysage`, `-telportrait`, `-telpaysage`) mesure : chrome, contenu, zones défilantes, chevauchements, textes tronqués, cibles tactiles, anglais, éléments coupés, boutons qui masquent, titres en double, URL, menus natifs, défilements horizontaux, champs numériques bruts. Les constats graves et majeurs sont comparés à `docs/ui-audit-baseline.txt` (format|écran|règle|nombre). Un constat hors liste, ou en plus grand nombre, fait échouer le film ; une exception devenue inutile fait aussi échouer (la liste ne peut que diminuer). Le test `UiAuditBaselineTests` plafonne la taille de la liste.

## Saisie des nombres


### Jamais de champ numérique brut
- Tout nombre saisi par le joueur (montant, durée, pourcentage, âge, note, volume, capacité...) utilise `NumberField` (voir `docs/UI_SAISIE.md`).
- Interdits dans `Runtime/` : `LongField`, `IntegerField`, `FloatField`, `DoubleField`, `Slider`, `SliderInt`, et un `TextField` dont le libellé annonce un nombre.
  `NumberFieldAuditTests` fait échouer la CI sinon ; une liste d'exceptions existe dans le test, elle est vide et ne doit jamais grandir.
- Un montant s'affiche toujours formaté en français (`1,01 M€`, `150 k€`), jamais en chiffres bruts à six ou sept chiffres sans séparateurs.
- Cibles tactiles des boutons − / + : 56 px (jamais moins de 48 px).
- Une saisie invalide ne plante jamais et ne change pas la valeur : message français en ligne, retour à la valeur précédente.
- Une ligne de conséquence (`SetHint`) n'affiche que ce que le code existant calcule déjà ; ne pas inventer de règle de jeu.
