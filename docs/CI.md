# CI : quel workflow pour quoi

| Besoin | Branche à pousser | Durée | Résultat (branche `films`) |
|---|---|---|---|
| Le code compile-t-il ? (+ tests EditMode avec `compile/<nom>+tests`) | `compile/<nom>` | 8 à 9 min froid, ~7,5 min chaud | `films/compile-<nom>/status.txt`, `editor-errors.txt`, `failures.txt` (tests EditMode en échec : nom, message, pile) |
| Calibration, CoreTests, SeasonSim (sans Unity) ; `sim/<nom>+matchup` ajoute `--matchup` | `sim/<nom>` | ~3 min | `films/sim-<nom>/summary.md` |
| Images, vidéos, captures d'interface | `film/<nom>` | 25 à 32 min (rendu) | `films/<nom>/` |
| Fluidité sur émulateur | `qa/<nom>@<pack>` | | `films/qa-<nom>/` |
| APK | `release/**`, tag `apk-*`, ou Run workflow | | artefact / Release |
| Compilation + tests rapides seulement | `gh workflow run compile.yml -R TheNaldoX/touchline --ref <branche> -f name=<n> -f tests=true` | idem | idem |

Workflows de données (ponctuels, sans effet sur le jeu, ne pas lancer deux workflows Wikipédia ensemble : 429) :
`wikipedia-squads` (branche `squads/**`), `squad-resolve` / `squad-resolve-more` (`squads-resolve[-more]/**`), `open-data`, `efem-fetch`,
`career-history`, `stadiums`, `polyhaven` (`polyhaven/**`) ; rejeu détaillé dans `docs/open-data.md` et `HANDOFF.md`.
`runtime-tests` (`test/runtime-*`) : tests Runtime à la demande. `build-android` : APK. `match-film`, `qa-emulator` : voir lignes `film/` et `qa/` ci-dessus.

Pull request : `gh pr create` est bloqué sur ce dépôt, utiliser `gh api repos/TheNaldoX/touchline/pulls -f title=… -f head=<branche> -f base=main -f body=…`
(fusion : `gh api -X PUT repos/TheNaldoX/touchline/pulls/<n>/merge -f merge_method=merge`).

Les tests EditMode tournent aussi à chaque push sur `main` (+~17 min, sans bloquer la compilation : `continue-on-error`) ; ils durent ~26 min au total.

Règle : `compile/` pour vérifier une compilation, `sim/` pour la calibration, `film/` seulement quand il faut des images.

## Cache Library
`.github/actions/unity-cache` : clé = version Unity + `manifest.json`/`packages-lock.json` + `ProjectSettings/**` + `.meta` hors scripts ;
repli sur le cache le plus récent (import partiel). `Library/Bee` est exclu. Le cache est enregistré même si Unity échoue (pas si annulé).
Limites GitHub : 10 Go par dépôt (les plus anciens sont supprimés) ; **un cache créé sur une branche n'est lisible que par cette branche
et par `main`**. Pour que toutes les branches partent d'un cache chaud, lancer `Compile check` sur `main` (Run workflow) après un
changement de paquets ou de réglages d'import ; il tourne aussi à chaque push sur `main` qui touche `unity/`.
Cache Gradle (`_github_home/.gradle`) pour les builds Android (évite les erreurs Maven 429).

## Runner auto-hébergé (PC du propriétaire), facultatif
Les jobs Unity utilisent `runs-on: ${{ vars.UNITY_RUNNER || 'ubuntu-latest' }}`. Tant que la variable n'existe pas, rien ne change.
1. Installer Unity Hub, puis Unity **6000.3.24f1** avec le module **Android Build Support** (SDK, NDK, OpenJDK).
2. Activer la licence (Unity Hub, compte personnel) ; vérifier qu'un projet s'ouvre.
3. GitHub, dépôt `touchline` : **Settings, Actions, Runners, New self-hosted runner, Windows**. Suivre les commandes affichées
   (PowerShell), puis `./config.cmd --url https://github.com/TheNaldoX/touchline --token <jeton> --labels touchline-unity`.
4. Lancer `./run.cmd` (ou `./svc.sh`/service Windows pour un démarrage automatique). Le runner apparaît « Idle » avec le label `touchline-unity`.
5. **Settings, Secrets and variables, Actions, onglet Variables, New repository variable** : nom `UNITY_RUNNER`, valeur `touchline-unity`.
   (Variable non posable par API depuis la machine des agents : à faire dans l'interface.) Supprimer la variable pour revenir à GitHub.
6. Les secrets Unity restent utilisés par game-ci. Limites : sur Windows, `game-ci/unity-builder` utilise l'Unity installé (pas de Docker) ;
   le rendu logiciel Mesa de `film/` et l'émulateur de `qa/` ne sont pas garantis : essayer `compile/` puis `release/` d'abord.
   Le cache GitHub et le nettoyage disque sont ignorés sur ce runner (la Library locale persiste).

## Mesurer la fluidité sur un vrai Galaxy Z Fold (procédure)
L'émulateur `qa/` est x86_64 en rendu logiciel : ses chiffres servent à comparer des écrans entre eux (relatif), jamais à annoncer des fps réels. Pour un chiffre absolu :
1. Installer l'APK ARM64 (`fr.personal.touchline.unity`) ; le parcours `-qa-autoplay` est lu depuis les arguments Unity de l'intent (voir `tools/qa/run-emulator.sh`, variable `ACT`) : le lancer sur un APK normal suffit, aucune compilation QA x86 n'est nécessaire. Activer Réglages, Développeur, Options pour développeurs, USB debugging, puis brancher le Fold en USB (ou `adb connect` en Wi-Fi).
2. `adb logcat -c`, lancer le jeu avec `adb shell am start -n $ACT -e unity "-qa-autoplay -qa-match-seconds=120"` (le même parcours que l'émulateur, mais sur le matériel ; définir d'abord `ACT=$(adb shell cmd package resolve-activity --brief fr.personal.touchline.unity | tail -1 | tr -d '\r')`, comme `tools/qa/run-emulator.sh`).
3. Faire la mesure deux fois : écran déplié, puis plié (le parcours est identique).
4. `adb logcat -d -s Unity > fold.log` puis `grep -E "TL_QA_(HITCH|CTX|SUMMARY)" fold.log` : fps p50/p5, à-coups > 50 et > 100 ms par écran ou minute de match, part des à-coups avec ramasse-miettes, allocations par image (mêmes lignes que `films/qa-<nom>/metrics.txt`).
5. En jeu, Réglages puis Fluidité du match affiche aussi les dernières images ; à garder avec la même qualité graphique (`render-quality`) que l'émulateur pour comparer.
6. Pour le détail d'une image : option `profiler` du workflow `qa/` (fichier `.raw`, 30 s de match, émulateur) ou profileur Unity relié en USB (APK de développement uniquement).
Comparer toujours deux APK sur le même appareil, même température (laisser refroidir 5 minutes entre deux essais) et batterie > 50 %, économiseur d'énergie désactivé.
