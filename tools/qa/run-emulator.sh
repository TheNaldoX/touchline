#!/usr/bin/env bash
# Installe l'APK QA dans l'émulateur et lance le parcours automatique deux fois (déplié puis plié).
# Usage : run-emulator.sh <apk> <dossier-sortie>. Variables : QA_MATCH_SECONDS, QA_MATCH_SECONDS_FOLDED, QA_PROFILER,
# QA_SCENARIO (national : match de sélection complet, voir Runtime/QaNationalScenario.cs ; sponsors : écrans de partenariats, QaSponsorScenario.cs).
set -u
APK=$1; OUT=$2; PKG=fr.personal.touchline.unity
SECS=${QA_MATCH_SECONDS:-100}; SECS_FOLDED=${QA_MATCH_SECONDS_FOLDED:-45}; PROFILER=${QA_PROFILER:-0}; SCENARIO=${QA_SCENARIO:-}
mkdir -p "$OUT/shots" "$OUT/rec"
adb wait-for-device
adb shell settings put secure immersive_mode_confirmations confirmed
adb shell settings put global hide_error_dialogs 1 # le rendu logiciel bloque des images de plusieurs secondes : pas de boîte « ne répond pas »
for i in $(seq 1 60); do [ "$(adb shell getprop sys.boot_completed | tr -d '\r')" = 1 ] && break; sleep 3; done
{ echo "abi: $(adb shell getprop ro.product.cpu.abilist | tr -d '\r')"; echo "release: $(adb shell getprop ro.build.version.release | tr -d '\r')"; adb shell wm size; adb shell wm density; adb shell getprop ro.product.model; adb shell cat /proc/meminfo | head -2; nproc; } > "$OUT/device.txt" 2>&1
adb install -r -g "$APK" > "$OUT/install.txt" 2>&1 || { echo "INSTALL_FAILED"; cat "$OUT/install.txt"; exit 1; }
ACT=$(adb shell cmd package resolve-activity --brief "$PKG" | tail -1 | tr -d '\r'); echo "activité : $ACT" >> "$OUT/device.txt"

run_pass() { # nom taille densité taille-enregistrement secondes-de-match délai-max
  local pass=$1 size=$2 dens=$3 rec=$4 secs=$5 limit=$6
  adb shell wm size "$size"; adb shell wm density "$dens"; sleep 3
  adb shell am force-stop "$PKG"; adb logcat -c; adb logcat -b all -v threadtime > "$OUT/logcat-$pass.txt" 2>&1 < /dev/null & local logpid=$!
  ( tail -n +1 -F "$OUT/logcat-$pass.txt" 2>/dev/null | while read -r line; do case "$line" in *TL_QA_SHOT\ *) name=${line##*TL_QA_SHOT }; adb exec-out screencap -p < /dev/null > "$OUT/shots/${name%% *}.png";; esac; done ) > /dev/null 2>&1 & local watch=$!
  ( n=0; while true; do adb shell screenrecord --size "$rec" --bit-rate 1500000 --time-limit 170 "/sdcard/rec-$pass-$n.mp4" < /dev/null; n=$((n+1)); done ) > /dev/null 2>&1 & local recpid=$!
  local args="-qa-autoplay -qa-pass=$pass -qa-match-seconds=$secs -qa-profiler=$PROFILER"; [ -n "$SCENARIO" ] && args="$args -qa-scenario=$SCENARIO"
  adb shell "am start -n $ACT -e unity '$args' -e qa '$args'" > "$OUT/start-$pass.txt" 2>&1
  local start=$SECONDS result=timeout relaunched=0
  while [ $((SECONDS-start)) -lt "$limit" ]; do
    if grep -q "TL_QA_DONE" "$OUT/logcat-$pass.txt"; then result=$(grep -m1 "TL_QA_DONE" "$OUT/logcat-$pass.txt" | sed 's/.*TL_QA_DONE //'); break; fi
    # Mort avant TL_QA_START (démarrage de l'émulateur, changement de taille) : une relance avant de conclure au plantage.
    if [ $((SECONDS-start)) -gt 40 ] && [ -z "$(adb shell pidof "$PKG" | tr -d '\r')" ]; then
      if [ $relaunched = 0 ] && ! grep -q "TL_QA_START" "$OUT/logcat-$pass.txt"; then relaunched=1; echo "$pass : processus mort avant TL_QA_START, relance" | tee -a "$OUT/result.txt"; adb shell "am start -n $ACT -e unity '$args' -e qa '$args'" >> "$OUT/start-$pass.txt" 2>&1; sleep 40; continue; fi
      result=crashed; break; fi
    if [ $relaunched = 0 ] && [ $((SECONDS-start)) -gt 150 ] && ! grep -q "TL_QA_START" "$OUT/logcat-$pass.txt"; then relaunched=1; echo "$pass : pas de TL_QA_START après 150 s, relance" | tee -a "$OUT/result.txt"; adb shell am force-stop "$PKG"; sleep 2; adb shell "am start -n $ACT -e unity '$args' -e qa '$args'" >> "$OUT/start-$pass.txt" 2>&1; fi
    sleep 5
  done
  echo "$pass : $result après $((SECONDS-start)) s" | tee -a "$OUT/result.txt"
  adb exec-out screencap -p < /dev/null > "$OUT/shots/$pass-final.png"
  sleep 5; adb exec-out screencap -p < /dev/null > "$OUT/shots/$pass-final.png"; adb shell pkill -2 screenrecord; sleep 4; kill "$recpid" 2>/dev/null
  for f in $(adb shell ls /sdcard/rec-$pass-*.mp4 | tr -d '\r'); do adb pull "$f" "$OUT/rec/" > /dev/null; done
  # Profileur Unity (facultatif) : lisible par run-as car le build de développement est déboguable.
  adb exec-out run-as "$PKG" cat "files/qa-$pass.raw" < /dev/null > "$OUT/qa-$pass.raw" 2>/dev/null; [ -s "$OUT/qa-$pass.raw" ] || rm -f "$OUT/qa-$pass.raw"
  adb exec-out run-as "$PKG" sh -c "cd files/reports 2>/dev/null && tar cf - ." < /dev/null > "$OUT/reports-$pass.tar" 2>/dev/null; [ -s "$OUT/reports-$pass.tar" ] || rm -f "$OUT/reports-$pass.tar"
  sleep 2; kill "$watch" 2>/dev/null; kill "$logpid" 2>/dev/null
  adb shell am force-stop "$PKG"
}
if [ "$SCENARIO" = match ]; then # match complet (QaMatchScenario.cs) : deux mi-temps jouees en direct, beaucoup plus long
  run_pass unfolded 720x616 140 720x616 "${QA_MATCH_SECONDS_FULL:-1500}" 2300
  run_pass folded 302x772 140 302x772 120 1000
else
run_pass unfolded 720x616 140 720x616 "$SECS" 900
run_pass folded 302x772 140 302x772 "$SECS_FOLDED" 600
fi
adb shell wm size reset; adb shell wm density reset
kill $(jobs -p) 2>/dev/null; pkill -f "tail -n +1 -F" 2>/dev/null; pkill -f screenrecord 2>/dev/null; exit 0
