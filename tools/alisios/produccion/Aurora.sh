#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p film assets/juego pruebas salida prev
export OPENBLAS_NUM_THREADS=1
if [ ! -e modelos ];then ln -s isla/modelos modelos;fi
python3 Revisar.py >pruebas/mallas
python3 Bosque.py
python3 Biomas.py >pruebas/biomas
g++ -fPIC -shared -Ofast -march=native -fopenmp Luz.cpp -o Luz.so
python3 ProbarPaisaje.py
(cd isla; godot --headless --script GrabarAurora.gd -- "$PWD/../assets/juego")
export AURORA=1 ESTELA=1 CERCO=1 UMBRAL=1 PARTIDA=1 W=${W:-2400}
IN=0 OUT=741 FILM=film/a1.mp4 bash cine
IN=741 OUT=1359 FILM=film/a2.mp4 bash cine
bash EnsamblarAurora.sh
