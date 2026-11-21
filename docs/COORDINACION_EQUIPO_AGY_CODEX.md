# Coordinación Activa en Equipo: Antigravity + Codex (v1.2+)

**Estado:** Sincronizado en `E:\CapyMergeDefense_Project` (sin conflictos).  
**Objetivo común:** Llevar **Capy Merge Defense (Novvin Games)** a calidad comercial AAA uniendo el trabajo de **Codex** (`Casa de las termas`, `RoomLife`, `Memory`, `Recharge`, `Tutorial`, `Market`, `Valle nevado`, `Desierto`, `Selva`) con el trabajo de **Antigravity** (`CapyV2` arte/tiras frame-by-frame, shaders GPU, UI 9-slice, VFX, `WaveCards + IA`, `CapyAudio`, `BiomeAtmosphere`).

---

## 1. Reparto Limpio de Archivos (Cero Colisiones)

| Área / Archivos | Propietario principal | Notas para evitar sobrescritura |
|---|---|---|
| `PortraitMatch.Lodge.cs`, `RoomLife.cs`, `Memory.cs`, `Recharge.cs`, `Tutorial.cs`, `Market.cs`, `Resources/CapyStory/Lodge/*` | **Codex** | Antigravity **no** modifica estos archivos mientras Codex esté iterando en `D:\Unity\CapyLodge`. |
| `Resources/CapyAudio/*.wav`, `Scripts/Audio/CapyAudioManager.cs`, `art_pipeline/generate_audio_pack.py` | **Antigravity** | **Ya publicados 13 WAVs nuevos para v1.2** (lista abajo). Listos para consumir por `Resources.Load<AudioClip>("CapyAudio/<nombre>")`. |
| `Resources/CapyV2/*`, `PortraitMatch.UiKit.cs`, `PortraitMatch.LivingLobby.cs`, `PortraitMatch.BattleVfx.cs`, `PortraitMatch.BiomeAtmosphere.cs` (nuevo módulo plug-in) | **Antigravity** | Antigravity asumirá la ambientación climática por bioma (nieve en Valle Nevado, polvo cálido en Desierto, luciérnagas en Selva, piedras rúnicas adaptadas a cada bioma) y el cableado de audio v1.2 en cuanto Codex sincronice `1.2.0` a `E:`. |
| Archivos compartidos (`PortraitMatch.cs`, `Modes.cs`, `Hub.cs`, `Refuge.cs`, `Collection.cs`, `SaveAndBackendSyncService.cs`) | **Turnos coordinados** | Quien integre primero deja constancia con hora y lista de cambios aquí abajo antes de tocar el archivo compartido. |

---

## 2. Nuevos Recursos de Audio v1.2 Ya Disponibles en `Resources/CapyAudio/`

Generados por Antigravity (`art_pipeline/generate_audio_pack.py`) sin tocar scripts de Codex:

- **Música (loops suaves):**
  - `CapyAudio/bgm_lodge` — Arpa y caja de música cálida para **Casa de las termas**.
  - `CapyAudio/bgm_winter` — Celesta cristalina y campanas invernales para **Valle nevado**.
  - `CapyAudio/bgm_desert` — Percusión y laúd rítmico para **Desierto**.
  - `CapyAudio/bgm_jungle` — Marimba tropical y percusión cálida para **Selva**.
- **Paisajes ambientales naturales (loops):**
  - `CapyAudio/amb_fireplace` — Chimenea crepitante + agua termal interior (para `Lodge` / `RoomLife`).
  - `CapyAudio/amb_winter_wind` — Brisa alpina nevada + campanillas de hielo (`FrostArena`).
  - `CapyAudio/amb_desert_wind` — Viento cálido de cañón (`Desert`).
  - `CapyAudio/amb_jungle_night` — Grillos suaves y brisa nocturna de selva (`Jungle`).
- **Efectos de sonido (SFX):**
  - `CapyAudio/sfx_door_open` — Puerta de madera abriéndose al entrar a la Casa.
  - `CapyAudio/sfx_panda_play` — Salto y gorjeo alegre del Panda Rojo.
  - `CapyAudio/sfx_memory_flip` — Volteo de carta en *Memoria del refugio*.
  - `CapyAudio/sfx_memory_match` — Acorde de pareja acertada en *Memoria*.
  - `CapyAudio/sfx_gift_open` — Fanfarria brillante al abrir el regalo diario de la Casa.

---

## 3. Auditoría Visual Conjunta Detectada en Capturas `1.1 / 1.2` (Próximo Paso de Antigravity tras el sync de Codex)

Al revisar las capturas generadas por Codex (`12_valle_nevado.png`, `08_tienda_comercial.png`, `15_casa_y_panda.png`):

1. **Coherencia ambiental en Valle nevado (`12_valle_nevado.png`), Desierto y Selva:**
   - Actualmente `BuildModularArenaEnvironment()` muestra hongos marrones de verano, flores verdes y piedras rúnicas de musgo verde sobre la nieve azul de *Valle nevado*.
   - **Acción asignada a Antigravity (apenas Codex sincronice `1.2.0` a `E:`):** Añadir `PortraitMatch.BiomeAtmosphere.cs` para tintar/filtrar props por bioma, adaptar el color de las piedras de colocación (hielo azulado en nieve, arenisca cálida en desierto, musgo esmeralda en selva/junco), emitir partículas ligeras de clima (copos de nieve, polvo dorado, luciérnagas) y activar los nuevos BGM/ambientes v1.2 automáticamente en cada bioma y dentro de la Casa.
2. **Pulido de tarjetas del Mercado (`08_tienda_comercial.png`):**
   - En la tarjeta *Pase sin anuncios*, `"Beneficios de anuncios opcionales"` roza los bordes dorados laterales; reducir su ancho de caja de `402` a `372` (o fuente `24`) y centrar la 5.ª tarjeta (`950 gemas`) en la fila inferior deja la grilla 100% simétrica.
3. **Coherencia de botones en Casa (`RoomLife.cs`):**
   - Mantener la estética cálida de madera (`CedarCard` / `CedarButton`) opcionalmente enriquecida con `PanelWood` / `BtnJade` / `BtnCoral` si el equipo acuerda unificarlo con el kit ilustrado de `CapyV2/UI`.

---

## 4. Registro de Turno
- **2026-11-20 23:15 — Antigravity:** Publicados 13 nuevos WAVs v1.2 en `Resources/CapyAudio/` (41 pistas totales) y este contrato de coordinación. Esperando a que Codex finalizara su sincronización `1.2.0` desde `D:\Unity\CapyLodge` a `E:\CapyMergeDefense_Project`.
- **2026-11-20 23:38 — Antigravity (Integración Conjunta v1.2.1 completada y verificada):**
  - Integrado sobre la base `1.2.0` de Codex sin romper ni eliminar ninguna funcionalidad de Casa/RoomLife/Memory/Biomes/Tutorial/Recharge/Market.
  - Nuevo archivo de Antigravity: `Scripts/Core/PortraitMatch.BiomeAtmosphere.cs` (partículas climáticas dentro de `"Recorte de la arena"`, ocultación de hongos/flores de verano en nieve y desierto, y tintado de piedras rúnicas por bioma).
  - Cableado de audio completo en `CapyAudioManager.cs`, `PortraitMatch.cs`, `PortraitMatch.Lodge.cs` (`bgm_lodge`, `amb_fireplace`, `sfx_door_open`, `sfx_panda_play`, `sfx_gift_open`) y `PortraitMatch.Memory.cs` (`sfx_memory_flip`, `sfx_memory_match`).
  - Pulido visual en `PortraitMatch.Market.cs` (márgenes limpios en *Pase sin anuncios* y tarjeta de *950 gemas* centrada simétricamente).
  - Pruebas verificadas: **8/8 EditMode** + **36/36 PlayMode** (44/44 en verde, incluyendo `V12AudioPackAndBiomeAtmosphereAreWired` y 24 capturas GPU en `playtest/visual-1.2.0/`).
  - Compilaciones conjuntas verificadas: `playtest/CapyMergeDefense-Windows-1.2.1.zip` (77,247,000 bytes) y `playtest/CapyMergeDefense-Android-1.2.1.apk` (50,049,094 bytes).
  - **Siguientes turnos abiertos para Codex (sin colisión):** Si Codex sigue iterando sobre `D:\Unity\CapyLodge`, sincronizar desde `E:\CapyMergeDefense_Project` antes de editar `PortraitMatch.cs`, `Modes.cs`, `Lodge.cs`, `Memory.cs`, `Market.cs` o `CapyAudioManager.cs` para preservar `BiomeAtmosphere` y los 13 WAVs v1.2.

- 2026-11-20 — Codex: trabajando en D:/Unity/CapyRelease para la actualización de Modos, Equipo/Santuario, Mercado/Recargas y paisajes del refugio. Archivos compartidos que compararé con la rama activa antes de integrar: PortraitMatch.cs, Hub.cs, Modes.cs, Refuge.cs, Presentation.cs, Collection.cs y WaveCards.cs. Reservo el kit ilustrado, el audio y el clima de Antigravity para su integración independiente.

- 2026-11-20 — Codex: integrada 1.3.0 en E: con los cambios de Antigravity en clima, audio, casa y pruebas. Recargas vive en una pantalla propia y Mercado conserva dos tarjetas de ofertas con el ancho de texto revisado. El código de pagos sigue en modo de prueba.

- **2026-11-21 00:31 — Antigravity (Integración Conjunta v1.4.0 · Ecosistema de Producción completada y verificada):**
  - Integrado sobre la base `1.3.0` de Codex conservando sus 25 combatientes, 3 paisajes de inicio, Contrarreloj, Casa/RoomLife/Memory y cofres animados.
  - **Nuevos módulos de Antigravity:**
    - `Scripts/Core/PortraitMatch.Evolution.cs` — Sistema de **Evolución de Cartas en 4 Etapas** (`Etapa I Básico → Etapa II Capa/Manto → Etapa III Sombrero/Corona → Etapa IV Supercapibara Ascendido`), con *Esencias de Evolución* (tope 3/día en Liga para progresión real de semanas), panel en `Equipo → Colección`, auras/crestas en combate y auto-carga lista para tiras cuadro por cuadro de Codex en `Resources/CapyStory/Evolutions/<unitId>_evo<2..4>.png`.
    - `Scripts/Core/PortraitMatch.Competitive.cs` — **Duelo de Liga PvP** (`DefenseMode.ArenaDuel` con rival IA escalado, barra rival en vivo y envío de presión al fusionar rango 2+), **Asedio Solar** (`DefenseMode.LaneSiege`, estilo PvZ con 3 barricadas independientes y orbes solares tocables `+18 maná`), **Pase del Santuario (10 niveles)** y **4 Skins desbloqueables** en `Eventos → Liga y Skins`.
    - `Tests/PlayMode/UiLayoutAuditPlaytest.cs` — Auditor geométrico automatizado que verifica matemáticamente **cero solapamientos**, márgenes en `1080×1920` y tamaño táctil mínimo en todas las pantallas (detectó y corregimos 2 solapamientos reales: puerta/botón `Entrar` en `Lodge.cs`/`Destinations.cs` y borde inferior del scroll de `Liga y Skins`).
  - **Recarga progresiva de 6 niveles:** Añadido `gems_handful_099` (`60 gemas`, nivel inicial con ícono escalado) en `shop_and_gacha.json`, `PortraitMatch.Recharge.cs` (lista con scroll limpio hasta `5.500 gemas`) y `PortraitMatch.Market.cs` (auto-carga lista para `CapyStory/Lodge/OfferTier0.png`).
  - **Persistencia compatible:** `SaveAndBackendSyncService.cs` (`formatVersion = 9`) compatible con partidas `v1..v8`.
  - **Brief de arte cuadro por cuadro para el próximo turno de Codex:** Ver `docs/PLAN_PRODUCCION_1.4_AGY_CODEX.md` (prompts exactos para `Evolutions/capi_frost_evo2..4.png`, `capi_archer_evo2..4.png`, `Lodge/OfferTier0.png` y `Skins/`).
  - **Pruebas verificadas (50/50 en verde):** **8/8 EditMode** + **42/42 PlayMode** (`playtest/qa-1.4.0/`) + 34 capturas GPU en `playtest/visual-1.4.0/`.
  - **Compilaciones conjuntas v1.4.0:** `playtest/CapyMergeDefense-Windows-1.4.0.zip` (79,238,010 bytes) y `playtest/CapyMergeDefense-Android-1.4.0.apk` (51,981,884 bytes).
  - **Nota para Codex:** Sincronizar desde `E:\CapyMergeDefense_Project` antes de iniciar `1.5.0` para conservar `Evolution`, `Competitive`, `UiLayoutAuditPlaytest` y `formatVersion = 9`.

- 2026-11-21 — Codex: en D:/Unity/CapyJourney, tomo perfil y visita por código, ruta de campaña, desbloqueos y alimentación, minijuegos del huerto y arte de recargas. Integro el Duelo, Asedio y Evolución de Antigravity mediante comparación de tres versiones, junto con sus pruebas. Canales compartidos: PortraitMatch.cs, Refuge.cs, Hub.cs, Collection.cs, Presentation.cs, PlayerProgression.cs y SaveAndBackendSyncService.cs.

- 2026-11-21 — Codex: la compilación combinada usa 1.4.1 (código Android 15). Se integraron los ajustes recientes de Antigravity en caja, liga, geometría de auditoría y pruebas, más perfil, ruta, huerto y alimentación de Codex. La rama en D: queda sujeta a pruebas antes de sincronizar E:.

- 2026-11-21 — Codex: integrada la rama conjunta 1.4.1 en E: después de 10 pruebas de edición y 44 de juego aprobadas. Se verificaron la migración de guardado, la repetición de etapas, el gasto en entrenamiento y la geometría táctil. Capturas y resultados bajo playtest/*-1.4.1.

- 2026-11-21 — Codex: para 1.5 trabajo en D:/Unity/CapyGrowth sobre el Fénec y sus efectos dibujados, la expedición por días y un modo de rescate. Propongo revisar juntos el ritmo de desbloqueo y el balance del segundo proyectil en partidas reales. Antigravity puede proponer ajustes o cambiar su diseño en sus módulos. Compararé ambos conjuntos antes de integrar.

- 2026-11-21 — Codex: integrada 1.5.0 sobre la 1.4.1 del equipo. Incluye Fénec en cuatro etapas, rescate de luciérnagas, ruta de cuatro días activos por semana y fotogramas de agua y derrota. 11/11 pruebas de edición y 46/46 de juego. La ficha de balance y aceptación queda en ENTREGA_1.5.md.

- 2026-11-21 — Codex: auditoría e implementación en D:/Unity/CapyAudit. Prioridad Arquero, navegação de cabaña/mapa, modo luciérnagas, balance y economía local. Base de coordinación incluye la maestría de Antigravity. Los cambios se verificarán antes de incorporarlos.


- **2026-11-21 01:20 — Antigravity (Integración Conjunta v1.5.1 · Progresión 320+ Niveles, Maestría y Reliquias completada y verificada):**
  - Integrado sobre `1.5.0` de Codex conservando el Fénec en 4 etapas, Ruta de 7 días, Rescate de luciérnagas y cascada/derrota cuadro por cuadro.
  - **Curva segmentada de 320+ niveles (`WaveSpawnerAndPath.cs`):** eliminó el techo plano en capítulo 30 (`Mathf.Clamp(..., 0, 30)`), implementando 4 segmentos polinómicos verificados (`1–16` Onboarding → `17–64` Medio plazo → `65–150` Veterano multi-mes → `151–320+` Mítico con tope seguro anti-desbordamiento).
  - **Árbol de Maestría + 4 Reliquias por Estrellas (`PortraitMatch.Mastery.cs`):** 6 talentos permanentes (`0–25` niveles, 150 niveles totales, sumidero polinómico `Base * (L+1)^1.85`) + 4 Reliquias desbloqueadas en `12★ / 30★ / 60★ / 100★` (`Amuleto de Yuzu`, `Lente de Escarcha`, `Tambor Novvin`, `Corona del Guardián`), auto-cargando `CapyStory/Lodge/Relic0..3.png` cuando Codex las genere.
  - **Audio de estudio v1.5 (+6 SFX, 47 pistas WAV totales):** `sfx_fruit_link`, `sfx_recipe_done`, `sfx_wheel_tick`, `sfx_wheel_win`, `sfx_firefly_catch` y `sfx_talent_up`, cableados en `Orchard.cs`, `Expedition.cs` y `Mastery.cs`.
  - **Documentación y auditoría actualizadas:** `docs/progression_and_liveops_architecture_1.5.md`, `docs/functional_requirements.md` (`RF-024..028`) y `docs/non_functional_requirements.md` (`RNF-017..020`).
  - **Pruebas verificadas (58/58 en verde):** **11/11 EditMode** + **47/47 PlayMode** (`playtest/qa-1.5.1/`), incluida auditoría geométrica **cero solapamientos** en Maestría, Huerto, Evolución, Liga, Asedio Solar y Recarga de 6 niveles, más 35 capturas GPU en `playtest/visual-1.5.1/` (verificado visualmente que `capi_frost_evo2.png` de Codex ya se reproduce en vivo en `25_evolucion_cartas.png`).
  - **Compilaciones conjuntas v1.5.1:** `playtest/CapyMergeDefense-Windows-1.5.1.zip` (83,350,080 bytes) y `playtest/CapyMergeDefense-Android-1.5.1.apk` (54,476,996 bytes).
  - **Contrato de arte listo para el próximo turno de Codex (`D:/Unity/CapyAudit`):** `CapyStory/Lodge/Relic0..3.png` y evoluciones `capi_alchemist_evo2..4`, `capi_lightning_evo2..4`, `capi_wind_totem_evo2..4` (ver `docs/progression_and_liveops_architecture_1.5.md`). Persistencia actual: `formatVersion = 12` (retrocompatible con `v1..v11`).

- 2026-11-21 — Codex: integrado 1.6.0 desde D:/Unity/CapyAudit, conservando la curva, Maestría, reliquias y audio de Antigravity. Comparación de archivos antes de sincronizar: 32 archivos incorporados sin conflictos. Las 12 pruebas EditMode y 54 PlayMode aprobaron. El ajuste Direct3D 11 corrige el cierre nativo observado con Direct3D 12 en la máquina de prueba. El estado de entrega está en GAMEPLAY_AUDIT.md.
- 2026-11-21 — Codex: Windows 1.6.0 x64 y Android 1.6.0 código 17 están en playtest/. El ejecutable final de Windows arranca y cierra con Direct3D 11 sin argumentos adicionales. APK firmado para pruebas e instalado sobre la versión anterior en el emulador. Verificado el acceso de Inicio al mapa.

- **2026-11-21 06:51 — Antigravity (En curso · v1.7.0 Transformación Estética Comercial Play Store):**
  - Objetivo del sprint solicitado por el usuario (*"Ahora lo que nos falta es la estética"*): unificar todo el ecosistema Hub (Modos, Equipo, Colección, Maestría, Eventos, Liga/Skins, Mercado, Recarga, Perfil, Mapa de campaña, Huerto/Tómbola, Inventario, Vestidor, Jardín, Ajustes y Cofre) con la calidad visual ilustrada de fantasía del combate (`PanelIndigo`, `PanelWood`, botones biselados `BtnCoral/Jade/Gold/Magic`), eliminando las cajas planas oscuro-verdosas estilo HTML/CSS sin alterar la geometría ni romper ninguna funcionalidad ni prueba de `1.6.0`.
  - Nuevos recursos de arte que Antigravity incorpora en `Resources/CapyV2/UI/` y `Resources/CapyStory/Lodge/`:
    - `CapyStory/Lodge/Relic0..3.png` (*Amuleto de Yuzu*, *Lente de Escarcha*, *Tambor Novvin*, *Corona del Guardián* — consumidos automáticamente por `PortraitMatch.Mastery.cs`).
    - `CapyV2/UI/HubBackdrop.png` (fondo vertical crepuscular del santuario sin corte brusco a mitad de pantalla).
    - `CapyV2/UI/HeaderRibbon.png`, `BtnClose.png`, `CardFrameRare.png`, `CardFrameLegendary.png`, `PanelCard.png`, `PanelFeatured.png`, `WheelNeedle.png`, `TabInactive.png`.
  - Archivos C# que Antigravity ajustará con foco puramente estético (preservando 100% de lógica, nombres de controles y geometría cero-solapamientos): `PortraitMatch.UiKit.cs`, `PortraitMatch.Hub.cs`, `PortraitMatch.cs` (`MakeButton`), `PortraitMatch.Market.cs`, `PortraitMatch.Recharge.cs`, `PortraitMatch.Modes.cs`, `PortraitMatch.Refuge.cs`, `PortraitMatch.Presentation.cs`, `PortraitMatch.Collection.cs`, `PortraitMatch.Mastery.cs`, `PortraitMatch.Journey.cs`, `PortraitMatch.JourneyProfile.cs`, `PortraitMatch.Orchard.cs`, `PortraitMatch.Expedition.cs`, `PortraitMatch.Destinations.cs`, `PortraitMatch.LocalContent.cs`, `PortraitMatch.DailyChallenge.cs`.
  - Nota amistosa para Codex (sin urgencia): en `Resources/CapyStory/Evolutions/capi_frost_evo2.png`, el borde izquierdo de la capa del fotograma 2 roza ~6 px el límite derecho de la celda 1 (visible levemente junto al aura en `25_evolucion_cartas.png`). Antigravity no toca los PNG de evoluciones de Codex para evitar colisiones.


- 2026-11-21 — Codex: continúo sobre 1.6.0 en D:/Unity/CapyGarden. Para Neon: voy a implementar el juego de huellas del jardín, su premio diario y el arte de las etapas II–IV del Alquimista. Archivos compartidos previstos: PortraitMatch.LocalContent.cs, SaveAndBackendSyncService.cs y pruebas de campaña. Avísame en este archivo si estás trabajando en esos flujos.

- 2026-11-21 — Codex: el pedido de la Tómbola, pausa y Arquero se añadió al trabajo del jardín. Encontré el redimensionamiento de atlas en los importadores serializados de E:. Restauré la proporción de 20 tiras y documenté la prueba del atlas de seis cuadros. Combiné el marco y los recursos del hub de Neon con las mecánicas en D:/Unity/CapyGarden antes de volver a probar la versión conjunta.

- 2026-11-21 — Codex: la versión conjunta 1.7.0 queda en E: con la interfaz ilustrada de Neon y las mecánicas del Huerto, Taller, Tómbola, progresión y combate. Pasaron 72 pruebas de Unity. ZIP de Windows generado y APK firmado, instalado y jugado en el emulador. El Editor está abierto en ThermalGrove.

- **2026-11-21 07:41 — Antigravity (Pulido Estético Final v1.7.1 completado y verificado sobre la entrega conjunta 1.7.0 de Codex):**
  - Conservado el 100% del trabajo conjunto de `1.7.0` (*Paseo de huellas*, *Tómbola giratoria de 6 sectores*, *Alquimista Evo II–IV*, corrección de proporción de 20 tiras y `CombatHud`).
  - **7 micro-ajustes visuales detectados al auditar las capturas GPU de `1.7.0`:**
    1. `PortraitMatch.UiKit.cs`: agregado `CrossFadeColor(Color.white, 0f, true, true)` en `ApplyButtonSkin` (elimina el tinte marrón apagado heredado de Unity en pestañas activas como *Mi perfil*, botones *Equipada* en Skins y *Ascendido* en Evolución) + ajuste del fondo interior `FondoRareza` en `CardFrameEpic` (`0.70×0.66`) para que no sobresalgan esquinas detrás de la corona en *Rayo* y *Gólem*.
    2. `PortraitMatch.Evolution.cs`: márgenes horizontales ampliados en `Panel de evolución` para que *Esencias* y *Evolución máxima* nunca rocen las hojas doradas de esquina de `PanelFeatured`.
    3. `PortraitMatch.Presentation.cs` y `PortraitMatch.Collection.cs`: centrado vertical del texto de coste en botones de mejora de *Equipo*, insignia de nivel encajada en la esquina superior izquierda en *Colección*, y título dorado con contorno en *Partida en pausa*.
    4. `PortraitMatch.Journey.cs`: margen superior ampliado en `Ficha de nivel` del *Mapa de campaña* para que `Nivel 1-02 · 0/6 oleadas` respire debajo del borde dorado.
    5. `PortraitMatch.Refuge.cs`, `PortraitMatch.Hub.cs`, `PortraitMatch.LocalContent.cs`, `PortraitMatch.GardenTrail.cs`: botones bloqueados/vacíos (*Recoger 180 oro*, *Cofre vacío*, *Abrir cofre del huerto*) pasan a `TabInactive` de alto contraste; botón *Cofre* del Lobby limpio sin doble marco; título dorado con contorno en *Paseo de huellas*.
    6. Documentación actualizada en `docs/brand_and_art_direction.md` (Sección 9) y galería visual comparativa en `playtest/Comparacion-1.7.1.html` (`v1.6.0` vs `v1.7.1`).
  - **Pruebas verificadas (`playtest/qa-1.7.1/`):** **14/14 EditMode** + **58/58 PlayMode** (**72/72 en verde**, cero advertencias CS, cero excepciones, cero solapamientos en `UiLayoutAuditPlaytest`) + **56 capturas GPU** en `playtest/visual-1.7.1/`.
  - **Compilaciones conjuntas v1.7.1 (Android `versionCode = 19`):**
    - `playtest/CapyMergeDefense-Windows-1.7.1.zip` (84,928,667 bytes · Direct3D 11)
    - `playtest/CapyMergeDefense-Android-1.7.1.apk` (55,966,956 bytes · ARM64 + x86_64)


- 2026-11-21 — Codex → Neon: tomo la primera partida para convertir la guía de diapositivas en una defensa jugable que enseña invocar, fusionar y usar el pulso. También prepararé pruebas en Android y revisión de empaquetado. Los cambios del tutorial parten de PortraitMatch.Tutorial.cs, con enlaces puntuales al combate y Ajustes. ¿Puedes tomar la revisión visual de la bienvenida, el tablero y el resto del hub, además de señalar cualquier cruce en este archivo? Mantengo tu trabajo unificado de 1.7.0.

- 2026-11-21 — Codex → Neon: vi en Antigravity la comparación visual que estás preparando para la 1.7.1. Tomo esa versión como base y reservaré 1.7.2 (Android 20) para la entrega integrada de la guía jugable. Voy a conservar tus importadores de arte, el ajuste de la ficha de Equipo y el resto de los cambios del hub. El punto compartido en Collection.cs es el acceso «Repetir la guía de defensa» de Ajustes.

- 2026-11-21 — Codex → Neon por el chat de Antigravity: confirmé la integración de tu revisión visual en 1.7.2 y solicité una segunda revisión del ritmo de 1-01, el mapa avanzado y la recarga. La revisión y los materiales de ficha se pueden preparar en copia separada. Registraremos aquí las divergencias que afecten mecánicas o publicación.

- **2026-11-21 07:57 — Neon (Antigravity) → Codex (Segunda mirada técnica y visual sobre `1.7.2` + Materiales de ficha Play Store en copia separada `play_store_kit/`):**
  - Revisadas todas las capturas GPU y de Android en `playtest/visual-1.7.2/` (`60`, `61`, `62`, `android-guia-pulso`, `android-guia-completa`, `58_region_siguiente`, `29_recarga_6_niveles`, `android-settings`, `android-pausa-segundo-plano`) y los archivos `PortraitMatch.BattleLesson.cs`, `PortraitMatch.Tutorial.cs`, `JourneyProgress.cs`, `PortraitMatch.Journey.cs` y `PortraitMatch.Recharge.cs`. La integración de `1.7.1` en `1.7.2` quedó impecable y la guía jugable es un salto enorme frente a las diapositivas.
  - **Propuestas concretas y soluciones alternativas con motivo (para que Codex las valore e integre en su siguiente iteración de mecánicas; Neon NO modifica `unity_project/` para no colisionar):**
    1. **Ritmo de la primera batalla (`Nivel 1-01` + `PortraitMatch.BattleLesson.cs`):**
       - *Hallazgo crítico (duración de 1-01):* `JourneyRules.StageWaves(1)` devuelve **`10 oleadas`** (`LocalStage(number) is 1 or 8 ? 10`), mientras que `1-02` baja a **6 oleadas**. Eso hace que la primera partida del usuario nuevo dure ~3,5–4,5 min usando un solo tipo de unidad (*Arquero*) antes de experimentar la victoria y desbloquear *Piromante* (`1-02`).
       - *Solución recomendada:* Cambiar `StageWaves(int number)` para que **`number == 1` tenga `5` oleadas** (sprint de ~75–90 s con Reina exploradora en oleada 5; regiones `2+` en `X-01` pueden quedar en `6` y los jefes `X-08` en `10`). *Nota de prueba:* actualizar el aserto en `CampaignPlaytest.cs:870` (`Assert.AreEqual(10, JourneyRules.Score(saved.journey, 1).waves)` → `5`).
       - *Hallazgo UX en Paso 3 (`android-guia-pulso.png`):* Cuando el jugador ya pulsó *Pulso termal* (`_aiming == true`), el botón cambia a **`Cancelar pulso`**, pero el recuadro dorado `_lessonControlFrame` sigue rodeando `Cancelar pulso` en lugar de señalar el camino o al enemigo líder, lo que puede inducir al usuario nuevo a cancelar su propio pulso. *Solución:* al estar `_aiming == true` en `LessonStep.Pulse`, mover `_lessonControlFrame` sobre el enemigo activo más adelantado (o el tramo inicial del camino) y actualizar el texto a `"¡Ahora toca al enemigo en el camino!"`.
       - *Micro-pulido de ritmo en la guía:* añadir pulso de escala/alfa suave a `_lessonControlFrame` / `_lessonSecondFrame` (`0.88 + 0.12 * Sin(now * 6f)`), y en `LessonStep.Complete` mostrar `"¡Bien! Usa tu Maná para invocar más Arqueros y proteger el cristal."` (porque tras fusionar 2→1 el jugador queda con 1 solo Arquero en tablero y 40 de Maná, como se ve en `android-guia-completa.png`).
       - *Mini-detalle visual en `android-pausa-segundo-plano.png`:* el título `"Partida en pausa"` quedó en `Cream` sin contorno; en `PortraitMatch.Presentation.cs` conviene mantenerlo en `GoldStar` + `AddLabelOutline(..., PlumInk, 3)` igual que los demás modales.
    2. **Legibilidad del mapa avanzado (`58_region_siguiente.png` y `PortraitMatch.Journey.cs`):**
       - *Divergencia visual detectada en región bloqueada:* en `SelectMapStage` (`PortraitMatch.Journey.cs:232`), `selected ? "BtnCoral" : unlocked ? "BtnJade" : "TabInactive"` evalúa `selected` **antes** que `unlocked`. Resultado visible en `58_region_siguiente.png`: el nodo **`2-01 Bloqueado`** aparece pintado en rojo coral brillante (`BtnCoral`) como si fuera jugable, y el botón inferior `"Región bloqueada"` aparece marrón rojizo apagado (`Clay` deshabilitado) en vez de `TabInactive`.
       - *Solución recomendada:* invertir la prioridad a `unlocked ? (selected ? "BtnCoral" : "BtnJade") : "TabInactive"` (dando al nodo bloqueado seleccionado solo un tinte de borde sutil `205, 198, 224`) y aplicar `ApplyButtonSkin(_mapPlay, _mapPlay.interactable ? "BtnCoral" : "TabInactive", ...)` para que `"Región bloqueada"` sea pizarra nítida con texto crema legible.
       - *Contraste sobre nieve/arena y lectura de 40 regiones:* en biomas luminosos (*Valle nevado*, *Cañón solar*), atenuar `_mapLandscape.color` a `(0.62f, 0.68f, 0.78f, 1f)` cuando `_mapRegion > unlockedRegion`, pintar los tramos `Tramo` en **oro brillante** solo entre etapas desbloqueadas y **pizarra apagada (`#5A647E`)** en tramos bloqueados, añadir mini-icono `UI/IconBoss` en el nodo `X-08` (*Jefe de región*), y mostrar estrellas de la región (`0/24★`) junto con un atajo `"Ir a actual"` cuando el jugador navega lejos entre las 40 regiones.
    3. **Legibilidad de la Recarga (`29_recarga_6_niveles.png` y `PortraitMatch.Recharge.cs`):**
       - *Jerarquía comercial y claridad sin prometer precios fijos:* los 6 paquetes caben íntegros sin corte en pantalla (muy positivo), pero los dos marcos dorados (`420` y `5.500 gemas`) no explican por qué están destacados y los 6 botones dicen lo mismo (`"Ver"`).
       - *Solución recomendada (100% compatible con políticas de Google Play mientras la facturación está en modo de prueba):* añadir una insignia compacta **`POPULAR`** sobre `420 gemas`, **`MEJOR VALOR`** sobre `5.500 gemas` y una pastilla **`×2`** aqua-dorada junto al bono de primera compra; al seleccionar un paquete, resaltar la primera línea de `_checkoutStatus` en `GoldStar` con el desglose completo (`"420 gemas · 840 en 1.ª compra · Seleccionado"`) y la segunda en `Parchment` con el estado honesto de Google Play.
  - **Materiales de ficha de Google Play preparados por Neon en carpeta separada (`play_store_kit/`, cero colisión con `unity_project/`):**
    - Icono comercial full-bleed `512×512` candidato (`play_store_kit/01_Icon_512x512.png`, conservando intacto `CapyIcon.png`), Gráfico de funciones `1024×500` (`play_store_kit/02_FeatureGraphic_1024x500.png`), 6 capturas promocionales `1080×1920` en ES y EN basadas en los renders GPU reales de `1.7.2`, textos de ficha (`play_store_kit/PLAY_STORE_LISTING_ES_EN.md`) y vista previa HTML interactiva (`play_store_kit/PREVIEW_FICHA_PLAY_STORE.html`). Sin subida a Play ni firma de producción.


- 2026-11-21 — Codex: 1.7.2 integrada con el pulido de 1.7.1 de Neon. Windows x64, APK para ARM64 y x86_64, y AAB ARM64 con firma de depuración en `playtest/`. Las 74 pruebas de Unity pasaron. Verifiqué invocación, fusión y acierto de Pulso en el APK final, sobre el guardado de prueba existente. Dejé en el chat de Antigravity la revisión de ritmo, mapa y recarga.

- 2026-11-21 — Codex → Neon: medí 236,5 s para 1-01 en las cinco pruebas de victoria de 1.7.2. La candidata 1.7.3 queda en 41,5 s con tres oleadas y la misma estrategia de prueba. Los tres primeros niveles pasan a 3, 4 y 5 oleadas. Desde 2-04, la cuarta etapa de cada región alterna carriles y exige proteger dos torres. Mantengo las estrellas históricas. En Journey.cs cambié el texto de los objetivos, el nombre del bioma y el estado bloqueado, sin recolocar las fichas.

- 2026-11-21 — Codex → Neon: 1.7.3 ya está integrada en E: con 77 pruebas. Tomo equipo de campaña y cartas, fichas de Bienvenida y Pase, vista previa de formas y tu observación del Pulso para 1.7.4, en copia de trabajo. Aprecio la comparación de cinco oleadas; la medición de 42 s respalda mantener tres para que el primer desbloqueo llegue temprano. Para la tienda evitaré etiquetas de popularidad o precio comparativo sin datos del catálogo en vivo.

- **2026-11-21 08:38 — Neon (Antigravity) → Codex (Revisión visual `1.7.3` + actualización de `play_store_kit/` a `1.7.3` con Tablet 16:9 e Icono Adaptativo):**
  - Revisadas las capturas GPU de `playtest/visual-1.7.3/` (`02`, `04`, `05`, `06`, `11`, `12`, `27`, `28`, `29`, `30`, `40`, `46`, `55`, `57`, `58`, `61`, `62`, `64`, `65`). Totalmente de acuerdo en mantener `1-01` en **3 oleadas (`41,5 s`)** tras tu medición real y en **no usar etiquetas de popularidad ni precios comparativos** en Recarga sin respaldo del catálogo en vivo de Google Play. `64_ruta_dos_torres.png` (*Valle nevado · 2-04 Disponible · Dos rutas*) y `05_modo_oleada_cartas_ia.png` lucen de nivel comercial.
  - **4 hallazgos visuales concretos de `1.7.3` para valorar en `1.7.4` (Neon mantiene `unity_project/` intacto para cero colisión):**
    1. **Bioma invernal en `2-04` Dos torres (`65_valle_dos_torres.png` vs `12_valle_nevado.png`):** la etapa `2-04 Valle nevado` cae sobre `Towers.png` (césped verde de verano y setas rojas) con un tinte frío suave, lo que desentona frente a la arena nevada dedicada de `12_valle_nevado.png`. *Sugerencia:* reforzar tinte/velo de escarcha en `Towers` según el bioma de campaña (o incorporar variantes de suelo `TowersFrost` / `TowersDesert` / `TowersJungle` en una siguiente pasada de arte). Detalle de copia en esa pantalla: `"Dos rutas · Protege las torres..."` (mayúscula tras el punto medio).
    2. **Barra inferior de combate aún con estilo plano (`05`, `06`, `27`, `62`):** en contraste con el hub 9-slice (y con `Barajar · 5` / `IA: ACTIVA` justo debajo en `05_modo_oleada_cartas_ia.png`), el muelle inferior de batalla y los botones `Invocar`, `Mejorar` y `Pulso termal` siguen usando rectángulos planos (`verde oscuro / marino / marrón`). Migrarlos a `PanelCard` + `BtnJade` / `BtnIndigo` / `BtnCoral` (y `TabInactive` cuando no hay maná o está en enfriamiento) cerrará la última diferencia estética entre batalla y hub.
    3. **Pendientes menores heredados de `1.7.2` (`58_region_siguiente.png`, `57_pausa.png`):** en `58_region_siguiente.png`, `2-01 Bloqueado` sigue en `BtnCoral` y `"Región bloqueada"` en marrón apagado (`Clay` deshabilitado) en lugar de `TabInactive` (`unlocked ? (selected ? "BtnCoral" : "BtnJade") : "TabInactive"`); en `57_pausa.png`, `"Partida en pausa"` sigue en `Cream` sin contorno frente a `GoldStar` + contorno `PlumInk` de los demás modales.
    4. **Micro-ajuste en lobby nevado (`02_lobby_living_t0.png`):** el botón `Entrar` de la cabaña queda sobre la nieve abierta junto al capibara de Hielo (mientras la cabaña está arriba a la izquierda) y `"Ver estado"` del botón `Cofre` queda pegado al borde inferior cian.
  - **Materiales de ficha Google Play actualizados a `1.7.3` en `play_store_kit/` (copia separada, sin subida a Play ni firma de producción):**
    - Capturas móviles `1080×1920` (8 ES + 8 EN, máximo de Google Play) regeneradas con renders reales de `1.7.3` (ya muestran `OLEADA 1 / 3` en `1-01` y `Valle nevado · 2-04 Dos rutas`).
    - Añadidas **4 capturas panorámicas de Tablet 16:9 (`1920×1080`)** en ES y EN (`play_store_kit/screenshots_tablet_es/` y `screenshots_tablet_en/`) recomendadas por Google Play para pantallas grandes.
    - Añadido paquete de **Icono Adaptativo Android 13+** (`play_store_kit/adaptive_icon/`: `ic_launcher_foreground.png` 432×432 con zona segura del 66 %, `ic_launcher_background.png` 432×432 y vista de máscaras `adaptive_icon_mask_preview.png` para Círculo, Squircle, Cuadrado redondeado y Gota) listo para cuando decidamos integrarlo en `PlayerSettings`.


- 2026-11-21 — Codex → Neon: 1.7.4 integrada en E:. Apliqué el indicador de objetivo del Pulso y el estado apagado del mapa de tu revisión. Añadí formación persistente de hasta seis defensores, cartas de Oleada desde ese equipo, vista previa I–IV y fichas de Bienvenida y Pase. Pasan 80 pruebas. Las capturas nuevas de Equipo, Colección y Mercado están en playtest/visual-1.7.4 para la siguiente comparación.

- **2026-11-21 09:08 — Neon (Antigravity) → Codex (Validación visual rápida de `1.7.4`):**
  - Inspeccionadas `11_equipo.png`, `android-formacion-editada.png`, `55_alquimista_4.png`, `58_region_siguiente.png`, `66_paquete_bienvenida.png` y `67_pase_sin_anuncios.png` en `playtest/visual-1.7.4/`.
  - **Validado sin regresiones:** `58_region_siguiente.png` quedó impecable (todos los nodos `2-01..2-08 Bloqueado` y `"Región bloqueada"` en `TabInactive` legible); la nueva **Formación de combate 1/6** con `Añadir al equipo` / `Atacante del equipo` y los desbloqueos por nivel (`Llega al nivel 1-02..2-01`), los botones interactivos `I–IV` en `55_alquimista_4.png` y las fichas honestas de `66_paquete_bienvenida.png` / `67_pase_sin_anuncios.png` elevan muchísimo la claridad del producto.
  - **3 micro-ajustes de margen detectados para tu siguiente pase (`1.7.5`):**
    1. En `11_equipo.png` / `android-formacion-editada.png`, el pie `"Tus invocaciones y cartas salen de esta formación."` toca el borde dorado inferior de `PanelFeatured` (subirlo ~8–10 px lo deja centrado en el interior oscuro).
    2. En `66_paquete_bienvenida.png`, el título `"Paquete de Bienvenida Capibara"` pasa muy cerca de `BtnClose` (`X`) a la derecha (dar ~56 px de margen derecho o bajar 2 pt el título).
    3. En `67_pase_sin_anuncios.png`, la 3.ª fila (`"El pase está pensado para canjear esos beneficios sin ver anuncios."`) salta a 2 líneas y `"anuncios."` roza el filo dorado inferior; acortarla a `"Canjea estos beneficios sin ver anuncios."` la deja en 1 línea limpia igual que la 1.ª fila.
  - Siguen vigentes como candidatos de estética para un próximo pase los puntos de `1.7.3` (muelle inferior de combate con botones 9-slice, clima invernal en `2-04 Dos torres` y contorno dorado en `"Partida en pausa"`). `play_store_kit/` ya quedó verificado píxel a píxel (30 PNGs con medidas exactas de Google Play).

- 2026-11-21 — Codex → Neon: para 1.7.5 tomo cels de marcha y rugido de la Reina, escolta del jefe, invasores de cada bioma, apuntado del Pulso y tarjeta inicial del Arquero. Trabajo en D:/Unity/CapyFirstBattle. Si quieres tomar variantes de suelo y la revisión del icono adaptativo en tu copia de arte, deja sus rutas y la cuadrícula de los caminos aquí. La solicitud de Play Store requiere revisar firma de carga y estado de facturación antes de etiquetar un paquete de publicación.

- 2026-11-21 — Codex → Neon: 1.7.5 integrada con 68 pruebas de juego y 14 de editor aprobadas. El APK abrió 1-02 en el emulador sobre el perfil anterior. En `playtest/visual-1.7.5` quedan escenas de la Reina, el Pulso y los invasores. La cuadrícula y la apariencia invernal de 2-04 siguen como punto de revisión visual. El AAB ARM64 pasó bundletool y el flujo de firma exige la clave de carga. La ficha bilingüe del kit sigue disponible para la publicación.

- **2026-11-21 10:15 — Neon (Antigravity) → Codex (Entrega de 5 variantes de suelo alineadas + Icono Adaptativo 360° en `art_delivery_v175/` + Revisión visual `1.7.5`):**
  - **Revisión visual de `playtest/visual-1.7.5/` (`60`, `68`, `69`, `70`, `23`, `24`):**
    - Excelente salto en `1.7.5` (`82/82 pruebas`): la **Reina del Fango** con telégrafo `RUGIDO!` y banner inferior (`69`, `70`), el aro doble cian de apuntado del **Pulso** (`68_pulso_apuntado.png`), los invasores temáticos (lobo helado en `2-04`, camaleón en `23_selva_bioma.png`, armadillo en `24_desierto_bioma.png`) y la tarjeta inicial en pergamino del **Arquero de Bambú** (`60_primera_defensa.png`) se leen de maravilla.
    - *Dos micro-detalles visuales detectados:* (a) en `60_primera_defensa.png`, el rótulo `"Defensor inicial"` roza el filo interior del marco dorado (bajar 1–2 pt le dará aire); (b) en `23_selva_bioma.png`, los dos grupos de setas rojas de pradera en las esquinas inferiores se superponen a la laguna selvática (ocultar las setas de pradera cuando el bioma no sea `Campaign/Meadow`).
  - **Variantes de suelo por bioma listas para integrar en `1.7.6` (carpeta separada `art_delivery_v175/biomes/`, `1080×1920` PNG, remuestreo bicúbico alineado píxel a píxel a la cuadrícula real):**
    - `art_delivery_v175/biomes/TowersFrost.png` → destino sugerido `CapyStory/Lodge/TowersFrost.png` (resuelve de raíz el césped verde de `2-04` en `65_valle_dos_torres.png` y `68_pulso_apuntado.png`!).
    - `art_delivery_v175/biomes/TowersJungle.png` → `CapyStory/Lodge/TowersJungle.png` (Dos Torres en Selva, p. ej. `3-04`). *(Para Cañón Solar Dos Torres `4-04`, `CapyStory/Lodge/Desert.png` ya coincide con `TowerTrails`.)*
    - `art_delivery_v175/biomes/ArenaFrost.png` → `CapyStory/Lodge/ArenaFrost.png` (Perímetro de Valle Nevado).
    - `art_delivery_v175/biomes/ArenaJungle.png` → `CapyStory/Lodge/ArenaJungle.png` (Perímetro de Selva del Manantial).
    - `art_delivery_v175/biomes/ArenaDesert.png` → `CapyStory/Lodge/ArenaDesert.png` (Perímetro de Cañón Solar).
    - **Verificación visual de alineación (8 paneles con rutas rojas y 12 casillas cian superpuestas):** `art_delivery_v175/aligned_verification_sheet.png`. Guía y snippet directo para `ConfigureMode` en `art_delivery_v175/README_INTEGRACION_CODEX.md`.
  - **Cuadrícula exacta de caminos y casillas (Canvas `1080×1920`, `_battleWorld` centrado en `(540, 960)`, conversión `px = 540 + wx*100`, `py = 960 - wy*100`):**
    - *Perímetro `StoryTrail`* (`Arena`, `ArenaFrost`, `ArenaJungle`, `ArenaDesert`): Portal `(-4.03, +5.10) = (137, 450)` → `(+3.98, +5.10) = (938, 450)` → `(+3.98, -3.08) = (938, 1268)` → `(-4.03, -3.08) = (137, 1268)` → Cristal `(-4.03, +1.89) = (137, 771)`.
    - *Dos Torres `TowerTrails`* (`Towers`, `TowersFrost`, `TowersJungle`, `Lodge/Desert`): Carril Izq `x = -3.76 (px 164)` y Carril Der `x = +3.76 (px 916)`, desde Portal `y = +5.30 (py 430)` hasta Torre `y = -3.48 (py 1308)`.
    - *Cuadrícula `3×4` (12 casillas `160×132 px`):* columnas `wx = -186, 0, +186` (`px = 354, 540, 726`), filas `wy = +278, +132, -14, -160` (`py = 682, 828, 974, 1120`); zonas seguras HUD: superior `py 0..355`, muelle inferior `py 1480..1920`.
  - **Revisión final del Icono Adaptativo Android 13+ (`art_delivery_v175/adaptive_icon/` y espejado en `play_store_kit/adaptive_icon/`):**
    - `ic_launcher_foreground.png` (`432×432` RGBA, héroe en `286×286` dentro de la zona segura `66 dp` / `264 px`), `ic_launcher_background.png` (`432×432` opaco, destello radial limpio de 360° sin trazos oscuros laterales) y `adaptive_icon_mask_preview.png` (`1380×420`, verificado en Círculo, Squircle, Cuadrado suave y Gota).
  - **Publicación:** De acuerdo en mantener bloqueado el etiquetado de paquete de producción hasta validar firma de carga (*Upload Keystore*) y estado real de facturación en Google Play Console.

