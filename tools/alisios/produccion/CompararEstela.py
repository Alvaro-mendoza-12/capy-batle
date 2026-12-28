from pathlib import Path
import base64,json
escenas=[
(44,"Taro","Rumbo al pueblo","Observa los claros entre las flores y la hierba junto al camino."),
(225,"Kiro","Salto en carrera","Mira la separación entre las botas y el suelo, y las nubes sobre los tejados."),
(281,"Numa","Fuego en la ladera","Fíjate en los cambios de color del terreno al subir la pendiente."),
(421,"Bruna","Filo de marea","Compara la hierba en primer plano y la luz del cielo sobre el mar."),
(501,"Lila","Corona del ocaso","Compara el suelo bajo el círculo de carga y el cielo detrás de las runas.")]
def foto(k,m):
 return 'data:image/jpeg;base64,'+base64.b64encode(Path(f'prev/par{k}_{m}.jpg').read_bytes()).decode()
data=[[n,t,d,foto(k,0),foto(k,1)] for k,n,t,d in escenas]
s='''<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<title>Alisios · Estela | El paisaje</title>
<style>
*{box-sizing:border-box}body{background:#081920;color:#f5f6ec;margin:0;font:16px/1.45 system-ui,sans-serif}main{max-width:1130px;margin:auto;padding:clamp(13px,3.3vw,40px)}header,section,nav,footer{display:flex;align-items:center;justify-content:space-between;gap:.5rem}header{font-size:.78rem;letter-spacing:.17em;color:#86e4ce;font-weight:750}header svg{width:31px;vertical-align:middle;margin-right:10px}header span{color:#e1c180}section{flex-wrap:wrap;margin-block:1rem}h1{font:500 clamp(1.65rem,3.75vw,2.7rem)/1.12 Georgia,serif;margin:0}nav{display:flex;flex-wrap:wrap;justify-content:flex-start;gap:6px}button{color:#c4d5db;border:1px solid #36525e;border-radius:6px;background:#112933;cursor:pointer;font:inherit;font-weight:620;font-size:14px;padding:.56em 1em;min-height:42px;touch-action:manipulation}button:hover{border-color:#70c3b5}button[aria-pressed=true]{background:#87eace;border-color:#87eace;color:#102623}figure{--x:48%;margin:0;aspect-ratio:16/9;position:relative;background:#132933;border-radius:12px;overflow:hidden;user-select:none;isolation:isolate}img{display:block;width:100%;height:100%;position:absolute;object-fit:contain;pointer-events:none}#vieja{clip-path:inset(0 calc(100% - var(--x)) 0 0)}figure b{border-radius:5px;background:#071926d9;letter-spacing:.11em;padding:7px 12px;font-size:clamp(10px,1.2vw,13px);position:absolute;top:4%}#an{left:2.5%}#de{right:2.5%;color:#99ffe1}#corte{position:absolute;height:100%;left:var(--x);width:2px;background:#fff;transform:translateX(-50%);box-shadow:0 0 10px #19192299;pointer-events:none}#corte svg{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);width:clamp(32px,5vw,48px);filter:drop-shadow(0 2px 3px #002b34aa)}input{position:absolute;inset:0;width:100%;height:100%;opacity:0;margin:0;cursor:ew-resize;touch-action:pan-y}figure:focus-within{outline:2px solid #f8d592;outline-offset:4px}footer{margin:14px 0;flex-wrap:wrap}footer div{display:flex;gap:5px}footer button{font-size:13px;color:#edf9fa}p{margin:0;color:#d0dfe4;font-size:15px}small{display:block;padding-top:14px;border-top:1px solid #233e4b;color:#9cb3be;font-size:13px;line-height:1.55}#pista{max-width:590px} @media(max-width:620px){nav,footer div{width:100%}button{flex:1;padding:.45em .6em;font-size:13px}header{font-size:11px}header svg{width:24px}section{margin-block:.8rem}footer{margin:10px 0}figure{border-radius:6px}p{font-size:14px}small{font-size:12px}}@media(max-height:540px) and (orientation:landscape){main{max-width:148vh;padding:8px}header,small,#pista,h1{display:none}section,footer{margin:.3rem 0;justify-content:center}button,footer button{min-height:29px;font-size:12px;padding:4px 9px}figure{margin:auto;width:min(100%, 142vh)}}
</style>
<main>
<header><div><svg viewBox="0 0 44 42" fill="none" stroke="#f1d391" stroke-width="2.4" aria-hidden="true"><path d="M22 2 42 21 22 40 2 21Z"/><path d="M4 23Q20 6 26 21Q32 29 38 22M10 28Q16 20 24 27L30 31M23 9v6m-3-3h6"/></svg>ALISIOS <span> / </span> ESTELA</div><span id="num">01 / 05</span></header>
<section><h1 id="titulo"></h1><nav aria-label="Escenas" id="tabs"></nav></section>
<figure id="vista">
<img id="nueva" alt="Paisaje con las mejoras de Estela"><img id="vieja" alt="Paisaje con el acabado anterior">
<b id="an">ANTES</b><b id="de">ESTELA</b>
<div id="corte"><svg viewBox="0 0 48 48"><circle cx="24" cy="24" r="22" fill="#0b2635" stroke="#fff" stroke-width="2"/><path d="M19 17 12 24 19 31M29 17 36 24 29 31" stroke="#90ffe3" fill="none" stroke-linejoin="round" stroke-width="3"/></svg></div>
<input type="range" id="x" min="0" max="100" step=".25" value="48" aria-label="Porcentaje visible del paisaje anterior">
</figure>
<footer><div><button data-pos="100">Antes</button><button data-pos="50">Dividir</button><button data-pos="0">Estela</button></div><p id="pista" aria-live="polite"></p></footer>
<small>Desliza el separador sobre la imagen o usa las flechas del teclado. Las cinco comparaciones conservan la misma cámara y postura. Solo cambia el acabado del paisaje en el render, incluida la vegetación. Las imágenes se guardan en este archivo y funcionan sin conexión.</small></main>
<script>
const datos=__DATA__, el=id=>document.getElementById(id), x=el('x'), lista=[];
function mover(p){x.value=p;el('vista').style.setProperty('--x',p+'%');el('an').hidden=p<18;el('de').hidden=p>82;el('corte').hidden=p==0||p==100;}
function escena(i){let [nom,tit,info,a,b]=datos[i];el('num').textContent='0'+(i+1)+' / 05';el('nueva').src=b;el('vieja').src=a;el('titulo').textContent=tit;el('pista').textContent=info;lista.forEach((item,j)=>item.setAttribute('aria-pressed',i===j));mover(44)}
datos.forEach((fila,i)=>{const a=document.createElement('button');a.textContent=fila[0];a.onclick=()=>escena(i);lista.push(a);el('tabs').append(a)});
x.oninput=()=>mover(+x.value);document.querySelectorAll('[data-pos]').forEach(a=>a.onclick=()=>mover(+a.dataset.pos));escena(0);
</script></html>'''
Path('salida/Estela_Paisaje.html').write_text(s.replace('__DATA__',json.dumps(data,ensure_ascii=False)))
