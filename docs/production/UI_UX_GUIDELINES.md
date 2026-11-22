# CAPY-BATTLE — Guías de Interfaz y Experiencia de Usuario (Fase 6)

## 1. Arquitectura de Navegación (Mapa de Pantallas)

```
Presentación NOVVIN → Carga Capy Battle → Acceso (NOVVIN / Invitado)
  └── Lobby Vivo (Aguas de Junco / Aldea nevada / Playa del Sol)
        ├── Barra superior (anclada al borde superior): Oro · Gemas · Ajustes (Audio / Gráficos / Cuenta)
        ├── Acceso rápido: Cofre offline · Píldora de identidad (→ Perfil) · Paisajes · Casa de las termas
        ├── Accesos inferiores de acción: Jardín de mascotas · Niveles / Mapa de campaña
        └── Navegación principal (zona del pulgar):
              ├── Inicio
              ├── Modos → [Defensa (4)] · [Desafíos (5)] · [Huerto (8 minijuegos)] · Mapa de campaña
              ├── Equipo → [Alineación] · [Colección / Mejoras / Evolución] · [Santuario / Maestría]
              ├── Eventos → [Cosecha / Estaciones] · [Expedición semanal] · [Desafío diario]
              ├── Mercado → [Ofertas / Paquetes] · [Recarga de gemas + Reembolsos] · [Vestidor Skins & Armas]
              └── Perfil → [Mi perfil + Medallón + Mascotas + Avatares] · [Visitar guardián]
```

## 2. Reglas de Estados de Botones (5 Estados Obligatorios)

Todo botón del juego (`MakeButton`, `ArcadeKey`, `MakeProfileAction`, `MakeCombatButton`) debe diferenciar visualmente:
1. **Normal:** skin ilustrada 9-slice (`BtnGold`, `BtnJade`, `BtnCoral`, `BtnMagic`) o `CombatPlateGraphic` con contorno tinta `3–5 px`, bisel superior cálido y sombra proyectada.
2. **Seleccionado / Pestaña Activa:** `BtnGold` con texto oscuro `PlumInk` o indicador `NovvinAqua` luminoso; `interactable = false` en pestañas ya activas sin oscurecer ilegiblemente.
3. **Presionado:** micro-escala táctil (`0.95×` mediante `EnhancedButtonMotion`) + tinte de presión (`#D7CFBF`) + `sfx_btn_click` en el bus `UI`.
4. **Deshabilitado:** tono pizarra frío de bajo contraste (`#21303C` / `alpha 0.68`) con texto explicativo de motivo cuando aplica (ej. `"Maná insuficiente (+10)"`, `"Libera una casilla"`, `"Bloqueado"`).
5. **Cargando / En espera:** texto explícito (`"Esperando autorización en NOVVIN..."`, `"Abriendo Google Play..."`), desactivación de doble clic y botón visible de cancelar cuando el flujo es asíncrono.

## 3. Reglas de Rendimiento y Layout Móvil

- **Separación de Canvas:** el tablero dinámico y VFX (`_battleWorld` / `_vfxFrontLayer`) usan un sub-Canvas dedicado (`overrideSorting = false`) para que las animaciones por frame de proyectiles, barras de vida y números flotantes no reconstruyan la malla de los fondos ni de las pantallas del Hub.
- **Adaptabilidad edge-to-edge:** `CanvasScaler` en `Expand` (`1080×1920`) + `PortraitSceneEdges` / `PinPortraitEdge` + `FitSafeArea` para notch y pantallas alargadas `20:9` (`540×1210` / `1080×2400`) y `16:9` (`1080×1920`) sin bandas negras.
- **Cero botones muertos y cero solapamientos:** validado automáticamente por `UiLayoutAuditPlaytest` en cada ciclo de compilación.
