# CAPY-BATTLE — Reporte de Aseguramiento de Calidad (QA) — Ciclo 6 Gameplay, Economía y Progresión `2.0.0-beta.11` (`v34`)

**Fecha:** 2026-11-22  
**Versión certificada:** `2.0.0-beta.11` (`AndroidBundleVersionCode: 34`)  
**Rama:** `studio/cycle-6-gameplay-economy` (creada desde `studio/commercial-transformation` `7a0237c`, preservando `main` `77ed038`)  
**Evidencia verificada:** `playtest/logs/Final-v34-EditMode.xml`, `playtest/logs/Final-v34-PlayMode.xml`, `playtest/logs/economy_simulation_6x6.json`, `playtest/logs/mana_pacing_60_120_300.json`, `playtest/logs/Win64-v34-smoke.log`, `playtest/audit-commercial-after/` (13 capturas GPU comerciales)

---

## 1. Resumen de Pruebas Ejecutadas (Unity `6000.3.29f1` + Backend Node + Runtime Windows)

| Suite | Total | Aprobadas | Fallidas | Omitidas | Duración | Resultado |
|---|---:|---:|---:|---:|---:|---|
| **Unity EditMode** (`Final-v34-EditMode.xml`) | **31** | **31** | 0 | 0 | `0,67 s` | **100% PASS** |
| **Unity PlayMode** (`Final-v34-PlayMode.xml`) | **107** | **107** | 0 | 0 | `129,05 s` | **100% PASS** |
| **TOTAL UNITY** | **138** | **138** | **0** | **0** | **`129,72 s`** | **100% PASS** |
| **Simulación Determinista Economía `6×6`** (`economy_simulation_6x6.json`) | **36** | **36** | 0 | 0 | `< 0,1 s` | **100% PASS** |
| **Simulación Ritmo de Maná `60/120/300 s`** (`mana_pacing_60_120_300.json`) | **12** | **12** | 0 | 0 | `< 0,1 s` | **100% PASS** |
| **Contrato Backend NOVVIN SSO + Compras/Reembolsos** (`capy-battle-sso.test.js`) | Suite completa | **PASS** | 0 | 0 | `3,66 s` | **100% PASS** |
| **Humo Runtime Windows x64** (`CapyBattle.exe` 5 s vivo) | Arranque + 5 s | **PASS** | 0 | 0 | `5,0 s` | **`alive=True`, 0 errores** |

---

## 2. Cobertura Funcional Nueva Validada en `2.0.0-beta.10 (v33)`

| Bloque Comercial | Pruebas Automatizadas + Verificación Visual | Estado |
|---|---|---|
| **Combate Táctico Merge Defense** | Prioridades de objetivo (`Cercano/Avanzado/Fuerte-Jefe/Débil`), estados elementales (*Quemadura*, *Escarcha Frágil*, *Grieta*), combos (**¡VAPOR TERMAL!**, **¡ELECTROCUCIÓN!**, **¡GRIETA!**), HUD de sinergias de tablero (**Armonía**, **Brasa**, **Corriente**, **Brote**) y **¡FUSIÓN SUPREMA!** en rango 3+ (`CommercialTransformationEditTests` + `CommercialProductPlaytest`) | **PASS** |
| **Campaña 10 Etapas + 2 Jefes Multifase** | `CampaignStageCatalog` (`1-01` a `2-02` = 10 etapas con nombre, modificador táctico y recompensas), Jefe 1 (*Reina del Fango*: armadura barro → Charco de Barro → Furia) y Jefe 2 (*Coloso Obsidiana*: sprite propio pintado, barra de Escudo de Obsidiana vulnerable a Rayo/Roca, escolta + Terremoto en Fase 2 y ventana de críticos `×1,5` en Fase 3). Curva determinista `1-01..1-04`: `8/8` victorias | **PASS** |
| **Boutique Comercial de 18 Cosméticos (0 P2W / 0 azar pago)** | 18 artículos originales en 6 categorías (4 Skins, 3 Sombreros, 3 Estelas VFX, 3 Emotes, 3 Marcos, 2 Decoraciones de Refugio), economía equilibrada en Oro gratuito + Gemas jugables, Modal de **Vista Previa en vivo antes de comprar**, protección anti-duplicado, persistencia SHA-256 `v22` retrocompatible con `v1..v21` | **PASS** |
| **Refugio Vivo, Álbum, Comparador y Misiones UTC** | Sombreros, Skins Samurái/Astral/Pirata, Arco Torii/Linternas en los 3 paisajes, Marco Solar en Lobby y Perfil, burbuja de Emote interactivo, 4.º habitante dinámico, **Álbum de Colección (5 Sets)**, **Comparador de 2 Héroes** y **Tablero de Misiones Diarias (3) / Semanales (3) / Logros Permanentes (8) + Evento Especial Rotativo UTC** | **PASS** |
| **Minijuegos Profundizados + 6 Pistas de Audio Nuevas** | Escalado progresivo, Yuzu Dorado (`+30 pts`), combos, estrellas de eficiencia, récords personales persistentes y conexión con misiones en los 10 minijuegos; 6 WAVs nuevos (`53` clips totales, `CapyMixer` 4 buses) | **PASS** |
| **Estrés, Carga Prolongada y Responsive 7 Resoluciones** | `CombatLoadTest` (12 unidades × 300 enemigos / 10 min simulados), `FiftyDefeatsAndRestartsReuseTheEnemyPool`, `UiLayoutAuditPlaytest` (27 pantallas, 0 solapamientos) y `MinigamesAndResponsiveAuditPlaytest` (7 perfiles incl. Moto G04 `720×1612+79px` y tablet `1536×2048`) | **PASS** |

---

## 3. Regresiones y Ajustes Visuales Detectados y Corregidos en el Ciclo de QA

1. **Inspección Visual GPU (`audit-commercial-after/01..10`):**
   - Movido `_homeNotice` a `y = -514` sobre la barra rápida del Refugio para que nunca quede detrás de `Jardín / Niveles`.
   - Reubicadas decoraciones `Torii` y `Linternas` sobre `_home` para que brillen en los **3 paisajes del Refugio** (Aguas de Junco, Aldea Nevada y Playa).
   - Ajustada la altura de sombreros sobre Skins altas (*Samurái/Astral/Pirata*) y colocado el Marco de Perfil sobre el aro del Medallón (`SetAsLastSibling()`).
   - Desplazado `_cue` (`Aviso de oleada`) a `y = -464` cuando `_fieldCard` está abierta para eliminar solapamiento en combate (`10_boss2_obsidian_colossus.png`).
2. **Regresión de Compatibilidad `v17..v21` y Contratos de Campaña:**
   - Ajustado `CommercialProgress.HasAnyData` para que cuentas nuevas sin cosméticos/reclamos conserven el formato legado (`17/18/20/21`), y migración limpia a `22` al adquirir/reclamar progreso comercial.
   - Conservadas las etiquetas exactas `"oleadas"`, `"estrellas"` y `"Dos rutas"` en `_mapInfo` y `0` gemas directas en `1-01` (el jugador recibe `+15` gemas al cobrar el logro *Primer Guardián*).

---

## 4. Limitaciones Honestas de QA (Diferenciando Simulación de Pruebas Humanas)

- Todas las pruebas automatizadas (`136/136`) y las simulaciones de estrés/balance se ejecutaron en **Unity `6000.3.29f1` (Windows)** + humo nativo **Windows x64 (`CapyBattle.exe`)** + contrato **Node NOVVIN SSO**.
- **Pendiente de validación humana en hardware físico Android (Moto G04 y gama media):** sesión táctil continua de 15–30 minutos vía **Prueba Cerrada de Google Play** para evaluar comprensión intuitiva sin guías externas, termales físicos, compra real con cuenta de tester de licencia y SSO NOVVIN contra la Mini-PC una vez desplegada por SSH. Ver [ANDROID_TESTER_MATRIX.md](file:///D:/CapyBattle_Studio/docs/production/ANDROID_TESTER_MATRIX.md).
