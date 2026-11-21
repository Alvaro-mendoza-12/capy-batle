# Investigación de Mercado y Benchmark de Videojuegos Comerciales

> **Fecha de investigación:** 20 de noviembre de 2026  
> **Método:** Consulta web activa sobre diseño UI/UX, sistemas de animación, telemetría visual, modos de juego, retención, monetización y arquitectura de marca en títulos líderes de Google Play / móviles.

---

## 1. Títulos y Ecosistemas Analizados

| Juego / Estudio | Categoría | Referencia consultada | Foco del análisis |
| :--- | :--- | :--- | :--- |
| **Clash Royale** (Supercell) | Estrategia en tiempo real / Cartas | ArtStation UI breakdowns, análisis técnico de empaquetado de sprites (`gornicki.me`), identidad corporativa `supercell.com` | Bandeja de 4 cartas + siguiente, jerarquía del lobby, ergonomía del pulgar, optimización de sprites y feedback de elixir. |
| **Rush Royale** (MY.GAMES) | Merge Defense / PvP & Co-op | Análisis UX de MY.GAMES en Medium, análisis de retención en comunidades | Cuadrícula de fusión, lectura de rangos/clases bajo caos visual, progresión por eventos y claridad de retratos. |
| **Kingdom Rush** (Ironhide) | Tower Defense 2D | Análisis de telemetría visual, fases de jefes (Vez'nan, Moloch, Umbra) y *game feel* | Siluetas legibles sin texto, anticipación (*wind-up*) de habilidades, animaciones de muerte con humor y peso de impactos. |
| **Plants vs. Zombies** (PopCap) | Frontline Lane Defense | Diseño de carriles frontales, señales de oleada y jefes por fases (Dr. Zomboss) | Avance frontal hacia defensa del jugador, bandeja seleccionable de unidades con enfriamiento/costo, feedback auditivo-visual de armadura. |
| **Evo Defense: Merge TD** y **Lucky Defense** | Hybrid-Casual Merge TD | Fichas oficiales de Google Play, GamesPress, PocketGamer, análisis de modos y retención | Partidas rápidas (~3 min), modos Campaña/Co-op/PvP/Jefes, "triple aleatoriedad", retención con metas diarias. |
| **Clash of Critters** (Farlight) | Campamento + Defensa Casual | Ficha oficial de Google Play y captura local de referencia (`playtest/reference/Clash-of-Critters.png`) | Lobby como campamento vivo con criaturas autónomas, edificio protagonista, accesos con iconos grandes y badges de notificación. |
| **Capybara Go!** (Habby) | Cozy Casual RPG | Cobertura de PocketGamer y análisis de lobbies cozy en Unity 2D | Paleta acogedora, protagonista capibara en el centro, interfaz limpia sin sobrecarga y optimización de shaders 2D móviles. |
| **Riot Games / Supercell / Netflix Games** | Arquitectura de Marca | Stink Studios, Supercell Brand Guidelines, MIDiA Research | Relación entre marca matriz (Novvin) y sub-marca de videojuego independiente sin invadir la inmersión. |

---

## 2. Análisis Comparativo por los 15 Pilares de Diseño Comercial

### 1. Lobby
- **Estándar comercial:** *Clash Royale* mantiene el 60% central limpio con un CTA dominante de alto contraste, monedas fijas arriba y barra de pestañas abajo. *Clash of Critters* y *Capybara Go!* convierten el lobby en un **espacio habitado**: edificios, agua, vegetación y criaturas moviéndose solas incluso sin interacción.
- **Aplicación a Capy Merge Defense:** Refugio modular vivo con casa de té, cascada/manantial con shader de corriente y vapor real, ramas/pastitos/flores oscilando, luciérnagas, y **3 capibaras autónomas** que alternan estados reales (caminar, dormir con Zzz, juguetear) y responden al tacto del jugador.

### 2. Selección de Modos
- **Estándar comercial:** *Evo Defense* y *Lucky Defense* evitan el desgaste del bucle único ofreciendo variedad real: Campaña progresiva, Horda/Supervivencia, Retos de Jefes y modos tácticos alternativos.
- **Aplicación a Capy Merge Defense:** Selector visual con tarjetas ilustradas para **Campaña**, **Oleada (Asalto Frontal con Cartas + IA opcional)**, **Horda Infinita**, **Dos Torres**, **Asalto de Jefes (Boss Rush)**, **Coop. Local** y **Reto Diario de la Crecida**.

### 3. Navegación
- **Estándar comercial:** Barra inferior fija en zona del pulgar (30% inferior) con 4–5 pestañas icónicas con texto corto, estado activo destacado e indicadores de alerta cuando hay recompensas cobrables.
- **Aplicación:** Barra inferior ilustrada (`Mapa / Modos`, `Equipo & Colección`, `Festival`, `Tienda`) con badges dinámicos cuando el Cofre, el Festival o una mejora están listos.

### 4. Personajes
- **Estándar comercial:** En *Rush Royale* y *Kingdom Rush*, el rol se deduce en <0.5 segundos por silueta, arma y color dominante.
- **Aplicación:** 8 capibaras con silueta, vestimenta y herramienta única + marco de rareza + estrellas de rango (`★`–`★★★★★★`) visibles sobre pedestal iluminado.

### 5. Animaciones
- **Estándar comercial:** *Kingdom Rush* y *Clash Royale* aplican principios clásicos: anticipación, acción clave sincronizada con el proyectil, recuperación y *idle* vivo (parpadeo, respiración, movimiento de accesorios). Nunca trasladan un PNG congelado.
- **Aplicación:** Sprite sheets cuadro por cuadro reales (`FrameSpriteAnimator`) con clips diferenciados (`Idle`, `Walk`, `Attack`, `Skill`, `Sleep`, `Play`, `Roar`) y disparo de proyectiles sincronizado con el fotograma exacto de liberación (p. ej. el Arquero saca flecha del carcaj, tensa la cuerda y dispara en el frame de suelta).

### 6. Enemigos
- **Estándar comercial:** *Kingdom Rush* y *PvZ* diferencian arquetipos por locomoción y silueta: rápidos que saltan/corren, tanques pesados acorazados, voladores aleteando y enemigos a distancia con telegrafiado.
- **Aplicación:** 6 tipos de enemigos con ciclos de locomoción reales (mapache corriendo, rana saltando, cangrejo caminando lateral, polilla aleteando, hondista disparando con resortera, escarabajo élite marchando) + flash blanco al recibir daño + animación/explosión de muerte.

### 7. Jefes
- **Estándar comercial:** *Kingdom Rush* y *PvZ* dan a los jefes entrada dramática, barra superior fija, múltiples fases y ataques telegrafiados que obligan a reaccionar.
- **Aplicación:** La **Reina del Fango** (y los jefes del **Boss Rush**) tienen banner y retrato de entrada, barra de vida con marcador de fase (50%), rugido con animación propia + *screen shake*, y un **ataque especial telegrafiado** (carga visible antes de lanzar onda que ralentiza/aturde o invoca esbirros), permitiendo contrajuego con el Pulso Termal.

### 8. Escenarios
- **Estándar comercial:** Los entornos móviles modernos separan terreno estático, agua con UV scrolling + espuma, vegetación con vertex-wind shader en GPU (`half` precision) y partículas ligeras en atlas para mantener 60 FPS sin escenas muertas.
- **Aplicación:** Escenarios modulares con capas independientes: terreno, agua animada por shader `CapyWater2D`, árboles/ramas/pastitos/flores con `CapyFoliageWind`, faroles con halo dinámico y sistemas de partículas (`ParticleSystem`) para vapor, hojas y luciérnagas. Además se crea una **Arena Frontal dedicada para Modo Oleada**.

### 9. Efectos (VFX y *Game Feel*)
- **Estándar comercial:** *Juice* inmediato: números de daño flotantes (`CRIT!`), proyectiles temáticos por clase, rayos encadenados reales, explosiones AoE, ondas sísmicas, *hit flash* y temblor sutil de cámara.
- **Aplicación:** Sistema de VFX dedicado con flechas de bambú con estela, bolas de yuzu ardientes + explosión radial, cristales de hielo + anillo de escarcha, arcos de rayo quebrados entre objetivos, onda sísmica + *screen shake*, rayo solar de ejecución, números de daño flotantes y explosión de fusión.

### 10. Sonido
- **Estándar comercial:** Música diferenciada por contexto (relajante en lobby, dinámica en combate, épica en jefe), capas ambientales continuas (agua, viento, bosque) y SFX vinculados a cada evento con mezcla controlada por `AudioMixer`.
- **Aplicación:** Paquete completo de audio WAV original (3 temas musicales en bucle, 2 ambientes naturales, 20+ SFX por evento/clase) enrutados a través de un `AudioMixer` con canales `Master`, `Música`, `Efectos` y `Ambiente` configurables en Ajustes.

### 11. Progresión
- **Estándar comercial:** Doble bucle: micro-progresión en partida (maná, invocación/cartas, fusiones, nivel de invocación) + macro-progresión permanente (oro, fragmentos, niveles de unidad 1–100, capítulos y récords por modo).
- **Aplicación:** Progresión integrada en todos los modos + pantalla de **Equipo y Colección (Bestiario)** con ficha detallada, rareza, rol y progreso de fragmentos por capibara.

### 12. Recompensas
- **Estándar comercial:** *Clash Royale* usa cofres con sensación táctil y *Rush Royale* refuerza el hábito diario con misiones y bonos claros.
- **Aplicación:** Cofre Offline del refugio con estado visual animado cuando tiene oro disponible, Festival diario con múltiples hitos cobrables, premios por primera victoria diaria y revelación animada de cartas en el Santuario (Gacha con pity 30 visible).

### 13. Tienda y Monetización
- **Estándar comercial:** Transparencia, jerarquía de paquetes por valor, espacios voluntarios para anuncios recompensados (doblar cofre / revivir) sin interrumpir la partida.
- **Aplicación:** Tienda rediseñada con tarjetas ilustradas y precios de referencia; espacios preparados para anuncios recompensados y compras IAP con validación explícita de estado del SDK (sin simular cobros ni anuncios falsos mientras no estén configurados en Google Play Console / Unity Ads).

### 14. Interfaz (UI/UX)
- **Estándar comercial:** Botones táctiles con volumen, bisel, estados (`Normal`, `Hover`, `Pressed`, `Disabled`, `Loading`), iconos ilustrados nítidos y cero elementos sin función.
- **Aplicación:** Kit gráfico UI ilustrado 9-slice (madera tallada, pergamino, acentos Novvin aqua-violeta), tarjetas de rareza para el modo Oleada, badges de estrellas para rangos y transiciones suaves entre pantallas.

### 15. Experiencia de Primera Partida (FTUE)
- **Estándar comercial:** Enseñar jugando en los primeros 30 segundos sin muros de texto.
- **Aplicación:** Indicaciones contextuales claras en el primer despliegue y fusión, resaltado visual de casillas compatibles para fusión (brillo dorado) y selección libre de cartas o asistencia de IA en Modo Oleada.

---

## 3. Oportunidades Diferenciadoras para Capy Merge Defense

1. **Doble fantasía ganadora (Cozy + Táctica):** La mayoría de Merge TD usan fantasía oscura genérica; combinar el atractivo viral y tierno de las **capibaras en termas vivas** con mecánicas tácticas reales abre un nicho muy competitivo en Play Store.
2. **Modo "Oleada" con Mano de Cartas + IA Asistente Opcional:** A diferencia del azar puro de un único botón de invocación, ofrecer una **bandeja seleccionable de 4 cartas estilo Clash Royale / PvZ** con avance frontal de enemigos y un **botón de IA Táctica en vivo** otorga control profundo a jugadores estratégicos y comodidad *idle* a jugadores casuales.
3. **Respaldo de marca Novvin:** Presentar el juego bajo el sello limpio de Novvin construye confianza de estudio y coherencia de ecosistema para promoción cruzada futura.
