#!/usr/bin/env bash
# Regenerar la animación de Lila en una copia del proyecto.
set -eu
mkdir -p pruebas film assets salida prev
export OPENBLAS_NUM_THREADS=1
if [ ! -e modelos ];then ln -s isla/modelos modelos;fi
TASK=glb I=3 P=pruebas/lila bash render
SOLO_LILA=1 python3 Claviculas.py
python3 Revisar.py >pruebas/mallas
python3 Palma.py
python3 OcasoSonido.py
bash EstudioLila.sh
bash VerLila.sh
