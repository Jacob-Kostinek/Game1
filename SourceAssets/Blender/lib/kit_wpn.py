"""
Weapon kit (V4/V5): Wpn_Pistol, Wpn_SMG, Wpn_AssaultRifle. Original sci-fi fantasy "arc weapon" designs by Infinity Forge Games (not copies of real firearms).
Authoring space = Unity axes. ORIGIN = the centre of the primary (right-hand) grip, barrel points along +Z, up = +Y.
Parts (separate objects so Unity can animate / hide them):
  Body       receiver, barrel, grip, sights, stock  (roles: body, dark, grip, accent, glow)
  Magazine   separate so a future reload animation can move it (pivot = top of the magazine well)
  DecorFins / DecorCrest / DecorHalo   modular rarity decoration, shown by Unity according to the rarity visual profile (see RarityVisualProfile)
Attachments: ATT_Muzzle (visual muzzle: flash / tracer origin for presentation ONLY), ATT_GripR / ATT_GripL (hand targets for the arm IK),
ATT_Eject (future shell ejection), ATT_Sight (future aim-down-sight), ATT_Top (rarity aura / floating effects).
Materials: IF_Wpn_Accent and IF_Wpn_Glow are the two rarity-tinted roles; Unity replaces them per rarity with shared materials.
"""
import if_geo as geo
from if_geo import MeshData, bevel_box, box, limb, prism, ring, spike, mirror_x
from if_pipeline import AssetSpec

CATEGORY = "Wpn"
PISTOL_BUDGET = (300, 900)
SMG_BUDGET = (500, 1400)
RIFLE_BUDGET = (700, 1900)

BODY, DARK, GRIP, ACCENT, GLOW = geo.W_BODY, geo.W_DARK, geo.W_GRIP, geo.W_ACCENT, geo.W_GLOW


def _part(name, mesh, pivot):
    return {"name": name, "mesh": mesh, "pivot": pivot}


def _sym(m, x0, y0, z0, x1, y1, z1, bevel, role):
    """A bevel box centred on x (two mirrored copies are not needed: it spans -x..x)."""
    bevel_box(m, x0, y0, z0, x1, y1, z1, bevel, role)


def _side_pair(m, build):
    side = MeshData()
    build(side)
    m.append(side)
    m.append(mirror_x(side))


def _decor(top_y, z_back, z_front, half_w, muzzle_z, muzzle_y, scale=1.0):
    """Three modular decoration parts shared by every weapon, sized from the weapon's envelope."""
    fins = MeshData()
    def fin(s):
        spike(s, (half_w + 0.005, top_y - 0.04, z_back + 0.12 * scale), (half_w + 0.11 * scale, top_y + 0.07 * scale, z_back - 0.06 * scale), 0.05 * scale, ACCENT, 0.02)
        spike(s, (half_w + 0.005, top_y - 0.07, z_back + 0.22 * scale), (half_w + 0.09 * scale, top_y + 0.02 * scale, z_back + 0.04 * scale), 0.04 * scale, GLOW, 0.015)
    _side_pair(fins, fin)
    crest = MeshData()
    zc = (z_back + z_front) * 0.45
    spike(crest, (0.0, top_y, zc - 0.07 * scale), (0.0, top_y + 0.13 * scale, zc - 0.10 * scale), 0.035 * scale, ACCENT, 0.05)
    spike(crest, (0.0, top_y, zc + 0.02), (0.0, top_y + 0.17 * scale, zc), 0.04 * scale, GLOW, 0.05)
    spike(crest, (0.0, top_y, zc + 0.10 * scale), (0.0, top_y + 0.09 * scale, zc + 0.14 * scale), 0.03 * scale, ACCENT, 0.04)
    halo = MeshData()
    ring(halo, (0.0, muzzle_y, muzzle_z - 0.09 * scale), 0.075 * scale, 0.014, GLOW, 8)
    ring(halo, (0.0, muzzle_y, muzzle_z - 0.16 * scale), 0.055 * scale, 0.012, ACCENT, 8)
    return [
        _part("DecorFins", fins, (0.0, top_y, z_back)),
        _part("DecorCrest", crest, (0.0, top_y, zc)),
        _part("DecorHalo", halo, (0.0, muzzle_y, muzzle_z - 0.12 * scale)),
    ]


def _spec(name, parts, atts, budget, params, notes):
    return AssetSpec(name, CATEGORY, None, [], params=params, budget=budget, blocks_movement=False, parts=parts, attachments=atts,
                     tags=["weapon", "held", "faceted-natural", "rarity-tinted"], notes=notes, ground_pivot=False)


# --------------------------------------------------------------------------- pistol: "Arc Sidearm"

def build_pistol():
    b = MeshData()
    bevel_box(b, -0.034, 0.000, -0.075, 0.034, 0.088, 0.300, 0.014, BODY)          # slide
    bevel_box(b, -0.030, -0.034, -0.070, 0.030, 0.006, 0.215, 0.012, DARK)         # frame
    box(b, -0.036, 0.020, 0.040, 0.036, 0.066, 0.215, ACCENT)                       # side accent panel
    box(b, -0.012, 0.088, 0.020, 0.012, 0.098, 0.250, GLOW)                         # energy strip on the slide
    bevel_box(b, -0.020, 0.022, 0.300, 0.020, 0.068, 0.395, 0.010, DARK)            # barrel shroud
    prism(b, 0.0, 0.418, 0.030, 0.026, 0.044, 6, GLOW)                              # emitter cap (muzzle glow)
    box(b, -0.006, 0.088, 0.268, 0.006, 0.112, 0.286, DARK)                         # front sight
    box(b, -0.020, 0.088, -0.070, 0.020, 0.108, -0.040, DARK)                       # rear sight block
    limb(b, (0.0, 0.025, -0.012), (0.0, -0.150, -0.062), 0.062, 0.066, GRIP, 0.082, 0.088)   # grip
    box(b, -0.034, -0.10, -0.082, 0.034, -0.085, -0.040, ACCENT)                    # grip band
    bevel_box(b, -0.010, -0.036, 0.075, 0.010, -0.010, 0.145, 0.004, DARK)          # trigger guard front
    box(b, -0.006, -0.032, 0.040, 0.006, -0.006, 0.050, BODY)                       # trigger
    mag = MeshData()
    bevel_box(mag, -0.026, -0.205, -0.092, 0.026, -0.150, -0.020, 0.010, DARK)      # magazine base (peeks below the grip)
    box(mag, -0.027, -0.185, -0.088, 0.027, -0.178, -0.024, GLOW)                   # ammo window
    parts = [_part("Body", b, (0.0, 0.0, 0.0)), _part("Magazine", mag, (0.0, -0.150, -0.056))]
    parts += _decor(0.098, -0.075, 0.395, 0.034, 0.395, 0.045, 0.7)
    atts = [
        {"name": "ATT_Muzzle", "pos": (0.0, 0.045, 0.440)},
        {"name": "ATT_GripR", "pos": (0.0, -0.045, -0.036)},
        {"name": "ATT_GripL", "pos": (-0.020, -0.120, -0.010)},      # support hand cups the grip base (used only when two-handed)
        {"name": "ATT_Eject", "pos": (0.034, 0.060, 0.060)},
        {"name": "ATT_Sight", "pos": (0.0, 0.112, -0.050)},
        {"name": "ATT_Top", "pos": (0.0, 0.16, 0.12)},
    ]
    return _spec("Wpn_Pistol", parts, atts, PISTOL_BUDGET, {"archetype": "pistol", "length_m": 0.52, "hands": 1},
                 "Visual only. Compact arc sidearm; one-handed by default.")


# --------------------------------------------------------------------------- SMG: "Pulse Carbine SMG"

def build_smg():
    b = MeshData()
    bevel_box(b, -0.040, -0.040, -0.150, 0.040, 0.092, 0.360, 0.016, BODY)          # receiver
    bevel_box(b, -0.034, 0.040, 0.360, 0.034, 0.100, 0.600, 0.012, DARK)            # barrel shroud (upper)
    box(b, -0.036, 0.004, 0.380, 0.036, 0.040, 0.560, ACCENT)                       # side accent rail
    for z in (0.40, 0.45, 0.50, 0.55):                                              # vent slots (glow)
        box(b, -0.036, 0.052, z, 0.036, 0.086, z + 0.020, GLOW)
    limb(b, (0.0, 0.050, 0.590), (0.0, 0.052, 0.690), 0.040, 0.050, BODY, 0.060, 0.070)     # muzzle brake
    prism(b, 0.0, 0.700, 0.026, 0.030, 0.030, 6, GLOW)                              # emitter
    limb(b, (0.0, 0.020, -0.010), (0.0, -0.158, -0.052), 0.066, 0.070, GRIP, 0.086, 0.090)  # pistol grip
    bevel_box(b, -0.026, -0.060, 0.255, 0.026, -0.010, 0.330, 0.010, GRIP)           # front foregrip
    limb(b, (0.0, 0.030, -0.150), (0.0, 0.040, -0.300), 0.030, 0.030, DARK, 0.040, 0.040)   # stock tube
    bevel_box(b, -0.030, -0.040, -0.330, 0.030, 0.090, -0.290, 0.012, ACCENT)        # stock pad
    bevel_box(b, -0.014, 0.092, 0.010, 0.014, 0.125, 0.300, 0.006, DARK)            # top rail
    box(b, -0.008, 0.125, 0.020, 0.008, 0.138, 0.100, GLOW)                         # holo sight line
    box(b, -0.010, 0.125, 0.285, 0.010, 0.160, 0.300, DARK)                         # front post
    box(b, -0.040, 0.020, 0.320, 0.040, 0.062, 0.350, DARK)                         # shroud collar
    box(b, -0.006, -0.038, 0.130, 0.006, -0.012, 0.142, BODY)                       # trigger
    mag = MeshData()
    limb(mag, (0.0, -0.040, 0.120), (0.0, -0.190, 0.105), 0.046, 0.050, DARK, 0.110, 0.115)  # long box magazine
    box(mag, -0.026, -0.150, 0.054, 0.026, -0.120, 0.060, GLOW)                      # ammo window
    box(mag, -0.026, -0.150, 0.150, 0.026, -0.120, 0.156, GLOW)
    parts = [_part("Body", b, (0.0, 0.0, 0.0)), _part("Magazine", mag, (0.0, -0.040, 0.118))]
    parts += _decor(0.138, -0.30, 0.70, 0.040, 0.70, 0.052, 1.0)
    atts = [
        {"name": "ATT_Muzzle", "pos": (0.0, 0.052, 0.745)},
        {"name": "ATT_GripR", "pos": (0.0, -0.045, -0.030)},
        {"name": "ATT_GripL", "pos": (0.0, -0.040, 0.290)},          # on the foregrip
        {"name": "ATT_Eject", "pos": (0.040, 0.060, 0.120)},
        {"name": "ATT_Sight", "pos": (0.0, 0.145, 0.060)},
        {"name": "ATT_Top", "pos": (0.0, 0.22, 0.20)},
    ]
    return _spec("Wpn_SMG", parts, atts, SMG_BUDGET, {"archetype": "smg", "length_m": 1.05, "hands": 2},
                 "Visual only. Short two-handed pulse SMG with foregrip and folded stock.")


# --------------------------------------------------------------------------- assault rifle: "Aether Rifle"

def build_rifle():
    b = MeshData()
    bevel_box(b, -0.042, -0.050, -0.130, 0.042, 0.100, 0.330, 0.016, BODY)          # receiver
    bevel_box(b, -0.046, -0.030, 0.330, 0.046, 0.095, 0.600, 0.014, DARK)           # handguard
    box(b, -0.048, 0.010, 0.360, 0.048, 0.050, 0.570, ACCENT)                       # handguard accent
    for z in (0.37, 0.46, 0.55):                                                    # energy coil rings around the handguard
        box(b, -0.050, -0.030, z, 0.050, 0.095, z + 0.022, GLOW)
    limb(b, (0.0, 0.040, 0.600), (0.0, 0.042, 0.760), 0.036, 0.030, DARK, 0.040, 0.034)     # barrel
    limb(b, (0.0, 0.042, 0.730), (0.0, 0.044, 0.800), 0.056, 0.064, BODY, 0.070, 0.078)     # muzzle brake
    prism(b, 0.0, 0.812, 0.026, 0.032, 0.032, 6, GLOW)                              # emitter
    limb(b, (0.0, 0.020, -0.012), (0.0, -0.155, -0.055), 0.066, 0.070, GRIP, 0.086, 0.090)  # pistol grip
    bevel_box(b, -0.040, -0.030, -0.420, 0.040, 0.100, -0.140, 0.020, BODY)          # stock body
    bevel_box(b, -0.036, -0.070, -0.450, 0.036, 0.110, -0.410, 0.014, ACCENT)        # stock butt pad
    box(b, -0.044, 0.010, -0.360, 0.044, 0.040, -0.180, GLOW)                        # stock energy line
    bevel_box(b, -0.020, 0.100, -0.090, 0.020, 0.135, 0.320, 0.008, DARK)           # top rail
    bevel_box(b, -0.028, 0.135, -0.040, 0.028, 0.190, 0.200, 0.014, DARK)           # optic housing
    box(b, -0.022, 0.145, 0.195, 0.022, 0.180, 0.206, GLOW)                         # lens (front)
    box(b, -0.022, 0.145, -0.045, 0.022, 0.180, -0.036, ACCENT)                     # lens ring (rear)
    box(b, -0.008, 0.100, 0.580, 0.008, 0.150, 0.596, DARK)                         # front post
    bevel_box(b, -0.020, -0.040, 0.110, 0.020, -0.012, 0.185, 0.006, DARK)          # trigger guard
    box(b, -0.006, -0.038, 0.100, 0.006, -0.010, 0.112, BODY)                       # trigger
    bevel_box(b, -0.020, -0.055, 0.450, 0.020, -0.025, 0.540, 0.008, GRIP)           # underbarrel grip
    mag = MeshData()
    limb(mag, (0.0, -0.045, 0.100), (0.0, -0.140, 0.125), 0.050, 0.052, DARK, 0.095, 0.100)  # curved magazine, upper segment
    limb(mag, (0.0, -0.140, 0.125), (0.0, -0.225, 0.170), 0.052, 0.054, DARK, 0.100, 0.104)  # lower segment
    box(mag, -0.028, -0.180, 0.080, 0.028, -0.150, 0.088, GLOW)                      # ammo window
    parts = [_part("Body", b, (0.0, 0.0, 0.0)), _part("Magazine", mag, (0.0, -0.045, 0.100))]
    parts += _decor(0.190, -0.42, 0.81, 0.046, 0.81, 0.044, 1.25)
    atts = [
        {"name": "ATT_Muzzle", "pos": (0.0, 0.044, 0.850)},
        {"name": "ATT_GripR", "pos": (0.0, -0.045, -0.030)},
        {"name": "ATT_GripL", "pos": (0.0, -0.040, 0.300)},          # under the handguard
        {"name": "ATT_Eject", "pos": (0.042, 0.060, 0.100)},
        {"name": "ATT_Sight", "pos": (0.0, 0.195, 0.090)},
        {"name": "ATT_Top", "pos": (0.0, 0.28, 0.20)},
    ]
    return _spec("Wpn_AssaultRifle", parts, atts, RIFLE_BUDGET, {"archetype": "rifle", "length_m": 1.27, "hands": 2},
                 "Visual only. Full-size two-handed aether rifle with optic, coil handguard and curved magazine.")


BUILDERS = {
    "Wpn_Pistol": build_pistol,
    "Wpn_SMG": build_smg,
    "Wpn_AssaultRifle": build_rifle,
}
