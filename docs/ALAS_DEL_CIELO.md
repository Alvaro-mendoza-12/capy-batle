# Alas del Cielo · Estado de integración

La línea de juego elegida parte del cliente de `872ad91`. La integración conserva en el historial la anterior candidata de `main` (`0109c78`), su servidor NOVVIN, documentación, material de pruebas y herramientas. Las versiones de Android, autenticación, compras y migración de perfiles de esa candidata requieren una nueva comprobación con este cliente. Ningún cambio de Git despliega un servicio ni publica una aplicación en una tienda.

## Qué probar primero

Abre [la guía de ejecución](../README.md) y entra como invitado. En la cubierta verifica el acceso a colección y campaña. Abre el mapa, cambia de región y activa Tempestad. La primera región introduce gradualmente más oleadas. Hay 40 niveles con datos propios, seguidos de generación por reglas. Las mejoras usan costes crecientes con una transición después del nivel 15. La economía todavía necesita mediciones de retención durante varios días.

En Castillos, [el plano](CASTILLOS.svg) representa el estado de las colisiones. Los 16 participantes comparten el área de 120 × 120 m, nueve regiones, dos ríos y seis puentes. La simulación a 50 pasos por segundo resuelve movimiento en el plano, salto, zona, botín, focos, progresión temporal y clasificación. La escena 3D añade relieve, edificios, islas lejanas, telas, agua y modelos articulados. El disparo se dirige en el plano del mapa. El relieve visual sigue una función de altura y las islas del horizonte son paisaje.

El cliente se encuentra en desarrollo. El acceso, el menú y la campaña usan ilustraciones, atlas y animación procedural. El primer pase 3D de Castillos usa mallas generadas en Unity. Faltan escultura final, texturas pintadas por región, clips de rostro y vestuario, revisión de legibilidad en teléfonos, variantes bioclimáticas y validación de rendimiento en equipos de gama baja. Conserva los recursos de origen mientras se revisa cada lote.

## Referencias y decisiones

- El reparto de puntos interactivos de [Free Fire](https://ff.garena.com/en/article/1456/) motiva distribuir el botín por zonas y garantizar un primer cofre cercano en cada punto inicial.
- Las modificaciones de pasos y mapa de [PUBG](https://pubg.com/en/news/1721?category=patch_notes) muestran la importancia de que el radar y las rutas de cruce coincidan. En el reino el agua ralentiza y las plumas dan una alternativa temporal.
- La variedad de lugares y movilidad descrita por [Fortnite](https://www.fortnite.com/news/fortnite-battle-royale-chapter-seven-pacific-break-v39-00-update-notes) inspira el uso de hitos con silueta propia. La geometría de Castillos se construye en el proyecto.
- Para la defensa se consultaron las presentaciones de [Thronefall](https://store.steampowered.com/app/2239150/Thronefall/) e [Isle of Arrows](https://store.steampowered.com/app/1946970/Isle_of_Arrows/). Se prioriza ver la ruta, la casilla con bonificación y el peligro de la siguiente oleada.
- El [diario de dirección artística de HoYoverse](https://genshin.hoyoverse.com/en/news/detail/103681) explica cómo la transición de un paso estrecho al paisaje abierto introduce una región. Oscar probará el encuadre desde el arco en ruinas hasta la orilla, con formas y arquitectura propias.
- Los [parámetros de interfaz de PUBG Mobile](https://www.pubgmobile.com/en/event/Imagiversary/) sirven para revisar la separación entre escenario, marcador y controles. En Castillos el HUD horizontal usa zonas distintas para mapa, avisos, salud y acciones. La campaña mantiene su disposición vertical.
- Las tres referencias de vídeo facilitadas por el equipo se analizan en la [dirección de arte](ARTE_Y_ANIMACION.md). Los vídeos personales quedan fuera del repositorio.

## Verificación reproducible

Para grabar solo el juego principal, define `CAPY_HUB_TOUR=1` y `CAPY_REEL_DIR` al ejecutar la prueba de vídeo. Cubre el saludo, los destinos, el regalo diario, el paso de misiones a equipo, el perfil, el mercado, la boutique, eventos, modos, dos regiones de campaña y la defensa 1-01 con pausa y reanudación. La prueba `FirstDefenseCanBeWonWithTwoArchersAndNoPermanentUpgrades` comprueba la primera victoria por separado.

El botón de cubierta `Iniciar partida` sigue enlazado a `OpenRoyale`. La futura transición de sala de espera, dirigible y salto pertenece a esa entrada. La campaña vertical y sus guardados funcionan independientemente. Los recursos de navegación están en `Resources/Flight`. Los atlas `Quests`, `Harbors` y `Tradewinds` contienen las ilustraciones del menú. `Estuary` y `Realms` corresponden al mapa regional. `Battlegrounds` agrupa los cuatro terrenos de combate. Para cambiar el trazado de la selección de regiones edita `ChartTrail.SetCourse`. Los caminos que siguen los invasores se calculan en `FlightRoute.Build`.

Usa Test Runner en Unity, primero EditMode y después PlayMode. Revisa `SkyRoyaleTests`, `CampaignPacingTests`, `CampaignPlaytest.LocalCupPausesAndReturnsToDeck` y `StudioBalanceAndPerformancePlaytest`. Para capturas define `CAPY_CAPTURE_DIR` en un directorio local y para la secuencia de juego `CAPY_REEL_DIR`. `VisualVerificationPlaytest.FlightReel` usa un perfil temporal y control automatizado. Mantén estas carpetas fuera de Assets.

Para Windows selecciona StandaloneWindows64. La herramienta [BuildPlaytest](../unity_project/Assets/_Project/Editor/BuildPlaytest.cs) acepta `-executeMethod CapyMergeDefense.EditorTools.BuildPlaytest.Run` y `-capyBuildOutput` seguido de una ruta absoluta al ejecutable de destino. Conserva juntos el ejecutable, la carpeta de datos y las bibliotecas.
