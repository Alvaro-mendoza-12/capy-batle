"""Synthesize the Basalt/Eclipse scores, sound beds and five battlefield gestures.

All notes, patterns, oscillators and noises are original. No sample libraries.
Run from any directory with Python 3 and NumPy.
"""
from pathlib import Path
import re
import uuid
import wave

import numpy as np

from generate_audio_pack import SR, bell_note, marimba_note, note_hz, pad_chord, pluck_note


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "unity_project/Assets/_Project/Resources/CapyAudio"
TAU = 2 * np.pi


def clock(seconds):
    return np.arange(round(seconds * SR)) / SR


def noise(t, low, high, seed):
    """A periodic band-limited bed, including across the file boundary."""
    frequencies = np.fft.rfftfreq(len(t), 1 / SR)
    band = (1 - np.exp(-(frequencies / low) ** 4)) * np.exp(-(frequencies / high) ** 4)
    spectrum = np.fft.rfft(np.random.default_rng(seed).standard_normal(len(t)))
    result = np.fft.irfft(spectrum * band, n=len(t))
    return result / max(np.std(result), 1e-8)


def place(buffer, hit, start):
    """Place a note on a circular timeline and soften any remaining tail."""
    hit = hit.copy()
    tail = min(len(hit), round(.02 * SR))
    hit[-tail:] *= np.linspace(1, 0, tail)
    pos = round(start * SR) % len(buffer)
    count = min(len(hit), len(buffer) - pos)
    buffer[pos:pos + count] += hit[:count]
    if count < len(hit):
        buffer[:len(hit) - count] += hit[count:]


def drum(seconds, fundamental, drop, decay):
    t = clock(seconds)
    phase = TAU * (fundamental * t + drop * .07 * (1 - np.exp(-t / .07)))
    return (.8 * np.sin(phase) + .2 * np.sin(2.5 * phase)) * np.exp(-decay * t) * np.minimum(t / .004, 1)


def basalt_score():
    beat = .51
    track = np.zeros(round(32 * beat * SR))
    # Offbeat stone mallets answer the alternating duple/triple caldera rhythm.
    for bar, root in enumerate([50, 46, 48, 45]):
        start = 8 * bar
        place(track, pad_chord([root, root + 7], beat * 7.7, .12), start * beat)
        for offset in [0, 3, 5.5]:
            place(track, drum(.43, 121, 146, 10) * .45, (start + offset) * beat)
        for offset, step in [(1, 12), (2.5, 15), (4, 7), (6.5, 10), (7.5, 7)]:
            place(track, marimba_note(note_hz(root + step), .66, .39), (start + offset) * beat)
        for offset in [.75, 2, 4.75, 7]:
            place(track, pluck_note(note_hz(root + 19), .19, .10), (start + offset) * beat)
    return track


def eclipse_score():
    beat = .67
    track = np.zeros(round(24 * beat * SR))
    # The held open fifths resolve underneath a six-beat glass melody.
    phrases = [([52, 59, 66], [76, 83, 78]), ([55, 62, 69], [78, 81, 79]),
               ([50, 57, 64], [74, 78, 83]), ([54, 61, 68], [81, 78, 71])]
    for bar, (chord, notes) in enumerate(phrases):
        start = 6 * bar * beat
        place(track, pad_chord(chord, 6.6 * beat, .28), start)
        for offset, midi in zip([.25, 2.5, 4.6], notes):
            place(track, bell_note(note_hz(midi), 1.4, .28), start + offset * beat)
            place(track, bell_note(note_hz(midi), .85, .065), start + (offset + .5) * beat)
        place(track, pluck_note(note_hz(chord[0]), 1.0, .24), start)
    return track


def caldera():
    t = clock(10)
    tide = .56 + .22 * np.cos(TAU * t / 10) + .13 * np.sin(TAU * 3 * t / 10)
    bed = .24 * tide * noise(t, 95, 380, 430) + .026 * noise(t, 420, 1800, 440)
    rng = np.random.default_rng(435)
    for start in rng.uniform(0, 10, 24):
        gap = rng.uniform(.035, .11)
        u = clock(gap)
        crack = noise(u, 650, rng.integers(1900, 3300), rng.integers(100000))
        place(bed, .14 * crack * np.exp(-u * 70) * np.minimum(1, u / .003), start)
    return bed


def astral():
    t = clock(10)
    shimmer = .55 + .24 * np.cos(TAU * t / 10) + .13 * np.sin(TAU * t / 5)
    bed = noise(t, 560, 1980, 805) * .061 * shimmer
    for i, midi in enumerate([62, 69, 76]):
        frequency = round(note_hz(midi) * 10) / 10
        bed += .049 * np.sin(TAU * frequency * t + .32 * np.sin(TAU * (i + 1) * t / 10)) * (
            .57 + .25 * np.cos(TAU * (i + 1) * t / 10 + i))
    return bed


def gestures():
    water = np.zeros(len(clock(.85)))
    for start, freq in [(0, 510), (.085, 684), (.19, 565), (.29, 840), (.45, 990)]:
        u = clock(.20)
        drop = np.sin(TAU * (freq * u + 1.4 * freq * u * u)) * np.exp(-18 * u)
        place(water, .45 * drop * np.minimum(1, u / .012), start)

    ice = np.zeros(len(clock(1.04)))
    for start, midi, strength in [(0, 87, .49), (.045, 94, .25), (.17, 82, .25)]:
        place(ice, bell_note(note_hz(midi), .78, strength), start)
    u = clock(.10)
    place(ice, .15 * noise(u, 1500, 4600, 53) * np.exp(-u * 47) * np.minimum(1, u / .003), .03)

    canopy = np.zeros(len(clock(.88)))
    for i, midi in enumerate([62, 69, 66, 74]):
        place(canopy, marimba_note(note_hz(midi), .31, .42), i * .115)
    u = clock(.56)
    leaves = noise(u, 880, 2900, 224) * np.sin(np.pi * u / .56) ** 1.5
    place(canopy, .065 * leaves * (1 + .49 * np.sin(TAU * 21 * u)), .17)

    rock = np.zeros(len(clock(1.06)))
    place(rock, drum(.68, 137, 201, 6.8) * .7, 0)
    for start, freq in [(.12, 430), (.26, 321), (.43, 256)]:
        place(rock, marimba_note(freq, .41, .27), start)

    stars = np.zeros(len(clock(1.30)))
    place(stars, pad_chord([62, 69, 78], .99, .37), 0)
    for i, midi in enumerate([74, 81, 88]):
        place(stars, bell_note(note_hz(midi), .68, .28), .05 + i * .19)
    return dict(node_spring=water, node_glacier=ice, node_canopy=canopy, node_basalt=rock, node_eclipse=stars)


def export(name, signal, peak):
    data = np.round(signal / np.max(np.abs(signal)) * peak * 32767).astype("<i2")
    path = OUT / (name + ".wav")
    with wave.open(str(path), "wb") as output:
        output.setparams((1, 2, SR, 0, "NONE", "not compressed"))
        output.writeframes(data.tobytes())
    meta = path.with_suffix(".wav.meta")
    if not meta.exists():
        template = "sfx_crystal_hit" if name.startswith("node_") else "amb_jungle_night"
        settings = (OUT / (template + ".wav.meta")).read_text(encoding="utf-8")
        settings = "\n".join(line.rstrip() for line in settings.splitlines()) + "\n"
        guid = uuid.uuid5(uuid.NAMESPACE_URL, "capybattle/soundscapes/" + name).hex
        settings = re.sub(r"(?m)^guid: [a-f0-9]{32}$", "guid: " + guid, settings)
        meta.write_text(settings, encoding="utf-8")


def build():
    export("bgm_basalt", basalt_score(), .61)
    export("bgm_eclipse", eclipse_score(), .55)
    export("amb_caldera", caldera(), .47)
    export("amb_astral", astral(), .41)
    for name, signal in gestures().items():
        export(name, signal, .70)


if __name__ == "__main__":
    build()
