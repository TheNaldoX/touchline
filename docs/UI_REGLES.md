# Règles d'interface

Section « Saisie de nombres » ajoutée par la branche `feat/saisie-nombres-1` ; l'agent audit d'interface complète ce fichier avec ses autres règles.

## Jamais de champ numérique brut
- Tout nombre saisi par le joueur (montant, durée, pourcentage, âge, note, volume, capacité...) utilise `NumberField` (voir `docs/UI_SAISIE.md`).
- Interdits dans `Runtime/` : `LongField`, `IntegerField`, `FloatField`, `DoubleField`, `Slider`, `SliderInt`, et un `TextField` dont le libellé annonce un nombre.
  `NumberFieldAuditTests` fait échouer la CI sinon ; une liste d'exceptions existe dans le test, elle est vide et ne doit jamais grandir.
- Un montant s'affiche toujours formaté en français (`1,01 M€`, `150 k€`), jamais en chiffres bruts à six ou sept chiffres sans séparateurs.
- Cibles tactiles des boutons − / + : 56 px (jamais moins de 48 px).
- Une saisie invalide ne plante jamais et ne change pas la valeur : message français en ligne, retour à la valeur précédente.
- Une ligne de conséquence (`SetHint`) n'affiche que ce que le code existant calcule déjà ; ne pas inventer de règle de jeu.
