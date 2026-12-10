"""Bake and pack chibi combat poses on the same feet-anchored grid as the walk rig.

From the project root, run `python -B Tools/HeroAnimation/bake_chibi_actions.py`.
"""

from itertools import groupby
from pathlib import Path

import numpy as np
from PIL import Image

from chibi_keys import CELL, FOOT_LINE, load_keys, visible_mask


SOURCE = Path(__file__).resolve().parent
OUTPUT = SOURCE.parents[1] / "Assets/Art/Generated/Characters/Resources/HumanHeroes"
Y, X = np.mgrid[:CELL, :CELL]
ATTACK_CENTERS = {
    "AnDuongVuong": ((76, 76), (81, 78), (84, 77)),
    "SonTinh": ((79, 76), (65, 78), (78, 77)),
    "ThanhGiong": ((47, 77), (57, 79), (82, 77)),
}


def normalize_pose(image, height, width_limit=116, foot_line=FOOT_LINE):
    alpha = visible_mask(image.getchannel("A"))
    box = alpha.getbbox()
    if box is None:
        raise ValueError("The pose cell is empty.")
    pose = image.crop(box)
    factor = min(height / pose.height, width_limit / pose.width)
    pose = pose.resize((round(pose.width * factor), round(pose.height * factor)),
                       Image.Resampling.LANCZOS)
    mask = visible_mask(pose.getchannel("A"))
    bounds = mask.getbbox()
    if bounds is None:
        raise ValueError("No opaque pixels after fitting the pose.")

    # Use the edges of the boot soles as the horizontal anchor. The tip of a
    # crossbow or bamboo shaft can extend further without dragging the torso.
    foot_band = mask.crop((0, max(0, bounds[3] - 8), pose.width, bounds[3]))
    sole = foot_band.getbbox()
    center = (sole[0] + sole[2]) / 2
    x = round(CELL / 2 - center)
    x = min(max(x, 2 - bounds[0]), CELL - 2 - bounds[2])
    pose.putalpha(mask)
    frame = Image.new("RGBA", (CELL, CELL))
    frame.paste(pose, (x, foot_line - bounds[3]))
    return frame


def occupied_bands(mask, axis, count):
    """Find authored sprite cells from transparent gutters of unequal widths."""
    projection = np.count_nonzero(mask, axis=axis) > 3
    spans = []
    position = 0
    for visible, group in groupby(projection):
        start = position
        position += sum(1 for _ in group)
        if visible and position - start >= 16:
            if spans and start - spans[-1][1] <= 7:
                spans[-1] = (spans[-1][0], position)
            else:
                spans.append((start, position))
    if len(spans) != count:
        raise ValueError(f"Expected {count} opaque sprite bands, found {spans}.")
    return spans


def source_rows(filename, heights):
    with Image.open(SOURCE / filename) as original:
        sheet = original.convert("RGBA")
    mask = np.asarray(visible_mask(sheet.getchannel("A")))
    row_bounds = occupied_bands(mask, axis=1, count=len(heights))
    rows = []
    for (top, bottom), height in zip(row_bounds, heights):
        column_bounds = occupied_bands(mask[top:bottom], axis=0, count=3)
        poses = tuple(normalize_pose(sheet.crop((left, top, right, bottom)), height)
                      for left, right in column_bounds)
        rows.append(poses)
    return rows


def brace(frame, lean=0.0, height=1.0, width=1.0):
    """Compress the stance or lead with the torso while the feet stay planted."""
    center = CELL / 2
    return frame.transform(
        (CELL, CELL),
        Image.Transform.AFFINE,
        (1 / width, lean / width, center - (center + lean * FOOT_LINE) / width,
         0, 1 / height, FOOT_LINE * (1 - 1 / height)),
        Image.Resampling.NEAREST,
    )


def gesture(frame, hero, direction, reach, lift, lean, compression):
    """Move the weapon arm through its shoulder instead of scaling the whole sprite."""
    x, y = ATTACK_CENTERS[hero][direction]
    arm = np.clip(1.0 - ((X - x) / 30) ** 2 - ((Y - y) / 24) ** 2, 0, 1)
    body = np.clip((FOOT_LINE - Y) / 58, 0, 1)
    qx = X - reach * arm - lean * body
    qy = Y - lift * arm
    qy = FOOT_LINE + (qy - FOOT_LINE) / compression
    valid = (qx >= 0) & (qx < CELL) & (qy >= 0) & (qy < CELL)
    result = np.zeros((CELL, CELL, 4), dtype=np.uint8)
    result[valid] = np.array(frame)[np.rint(qy[valid]).astype(int).clip(0, CELL - 1),
                                    np.rint(qx[valid]).astype(int).clip(0, CELL - 1)]
    return Image.fromarray(result)


def attack_phases(hero, row, direction, neutral):
    side = direction == 1
    lead = 1.0 if side else 0.25

    if hero == "AnDuongVuong":
        if row == 3:  # High shot.
            anticipation = gesture(neutral, hero, direction, -3 * lead, -5, -3 * lead, 0.97)
            release = gesture(neutral, hero, direction, lead, -12, -2 * lead, 1)
        else:
            anticipation = gesture(neutral, hero, direction, -3 * lead, 1, -6 * lead, 0.90)
            release = gesture(neutral, hero, direction, 8 * lead,
                              -3, (1 if row == 1 else 4) * lead, 0.96)
        return neutral, anticipation, release, brace(neutral, -0.03 * lead, 0.97)

    if hero == "SonTinh":
        # Technique order is throw / pillar / ground punch / guard / regular punch.
        shapes = ((8, -17, 4, 1.0), (11, -11, 2, 1.0), (9, 11, 5, 0.84),
                  (-5, -10, -2, 0.90), (8, 2, 4, 0.96))
        reach, lift, lean, height = shapes[row]
        anticipation = gesture(neutral, hero, direction, -5 * lead, -5, -5 * lead, 0.88)
        release = gesture(neutral, hero, direction, reach * lead, lift, lean * lead, height)
        return neutral, anticipation, release, brace(neutral, 0.03 * lead, 0.96)

    anticipation = gesture(neutral, hero, direction, -7 * lead, -8, -6 * lead, 0.96)
    release = gesture(neutral, hero, direction, 12 * lead, 0, 4 * lead, 0.97)
    return neutral, anticipation, release, brace(neutral, 0.05 * lead, 0.91)


def pack(rows):
    columns = len(rows[0])
    atlas = Image.new("RGBA", (CELL * columns, CELL * len(rows)))
    for row, images in enumerate(rows):
        for column, image in enumerate(images):
            atlas.paste(image, (column * CELL, row * CELL))
    return atlas


def bake_actions(keys):
    for hero, directions in keys.items():
        actions = []
        vertical = []
        for row in range(5):
            front, side, back = (
                attack_phases(hero, row, direction, neutral)
                for direction, neutral in enumerate(directions)
            )
            actions.append(side)
            vertical.append((front[1], front[2], back[1], back[2]))
        pack(actions).save(OUTPUT / (hero + "ChibiAction.png"))
        pack(vertical).save(OUTPUT / (hero + "ChibiVertical.png"))


def bake_mounted():
    ready, extended, collected, rearing = source_rows(
        "ChibiThanhGiongMountedKeys.png", (108, 108, 108, 108))
    gallop = [
        (ready[direction], extended[direction], collected[direction],
         brace(extended[direction], 0, 0.96))
        for direction in range(3)
    ]
    actions = [
        (ready[direction], brace(ready[direction], -0.045 if direction == 1 else 0.0, 0.96),
         rearing[direction], collected[direction])
        for direction in (1, 0, 2)
    ]
    pack((*gallop, *actions)).save(OUTPUT / "ThanhGiongChibiMounted.png")


if __name__ == "__main__":
    bake_actions(load_keys())
    bake_mounted()
