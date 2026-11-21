# Capy Merge Defense 0.5.0

Al abrir el juego aparece el símbolo original de NOVVIN, se revela su nombre y suena una cortinilla. Después aparece **Rumbo a Aguas de Junco**. La barra indica el avance de la precarga de los atlas de héroes. El icono instalable de Capy usa la mascota del refugio.

## Movimiento

- El arquero tiene un atlas de 60 fotogramas de ataque. La pata tira de la cuerda, la flecha sale al resolver el disparo y la cuerda recupera la tensión. La bufanda tiene deformación propia durante la secuencia. El daño, las sinergias y la cadencia se calculan en Unity.
- Los ocho héroes, la mascota y siete enemigos tienen atlas de 60 fotogramas por ciclo. Los dos acompañantes del refugio también tienen ciclos de marcha. Unity selecciona la celda según el tiempo. Los atlas de combate son de 1520 × 912 y el de la mascota sube a 2520 × 1512 para mantener la nitidez en el refugio.
- Las cascadas y el manantial tienen desplazamiento de superficie. Las flores, las hojas, la tela de la casa y los faroles tienen movimiento localizado. El vapor y las luciérnagas suben y cambian de opacidad por separado.

## Menú y modos

| Acceso | Cómo se juega |
| --- | --- |
| Defender el cristal | Campaña de diez oleadas con progresión de capítulos. |
| Modos → Horda | Supervivencia con récord local y jefe cada cinco oleadas. |
| Modos → Dos torres | Seis oleadas en dos rutas rectas. Cada torre tiene cinco vidas. Si cae una, termina la partida. |
| Modos → Coop. local | Dos personas en un dispositivo. J1 coloca y fusiona. J2 pulsa **Dar apoyo**, la tecla **R** o **A** en el mando para aportar maná, ralentizar la oleada y reparar la torre más dañada. |
| Festival → Reto de la crecida | Cuatro oleadas más rápidas, con 20 de maná extra al empezar. La primera victoria del día da 220 de oro. |

El cooperativo funciona en el mismo dispositivo. Quedan pendientes las partidas por Internet.

## Producción

Los sprites se preparan con [Export-Motion.ps1](../art_pipeline/Export-Motion.ps1), que hornea las poses y la cuerda en atlas. La ejecución en pantalla usa el Canvas y un shader de Unity. Los fondos nuevos de carga y dos torres, y la base aislada del arco, se crearon con la herramienta integrada de imágenes. El símbolo se tomó del archivo local de marca de la app Novvin. [Ficha de Novvin](https://play.google.com/store/apps/details?id=conectate.com)

Las compilaciones anteriores siguen en playtest. Las fuentes de Unity de la 0.4.0 quedaron respaldadas en D:/Unity/CapyQA/Motion/Baseline-0.4.0. [Resultados de pruebas](../playtest/qa-0.5.0/)

## Verificación

Pasaron 8 pruebas de EditMode y 21 de PlayMode. Las pruebas nuevas cubren el momento de daño del arquero, el estado independiente de las torres, la recarga del apoyo y el premio diario de la crecida. Probé el cooperativo desde Unity, abrí la compilación de Windows y grabé la APK instalada en un emulador Android 15. Las grabaciones del emulador son visuales.

[Entrada y refugio](../playtest/Entrada-y-refugio-0.5.0.mp4) · [Cooperativo](../playtest/Cooperativo-0.5.0.mp4)
