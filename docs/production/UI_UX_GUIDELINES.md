# CAPY-BATTLE — Guías de Interfaz, Minijuegos Full-Screen y Diseño Responsive (2.0.0-beta.9)

## 1. Arquitectura de Navegación (Mapa de Pantallas)

```
Presentación NOVVIN → Carga Capy Battle → Acceso (NOVVIN / Invitado)
  └── Lobby Vivo (Aguas de Junco / Aldea nevada / Playa del Sol)
        ├── Barra superior (anclada al borde superior seguro): Oro · Gemas · Ajustes (Audio / Gráficos / Cuenta)
        ├── Acceso rápido: Cofre offline · Píldora de identidad (→ Perfil) · Paisajes · Casa de las termas
        ├── Accesos inferiores de acción: Jardín de mascotas · Niveles / Mapa de campaña
        └── Navegación principal (zona del pulgar):
              ├── Inicio
              ├── Modos → [Defensa (4)] · [Desafíos (5)] · [Huerto (10 minijuegos full-screen)] · Mapa de campaña
              ├── Equipo → [Alineación] · [Colección / Mejoras / Evolución] · [Maestría / Reliquias] · [Santuario]
              ├── Eventos → [Cosecha / Estaciones] · [Biomas] · [Liga, Pase y Skins] · [Expedición semanal] · [Desafío diario]
              ├── Mercado → [Ofertas / Paquetes] · [Recarga de gemas + Reembolsos] · [Canjes] · [Vestidor Skins & Armas]
              └── Perfil → [Mi perfil + Medallón + Mascotas + Avatares + Jardín + Inventario] · [Visitar guardián]
```

## 2. Plantilla Comercial Full-Screen para los 10 Minijuegos (`PortraitMatch.MinigameKit.cs`)

Todos los minijuegos secundarios (*Cosecha de temporada*, *Taller frutal*, *Tómbola*, *Rescate de luciérnagas*, *Saltos del Junco*, *Cruce de corrientes*, *Memoria del refugio*, *Sigilo en la Mansión*, *Incursión Vikinga* y *Paseo de huellas*) comparten una estructura vertical adaptable de 3 zonas sin recuadros diminutos ni espacios muertos:

1. **Zona Superior — HUD del Juego (`PinPortraitEdge(..., upper: true)`):**
   - Margen superior respetando `Screen.safeArea` (notch, cámara perforada y bordes curvos).
   - Título alineado a la izquierda, botón de **Pausa (`78×78 px`)** y botón **Cerrar (`88×88 px`)** con separación de `19 px`.
   - Píldoras en vivo de objetivo, puntuación, progreso/barra visual, temporizador o vidas según el minijuego.
2. **Zona Central — Área Jugable Protagonista (`StretchPortraitBand`, `1044 px` de ancho = `96,7%` útil):**
   - Expande dinámicamente su altura entre el HUD superior y el dock inferior en pantallas alargadas (`19.5:9`, `20:9`, `20.15:9` Moto G04) manteniendo escalado uniforme en el mundo interno cuando la física requiere proporciones fijas (*Saltos del Junco*, *Sigilo*, *Incursión Vikinga*, *Taller*, *Tómbola*, *Paseo*, *Memoria*).
   - Cero espacios vacíos muertos; cada minijuego integra escenario ilustrado, respuesta visual y SFX reales (`sfx_fruit_link`, `sfx_recipe_done`, `sfx_firefly_catch`, `sfx_memory_flip/match`, `sfx_wheel_tick/win`, `sfx_victory`).
3. **Zona Inferior — Controles al Alcance de los Pulgares (`PinPortraitEdge(..., upper: false)`):**
   - Todos los controles de movimiento, carril, salto, habilidades (`Capa de sombra`, `Grito de tormenta`) y acciones primarias se ubican en el dock inferior (`>= 82–114 px` de alto, superando `48 dp` táctiles) sin tapar personajes ni objetivos.
4. **Flujo Completo y Pausa Uniforme (`CreateMinigamePauseOverlay`):**
   - Cada uno de los 10 minijuegos cuenta con pausa que congela relojes y lógica (`Continuar`, `Reiniciar partida`, `Salir al lobby`), condición de fin, persistencia segura con guardias anti-duplicado diario (`harvestRewardDay`, `gardenTrailRewardDay`, `arcadeFruitRewardDay`, `arcadeCurrentRewardDay`, `wheelFreeDay`, `memoryRewardDay`) y retorno limpio al Hub.

## 3. Reglas de Estados de Botones (5 Estados Obligatorios)

Todo botón del juego (`MakeButton`, `ArcadeKey`, `MakeProfileAction`, `MakeCombatButton`) diferencia visualmente:
1. **Normal:** skin ilustrada 9-slice (`BtnGold`, `BtnJade`, `BtnCoral`, `BtnMagic`) o `CombatPlateGraphic` con contorno tinta `3–5 px`, bisel superior cálido y sombra proyectada.
2. **Seleccionado / Pestaña Activa:** `BtnGold` con texto oscuro `PlumInk` o indicador `NovvinAqua` luminoso.
3. **Presionado:** micro-escala táctil (`0.935×` mediante `EnhancedButtonMotion`) + sonido `sfx_btn_click` en el bus `UI`.
4. **Deshabilitado:** tono pizarra frío de bajo contraste con texto explicativo de motivo cuando aplica (`"Maná insuficiente"`, `"Libera una casilla"`, `"Bloqueado"`).
5. **Cargando / En espera:** texto explícito (`"Esperando autorización en NOVVIN..."`, `"Abriendo Google Play..."`), bloqueo de doble pulsación y cancelación disponible.

## 4. Configuración Responsive Verificada (7 Perfiles de Dispositivo)

- **`CanvasScaler`:** `ScaleWithScreenSize`, `referenceResolution = 1080×1920`, `ScreenMatchMode.Expand`.
- **Android Edge-to-Edge:** `androidRenderOutsideSafeArea: 1`, `androidMaxAspectRatio: 2.5` (cubre `20:9` = `2.22` y Moto G04 `20.15:9` = `2.24` sin bandas negras), `androidUseSwappy: 1`.
- **Windows:** `resizableWindow: 1` con adaptación en vivo vía `FitSafeArea()`.
- **Resoluciones auditadas matemáticamente (`MinigamesAndResponsiveAuditPlaytest`):** `720×1280`, `1080×1920`, `1080×2340` (+notch), `1080×2400` (+cutout), `720×1612` (Moto G04 real con `DisplayCutout` 79 px), `1536×2048` (Tablet 3:4) y `1280×720` (Windows 16:9) — **0 solapamientos, 0 cortes fuera de `safeArea`, controles táctiles `>= 54 px`**.
