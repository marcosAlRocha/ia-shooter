"""Renderiza pré-visualizações dos modelos do Project Vanguard (revisão visual sem abrir o Unity).

Uso (headless):
    blender -b --factory-startup -P preview_scene.py -- <pasta_de_saida>

Gera:
  preview_game.png   - a pista como no jogo: câmera a 50 graus, FOV 45, retrato 540x960, tropa, inimigos, obstáculos
  preview_models.png - todos os modelos lado a lado, em vista 3/4
  preview_boss_*.png - cada boss visto pela câmera do jogo

Coordenadas: Unity (x, y, z) = Blender (x, z, y). A câmera do jogo está em (0, 16,1, -8,5) com pitch de 50 graus.
"""

import math
import os
import sys

sys.dont_write_bytecode = True  # não cria __pycache__ dentro de Assets/ (o Unity importaria os .pyc)

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import generate_models as gm  # noqa: E402
import vanguard_lib as lib  # noqa: E402


def srgb(hex_color):
    return lib.srgb_hex_to_linear(hex_color)[:3]


def setup_render(width, height):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.film_transparent = False
    shading = scene.display.shading
    shading.light = "STUDIO"
    shading.color_type = "VERTEX"
    shading.show_shadows = False
    shading.show_cavity = False
    scene.view_settings.view_transform = "Standard"
    scene.display_settings.display_device = "sRGB"
    world = scene.world or bpy.data.worlds.new("World")
    scene.world = world
    world.use_nodes = False
    world.color = srgb("#0F1420")
    return scene


def make_camera(location, euler_deg, fov_deg=45.0, ortho_scale=None):
    data = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = location
    cam.rotation_euler = [math.radians(a) for a in euler_deg]
    data.sensor_fit = "VERTICAL"
    data.lens_unit = "FOV"
    data.angle = math.radians(fov_deg)
    data.clip_end = 400
    if ortho_scale:
        data.type = "ORTHO"
        data.ortho_scale = ortho_scale
    bpy.context.scene.camera = cam
    PLACED.append(cam)
    return cam


def game_camera():
    """Câmera do jogo (Unity (0,16.1,-8.5), pitch 50, FOV 45) em coordenadas do Blender."""
    return make_camera((0.0, -8.5, 16.1), (90.0 - 50.0, 0.0, 0.0), 45.0)


PLACED = []


def clear_placed():
    """Remove as cópias (e câmeras) da cena anterior, para os renders não se acumularem."""
    for obj in PLACED:
        bpy.data.objects.remove(obj, do_unlink=True)
    PLACED.clear()


def place(obj, x, y, rotation_z=0.0, scale=1.0, z=0.0):
    copy = obj.copy()
    copy.data = obj.data
    copy.hide_render = False  # o original fica oculto; a cópia aparece
    copy.hide_viewport = False
    bpy.context.scene.collection.objects.link(copy)
    copy.location = (x, y, z)
    copy.rotation_euler = (0.0, 0.0, math.radians(rotation_z))
    copy.scale = (scale, scale, scale)
    PLACED.append(copy)
    return copy


def build_library():
    """Constrói uma instância de cada modelo (fora da vista) para depois duplicar."""
    library = {}
    for builder in gm.MODELS:
        model = builder()
        obj = model.build()
        obj.location = (0, -500, 0)
        library[obj.name] = obj
    return library


def fermat(index, spacing=0.28):
    angle = index * math.pi * (3.0 - math.sqrt(5.0))
    radius = spacing * math.sqrt(index)
    return radius * math.cos(angle), radius * math.sin(angle)


def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print(f"PREVIEW {path}")
    clear_placed()


def hide_library(library):
    for obj in library.values():
        obj.hide_render = True


def scene_game(library, out_dir, squad=40):
    scene = setup_render(540, 960)
    hide_library(library)
    game_camera()

    for i in range(6):                                                    # pista (esteira)
        place(library["TrackSegment"], 0, -6 + i * 12)
    for side in (-1, 1):                                                  # cones e barreiras ao longo da pista
        for i in range(6):
            base = -6 + i * 12
            place(library["Barrier"], side * 6.1, base - 3.2, 90)
            place(library["Barrier"], side * 6.1, base + 3.6, 90)
            for k in range(3):
                place(library["Cone"], side * 5.25, base - 1.0 + k * 1.3, 0, z=0.1)

    for i in range(squad):                                                # tropa (Fermat)
        x, y = fermat(i)
        place(library["Soldier"], x, y)

    for x, y in ((-1.5, 11.0), (-0.3, 11.6), (0.9, 11.2)):                # zumbis vindo em direção à tropa
        place(library["Zombie"], x, y, 180)
    place(library["ZombieArmored"], 2.4, 15.0, 180)
    place(library["Barrel"], -3.2, 9.0, 180)
    place(library["Barrel"], -2.4, 9.8, 180)
    place(library["WeaponCrate"], 0.0, 7.0, 180)
    place(library["ConcreteBlock"], 2.2, 19.0, 180)
    place(library["Zombie"], -2.8, 21.0, 180)

    render(os.path.join(out_dir, "preview_game.png"))


def scene_boss(library, out_dir, name, squad=60):
    scene = setup_render(540, 960)
    hide_library(library)
    game_camera()

    for i in range(6):
        place(library["TrackSegment"], 0, -6 + i * 12)
    for i in range(squad):
        x, y = fermat(i)
        place(library["Soldier"], x, y)
    place(library[name], 0.0, 14.0, 180)

    render(os.path.join(out_dir, f"preview_{name.lower()}.png"))


def scene_models(library, out_dir):
    scene = setup_render(1600, 900)
    hide_library(library)

    shown = ["Soldier", "Zombie", "ZombieArmored", "Barrel", "WeaponCrate", "Cone", "Barrier", "ConcreteBlock"]
    x = 0.0
    for name in shown:
        obj = library[name]
        width = max(obj.dimensions.x, obj.dimensions.y)
        scale = 1.0 / max(width, 0.6) if name in ("Soldier", "Cone") else 1.0
        scale = 4.0 if name == "Soldier" else (3.0 if name == "Cone" else 1.0)
        place(obj, x + width * scale * 0.5, 0, 200, scale)
        x += max(width * scale, 0.9) + 0.8

    center = x / 2.0
    make_camera((center, -9.0, 5.5), (72.0, 0.0, 0.0), 32.0)
    render(os.path.join(out_dir, "preview_models.png"))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out_dir = os.path.abspath(argv[0]) if argv else os.getcwd()
    os.makedirs(out_dir, exist_ok=True)

    lib.reset_scene()
    library = build_library()

    scene_game(library, out_dir)
    scene_models(library, out_dir)
    for boss in ("Boss_Brute", "Boss_Tank", "Boss_Colossus"):
        scene_boss(library, out_dir, boss)


if __name__ == "__main__":
    main()
