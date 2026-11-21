"""Build the original portrait arena and export its Unity art from Blender."""

from math import cos, pi, sin
from pathlib import Path
from random import Random

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "unity_project/Assets/_Project/Resources/CapyArt"
SOURCE = ROOT / "blender_pipeline/art"
PATH = [(-4.12, 5.35), (3.98, 5.35), (3.98, -4.30), (-4.12, -4.30), (-4.12, 1.95)]
RNG = Random(73)


def material(name, hex_color, metallic=0.0):
    channels = [int(hex_color[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    rgb = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels]
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*rgb, 1)
    mat.metallic = metallic
    return mat


def finish(name, mat, scale, bevel=0):
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.data.materials.append(mat)
    if bevel:
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        rounded = obj.modifiers.new("Rounded edges", "BEVEL")
        rounded.width = bevel
        rounded.segments = 3
        obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj


def slab(name, loc, half_size, mat, bevel=0.1):
    bpy.ops.mesh.primitive_cube_add(size=2, location=loc)
    return finish(name, mat, half_size, bevel)


def stone(name, loc, size, mat):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=loc)
    obj = finish(name, mat, size)
    obj.rotation_euler.z = RNG.uniform(0, pi)
    return obj


def disc(name, loc, size, mat, vertices=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=1, depth=1, location=loc)
    return finish(name, mat, size, min(size[2] / 4, 0.06))


def stroke(name, points, radius, mat, closed=False):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 1
    curve.bevel_depth = radius
    curve.bevel_resolution = 3
    line = curve.splines.new("POLY")
    line.points.add(len(points) - 1)
    for point, co in zip(line.points, points):
        point.co = (*co, 1)
    line.use_cyclic_u = closed
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def reeds(x, y, base, tip):
    for offset in (-0.22, 0, 0.22):
        length = RNG.uniform(0.38, 0.82)
        stroke("Reed stem", [(x + offset, y, 0.2), (x + offset * 1.6, y + length, 0.70)],
               0.032, base)
        stone("Reed head", (x + offset * 1.6, y + length, 0.69), (0.10, 0.18, 0.065), tip)


def willow(x, y, bare, leaves):
    disc("Willow trunk", (x, y, 0.45), (0.18, 0.18, 0.85), bare, 10)
    for j in range(8):
        angle = j * (pi / 4)
        position = (x + cos(angle) * 0.47, y + sin(angle) * 0.52 + 0.22, 0.85 + (j % 3) * 0.1)
        stone("Willow canopy", position, (0.43, 0.59, 0.36), leaves[j % len(leaves)])


def ring_points(x, y, z, radius, y_scale=1.0, samples=48):
    return [(x + radius * cos(i * 2 * pi / samples), y + radius * y_scale * sin(i * 2 * pi / samples), z)
            for i in range(samples)]


def arena():
    forest = material("Forest floor", "437060")
    bank = material("Mossy embankments", "577D65")
    moss = material("Soft moss", "789363")
    grass = material("Reed leaves", "829655")
    seed = material("Cattails", "A77A56")
    wood = material("Willow bark", "694A3C")
    dark = material("Basalt", "213B3C")
    rock = material("Slate", "47625E")
    pale = material("River stone", "8BA08A")
    chalk = material("Warm limestone", "C7A97F")
    sand = material("Thermal trail", "977C63")
    gold = material("Copper inlay", "BF9358", 0.18)
    water = material("Mineral water", "588784", 0.12)
    foam = material("Pale mineral ripples", "91B7A3")
    jade = material("Jade light", "79D2A6")
    gem = material("Thermal crystal", "79C5C1", 0.16)
    warm = material("Ember mushrooms", "BC7559")
    cream = material("Mushroom stems", "D0B995")

    slab("Forest island", (0, 0, -0.48), (6.25, 10.5, 0.40), forest)
    slab("Terrace", (0, 1.45, -0.24), (4.75, 5.55, 0.18), bank, 0.68)
    for name, elevation, width, mat in [
        ("Trail foundation", 0.035, 0.59, dark),
        ("Trail limestone border", 0.145, 0.50, chalk),
        ("Walkable mineral trail", 0.288, 0.39, sand),
    ]:
        road = stroke(name, [(x, y, elevation) for x, y in PATH], width, mat)
        road.scale.z = 0.26
    for start, end in zip(PATH, PATH[1:]):
        dx, dy = end[0] - start[0], end[1] - start[1]
        steps = round(Vector((dx, dy)).length / 0.45)
        for step in range(1, steps):
            t = step / steps
            x, y = start[0] + dx * t, start[1] + dy * t
            stone("Mineral paving", (x, y, 0.180), (0.10 if dy else 0.15, 0.15 if dy else 0.10, 0.018),
                  gold if step % 5 == 0 else chalk)

    slab("Raised merge garden", (0, 0.10, 0.13), (3.16, 3.44, 0.18), dark, 0.32)
    slab("Board rim", (0, 0.10, 0.28), (3.05, 3.34, 0.13), rock, 0.30)
    slab("Board soil", (0, 0.10, 0.38), (2.94, 3.23, 0.10), bank, 0.26)
    for row in range(4):
        for col in range(3):
            x, y = (col - 1) * 1.86, 2.44 - row * 1.56
            slab(f"Garden tile {row + 1}-{col + 1}", (x, y, 0.48), (0.82, 0.68, 0.10), moss, 0.18)
            slab("Tile marker", (x, y - 0.52, 0.59), (0.25, 0.025, 0.02), pale, 0.02)

    x, y = PATH[0]
    disc("Portal pedestal", (x, y, 0.30), (1.07, 1.07, 0.52), dark, 14)
    disc("Portal basin", (x, y, 0.60), (0.78, 0.78, 0.18), water, 48)
    for radius, thickness, mat in [(0.92, 0.105, rock), (0.75, 0.034, jade), (0.48, 0.018, foam)]:
        stroke("Portal concentric seal", ring_points(x, y, 0.76, radius), thickness, mat, True)
    for i in range(8):
        angle = i * pi / 4
        pos = (x + cos(angle) * 0.92, y + sin(angle) * 0.92, 0.81)
        stone("Portal copper clasp", pos, (0.15, 0.15, 0.16), gold)

    x, y = PATH[-1]
    disc("Crystal shrine base", (x, y, 0.37), (0.76, 0.76, 0.51), dark, 10)
    stroke("Shrine setting", ring_points(x, y, 0.70, 0.57, samples=10), 0.05, gold, True)
    for dx, dy, size in [(0, 0.02, 0.55), (-0.32, -0.24, 0.28), (0.29, -0.14, 0.31)]:
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=size * 0.48, radius2=0, depth=size * 1.75,
                                        location=(x + dx, y + dy, 0.78 + size * 0.55))
        crystal = finish("Thermal aquamarine", gem, (1, 1, 1))
        crystal.rotation_euler.x = -0.75
        crystal.rotation_euler.y = dx

    for x, y, size in [(-3.86, 7.52, 1.0), (3.73, 7.20, 1.1), (3.87, -5.79, 0.90), (-4.18, -6.06, 0.79)]:
        disc("Spring bank", (x, y, -0.11), (size * 1.24, size * 0.76, 0.22), rock, 20)
        disc("Spring water", (x, y, 0.019), (size, size * 0.59, 0.12), water, 32)
        for r in (0.30, 0.57, 0.82):
            stroke("Spring ripple", ring_points(x, y, 0.095, r * size, 0.50), 0.015, foam, True)
    for x, y in [(-5.02, 7.65), (4.82, 7.32), (-4.83, 3.68), (4.97, 1.9),
                 (-4.79, -2.38), (4.96, -3.2), (-4.9, -5.59), (4.9, -6.23)]:
        willow(x, y, wood, (bank, moss, grass))
    for x, y in [(-2.9, 7.46), (2.64, 7.35), (-4.94, 4.20), (4.81, 3.10),
                 (4.81, -1.91), (-4.91, -1.5), (3.95, -5.58), (-3.70, -6.12)]:
        reeds(x, y, grass, seed)
    for i in range(60):
        x, y = RNG.choice((-1, 1)) * RNG.uniform(4.55, 5.60), RNG.uniform(-7.0, 8.2)
        size = RNG.uniform(0.08, 0.30)
        stone("River pebble", (x, y, 0.2), (size, size * 0.8, size * 0.7), (pale, rock, moss)[i % 3])
    for x, y in [(-3.14, 6.40), (-2.99, 6.54), (4.67, -5.43), (4.48, -5.56), (-4.66, -4.94)]:
        disc("Mushroom stem", (x, y, 0.16), (0.06, 0.06, 0.32), cream, 12)
        stone("Mushroom cap", (x, y + 0.08, 0.35), (0.19, 0.22, 0.12), warm)

    # Dim, uncluttered areas at the top and bottom support overlaid HUD text and controls.
    slab("Header stone", (0, 8.18, 0.12), (2.45, 0.97, 0.16), dark, 0.28)
    slab("Command terrace", (0, -7.36, 0.11), (4.66, 1.52, 0.22), dark, 0.32)
    for x in (-4.53, 4.53):
        stone("Terrace inset", (x, -7.36, 0.34), (0.07, 0.33, 0.035), gold)


def camera_and_render(width, height, transparent=False):
    scene = bpy.context.scene
    bpy.ops.object.camera_add(location=(0, 0, 25), rotation=(0, 0, 0))
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 19.2
    scene.render.engine = "BLENDER_WORKBENCH"
    shading = scene.display.shading
    shading.light = "STUDIO"
    shading.color_type = "MATERIAL"
    shading.show_shadows = True
    shading.show_cavity = True
    shading.cavity_type = "BOTH"
    shading.curvature_ridge_factor = 1.05
    shading.curvature_valley_factor = 1.15
    scene.display.render_aa = "16"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = 0.55
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = transparent
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA" if transparent else "RGB"
    return scene


def main():
    SOURCE.mkdir(parents=True, exist_ok=True)
    ART.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    arena()
    scene = camera_and_render(1080, 1920)
    scene.render.filepath = str(ART / "thermal_grove.png")
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "thermal_grove.blend"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
