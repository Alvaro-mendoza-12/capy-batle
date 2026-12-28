"""Empaqueta el proyecto fuente dejando intactos los GLB, los WAV y los shaders."""
import sys, zipfile
from pathlib import Path
src=Path(__file__).resolve().parents[2]/'godot_alisios'
def pack(target):
    files=[p for p in src.rglob('*') if p.is_file() and not any(k.startswith('.') for k in p.relative_to(src).parts) and not p.name.endswith(('.import','.uid','.tmp'))]
    with zipfile.ZipFile(target,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for p in sorted(files): z.write(p,p.relative_to(src).as_posix())
    with zipfile.ZipFile(target) as z:
        assert z.testzip() is None
        for p in files: assert z.read(p.relative_to(src).as_posix())==p.read_bytes()
    print(len(files),'archivos verificados, sin cambios')
if __name__=='__main__': pack(sys.argv[1])
