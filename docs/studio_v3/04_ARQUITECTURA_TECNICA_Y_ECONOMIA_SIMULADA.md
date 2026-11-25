# FASE 3B — ARQUITECTURA TÉCNICA, INVARIANTES Y SIMULACIÓN ECONÓMICA

## 1. Arquitectura Modular C# (Preservando Compatibilidad al 100%)

```
PortraitMatch (Partial Class Orchestrator)
├── Core Battle & Grid
│   ├── PortraitMatch.cs (Loop, Spawn, Speed TimeScale Sync, Invocar, Mejorar)
│   ├── PortraitMatch.HeroSpecialsAndSynergies.cs [NUEVO] (6 Clases, 25 Firmas, Sobrecarga del Líder, MVP Tracker)
│   ├── PortraitMatch.BattlefieldTerrainAndHazards.cs [NUEVO] (3 Casillas Rúnicas, Nodo Ambiental, Ventisca/Meteoro)
│   ├── PortraitMatch.Encounter.cs (Splitter + MiniSplit, Flyer elevado, Protector Tether, Slinger telegraph)
│   ├── PortraitMatch.CombatDepth.cs (Sinergias Elem+Clase, Boss 5 arquetipos 3 fases, Merge Overdrive)
│   └── PortraitMatch.WaveCards.cs / Modes.cs / Competitive.cs
├── Visuals, Presentation & Polish ("Juice")
│   ├── PortraitMatch.CombatHud.cs / Presentation.cs (HUD ×1/×2, Pausa Táctica, Resultados MVP, Merges animados)
│   ├── PortraitMatch.BattleVfx.cs (FloatingText, Rings, ChainLightning, ScreenShake)
│   └── PortraitMatch.BiomeAtmosphere.cs / LivingLobby.cs / PurchaseCelebration.cs
└── Platform, Data & Security
    ├── Data/UnitCatalog.cs (+campos opcionales heroClass, signatureId, signatureTitle, signatureSummary)
    ├── Combat/UnitCombatController.cs (Callbacks de firma, vulnerabilidad, curación de aliados, empujón)
    ├── Combat/WaveSpawnerAndPath.cs (EnemyEntity con SpawnAge/PortalGrace, VulnerableUntil, Splitter hooks)
    ├── Core/GameBootstrap.cs (Detección Android smallestWidthDp < 600 vs >= 600 tablet autorotate)
    └── Plugins/Android/CapyDeviceDiagnosticsBridge.java (HapticFeedback cero-permisos + smallestWidthDp)
```

---

## 2. Invariantes Críticos de Ingeniería y Seguridad

1. **Invariante `Time.timeScale == 1f` fuera de combate activo:**
   - El multiplicador `_battleSpeedMultiplier` (`1.0f`, `1.5f`, `2.0f`) solo aplica cuando `_playing && !_matchPaused && !IsPurchaseCelebrationVisible`.
   - Método único centralizado `SyncBattleTimeScale()` invocado en `ToggleBattleSpeed()`, `PauseMatch()`, `ResumeMatch()`, `EndMatch()`, `ShowHome()`, `ShowHubPage()`, `OnDisable()` y `OnDestroy()`. Jamás quedan menús o minijuegos acelerados tras una partida.
2. **Invariante de Retrocompatibilidad de Guardado (HMAC SHA-256) y Backend NOVVIN:**
   - `PlayerSavePayload` y `CommercialProgress` mantienen intactos todos sus campos serializados para que las cuentas en `https://conectate.tail9b267c.ts.net` y los recibos locales no invaliden su firma.
   - Las preferencias locales de dispositivo (**Hápticos** `CAPY_HAPTICS_OFF`, FPS `CAPY_DISPLAY_MODE`, Audio `CAPY_SOUND_OFF`, Calidad `CAPY_EFFECTS_QUALITY`) se almacenan en `PlayerPrefs`.
3. **Invariante de Completado de Oleada con Enemigos Divisibles (`Splitter`):**
   - Cuando muere un `Splitter`, sus 2 hijos `MiniSplit` se insertan sincrónicamente en `_enemies` y `_targets` **antes** de evaluar `if (_remainingToSpawn == 0 && _enemies.Count == 0)`, evitando falsos finales anticipados de oleada.
4. **Invariante Anti-Solapamiento Geométrico en `1080×1920` y Multi-Resolución:**
   - Encabezado (`y=838, h=172` -> borde inferior `752`) | Timer (`y=730, h=36`) | Recursos (`y=668, h=78`) | Sinergia/Jefe (`y=598, h=50`) | Inteligencia de Oleada (`y=550, h=34`) -> separación positiva garantizada en todos los elementos.
   - Velocidad (`x=216, y=838, w=156`) junto a Pausa (`x=394, y=838, w=174`).
   - Fila `-645`: Maná (`x=-264, w=372`) | Sobrecarga del Líder (`x=146, w=224` o `x=264, w=414`) | Reliquia (`x=382, w=204`).
   - Fila `-882` (modos clásicos): Llamar oleada (`x=-236, w=420`) | Nodo de Bioma (`x=+236, w=420`). En `WaveCards`: ambos se alojan en `y=602` (`x=-236` y `x=+236`), sin colisión con cartas ni orbes.
5. **Cumplimiento Google Play Console Cero-Advertencias (`v41`):**
   - `mainTemplate.gradle`: `androidx.fragment:fragment:1.6.2` + `resolutionStrategy.force 'androidx.fragment:fragment:1.6.2'` (elimina el flag de SDK obsoleto `1.1.0`).
   - `AndroidManifest.xml`: `android:resizeableActivity="true"` + `android:screenOrientation="fullUser"` (`tools:replace`) para tablets, Chromebooks y plegables; cero permiso `VIBRATE` añadido.

---

## 3. Fórmulas de Equilibrio y Tensión de Maná / Economía

- **Tablero Inicial Limpio:** `_grid` inicia siempre con **0 unidades** al comenzar la partida (`StartDefense`); 1.ª invocación `30` maná (con escalado `+10` en modo clásico o `+4` por despliegue en Cartas), garantizando apertura manual del jugador sin combate automático antes de decidir.
- **Visibilidad de Salida de Portal:** `EnemyEntity.IsTargetable` exige `SpawnAge >= 0.65s` o `PathProgress >= 0.08f` (apoyado por escala progresiva de entrada `0.46 -> 1.0`), de modo que ningún monstruo muere antes de salir visualmente del portal.
- **Tensión de Costo y Pacing (`60s / 120s / 300s`):**
  - El tablero de 12 casillas no se llena en 60 segundos; el jugador alterna entre **invocar (30→40→50...)**, **subir nivel de escuadrón (40→90→160)**, **curar defensores dañados por Hondistas**, **fusionar sobre Casillas Rúnicas** y **activar Nodos de Bioma**.
- **Economía No P2W:** Sumideros claros y finitos (Subida Nv 1→100, Evolución I→V, Forja de Néctar, Reliquias Nv 1→10, Maestrías, Vestidor sin azar), validados por simulación determinista para perfiles *Casual*, *Habitual*, *Intensivo*, *Estratégico*, *F2P Puro* y *Comprador Opcional*.
