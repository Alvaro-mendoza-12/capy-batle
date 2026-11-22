# CAPY-BATTLE — Game Design Document (Fase 7)

## 1. Visión y Propuesta de Valor
**CAPY-BATTLE** es un juego móvil vertical de **Merge Tower Defense táctico** ambientado en un santuario termal de capibaras y fauna elemental, complementado por un refugio vivo interactivo y un **Huerto de juegos** con 8 minijuegos de géneros complementarios (plataformas, arcade de carriles, sigilo, acción-supervivencia, puzle y memoria).

---

## 2. Los Tres Bucles Conectados

### 2.1. Bucle de Partida (Micro-Loop: 2 a 5 minutos)
1. **Preparación:** el jugador revisa su equipo de 5 defensores (o la ruta de campaña / desafío) y entra con un toque.
2. **Inicio:** recibe maná inicial (bonificado por armas/maestría) y coloca sus primeros defensores con el botón protagonista **Invocar**.
3. **Combate y Decisiones en Vivo:**
   - **Invocar** unidades aleatorias de su alineación activa.
   - **Arrastrar** para **reubicar** en una casilla libre, **intercambiar** posiciones (ej. acercar aliados al aura `+20%` del Bardo) o **fusionar** dos unidades idénticas del mismo rango (`R1 → R6`) para disparar daño y efectos.
   - Activar **Pulso Termal** en momentos de presión o para interrumpir el ataque especial telegrafiado de un jefe.
   - Aprovechar afinidades elementales y sinergias (Bardo acelerando vecinos + atacando; Alquimista generando maná + lanzando orbes; Hielo ralentizando para el AoE de Piromante/Gólem).
4. **Recompensas y Cierre:** victoria/derrota con desglose de oro, estrellas (1–3 según vidas del cristal), experiencia de guardián y desbloqueo de nuevas etapas/unidades.

### 2.2. Bucle de Progresión (Meso-Loop: sesiones diarias)
- **Oro + Fragmentos → Subir nivel de unidad** (`PlayerProgression.TotalPowerMultiplier`) → más daño real en combate.
- **Frutas (Huerto, Cosecha, Sigilo, Saltos) → Entrenamiento en ficha de mascota** (`Ataque / Defensa / Vida`) → mejora real de DPS, aura, maná y aguante contra contraataques enemigos.
- **Esencias + Nivel → Evolución II–IV** → nuevos sprites animados, velocidad adicional (`+8 %` por etapa desde Evo II), alcance extra (`+0.45` en Evo III+) y desbloqueo de avatares exclusivos en la Galería.
- **Gemas (misiones/logros/recarga) → Santuario (Gacha con piedad garantizada a 30 tiros) o Vestidor (Skins y Armas con bonificaciones reales de combate)**.

### 2.3. Bucle de Largo Plazo (Macro-Loop: semanas)
- **4 Regiones temáticas** (`Aguas de Junco`, `Valle nevado`, `Selva del manantial`, `Cañón solar`) escalables hasta etapas veteranas y míticas.
- **25 unidades coleccionables** con desbloqueos variados (campaña, Horda, Asalto de jefes, Liga, recetas del Huerto, Memoria, fusión rango 5).
- **14 modos de batalla** + **8 minijuegos en el Huerto** (incluyendo **Sigilo en la Mansión** e **Incursión Vikinga** con mecánicas completamente distintas) + **Refugio personalizable** (3 paisajes + Casa de las termas + perfil compartible + vínculo opcional NOVVIN).

---

## 3. Mapa de Interconexión de Sistemas

| Sistema origen | Recurso / Evento | Sistema destino | Efecto verificable en juego |
| --- | --- | --- | --- |
| Campaña / Desafíos | Oro, Estrellas, EXP, Trofeos | Equipo, Perfil, Desbloqueos | Sube nivel de guardián, desbloquea unidades y abre nuevas etapas |
| Huerto (8 minijuegos) | Oro, Frutas, Fragmentos, EXP | Ficha de mascota, Equipo | Entrena Ataque/Defensa/Vida y suma fragmentos de Caballero Rayo / Arquero |
| Vestidor (Skins y Armas) | Equipar Skin / Arma | Combate + Lobby + Casa | Cambia visual del protagonista y aplica multiplicadores reales en `PortraitMatch.Mastery.cs` |
| Evolución (II–IV) | Nivel + Esencias | Combate + Galería de Avatares | Aumenta daño/cadencia/alcance y desbloquea formas animadas de avatar |
| Google Play / Tienda | Gemas / Paquetes únicos | Economía + Vestidor + Santuario | Persiste antes de consumir (`deliveredPlayReceipts`), soporta reembolsos y sincroniza con NOVVIN |
| NOVVIN SSO (opcional) | Tokens `cba_`/`cbr_` aislados | Perfil + Compras servidor | Respalda vínculo de cuenta, foto solo lectura y ledger verificado de compras |
