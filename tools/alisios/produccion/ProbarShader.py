from pathlib import Path
from os import environ
environ['W']='128'
exec(Path('Cine.py').read_text().split("stage=shader")[0])
src=Path('isla/Nova.gdshader').read_text()
# Compilar la misma matemática de fragmentos con el dialecto de OpenGL ES 3.
src=src[src.index('uniform vec3 tono'):]
src=re.sub(r'uniform (\w+) (\w+) = [^;]*;',r'uniform \1 \2;',src)
src=src.replace('void fragment','void main')
prog=shader('out vec2 SCREEN_UV; void main(){SCREEN_UV=vec2(0.);gl_Position=vec4(0.);}', 'in vec2 SCREEN_UV; uniform vec2 SCREEN_PIXEL_SIZE; uniform sampler2D escena; out vec4 COLOR;\n'+src)
print('OK · fragmentos adaptados a GLES 3. En esta prueba se sustituye la cabecera de Godot por las variables de OpenGL.')
