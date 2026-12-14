# Construire l'APK sans PC (GitHub Actions)

Le workflow `.github/workflows/build-android.yml` compile le projet Unity
(6000.3.24f1, IL2CPP ARM64) sur les serveurs de GitHub et publie l'APK.

## 1. Secrets à créer une seule fois
GitHub → dépôt `touchline` → **Settings → Secrets and variables → Actions →
New repository secret**.

| Nom | Valeur |
|-----|--------|
| `UNITY_LICENSE` | Tout le contenu du fichier `C:\ProgramData\Unity\Unity_lic.ulf` (l'ouvrir avec le Bloc-notes, tout copier) |
| `UNITY_EMAIL` | E-mail du compte Unity |
| `UNITY_PASSWORD` | Mot de passe du compte Unity |
| `ANDROID_KEYSTORE_BASE64` | Contenu du fichier `keystore-base64.txt` (clé de signature) |
| `ANDROID_KEYSTORE_PASS` | Contenu du fichier `keystore-pass.txt` |

Les deux derniers sont facultatifs mais **fortement conseillés** : sans eux,
chaque build est signé avec une clé différente, et Android refuse la mise à
jour (il faut désinstaller, ce qui efface la carrière). Garder le fichier
`touchline.keystore` et son mot de passe en lieu sûr (Drive privé) : les
perdre oblige à désinstaller une dernière fois.

## 2. Lancer un build
- Onglet **Actions → Build Android APK → Run workflow** (branche au choix), ou
- pousser un tag `apk-<version>` : l'APK est alors aussi publié dans **Releases**.

Durée : 30 à 60 min la première fois (import complet), moins ensuite grâce au cache.

## 3. Récupérer l'APK
- Build par tag : page **Releases**, fichier `.apk`, téléchargeable directement sur le téléphone.
- Build manuel : page du run → section **Artifacts** → `Touchline-APK` (zip contenant l'APK).

## Version
Numéro et `versionCode` : `Editor/ProjectBuilder.cs` (`Configure`). Augmenter
`bundleVersionCode` à chaque APK installé, sinon Android refuse la mise à jour.

## Filmer un match sans téléphone
Pousser une branche `film/<nom>` lance le workflow **Match film** : Unity rend
15 s de match (caméra du jeu + caméra basse qui suit l'action) avec un rendu
logiciel, puis publie dans la branche `films`, dossier `films/<nom>/` :
`broadcast.mp4`, `follow.mp4`, planches d'images et `metrics.txt` (glissement des
pieds, à-coups de trajectoire, vitesse de rotation, par action).

## Voir et mesurer le vrai jeu (émulateur Android, workflow QA emulator)
Le workflow `.github/workflows/qa-emulator.yml` compile un APK **QA** (`ProjectBuilder.AndroidQaCI` : x86_64, build de développement,
GLES3, jamais distribué ; l'APK normal reste ARM64) puis le joue dans un émulateur Android 14 avec KVM (écran du Fold déplié
2152x1840, puis plié 904x2316 via `wm size`). Lancement : **Actions → QA emulator → Run workflow** (`soccer_pack_id` pour compiler,
ou `apk_run_id` d'un run précédent pour rejouer sans recompiler) ou, tant que le fichier n'est pas sur `main`, pousser une branche
`qa/<nom>@<id du pack Drive>`.

Le jeu lancé avec `-qa-autoplay` (argument Unity `-e unity "..."` ou extra d'intent `qa`) crée une carrière, visite bureau, effectif,
Direction, Statistiques, Tactique (Composition, Rôles), Calendrier, Réglages, joue un match en vitesse réelle avec tous les noms
affichés (`-qa-match-seconds=N`), sans toucher simulé, et écrit dans logcat les lignes `TL_QA_SHOT`, `TL_QA_HITCH`, `TL_QA_CTX`,
`TL_QA_SUMMARY`, `TL_QA_DONE` (`Runtime/QaProbe.cs`, `Runtime/QaAutoplay.cs`). `tools/qa/run-emulator.sh` enregistre l'écran
(`screenrecord`, segments de 170 s), prend une capture à chaque `TL_QA_SHOT` et collecte logcat.

Résultat dans la branche `films`, dossier `films/qa-<nom>/` : `unfolded.mp4`, `folded.mp4`, planches (`*-contact-sheet.jpg` pour la
vidéo, `*-screens-sheet.jpg` pour les captures), PNG, `metrics.txt` (fps p50/p5, à-coups > 50 et > 100 ms, contexte = écran ou minute
de match, part des à-coups avec ramasse-miettes, allocations par image), extraits logcat. L'émulateur (rendu logiciel) est bien plus lent
qu'un téléphone : lire les mesures en **relatif** (quels écrans ou moments accrochent, le GC en est-il la cause), pas en fps absolus.
Option `profiler` : fichier `.raw` du profileur Unity (30 s de match) dans l'artefact `QA-raw-<nom>`.

## Signaler un problème (dans le jeu)
Réglages et Régie du match : bouton **Signaler un problème**. Enregistre dans `<données persistantes>/reports/<date>/` une capture,
`log.txt` (200 derniers messages Unity, `LogRing`), `info.txt` (version, appareil, page, minute de match, fluidité), puis ouvre la feuille de
partage Android (texte avec les 60 dernières lignes + capture insérée dans Pictures/Touchline pour obtenir un `content://`, Android 10+).

Mode léger QA : `-qa-quality=N` (défaut 0 = Économie, `render-quality` du jeu) évite l'ANR (fil principal bloqué plus de 5 s par le rendu logiciel au lancement du match). Écrans parcourus en plus : Phases, Sans ballon et fiche Système de la Tactique, Équipes, Fins de contrat, Vie du match, Sélection. En cas d'ANR, `films/qa-<nom>/anr-<passe>.txt` contient le contexte du journal.
