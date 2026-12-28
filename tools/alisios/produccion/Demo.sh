#!/bin/bash
set -eu
mkdir -p pruebas film assets salida prev
export OPENBLAS_NUM_THREADS=1
if [ ! -e modelos ];then ln -s isla/modelos modelos;fi
python3 Revisar.py >pruebas/mallas
python3 Bosque.py
bash Rodar.sh
g++ -fPIC -shared -Ofast -march=native -fopenmp Luz.cpp -o Luz.so
W=1280 REHACER=1 bash Filmar.sh
python3 Mezclar.py
bash Unir.sh
python3 ValidarVideos.py
