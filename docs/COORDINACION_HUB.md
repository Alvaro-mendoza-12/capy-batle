# Navegación de Capy Merge Defense 0.7.0

La interfaz se integró en E:\CapyMergeDefense_Project\unity_project. La versión de prueba conserva la entrada, el escenario del refugio y las animaciones del trabajo compartido con Antigravity. También incorpora su arena de tres carriles, la mano de cartas, el Comandante IA, Asalto de Jefes y las pantallas de colección. Los cambios se probaron en D:\Unity\CapyHub y se trasladaron después de comparar los archivos de E.

## Decisiones de interfaz

- **Inicio** muestra el refugio, el acceso al cofre, los saldos y Ajustes. El capítulo figura en la tarjeta de Campaña.
- **Batallas** separa Defensa y Desafíos. El modo Oleada despliega por carta y genera enemigos por los tres portales.
- **Equipo** mantiene las mejoras, la colección y el Santuario. Los saldos de oro y gemas abren accesos relacionados con esas acciones.
- **Eventos** ofrece 180 de oro y 15 gemas en la misión de tres fusiones. La marca de recogida se conserva por día.
- **Mercado** permite cambiar 20 gemas por 300 de oro y abrir fichas de paquetes. Los cobros de Google Play siguen pendientes de configuración.
- **Ajustes** permite cambiar música, efectos y ambiente por separado y elegir entre 30 y 60 FPS.

El cofre abre con cualquier saldo. El oro acumulado se guarda hasta que el jugador lo recoge, con un tope equivalente a ocho horas. La cifra desaparece tras cobrar y el saldo de oro se actualiza.

## Referencias consultadas

- [Random Dice: Defense](https://play.google.com/store/apps/details?id=com.percent.royaldice) distingue modalidades PvP, cooperativa y en solitario. Se tomó la idea de organizar la entrada por modalidades.
- [Recursos de Clash Royale](https://support.supercell.com/clash-royale/en/articles/gems-and-gold-8.html) documenta fuentes y usos concretos de oro y gemas. En Capy, los saldos llevan a mejoras, Santuario, eventos y cofre.
- [Clash of Critters](https://play.google.com/store/apps/details?id=com.farlightgames.pgame.gp) mantiene la colección, los eventos y el campamento como destinos separados. Se usó ese criterio para organizar la barra inferior.

## Verificación

La compilación pasó 8 pruebas EditMode y 26 PlayMode. Se abrió en Windows y en un emulador Android. Los paquetes y las capturas están en playtest de E. La copia local previa a la integración quedó en D:\Unity\CapyHub\qa\before-sync.

