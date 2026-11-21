"""Original sunny thermal refuge, rendered in portrait for the Unity lobby."""

from math import cos, pi, sin
from pathlib import Path
from random import Random
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from generate_thermal_grove import ART, SOURCE, camera_and_render, disc, material, slab, stone, stroke


random = Random(945)


def contour(x, y, z, rx, ry, phase=0):
    points = []
    for i in range(64):
        t = i * 2 * pi / 64
        r = 1 + 0.075 * sin(3 * t + phase) + 0.035 * cos(7 * t + phase)
        points.append((x + rx * cos(t) * r, y + ry * sin(t) * r, z))
    return points


def terrace(name, x, y, z, rx, ry, depth, mat, phase=0):
    top = contour(x, y, z, rx, ry, phase)
    vertices = top + [(a, b, c - depth) for a, b, c in top]
    count = len(top)
    faces = [tuple(range(count)), tuple(reversed(range(count, count * 2)))]
    faces.extend((i, i + count, (i + 1) % count + count, (i + 1) % count) for i in range(count))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    bevel = obj.modifiers.new("Soft eroded rim", "BEVEL")
    bevel.width = min(depth * .35, .16)
    bevel.segments = 3
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    return obj


def willow(x, y, s, bark, foliage):
    stroke("Curved willow trunk", [(x, y, .1), (x+.12*s, y, .7*s), (x-.14*s, y+.15*s, 1.7*s)],
           .14*s, bark)
    for i in range(7):
        t = i * 2*pi/7
        dx, dy = cos(t) * .66*s, sin(t) * .56*s
        head = (x+dx, y+dy, s*(1.75 + .24*sin(2*t)))
        stroke("Willow branch", [(x, y, .72*s), (x+dx*.5, y+dy*.5, 1.36*s), head], .055*s, bark)
        stone("Willow crown", head, (.64*s, .59*s, .43*s), foliage[i % 3])
        for j in (-1, 1):
            stroke("Willow fringe", [head, (head[0]+dx*.35+j*.1, head[1]+dy*.4, head[2]-.24*s),
                                     (head[0]+dx*.45+j*.18, head[1]+dy*.43, head[2]-.56*s)],
                   .035*s, foliage[(i+1) % 3])
    stone("Crown in sunlight", (x-.13*s, y+.20*s, 2.15*s), (.77*s, .66*s, .49*s), foliage[0])


def refuge():
    deep = material("Deep turquoise", "2F9791")
    water = material("Thermal water", "4DCDC3")
    shallow = material("Warm shallows", "7AE0CC")
    ripples = material("Sunlit water", "CDF6DD")
    soil = material("Apricot clay", "A26448")
    edge = material("Biscuit limestone", "F0C88D")
    grass = material("Lemongrass", "96C36E")
    meadow = material("Sunny grass", "BED881")
    path = material("Warm sand", "E4BC83")
    stone_pale = material("Travertine", "E4D8A5")
    bark = material("Warm cedar", "805044")
    wood = material("Cedar planks", "BC7951")
    shade = material("Dark joints", "473548")
    plaster = material("Ivory plaster", "F8DBA6")
    apricot = material("Terracotta tiles", "F07C55")
    rose = material("Rose copper tiles", "CA5E58")
    ochre = material("Saffron lanterns", "FFE296")
    jade = material("Glazed teal", "329991")
    foliage = [material("Willow leaf " + str(i), c) for i, c in enumerate(("C1DD73", "80BC68", "478D60"))]

    slab("Thermal river", (0, 0, -.78), (19, 23, .4), deep)
    terrace("Turquoise bay", -.3, -.6, -.33, 7.6, 8.8, .09, water, .5)
    terrace("Inner shallows", -.3, .2, -.25, 6.4, 7.5, .08, shallow, 1.9)
    terrace("Island cliffs", -.35, .50, -.08, 4.60, 6.1, .73, soil, 1)
    terrace("Limestone shelf", -.35, .50, .02, 4.56, 6.03, .25, edge, 1)
    terrace("Meadow cap", -.35, .50, .12, 4.43, 5.88, .21, grass, 1)
    terrace("Sunlit courtyard", -.65, -.45, .15, 2.65, 3.74, .11, meadow, 4)
    route = [(-.8, -5.45, .17), (-.8, -4, .17), (-1.40, -2.75, .17),
             (-1.30, -1.44, .17), (-.62, .1, .19), (-.77, 1.22, .25), (-1.25, 2.30, .30)]
    stroke("Meandering courtyard path", route, .44, path).scale.z = .30
    for y in (-5.6, -5.25, -4.9, -4.55, -4.2):
        slab("Boardwalk plank", (-.80, y, .36), (.79, .158, .062), wood, .05)
    for x in (-1.55, -.05):
        for y in (-5.64, -4.13):
            disc("Boardwalk post", (x, y, .46), (.115, .115, .70), bark, 12)
            stone("Post cap", (x, y, .83), (.155, .155, .10), edge)
        stroke("Woven bridge rail", [(x, -5.6, .70), (x, -4.86, .54), (x, -4.15, .70)], .034, shade)

    terrace("Spring stone basin", 1.9, -.85, .24, 1.53, 1.8, .43, stone_pale, 3)
    terrace("Spring mineral rim", 1.9, -.85, .28, 1.36, 1.54, .18, jade, 3)
    terrace("Spring pool", 1.9, -.85, .31, 1.18, 1.38, .12, water, 3)
    for radius in (.32, .62, .98):
        stroke("Spring ripple", contour(1.86, -.65, .34, radius, radius * .88, 3), .017, ripples, True)
    for i in range(8):
        t = i*2*pi/8
        stone("Spring rim pebble", (1.9+1.43*cos(t), -.85+1.61*sin(t), .25),
              (.25, .23, .19), (edge, stone_pale)[i % 2])

    slab("Bathhouse foundation", (-1.35, 2.08, .25), (1.64, 1.32, .21), edge, .22)
    slab("Bathhouse wall", (-1.35, 2.10, .96), (1.33, 1.14, .65), plaster, .21)
    slab("Dark timber base", (-1.35, 2.10, .48), (1.40, 1.20, .12), wood, .12)
    for x in (-2.57, -.12):
        slab("Main corner post", (x, .98, 1.0), (.105, .11, .66), wood, .05)
    slab("Rounded doorway", (-1.34, .94, .86), (.40, .12, .48), bark, .18)
    slab("Teal door", (-1.34, .83, .84), (.31, .09, .42), jade, .15)
    stone("Brass door knob", (-1.13, .71, .84), (.06, .045, .06), ochre)
    for x in (-2.13, -.56):
        slab("Glowing window", (x, .92, 1.05), (.21, .08, .24), ochre, .09)
        slab("Window lintel", (x, .84, 1.33), (.25, .12, .06), wood, .05)
    for i in range(11):
        x = -2.98 + i*.325
        for sign in (-1, 1):
            roof = slab("Rounded ceramic roof tile", (x, 2.08+sign*.65, 1.74),
                        (.178, .84, .095), apricot if i % 3 else rose, .078)
            roof.rotation_euler.x = -sign*.60
    stroke("Glazed ridge", [(-3.13, 2.08, 2.27), (.44, 2.08, 2.27)], .102, rose)
    slab("Chimney", (-2.52, 2.60, 2.00), (.20, .20, .51), soil, .078)
    slab("Chimney cap", (-2.52, 2.60, 2.52), (.24, .24, .09), rose, .06)
    for j in range(5):
        x = -.78+j*.37
        stroke("Lantern hook", [(x, .91, 1.7), (x, .59, 1.62)], .027, shade)
        disc("Festival lantern", (x, .57, 1.48), (.105, .105, .23), ochre, 12)

    for x, y, scale in [(-4.0, 2.1, .92), (2.8, 3.27, 1.14), (-2.7, -3.0, .71),
                        (4.0, .60, .77), (-.39, 4.62, 1.20), (3.89, -3, .65),
                        (-3.5, 5.8, .83), (3.6, 5.75, 1.17)]:
        willow(x, y, scale, bark, foliage)
    for x, y in [(-3.0, -.65), (-1.9, -3.9), (2.55, -3.3), (.4, -.2), (1.1, 3.15), (-3.76, 3.6)]:
        for j in range(5):
            dx, dy = random.uniform(-.32, .32), random.uniform(-.34, .34)
            stem = (x+dx, y+dy, .18)
            top = (x+dx*1.46, y+dy*1.46, random.uniform(.49, .84))
            stroke("Reed leaf", [stem, (stem[0], stem[1], .42), top], .028, foliage[j % 3])
            stone("Rush seed head", top, (.052, .052, .115), wood)
    for i in range(56):
        t = random.uniform(0, 2*pi)
        r = random.uniform(.71, 1.03)
        x, y = -.35 + 4.4*r*cos(t), .5 + 5.6*r*sin(t)
        s = random.uniform(.06, .24)
        stone("Beach gravel", (x, y, .08), (s, s*.80, s*.65), stone_pale if i % 3 else edge)
    for x, y, s in [(-3.98,-3.6,.5), (3.3,-4.8,.67), (4.45,1.3,.55), (2.9,4.9,.62),
                    (-4.5,4.2,.59), (-4.0, .2, .49)]:
        stone("Shore boulder", (x,y,.08), (s,s*.8,s*.82), stone_pale)
        stone("Moss on boulder", (x+.07,y+.15,.27), (s*.74,s*.59,s*.50), foliage[1])
    for x, y in [(-4.7,-1.4), (4.8,1.5), (3.1,-5.5), (-2.5,5.7), (2.8,5.55), (-4.4,-4.5)]:
        for j in range(3):
            s = .25 + j*.14
            stroke("Moving water highlight", [(x+s*cos(i*.16), y+s*.45*sin(i*.16), -.15) for i in range(15)],
                   .021, ripples)
    for i in range(39):
        x, y = random.uniform(-3.5, 3.4), random.uniform(-4.0, 2.9)
        if abs(x+.8) < .75 or 0.45 < x < 3.4 and -2.7 < y < 1.0:
            continue
        stone("Meadow flower", (x,y,.18), (.073,.075,.061), (ochre, plaster, rose)[i % 3])

    scene = camera_and_render(1080, 1920)
    scene.camera.location = (7.3, -14, 19)
    scene.camera.rotation_euler = (Vector((0, .3, 0)) - scene.camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera.data.ortho_scale = 16.6
    scene.view_settings.exposure = .67
    scene.display.shading.curvature_valley_factor = .63
    return scene


def main():
    for obj in list(bpy.context.scene.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    bpy.context.preferences.filepaths.save_version = 0
    scene = refuge()
    scene.render.filepath = str(ART / "junco_refuge.png")
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
                area.spaces.active.shading.color_type = "MATERIAL"
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "junco_refuge.blend"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    if bpy.app.background:
        main()
    else:
        bpy.app.timers.register(main, first_interval=1)
