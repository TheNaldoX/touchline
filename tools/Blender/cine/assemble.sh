#!/bin/sh
# Assemble les images de render_goal.py en une video VP8 : rendu a gauche, masque de teinte a droite.
# Usage : assemble.sh <dossier des images> <sortie.webm> [images par seconde]
# Grain leger et vignettage sur le rendu seulement (le masque reste une donnee).
set -e
FRAMES="$1"; OUT="$2"; FPS="${3:-24}"
ffmpeg -hide_banner -loglevel error -y \
  -framerate "$FPS" -start_number 0 -i "$FRAMES/%04d.png" \
  -framerate "$FPS" -start_number 0 -i "$FRAMES/%04d_m.png" \
  -filter_complex "[0:v]vignette=PI/6,noise=alls=5:allf=t[b];[1:v]format=rgb24[m];[b][m]hstack=inputs=2,format=yuv420p[v]" \
  -map "[v]" -an -c:v libvpx -b:v 5M -crf 6 -qmin 2 -qmax 36 -g 12 -auto-alt-ref 0 -deadline good -cpu-used 1 "$OUT"
N=$(ls "$FRAMES" | grep -c '^[0-9][0-9][0-9][0-9]\.png$')
W=$(ffprobe -v error -select_streams v:0 -show_entries stream=width -of csv=p=0 "$OUT")
H=$(ffprobe -v error -select_streams v:0 -show_entries stream=height -of csv=p=0 "$OUT")
echo "$(basename "$OUT" .webm) $(awk "BEGIN{printf \"%.3f\", $N/$FPS}") $W $H"
