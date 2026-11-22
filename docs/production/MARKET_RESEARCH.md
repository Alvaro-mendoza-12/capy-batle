# CAPY-BATTLE — Investigación de Mercado y Benchmarking (Fase 2)

**Fecha:** 2026-11-22  
**Base analizada:** `origin/main` (`8f45734`, `Capy Battle 2.0.0-beta.7`, Android Portrait `1080×1920`)  
**Objetivo:** Fundamentar las decisiones visuales, de UX, mecánicas, audio, progresión y rendimiento móvil en referentes comerciales reales del género Merge Defense / Tower Defense / Action-Arcade.

---

## 1. Referentes Comerciales Analizados

### 1.1. Rush Royale (MY.GAMES) — Merge Tower Defense + Colección de Cartas
- **Referencia:** MY.GAMES UI/Art breakdowns (ArtStation / Medium design postmortems).
- **Qué hace excelente:**
  - **Proporciones estilizadas y siluetas fuertes:** cabezas/armas expresivas y perfiles diferenciados para distinguir unidades al instante sobre un tablero caótico de fusiones.
  - **Solución al "problema del arte pequeño":** los retratos en lobby, equipo y fichas ocupan un punto focal grande y animado; no se encierran en miniaturas planas sin personalidad.
  - **Jerarquía de contraste en batalla:** arena en tonos más contenidos/desaturados; unidades activas, rangos, proyectiles y jefes en mayor saturación y luminosidad.
  - **Ergonomía de pulgar:** monedas y estado arriba; acciones de invocación y navegación principal en la zona inferior del pulgar.
- **Aplicación directa en CAPY-BATTLE:**
  - Elevar el contraste figura-fondo en arena (`_battleBackdrop` ligeramente atenuado bajo el carril para que defensores, proyectiles y barras de vida sobresalgan al instante).
  - Unificar tarjetas de héroes/mascotas con marcos de rareza jerárquicos, medalla de nivel y silueta protagonista.

### 1.2. Kingdom Rush (Ironhide Game Studio) — Lectura Instantánea y Contornos
- **Referencia:** Breakdown de dirección artística 2D top-down y animación cuadro a cuadro.
- **Qué hace excelente:**
  - **Contorno tipo "sticker" con doble peso:** contorno exterior oscuro sólido y consistente que despega cada personaje/torre del terreno pintado a mano, combinado con detalles internos más finos.
  - **Anticipación + squash-and-stretch controlado:** cada ataque tiene preparación clara, pico de impacto sincronizado con el proyectil y reacción visible en el enemigo (flash de impacto, partículas y derrota expresiva).
  - **Vida ambiental:** árboles, agua, faroles y pequeños detalles que se mueven suavemente sin competir con las amenazas.
- **Aplicación directa en CAPY-BATTLE:**
  - Estandarizar el sistema de **contorno en 3 capas** (borde exterior tinta oscura `3–5 px`, bisel/borde interior cálido luminoso, relleno saturado + sombra proyectada al suelo) en botones, tarjetas, retratos, perfil y HUD.
  - Añadir sombras proyectadas bajo defensores y enemigos para anclarlos al terreno y mejorar la lectura espacial.

### 1.3. Plants vs. Zombies (PopCap) — Ritmo de Oleadas y Onboarding ICAR
- **Referencia:** Diseño clásico de ritmo de oleadas con banderas y método ICAR (*Introduce, Challenge, Adapt, Reward*).
- **Qué hace excelente:**
  - **Ritmo con respiros y picos claros:** micro-pausas que permiten construir economía antes de avisos dramáticos de oleada grande o jefe.
  - **Onboarding sin muros de texto:** la etapa `1-01` enseña invocación, posicionamiento y defensa jugando en menos de 10 segundos.
  - **Minijuegos con identidad propia:** rompen la fatiga de campaña y refuerzan la economía del refugio.
- **Aplicación directa en CAPY-BATTLE:**
  - Suavizar la transición `1-01 → 1-02` (que en `DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` saltaba `+117 %` en enemigos) para mantener un aprendizaje progresivo real sin castigar de golpe al jugador nuevo.
  - Integrar visualmente los 8 minijuegos del Huerto (incluyendo **Sigilo en la Mansión** e **Incursión Vikinga**) con el mismo lenguaje de paneles biselados y recompensas conectadas a la progresión.

### 1.4. Random Dice (111%) y Lucky Defense (111%) — Fusión, Probabilidad y Claridad de Acción
- **Referencia:** Google Play Store (`com.percent.aos.luckydefense`) y análisis de UX en retrato móvil.
- **Qué hacen excelente:**
  - **Botón Invocar protagonista:** siempre visible en zona de pulgar, comunicando precio y razón exacta cuando no está disponible (falta maná o tablero lleno).
  - **Guía de destino antes de soltar:** el jugador sabe al arrastrar si la casilla moverá, intercambiará o fusionará a un rango superior.
  - **Progresión vertical clara por fragmentos/evoluciones:** cada mejora impacta el combate real, no solo un número cosmético.
- **Aplicación directa en CAPY-BATTLE:**
  - Conservar y pulir la guía visual de arrastre y el botón `Invocar` introducidos en `8f45734`, añadiendo feedback auditivo real (`sfx_summon`, `sfx_merge`, `sfx_enemy_hit`) y estados de botón unificados en todas las pantallas.

### 1.5. The Tower (Tech Tree Games) & Kingdom Guard (Tap4fun)
- **Referencia:** `docs/DIAGNOSTICO_DIFICULTAD_Y_MODOS.md` (`com.TechTreeGames.TheTower`, `com.tap4fun.odin.kingdomguard`).
- **Aplicación directa en CAPY-BATTLE:**
  - Separar limpiamente **combate inmediato** (cristal, oleada, maná, invocación, pulso termal) de **meta-progresión** (perfil, equipo, evoluciones, vestidor, mercado).

---

## 2. Documentación Oficial de Unity y Políticas de Google Play (2026)

### 2.1. Rendimiento Móvil en Unity (Android)
- **Compresión de texturas:** usar **ASTC** en Android (`ASTC 4×4` para UI/personajes nítidos; `ASTC 6×6` para escenarios grandes) en lugar de mantener PNGs sin override a `2048+` en memoria.
- **Separación de Canvas uGUI:** aislar los elementos que cambian cada frame (enemigos, proyectiles, texto flotante, barras de vida) en un sub-Canvas dedicado para evitar reconstruir toda la malla de la UI estática en cada frame.
- **Audio móvil y `AudioMixer`:** rutear canales por buses (`Master`, `Music`, `SFX`, `Ambience`, `UI`), usar `Streaming` + `Vorbis` en música/ambiente largos (`bgm_*`, `amb_*`) y `DecompressOnLoad` en efectos breves (`sfx_*`), con limitación de polifonía/enfriamiento para evitar saturación en oleadas intensas.
- **Raycast Target:** desactivar `raycastTarget` en imágenes decorativas y textos no interactivos para reducir sobrecarga de eventos táctiles.

### 2.2. Políticas Vigentes de Google Play (Verificado Noviembre 2026)
- **Android 16 / API 36 obligatorio:** desde el **31 de agosto de 2026**, toda app nueva y actualización enviada a Google Play debe apuntar a **`targetSdkVersion >= 36`** (Android 16) en formato **Android App Bundle (`.aab`)** con soporte **ARM64** y cumplimiento edge-to-edge.
- **Google Play Billing >= 8.0.0:** las actualizaciones requieren Billing Library `>= 8.0.0` (Capy Battle usa **`8.3.0`** con opción `compra`, guardado antes de consumir, botón de reembolsos en app y revocación server-side de compras anuladas).
- **Límite AAB base:** mantener el `.aab` ágil debajo de `200 MB` (objetivo Capy Battle: `< 80 MB`).

---

## 3. Decisiones Concretas Derivadas del Benchmarking

| Área | Decisión basada en benchmark | Impacto medible esperado |
| --- | --- | --- |
| **Identidad UI** | Eliminar superficies planas sin bisel en Perfil (`ProfileSurface`) y Arcade (`ArcadeKey`), unificando con el kit ilustrado + `CombatPlateGraphic` | Coherencia 100 % entre Lobby, Perfil, Modos, Huerto y Batalla |
| **Perfil y Avatares** | Medallón de avatar con marco exterior tinta + bisel de rareza/evolución + corona de nivel + insignia de cuenta NOVVIN/Invitado | Aspecto comercial de RPG/TD en Lobby, Perfil y Galería |
| **Lectura de Batalla** | Sombra proyectada bajo cada defensor/enemigo + oscurecimiento sutil del fondo de arena + sincronización de ataque/proyectil | Mayor contraste figura-fondo a 1080×1920 y 540×1210 |
| **Audio** | Crear `CapyMixer` real (4 buses), pasar 13 BGM/AMB a `Streaming + Vorbis`, activar `sfx_summon` y `sfx_enemy_hit`, añadir anti-spam por clip | Menor RAM de audio y mezcla profesional sin distorsión |
| **Texturas Android** | Overrides `ASTC 4×4` / `ASTC 6×6` y límites de resolución racionales en los 451 PNGs | Reducción drástica de VRAM y tamaño del `.aab` |
| **Canvas uGUI** | Sub-Canvas dinámico para VFX/entidades en movimiento separado de fondos estáticos | Menor CPU por frame y estabilidad de 60 FPS en Android |
| **Curva 1-01 → 1-04** | Suavizar el salto de oleada 1 en `1-02` (`10 → 8`) y balancear progresión sin perder reto | Curva de aprendizaje justa verificada por simulación PlayMode |
