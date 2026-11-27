"""Sample presented Unity frames on a connected device with SurfaceFlinger."""
import argparse
import csv
import json
import math
import re
import subprocess
import time
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="Output prefix for JSON and CSV")
    parser.add_argument("--package", default="com.novvin.capybattle")
    parser.add_argument("--serial", required=True)
    parser.add_argument("--port", default="5037")
    parser.add_argument("--seconds", type=int, default=20)
    args = parser.parse_args()
    if not re.fullmatch(r"[a-z][a-z0-9_.]+", args.package) or args.seconds < 3:
        parser.error("Supply an Android package and an interval of at least three seconds.")

    def shell(*command):
        return subprocess.check_output(
            ["adb", "-P", args.port, "-s", args.serial, "shell", *command],
            encoding="utf-8", errors="replace", timeout=20,
        )

    def check_foreground():
        visible = shell("dumpsys", "activity", "activities")
        if not re.search(r"(?:topResumedActivity|mResumedActivity)[^\n]*\s" + re.escape(args.package) + "/", visible):
            raise SystemExit("The requested game is not in the foreground.")

    check_foreground()
    layer_pattern = r"SurfaceView\[" + re.escape(args.package) + r"/[\w.]+\]\(BLAST\)#\d+"
    layer = next((l.strip() for l in shell("dumpsys", "SurfaceFlinger", "--list").splitlines()
                  if re.fullmatch(layer_pattern, l.strip())), None)
    if not layer:
        raise SystemExit("Android did not expose a Unity presentation layer.")

    def present_times():
        reply = shell(f"dumpsys SurfaceFlinger --latency '{layer}'")
        samples = re.findall(r"^\s*\d+[ \t]+(\d+)[ \t]+\d+\s*$", reply, re.MULTILINE)
        return {int(v) for v in samples if 0 < int(v) < 2**63 - 1}

    cutoff = max(present_times(), default=0)
    stamps = set()
    begin = time.monotonic()
    while time.monotonic() - begin < args.seconds:
        time.sleep(.7)
        stamps.update(t for t in present_times() if t > cutoff)
    check_foreground()
    ordered = sorted(stamps)
    if len(ordered) < 3:
        raise SystemExit("No usable presentation history.")
    ms = [(b - a) / 1e6 for a, b in zip(ordered, ordered[1:])]
    sorted_ms = sorted(ms)

    def match(expr, value):
        found = re.search(expr, value)
        return found.group(1) if found else None

    mem = shell("dumpsys", "meminfo", args.package)
    battery = shell("dumpsys", "battery")
    summary = {
        "package": args.package, "model": shell("getprop", "ro.product.model").strip(),
        "api": shell("getprop", "ro.build.version.sdk").strip(), "intervals": len(ms),
        "measured_seconds": round(sum(ms) / 1000, 2),
        "fps_presented": round(1000 * len(ms) / sum(ms), 2),
        "median_ms": round(sorted_ms[(len(ms) - 1) // 2], 2),
        "p95_ms": round(sorted_ms[math.ceil(.95 * len(ms)) - 1], 2),
        "over_50ms": sum(1 for delay in ms if delay > 50),
        "pss_kib": match(r"TOTAL PSS:\s*(\d+)", mem),
        "battery_tenths_c": match(r"temperature:\s*(\d+)", battery),
        "usb_powered": match(r"USB powered:\s*(\w+)", battery),
        "thermal_status": match(r"Thermal Status:\s*(\d+)", shell("dumpsys", "thermalservice")),
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.with_suffix(".json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf-8")
    with args.output.with_suffix(".csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(["elapsed_ms", "frame_interval_ms"])
        writer.writerows((round((t - ordered[0]) / 1e6, 3), round(delay, 3)) for t, delay in zip(ordered[1:], ms))
    print(json.dumps(summary))


if __name__ == "__main__":
    main()
