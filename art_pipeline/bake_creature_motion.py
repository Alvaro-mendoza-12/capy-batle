"""Bake Capy Battle creature rigs into the horizontal atlases used by FrameStripLibrary.

Run with Python 3, NumPy and Pillow. Poses are authored in the 512px portrait space,
facing left. The baked cells face right, the combat renderer's positive-X direction.
"""

import argparse
import math
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw


RESOURCES = Path(__file__).resolve().parents[1] / "unity_project/Assets/_Project/Resources"
FRAMES = 16
CELL = 128
GUTTER = 7
BAKE_SIZE = CELL * 2
MESH_STEP = 8
SOURCE_SIZE = 512
TAU = math.tau


def vector(point):
    return np.asarray(point, dtype=np.float32)


def rotate(point, radians):
    sine, cosine = math.sin(radians), math.cos(radians)
    return np.stack((cosine * point[..., 0] - sine * point[..., 1],
                     sine * point[..., 0] + cosine * point[..., 1]), axis=-1)


def smooth(value):
    u = min(1, max(0, value))
    return u * u * (3 - 2 * u)


@dataclass
class Bone:
    parent: str
    pivot: np.ndarray
    swing: float
    phase: float
    windup: float
    bindings: list = field(default_factory=list)


@dataclass
class Pose:
    origin: np.ndarray
    angle: float


class Rig:
    def __init__(self, pelvis, chest, width, bob, lean, windup):
        self.bob = bob
        self.bones = {}
        self.legs = []
        self.bone("body", None, pelvis, chest, width, lean, 0, windup)

    def bone(self, name, parent, start, end, radius, swing=0, phase=0, windup=0):
        """Angles are local to the parent. The influence capsule follows the painted limb."""
        self.bones[name] = Bone(parent, vector(start), swing, phase, windup)
        self.paint(name, start, end, radius)

    def paint(self, bone, a, b, radius):
        self.bones[bone].bindings.append((vector(a), vector(b), radius))

    def leg(self, name, hip, knee, ankle, toes, radius, phase, stride, clearance):
        shin, foot = name + "_shin", name + "_foot"
        self.bone(name, "body", hip, knee, radius)
        self.bone(shin, name, knee, ankle, radius * .85)
        self.bone(foot, shin, ankle, toes, radius * .95)
        self.legs.append((name, shin, foot, phase, stride, clearance))

    def pose(self, cycle, tell):
        phase = cycle * TAU
        # Wind-up on frames 0..11, then release and settle on frames 12..15.
        charge = 0
        if tell:
            charge = smooth(cycle / .73) - smooth((cycle - .76) / .24)
            charge -= .07 * smooth((cycle - .86) / .14)  # follow-through past the resting pose
        placement = {}
        for name, bone in self.bones.items():
            parent = placement.get(bone.parent)
            if parent is None:
                lift = self.bob * (1 - math.cos(2 * phase)) / 2
                origin = bone.pivot + vector((0, 5 * charge if tell else -lift))
                parent_angle = 0
            else:
                origin = parent.origin + rotate(bone.pivot - self.bones[bone.parent].pivot, parent.angle)
                parent_angle = parent.angle
            turn = bone.windup * charge if tell else bone.swing * math.sin(phase + bone.phase * TAU)
            placement[name] = Pose(origin, parent_angle + math.radians(turn))

        for upper, lower, foot, offset, stride, clearance in self.legs:
            thigh, shin, paw = (self.bones[key] for key in (upper, lower, foot))
            wave = phase + offset * TAU
            # Each paw spends half the cycle on the ground while the opposite knee flexes.
            lift = 0 if tell else max(0, math.sin(wave)) ** 1.3
            target = paw.pivot if tell else paw.pivot + vector((-stride * math.cos(wave), -clearance * lift))
            hip = placement[upper].origin
            thigh_rest, shin_rest = shin.pivot - thigh.pivot, paw.pivot - shin.pivot
            a, b = np.linalg.norm(thigh_rest), np.linalg.norm(shin_rest)
            max_reach = a + b - .04
            # At full extension shorten the stride horizontally so the planted paw stays down.
            dy = np.clip(target[1] - hip[1], -max_reach, max_reach)
            max_dx = math.sqrt(max(0, max_reach * max_reach - dy * dy))
            delta = vector((np.clip(target[0] - hip[0], -max_dx, max_dx), dy))
            distance = max(.001, float(np.linalg.norm(delta)))
            axis = delta / distance
            reach = max(abs(a - b) + .04, distance)
            along = (a * a - b * b + reach * reach) / (2 * reach)
            height = math.sqrt(max(0, a * a - along * along))
            normal = vector((-axis[1], axis[0]))
            rest_axis = paw.pivot - thigh.pivot
            bend_side = 1 if np.dot(thigh_rest, (-rest_axis[1], rest_axis[0])) >= 0 else -1
            knee = hip + along * axis + bend_side * height * normal
            ankle = hip + reach * axis
            angle = lambda p: math.atan2(p[1], p[0])
            placement[upper] = Pose(hip, angle(knee - hip) - angle(thigh_rest))
            placement[lower] = Pose(knee, angle(ankle - knee) - angle(shin_rest))
            placement[foot] = Pose(ankle, math.radians(-9 * lift))
        return placement


def obsidian():
    rig = Rig((239, 321), (222, 219), 61, 4, 2, -8)
    rig.bone("skull", "body", (215, 197), (142, 143), 60, -2.6, .04, -11)
    rig.paint("skull", (153, 66), (186, 130), 39)
    rig.leg("axe_side", (202, 334), (161, 383), (190, 431), (153, 443), 28, 0, 25, 19)
    rig.leg("gem_side", (298, 333), (336, 378), (345, 433), (365, 454), 33, .5, 27, 23)
    rig.bone("axe_arm", "body", (148, 219), (122, 274), 31, -9, .24, 10)
    rig.bone("grip", "axe_arm", (123, 271), (119, 326), 26, 5, .30, 13)
    rig.bone("axe", "grip", (117, 326), (67, 366), 25, 3, .15, 7)
    rig.paint("axe", (64, 308), (93, 430), 34)
    rig.bone("pauldron", "body", (293, 187), (335, 241), 39, 7, .27, -13)
    rig.bone("gem_fist", "pauldron", (338, 243), (306, 327), 33, -5, .32, 27)
    rig.bone("tail_root", "body", (292, 370), (424, 359), 38, 3.5, .55, -7)
    rig.bone("tail_tip", "tail_root", (425, 344), (430, 212), 26, 6, .68, 14)
    rig.paint("tail_tip", (424, 220), (475, 191), 20)
    return rig


def magma():
    rig = Rig((273, 321), (266, 215), 66, 5.5, 2.5, -5)
    rig.bone("crown", "body", (267, 179), (264, 110), 55, -1.7, 0, -8)
    rig.paint("crown", (240, 68), (309, 63), 37)
    rig.leg("staff_side", (242, 331), (195, 383), (214, 450), (162, 464), 31, 0, 26, 24)
    rig.leg("gauntlet_side", (306, 333), (335, 385), (348, 446), (379, 476), 35, .5, 28, 22)
    rig.bone("staff_arm", "body", (178, 188), (157, 254), 38, 7, .27, 13)
    rig.bone("staff_hand", "staff_arm", (155, 263), (90, 273), 34, -5.5, .32, 18)
    rig.bone("staff", "staff_hand", (90, 273), (66, 97), 30, -.7, .16, -20)
    rig.paint("staff", (94, 284), (118, 470), 16)
    rig.paint("staff", (43, 64), (92, 134), 44)
    rig.bone("heavy_arm", "body", (370, 175), (408, 259), 47, -9, .28, -20)
    rig.bone("heavy_fist", "heavy_arm", (411, 263), (422, 364), 47, 4, .34, 30)
    return rig


def hydra():
    rig = Rig((263, 337), (244, 260), 57, 3, 1.7, 3)
    necks = [
        ("west", (193, 259), (176, 193), (110, 156), 41, 7, .05, -14),
        ("apex", (222, 249), (263, 167), (241, 114), 40, -4.5, .29, 9),
        ("east", (295, 248), (353, 171), (422, 146), 43, 6, .49, 15),
    ]
    for name, root, bend, head, width, sweep, offset, tell in necks:
        rig.bone(name + "_neck", "body", root, bend, 26, sweep, offset, tell)
        rig.bone(name + "_head", name + "_neck", bend, head, width, -sweep * .72, offset + .08, -tell * .34)
    rig.paint("west_head", (77, 173), (108, 132), 33)
    rig.paint("apex_head", (221, 134), (244, 67), 38)
    rig.paint("east_head", (399, 116), (453, 165), 36)
    rig.leg("west_foot", (241, 347), (203, 383), (168, 449), (150, 468), 29, 0, 21, 17)
    rig.leg("east_foot", (319, 354), (353, 393), (348, 438), (388, 451), 26, .5, 23, 18)
    for name, shoulder, elbow, claw, swing in [
            ("rear", (159, 282), (130, 348), (115, 401), 6),
            ("near", (321, 275), (327, 336), (288, 405), -7),
            ("outer", (376, 271), (411, 306), (443, 353), 4)]:
        rig.bone(name + "_arm", "body", shoulder, elbow, 25, swing, .14, -swing * 2)
        rig.bone(name + "_claw", name + "_arm", elbow, claw, 26, -swing * .65, .25, swing)
    rig.bone("tail", "body", (219, 405), (74, 396), 24, 2.8, .48, -6)
    rig.paint("tail", (58, 387), (67, 322), 24)
    return rig


def eclipse():
    rig = Rig((267, 270), (260, 189), 53, 3.5, 2.1, -7)
    rig.bone("helm", "body", (269, 173), (269, 121), 38, -3.4, .04, -7)
    rig.bone("halo", "helm", (273, 91), (279, 49), 46, 3, .19, 14)
    rig.leg("glaive_side", (248, 277), (218, 351), (228, 435), (193, 458), 25, 0, 26, 22)
    rig.leg("cloak_side", (294, 278), (325, 351), (340, 432), (348, 459), 26, .5, 25, 24)
    rig.bone("glaive_arm", "body", (208, 184), (190, 225), 27, 8.5, .23, 16)
    rig.bone("glaive_hand", "glaive_arm", (190, 225), (144, 235), 23, -5, .28, 16)
    rig.bone("glaive", "glaive_hand", (145, 235), (102, 105), 21, -1.5, .32, -17)
    rig.paint("glaive", (146, 238), (202, 436), 14)
    rig.paint("glaive", (86, 69), (81, 168), 47)
    rig.paint("glaive", (91, 104), (159, 114), 31)
    rig.bone("guards", "body", (323, 178), (356, 229), 31, -8, .3, -18)
    rig.bone("fist", "guards", (356, 233), (354, 298), 31, 6, .37, 25)
    rig.bone("back_cape", "body", (211, 244), (104, 354), 38, 4, .48, -7)
    rig.bone("outer_cape", "body", (337, 244), (415, 361), 37, -4.7, .58, -12)
    rig.paint("outer_cape", (416, 360), (404, 431), 23)
    return rig


def shaman():
    rig = Rig((258, 326), (249, 238), 53, 4, 1.9, 0)
    rig.bone("hood", "body", (246, 222), (221, 169), 48, -4.2, .04)
    rig.paint("hood", (203, 158), (269, 112), 45)
    rig.leg("staff_side", (226, 353), (198, 402), (215, 437), (180, 451), 24, 0, 26, 20)
    rig.leg("cloak_side", (292, 349), (325, 401), (350, 449), (370, 463), 26, .5, 26, 22)
    rig.bone("staff_arm", "body", (205, 235), (186, 272), 21, 7, .24)
    rig.bone("staff_hand", "staff_arm", (181, 269), (121, 261), 18, -6, .32)
    rig.bone("staff", "staff_hand", (121, 261), (97, 122), 20, -2, .23)
    rig.paint("staff", (119, 261), (144, 457), 14)
    rig.paint("staff", (66, 66), (134, 133), 44)
    rig.bone("claw_arm", "body", (328, 230), (355, 280), 26, -10, .26)
    rig.bone("claw", "claw_arm", (354, 278), (330, 355), 24, 5, .31)
    rig.bone("cape", "body", (350, 214), (418, 351), 33, -5.8, .60)
    rig.bone("hem", "body", (206, 290), (107, 348), 32, 5, .53)
    return rig


def stalker():
    rig = Rig((300, 249), (201, 241), 43, 5, 2, 0)
    rig.bone("skull", "body", (180, 242), (126, 243), 40, -4, .12)
    rig.paint("skull", (131, 186), (152, 242), 31)
    rig.leg("front", (162, 283), (138, 352), (93, 323), (55, 397), 16, 0, 25, 24)
    rig.paint("front_foot", (57, 391), (26, 413), 13)
    rig.leg("sickle", (224, 262), (250, 321), (193, 292), (207, 391), 18, .5, 21, 20)
    rig.leg("hind", (320, 253), (273, 296), (284, 344), (242, 384), 20, 0, 23, 22)
    rig.leg("outer", (352, 257), (387, 320), (422, 363), (422, 406), 17, .5, 28, 28)
    rig.bone("mantle", "body", (237, 207), (347, 222), 38, -4, .32)
    rig.bone("trailing_cloak", "mantle", (345, 216), (452, 213), 29, 6, .45)
    rig.bone("tail", "body", (336, 194), (426, 153), 23, 6, .52)
    rig.bone("tail_curl", "tail", (428, 151), (386, 103), 23, -8, .65)
    return rig


RIGS = {
    "ObsidianColossus": obsidian,
    "VenomHydra": hydra,
    "MagmaEmperor": magma,
    "EclipseSovereign": eclipse,
    "AshShaman": shaman,
    "VoidStalker": stalker,
}
BOSSES = {"ObsidianColossus", "VenomHydra", "MagmaEmperor", "EclipseSovereign"}

# Pockets of flat white backing enclosed between limbs in the original portraits.
# Named seeds protect nearby intended highlights (the Stalker's eyes and the Sovereign's star).
MATTE_SEEDS = {
    "ObsidianColossus": [(136, 356), (163, 291)],
    "VenomHydra": [(86, 350), (176, 326), (147, 366)],
    "EclipseSovereign": [(176, 267), (204, 421)],
    "AshShaman": [(137, 300), (365, 392), (155, 342), (397, 344)],
    "VoidStalker": [(275, 345), (403, 257), (429, 228), (395, 228), (439, 212)],
}


def clean_backing(source, name):
    rgba = np.array(source.convert("RGBA"))
    low = rgba[..., :3].min(axis=2)
    chroma = rgba[..., :3].max(axis=2) - low
    mask = Image.fromarray(((low > 140) & (chroma < 27) & (rgba[..., 3] > 100)).astype(np.uint8))
    for seed in MATTE_SEEDS.get(name, ()):
        if mask.getpixel(seed) == 1:
            ImageDraw.floodfill(mask, seed, 2)
    rgba[np.asarray(mask) == 2] = 0
    return Image.fromarray(rgba)


def grid_weights(rig, vertices):
    """Bind the rest mesh once; Gaussian-like capsules keep faces and equipment rigid."""
    all_weights = []
    for bone in rig.bones.values():
        weight = np.zeros(vertices.shape[:2], np.float32)
        for a, b, radius in bone.bindings:
            ab = b - a
            t = np.clip(np.sum((vertices - a) * ab, axis=-1) / np.dot(ab, ab), 0, 1)
            difference = vertices - (a + t[..., None] * ab)
            distance_sq = np.sum(difference * difference, axis=-1)
            influence = (.45 + distance_sq / (radius * radius)) ** -2.5
            weight = np.maximum(weight, influence)
        all_weights.append(weight)
    weights = np.stack(all_weights)
    return weights / weights.sum(axis=0)


def sample(field, x, y):
    x = np.clip(x, 0, field.shape[1] - 1.001)
    y = np.clip(y, 0, field.shape[0] - 1.001)
    ix, iy = x.astype(np.int32), y.astype(np.int32)
    fx, fy = (x - ix)[..., None], (y - iy)[..., None]
    top = field[iy, ix] * (1 - fx) + field[iy, ix + 1] * fx
    bottom = field[iy + 1, ix] * (1 - fx) + field[iy + 1, ix + 1] * fx
    return (top * (1 - fy) + bottom * fy).astype(np.float32)


def bake(portrait, rig, tell):
    if portrait.size != (SOURCE_SIZE, SOURCE_SIZE):
        raise ValueError(f"Rig was authored for a 512px canvas, got {portrait.size}")
    pixels = np.asarray(portrait.convert("RGBa"), dtype=np.float32)
    axis = np.arange(0, SOURCE_SIZE + 1, MESH_STEP, dtype=np.float32)
    vertices = np.stack(np.meshgrid(axis, axis), axis=-1)
    weights = grid_weights(rig, vertices)
    out_axis = ((np.arange(BAKE_SIZE, dtype=np.float32) + .5) / 2 - GUTTER) * SOURCE_SIZE / (CELL - 2 * GUTTER)
    out_x, out_y = np.meshgrid(out_axis, out_axis)
    # Pad for joint excursions beyond the original source rectangle.
    padded = np.pad(pixels, ((1, 1), (1, 1), (0, 0)))
    frames = []
    for frame in range(FRAMES):
        phase = frame / (FRAMES - 1 if tell else FRAMES)
        poses = rig.pose(phase, tell)
        displacement = np.zeros_like(vertices)
        for index, (name, bone) in enumerate(rig.bones.items()):
            pose = poses[name]
            posed = pose.origin + rotate(vertices - bone.pivot, pose.angle)
            displacement += (posed - vertices) * weights[index][..., None]
        # Sample one continuous weighted mesh across the limb joints.
        x, y = out_x.copy(), out_y.copy()
        for _ in range(9):
            offset = sample(displacement, x / MESH_STEP, y / MESH_STEP)
            x += .72 * (out_x - offset[..., 0] - x)
            y += .72 * (out_y - offset[..., 1] - y)
        rgba = np.rint(sample(padded, x + 1, y + 1)).clip(0, 255).astype(np.uint8)
        cell = Image.frombytes("RGBa", (BAKE_SIZE, BAKE_SIZE), rgba.tobytes())
        cell = cell.resize((CELL, CELL), Image.Resampling.LANCZOS).convert("RGBA")
        frames.append(cell.transpose(Image.Transpose.FLIP_LEFT_RIGHT))
    return frames


def validate_atlas(atlas, action):
    if atlas.size != (FRAMES * CELL, CELL):
        raise ValueError(f"Unexpected sheet size {atlas.size}")
    cells = [atlas.crop((i * CELL, 0, (i + 1) * CELL, CELL)) for i in range(FRAMES)]
    if len({cell.tobytes() for cell in cells}) != FRAMES:
        raise ValueError("Duplicate pose in atlas")
    margins = []
    for cell in cells:
        bounds = cell.getchannel("A").point(lambda value: 255 if value > 16 else 0).getbbox()
        if not bounds:
            raise ValueError("Empty pose")
        left, top, right, bottom = bounds
        margins.append(min(left, top, CELL - right, CELL - bottom))
    if min(margins) < 2:
        raise ValueError(f"Silhouette is clipped; minimum margin {min(margins)}px")
    if action == "walk":
        # A misplaced anchor on the last pose reads as a jump when the walk wraps.
        rgba = np.stack([np.asarray(cell.convert("RGBa"), dtype=np.float32) for cell in cells])
        changes = np.abs(rgba - np.roll(rgba, 1, axis=0)).mean(axis=(1, 2, 3))
        if changes[0] > 2 * np.median(changes):
            raise ValueError("Last-to-first transition exceeds twice the median frame difference")
    return min(margins)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, default=RESOURCES / "CapyV2/Anims")
    parser.add_argument("--creature", choices=RIGS, action="append")
    parser.add_argument("--check", action="store_true", help="Verify the committed strips without baking.")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    for name in args.creature or RIGS:
        with Image.open(RESOURCES / "CapyStory/Enemies" / (name + ".png")) as source:
            portrait = clean_backing(source, name)
            for action in (("walk", "roar") if name in BOSSES else ("walk",)):
                output = args.out / f"enemy_{name}_{action}.png"
                if args.check:
                    with Image.open(output) as atlas:
                        gutter = validate_atlas(atlas, action)
                    print(f"{output.name}: {FRAMES} unique poses, margin {gutter}px")
                    continue
                frames = bake(portrait, RIGS[name](), action == "roar")
                atlas = Image.new("RGBA", (CELL * FRAMES, CELL))
                for index, frame in enumerate(frames):
                    atlas.paste(frame, (index * CELL, 0))
                validate_atlas(atlas, action)
                atlas.save(output, optimize=True)
                print(output, flush=True)


if __name__ == "__main__":
    main()
