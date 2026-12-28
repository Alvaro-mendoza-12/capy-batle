#!/bin/bash
set -eu
mkdir -p salida
python3 PasosUmbral.py
printf "file 'lila.mp4'\nfile 'otros.mp4'\n" > film/partes.txt
cat >film/segmentos.txt <<'CAP'
;FFMETADATA1
title=Alisios · Umbral
[CHAPTER]
TIMEBASE=1/24
START=0
END=36
title=Los siete emblemas
[CHAPTER]
TIMEBASE=1/24
START=36
END=410
title=Lila · Defensa y carga completa
[CHAPTER]
TIMEBASE=1/24
START=410
END=606
title=Kiro · Salto de entrada y salida
[CHAPTER]
TIMEBASE=1/24
START=606
END=764
title=Yuna · Disparo y carga de tres puntos
CAP
ffmpeg -nostdin -loglevel error -y -f concat -safe 0 -i film/partes.txt -i film/Umbral.wav -f ffmetadata -i film/segmentos.txt -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 160k -movflags +faststart salida/Umbral.mp4
ffmpeg -nostdin -loglevel error -y -threads 3 -i salida/Umbral.mp4 -map 0:v -map 0:a -map_chapters 0 -vf scale=896:504:flags=lanczos -pix_fmt yuv420p -c:v libx264 -threads 4 -preset veryfast -crf 20 -maxrate 2750k -bufsize 4850k -profile:v main -level 3.1 -c:a aac -b:a 128k -movflags +faststart salida/Umbral_Movil.mp4
python3 VerUmbral.py
