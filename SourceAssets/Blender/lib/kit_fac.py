"""
Facility kit (V6-V8): the Industrial Moody training facility pieces, the Basic Training Bot and the three target models.
Categories: Fac (facility), Rbt (robots), Tgt (targets). Unity axes, metres, pivot = base centre (overhead pieces keep their real height).
Range convention (see RangeViewScene): a lane runs along +Z, the robot stands at the near end looking +Z, targets face -Z (toward the robot).
All assets are VISUAL ONLY: no colliders, nothing here can change production, income or gameplay.
Emissive roles (IF_Fac_Cyan / Amber / Screen / Light, IF_Rbt_Light / Status) get HDR emission in Unity (EnvMaterialLibrary), kept low so bloom stays controlled.
Animated bits are separate parts with their pivot at the joint: robot Head / ArmR / ArmL / Torso, target Board, generator Fan, truss Lamp.
"""
import math
import random

import if_geo as geo
from if_geo import MeshData, box, bevel_box, prism, limb, spike, ring
from if_geo import (F_FLOOR, F_FLOOR_DARK, F_WALL, F_STEEL, F_DARK, F_HAZARD, F_HAZARD_DARK, F_PIPE, F_LIGHT, F_CYAN, F_AMBER, F_SCREEN,
                    R_BODY, R_DARK, R_ACCENT, R_LIGHT, R_STATUS, T_PAPER, T_INK, T_WOOD, T_WOOD_DARK, T_STEEL, T_STEEL_DARK, T_PAINT)
from if_pipeline import AssetSpec

FAC = "Fac"
RBT = "Rbt"
TGT = "Tgt"
BUDGET = (80, 900)
ROBOT_BUDGET = (500, 2200)
TARGET_BUDGET = (200, 900)


def _part(name, mesh, pivot):
    return {"name": name, "mesh": mesh, "pivot": pivot}


def _fac(name, mesh, tags, seed, params=None, parts=None, atts=None, budget=BUDGET, ground=True, nominal=None, tol=0.3):
    return AssetSpec(name, FAC, mesh, [], params=params or {}, seed=seed, nominal=nominal, tol=tol, budget=budget, blocks_movement=False,
                     tags=["facility", "industrial-moody", "visual-only"] + tags, parts=parts, attachments=atts, ground_pivot=ground)


def _cyl(m, cx, cz, y0, r, h, role, sides=8, rot=0.0):
    prism(m, cx, cz, y0, r, h, sides, role, rot_deg=rot)


def _hcyl(m, x0, x1, y, z, r, role, sides=8):
    """Horizontal cylinder along X (closed)."""
    c = MeshData()
    prism(c, 0.0, 0.0, 0.0, r, x1 - x0, sides, role)
    c.rotate("z", -90.0)                      # prism axis +Y -> +X
    c.translate(x0, y, z)
    m.append(c)


def _vcyl_z(m, z0, z1, x, y, r, role, sides=8):
    """Horizontal cylinder along Z (closed)."""
    c = MeshData()
    prism(c, 0.0, 0.0, 0.0, r, z1 - z0, sides, role)
    c.rotate("x", 90.0)                       # +Y -> +Z
    c.translate(x, y, z0)
    m.append(c)


# --------------------------------------------------------------------------- lanes

def build_lane_floor():
    m = MeshData()
    w, length = 2.9, 16.0
    x0, x1, z0, z1 = -w / 2, w / 2, -length / 2, length / 2
    box(m, x0, 0.0, z0, x1, 0.12, z1, F_FLOOR)
    # alternating hazard edge blocks (1 m each), recessed into the slab top
    n = int(length)
    for i in range(n):
        role = F_HAZARD if i % 2 == 0 else F_HAZARD_DARK
        za, zb = z0 + i, z0 + i + 1
        box(m, x0 + 0.02, 0.115, za, x0 + 0.17, 0.135, zb, role)
        box(m, x1 - 0.17, 0.115, za, x1 - 0.02, 0.135, zb, role)
    # centre guide line (emissive cyan, thin) in 8 dashes
    for i in range(8):
        za = z0 + 0.4 + i * 2.0
        box(m, -0.035, 0.115, za, 0.035, 0.132, za + 1.2, F_CYAN)
    # distance bars every 4 m
    for k in range(1, 4):
        z = z0 + k * 4.0
        box(m, x0 + 0.25, 0.115, z - 0.03, x1 - 0.25, 0.128, z + 0.03, F_FLOOR_DARK)
    # firing line near the robot end
    box(m, x0 + 0.25, 0.115, z0 + 2.2, x1 - 0.25, 0.132, z0 + 2.32, F_AMBER)
    return _fac("Fac_Lane_Floor_3x16", m, ["lane", "floor"], 301, params={"width": w, "length": length}, nominal=None, tol=0.5)


def build_lane_pad():
    base = MeshData()
    bevel_box(base, -0.95, 0.0, -0.95, 0.95, 0.14, 0.95, 0.05, F_STEEL)
    box(base, -0.85, 0.14, -0.85, 0.85, 0.16, 0.85, F_FLOOR_DARK)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box(base, sx * 0.74 - 0.08, 0.16, sz * 0.74 - 0.08, sx * 0.74 + 0.08, 0.2, sz * 0.74 + 0.08, F_HAZARD)
    for i in range(6):
        z = -0.72 + i * 0.29
        box(base, 0.55, 0.16, z, 0.8, 0.18, z + 0.14, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
        box(base, -0.8, 0.16, z, -0.55, 0.18, z + 0.14, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
    ringm = MeshData()
    sides = 12
    for i in range(sides):
        a0, a1 = 2 * math.pi * i / sides, 2 * math.pi * (i + 1) / sides
        r0, r1 = 0.52, 0.62
        pts = [(r0 * math.cos(a0), r0 * math.sin(a0)), (r1 * math.cos(a0), r1 * math.sin(a0)), (r1 * math.cos(a1), r1 * math.sin(a1)), (r0 * math.cos(a1), r0 * math.sin(a1))]
        r = ringm.role(F_CYAN)
        bot = [ringm.add_vert(x, 0.16, z) for x, z in pts]
        top = [ringm.add_vert(x, 0.195, z) for x, z in pts]
        ref = ((pts[0][0] + pts[2][0]) / 2, 0.18, (pts[0][1] + pts[2][1]) / 2)
        for k in range(4):
            j = (k + 1) % 4
            ringm.add_face((bot[k], bot[j], top[j], top[k]), r, ref)
        ringm.add_face(tuple(top), r, ref)
        ringm.add_face(tuple(bot), r, ref)
    return _fac("Fac_Lane_Pad", None, ["lane", "pad"], 302, parts=[_part("Pad", base, (0.0, 0.0, 0.0)), _part("Ring", ringm, (0.0, 0.18, 0.0))],
                params={"size": 1.9}, budget=(100, 900))


def build_lane_divider():
    m = MeshData()
    length = 16.0
    z0, z1 = -length / 2, length / 2
    bevel_box(m, -0.07, 0.0, z0, 0.07, 0.34, z1, 0.02, F_DARK)
    box(m, -0.02, 0.34, z0 + 0.1, 0.02, 0.37, z1 - 0.1, F_CYAN)
    for k in range(5):
        z = z0 + 0.4 + k * (length - 0.8) / 4
        bevel_box(m, -0.12, 0.0, z - 0.14, 0.12, 0.5, z + 0.14, 0.03, F_STEEL)
        box(m, -0.05, 0.5, z - 0.05, 0.05, 0.56, z + 0.05, F_AMBER)
    return _fac("Fac_Lane_Divider_16m", m, ["lane", "divider"], 303, params={"length": length})


def build_expansion_bay():
    m = MeshData()
    box(m, -1.4, 0.0, -1.4, 1.4, 0.06, 1.4, F_FLOOR_DARK)
    for i in range(14):
        a = -1.3 + i * (2.6 / 14)
        role = F_HAZARD if i % 2 == 0 else F_HAZARD_DARK
        box(m, a, 0.055, -1.4, a + 0.186, 0.075, -1.28, role)
        box(m, a, 0.055, 1.28, a + 0.186, 0.075, 1.4, role)
    for sx in (-1, 1):
        for sz in (-1, 1):
            limb(m, (sx * 1.25, 0.06, sz * 1.25), (sx * 1.25, 1.6, sz * 1.25), 0.07, 0.05, F_AMBER)
    for sx in (-1, 1):
        limb(m, (sx * 1.25, 1.6, -1.25), (sx * 1.25, 1.6, 1.25), 0.05, 0.05, F_AMBER)
    limb(m, (-1.25, 1.6, -1.25), (1.25, 1.6, -1.25), 0.05, 0.05, F_AMBER)
    limb(m, (-1.25, 1.6, 1.25), (1.25, 1.6, 1.25), 0.05, 0.05, F_AMBER)
    return _fac("Fac_Expansion_Bay", m, ["expansion", "lane"], 304, params={"size": 2.8}, budget=(100, 700))


# --------------------------------------------------------------------------- walls, ceiling, services

def build_wall_back():
    rng = random.Random(311)
    m = MeshData()
    w, h = 3.0, 5.0
    box(m, -w / 2, 0.0, 0.0, w / 2, h, 0.25, F_WALL)
    for y in (1.1, 2.3, 3.5):
        box(m, -w / 2, y, -0.04, w / 2, y + 0.07, 0.25, F_DARK)
    for sx in (-1, 1):
        box(m, sx * w / 2 - (0.12 if sx > 0 else 0.0), 0.0, -0.1, sx * w / 2 + (0.0 if sx > 0 else 0.12), h, 0.25, F_STEEL)
    box(m, -w / 2, h - 0.35, -0.08, w / 2, h, 0.25, F_DARK)
    for i in range(6):
        box(m, -w / 2 + i * 0.5, h - 0.34, -0.1, -w / 2 + i * 0.5 + 0.25, h - 0.1, -0.06, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
    for i in range(5):                            # vent grille
        box(m, -0.8, 1.35 + i * 0.1, -0.06, -0.1, 1.41 + i * 0.1, -0.02, F_FLOOR_DARK)
    box(m, 0.35, 1.25, -0.05, 1.15, 2.1, -0.0, F_FLOOR_DARK)
    box(m, 0.42, 1.32, -0.07, 1.08, 1.4, -0.04, F_AMBER)
    for k in range(3):
        box(m, -w / 2 + 0.2 + k * 0.7, 2.6, -0.06, -w / 2 + 0.34 + k * 0.7, 3.35, -0.02, F_CYAN if k != 1 else F_AMBER)
    _hcyl(m, -w / 2, w / 2, 4.2, -0.18, 0.12, F_PIPE)
    _hcyl(m, -w / 2, w / 2, 3.85, -0.15, 0.08, F_STEEL)
    for x in (-1.1, 0.0, 1.1):
        box(m, x - 0.05, 3.7, -0.2, x + 0.05, 4.35, -0.02, F_DARK)
    return _fac("Fac_Wall_Back_3m", m, ["wall", "modular", "multi-role"], 311, params={"width": w, "height": h}, budget=(100, 900), nominal=None)


def build_wall_side():
    m = MeshData()
    length, h = 4.0, 5.0
    box(m, -length / 2, 0.0, 0.0, length / 2, h, 0.25, F_WALL)
    for x in (-length / 2, 0.0, length / 2 - 0.15):
        box(m, x, 0.0, -0.12, x + 0.15, h, 0.25, F_STEEL)
    for y in (1.0, 2.0, 3.0, 4.0):
        box(m, -length / 2, y, -0.03, length / 2, y + 0.05, 0.25, F_DARK)
    for i in range(8):
        box(m, -length / 2 + 0.1 + i * 0.5, 0.02, -0.06, -length / 2 + 0.1 + i * 0.5 + 0.25, 0.25, -0.02, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
    box(m, -1.3, 2.4, -0.05, -0.5, 3.4, 0.0, F_FLOOR_DARK)
    box(m, -1.22, 2.5, -0.07, -0.58, 2.62, -0.04, F_CYAN)
    box(m, 0.6, 2.2, -0.07, 1.4, 3.6, 0.0, F_FLOOR_DARK)
    box(m, 0.68, 3.1, -0.09, 1.32, 3.5, -0.04, F_SCREEN)
    return _fac("Fac_Wall_Side_4m", m, ["wall", "modular", "multi-role"], 312, params={"length": length, "height": h}, budget=(100, 900))


def build_truss():
    truss = MeshData()
    span = 3.0
    y = 4.4
    for sx in (-1, 1):
        limb(truss, (sx * span / 2, y, 0.0), (sx * span / 2, y + 0.5, 0.0), 0.14, 0.14, F_STEEL)
    box(truss, -span / 2, y + 0.38, -0.12, span / 2, y + 0.5, 0.12, F_STEEL)
    box(truss, -span / 2, y, -0.1, span / 2, y + 0.08, 0.1, F_DARK)
    for i in range(6):
        a = -span / 2 + i * span / 6
        limb(truss, (a, y + 0.05, 0.0), (a + span / 12, y + 0.45, 0.0), 0.05, 0.05, F_STEEL)
        limb(truss, (a + span / 12, y + 0.45, 0.0), (a + span / 6, y + 0.05, 0.0), 0.05, 0.05, F_STEEL)
    lamp = MeshData()
    bevel_box(lamp, -0.9, y - 0.14, -0.3, 0.9, y, 0.3, 0.03, F_DARK)
    box(lamp, -0.82, y - 0.17, -0.22, 0.82, y - 0.135, 0.22, F_LIGHT)
    return _fac("Fac_Truss_3m", None, ["ceiling", "light"], 313, parts=[_part("Truss", truss, (0.0, y, 0.0)), _part("Lamp", lamp, (0.0, y - 0.1, 0.0))],
                params={"span": span, "height": y + 0.5}, ground=False, budget=(100, 900))


def build_pipe_run():
    m = MeshData()
    length = 4.0
    _hcyl(m, -length / 2, length / 2, 0.0 + 0.3, 0.0, 0.16, F_PIPE, 8)
    _hcyl(m, -length / 2, length / 2, 0.62, 0.05, 0.1, F_STEEL, 8)
    _hcyl(m, -length / 2, length / 2, 0.38, 0.36, 0.07, F_AMBER if False else F_STEEL, 6)
    for x in (-1.5, -0.5, 0.5, 1.5):
        box(m, x - 0.04, 0.0, -0.08, x + 0.04, 0.74, 0.08, F_DARK)
        box(m, x - 0.12, 0.2, -0.12, x + 0.12, 0.4, 0.2, F_DARK)
    for x in (-0.6, 1.1):
        box(m, x - 0.06, 0.1, -0.2, x + 0.06, 0.5, 0.2, F_STEEL)
    return _fac("Fac_Pipe_Run_4m", m, ["pipes", "decor"], 314, params={"length": length})


def build_cable_bundle():
    m = MeshData()
    length = 3.0
    for k, (dy, role) in enumerate(((0.0, F_DARK), (0.07, F_DARK), (-0.06, F_AMBER if False else F_DARK))):
        prev = (-length / 2, 3.0 + dy, 0.0)
        for i in range(1, 7):
            t = i / 6
            x = -length / 2 + length * t
            y = 3.0 + dy - 0.55 * math.sin(math.pi * t)
            limb(m, prev, (x, y, 0.0), 0.05, 0.05, role)
            prev = (x, y, 0.0)
    box(m, -length / 2 - 0.1, 2.9, -0.1, -length / 2 + 0.05, 3.2, 0.1, F_STEEL)
    box(m, length / 2 - 0.05, 2.9, -0.1, length / 2 + 0.1, 3.2, 0.1, F_STEEL)
    return _fac("Fac_Cable_Bundle_3m", m, ["cables", "decor"], 315, ground=False, params={"length": length}, budget=(100, 900))


# --------------------------------------------------------------------------- machinery and props

def build_generator():
    body = MeshData()
    bevel_box(body, -1.0, 0.0, -0.7, 1.0, 1.5, 0.7, 0.06, F_WALL)
    box(body, -1.05, 0.0, -0.75, 1.05, 0.18, 0.75, F_DARK)
    for i in range(5):
        box(body, -0.9 + i * 0.28, 0.35, -0.72, -0.9 + i * 0.28 + 0.12, 1.05, -0.69, F_FLOOR_DARK)
        box(body, -0.9 + i * 0.28, 0.5, -0.74, -0.9 + i * 0.28 + 0.12, 0.58, -0.7, F_AMBER)
    box(body, 0.1, 0.4, -0.72, 0.9, 1.3, -0.68, F_STEEL)
    box(body, 0.2, 1.1, -0.74, 0.8, 1.2, -0.7, F_SCREEN)
    _cyl(body, -0.55, 0.25, 1.5, 0.22, 0.9, F_STEEL, 8)
    _cyl(body, -0.55, 0.25, 2.4, 0.28, 0.1, F_DARK, 8)
    box(body, 0.2, 1.5, 0.0, 0.9, 1.65, 0.55, F_HAZARD)
    fan = MeshData()
    sides = 6
    for i in range(sides):
        a = 2 * math.pi * i / sides
        limb(fan, (0.0, 0.0, 0.0), (0.26 * math.cos(a), 0.26 * math.sin(a), 0.0), 0.09, 0.06, F_STEEL, 0.03, 0.03)
    prism(fan, 0.0, 0.0, -0.02, 0.07, 0.06, 6, F_DARK)
    fan.rotate("x", 90.0)                      # fan disc faces +Z (toward the back of the generator)
    fan.translate(0.5, 0.95, 0.72)
    return _fac("Fac_Machine_Generator", None, ["machine", "decor"], 321, parts=[_part("Body", body, (0.0, 0.0, 0.0)), _part("Fan", fan, (0.5, 0.95, 0.72))],
                params={"size": [2.1, 2.5, 1.5]}, budget=(150, 1100))


def build_compressor():
    m = MeshData()
    bevel_box(m, -1.2, 0.0, -0.6, 1.2, 0.25, 0.6, 0.04, F_DARK)
    for z in (-0.28, 0.28):
        _hcyl(m, -1.0, 1.0, 0.75, z, 0.32, F_STEEL, 8)
        for x in (-1.0, 1.0):
            _hcyl(m, x - (0.0 if x > 0 else 0.0), x + (0.06 if x > 0 else -0.06), 0.75, z, 0.27, F_DARK, 8)
        box(m, -0.5, 0.25, z - 0.1, -0.4, 0.5, z + 0.1, F_DARK)
        box(m, 0.4, 0.25, z - 0.1, 0.5, 0.5, z + 0.1, F_DARK)
    box(m, -0.3, 1.05, -0.5, 0.3, 1.35, -0.2, F_DARK)
    box(m, -0.12, 1.12, -0.52, 0.12, 1.3, -0.5, F_SCREEN)
    limb(m, (0.7, 1.05, 0.0), (0.7, 1.45, 0.0), 0.12, 0.12, F_PIPE)
    box(m, 0.55, 1.45, -0.15, 0.85, 1.55, 0.15, F_PIPE)
    return _fac("Fac_Machine_Compressor", m, ["machine", "decor"], 322, params={"size": [2.4, 1.55, 1.2]}, budget=(150, 1100))


def build_console():
    m = MeshData()
    bevel_box(m, -0.8, 0.0, -0.45, 0.8, 0.9, 0.45, 0.04, F_WALL)
    box(m, -0.85, 0.0, -0.5, 0.85, 0.12, 0.5, F_DARK)
    top = MeshData()
    box(top, -0.8, 0.9, -0.45, 0.8, 0.98, 0.1, F_STEEL)
    m.append(top)
    # slanted screen block
    limb(m, (0.0, 0.98, 0.1), (0.0, 1.5, 0.28), 1.5, 1.5, F_DARK, 0.12, 0.12)
    box(m, -0.62, 1.1, 0.0, 0.62, 1.42, 0.02, F_SCREEN) if False else None
    limb(m, (0.0, 1.05, 0.04), (0.0, 1.4, 0.2), 1.3, 1.3, F_SCREEN, 0.02, 0.02)
    for i in range(6):
        box(m, -0.6 + i * 0.22, 0.98, -0.3, -0.6 + i * 0.22 + 0.12, 1.02, -0.18, F_CYAN if i % 2 == 0 else F_AMBER)
    return _fac("Fac_Console", m, ["console", "decor"], 323, params={"size": [1.7, 1.5, 1.0]}, budget=(100, 900))


def build_rack():
    m = MeshData()
    box(m, -1.1, 0.0, 0.0, 1.1, 1.6, 0.12, F_WALL)
    box(m, -1.15, 0.0, -0.02, 1.15, 0.1, 0.18, F_DARK)
    box(m, -1.15, 1.5, -0.02, 1.15, 1.6, 0.18, F_DARK)
    atts = []
    for i in range(4):
        x = -0.825 + i * 0.55
        box(m, x - 0.04, 0.2, -0.1, x + 0.04, 1.4, 0.0, F_STEEL)
        box(m, x - 0.16, 1.18, -0.16, x + 0.16, 1.22, 0.0, F_DARK)
        box(m, x - 0.16, 0.5, -0.16, x + 0.16, 0.54, 0.0, F_DARK)
        box(m, x - 0.02, 1.4, -0.04, x + 0.02, 1.47, 0.0, F_CYAN)
        atts.append({"name": "ATT_Slot%d" % (i + 1), "pos": (x, 0.86, -0.12)})
    return _fac("Fac_Weapon_Rack", m, ["rack", "weapons"], 324, atts=atts, params={"slots": 4}, budget=(100, 900))


def build_crate():
    m = MeshData()
    bevel_box(m, -0.5, 0.0, -0.5, 0.5, 1.0, 0.5, 0.04, F_WALL)
    for y in (0.0, 0.9):
        box(m, -0.52, y, -0.52, 0.52, y + 0.1, 0.52, F_DARK)
    for i in range(4):
        box(m, -0.5 + i * 0.25, 0.4, -0.52, -0.5 + i * 0.25 + 0.125, 0.6, -0.5, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
    return _fac("Fac_Crate_Industrial", m, ["crate", "decor"], 325, params={"size": 1.0}, budget=(60, 500))


def build_barrel():
    m = MeshData()
    _cyl(m, 0.0, 0.0, 0.0, 0.36, 0.95, F_STEEL, 10)
    for y in (0.15, 0.45, 0.78):
        _cyl(m, 0.0, 0.0, y, 0.385, 0.06, F_DARK, 10)
    _cyl(m, 0.1, 0.1, 0.95, 0.07, 0.06, F_AMBER, 6)
    box(m, -0.2, 0.3, -0.38, 0.2, 0.62, -0.34, F_HAZARD)
    return _fac("Fac_Barrel", m, ["barrel", "decor"], 326, params={"radius": 0.38}, budget=(60, 500))


def build_hazard_strip():
    m = MeshData()
    for i in range(12):
        box(m, -1.5 + i * 0.25, 0.0, -0.12, -1.5 + i * 0.25 + 0.25, 0.015, 0.12, F_HAZARD if i % 2 == 0 else F_HAZARD_DARK)
    return _fac("Fac_Hazard_Strip_3m", m, ["floor", "decal"], 327, params={"length": 3.0})


def build_floor_plain():
    m = MeshData()
    box(m, -3.0, 0.0, -3.0, 3.0, 0.1, 3.0, F_FLOOR)
    for i in range(1, 3):
        box(m, -3.0 + i * 2.0 - 0.015, 0.095, -3.0, -3.0 + i * 2.0 + 0.015, 0.108, 3.0, F_FLOOR_DARK)
        box(m, -3.0, 0.095, -3.0 + i * 2.0 - 0.015, 3.0, 0.108, -3.0 + i * 2.0 + 0.015, F_FLOOR_DARK)
    return _fac("Fac_Floor_Plain_6x6", m, ["floor"], 328, params={"size": 6.0})


# --------------------------------------------------------------------------- Basic Training Bot

def _rbt(name, parts, atts, params):
    return AssetSpec(name, RBT, None, [], params=params, seed=401, nominal=None, tol=0.3, budget=ROBOT_BUDGET, blocks_movement=False,
                     tags=["robot", "visual-only", "procedural-animation-parts", "industrial-moody"], parts=parts, attachments=atts, ground_pivot=True)


def build_training_bot():
    base = MeshData()
    bevel_box(base, -0.62, 0.0, -0.58, 0.62, 0.16, 0.58, 0.04, R_DARK)
    bevel_box(base, -0.5, 0.16, -0.46, 0.5, 0.34, 0.46, 0.04, R_BODY)
    for sx in (-1, 1):                                 # treads
        bevel_box(base, sx * 0.5 - 0.11, 0.0, -0.6, sx * 0.5 + 0.11, 0.3, 0.6, 0.05, R_DARK)
        for k in range(4):
            box(base, sx * 0.5 - 0.115, 0.02, -0.5 + k * 0.32, sx * 0.5 + 0.115, 0.26, -0.5 + k * 0.32 + 0.1, R_BODY if False else R_ACCENT if k % 2 == 0 else R_DARK)
    box(base, -0.3, 0.3, 0.4, 0.3, 0.38, 0.5, R_ACCENT)
    torso = MeshData()
    bevel_box(torso, -0.4, 0.34, -0.3, 0.4, 1.12, 0.3, 0.06, R_BODY)
    box(torso, -0.3, 0.5, 0.28, 0.3, 1.0, 0.34, R_DARK)
    box(torso, -0.22, 0.58, 0.33, 0.22, 0.62, 0.36, R_ACCENT)
    box(torso, -0.22, 0.88, 0.33, 0.22, 0.92, 0.36, R_ACCENT)
    bevel_box(torso, -0.3, 0.45, -0.46, 0.3, 1.0, -0.3, 0.05, R_DARK)          # back battery pack
    box(torso, -0.2, 0.55, -0.48, 0.2, 0.9, -0.46, R_LIGHT)
    for sx in (-1, 1):
        bevel_box(torso, sx * 0.4 - 0.12, 0.95, -0.2, sx * 0.4 + 0.12, 1.18, 0.2, 0.04, R_DARK)   # shoulder blocks
    box(torso, -0.12, 1.12, -0.1, 0.12, 1.22, 0.1, R_DARK)                      # neck
    status = MeshData()
    box(status, -0.14, 0.0, 0.0, 0.14, 0.06, 0.03, R_STATUS)
    head = MeshData()
    bevel_box(head, -0.26, 1.22, -0.22, 0.26, 1.62, 0.24, 0.06, R_BODY)
    box(head, -0.2, 1.36, 0.22, 0.2, 1.5, 0.27, R_DARK)                          # visor housing
    box(head, -0.16, 1.4, 0.26, 0.16, 1.46, 0.29, R_LIGHT)                       # sensor strip (emissive)
    for sx in (-1, 1):
        box(head, sx * 0.26, 1.34, -0.08, sx * 0.31, 1.5, 0.1, R_DARK)          # ear sensors
    limb(head, (0.14, 1.62, -0.1), (0.2, 1.95, -0.14), 0.04, 0.025, R_DARK)     # antenna
    box(head, 0.17, 1.93, -0.17, 0.23, 1.99, -0.11, R_ACCENT)
    arm_r = MeshData()
    arm_l = MeshData()
    for sx, arm in ((1, arm_r), (-1, arm_l)):
        sh = (sx * 0.52, 1.0, 0.0)
        el = (sx * 0.5, 0.78, 0.2)
        wr = (sx * 0.3 if sx > 0 else -0.28, 0.98, 0.5)
        limb(arm, sh, el, 0.17, 0.14, R_BODY)
        bevel_box(arm, sx * 0.5 - 0.1, 0.68, 0.12, sx * 0.5 + 0.1, 0.88, 0.3, 0.03, R_DARK)
        limb(arm, el, wr, 0.14, 0.11, R_BODY)
        bevel_box(arm, wr[0] - 0.1, wr[1] - 0.1, wr[2] - 0.05, wr[0] + 0.1, wr[1] + 0.1, wr[2] + 0.12, 0.03, R_ACCENT)
    parts = [
        _part("Base", base, (0.0, 0.0, 0.0)),
        _part("Torso", torso, (0.0, 0.34, 0.0)),
        _part("Status", status, (0.0, 1.04, 0.34)),
        _part("Head", head, (0.0, 1.22, 0.0)),
        _part("ArmR", arm_r, (0.52, 1.0, 0.0)),
        _part("ArmL", arm_l, (-0.52, 1.0, 0.0)),
    ]
    status.translate(0.0, 1.04, 0.34)           # chest status lamp (its own part so Unity swaps the colour)
    atts = [
        {"name": "ATT_WeaponMount", "pos": (0.1, 1.0, 0.52)},
        {"name": "ATT_Eye", "pos": (0.0, 1.43, 0.3)},
        {"name": "ATT_Status", "pos": (0.0, 1.06, 0.36)},
        {"name": "ATT_Antenna", "pos": (0.2, 1.97, -0.14)},
    ]
    return _rbt("Rbt_TrainingBot", parts, atts, {"role": "Basic Training Bot", "height": 2.0})


# --------------------------------------------------------------------------- targets (face -Z toward the robot)

def _tgt(name, parts, params):
    return AssetSpec(name, TGT, None, [], params=params, seed=501, nominal=None, tol=0.3, budget=TARGET_BUDGET, blocks_movement=False,
                     tags=["target", "visual-only", "industrial-moody"], parts=parts, attachments=[{"name": "ATT_Hit", "pos": (0.0, 1.45, -0.2)}], ground_pivot=True)


def _bullseye(board, y, z, role, radii, thick=0.02):
    for r in radii:
        c = MeshData()
        ring(c, (0.0, y, z), r, thick, role, 10)
        board.append(c)


def build_target_paper():
    stand = MeshData()
    box(stand, -0.5, 0.0, -0.3, 0.5, 0.08, 0.3, T_STEEL_DARK)
    for sx in (-1, 1):
        limb(stand, (sx * 0.4, 0.08, 0.0), (sx * 0.4, 1.35, 0.0), 0.06, 0.05, T_WOOD_DARK)
    box(stand, -0.46, 1.3, -0.05, 0.46, 1.38, 0.05, T_WOOD_DARK)
    board = MeshData()
    box(board, -0.62, 0.72, -0.03, 0.62, 2.18, 0.02, T_PAPER)
    box(board, -0.64, 0.7, -0.04, 0.64, 0.76, 0.03, T_WOOD_DARK)
    _bullseye(board, 1.45, -0.04, T_INK, (0.17, 0.36, 0.55), 0.03)
    box(board, -0.08, 1.37, -0.05, 0.08, 1.53, -0.03, T_INK)
    return _tgt("Tgt_Paper", [_part("Stand", stand, (0.0, 0.0, 0.0)), _part("Board", board, (0.0, 0.72, 0.0))], {"kind": "Paper"})


def build_target_wood():
    stand = MeshData()
    bevel_box(stand, -0.55, 0.0, -0.45, 0.55, 0.12, 0.45, 0.03, T_WOOD_DARK)
    limb(stand, (0.0, 0.1, 0.0), (0.0, 0.95, 0.0), 0.2, 0.18, T_WOOD_DARK)
    for sx in (-1, 1):
        limb(stand, (sx * 0.45, 0.1, 0.2), (sx * 0.12, 0.8, 0.03), 0.09, 0.07, T_WOOD_DARK)
    board = MeshData()
    bevel_box(board, -0.65, 0.78, -0.08, 0.65, 2.15, 0.08, 0.04, T_WOOD)
    for y in (0.95, 1.95):
        box(board, -0.66, y, -0.11, 0.66, y + 0.12, -0.06, T_WOOD_DARK)
    limb(board, (-0.55, 0.9, -0.12), (0.55, 2.0, -0.12), 0.1, 0.1, T_WOOD_DARK, 0.04, 0.04)
    _bullseye(board, 1.45, -0.13, T_PAINT, (0.22, 0.42), 0.04)
    box(board, -0.1, 1.35, -0.14, 0.1, 1.55, -0.1, T_PAINT)
    return _tgt("Tgt_Wood", [_part("Stand", stand, (0.0, 0.0, 0.0)), _part("Board", board, (0.0, 0.78, 0.0))], {"kind": "Wooden"})


def build_target_steel():
    stand = MeshData()
    bevel_box(stand, -0.62, 0.0, -0.5, 0.62, 0.16, 0.5, 0.04, T_STEEL_DARK)
    for sx in (-1, 1):
        limb(stand, (sx * 0.5, 0.16, 0.0), (sx * 0.5, 1.0, 0.0), 0.12, 0.1, T_STEEL_DARK)
        for k in range(4):
            box(stand, sx * 0.5 - 0.085, 0.25 + k * 0.17, -0.085, sx * 0.5 + 0.085, 0.3 + k * 0.17, 0.085, T_STEEL)
    board = MeshData()
    bevel_box(board, -0.62, 0.78, -0.14, 0.62, 2.12, 0.14, 0.08, T_STEEL)
    bevel_box(board, -0.5, 0.9, -0.17, 0.5, 2.0, -0.12, 0.05, T_STEEL_DARK)
    for sx in (-1, 1):
        for sy in (0.95, 2.02):
            _cyl(board, sx * 0.54, -0.18, sy - 0.04, 0.05, 0.05, T_STEEL, 6) if False else box(board, sx * 0.54 - 0.04, sy - 0.04, -0.2, sx * 0.54 + 0.04, sy + 0.04, -0.16, T_STEEL)
    _bullseye(board, 1.45, -0.19, T_PAPER, (0.18, 0.34), 0.03)
    box(board, -0.07, 1.38, -0.2, 0.07, 1.52, -0.17, T_PAINT)
    return _tgt("Tgt_Steel", [_part("Stand", stand, (0.0, 0.0, 0.0)), _part("Board", board, (0.0, 0.78, 0.0))], {"kind": "Steel"})


BUILDERS = {
    "Fac_Lane_Floor_3x16": build_lane_floor, "Fac_Lane_Pad": build_lane_pad, "Fac_Lane_Divider_16m": build_lane_divider,
    "Fac_Expansion_Bay": build_expansion_bay, "Fac_Wall_Back_3m": build_wall_back, "Fac_Wall_Side_4m": build_wall_side,
    "Fac_Truss_3m": build_truss, "Fac_Pipe_Run_4m": build_pipe_run, "Fac_Cable_Bundle_3m": build_cable_bundle,
    "Fac_Machine_Generator": build_generator, "Fac_Machine_Compressor": build_compressor, "Fac_Console": build_console,
    "Fac_Weapon_Rack": build_rack, "Fac_Crate_Industrial": build_crate, "Fac_Barrel": build_barrel,
    "Fac_Hazard_Strip_3m": build_hazard_strip, "Fac_Floor_Plain_6x6": build_floor_plain,
    "Rbt_TrainingBot": build_training_bot,
    "Tgt_Paper": build_target_paper, "Tgt_Wood": build_target_wood, "Tgt_Steel": build_target_steel,
}
