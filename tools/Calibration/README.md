# Calibration du moteur

Simule des matchs complets (2 × 45 min, règles professionnelles) **sans Unity**, en compilant
directement `unity/Touchline/Assets/Touchline/Core`, puis compare les moyennes par match aux
fourchettes de `AGENTS.md`.

```
cd tools/Calibration
dotnet run -c Release -- 200 1
```

Arguments : nombre de matchs (200), graine (1), chemin de `database.json` (trouvé automatiquement).
Les affiches sont tirées au hasard entre clubs jouables d'un même championnat de 1re division.
Même graine = mêmes matchs : comparer toujours avant/après avec la même graine.

Prérequis : SDK .NET 8. Environ 1,3 s par match et par cœur.

## Audit des consignes

`dotnet run -c Release -- --tactics 200 1 tactical-audit.csv`

Compare sept consignes sur les mêmes 200 affiches et graines, soit 2 800 matchs.
Une seule consigne change à la fois (0,2 contre 0,8 ; missions des milieux défense/attaque).
Formation, onze et adversaire sont identiques ; l'IA adverse reste active. Mesures du club
dirigé à domicile : largeur, ligne, pressing, passes, précision, tirs, xG, condition et buts.
Le CSV conserve chaque résultat, sans écraser un fichier existant. La sortie console donne
la moyenne des différences appariées et un intervalle approximatif à 95 %. « Non concluant »
ne signifie pas absence d'effet. Intervalles exploratoires, sans correction des comparaisons
multiples ; ce n'est ni une promesse de victoire ni une validation sur toutes les formations.
Une erreur de simulation interrompt l'audit au lieu d'exclure silencieusement un match.

Les colonnes « Profondeur adverse » suivent chaque passe en profondeur de l’adversaire
jusqu’à sa première issue : contrôle, hors-jeu, interception contrôlée, déviation,
contrôle manqué, sortie, ballon non maîtrisé, interruption ou vol inachevé à la pause/fin.
Elles sont exprimées par match, pas en pourcentage. Leur somme doit correspondre au
nombre de passes en profondeur adverses ; sinon l’audit échoue. Le suivi lit chaque
pas physique sans modifier le moteur ni consommer de hasard. Un contrôle réussi ne
prouve ni un tir ultérieur ni une occasion dangereuse : ce sont des issues immédiates,
pas une attribution causale des buts à une consigne.

Les colonnes « Après réception » prolongent chaque contrôle pendant cinq secondes
au maximum, jusqu’au premier tir, nouvelle passe, possession adverse, ballon contesté,
arrêt de jeu ou fin de période. « Sans action après 5s » ne signifie pas joueur immobile :
il peut conduire ou préparer un geste. La somme de ces issues doit égaler les contrôles.
Deux compteurs décrivent la position au contrôle : distance au but supérieure à25m,
et au moins deux adversaires de champ plus avancés vers leur propre but. Ce dernier
compteur est longitudinal, pas une mesure de la fermeture effective du couloir de tir.

Une sélection facultative évite de rejouer les consignes inchangées :
`dotnet run -c Release -- --tactics 200 1 ligne.csv Ligne`

Pour examiner la hauteur de ligne dans un contexte fixé, sélectionner explicitement
`LigneContre` (contres activés dans les deux variantes) ou `LignePressing`
(pressing à 0,8 dans les deux variantes). Seule la ligne varie de 0,2 à 0,8.
Ces expériences ne font pas partie du lancement par défaut. Même graine et mêmes
affiches permettent une comparaison avec `Ligne`, sans attribuer au seul réglage
de ligne les effets d'une autre consigne. Exemple :
`dotnet run -c Release -- --tactics 200 1 contexte.csv LigneContre,LignePressing`
ou `"Ligne,Rythme"`. Les affiches et graines restent identiques à l'audit complet.
Le rapport général distingue les favoris à domicile/à l'extérieur, donne un intervalle
binomial de Wilson à 95 % et mesure l'écart buts–xG apparié. Ces intervalles décrivent
l'échantillon simulé, pas l'exactitude des données ni la validité du moteur dans le football réel.

## Rôles, consignes de frappe/risque et coups de pied arrêtés

`dotnet run -c Release -- --roles 200 1 st-poacher,corner-near`

Joue les affiches une fois sans changement (référence), puis une fois par variante appliquée au
club qui reçoit (4-3-3) : mesures appariées du joueur au poste concerné (position moyenne, tirs,
passes, centres, distance, pressing, sorties du gardien…), de l'équipe, et des séquences après
corner ou coup franc. Variantes : `Variant` dans `RoleAudit.cs`.

## Courbe force → résultat

Le rapport principal ajoute un tableau par écart de niveau (moyenne des 14 meilleurs ratings
initiaux de chaque équipe, échelle 0-99) : classes 0–3, 3–6, 6–10, 10+ points
(`StrengthBuckets.Lower`). Il donne victoires/nuls/défaites du favori, buts et xG du favori et de
l'outsider, et le rapport buts / xG. Garde-fous visés : équilibré 38–45 % de victoires du
favori et 25–30 % de nuls ; favori net (6–10) 55–65 % ; grand écart (10+) 70–80 %. Un seul
lot de 200 matchs est bruité (±7 points par classe) : cumuler au moins cinq graines.

## Consignes à niveau égal

`dotnet run -c Release -- --matchup 100 1 sortie.csv [Ligne,Pressing,…]`

Affiches entre équipes d'un même championnat à moins de 1,5 point d'écart ; une seule consigne
du club dirigé passe de 0,2 à 0,8 (Mentalité, Pressing, Ligne, Largeur, Rythme, Passes, Contre),
le reste est neutre. Mêmes affiches et graines pour les deux variantes : écarts appariés avec
IC95 sur buts pour/contre, xG, tirs, possession, passes, centres, passes en profondeur subies,
hors-jeu adverses, récupérations, fautes, condition finale et distance. Aucune consigne ne doit
dominer : l'écart de différence de buts entre 0,2 et 0,8 doit rester sous ~0,4 but. Variable
`MATCHUP_RANGE="0.5,0.8"` pour comparer à la valeur par défaut.

## Diagnostic `--diag`

`dotnet run -c Release -- --diag 200 1` mesure, sans modifier le moteur ni consommer de hasard, des situations ciblées :
centres et attaquants libres dans la surface, dispersion de la ligne, compacité, et deux lignes ajoutées avec l'un-contre-un :

- **Réceptions derrière la ligne** : ballon contrôlé sur une passe, receveur à plus de 20 m de son but, but vu sous un angle d'au moins 0,15 rad, dans la largeur de la surface (20 m),
  aucun défenseur de champ entre lui et le but. Part des réceptions suivies d'un tir du receveur dans les 5 s (cible : 50–70 %), buts, et première issue
  (tir, passe, balle perdue, conduite sans tir). Peu d'événements par match (≈ 0,1–0,2) : cumuler plusieurs graines avant de conclure.
- **Remises en jeu par cause (touches, corners)** : état du ballon avant la sortie (vol de dégagement, ballon libre issu d'une passe, d'un duel, d'une rentrée…), nombre et part de ballons libres sortant en touche, selon l'événement associé et la vitesse.

`--press [matchs] [graine]` : adversaire le plus proche du porteur et son intention (`PRESS_DETAIL=1` : presseur engage, cadre, zone de but). `--jockey-match` : mesure du test `JockeyTests` sur son match.

## Calage des temps forts

`dotnet run -c Release -- --highlights 24 1 [Highlights|KeyMoments|Extended] [vitesse=1] [chrono calme=60]`

Regarde les mêmes affiches à travers `Runtime/MatchBroadcast.cs` (compilé ici tel quel), image par image à 60 Hz.
Donne le délai entre l'ouverture du direct et le tir, la part des tirs dont l'action a commencé avant l'ouverture
(début d'action : dernier changement de possession ou dernière remise en jeu, contexte plafonné à 8 s), les retours
au tableau de bord trop courts pour être lus et la durée du match à l'écran. Voir `docs/TEMPS_FORTS.md`.
