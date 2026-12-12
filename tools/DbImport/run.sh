#!/bin/sh
# Rejoue l'import complet depuis la base pre-import (deterministe). La base est le commit aea4f6b (dernier commit de feat/open-data-db, ancetre de main) : independant de l'existence de la branche. Usage : tools/DbImport/run.sh <players.csv> <dossier transfermarkt> [dossier career-history]
set -e
R=unity/Touchline/Assets/Touchline
BASE=aea4f6b
for f in database.json data-provenance.json portraits.json; do git show $BASE:$R/Resources/Data/$f > $R/Resources/Data/$f; done
cd tools/DbImport && dotnet run -c Release -- "$1" "$2" ../../$R Reports/ea-tm-report.md ${3:+"$3"}
