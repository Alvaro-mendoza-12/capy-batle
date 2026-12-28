#!/bin/bash
set -eu
mkdir -p film assets/juego pruebas salida prev
export OPENBLAS_NUM_THREADS=1
if [ ! -e modelos ];then ln -s isla/modelos modelos;fi
python3 Revisar.py > pruebas/mallas
python3 Bosque.py
g++ -fPIC -shared -Ofast -march=native -fopenmp Luz.cpp -o Luz.so
(cd isla;godot --headless --script GrabarUmbral.gd -- "$PWD/../assets/juego")
bash Filmacion.sh
bash Ensamblar.sh
