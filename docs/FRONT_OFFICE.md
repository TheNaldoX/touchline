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

## Retours sur le jeu
- Confiance du conseil : résultats, humeur des supporteurs, titres, élections ; elle commande budgets et licenciement.
- Revenus : boutique, sponsors, naming, tournées, billetterie (via l'affluence).
- Humeur des supporteurs : affluence ; elle alimente un peu `supporterTrust`.
- Titres : ville, supporteurs, conseil, abonnés, réputation, fortune du manager.

## Limites connues
- Les noms de président, de partenaires de naming et les destinations de tournée sont fictifs.
- Le statut « club de membres » est simulé (empreinte stable de l'identifiant), pas sourcé.
- Les passes décisives ne sont pas suivies (aucune donnée dans les événements de match).
- Écran UI compilé par la CI Unity, non essayé sur appareil.
