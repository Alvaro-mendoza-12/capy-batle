set -e
export MUESTRA=${MUESTRA:-13,31,50,69,83,95,113,129,148}
bash Rodar.sh >pruebas/log 2>&1
head -12 pruebas/log
if grep -q 'ERROR' pruebas/log; then exit 1; fi
W=${W:-512} bash cine
montage prev/a?_???.jpg -tile 12x -geometry '151x85+1+1' prev/a.jpg
