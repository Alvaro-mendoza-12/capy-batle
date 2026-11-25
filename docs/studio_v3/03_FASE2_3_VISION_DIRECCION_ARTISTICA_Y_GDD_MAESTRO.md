# FASES 2 Y 3 — DIRECCIÓN CREATIVA, IDENTIDAD Y DOCUMENTO MAESTRO DE DISEÑO DE JUEGO (GDD)

**Visión del Producto:** *«Estrategia Táctica Acogedora en Aguas Termales»* — Un Tower Defense de fusión y recolección donde capibaras carismáticos y guardianes de fauna defienden santuarios elementales vivos contra invasores especializados mediante posicionamiento sobre runas del mapa, sinergias de clase/elemento y habilidad activa en tiempo real.

---

## 1. Propuesta Única de Valor (USP) y Pilares Creativos

1. **Tablero Vivo, No Estático:** Mover y fusionar capibaras no solo sube su rango; permite aprovechar **Casillas Rúnicas del Bioma** (*Veta Termal*, *Altar Rúnico*, *Brote Sagrado*), activar el **Nodo Ambiental del Mapa** y **esquivar ataques enemigos telegrafiados o meteoros volcánicos** ganando maná táctico.
2. **Doble Capa de Sinergias (Elemento × Clase):** Combina 5 Elementos (*Fuego, Agua, Naturaleza, Rayo, Piedra*) y 6 Clases Tácticas (*Tirador, Artillero, Conjurador, Guardián, Bardo, Alquimista*), con pasivas únicas en los **25 personajes jugables**.
3. **Respeto Total al Jugador:** Inicio limpio (0 unidades auto-invocadas antes de actuar), economía tensa sin regalos infinitos, bots/modos claramente diferenciados y 100% superable sin compras obligatorias.

---

## 2. Sistema de 6 Clases Tácticas y 25 Firmas Únicas de Héroe

| Clase Táctica | Rol Base y Bonificador de Clase | Sinergia de Clase en Tablero | Héroes Asignados y Firma Única |
|---|---|---|---|
| **Tirador** | `+20% daño` contra **Voladores** (`Flyer`). | `2+`: `+12%` prob. crítico; `4+`: `+24%` crítico y cadencia. | `capi_archer` (**Flecha Doble** c/3 tiros), `coati` (**Virote Perforajefes** ×1.65 jefes), `fenec` (**Sol Abrasador** +28% a objetivos aislados), `lince` (**Marca Tormenta** +20% daño recibido 3s al hacer crítico), `colibri` (**Cadencia Zumbido** acumula +5% vel/tiro hasta ×6 + maná c/12 tiros). |
| **Artillero** | `+30% daño` contra **Escudos** y **Divisibles** (`Splitter`). | `2+`: `+15%` radio área; `4+`: `+30%` área y ruptura escudo. | `capi_pyro` (**Yuzu Ígneo** quemadura área), `capi_rock`/`capi_seismic_golem` *(Artillero/Guardián)*, `armadillo` (**Caparazón Rebote** rebota a 1 extra + +35% daño escudo), `erizo` (**Púas Piroclásticas** estallido rápido + espinas). |
| **Conjurador** | `+25% potencia` en **Combos Elementales** (Vapor/Electrocución/Grieta). | `2+`: `+15%` duración control; `4+`: `+30%` duración y maná en combo. | `capi_frost` (**Cero Profundo**), `nutria_marina` (**Orbe de Marea** salpica agua a 2 enemigos), `liebre_artica` (**Dardo Ventisca** extiende escarcha), `buho_nival` (**Nova Invernal** c/4 ataques congela 0.45s en área), `capi_lightning` (**Cadena Voltaica**), `tejon` (**Martillo Trueno** rompe armadura en cadena), `capi_solar_valkyrie` (**Juicio Solar** ejecución + rayo). |
| **Guardián** | `+35% Vida Máx.` y resistencia al aturdimiento/lodo. | `2+`: aliados adyacentes reciben `-18%` daño enemigo (`4+`: `-32%`). | `capi_seismic_golem` (**Pulso Sísmico**), `bisonte` (**Estampida** cada stun empuja `-0.08` atrás en ruta), `panda_gigante` (**Guardián Ancestral** onda aturdidora c/3 golpes + autocuración 6% HP). |
| **Bardo** | Aura de soporte posicional en cruz ortogonal. | `2+`: `+14%` velocidad global de escuadrón y `+15%` carga de Sobrecarga. | `capi_wind_totem` (**Melodía del Junco** aura velocidad + acorde), `panda_rojo` (**Danza del Sauce** aura velocidad +24% y hojas cortantes). |
| **Alquimista** | Generación táctica de maná y curación/debuff. | `2+`: `+15%` eficiencia de maná y `+20%` poder de curación/nodos. | `capi_alchemist` (**Destilado de Maná**), `mapache` (**Infusión Rápida** maná frecuente), `tortuga` (**Bastión de Jade** genera maná + cura 5% HP a vecinos adyacentes), `iguana` (**Ácido Termal** aplica Vulnerabilidad +15% daño), `ajolote` (**Bruma Curativa** cura 6% HP al aliado más herido cada 3 ataques). |

---

## 3. Habilidad Activa Táctica Universal: **«Sobrecarga del Líder»**

- **Problema resuelto:** Antes, los jugadores sin Reliquia equipada tenían un hueco muerto en la bandeja de combate.
- **Diseño:** Se carga al `100%` mediante gameplay activo (`+28%` por fusión, `+40%` en fusión R3+, `+12%` por combo elemental, `+3.5%` por baja y `+2%/s` en oleada).
- **Ejecución:** Lee el **Héroe Líder** (mayor rango en tablero) y lanza una habilidad definitiva con efecto, texto flotante, animación y vibración acordes a su elemento (*Lluvia Esmeralda* `+14 maná + cura`, *Cataclismo Ígneo* área masiva, *Cero Absoluto* congelación global, *Tempestad Voltaica* rayos en cadena, *Muralla Sísmica* aturdimiento + ruptura de escudos).

---

## 4. Escenarios Interactivos, Casillas Rúnicas y Mecánicas de Bioma

En cada partida de defensa, el terreno deja de ser fondo pasivo e incorpora **2 capas tácticas reales**:

### 4.1 Casillas Rúnicas Tácticas (3 por partida sobre el tablero 3×4)
1. **Veta Termal (Aqua):** `+22% Velocidad de Ataque` al defensor ubicado sobre la runa.
2. **Altar Solar (Oro/Violeta):** `+24% Daño de Ataque` y `+15% Alcance`.
3. **Brote Sagrado (Verde Jade):** Regenera `4% Vida Máx./s` al defensor y limpia lodo/escarcha más rápido.

### 4.2 Nodo Ambiental Interactivo y Eventos de Bioma
| Bioma / Escenario | Botón Interactivo del Mapa (Recarga 13–15 s) | Peligro / Regla Única del Escenario |
|---|---|---|
| **Aguas de Junco** *(Cap. 1 / Clásico)* | **Géiser Termal:** Erupción de vapor que daña en área, aplica humedad/frío para combos instantáneos y suma **+6 Maná**. | Portal de fango y charcos en jefe Fase II (requiere reubicar unidad). |
| **Valle Nevado** *(Cap. 2 / Frost)* | **Cristal Polar:** Ralentiza 40% a todos los invasores durante `2.8s`. | **Ventisca Polar** cada `16s` enfría a un defensor salvo que tenga un aliado Fuego cerca o se mueva. |
| **Selva del Manantial** *(Cap. 3 / Jungle)* | **Cepa Enredadora:** Inmoviliza `1.3s` a invasores terrestres y aplica veneno *(los Voladores la sobrevuelan sin sufrir el enredo)*. | Hidra regenerativa que exige Fuego o Hielo constante. |
| **Cráter de Basalto** *(Cap. 4 / Volcán)* | **Falla Magmática:** Columna de magma de alto daño y ruptura parcial de escudo. | **Meteoro Telegráfico** cada `18s`: marca una casilla ocupada durante `2.5s`; mover/fusionar antes de caer concede **¡Esquiva +8 Maná!** |
| **Ciudadela del Eclipse** *(Cap. 5 / Torre Eclipse)* | **Obelisco Astral:** Pulso gravitatorio que retrasa `-0.12` el avance de enemigos no-jefes y potencia combos `+25%`. | Chamanes de Ceniza + Acosadores en Fase Espectral + Drenaje de Maná del Soberano. |

---

## 5. Ecosistema de Enemigos e Inteligencia de Oleadas

- **Arquetipos implementados:**
  - `Bandit` (equilibrado), `Scout` (rápido, esprinta al 75% HP si no está congelado), `Tank` (escudo frontal débil a Rayo/Piedra).
  - `Flyer` (**Polilla Voladora**): vuela visualmente elevada sobre su sombra, ignora trampas terrestres (*Cepa Enredadora*), alta resistencia a aturdimiento y `+20%` debilidad ante *Tiradores*.
  - **`Splitter` (*Espora / Gólem Divisible*)**: al morir se divide en **2 `MiniSplit`** ágiles con estallido visual y sonoro; obliga a combinar área y control (*Artilleros* `+30%` eficacia).
  - `Slinger`: lanza hondazos a los capibaras de mayor rango con **anillo rojo telegrafiado `0.55s` antes** para permitir esquiva táctica.
  - `Elite` / `AshShaman` / `VoidStalker`: auras curadoras, escudos protectores visibles con rayo de vínculo a aliados cercanos, y fase espectral defensiva.
- **Inteligencia de Oleada:** Antes y durante cada oleada, el jugador ve la composición de amenaza y clase/elemento recomendado para ajustar su formación con criterio.

---

## 6. Dirección Artística y Sistema de Diseño Visual

- **Paleta Maestra:** Base nocturna profunda (`Ink #332544` / `Indigo #191738`), acentos de santuario (`NovvinAqua #25F1D8`, `Mint #BEEFC2`, `Parchment #FDF1D6`) y codificación funcional inequívoca:
  - **Oro/Ámbar (`#F6BA3A`)**: CTA primario (*¡JUGAR!*, *Invocar listo*, *Evolucionar*, *Celebración*).
  - **Zafiro/Teal (`#246080`)**: Táctica y mejoras (*Escuadrón*, *Sobrecarga*, *Pausa*, *Velocidad `×1/×2`*).
  - **Coral/Fuego (`#C6543E`)**: Habilidad activa (*Pulso termal*) y alertas/ataques enemigos.
  - **Jade (`#347460`)**: Curación, nodos sagrados y confirmaciones seguras.
- **Audio & Hápticos Cero-Permisos:** `HapticFeedbackConstants` sin permisos extra (`VIBRATE` innecesario), desactivable en *Ajustes → Pantalla* y *Pausa*.
