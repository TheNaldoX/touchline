#!/usr/bin/env bash
# Écran de l'AVD de test : Galaxy Z Fold déplié (2152x1840, 420 dpi). Le pliage (904x2316) est simulé
# ensuite par "adb shell wm size" dans run-emulator.sh.
set -eu
f="$HOME/.android/avd/test.avd/config.ini"
set_key(){ if grep -q "^$1=" "$f"; then sed -i "s|^$1=.*|$1=$2|" "$f"; else echo "$1=$2" >> "$f"; fi; }
sed -i '/^skin\./d' "$f"
set_key hw.lcd.width 2152; set_key hw.lcd.height 1840; set_key hw.lcd.density 420
set_key hw.ramSize 6144; set_key vm.heapSize 1024; set_key hw.gpu.enabled yes; set_key hw.gpu.mode swiftshader_indirect
set_key hw.cpu.ncore 4
echo "AVD configuré :"; grep -E "^(hw.lcd|hw.ramSize|hw.cpu|image.sysdir)" "$f"
