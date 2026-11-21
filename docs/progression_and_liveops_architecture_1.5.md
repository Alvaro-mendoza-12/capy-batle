# Arquitectura de Progresión a Largo Plazo (300+ Niveles), Economía y Live-Ops · Capy Merge Defense 1.5+

**Equipo conjunto:** Antigravity (Sistemas, Economía, Curvas Matemáticas, Audio y QA Geométrico) + Codex (Arte Cuadro por Cuadro, Minijuegos, Mapa de Campaña y Empaquetado).  
**Fecha:** 21 de noviembre de 2026

---

## 1. Investigación de Mercado y Matemáticas de Retención (PopCap / PvZ2 / Archero / Rush Royale)

Para que un videojuego comercial móvil sostenga sesiones diarias durante meses (incluso para jugadores intensivos de varias horas al día que no deben agotar el contenido en una semana), se estudiaron los modelos de retención y progresión de *Plants vs. Zombies 2*, *Archero*, *Rush Royale*, *Clash Royale* y *Brawl Stars*:

1. **Curva segmentada polinómica en lugar de crecimiento lineal o exponencial descontrolado:**
   - **Problema detectado en auditoría (`WaveSpawnerAndPath.cs`):** la fórmula anterior aplicaba `Mathf.Clamp(chapter - 1, 0, 30)`, congelando la dificultad a partir del nivel 31.
   - **Solución v1.5+ (`ComputeEnemyHp` segmentado hasta 320+ niveles / 40 regiones):**
     - **Segmento I — Niveles 1 a 16 (Regiones 1–2 · Onboarding):** `mult = 1 + 0.13 × (L - 1)`. Fluido, acogedor y 100% compatible con las semillas deterministas iniciales.
     - **Segmento II — Niveles 17 a 64 (Regiones 3–8 · Medio plazo · Semanas 1–3):** añade `+ 0.022 × (L - 16)^1.48`. Aquí la habilidad táctica empieza a exigir frutas de entrenamiento, **Evolución Etapa II** y los primeros niveles del **Árbol de Maestría**.
     - **Segmento III — Niveles 65 a 150 (Regiones 9–19 · Veterano · Meses 1–3):** añade `+ 0.055 × (L - 64)^1.62`. Empuja al jugador hacia **Evolución Etapa III–IV**, **Reliquias por Estrellas**, **Expediciones semanales**, **Ruta de 7 días** y **Liga Competitiva** (superar el nivel 150 requiere inversión sostenida de varias semanas, nunca un solo día).
     - **Segmento IV — Niveles 151 a 320+ (Regiones 20–40 · Mítico de Largo Plazo):** añade `+ 0.11 × (L - 150)^1.70`, acotado con tope seguro anti-desbordamiento de interfaz (`<= 2.5e6` HP base) para mantener cifras siempre legibles en móvil.

2. **Sumideros sanos de moneda (*Sinks*) para evitar inflación:**
   - **Árbol de Maestría del Santuario (`PortraitMatch.Mastery.cs`):** 6 talentos permanentes (niveles `0 → 25` cada uno) con curva polinómica $\text{Costo}(L) = \text{Base} \cdot (L+1)^{1.85}$ (y Esencias a partir del nivel 10) que drenan el exceso de oro acumulado en capítulos altos:
     1. *Fuerza del Manantial* (+4% daño global / nv)
     2. *Cadencia de Bambú* (+2.5% velocidad de ataque global / nv)
     3. *Flujo Arcano* (+3 maná inicial por partida / nv)
     4. *Fortuna Dorada* (+6% oro de recompensas / nv)
     5. *Cristal Sagrado* (+1 vida máxima del cristal cada 5 niveles)
     6. *Maestría de Fusión* (+3% probabilidad de golpe crítico en rango 2+ / nv)
   - **4 Reliquias del Santuario (Progresión Horizontal ligada a Estrellas del Mapa de Campaña):**
     - *Amuleto de Yuzu* (`12★`): +15% generación de maná en batalla.
     - *Lente de Escarcha* (`30★`): +20% duración de ralentización y aturdimiento.
     - *Tambor de Guerra Novvin* (`60★`): +14% velocidad de ataque durante oleadas de jefe.
     - *Corona del Guardián* (`100★`): +22% daño contra jefes y +15% presión contra rivales de Liga.

3. **Bucle Completo de Retención (D1 → D7 → D30 → D90+):**
   - **Corto plazo (Diario):** Regalo diario en Casa, Misión diaria de fusiones, Cofre offline de 8 h, 3 Esencias diarias de Liga, Taller Frutal, Tómbola y Rescate de Luciérnagas.
   - **Medio plazo (Semanal):** Expedición semanal (reinicio lunes 00:00 UTC) y Ruta de 7 días de guardianes (4 días activos).
   - **Largo plazo (Mensual / Trimestral):** Pase del Santuario (10 niveles), Escalera de Liga (Bronce → Leyenda Novvin), Skins desbloqueables, Evoluciones de 4 Etapas por combatiente, 25 especies adoptables/desbloqueables, 6 Talentos de Maestría (150 niveles totales) y 40 Regiones / 320 niveles con calificación de 1–3★.

---

## 2. Siguiente Acuerdo de Arte Cuadro por Cuadro para Codex

| Prioridad | Ruta `Resources/CapyStory/...` | Especificación (4 fotogramas estrictos, fondo transparente) |
|---|---|---|
| 1 | `Evolutions/capi_alchemist_evo2..4.png` | Evoluciones del Alquimista (bata de hierbas → birrete arcano → Supercapibara Sabio con frascos luminosos). |
| 2 | `Evolutions/capi_lightning_evo2..4.png` | Evoluciones del Caballero Rayo (capa eléctrica → yelmo tormenta → Paladín del Rayo Ascendido). |
| 3 | `Evolutions/capi_wind_totem_evo2..4.png` | Evoluciones del Bardo (capa de brisa → corona floral → Sinfonía Viva). |
| 4 | `Lodge/Relic0.png` .. `Relic3.png` | 4 reliquias ilustradas aisladas (Amuleto Yuzu, Lente Escarcha, Tambor Novvin, Corona del Guardián) — `PortraitMatch.Mastery.cs` ya las auto-carga si existen. |
