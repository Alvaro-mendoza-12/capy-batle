"""Keyframe eight poses for the camp capys and the marsh raider."""

from math import cos, pi, sin
from pathlib import Path
import sys

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "blender_pipeline"))
from generate_thermal_grove import material, stone, stroke

SOURCE = ROOT / "blender_pipeline/art"
ART = ROOT / "unity_project/Assets/_Project/Resources/CapyArt/Units"
ACTORS = ("capi_archer", "capi_alchemist", "capi_frost", "marsh_bandit")


def key_walk(root):
    feet = sorted((p for p in root.children if p.name.startswith("Planted paw")), key=lambda p: (p.location.x, p.location.y))
    rest = [p.location.copy() for p in feet]
    torso = next(p for p in root.children if "TorsoRig" in p.name)
    visor = next(p for p in root.children if "FaceRig" in p.name)
    gear = next(p for p in root.children if "GearRig" in p.name)
    parts = (torso, visor, gear)
    poses = [p.location.copy() for p in parts]
    for frame in range(17, 26):
        t = (frame - 17) * (2*pi/8)
        for index, paw in enumerate(feet):
            stride = t if index in (0, 3) else t + pi
            paw.location = rest[index] + Vector((0, .105*cos(stride), .108*max(0, sin(stride))))
            paw.rotation_euler.x = .23*sin(stride)
            paw.keyframe_insert(data_path="location", frame=frame)
            paw.keyframe_insert(data_path="rotation_euler", frame=frame)
        for part, saved in zip(parts, poses):
            part.location = saved + Vector((.026*sin(t), 0, .043*(.5-.5*cos(2*t))))
            part.keyframe_insert(data_path="location", frame=frame)
        visor.rotation_euler = (.022*cos(2*t), .042*sin(t), 0)
        visor.keyframe_insert(data_path="rotation_euler", frame=frame)
        gear.rotation_euler = (.064*sin(t), -.032*cos(t), 0)
        gear.keyframe_insert(data_path="rotation_euler", frame=frame)


def main():
    scene = bpy.context.scene
    scene.frame_set(1)
    for unit in ACTORS:
        key_walk(bpy.data.objects[unit + "_Root"])
    bpy.ops.object.camera_add(location=(3.4, -7.0, 2.9))
    camera = bpy.context.object
    camera.name = "Walk poses"
    camera.rotation_euler = (Vector((.03, 0, 1.02)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.50
    scene.camera = camera
    scene.frame_end = 25
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = scene.render.resolution_y = 384
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.exposure = .45
    scene.display.render_aa = "8"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"

    # Turn the elite marauder's silhouette into a plate-backed raider.
    raider = bpy.data.objects["marsh_bandit_Root"]
    iron = material("Iridescent mineral armour", "62698B")
    edge = material("Blue-grey shell joints", "A0ACC0")
    armor = []
    for i in range(3):
        part = stone("Raider shell plate", (0., .09 + i*.234, .88 - i*.061), (.61-i*.07, .22, .18), iron)
        part.parent = raider
        armor.append(part)
        part = stroke("Pale plate ridge", [(-.35, .05+i*.23, .93), (0, .10+i*.23, 1.042-i*.055),
                                            (.35, .05+i*.23, .93)], .045, edge)
        part.parent = raider
        armor.append(part)
    for x in (-.27, .46):
        horn = stone("Shell shoulder spikes", (x, .13, 1.10), (.105, .13, .20), edge)
        horn.parent = raider
        armor.append(horn)
    scene.frame_set(17)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "junco_walks.blend"))
    for unit in (*ACTORS, "marsh_armored"):
        root = raider if unit == "marsh_armored" else bpy.data.objects[unit + "_Root"]
        visible = set(root.children_recursive)
        if unit != "marsh_armored":
            visible.difference_update(armor)
        for obj in scene.objects:
            if obj.type in {"MESH", "CURVE"}:
                obj.hide_render = obj not in visible
        destination = ART / unit
        destination.mkdir(parents=True, exist_ok=True)
        for i in range(8):
            scene.frame_set(17+i)
            scene.render.filepath = str(destination / f"walk_{i+1:02}.png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    if bpy.app.background:
        main()
    else:
        bpy.app.timers.register(main, first_interval=1)
