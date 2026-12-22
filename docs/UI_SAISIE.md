# Saisie de nombres (NumberField)

Règle : le joueur ne tape jamais un nombre brut dans un champ de texte. Tout nombre saisi passe par `NumberField`
(`unity/Touchline/Assets/Touchline/Runtime/NumberField.cs`), dont la logique pure est dans `Core/NumberInput/` (testée hors Unity,
`Tests/EditMode/NumberInputTests.cs`). Un contrôle automatique (`NumberFieldAuditTests`) fait échouer la CI si `LongField`,
`IntegerField`, `FloatField`, `Slider`, `SliderInt` ou un `TextField` à libellé numérique réapparaît dans `Runtime/`.

## Ce que fait le composant
- Valeur affichée en français avec unité : `1,01 M€`, `150 k€`, `3 ans`, `35 %`, `28 jours`, `Aucune` pour 0 si on le demande.
  Sous la valeur : la valeur exacte (`1 005 246 €`) ou « Toucher pour saisir ».
- Boutons − / + de 56 px, pas selon l'ordre de grandeur (1, 2 ou 5 fois la dizaine inférieure : 5 à 10 % de la valeur), appui long
  qui accélère (1 pas, puis jusqu'à 10 pas par tick). Les valeurs tombent sur des valeurs rondes.
- Curseur de 48 px de haut sur [min, max], bornes affichées dessous, repère « recommandé » (trait bleu + légende), accroche des
  valeurs rondes et du repère. Plage large en euros : échelle courbe (carré ou cube) pour rester maniable.
- Puces de préréglage : repère (« Proposition », « Valeur estimée »...), « -10 % » et « +10 % » autour du repère, « Aucune »,
  puces propres au champ, « Max ».
- Saisie directe en touchant la valeur : clavier numérique Android, raccourcis `1,2m`, `1.2M`, `800k`, `1 200 000`, `150 k€`,
  `45 000 euros`, virgule ou point décimal, boutons « k » et « M » à côté du champ. Texte invalide ou hors bornes : message
  français en ligne et retour à la valeur précédente. Jamais d'exception.
- Durée et petits choix en boutons segmentés (`Segmented()`), échelle nommée (mentalité : `WithLabels`).
- Primes en euros ou en pourcentage d'une base (`PercentOf(() => montantAnnuel)`) : bascule « En euros / En % du montant annuel ».
- Ligne de conséquence (`SetHint(texte, ton)`) : le code appelant y met ce que le jeu sait déjà calculer (risque de retrait d'un
  sponsor, fourchette de l'agent, masse salariale après contrat, trésorerie après remboursement). Aucune règle n'est inventée.
- Aucun libellé tronqué, pas de défilement horizontal : tout passe à la ligne (puces, segments, libellés).
- `value` assigné par le code n'est ni arrondi ni borné (les tests de fumée peuvent forcer une valeur invalide) ; seules les
  actions du joueur sont bornées. Une valeur hors bornes s'affiche en orange avec son motif.

## Utilisation
```csharp
var spec = NumberSpec.Euro(0, NumberStepping.NiceCeiling(5000000)).Recommend(proposition, "Proposition").Zero("Aucune");
var champ = new NumberField("Montant annuel", spec) { value = proposition, name = "sponsor-amount-0" };
champ.RegisterValueChangedCallback(e => ...);   // e.newValue est un long ; champ.intValue pour un int
champ.SetHint("Risque de retrait 12 %", "warn"); // tons : null, "ok", "warn", "bad"
parent.Add(champ);
```
Fabriques : `NumberSpec.Euro / Years / Days / Percent / Count(min, max, suffixe)`. Options : `Recommend`, `WithStep`, `Zero`, `Preset`,
`NoRelative`, `NoMax`, `Proportional` (Count à grandes valeurs), `WithLabels`. Sur le champ : `Segmented(fill)`, `PercentOf`, `SetSpec`,
`SetRecommended`, `SetHint`, `ShowMessage`. `NumberStepping.NiceCeiling(n)` donne un plafond rond (1, 2 ou 5 x 10^k).

## Inventaire des champs numériques (avant migration : 59 champs, 19 écrans)
| Écran (code) | Champs | Après |
|---|---|---|
| Négociation transfert et prêt entrant (`ProfessionalUI.TransferDialog`) | indemnité, salaire mensuel, durée, prime de présence, clause libératoire, part du salaire du prêt (%), durée du prêt (jours), option d'achat, obligation d'achat, apparitions, part payée à la signature (%), échéances | NumberField (repères agent, hint fourchette) |
| Prêt sortant (`ProfessionalUI.YouthLoanDialog`) | part du club d'accueil (%), indemnité, durée (jours), option, obligation, apparitions | NumberField |
| Renouvellement (`ManagementDepthUI.ContractDepthDialog`) | salaire, durée, primes de présence, de but, de clean sheet, de signature, hausse annuelle (%), clause libératoire, indemnité minimale division supérieure | NumberField (hint masse salariale) |
| Promesse de renfort (`ManagementDepthUI.SigningPromiseDialog`) | note minimale | NumberField |
| Vente d'un joueur (`RecruitmentWorkspaceUI.SaleNegotiationDialog`) | prix demandé | NumberField |
| Staff : offre (`StaffUI.StaffDialog`) | salaire mensuel, durée | NumberField |
| Staff : délégations (`StaffUI`) | plafond hebdomadaire d'observation | NumberField |
| Partenaires (`SponsorshipUI.SponsorOfferCard`) | montant annuel, durée (curseur), bonus titre, Europe, maintien | NumberField (€ ou % du montant, risque de retrait) |
| Finances, dette (`ProfessionalUI`) | montant remboursé | NumberField |
| Finances, billetterie (`ProfessionalUI.FinanceTicketControls`) | prix moyen du billet | NumberField |
| Recrutement, filtres (`RecruitmentWorkspaceUI`) | âge min, âge max, valeur max, salaire max | NumberField |
| Recrutement, mission du recruteur (`ScoutingWorkspaceUI`) | âge min, âge max, valeur max, salaire max, observations | NumberField |
| Recrutement, affectation (`ScoutingDepartmentUI`) | âge maximal | NumberField |
| Recrutement, analyse (`RecruitmentIntelligenceUI`) | minimum de l'attribut (curseur) | NumberField |
| Éditeur de données, joueur (`DataEditorUI`) | note, potentiel (curseurs) | NumberField |
| Éditeur de données, club et création (`DataEditorUI`) | capacité du stade (x2) | NumberField (Count proportionnel) |
| Paramètres, volumes (`ProfessionalUI`, `GameAudio`) | hymnes, ambiance, effets, musique des menus (curseurs) | NumberField en % |
| Tactique (`TacticsDepthUI`) | mentalité (curseur 0 à 4) | NumberField segmenté, échelle nommée |

Hors champ (texte, pas un nombre) : noms de carrière et de sauvegarde, recherches de joueur, de club, de staff et du menu, nom d'un plan de
match, couleurs `#RRGGBB` et noms de stade de l'éditeur. Les infrastructures, le budget du conseil et les demandes de budget se règlent
par boutons de montants fixes (aucune saisie).

## Tests et preuves
- Core : `Tests/EditMode/NumberInputTests.cs` (formats français, raccourcis 1,2m / 800k / 1 200 000, pas selon l'ordre de grandeur,
  bornes, arrondis, valeurs invalides, échelle du curseur, puces), exécutables sans Unity : `cd tools/CoreTests && TOUCHLINE_ASSETS=<chemin Assets> dotnet run -c Release -- NumberInput`.
- Audit : `Tests/EditMode/NumberFieldAuditTests.cs` (aucun champ brut dans `Runtime/`, liste d'exceptions vide et décroissante).
- Films d'interface avant/après à la résolution réelle du Fold déplié (2212x1670), plié et paysage téléphone : parcours du workflow `film/`
  (`CiUiScreens`), écrans de négociation, partenaires, contrat.
