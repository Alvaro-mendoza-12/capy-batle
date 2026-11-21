# Coordinación 1.1 · Casa, eventos y legibilidad

Base de trabajo compartida: Capy 1.0.0 en E:\CapyMergeDefense_Project. Codex preparó y probó los cambios en D:\Unity\CapyLodge antes de integrarlos. Se incorporaron los ajustes paralelos de lectura de rangos, piedras, texto de daño y aviso de fusión de Antigravity. La entrada y los atlas existentes de personajes y monstruos se usan como base.

## Cambios que tocan archivos compartidos

- PortraitMatch.cs, Encounter, BattleVfx, Pulse y Modes separan las capas de arena y controles. Los avisos cortos se muestran en la franja inferior del tablero. 
- Hub, Refuge, Presentation, Market y Collection dirigen las páginas de cofre, monedas, mercado, equipo y ajustes. Las animaciones del refugio siguen en LivingLobby.
- Lodge usa los nuevos recursos de CapyStory/Lodge. La visita a la casa reutiliza el ciclo de caminata de la mascota. El panda rojo tiene ocho celdas nuevas.
- SaveAndBackendSyncService reconoce partidas anteriores e incorpora el día de regalo diario, el récord de rango y el día de premio de Valle nevado.

Los archivos fuente previos a la integración se respaldan en D:\Unity\CapyLodge\qa\before-sync. Las fichas de mercado usan el catálogo existente de Google Play. El APK de prueba usa firma local y el proyecto de E conserva la configuración de arquitectura para móviles.

