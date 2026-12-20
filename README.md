# Touchline

Jeu de gestion de football type Football Manager, Unity 6 (6000.3.24f1), Android,
pensé pour le Galaxy Z Fold 8. Usage personnel, hors ligne.

- Projet Unity : `unity/Touchline` (ouvrir ce dossier dans Unity Hub)
- Code : `unity/Touchline/Assets/Touchline/` — `Core` (règles, moteur), `Runtime` (affichage), `Editor`, `Tests`
- Règles de contribution (humains et agents IA) : [AGENTS.md](AGENTS.md)
- Tâches à venir : [BACKLOG.md](BACKLOG.md)
- Historique : [CHANGELOG.md](CHANGELOG.md) (ancien : [docs/archive/](docs/archive/))

## Build et tests
- Tests du cœur sans Unity : `cd tools/CoreTests && dotnet run -c Release -- --fast` (saute les tests `[Category("Slow")]`, ~1 min ; sans `--fast` : tout, la CI lance tout).
- Calibration du moteur : `tools/Calibration` (`dotnet run -c Release -- 200 1`) ; saisons : `tools/SeasonSim`.
- Compilation Unity, simulations, films, QA émulateur, APK : par la CI, voir [docs/CI.md](docs/CI.md). État courant et pièges : [HANDOFF.md](HANDOFF.md).

Les APK sont publiés dans les Releases GitHub, pas dans le dépôt.
