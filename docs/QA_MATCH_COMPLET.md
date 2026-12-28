# QA match complet

Etat : deux parcours emulateur lus (`qa-matchcomplet-1` et `-2`, passe pliee seulement) et une passe animation sur films. Aucun match complet n'a encore ete regarde de bout en bout : mi-temps, remplacements et 2e mi-temps sont joues hors affichage (budget de temps).

## Sources et limites
- Films existants de la branche `films` (`CiMatchFilm`, pas de temps fixe 1/30 s, vitesse x1, camera `follow` rapprochee et `broadcast` 960x540). Ce ne sont pas des captures du Galaxy Fold.
- Les films dates de plusieurs jours (`anim7a-arret-court-haute`, `goal-anim3`) precedent des changements de main : constats a confirmer.
- La camera `follow` est celle du harnais : ses pertes de cadrage (ex. an3 images 52-60) ne sont pas un bug du jeu.
- Rendu logiciel : ni les 10 fps, ni 2212x1670 ne sont verifiables.
- Pas encore filme sur main : demi-tour, but et celebration, replay, tete, reprise apres pause, remplacement. `CiMatchFilm` couvre engagement (`-start1`), demi-tour (`turn`), duel, arret, but (`goal`, replays coupes), arrets de jeu (`idle`) ; il ne couvre ni replay, ni pause, ni remplacement.

## Animation (sequence, image, symptome)
| id | sequence (film, images) | symptome | cause probable | fichier suspect | gravite | attribue |
|---|---|---|---|---|---|---|
| A1 | an3-apres-court-start1, 37-40 ; passe vers 90-92 | le ballon part 2 a 3 images avant le contact du pied | contact du clip (ClipContact) decale (hypothese) | PlayerMecanimMotion | haute | aebe7da1 |
| A2 | an3, 42-50 et 93-104 ; anim7a, 19-22 | jambe de frappe figee en l'air 0,3 a 0,4 s | clipTime bloque en fin de clip (hypothese) | PlayerMecanimMotion (SetTime) | haute | aebe7da1 |
| A3 | an1-a2-duel, mn2-apres-start300, mt1-* (metrics.txt) | pieds qui glissent au controle : moyenne 1,9 a 4,1 m/s (course : 0,08) | clip de controle sur racine en mouvement | PlayerView | haute | aebe7da1 |
| A4 | an1-a2-duel, image 18 (metrics.txt) | pied qui glisse au tacle, max 11 m/s | idem | PlayerView | moyenne | aebe7da1 |
| A5 | anim7a-arret-court-haute, 62-76 | deux coequipiers s'interpenetrent | separation insuffisante (a confirmer sur main) | MatchSimulation (deplacements) | haute | a780c875 |
| A6 | an3, 10-33 | pivot d'environ 180 deg sur place au coup d'envoi, pieds qui ripent | rotation sans pas | PlayerView / moteur | moyenne | a780c875 |
| A7 | image 0 de 7 films broadcast | pelouse entierement blanche | ressources non pretes au premier rendu ? (a verifier en jeu) | eclairage / sondes | a verifier | aebe7da1 |
| A8 | anim7a broadcast, 25-28 | plongeon : debout a horizontal en 3 images (0,1 s) | fondu d'entree court | KeeperBodyMotion.cs | basse | aebe7da1 |

Mesures (metrics.txt) : rotation max 357 deg/s (pas de saut de rotation de plus de 12 deg par image) ; les pics d'a-coup aux images 4-10 sont le demarrage de la mesure.

## Interface (captures de l'utilisateur, avant corrections)
| id | symptome | gravite | attribue |
|---|---|---|---|
| U1 | pas d'ecussons dans le bandeau score | haute | a780c875 (fix/match-bugs-1, non fusionne) |
| U2 | vestiaire : tetes detachees, coach devant les numeros, bouton Passer masque | haute | a780c875 (fix/match-bugs-1) |
| U3 | transition : bandeau cyan fige a mi-ecran | haute | a780c875 (fix/match-bugs-1) |
| U4 | contour sombre autour des joueurs | haute | aebe7da1 (fix/perf-match-1, taches de contact) |
| U5 | etiquettes de noms empilees (sans recouvrement, verifie par a780c875) | basse | a780c875 |
| U6 | barre du bas a 8 boutons | basse | a780c875 |
| U7 | bande d'ombre sur la pelouse, camera collee aux tribunes | moyenne | a780c875 / aebe7da1 |
| U8 | 10 fps signales en match (non mesurable en CI) | haute | aebe7da1 (fix/perf-match-1) |

## Journal Unity et match complet
A completer apres le run `qa/matchcomplet-1`.

## Parcours emulateur `qa-matchcomplet-1` (run 50931026243)
APK anterieur aux PR #367 (defilement), #369 (perf, contour) et #368 (logos, vestiaire, non fusionnee) : les constats correspondants sont des constats « avant ».

- Deplie (720x616) : application morte avant `TL_QA_START` (45 s), sans trace de plantage Unity ; cause non etablie (demarrage de l'emulateur probable, non verifie). Aucune donnee de match depliee. Le script relance desormais une fois.
- Plie (302x772) : parcours termine (`ok`, 524 s), mais budget epuise a la 15e minute de jeu : mi-temps, banc, remplacements, 2e mi-temps et fin de match jouee hors affichage. 48 captures de match. Score final 1-2 (simule).
- Fluidite emulateur (rendu logiciel, non representative du Fold) : p50 1,8 i/s, p5 0,6, max 6,5 s ; pics a `match-start` (5,5 s) et `fulltime` (6,5 s, 225 Mo alloues).
- Planches : branche `films`, `films/qa-matchcomplet-1/` (`folded-<nom>.png`, `folded-screens-sheet.jpg`, `folded.mp4`).

## Top bugs du parcours plie (gravite x frequence)
| id | minute / ecran | symptome | capture | cause probable | fichier suspect | gravite | attribue |
|---|---|---|---|---|---|---|---|
| M1 | 1', 5', 8', 12' | un tiers bas de la vue 3D est une dalle grise (hors stade ou toit de la tribune proche) | t-1-05-7-n019, ev-save-1-08-8-n031, t-1-12-47-n041, ph-corner-1-15-5-n047 | camera portrait placee derriere ou sous la tribune proche | BroadcastFraming.cs, MatchArena | haute | a780c875 |
| M2 | tout le match | titre d'etat en colonne d'un mot par ligne (« SUIVI DU MATCH - CHRONO x60 » sur 6 lignes) | t-1-00-25 et suivantes | libelle compresse entre les boutons en plie | MatchBroadcastUI.cs | haute | a780c875 |
| M3 | Bureau, Effectif, Tactique, Calendrier | titre d'en-tete tronque (« Cale... », « Effe... », « Tact... »), barre de raccourcis coupee (« nances & partena ») | Calendrier, Effectif, Tactique, bureau | largeur 302 px non prevue (l'emulateur est plus etroit qu'un Fold) | TouchlineApp (en-tete, barre) | moyenne, a verifier sur Fold | a780c875 |
| M4 | interview, vestiaire, toute la partie | erreur Unity « Can't add component because class 'SphereCollider' doesn't exist » (console de developpement, invisible en release) | toutes les captures depuis l'interview | code moteur retire, `CreatePrimitive` | InterviewSet.cs, link.xml | basse | corrige (link.xml, a valider) |
| M5 | fin de match | bandeau « FRAPPE 88:19 » encore affiche sur l'ecran de fin, chevauche l'etiquette « Weah » ; moitie basse de la vue vide | ft-1, ft-2 | bandeau non efface au coup de sifflet, cadrage fin | BroadcastPackageUI.cs | moyenne | a780c875 |
| M6 | avant-match | pastilles « MAR », « STR » au lieu des ecussons dans le generique | tv-affiche, tv-compo | avant #368 | TvBadge | haute | a780c875 (#368) |
| M7 | avant-match | noms tronques dans la compo TV (« LANGE » pour de Lange, « EGAN-RIL. ») | tv-compo | dernier mot seul, largeur fixe | TvIntro | basse | a780c875 |
| M8 | avant-match | interview : personnage blanc brillant sans visage lisible, texte de sponsor geant derriere | interview, interview-reponse | qualite 0, materiaux, panneau | InterviewSet.cs | moyenne, a verifier | aebe7da1 |
| M9 | causerie | tetes en aplats, buste de l'entraineur devant le banc | vestiaire | avant #368 | ImmersionScenes.cs | haute | a780c875 (#368) |
| M10 | match | joueurs de 10 a 15 px en plie, ballon marque par un cercle seulement ; tribunes en bruit gris (qualite 0) | t-1-07-55, t-1-08-17 | cadrage portrait tres eloigne, qualite basse forcee par le test | BroadcastFraming.cs | moyenne | a780c875 |

Journal Unity (extraits filtres) : aucune exception C# ni NullReference dans les passes ; l'erreur M4 n'apparait qu'a l'ecran. Limite : l'extrait publie est filtre, le journal complet est dans l'artefact du run.
Non couvert : mi-temps, remplacement, 2e mi-temps, replay de but (aucun but avant la 15e), pause sur replay.

## Parcours emulateur `qa-matchcomplet-2` (run 50943562902)
APK posterieur aux PR #367 et #369, anterieur a #368, #370, #376 et #378.

- Deplie (720x616) : ANR a 77 s, a l'ouverture du match. Cause relevee dans `anr-unfolded.txt` : « Buffer processing hung up due to stuck fence. Indicates GPU hang » (SwiftShader, charge 22). Aucune exception Unity. La relance ajoutee au script ne couvre que la mort avant `TL_QA_START`. Aucune donnee de match depliee ; non attribuable au jeu sans essai sur appareil.
- Plie (302x772) : parcours `ok` (532 s), 30 captures de match, budget epuise au replay du 1er but (08:59). Score final simule 3-1.
- Journal Unity (extrait filtre) : aucune exception ; l'erreur « SphereCollider » (M4) n'apparait plus sur les captures (link.xml corrige).

### Comparaison passe 1 / passe 2 (rendu logiciel, a titre indicatif)
| mesure | passe 1 | passe 2 |
|---|---|---|
| fps p50 / p5 | 1,8 / 0,6 | 1,3 / 0,6 |
| pire a-coup | 6 467 ms (fin de match) | 6 767 ms (fin de match, 230 Mo alloues) |
| lancement du match, pire image | 5 467 ms | 4 133 ms |
| erreur a l'ecran | SphereCollider | aucune |

Matchs, scores et charge de la machine different : ces chiffres ne prouvent ni gain ni regression de #369.

### Etat des bugs M1 a M10 sur la passe 2
- Toujours visibles : M1 (dalle grise en bas de vue, t-1-05-50-n018), M2 (titre d'etat en colonne), M3 (titres d'en-tete tronques, ecrans anterieurs a #370), M5 (bandeau « FRAPPE 89:59 » sur l'ecran de fin, ft-1), M6, M9 (avant #368).
- Corrige : M4.

### Nouveaux constats (video `folded.mp4`, captures)
| id | moment | symptome | cause probable | fichier suspect | gravite |
|---|---|---|---|---|---|
| R1 | replay du but, 08:59 | titre « REPLAY DU BUT » en colonne d'une ou trois lettres, bouton « Options » renvoye sur une 2e ligne : la vue 3D saute vers le bas | barre trop etroite en plie (voir M2) | MatchBroadcastUI.cs | haute |
| R2 | replay, 2e plan (video) | plan presque entierement derriere un mur ou un panneau a gauche | camera de replay dans le decor | GoalReplayCamera.cs | moyenne |
| R3 | celebration (video) | un joueur passe devant la camera et remplit la vue (flocage « HOJBJERG ») | pas d'evitement des joueurs | MatchArenaCeremony | moyenne |
| R4 | celebration (video) | joueurs qui s'interpenetrent dans le regroupement | pas de separation pendant la ceremonie | MatchArenaCeremony | moyenne |
| R5 | replay et celebration | grands trous noirs dans les angles de tribune, gradins gris sans public (qualite 0 imposee par le test) | decor entre les tribunes, qualite basse | stade | a verifier en qualite moyenne |
| R6 | apres avance rapide | bandeaux de buts et de frappes anciens rejoues un a un sur la celebration apres le coup de sifflet | file de bandeaux non videe ; provoque ici par l'avance rapide du harnais | BroadcastPackageUI.cs | basse, a confirmer en jeu |

### Non evaluable sur l'emulateur
Gardien (aucun plongeon filme de pres), teleportation et reprise apres pause : a 1,3 i/s et en x5, les joueurs sautent forcement d'une image a l'autre. La capture de reprise (`reprise-1-08-28`) montre le tableau de bord, sans anomalie lisible. Pour ces points, seuls les films a pas fixe (`CiMatchFilm`) valent.

## Match entier verifie automatiquement (25 decembre)

Deux audits, sans emulateur ni image :
- Simulation : `cd tools/Calibration && dotnet run -c Release -- --trajectory 60 1` (teleportations, pivots, corps superposes, gardien, durees des reprises).
- Affichage : branche `film/audit-<nom>` (`CiMatchAudit`, 5400 s a 30 i/s, 10 min de calcul), resultat `films/audit-<nom>/audit.txt`. Options `-seed`, `-home`, `-away` comme pour un film.

| Mesure | Avant (main) | Apres |
|---|---:|---:|
| Coup d'envoi apres un but : angle entre le regard vise du tireur et sa passe (mediane, 60 matchs) | 169 deg | 2 deg |
| Coup d'envoi, a l'ecran (moyenne, un match) | 99 deg | 1 deg |
| Tireur ou lanceur qui pivote d'un coup de plus de 60 deg a la reprise, par match | 73 | moins de 0,1 |
| Joueurs l'un dans l'autre pendant un arret, par match | 53 | 53 (1 avec `RestartSpreadEnabled`, coupe) |
| Controle arrete : glissement du pied oppose au ballon (moyenne / mediane) | 1,32 / 0,70 m/s | 0,47 / 0,00 m/s |
| Controle en course : meme mesure | 2,75 / 2,63 m/s | 0,85 / 0,00 m/s |
| Frappe : pied-ballon a la derniere image avant l'impact | 0,07 m | 0,03 m |
| Frappe : avancee du pied avec le ballon, 2 images apres | 0,14 m | 0,25 m |

Audit d'affichage : 176-160, graine 731 ; meme match exactement avant et apres (0-5).

Constats :
- Teleportation : aucune en jeu, avant comme apres. Les seuls sauts de joueurs sont la coupe de la mi-temps.
- Gardien : le ballon touche le corps a chaque arret (0,15 m au plus), ballon tenu a 0,13 m des mains, ecart median de 0,3 m a l'axe ballon-but. Echantillon affiche : 2 arrets. L'allure du plongeon n'a pas ete jugee a l'oeil.
- Reprises : aucune bloquee (touche 18 s, coup franc 27 s, six metres 28 s, corner 35 s, penalty 45 s).
- Apres un but, la camera balayait 54 m du filet au rond central juste avant l'engagement : coupe franche.
- Ballon a la frappe : le contact etait deja exact a l'instant du moteur. Le pied restait ensuite sur le point d'impact pendant que le ballon filait ; il l'accompagne maintenant.
- Reste : 2 tirs par match partent a plus de 45 m/s (tir court sur 0,28 s), 37 frappes en jeu par match tournent le corps de plus de 60 deg.

## Reprise bloquee jusqu'a la mi-temps (26 decembre)

Trouve par `--trajectory 240 3` (nouvelle ligne « reprise bloquee en cours ») : 1 match sur 240 sur main reste fige sur un coup franc de la 41e minute a la mi-temps. Deux causes de meme famille, une place imposee hors du terrain que le joueur ne peut pas atteindre alors que la reprise attend qu'il y soit :
- place du tireur, 0,42 m derriere le ballon, sur un coup franc a moins de 0,12 m de sa propre ligne de but ;
- bout du mur, a 9,6 m du ballon vers le but, sur un coup franc pres de la ligne de but adverse (releve : ballon a 51,0 / -20,6).

Corrige : les deux places sont ramenees sur le terrain (`MatchRestarts.cs`). Garde-fou : une reprise est jouee au plus `RestartMaxWait` (20 s) apres sa duree prevue. Apres : 0 reprise bloquee sur les memes 240 matchs, duree maximale d'un coup franc 27,0 s. Calibration 8x100 inchangee (buts 2,90 / 2,90, tirs 24,90 / 24,98, fautes 20,52 / 20,54, victoire du favori 61,6 / 61,1 %).

## Places ecartees aux arrets (27 decembre, feat/anim-arrets)
`RestartSpreadEnabled` active, sur le moteur de `feat/anim-allure` (`--trajectory 60 1`) : corps superposes pendant un arret 68 -> 1,9 par match (coup franc 0,73, touche 0,47, sortie de but 0,23, corner 0,13, apres un but 0,03), aucune reprise bloquee, durees des reprises inchangees. Calibration 16 graines x 100 : buts 2,85, tirs 25,9, tirs cadres 9,2, corners 8,7, fautes 21,0, jaunes 3,15, penaltys 0,26, hors-jeu 4,6, touches 43,7, reussite des passes 76,1 %, victoire du favori 61,1 % (827 matchs), possession 53,6 %. Sur 8 graines seules le favori sortait a 62,01 %.
`MatchNotesTests.EngineRatingsAreCalibratedLikeFootballManager` mesure 12 matchs au lieu de 4 : sur 4 la moyenne allait de 6,84 a 7,34 selon le reglage (7,02 et 7,12 sur 24), plage inchangee.
