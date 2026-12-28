#!/bin/bash
set -euo pipefail
mkdir -p film assets/juego pruebas salida prev
export OPENBLAS_NUM_THREADS=1
if [ ! -e modelos ];then ln -s isla/modelos modelos;fi
(cd isla; godot --headless --script Trayectorias.gd -- "$PWD/../pruebas/trayectos.json")
python3 Repeticion.py
if [ "${1:-}" = "mapa" ];then exit 0;fi
python3 Revisar.py >pruebas/mallas
python3 Bosque.py
g++ -fPIC -shared -Ofast -march=native -fopenmp Luz.cpp -o Luz.so
(cd isla; godot --headless --script GrabarCerco.gd -- "$PWD/../assets/juego")
export PARTIDA=1 UMBRAL=1 CERCO=1 W=1280
IN=0 OUT=468 FILM=film/primera.mp4 bash cine
IN=468 OUT=971 FILM=film/calles.mp4 bash cine
IN=971 OUT=1295 FILM=film/desenlace.mp4 bash cine
bash EnsamblarCerco.sh
