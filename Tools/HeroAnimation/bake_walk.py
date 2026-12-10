"""Bake the human heroes' layered sprite rigs in Blender.

From the project root:
blender --background --factory-startup --python-exit-code 1 --python Tools/HeroAnimation/bake_walk.py
"""

import math
from pathlib import Path
import sys

import bpy
import numpy as np


CELL = 96
FRAMES = 16
REACH_LEVELS = (0.25, 0.50, 0.75, 1.0)
ART = Path("Assets/Art/Generated/Characters/Resources/HumanHeroes")
GRID_Y, GRID_X = np.mgrid[:CELL, :CELL].astype(np.float32)
DIRECTIONS = ("Down", "Side", "Up")
# The Forest Warrior's walk uses short strides and a small rise at the passing pose.
SIDE_REACH = 14.0
FRONT_DEPTH = 6.5
STANCE = 0.58
FOOT_LIFT = 6.0
HIP_BOB = 1.6
TORSO_SWAY = 0.45
TORSO_TILT = 0.9

# Each leg uses the original painted boot from the key pose where it is visible.
# The three anchors are hip, knee, heel. The outline isolates that leg from the
# other leg and from armor or clothing drawn over it.
HEROES = {
    "AnDuongVuong": {
        "directions": (
            (0, ((0, 57), (34, 57), (39, 60), (57, 60), (62, 57), (95, 57)), (
                (0, ((45, 55), (42, 62), (44, 71)), ((39, 55), (49, 55), (49, 75), (38, 75))),
                (1, ((51, 55), (51, 63), (50, 71)), ((48, 55), (57, 55), (55, 75), (47, 75))),
            )),
            (0, ((0, 61), (44, 61), (49, 65), (52, 61), (95, 61)), (
                (0, ((54, 55), (58, 64), (58, 71)), ((50, 56), (61, 56), (65, 67), (68, 75), (53, 75), (52, 65))),
            )),
            (0, ((0, 59), (38, 59), (43, 62), (55, 64), (62, 58), (95, 58)), (
                (1, ((45, 57), (44, 66), (44, 72)), ((40, 58), (48, 58), (48, 75), (39, 75))),
                (0, ((51, 58), (52, 66), (52, 72)), ((48, 59), (57, 59), (58, 75), (48, 75))),
            )),
        ),
    },
    "SonTinh": {
        "directions": (
            (1, ((0, 62), (27, 62), (31, 50), (39, 51), (46, 52), (49, 58), (53, 62), (57, 55), (64, 50), (67, 61), (95, 61)), (
                (0, ((40, 47), (35, 58), (32, 71)), ((33, 46), (47, 48), (46, 57), (40, 67), (39, 75), (23, 75), (26, 63), (29, 56))),
                (2, ((54, 47), (60, 58), (64, 71)), ((50, 47), (63, 47), (67, 57), (66, 63), (72, 75), (56, 75), (52, 61))),
            )),
            (0, ((0, 50), (24, 50), (28, 56), (39, 58), (43, 64), (49, 63), (51, 53), (66, 48), (95, 48)), (
                (0, ((53, 50), (65, 61), (66, 71)), ((49, 50), (65, 48), (71, 54), (71, 65), (78, 70), (78, 75), (60, 75), (56, 65), (51, 60))),
            )),
            (1, ((0, 60), (30, 60), (34, 53), (41, 51), (48, 58), (53, 62), (58, 57), (63, 52), (67, 61), (95, 61)), (
                (0, ((42, 50), (37, 60), (36, 72)), ((34, 49), (48, 50), (45, 58), (42, 64), (42, 75), (25, 75), (27, 67), (30, 60))),
                (2, ((56, 50), (64, 60), (67, 72)), ((50, 49), (61, 49), (66, 53), (72, 63), (73, 75), (59, 75), (57, 64), (52, 59))),
            )),
        ),
    },
    "ThanhGiong": {
        "directions": (
            (1, ((0, 56), (35, 56), (40, 56), (45, 55), (48, 58), (52, 55), (55, 54), (60, 56), (95, 56)), (
                (0, ((44, 51), (44, 60), (44, 72)), ((38, 51), (48, 51), (49, 60), (47, 75), (40, 75), (38, 62))),
                (2, ((51, 51), (50, 61), (50, 72)), ((47, 51), (56, 51), (56, 60), (54, 75), (46, 75), (46, 60))),
            )),
            (0, ((0, 52), (35, 52), (39, 58), (46, 59), (50, 62), (52, 60), (55, 55), (95, 49)), (
                (0, ((51, 52), (55, 62), (60, 71)), ((48, 52), (58, 50), (62, 61), (65, 69), (73, 69), (73, 73), (63, 76), (57, 72), (54, 63), (49, 60))),
            )),
            (0, ((0, 53), (37, 53), (42, 58), (48, 60), (55, 59), (61, 53), (95, 53)), (
                (1, ((47, 54), (46, 63), (46, 72)), ((41, 54), (50, 54), (51, 61), (50, 74), (42, 75), (41, 66))),
                (0, ((52, 54), (51, 64), (51, 72)), ((50, 55), (58, 54), (57, 63), (55, 75), (47, 75), (47, 65))),
            )),
        ),
    },
}


def load_cells(path):
    image = bpy.data.images.load(str(path.resolve()), check_existing=True)
    pixels = np.empty(len(image.pixels), np.float32)
    image.pixels.foreach_get(pixels)
    pixels = pixels.reshape((CELL * 4, CELL * 4, 4))[::-1].copy()
    pixels[:, :, :3] *= pixels[:, :, 3:4]
    return pixels


def cell(sheet, row, column):
    return sheet[row * CELL:(row + 1) * CELL, column * CELL:(column + 1) * CELL].copy()


def polygon_mask(vertices):
    inside = np.zeros((CELL, CELL), dtype=bool)
    for (left_x, left_y), (right_x, right_y) in zip(vertices, vertices[1:] + vertices[:1]):
        if left_y != right_y:
            crosses = (left_y > GRID_Y) != (right_y > GRID_Y)
            limit = left_x + (GRID_Y - left_y) * (right_x - left_x) / (right_y - left_y)
            inside ^= crosses & (GRID_X < limit)
    return inside[:, :, None]


def sample(image, x, y):
    """Bilinear sampling and compositing in premultiplied alpha keep the layer edges clean."""
    x = np.clip(x, 0, CELL - 1)
    y = np.clip(y, 0, CELL - 1)
    x0, y0 = x.astype(int), y.astype(int)
    x1, y1 = np.minimum(x0 + 1, CELL - 1), np.minimum(y0 + 1, CELL - 1)
    horizontal, vertical = (x - x0)[..., None], (y - y0)[..., None]
    upper = image[y0, x0] * (1 - horizontal) + image[y0, x1] * horizontal
    lower = image[y1, x0] * (1 - horizontal) + image[y1, x1] * horizontal
    return upper * (1 - vertical) + lower * vertical


def over(front, back):
    return front + back * (1 - front[:, :, 3:4])


def foot_path(phase, stance):
    if phase <= stance:
        # Advance linearly backwards in root space for a planted foot.
        plant = phase / stance
        roll = 0.18 * max(0.0, (plant - 0.81) / 0.19)
        return 1 - 2 * plant, 0, roll
    swing = (phase - stance) / (1 - stance)
    progress = swing * swing * (3 - 2 * swing)
    roll = 0.18 * (1 - swing) + 0.28 * math.sin(math.tau * swing)
    return -1 + 2 * progress, math.sin(math.pi * swing), roll


def control(name):
    item = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(item)
    return item


def key(item, coordinate, frame):
    item.location = (*coordinate, 0)
    item.keyframe_insert(data_path="location", frame=frame)


def make_controls(name, anchors, row):
    side = row == 1
    direction_sign = -1 if row == 2 else 1
    torso = control(name + " torso")
    legs = [[control(f"{name} foot {index + 1} {joint}") for joint in ("hip", "knee", "heel")]
            for index in range(2)]
    for band, amplitude in enumerate((*REACH_LEVELS, 0.0)):
        for pose in range(FRAMES if amplitude else 1):
            frame = band * FRAMES + pose + 1
            phase = pose / FRAMES
            side_weight = math.sin(math.tau * phase)
            shift = side_weight * TORSO_SWAY * amplitude
            # Lower the pelvis just after landing and rise as the legs cross.
            rise = amplitude * (HIP_BOB * math.cos(math.tau * 2 * (phase - 0.045)) - HIP_BOB * 0.18)
            key(torso, (shift, rise), frame)
            torso.rotation_euler.z = math.radians(TORSO_TILT * side_weight * amplitude)
            torso.keyframe_insert(data_path="rotation_euler", frame=frame)

            for index, joints in enumerate(legs):
                foot_phase = (phase + index * 0.5) % 1
                travel, swing, toe_off = foot_path(foot_phase, STANCE)
                planted_y = 72
                hip_x, hip_y = anchors[index][0]
                if side:
                    foot_x = 49 + (2 if index == 1 else -2) + amplitude * SIDE_REACH * travel
                    foot_y = planted_y - (1.7 if index == 1 else 0) - FOOT_LIFT * amplitude * swing
                    knee_x = hip_x + (foot_x - hip_x) * 0.53 + 1.4 + amplitude * swing * 2.7
                    knee_y = anchors[index][1][1] + rise * 0.38 - amplitude * swing * 2.8
                else:
                    spread = -1.0 if index == 0 else 1.0
                    foot_x = 48 + (hip_x - 48) * 0.85 + spread * (0.8 + amplitude * travel)
                    foot_y = planted_y + amplitude * (direction_sign * FRONT_DEPTH * travel - FOOT_LIFT * 0.68 * swing)
                    knee_x = (anchors[index][1][0] + foot_x) * 0.5 + 0.7 * shift
                    knee_y = anchors[index][1][1] + amplitude * (
                        direction_sign * FRONT_DEPTH * travel * 0.45 - 2.4 * swing)
                knee_y = min(max(hip_y + rise + 2.0, knee_y), foot_y - 2.2)
                key(joints[0], (hip_x + shift, hip_y + rise), frame)
                key(joints[1], (knee_x, knee_y), frame)
                key(joints[2], (foot_x, foot_y), frame)
                joints[2].rotation_euler.z = toe_off * amplitude if side else 0.0
                joints[2].keyframe_insert(data_path="rotation_euler", frame=frame)
    return torso, legs


def pose_leg(texture, anchors, controls, heel_width=1.0):
    target = [joint.location for joint in controls]
    source_y = np.array([anchor[1] for anchor in anchors])
    moved_y = np.array([joint.y for joint in target])
    x_delta = np.array([joint.x - anchor[0] for joint, anchor in zip(target, anchors)])
    sample_y = np.interp(GRID_Y, (0, *moved_y, CELL),
                         (moved_y[0] - source_y[0], *source_y, CELL + source_y[2] - moved_y[2]))
    sample_x = GRID_X - np.interp(GRID_Y, moved_y, x_delta)
    if heel_width != 1.0:
        sample_x = anchors[2][0] + (sample_x - anchors[2][0]) / heel_width
    angle = controls[2].rotation_euler.z
    if angle:
        heel_x, heel_y = anchors[2]
        shift_x, shift_y = sample_x - heel_x, sample_y - heel_y
        influence = np.clip((GRID_Y - moved_y[1]) / max(2.0, moved_y[2] - moved_y[1]), 0, 1)
        cosine, sine = np.cos(angle * influence), np.sin(angle * influence)
        sample_x = heel_x + shift_x * cosine + shift_y * sine
        sample_y = heel_y - shift_x * sine + shift_y * cosine
    return sample(texture, sample_x, sample_y)


def bake_direction(sheet, row, data, name, atlas):
    body_column, contour, legs = data
    body = cell(sheet, row, body_column)
    edge_x, edge_y = zip(*contour)
    body *= (GRID_Y <= np.interp(GRID_X, edge_x, edge_y))[:, :, None]
    textures = [cell(sheet, row, column) * polygon_mask(polygon) for column, _, polygon in legs]
    anchors = [joints for _, joints, _ in legs]
    side = row == 1
    if side:
        # Use the same painted boot for the obscured far side, shaded under the torso.
        far_texture = textures[0].copy()
        far_texture[:, :, :3] *= 0.69
        textures.append(far_texture)
        anchors.append(anchors[0])
    torso, feet = make_controls(name, anchors, row)
    for band in range(len(REACH_LEVELS) + 1):
        idle = band == len(REACH_LEVELS)
        for frame in range(1 if idle else FRAMES):
            bpy.context.scene.frame_set(band * FRAMES + frame + 1)
            torso_x = GRID_X - torso.location.x - 48
            torso_y = GRID_Y - torso.location.y - 53
            angle = torso.rotation_euler.z
            trunk = sample(body, 48 + torso_x * math.cos(angle) + torso_y * math.sin(angle),
                           53 - torso_x * math.sin(angle) + torso_y * math.cos(angle))
            near = pose_leg(textures[0], anchors[0], feet[0])
            far = pose_leg(textures[1], anchors[1], feet[1], heel_width=0.92 if side else 1.0)
            if side or feet[0][2].location.y >= feet[1][2].location.y:
                sprite = over(trunk, over(near, far))
            else:
                sprite = over(trunk, over(far, near))

            atlas_row = len(REACH_LEVELS) * len(DIRECTIONS) if idle else band * len(DIRECTIONS) + row
            atlas_column = row if idle else frame
            x, y = atlas_column * CELL, atlas_row * CELL
            atlas[y:y + CELL, x:x + CELL] = sprite
    for item in (torso, *feet[0], *feet[1]):
        bpy.data.objects.remove(item, do_unlink=True)


def bake(name, settings, destination):
    sheet = load_cells(ART / f"{name}Motion.png")
    height = CELL * (len(REACH_LEVELS) * len(DIRECTIONS) + 1)
    width = CELL * FRAMES
    atlas = np.zeros((height, width, 4), dtype=np.float32)
    for row, (direction, rig) in enumerate(zip(DIRECTIONS, settings["directions"])):
        bake_direction(sheet, row, rig, f"{name} {direction}", atlas)

    alpha = atlas[:, :, 3:4]
    np.divide(atlas[:, :, :3], alpha, out=atlas[:, :, :3], where=alpha > 0)
    image = bpy.data.images.new(name + "Walk", width, height, alpha=True)
    image.pixels.foreach_set(np.ascontiguousarray(atlas[::-1]).ravel())
    image.filepath_raw = str((destination / f"{name}Walk.png").resolve())
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    destination = Path(args[0]) if args else ART
    heroes = args[1:] or HEROES.keys()
    destination.mkdir(parents=True, exist_ok=True)
    for hero in heroes:
        bake(hero, HEROES[hero], destination)
