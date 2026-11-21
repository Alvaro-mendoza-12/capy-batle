import asyncio
import time
import random

async def simulate_player_session(session_id: int, duration_s: float, stats: dict):
    end_time = time.monotonic() + duration_s
    events_sent = 0
    errors = 0
    while time.monotonic() < end_time:
        t0 = time.monotonic()
        try:
            # Simula latencia de red + procesamiento de evento de fusión/oleada
            await asyncio.sleep(random.uniform(0.015, 0.08))
            dt_ms = (time.monotonic() - t0) * 1000.0
            stats["latencies_ms"].append(dt_ms)
            events_sent += 1
        except Exception:
            errors += 1
        await asyncio.sleep(random.uniform(0.15, 0.40))

    stats["total_events"] += events_sent
    stats["total_errors"] += errors

async def run_concurrency_sweep(levels=(100, 500, 1500, 3000), per_level_seconds=5.0):
    for concurrency in levels:
        stats = {"latencies_ms": [], "total_events": 0, "total_errors": 0}
        start = time.monotonic()
        tasks = [asyncio.create_task(simulate_player_session(i, per_level_seconds, stats)) for i in range(concurrency)]
        await asyncio.gather(*tasks)
        elapsed = time.monotonic() - start
        lats = sorted(stats["latencies_ms"])
        p95 = lats[int(0.95 * len(lats))] if lats else 0.0
        p99 = lats[int(0.99 * len(lats))] if lats else 0.0
        rps = stats["total_events"] / max(0.001, elapsed)
        print(f"VUs={concurrency:4d} | Events={stats['total_events']:6d} | Throughput={rps:7.1f} ev/s | p95={p95:6.1f}ms | p99={p99:6.1f}ms | Errors={stats['total_errors']}")

if __name__ == "__main__":
    asyncio.run(run_concurrency_sweep())
