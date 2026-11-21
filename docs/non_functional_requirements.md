# Requisitos No Funcionales (RNF) — Capy Merge Defense

Objetivos técnicos medibles para garantizar calidad comercial en **Android (ARM64)** y **Windows (x64)**.

---

## 1. Rendimiento y Fluidez
- **RNF-001 (Tasa de Fotogramas):**
  - Android gama media/alta y Windows: **60 FPS constantes** (`<= 16.6 ms/frame`) en Lobby y oleadas normales.
  - Android gama baja bajo oleadas densas (hasta 60 enemigos activos + partículas + shaders): **>= 30 FPS estables** sin congelamientos (*frame spikes > 50 ms*).
- **RNF-002 (Cero Asignaciones GC en Bucles Calientes):** El loop de combate (`AdvanceMatch`, `TickCombat`, `FrameSpriteAnimator`, `FloatingDamagePool`, `ProjectileSystem`) debe usar **Object Pooling** y evitar asignaciones por frame (`GC.Alloc < 2 KB/frame` en combate estacionario).
- **RNF-003 (Shaders Móviles Ligeros):** Los shaders de viento (`CapyFoliageWind`) y agua (`CapyWater2D`) deben usar precisión `half`/`fixed`, sin bucles dinámicos y con `<= 2` muestreos de textura por pasada.

## 2. Memoria y Peso del Paquete
- **RNF-004 (Huella de Memoria RAM):** Consumo total de memoria gestionada + texturas `<= 350 MB` en dispositivos Android de 3 GB RAM.
- **RNF-005 (Compresión de Texturas):** Todas las texturas en `Resources/CapyStory/` deben importarse con `mipmapEnabled = false` (para UI/2D) y compresión **ASTC 6×6** en Android (verificado mediante `CapyArtImporter.cs`), respetando tamaños máximos adecuados (`2048` para escenarios/atlas, `1024` para sprite sheets de personajes y UI kit).
- **RNF-006 (Tamaño de Compilación):** APK/AAB de distribución `<= 120 MB` (muy por debajo del límite base de 150 MB de Google Play sin Play Asset Delivery).

## 3. Compatibilidad y Resoluciones
- **RNF-007 (Soporte de Pantallas y Safe Area):** Escala limpia desde relaciones de aspecto `16:9` (tablets/ventanas PC) hasta `21:9` / `20:9` (smartphones modernos con *notch* o barra de gestos) usando `CanvasScaler` + adaptación dinámica a `Screen.safeArea`.
- **RNF-008 (Plataformas Objetivo):**
  - **Android:** `minSdkVersion >= 25` (Android 7.1), arquitectura `ARM64` obligatoria (`IL2CPP`), soporte `x86_64` opcional en builds de emulador.
  - **Windows:** `StandaloneWindows64` con soporte completo de ratón, teclado (`Esc` pausa/volver, `1-4` seleccionar cartas en Modo Oleada, `Espacio` Pulso Termal, `R` apoyo Coop) y mando.

## 4. Tiempos de Carga y Consumo Energético
- **RNF-009 (Tiempo de Arranque):** Tiempo desde lanzamiento del proceso hasta primer fotograma interactivo del Lobby `<= 4.5 s` en Android gama media y `<= 2.5 s` en Windows SSD.
- **RNF-010 (Consumo de Batería y Térmica):** Opción en Ajustes para alternar modo **60 FPS (Fluido)** y **30 FPS (Ahorro de batería)**, reduciendo densidad de partículas ambientales en modo ahorro.

## 5. Estabilidad, Seguridad y Mantenibilidad
- **RNF-011 (Estabilidad sin Fugas):** Superar `50` ciclos consecutivos de `Inicio → Combate → Derrota/Victoria → Lobby` sin fugas de GameObjects, texturas dinámicas ni suscripciones de eventos sin liberar (`OnDestroy` limpia materiales, texturas generadas y eventos).
- **RNF-012 (Integridad de Datos Locales):** Guardado atómico con hash SHA-256 y recuperación automática desde respaldo (`_backup`).
- **RNF-013 (Arquitectura Modular y Escalable):** Separación clara de responsabilidades en módulos independientes (`CapyAudioManager`, `FrameSpriteAnimator`, `LivingLobbyBuilder`, `BattleVfxManager`, `PortraitMatch.WaveCards`, `PortraitMatch.UiKit`, `PortraitMatch.Collection`, `AdsReadinessService`). Agregar un nuevo personaje, modo o bioma no requiere reescribir el motor de combate ni la UI base.

## 6. Calidad Visual, Sonora y Accesibilidad
- **RNF-014 (Coherencia Artística):** 100% de los elementos visibles en producción comparten la misma dirección 2D ilustrada con contornos ciruela (`#2C1C3A`), eliminando dependencias visuales de primitivas 3D heredadas.
- **RNF-015 (Accesibilidad y Ergonomía):**
  - Zonas táctiles mínimas de `>= 48 dp` (`>= 96 px` en referencia `1080×1920`) para acciones principales.
  - Contraste de texto `>= 4.5:1` en etiquetas y paneles.
  - Información crítica nunca dependiente solo del color (rarezas acompañadas de icono/etiqueta; rangos mostrados con estrellas + número; estados de hielo/aturdimiento con icono/aura).
- **RNF-016 (Calidad Sonora):** Audio PCM WAV limpio a `22050–44100 Hz` sin clics de bucle (*zero-crossing loop fades*), normalizado para evitar saturación (`peak <= -1 dBFS`) y balanceado por categorías en `AudioMixer`.

- **RNF-017 (Auditoría Geométrica Automatizada de UI):** Toda pantalla principal y modal debe pasar `UiLayoutAuditPlaytest` con **cero solapamientos** entre botones activos, márgenes dentro de `1080×1920` y área táctil mínima (`>= 54×50 px`).
- **RNF-018 (Estabilidad Numérica en Niveles 150–320+):** Las curvas polinómicas de HP enemigo y costos de Maestría/Evolución deben mantenerse acotadas sin `NaN`/`Infinity` ni desbordamiento de texto en resoluciones móviles.
- **RNF-019 (Coherencia Ambiental y Gestión de Memoria por Bioma):** Cambiar repetidamente entre biomas, paisajes y minijuegos no debe filtrar materiales ni texturas, manteniendo únicamente los props y partículas coherentes con el bioma activo.
- **RNF-020 (Integridad y Retrocompatibilidad de Guardado):** Toda evolución del esquema (`formatVersion`) debe migrar perfiles previos sin perder oro, gemas, capítulos, mascotas, estrellas ni evoluciones, protegido con checksum SHA-256 y respaldo automático.

## 7. Criterios de verificación 1.6

| Requisito | Criterio de aceptación |
|---|---|
| RNF-021 · Rendimiento y memoria | Repetir 50 derrotas sin aumentar el número de enemigos del pool. Verificar que hasta 24 flechas simultáneas reutilizan sus vistas y que los atlas de las mascotas se consultan en caché. |
| RNF-022 · Accesibilidad y usabilidad | El blanco de Luciérnagas muestra un icono y un estado táctil activo, además de color. La selección de paquete mantiene una etiqueta explícita. Confirmaciones presentan costo y efecto antes de habilitar el pago local. |
| RNF-023 · Compatibilidad | La compilación Windows x64 llega al refugio y el APK de pruebas firma, instala y abre en Android. Las metas de batería, memoria y latencia en los dispositivos objetivo se comprueban en teléfonos, con 30 y 60 FPS. |
| RNF-024 · Persistencia y seguridad | Cargar formatos anteriores, verificar recuperación desde respaldo y comprobar que una selección de recarga no cambia el saldo. Los premios locales dependen del reloj UTC del dispositivo y requieren validación de servidor para uso competitivo o comercial. |
| RNF-025 · Escalabilidad y carga | Inventario conserva 16 movimientos y el jardín pagina cuatro mascotas a la vez. Medir el arranque según RNF-009 en teléfono de gama media y Windows SSD antes de producción. |
