# Refonte de l'interface

Cible : Galaxy Z Fold du propriétaire. Écran déplié mesuré sur ses captures d'origine : **2448 x 1848** (les images à 2212 x 1670 sont des aperçus réduits). Le menu latéral y mesurait 512/2212 de la largeur pour 214 unités : il joue avec la taille d'interface « petite » (924 x 698 unités). En taille normale le même écran fait 832 x 628 unités.
La mise en page dépend de la place disponible (`LayoutPlan`), jamais d'une taille d'écran précise ; le harnais la contrôle à 2448 x 1848 et 2212 x 1670, en interface normale et petite, plus plié et paysage.
Les règles mesurables et leur contrôle CI sont dans `docs/UI_REGLES.md` et `docs/UI_AUDIT.md` (agent AUDIT). Les briefs par groupe d'écrans sont dans `docs/UI_MIGRATION.md`.

## 1. Diagnostic (code lu au commit f18c959b)
- 28 pages, 1 écran par `case` dans `TouchlineApp.Build`, 49 ouvertures de fenêtre (`Modal`), 74 menus déroulants natifs, 57 champs numériques, 9 onglets dans la fiche joueur, 8 dans le recrutement.
- `Build()` détruit toute l'interface (`root.Clear()`) ; 92 appels dans l'interface, souvent pour changer un onglet ou un filtre.
- Cause des listes qui remontaient : (a) le menu latéral était recréé à chaque page sans jamais relire sa position ; (b) la position des listes était relue par **rang** et reposée **une seule fois après 35 ms**, donc perdue si la mise en page n'était pas prête, si une liste apparaissait, ou si deux reconstructions se suivaient ; (c) « Continuer » n'était pas dans l'historique, Retour ne ramenait pas à l'écran quitté.
- À la taille normale, le Fold déplié recevait la mise en page « plié » : 628 unités de haut, seuil à 680.
- Sur les captures, en-tête + titre répété + bandeau de chiffres + onglets + filtres occupent 62 % de la hauteur du Marché ; la liste en a 35 %.

Nombre de touches, depuis n'importe quel écran (lu dans le code, saisie de texte non comptée) :

| Tâche | Avant | Coquille livrée | Cible après migration |
|---|---|---|---|
| Avancer d'un jour | 1 | 1 | 1 |
| Jouer le match du jour | 4 (Continuer refuse, Préparer, Entrer, Coup d'envoi) | 3 | 2 |
| Remplacer un joueur | 3, menu à faire défiler | 3 | 3 |
| Faire une offre | 4 | 4 | 3 |
| Prolonger un contrat | 5 | 2 à 4 (tâche de l'accueil) | 3 |
| Lire et traiter un message | 2 | 2 | 2 |
| Fiche d'un joueur | 2, menu latéral requis | 2 partout (loupe) | 2 |
| Observer un joueur | 3 | 3 | 2 (Marché ouvert par défaut) |
| Voir les finances | 1, menu à faire défiler | 2 | 2 |
| Régler une consigne | 3 | 3 | 3 |

## 2. Principes
1. Coquille (en-tête, barre) <= 25 % de la hauteur ; zone de contenu >= 70 % (contrôlé par `film/ui-refonte-*`).
2. Une information, un endroit : pas de titre ni de date répétés, pas de bandeau qui recouvre une liste.
3. <= 2 touches pour le quotidien, <= 3 pour tout le reste.
4. Une liste ne bouge que si le joueur la fait défiler. Nouveau filtre ou nouvel ordre : on lit depuis le début.
5. Réversible sans question (`ToastUndo`) ; `Confirm` seulement pour l'irréversible ou l'argent.
6. Le bouton dit ce qui va se passer (« Au match » le jour J, « Remplacer », « Envoyer l'offre »).
7. Tout en français ; ni URL, ni identifiant, ni date ISO, ni message technique. Les sources vont dans Réglages, Crédits.
8. Cible tactile >= 48 unités, texte >= 12, corps de texte 14.

## 3. Navigation et mise en page
`Core/LayoutPlan.cs` choisit, `Runtime/UI/Kit/ShellUI.cs` construit. Aucun écran ne teste la taille lui-même : il lit `shellPlan`.

| Format | Unités (normal) | Navigation | Contenu |
|---|---|---|---|
| Fold déplié 2448 x 1848 | 832 x 628 | rail 84 : Accueil, Messages, Effectif, Tactique, Match, Mercato, Plus | deux volets |
| Fold plié 1080 x 2520 | 412 x 961 | barre du bas : Accueil, Effectif, Match, Mercato, Plus | un volet, détail en fenêtre |
| Téléphone paysage 2520 x 1080 | 1280 x 548 | rail, en-tête de 72 et boutons de 70 (48 dp) | deux volets |

- En-tête unique : retour, titre et date, loupe, (messages en format plié), action principale.
- « Plus » ouvre tous les menus, groupés, avec récents et recherche ; il se rouvre là où il a été laissé.
- Le menu complet ne répète pas les pages de la barre ou du rail (`MenuCatalog.MenuGroups`) ; la recherche parcourt toutes les pages.
- Noms : une étiquette qui porte un nom de joueur ou de club ouvre sa fiche (`NameLinks`), y compris dans une ligne `ListItem` sans action (classe `tl-item-static`). Une ligne qui a sa propre action la garde : le film `ui-refonte-menus-N` relève, page par page, les noms portés par de telles lignes.
- Fenêtres : `Modal()` rouvert sous le même titre dans la foulée d'une action replace les listes de la fenêtre (`KeepModalScrolls`) ; nommer chaque `ScrollView` d'une fenêtre.
- Retour : ferme la fenêtre ouverte, sinon écran précédent au même endroit.
- Accueil : « À faire aujourd'hui » (urgences toujours visibles, 5 tâches puis « Voir les autres ») et prochain match côte à côte.
- Gestes rapides (`Core/Management/TodayDesk.cs`, `TodayQuickRow`) : sous une tâche, un bouton par décision possible sans ouvrir l'écran (avis médical, dossier de vestiaire, messages lus, contrat du staff, chantier financé). Argent engagé : `Confirm` avec le montant. Une tâche sans règle sûre par défaut (offre, prêt, promesse, contrat de joueur) n'a pas de geste : y brancher `TodayQuicks` et `ResolveToday` quand la règle existe. Film `ui-refonte-aujourdhui-N` (`Editor/CiUiToday.cs`).

## 4. Système de design
Jetons dans `Resources/UI/Kit.uss` : espacements `--kit-space-1..5` (4, 8, 12, 16, 24), textes `--kit-text-meta/body/title/page` (12, 14, 16, 20), `--kit-touch` (48), rayons (10, 14). Couleurs : jetons `--tl-*` de `TouchlineTheme.uss` ; citron = action ou actif, rouge = urgent, orange = attention, bleu = information, violet = argent.

| Besoin | Composant | État |
|---|---|---|
| Écran avec actions fixes en bas | `KitScreen` | livré |
| Liste et détail | `KitMasterDetail` (détail nul = ouvrir en fenêtre) | livré |
| Bouton icône | `KitIconButton`, `KitIcon` | livré |
| Tâche | `KitTask` | livré |
| État vide avec geste | `KitEmpty` | livré |
| Annuler | `ToastUndo` | livré |
| Carte, ligne, badge, onglets, jauge, paire libellé/valeur | `SectionCard`, `ListItem`, `Badge`, `TabStrip`, `Meter`, `KeyValue` | existants, à garder |
| Défilement conservé | automatique dans `content` (`ScrollKeeper.cs`) ; nommer chaque `ScrollView`/`ListView` | livré |
| Menu de sélection sombre | `PickerSheetUI` de l'agent AUDIT : remplace tout `DropdownField` sans changer les appels | branche feat/ui-audit-1 |
| Champ de nombre | `NumberField` (`docs/UI_SAISIE.md`) : tous les écrans à nombres l'utilisent | livré |

Règles de code :
- changer d'onglet ou de filtre : mettre à jour la zone concernée, pas `Build()` ; `Build()` reste correct (positions conservées) mais coûte une reconstruction ;
- un saut volontaire vers une ligne appelle `CancelScrollRestore()` avant `ScrollTo` ;
- pas de style en ligne sauf valeur calculée ; classes `kit-*` pour le neuf.

## 5. Plan de migration
Priorité = fréquence d'usage x gravité. Taille : S < 150 lignes, M < 400, L au-delà.

| Ordre | Groupe | Taille | Dépend de |
|---|---|---|---|
| 1 | A Mercato (marché, suivis, dossiers, négociation) | L | menu de sélection, champ de nombre, IA transferts |
| 2 | B Effectif, fiche joueur, contrats | M | fix/fiche-joueur-fold |
| 3 | T Tactique | M | fix/tactique-fold |
| 4 | C Messages et conversations | M | |
| 5 | D Calendrier et parcours de match | L | |
| 6 | E Finances, partenaires, direction, infrastructures | M | champ de nombre |
| 7 | F Vestiaire, staff, santé | M | menu de sélection |
| 8 | G Formation, équipes | M | |
| 9 | H Données, statistiques | M | |
| 10 | I Sélection nationale | M | |
| 11 | J Carrière, histoire, succès, réglages, lancement | M | |

A et E partagent `ProfessionalUI.cs` : ne pas les lancer en même temps. B et D peuvent tourner en parallèle de A.

## 6. Risques
- **Étrangleur** : un écran non migré continue d'écrire dans `content` et profite de la coquille. Une PR par groupe, chaque PR est livrable seule ; `main` reste compilable et l'APK possible à tout moment.
- **Parité** : avant de migrer, lister les actions de l'écran ; après, chacune existe (nom `name` conservé) et le parcours du harnais clique dessus.
- **Feuilles de style** : `Touchline.uss` (154 Ko) contient des règles empilées ; ne pas la nettoyer pendant la migration, supprimer les règles d'un écran quand il est migré.
- **Non vérifié** : rendu sur l'appareil réel (encoches, clavier Android ouvert). Le harnais tourne dans l'éditeur, aux tailles réelles.
