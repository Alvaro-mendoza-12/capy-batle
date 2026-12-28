#!/bin/bash
set -eu
mkdir -p salida
python3 - <<'PY'
from pathlib import Path
import json,subprocess
from Pistas import N,fps,orden,duraciones
titulos=json.loads(next(a.split('=',1)[1] for a in Path('isla/Combate.gd').read_text().splitlines() if a.startswith('const PODER=')))
nombres=['Bruna','Rolo','Numa','Lila','Kiro','Yuna','Taro']

meta=';FFMETADATA1\ntitle=Alisios · Cénit\n'
lista=''
for idx,i in enumerate(orden):
 archivo='parte%d.mp4'%idx
 nframes=subprocess.check_output(['ffprobe','-v','error','-select_streams','v:0','-show_entries','stream=nb_frames','-of','csv=p=0','film/'+archivo])
 assert int(nframes)==duraciones[idx]
 meta+='[CHAPTER]\nTIMEBASE=1/1000\nSTART=%d\nEND=%d\ntitle=%s · %s\n'%(round(sum(duraciones[:idx])*1000/fps),round(sum(duraciones[:idx+1])*1000/fps),nombres[i],titulos[i])
 lista+='file '+archivo+'\n'
Path('film/tomas.txt').write_text(lista)
Path('film/tiempos.txt').write_text(meta)
PY
ffmpeg -y -nostdin -loglevel error -f concat -safe 0 -i film/tomas.txt -i film/Cenit.wav -f ffmetadata -i film/tiempos.txt -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 192k -movflags +faststart salida/Cenit.mp4
ffmpeg -y -nostdin -loglevel error -threads 4 -i salida/Cenit.mp4 -map 0:v -map 0:a -map_chapters 0 -vf scale=896:504:flags=lanczos -c:v libx264 -threads 6 -preset veryfast -profile:v main -level 3.1 -crf 20 -maxrate 2900k -bufsize 5050k -pix_fmt yuv420p -c:a aac -b:a 128k -movflags +faststart salida/Cenit_Movil.mp4
