# CAPY-BATTLE STUDIO V4 — ENTREGABLE 23: AUDITORÍA DE RENDIMIENTO, SHADERS Y CALIDAD TÉCNICA

## 1. Arquitectura Gráfica y Presupuesto Móvil Android
- **Engine:** Unity `6000.3.29f1` (URP 2D / UGUI ScreenSpace).
- **Resolución de referencia móvil:** `1080×1920` retrato con soporte dinámico verificado en **7 viewports**: `1080×1920`, `1080×2400 (20:9)`, `720×1600`, `1440×3120`, `1536×2048 (3:4 Tablet)`, `1812×2176 (Foldable)` y `1920×1080 (Landscape)`.
- **Compresión de Texturas (`CapyArtImporter.cs`):**
  - Nuevas arenas (`ArenaRuinsV4`, `ArenaAstralV4`) y fondo unificado del Hub (`HubBackdropV4`): máximo `2048px`, compresión GPU Android **`ASTC_6x6`**, sin mipmaps innecesarios en UI, filtración limpia.
  - Emblemas, anillos tácticos, blasones, rayos y tiras `*_idle` / `*_walk`: canal alfa depurado mediante matte limpio en [`StudioV4ArtSynthesizer.cs`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Editor/StudioV4ArtSynthesizer.cs) (borde cero halo grisáceo).

## 2. Eficiencia de Dibujo (Draw Calls & Batching)
- **`CombatPlateGraphic` 7-Layer Bevel (`PortraitMatch.CombatHud.cs`):** En lugar de instanciar 7 `GameObject` separados por botón o chip del HUD, los **7 niveles visuales** (contorno tinta obsidiana, bisel dorado metálico, labio 3D inferior, gradiente vertical de 2 paradas, surco interior, bisel especular superior y 4 remaches diamante) se generan dentro de **un único `VertexHelper` mesh** por componente `MaskableGraphic`, evitando aumentar el conteo de objetos de escena o romper batching UI.
- **Estado visual no destructivo (`EnhancedButtonMotion`):** Superpone un único hijo `BrilloEstado` (`raycastTarget = false`, inactivo visualmente cuando `alpha = 0`) sin mutar los colores base de pestañas/estados asignados externamente, con retorno temprano en `Update()` cuando el botón alcanza reposo.
- **Shaders dedicados Studio V4:**
  - [`CapyUiSheen.shader`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapyUiSheen.shader): Soportes nativos `UNITY_UI_CLIP_RECT`, `_ClipRect`, `Stencil` estándar UGUI y uniforme `_ReducedMotion` (`0`/`1`) para congelar el barrido especular al activar accesibilidad. Limpieza determinista en `ReleaseStudioV4Visuals()`.
  - [`CapySpriteFX.shader`](file:///D:/CapyBattle_Studio/unity_project/Assets/_Project/Resources/CapyStory/Shaders/CapySpriteFX.shader): Conserva propiedades originales (`_MainTex`, `_Color`, `_FlashAmount`, `_FlashColor`) e incorpora `_RimColor`, `_RimStrength` y `_Desaturate` con coste constante O(1) por fragmento.

## 3. Accesibilidad (`Reducir movimiento`), Determinismo e Invariantes de Gameplay
- **Toggle persistente (`CAPY_REDUCED_MOTION`):** Disponible en *Ajustes → Pantalla → Accesibilidad visual* (`Cambiar reducir movimiento`). Atenúa/detiene haces solares del lobby/arena, rotación del `TacticalRingV4`, destellos de `EnhancedButtonMotion`, vista previa animada en Colección y barrido `Capy/UiSheen`.
- **Cero `UnityEngine.Random` en capa visual:** Ningún script visual o de animación creado/modificado en Studio V4 invoca `UnityEngine.Random`; el determinismo de las simulaciones y pruebas de oleadas permanece intacto.
- **Integridad Jugable:** 0 cambios a daño, HP, cadencia, maná, olas, precios, probabilidades gacha, esquema `PlayerSavePayload`, checksum HMAC ni contratos del servidor NOVVIN.
- **Zero Layout Overlap:** Auditado automáticamente mediante `UiLayoutAuditPlaytest` y `StudioV4VisualOverhaulPlaytest` tras cada lote.
