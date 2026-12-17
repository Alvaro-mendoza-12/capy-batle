# Capy Battle · Alas del Cielo

Proyecto de desarrollo de Unity para Windows y móvil. El cliente parte de la beta 15 que conserva santuario, colección y defensa por oleadas. **Castillos del Cielo** añade una arena local en tercera persona con 15 bots. La partida se calcula en el dispositivo y se puede iniciar como invitado.

![Partida real de Castillos del Cielo en Unity con cámara horizontal](docs/Castillos-Atalaya.jpg)

## Jugar desde Unity

1. Abre `unity_project` con Unity 6000.3.29f1. Deja que se importen las texturas y los shaders.
2. Abre [ThermalGrove](unity_project/Assets/_Project/Scenes/ThermalGrove.unity) y pulsa Play con una vista vertical 9:16.
3. Entra como invitado. En cubierta, elige **Iniciar partida** y selecciona Brasa, Escarcha o Céfiro. La partida cambia a **horizontal**. En el editor elige una vista 16:9 al entrar en la arena. Windows cambia las dimensiones si la ventana era vertical y las recupera al salir. En pantalla táctil aparecen dos palancas. Para la campaña usa **Mapa**. El selector **Modos** conserva los desafíos anteriores.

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

- [Estado, verificación y referencias](docs/ALAS_DEL_CIELO.md)
- [Plan visual de Oscar](docs/ARTE_Y_ANIMACION.md)
- [Simulación local](unity_project/Assets/_Project/Scripts/Core/SkyRoyale.cs) y [pruebas de simulación](unity_project/Assets/_Project/Tests/EditMode/SkyRoyaleTests.cs)
- [Cámara y representación](unity_project/Assets/_Project/Scripts/Core/SkyWorld.cs), [interfaz](unity_project/Assets/_Project/Scripts/Core/PortraitMatch.Castillos.cs), [arquitectura](unity_project/Assets/_Project/Scripts/Core/SkyArchitecture.cs) y [personajes](unity_project/Assets/_Project/Scripts/Core/SkyMageModel.cs)

La rama `main` es la base de integración. La rama [Oscar](https://github.com/Alvaro-mendoza-12/capy-batle/tree/Oscar) incluye la tarea de dirección de arte y animación en su archivo `AGENTS.md`. Mantén las fuentes, sus licencias y los archivos `.meta` juntos. Los ejecutables, los vídeos de control, las cachés del editor y los secretos de firma quedan fuera del repositorio.
