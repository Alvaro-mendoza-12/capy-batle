# Alisios · Eclipse

## Empezar

Abre `godot_alisios/project.godot` con Godot 4.8 y pulsa F5. Si usas el paquete independiente, descomprímelo primero e importa el archivo `project.godot` de la raíz.

1. En el puerto, pulsa **Personajes** o **Armas**. Cambia de modelo con las flechas, arrastra para girar y ajusta **Zoom**. La tecla Tab alterna las pestañas.
2. Pulsa **Equipar** para conservar el personaje al volver a cubierta. Si pulsas **Jugar** desde Personajes, se equipa el que estás mirando. Desde Armas se conserva el último equipado. Las armas se recogen durante la partida.
3. El selector inferior alterna entre **Individual (50)**, **Dúos (60)** y **Escuadra (60)**. Los demás participantes son bots locales. Pulsa **Jugar** o Intro.
4. Salta del globo con Espacio. Guía el descenso con WASD o la palanca y arrastra para mirar a tu alrededor. Pulsa Espacio otra vez para abrir el paracaídas. El salto y la apertura también son automáticos si esperas.
5. Para ensayar los poderes abre **Más modos → Práctica**. Usa V o el botón de exhibición y toca la pantalla para cortar la cámara. Reiniciar permite volver a probar el poder de inmediato.

## Habilidades

Mantén el botón de poder o Q durante 10 segundos y suelta para conseguir la máxima carga. Un toque corto dispara la descarga mínima y consume el poder. Cada tramo del medidor dura 3 minutos. La habilidad vuelve a estar disponible a los 6 minutos de juego.

El área crece de 20 a 2800 m². Su radio máximo es de 29,85 m. El contorno en el suelo señala el alcance del impacto. La onda del cielo a plena carga llega a 720 m de radio y solo es visual.

| Personaje | Poder | Segunda fase |
|---|---|---|
| Bruna | Marea celeste | Tres crestas giratorias y espuma |
| Rolo | Sol de obsidiana | Núcleo ardiente, monolitos y rayos |
| Kiro | Loto del alba | Flor de tres capas y mariposas |
| Yuna | Fénix carmesí | Alas que baten y plumas en movimiento |
| Taro | Rey del abismo | Esfera oscura y corrientes en espiral |
| Numa | Catedral de hielo | Terreno congelado, cristales y un copo de seis brazos |
| Lila | Corona del ocaso | Sellos giratorios, contracción y segunda explosión visual |

El hielo inmoviliza a los rivales hasta 1,6 segundos al impactar y hasta 1,1 si entran después. Cada enemigo se congela una vez por campo. Los aliados pueden cruzarlo.

## Controles y equipo

- Pulsa la carita o J para abrir los ocho espacios de gestos. Saludo viene equipado. Toca un espacio vacío para asignar un gesto y usa Organizar para cambiarlo de posición. Con teclado puedes elegir del 1 al 8.
- Abre la mochila con B y arrastra el objeto fuera del panel. Los botiquines quedan en el suelo y llevan una cruz en el mapa y en el minimapa cercano. La marca desaparece cuando alguien recoge el objeto. Pulsa M para ampliar el mapa.
- En dúo o escuadra puedes quedar derribado durante un máximo de 20 segundos si sigue un compañero en pie. Acércate a 2,4 m o menos y pulsa Reanimar o E. El rescate dura 3 segundos y devuelve 40 puntos de salud.
- Al morir conservas tu cámara 2,35 segundos para ver la caída y la despedida. Después pasas a espectador o al resultado de la partida. Los ganadores celebran individualmente o con su equipo.

## Pruebas y continuidad

Desde la raíz del repositorio, con Godot 4.8 en el PATH, usa un perfil de prueba independiente. Estas pruebas cambian el personaje guardado.

```bash
python3 tools/alisios/pack.py /tmp/Alisios.zip
export XDG_DATA_HOME="$(mktemp -d)"
for test in PruebaPuerto PruebaDescenso ProbarEclipse ProbarEscena ProbarEscuadra; do
  godot --headless --main-pack /tmp/Alisios.zip -s "res://$test.gd" || exit 1
done
godot --headless --main-pack /tmp/Alisios.zip -s res://ProbarLiga.gd -- 60 4
```

Puerto comprueba los modelos, el cambio de pestaña, la elección, los tres tamaños de equipo, el vuelo, la pausa y el regreso. Descenso recorre 112 trayectorias. Los demás casos cubren efectos, jugabilidad, controles, rescates y una ronda de escuadras. El modo sin pantalla permite comprobar la lógica. Para evaluar la imagen, la memoria y los FPS hay que ejecutar la aplicación en el dispositivo.

El puerto y el descenso están en `Puerto.gd`, `Cubierta.gd`, `Aerostato.gd` y `Descenso.gd`. Las habilidades están en `Vortice.gd`, `Eclipse.gd` y `Aurora.gd`. El combate y la recarga están en `Partida.gd` y `Pulso.gd`. `Fiesta.gd` controla la cola y los gestos. `Desenlace.gd` y `Royale.gd` controlan las cámaras y las celebraciones. Los siete modelos con esqueleto están en `godot_alisios/modelos`. El inventario de fuentes de Blender se encuentra en [Inventario.json](../fuentes/Alisios/Inventario.json).
