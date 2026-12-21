# QA match complet

Etat : passe animation partielle (images consecutives, 30 i/s). Le match complet (parcours `-qa-scenario=match`, branche `qa/matchcomplet-N@pack`) reste a tourner et a lire.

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
