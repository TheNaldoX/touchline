#!/bin/sh
# Rejoue l'import complet depuis la base pre-import (deterministe) puis genere les blasons manquants.
# La base est le commit aea4f6b (dernier commit de feat/open-data-db, ancetre de main) : independant de l'existence de la branche.
# Usage : tools/DbImport/run.sh <players.csv> <dossier transfermarkt> [dossier de donnees ouvertes]
# Le dossier de donnees ouvertes contient career-history.json.gz et wikidata-stadiums.json (branche data/open-data : career/ et stadiums/) ; par defaut ils sont lus dans origin/data/open-data.
set -e
R=unity/Touchline/Assets/Touchline
BASE=aea4f6b
for f in database.json data-provenance.json portraits.json; do git show $BASE:$R/Resources/Data/$f > $R/Resources/Data/$f; done
D=$3
if [ -z "$D" ]; then
  D=$(mktemp -d)
  git show origin/data/open-data:career/career-history.json.gz > "$D/career-history.json.gz"
  git show origin/data/open-data:stadiums/wikidata-stadiums.json > "$D/wikidata-stadiums.json" 2>/dev/null || echo "wikidata-stadiums.json absent : aucun stade ajoute"
fi
(cd tools/DbImport && dotnet run -c Release -- "$1" "$2" ../../$R Reports/ea-tm-report.md "$D" "$D")
python3 tools/OpenData/make_crests.py $R
