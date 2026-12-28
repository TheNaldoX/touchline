# Front Office (Direction)

Couche hors terrain du manager : elle relie les décisions du club (conseil, stade, supporteurs, revenus annexes, vie du club) au reste du jeu. Conception originale, inspirée par l'idée des mods « front office » de Football Manager ; aucun code ni donnée repris.

## Principes
- Logique pure dans `Core/FrontOffice/` (sans Unity). Écran UI Toolkit : `Runtime/FrontOfficeUI.cs`, page « Direction » (menu Construire le club).
- Tout l'état tient dans `Career.frontOffice` (`FrontOfficeState`), sérialisé avec la carrière. Ancienne sauvegarde : `EnsureFrontOffice` crée l'état et remplit les valeurs par défaut (chaînes vides traitées comme absentes).
- Aléatoire : générateur à graine propre à l'état (`FrontOfficeRng`, graine dérivée de `life.seed` à la création). Deux tick mensuels sur la même sauvegarde donnent le même résultat (testé).
- Étend l'existant, ne le double pas : confiance du conseil = `life.boardTrust` ; capacité et prix = `world.capacity` / `world.ticket` ; sponsors = `world.sponsors` ; titres = `world.honours` ; prêts = `OutgoingLoans`.

## Branchements dans le code existant (4 lignes chacun)
| Où | Effet |
|---|---|
| `EnsureLife` | crée/complète l'état |
| `ManagementDay` | tick mensuel `FrontOfficeMonth` ; seuil de licenciement selon la part du capital ; pas de rachat aléatoire si majorité |
| décision des projets d'infrastructure (`CareerManagement`) | `FrontOfficeBoard.Review` à la place de la règle fixe ; le refus explique ce qui bloque |
| `TicketOccupancy` | + `AttendanceBonus` (humeur, réputation, forme, titres), nul pour un club neutre |
| `SetTicketPrice` | réaction immédiate des groupes de supporteurs |
| `CommitFixture` | humeur, forme, affluence, recettes de tournée |
| `RecordWorldMatch` | statistiques individuelles (légendes) |
| `NewSeason` | objectifs de sponsors, solde du stock boutique, élection |

## Fonctions
1. **Conseil et budget** (`FrontOfficeBoard`) : verdict avec blocages (trésorerie négative, réserve, dette > 30 % des recettes, investissements non réglés, confiance minimale selon le projet, plafond de montant). Demande de budget à montant fixe (1, 2 ou 4 % des recettes, moitié en dette, une par 60 jours). Président qui veut vendre (`sellWill`), prise de participation jusqu'à 51 % avec fortune personnelle (épargne mensuelle d'une part du salaire), seuils allégés dès 10 %, licenciement quasi impossible dès 25 %.
2. **Stade** (`FrontOfficeStadium`) : agrandissements, nouveau stade sur 18 mois (mensualités, chantier suspendu sans trésorerie), location pour un club sans terrain, naming 10/15/25 ans (annuité décroissante, prime croissante, colère des traditionalistes), ville cofinançant dans un budget plafonné par mandat de 6 ans. Chaque option a un verdict (Recommandé, Acceptable, Déconseillé, Impossible) et une raison.
3. **Supporteurs et revenus** (`FrontOfficeFans`) : quatre groupes (ultras, familles, abonnés historiques, loges) avec goûts distincts ; affluence ; abonnés ; boutique (une collection par saison, courbe de ventes mensuelle) ; objectifs de sponsors adaptés au club (rang, ventes de maillots, remplissage) avec bonus à la fin de saison.
4. **Vie du club** (`FrontOfficeClubLife`) : tournées de pré-saison (matchs amicaux neutres, recette par match joué), fondation à fonds propre, un geste mensuel pour la ville.
5. **Légendes** (`FrontOfficeLegends`) : cumul par joueur (matchs, buts, clean sheets, titres, saisons), onze de tous les temps en 4-3-3, podium, temple de la renommée.
6. **Satellites et élections** (`FrontOfficeExtras`) : clubs affiliés (prêts via le circuit existant, part de salaire, refus possible, injection de fonds) ; élections de membres tous les 4 ans avec programme de trois promesses.

## Groupe de clubs (Finances > Groupe)
Règles : `Core/FrontOffice/ClubGroup.cs` (constantes nommées en tête de fichier) ; écran : `Runtime/ClubGroupUI.cs` ; état : `FrontOfficeState.owned` (liste vide dans une ancienne sauvegarde). Les satellites affiliés (point 6) restent ; un satellite racheté devient un club du groupe.
- **Prix** : valeur = 1,2 x recettes + 25 % de la valeur de l'effectif propre (hors joueurs reçus en prêt) - dette, plancher d'un dixième des recettes. Achat à 115 % de la valeur (prime de contrôle), comptant ou en trois versements (40 % puis deux annuités de 30 %, total majoré de 4 %). Revente à 90 % ; cession imposée à 80 %.
- **Accord du conseil** (`ClubGroup.Review`, tous les motifs listés) : 2 clubs détenus au plus ; recettes de la cible au plus à 50 % des nôtres ; prix au plus à 80 % de nos recettes ; trésorerie après versement au moins à 10 % des recettes ; dette sous 30 % ; confiance 60 (55 dès 10 % du capital, sans seuil pour un majoritaire) ; aucun rachat précédent non soldé ; annuité au plus à 6 % de nos recettes ; fair-play financier sans infraction.
- **Multipropriété** : pas de rachat dans notre championnat ni d'un club engagé dans la même compétition européenne. Si un club détenu rejoint notre championnat (montée, descente), cession imposée à l'intersaison. Qualification européenne : deux clubs du groupe dans la même compétition, le moins bien classé descend d'une compétition (ou sort d'Europe), le premier club suivant prend sa place (`ClubGroup.SeparateEurope`, hors saison 2026 dont le tableau est importé).
- **Jeunes placés** : 18 à 23 ans, 6 par club, pendant un mercato, jusqu'à la fin de la saison ; pas de refus ; salaire partagé à 50 % ; rappel à chaque mercato. Un placé joue au moins 70 minutes par match et progresse 1,25 fois plus vite qu'en prêt ordinaire (`ReviewOutgoingLoanAppearances`).
- **Transferts internes** : 90 % de la valeur du joueur, sans négociation, signature immédiate, contrat de 3 ans au salaire actuel ; 3 par saison et par club détenu ; chaque club garde 18 joueurs et 2 gardiens. Vers le club détenu : seulement un joueur du niveau de ses 18 meilleurs, dans son plafond salarial, payé dans la limite de sa trésorerie.
- **Bilan annuel** (début de `NewSeason`, avant le fair-play) : moitié du résultat d'exploitation positif remontée (le club détenu garde 10 % de ses recettes en caisse) ; déficit couvert par le propriétaire tant que sa réserve le permet (le reste devient dette du club détenu et baisse sa valeur) ; sponsors et boutique communs + 1,5 % des recettes du club détenu ; frais de structure - 1 %. Un solde négatif s'ajoute aux dépenses comptées par le fair-play de la saison. Apport en capital : 5 % des recettes du club détenu, dette remboursée d'abord.
- **Limites** : le groupe appartient au club, pas au manager (perdu en changeant de club) ; les clubs de l'IA ne rachètent personne ; les coupes nationales ne sont pas concernées par la multipropriété ; le résultat des clubs de l'IA est proche de zéro, donc les remontées sont rares : le groupe sert surtout au sportif.
- **Équilibre mesuré** (5 saisons, `--manager --group` contre `--manager`, 2026-12-28) : grand club (360, recettes 793 M€) deux clubs rachetés 16,5 M€, trésorerie 211 contre 227 M€ après un an, solde annuel + 0,05 à + 0,46 M€ par club, valeur de revente 9,1 M€ pour 16,5 M€ payés après 5 ans, jeunes placés + 1,9 point ; club moyen (176) un club à 4,0 M€, trésorerie 12,9 contre 15,7 M€ après un an, solde annuel proche de 0 ; petit club (995, 15 M€) un club à 2,6 M€ en trois versements, trésorerie 2,5 contre 3,4 M€ après un an puis 1,6 contre 1,3 M€ après 5 ans, sans dette, jeunes placés + 2,4 points. Un rachat ne rapporte pas d'argent : il coûte son prix, que la revente ne rend qu'en partie.
- **Contrôle** : `tools/SeasonSim -- 5 <club> --manager --group` (rachat dès l'accord, placements, un transfert interne par saison, bilan par saison) ; `--group-flip` revend chaque fin de saison. Tests `ClubGroupTests`. Film `ui-refonte-groupe-N` (`Editor/CiUiGroup.cs`).

## Retours sur le jeu
- Confiance du conseil : résultats, humeur des supporteurs, titres, élections ; elle commande budgets et licenciement.
- Revenus : boutique, sponsors, naming, tournées, billetterie (via l'affluence).
- Humeur des supporteurs : affluence ; elle alimente un peu `supporterTrust`.
- Titres : ville, supporteurs, conseil, abonnés, réputation, fortune du manager.

## Économie
- Salaire du manager : recettes / 4000 par semaine (2 500 € minimum). Fortune : 40 % du salaire épargné chaque mois, prime de signature (6 mois de salaire à l'arrivée dans un club), prime d'objectif atteint (3 mois), prime de titre (12 mois).
- Coûts de stade : prix par place x facteur de réputation (0,8 à 1,2) ; durée des chantiers étalée pour que la mensualité reste proche de 1,5 % des recettes (jusqu'à 48 mois), sinon l'option est déconseillée. Naming, tournées et prix des maillots suivent la réputation ; abonnés et sponsors suivent la taille du club.
- Dividende : au-delà d'une réserve de 25 % des recettes, le conseil verse en fin de saison 60 % de l'excédent aux actionnaires (sauf majorité du manager), et 30 % de l'excédent s'ajoute au plafond de transferts de la saison (`FrontOfficeBoard.Surplus*`). Cause de l'ancienne dérive (`SeasonSim --ledger`, grand club) : ni revenus ni transferts, mais la masse salariale qui s'effondre en jeu passif (contrats non renouvelés, effectif de 30 à 15 joueurs : salaires chargés 48 % puis 29 % des recettes) sans aucun achat, alors que les plafonds de salaires (55 % des recettes) et de transferts (12 %) restent inutilisés.
- Contrôle : `tools/SeasonSim -- 5 <club> [--ledger] [--trust]` (écritures annuelles par libellé, bilan mensuel du conseil). Jeu passif, trésorerie après 5 saisons (avant, après) : petit club 995 19,1 puis 7,3 M€ ; moyen 176 86,8 puis 26,0 M€ ; grand 360 1155 puis 391 M€ (recettes 840 M€ : sous 0,5 x recettes). Aucune dette ni faillite, aucun club de la simulation en trésorerie négative. Test `FiveYearsOfNeutralPlay...` et `SurplusBeyondTheReserve...`.
- Licenciement en jeu passif : l'objectif du conseil dépend de la taille (60 % rang de recettes, 40 % rang de l'effectif dans la division, `EnsureBoardObjective`) ; un objectif atteint ne coûte aucune confiance (test). Les licenciements vers la 4e et 5e saison viennent d'un effectif qui se vide sans renouvellement (force top 14 de 67 à 58) et d'un classement de 2 à 4 places sous l'objectif, pas d'un objectif trop haut. La réputation du manager n'entre pas dans l'objectif.

## Limites connues
- Les noms de président et les destinations de tournée sont fictifs. Les partenaires (naming compris) sont des marques réelles citées en texte, avec des montants simulés : voir « Partenariats ».
- Le statut « club de membres » est simulé et non sourcé : la base n'a pas de champ de propriété, seulement `ClubData.country`. Le pays fixe la part de clubs de membres (Allemagne et Argentine 75 %, Portugal et Autriche 50 %, Espagne et Suisse 25 %, ailleurs 10 %, pays inconnu 25 %), l'empreinte stable de l'identifiant désigne lesquels. À remplacer par un champ de propriété sourcé si la base en reçoit un.
- Passes décisives et notes viennent de `PlayerStats` (club du manager : moteur ; autres clubs : lignes estimées à partir du score, voir MANAGEMENT_DEPTH.md).
- Écran UI compilé par la CI Unity, non essayé sur appareil.

## Partenariats (feat/maillots-sponsors)
- Données : `Resources/Data/kits-2026-27.json`, généré par `tools/Kits/build_kits.py` (relancer après modification de la table). Sponsors, sponsor de manche et équipementier 2026-27 : tableaux « Personnel and kits » de Wikipédia (consultés le 2026-12-14, URL par club dans `source`). Couleurs domicile : couleurs traditionnelles (42 clubs marqués « estimées ») ; extérieur et gardien : estimés par règle de contraste. Aucun logo, blason, police ni image. Clubs hors fichier : `KitCatalog.Estimated` (couleur `ClubData.color`, source « estimé »).
- Chargement : `TouchlineCatalogue.Load` (Unity) et `tools/SeasonSim` remplissent `KitCatalog.Shared` ; le Core ne lit aucun fichier.
- Mécanique (`Core/Commercial/`) : `SponsorMarket` (valeur = part des recettes du jeu par emplacement x réputation x audience x forme ; parts calées sur des montants réels cités dans le fichier), `SponsorBrands` (marques réelles par pays, niveau et portée ; loi Évin pour les clubs français, pas de paris sportifs sur la face du maillot en Premier League), `CareerSponsorship` (contrats de départ = partenaires réels du club, échéance simulée de 1 à 3 saisons ; tick mensuel : renouvellement par le partenaire dans les 180 derniers jours, offres concurrentes valables 21 jours ; négociation avec bonus titre/Europe/maintien, exclusivité sectorielle, clause de relégation ; retrait selon le dépassement du budget de la marque et le nombre de tours ; résiliation à 50 % de l'annuité par année restante). Graine propre (`world.sponsorSeed`) : la suite aléatoire de la carrière n'est pas modifiée.
- Budget : un contrat signé remplace la part implicite de l'emplacement (`SponsorMarket.ReferenceValue`) dans `RecurringAnnualIncome` ; les contrats de départ sont donc neutres (test `StartingContractsAreNeutralForTheBudget`).
- Affichage : `Career.CurrentKits` (texte du sponsor actif dans `KitSpec.sponsorText`/`sleeveSponsorText`), `Career.StadiumDisplayName`, `Career.MatchBannerTexts` (textes des panneaux 3D, à brancher par le rendu du stade). Écran : Finances > Partenaires (`Runtime/SponsorshipUI.cs`) ; QA : branche `qa/sponsor…`.
