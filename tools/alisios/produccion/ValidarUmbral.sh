#!/bin/bash
set -eu
mkdir -p pruebas/final
cd isla
for x in ${*:-ProbarVentanas ProbarTiro ProbarUmbral ProbarCenit ProbarBR ProbarCampo ProbarAurora ProbarEscena ProbarPrisma ProbarNova ProbarHUD ProbarPulso ProbarReservas ProbarDoble}; do
 log="../pruebas/final/$x.txt"
 echo "$x"
 timeout 450 godot --headless --script "$x.gd" >"$log" 2>&1 || { tail -15 "$log";exit 1; }
 if grep -E 'SCRIPT ERROR|ERROR:|FATAL|Assertion failed' "$log";then exit 1;fi
 tail -1 "$log"
done
