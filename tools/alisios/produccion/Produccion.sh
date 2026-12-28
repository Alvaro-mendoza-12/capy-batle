set -eu
date -u
bash Rodar.sh > pruebas/rodaje 2>&1
if grep -q ERROR pruebas/rodaje || ! grep -q 'Total  992' pruebas/rodaje;then tail pruebas/rodaje;exit 1;fi
ls -lh assets/luz.bin
date -u
PARTES="0 4 5" bash Filmar.sh >pruebas/renderA 2>&1 &
fi0=$!
PARTES="1 2 3 6" bash Filmar.sh >pruebas/renderB 2>&1 &
fi1=$!
wait $fi0
wait $fi1
date -u
