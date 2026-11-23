# CAPY-BATTLE — Plan Maestro de Transformación Comercial (Prioridades P0–P3 y Ciclos)

**Fecha:** 2026-11-22  
**Rama:** `studio/commercial-transformation` (desde `origin/main` `77ed038`)  
**Objetivo:** Llevar `CAPY-BATTLE` de una beta técnicamente estable (`v32`) a una experiencia comercial profunda, visualmente memorable, estratégicamente adictiva y éticamente monetizable (`2.0.0-beta.10` / `v33`).

---

## 1. Clasificación de Prioridades (P0 – P3)

### P0 — Carencias que impiden competir comercialmente en Google Play
1. **Profundidad táctica del combate Merge Defense:** Añadir selector de prioridad de objetivo (`Avanzado / Más fuerte / Cercano / Débil`), estados elementales reales (*Quemadura*, *Escarcha Frágil*, *Grieta de Armadura*), combos elementales (**¡VAPOR TERMAL!**, **¡ELECTROCUCIÓN!**), sinergias vivas de tablero con HUD visible y **¡FUSIÓN SUPREMA!** en fusiones de rango 3+.
2. **Campaña Capítulo 1 ampliada a 10 etapas artesanales + 2 Jefes multifase distintos:** Catálogo `CampaignStageCatalog` para etapas `1` a `10` (`1-01`..`1-08` + `2-01`..`2-02`) con nombre, modificador táctico, variedad de oleadas, recompensas ricas y dos jefes con mecánicas propias (*Reina del Fango* con *Charco de Barro* + Furia; *Coloso Obsidiana* con arte propio, *Escudo de Obsidiana*, escolta, *Terremoto* y ventana vulnerable).
3. **Tienda Comercial Real de 18 Cosméticos Funcionales con Vista Previa (Cero P2W / Cero Azar Monetizado):** Nueva **Boutique del Santuario** en `Mercado` con 18 artículos originales en 6 categorías (4 Skins, 3 Sombreros, 3 Estelas VFX, 3 Emotes, 3 Marcos de Perfil, 2 Decoraciones del Lobby), vista previa animada antes de comprar, compra con Oro/Gemas, equipamiento instantáneo visible en juego, historial e inventario sincronizados y persistencia `SaveAndBackendSyncService` v22 retrocompatible con `v1..v21`.

### P1 — Transformación de retención, colección, lobby y calidad artística
4. **Refugio Vivo Interactivo (Lobby):** Renderizado en vivo de sombreros/accesorios sobre Capi, decoraciones del Refugio (*Linternas Flotantes*, *Arco Torii*), hasta 4 habitantes dinámicos de tu equipo y disparador de **Emotes interactivos** con feedback audiovisual y recompensa ligera de cariño.
5. **Colección Profunda, Comparador y Álbum de 5 Sets:** Comparación lado a lado de dos combatientes (DPS, alcance, elemento, rol, evolución), insignias claras de rol/elemento en las 25 cartas y **Álbum de Colección** con 5 conjuntos temáticos que entregan gemas, frutas y esencias.
6. **Sistema Conectado de Misiones Diarias, Semanales, 8 Logros Permanentes y Evento Especial Rotativo (Reloj UTC Real):** Progreso en vivo conectado a combates, fusiones, minijuegos, evoluciones y compras cosméticas, con cero duplicación de cobros.
7. **Arte Ilustrado Original Nuevo:** Generación de ilustraciones comerciales reales para *Coloso Obsidiana*, 3 nuevas skins, 3 sombreros, 3 marcos de perfil y 2 decoraciones del Lobby, optimizadas con ASTC para Android.

### P2 — Profundidad de Minijuegos y Experiencia Audiovisual
8. **Profundización de Minijuegos:** Dificultad progresiva, frutas doradas + peligros esquivables, 3 vidas/condición de derrota real, multiplicadores de combo y **récords personales persistentes** en *Cosecha de temporada*, *Taller frutal*, *Memoria del refugio*, *Rescate de luciérnagas* y *Paseo de huellas*.
9. **Identidad Sonora Ampliada (`CapyMixer` 4 buses):** Nuevos SFX y música de evento (`sfx_merge_nova`, `sfx_cosmetic_equip`, `sfx_achievement_unlock`, `sfx_boss_shield_break`, `sfx_emote_pop`, `bgm_event_festival`) con límites de polifonía y cooldown anti-saturación.

### P3 — Certificación de Estudio, Estrés y Lanzamiento Beta
10. **Pruebas Reales de Producto, Estrés Prolongado, Economía y Multi-Resolución:** Nuevas suites EditMode + PlayMode cubriendo combate avanzado, 10 etapas, 2 jefes multifase, Boutique 18 cosméticos, Álbum, Misiones/Logros, minijuegos mejorados, persistencia v22 y estrés prolongado, más capturas GPU ANTES/DESPUÉS, build limpio Windows x64 y `.aab` firmado `2.0.0-beta.10` (`versionCode: 33`).

---

## 2. Plan de Ejecución por Ciclos Autónomos

Cada ciclo cierra obligatoriamente con: **Implementación → Compilación → Pruebas → Inspección Visual GPU → Corrección de Regresiones → Commit descriptivo**.

- **Ciclo 1 (P0):** Combate táctico profundo (targeting, estados/combos elementales, sinergias HUD, Fusión Suprema) + Campaña de 10 etapas + 2 Jefes multifase (*Reina del Fango* y *Coloso Obsidiana* con arte propio).
- **Ciclo 2 (P0/P1):** Boutique Comercial de 18 artículos cosméticos originales con arte propio, vista previa en vivo, economía equilibrada sin azar monetizado y persistencia v22 + integración con Lobby/Perfil/Combate.
- **Ciclo 3 (P1):** Refugio Vivo con sombreros, decoraciones y emotes + Colección con Comparador y Álbum de 5 Sets + Tablero conectado de Misiones Diarias/Semanales, 8 Logros Permanentes y Evento Especial UTC.
- **Ciclo 4 (P2):** Profundización jugable de minijuegos (peligros, frutas doradas, combos, récords) + nuevos efectos de sonido y música de evento + optimización ASTC/Vorbis de los nuevos recursos.
- **Ciclo 5 (P3):** Batería total de QA, pruebas de economía y estrés, inspección visual GPU completa de pantallas nuevas, documentación actualizada, compilación Windows x64 + `.aab` `v33` firmado y publicación segura de la rama `studio/commercial-transformation`.
