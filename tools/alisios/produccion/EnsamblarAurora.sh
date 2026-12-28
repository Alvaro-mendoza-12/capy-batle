#!/bin/bash
set -eu
mkdir -p salida
export OPENBLAS_NUM_THREADS=1
python3 SonidoAurora.py
printf "file 'a1.mp4'\nfile 'a2.mp4'\n" >film/aurora.txt
cat >film/segmentos.txt <<'CAP'
;FFMETADATA1
title=Alisios · Aurora
[CHAPTER]
TIMEBASE=1/24
START=0
END=101
title=Kiro · Ocho gestos
[CHAPTER]
TIMEBASE=1/24
START=101
END=165
title=Rolo y Numa · Botiquín
[CHAPTER]
TIMEBASE=1/24
START=165
END=277
title=Kiro y Yuna · Reanimación
[CHAPTER]
TIMEBASE=1/24
START=277
END=348
title=Numa · Vista del eliminado
[CHAPTER]
TIMEBASE=1/24
START=348
END=420
title=Bruna · Victoria individual
[CHAPTER]
TIMEBASE=1/24
START=420
END=527
title=Bruna · Marea celeste
[CHAPTER]
TIMEBASE=1/24
START=527
END=634
title=Rolo · Sol de obsidiana
[CHAPTER]
TIMEBASE=1/24
START=634
END=741
title=Kiro · Loto del alba
[CHAPTER]
TIMEBASE=1/24
START=741
END=848
title=Yuna · Fénix carmesí
[CHAPTER]
TIMEBASE=1/24
START=848
END=955
title=Taro · Rey del abismo
[CHAPTER]
TIMEBASE=1/24
START=955
END=1101
title=Numa · Catedral de hielo
[CHAPTER]
TIMEBASE=1/24
START=1101
END=1248
title=Lila · Corona del ocaso
[CHAPTER]
TIMEBASE=1/24
START=1248
END=1359
title=Victoria en escuadra
CAP
ffmpeg -nostdin -loglevel error -y -f concat -safe 0 -i film/aurora.txt -i film/Aurora.wav -f ffmetadata -i film/segmentos.txt -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 160k -movflags +faststart salida/Aurora.mp4
ffmpeg -nostdin -loglevel error -y -threads 3 -i salida/Aurora.mp4 -map 0:v -map 0:a -map_chapters 0 -vf scale=896:504:flags=lanczos -pix_fmt yuv420p -c:v libx264 -threads 4 -preset veryfast -crf 20 -maxrate 2750k -bufsize 4850k -profile:v main -level 3.1 -c:a aac -b:a 128k -movflags +faststart salida/Aurora_Movil.mp4
python3 VerAurora.py
