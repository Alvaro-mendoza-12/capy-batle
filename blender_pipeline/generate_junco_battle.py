"""Relight the thermal arena and replace square staging tiles with stone pedestals."""

from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_thermal_grove as grove


PALETTE = {
    "Forest floor": "527D58",
    "Mossy embankments": "8AB170",
    "Soft moss": "A2C680",
    "Reed leaves": "B6CD65",
    "Basalt": "376761",
    "Slate": "619382",
    "River stone": "C2DC9A",
    "Warm limestone": "F6D3A0",
    "Thermal trail": "CB9A65",
    "Copper inlay": "F2AE60",
    "Mineral water": "48BEB5",
    "Pale mineral ripples": "B5F2DB",
    "Jade light": "97FFD1",
    "Thermal crystal": "77E9D9",
    "Ember mushrooms": "E98457",
}


def main():
    for obj in list(bpy.context.scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    source_material = grove.material
    grove.material = lambda name, color, metallic=0: source_material(name, PALETTE.get(name, color), metallic)
    try:
        grove.arena()
    finally:
        grove.material = source_material
    for obj in list(bpy.context.scene.objects):
        if obj.name.startswith(("Garden tile", "Tile marker", "Header stone", "Command terrace", "Terrace inset")):
            bpy.data.objects.remove(obj, do_unlink=True)
    footing = grove.material("Carved junco stone", "69A084")
    cap = grove.material("Warm capstone", "C2CF94")
    mark = grove.material("Gold crescent inlays", "EDCF7E")
    for row in range(4):
        for col in range(3):
            x, y = (col - 1) * 1.86, 2.44 - row * 1.56
            grove.disc("Carved stone footing", (x, y, .45), (.83, .69, .29), footing, 12)
            grove.disc("Limestone seat", (x, y, .57), (.77, .62, .17), cap, 12)
            dots = grove.ring_points(x, y, .664, .63, .80, 32)
            grove.stroke("Engraved copper arc", dots[16:30], .025, mark)
    scene = grove.camera_and_render(1080, 1920)
    scene.view_settings.exposure = .66
    scene.display.shading.curvature_valley_factor = .76
    scene.render.filepath = str(grove.ART / "thermal_grove_sun.png")
    bpy.context.preferences.filepaths.save_version = 0
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
                area.spaces.active.shading.color_type = "MATERIAL"
    bpy.ops.wm.save_as_mainfile(filepath=str(grove.SOURCE / "thermal_grove_sun.blend"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    if bpy.app.background:
        main()
    else:
        bpy.app.timers.register(main, first_interval=1)
