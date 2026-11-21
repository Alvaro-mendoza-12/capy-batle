# Entrega de Arte `v1.7.5` — Variantes de Suelo por Bioma + Icono Adaptativo Android 13+

> **Autor:** Neon (Antigravity) para integración por Codex en `D:/Unity/CapyFirstBattle` / `v1.7.5+`.  
> **Aislamiento:** Todos los archivos viven en `art_delivery_v175/` (`unity_project/` intacto, cero colisiones).  
> **Nota de publicación:** La subida a Google Play, la firma de carga (*Upload Keystore*) y el estado de facturación en vivo permanecen pendientes antes de etiquetar un paquete de publicación.

---

## 1. Cinco variantes de suelo alineadas píxel a píxel (`1080×1920` PNG)

Todas fueron recalibradas con remuestreo bicúbico Catmull-Rom mediante `art_pipeline/build_v175_biome_arenas.ps1` y verificadas visualmente en `art_delivery_v175/aligned_verification_sheet.png`.

| Archivo en `art_delivery_v175/biomes/` | Ruta destino sugerida en `Resources/` | Bioma / Clima | Modo / Geometría | Estado anterior en `1.7.4` |
|---|---|---|---|---|
| `ArenaFrost.png` (`1080×1920`) | `CapyStory/Lodge/ArenaFrost.png` | **Valle Nevado** (`Frost`) | Perímetro (`StoryTrail`) | `Arena.png` verde teñida azul |
| `ArenaJungle.png` (`1080×1920`) | `CapyStory/Lodge/ArenaJungle.png` | **Selva del Manantial** (`Jungle`) | Perímetro (`StoryTrail`) | `Arena.png` verde teñida |
| `ArenaDesert.png` (`1080×1920`) | `CapyStory/Lodge/ArenaDesert.png` | **Cañón Solar** (`Desert`) | Perímetro (`StoryTrail`) | `Arena.png` verde teñida ocre |
| `TowersFrost.png` (`1080×1920`) | `CapyStory/Lodge/TowersFrost.png` | **Valle Nevado** (`Frost`) | Dos Torres (`TowerTrails`, p. ej. `2-04`) | `Towers.png` de verano con tinte azul |
| `TowersJungle.png` (`1080×1920`) | `CapyStory/Lodge/TowersJungle.png` | **Selva del Manantial** (`Jungle`) | Dos Torres (`TowerTrails`, p. ej. `3-04`) | `Towers.png` de verano con tinte verde |

> **Nota sobre Cañón Solar Dos Torres (`4-04`):** `CapyStory/Lodge/Desert.png` (`1080×1920`) ya tiene la geometría exacta de Dos Torres (`TowerTrails`) y puede reutilizarse directamente en `Campaign + TwoTowers + Desert` con `_battleBackdrop.color = Color.white` (sin tintado artificial).

### Mapeo directo sugerido en `PortraitMatch.Modes.cs` (`ConfigureMode`)
Al tener texturas dedicadas por bioma, conviene poner `_battleBackdrop.color = Color.white` cuando exista textura dedicada (conservando `CampaignPalette(climate)` solo como respaldo si faltara alguna):

```csharp
DefenseMode climate = mode == DefenseMode.Campaign ? CampaignClimate : mode;
Texture2D campaignThemed = mode != DefenseMode.Campaign ? null : (TwoTowers
    ? climate switch
    {
        DefenseMode.Frost  => StoryImage("Lodge/TowersFrost"),
        DefenseMode.Jungle => StoryImage("Lodge/TowersJungle"),
        DefenseMode.Desert => StoryImage("Lodge/Desert"),
        _ => null
    }
    : climate switch
    {
        DefenseMode.Frost  => StoryImage("Lodge/ArenaFrost"),
        DefenseMode.Jungle => StoryImage("Lodge/ArenaJungle"),
        DefenseMode.Desert => StoryImage("Lodge/ArenaDesert"),
        _ => null
    });
Texture2D chosen = themed ?? campaignThemed ?? (frontline ? V2Tex("Arenas/ArenaOleada") :
    TwoTowers ? StoryImage("Towers") : _campaignBackground) ?? _campaignBackground;
_battleBackdrop.texture = chosen;
_battleBackdrop.color = (mode == DefenseMode.Campaign && campaignThemed == null)
    ? CampaignPalette(climate) : Color.white;
```

---

## 2. Cuadrícula exacta de caminos, portales, objetivos y casillas (`1080×1920`)

Conversión exacta entre unidades del mundo (`_battleWorld`, origen centrado en `(540, 960)` del Canvas `1080×1920`, Y+ arriba) y píxeles de imagen `(px, py)` (Y+ abajo):
- `px = 540 + wx * 100`
- `py = 960 - wy * 100`

### A. Perímetro de Campaña (`StoryTrail` — `ArenaFrost`, `ArenaJungle`, `ArenaDesert`, `Arena`)
| Punto | Mundo (`Vector3`) | Píxel `1080×1920` | Normalizado `(u, v)` | Elemento |
|---|---|---|---|---|
| W0 | `(-4.03, +5.10)` | `(137, 450)` | `(12,7 %, 23,4 %)` | Portal enemigo (superior izquierda) |
| W1 | `(+3.98, +5.10)` | `(938, 450)` | `(86,9 %, 23,4 %)` | Esquina superior derecha |
| W2 | `(+3.98, -3.08)` | `(938, 1268)` | `(86,9 %, 66,0 %)` | Esquina inferior derecha |
| W3 | `(-4.03, -3.08)` | `(137, 1268)` | `(12,7 %, 66,0 %)` | Esquina inferior izquierda |
| W4 | `(-4.03, +1.89)` | `(137, 771)` | `(12,7 %, 40,2 %)` | Cristal termal (objetivo) |

### B. Dos Torres (`TowerTrails` — `TowersFrost`, `TowersJungle`, `Desert`, `Towers`)
| Carril | Punto | Mundo (`Vector3`) | Píxel `1080×1920` | Normalizado `(u, v)` | Elemento |
|---|---|---|---|---|---|
| Izquierdo (0) | Inicio | `(-3.76, +5.30)` | `(164, 430)` | `(15,2 %, 22,4 %)` | Portal izquierdo |
| Izquierdo (0) | Fin | `(-3.76, -3.48)` | `(164, 1308)` | `(15,2 %, 68,1 %)` | Torre izquierda |
| Derecho (1) | Inicio | `(+3.76, +5.30)` | `(916, 430)` | `(84,8 %, 22,4 %)` | Portal derecho |
| Derecho (1) | Fin | `(+3.76, -3.48)` | `(916, 1308)` | `(84,8 %, 68,1 %)` | Torre derecha |

### C. Cuadrícula compartida de 12 casillas (`3 columnas × 4 filas`, `160×132 px` cada una)
- **Columnas (X):** `wx = -186, 0, +186` → **`px = 354, 540, 726`** (rango ocupado `px = 274..806`, `25,4 %..74,6 %`).
- **Filas (Y):** `wy = +278, +132, -14, -160` → **`py = 682, 828, 974, 1120`** (rango ocupado `py = 616..1186`, `32,1 %..61,8 %`).
- **Zonas seguras de HUD:** Encabezado superior `py = 0..355` (`0 %..18,5 %`); barra inferior de combate `py = 1480..1920` (`77,1 %..100 %`).

---

## 3. Revisión final del Icono Adaptativo Android 13+ (`art_delivery_v175/adaptive_icon/`)

Se depuró la capa de fondo (`ic_launcher_background.png`) a un destello radial limpio de 360° en la paleta exacta turquesa-dorada de Novvin (eliminando el trazo oscuro lateral de la revisión previa) y se verificaron todas las máscaras OEM en `adaptive_icon_mask_preview.png`:

- `adaptive_icon/ic_launcher_foreground.png` (`432×432`, RGBA transparente, héroe centrado en `286×286` dentro de la zona segura de `66 dp` / `264 px` y viewport `72 dp` / `288 px`).
- `adaptive_icon/ic_launcher_background.png` (`432×432`, RGB opaco, destello radial uniforme de 360° sin costuras ante desplazamiento parallax del launcher).
- `adaptive_icon/ic_launcher_composed_432.png` (`432×432`, compuesto completo).
- `adaptive_icon/adaptive_icon_mask_preview.png` (`1380×420`, verificación visual de **Canvas 108dp + zona segura 66dp + Círculo Pixel + Squircle Samsung + Cuadrado redondeado Play + Gota OEM**).
- También sincronizado en `play_store_kit/adaptive_icon/` junto con el icono full-bleed `play_store_kit/01_Icon_512x512.png`.
