# CAPY-BATTLE — Matriz de Pruebas en Dispositivos Reales y Guía para Testers Humanos (Ciclo 10)

> [!CAUTION]
> **Declaración de Honestidad Técnica:**  
> El equipo automatizado de desarrollo **NO ha ejecutado este `.aab` en teléfonos Android físicos reales**. Todas las métricas actuales provienen exclusivamente de **Unity 6 Editor (140+ pruebas automatizadas en Windows x64)**, **capturas GPU a 7 resoluciones simuladas** y **prueba de humo del binario Windows x64**.  
> **Ninguna publicación pública en Google Play debe autorizarse sin completar esta matriz con testers humanos en teléfonos físicos.**

---

## 1. Matriz de Dispositivos Reales Objetivo (Mínimo 6 Equipos Físicos)

| Gama | Perfil Técnico Objetivo | Ejemplos de Referencia | Resolución / Pantalla | Métricas Mínimas de Aprobación (KPI) | Estado Actual |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **Gama Baja A (Mínimo)** | 3 GB RAM · Helio G35 / Snapdragon 460 · Android 10–11 | Redmi 9A/9C, Moto E20, Galaxy A03s | `720×1600` (20:9) | `>= 30 FPS` estables en oleada 10; `p95 < 42 ms`; RAM total `< 550 MB`; sin ANR ni OOM tras 30 min | **PENDIENTE DE TESTERS HUMANOS** |
| **Gama Baja B (Compacto)** | 3–4 GB RAM · Snapdragon 662 · Android 11–12 | Moto G9 Play, Galaxy A12 | `720×1520` (notch gota) | Safe area respeta notch y gestos inferiores; controles arrastrar/fusionar sin fallos táctiles | **PENDIENTE DE TESTERS HUMANOS** |
| **Gama Media A (Estándar)** | 6 GB RAM · Snapdragon 695 / Dimensity 700 · Android 13 | Redmi Note 12, Galaxy A34 | `1080×2400` (20:9, 60–120 Hz) | `>= 55 FPS` constantes; `p95 < 20 ms`; calentamiento `< 40 °C` tras 45 min continuos; batería `< 8%` en 30 min | **PENDIENTE DE TESTERS HUMANOS** |
| **Gama Media B (Compacto 16:9 / 19.5:9)** | 4–6 GB RAM · Exynos / Snapdragon 732G · Android 12–13 | Pixel 4a, Poco X3 | `1080×2340` | Audio sin cortes ni saturación al reproducir SFX + música + combos elementales | **PENDIENTE DE TESTERS HUMANOS** |
| **Gama Alta A (Flagship 120 Hz)** | 8–12 GB RAM · Snapdragon 8 Gen 2/3 · Android 14–15 | Galaxy S23/S24, Pixel 8/9 | `1440×3120` (punch-hole) | `60 FPS` bloqueados con frametime suave; nitidez de fuentes y sprites sin pixelación excesiva | **PENDIENTE DE TESTERS HUMANOS** |
| **Gama Alta B (Tablet / Plegable)** | 8+ GB RAM · Android 14 | Galaxy Tab S8/S9, Z Fold | `1600×2560` / 4:3 | HUD y botones centrados dentro del marco 9:16 sin desbordes ni zonas muertas táctiles | **PENDIENTE DE TESTERS HUMANOS** |

---

## 2. Instrumentación Integrada para Testers (`RuntimePerformanceProfiler` + `AnalyticsAndRetentionTracker`)

El binario incluye desde Ciclo 10 el componente **`RuntimePerformanceProfiler`** (cero asignaciones por frame) que registra automáticamente en ejecución:
* `FPS` medio y `AvgFrameTimeMs` (ventana móvil de 120 frames).
* **`p95FrameTimeMs`** (detecta micro-tirones / *hitches* de GC o carga de texturas).
* **`ManagedHeapMb`** actual y **`PeakManagedHeapMb`** (detecta fugas de memoria en sesiones largas).
* **`GcGen0Delta`** (presión del recolector de basura durante combates con múltiples proyectiles y VFX).
* **`SessionSeconds`** (duración real de sesión).

---

## 3. Protocolo Paso a Paso para Testers Humanos (Prueba Cerrada Google Play)

### Fase A — Instalación, Arranque y Primera Sesión (0–30 minutos)
1. Instalar el `.aab` desde la pista **Prueba Interna / Cerrada** de Google Play Console (nunca instalar un APK suelto si se probarán compras).
2. Medir con cronómetro el **tiempo de carga en frío** desde pulsar el icono hasta ver el Lobby Vivo (meta: **`< 6 s`** en gama media, **`< 10 s`** en gama baja).
3. Completar el tutorial inicial (`1-01`), comprobar legibilidad de todos los textos, botones y flechas de arrastre con el pulgar en uso con una sola mano.
4. Jugar `1-01`, `1-02`, `1-03` y `1-04` (Reina del Fango 3 fases):
   - Verificar que el **arrastrar y fusionar** responde al primer intento sin saltos accidentales.
   - Comprobar que el **Inspector de Mejora y Vista Previa** explica claramente cuánto cuesta subir de nivel y cuántas frutas faltan.
   - Confirmar que el tablero NO se llena en `< 60 s` ni en Campaña ni en Oleada de Cartas.

### Fase B — Estrés, Temperatura, Batería y Memoria (Sesión Prolongada 45–60 minutos)
1. Abrir **Horda Infinita** hasta oleada 15+, **Asedio Solar**, **Asalto de Jefes** y 4 minijuegos del Huerto consecutivos.
2. Alternar entre primer plano y segundo plano (`Home` / bloqueo de pantalla / llamada entrante) 5 veces durante una batalla activa:
   - Confirmar que la partida se **pausa automáticamente**, el audio se detiene limpiamente y al volver no se pierden unidades ni progreso.
3. Revisar al minuto 45:
   - **Temperatura trasera del móvil:** anotar si está fría, tibia o caliente (`> 42 °C` = fallo bloqueante).
   - **Consumo de batería (%):** anotar porcentaje inicial y final con brillo al 50%.
   - **Audio:** probar con altavoz del teléfono y con auriculares Bluetooth (verificar latencia y que el botón de silencio/volumen se mantenga tras reiniciar).

### Fase C — Pruebas de Compras Google Play con *License Testers* (Sin Cargo Real)
1. Añadir el correo Gmail del tester en **Google Play Console → Configuración → Pruebas de licencia** con tarjeta de prueba (*Test card, always approves* y *Test card, always declines* / *Slow test card*).
2. Abrir **`Tienda Google Play (Dinero Real)`** y verificar que aparecen **precios localizados reales** (no `"No disponible"`).
3. Ejecutar los 5 casos obligatorios y registrar captura de pantalla de cada uno:
   - **Caso 1 (Cancelación):** abrir hoja de pago Google Play y pulsar Atrás → confirmar mensaje `"Compra cancelada"` y `0` gemas entregadas.
   - **Caso 2 (Compra Pendiente — *Slow test card*):** iniciar compra pendiente → confirmar que NO entrega gemas hasta que Google Play la aprueba unos minutos después.
   - **Caso 3 (Compra Consumible — `gems_handful_099`):** aprobar con tarjeta de prueba → confirmar acreditación exacta (`120` gemas en 1.ª compra ×2, `60` en la 2.ª), reiniciar la app y confirmar que las gemas persisten.
   - **Caso 4 (Compra No Consumible — `pass_noads_299`):** aprobar → confirmar activación del Pase Sin Anuncios.
   - **Caso 5 (Restauración tras Reinstalación):** desinstalar y reinstalar la app, pulsar **`Restaurar compras`** → confirmar que `pass_noads_299` se restaura correctamente y que no se duplican consumibles.

### Fase D — Informe de Bugs y Métricas de Retención Real (D1, D7, D30)
* Reclutar un mínimo de **20–50 testers externos reales** durante 14–30 días en Prueba Cerrada de Google Play (requisito también de Play Console para cuentas personales) para medir por primera vez datos humanos auténticos de:
  - % Tutorial completado (meta saludable: **`>= 75%`**).
  - Retención real **D1** (`>= 32%`), **D7** (`>= 12%`), **D30** (`>= 4%`).
  - Etapa con mayor tasa de abandono (`stageMetrics.abandoned / started`) para calibrar picos reales de dificultad.
