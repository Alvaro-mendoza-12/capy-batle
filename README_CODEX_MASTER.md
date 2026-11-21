# CapyMergeDefense_Project — Instrucciones Maestras para Codex (Astra 6.2 Ultra)

## Objetivo del Paquete
Construir y preparar de forma determinista y completa un juego móvil vertical (retrato 9:16, jugable con una mano) del género **Idle RPG + Merge Defense** con temática de **capibaras**, listo para abrirse en **Unity** (con pipeline de arte/animación en **Blender** vía `bpy`) y validarse con **pruebas de estrés/carga anti-producción**.

## Reglas de Ejecución Autónoma para Codex
1. **No dejes stubs vacíos ni `TODO` críticos:** Completa toda lógica referenciada en `docs/`, `data/`, `blender_pipeline/`, `unity_project/` y `load_testing/`.
2. **Respeta la identidad visual y de diseño:**
   - Formato vertical `9:16` (resolución lógica base `1080x1920`).
   - Pantalla dividida en 3 zonas:
     * **Zona Superior:** Camino en forma de "U" o rectángulo que rodea la cuadrícula central; portal de entrada, *waypoints*, enemigos y cristal/muralla de defensa.
     * **Zona Central:** Cuadrícula de fusión `3x4` (12 casillas) con *drag & drop*, fusión de unidades idénticas del mismo rango (`Rank N + Rank N -> Rank N+1` con tipo aleatorio), disparo automático al objetivo más cercano dentro del rango y sinergias posicionales/adyacentes.
     * **Zona Inferior:** Botón **Invocar Unidad**, botón **Mejorar Nivel de Invocación** en partida y barra de progreso hacia el **Jefe de Oleada** (cada 10 oleadas).
3. **Respetar las 8 unidades capibara del MVP y sus mecánicas:**
   - `capi_archer` (Común — Capi-Arquero de Bambú): Daño rápido 1 objetivo, alta velocidad de ataque, ideal contra jefes.
   - `capi_pyro` (Común — Capi-Piromante de Yuzu): Daño en área (AoE) con bolas/yuzus ígneos.
   - `capi_frost` (Común — Capi-Mago de Hielo): Ralentiza 30% a enemigos golpeados.
   - `capi_wind_totem` (Raro — Tótem de Viento Capibara): No ataca; aumenta +20% velocidad de ataque de unidades en casillas adyacentes.
   - `capi_alchemist` (Raro — Capi-Alquimista de Termas): Genera Maná extra cada pocos segundos en batalla.
   - `capi_lightning` (Épico — Capi-Caballero Rayo): Daño en cadena que rebota hasta en 4 enemigos cercanos.
   - `capi_seismic_golem` (Épico — Capi-Gólem Sísmico): Cada 5 golpes aturde en área durante 1.5 segundos.
   - `capi_solar_valkyrie` (Legendario — Capi-Valquiria Solar): DPS + ejecución (daño crítico masivo a enemigos con menos del 30% de vida).
4. **Respetar la economía y tienda:**
   - Maná inicial en partida: `30`. Costo de invocación: `10 + (10 * summonsMadeInMatch)`. Se reinicia al terminar la partida.
   - Oro: Moneda blanda permanente por oleadas y cofre Idle (hasta `8 horas` offline). Sube nivel permanente de unidades (`1` a `100`) usando copias/fragmentos.
   - Gemas: Moneda dura / IAP. Gacha con tasas `65% Común / 25% Raro / 8.5% Épico / 1.5% Legendario` y **Pity garantizado cada 30 invocaciones** con contador visible.
   - Tienda: Paquete de Bienvenida (`$0.99` compra única), Pase Sin Anuncios (`$2.99` compra única), Bolsas de Gemas (`$1.99 / $4.99 / $9.99` con `2x` en la primera compra de cada bolsa).

## Orden Recomendado de Construcción y Verificación
1. Validar esquemas JSON en `data/` y leer especificaciones en `docs/`.
2. Revisar y ejecutar scripts de `blender_pipeline/` para generar rigs/mallas base y renders *frame-by-frame* (`512x512` RGBA, 16 frames por unidad).
3. Completar/verificar scripts C#, `SceneAndPrefabBuilder.cs` y pruebas (`EditMode` y `PlayMode`) en `unity_project/`.
4. Ejecutar `load_testing/run_stress_suite.sh` contra un entorno de pruebas/staging y revisar umbrales de latencia, concurrencia y punto de quiebre.
