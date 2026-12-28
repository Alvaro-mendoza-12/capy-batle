"""Verificación local del álgebra de los sombreadores con GLES 3 en Mesa."""
from pathlib import Path
from os import environ
environ["W"]="128"
exec(Path("Cine.py").read_text().split("stage=shader")[0])
import re
for nombre in ["Relieve","Pradera","Agua","Alisios"]:
 s=Path("isla/"+nombre+".gdshader").read_text()
 s=re.sub('^(shader_type|render_mode).*$', '',s,flags=re.M)
 s=re.sub(r'uniform (\w+) (\w+)\s*=[^;]*;',r'uniform \1 \2;',s)
 if nombre=="Alisios":
  shader("void main(){gl_Position=vec4(0.);}", "uniform vec3 EYEDIR;out vec3 COLOR;"+s.replace("void sky","void main"))
 else:
  cab,cuerpo=s.split('void vertex()')
  vv,ff=cuerpo.split('}',1)
  a="uniform float TIME;uniform mat4 MODEL_MATRIX;uniform vec3 CAMERA_POSITION_WORLD;"
  vs=a+cab.replace('varying','out')+"void main(){vec3 VERTEX=vec3(0.);"+vv+"}gl_Position=vec4(VERTEX,1.);}"
  fs=a+cab.replace('varying','in')+"uniform vec4 COLOR; out vec3 ALBEDO;float SPECULAR;float ROUGHNESS;"+ff.replace("void fragment","void main")
  shader(vs,fs)
 print("Compilación y enlace GLES 3 ·",nombre)
print("Se adaptan las cabeceras y variables propias de Godot. Prueba parcial, sin dispositivo Android.")
