#!/bin/bash
set -eu
export PARTIDA=1 UMBRAL=1 W=1280
mkdir -p pruebas film
IN=0 OUT=410 FILM=film/lila.mp4 bash cine >pruebas/render_lila 2>&1 &
a=$!
IN=410 OUT=764 FILM=film/otros.mp4 bash cine >pruebas/render_otros 2>&1 &
b=$!
wait "$a"
wait "$b"
