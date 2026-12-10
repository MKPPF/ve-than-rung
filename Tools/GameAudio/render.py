"""Render the archived procedural soundtrack from version 5.2.1."""

import argparse
from dataclasses import dataclass
from pathlib import Path
import subprocess
import tempfile
import wave

import numpy as np


RATE = 48000
TAU = 2 * np.pi
ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Temp/LegacyGameAudio"
RIFF = {
    "A": ((0, 0, 1.25), (1.5, 1, .38), (2, 3, .82), (3.25, 4, .55)),
    "B": ((.5, 6, .8), (1.5, 4, .85), (2.75, 3, .45), (3.25, 1, .50)),
    "C": ((1, 0, 1.1), (2.75, 1, .42), (3.25, 3, .55)),
    "D": ((0, 4, 1.2), (1.75, 3, .45), (2.5, 1, .48), (3.25, 0, .55)),
    "E": ((0, 0, .48), (.75, 0, .4), (1.5, 2, .43), (2, 3, .63), (3.25, 1, .48)),
    "F": ((0, 3, .42), (.75, 4, .44), (1.5, 6, .44), (2.25, 4, .45), (3.25, 2, .50)),
    "G": ((1.5, 4, .65), (2.5, 5, .82), (3.5, 4, .36)),
    "H": ((0, 1, 1.), (1.5, 0, .68), (2.75, -1, .42)),
}


@dataclass(frozen=True)
class Theme:
    bpm: int
    tonic: int
    scale: tuple
    progression: tuple
    phrase: str
    instruments: tuple
    intensity: float


PENTATONIC = (0, 2, 5, 7, 9)
MINOR = (0, 2, 3, 5, 7, 8, 10)
PHRYGIAN = (0, 1, 3, 5, 7, 8, 10)
THEMES = {
    "Menu": Theme(72, 62, PENTATONIC, (0, -2, -1, -3), "ABDCCADB", ("flute", "lute", "bow"), .28),
    "Lobby": Theme(86, 65, PENTATONIC, (0, -3, -1, -2), "ACDBGABH", ("lute", "wood", "flute"), .37),
    "Exploration": Theme(90, 62, MINOR, (0, -2, -3, -1), "ABEHCDFB", ("flute", "lute", "bow"), .56),
    "Boss": Theme(122, 55, PHRYGIAN, (0, 0, -1, 1), "EFFGEDFE", ("bow", "wood", "bow"), 1.0),
    "Cave": Theme(64, 57, MINOR, (0, -3, -1, -2), "C H C A ", ("wood", "flute", "bow"), .24),
    "Rift": Theme(102, 54, PHRYGIAN, (0, 1, -2, -1), "EGFHCFEG", ("bow", "lute", "wood"), .77),
}


def clock(seconds):
    return np.arange(round(seconds * RATE)) / RATE


def sine(phase):
    return np.sin(TAU * phase)


def midi(note):
    return 440 * 2 ** ((note - 69) / 12)


def step(theme, degree):
    octave, index = divmod(degree, len(theme.scale))
    return theme.tonic + theme.scale[index] + 12 * octave


def edge(t, attack=.012, release=.05):
    return np.minimum(1, t / attack) * np.clip((len(t) / RATE - t) / release, 0, 1)


def noise(t, rng, low=0, high=15000):
    frequencies = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum = np.fft.rfft(rng.standard_normal(len(t)))
    low_pass = 1 / (1 + (frequencies / high) ** 6)
    high_pass = 1 if low == 0 else frequencies / np.hypot(frequencies, low)
    signal = np.fft.irfft(spectrum * low_pass * high_pass, len(t))
    return signal / (signal.std() + 1e-12)


def instrument(name, note, duration, rng):
    t = clock(duration)
    frequency = midi(note)
    p = frequency * t + rng.uniform(-.08, .08)
    if name == "flute":
        p += .046 * sine(4.7 * t) * np.minimum(t * 4, 1)
        voice = sine(p) + .22 * sine(p * 2) + .075 * sine(p * 3)
        breath = noise(t, rng, 900, 4500) * .033
        return (voice + breath) * edge(t, .07, .14) * (.84 + .16 * sine(t * 2.1 + .2))
    if name == "lute":
        voice = .74 * sine(p) + .32 * sine(p * 2.003) * np.exp(-t * 2.8)
        voice += .20 * sine(p * 3.006) * np.exp(-t * 6)
        voice += .05 * sine(p * 6.09) * np.exp(-t * 16)
        return voice * edge(t, .004, .11) * np.exp(-t * 2.4)
    if name == "wood":
        voice = sine(p) + .24 * sine(p * 2.77) * np.exp(-t * 6)
        voice += .10 * sine(p * 5.36) * np.exp(-t * 10)
        return voice * edge(t, .003, .09) * np.exp(-t * 3.2)
    p += sine(t * 4.1) * .027
    bowed = sine(p) + .41 * sine(p * 2) + .24 * sine(p * 3) + .13 * sine(p * 4)
    return bowed * edge(t, .20, .35) * (.89 + .11 * sine(t * 1.1))


def drum(frequency, duration, rng, dry=False):
    t = clock(duration)
    membrane = sine(frequency * t + 2.3 * (1 - np.exp(-t * 42)))
    membrane += .37 * sine(t * frequency * 1.61) * np.exp(-t * 11)
    skin = noise(t, rng, 180, 1500) * np.exp(-t * 44) * .27
    return (membrane + skin) * edge(t, .004, .07) * np.exp(-t * (14 if dry else 7))


def place(stereo, mono, seconds, gain, pan=0):
    start = round(RATE * seconds) % len(stereo)
    angle = (float(pan) + 1) * np.pi / 4
    levels = gain * np.array([np.cos(angle), np.sin(angle)])
    first = min(len(mono), len(stereo) - start)
    stereo[start:start + first] += mono[:first, None] * levels
    if first < len(mono):
        stereo[:len(mono) - first] += mono[first:, None] * levels


def room(signal, scale):
    rendered = signal.copy()
    for i, (delay, gain) in enumerate(((.053, .12), (.101, .18), (.157, .11), (.229, .092), (.331, .065), (.493, .04))):
        source = signal[:, ::-1] if i % 2 == 0 else signal
        rendered += np.roll(source, round(RATE * delay * scale), axis=0) * gain
    return rendered


def music(theme, seed):
    rng = np.random.default_rng(seed)
    beat = 60 / theme.bpm
    mix = np.zeros((round(64 * beat * RATE), 2), dtype=np.float32)
    lead, pick, pad = theme.instruments
    for bar in range(16):
        start = bar * 4
        root = theme.progression[(bar // 2) % len(theme.progression)]
        change = bar >= 8
        chord = (root, root + 2, root + 4) if len(theme.scale) == 7 else (root, root + 1, root + 3)
        for i, degree in enumerate(chord):
            at = start + .07 * i
            n = step(theme, degree) - 12
            place(mix, instrument(pad, n, 3.95 * beat, rng), at * beat, .047 if i else .068, (-.43, .44, .22)[i])
        bass_degree = root - (0 if not change or bar % 2 == 0 else 1)
        for offset in (0, 2.5) if theme.intensity > .35 else (0,):
            place(mix, instrument("lute", step(theme, bass_degree) - 24, 1.45 * beat, rng),
                  (start + offset) * beat, .12 - .029 * offset, -.02)
        arpeggio = (0, .75, 1.5, 2.5, 3.25) if theme.intensity > .35 else (.5, 1.75, 3.25)
        for i, offset in enumerate(arpeggio):
            degree = chord[(i + (bar % 2)) % len(chord)]
            n = step(theme, degree) + (12 if i % 4 == 3 else 0)
            place(mix, instrument(pick, n, 1.2 * beat, rng),
                  (start + offset + rng.uniform(-.014, .014)) * beat, .082 - .008 * (i % 2), (-.52, .46)[i % 2])
        phrase = theme.phrase[bar % len(theme.phrase)]
        if phrase != " ":
            for i, (at, degree, sustain) in enumerate(RIFF[phrase]):
                if change and bar % 3 == 0 and i == 0:
                    degree += 2
                if theme.intensity > .7 and lead == "bow":
                    degree -= 2
                n = step(theme, degree)
                place(mix, instrument(lead, n, (sustain + .11) * beat, rng), (start + at) * beat,
                      .155 if theme.intensity < .7 else .18, -.15 if bar % 2 == 0 else .16)
                if change and i % 2 == 0:
                    place(mix, instrument(pick, n + 12, .7 * beat, rng), (start + at + .28) * beat, .042, .7)
        if theme.intensity >= .35:
            offsets = (0, 1.5, 2.5, 3.5) if theme.intensity > .7 else (0, 2.5)
            for i, at in enumerate(offsets):
                place(mix, drum(73 if i % 2 == 0 else 111, .38, rng, i % 2 != 0),
                      (start + at) * beat, (.27 if i == 0 else .15) * theme.intensity, -.21 + i * .11)
        if theme.intensity > .5 and bar % 4 == 3:
            place(mix, drum(51, .8, rng), (start + 3.75) * beat, .24 * theme.intensity)
    return room(mix, 1.2 if theme.intensity < .35 else .85)


def chirp(t, first, last, duration):
    return sine(first * t + (last - first) * t ** 2 / (2 * duration))


def ambience(name, seed, length=32):
    rng = np.random.default_rng(seed)
    t = clock(length)
    mix = np.zeros((len(t), 2), dtype=np.float32)
    first, last = {"Forest": (145, 1600), "Cave": (80, 680), "Rift": (220, 1200)}[name]
    for channel in range(2):
        wind = noise(t, rng, first, last) * .068
        movement = 1 + .22 * sine(t / length * 3 + .25 * channel)
        body = noise(t, rng, 42, 265) * .021
        mix[:, channel] = wind * movement + body
    if name == "Forest":
        for at, pan in ((1.2, -.65), (6.4, .7), (13.1, .35), (21.4, -.5), (29.8, .63)):
            for j in range(int(rng.integers(2, 5))):
                time = clock(.18)
                hz = rng.uniform(1350, 2300)
                bird = chirp(time, hz, hz + 850, .18) + .19 * chirp(time, hz * 2, hz * 2 + 500, .18)
                place(mix, bird * edge(time, .016, .077), at + .175 * j, .16, pan)
    elif name == "Cave":
        for at in (1.16, 4.36, 8.4, 10.6, 16.2, 24, 28.71, 29.15):
            time = clock(.39)
            hz = rng.uniform(370, 525)
            drop = chirp(time, hz + 380, hz, .39) + .25 * chirp(time, hz * 2, hz, .39)
            place(mix, drop * edge(time, .003, .1) * np.exp(-time * 20), at, .16, rng.uniform(-.9, .9))
    else:
        for i, frequency in enumerate((55, 82.5, 103.125, 154.6875)):
            cycles = round(frequency * length)
            wavelet = sine(cycles * t / length + .19 * sine(t / length * (3 + i)))
            mix[:, i % 2] += wavelet * (.018 + .015 * sine(t / length * (i + 1)))
        for at in (1, 6.75, 15.1, 21, 25.5, 29.25):
            time = clock(1.25)
            coil = chirp(time, 117, 433, 1.25) * edge(time, .48, .55)
            place(mix, coil, at, .086, rng.uniform(-.65, .65))
    return room(mix, 1.3 if name == "Cave" else .85)


def chime(notes, length, spacing, rng, name="wood"):
    result = np.zeros(round(length * RATE))
    for index, note in enumerate(notes):
        start = round(index * spacing * RATE)
        remaining = (len(result) - start) / RATE
        if remaining <= 0:
            break
        hit = instrument(name, note, remaining, rng)
        result[start:start + len(hit)] += hit * (1 - .1 * (index % 2))
    return result


def footsteps(surface, variant, rng):
    t = clock(.28 if surface == "Water" else .20)
    thud = drum(78 + 9 * variant, len(t) / RATE, rng, True)
    if surface == "Water":
        bubbles = chirp(t, 520 + 130 * variant, 1070, len(t) / RATE) * np.exp(-t * 16)
        signal = noise(t, rng, 800, 5100) * np.exp(-t * 15) * .59 + bubbles * .21 + thud * .14
    elif surface == "Stone":
        clack = chirp(t, 1250 + 190 * variant, 900, len(t) / RATE) * np.exp(-t * 42)
        signal = noise(t, rng, 380, 5100) * np.exp(-t * 42) * .39 + clack * .29 + thud * .46
    else:
        high = 4200 if surface == "Grass" else 2100
        low = 830 if surface == "Grass" else 220
        texture = noise(t, rng, low, high)
        texture *= np.exp(-t * 25) + .47 * np.exp(-((t - .054) / .026) ** 2)
        signal = texture * .35 + thud * (.34 if surface == "Grass" else .48)
    return signal * edge(t, .004, .045)


def impact(length, frequency, rng, grain=2600, bright=.25):
    t = clock(length)
    knock = drum(frequency, length, rng)
    crackle = noise(t, rng, grain * .25, grain) * np.exp(-t * 24)
    return (knock * .68 + crackle * bright) * edge(t, .003, .04)


def sweep(length, low, high, rng, tone=.20):
    t = clock(length)
    speed = chirp(t, low, high, length) * tone
    gust = noise(t, rng, 680, 4800) * (.62 + .38 * sine(t * 18))
    return (speed + gust * .56) * edge(t, length * .27, length * .66)


def effect(name, rng):
    hits = {
        "Player_Hit": (.30, 118, 2500, .46),
        "Enemy_Hit": (.24, 158, 2750, .38),
        "Enemy_Attack": (.28, 96, 3400, .66),
        "Enemy_Death": (.52, 76, 1840, .43),
        "Enemy_Boss": (.76, 55, 1480, .40),
        "Skill_R": (.59, 71, 3100, .54),
        "Skill_F": (.48, 102, 5100, .7),
    }
    tunes = {
        "UI_Click": ((76,), .11, .05, "wood"),
        "Pickup_Gold": ((81, 88), .27, .052, "wood"),
        "Pickup_Equipment": ((69, 74, 81), .42, .067, "lute"),
        "Player_LevelUp": ((69, 74, 77, 81, 86), 1.13, .105, "wood"),
        "Enemy_Notice": ((58, 64), .29, .09, "lute"),
        "Enemy_Elite": ((51, 58, 63), .59, .11, "bow"),
        "Game_Over": ((64, 62, 57, 52), 1.52, .21, "wood"),
    }
    if name in hits:
        duration, hz, grain, bright = hits[name]
        return impact(duration, hz, rng, grain, bright)
    if name in tunes:
        notes, duration, spacing, timbre = tunes[name]
        return chime(notes, duration, spacing, rng, timbre)
    if name == "Player_SwordSwing":
        return sweep(.21, 790, 220, rng) + .18 * impact(.21, 353, rng, 5400, .70)
    if name == "Player_Crossbow":
        return .8 * impact(.27, 269, rng, 6300, .68) + .46 * chime((83,), .27, .08, rng)
    if name == "Player_StoneStrike":
        return impact(.21, 86, rng, 1900, .61) + .24 * sweep(.21, 230, 94, rng, .18)
    if name == "Player_Dodge":
        return sweep(.26, 240, 106, rng, .12)
    if name == "Skill_Q":
        return sweep(.44, 123, 350, rng, .34) + .41 * impact(.44, 105, rng, 2600)
    if name == "Skill_E":
        return sweep(.38, 720, 1810, rng, .18) + .54 * chime((84, 88, 91), .38, .044, rng)
    if name == "Chest_Open":
        return impact(.61, 109, rng) * .62 + chime((69, 74, 81), .61, .07, rng, "lute")
    if name == "Portal_Travel":
        return sweep(.98, 180, 610, rng, .15) + chime((57, 62, 69, 74), .98, .11, rng, "flute") * .68
    raise ValueError(f"Unknown effect: {name}")


def normalize(signal, target, peak):
    rms = np.sqrt(np.mean(np.square(signal, dtype=np.float64)))
    multiplier = min(target / max(rms, 1e-8), peak / max(np.max(np.abs(signal)), 1e-8))
    return signal * multiplier


def wav(path, signal):
    pcm = (np.clip(signal, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as out:
        out.setnchannels(1 if signal.ndim == 1 else signal.shape[1])
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(pcm.tobytes())


def ogg(path, signal):
    with tempfile.TemporaryDirectory() as temporary:
        source = Path(temporary) / "loop.wav"
        wav(source, signal)
        subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", str(source),
                        "-c:a", "libvorbis", "-q:a", "5", str(path)], check=True)


def render(output, preview):
    output.mkdir(parents=True, exist_ok=True)
    excerpts = []
    for index, (name, theme) in enumerate(THEMES.items()):
        signal = normalize(music(theme, 2783 + index), .086, .46)
        ogg(output / f"Music_{name}.ogg", signal)
        excerpt = signal[3 * RATE:10 * RATE].copy()
        excerpt *= edge(clock(7), .14, .42)[:, None]
        excerpts.append(excerpt)
        print("Music", name, flush=True)
    for index, name in enumerate(("Forest", "Cave", "Rift")):
        signal = normalize(ambience(name, 4721 + index), .053, .31)
        ogg(output / f"Ambient_{name}.ogg", signal)
        print("Ambient", name, flush=True)
    for index, surface in enumerate(("Grass", "Dirt", "Stone", "Water")):
        for variant, suffix in enumerate(("", "_02")):
            signal = footsteps(surface, variant, np.random.default_rng(733 + index * 10 + variant))
            wav(output / f"Footstep_{surface}{suffix}.wav", normalize(signal, .085, .42))
    names = (
        "Player_SwordSwing", "Player_Hit", "Player_LevelUp", "Pickup_Gold", "Pickup_Equipment",
        "Skill_Q", "Skill_E", "Skill_R", "Skill_F", "Enemy_Notice", "Enemy_Attack", "Enemy_Hit",
        "Enemy_Death", "Enemy_Elite", "Enemy_Boss", "UI_Click", "Chest_Open", "Portal_Travel",
        "Player_Dodge", "Game_Over", "Player_Crossbow", "Player_StoneStrike",
    )
    for index, name in enumerate(names):
        signal = effect(name, np.random.default_rng(7248 + index))
        wav(output / f"{name}.wav", normalize(signal, .125, .63))
    if preview:
        preview.parent.mkdir(parents=True, exist_ok=True)
        pause = np.zeros((RATE // 4, 2), dtype=np.float32)
        ogg(preview, np.concatenate([part for excerpt in excerpts for part in (excerpt, pause)]))
    print(f"Rendered {len(THEMES) + 3} stereo loops and {8 + len(names)} sound effects.", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=OUTPUT)
    parser.add_argument("--preview", type=Path, help="Write a short OGG preview of the six tracks.")
    args = parser.parse_args()
    render(args.output, args.preview)


if __name__ == "__main__":
    main()
