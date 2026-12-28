from pathlib import Path
import json,base64,collections
frames,events,winners,names,weapons=json.loads(Path("pruebas/replay.json").read_text())
cnt=collections.Counter(e[2] for e in events)
assert len(winners)==4 and len(frames)>901 and all(len(f[4])==60 for f in frames)
assert all(a[0]<b[0] for a,b in zip(frames,frames[1:]))
assert cnt['baja']+cnt['zona']==60-sum(1 for h in frames[-1][4] if h[4])
assert all(j in winners for j,h in enumerate(frames[-1][4]) if h[4])
assert all(h[4] in (0,1,2) and -1<=h[3]<15 and 0<=h[2]<=100 for f in frames for h in f[4])
print('Duración',frames[-1][0],'s ·',len(frames),'muestras · escuadra ganadora',winners[0]//4+1, '· dorsales', [i+1 for i in winners],cnt)
page=Path('Repeticion.html').read_text().replace('@@CARTA@@',base64.b64encode(Path('isla/Carta.bin').read_bytes()).decode()).replace('@@PARTIDA@@',json.dumps([frames,events,winners,names,weapons],separators=(',',':')))
Path('salida').mkdir(exist_ok=True)
Path('salida/Alisios_Eclipse_60.html').write_text(page)
