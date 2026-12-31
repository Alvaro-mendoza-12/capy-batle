"""Validate shipped model streams and the launch contract, outside the Editor."""
import json
import xml.etree.ElementTree as ET
from pathlib import Path
import re
import struct
import subprocess
import sys
import tempfile
import os
from pack import pack

root=Path(__file__).resolve().parents[2]
unity=root/'unity_project/Assets'
flight=unity/'_Project/Resources/Flight'
scripts=unity/'_Project/Scripts/Core'

def integer(f):
    return struct.unpack('<I',f.read(4))[0]

def string(f):
    size=f.read(1)[0]
    assert 0<size<128
    return f.read(size).decode('utf8')

def check_mesh(f,hero):
    count,tri=integer(f),integer(f)
    assert 0<count<65536 and tri>0 and tri%3==0
    if hero:
        bones,idle,wave=integer(f),integer(f),integer(f)
        assert bones and idle>1 and wave>1
    for _ in range(count):
        values=struct.unpack('<ffffff4B',f.read(28))
        assert all(abs(v)<1000 for v in values[:6]) and values[-1]>0
        if hero:
            a,b,_=struct.unpack('<BBH',f.read(4))
            assert max(a,b)<bones
    assert max(struct.unpack('<%dH'%tri,f.read(2*tri)))<count
    if hero:
        frames=bones*(idle+wave)*40
        assert len(f.read(frames))==frames

def check_assets():
    deck=(scripts/'AlisiosDeck.cs').read_text(encoding='utf8')
    names=json.loads('['+re.search(r'Heroes=\{(.*?)\}',deck)[1]+']')
    assert len(set(names))==7 and names[3]=='Lila'
    for name in names:
        with (flight/('Deck'+name+'.bytes')).open('rb') as f:
            assert f.read(4)==b'ALI1'
            check_mesh(f,True)
            assert not f.read(1)
    with (flight/'Arsenal.bytes').open('rb') as f:
        assert f.read(4)==b'ARM1'
        directory=[(integer(f),string(f),string(f)) for i in range(15)]
        offset=f.tell()
        cat=(root/'godot_alisios/Catalogo.gd').read_text(encoding='utf8')
        assert [row[1] for row in directory]==json.loads(re.search(r'^const NOM=(.*)$',cat,re.M)[1])
        for pos,title,info in directory:
            assert f.tell()==offset+pos and title and info
            check_mesh(f,False)
        assert not f.read(1)
    assert (flight/'PortWide.png').read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
    print('OK · 7 mallas con pesos y poses, 15 armas en el orden del catálogo y fondo de cubierta',flush=True)

def check_pack(exe):
    android=unity/'Plugins/Android'
    activity=(android/'CapyAlisiosActivity.java').read_text(encoding='utf8')
    package=re.search(r'"--main-pack",\s*"([^"]+)"',activity)[1]
    assert package=='res://Alisios.zip'
    assert all(x in activity for x in ['"--edge_to_edge"', '"--disable_godot_splash"', '"--fullscreen"', 'clock.start()', 'capyReady()'])
    project=(root/'godot_alisios/project.godot').read_text()
    assert 'window/stretch/aspect="expand"' in project and 'boot_splash/show_image=false' in project
    ns='{http://schemas.android.com/apk/res/android}'
    match=next(x for x in ET.parse(android/'AndroidManifest.xml').iter('activity')
               if x.get(ns+'name').endswith('.CapyAlisiosActivity'))
    assert match.get(ns+'process')==':alisios' and match.get(ns+'exported')=='false'
    assert match.get(ns+'screenOrientation')=='sensorLandscape'
    assert match.get(ns+'theme')=='@style/CapyAtSea'
    assert all(x in activity for x in ('PixelCopy.request','"Cancelar"','stop(CANCELLED)',
        'FLAG_ACTIVITY_NO_ANIMATION','getOnBackPressedDispatcher','compareAndSet(SEARCHING,OPENING)'))
    link=(scripts/'PortraitMatch.Alisios.cs').read_text(encoding='utf8')
    for method in ('launch','cancelSearch','stopped','clearSearch'):
        assert '"'+method+'"' in link and ' '+method+'(' in activity
    assert (root/'godot_alisios/Acabados.bin').stat().st_size==256*256*3
    for name,side in [('Detalle',256),('Exposicion',2048)]:
        assert (root/'godot_alisios'/(name+'.bin')).stat().st_size==side*side
    with tempfile.TemporaryDirectory() as tmp:
        target=Path(tmp)/'Alisios.zip'
        pack(target,mobile=True)
        cases=[
            ('PruebaViaje','--movil','--heroe=3','--partida','--modo=0'),('ProbarTiro',),('ProbarVentanas',),
            ('PruebaPantalla', '--movil'), ('PruebaDescenso',),('PruebaRelieve','--movil'),
            *(('PruebaCubierta','--movil','--partida','--heroe='+str(h),'--modo=0') for h in range(7)),
            *(('PruebaCubierta','--movil','--partida','--heroe=3','--modo='+str(n)) for n in (1,2)),
            ('PruebaCubierta','--movil','--practica-ave','--heroe=3'),
            ('PruebaPuerto',),('PruebaAlaAzul',),('ProbarEscuadra',),
            ('PruebaRafaga',),('ProbarHUD',),('ProbarEscena',),
            ('ProbarLiga','50','1'),('ProbarLiga','60','4')
        ]
        for i,(name,*args) in enumerate(cases):
            data=Path(tmp)/str(i)
            data.mkdir()
            cmd=[exe,'--headless','--main-pack',package,'-s','res://'+name+'.gd','--',*args]
            try:
                result=subprocess.run(cmd,cwd=tmp,env=dict(os.environ,XDG_DATA_HOME=str(data),APPDATA=str(data)),
                    capture_output=True,encoding='utf8',errors='replace',timeout=180)
            except subprocess.TimeoutExpired as exc:
                print(exc.stdout,exc.stderr)
                raise
            msg=result.stdout+result.stderr
            if result.returncode or 'ERROR:' in msg or 'Assertion failed' in msg:
                raise RuntimeError(name+' '+msg)
            print('OK',name,*args,'·',msg.strip().splitlines()[-1],flush=True)

if __name__=='__main__':
    check_assets()
    if '--solo-modelos' not in sys.argv:
        check_pack(os.environ.get('CAPY_GODOT','godot'))
