from pathlib import Path
import zipfile,sys
destino=Path(sys.argv[1]) if len(sys.argv)>1 else Path('salida/Aurora_Godot.zip')
with zipfile.ZipFile(destino,'w',zipfile.ZIP_DEFLATED,compresslevel=2) as z:
 for m in sorted(Path("validacion").glob("*")):z.write(m)
 for p in sorted(Path('isla').rglob('*')):
  if p.is_file() and '.godot' not in p.parts and not p.is_symlink():z.write(p)
 for p in sorted(Path('.').iterdir()):
  if p.name in ('Comparar.py','Visor.py','Pares.py'):continue
  if p.is_file() and (p.suffix in ('.md','.py','.cpp','.json','.sh','.html','.cjs') or p.name in ('render','cine','jugada')): z.write(p)
print(destino, destino.stat().st_size)
