#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
bash ValidarUmbral.sh ProbarSalidas ProbarEco ProbarEscuadra ProbarCenit ProbarPulso ProbarCerco ProbarTribuna ProbarHUD ProbarTiro ProbarVentanas ProbarUmbral ProbarBR ProbarCampo ProbarEstela ProbarNova ProbarEscena ProbarAurora ProbarEclipse
for par in "60 4" "60 2" "50 1"; do
 set -- $par
 ruta="pruebas/final/Liga_${1}_${2}.txt"
 extra=()
 if [ "$2" = 4 ];then extra=("$PWD/pruebas/replay.json");fi
 (cd isla;timeout 460 godot --headless --script ProbarLiga.gd -- "$1" "$2" "${extra[@]}") >"$ruta" 2>&1
 if grep -E 'ERROR|Assertion failed' "$ruta";then exit 1;fi
 tail -1 "$ruta"
done
