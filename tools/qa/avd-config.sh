#!/usr/bin/env bash
# Écran de l'AVD de test : Galaxy Z Fold déplié à moitié de résolution (1076x920 à 210 dpi = 2152x1840 à 420 dpi
# en dp, mise en page identique, 4 fois moins de pixels pour le rendu logiciel). Le plié (452x1158 à 210 dpi = 904x2316 à 420 dpi)
# est simulé ensuite par "adb shell wm size" dans run-emulator.sh.
set -eu
f="$HOME/.android/avd/test.avd/config.ini"
set_key(){ if grep -q "^$1=" "$f"; then sed -i "s|^$1=.*|$1=$2|" "$f"; else echo "$1=$2" >> "$f"; fi; }
sed -i '/^skin\./d' "$f"
set_key hw.lcd.width 1076; set_key hw.lcd.height 920; set_key hw.lcd.density 210
set_key hw.ramSize 6144; set_key vm.heapSize 1024; set_key hw.gpu.enabled yes; set_key hw.gpu.mode swangle_indirect
set_key hw.cpu.ncore 4
echo "AVD configuré :"; grep -E "^(hw.lcd|hw.ramSize|hw.cpu|image.sysdir)" "$f"
