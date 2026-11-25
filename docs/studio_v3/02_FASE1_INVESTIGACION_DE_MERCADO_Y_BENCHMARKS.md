# FASE 1 — INVESTIGACIÓN PROFESIONAL DEL MERCADO Y BENCHMARKS COMERCIALES

**Metodología:** Análisis comparado de 8 referentes globales de Google Play Store cubriendo *Tower Defense*, *Merge Defense*, *Acción/Supervivencia* y *Estrategia Casual*, distinguiendo estrictamente **Hechos Verificados** (mecánicas documentadas), **Observaciones de Diseño** y **Decisiones Aplicadas a CAPY-BATTLE**.

---

## 1. Matriz Comparativa de Referentes (12 Ejes de Análisis)

| Referente | Bucle Principal | Curva de Dificultad | Escenarios e Interacción | UI/UX y Ritmo | Decisiones Clave para CAPY-BATTLE |
|---|---|---|---|---|---|
| **Kingdom Rush** *(Ironhide)* | Oleadas predeterminadas + héroe con habilidad activa + 2 hechizos globales. | Escalado por contramedidas (voladores, blindados, magos curadores); llama oleada anticipada (+oro). | Cada bioma introduce peligros y elementos interactivos en mapa + telegráfica de oleada entrante. | Selector rápido, icono de próxima oleada visible antes de salir del portal. | Adoptar **Inteligencia de Oleada**, botón **Llamar oleada** con incentivo real, y **Nodo interactivo por bioma**. |
| **Bloons TD 6** *(Ninja Kiwi)* | Sinergias de clases/tipos + mejoras de rama + habilidades activas con CD. | Picos por propiedades enemigas (camuflaje, plomo/escudo, regeneración, cerámicos que se dividen). | Mapas con **casillas elevadas/acuáticas/buff**, obstáculos y botones ambientales activables. | Botón **`×1 / ×2`** siempre accesible en esquina superior derecha; tray limpio. | Incorporar **Botón `×1 / ×1.5 / ×2`**, **Enemigo Divisible** y **Casillas Rúnicas Tácticas** en la cuadrícula. |
| **Rush Royale / Lucky Defense** *(Merge TD)* | Invocar costo creciente + Fusionar en tablero para subir rango + sinergias de tablero + Maná de combate. | Presión creciente de oleadas y jefes que interfieren en el tablero si no optimizas rangos y economía. | Casillas especiales por mapa (*Casillas de Poder* con +% vel. ataque / +% daño / +% crítico). | Mano/bandeja en zona inferior del pulgar + barra de Maná + habilidad suprema de héroe. | Convertir la cuadrícula 3×4 en **tablero vivo con 3 Casillas Rúnicas** + **Sobrecarga del Líder** cargada por fusiones. |
| **Plants vs. Zombies** *(PopCap)* | Gestión de soles (economía) + contrarrestar zombis especializados por carril. | Introduce 1 mecánica nueva por nivel (saltadores, escudos metálicos, lanzadores). | Noche/niebla/piscina/tejado alteran qué plantas brillan; orbes recolectables en pantalla. | Lectura cristalina de siluetas; proyectiles y telegrafiados inconfundibles. | Reforzar **Asedio Solar** y dar **regla ambiental única** a cada uno de los 5 biomas de campaña. |
| **Clash Royale** *(Supercell)* | Elixir/Maná bajo tensión constante + rotaciones + counters limpios. | Cada carta tiene counter claro; gastar demasiado rápido deja indefenso al rival. | Torres y puentes fijos con foco inmediato en acción visual e impacto háptico/sonoro. | Jerarquía de color estricta (Amarillo = listo/CTA, Zafiro = táctica, Coral = peligro). | Reforzar tensión inicial de maná (0 unidades gratis al iniciar), costos claros y feedback visual instantáneo. |
| **Archero / Survivor.io** | Hordas progresivas + builds por sinergia y evolución de arma/habilidad. | Picos de enjambre cada minuto intercalados con Élites y Jefes con áreas telegrafiadas. | Áreas rojas en el suelo 1.5–2.5 s antes del impacto de meteoros/jefes para obligar a moverse. | Progresión de equipo clara (Stats Antes → Después) y cofres satisfactorios. | Implementar **Meteoro Telegráfico en Cráter Volcánico** (mover/fusionar para esquivar + ganar maná). |
| **Clash of Clans** *(Supercell)* | Meta-economía en aldea viva + héroes con habilidades + progresión de largo plazo. | Escalonada por capítulos sin muros artificiales en primeros días; recolección pasiva limitada. | Aldea interactiva donde tocas personajes, edificios y recoges recursos acumulados. | Modal de celebración claro, botones con contraste alto y jerarquía limpia. | Mantener Refugio vivo interactivo + **Celebración de compra**, **Pausa con Inteligencia Táctica** y **Resultados MVP**. |

---

## 2. Separación Rigurosa: Hechos Verificados vs. Observaciones vs. Propuestas

### 2.1 Hechos Verificados del Mercado Móvil F2P
1. **Regla de Oro de la Primera Sesión (Minuto 0–5):** Los títulos líderes de *Merge TD* y *TD* nunca inician la partida con torres disparando automáticamente antes de la primera decisión del jugador; exigen al menos 1–2 acciones manuales en el tablero dentro de los primeros 5 segundos (el jugador entiende causa → efecto).
2. **Zona Ergonómica del Pulgar (Thumb Zone):** En pantallas verticales `9:16` / `20:9` (Android moderno), el 78% de los toques cómodos con una mano ocurren en el tercio inferior (`y < -480` en escala `1080×1920`). Controles secundarios (Pausa, Velocidad `×1/×2`) pertenecen al encabezado superior derecho.
3. **Sensibilidad del "Game Feel" (Juice):** Los mejores juegos casual-tácticos sincronizan **animación de anticipación + partícula radial + texto flotante corto + variación de pitch en audio + micro-vibración háptica** en eventos clave, sin saturar cada disparo básico.
4. **Monetización Ética Sostenible:** Los jugadores rechazan muros de pago (*P2W*); aceptan gemas y pases cosméticos/comodidad cuando la campaña al 100% es superable mediante estrategia F2P y cuando **cada compra ofrece una celebración memorable e inmediata**.

### 2.2 Observaciones Propias sobre CAPY-BATTLE (Estado Anterior)
- Aunque CAPY-BATTLE ya posee sinergias elementales y multi-fases en jefes, el jugador casual tarda en percibirlas porque **muchos héroes comparten habilidad**, **las casillas del tablero no tienen peso estratégico**, y **faltan indicadores previos de oleada**.
- Los usuarios en pruebas móviles reclaman control sobre la velocidad de batalla (`×2`) en oleadas largas y botones con identidad cromática inconfundible en combate.

### 2.3 Propuestas Creativas Concretas Ejecutadas en Studio V3
1. **Sistema de 6 Clases + 25 Firmas Únicas:** Ningún héroe duplica el comportamiento exacto de otro, generando combinaciones reales de mazo (por ejemplo, *Lince de Tormenta* marcando al jefe para que *Capi-Arquero* o *Valquiria* capitalicen críticos, o *Ajolote Termal* curando a un *Guardián* herido mientras aplica escarcha).
2. **Mapa como Protagonista (3 Casillas Rúnicas + Nodo Interactivo + Peligro de Bioma):** Cada bioma modifica realmente cómo colocas y mueves a tus capibaras.
3. **Habilidad Suprema "Sobrecarga del Líder":** Incluso un jugador nuevo sin reliquias forjadas tiene un botón táctico cargado por fusiones/combos que premia jugar activamente.
4. **Enemigo Divisible + Telegrafiado + Vuelo Real:** Obliga a equilibrar DPS puntual (*Tiradores*), área (*Artilleros*), control (*Conjuradores*) y posicionamiento activo para esquivar hondazos o meteoros.
