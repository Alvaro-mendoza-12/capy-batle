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
(cd isla; godot --headless --script GrabarEstela.gd -- "$PWD/../assets/juego")
export ESTELA=1 CERCO=1 UMBRAL=1 PARTIDA=1 W=${W:-2400}
python3 MuestrasEstela.py
python3 CompararEstela.py
if [ "${1:-}" = "paisaje" ];then exit 0;fi
IN=0 OUT=341 FILM=film/uno.mp4 bash cine
IN=341 OUT=603 FILM=film/dos.mp4 bash cine
bash EnsamblarEstela.sh
