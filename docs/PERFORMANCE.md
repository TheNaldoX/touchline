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
Cause trouvee dans le code : `ContactShadows.Texture()` creait la texture de tache **sRGB** alors que le projet est en espace **lineaire**. La tache est composee en multiplication ; la valeur voulue .45 etait lue .17 : disque presque noir sous chaque joueur (visible sur la capture a 03:41, taches noires sous les pieds). Correctif : texture lineaire et `Darkness` .55 a .42. Le contour que l'on voit sur les joueurs de pres vient en partie du meme disque (et du jeu d'ombres reelles + de contact superposees). Les rayures sombres des maillots blancs de pres sont le motif du maillot (`KitTexture`, rayures de 5,5 cm sous-echantillonnees), pas un contour.
Verification : film avant/apres, voir section Resultats ; sur appareil a confirmer.

## Resultats
(voir bas de fichier, rempli apres les films CI)
