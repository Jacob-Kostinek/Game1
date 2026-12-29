"""
Character kit (V2.3): Chr_Player and Chr_Swarmer. Original designs by Infinity Forge Games, built from primitives in pure Python.
Authoring space = Unity axes (X right, Y up, Z forward), feet on y = 0, body centre on x = z = 0, forward = +Z.
Each character is a set of PARTS (separate objects) whose origin is the joint they rotate about (hip, shoulder, neck ...), so Unity can animate
them procedurally (ProceduralCharacterAnimator) without skinning. Attachment points (ATT_*) are listed for future equipment/weapon visuals.
Style: Faceted Natural (flat shading, chamfered chunky forms, few materials). Triangle budgets are guidelines (see Docs/ASSET_STANDARDS.md).
"""
import if_geo as geo
from if_geo import MeshData, bevel_box, box, limb, mirror_x, prism, spike, scaled
from if_pipeline import AssetSpec

CATEGORY = "Chr"
PLAYER_BUDGET = (3000, 6000)
SWARMER_BUDGET = (400, 1200)


def _part(name, mesh, pivot):
    return {"name": name, "mesh": mesh, "pivot": pivot}


# --------------------------------------------------------------------------- player (V4/V5 production version)
# Parts: Torso, Head, ArmUpperR/L (pivot = shoulder), ArmLowerR/L (pivot = elbow, includes glove), LegR, LegL.
# The two-bone arms are posed at runtime by CharacterArmIK so the gloves hold the equipped weapon's grips. The weapon itself is NOT part of
# this model any more: it is attached at ATT_WeaponMount by PlayerWeaponVisuals. Armor pieces are grouped per part so future equipment
# visuals can replace/hide them (ATT_Head*, ATT_Chest, ATT_Shoulder*, ATT_Back, ATT_Hip*, ATT_Holster*).

SHOULDER = (0.34, 1.45, 0.0)
ELBOW = (0.403, 1.131, 0.148)
PALM = (0.196, 1.154, 0.557)


def _player_torso():
    m = MeshData()
    bevel_box(m, -0.20, 0.86, -0.13, 0.20, 1.04, 0.13, 0.03, geo.C_SUIT)           # pelvis
    bevel_box(m, -0.222, 0.985, -0.15, 0.222, 1.065, 0.15, 0.015, geo.C_TRIM)       # belt
    box(m, -0.05, 0.99, 0.15, 0.05, 1.06, 0.17, geo.C_METAL)                        # belt buckle
    bevel_box(m, -0.25, 1.05, -0.16, 0.25, 1.46, 0.17, 0.05, geo.C_ARMOR)           # chest plate
    bevel_box(m, -0.21, 1.44, -0.13, 0.21, 1.54, 0.15, 0.03, geo.C_ARMOR)           # upper collar plate
    bevel_box(m, -0.17, 1.06, 0.15, 0.17, 1.22, 0.20, 0.025, geo.C_METAL)           # abdomen plate
    box(m, -0.065, 1.24, 0.17, 0.065, 1.44, 0.195, geo.C_TRIM)                      # chest stripe
    box(m, -0.035, 1.30, 0.195, 0.035, 1.38, 0.21, geo.C_VISOR)                     # chest core light
    box(m, -0.06, 1.52, -0.06, 0.06, 1.58, 0.06, geo.C_SUIT)                        # neck
    box(m, -0.21, 1.38, 0.17, -0.08, 1.40, 0.19, geo.C_METAL)                       # chest vents
    box(m, 0.08, 1.38, 0.17, 0.21, 1.40, 0.19, geo.C_METAL)
    side = MeshData()
    bevel_box(side, 0.25, 1.40, -0.15, 0.50, 1.60, 0.16, 0.05, geo.C_ARMOR)         # pauldron cap
    bevel_box(side, 0.27, 1.55, -0.13, 0.46, 1.65, 0.14, 0.03, geo.C_TRIM)          # pauldron top layer
    box(side, 0.50, 1.43, -0.10, 0.52, 1.57, 0.11, geo.C_VISOR)                     # pauldron edge light
    bevel_box(side, 0.205, 0.89, -0.08, 0.30, 1.01, 0.11, 0.02, geo.C_TRIM)         # hip pouch
    bevel_box(side, 0.215, 0.74, -0.10, 0.30, 0.90, 0.12, 0.02, geo.C_ARMOR)        # tasset (thigh skirt plate)
    m.append(side)
    m.append(mirror_x(side))
    bevel_box(m, -0.20, 1.00, -0.44, 0.20, 1.50, -0.16, 0.04, geo.C_METAL)          # backpack shell
    bevel_box(m, -0.14, 1.48, -0.42, 0.14, 1.58, -0.20, 0.03, geo.C_TRIM)           # backpack top module
    prism(m, 0.085, -0.455, 1.06, 0.05, 0.34, 6, geo.C_VISOR)                       # energy cells
    prism(m, -0.085, -0.455, 1.06, 0.05, 0.34, 6, geo.C_VISOR)
    tank = MeshData()
    prism(tank, 0.25, -0.30, 1.08, 0.045, 0.30, 6, geo.C_TRIM)                      # side canisters
    m.append(tank)
    m.append(mirror_x(tank))
    limb(m, (0.12, 1.55, -0.32), (0.17, 2.00, -0.36), 0.025, 0.014, geo.C_METAL)    # antenna
    box(m, 0.15, 1.98, -0.38, 0.19, 2.03, -0.34, geo.C_VISOR)                       # antenna tip light
    return m


def _player_head():
    m = MeshData()
    bevel_box(m, -0.165, 1.56, -0.175, 0.165, 1.80, 0.175, 0.055, geo.C_ARMOR)       # helmet shell
    bevel_box(m, -0.145, 1.62, 0.13, 0.145, 1.74, 0.20, 0.02, geo.C_VISOR)           # wide wrap visor
    bevel_box(m, -0.16, 1.745, 0.10, 0.16, 1.80, 0.20, 0.02, geo.C_TRIM)             # brow ridge
    box(m, -0.03, 1.80, -0.15, 0.03, 1.90, 0.12, geo.C_TRIM)                         # crest fin
    box(m, -0.02, 1.88, -0.10, 0.02, 1.93, 0.06, geo.C_VISOR)                        # crest light
    bevel_box(m, -0.11, 1.54, 0.08, 0.11, 1.62, 0.18, 0.02, geo.C_SUIT)              # chin guard
    pod = MeshData()
    bevel_box(pod, 0.165, 1.63, -0.06, 0.215, 1.75, 0.09, 0.015, geo.C_TRIM)         # ear comm pod
    limb(pod, (0.20, 1.72, -0.02), (0.24, 1.90, -0.06), 0.014, 0.008, geo.C_METAL)   # comm whip
    m.append(pod)
    m.append(mirror_x(pod))
    return m


def _arm_upper(sign):
    m = MeshData()
    s = (sign * SHOULDER[0], SHOULDER[1], SHOULDER[2])
    e = (sign * ELBOW[0], ELBOW[1], ELBOW[2])
    limb(m, s, e, 0.13, 0.115, geo.C_SUIT)                                           # sleeve
    bevel_box(m, sign * 0.37 - 0.05, 1.25, 0.04, sign * 0.37 + 0.05, 1.36, 0.14, 0.02, geo.C_METAL)   # upper-arm guard
    return m


def _arm_lower(sign):
    m = MeshData()
    e = (sign * ELBOW[0], ELBOW[1], ELBOW[2])
    p = (sign * PALM[0], PALM[1], PALM[2])
    bevel_box(m, e[0] - 0.06, e[1] - 0.06, e[2] - 0.06, e[0] + 0.06, e[1] + 0.06, e[2] + 0.06, 0.02, geo.C_ARMOR)   # elbow pad
    limb(m, e, (p[0] - sign * 0.01, p[1], p[2] - 0.09), 0.12, 0.10, geo.C_ARMOR)     # forearm bracer
    bevel_box(m, p[0] - 0.05, p[1] - 0.05, p[2] - 0.10, p[0] + 0.05, p[1] + 0.05, p[2] + 0.04, 0.02, geo.C_TRIM)   # glove
    box(m, p[0] - 0.045, p[1] + 0.05, p[2] - 0.12, p[0] + 0.045, p[1] + 0.065, p[2] - 0.05, geo.C_VISOR)          # wrist light
    return m


def _player_leg_right():
    m = MeshData()
    limb(m, (0.11, 0.92, 0.0), (0.11, 0.50, 0.03), 0.17, 0.13, geo.C_SUIT, 0.18, 0.14)   # thigh
    bevel_box(m, 0.045, 0.62, 0.05, 0.175, 0.86, 0.12, 0.02, geo.C_ARMOR)                # thigh plate
    bevel_box(m, 0.05, 0.43, 0.04, 0.17, 0.57, 0.13, 0.025, geo.C_ARMOR)                 # knee pad
    limb(m, (0.11, 0.50, 0.03), (0.11, 0.12, 0.0), 0.13, 0.10, geo.C_SUIT)               # shin
    limb(m, (0.11, 0.47, 0.065), (0.11, 0.15, 0.055), 0.12, 0.09, geo.C_ARMOR, 0.05, 0.05)  # shin guard
    bevel_box(m, 0.035, 0.0, -0.10, 0.185, 0.12, 0.23, 0.03, geo.C_TRIM)                 # boot
    bevel_box(m, 0.045, 0.02, 0.17, 0.175, 0.10, 0.26, 0.02, geo.C_METAL)                 # toe cap
    box(m, 0.04, 0.0, -0.11, 0.18, 0.025, 0.25, geo.C_SUIT)                               # sole
    return m


def build_player():
    parts = [
        _part("Torso", _player_torso(), (0.0, 1.0, 0.0)),
        _part("Head", _player_head(), (0.0, 1.56, 0.0)),
        _part("ArmUpperR", _arm_upper(1), SHOULDER),
        _part("ArmUpperL", _arm_upper(-1), (-SHOULDER[0], SHOULDER[1], SHOULDER[2])),
        _part("ArmLowerR", _arm_lower(1), ELBOW),
        _part("ArmLowerL", _arm_lower(-1), (-ELBOW[0], ELBOW[1], ELBOW[2])),
        _part("LegR", _player_leg_right(), (0.11, 0.92, 0.0)),
        _part("LegL", mirror_x(_player_leg_right()), (-0.11, 0.92, 0.0)),
    ]
    atts = [
        {"name": "ATT_Muzzle", "pos": (0.0, 1.0, 1.0)},          # current authoritative bullet spawn convention: 1.0 m high, 1.0 m ahead (gameplay owns it)
        {"name": "ATT_WeaponMount", "pos": (0.07, 1.08, 0.30)},   # primary weapon grip point at rest; per-weapon offsets live in WeaponVisualDefinition
        {"name": "ATT_PalmR", "pos": PALM},                       # glove centre (arm IK end effector), rest pose
        {"name": "ATT_PalmL", "pos": (-PALM[0], PALM[1], PALM[2])},
        {"name": "ATT_WeaponBack", "pos": (0.0, 1.28, -0.47)},    # future: stowed primary weapon
        {"name": "ATT_HolsterR", "pos": (0.30, 0.93, 0.03)},      # future: stowed secondary weapon
        {"name": "ATT_HolsterL", "pos": (-0.30, 0.93, 0.03)},
        {"name": "ATT_Back", "pos": (0.0, 1.25, -0.46)},          # backpack / equipment module slot
        {"name": "ATT_HeadTop", "pos": (0.0, 1.92, 0.0)},         # helmet crest / hats / cosmetics
        {"name": "ATT_Visor", "pos": (0.0, 1.68, 0.20)},
        {"name": "ATT_ShoulderR", "pos": (0.40, 1.66, 0.0)},
        {"name": "ATT_ShoulderL", "pos": (-0.40, 1.66, 0.0)},
        {"name": "ATT_Chest", "pos": (0.0, 1.30, 0.21)},
        {"name": "ATT_HipR", "pos": (0.28, 0.95, 0.0)},
        {"name": "ATT_HipL", "pos": (-0.28, 0.95, 0.0)},
    ]
    return AssetSpec("Chr_Player", CATEGORY, None, [], params={"height_m": 2.03, "style": "dimensional explorer", "version": "V4/V5"},
                     budget=PLAYER_BUDGET, blocks_movement=False, parts=parts, attachments=atts,
                     tags=["character", "player", "procedural-animation", "faceted-natural"],
                     notes="Visual only. Gameplay collider stays on the Player object (CharacterController). Weapon is attached at runtime.")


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
    for z in (0.28, -0.02, -0.32):                                                  # glowing seams between the hide plates (V4/V5 readability)
        box(m, -0.30, 1.215, z, 0.30, 1.235, z + 0.035, geo.S_GLOW)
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


# --------------------------------------------------------------------------- enemy archetypes (V4/V5)
# Reusable creature foundation: the Swarmer body plan scaled and decorated per archetype. Same part names -> the same rig layout.
# Only Chr_Swarmer is a gameplay enemy today; the others are development previews for future enemy types (no AI/stats exist for them).
VARIANT_BUDGET = (400, 1800)


def _variant(name, k, kx, extras, params, tags):
    base = build_swarmer()
    ex = extras() if extras else {}
    parts = []
    for p in base.parts:
        mesh = p["mesh"]
        if p["name"] in ex:
            mesh = MeshData(mesh.roles)
            mesh.append(p["mesh"])
            mesh.append(ex[p["name"]])
        piv = p["pivot"]
        parts.append(_part(p["name"], scaled(mesh, k * kx, k, k), (piv[0] * k * kx, piv[1] * k, piv[2] * k)))
    atts = [{"name": a["name"], "pos": (a["pos"][0] * k * kx, a["pos"][1] * k, a["pos"][2] * k)} for a in base.attachments]
    return AssetSpec(name, CATEGORY, None, [], params=params, budget=VARIANT_BUDGET, blocks_movement=False, parts=parts, attachments=atts,
                     tags=["character", "enemy", "procedural-animation", "faceted-natural", "dev-preview"] + tags,
                     notes="Visual only. Development preview archetype: no gameplay type exists for it yet.")


def _brute_extras():
    body, head = MeshData(), MeshData()
    for sx in (1, -1):
        bevel_box(body, sx * 0.30 - 0.14, 1.20, -0.35, sx * 0.30 + 0.14, 1.42, 0.30, 0.05, geo.S_DARK)     # shoulder slabs
        spike(body, (sx * 0.30, 1.40, 0.10), (sx * 0.34, 1.68, 0.05), 0.16, geo.S_BONE, 0.14)               # shoulder tusks
    bevel_box(body, -0.26, 1.22, -0.45, 0.26, 1.34, 0.28, 0.04, geo.S_MOSS)                                  # moss-covered back slab
    bevel_box(head, -0.20, 0.84, 0.86, 0.20, 0.98, 1.06, 0.05, geo.S_BONE)                                   # armoured jaw plate
    return {"Body": body, "Head": head}


def _spitter_extras():
    body, head = MeshData(), MeshData()
    bevel_box(body, -0.20, 1.18, -0.50, 0.20, 1.56, -0.05, 0.08, geo.S_GLOW)                                  # glowing venom sac
    for z in (-0.40, -0.25, -0.10):
        box(body, -0.22, 1.17, z, 0.22, 1.21, z + 0.03, geo.S_DARK)                                           # sac straps
    spike(head, (0.0, 0.92, 1.05), (0.0, 0.84, 1.36), 0.14, geo.S_BONE, 0.12)                                 # long spitting barb
    return {"Body": body, "Head": head}


def _elder_extras():
    body, head = MeshData(), MeshData()
    for i, z in enumerate((0.40, 0.18, -0.04)):                                                              # mane of tall spines
        spike(body, (0.0, 1.30, z), (0.0, 1.78 - 0.08 * i, z - 0.08), 0.20, geo.S_BONE, 0.14)
    box(body, -0.12, 0.90, 0.46, 0.12, 1.14, 0.52, geo.S_GLOW)                                               # glowing chest core
    for sx in (1, -1):
        spike(head, (sx * 0.20, 1.18, 0.60), (sx * 0.46, 1.62, 0.30), 0.12, geo.S_BONE)                       # larger horns
    return {"Body": body, "Head": head}


def _colossus_extras():
    body, head = MeshData(), MeshData()
    for i, z in enumerate((0.42, 0.22, 0.02, -0.18, -0.38)):                                                 # towering spine crown
        spike(body, (0.0, 1.30, z), (0.0, 1.95 - 0.05 * abs(i - 2), z - 0.10), 0.26, geo.S_BONE, 0.18)
    for sx in (1, -1):
        bevel_box(body, sx * 0.34 - 0.12, 1.00, -0.40, sx * 0.34 + 0.12, 1.24, 0.34, 0.05, geo.S_MOSS)        # moss-covered flank growth
        spike(head, (sx * 0.22, 1.16, 0.55), (sx * 0.52, 1.82, 0.34), 0.16, geo.S_BONE)                       # great horns
        spike(head, (sx * 0.12, 1.19, 0.66), (sx * 0.20, 1.60, 0.62), 0.12, geo.S_BONE)
    box(body, -0.16, 0.90, 0.46, 0.16, 1.18, 0.54, geo.S_GLOW)                                               # glowing heart-stone
    return {"Body": body, "Head": head}


def build_skitter():
    return _variant("Chr_Skitter", 0.62, 0.9, None, {"archetype": "small-fast", "style": "Grasslands skitterer"}, ["skitter", "small-fast"])


def build_brute():
    return _variant("Chr_Brute", 1.35, 1.12, _brute_extras, {"archetype": "heavy", "style": "Grasslands stone-back brute"}, ["brute", "heavy"])


def build_spitter():
    return _variant("Chr_Spitter", 0.95, 0.95, _spitter_extras, {"archetype": "ranged", "style": "Grasslands venom spitter"}, ["spitter", "ranged"])


def build_elder():
    return _variant("Chr_Elder", 1.25, 1.0, _elder_extras, {"archetype": "elite", "style": "Grasslands maned elder"}, ["elder", "elite"])


def build_colossus():
    return _variant("Chr_Colossus", 2.2, 1.1, _colossus_extras, {"archetype": "boss", "style": "Grasslands colossus"}, ["colossus", "boss"])



BUILDERS = {
    "Chr_Player": build_player,
    "Chr_Swarmer": build_swarmer,
    "Chr_Skitter": build_skitter,
    "Chr_Brute": build_brute,
    "Chr_Spitter": build_spitter,
    "Chr_Elder": build_elder,
    "Chr_Colossus": build_colossus,
}
