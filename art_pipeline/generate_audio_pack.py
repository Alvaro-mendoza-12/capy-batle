"""Procedural studio-grade WAV audio synthesizer for Capy Merge Defense.

Generates warm, musical, original royalty-free WAV files (BGM loops, ambient
nature soundscapes, and event-specific SFX) using only stdlib + numpy.
"""
import math
import os
import wave
import numpy as np

SR = 22050
OUT_DIR = r"E:\CapyMergeDefense_Project\unity_project\Assets\_Project\Resources\CapyAudio"


def save_wav(name, samples, peak=0.84):
    os.makedirs(OUT_DIR, exist_ok=True)
    arr = np.asarray(samples, dtype=np.float64)
    m = np.max(np.abs(arr)) + 1e-9
    arr = np.clip(arr * (peak / m) if m > peak else arr, -0.98, 0.98)
    pcm = (arr * 32767.0).astype(np.int16)
    path = os.path.join(OUT_DIR, name + ".wav")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return path


def smooth_loop(arr, fade_s=0.12):
    n = min(int(fade_s * SR), len(arr) // 6)
    if n <= 1:
        return arr
    ramp = np.linspace(0.0, 1.0, n)
    out = arr.copy()
    out[:n] = arr[:n] * ramp + arr[-n:] * (1.0 - ramp)
    return out[:-n]


def lowpass(x, cutoff_hz):
    rc = 1.0 / (2.0 * math.pi * cutoff_hz)
    dt = 1.0 / SR
    alpha = dt / (rc + dt)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc += alpha * (x[i] - acc)
        y[i] = acc
    return y


def bandpass(x, lo_hz, hi_hz):
    return lowpass(x, hi_hz) - lowpass(x, lo_hz)


def note_hz(midi):
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def marimba_note(freq, dur, vol=0.5):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.minimum(1.0, t / 0.005) * np.exp(-t * 6.5)
    sig = (np.sin(2 * math.pi * freq * t)
           + 0.28 * np.sin(2 * math.pi * freq * 3.98 * t) * np.exp(-t * 16.0)
           + 0.12 * np.sin(2 * math.pi * freq * 2.0 * t) * np.exp(-t * 9.0))
    return sig * env * vol


def pluck_note(freq, dur, vol=0.45):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * 5.2)
    sig = (np.sin(2 * math.pi * freq * t)
           + 0.42 * np.sin(2 * math.pi * freq * 2.0 * t) * np.exp(-t * 8.0)
           + 0.20 * np.sin(2 * math.pi * freq * 3.0 * t) * np.exp(-t * 14.0))
    return sig * env * vol


def pad_chord(midis, dur, vol=0.22):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.sin(math.pi * np.clip(t / dur, 0, 1)) ** 0.7
    sig = np.zeros(n)
    for m in midis:
        f = note_hz(m)
        sig += np.sin(2 * math.pi * f * t) + 0.18 * np.sin(2 * math.pi * f * 2.002 * t)
    return (sig / max(1, len(midis))) * env * vol


def add_at(buf, clip, start_s):
    i = int(start_s * SR)
    if i >= len(buf):
        return
    end = min(len(buf), i + len(clip))
    buf[i:end] += clip[:end - i]


def build_bgm_refuge():
    # Cozy pentatonic F-major sanctuary theme (marimba + warm pad + soft koto), 16s loop
    beat = 0.50
    total = 32 * beat + 0.20
    buf = np.zeros(int(total * SR))
    chords = [
        (0, [53, 57, 60, 65]), (8, [55, 60, 62, 67]),
        (16, [57, 60, 64, 69]), (24, [58, 62, 65, 70]),
    ]
    for b, ch in chords:
        add_at(buf, pad_chord(ch, 8 * beat, 0.24), b * beat)
        add_at(buf, marimba_note(note_hz(ch[0] - 12), 1.4, 0.26), b * beat)
        add_at(buf, marimba_note(note_hz(ch[2] - 12), 1.1, 0.18), (b + 4) * beat)
    melody = [
        (0, 72), (1.5, 74), (2, 77), (3.5, 74), (4, 72), (6, 69),
        (8, 72), (9.5, 74), (10, 79), (12, 77), (14, 74),
        (16, 76), (17.5, 79), (18, 81), (20, 79), (21.5, 76), (22, 74),
        (24, 77), (25.5, 74), (26, 72), (28, 74), (30, 72),
    ]
    for b, m in melody:
        add_at(buf, marimba_note(note_hz(m), 0.72, 0.36), b * beat)
    arp = [65, 69, 72, 74, 72, 69, 67, 72]
    for i in range(32):
        add_at(buf, pluck_note(note_hz(arp[i % len(arp)]), 0.34, 0.13), (i + 0.5) * beat)
    save_wav("bgm_refuge", smooth_loop(buf, 0.20), peak=0.68)


def build_bgm_battle():
    # Upbeat adventurous tactical defense theme, 12.8s loop
    beat = 0.40
    total = 32 * beat + 0.16
    buf = np.zeros(int(total * SR))
    rng = np.random.default_rng(77)
    bass_line = [45, 45, 52, 48, 43, 43, 50, 47, 41, 41, 48, 45, 43, 47, 50, 52]
    for i, m in enumerate(bass_line):
        add_at(buf, pluck_note(note_hz(m), 0.36, 0.34), i * 2 * beat)
        # Light wooden percussion kick/shaker
        t_k = np.arange(int(0.09 * SR)) / SR
        kick = np.sin(2 * math.pi * (120 * np.exp(-t_k * 26) + 48) * t_k) * np.exp(-t_k * 22) * 0.32
        add_at(buf, kick, i * 2 * beat)
        sh = bandpass(rng.standard_normal(int(0.045 * SR)), 3200, 7500) * np.exp(-np.linspace(0, 8, int(0.045 * SR))) * 0.18
        add_at(buf, sh, (i * 2 + 1) * beat)
    lead = [
        (0, 69), (1, 72), (2, 76), (3.5, 74), (4, 72), (5, 74), (6, 76),
        (8, 79), (9, 76), (10, 74), (12, 72), (14, 71),
        (16, 69), (17, 72), (18, 77), (19.5, 76), (20, 74), (22, 72),
        (24, 74), (25, 76), (26, 79), (28, 81), (30, 76),
    ]
    for b, m in lead:
        add_at(buf, pluck_note(note_hz(m), 0.42, 0.35), b * beat)
    save_wav("bgm_battle", smooth_loop(buf, 0.16), peak=0.70)


def build_bgm_boss():
    # Dramatic rhythmic boss loop, 9.6s
    beat = 0.30
    total = 32 * beat + 0.15
    buf = np.zeros(int(total * SR))
    rng = np.random.default_rng(109)
    ostinato = [45, 45, 48, 45, 51, 45, 48, 47]
    for i in range(32):
        f = note_hz(ostinato[i % 8])
        add_at(buf, pluck_note(f, 0.25, 0.40), i * beat)
        if i % 2 == 0:
            t_k = np.arange(int(0.11 * SR)) / SR
            kick = np.sin(2 * math.pi * (140 * np.exp(-t_k * 28) + 42) * t_k) * np.exp(-t_k * 18) * 0.45
            add_at(buf, kick, i * beat)
        if i % 4 == 2:
            sn = bandpass(rng.standard_normal(int(0.08 * SR)), 1100, 4800) * np.exp(-np.linspace(0, 9, int(0.08 * SR))) * 0.32
            add_at(buf, sn, i * beat)
    brass = [(0, 69), (4, 72), (8, 75), (12, 74), (16, 76), (20, 75), (24, 72), (28, 71)]
    for b, m in brass:
        add_at(buf, pad_chord([m, m + 7], 3.8 * beat, 0.26), b * beat)
    save_wav("bgm_boss", smooth_loop(buf, 0.15), peak=0.72)


def build_ambiences():
    rng = np.random.default_rng(42)
    # 1. Forest stream + soft wind + distant birds (10s seamless)
    dur = 10.2
    n = int(dur * SR)
    t = np.arange(n) / SR
    noise = rng.standard_normal(n)
    water = bandpass(noise, 450, 2400) * (0.18 + 0.05 * np.sin(2 * math.pi * 0.35 * t))
    wind = lowpass(rng.standard_normal(n), 320) * (0.14 + 0.08 * np.sin(2 * math.pi * 0.20 * t))
    buf = water + wind
    for start, f0, f1 in [(1.4, 2400, 3400), (1.62, 2600, 3100), (5.1, 2900, 2200), (7.8, 2500, 3550), (8.02, 2750, 3300)]:
        tb = np.arange(int(0.14 * SR)) / SR
        freq = np.linspace(f0, f1, len(tb))
        bird = np.sin(2 * math.pi * np.cumsum(freq) / SR) * np.sin(math.pi * tb / 0.14) ** 1.4 * 0.12
        add_at(buf, bird, start)
    save_wav("amb_forest_stream", smooth_loop(buf, 0.25), peak=0.45)

    # 2. Marsh thermal water + gentle bubbles + crickets (8s seamless)
    dur2 = 8.2
    n2 = int(dur2 * SR)
    t2 = np.arange(n2) / SR
    water2 = bandpass(rng.standard_normal(n2), 320, 1600) * 0.15
    cricket = np.sin(2 * math.pi * 4100 * t2) * (0.5 + 0.5 * np.sin(2 * math.pi * 18 * t2)) * (np.sin(2 * math.pi * 0.5 * t2) > 0.35) * 0.035
    buf2 = water2 + cricket
    for b_start in [0.9, 2.3, 3.8, 5.4, 6.9]:
        tb = np.arange(int(0.08 * SR)) / SR
        bf = np.linspace(380, 920, len(tb))
        bub = np.sin(2 * math.pi * np.cumsum(bf) / SR) * np.sin(math.pi * tb / 0.08) * 0.14
        add_at(buf2, bub, b_start)
    save_wav("amb_marsh", smooth_loop(buf2, 0.22), peak=0.42)


def build_sfx():
    rng = np.random.default_rng(1234)

    # UI click (warm wood tap)
    t = np.arange(int(0.065 * SR)) / SR
    save_wav("sfx_btn_click", np.sin(2 * math.pi * np.linspace(640, 420, len(t)) * t) * np.exp(-t * 55) * 0.7)

    # UI back
    t = np.arange(int(0.08 * SR)) / SR
    save_wav("sfx_btn_back", np.sin(2 * math.pi * np.linspace(460, 290, len(t)) * t) * np.exp(-t * 42) * 0.65)

    # Card select (crisp flick + soft chime)
    t = np.arange(int(0.09 * SR)) / SR
    flick = bandpass(rng.standard_normal(len(t)), 1400, 5200) * np.exp(-t * 50) * 0.5
    save_wav("sfx_card_select", flick + marimba_note(note_hz(76), 0.09, 0.45))

    # Card deploy (warm pop + wooden thud)
    t = np.arange(int(0.16 * SR)) / SR
    thud = np.sin(2 * math.pi * (180 * np.exp(-t * 22) + 75) * t) * np.exp(-t * 20) * 0.65
    save_wav("sfx_card_deploy", thud + marimba_note(note_hz(72), 0.16, 0.45))

    # Summon (magical aqua shimmer)
    buf = np.zeros(int(0.36 * SR))
    for i, m in enumerate([67, 72, 76, 79]):
        add_at(buf, marimba_note(note_hz(m), 0.22, 0.42), i * 0.045)
    save_wav("sfx_summon", buf)

    # Merge (satisfying rising harmonic fanfare + sparkle)
    buf = np.zeros(int(0.55 * SR))
    for i, m in enumerate([65, 69, 72, 77, 81]):
        add_at(buf, marimba_note(note_hz(m), 0.30, 0.46), i * 0.055)
    save_wav("sfx_merge", buf)

    # Upgrade
    buf = np.zeros(int(0.42 * SR))
    for i, m in enumerate([72, 76, 79, 84]):
        add_at(buf, pluck_note(note_hz(m), 0.25, 0.45), i * 0.05)
    save_wav("sfx_upgrade", buf)

    # Bow shoot (string twang + crisp arrow whoosh)
    t = np.arange(int(0.16 * SR)) / SR
    twang = np.sin(2 * math.pi * (280 + 90 * np.exp(-t * 35)) * t) * np.exp(-t * 28) * 0.48
    whoosh = bandpass(rng.standard_normal(len(t)), 1600, 6400) * np.sin(math.pi * t / 0.16) * np.exp(-t * 14) * 0.55
    save_wav("sfx_bow_shoot", twang + whoosh)

    # Fire cast (warm flame whoosh + ember crackle)
    t = np.arange(int(0.24 * SR)) / SR
    flame = bandpass(rng.standard_normal(len(t)), 350, 2200) * np.sin(math.pi * t / 0.24) * 0.72
    boom = np.sin(2 * math.pi * np.linspace(150, 62, len(t)) * t) * np.exp(-t * 14) * 0.45
    save_wav("sfx_fire_cast", flame + boom)

    # Frost cast (crystalline ice chime)
    buf = np.zeros(int(0.24 * SR))
    add_at(buf, marimba_note(note_hz(88), 0.20, 0.45), 0.0)
    add_at(buf, marimba_note(note_hz(93), 0.18, 0.40), 0.035)
    save_wav("sfx_frost_cast", buf)

    # Lightning zap
    t = np.arange(int(0.20 * SR)) / SR
    zap = bandpass(rng.standard_normal(len(t)), 1800, 7800) * (0.5 + 0.5 * np.sin(2 * math.pi * 65 * t)) * np.exp(-t * 14) * 0.85
    save_wav("sfx_lightning", zap)

    # Earth slam
    t = np.arange(int(0.32 * SR)) / SR
    slam = np.sin(2 * math.pi * (115 * np.exp(-t * 16) + 36) * t) * np.exp(-t * 10) * 0.9
    rumble = lowpass(rng.standard_normal(len(t)), 280) * np.exp(-t * 9) * 0.65
    save_wav("sfx_earth_slam", slam + rumble)

    # Solar strike (radiant bell slash)
    buf = np.zeros(int(0.30 * SR))
    add_at(buf, marimba_note(note_hz(84), 0.28, 0.50), 0.0)
    add_at(buf, marimba_note(note_hz(91), 0.26, 0.45), 0.025)
    save_wav("sfx_solar_strike", buf)

    # Enemy hit & die
    t = np.arange(int(0.07 * SR)) / SR
    save_wav("sfx_enemy_hit", np.sin(2 * math.pi * np.linspace(260, 120, len(t)) * t) * np.exp(-t * 45) * 0.6)
    t = np.arange(int(0.18 * SR)) / SR
    save_wav("sfx_enemy_die", np.sin(2 * math.pi * np.linspace(420, 140, len(t)) * t) * np.exp(-t * 18) * 0.6 +
             bandpass(rng.standard_normal(len(t)), 900, 3200) * np.exp(-t * 25) * 0.35)

    # Boss roar
    t = np.arange(int(0.75 * SR)) / SR
    roar = (np.sin(2 * math.pi * np.linspace(135, 68, len(t)) * t)
            + 0.45 * np.sin(2 * math.pi * np.linspace(202, 102, len(t)) * t)
            + bandpass(rng.standard_normal(len(t)), 220, 1200) * 0.55) * np.sin(math.pi * t / 0.75) ** 0.6
    save_wav("sfx_boss_roar", roar)

    # Thermal pulse (deep wave + aqua splash)
    t = np.arange(int(0.45 * SR)) / SR
    wave_s = np.sin(2 * math.pi * np.linspace(190, 540, len(t)) * t) * np.exp(-t * 6.5) * 0.55
    splash = bandpass(rng.standard_normal(len(t)), 600, 3800) * np.sin(math.pi * t / 0.45) * np.exp(-t * 4.0) * 0.6
    save_wav("sfx_pulse", wave_s + splash)

    # Crystal hit
    t = np.arange(int(0.28 * SR)) / SR
    save_wav("sfx_crystal_hit", np.sin(2 * math.pi * np.linspace(220, 95, len(t)) * t) * np.exp(-t * 11) * 0.8 +
             marimba_note(note_hz(55), 0.28, 0.45))

    # Chest open / reward
    buf = np.zeros(int(0.65 * SR))
    for i, m in enumerate([69, 73, 76, 81, 85]):
        add_at(buf, marimba_note(note_hz(m), 0.35, 0.48), i * 0.07)
    save_wav("sfx_chest_open", buf)

    # Victory fanfare
    buf = np.zeros(int(1.25 * SR))
    for b, m in [(0.0, 65), (0.14, 69), (0.28, 72), (0.44, 77), (0.62, 76), (0.76, 77)]:
        add_at(buf, marimba_note(note_hz(m), 0.45, 0.52), b)
    add_at(buf, pad_chord([65, 69, 72, 77], 0.80, 0.32), 0.42)
    save_wav("sfx_victory", buf)

    # Defeat chord
    buf = np.zeros(int(0.95 * SR))
    for b, m in [(0.0, 65), (0.20, 63), (0.40, 60), (0.60, 56)]:
        add_at(buf, pluck_note(note_hz(m), 0.42, 0.46), b)
    save_wav("sfx_defeat", buf)

    # Novvin brand intro chord (clean futuristic-cozy shimmer)
    buf = np.zeros(int(1.15 * SR))
    add_at(buf, pad_chord([60, 67, 71, 74, 79], 1.10, 0.35), 0.0)
    for i, m in enumerate([72, 76, 79, 86]):
        add_at(buf, marimba_note(note_hz(m), 0.45, 0.38), 0.08 + i * 0.09)
    save_wav("sfx_novvin_jingle", buf)

    # Cute capybara lobby chirp/happy squeak
    t = np.arange(int(0.18 * SR)) / SR
    f = 680 + 320 * np.sin(math.pi * t / 0.18)
    save_wav("sfx_capy_happy", np.sin(2 * math.pi * np.cumsum(f) / SR) * np.sin(math.pi * t / 0.18) * 0.55)


def bell_note(freq, dur, vol=0.38):
    n = int(dur * SR)
    t = np.arange(n) / SR
    env = np.minimum(1.0, t / 0.004) * np.exp(-t * 4.2)
    sig = (np.sin(2 * math.pi * freq * t)
           + 0.32 * np.sin(2 * math.pi * freq * 2.756 * t) * np.exp(-t * 8.5)
           + 0.15 * np.sin(2 * math.pi * freq * 5.404 * t) * np.exp(-t * 14.0))
    return sig * env * vol


def build_v12_expansion_audio():
    """Original BGM, ambient soundscapes & SFX for Casa de las termas, Red Panda,
    Memory minigame, Valle nevado (Winter), Desierto (Desert) & Selva (Jungle)."""
    rng = np.random.default_rng(2026)

    # 1. bgm_lodge: Warm cozy acoustic hearthside harp & music-box loop (16s)
    beat = 0.50
    buf = np.zeros(int((32 * beat + 0.22) * SR))
    lodge_chords = [
        (0, [50, 57, 62, 66]), (8, [47, 54, 59, 62]),
        (16, [55, 59, 62, 67]), (24, [57, 61, 64, 69]),
    ]
    for b, ch in lodge_chords:
        add_at(buf, pad_chord(ch, 8 * beat, 0.20), b * beat)
        for step_i, m in enumerate(ch):
            add_at(buf, pluck_note(note_hz(m + 12), 0.70, 0.22), (b + step_i * 1.5) * beat)
    lodge_mel = [
        (0, 74), (2, 78), (3.5, 81), (5, 78), (6, 74),
        (8, 71), (10, 74), (11.5, 78), (13, 74), (14, 71),
        (16, 74), (18, 79), (20, 78), (22, 74),
        (24, 73), (26, 76), (28, 78), (30, 76),
    ]
    for b, m in lodge_mel:
        add_at(buf, bell_note(note_hz(m), 0.95, 0.26), b * beat)
    save_wav("bgm_lodge", smooth_loop(buf, 0.22), peak=0.64)

    # 2. bgm_winter: Crystalline celesta & snow-bell tactical loop (12.8s)
    beat = 0.40
    buf = np.zeros(int((32 * beat + 0.18) * SR))
    w_chords = [
        (0, [52, 59, 64, 67]), (8, [48, 55, 60, 64]),
        (16, [50, 57, 62, 66]), (24, [47, 54, 59, 66]),
    ]
    for b, ch in w_chords:
        add_at(buf, pad_chord(ch, 8 * beat, 0.22), b * beat)
        for k in range(4):
            add_at(buf, pluck_note(note_hz(ch[0] - 12), 0.35, 0.26), (b + k * 2) * beat)
    w_lead = [
        (0, 76), (1, 79), (2, 83), (4, 81), (6, 79),
        (8, 76), (9, 79), (10, 84), (12, 83), (14, 79),
        (16, 78), (17, 81), (18, 86), (20, 83), (22, 81),
        (24, 79), (26, 78), (28, 76), (30, 79),
    ]
    for b, m in w_lead:
        add_at(buf, bell_note(note_hz(m), 0.62, 0.34), b * beat)
    save_wav("bgm_winter", smooth_loop(buf, 0.18), peak=0.68)

    # 3. bgm_desert: Rhythmic canyon marimba & Phrygian oud battle loop (12.8s)
    beat = 0.40
    buf = np.zeros(int((32 * beat + 0.18) * SR))
    d_bass = [45, 45, 46, 45, 45, 48, 46, 45]
    for i in range(16):
        add_at(buf, pluck_note(note_hz(d_bass[i % 8]), 0.38, 0.32), i * 2 * beat)
        t_k = np.arange(int(0.08 * SR)) / SR
        tom = np.sin(2 * math.pi * (155 * np.exp(-t_k * 20) + 65) * t_k) * np.exp(-t_k * 18) * 0.30
        add_at(buf, tom, i * 2 * beat)
    d_lead = [
        (0, 69), (1, 70), (2, 73), (3, 74), (4, 76), (6, 74),
        (8, 73), (9, 70), (10, 69), (12, 70), (14, 73),
        (16, 76), (17, 77), (18, 81), (20, 79), (22, 76),
        (24, 74), (26, 73), (28, 70), (30, 69),
    ]
    for b, m in d_lead:
        add_at(buf, pluck_note(note_hz(m), 0.44, 0.35), b * beat)
    save_wav("bgm_desert", smooth_loop(buf, 0.18), peak=0.70)

    # 4. bgm_jungle: Tropical marimba & warm percussion loop (12.8s)
    beat = 0.40
    buf = np.zeros(int((32 * beat + 0.18) * SR))
    for i in range(32):
        t_b = np.arange(int(0.06 * SR)) / SR
        bongo_f = 220 if i % 4 in (0, 3) else 310
        bongo = np.sin(2 * math.pi * bongo_f * np.exp(-t_b * 10) * t_b) * np.exp(-t_b * 28) * 0.24
        add_at(buf, bongo, i * beat)
    j_lead = [
        (0, 67), (1, 71), (2, 74), (3, 76), (4, 79), (5.5, 76), (6, 74),
        (8, 72), (9, 76), (10, 79), (12, 81), (14, 79),
        (16, 74), (17, 76), (18, 79), (20, 83), (22, 79),
        (24, 76), (25, 74), (26, 71), (28, 74), (30, 71),
    ]
    for b, m in j_lead:
        add_at(buf, marimba_note(note_hz(m), 0.45, 0.36), b * beat)
    save_wav("bgm_jungle", smooth_loop(buf, 0.18), peak=0.68)

    # 5. amb_fireplace: Cozy crackling hearth + gentle hot-spring trickle (8s loop)
    dur = 8.4
    n = int(dur * SR)
    rumble = lowpass(rng.standard_normal(n), 180) * 0.30
    trickle = bandpass(rng.standard_normal(n), 500, 1900) * 0.14
    crackle = np.zeros(n)
    for _ in range(95):
        pos = int(rng.integers(0, n - 400))
        clen = int(rng.integers(60, 260))
        ct = np.arange(clen) / SR
        crackle[pos:pos + clen] += bandpass(rng.standard_normal(clen), 1400, 6500) * np.exp(-ct * 55) * rng.uniform(0.18, 0.55)
    save_wav("amb_fireplace", smooth_loop(rumble + trickle + crackle, 0.40), peak=0.58)

    # 6. amb_winter_wind: Soft snowy mountain breeze + subtle crystal chimes (8s loop)
    dur = 8.4
    n = int(dur * SR)
    t = np.arange(n) / SR
    breeze = bandpass(rng.standard_normal(n), 280, 1250) * (0.22 + 0.14 * np.sin(2 * math.pi * 0.24 * t))
    whistle = bandpass(rng.standard_normal(n), 780, 1650) * (0.10 + 0.08 * np.sin(2 * math.pi * 0.37 * t + 1.1))
    chimes = np.zeros(n)
    for ch_t, midi in [(1.4, 88), (4.2, 91), (6.5, 95)]:
        add_at(chimes, bell_note(note_hz(midi), 0.9, 0.09), ch_t)
    save_wav("amb_winter_wind", smooth_loop(breeze + whistle + chimes, 0.40), peak=0.52)

    # 7. amb_desert_wind: Warm dry canyon breeze (8s loop)
    dur = 8.4
    n = int(dur * SR)
    t = np.arange(n) / SR
    sand = bandpass(rng.standard_normal(n), 220, 950) * (0.26 + 0.16 * np.sin(2 * math.pi * 0.19 * t))
    save_wav("amb_desert_wind", smooth_loop(sand, 0.40), peak=0.50)

    # 8. amb_jungle_night: Soft rainforest crickets & night breeze (8s loop)
    dur = 8.4
    n = int(dur * SR)
    t = np.arange(n) / SR
    canopy = bandpass(rng.standard_normal(n), 320, 1500) * 0.16
    crickets = np.zeros(n)
    for k in range(14):
        st = k * 0.58 + rng.uniform(0.0, 0.15)
        ct = np.arange(int(0.14 * SR)) / SR
        trill = np.sin(2 * math.pi * 4350 * ct) * (0.5 + 0.5 * np.sin(2 * math.pi * 42 * ct)) * np.sin(math.pi * ct / 0.14) * 0.11
        add_at(crickets, trill, st)
    save_wav("amb_jungle_night", smooth_loop(canopy + crickets, 0.40), peak=0.50)

    # 9. sfx_door_open: Cozy wooden cottage door swing + welcoming chime
    t = np.arange(int(0.38 * SR)) / SR
    creak = np.sin(2 * math.pi * np.linspace(190, 295, len(t)) * t) * np.sin(math.pi * t / 0.38) * 0.32
    wood = bandpass(rng.standard_normal(len(t)), 300, 1100) * np.exp(-t * 14) * 0.35
    chime = np.zeros(len(t))
    add_at(chime, bell_note(note_hz(79), 0.25, 0.34), 0.12)
    save_wav("sfx_door_open", creak + wood + chime)

    # 10. sfx_panda_play: Adorable double playful chirp/hop for Red Panda pet
    buf = np.zeros(int(0.32 * SR))
    for offset, base_f in [(0.0, 740), (0.13, 880)]:
        t = np.arange(int(0.13 * SR)) / SR
        f = base_f + 360 * np.sin(math.pi * t / 0.13)
        chirp = np.sin(2 * math.pi * np.cumsum(f) / SR) * np.sin(math.pi * t / 0.13) * 0.55
        add_at(buf, chirp, offset)
    save_wav("sfx_panda_play", buf)

    # 11. sfx_memory_flip & sfx_memory_match: Crisp wooden tile flip & pair chime
    t = np.arange(int(0.08 * SR)) / SR
    flip = bandpass(rng.standard_normal(len(t)), 1400, 4800) * np.exp(-t * 42) * 0.45 + marimba_note(note_hz(76), 0.08, 0.42)
    save_wav("sfx_memory_flip", flip)
    buf = np.zeros(int(0.45 * SR))
    for i, m in enumerate([72, 76, 79, 84]):
        add_at(buf, bell_note(note_hz(m), 0.26, 0.42), i * 0.055)
    save_wav("sfx_memory_match", buf)

    # 12. sfx_gift_open: Sparkling daily gift unwrap fanfare
    buf = np.zeros(int(0.70 * SR))
    for i, m in enumerate([67, 71, 74, 79, 83, 86]):
        add_at(buf, bell_note(note_hz(m), 0.32, 0.38), i * 0.065)
    save_wav("sfx_gift_open", buf)


def build_v15_arcade_and_mastery_audio():
    """Original SFX for Codex's Orchard Fruit Workshop, Wheel, Firefly Rescue & Antigravity Mastery/Relics."""
    rng = np.random.default_rng(1515)

    # 1. sfx_fruit_link: Juicy pop-marimba note when chaining orchard fruits
    t = np.arange(int(0.11 * SR)) / SR
    pop = np.sin(2 * math.pi * np.linspace(520, 880, len(t)) * t) * np.exp(-t * 28) * 0.55
    save_wav("sfx_fruit_link", pop + marimba_note(note_hz(79), 0.11, 0.38))

    # 2. sfx_recipe_done: Cheerful 4-note culinary chime when a recipe completes
    buf = np.zeros(int(0.50 * SR))
    for i, m in enumerate([72, 76, 79, 84]):
        add_at(buf, marimba_note(note_hz(m), 0.24, 0.48), i * 0.065)
    save_wav("sfx_recipe_done", buf)

    # 3. sfx_wheel_tick: Crisp wooden peg click for Tómbola wheel
    t = np.arange(int(0.045 * SR)) / SR
    tick = bandpass(rng.standard_normal(len(t)), 1600, 5200) * np.exp(-t * 75) * 0.55 + np.sin(2 * math.pi * 1180 * t) * np.exp(-t * 65) * 0.35
    save_wav("sfx_wheel_tick", tick)

    # 4. sfx_wheel_win: Sparkling wheel prize chord
    buf = np.zeros(int(0.65 * SR))
    for i, m in enumerate([69, 73, 76, 81, 88]):
        add_at(buf, bell_note(note_hz(m), 0.30, 0.40), i * 0.06)
    save_wav("sfx_wheel_win", buf)

    # 5. sfx_firefly_catch: Ethereal high crystalline chime for Firefly Rescue
    buf = np.zeros(int(0.28 * SR))
    add_at(buf, bell_note(note_hz(86), 0.22, 0.42), 0.0)
    add_at(buf, bell_note(note_hz(93), 0.20, 0.36), 0.06)
    save_wav("sfx_firefly_catch", buf)

    # 6. sfx_talent_up: Resonant golden mastery/relic ascension chord
    buf = np.zeros(int(0.75 * SR))
    add_at(buf, pad_chord([60, 67, 72, 76], 0.70, 0.32), 0.0)
    for i, m in enumerate([72, 76, 79, 84, 88]):
        add_at(buf, bell_note(note_hz(m), 0.34, 0.36), i * 0.07)
    save_wav("sfx_talent_up", buf)


if __name__ == "__main__":
    build_bgm_refuge()
    build_bgm_battle()
    build_bgm_boss()
    build_ambiences()
    build_sfx()
    build_v12_expansion_audio()
    build_v15_arcade_and_mastery_audio()
    print(f"Generated {len(os.listdir(OUT_DIR))} files in {OUT_DIR}")
