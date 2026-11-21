"""Render 512-pixel RGBA animation frames from the original Blender models."""
from pathlib import Path
from mathutils import Vector
import bpy

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / "unity_project/Assets/_Project/Resources/CapyArt/Units"
SEQUENCES = {"idle": (1, 4), "attack": (5, 10), "special": (11, 14), "hit": (15, 16)}


def main():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.display.render_aa = "8"
    shading = scene.display.shading
    shading.light = "STUDIO"
    shading.color_type = "MATERIAL"
    shading.show_shadows = True
    shading.show_cavity = True
    shading.cavity_type = "BOTH"

    bpy.ops.object.camera_add(location=(3.4, -7.0, 2.9))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0.03, 0, 1.02)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 2.5
    scene.camera = camera

    roots = [obj for obj in scene.objects if obj.name.endswith("_Root")]
    for root in roots:
        visible = set(root.children_recursive)
        for obj in scene.objects:
            if obj.type in {"MESH", "CURVE"}:
                obj.hide_render = obj not in visible
        unit = root.name.removesuffix("_Root")
        unit_dir = ART / unit
        unit_dir.mkdir(parents=True, exist_ok=True)
        for sequence, (first, last) in SEQUENCES.items():
            for index, frame in enumerate(range(first, last + 1), 1):
                scene.frame_set(frame)
                scene.render.filepath = str(unit_dir / f"{sequence}_{index:02}.png")
                bpy.ops.render.render(write_still=True)
        print(f"Rendered {unit}", flush=True)


if __name__ == "__main__":
    main()