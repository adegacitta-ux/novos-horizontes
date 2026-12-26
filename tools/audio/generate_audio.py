#!/usr/bin/env python3
"""Gera os sons e as músicas de assets/audio. Uso: python3 tools/audio/generate_audio.py

Tudo é calculado aqui, sem gravações nem amostras de terceiros. Precisa de numpy e ffmpeg.
Os nomes que terminam em _loop repetem sem emenda: o fim continua no começo.
"""
import subprocess
from pathlib import Path

import numpy as np

OUT = Path(__file__).resolve().parents[2] / "assets" / "audio"
RATE = 44100
TAU = 2 * np.pi


# --- Ferramentas -------------------------------------------------------------------------------

def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(rng, seconds, low, high, slope=0.0):
    """Ruído entre duas frequências; por nascer no espectro, o fim emenda no começo."""
    n = int(seconds * RATE)
    f = np.fft.rfftfreq(n, 1 / RATE)
    gain = 1 / (1 + (low / np.maximum(f, 1e-3)) ** 4) / (1 + (f / high) ** 4)
    gain *= np.maximum(f, 20.0) ** slope
    signal = np.fft.irfft(gain * np.exp(1j * rng.uniform(0, TAU, len(f))), n)
    return signal / np.sqrt(np.mean(signal ** 2))


def swell(rng, seconds, cycles, floor=0.0):
    """Volume que sobe e desce aos poucos e volta ao início no fim do trecho."""
    t = times(seconds) / seconds
    curve = sum(np.sin(TAU * (c * t + rng.uniform())) / (i + 1) for i, c in enumerate(cycles))
    curve = (curve - curve.min()) / (curve.max() - curve.min())
    return floor + (1 - floor) * curve


def add(track, sound, at, wrap=False):
    """Soma um som à faixa; com wrap, o que passa do fim continua no começo."""
    start = int(at * RATE)
    if wrap:
        np.add.at(track, (start + np.arange(len(sound))) % len(track), sound)
    else:
        piece = sound[:max(0, len(track) - start)]
        track[start:start + len(piece)] += piece


def decay(t, seconds):
    return np.exp(-t / seconds)


def soften(signal, attack=0.002, release=0.02):
    """Evita estalos nas pontas."""
    a, r = int(attack * RATE), int(release * RATE)
    signal = signal.copy()
    signal[:a] *= np.linspace(0, 1, a).reshape(-1, *[1] * (signal.ndim - 1))
    signal[-r:] *= np.linspace(1, 0, r).reshape(-1, *[1] * (signal.ndim - 1))
    return signal


def reverb(rng, signal, seconds, amount):
    t = times(seconds)
    sides = []
    for _ in range(2):
        tail = noise(rng, seconds, 150, 4500) * decay(t, seconds / 5)
        tail /= np.sqrt(np.sum(tail ** 2))
        n = len(signal) + len(tail)
        wet = np.fft.irfft(np.fft.rfft(signal, n) * np.fft.rfft(tail, n), n)
        dry = np.concatenate([signal, np.zeros(len(tail))])
        sides.append(dry + amount * wet)
    return np.stack(sides, axis=1)


def save(name, signal, peak=None, rms=None):
    """Grava em OGG; o volume é ajustado pelo pico ou pela média."""
    signal = signal / np.abs(signal).max()
    if rms is not None:
        # Limita com suavidade os picos que passariam do teto.
        signal = np.tanh(signal * rms / np.sqrt(np.mean(signal ** 2)) / 0.9) * 0.9
    else:
        signal = signal * peak
    channels = 1 if signal.ndim == 1 else signal.shape[1]
    OUT.mkdir(parents=True, exist_ok=True)
    subprocess.run(
        ["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE), "-ac", str(channels), "-i", "-",
         "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-serial_offset", "1",
         "-c:a", "libvorbis", "-q:a", "4", str(OUT / f"{name}.ogg")],
        input=signal.astype("<f4").tobytes(), check=True)
    print(f"{name}: {len(signal) / RATE:.1f} s")


# --- Ambiente ----------------------------------------------------------------------------------

def sea(rng):
    s = 24
    sides = []
    for _ in range(2):
        low = noise(rng, s, 50, 420) * swell(rng, s, [4, 7], 0.35)
        foam = noise(rng, s, 700, 5200, -0.4) * swell(rng, s, [4, 5, 9], 0.02) ** 2
        sides.append(low + 0.75 * foam)
    save("sea_loop", np.stack(sides, axis=1), rms=0.09)


def rain(rng):
    s = 12
    sides = []
    for _ in range(2):
        track = noise(rng, s, 900, 9000, -0.35) * swell(rng, s, [1, 2, 5], 0.8)
        for _ in range(900):
            t = times(0.02)
            f = rng.uniform(1500, 5000)
            add(track, rng.uniform(0.3, 1.6) * np.sin(TAU * f * t) * decay(t, 0.004), rng.uniform(0, s), wrap=True)
        sides.append(track)
    save("rain_loop", np.stack(sides, axis=1), rms=0.08)


def wind(rng):
    s = 24
    sides = []
    for _ in range(2):
        track = noise(rng, s, 60, 260) * swell(rng, s, [2, 3], 0.3)
        for center in (380, 560, 800):
            track += 0.5 * noise(rng, s, center * 0.9, center * 1.1) * swell(rng, s, [1, 3, 5], 0.0) ** 2
        sides.append(track)
    save("wind_loop", np.stack(sides, axis=1), rms=0.08)


def fire(rng):
    s = 10
    track = 0.35 * noise(rng, s, 60, 500) * swell(rng, s, [3, 7, 11], 0.5)
    for _ in range(150):
        length = rng.uniform(0.004, 0.03)
        t = times(length * 4)
        pop = noise(rng, length * 4, rng.uniform(500, 1500), rng.uniform(2500, 7000)) * decay(t, length / 2)
        add(track, rng.uniform(0.2, 1) ** 2 * 2.2 * pop, rng.uniform(0, s), wrap=True)
    save("fire_loop", track, rms=0.07)


def crickets(rng):
    s = 16
    sides = np.zeros((int(s * RATE), 2))
    for i in range(5):
        pitch, side = rng.uniform(3600, 4700), rng.uniform(0.15, 0.85)
        # Um número inteiro de cantos por trecho, para repetir sem emenda.
        songs = rng.integers(12, 20)
        for k in range(songs):
            if rng.uniform() < 0.25:
                continue
            t = times(0.034)
            chirp = np.zeros(int(0.2 * RATE))
            for pulse in range(3):
                add(chirp, np.sin(TAU * pitch * t) * np.sin(np.pi * t / 0.034) ** 2, pulse * 0.05)
            at = (k + 0.1 * rng.uniform()) * s / songs + i * 0.17
            for c, gain in enumerate((1 - side, side)):
                add(sides[:, c], gain * chirp * rng.uniform(0.5, 1), at % s, wrap=True)
    save("crickets_loop", sides, rms=0.03)


def birds(rng):
    s = 30
    sides = np.zeros((int(s * RATE), 2))
    for _ in range(11):
        base, side, at = rng.uniform(2300, 3900), rng.uniform(0.1, 0.9), rng.uniform(0, s)
        shape, gap = rng.integers(3), rng.uniform(0.11, 0.2)
        for k in range(rng.integers(2, 6)):
            length = rng.uniform(0.06, 0.13)
            t = times(length)
            x = t / length
            glide = [1 + 0.25 * x, 1.2 - 0.3 * x, 1 + 0.18 * np.sin(np.pi * x)][shape]
            note = np.sin(TAU * np.cumsum(base * glide) / RATE) * np.sin(np.pi * x) ** 1.5
            for c, gain in enumerate((1 - side, side)):
                add(sides[:, c], gain * note * rng.uniform(0.5, 1), at + k * gap, wrap=True)
    save("birds_loop", sides, rms=0.022)


# --- Ações e avisos ----------------------------------------------------------------------------

def knock(rng, modes, length, click, click_low, click_high):
    """Batida: um estalo curto e as ressonâncias do material, em (frequência, volume, duração)."""
    t = times(length)
    body = sum(g * np.sin(TAU * f * rng.uniform(0.96, 1.04) * t + rng.uniform(0, 1)) * decay(t, d) for f, g, d in modes)
    return soften(body + click * noise(rng, length, click_low, click_high) * decay(t, 0.007), 0.0008, 0.03)


def swish(rng, length, low, high, power=1.0):
    x = times(length) / length
    return noise(rng, length, low, high) * np.sin(np.pi * x ** 0.6) ** (1 + power)


def bubbles(rng, length, count):
    track = np.zeros(int((length + 0.2) * RATE))
    for _ in range(count):
        size = rng.uniform(0.03, 0.08)
        t = times(size * 2)
        pitch = rng.uniform(420, 1100) * (1 + 1.6 * t / size * 0.4)
        add(track, rng.uniform(0.3, 1) * np.sin(TAU * np.cumsum(pitch) / RATE) * decay(t, size / 2) * np.minimum(1, t / 0.004),
            rng.uniform(0, length))
    return soften(track)


def bell(freq, length, brightness=0.35):
    t = times(length)
    return (np.sin(TAU * freq * t) * decay(t, length / 4)
            + brightness * np.sin(TAU * freq * 2.76 * t) * decay(t, length / 12)
            + brightness * 0.5 * np.sin(TAU * freq * 5.4 * t) * decay(t, length / 25))


def chime(rng, notes, gap, length=1.2):
    track = np.zeros(int((len(notes) * gap + length) * RATE))
    for i, n in enumerate(notes):
        add(track, soften(bell(pitch_of(n), length)), i * gap)
    return soften(reverb(rng, track, 1.0, 0.3), 0.001, 0.3)


def actions(rng):
    for i in range(3):
        save(f"chop_{i}", knock(rng, [(170, 1, 0.05), (430, 0.6, 0.03), (900, 0.25, 0.015)], 0.3, 0.5, 700, 5000), peak=0.8)
        save(f"hammer_{i}", knock(rng, [(320, 1, 0.035), (760, 0.6, 0.025), (1650, 0.3, 0.015)], 0.22, 0.4, 1200, 6000), peak=0.7)
        save(f"stone_{i}", knock(rng, [(1450, 0.5, 0.04), (2650, 0.4, 0.03), (4100, 0.25, 0.02), (240, 0.6, 0.02)], 0.25, 0.6, 1500, 8000), peak=0.6)
        rustle = np.zeros(int(0.42 * RATE))
        for at, gain in ((0.0, 0.6), (0.09, 1.0), (0.2, 0.5)):
            add(rustle, gain * swish(rng, 0.1, 1500, 7000), at)
        save(f"rustle_{i}", soften(rustle), peak=0.4)
        save(f"water_{i}", bubbles(rng, 0.35, 9), peak=0.5)
        t = times(0.5)
        splash = noise(rng, 0.5, 500, 5500, -0.3) * decay(t, 0.09) * np.minimum(1, t / 0.01) * 0.6
        add(splash, bubbles(rng, 0.25, 6)[:int(0.4 * RATE)] * 0.7, 0.05)
        save(f"splash_{i}", soften(splash), peak=0.55)
        strike = swish(rng, 0.2, 600, 3000) * 0.35
        add(strike, knock(rng, [(110, 1, 0.04), (210, 0.5, 0.03)], 0.12, 0.2, 200, 1500), 0.08)
        save(f"strike_{i}", soften(strike), peak=0.6)

    t = times(0.06)
    save("click", soften(np.sin(TAU * 620 * t) * decay(t, 0.012) + 0.4 * np.sin(TAU * 1240 * t) * decay(t, 0.006), 0.001, 0.01), peak=0.4)
    save("notice", chime(rng, ["A4", "D5"], 0.13), peak=0.45)
    save("success", chime(rng, ["D5", "F#5", "A5", "D6"], 0.1), peak=0.5)
    save("dilemma", chime(rng, ["D4", "A3", "D4"], 0.38, 2.4), peak=0.55)
    save("death", chime(rng, ["D4", "C4", "A3", "D3"], 0.6, 3.0), peak=0.55)

    tool = knock(rng, [(260, 1, 0.03), (700, 0.7, 0.05), (1900, 0.4, 0.02)], 0.4, 1.0, 900, 7000)
    add(tool, 0.6 * knock(rng, [(500, 1, 0.03), (1200, 0.4, 0.02)], 0.15, 0.5, 900, 6000), 0.13)
    save("break", tool, peak=0.65)

    # Uivo: sobe depressa, sustenta e cai; um segundo lobo responde mais longe.
    howl = np.zeros(int(5.2 * RATE))
    for at, base, length, gain in ((0, 330, 3.0, 1.0), (1.6, 392, 2.8, 0.45)):
        t = times(length)
        x = t / length
        bend = np.interp(x, [0, 0.16, 0.3, 0.75, 1], [0.62, 1.0, 1.06, 1.0, 0.7])
        phase = TAU * np.cumsum(base * bend * (1 + 0.006 * np.sin(TAU * 5.2 * t))) / RATE
        voice = np.sin(phase) + 0.42 * np.sin(2 * phase) + 0.13 * np.sin(3 * phase) + 0.03 * noise(rng, length, 300, 1500)
        add(howl, gain * voice * np.interp(x, [0, 0.12, 0.7, 1], [0, 1, 0.8, 0]), at)
    save("howl", soften(reverb(rng, howl, 2.0, 0.7), 0.01, 0.5), peak=0.5)

    t = times(0.5)
    growl_pitch = 85 + 14 * np.sin(np.pi * t / 0.5)
    growl = np.tanh(3 * np.sin(TAU * np.cumsum(growl_pitch) / RATE)) * (0.6 + 0.4 * np.sin(TAU * 27 * t))
    growl = growl * np.sin(np.pi * t / 0.5) + 0.3 * noise(rng, 0.5, 200, 1400) * np.sin(np.pi * t / 0.5) ** 2
    save("growl", soften(growl), peak=0.5)

    t = times(1.4)
    hiss = noise(rng, 1.4, 1800, 8000) * decay(t, 0.35) * np.minimum(1, t / 0.03)
    save("fire_out", soften(hiss, release=0.2), peak=0.35)


# --- Música ------------------------------------------------------------------------------------

STEPS = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 2}


def pitch_of(note):
    """Frequência de uma nota como F#4; o lá central, A4, tem 440 Hz."""
    step = STEPS[note[0]] + note.count("#") - note[1:].count("b") + 12 * (int(note[-1]) - 4)
    return 440 * 2 ** (step / 12)


def guitar(freq, length):
    t = times(length)
    return soften(sum(np.sin(TAU * freq * n * (1 + 0.0002 * n * n) * t) * abs(np.sin(n * 0.9)) / n ** 1.3
                      * decay(t, 1.1 / n ** 0.7) for n in range(1, 9)), 0.003, 0.05)


def flute(rng, freq, length):
    t = times(length)
    vibrato = 1 + 0.004 * np.sin(TAU * 4.8 * t) * np.clip(t / 0.4 - 0.4, 0, 1)
    phase = TAU * np.cumsum(freq * vibrato) / RATE
    tone = np.sin(phase) + 0.22 * np.sin(2 * phase) + 0.06 * np.sin(3 * phase)
    tone += 0.025 * noise(rng, length, freq, freq * 3)
    release = min(0.16, length / 3)
    return tone * np.clip(t / 0.07, 0, 1) * np.clip((length - t) / release, 0, 1)


def pad(freq, length):
    """Acorde de fundo: três vozes levemente desafinadas que entram e saem devagar."""
    t = times(length)
    tone = sum(np.sin(TAU * freq * n * d * t + n) / n ** 2 for n in (1, 2, 3) for d in (0.997, 1, 1.0035))
    edge = min(1.4, length / 2)
    return tone * np.sin(np.pi / 2 * np.clip(t / edge, 0, 1)) ** 2 * np.sin(np.pi / 2 * np.clip((length - t) / edge, 0, 1)) ** 2


def melody(track, text, beat, play, gain, start=0.0):
    """Toca notas no formato nota:tempos; o traço é silêncio."""
    at = start
    for token in text.split():
        note, beats = token.split(":")
        length = float(beats) * beat
        if note != "-":
            add(track, gain * play(pitch_of(note), length), at)
        at += length
    return at


CHORDS = {
    "D": ["D3", "A3", "D4", "F#4"], "A": ["A2", "E3", "A3", "C#4"], "Bm": ["B2", "F#3", "B3", "D4"],
    "G": ["G2", "D3", "G3", "B3"], "Em": ["E3", "G3", "B3", "E4"], "F#m": ["F#2", "C#3", "F#3", "A3"],
    "Am": ["A2", "E3", "A3", "C4"], "F": ["F2", "C3", "F3", "A3"], "C": ["C3", "G3", "C4", "E4"],
    "Dm": ["D3", "A3", "D4", "F4"], "B7": ["B2", "F#3", "A3", "D#4"],
}


def day(rng):
    """Violão dedilhado e flauta em ré maior: manhã na ilha."""
    beat = 60 / 74
    chords = ("D A Bm G D A G G " "D A Bm G Em A D D " "Bm G D A Bm G Em A " "D A Bm G G A D D").split()
    track = np.zeros(int((len(chords) * 4 * beat + 3) * RATE))
    for bar, name in enumerate(chords):
        notes = [pitch_of(n) for n in CHORDS[name]]
        at = bar * 4 * beat
        for i, k in enumerate((0, 1, 2, 3, 2, 1, 2, 1)):
            add(track, 0.30 * rng.uniform(0.85, 1.05) * guitar(notes[k], 2.2), at + i * beat / 2 + rng.uniform(0, 0.012))
        for f in notes[1:]:
            add(track, 0.028 * pad(f, 4 * beat + 1.2), at)
    first = ("F#4:1.5 E4:.5 D4:1 A4:1 C#5:1.5 B4:.5 A4:2 B4:1 A4:.5 F#4:.5 D4:2 E4:1 F#4:1 G4:2 "
             "F#4:1.5 E4:.5 D4:1 A4:1 C#5:1.5 D5:.5 E5:2 D5:1.5 B4:.5 G4:2 A4:3 -:1 ")
    second = ("F#4:1.5 E4:.5 D4:1 A4:1 C#5:1.5 B4:.5 A4:2 B4:1 A4:.5 F#4:.5 D4:2 E4:1 F#4:1 G4:2 "
              "G4:1.5 F#4:.5 E4:1 B4:1 A4:1.5 G4:.5 E4:2 D4:4 -:4 ")
    middle = ("D5:2 C#5:1 B4:1 B4:3 A4:1 A4:2 F#4:1 A4:1 E4:3 -:1 "
              "D5:2 C#5:1 B4:1 D5:2 E5:2 G5:1.5 F#5:.5 E5:1 B4:1 C#5:3 -:1 ")
    ending = ("F#4:1.5 E4:.5 D4:1 A4:1 C#5:1.5 B4:.5 A4:2 B4:1 A4:.5 F#4:.5 D4:2 G4:1 A4:1 B4:2 "
              "B4:1.5 A4:.5 G4:1 D5:1 C#5:1.5 B4:.5 A4:1 E4:1 D4:6 -:2")
    # Na primeira volta a flauta espera quatro compassos de violão.
    lead = first.split()
    beats = 0.0
    while beats < 16:
        beats += float(lead.pop(0).split(":")[1])
    melody(track, " ".join(lead) + " " + second + middle + ending, beat, lambda f, s: flute(rng, f, s * 0.97), 0.24, beats * beat)
    save("music_day", soften(reverb(rng, track, 2.4, 0.32), 0.01, 2.5), rms=0.10)


def night(rng):
    """Acordes longos e poucas notas de caixinha em lá menor: a volta da fogueira."""
    beat = 60 / 58
    chords = "Am F C G Am F Dm Em Am F C G F G Am Am".split()
    track = np.zeros(int((len(chords) * 4 * beat + 4) * RATE))
    for bar, name in enumerate(chords):
        notes = [pitch_of(n) for n in CHORDS[name]]
        for f in notes:
            add(track, 0.10 * pad(f, 4 * beat + 2), max(0, bar * 4 * beat - 0.6))
        add(track, 0.22 * guitar(notes[0], 3.5), bar * 4 * beat)
        add(track, 0.13 * guitar(notes[2], 3.0), (bar * 4 + 2) * beat)
    tune = ("-:4 A4:1 C5:1 E5:2 -:1 G4:1 C5:2 D5:3 -:1 E5:1 D5:1 C5:2 -:1 A4:1 F4:2 A4:2 D5:2 B4:3 -:1 "
            "E5:1.5 D5:.5 C5:2 A4:1 C5:1 F5:2 E5:2 G4:2 B4:1 D5:1 G5:2 A5:1 G5:1 F5:2 D5:1 B4:1 G4:2 A4:4 -:4")
    melody(track, tune, beat, lambda f, s: soften(bell(f, 3.2, 0.18)), 0.26)
    save("music_night", soften(reverb(rng, track, 3.4, 0.5), 0.01, 3.0), rms=0.085)


def winter(rng):
    """Valsa lenta em mi menor, com sinos: neve caindo."""
    beat = 60 / 76
    chords = ("Em C G B7 Em C Am B7 " "G D Em C Am Em B7 B7 " "Em C G B7 Am B7 Em Em").split()
    track = np.zeros(int((len(chords) * 3 * beat + 4) * RATE))
    for bar, name in enumerate(chords):
        notes = [pitch_of(n) for n in CHORDS[name]]
        at = bar * 3 * beat
        add(track, 0.26 * guitar(notes[0] / (2 if name in ("Em", "C", "D") else 1), 2.6), at)
        for i in (1, 2):
            for f in notes[1:]:
                add(track, 0.075 * guitar(f, 1.6), at + i * beat + rng.uniform(0, 0.015))
        for f in notes[1:]:
            add(track, 0.045 * pad(f, 3 * beat + 1.6), at)
    tune = ("-:3 -:3 B4:2 D5:1 D#5:2 B4:1 E5:2 G5:1 E5:2 C5:1 A4:1 C5:1 E5:1 D#5:3 "
            "D5:2 B4:1 A4:2 F#4:1 G4:1 B4:1 E5:1 G5:2 E5:1 C5:2 A4:1 B4:2 G4:1 F#4:3 B4:3 "
            "E5:2 G5:1 E5:2 C5:1 B4:1 D5:1 G5:1 F#5:2 D#5:1 E5:1 C5:1 A4:1 B4:2 D#5:1 E5:3 -:3")
    melody(track, tune, beat, lambda f, s: soften(bell(f, 2.6, 0.28)), 0.24)
    save("music_winter", soften(reverb(rng, track, 3.0, 0.45), 0.01, 3.0), rms=0.085)


def dawn(rng):
    """Tema da abertura, em ré: notas graves que se abrem devagar e uma flauta sozinha, como quem avista terra."""
    beat = 60 / 56
    chords = "Dm Dm F C Dm Am F G Dm F C Am F C G A".split()
    track = np.zeros(int((len(chords) * 4 * beat + 5) * RATE))
    for bar, name in enumerate(chords):
        notes = [pitch_of(n) for n in CHORDS[name]]
        at = bar * 4 * beat
        add(track, 0.30 * pad(notes[0] / 2, 4 * beat + 2.4), max(0, at - 0.8))
        rise = min(1, 0.35 + bar / 10)
        for f in notes:
            add(track, 0.12 * rise * pad(f, 4 * beat + 2.4), max(0, at - 0.8))
        if bar >= 2:
            for i, f in enumerate((notes[0], notes[1], notes[2], notes[3], notes[2], notes[1])):
                add(track, 0.13 * guitar(f, 2.8), at + i * beat * 2 / 3 + rng.uniform(0, 0.012))
    tune = ("-:4 -:4 -:4 -:4 A4:3 D5:1 E5:2 C5:2 A4:3 G4:1 B4:4 D5:3 E5:1 F5:2 A5:2 G5:3 E5:1 C5:2 E5:2 "
            "F5:3 E5:1 C5:2 G4:2 B4:2 D5:2 C#5:4")
    melody(track, tune, beat, lambda f, s: flute(rng, f, s * 0.98), 0.2)
    save("music_title", soften(reverb(rng, track, 4.0, 0.6), 0.6, 4.0), rms=0.09)


# --- Vozes -------------------------------------------------------------------------------------

def murmurs(rng):
    """Fala sem palavras: poucas sílabas, só com o tom e a cor das vogais."""
    vowels = [(700, 1150), (480, 1700), (330, 2100), (500, 900), (360, 750)]
    for name, base, size in (("murmur_low", 112, 1.0), ("murmur_high", 196, 1.14)):
        for i in range(3):
            syllables = 3 + i
            track = np.zeros(int((syllables * 0.24 + 0.3) * RATE))
            at = 0.0
            for k in range(syllables):
                length = rng.uniform(0.13, 0.24)
                t = times(length)
                # A frase desce no fim.
                freq = base * (1.12 - 0.2 * k / syllables) * rng.uniform(0.94, 1.07) * (1 + 0.04 * np.sin(np.pi * t / length))
                phase = np.cumsum(freq) / RATE
                (a1, a2), (b1, b2) = (vowels[rng.integers(5)] for _ in range(2))
                x = t / length
                low, high = (a1 + (b1 - a1) * x) * size, (a2 + (b2 - a2) * x) * size
                voice = np.zeros(len(t))
                for n in range(1, int(3000 / base)):
                    f = freq * n
                    gain = 1 / (1 + ((f - low) / 110) ** 2) + 0.45 / (1 + ((f - high) / 160) ** 2) + 0.04
                    voice += gain / n ** 0.4 * np.sin(TAU * n * phase)
                voice += 0.12 * noise(rng, length, 300, 2500)
                add(track, voice * np.sin(np.pi * np.clip(x, 0, 1)) ** 0.7 * (1 - 0.35 * k / syllables), at)
                at += length + rng.uniform(0.0, 0.07)
            save(f"{name}_{i}", soften(track), peak=0.45)


def coins(rng):
    """Duas ou três moedas que caem uma sobre a outra."""
    for i in range(3):
        track = np.zeros(int(0.5 * RATE))
        at = 0.0
        for k in range(2 + i % 2):
            ring = knock(rng, [(3150, 1, 0.05), (4720, 0.7, 0.035), (7300, 0.4, 0.02)], 0.25, 0.25, 3000, 9000)
            add(track, ring * (1 - 0.25 * k), at)
            at += rng.uniform(0.06, 0.11)
        save(f"coins_{i}", soften(track), peak=0.35)


def writing(rng):
    """Carvão que risca a folha: dois ou três traços curtos e secos."""
    for i in range(3):
        track = np.zeros(int(0.7 * RATE))
        at = 0.02
        for _ in range(2 + i % 2):
            length = rng.uniform(0.09, 0.2)
            x = np.linspace(0, 1, int(length * RATE))
            grain = 0.6 + 0.4 * np.sin(2 * np.pi * rng.uniform(38, 60) * x * length)
            add(track, noise(rng, length, 1800, 6500)[:len(x)] * grain * np.sin(np.pi * x) ** 0.6, at)
            at += length + rng.uniform(0.03, 0.08)
        save(f"write_{i}", soften(track), peak=0.22)


# --- Sinais: sons que dizem algo ---------------------------------------------------------------

def voice(rng, pitch, tones, length, breath=0.12):
    """Voz sustentada em uma vogal; pitch é a altura em cada instante, e tones, as duas cores da vogal."""
    t = times(length)
    phase = np.cumsum(pitch) / RATE
    track = np.zeros(len(t))
    for n in range(1, int(3600 / pitch.min())):
        f = pitch * n
        gain = 1 / (1 + ((f - tones[0]) / 130) ** 2) + 0.5 / (1 + ((f - tones[1]) / 190) ** 2) + 0.03
        track += gain / n ** 0.4 * np.sin(TAU * n * phase)
    return track + breath * noise(rng, length, 400, 3500)


def alerts(rng):
    """Problema desce, em madeira; perigo bate grave, como tambor. Os sinos da novidade sobem."""
    problem = np.zeros(int(1.0 * RATE))
    for at, f in ((0.0, 466), (0.2, 330)):
        add(problem, knock(rng, [(f, 1, 0.11), (f * 2.7, 0.35, 0.04), (f * 0.5, 0.4, 0.08)], 0.6, 0.12, 600, 3000), at)
    save("problem", soften(reverb(rng, problem, 0.7, 0.25), 0.001, 0.2), peak=0.5)

    danger = np.zeros(int(1.5 * RATE))
    for at, gain in ((0.0, 1.0), (0.17, 0.8), (0.5, 1.0), (0.67, 0.8)):
        t = times(0.6)
        skin = np.sin(TAU * np.cumsum(82 + 60 * decay(t, 0.03)) / RATE) * decay(t, 0.13)
        skin += (0.5 * np.sin(TAU * 196 * t) + 0.35 * np.sin(TAU * 415 * t)) * decay(t, 0.07) + 0.3 * noise(rng, 0.6, 300, 2200) * decay(t, 0.02)
        add(danger, gain * skin, at)
    save("danger", soften(reverb(rng, np.tanh(1.4 * danger), 0.8, 0.25), 0.001, 0.2), peak=0.45)


def voices(rng):
    """Riso e discussão, sem palavras, na voz grave e na aguda."""
    for name, base, size in (("low", 118, 1.0), ("high", 205, 1.14)):
        for i in range(3):
            laugh = np.zeros(int(1.5 * RATE))
            at, count = 0.0, 4 + i
            for k in range(count):
                length = rng.uniform(0.1, 0.13)
                t = times(length)
                pitch = base * (1.75 - 0.6 * k / count) * rng.uniform(0.96, 1.05) * (1 + 0.1 * np.sin(np.pi * t / length))
                add(laugh, 0.18 * noise(rng, 0.05, 700, 3500) * np.sin(np.pi * times(0.05) / 0.05), at)
                add(laugh, voice(rng, pitch, (760 * size, 1250 * size), length, 0.2) * np.sin(np.pi * t / length) ** 0.8 * (1 - 0.5 * k / count), at + 0.035)
                at += length + 0.06
            save(f"laugh_{name}_{i}", soften(laugh), peak=0.45)

            argue = np.zeros(int(1.6 * RATE))
            at = 0.0
            for k in range(4 + i):
                length = rng.uniform(0.09, 0.17)
                t = times(length)
                stress = 1.0 if k % 2 == 0 else 0.6
                pitch = base * (1.25 + 0.3 * stress) * rng.uniform(0.95, 1.08) * (1.1 - 0.25 * t / length)
                tones = [(700, 1150), (520, 1750), (560, 950)][rng.integers(3)]
                say = np.tanh(1.6 * voice(rng, pitch, (tones[0] * size, tones[1] * size), length, 0.25))
                add(argue, stress * say * np.minimum(1, t / 0.012) * decay(t, length), at)
                at += length + rng.uniform(0.02, 0.05)
            save(f"argue_{name}_{i}", soften(argue), peak=0.35)


def cluck(rng, start, end, length):
    t = times(length)
    x = t / length
    pitch = start * (end / start) ** x * (1 + 0.03 * np.sin(TAU * 34 * t))
    return voice(rng, pitch, (1050, 2300), length, 0.2) * np.sin(np.pi * x ** 0.6) ** 1.2


def beasts(rng):
    """Galinhas e porcos, à vontade e assustados."""
    for i in range(3):
        calm = np.zeros(int(1.2 * RATE))
        at = 0.0
        for _ in range(2 + i):
            add(calm, 0.7 * cluck(rng, rng.uniform(520, 600), rng.uniform(360, 420), rng.uniform(0.06, 0.09)), at)
            at += rng.uniform(0.13, 0.22)
        if i == 2:
            add(calm, cluck(rng, 430, 760, 0.3), at)
        save(f"cluck_{i}", soften(calm), peak=0.3)

        scared = np.zeros(int(1.5 * RATE))
        at = 0.0
        for _ in range(5 + i):
            add(scared, cluck(rng, rng.uniform(760, 860), rng.uniform(560, 640), 0.06), at)
            at += rng.uniform(0.075, 0.1)
        add(scared, 1.2 * cluck(rng, 620, 1050, 0.36), at)
        save(f"cluck_alarm_{i}", soften(scared), peak=0.5)

        calm = np.zeros(int(0.9 * RATE))
        at = 0.0
        for _ in range(1 + i % 2 + 1):
            length = rng.uniform(0.14, 0.24)
            t = times(length)
            snort = np.tanh(2.5 * np.sin(TAU * np.cumsum(rng.uniform(74, 92) * (1.15 - 0.3 * t / length)) / RATE))
            add(calm, (snort * 0.6 + 0.6 * noise(rng, length, 180, 900)) * (0.6 + 0.4 * np.sin(TAU * 31 * t)) * np.sin(np.pi * t / length), at)
            at += length + rng.uniform(0.05, 0.12)
        save(f"grunt_{i}", soften(calm), peak=0.35)

        length = 0.55 + 0.1 * i
        t = times(length)
        pitch = np.interp(t / length, [0, 0.2, 0.7, 1], [480, 900, 820, 420]) * (1 + 0.04 * np.sin(TAU * 27 * t))
        squeal = np.tanh(1.8 * voice(rng, pitch, (1400, 2700), length, 0.3)) * np.sin(np.pi * t / length) ** 0.5
        save(f"grunt_alarm_{i}", soften(squeal), peak=0.38)


def snow(rng):
    """Passo na neve: a crosta que cede em muitos grãos."""
    for i in range(3):
        track = 0.35 * swish(rng, 0.2, 900, 5200)
        for _ in range(26):
            t = times(0.012)
            grain = noise(rng, 0.012, 1500, 7500) * decay(t, 0.003)
            add(track, rng.uniform(0.2, 1.1) * grain, 0.02 + 0.13 * rng.beta(1.6, 2.4))
        save(f"snow_{i}", soften(track), peak=0.3)


def seafaring(rng):
    """O barco da história: madeira que range, o mastro que parte e o trovão."""
    for i in range(3):
        length = 1.1 + 0.25 * i
        t = times(length)
        x = t / length
        # A madeira prende e solta: estalos cada vez mais juntos, e depois mais espaçados.
        pace = np.interp(x, [0, 0.35, 0.7, 1], [16, 46 + 9 * i, 34, 12]) * (1 + 0.06 * np.sin(TAU * 3.1 * t))
        phase = np.cumsum(pace) / RATE
        pulse = np.maximum(0, 1 - 9 * (phase % 1)) ** 2
        body = sum(g * np.sin(TAU * f * (1 + 0.05 * np.sin(np.pi * x)) * t) for f, g in ((210 + 25 * i, 1), (395, 0.7), (760, 0.35)))
        creak = pulse * (body + 0.5 * noise(rng, length, 300, 2600)) * np.sin(np.pi * x) ** 0.8
        save(f"creak_{i}", soften(reverb(rng, creak, 0.5, 0.25), 0.02, 0.2), peak=0.3)

    crack = np.zeros(int(2.4 * RATE))
    for at, gain in ((0.0, 0.5), (0.16, 0.35), (0.42, 1.0), (0.5, 0.6), (0.63, 0.4)):
        add(crack, gain * knock(rng, [(95, 1, 0.12), (240, 0.8, 0.06), (610, 0.5, 0.04), (1500, 0.3, 0.02)], 0.6, 1.2, 500, 7000), at)
    fall = swish(rng, 1.4, 200, 1800) * 0.25
    add(crack, fall, 0.7)
    save("crack", soften(reverb(rng, crack, 1.2, 0.35), 0.001, 0.3), peak=0.75)

    for i in range(2):
        length = 4.6 + i
        t = times(length)
        rumble = noise(rng, length, 28, 170, -0.4) * decay(t, 1.3) * (0.55 + 0.45 * swell(rng, length, (3, 5, 9)))
        rumble += 0.5 * noise(rng, length, 200, 2200, -0.5) * decay(t, 0.16 + 0.1 * i) * np.minimum(1, t / 0.01)
        save(f"thunder_{i}", soften(reverb(rng, rumble, 1.5, 0.5), 0.004, 0.8), peak=0.7)


if __name__ == "__main__":
    # Cada grupo tem a própria semente: mexer em um não muda os outros.
    for seed, make in enumerate((sea, rain, wind, fire, crickets, birds, actions, day, night, winter, dawn, murmurs, coins, writing, alerts, voices, beasts, snow, seafaring)):
        make(np.random.default_rng(seed))
