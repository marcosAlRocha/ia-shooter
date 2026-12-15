"""Gera todos os modelos do Project Vanguard (FBX com Vertex Colors) em Assets/_Project/Art/Models.

Uso (headless):
    blender -b --factory-startup -P generate_models.py -- [pasta_de_saida]

Sem argumento, grava em ../Models (relativo a este arquivo). Pelo Unity: menu Vanguard/Art/Generate Models (Blender).
Cada modelo respeita um orçamento de triângulos; o script falha se algum estourar.
"""

import os
import sys

sys.dont_write_bytecode = True  # não cria __pycache__ dentro de Assets/ (o Unity importaria os .pyc)

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import vanguard_lib as lib  # noqa: E402
from vanguard_lib import Model  # noqa: E402

P = {
    # soldado
    "uniform": "#3A7BFF", "uniform_dark": "#2B57B8", "vest": "#233A63", "helmet": "#2D3E6B",
    "skin": "#E8B890", "boot": "#1E1E22", "gun": "#2A2A2E", "gun_light": "#4C4C55",
    # zumbis
    "zombie": "#7DAA5C", "zombie_dark": "#587B3F", "rag": "#6B5B73", "blood": "#8E1B1B", "eye": "#F2E34A",
    # blindado / metal
    "armor": "#6C7380", "armor_dark": "#454A55", "armor_light": "#9AA3B0", "rust": "#8A5A3A",
    # barril, caixote, concreto
    "barrel": "#D8431F", "barrel_dark": "#8E2B12", "hazard": "#F2C230", "black": "#202024",
    "wood": "#9A6B3C", "wood_dark": "#6E4A27", "metal": "#B8BEC6", "crate_red": "#C23B3B",
    "concrete": "#9B9EA3", "concrete_dark": "#74777C", "concrete_light": "#B4B7BC", "rebar": "#6B4E3A",
    # pista
    "asphalt": "#3C4047", "asphalt_light": "#4A4E56", "line": "#E8E8E8", "line_yellow": "#E6C229",
    "curb": "#B7B9BE", "grass": "#4E7A3C", "cone": "#FF7A1A", "white": "#F2F2F2", "barrier_red": "#D13B3B",
    # bosses
    "brute": "#6B3D8F", "brute_dark": "#4A2A66", "bone": "#E9E2C8", "glow": "#FF3B30",
    "tank": "#59634A", "tank_dark": "#3C4433", "light": "#FFE27A",
    "colossus": "#8C2F39", "colossus_dark": "#5E1D25", "gold": "#E0B040",
}


# --------------------------------------------------------------------------------------------------------------------
# Soldado
# --------------------------------------------------------------------------------------------------------------------

def soldier():
    m = Model("Soldier", 300)
    for x in (-0.055, 0.055):
        m.box(P["boot"], (x, 0.015, 0.03), (0.075, 0.12, 0.06))
        m.box(P["uniform_dark"], (x, 0.0, 0.17), (0.07, 0.07, 0.22))
    m.box(P["uniform"], (0, 0, 0.38), (0.21, 0.12, 0.20))
    m.box(P["vest"], (0, 0.005, 0.40), (0.23, 0.14, 0.13))
    m.sphere(P["skin"], (0, 0, 0.54), 0.055, u=6, v=4)
    m.sphere(P["helmet"], (0, 0, 0.57), 0.068, u=6, v=3, scale=(1, 1, 0.8))
    for x in (-0.13, 0.13):                                   # braços apontando para a frente
        m.box(P["uniform"], (x, 0.05, 0.40), (0.05, 0.16, 0.05))
    m.box(P["gun"], (0.07, 0.17, 0.39), (0.035, 0.34, 0.05))  # rifle
    m.box(P["gun_light"], (0.07, 0.04, 0.37), (0.04, 0.10, 0.07))
    return m


# --------------------------------------------------------------------------------------------------------------------
# Zumbis
# --------------------------------------------------------------------------------------------------------------------

def _zombie(m, k, armored):
    """Zumbi curvado olhando para +Y. Todas as medidas multiplicadas por `k`."""
    def at(x, y, z):
        return (x * k, y * k, z * k)

    def sz(x, y, z):
        return (x * k, y * k, z * k)

    for x in (-0.09, 0.09):
        m.box(P["zombie_dark"], at(x, 0.0, 0.19), sz(0.10, 0.10, 0.38))           # pernas
        m.box(P["boot"], at(x, 0.03, 0.03), sz(0.11, 0.18, 0.06))                  # pés
    m.box(P["rag"], at(0, 0.02, 0.50), sz(0.36, 0.24, 0.30), rotation=(-12, 0, 0))   # torso inclinado para a frente
    m.box(P["zombie"], at(0, 0.10, 0.74), sz(0.34, 0.20, 0.18), rotation=(-18, 0, 0))  # peito/ombros
    m.box(P["blood"], at(0.05, 0.17, 0.70), sz(0.14, 0.02, 0.12), rotation=(-18, 0, 0))
    m.sphere(P["zombie"], at(0, 0.16, 0.92), 0.14 * k, u=6, v=4)                    # cabeça
    for x in (-0.05, 0.05):
        m.box(P["eye"], at(x, 0.27, 0.95), sz(0.04, 0.02, 0.03))                   # olhos
    for x in (-0.25, 0.25):
        m.box(P["zombie"], at(x, 0.30, 0.74), sz(0.09, 0.52, 0.09))                # braços esticados à frente
        m.box(P["zombie_dark"], at(x, 0.58, 0.74), sz(0.11, 0.10, 0.11))           # mãos

    if armored:
        for x in (-0.25, 0.25):
            m.box(P["armor"], at(x, 0.08, 0.84), sz(0.18, 0.28, 0.08))              # ombreiras
        m.box(P["armor_dark"], at(0, 0.20, 0.64), sz(0.38, 0.06, 0.36), rotation=(-18, 0, 0))  # peitoral
        m.box(P["armor"], at(0, 0.14, 1.02), sz(0.30, 0.30, 0.10))                  # capacete
        m.box(P["armor_light"], at(0, 0.62, 0.62), sz(0.46, 0.06, 0.56))            # escudo
        m.box(P["rust"], at(0, 0.66, 0.62), sz(0.20, 0.03, 0.30))
    return m


def zombie():
    return _zombie(Model("Zombie", 400), 1.0, armored=False)


def zombie_armored():
    return _zombie(Model("ZombieArmored", 500), 1.4, armored=True)


# --------------------------------------------------------------------------------------------------------------------
# Bosses (largura de pista inteira: X de -4,3 a +4,3)
# --------------------------------------------------------------------------------------------------------------------

def boss_brute():
    m = Model("Boss_Brute", 700)
    m.box(P["brute"], (0, 0, 1.15), (3.8, 1.9, 1.7))                       # tronco
    m.box(P["brute_dark"], (0, 0.5, 0.75), (3.0, 1.0, 1.0))                # barriga
    for s in (-1, 1):
        m.box(P["brute"], (s * 2.5, 0, 1.55), (1.5, 1.5, 1.4))             # ombros
        m.box(P["brute_dark"], (s * 3.45, 0.1, 1.05), (1.1, 1.3, 2.0))     # braços
        m.sphere(P["brute"], (s * 3.55, 0.6, 0.85), 0.8, u=6, v=4)         # punhos
        m.box(P["brute_dark"], (s * 1.0, 0, 0.35), (1.1, 1.3, 0.7))        # pernas
    m.sphere(P["brute"], (0, 0.25, 2.35), 0.72, u=8, v=5)                  # cabeça
    for s in (-1, 1):
        m.box(P["glow"], (s * 0.3, 0.9, 2.45), (0.22, 0.06, 0.12))         # olhos
    m.box(P["bone"], (0, 0.92, 2.1), (0.7, 0.08, 0.12))                    # dentes
    for i, x in enumerate((-3.0, -1.8, -0.6, 0.6, 1.8, 3.0)):               # espinhos nas costas/ombros
        m.cone(P["bone"], (x, -0.7, 2.15 + (0.2 if i in (2, 3) else 0.0)), 0.28, 0.9, segments=5, rotation=(-25, 0, 0))
    return m


def boss_tank():
    m = Model("Boss_Tank", 700)
    m.box(P["tank"], (0, 0, 0.8), (7.2, 2.2, 1.0))                        # chassi
    for s in (-1, 1):
        m.box(P["tank_dark"], (s * 3.85, 0, 0.55), (0.9, 2.5, 1.1))        # esteiras
        m.box(P["armor_dark"], (s * 3.85, 0, 1.18), (1.0, 2.6, 0.16))      # para-lamas
        m.box(P["light"], (s * 3.4, 1.12, 1.0), (0.3, 0.08, 0.2))          # faróis
    m.box(P["tank_dark"], (0, -0.1, 1.55), (4.2, 1.6, 0.5))               # superestrutura
    m.cylinder(P["tank"], (0, -0.1, 1.95), 0.95, 0.5, segments=8)          # torre
    m.cylinder(P["armor_dark"], (0, 0.95, 1.95), 0.2, 1.3, segments=6, rotation=(-90, 0, 0))    # canhão
    m.cylinder(P["armor"], (0, 1.65, 1.95), 0.27, 0.25, segments=6, rotation=(-90, 0, 0))       # boca
    for x in (-2.4, -1.2, 1.2, 2.4):
        m.box(P["armor_light"], (x, 1.12, 0.85), (0.9, 0.06, 0.5))         # placas frontais
    m.box(P["glow"], (0, -0.1, 2.4), (0.5, 0.5, 0.18))                     # luz de alerta
    return m


def boss_colossus():
    m = Model("Boss_Colossus", 700)
    m.box(P["colossus"], (0, 0, 0.9), (3.2, 1.6, 1.8))                    # tronco
    m.box(P["colossus_dark"], (0, 0.5, 0.6), (2.4, 0.8, 1.0))
    for s in (-1, 1):
        m.sphere(P["colossus"], (s * 2.5, 0, 1.6), 0.95, u=7, v=4)         # ombros
        m.box(P["colossus_dark"], (s * 3.5, 0.2, 0.9), (0.9, 1.1, 1.8))    # braços
        m.sphere(P["colossus"], (s * 3.5, 0.55, 0.75), 0.62, u=6, v=4)     # mãos
        m.cone(P["gold"], (s * 2.5, 0, 2.55), 0.3, 0.8, segments=5)        # pontas das ombreiras
    m.sphere(P["colossus"], (0, 0.3, 2.35), 0.95, u=8, v=5)               # cabeça
    for s in (-1, 1):
        m.box(P["light"], (s * 0.38, 1.18, 2.5), (0.3, 0.06, 0.16))        # olhos brilhantes
        m.cone(P["bone"], (s * 0.65, 0.2, 3.1), 0.2, 0.9, segments=5, rotation=(0, s * 18, 0))   # chifres
    m.cone(P["gold"], (0, 0.3, 3.25), 0.3, 0.7, segments=5)                # coroa
    m.box(P["colossus_dark"], (0, 1.2, 1.95), (0.9, 0.12, 0.25))           # boca
    return m


# --------------------------------------------------------------------------------------------------------------------
# Objetos de cenário e obstáculos
# --------------------------------------------------------------------------------------------------------------------

def barrel():
    m = Model("Barrel", 150)
    m.cylinder(P["barrel"], (0, 0, 0.6), 0.42, 1.2, segments=8)
    for z in (0.22, 0.6, 0.98):
        m.cylinder(P["barrel_dark"], (0, 0, z), 0.44, 0.1, segments=8)
    m.box(P["hazard"], (0, 0.43, 0.6), (0.24, 0.03, 0.24), rotation=(0, 0, 0))   # etiqueta de perigo
    return m


def weapon_crate():
    m = Model("WeaponCrate", 150)
    m.box(P["wood"], (0, 0, 0.5), (1.4, 1.4, 1.0))
    for x in (-0.62, 0.62):
        for y in (-0.62, 0.62):
            m.box(P["wood_dark"], (x, y, 0.5), (0.16, 0.16, 1.02))
    for y in (-0.3, 0.3):
        m.box(P["metal"], (0, y, 1.0), (1.42, 0.12, 0.04))
    m.box(P["crate_red"], (0, 0.71, 0.5), (0.7, 0.03, 0.4))                      # placa na frente
    m.box(P["gun"], (0, 0.73, 0.52), (0.5, 0.02, 0.08))                          # silhueta de arma
    m.box(P["gun"], (-0.15, 0.73, 0.44), (0.08, 0.02, 0.16))
    return m


def concrete_block():
    m = Model("ConcreteBlock", 200)
    m.box(P["concrete"], (0, 0, 0.7), (3.0, 1.5, 1.4))
    m.box(P["concrete_light"], (0, 0, 1.45), (2.8, 1.3, 0.12))
    for i in range(4):                                                            # faixas de alerta na frente
        color = P["hazard"] if i % 2 == 0 else P["black"]
        m.box(color, (-1.05 + i * 0.7, 0.76, 0.35), (0.34, 0.02, 0.3), rotation=(0, 0, 0))
    for x in (-1.0, 0.0, 1.0):
        m.cylinder(P["rebar"], (x, 0.3, 1.75), 0.04, 0.5, segments=5)
    m.box(P["concrete_dark"], (0, 0, 0.08), (3.1, 1.6, 0.16))                    # base
    return m


def track_segment():
    """Segmento de pista de 12 m (eixo Y) com a origem no centro. Pista jogável: X de -5 a +5."""
    m = Model("TrackSegment", 400)
    m.box(P["grass"], (0, 0, -0.16), (30.0, 12.0, 0.1))
    m.box(P["asphalt"], (0, 0, -0.05), (10.0, 12.0, 0.1))
    for y in (-3.0, 3.0):
        m.box(P["asphalt_light"], (0, y, 0.002), (10.0, 1.6, 0.02))              # faixas que mostram a rolagem
    for s in (-1, 1):
        m.box(P["curb"], (s * 5.25, 0, 0.0), (0.5, 12.0, 0.2))
        m.box(P["line_yellow"], (s * 4.7, 0, 0.012), (0.12, 12.0, 0.02))
    for y in (-4.0, 0.0, 4.0):
        m.box(P["line"], (0, y, 0.012), (0.14, 2.2, 0.02))
    return m


def cone():
    m = Model("Cone", 100)
    m.box(P["concrete_dark"], (0, 0, 0.02), (0.34, 0.34, 0.04))
    m.cone(P["cone"], (0, 0, 0.29), 0.14, 0.5, segments=8)
    m.cylinder(P["white"], (0, 0, 0.27), 0.092, 0.09, segments=8, radius_top=0.082)
    return m


def barrier():
    m = Model("Barrier", 100)
    m.box(P["concrete"], (0, 0, 0.15), (1.8, 0.45, 0.30))
    m.box(P["white"], (0, 0, 0.43), (1.8, 0.25, 0.26))
    for i in range(3):
        m.box(P["barrier_red"], (-0.6 + i * 0.6, 0, 0.43), (0.3, 0.26, 0.27))
    return m


MODELS = [
    soldier, zombie, zombie_armored, boss_brute, boss_tank, boss_colossus,
    barrel, weapon_crate, concrete_block, track_segment, cone, barrier,
]


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out_dir = os.path.abspath(argv[0]) if argv else os.path.abspath(os.path.join(HERE, "..", "Models"))

    total = 0
    for build in MODELS:
        lib.reset_scene()
        model = build()
        obj = model.build()
        path = lib.export_fbx(obj, out_dir)
        triangles = obj["triangles"]
        total += triangles
        print(f"MODEL {obj.name:<14} triangles={triangles:<4} budget={model.budget:<4} -> {os.path.basename(path)}")

    print(f"MODELS_DONE count={len(MODELS)} triangles_total={total} out={out_dir}")


if __name__ == "__main__":
    main()
