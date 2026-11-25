# FASE 0 — DIAGNÓSTICO Y AUDITORÍA INTEGRAL DE CAPY-BATTLE

**Estudio:** Equipo Multidisciplinario CAPY-BATTLE (Dirección Creativa, Game Design, Systems Design, Gameplay, IA, UI/UX, Tech Art, QA)  
**Proyecto:** `CAPY-BATTLE` (`com.novvin.capybattle`) · `Unity 6000.3.29f1` · Android (Play Store)  
**Línea base auditada:** Rama `main` (`v40` / `2.0.0-beta.17`), 96 scripts C# (~30.000+ líneas), backend productivo NOVVIN en vivo (`https://conectate.tail9b267c.ts.net`).

---

## 1. Arquitectura Actual Verificada y Sistemas Valiosos a Preservar

La inspección completa del código fuente, catálogo JSON, shaders, assets e integraciones nativas confirma una base de ingeniería sólida en infraestructura, persistencia y autenticación que **debe conservarse al 100%**:

| Dominio | Componentes Verificados | Estado y Valor | Decisión Técnica |
|---|---|---|---|
| **Motor y Renderizado** | Unity `6000.3.29f1`, UGUI multi-canvas (`Canvas` raíz `1080x1920 Expand` + sub-canvas aislado `Recorte de la arena`), shaders `CapyFoliageWind.shader`, `CapyWater2D.shader`, `RefugeMotion.shader`, `PortraitSceneEdges.cs`. | **Sólido** (aisla repintado de combate a 60 FPS). | **Preservar y potenciar** con micro-animaciones de fusión, vórtice de portal y VFX tácticos. |
| **Catálogo e Historias** | 26 retratos en `Resources/`, 53 tiras de animación (`FrameStripLibrary`), 5 biomas base, 54 clips de audio en `CapyMixer` (4 buses: `Music`, `SFX`, `Ambience`, `UI`), 10 minijuegos del Huerto. | **Muy rico en contenido**. | **Preservar e integrar** mecánicamente en los biomas y recompensas. |
| **Autenticación y Seguridad** | `NovvinAuthClient` + PKCE + Deep Link (`capybattle://auth/callback`), `PlayIntegrityClientBridge` (Proyecto Cloud `524338870666`), `SaveAndBackendSyncService` (HMAC SHA-256 + backup + `AuthoritativeClockGuard`), `CloudSaveRetryCoordinator` (409 merge). | **En producción y verificado**. | **Intocable** en contratos DTO y esquema de persistencia. |
| **Monetización y Cumplimiento** | Google Play Billing v8 (`CapyPlayBillingBridge.java`), verificación server-side `/v1/games/capy-battle/purchases/google-play/verify`, webhook RTDN vivo, modal de celebración de compra (`PortraitMatch.PurchaseCelebration.cs`), analítica opt-in. | **En producción y verificado**. | **Conservar SKUs** y añadir feedback háptico + UX mejorada en tienda. |

---

## 2. Diagnóstico Crítico de Brechas Jugables, Visuales y Comerciales (Por qué aún se siente incompleto)

Aunque la infraestructura y el arte base están avanzados, una auditoría jugable profunda desde la perspectiva de un estudio comercial revela **6 deficiencias estructurales críticas**:

### Brecha 1 — 17 de 25 Héroes son Clones Estadísticos (`units_catalog.json`)
- **Hecho verificado:** En `units_catalog.json`, 17 de los 25 personajes utilizan la propiedad `"ability"` apuntando a solo 8 comportamientos base (`capi_frost`, `capi_pyro`, `capi_seismic_golem`, `capi_lightning`, `capi_archer`, `capi_wind_totem`, `capi_alchemist`, `capi_solar_valkyrie`).
- **Impacto:** Desbloquear a `buho_nival`, `ajolote`, `nutria_marina` o `liebre_artica` se siente casi idéntico a usar `capi_frost` con distinto sprite y número de ralentización. No existen **Clases Tácticas** diferenciadas ni una habilidad activa del líder en partidas tempranas (el botón derecho de la fila `-645` queda **vacío** hasta forjar una Reliquia en mid-game).

### Brecha 2 — Escenarios / Biomas Puramente Estéticos (0 Interacción Táctica del Terreno)
- **Hecho verificado (`PortraitMatch.BiomeAtmosphere.cs` + `PortraitMatch.cs:324-380`):** Las 12 casillas del tablero son idénticas (`(i % 3 - 1) * 186`). Cambiar entre *Aguas de Junco*, *Valle Nevado*, *Selva*, *Volcán* y *Eclipse* solo cambia la textura de fondo, tiñe las piedras y mueve 18 puntos de clima.
- **Impacto:** El mapa no genera decisiones de posicionamiento ni reacción durante el combate. No hay casillas con bonificadores elementales/rúnicos ni peligros ambientales interactivos propios de cada bioma.

### Brecha 3 — IA Enemiga Lineal e Incompleta en Roles Tácticos y Legibilidad
- **Hecho verificado (`PortraitMatch.Encounter.cs`):** Existen `Bandit`, `Scout`, `Tank`, `Flyer`, `Slinger`, `Elite`, `AshShaman`, `VoidStalker` y `Queen`, pero:
  1. Falta el arquetipo **Divisible (`Splitter`)** solicitado para generar picos de control de área al partirse en sub-unidades al morir.
  2. El enemigo **Volador (`Flyer` / Polilla)** camina a la misma altura visual que los terrestres sin elevación clara sobre su sombra ni inmunidad a trampas terrestres o vulnerabilidad explícita a *Tiradores*.
  3. El **Hondista (`Slinger`)** contraataca sin un anillo telegrafiado previo sobre el defensor objetivo, impidiendo al jugador esquivarlo mediante reposicionamiento/fusión.
  4. El jugador entra a cada oleada **a ciegas**: no existe un indicador anticipado de la composición de la próxima oleada (*Inteligencia de Oleada*) para preparar su contraataque.

### Brecha 4 — Control del Ritmo de Combate y Sensación de Juego ("Game Feel / Juice")
- **Hecho verificado:**
  - Falta un selector de velocidad **`×1 / ×1.5 / ×2`** en el HUD de combate (estándar obligatorio en *Tower Defense* móviles modernos como *Kingdom Rush*, *Bloons TD 6* y *Rush Royale*).
  - Al fusionar dos capibaras (`TryPlace`), la unidad destino cambia de rango instantáneamente sin un arco visual de convergencia entre casilla origen y casilla destino.
  - No existe respuesta **háptica nativa** en Android en momentos de alto impacto (fusión suprema, sobrecarga, ruptura de escudo, compra celebrada).
  - Visualmente, en el encabezado de batalla (`Encabezado` y `_matchTimerLabel`), la línea `"2:27 · 1 derrotados"` en `y = 733` roza el borde inferior de `Encabezado` (`y = 732`).

### Brecha 5 — Faltan Datos de MVP en Resultados e Inteligencia Táctica en Pausa
- El panel de **Pausa** únicamente ofrece *Continuar* y *Volver al refugio*, desaprovechando el momento en que el jugador quiere revisar qué sinergias activas tiene, qué hacen las casillas rúnicas del mapa actual o ajustar vibración háptica.
- La pantalla de **Victoria / Derrota** muestra una mascota genérica en lugar de premiar al **Héroe MVP real de la partida** (calculado por daño e impacto real) y desglosar su contribución porcentual.

### Brecha 6 — Advertencias Técnicas Pendientes en Google Play Console (`Prueba cerrada - Alpha`)
- En la auditoría real sobre Play Console de la versión previa se detectaron dos avisos oficiales bajo *"Para tu próxima versión"*:
  1. Dependencia `androidx.fragment:fragment:1.1.0` señalada como SDK obsoleto -> requiere actualización a `1.6.2`.
  2. Restricción de orientación/redimensionado en pantallas grandes (tablets/plegables/Chromebooks) -> requiere `android:resizeableActivity="true"` + `screenOrientation="fullUser"` junto con bloqueo inteligente en retrato solo para teléfonos (`smallestWidthDp < 600`).

---

## 3. Veredicto de Auditoría (Objetivos de Reconstrucción Studio V3)

No se requiere reescribir el motor ni romper los datos de jugadores: el estudio reconstruirá **en vivo sobre la arquitectura modular limpia** la profundidad de combate (25 firmas + 6 clases + *Sobrecarga del Líder*), los escenarios interactivos (Casillas Rúnicas + Nodos de Bioma + Meteoros/Ventiscas/Géiseres), la IA enemiga (*Divisible*, telegrafiado de Hondistas, vuelo elevado, *Inteligencia de Oleada*), la ergonomía UI (`×1/×2`, bandeja codificada por color, Pausa Táctica, Resultados MVP), los hápticos cero-permisos y el cumplimiento técnico Play Store cero-advertencias.
