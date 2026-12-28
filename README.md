# Capy Battle · Alas del Cielo

El cliente de Unity conserva la campaña, el santuario y la colección. **Iniciar partida** abre el puerto de **Alisios · Eclipse** en Godot 4.8. La isla, las animaciones de combate y los efectos se ejecutan con el motor original. La partida local admite un jugador y bots hasta completar 50 o 60 participantes.

## Probar Alisios

- Para jugar directamente, abre [project.godot](godot_alisios/project.godot) en Godot 4.8 y pulsa F5.
- En **Galería 3D**, alterna entre siete personajes y quince armas. Arrastra para girar, usa **Zoom** y elige **Equipar**. Pulsa **Volver** para verlo en la cubierta de Unity o **Jugar** para subir al globo.
- Elige individual, dúos o escuadra. Salta con Espacio y vuelve a pulsar para abrir el paracaídas. Dirige el descenso con WASD o la palanca táctil. Consulta [controles, poderes y pruebas](docs/ECLIPSE.md).

![Modos, campaña, eventos, logros y ruta de los guardianes en Unity](docs/Festival.jpg)

## Campaña y vida a bordo

Entra como invitado y pulsa **Campaña** en cubierta para elegir una región y un nivel. El sello naranja indica la etapa seleccionada. Un candado marca las etapas que todavía debes abrir. Gana la última etapa disponible para abrir la siguiente. Repetir una etapa permite mejorar las estrellas y el tiempo.

En **1-01** invoca dos arqueros y toca uno y después el otro para fusionarlos. También puedes arrastrarlos. Prueba a fusionarlos sobre el molino. La primera fusión allí en cada oleada frena al grupo y devuelve 8 de maná. En las defensas de una sola ruta pasa un mensajero por oleada. Tócalo para recibir hasta 6 de maná. Desde **1-02**, si esperas a que pase entre los dos sellos recibes hasta 10 en total y el Pulso se recarga dos segundos antes.

| Victoria | Oleadas | Oro base al ganar por primera vez | Objetivo para ganar 2 frutas extra | Nuevo modo o retrato |
| --- | ---: | ---: | --- | --- |
| 1-01 | 3 | 226 | Tutorial | Dos torres |
| 1-02 | 4 | 240 | Conserva al menos 6 vidas | Asedio solar y Capitán del Alba |
| 1-03 | 5 | 261 | Activa el molino | Contrarreloj |
| 1-04 | 6 | 284 | Atrapa el correo entre los sellos | Asalto de jefes |
| 1-05 | 7 | 335 | Logra un combo elemental | Sigilo en la Mansión |
| 1-06 | 8 | 389 | Realiza una fusión de rango 3 o superior | Incursión Vikinga |
| 1-07 | 9 | 446 | Activa el molino en dos oleadas | |
| 1-08 | 10 | 946 | Conserva al menos 8 vidas | Hechicero de Bruma |
| 2-08 | 10 | 1 146 | Conserva al menos 8 vidas | Reina del Sol |

En **Perfil → Avatares → Capi de Junco** puedes probar cada retrato antes de conseguirlo. Elige **Solo las mías** en la colección para ver las mascotas que puedes entrenar. Durante el combate y en los minijuegos, **Pausa → Sonido y pantalla** permite cambiar el volumen, la fluidez y los efectos con el reloj detenido.

Las misiones sin completar incluyen un acceso a la actividad correspondiente. Al cumplir el objetivo, el mismo espacio permite recoger el premio. **Cofre** distingue el oro acumulado durante tu ausencia del regalo diario. La **Boutique** permite probar cosméticos y el **Mercado** reúne los paquetes y canjes. Las compras con dinero requieren la plataforma de facturación correspondiente.

## Botín y entrenamiento

**Mapa de campaña** muestra la recompensa de la victoria según la etapa, la semana, la maestría y el contrato de Tempestad. En una semana sin bonificación, con maestría inicial y sin Tempestad, la primera victoria de 1-01 da 226 de oro. Son 46 de las tres oleadas y 180 del estreno. Al repetirla se reciben 46 de oro, o 17 al pasar al ritmo de práctica. El oro por oleada deja de crecer después de la oleada 30.

| Actividad | Recompensa |
| --- | --- |
| Primera victoria de una etapa | Oro de oleadas, bono de estreno y 4 frutas. Los finales de región dan 350 de oro extra, 22 frutas en total, 3 semillas y 2 esencias. |
| Objetivo opcional desde 1-02 | 2 frutas adicionales al superar por primera vez la etapa cumpliendo el objetivo. Consúltalo en el mapa y en la pausa. |
| Repeticiones de campaña | 3 victorias completas al día entre todas las etapas. Cada una da oro de oleadas y 3 frutas. Después se obtiene el 35 % del oro de oleadas, 1 fruta y hasta 1 fragmento. |
| Defensas fuera de la campaña | 4 partidas diarias con botín completo entre todos los modos. Se cuenta una partida al acabar con una oleada superada o ganar. Los premios propios del evento se calculan aparte. |
| Ruta de los guardianes | Juega en 4 días distintos de la semana para cobrar 24 frutas y 2 esencias. |
| Expedición semanal | Suma 5 victorias o rondas del Taller para cobrar 240 de oro, 12 frutas y 2 semillas. |

**Equipo** muestra cuántos entrenamientos quedan. Subir un nivel o reforzar un atributo usa un entrenamiento compartido además de los recursos indicados. El cupo diario crece de 4 en la primera región a 8 en la quinta. Intenta mejorar a tu atacante principal y reserva fruta para los acompañantes. El Arquero puede subir a nivel 2 con 50 de oro y 2 fragmentos. Al comienzo tiene un límite de nivel 3 y el de cada atributo es 1. Avanzar en la campaña eleva ambos límites.

Los personajes pendientes muestran su etapa mínima. Los capibaras básicos se unen por campaña. Para otros animales, después de alcanzar su etapa, completa su reto, reúne 5 fragmentos o adopta con gemas. Los fragmentos tempranos se guardan y los integrantes ya adquiridos se conservan. El formato de guardado 23 incorpora los contadores nuevos y permite importar versiones anteriores.

## Jugar desde Unity

1. Abre `unity_project` con Unity 6000.3.29f1. Deja que se importen las texturas y los shaders.
2. Abre [ThermalGrove](unity_project/Assets/_Project/Scenes/ThermalGrove.unity) y pulsa Play con una vista vertical 9:16.
3. Instala Godot 4.8 como `godot` en el PATH o define `CAPY_GODOT` con la ruta completa de su ejecutable antes de abrir Unity. Entra como invitado y elige **Iniciar partida** o **Galería 3D**.
4. En el editor y en Windows, el juego abre Godot como proceso independiente. En Android se usa una actividad privada de la misma aplicación en horizontal. Unity recupera el personaje y los resultados locales al regresar. Las dos aplicaciones deben poder acceder a la carpeta de datos de la partida.

El procesador de compilación crea `Alisios.zip` en `Library/Alisios` y lo incorpora a StreamingAssets junto a los avisos de licencia. Para distribuir en Windows x64 instala las plantillas de exportación de Godot 4.8 o apunta `CAPY_GODOT_WINDOWS` a `windows_release_x86_64.exe`. Android resuelve el motor desde Gradle. Verifica en Unity las pruebas PlayMode y en un teléfono el giro de pantalla, el regreso a cubierta, el audio y el uso de memoria antes de publicar una compilación.

**Fuentes de arte.** Los 29 archivos de Blender de [Alisios](fuentes/Alisios) se gestionan con Git LFS. Instala Git LFS y ejecuta `git lfs pull` para editarlos. Para jugar basta con los modelos incluidos en el proyecto. El conversor `tools/alisios/deck.py` genera las mallas de cubierta de Unity con las animaciones de reposo y saludo. Se conserva el código de Castillos del Cielo para las pruebas del prototipo anterior.

## Desarrollo y trabajo compartido

Para probar la integración HTTP con Unity, ejecuta `node backend/novvin-capy-service/tests/unity-http-fixture.js "<ruta a Unity.exe>" "<directorio de informes>"` desde la raíz del proyecto, con el editor cerrado. El proceso abre el servidor local con una base temporal, simula las respuestas de Google y ejecuta las pruebas EditMode. Guarda `unity-http.xml` y `unity-http.log` en el directorio indicado. Para la facturación en dispositivos consulta [el catálogo y las condiciones de activación](docs/05_google_play_products.md).

- [Estado, verificación y referencias](docs/ALAS_DEL_CIELO.md)
- [Plan visual de Oscar](docs/ARTE_Y_ANIMACION.md)
- Prototipo anterior — [Simulación local](unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs) y [pruebas de simulación](unity_project/Assets/_Project/Tests/EditMode/SkyRoyaleTests.cs)
- Prototipo anterior — [Cámara y representación](unity_project/Assets/_Project/Scripts/Core/SkyWorld.cs), [interfaz](unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Castillos.cs), [arquitectura](unity_project/Assets/_Project/Scripts/Core/SkyArchitecture.cs) y [personajes](unity_project/Assets/_Project/Scripts/Core/SkyMageModel.cs)

La rama `main` es la base de integración. La rama [Oscar](https://github.com/Alvaro-mendoza-12/capy-batle/tree/Oscar) incluye la tarea de dirección de arte y animación en su archivo `AGENTS.md`. Mantén las fuentes, sus licencias y los archivos `.meta` juntos. Los ejecutables, los vídeos de control, las cachés del editor y los secretos de firma quedan fuera del repositorio.
