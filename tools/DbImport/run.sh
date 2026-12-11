#!/bin/sh
# Rejoue l'import complet depuis la base de feat/open-data-db (deterministe). Usage : tools/DbImport/run.sh <players.csv> <dossier transfermarkt> [dossier career-history]
set -e
R=unity/Touchline/Assets/Touchline
for f in database.json data-provenance.json portraits.json; do git show origin/feat/open-data-db:$R/Resources/Data/$f > $R/Resources/Data/$f; done
cd tools/DbImport && dotnet run -c Release -- "$1" "$2" ../../$R Reports/ea-tm-report.md ${3:+"$3"}
