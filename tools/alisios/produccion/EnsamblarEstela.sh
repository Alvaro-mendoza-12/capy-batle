#!/bin/bash
set -eu
mkdir -p salida
export OPENBLAS_NUM_THREADS=1
python3 SonidoEstela.py
printf "file 'uno.mp4'\nfile 'dos.mp4'\n" >film/estela.txt
cat >film/segmentos.txt <<'CAP'
;FFMETADATA1
title=Alisios · Estela
[CHAPTER]
TIMEBASE=1/24
START=0
END=96
title=Taro · Pradera y viento
[CHAPTER]
TIMEBASE=1/24
START=96
END=189
title=Rolo · Disparo y recarga
[CHAPTER]
TIMEBASE=1/24
START=189
END=269
title=Kiro · Salto en carrera
[CHAPTER]
TIMEBASE=1/24
START=269
END=341
title=Numa · Ráfaga lateral
[CHAPTER]
TIMEBASE=1/24
START=341
END=410
title=Yuna · Cruce de ventana
[CHAPTER]
TIMEBASE=1/24
START=410
END=489
title=Bruna · Corte y esquiva
[CHAPTER]
TIMEBASE=1/24
START=489
END=603
title=Lila · Corona del ocaso
CAP
ffmpeg -nostdin -loglevel error -y -f concat -safe 0 -i film/estela.txt -i film/Estela.wav -f ffmetadata -i film/segmentos.txt -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 160k -movflags +faststart salida/Estela.mp4
ffmpeg -nostdin -loglevel error -y -threads 3 -i salida/Estela.mp4 -map 0:v -map 0:a -map_chapters 0 -vf scale=896:504:flags=lanczos -pix_fmt yuv420p -c:v libx264 -threads 4 -preset veryfast -crf 20 -maxrate 2750k -bufsize 4850k -profile:v main -level 3.1 -c:a aac -b:a 128k -movflags +faststart salida/Estela_Movil.mp4
python3 VerEstela.py
