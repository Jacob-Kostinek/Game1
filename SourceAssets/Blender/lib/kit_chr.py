"""
Character kit (V2.3): Chr_Player and Chr_Swarmer. Original designs by Infinity Forge Games, built from primitives in pure Python.
Authoring space = Unity axes (X right, Y up, Z forward), feet on y = 0, body centre on x = z = 0, forward = +Z.
Each character is a set of PARTS (separate objects) whose origin is the joint they rotate about (hip, shoulder, neck ...), so Unity can animate
them procedurally (ProceduralCharacterAnimator) without skinning. Attachment points (ATT_*) are listed for future equipment/weapon visuals.
Style: Faceted Natural (flat shading, chamfered chunky forms, few materials). Triangle budgets are guidelines (see Docs/ASSET_STANDARDS.md).
"""
import if_geo as geo
from if_geo import MeshData, bevel_box, box, limb, mirror_x, prism, spike
from if_pipeline import AssetSpec

CATEGORY = "Chr"
PLAYER_BUDGET = (3000, 6000)
SWARMER_BUDGET = (400, 1200)


def _part(name, mesh, pivot):
    return {"name": name, "mesh": mesh, "pivot": pivot}


# --------------------------------------------------------------------------- player

def _player_torso():
    m = MeshData()
    bevel_box(m, -0.20, 0.86, -0.13, 0.20, 1.04, 0.13, 0.03, geo.C_SUIT)           # pelvis
    bevel_box(m, -0.215, 0.99, -0.145, 0.215, 1.06, 0.145, 0.015, geo.C_TRIM)       # belt
    bevel_box(m, -0.25, 1.05, -0.16, 0.25, 1.50, 0.17, 0.05, geo.C_ARMOR)           # chest plate
    box(m, -0.07, 1.10, 0.17, 0.07, 1.46, 0.19, geo.C_TRIM)                         # chest stripe
    box(m, -0.04, 1.28, 0.19, 0.04, 1.38, 0.20, geo.C_VISOR)                        # chest core light
    box(m, -0.06, 1.49, -0.06, 0.06, 1.57, 0.06, geo.C_SUIT)                        # neck
    side = MeshData()
    bevel_box(side, 0.25, 1.38, -0.14, 0.47, 1.58, 0.15, 0.045, geo.C_ARMOR)         # pauldron
    box(side, 0.26, 1.575, -0.13, 0.46, 1.60, 0.14, geo.C_TRIM)                      # pauldron trim
    bevel_box(side, 0.205, 0.90, -0.07, 0.285, 1.00, 0.10, 0.02, geo.C_TRIM)         # hip pouch
    m.append(side)
    m.append(mirror_x(side))
    bevel_box(m, -0.18, 1.02, -0.41, 0.18, 1.48, -0.16, 0.04, geo.C_METAL)           # energy-cell backpack
    prism(m, 0.085, -0.435, 1.07, 0.05, 0.34, 6, geo.C_VISOR)                        # energy cells
    prism(m, -0.085, -0.435, 1.07, 0.05, 0.34, 6, geo.C_VISOR)
    limb(m, (0.12, 1.46, -0.30), (0.16, 1.94, -0.34), 0.025, 0.014, geo.C_METAL)     # antenna
    box(m, 0.14, 1.92, -0.36, 0.18, 1.97, -0.32, geo.C_VISOR)                        # antenna tip light
    return m


def _player_head():
    m = MeshData()
    bevel_box(m, -0.155, 1.55, -0.165, 0.155, 1.80, 0.17, 0.05, geo.C_ARMOR)         # helmet
    bevel_box(m, -0.125, 1.63, 0.15, 0.125, 1.73, 0.19, 0.015, geo.C_VISOR)          # visor
    box(m, -0.025, 1.80, -0.12, 0.025, 1.86, 0.13, geo.C_TRIM)                       # crest
    box(m, -0.10, 1.54, 0.08, 0.10, 1.60, 0.17, geo.C_SUIT)                          # chin guard
    pod = MeshData()
    bevel_box(pod, 0.155, 1.62, -0.05, 0.195, 1.73, 0.07, 0.015, geo.C_TRIM)         # ear pod
    m.append(pod)
    m.append(mirror_x(pod))
    return m


def _player_arm_right():
    m = MeshData()
    s, e, h = (0.33, 1.45, 0.0), (0.30, 1.20, 0.20), (0.05, 1.04, 0.50)
    limb(m, s, e, 0.13, 0.11, geo.C_SUIT)                                            # upper arm
    limb(m, (0.30, 1.21, 0.21), h, 0.115, 0.09, geo.C_ARMOR)                         # forearm bracer
    bevel_box(m, 0.01, 1.00, 0.46, 0.10, 1.09, 0.56, 0.02, geo.C_TRIM)               # glove
    return m


def _player_arm_left():
    m = MeshData()
    s, e, h = (-0.33, 1.45, 0.0), (-0.28, 1.22, 0.22), (-0.02, 1.06, 0.72)
    limb(m, s, e, 0.13, 0.11, geo.C_SUIT)
    limb(m, (-0.28, 1.23, 0.23), h, 0.115, 0.09, geo.C_ARMOR)
    bevel_box(m, -0.07, 1.02, 0.67, 0.03, 1.11, 0.77, 0.02, geo.C_TRIM)
    return m


def _player_weapon_placeholder():
    """Generic placeholder blaster. Real weapon models arrive in a later milestone and attach at ATT_HandR / ATT_HandL; muzzle = ATT_Muzzle."""
    m = MeshData()
    bevel_box(m, -0.04, 0.96, 0.30, 0.04, 1.08, 0.80, 0.015, geo.C_METAL)
    box(m, -0.02, 0.99, 0.80, 0.02, 1.03, 1.00, geo.C_SUIT)
    box(m, -0.025, 0.88, 0.38, 0.025, 0.97, 0.46, geo.C_SUIT)
    box(m, -0.015, 1.08, 0.40, 0.015, 1.11, 0.70, geo.C_TRIM)
    return m


def _player_leg_right():
    m = MeshData()
    limb(m, (0.11, 0.92, 0.0), (0.11, 0.50, 0.03), 0.17, 0.13, geo.C_SUIT, 0.18, 0.14)   # thigh
    bevel_box(m, 0.06, 0.44, 0.04, 0.16, 0.57, 0.12, 0.025, geo.C_ARMOR)                 # knee pad
    limb(m, (0.11, 0.50, 0.03), (0.11, 0.11, 0.0), 0.13, 0.10, geo.C_SUIT)               # shin
    limb(m, (0.11, 0.47, 0.065), (0.11, 0.15, 0.055), 0.12, 0.09, geo.C_ARMOR, 0.05, 0.05)  # shin guard
    bevel_box(m, 0.04, 0.0, -0.08, 0.18, 0.12, 0.22, 0.03, geo.C_TRIM)                   # boot
    return m


def build_player():
    parts = [
        _part("Torso", _player_torso(), (0.0, 1.0, 0.0)),
        _part("Head", _player_head(), (0.0, 1.56, 0.0)),
        _part("ArmR", _player_arm_right(), (0.33, 1.45, 0.0)),
        _part("ArmL", _player_arm_left(), (-0.33, 1.45, 0.0)),
        _part("LegR", _player_leg_right(), (0.11, 0.92, 0.0)),
        _part("LegL", mirror_x(_player_leg_right()), (-0.11, 0.92, 0.0)),
        _part("WeaponPlaceholder", _player_weapon_placeholder(), (0.0, 1.0, 0.5)),
    ]
    atts = [
        {"name": "ATT_Muzzle", "pos": (0.0, 1.0, 1.0)},          # current bullet spawn convention: 1.0 m high, 1.0 m ahead
        {"name": "ATT_HandR", "pos": (0.05, 1.04, 0.50)},
        {"name": "ATT_HandL", "pos": (-0.02, 1.06, 0.72)},
        {"name": "ATT_Back", "pos": (0.0, 1.25, -0.43)},
        {"name": "ATT_HeadTop", "pos": (0.0, 1.88, 0.0)},
        {"name": "ATT_ShoulderR", "pos": (0.36, 1.60, 0.0)},
        {"name": "ATT_ShoulderL", "pos": (-0.36, 1.60, 0.0)},
        {"name": "ATT_Chest", "pos": (0.0, 1.30, 0.20)},
        {"name": "ATT_HipR", "pos": (0.28, 0.95, 0.0)},
        {"name": "ATT_HipL", "pos": (-0.28, 0.95, 0.0)},
    ]
    return AssetSpec("Chr_Player", CATEGORY, None, [], params={"height_m": 1.97, "style": "dimensional explorer"},
                     budget=PLAYER_BUDGET, blocks_movement=False, parts=parts, attachments=atts,
                     tags=["character", "player", "procedural-animation", "faceted-natural"],
                     notes="Visual only. Gameplay collider stays on the Player object (CharacterController).")


# --------------------------------------------------------------------------- swarmer

def _swarmer_body():
    m = MeshData()
    bevel_box(m, -0.40, 0.68, -0.55, 0.40, 1.22, 0.50, 0.12, geo.S_HIDE)             # torso
    bevel_box(m, -0.34, 1.02, 0.02, 0.34, 1.32, 0.52, 0.10, geo.S_HIDE)              # shoulder hump
    bevel_box(m, -0.38, 0.80, -0.60, 0.38, 1.14, -0.20, 0.08, geo.S_HIDE)            # haunch
    bevel_box(m, -0.30, 0.58, -0.42, 0.30, 0.74, 0.40, 0.05, geo.S_DARK)             # belly
    for i, z in enumerate((0.34, 0.14, -0.06, -0.26, -0.46)):                        # back spines (taller toward the middle)
        top = 1.32 if z > 0.0 else 1.22
        spike(m, (0.0, top - 0.02, z), (0.0, top + (0.20 if i in (1, 2) else 0.15), z - 0.05), 0.14, geo.S_BONE, 0.10)
    for sx in (1, -1):                                                              # bone ridges along the flanks
        box(m, sx * 0.405 - 0.02, 0.90, -0.30, sx * 0.405 + 0.02, 1.02, 0.30, geo.S_BONE)
    return m


def _swarmer_head():
    m = MeshData()
    bevel_box(m, -0.24, 0.88, 0.40, 0.24, 1.20, 0.90, 0.08, geo.S_HIDE)              # skull
    bevel_box(m, -0.16, 0.86, 0.88, 0.16, 1.02, 1.12, 0.05, geo.S_DARK)              # snout
    side = MeshData()
    box(side, 0.12, 1.06, 0.89, 0.205, 1.13, 0.95, geo.S_EYE)                        # eye
    limb(side, (0.12, 0.88, 0.98), (0.07, 0.78, 1.22), 0.07, 0.03, geo.S_BONE)       # mandible
    spike(side, (0.14, 1.19, 0.62), (0.28, 1.46, 0.50), 0.09, geo.S_BONE)            # horn
    m.append(side)
    m.append(mirror_x(side))
    return m


def _swarmer_leg_front_right():
    m = MeshData()
    limb(m, (0.34, 0.84, 0.30), (0.50, 0.50, 0.40), 0.17, 0.12, geo.S_HIDE)           # upper leg
    limb(m, (0.50, 0.50, 0.40), (0.46, 0.07, 0.55), 0.11, 0.07, geo.S_DARK)           # lower leg
    bevel_box(m, 0.38, 0.0, 0.46, 0.54, 0.08, 0.70, 0.025, geo.S_DARK)               # paw
    for dx in (-0.04, 0.04):
        spike(m, (0.46 + dx, 0.035, 0.70), (0.46 + dx, 0.0, 0.88), 0.045, geo.S_BONE)  # claws
    return m


def _swarmer_leg_back_right():
    m = MeshData()
    limb(m, (0.36, 0.86, -0.38), (0.54, 0.46, -0.58), 0.20, 0.13, geo.S_HIDE)         # thigh
    limb(m, (0.54, 0.46, -0.58), (0.46, 0.07, -0.42), 0.12, 0.07, geo.S_DARK)         # shin
    bevel_box(m, 0.38, 0.0, -0.44, 0.54, 0.08, -0.20, 0.025, geo.S_DARK)             # paw
    for dx in (-0.04, 0.04):
        spike(m, (0.46 + dx, 0.035, -0.20), (0.46 + dx, 0.0, -0.04), 0.045, geo.S_BONE)
    return m


def _swarmer_tail():
    m = MeshData()
    limb(m, (0.0, 0.98, -0.52), (0.0, 1.00, -0.78), 0.22, 0.16, geo.S_HIDE)
    limb(m, (0.0, 1.00, -0.78), (0.0, 1.06, -0.96), 0.16, 0.10, geo.S_DARK)
    spike(m, (0.0, 1.06, -0.96), (0.0, 1.16, -1.22), 0.10, geo.S_BONE)
    return m


def build_swarmer():
    fr, br = _swarmer_leg_front_right(), _swarmer_leg_back_right()
    parts = [
        _part("Body", _swarmer_body(), (0.0, 0.95, 0.0)),
        _part("Head", _swarmer_head(), (0.0, 1.02, 0.45)),
        _part("LegFR", fr, (0.34, 0.84, 0.30)),
        _part("LegFL", mirror_x(fr), (-0.34, 0.84, 0.30)),
        _part("LegBR", br, (0.36, 0.86, -0.38)),
        _part("LegBL", mirror_x(br), (-0.36, 0.86, -0.38)),
        _part("Tail", _swarmer_tail(), (0.0, 0.98, -0.52)),
    ]
    atts = [
        {"name": "ATT_Mouth", "pos": (0.0, 0.92, 1.15)},
        {"name": "ATT_Back", "pos": (0.0, 1.35, 0.0)},
        {"name": "ATT_HeadTop", "pos": (0.0, 1.25, 0.62)},
        {"name": "ATT_Core", "pos": (0.0, 0.95, 0.0)},
    ]
    return AssetSpec("Chr_Swarmer", CATEGORY, None, [], params={"variant": "base", "style": "Grasslands thorn-back stalker"},
                     budget=SWARMER_BUDGET, blocks_movement=False, parts=parts, attachments=atts,
                     tags=["character", "enemy", "swarmer", "procedural-animation", "faceted-natural"],
                     notes="Visual only. Gameplay collider (capsule r0.5 h2) stays on the Enemy prefab; the body is sized to fill it at the 1.0 m projectile height.")


BUILDERS = {
    "Chr_Player": build_player,
    "Chr_Swarmer": build_swarmer,
}
