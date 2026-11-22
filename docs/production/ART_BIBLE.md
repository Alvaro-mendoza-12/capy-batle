# CAPY-BATTLE — Dirección Artística y Art Bible (Fase 3)

**Dirección Oficial:** **«Aguas de Junco × Novvin»** *(Fantasía acogedora de alta legibilidad, contornos artesanales y energía cristalina).*  
**Referencia obligatoria** para toda pantalla, personaje, icono, retrato, efecto y recurso nuevo en el proyecto.

---

## 1. Filosofía Visual

CAPY-BATTLE combina la calidez de un santuario termal ilustrado (madera de cedro, bambú, agua serena, faroles dorados) con la energía táctil de un juego competitivo de defensa y colección (cristal cian Novvin, destellos áureos de rareza y siluetas de lectura instantánea).

**Regla de oro figura-fondo:**
1. **Escenarios y fondos:** valor medio-bajo y saturación controlada (35–55 %) para dar atmósfera sin competir con el gameplay.
2. **Defensores, enemigos y proyectiles:** silueta recortada, sombra de contacto en el suelo y saturación alta (70–95 %).
3. **Dorado (`#FFCC44` / `#F2AE2E`):** reservado exclusivamente para acciones protagonistas (`Invocar`, `Jugar`, `Comprar`), recompensas, estrellas, coronas de rango y rareza Legendaria — nunca como ruido decorativo.

---

## 2. Paleta Oficial de Colores

### 2.1. Colores de Marca y Superficie UI
| Token | Hex | Uso obligatorio |
| --- | --- | --- |
| `Ink` / `PlumInk` | `#141A21` / `#2C1C3A` | Contorno exterior universal, sombras proyectadas y trazos de texto |
| `HubCoal` | `#172624` | Fondo profundo de placas de HUD, barra inferior y modales oscuros |
| `HubSlate` | `#293E37` | Tarjetas secundarias, celdas de colección y contenedores de detalle |
| `ProfileJade` | `#163632` | Tarjetas de identidad de guardián y medallones del refugio |
| `Parchment` / `Cream` | `#FDF1D6` / `#FFF4D6` | Texto principal sobre oscuro y superficies cálidas de lectura |
| `HubAccent` / `ProfileMint` | `#AEDBBD` / `#A4E7C7` | Subtítulos, métricas positivas, barras de EXP y acentos de calma |
| `NovvinAqua` | `#25F1D8` | Energía del cristal, maná, aura del Bardo, identidad NOVVIN y estados activos |
| `DeepTeal` / `NovvinIndigo` | `#4E46C8` | Botones secundarios tácticos y acciones de cuenta/utilidad |
| `Moss` / `ArcadeJade` | `#2C6F56` | Confirmaciones positivas, jugar, entrenar y acciones seguras |
| `Clay` / `CoralCTA` | `#EC6E4C` | Acciones de combate agresivo, jefe, alertas y cancelar destructivo |
| `GoldStar` / `Saffron` | `#FFCC44` / `#F2AE2E` | CTA principal, rango, estrellas, reliquias y recompensas clave |

### 2.2. Jerarquía de Rarezas (Obligatoria en Cartas, Avatares y Perfiles)
| Rareza | Color primario | Borde interior | Silueta / Acabado |
| --- | --- | --- | --- |
| **Común** | `#6FA872` (Jade suave) | `#B6DFB8` | Marco biselado limpio sin cresta extra |
| **Raro** | `#378CE6` (Azul cristal) | `#8CCBFF` | Bisel metálico azul + acento superior |
| **Épico** | `#9B4DFF` (Violeta arcano) | `#D6B0FF` | Marco ornamentado + brillo interior suave |
| **Legendario** | `#FFB72B` (Oro solar) | `#FFF0A8` | Marco doble dorado + corona superior y pulso luminoso |

---

## 3. Reglas de Contornos, Biseles y Sombras

Para eliminar cualquier sensación de "prototipo plano" o pantallas inconexas:

1. **Sistema de Contorno en 3 Capas (`StudioFrame` / `CombatPlateGraphic` / 9-Slice `CapyV2/UI`):**
   - **Capa 1 (Contorno exterior):** `3–5 px` sólido en tinta oscura (`#141A21` o `#2C1C3A`). Nunca menor a `2 px` ni mayor a `6 px` en referencia `1080×1920`.
   - **Capa 2 (Bisel interior / luz superior):** `2–4 px` en tono cálido claro (`Cream`, `GoldStar` o `RarityColor` aclarado al 35 %) que define volumen y separa figura de fondo.
   - **Capa 3 (Sombra proyectada):** desplazamiento vertical `(0, -6)` a `(0, -10)` en negro-índigo translúcido (`rgba(10, 6, 22, 0.56)`).
2. **Esquinas:** radio consistente (`12–22 px` en tarjetas y botones; `0` esquinas afiladas sin marco).
3. **Texto legible a cualquier densidad:**
   - Texto claro (`Cream` / `GoldStar`) sobre botón o fondo ilustrado: siempre con `Outline` en `PlumInk` (`2 px` subtítulos, `3 px` encabezados).
   - Texto oscuro (`PlumInk` / `SummonReadyInk`) sobre fondo dorado o crema (`BtnGold`, `Parchment`): sin `Outline` para mantener nitidez tipográfica.
4. **Siluetas en combate:**
   - Cada defensor y enemigo lleva **sombra de contacto ovalada** bajo los pies (`alpha 0.42`) para anclarlo a la arena.
   - El rango al tocar un defensor usa un anillo limpio de contraste suave (`alpha 0.50`) sin ocultar enemigos.

---

## 4. Rediseño del Sistema de Perfiles, Medallones y Avatares

Ningún avatar ni retrato de mascota podrá mostrarse como un cuadrado crudo sobre un fondo liso:

1. **Medallón de Guardián (Lobby + Perfil + Galería):**
   - **Chasis exterior:** marco biselado 3 capas con contorno tinta y bisel en color de estado (`NovvinAqua` si la cuenta NOVVIN está vinculada, `GoldStar` si es avatar evolucionado, `HubAmber` en Invitado).
   - **Fondo de retrato:** placa radial oscura (`#1B2E3A`) para que tanto la foto real de NOVVIN como los sprites transparentes de Capibara tengan alto contraste.
   - **Insignia de nivel superpuesta:** pastilla dorada/índigo en la esquina inferior derecha (`Nv. X`) con contorno nítido.
   - **Insignia de evolución / origen:** en la esquina superior izquierda (`NOVVIN`, o romano `II`–`IV` para formas evolucionadas).
2. **Tarjetas de Mascotas y Héroes (Perfil, Equipo, Vestidor):**
   - Barra superior de rareza + etiqueta breve (`COMÚN` / `RARO` / `ÉPICO` / `LEGENDARIO`), fondo de retrato enmarcado, estado de desbloqueo claro (candado / pista de desbloqueo atenuada si está bloqueado; nivel + barra de fragmentos si está desbloqueado).
3. **Foto de NOVVIN (solo lectura):**
   - Siempre distinguida con borde `NovvinAqua` y sello `NOVVIN`; cambiar el avatar del juego nunca altera la cuenta social.

---

## 5. Tipografía y Jerarquía de Escala (`1080×1920`)

| Rol | Tamaño | Estilo | Color |
| --- | ---: | --- | --- |
| Título de cinta principal | `48–60` | Bold + Outline 3px | `Cream` / `GoldStar` |
| Título de tarjeta / sección | `36–44` | Bold + Outline 2px | `GoldStar` / `Cream` |
| Etiqueta de botón CTA | `32–38` | Bold | `PlumInk` (en dorado) / `Cream` (en jade/índigo/coral) |
| Cuerpo / descripción | `26–30` | Regular | `Parchment` / `Cream` |
| Metadatos / insignias | `21–24` | Bold | `NovvinAqua` / `HubAccent` / `HubAmber` |

- **Regla anti-solapamiento:** mínimo `14 px` de margen interior en tarjetas y `16 px` de separación entre controles táctiles; todos los botones interactivos `>= 64 px` de alto en referencia `1080×1920`.
