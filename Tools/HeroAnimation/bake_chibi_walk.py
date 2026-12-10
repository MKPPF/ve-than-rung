"""Bake planted chibi walk cycles from the matching front, side, and rear key art.

From the project root, run `python -B Tools/HeroAnimation/bake_chibi_walk.py`.
"""

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from chibi_keys import CELL, DIRECTIONS, FOOT_LINE, load_keys


FRAMES = 16
STRIDES = (0.25, 0.5, 0.75, 1.0)
ART = Path("Assets/Art/Generated/Characters/Resources/HumanHeroes")
Y, X = np.mgrid[:CELL, :CELL].astype(np.float32)
FRONT, SIDE, BACK = range(len(DIRECTIONS))

# Local deformation regions for arms, hands, bows and cloth. Each region
# follows a feathered displacement field over opaque pixels. This keeps each
# shoulder attached as its hand moves and each cloth root fixed as its tip moves.
# Values are (center x, center y, radius x, radius y, fore/aft amplitude, lift).
GESTURES = {
    "AnDuongVuong": (
        (((73, 76, 28, 12, 2.0, 2.2),), ((34, 84, 21, 23, 5.3, 5.8),)),
        (((77, 76, 28, 13, 3.1, 2.0),), ((34, 85, 22, 24, 6.0, 6.0),)),
        (((86, 78, 20, 13, 3.0, 2.5),), ((56, 88, 24, 24, 6.5, 4.0),)),
    ),
    "SonTinh": (
        (((44, 81, 15, 16, 4.5, 5.5), (85, 78, 15, 18, 4.5, 5.2)),
         ((38, 46, 14, 22, 5.0, 4.1), (67, 90, 17, 14, 3.3, 3.7))),
        (((53, 77, 16, 17, 7.4, 5.5), (79, 75, 11, 15, 3.8, 3.9)),
         ((40, 49, 14, 18, 5.4, 5.5), (37, 79, 20, 23, 5.0, 5.6))),
        (((42, 77, 16, 18, 4.9, 5.0), (84, 79, 16, 17, 4.9, 5.5)),
         ((61, 79, 25, 20, 3.2, 5.0), (61, 49, 14, 14, 4.3, 3.3))),
    ),
    "ThanhGiong": (
        (((47, 80, 14, 17, 5.0, 4.4), (82, 81, 14, 17, 5.0, 4.4)),
         ((32, 65, 25, 12, 6.0, 7.0), (51, 24, 16, 11, 2.2, 2.0))),
        (((57, 81, 14, 18, 7.1, 5.1), (77, 80, 11, 16, 3.5, 3.8)),
         ((35, 63, 21, 14, 6.0, 6.8), (52, 24, 16, 13, 2.2, 2.0))),
        (((44, 80, 13, 17, 5.2, 4.0), (82, 80, 14, 17, 5.5, 4.4)),
         ((93, 68, 23, 15, 7.0, 7.0), (64, 26, 15, 16, 2.2, 2.0))),
    ),
}


def sample(sprite, x, y):
    # Nearest-pixel rendering matches the original in-game Forest Warrior.
    # No weighted sampling across an opaque contour and the transparent gutter.
    return sprite[np.clip(np.rint(y).astype(np.intp), 0, CELL - 1),
                  np.clip(np.rint(x).astype(np.intp), 0, CELL - 1)]


def paste(top, bottom):
    return np.where(top[:, :, 3:] == 255, top, bottom)


def isolate_layers(key):
    pixels = np.array(key)
    # The coat/tabard overlaps the thigh seams. Leave the hips behind it
    # and include any tail extending past the hips in the torso layer.
    hem = np.interp(X, (0, 43, 46, 54, 63, 73, 83, 87, 127),
                    (93, 93, 86, 88, 94, 87, 87, 93, 93))
    torso = pixels * (Y <= hem)[:, :, None]
    left = pixels * ((Y >= 83) & (X >= 38) & (X <= 64))[:, :, None]
    right = pixels * ((Y >= 83) & (X >= 63) & (X <= 87))[:, :, None]
    # Outside the hip seams, the moving cloth belongs to the torso. A region
    # may contain part of the cape at knee height in the leftmost columns.
    left *= ((Y >= 93) | (X >= 44))[:, :, None]
    return torso, left, right


def foot_cycle(phase):
    stance = 0.58
    if phase <= stance:
        return 1.0 - 2.0 * phase / stance, 0.0

    swing = (phase - stance) / (1.0 - stance)
    eased = swing * swing * (3.0 - 2.0 * swing)
    return 2.0 * eased - 1.0, math.sin(math.pi * swing)


def warp_boot(texture, index, direction, phase, stride, hip_x, hip_y):
    left = index == 0
    travel, lift = foot_cycle((phase + index * 0.5) % 1.0)
    if direction == SIDE:
        hip_x += stride * ((3.5 if left else -3.5) + 5.0 * travel)
        # Bring the two offset painted boots through the same center on their
        # separate half-cycles, so both steps have the same length.
        foot_x = stride * ((12.0 if left else -12.0) + 14.5 * travel)
        foot_y = -stride * 7.0 * lift
    else:
        # Front and back keys are drawn in a wider idle stance. Bring the feet
        # in under the hips while walking; the step travels in depth instead.
        inward = 1 if left else -1
        hip_x += inward * stride * 2.15
        tuck = 5.35 if direction == FRONT else 4.75
        foot_x = inward * stride * (tuck + 0.85 * lift)
        depth = 4.5 if direction == FRONT else -4.5
        foot_y = min(0.0, stride * (depth * travel - 5.5 * lift))
        other_travel, other_lift = foot_cycle((phase + (1 - index) * 0.5) % 1.0)
        other_y = min(0.0, stride * (depth * other_travel - 5.5 * other_lift))
        # Register to the lowest boot so the passing pose stays on the ground.
        foot_y -= max(foot_y, other_y)

    # The authored boot begins below the greave. Warp the thigh and shin up to this
    # joint, then translate the whole boot together on the pixel grid.
    foot_x = round(foot_x)
    foot_y = round(foot_y)
    source_y = (84.0, 92.0, 98.0)
    target_y = (source_y[0] + hip_y, source_y[1] + foot_y * 0.52, source_y[2] + foot_y)
    knee_x = (hip_x + foot_x) * 0.5
    if direction == SIDE:
        knee_x += 2.5 * lift * stride
    x_offsets = (hip_x, knee_x, foot_x)
    qy = np.interp(Y, (0, *target_y, CELL), (-hip_y, *source_y, CELL - foot_y))
    qx = X - np.interp(Y, target_y, x_offsets)

    return sample(texture, qx, qy), foot_y


def deform_torso(torso, hero, direction, phase, stride, dx, dy):
    cycle = math.tau * phase
    lean = math.radians(1.8 * math.sin(cycle) * stride)
    cosine, sine = math.cos(lean), math.sin(lean)
    x, y = X - 64.0 - dx, Y - 70.0 - dy
    qx, qy = 64.0 + x * cosine + y * sine, 70.0 - x * sine + y * cosine
    arms, cloth = GESTURES[hero][direction]

    for index, (cx, cy, rx, ry, swing, lift) in enumerate(arms):
        weight = np.clip(1.0 - ((X - cx) / rx) ** 2 - ((Y - cy) / ry) ** 2, 0.0, 1.0)
        opposite = cycle + index * math.pi
        qx -= stride * swing * math.cos(opposite) * weight
        qy -= stride * lift * math.sin(opposite) * weight

    for cx, cy, rx, ry, swing, lift in cloth:
        weight = np.clip(1.0 - ((X - cx) / rx) ** 2 - ((Y - cy) / ry) ** 2, 0.0, 1.0)
        # Each fold drags further behind the shoulders as it travels outward.
        lag = cycle * 2.0 - 0.85 - (X - cx) * 0.047 - (Y - cy) * 0.032
        qx -= stride * swing * np.sin(lag) * weight
        qy -= stride * lift * np.cos(lag) * weight

    return sample(torso, qx, qy)


def walk_frame(layers, hero, direction, phase, stride):
    torso, left, right = layers
    cycle = math.tau * phase
    sway = stride * 1.4 * math.sin(cycle)
    # Two rises per cycle as the weight moves over the planted foot.
    bob = stride * (1.9 * math.cos(2.0 * cycle - 0.36) - 0.4)
    first, depth_a = warp_boot(left, 0, direction, phase, stride, sway, bob)
    second, depth_b = warp_boot(right, 1, direction, phase, stride, sway, bob)
    if direction == SIDE or depth_a >= depth_b:
        feet = paste(first, second)
    else:
        feet = paste(second, first)
    upper = deform_torso(torso, hero, direction, phase, stride, sway, bob)
    frame = Image.fromarray(paste(upper, feet))
    # At an extreme warp, a pixel from an arm or boot edge can separate from
    # the body. Keep the connected contour rooted in the opaque breastplate.
    alpha = frame.getchannel("A")
    ImageDraw.floodfill(alpha, (64, 72), 128)
    frame.putalpha(alpha.point([255 if value == 128 else 0 for value in range(256)]))
    return frame


def bake(hero, keys):
    idle_row = len(STRIDES) * len(DIRECTIONS)
    atlas = Image.new("RGBA", (CELL * FRAMES, CELL * (idle_row + 1)))
    for direction, key in enumerate(keys):
        layers = isolate_layers(key)
        for band, stride in enumerate(STRIDES):
            y = (band * len(DIRECTIONS) + direction) * CELL
            for index in range(FRAMES):
                frame = walk_frame(layers, hero, direction, index / FRAMES, stride)
                atlas.paste(frame, (index * CELL, y))
        atlas.paste(key, (direction * CELL, idle_row * CELL))
    return atlas


if __name__ == "__main__":
    for name, keys in load_keys().items():
        bake(name, keys).save(ART / f"{name}ChibiWalk.png")
