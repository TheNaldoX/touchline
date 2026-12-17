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
