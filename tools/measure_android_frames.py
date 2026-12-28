"""Measure the foreground Capy Battle activity, including Alisios, using SurfaceFlinger."""
import argparse
import csv
import json
import math
import os
import re
import shutil
import sys
import subprocess
import time
from pathlib import Path


def adb_binary():
    executable = "adb.exe" if sys.platform == "win32" else "adb"
    roots = [os.environ.get("ANDROID_HOME"), os.environ.get("ANDROID_SDK_ROOT")]
    if sys.platform == "win32" and os.environ.get("LOCALAPPDATA"):
        roots.append(Path(os.environ["LOCALAPPDATA"]) / "Android" / "Sdk")
    for root in filter(None, roots):
        binary = Path(root) / "platform-tools" / executable
        if binary.is_file():
            return str(binary)
    found = shutil.which(executable)
    if not found:
        raise SystemExit("Android SDK Platform Tools could not be located.")
    return found


def local_server_ports():
    """Reuse a running Windows adb server before starting a new one."""
    default = os.environ.get("ANDROID_ADB_SERVER_PORT", "5037")
    if not default.isdecimal() or not 0 < int(default) < 65536:
        default = "5037"
    if sys.platform == "win32":
        query = ("Get-CimInstance Win32_Process -Filter \"Name='adb.exe'\" | "
                 "ForEach-Object { if ($_.CommandLine -match '-L\\s+tcp:(?:localhost:|127\\.0\\.0\\.1:)?(\\d+)\\s+fork-server') { $Matches[1] } }")
        try:
            result = subprocess.run(["powershell.exe", "-NoProfile", "-Command", query],
                                    capture_output=True, text=True, timeout=15)
            ports = {p for p in result.stdout.splitlines() if p.isdecimal() and 0 < int(p) < 65536}
            if ports:
                return sorted(ports, key=lambda p: (p != default, int(p)))
        except (OSError, subprocess.TimeoutExpired):
            pass
    return [default]


def device_port(serial, override=None, adb=None):
    adb = adb or adb_binary()
    ports = (override,) if override else local_server_ports()
    for port in ports:
        try:
            devices = subprocess.run([adb, "-P", port, "devices"], capture_output=True, text=True, timeout=15)
        except subprocess.TimeoutExpired:
            continue
        if devices.returncode == 0 and any(row.split() == [serial, "device"] for row in devices.stdout.splitlines()):
            return port
    raise SystemExit("The requested device is not connected to a local adb server.")


def require_game_foreground(shell, package):
    if "mWakefulness=Awake" not in shell("dumpsys", "power"):
        raise SystemExit("The device screen is asleep.")
    component = r"\s" + re.escape(package) + r"/([\w.$]+)"
    focus = shell("dumpsys", "window", "displays")
    current = re.search(r"mCurrentFocus=[^\n]*" + component, focus)
    if current:
        return current.group(1)
    if re.search(r"mCurrentFocus=Window\{", focus):
        raise SystemExit("Another window has focus on the device.")
    # Some Android versions only expose the resumed activity. Require the
    # keyguard to be down as that activity can also be resumed behind it.
    policy = shell("dumpsys", "window", "policy")
    visible = shell("dumpsys", "activity", "activities")
    activity = re.search(r"(?:topResumedActivity|mResumedActivity|ResumedActivity)[^\n]*" + component, visible)
    if not activity or re.search(r"^\s*showing=true\b", policy, re.MULTILINE):
        raise SystemExit("The requested game is not in the foreground.")
    return activity.group(1)


def unity_layer_name(listing, package, activity=None):
    pattern = re.compile(r"(?:[0-9a-fA-F]+ )?SurfaceView\[" + re.escape(package) + r"/([\w.$]+)\]\(BLAST\)#\d+")
    def canonical(component):
        return package + component if component.startswith(".") else component
    found = []
    for line in listing.splitlines():
        name = line.strip()
        # Android 16 wraps the actual layer name and its surface ID in debug metadata.
        if name.startswith("RequestedLayerState{") and name.endswith("}"):
            name = name[len("RequestedLayerState{"):-1].split(" parentId=", 1)[0]
        match = pattern.fullmatch(name)
        if match and (not activity or canonical(match.group(1)) == canonical(activity)):
            found.append(name)
    return found[0] if len(found)==1 else None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="Output prefix for JSON and CSV")
    parser.add_argument("--package", default="com.novvin.capybattle")
    parser.add_argument("--serial", required=True)
    parser.add_argument("--port", help="ADB server port (default: locate the attached device)")
    parser.add_argument("--seconds", type=int, default=20)
    args = parser.parse_args()
    if not re.fullmatch(r"[a-z][a-z0-9_.]+", args.package) or args.seconds < 3:
        parser.error("Supply an Android package and an interval of at least three seconds.")

    adb = adb_binary()
    port = device_port(args.serial, args.port, adb)

    def shell(*command):
        return subprocess.check_output(
            [adb, "-P", port, "-s", args.serial, "shell", *command],
            encoding="utf-8", errors="replace", timeout=20,
        )

    activity = require_game_foreground(shell, args.package)
    layer = unity_layer_name(shell("dumpsys", "SurfaceFlinger", "--list"), args.package, activity)
    if not layer:
        raise SystemExit("No unique visible game surface. Retry after the transition.")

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
    if require_game_foreground(shell, args.package) != activity or layer != unity_layer_name(
            shell("dumpsys", "SurfaceFlinger", "--list"), args.package, activity):
        raise SystemExit("The active game surface changed. Measure the deck and Alisios separately.")
    ordered = sorted(stamps)
    if len(ordered) < 3:
        raise SystemExit("No usable presentation history.")
    ms = [(b - a) / 1e6 for a, b in zip(ordered, ordered[1:])]
    sorted_ms = sorted(ms)

    def match(expr, value):
        found = re.search(expr, value)
        return found.group(1) if found else None

    process = args.package + (":alisios" if activity.endswith(".CapyAlisiosActivity") else "")
    mem = shell("dumpsys", "meminfo", process)
    battery = shell("dumpsys", "battery")
    summary = {
        "activity": activity, "process": process, "surface": layer,
        "adb_port": int(port), "package": args.package, "model": shell("getprop", "ro.product.model").strip(),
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
