"""Model and animate the eight original capybara units and a marsh bandit."""
from math import cos, pi, sin
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from generate_thermal_grove import finish, material, slab, stone, stroke

ART_SOURCE = Path(__file__).resolve().parent / "art"
UNITS = (
    ("capi_archer", "A3B76A"), ("capi_pyro", "ED9560"),
    ("capi_frost", "7FD6E2"), ("capi_wind_totem", "91CDB0"),
    ("capi_alchemist", "C7AFEA"), ("capi_lightning", "F8D765"),
    ("capi_seismic_golem", "819482"), ("capi_solar_valkyrie", "E9A959"),
)


def egg(name, loc, scale, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=loc)
    obj = finish(name, mat, scale)
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def rod(name, a, b, radius, mat):
    return stroke(name, [a, b], radius, mat)


def holder(name, position=(0, 0, 0)):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.location = position
    return obj


def attach(obj, parent):
    world = obj.matrix_world.copy()
    obj.parent = parent
    obj.matrix_world = world


def accessories(unit_id, accent, trim):
    items = []
    def add(obj):
        items.append(obj)
        return obj

    if unit_id == "capi_archer":
        add(stroke("Recurve bamboo bow", [(0.69, -0.58, 0.23), (0.83, -0.63, 0.43),
                                           (0.81, -0.65, 0.65), (0.64, -0.58, 0.92)], 0.055, accent))
        add(rod("Bowstring", (0.69, -0.58, 0.23), (0.64, -0.58, 0.92), 0.012, trim))
        for x in (-0.45, -0.30, -0.15):
            add(rod("Bamboo arrow", (x, 0.48, 0.60), (x + 0.09, 0.54, 1.07), 0.028, trim))
        add(egg("Bamboo leaf pin", (0.20, -0.48, 1.30), (0.21, 0.08, 0.065), accent))
    elif unit_id == "capi_pyro":
        add(egg("Yuzu", (0.10, -0.31, 1.42), (0.24, 0.23, 0.23), accent))
        add(egg("Yuzu leaf", (0.26, -0.31, 1.59), (0.19, 0.075, 0.045), trim))
        add(egg("Ember pouch", (-0.45, -0.35, 0.51), (0.18, 0.17, 0.20), accent))
    elif unit_id == "capi_frost":
        add(egg("Glacier hood", (0.10, -0.22, 1.28), (0.39, 0.37, 0.22), accent))
        add(rod("Ice staff", (0.73, -0.48, 0.22), (0.73, -0.48, 1.20), 0.043, trim))
        add(stone("Ice prism", (0.73, -0.48, 1.24), (0.16, 0.14, 0.29), accent))
    elif unit_id == "capi_wind_totem":
        add(slab("Carved wind post", (0.78, 0.07, 0.64), (0.20, 0.16, 0.54), accent, 0.11))
        for z in (0.39, 0.68, 0.93):
            add(egg("Wind knot", (0.83, -0.10, z), (0.17, 0.07, 0.09), trim))
        add(stroke("Wind ribbon", [(0.78, 0, 1.14), (0.99, 0.14, 1.23), (1.15, 0.04, 1.11)], 0.048, trim))
    elif unit_id == "capi_alchemist":
        add(egg("Thermal glass flask", (0.72, -0.51, 0.48), (0.20, 0.17, 0.23), accent))
        add(slab("Flask stopper", (0.72, -0.51, 0.70), (0.07, 0.07, 0.065), trim, 0.03))
        for x in (-0.10, 0.30):
            add(egg("Alchemist goggles", (x, -0.57, 1.20), (0.18, 0.10, 0.09), accent))
    elif unit_id == "capi_lightning":
        add(egg("Storm helmet", (0.10, -0.27, 1.27), (0.39, 0.35, 0.22), accent))
        for s in (-1, 1):
            add(stroke("Helmet horn", [(0.10 + s * 0.30, -0.23, 1.27), (0.10 + s * 0.43, -0.17, 1.51),
                                        (0.10 + s * 0.37, -0.17, 1.61)], 0.073, trim))
        add(rod("Storm lance", (0.83, -0.48, 0.20), (0.72, -0.48, 1.24), 0.043, trim))
        add(stroke("Lightning tip", [(0.72, -0.49, 1.23), (0.83, -0.49, 1.43), (0.67, -0.49, 1.42),
                                      (0.77, -0.49, 1.65)], 0.060, accent))
    elif unit_id == "capi_seismic_golem":
        for x, y, z in [(-0.46, -0.35, 0.53), (0.59, -0.23, 0.64), (-0.18, 0.12, 0.96),
                        (0.30, 0.13, 1.0), (0.12, -0.24, 1.28)]:
            add(stone("Seismic armor", (x, y, z), (0.25, 0.25, 0.19), accent))
            add(stone("Moss tuft", (x + 0.06, y, z + 0.15), (0.16, 0.14, 0.048), trim))
    elif unit_id == "capi_solar_valkyrie":
        for sign in (-1, 1):
            for i in range(4):
                feather = add(egg("Copper sun feather", (sign * (0.48 + i * 0.105), 0.33, 0.87 + i * 0.11),
                                  (0.14, 0.11, 0.29), accent if i % 2 else trim))
                feather.rotation_euler.y = sign * 0.70
        add(egg("Solar brow jewel", (0.10, -0.55, 1.29), (0.13, 0.10, 0.16), accent))
        add(rod("Sun lance", (0.75, -0.46, 0.20), (0.82, -0.46, 1.42), 0.043, accent))
        add(stone("Sun lance point", (0.82, -0.46, 1.41), (0.12, 0.10, 0.22), trim))
    else:
        for x in (-0.22, 0.40):
            add(egg("Bandit face mask", (x, -0.56, 0.99), (0.23, 0.14, 0.17), trim))
        for i in range(4):
            add(egg("Bandit tail ring", (-0.64 - 0.13 * i, 0.35 + i * 0.08, 0.46 + i * 0.08),
                    (0.18, 0.14, 0.13), accent if i % 2 else trim))
    return items


def create_caiman():
    root = holder("obsidian_caiman_Root")
    jade = material("Caiman scales", "677C55")
    obsidian = material("Obsidian plates", "38394A")
    cream = material("Caiman jaw", "C2A16F")
    copper = material("Caiman crown", "E8A164")
    ink = material("Caiman eyes", "211C25")
    torso = egg("Flattened reptile torso", (0, 0.19, 0.46), (0.66, 0.65, 0.34), jade)
    jaw = egg("Broad caiman snout", (0.03, -0.63, 0.43), (0.45, 0.59, 0.19), jade)
    lower = egg("Lower jaw", (0.02, -0.65, 0.33), (0.44, 0.57, 0.105), cream)
    parts = [torso, jaw, lower]
    for side in (-1, 1):
        for y in (-0.31, 0.40):
            parts.append(egg("Reptile foot", (side * 0.55, y, 0.15), (0.29, 0.20, 0.15), jade))
        parts.append(egg("Raised amber eye", (side * 0.36, -0.37, 0.61), (0.12, 0.16, 0.13), copper))
        parts.append(egg("Slit pupil", (side * 0.40, -0.49, 0.65), (0.034, 0.045, 0.073), ink))
        for index in range(3):
            parts.append(stone("Ivory tooth", (side * 0.37, -0.62 - index * 0.13, 0.42), (0.052, 0.037, 0.086), cream))
    for i in range(5):
        parts.append(stone("Obsidian back plate", (0, 0.08 + i * 0.14, 0.72), (0.16, 0.14, 0.20), obsidian))
    parts.append(stone("Obsidian crest", (0, -0.19, 0.74), (0.24, 0.20, 0.39), copper))
    tail = stroke("Curving caiman tail", [(0, 0.50, 0.40), (-0.33, 0.84, 0.27), (-0.77, 0.88, 0.21),
                                         (-1.0, 0.59, 0.17)], 0.14, jade)
    parts.append(tail)
    bpy.context.view_layer.update()
    for part in parts:
        attach(part, root)
    for f in range(1, 17):
        torso.scale.z = 0.34 * (1 + 0.07 * sin((f - 1) * pi / 2))
        lower.rotation_euler.x = 0.13 if f in (2, 6, 7, 8, 12) else 0
        torso.keyframe_insert(data_path="scale", frame=f)
        lower.keyframe_insert(data_path="rotation_euler", frame=f)


def create_unit(unit_id, hex_accent, index):
    is_bandit = unit_id == "marsh_bandit"
    fur = material(unit_id + " fur", "8D8A83" if is_bandit else ("A67C5B" if index % 2 else "BB8D64"))
    muzzle = material(unit_id + " muzzle", "DDD0B6" if is_bandit else "D5A779")
    shade = material(unit_id + " paws", "5B524F" if is_bandit else "895F48")
    black = material(unit_id + " ink", "2B2925")
    white = material(unit_id + " glint", "F4EBDA")
    accent = material(unit_id + " accent", hex_accent)
    trim = material(unit_id + " trim", "3B3935" if is_bandit else ("EFD7A3" if index >= 4 else "607B51"))

    root = holder(unit_id + "_Root")
    pose = holder(unit_id + " TorsoRig", (0, 0, 0.60))
    look = holder(unit_id + " FaceRig", (0.10, -0.24, 0.88))
    gear = holder(unit_id + " GearRig", (0, 0, 0.76))
    body = egg("Rounded coat", (0.0, 0.10, 0.53), (0.66, 0.51, 0.50), fur)
    if unit_id == "capi_seismic_golem":
        body.scale *= 1.08
    face = [
        egg("Rounded head", (0.10, -0.22, 0.89), (0.48, 0.43, 0.38), fur),
        egg("Broad muzzle", (0.11, -0.54, 0.79), (0.31, 0.28, 0.20), muzzle),
        egg("Small nose", (0.11, -0.78, 0.85), (0.085, 0.038, 0.048), black),
    ]
    feet = []
    blink = []
    for side in (-1, 1):
        x = 0.10 + 0.31 * side
        face += [
            egg("Round ear", (x, -0.11, 1.19), (0.13, 0.11, 0.16), fur),
            egg("Inner ear", (x, -0.20, 1.20), (0.075, 0.038, 0.086), shade),
            egg("Muzzle cheek", (0.1 + 0.24 * side, -0.57, 0.77), (0.11, 0.069, 0.048), shade),
        ]
        for y in (-0.34, 0.29):
            feet.append(egg("Planted paw", (0.38 * side, y, 0.14), (0.21, 0.22, 0.14), shade))
        e = holder("Eye blink pivot", (0.1 + 0.239 * side, -0.614, 0.961))
        eye = egg("Dark eye", tuple(e.location), (0.049, 0.032, 0.062), black)
        dot = egg("Eye glint", (e.location.x + 0.012, -0.643, 0.982), (0.014, 0.010, 0.016), white)
        bpy.context.view_layer.update()
        attach(eye, e)
        attach(dot, e)
        blink.append(e)
    equipment = accessories(unit_id, accent, trim)
    bpy.context.view_layer.update()
    for child in feet + [pose, look, gear]:
        attach(child, root)
    attach(body, pose)
    for child in face + blink:
        attach(child, look)
    for child in equipment:
        attach(child, gear)

    look_rest = look.location.copy()
    for f in range(1, 17):
        breath = (0, 0.022, 0.032, 0.018)[f - 1] if f <= 4 else 0
        lean = (0, -0.06, 0.13, 0.19, 0.07, 0)[f - 5] if 5 <= f <= 10 else 0
        bounce = (0, 0.044, 0.07, 0)[f - 11] if 11 <= f <= 14 else 0
        hit = (0.88, 1.05)[f - 15] if f >= 15 else 1
        pose.scale = (1 + (1 - hit) * 0.55, 1, (1 + breath) * hit)
        look.location = look_rest
        look.location.z += breath + bounce + (hit - 1) * 0.23
        look.rotation_euler.x = lean
        gear.rotation_euler.y = 0.04 * sin((f - 1) * pi / 2) + lean * 0.85
        pose.keyframe_insert(data_path="scale", frame=f)
        look.keyframe_insert(data_path="rotation_euler", frame=f)
        look.keyframe_insert(data_path="location", frame=f)
        gear.keyframe_insert(data_path="rotation_euler", frame=f)
        for eye in blink:
            eye.scale.z = 0.11 if f == 3 else 1
            eye.keyframe_insert(data_path="scale", frame=f)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    for index, (name, accent) in enumerate(UNITS + (("marsh_bandit", "948779"),)):
        create_unit(name, accent, index)
    create_caiman()
    scene = bpy.context.scene
    scene.frame_start, scene.frame_end = 1, 16
    scene.frame_set(1)
    ART_SOURCE.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(ART_SOURCE / "capybara_units.blend"))


if __name__ == "__main__":
    main()
