# Performance en match (Galaxy Z Fold) : mesure, causes, correctifs

Constat de Victor (APK 0.96, Fold) : environ 10 images/s en match, contour sombre autour des joueurs. Aucune mesure n'a jamais ete faite sur l'appareil, et la CI rend en logiciel (emulateur x86 SwiftShader) : ses fps ne disent rien du GPU du Fold. Ce document separe ce qui est **mesure**, **deduit du code** et **a verifier sur l'appareil**.

## Lot 1 : instrumentation (dans l'APK)
- `PerfMonitor.cs` : Reglages, option « Afficher les mesures de fluidite ». Affiche FPS (image par image), moyenne, **1 % bas**, p99, max, ms CPU fil principal / rendu / **GPU** (`FrameTimingManager`, n/d si l'appareil ne le fournit pas), appels de rendu, triangles, setpass, allocations par image (`ProfilerRecorder`, categories Render et Memory), memoire, temps par poste (simulation, poses des joueurs, camera, atmosphere, noms+UI), nombre de joueurs par LOD et poses evaluees par image, reglages de rendu actifs (echelle, MSAA, ombres, post, cadence).
- Journal CSV `persistentDataPath/perf-journal.csv` (une ligne par 2 s, entete avec l'appareil, l'API graphique et les marqueurs lisibles), copiable depuis Reglages (« Copier le journal de mesures »). Plafond 2 Mo.
- `PlayerSettings.enableFrameTimingStats` est active par `ProjectBuilder.Configure` (obligatoire en release, verifie dans la doc Unity : `FrameTimingManager.IsFeatureEnabled`). Le journal indique si c'est actif.
- Ce qui n'est pas lisible par une API verifiee : mises a jour UI Toolkit (on chronometre le poste `noms+ui`), nombre d'Animator (on compte les poses evaluees par image), temps GPU par passe (seulement le total).
- Mode benchmark : lancer le parcours `qa/` ; `QaAutoplay` appelle `PerfMonitor.WriteBenchmark` (ligne `TL_QA_BENCH`, fichier `perf-benchmark-<pass>.txt`) : FPS, 1 % bas, ms par poste. Emulateur logiciel : valable en relatif uniquement.

## Revue statique : suspects, par ordre de confiance
1. **Skinning sur CPU** : `ProjectSettings.asset` portait `gpuSkinning: 0` (docs/ANIMATION.md le disait). 22 joueurs, maillage a formes de melange actives (morphologie, visage, barbe) : skinning et blend shapes sur le CPU a chaque image, plus fortement quand la camera suit de pres (LOD0 27 124 triangles). Correctif : `ProjectBuilder` met `PlayerSettings.gpuSkinning=true` (Unity : GPU batche). Gain **non mesure**.
2. Evaluation Mecanim de 22 `PlayableGraph` + couches procedurales (pieds, mains, regard...) chaque image, y compris pour des joueurs de quelques pixels. Correctif : cran 1 du gouverneur, joueurs au LOD le plus bas evalues une image sur deux (le temps saute est rattrape).
3. Niveau de qualite Android par defaut « Medium » : `skinWeights: 2` (2 os par sommet), degrade la deformation des hanches et epaules. Correctif : `SkinnedMeshRenderer.quality=Bone4`.
4. Ombres temps reel (2 cascades, 2048, 65 m, ombres douces) : la passe d'ombre redessine les 22 joueurs (≈ 200 appels, ≈ autant que la passe principale). Gouverneur : cascade unique, 1024 puis 512, distances reduites.
5. MSAA 2x (4x en Qualite) + HDR + post-traitement dans une texture : gouverneur coupe MSAA puis le post (crans 3 et 4).
6. Non retenus apres lecture : foule (≈ 240 cartes, 20 Hz), `vSyncCount` (ignore sur Android selon la doc Unity), `Application.targetFrameRate=60` (deja regle).
7. Chaque cran reste observable dans le journal (colonne `reglages`) : si le fil principal domine, les crans 1 a 2 aident ; si c'est le GPU, 2 a 4.

## Lot 2 : profils et gouverneur
- Reglages > Rendu 3D : **Auto** (defaut pour qui n'avait rien choisi), Performance (30 i/s), Equilibre (60), Qualite (60). Auto : niveau 0 si RAM < 3,5 Go ou < 6 coeurs, sinon Equilibre ; jamais Qualite d'office. Un joueur qui avait deja choisi un niveau reste en manuel.
- `Core/QualityGovernor.cs` (pur, teste) : fenetres de 3 s ; deux fenetres plus lentes que 1,25x la cible font monter d'un cran (6 s), dix fenetres sous 0,72x (30 s) redescendent. Crans : 1 joueurs lointains 1 image sur 2 ; 2 une cascade, ombre 1024, -30 % de distance ; 3 plus de MSAA ; 4 plus de post, echelle x0,85 ; 5 cadence 30 i/s stable. Le cran est conserve entre sessions (plafonne a 3).
- L'echelle de rendu dynamique (`RenderBudget.NextScale`, plancher 0,55) existait deja et reste le premier levier.
- Pas fait dans cette passe : decouplage de la simulation du rendu (la simulation tourne a 10 Hz et est avancee dans `Broadcast.Advance` ; son temps est mesure par le poste `simulation`), pool d'objets (aucune creation par image trouvee dans `RenderFrame`).
- Tests : `PerfBudgetTests` (triangles et appels du decor <= 95 000 / 60 ; allocation par image <= 48 Ko ; triangles par LOD), `QualityGovernorTests` (7 tests purs, executes aussi par `tools/CoreTests`).

## Lot 3 : contour noir
Cause trouvee dans le code : `ContactShadows.Texture()` creait la texture de tache **sRGB** alors que le projet est en espace **lineaire**. La tache est composee en multiplication ; la valeur voulue .45 etait lue .17 : disque presque noir sous chaque joueur (visible sur la capture a 03:41, taches noires sous les pieds). Correctif : texture lineaire et `Darkness` .55 a .42. Le contour que l'on voit sur les joueurs de pres vient en partie du meme disque (et du jeu d'ombres reelles + de contact superposees). Les bandes sombres des maillots de pres venaient surtout des normales de plis (voir lot 4), pas d'un contour.
Verification : film avant/apres, voir section Resultats ; sur appareil a confirmer.

## Resultats
PR 369 (CI compile+tests : 3392 reussis, 0 echec). Film `perfcontour-court-start1-haute` (rendu logiciel llvmpipe, graine 731) contre `an3-apres-court-start1` :
- **Contour** (image 34, camera rapprochee) : disque presque noir sous le joueur avant, tache douce apres. A confirmer sur le Fold.
- **Glissement** (`metrics.txt`, pied pose) : moyenne 0,36 a 0,30 m/s, max 12,4 a 5,5 ; controle 1,59 a 0,99. Ces deux films n'ont pas que la PR 369 comme difference : ne pas attribuer l'ecart a un seul changement.
- **FPS, ms CPU/GPU** : non mesures (aucun appareil). L'emulateur QA (`qa-matchcomplet-1`, APK anterieur) donne 1,8 i/s en rendu logiciel, sans valeur pour le Fold.

## Lot 4 : animation (branche fix/perf-match-2)
Mesure par `strike-trace.txt` (nouveau : clip, ClipContact, temps lu, distance pied-ballon par image).
- Passe courte, ballon avant le pied : depart du ballon a l'image 38, pied a hauteur du ballon a l'image 39-40. Non corrige : avancer le clip de 0,067 s casse les tests de contact (26 echecs, run compile-perf-match-2), qui verifient que la chaussure touche le ballon a l'instant du moteur.
- Jambe figee en l'air : accompagnement du clip `Soccer Pass` tenu jusqu'a la fin de l'action. Fondu vers la course entre 0,26 et 0,56 s. Film `perfanim-court-start1-haute` contre `perfcontour` : hauteur du pied au plus haut 1,07 a 0,85 m (1re passe) et 1,11 a 0,89 m (2e) ; a la fin du geste 0,52 a 0,08 m et 0,54 a 0,29 m (images 49 et 100).
- Controle : le pied saute de 0,65 m en une image (image 61). Non corrige : la rampe anticipee essayee supprimait le saut (0,20 m au plus) mais le pied n'atteignait plus le ballon sur un des deux controles du film (0,47 a 0,37 m d'ecart, images 62-64) ; retiree.
- Tacle : non mesure (aucun tacle dans ce film), non modifie.
- Rayures sombres des maillots et personnage blanc de l'interview : normales de plis trop fortes (3,4 a 1,5), survetement clair attenue dans l'interview. Les rayures horizontales d'un maillot peuvent aussi etre son motif reel. Effet a l'image non verifie.
- Coup de sifflet final : deux sauvegardes completes synchrones dans la meme demi-seconde (autosave d'arret + apres `RecordMatch`) ; il n'en reste qu'une, differee. Lancement du match : construction du stade, des textures et des 22 joueurs, deja etalee sur plusieurs images derriere l'ecran de preparation ; non modifiee.

## Lot 5 : degradation inutile annulee (feat/gfx-degradation-utile)
Deduit du code, pas mesure : a 10 images/s le gouverneur est au cran 4 ou 5 et l'echelle dynamique au plancher. Le Fold affiche donc 0,55 de la resolution par cote (30 % des pixels, plancher de `NextScale`), sans MSAA, sans etalonnage ni tonemapping, ombres 512 sur une cascade, et reste a 10 images/s. Si ces coupes ne rendent pas la cadence, le frein n'est pas le rendu des pixels et l'image est abimee pour rien.
- `QualityGovernor` : au cran 4 ou plus, images toujours lentes, une fenetre de 3 s est mesuree a pleine qualite. Si la degradation ne gagnait pas 20 % de duree d'image, la qualite reste entiere et le gouverneur ne degrade plus jusqu'au prochain changement de profil (`Locked`) ; sinon le cran est repris, sans nouvel essai. Un cran garde d'une session precedente (`perf-step`) est juge de la meme facon.
- `RenderBudget` : pendant la comparaison et apres ce verdict, l'echelle de rendu reste au plafond. Journal : ligne `TL_PERF verdict=degradation-inutile`, colonne `reglages` du CSV (« degradation inutile : qualite entiere »).
- Profil Auto seulement. En profil manuel l'echelle dynamique descend toujours jusqu'a 0,55.
- A verifier sur le Fold : la ligne `TL_PERF` dit si le verdict tombe (frein hors rendu) ou si le cran est repris (rendu limitant). Dans le premier cas le journal CSV (postes simulation, poses, camera, noms+UI, ms CPU / GPU) designe le poste a traiter.

## Lot 6 : lire la cause sur l'appareil (feat/anim-journal-perf)
Le journal ne disait pas pourquoi une image est lente quand ni le CPU ni le GPU ne sont occupes. Ajouts, tous dans l'APK de release :
- Ligne « diagnostic » dans l'affichage des mesures, dans le journal (colonne `diagnostic`) et dans logcat (`TL_PERF diagnostic=`) : `Core/PerfDiagnosis.cs` compare la duree d'image au fil principal, au fil de rendu, au GPU et aux postes du match, et nomme le frein (GPU, poste du fil principal, fil principal hors postes, fil de rendu, cadence imposee par le systeme).
- Etat de l'appareil lu toutes les 2 s (`PowerManager`, Android 10+) : etat thermique (colonne `thermique`, 3 et plus = appareil bride) et economie d'energie du systeme (`eco_energie`) ; batterie, charge, cadence visee.
- Colonnes `graphe_ms` (evaluation des graphes Mecanim, incluse dans `poses_ms` : le reste est le calque procedural, pieds, mains, regard), `hors_postes_ms` (fil principal moins les postes du match : interface, moteur), `images_plus_50ms`, `collectes_gc` par fenetre de 2 s.
- CI : `film/audit-<nom>` ecrit en tete de `audit.txt` le cout CPU par image d'un match entier sans rendu, par poste.
Pour Victor : Reglages, activer « Afficher les mesures de fluidite », jouer deux minutes de match, lire la ligne « diagnostic » a l'ecran (ou « Copier le journal de mesures »).
