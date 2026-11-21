# 04. Pruebas Anti-Producción: Capacidad, Estrés y Punto de Quiebre

## Objetivo
Determinar hasta cuántos usuarios concurrentes y qué volumen de eventos soporta el sistema sin degradación inaceptable ni caída, así como validar la estabilidad del cliente Unity en escenarios extremos.

## Pruebas de Backend / Concurrencia (`load_testing/`)
1. **Escalonamiento progresivo de usuarios virtuales (VUs):**
   - Etapas: `100 -> 500 -> 1,500 -> 3,000 -> 5,000` VUs simulando login/sync, fin de partida (reclamo de Oro/Fragmentos) y tiradas Gacha.
2. **Umbrales objetivo y detección de punto de quiebre:**
   - Latencia `p95 < 350 ms` y `p99 < 750 ms`.
   - Tasa de error (`HTTP >= 500` o *timeout*) `< 1.0%` en operación normal.
   - El **punto de quiebre** se identifica cuando la tasa de error supera `2%–5%` o la latencia `p95` excede `1,000 ms` de forma sostenida.
3. **Prueba de caída y recuperación (Chaos / Spike):**
   - Aplicar ráfaga abrupta y reiniciar/saturar temporalmente un nodo del servicio; verificar recuperación automática y cero duplicación de recompensas/compras.

## Pruebas de Estrés en Cliente Unity (`PlayMode` + Profiler)
- Spawnear `250–300` enemigos simultáneos con `12` unidades disparando/rebotando/aturdiendo durante `10` minutos.
- Verificar ausencia de fugas de memoria tras `50` ciclos completos de `StartMatch -> EndMatch -> Restart`.
- Verificar `GC.Alloc` bajo en bucles `Update` mediante *Object Pooling*.
