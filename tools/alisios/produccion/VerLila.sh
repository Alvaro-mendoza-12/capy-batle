set -eu
blender -b salida/Lila_Corona.blend -t 3 --python-exit-code 1 -P ProbarEstudio.py >pruebas/blender 2>&1 || { tail -18 pruebas/blender; exit 1; }
grep '^OK' pruebas/blender
montage prev/bl*.png -tile 2x -geometry '346x195+1+1' prev/edicion.jpg
