#!/bin/bash
# Publie le contenu de <source> dans films/<nom>/ de la branche "films" (même convention que match-film.yml).
# Usage : tools/ci/publish-films.sh <nom> <dossier source>   (GITHUB_TOKEN et GITHUB_REPOSITORY requis)
set -u
name="$1"; src="$(cd "$2" && pwd)"; pub="$(mktemp -d)/publish"
url="https://x-access-token:${GITHUB_TOKEN}@github.com/${GITHUB_REPOSITORY}.git"
if git ls-remote --exit-code "$url" films >/dev/null 2>&1; then git clone -q --depth 1 --branch films "$url" "$pub"
else git init -q "$pub" && git -C "$pub" checkout -q --orphan films && git -C "$pub" remote add origin "$url"; fi
cd "$pub"; git config user.name "touchline-film-bot"; git config user.email "actions@users.noreply.github.com"
rm -rf "films/$name"; mkdir -p "films/$name"; cp -r "$src"/. "films/$name/"
git add -f "films/$name"; git commit -q -m "films: $name (${GITHUB_SHA::7})"
for attempt in 1 2 3 4 5 6; do git push -q origin films && exit 0; sleep $((attempt*5)); git pull -q --rebase origin films; done
exit 1
