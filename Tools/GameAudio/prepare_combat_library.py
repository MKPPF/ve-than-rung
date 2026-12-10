"""Trim and balance weapon and skill cues from the credited audio libraries."""

import argparse
from pathlib import Path
import subprocess

import numpy as np

from prepare_library import RATE, effect_audio, encode, read_audio


JC = "jc-fantasy.7z/Fantasy SFX Pack Vol 1/Single_Fantasy SFX Pack Vol 1_"
WEAPONS = "medieval-weapons.7z/"
ROCK = "rocks.zip/"
FILTER = "highpass=f=75,lowpass=f=9300"

# Each export is cut from a separate associated source, with the transient left near zero.
CUES = {
    "Player_SwordSwing": (WEAPONS + "Katana Swing.wav", .26, FILTER),
    "Player_Crossbow": (WEAPONS + "Crossbow Shoot.wav", .145, FILTER),
    "Player_StoneStrike": (ROCK + "bfh1_rock_hit_01.ogg", .31, FILTER),
    "Player_MeleeImpact": (ROCK + "bfh1_metal_hit_02.ogg", .18, "highpass=f=100,lowpass=f=6100"),
    "Player_BoltImpact": (JC + "Bow_Arrow_Hit_01.wav", .25, FILTER),
    "Player_ShotRelease": (JC + "Electric Spell_Launch_03.wav", .23, FILTER),
    "Enemy_Attack": (JC + "Dagger_Swing_03.wav", .20, "highpass=f=95,lowpass=f=5600"),
    "Enemy_ArrowRelease": (WEAPONS + "English Longbow Shoot.wav", .23, FILTER),
    "Enemy_MagicRelease": (JC + "Ice Shard Projectile_Launch_03.wav", .26, "highpass=f=100,lowpass=f=6100"),
    "Enemy_Death": (ROCK + "bfh1_rock_falling_05.ogg", .27, "highpass=f=105,lowpass=f=5600"),
    "Skill_FireballLaunch": (JC + "Fireball Launch_01.wav", .44, FILTER),
    "Skill_FireballImpact": (JC + "Fireball Impact_02.wav", .51, FILTER),
    "Skill_IceDash": (JC + "Ice Shard Projectile_Launch_01.wav", .36, FILTER),
    "Skill_IceImpact": (JC + "Ice Shard  Projectile_Impact_02.wav", .32, FILTER),
    "Skill_LightningStrike": (JC + "Electric Spell_Hit_03.wav", .55, "highpass=f=85,lowpass=f=7850"),
    "Skill_ChainLightning": (JC + "Electric Spell_Launch_02.wav", .36, "highpass=f=110,lowpass=f=7600"),
    "Skill_Heal": ("heal.wav", .62, "highpass=f=120,lowpass=f=6900"),
    "Skill_Shield": (JC + "Magic Shield_Activation_02.wav", .49, FILTER),
    "Skill_MeteorFall": (WEAPONS + "Scythian Recurve Heavy Arrow Approach.wav", .58, "highpass=f=150,lowpass=f=6700"),
    "Skill_MeteorImpact": (ROCK + "bfh1_rock_breaking_03.ogg", .62, "highpass=f=65,lowpass=f=6900"),
    "Skill_VoidPulse": ("dark.7z/dark_magic/fout-02.flac", .48, "highpass=f=65,lowpass=f=3900"),
    "Skill_HoofImpact": ("hoof.flac", .18, "highpass=f=80,lowpass=f=6600"),
    "Skill_StoneRise": ("earth.ogg", .48, "highpass=f=85,lowpass=f=6200"),
    "Skill_StoneImpact": (ROCK + "bfh1_rock_falling_04.ogg", .44, "highpass=f=70,lowpass=f=7200"),
    "Skill_BronzeImpact": (JC + "Heavy Sword_Hit_Metal_02.wav", .42, "highpass=f=72,lowpass=f=7200"),
    "SwordSwingV3": (JC + "Sword_Swing_02.wav", .17, FILTER),
    "SwordContactV3": (JC + "Sword_Hit_Metal_01.wav", .17, FILTER),
}


def decode(library, source, filtering):
    archive, separator, member = source.partition(".7z/")
    if not separator:
        return read_audio(library, source, 1, filtering)
    blade_recording = subprocess.check_output(["tar", "-xOf", str(library / (archive + ".7z")), member])
    command = ["ffmpeg", "-v", "error", "-i", "pipe:0", "-af", filtering, "-ar", str(RATE),
               "-ac", "1", "-f", "f32le", "pipe:1"]
    decoded = subprocess.check_output(command, input=blade_recording)
    return np.frombuffer(decoded, dtype="<f4").reshape(-1, 1)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("library", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    for cue, (source, length, filtering) in CUES.items():
        samples = effect_audio(decode(args.library, source, filtering), length)
        encode(args.output / (cue + ".wav"), samples)
        print(f"{cue}: {len(samples) / RATE:.3f}s")


if __name__ == "__main__":
    main()
