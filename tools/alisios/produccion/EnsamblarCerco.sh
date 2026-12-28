#!/bin/bash
set -eu
mkdir -p salida
export OPENBLAS_NUM_THREADS=1
python3 SonidoCerco.py
printf "file 'primera.mp4'\nfile 'calles.mp4'\nfile 'desenlace.mp4'\n" >film/cerco.txt
cat >film/segmentos.txt <<'CAP'
;FFMETADATA1
title=Alisios · Cerco
[CHAPTER]
TIMEBASE=1/24
START=0
END=261
title=Descenso y saqueo
[CHAPTER]
TIMEBASE=1/24
START=261
END=468
title=Primeros ataques
[CHAPTER]
TIMEBASE=1/24
START=468
END=971
title=Combate en las calles
[CHAPTER]
TIMEBASE=1/24
START=971
END=1295
title=El último duelo
CAP
ffmpeg -nostdin -loglevel error -y -f concat -safe 0 -i film/cerco.txt -i film/Cerco.wav -f ffmetadata -i film/segmentos.txt -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 160k -movflags +faststart salida/Cerco.mp4
ffmpeg -nostdin -loglevel error -y -threads 3 -i salida/Cerco.mp4 -map 0:v -map 0:a -map_chapters 0 -vf scale=896:504:flags=lanczos -pix_fmt yuv420p -c:v libx264 -threads 4 -preset veryfast -crf 20 -maxrate 2750k -bufsize 4850k -profile:v main -level 3.1 -c:a aac -b:a 128k -movflags +faststart salida/Cerco_Movil.mp4
python3 VerCerco.py
