# Nombre, familia, color de energía, esmalte, capacidad, fuerza, alcance del juego,
# intervalo, fotogramas de recarga, retroceso, ciclo de tiro, acción mecánica.
datos=[
('Brisa','Carabina','50f4ff','128dbe',12,13,71,.39,32,.85,9,'lineal'),
('Trueno','Escopeta','ff9654','c24424',5,24,28,.96,42,1.58,16,'bomba'),
('Boreal','Fusil','afffff','5984da',9,16,82,.58,36,1.03,13,'cerrojo'),
('Vesper','Pulsador','ff87f9','8f49d1',10,14,65,.5,34,.90,11,'celda'),
('Cauce','Precisión','baf868','528755',4,31,122,1.11,46,1.33,20,'cerrojo'),
('Chispa','Subfusil','ff8cb4','e82b67',16,9,45,.27,27,.62,6,'lineal'),
('Orca','Lanzador','ffd068','244979',6,21,55,.79,43,1.42,16,'tambor'),
('Duna','Pistola','ffcb68','c67d33',10,12,39,.33,23,.55,7,'corredera'),
('Ocaso','Revólver','ff6448','792f4e',6,23,57,.71,41,1.38,15,'rueda'),
('Aguijón','Ballesta','a0ff79','277956',1,40,87,1.1,31,1.04,16,'arco'),
('Prisma','Rayo de luz','72fff7','14b892',18,10,64,.29,37,.33,6,'celda'),
('Tifón','Rotatoria','ff8942','e6491d',35,7,43,.17,51,.48,4,'rotor'),
('Lince','Ráfaga triple','faf07c','d79820',18,8,67,.62,33,.65,14,'rafaga'),
('Nébula','Mortero astral','ca88ff','7145b8',3,30,48,1.04,49,1.64,18,'tambor'),
('Fénix','Lanzallamas','ffcf45','e3432b',26,8,15,.21,44,.42,5,'tanque')]
if __name__=='__main__':
 import json
 from pathlib import Path
 names=['NOM','TIPOS','COLOR','TINTE','MAG','DMG','ALC','CAD','REC','RET','DIS','CLASE']
 clips=['GuardiaLibre','Directo','Cruzado','Cambio']+[x+a[0] for a in datos for x in ('Tiro','Carga')]
 Path('isla/Catalogo.gd').write_text('extends RefCounted\n'+''.join('const '+k+'='+json.dumps([a[i] for a in datos],ensure_ascii=False)+'\n' for i,k in enumerate(names))+'const CLIPS='+json.dumps(clips,ensure_ascii=False)+'\n')
