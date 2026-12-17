# Capy Battle · Alas del Cielo

Proyecto de desarrollo de Unity para Windows y móvil. El cliente parte de la beta 15 que conserva santuario, colección y defensa por oleadas. **Castillos del Cielo** añade una arena local en tercera persona con 15 bots. La partida se calcula en el dispositivo y se puede iniciar como invitado.

![Modos, mapa de campaña, mercado, recargas y perfil en Unity](docs/Puerto.jpg)

## Campaña y vida a bordo

Entra como invitado y pulsa **Campaña** en cubierta para elegir una región y un nivel. El sello naranja indica la etapa seleccionada. Un candado marca las etapas que todavía debes abrir. Gana la última etapa disponible para abrir la siguiente. Repetir una etapa permite mejorar las estrellas y el tiempo.

En **1-01** invoca dos arqueros y toca uno y después el otro para fusionarlos. También puedes arrastrarlos. Prueba a fusionarlos sobre el molino. La primera fusión allí en cada oleada frena al grupo y devuelve 8 de maná. En las defensas de una sola ruta pasa un mensajero por oleada. Tócalo para recibir hasta 6 de maná. Desde **1-02**, si esperas a que pase entre los dos sellos recibes hasta 10 en total y el Pulso se recarga dos segundos antes.

| Victoria | Nuevo modo | Retrato para el perfil |
| --- | --- | --- |
| 1-01 | Dos torres | |
| 1-02 | Asedio solar | Capitán del Alba |
| 1-03 | Contrarreloj | |
| 1-04 | Asalto de jefes | |
| 1-05 | Sigilo en la Mansión | |
| 1-06 | Incursión Vikinga | |
| 1-08 | | Hechicero de Bruma |
| 2-08 | | Reina del Sol |

En **Perfil → Avatares → Capi de Junco** puedes probar cada retrato antes de conseguirlo. Elige **Solo las mías** en la colección para ver las mascotas que puedes entrenar. Durante el combate y en los minijuegos, **Pausa → Sonido y pantalla** permite cambiar el volumen, la fluidez y los efectos con el reloj detenido.

Las misiones sin completar incluyen un acceso a la actividad correspondiente. Al cumplir el objetivo, el mismo espacio permite recoger el premio. **Cofre** distingue el oro acumulado durante tu ausencia del regalo diario. La **Boutique** permite probar cosméticos y el **Mercado** reúne los paquetes y canjes. Las compras con dinero requieren la plataforma de facturación correspondiente.

En Windows conserva el ejecutable, sus bibliotecas y la carpeta de datos juntos. Elige **Iniciar partida** para acceder al prototipo de Castillos, separado de la campaña. La nueva versión de ese modo se integrará más adelante.

## Jugar desde Unity

1. Abre `unity_project` con Unity 6000.3.29f1. Deja que se importen las texturas y los shaders.
2. Abre [ThermalGrove](unity_project/Assets/_Project/Scenes/ThermalGrove.unity) y pulsa Play con una vista vertical 9:16.
3. Entra como invitado. Para probar la arena local elige **Iniciar partida** y selecciona Brasa, Escarcha o Céfiro. La partida cambia a **horizontal**. En el editor elige una vista 16:9 al entrar en la arena. Windows cambia las dimensiones si la ventana era vertical y las recupera al salir. En pantalla táctil aparecen dos palancas. El selector **Modos** conserva los desafíos anteriores.

| Acción en Castillos | Windows | Pantalla táctil |
| --- | --- | --- |
| Desplazamiento relativo a la cámara | WASD | Palanca izquierda |
| Girar la vista | Flechas o arrastre con el botón derecho | Arrastrar sobre el mundo |
| Lanzar magia hacia delante | Clic izquierdo | Palanca derecha desplazada |
| Buscar un rival visible y lanzar magia | Mantener F | Mantener el centro de la palanca derecha |
| Saltar | Espacio | Saltar |
| Talento de clase | E | Botón de talento |
| Saludar | G | Saludar |
| Pausa y regreso | Escape | Pausa |

Gana el último en pie. El minimapa tiene el norte arriba. La tormenta cierra la zona en un máximo de dos minutos y medio. El agua ralentiza a los jugadores. Los puentes y las plumas permiten cruzarla deprisa. Pasa sobre los objetos para recogerlos. Los focos Cometa, Prisma y Eco sustituyen la magia básica. Es posible esquivar proyectiles al saltar.

Los niveles de ronda, el escudo y el foco vuelven a su estado inicial al comenzar. El historial conserva partidas, victorias y mejor puesto. Se premian hasta cuatro rondas diarias que duren al menos 25 segundos o consigan una eliminación. La progresión de la colección continúa por separado. En campaña, fusiona sobre el molino para frenar la oleada y ganar maná. Activa **Tempestad** en el mapa si quieres aceptar más enemigos y vida a cambio de un 30 % de oro adicional al ganar.

## Desarrollo y trabajo compartido

Para probar la integración HTTP con Unity, ejecuta `node backend/novvin-capy-service/tests/unity-http-fixture.js "<ruta a Unity.exe>" "<directorio de informes>"` desde la raíz del proyecto, con el editor cerrado. El proceso abre el servidor local con una base temporal, simula las respuestas de Google y ejecuta las pruebas EditMode. Guarda `unity-http.xml` y `unity-http.log` en el directorio indicado. Para la facturación en dispositivos consulta [el catálogo y las condiciones de activación](docs/05_google_play_products.md).

- [Estado, verificación y referencias](docs/ALAS_DEL_CIELO.md)
- [Plan visual de Oscar](docs/ARTE_Y_ANIMACION.md)
- [Simulación local](unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs) y [pruebas de simulación](unity_project/Assets/_Project/Tests/EditMode/SkyRoyaleTests.cs)
- [Cámara y representación](unity_project/Assets/_Project/Scripts/Core/SkyWorld.cs), [interfaz](unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Castillos.cs), [arquitectura](unity_project/Assets/_Project/Scripts/Core/SkyArchitecture.cs) y [personajes](unity_project/Assets/_Project/Scripts/Core/SkyMageModel.cs)

La rama `main` es la base de integración. La rama [Oscar](https://github.com/Alvaro-mendoza-12/capy-batle/tree/Oscar) incluye la tarea de dirección de arte y animación en su archivo `AGENTS.md`. Mantén las fuentes, sus licencias y los archivos `.meta` juntos. Los ejecutables, los vídeos de control, las cachés del editor y los secretos de firma quedan fuera del repositorio.
