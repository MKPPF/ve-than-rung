"""Prepare the replacement action-RPG score and render a short review montage."""

import argparse
from pathlib import Path

import numpy as np

from prepare_library import RATE, encode, loop_audio, normalize, read_audio


TRACKS = (
    ("Music_Menu", "menu.mp3", 0, 188, 1.5, -20, .78, ""),
    ("Music_Lobby", "lobby.ogg", 0, 102, 1.15, -21, .70, ""),
    ("Music_Exploration", "forest.wav", 0, 67.8, 1.2, -20, .78, ""),
    ("Music_Rift", "rift.wav", 0, 67.2, 1.5, -20.5, .78, ""),
    ("Ambient_Forest", "forest-wind.wav", 1.5, 42, 2.2, -37, .20, "highpass=f=110,lowpass=f=820"),
)

PREVIEW = (
    ("Music_Menu", 16, .48, None, 0),
    ("Music_Lobby", 8, .44, "Ambient_Forest", .36),
    ("Music_Exploration", 23, .46, "Ambient_Forest", .36),
    ("Music_Boss", 19, .54, None, 0),
    ("Music_Cave", 25, .43, "Ambient_Cave", .34),
    ("Music_Rift", 26, .45, "Ambient_Rift", .29),
)


def prepare(library: Path, destination: Path):
    destination.mkdir(parents=True, exist_ok=True)
    for cue, file, start, end, overlap, target_db, peak, filters in TRACKS:
        recording = read_audio(library, file, 2, filters)
        region = recording[round(start * RATE):round(end * RATE)]
        samples = normalize(loop_audio(region, overlap), target_db, peak)
        encode(destination / (cue + ".ogg"), samples)
        print(f"{cue}: {len(samples) / RATE:.2f}s")


def preview(destination: Path, path: Path):
    excerpts = []
    fade = np.linspace(0, 1, RATE // 2, dtype=np.float32)[:, None]
    for cue, start, gain, ambient, ambient_gain in PREVIEW:
        music = read_audio(destination, cue + ".ogg", 2, "")
        excerpt = music[start * RATE:(start + 8) * RATE] * gain * .75
        if ambient:
            bed = read_audio(destination, ambient + ".ogg", 2, "")
            excerpt += bed[:len(excerpt)] * ambient_gain * .70
        excerpt[:len(fade)] *= fade
        excerpt[-len(fade):] *= fade[::-1]
        excerpts.extend((excerpt, np.zeros((RATE // 3, 2), dtype=np.float32)))
    path.parent.mkdir(parents=True, exist_ok=True)
    encode(path, np.concatenate(excerpts) * 1.7)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("library", type=Path, help="Folder containing the five original recordings.")
    parser.add_argument("destination", type=Path, help="Folder containing the game's OGG files.")
    parser.add_argument("--preview", type=Path, help="Write a six-region OGG montage.")
    args = parser.parse_args()
    prepare(args.library, args.destination)
    if args.preview:
        preview(args.destination, args.preview)


if __name__ == "__main__":
    main()
