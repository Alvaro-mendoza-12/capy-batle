"""Verify the shipped source WAVs and export a short audition at default channel gains."""
import csv
import hashlib
import math
import shutil
import sys
import tempfile
import wave
from pathlib import Path

import numpy as np


HERE = Path(__file__).resolve().parent
SOURCES = HERE.parents[1] / "unity_project/Assets/_Project/Resources/CapyAudio"
SR = 22050
BIOMES = [
    ("Junco", "bgm_battle", "amb_forest_stream", "node_spring"),
    ("Nevado", "bgm_winter", "amb_winter_wind", "node_glacier"),
    ("Selva", "bgm_jungle", "amb_jungle_night", "node_canopy"),
    ("Basalto", "bgm_basalt", "amb_caldera", "node_basalt"),
    ("Eclipse", "bgm_eclipse", "amb_astral", "node_eclipse"),
]


def read(name):
    path = SOURCES / (name + ".wav")
    with wave.open(str(path)) as recording:
        assert (recording.getframerate(), recording.getnchannels(), recording.getsampwidth()) == (SR, 1, 2)
        data = np.frombuffer(recording.readframes(recording.getnframes()), dtype="<i2") / 32768.
    return data, hashlib.sha256(path.read_bytes()).hexdigest()


def dbfs(value):
    return 20 * math.log10(max(value, 1.e-10))


def verify_sources():
    sys.path.insert(0, str(HERE.parents[1] / "art_pipeline"))
    import generate_audio_pack as legacy
    import generate_biome_audio as expansion

    with tempfile.TemporaryDirectory() as directory:
        rebuilt = Path(directory)
        legacy.OUT_DIR, expansion.OUT = directory, rebuilt
        for template in ("amb_jungle_night.wav.meta", "sfx_crystal_hit.wav.meta"):
            shutil.copyfile(SOURCES / template, rebuilt / template)
        legacy.build_bgm_battle()
        legacy.build_ambiences()
        legacy.build_v12_expansion_audio()
        expansion.build()
        for _, *names in BIOMES:
            for name in names:
                wav = name + ".wav"
                assert (SOURCES / wav).read_bytes() == (rebuilt / wav).read_bytes(), "Synth/source mismatch: " + wav


def main():
    verify_sources()
    checksums = set()
    rows, audition = [], []
    for world, music, bed, gesture in BIOMES:
        stems = []
        for name in [music, bed, gesture]:
            signal, digest = read(name)
            assert digest not in checksums, "Duplicate PCM asset: " + name
            checksums.add(digest)
            peak, rms = np.max(np.abs(signal)), np.sqrt(np.mean(signal ** 2))
            assert .004 < rms <= peak < .99, name + " silent, clipped or invalid"
            magnitudes = np.abs(np.fft.rfft(signal * np.hanning(len(signal)))) ** 2
            frequencies = np.fft.rfftfreq(len(signal), 1 / SR)
            centroid = np.average(frequencies, weights=magnitudes)
            percent_phone_band = magnitudes[(frequencies >= 180) & (frequencies <= 5500)].sum() / magnitudes.sum() * 100
            boundary = abs(signal[0] - signal[-1])
            step99 = np.percentile(np.abs(np.diff(signal)), 99)
            if name in ["bgm_basalt", "bgm_eclipse", "amb_astral", "amb_caldera"]:
                assert boundary <= 1.5 * step99, "Loop discontinuity: " + name
            rows.append([world, name, f"{len(signal) / SR:.3f}", f"{dbfs(peak):.1f}", f"{dbfs(rms):.1f}",
                         round(centroid), f"{percent_phone_band:.1f}", f"{boundary:.5f}", f"{step99:.5f}", digest])
            stems.append(signal)
        music_stem, ambient_stem, response = stems
        frames = 4 * SR
        sample = .88 * (.52 * music_stem[:frames] + .44 * ambient_stem[:frames])
        start = 2 * SR
        sample[start:start + len(response)] += .88 * .44 * .83 * response
        taper = np.linspace(0, 1, int(SR * .08))
        sample[:len(taper)] *= taper
        sample[-len(taper):] *= taper[::-1]
        audition.append(sample)
    with (HERE / "niveles.csv").open("w", newline="", encoding="utf-8") as out:
        writer = csv.writer(out)
        writer.writerow(["bioma", "clip", "segundos", "pico_dBFS", "RMS_dBFS", "centroide_potencia_Hz",
                         "energia_180_5500_Hz_porcentaje", "salto_borde_FS", "percentil99_paso_FS", "sha256"])
        writer.writerows(rows)
    mixed = np.concatenate(audition)
    assert np.max(np.abs(mixed)) < 1
    with wave.open(str(HERE / "cinco_biomas.wav"), "wb") as out:
        out.setparams((1, 2, SR, 0, "NONE", "not compressed"))
        out.writeframes(np.round(mixed * 32767).astype("<i2").tobytes())
    print(f"{len(rows)} distinct assets verified. Demo {len(mixed) / SR:.1f}s, peak {dbfs(np.max(np.abs(mixed))):.1f} dBFS.")


if __name__ == "__main__":
    main()
