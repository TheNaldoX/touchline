# Match reel : le moteur compare a des donnees de suivi

Demande : s'inspirer de vrais matchs entiers. Ce document compare le moteur a des positions reelles des 22 joueurs et du ballon, avec les memes mesures des deux cotes, et sert de reference avant / apres pour les lots qui touchent le mouvement et les decisions.

## Source reelle
- Metrica Sports, `sample-data` (https://github.com/metrica-sports/sample-data) : matchs 1 et 2, suivi a 25 Hz et evenements, anonymises (equipes et competition inconnues). Le depot ne porte pas de licence ; son README demande un usage responsable et la mention de la source pour tout usage public. Les fichiers ne sont pas copies ici : seuls des chiffres agreges en sont tires.
- SkillCorner `opendata` existe aussi (suivi tire de la retransmission, sans evenements, joueurs hors champ extrapoles) : non utilise, moins fiable pour des vitesses et des accelerations.
- Limites : deux matchs d'un meme fournisseur, positions deja filtrees par lui. Les ecarts de un a deux points ne veulent rien dire ; les ecarts d'un facteur 2 ou plus, si.

## Outil
```
git clone --depth 1 https://github.com/metrica-sports/sample-data   # a cote du depot, jamais dedans
cd tools/Calibration && dotnet run -c Release -- --track 4 1 /tmp/suivi-main
python3 tools/RealCompare/compare.py --real sample-data/data --engine /tmp/suivi-main
```
- `--track n graine dossier` : positions des 22 joueurs et du ballon de n matchs entiers (memes affiches que la calibration), un fichier par match. Observateur passif.
- `--pace-by n graine` : part du temps, vitesse et part des accelerations fortes par intention du joueur. `--pace graine acteur debut duree` : trace d'un joueur.
- `compare.py` ramene les deux sources a 5 Hz (moyenne de position par fenetre de 0,2 s), terrain 105 x 68 m, jeu en cours seulement. Possession : camp du dernier joueur a moins de 1,5 m du ballon.

## Mesures (main, 702572e4)
| Mesure | Reel (2 matchs) | Reel match 1 | Reel match 2 | Moteur, main (4 matchs) |
|---|---:|---:|---:|---:|
| jeu en cours (min) | 57.17 | 58.85 | 55.50 | 49.34 |
| vitesse, part du temps marche <2 m/s (%) | 50.82 | 51.37 | 50.27 | 37.36 |
| vitesse, part du temps trot 2-4 m/s (%) | 36.71 | 35.62 | 37.80 | 31.44 |
| vitesse, part du temps course 4-5,5 m/s (%) | 9.23 | 9.53 | 8.94 | 16.60 |
| vitesse, part du temps rapide 5,5-7 m/s (%) | 2.61 | 2.73 | 2.50 | 10.73 |
| vitesse, part du temps sprint >7 m/s (%) | 0.62 | 0.75 | 0.49 | 3.88 |
| vitesse moyenne joueur de champ (m/s) | 2.29 | 2.28 | 2.30 | 3.06 |
| vitesse p95 (m/s) | 5.03 | 5.11 | 4.96 | 6.75 |
| vitesse max p99,9 (m/s) | 8.09 | 8.19 | 7.99 | 7.94 |
| distance par joueur de champ sur 90 min (km) | 9.85 | 9.86 | 9.85 | 10.77 |
| acceleration p95 (m/s2) | 1.66 | 1.62 | 1.69 | 5.82 |
| acceleration p99 (m/s2) | 2.75 | 2.71 | 2.80 | 7.11 |
| freinage p95 (m/s2) | 1.65 | 1.63 | 1.67 | 6.16 |
| freinage p99 (m/s2) | 2.91 | 2.87 | 2.94 | 8.01 |
| part du temps a | a | > 3 m/s2 (%) | 1.59 | 1.50 |
| changements d allure >= 3 m/s en < 2,5 s, par joueur et 90 min de jeu en cours | 100.49 | 93.76 | 107.21 | 1364.08 |
| possession d equipe : duree mediane (s) | 2.00 | 2.20 | 1.80 | 3.05 |
| possession d equipe : duree moyenne (s) | 4.83 | 5.15 | 4.51 | 5.96 |
| possession d equipe : p90 (s) | 12.50 | 13.20 | 11.80 | 15.81 |
| possessions d equipe par 10 min de jeu | 125.66 | 117.25 | 134.06 | 101.89 |
| ballon au pied d un joueur : duree mediane (s) | 1.40 | 1.40 | 1.40 | 1.80 |
| ballon au pied : p90 (s) | 3.80 | 4.20 | 3.40 | 4.20 |
| sans ballon : longueur du bloc (m) | 30.84 | 31.60 | 30.07 | 38.60 |
| sans ballon : largeur du bloc (m) | 37.84 | 38.62 | 37.05 | 41.55 |
| sans ballon : ecart defense-milieu (m) | 12.47 | 12.75 | 12.18 | 16.56 |
| sans ballon : ecart milieu-attaque (m) | 13.24 | 13.77 | 12.70 | 17.98 |
| sans ballon : hauteur de la ligne de 4 (m du but) | 35.79 | 36.73 | 34.86 | 26.65 |
| avec ballon : longueur du bloc (m) | 33.70 | 33.73 | 33.67 | 44.57 |
| avec ballon : largeur du bloc (m) | 46.40 | 46.65 | 46.15 | 48.93 |
| avec ballon : ecart defense-milieu (m) | 15.16 | 15.42 | 14.89 | 21.52 |
| avec ballon : ecart milieu-attaque (m) | 11.43 | 11.59 | 11.28 | 14.77 |
| avec ballon : hauteur de la ligne de 4 (m du but) | 40.89 | 39.80 | 41.98 | 37.81 |
| courses sans ballon > 5,5 m/s d au moins 1 s, par coequipier et 10 min de possession | 5.77 | 6.38 | 5.16 | 19.43 |
| dont sprints > 7 m/s | 1.81 | 2.28 | 1.35 | 10.75 |
| equipe avec ballon : vitesse moyenne (m/s) | 2.23 | 2.23 | 2.24 | 2.72 |
| equipe avec ballon : part a l arret < 0,6 m/s (%) | 7.79 | 9.18 | 6.40 | 10.08 |
| equipe sans ballon : vitesse moyenne (m/s) | 2.35 | 2.34 | 2.36 | 3.41 |
| equipe sans ballon : part a l arret < 0,6 m/s (%) | 7.58 | 9.00 | 6.15 | 6.64 |
| pressing : adversaire le plus proche du porteur, mediane (m) | 5.05 | 5.33 | 4.78 | 2.02 |
| pressing : porteur avec un adversaire a moins de 2 m (%) | 16.43 | 14.92 | 17.93 | 49.74 |
| pressing : adversaires a moins de 5 m du porteur | 0.64 | 0.58 | 0.70 | 1.15 |
| pressing : adversaires a moins de 10 m du porteur | 1.67 | 1.58 | 1.76 | 1.80 |
| passes reussies par 10 min de jeu | 154.22 | 135.10 | 173.34 | 130.85 |
| passes reussies (%) (ratees : pertes sur passe) | 81.23 | 78.33 | 84.12 | 78.35 |
| passe : longueur mediane (m) | 13.74 | 14.18 | 13.30 | 19.78 |
| passes courtes < 10 m (%) | 26.67 | 24.03 | 29.31 | 6.77 |
| passes moyennes 10-25 m (%) | 59.64 | 60.13 | 59.15 | 73.99 |
| passes longues > 25 m (%) | 13.69 | 15.85 | 11.54 | 19.24 |
| passes vers l avant, moins de 45 deg (%) | 22.10 | 22.89 | 21.31 | 26.84 |
| passes laterales 45-135 deg (%) | 58.80 | 58.24 | 59.36 | 58.88 |
| passes en retrait (%) | 19.10 | 18.87 | 19.33 | 14.28 |
| passe : vitesse moyenne du ballon, mediane (m/s) | 11.69 | 11.91 | 11.46 | 16.37 |
| reception -> passe suivante : mediane (s) | 1.20 | 1.20 | 1.20 | 1.75 |
| reception -> passe : p25 (s) | 0.50 | 0.60 | 0.40 | 0.80 |
| reception -> passe : p75 (s) | 2.30 | 2.40 | 2.20 | 2.50 |
| passes en une touche, moins de 0,6 s (%) | 25.60 | 22.64 | 28.57 | 1.11 |
| conservation de plus de 4 s avant la passe (%) | 7.56 | 8.95 | 6.16 | 11.99 |

## Lecture : les plus gros ecarts
1. Accelerations. Un joueur reel passe 1,6 % du temps de jeu a plus de 3 m/s2 ; celui du moteur 27 %. Changements d'allure d'au moins 3 m/s en moins de 2,5 s : 100 par joueur et match en reel, 1 364 dans le moteur. C'est la cause mesuree du mouvement « robotique » : tout changement d'allure se fait a l'acceleration maximale du joueur (3 a 8,5 m/s2), meme un replacement a 30 m du ballon.
2. Allures. Le moteur court trop : 14,6 % du temps au-dessus de 5,5 m/s contre 3,2 % ; marche 37 % contre 51 %.
3. Pressing. L'adversaire le plus proche du porteur est a 2,0 m en mediane contre 5,1 m ; le porteur a un adversaire a moins de 2 m la moitie du temps (16 % en reel).
4. Passes. Trop peu de passes courtes (7 % sous 10 m contre 27 %), presque aucune passe en une touche (1 % contre 26 %), ballon trop rapide (16,4 m/s de moyenne sur la passe contre 11,7), delai reception-passe plus long (1,75 s contre 1,2 s).
5. Bloc. Equipe sans ballon trop etiree (38,6 m contre 30,8 m) et ligne de quatre trop basse (26,7 m du but contre 35,8 m).
6. Proche du reel : distance parcourue, vitesse maximale, largeur avec ballon, part des passes laterales, reussite des passes, duree des possessions.

## Essais sans suite
- Lissage a l'affichage (ressort amorti sur la position affichee, exact pres du ballon), prototype sur les memes fichiers : avec avance de vitesse, accelerations et changements d'allure augmentent (1 364 -> 1 510) ; sans avance, l'ecart entre joueur affiche et joueur simule atteint 4,4 m au 95e centile. Le defaut doit etre corrige dans la simulation.
