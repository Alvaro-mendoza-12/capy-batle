# Capy Merge Defense v1.0.0 — Resumen de Transformación Comercial (Novvin Games)

**Fecha:** 20 de noviembre de 2026  
**Versión:** `1.0.0` (`AndroidBundleVersionCode: 10`, `companyName: Novvin`, `productName: Capy Merge Defense`)  
**Motor:** Unity `6000.3.29f1` (URP 2D / UI Canvas 1080×1920 Portrait)

---

## 1. Identidad Corporativa y Dirección Artística

- **Documento maestro:** [`docs/brand_and_art_direction.md`](brand_and_art_direction.md)
- **Marca matriz integrada:** Se conservó intacto el logotipo oficial de **Novvin** (`Assets/_Project/Resources/CapyStory/Brand/Novvin.png`), presentado tanto en la pantalla de introducción animada como en la insignia corporativa de alta legibilidad dentro de **Ajustes**.
- **Paleta armonizada Novvin × Aguas de Junco:** Puente cromático entre los colores corporativos de Novvin (`#25F1D8` Aqua, `#378CE6` Azure, `#8E41F3` Violet, `#05255B` Navy) y el universo fantástico-acogedor del santuario termal (`#FDF1D6` Pergamino, `#2C1C3A` Tinta Ciruela, `#EC6E4C` Coral Terracota, `#FFCC44` Oro Yuzu).
- **Estilo unificado:** Ilustración 2D *cozy storybook* con contornos nítidos en tinta ciruela oscura (`#2C1C3A`), eliminando mezcla de estilos (primitivas 3D, botones planos tipo CSS o sprites deformados).
- **Logotipo comercial del juego:** Nuevo emblema ilustrado `CapyV2/UI/GameLogo.png` con mascota capibara, marco tallado y cristales Novvin Aqua.

---

## 2. Investigación Externa y Documentación de Producto

- **Benchmark verificado de mercado:** [`docs/market_research_and_game_benchmark.md`](market_research_and_game_benchmark.md) (análisis de *Rush Royale*, *Clash Royale*, *Kingdom Rush*, *Plants vs. Zombies*, *Lucky Defense*, *Capybara Go!* y arquitecturas de marca de Riot/Supercell/Netflix).
- **Requisitos Funcionales:** [`docs/functional_requirements.md`](functional_requirements.md) (`RF-001` a `RF-023`).
- **Requisitos No Funcionales:** [`docs/non_functional_requirements.md`](non_functional_requirements.md) (`RNF-001` a `RNF-016`, incluyendo presupuesto móvil, memoria, compresión ASTC 6×6 y objetivos de 60/30 FPS).

---

## 3. Animaciones Cuadro por Cuadro Reales (Cero Deformación)

Se reemplazó la deformación/bifurcación de imágenes estáticas por **tiras de fotogramas reales** gestionadas sin asignaciones de basura mediante `FrameStripLibrary` (`Scripts/Animation/FrameStripPlayer.cs`):

| Recurso (`Resources/CapyV2/Anims/`) | Fotogramas | Descripción de la acción real |
|---|---:|---|
| `capi_archer_attack.png` | 6 | Reposo → Toma flecha del carcaj → Coloca en la cuerda → Tensión completa inclinando cuerpo → Disparo con destello menta → Recuperación sonriente |
| `capi_archer_idle.png` | 2 | Respiración suave en guardia |
| `mascot_walk.png` | 4 | Ciclo real de caminata con alternancia de patas |
| `mascot_sleep.png` | 4 | Acurrucada respirando con partículas `Zzz` |
| `mascot_play.png` | 4 | Agacharse → Salto alegre → Sacudida con destellos → Sentarse |
| `capi_pyro_attack.png` | 4 | Carga de linterna y lanzamiento de bola de fuego |
| `capi_frost_attack.png` / `capi_frost_walk.png` | 4 / 4 | Conjuro de escarcha y caminata en el refugio |
| `capi_alchemist_attack.png` / `capi_alchemist_walk.png` | 4 / 4 | Agitación de matraz burbujeante aqua-violeta y paseo en el santuario |
| `capi_wind_totem_attack.png` | 4 | Rasgueo de laúd de hojas con notas musicales de viento |
| `enemy_Bandit_walk.png`, `enemy_Scout_walk.png`, `enemy_Tank_walk.png`, `enemy_Moth_walk.png` | 4 c/u | Carrera de bandido, salto de rana, marcha de cangrejo acorazado y aleteo de polilla |
| `capi_lightning_attack.png`, `capi_seismic_golem_attack.png`, `capi_solar_valkyrie_attack.png`, `enemy_Slinger_walk.png`, `enemy_Guard_walk.png`, `enemy_Queen_walk.png` | 4 c/u | Secuencias articuladas multiparte (incluyendo postura de rugido telegrafiado de la Reina del Fango) |

---

## 4. Escenarios Modulares Vivos y Shaders GPU

- **Shader de viento para vegetación (`CapyFoliageWind.shader`):** Oscilación por vértice en GPU (precisión `half`) con anclaje superior (ramas de sauce colgantes) o inferior (juncos, flores, arbustos, hongos) y fase individual por elemento.
- **Shader de agua 2D (`CapyWater2D.shader`):** Corrientes con desplazamiento UV, cáusticas dobles, cascadas suavemente integradas y espuma en el manantial termal.
- **12 props modulares independientes (`CapyV2/Props/`):** `PropWillow`, `PropBush`, `PropReedGrass`, `PropFlowerGrass`, `PropMushrooms`, `PropLantern`, `PropCrystalRock`, `PropLotus`, `PropButterfly`, `PropPetals`, `PropNovvinCrystal`, `PropChest`.
- **Lobby interactivo autónomo (`PortraitMatch.LivingLobby.cs`):** Las capibaras del refugio caminan entre puntos reales, se acuestan a dormir con `Zzz`, juguetean dando saltos y reaccionan alegremente al toque del jugador mientras mariposas, pétalos y faroles dan vida permanente a la escena.

---

## 5. Nuevo Modo "Oleada" (Cartas + Comandante IA) y Modos de Juego

- **Arena frontal dedicada (`CapyV2/Arenas/ArenaOleada.png`):** 3 carriles de adoquines avanzando de frente (arriba → abajo) desde portales amatista/aqua hacia la muralla de madera tallada y cristales Novvin.
- **Mano táctica de 4 cartas seleccionables (`PortraitMatch.WaveCards.cs`):**
  - El jugador elige cualquier carta de su mano (con vista previa de `Sig:` y botón `Barajar · 5`) para desplegarla en una casilla vacía o fusionarla directamente sobre un capibara igual.
  - **Comandante IA directo (`IA: ACTIVA` / `IA: MANUAL`):** Toggle en tiempo real que analiza amenazas por carril, prioriza fusiones directas carta→tablero, elige unidades según oleada/jefe y dispara el Pulso Termal automáticamente cuando se acumulan enemigos.
- **Asalto de Jefes (`DefenseMode.BossRush`):** 3 jefes consecutivos con anillo telegrafiado y rugido interrumpible mediante el Pulso Termal.
- **Resto de modos disponibles desde el Hub `Batallas`:** Campaña (10 oleadas + jefe), Oleada de Cartas (3 carriles + IA), Dos Torres, Horda infinita, Asalto de Jefes, Cooperativo Local (J1 + J2) y Eventos diarios (Festival de los Juncos + Reto de la Crecida).

---

## 6. Interfaz Comercial 9-Slice, Colección, Audio y Preparación Honesta

- **Kit UI ilustrado (`CapyV2/UI/` + `PortraitMatch.UiKit.cs`):** Marcos 9-slice en índigo medianoche con ribete dorado y cristales Novvin Aqua (`PanelIndigo`, `PanelWood`), botones biselados (`BtnCoral`, `BtnJade`, `BtnMagic`, `BtnGold`) con escalado dinámico `pixelsPerUnitMultiplier` según tamaño del contenedor, estados Hover/Pressed/Disabled (`EnhancedButtonMotion`), estrellas doradas de rango y auras de rareza.
- **Navegación Hub de 5 pestañas (`Inicio`, `Batallas`, `Equipo`, `Eventos`, `Mercado`)** + modales funcionales de **Cofre del refugio** (abre incluso vacío y acumula hasta 8 horas offline), **Billeteras de Oro y Gemas**, **Colección / Bestiario** con vitrina animada cuadro por cuadro en tiempo real y medallas de nivel, y **Ajustes** con sliders independientes de Música/Efectos/Ambiente, selector de rendimiento **Fluido 60 FPS / Ahorro 30 FPS** e insignia oficial de **Novvin**.
- **Sistema de audio original (`CapyAudioManager.cs` + 28 archivos WAV en `Resources/CapyAudio/`):** 3 pistas de música con crossfade (Refugio, Batalla, Jefe), 2 paisajes ambientales naturales (arroyo de bosque y pantano) y 23 efectos de sonido por clase y acción.
- **Monetización y anuncios honestos (`AdsReadinessService.cs`):** No se simulan compras ni anuncios recompensados; el **Mercado** ofrece canje real funcional de `20 gemas → 300 oro` y fichas claras de los paquetes de Google Play pendientes de credenciales de consola.

---

## 7. Verificación Automatizada, Inspección Visual y Compilaciones

### Pruebas automatizadas en Unity `6000.3.29f1`
- **EditMode:** **8 / 8 aprobadas** (0 errores) — [`playtest/qa-1.0.0/EditMode.xml`](../playtest/qa-1.0.0/EditMode.xml)
- **PlayMode:** **27 / 27 aprobadas** (0 errores, incluyendo Campaña completa con 5 semillas, Modo Oleada manual + IA, 3 carriles frontales, Asalto de Jefes, Colección, Tiras de animación, Audio WAV, Cofre offline, Billeteras, Canje de gemas, Horda, Dos Torres, Coop. Local, Crecida y verificación visual GPU) — [`playtest/qa-1.0.0/PlayMode.xml`](../playtest/qa-1.0.0/PlayMode.xml)

### Evidencia visual GPU (10 pantallas `1080×1920` inspeccionadas)
- Galería comparativa Antes vs. Después: [`playtest/Comparacion-1.0.0.html`](../playtest/Comparacion-1.0.0.html)
- Capturas en `playtest/v1_captures/`: `01_novvin_intro.png` hasta `10_eventos_festival.png`.

### Paquetes compilados y verificados (`v1.0.0`)
| Plataforma | Archivo | Tamaño verificado |
|---|---|---:|
| **Windows x64** | [`playtest/CapyMergeDefense-Windows-1.0.0.zip`](../playtest/CapyMergeDefense-Windows-1.0.0.zip) | **65,834,986 bytes** (~62.8 MB) |
| **Android APK (ARM64 + x86_64)** | [`playtest/CapyMergeDefense-Android-1.0.0.apk`](../playtest/CapyMergeDefense-Android-1.0.0.apk) | **44,101,969 bytes** (~42.1 MB) |

---

## 8. Pasos Finales Pendientes para Publicación en Google Play Console

1. Configurar keystore de producción (`PlayerSettings.Android.useCustomKeystore = true`) y exportar en formato **Android App Bundle (`.aab`)**.
2. Instalar y configurar **Unity Purchasing (IAP)** con los SKUs definidos en `Resources/CapyData/shop_and_gacha.json` vinculados a Google Play Billing.
3. Configurar los Game IDs y Placement IDs reales de **Unity Ads / LevelPlay** en `AdsReadinessService.cs` si se desean habilitar anuncios recompensados opcionales.
4. Cargar el paquete `.aab`, política de privacidad, ficha de tienda (ícono, capturas y texto) y cuestionario de clasificación de edad en Google Play Console.
