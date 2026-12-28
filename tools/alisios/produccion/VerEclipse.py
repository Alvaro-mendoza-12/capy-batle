import json,numpy as np,subprocess as sp
from pathlib import Path
def leer(path,n):
 info=json.loads(sp.check_output(['ffprobe','-v','error','-show_streams','-of','json',path]))['streams']
 vi=next(z for z in info if z['codec_type']=='video')
 au=next((z for z in info if z['codec_type']=='audio'),None)
 print(path,vi['width'],vi['height'],vi['nb_frames'],vi['duration'],au['codec_name'] if au else 'sin audio',flush=True)
 assert int(vi['nb_frames'])==n and vi['pix_fmt']=='yuv420p' and vi['codec_name']=='h264'
 raw=Path(path).read_bytes()
 assert 0<raw.find(b'moov')<raw.find(b'mdat')
 assert au is not None and vi['r_frame_rate']=='24/1'
 if au:
  assert au['codec_name']=='aac' and abs(float(vi['duration'])-float(au['duration']))<.055
  sig=np.frombuffer(sp.check_output(['ffmpeg','-threads','3','-v','error','-i',path,'-vn','-f','f32le','-']),dtype='f')
  peak=abs(sig).max();rms=np.mean(sig**2)**.5
  print('pico',peak,'rms',rms)
  assert peak<.995 and .018<rms<.21
 frames=np.frombuffer(sp.check_output(['ffmpeg','-threads','3','-xerror','-v','error','-i',path,'-an','-vf','scale=160:90','-pix_fmt','rgb24','-f','rawvideo','-']),dtype='u1').reshape(n,90,160,3)
 assert np.min(np.std(frames,axis=(1,2,3)))>10
 return frames
duraciones=[143,145,143,145,146,166,181,138,76,129,71,94,121,264]
a=leer('salida/Alisios_Eclipse_FHD.mp4',sum(duraciones))
b=leer('salida/Alisios_Eclipse_Movil.mp4',sum(duraciones))
for f in ['Alisios_Eclipse_FHD','Alisios_Eclipse_Movil']:
 cap=json.loads(sp.check_output(['ffprobe','-v','error','-show_chapters','-of','json','salida/'+f+'.mp4']))['chapters']
 assert len(cap)==14
print('Capítulos', [c['tags']['title'] for c in cap])
print('Fotogramas repetidos',sum(np.max(np.abs(np.diff(a.astype('i2'),axis=0)),axis=(1,2,3))==0))
print('Diferencia media entre las copias',round(float(np.mean(abs(a.astype('i2')-b))),3))
assert np.mean(abs(a.astype('i2')-b))<8
std=a.std(axis=(1,2,3));print('Contraste mínimo',round(float(std.min()),2))
print('OK · Decodificación completa y sonido')
