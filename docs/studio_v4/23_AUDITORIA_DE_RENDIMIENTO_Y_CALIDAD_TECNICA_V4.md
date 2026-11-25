# CAPY-BATTLE STUDIO V4 — ENTREGABLE 23: AUDITORÍA DE RENDIMIENTO, SHADERS Y CALIDAD TÉCNICA

## 1. Arquitectura Gráfica y Presupuesto Móvil Android
- **Engine:** Unity `6000.3.29f1` (URP 2D / UGUI ScreenSpace).
- **Resolución de referencia móvil:** `1080×1920` retrato con comprobaciones automáticas de geometría en **7 tamaños de pantalla**: `1080×1920`, `1080×2400 (20:9)`, `720×1600`, `1440×3120`, `1536×2048 (3:4 Tablet)`, `1812×2176 (Foldable)` y `1920×1080 (Landscape)`.
- **Compresión de Texturas (`CapyArtImporter.cs`):**
  - Nuevas arenas (`ArenaRuinsV4`, `ArenaAstralV4`) y fondo unificado del Hub (`HubBackdropV4`): máximo `2048px`, compresión GPU Android **`ASTC_6x6`**, sin mipmaps innecesarios en UI, filtración limpia.
  - Emblemas, anillos tácticos, blasones, rayos y tiras `*_idle` / `*_walk`: canal alfa depurado mediante matte limpio en [`StudioV4ArtSynthesizer.cs`](../../unity_project/Assets/_Project/Editor/StudioV4ArtSynthesizer.cs) Los límites de alfa de las tiras se midieron por separado en la auditoría de entrega.

## 2. Eficiencia de Dibujo (Draw Calls & Batching)
- **`CombatPlateGraphic` 7-Layer Bevel (`PortraitMatch.CombatHud.cs`):** En lugar de instanciar 7 `GameObject` separados por botón o chip del HUD, los **7 niveles visuales** (contorno tinta obsidiana, bisel dorado metálico, labio 3D inferior, gradiente vertical de 2 paradas, surco interior, bisel especular superior y 4 remaches diamante) se generan dentro de **un único `VertexHelper` mesh** por componente `MaskableGraphic`, reduciendo el número de objetos necesarios por botón. Las capas se superponen en la malla, por lo que esta estructura por sí sola no mide llamadas de dibujo ni sobrepintado.
- **Estado visual no destructivo (`EnhancedButtonMotion`):** Superpone un único hijo `BrilloEstado` (`raycastTarget = false`, inactivo visualmente cuando `alpha = 0`) sin mutar los colores base de pestañas/estados asignados externamente, con retorno temprano en `Update()` cuando el botón alcanza reposo.
- **Shaders dedicados Studio V4:**
  - [`CapyUiSheen.shader`](../../unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapyUiSheen.shader): Soportes nativos `UNITY_UI_CLIP_RECT`, `_ClipRect`, `Stencil` estándar UGUI y uniforme `_ReducedMotion` (`0`/`1`) para congelar el barrido especular al activar accesibilidad. Limpieza determinista en `ReleaseStudioV4Visuals()`.
  - [`CapySpriteFX.shader`](../../unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapySpriteFX.shader): Conserva propiedades originales (`_MainTex`, `_Color`, `_FlashAmount`, `_FlashColor`) e incorpora `_RimColor`, `_RimStrength` y `_Desaturate` con coste constante O(1) por fragmento.

## 3. Accesibilidad (`Reducir movimiento`), Determinismo e Invariantes de Gameplay
- **Toggle persistente (`CAPY_REDUCED_MOTION`):** Disponible en *Ajustes → Pantalla → Accesibilidad visual* (`Cambiar reducir movimiento`). Atenúa/detiene haces solares del lobby/arena, rotación del `TacticalRingV4`, destellos de `EnhancedButtonMotion`, vista previa animada en Colección y barrido `Capy/UiSheen`.
- **Cero `UnityEngine.Random` en capa visual:** Ningún script visual o de animación creado/modificado en Studio V4 invoca `UnityEngine.Random`; el determinismo de las simulaciones y pruebas de oleadas permanece intacto.
- **Integridad Jugable:** 0 cambios a daño, HP, cadencia, maná, olas, precios, probabilidades gacha, esquema `PlayerSavePayload`, checksum HMAC ni contratos del servidor NOVVIN.
- **Geometría de interfaz.** Las comprobaciones automatizadas cubren los estados incluidos en `UiLayoutAuditPlaytest` y `StudioV4VisualOverhaulPlaytest`. La observación en Android detectó un aviso oculto bajo la ficha del defensor. La corrección desplaza el aviso por encima de la ficha al seleccionar una unidad.

## 4. Muestras del APK v42

La APK se ejecutó en Android 15, 540 × 1.200, x86_64 y SwiftShader. La actividad arrancó en frío en **1.213 ms**, según `am start -W`. Esa métrica termina cuando Android presenta la actividad. Durante el combate se observaron **180.746 KiB PSS** y **306.400 KiB RSS** con `dumpsys meminfo`.

| Vista | Presentaciones únicas | Ventana | Presentaciones/s | P95 entre presentaciones |
| --- | ---: | ---: | ---: | ---: |
| Resultado de victoria 1-01 | 213 | 14,02 s | 15,1 | 105,06 ms |
| Combate 1-01 | 258 | 12,12 s | 21,2 | 67,79 ms |

El muestreo usa las marcas de presentación de la superficie de Unity en SurfaceFlinger. Coincidió con la compilación Android en el equipo anfitrión y usa render por software. Quedan pendientes las mediciones de memoria gráfica, sobrepintado, frecuencia sostenida, consumo y temperatura en teléfonos ARM64. Las capturas de Unity usan D3D11 en una GPU RTX 3050 de portátil y sirven como evidencia visual de escritorio.

## 5. Contadores de render del Editor

Se registraron los contadores del fotograma previo a cada una de las veinte capturas a 1.080 × 1.920 en D3D11. El muestreo abarca **52–191 llamadas de dibujo**, **52–191 grupos de dibujo** y **10–50 cambios de paso**. La ficha de combate registró 54 llamadas y 10 cambios de paso. Desafíos registró 191 llamadas y 50 cambios de paso. Son muestras puntuales de la escena de prueba. La medición del perfilador Android y del sobrepintado por píxel queda pendiente. [Contadores de Unity](https://docs.unity3d.com/6000.0/Documentation/Manual/profiler-counters-reference.html)

## 6. Compilación Final v42 (`2.0.0-beta.19`) y Ejecución Real en Android 16 (API 36)

- **Desglose oficial del Build Report de Unity (`6000.3.29f1`, `IL2CPP Release`, `Managed Stripping Enabled`):**
  - Texturas: `109.1 MB` (`98.7%` de activos de usuario; fondos `ArenaRuinsV4`, `ArenaAstralV4` y `HubBackdropV4` en `ASTC_6x6` a `900.1 KB` c/u sin mipmaps UI).
  - Sonidos: `714.9 KB` (`0.6%`), Shaders: `80.7 KB` (`0.1%`), Otros activos: `509.0 KB` (`0.4%`), Niveles: `2.5 KB`, Cabeceras: `122.2 KB`.
  - **Total User Assets:** `110.6 MB` (`Complete build size` previo al empaquetado: `696.0 MB` para APK híbrido `ARM64 | x86_64` y `621.3 MB` para AAB `ARM64`).
  - **Tamaño empaquetado final:** `108,981,287` bytes (`CapyBattle-StudioV4-Playtest-2.0.0-beta.19-v42.apk`, SHA-256 `dfec83d87d92011fd9067dbca7212fc7e20f7845fdba430958fa5831c20bace9`) y `89,087,080` bytes (`00_CapyBattle-PlayStore-2.0.0-beta.19-v42.aab`, SHA-256 `fea6ded5daa02862f0724a48dba8bd45cf85373c4a6114154571c054948ffb1a`).
- **Vinculación activa de shaders verificada en `PlayMode` GPU (`121/121`):**
  - `Capy/UiSheen` activo sobre el botón principal `¡JUGAR!` (`_homeLevel`) y `Capy/SpriteFX` vinculado en tiempo de ejecución sobre `PreviewAnimado` (Colección), `Guardián` (Teatro de Resultados) y `EnemyView.Art` de jefes activos en combate.
- **Ejecución viva en Emulador Android OS 16 (API 36, `NovvinPlay182Api36`, `1080×2340`, `x86_64`, `SwiftShader`):**
  - `com.novvin.capybattle` (`v2.0.0-beta.19`, `Min API 25`, `Target API 36`, `IL2CPP Release`) se mantuvo estable bajo `PID 5001` recorriendo Portal de Acceso NOVVIN/Invitado → Aviso Inicial (`Arquero de Bambú`) → Lobby del Santuario (`Aguas de Junco`) → Mapa de Campaña (`Región 1/40`, `1-01`).
  - **Consumo medido con `dumpsys meminfo` en ejecución:** `TOTAL PSS: 165,823 KiB` (~`161.9 MiB`), `TOTAL RSS: 249,436 KiB`, `Native Heap: 30,900 KiB`, `Dalvik Heap: 2,752 KiB`.
  - **Estabilidad `logcat`:** `0` cierres inesperados (`FATAL EXCEPTION`, `SIGSEGV`, `SIGABRT`, `ANR`) y `0` errores de Unity o `AndroidRuntime`.
  - **Evidencia visual en `1080×2340`:** [`01_android_login_v4.png`](../../playtest/android_runtime_v4/01_android_login_v4.png), [`02_android_lobby_v4.png`](../../playtest/android_runtime_v4/02_android_lobby_v4.png), [`02b_android_lobby_limpio_v4.png`](../../playtest/android_runtime_v4/02b_android_lobby_limpio_v4.png) y [`03_android_mapa_campana_v4.png`](../../playtest/android_runtime_v4/03_android_mapa_campana_v4.png).
