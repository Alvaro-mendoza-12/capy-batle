#!/bin/bash
set -eu
export W=${W:-1280}
export OPENBLAS_NUM_THREADS=1
mkdir -p pruebas film
for i in ${PARTES:-0 1 2 3 4 5 6};do
  echo "Plano $i";date -u
  read a b <<< "$(python3 -c "from Pistas import duraciones;print(sum(duraciones[:$i]),sum(duraciones[:$i+1]))")"
  IN=$a OUT=$b FILM=film/parte$i.mp4 bash cine
done
