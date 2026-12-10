"""Prepare the licensed recordings listed in Tools/GameAudio/README.md."""

import argparse
from pathlib import Path
import subprocess
from zipfile import ZipFile

import numpy as np


RATE = 48000
LOOPS = (
    ("Music_Menu", "menu.mp3", 0, None, 1.1, -19, ""),
    ("Music_Lobby", "town.mp3", 0, None, 0.8, -19, ""),
    ("Music_Exploration", "forest-bards.mp3", 0, None, 1.2, -19, ""),
    ("Music_Boss", "boss.wav", 0, None, 0, -18, ""),
    ("Music_Cave", "cave-theme.ogg", 0, None, 1.6, -20, ""),
    ("Music_Rift", "rift-moon.mp3", 0, None, 1.4, -20, ""),
    ("Ambient_Forest", "forest-birds.wav", 12, 110, 2.0, -28, "highpass=f=125,highshelf=f=3600:g=-3"),
    ("Ambient_Cave", "cave-bed.ogg", 0, None, 0, -29, "highpass=f=80"),
    ("Ambient_Rift", "wind1.wav", 0, None, 2.0, -29, "highpass=f=100,lowpass=f=2100"),
)
EFFECTS = (
    ("Footstep_Grass", "kenney-impact.zip/Audio/footstep_grass_001.ogg", .24),
    ("Footstep_Grass_02", "kenney-impact.zip/Audio/footstep_grass_004.ogg", .24),
    ("Footstep_Dirt", "steps.zip/mud02.ogg", .24),
    ("Footstep_Dirt_02", "steps.zip/gravel.ogg", .24),
    ("Footstep_Stone", "kenney-impact.zip/Audio/footstep_concrete_001.ogg", .23),
    ("Footstep_Stone_02", "kenney-impact.zip/Audio/footstep_concrete_004.ogg", .23),
    ("Footstep_Water", "effects-v2.zip/sfx100v2_footstep_wet_01.ogg", .28),
    ("Footstep_Water_02", "effects-v2.zip/sfx100v2_footstep_wet_02.ogg", .28),
    ("Player_SwordSwing", "bow.zip/battle_sound_effects/swish_2.wav", .34),
    ("Player_Crossbow", "bow.zip/battle_sound_effects/Bow.wav", .40),
    ("Player_StoneStrike", "kenney-impact.zip/Audio/impactMining_000.ogg", .35),
    ("Player_Hit", "kenney-impact.zip/Audio/impactPunch_medium_000.ogg", .28),
    ("Player_LevelUp", "bell.wav", .62),
    ("Pickup_Gold", "rubberduck-rpg.zip/item_coins_02.ogg", .30),
    ("Pickup_Equipment", "rubberduck-rpg.zip/item_gem_02.ogg", .34),
    ("Skill_Q", "rubberduck-rpg.zip/spell_fire_03.ogg", .52),
    ("Skill_E", "rubberduck-rpg.zip/spell_01.ogg", .37),
    ("Skill_R", "rubberduck-rpg.zip/spell_fire_05.ogg", .47),
    ("Skill_F", "rubberduck-rpg.zip/spell_02.ogg", .49),
    ("Enemy_Notice", "rubberduck-creatures.zip/breath.ogg", .30),
    ("Enemy_Attack", "rubberduck-creatures.zip/grunt_02.ogg", .38),
    ("Enemy_Hit", "rubberduck-rpg.zip/creature_hurt_01.ogg", .27),
    ("Enemy_Death", "rubberduck-rpg.zip/creature_die_01.ogg", .48),
    ("Enemy_Elite", "rubberduck-creatures.zip/monster_04.ogg", .55),
    ("Enemy_Boss", "rubberduck-creatures.zip/roar_02.ogg", .80),
    ("UI_Click", "kenney-interface.zip/Audio/click_003.ogg", .14),
    ("Chest_Open", "chest.wav", .74),
    ("Portal_Travel", "teleport.wav", .89),
    ("Player_Dodge", "bow.zip/battle_sound_effects/swish_3.wav", .29),
    ("Game_Over", "defeat.wav", 3.8),
    ("SwordSwingV3", "bow.zip/battle_sound_effects/swish_4.wav", .29),
    ("SwordContactV3", "kenney-impact.zip/Audio/impactMetal_light_000.ogg", .30),
)


def read_audio(library, name, channels, filtering):
    archive_name, separator, member = name.partition(".zip/")
    if separator:
        with ZipFile(library / (archive_name + ".zip")) as archive:
            payload = archive.read(member)
        input_path = "pipe:0"
    else:
        payload = None
        input_path = str(library / name)
    command = ["ffmpeg", "-v", "error", "-i", input_path, "-vn"]
    if filtering:
        command += ["-af", filtering]
    command += ["-ar", str(RATE), "-ac", str(channels), "-f", "f32le", "pipe:1"]
    decoded = subprocess.run(command, input=payload, capture_output=True, check=True)
    samples = np.frombuffer(decoded.stdout, dtype="<f4").reshape(-1, channels)
    if len(samples) == 0:
        raise ValueError(f"No samples in {name}")
    return samples.copy()


def normalize(samples, target_db, peak):
    rms = np.sqrt(np.mean(np.square(samples, dtype=np.float64)))
    maximum = np.max(np.abs(samples))
    if not np.isfinite(rms) or rms < 1e-5:
        raise ValueError("Missing or silent audio")
    gain = min(10 ** (target_db / 20) / rms, peak / maximum)
    return samples * gain


def loop_audio(samples, overlap):
    if not overlap:
        return samples
    frames = round(overlap * RATE)
    if 2 * frames >= len(samples):
        raise ValueError("Loop source is too short")
    fade = np.linspace(0, 1, frames, dtype=np.float32)[:, None]
    blended = samples[-frames:] * (1 - fade) + samples[:frames] * fade
    return np.concatenate((blended, samples[frames:-frames]))


def effect_audio(samples, length):
    audible = np.flatnonzero(np.abs(samples[:, 0]) >= np.max(np.abs(samples)) * .045)
    if audible.size == 0:
        raise ValueError("Sound effect is silent")
    start = max(0, audible[0] - RATE // 200)
    samples = samples[start:start + round(length * RATE)].copy()
    attack = min(round(.003 * RATE), len(samples) // 4)
    release = min(round(.075 * RATE), len(samples) // 4)
    if attack:
        samples[:attack] *= np.linspace(0, 1, attack, dtype=np.float32)[:, None]
    if release:
        samples[-release:] *= np.linspace(1, 0, release, dtype=np.float32)[:, None]
    return normalize(samples, -22, .53)


def encode(path, samples):
    codec = ["-c:a", "libvorbis", "-q:a", "5"] if path.suffix == ".ogg" else ["-c:a", "pcm_s16le"]
    command = ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE),
               "-ac", str(samples.shape[1]), "-i", "pipe:0", *codec, str(path)]
    subprocess.run(command, input=samples.astype("<f4").tobytes(), check=True)


def prepare(library, output, preview):
    output.mkdir(parents=True, exist_ok=True)
    excerpts = []
    for cue, name, start, end, overlap, loudness, filtering in LOOPS:
        samples = read_audio(library, name, 2, filtering)
        samples = samples[round(start * RATE):None if end is None else round(end * RATE)]
        samples = normalize(loop_audio(samples, overlap), loudness, .68)
        encode(output / (cue + ".ogg"), samples)
        if preview and cue.startswith("Music_"):
            excerpt = samples[3 * RATE:11 * RATE].copy()
            excerpt[:RATE // 3] *= np.linspace(0, 1, RATE // 3)[:, None]
            excerpt[-RATE // 2:] *= np.linspace(1, 0, RATE // 2)[:, None]
            excerpts.extend((excerpt, np.zeros((RATE // 3, 2), dtype=np.float32)))
        print(f"{cue}: {len(samples) / RATE:.2f}s", flush=True)
    for cue, name, duration in EFFECTS:
        samples = effect_audio(read_audio(library, name, 1, "highpass=f=65,lowpass=f=10500"), duration)
        encode(output / (cue + ".wav"), samples)
    if excerpts:
        preview.parent.mkdir(parents=True, exist_ok=True)
        encode(preview, np.concatenate(excerpts))
    print(f"Prepared {len(LOOPS)} loops and {len(EFFECTS)} sound effects.", flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("library", type=Path, help="Folder containing the source archives and recordings.")
    parser.add_argument("output", type=Path, help="Folder for converted sound files.")
    parser.add_argument("--preview", type=Path, help="Optional OGG with short excerpts from the six tracks.")
    args = parser.parse_args()
    prepare(args.library, args.output, args.preview)


if __name__ == "__main__":
    main()
