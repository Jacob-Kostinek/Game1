"""
Item model kit (Phase 11): reusable low-poly FAMILIES instead of one model per catalogue entry. Original designs by Infinity Forge Games.
  Item_Ore_<Kind>      9 ore deposits (Copper, Iron, Crystal, Gold, Ice, Magma, Data, Void, Star)
  Item_Mat_<Form>      6 material forms (Chunk, Ingot, Plate, Gem, Shard, Core): tinted per material at runtime (property block), so 100+ materials share 6 models
  Item_Trophy_<Key>_<n>  22 boss trophies: Grassland + 7 dimensions x 3 tiers (pedestal + dimension emblem growing with the tier)
  Item_Pet_<0..6>      7 pet body shapes matching PetDef.shape (tinted per pet at runtime)
  Item_Acc_<Kind>      Ring, Amulet (equipment thumbnails / loot visuals)
  Item_Mine_<Kind>     Drill, Extractor, Conveyor, Hopper (mining equipment)
  Item_Fab_<Kind>      Assembler, Smelter, Refinery, Storage (manufacturing equipment placeholders for the facility page and scenes)
Material roles are neutral (IF_Item_Metal/Dark/Gem/Glow/Stone/Gold/Accent); the Unity colours are in Editor/AssetPipeline/ItemMaterials.cs.
STATUS: written, validated by the pure-Python dry run only; NOT run in Blender.
"""
import math

import if_geo as geo
from if_geo import MeshData, bevel_box, box, prism, spike, scaled, icosphere
from if_pipeline import AssetSpec

CATEGORY = "Env"
M, D, G, GL, S, GO, AC = ("IF_Item_Metal", "IF_Item_Dark", "IF_Item_Gem", "IF_Item_Glow", "IF_Item_Stone", "IF_Item_Gold", "IF_Item_Accent")
BUDGET = (60, 1400)
KEYS = ["Wasteland", "Sands", "Frozen", "Inferno", "Cyber", "Void", "Celestial"]


def _spec(name, mesh, tags, params=None):
    lowest = min(v[1] for v in mesh.verts)
    if abs(lowest) > 1e-6:
        mesh.translate(0.0, -lowest, 0.0)
    return AssetSpec(name, CATEGORY, mesh, [], params=params or {}, seed=None, nominal=None, tol=1.0, budget=BUDGET,
                     blocks_movement=False, tags=["item", "phase11"] + tags, notes="Visual only, tinted at runtime where the family is shared.")


def _gem(m, cx, cz, y0, r, h, sides, role):
    """Double pyramid gem built from two spikes-free prisms: a short prism body capped by a point."""
    prism(m, cx, cz, y0, r, h * 0.45, sides, role)
    spike(m, (cx, y0 + h * 0.45, cz), (cx, y0 + h, cz), r * 1.6, role, r * 1.6)


# ------------------------------------------------------------------ ore deposits
def ore(kind):
    m = MeshData()
    prism(m, 0.0, 0.0, 0.0, 0.85, 0.35, 7, S)                         # rocky base
    bevel_box(m, -0.55, 0.30, -0.4, 0.45, 0.75, 0.5, 0.06, S)
    if kind in ("Crystal", "Ice", "Star", "Void"):
        role = {"Crystal": G, "Ice": GL, "Star": GO, "Void": AC}[kind]
        for i, (x, z, h, lean) in enumerate(((0.0, 0.0, 1.5, 0.0), (0.4, 0.2, 1.0, 0.25), (-0.4, 0.1, 1.1, -0.3), (0.1, -0.4, 0.8, 0.1))):
            spike(m, (x, 0.5, z), (x + lean, 0.5 + h, z), 0.22, role, 0.22)
    elif kind == "Magma":
        for x, z in ((0.0, 0.0), (0.45, 0.25), (-0.4, -0.2)):
            box(m, x - 0.16, 0.7, z - 0.16, x + 0.16, 0.95, z + 0.16, GL)
        prism(m, 0.0, 0.0, 0.7, 0.3, 0.12, 6, GL)
    elif kind == "Data":
        for i in range(3):
            bevel_box(m, -0.5 + i * 0.35, 0.7, -0.15, -0.3 + i * 0.35, 1.0 + i * 0.35, 0.15, 0.03, D)
            box(m, -0.46 + i * 0.35, 0.8, 0.15, -0.34 + i * 0.35, 0.9 + i * 0.3, 0.19, GL)
    else:                                                                # Copper, Iron, Gold: metal veins as nuggets
        role = {"Copper": AC, "Iron": M, "Gold": GO}[kind]
        for x, z, r in ((0.0, 0.0, 0.3), (0.4, 0.2, 0.22), (-0.35, 0.15, 0.25), (0.1, -0.4, 0.2)):
            bevel_box(m, x - r, 0.62, z - r, x + r, 0.62 + r * 1.6, z + r, 0.05, role)
    return _spec("Item_Ore_" + kind, m, ["ore", kind.lower()], {"kind": kind})


ORES = ["Copper", "Iron", "Crystal", "Gold", "Ice", "Magma", "Data", "Void", "Star"]


# ------------------------------------------------------------------ material forms (neutral grey, tinted at runtime through the property block)
def mat(form):
    m = MeshData()
    if form == "Chunk":
        bevel_box(m, -0.30, 0.0, -0.24, 0.30, 0.42, 0.26, 0.07, M)
        bevel_box(m, -0.12, 0.30, -0.10, 0.34, 0.62, 0.22, 0.06, M)
    elif form == "Ingot":
        bevel_box(m, -0.40, 0.0, -0.20, 0.40, 0.20, 0.20, 0.05, M)
        bevel_box(m, -0.30, 0.20, -0.15, 0.30, 0.30, 0.15, 0.03, M)
    elif form == "Plate":
        bevel_box(m, -0.38, 0.0, -0.38, 0.38, 0.07, 0.38, 0.02, M)
        bevel_box(m, -0.34, 0.07, -0.34, 0.34, 0.14, 0.34, 0.02, D)
    elif form == "Gem":
        _gem(m, 0.0, 0.0, 0.0, 0.26, 0.8, 6, G)
    elif form == "Shard":
        spike(m, (0.0, 0.0, 0.0), (0.05, 0.9, 0.0), 0.2, G, 0.14)
        spike(m, (0.18, 0.0, 0.05), (0.34, 0.55, 0.05), 0.14, G, 0.1)
    else:                                                                # Core: gem sphere in a ring
        s = MeshData(); icosphere(s, 1, GL); m.append(scaled(s, 0.22)); m.translate(0.0, 0.3, 0.0)
        ring_m = MeshData(); geo.ring(ring_m, (0.0, 0.3, 0.0), 0.34, 0.05, M, 8); m.append(ring_m)
    return _spec("Item_Mat_" + form, m, ["material", form.lower()], {"form": form})


FORMS = ["Chunk", "Ingot", "Plate", "Gem", "Shard", "Core"]


# ------------------------------------------------------------------ boss trophies
def trophy(key, tier):
    """key None = Grasslands boss. Pedestal (bigger per tier) + an emblem: leaf crest, dune spire, ice crown, flame, circuit tower, void shards, halo."""
    m = MeshData()
    w = 0.5 + 0.08 * tier
    prism(m, 0.0, 0.0, 0.0, w, 0.18, 8, D)
    prism(m, 0.0, 0.0, 0.18, w * 0.72, 0.16, 8, M)
    y = 0.34
    k = key or "Grassland"
    if k == "Grassland":
        for a in range(5):
            ang = a * 72.0
            x, z = 0.22 * math.cos(math.radians(ang)), 0.22 * math.sin(math.radians(ang))
            spike(m, (x, y, z), (x * 2.0, y + 0.8, z * 2.0), 0.14, G, 0.1)
    elif k == "Wasteland":
        bevel_box(m, -0.2, y, -0.2, 0.2, y + 0.5, 0.2, 0.04, M); prism(m, 0.0, 0.0, y + 0.5, 0.1, 0.4, 6, D); box(m, -0.05, y + 0.1, 0.2, 0.05, y + 0.4, 0.26, GL)
    elif k == "Sands":
        spike(m, (0.0, y, 0.0), (0.0, y + 1.0, 0.0), 0.34, GO, 0.34)
    elif k == "Frozen":
        for a in range(6):
            ang = math.radians(a * 60.0); x, z = 0.2 * math.cos(ang), 0.2 * math.sin(ang)
            spike(m, (x, y, z), (x * 1.8, y + 0.7 + 0.1 * (a % 2), z * 1.8), 0.12, GL, 0.12)
    elif k == "Inferno":
        spike(m, (0.0, y, 0.0), (0.0, y + 1.0, 0.0), 0.3, GL, 0.3)
        spike(m, (0.14, y, 0.0), (0.34, y + 0.6, 0.0), 0.16, AC, 0.16); spike(m, (-0.14, y, 0.0), (-0.34, y + 0.6, 0.0), 0.16, AC, 0.16)
    elif k == "Cyber":
        bevel_box(m, -0.14, y, -0.14, 0.14, y + 0.9, 0.14, 0.03, D)
        for i in range(3):
            box(m, -0.17, y + 0.2 + 0.25 * i, -0.04, 0.17, y + 0.26 + 0.25 * i, 0.04, GL)
    elif k == "Void":
        for i, (x, z) in enumerate(((0.3, 0.0), (-0.3, 0.1), (0.0, -0.3))):
            spike(m, (x, y + 0.2 * i, z), (x, y + 0.9 + 0.2 * i, z), 0.16, AC, 0.16)
        icosphere_m = MeshData(); icosphere(icosphere_m, 1, GL); m.append(_moved(scaled(icosphere_m, 0.14), 0.0, y + 0.6, 0.0))
    else:   # Celestial
        ring_m = MeshData(); geo.ring(ring_m, (0.0, y + 0.55, 0.0), 0.34, 0.06, GO, 10); m.append(ring_m)
        spike(m, (0.0, y, 0.0), (0.0, y + 0.55, 0.0), 0.16, GO, 0.16)
    # tier marks: 1 to 3 gems on the pedestal edge
    for i in range(tier):
        ang = math.radians(90 + 25 * (i - (tier - 1) / 2.0)); x, z = w * 0.62 * math.cos(ang), w * 0.62 * math.sin(ang)
        _gem(m, x, z, 0.34, 0.07, 0.22, 5, GL)
    return _spec("Item_Trophy_%s_%d" % (k, tier), m, ["trophy", k.lower(), "tier%d" % tier], {"dimension": k, "tier": tier})


def _moved(m, x, y, z):
    m.translate(x, y, z)
    return m


def trophies():
    out = {"Item_Trophy_Grassland_1": lambda: trophy(None, 1)}
    for k in KEYS:
        for t in (1, 2, 3):
            out["Item_Trophy_%s_%d" % (k, t)] = (lambda kk, tt: (lambda: trophy(kk, tt)))(k, t)
    return out


# ------------------------------------------------------------------ pets: seven body shapes matching PetDef.shape
def pet(shape):
    m = MeshData()
    H, A, E = "IF_Item_Metal", "IF_Item_Accent", "IF_Item_Glow"       # body tint role, accent role, eye role
    if shape == 1:      # long-bodied quadruped
        bevel_box(m, -0.22, 0.28, -0.45, 0.22, 0.62, 0.45, 0.08, H); bevel_box(m, -0.16, 0.45, 0.4, 0.16, 0.78, 0.72, 0.06, H)
        for x in (-0.14, 0.14):
            for z in (-0.3, 0.3):
                bevel_box(m, x - 0.05, 0.0, z - 0.05, x + 0.05, 0.3, z + 0.05, 0.02, A)
        spike(m, (0.0, 0.5, -0.45), (0.0, 0.7, -0.85), 0.1, A, 0.08)
    elif shape == 2:    # round blob with a head bump
        s = MeshData(); icosphere(s, 1, H); m.append(_moved(scaled(s, 0.38), 0.0, 0.4, 0.0))
        s2 = MeshData(); icosphere(s2, 1, A); m.append(_moved(scaled(s2, 0.2), 0.0, 0.85, 0.12))
    elif shape == 3:    # boxy beast
        bevel_box(m, -0.26, 0.2, -0.42, 0.26, 0.62, 0.42, 0.05, H); bevel_box(m, -0.2, 0.5, 0.3, 0.2, 0.85, 0.65, 0.05, H)
        for x in (-0.22, 0.22):
            spike(m, (x, 0.82, 0.5), (x * 1.3, 1.1, 0.45), 0.08, A, 0.08)
        for x in (-0.16, 0.16):
            for z in (-0.28, 0.28):
                box(m, x - 0.06, 0.0, z - 0.06, x + 0.06, 0.22, z + 0.06, A)
    elif shape == 4:    # floating orb with orbiting shards
        s = MeshData(); icosphere(s, 1, E); m.append(_moved(scaled(s, 0.26), 0.0, 0.9, 0.0))
        for a in range(4):
            ang = math.radians(a * 90 + 20); x, z = 0.4 * math.cos(ang), 0.4 * math.sin(ang)
            spike(m, (x, 0.75, z), (x * 1.1, 1.15, z * 1.1), 0.1, A, 0.1)
    elif shape == 5:    # large golem
        bevel_box(m, -0.38, 0.35, -0.3, 0.38, 1.0, 0.3, 0.08, H); bevel_box(m, -0.22, 1.0, -0.2, 0.22, 1.32, 0.2, 0.06, H)
        for x in (-0.5, 0.5):
            bevel_box(m, x - 0.1, 0.4, -0.12, x + 0.1, 1.0, 0.12, 0.04, A)
        for x in (-0.2, 0.2):
            bevel_box(m, x - 0.12, 0.0, -0.14, x + 0.12, 0.38, 0.14, 0.04, A)
        box(m, -0.12, 1.12, 0.2, 0.12, 1.2, 0.24, E)
    elif shape == 6:    # winged flyer
        s = MeshData(); icosphere(s, 1, H); m.append(_moved(scaled(s, 0.22), 0.0, 0.9, 0.0))
        for sx in (1, -1):
            spike(m, (sx * 0.15, 0.95, 0.0), (sx * 0.85, 1.2, -0.1), 0.2, A, 0.04)
            spike(m, (sx * 0.15, 0.9, 0.0), (sx * 0.65, 0.8, -0.3), 0.14, A, 0.04)
        spike(m, (0.0, 0.9, 0.2), (0.0, 0.88, 0.45), 0.1, E, 0.08)
    else:               # 0: small fox-like
        s = MeshData(); icosphere(s, 1, H); m.append(_moved(scaled(s, 0.28), 0.0, 0.34, 0.0))
        bevel_box(m, -0.12, 0.45, 0.14, 0.12, 0.72, 0.42, 0.04, H)
        for x in (-0.09, 0.09):
            spike(m, (x, 0.7, 0.3), (x * 1.3, 0.98, 0.26), 0.07, A, 0.06)
        spike(m, (0.0, 0.3, -0.25), (0.15, 0.55, -0.7), 0.16, A, 0.12)
        box(m, -0.07, 0.56, 0.4, -0.03, 0.6, 0.44, E); box(m, 0.03, 0.56, 0.4, 0.07, 0.6, 0.44, E)
    return _spec("Item_Pet_%d" % shape, m, ["pet", "shape%d" % shape], {"shape": shape})


# ------------------------------------------------------------------ accessories
def acc(kind):
    m = MeshData()
    if kind == "Ring":
        r = MeshData(); geo.ring(r, (0.0, 0.35, 0.0), 0.3, 0.07, GO, 10); m.append(r)
        _gem(m, 0.0, 0.3, 0.58, 0.1, 0.3, 6, G)
    else:
        r = MeshData(); geo.ring(r, (0.0, 0.7, 0.0), 0.42, 0.04, M, 12); m.append(r)
        spike(m, (0.0, 0.7, 0.0), (0.0, 0.2, 0.0), 0.0 + 0.2, GO, 0.06)
        _gem(m, 0.0, 0.0, 0.1, 0.1, 0.34, 6, G)
    return _spec("Item_Acc_" + kind, m, ["accessory", kind.lower()], {"kind": kind})


# ------------------------------------------------------------------ mining and manufacturing equipment
def mine(kind):
    m = MeshData()
    if kind == "Drill":
        bevel_box(m, -0.5, 0.0, -0.5, 0.5, 0.35, 0.5, 0.05, D)
        prism(m, 0.0, 0.0, 0.35, 0.18, 1.1, 6, M)
        bevel_box(m, -0.3, 1.45, -0.3, 0.3, 1.75, 0.3, 0.05, AC)
        box(m, -0.4, 0.35, -0.08, -0.2, 0.9, 0.08, GL)
    elif kind == "Extractor":
        bevel_box(m, -0.6, 0.0, -0.6, 0.6, 0.3, 0.6, 0.05, D)
        prism(m, 0.0, 0.0, 0.3, 0.38, 0.9, 8, M)
        prism(m, 0.0, 0.0, 1.2, 0.5, 0.1, 8, AC)
        for a in range(4):
            ang = math.radians(a * 90 + 45); box(m, 0.45 * math.cos(ang) - 0.05, 0.3, 0.45 * math.sin(ang) - 0.05, 0.45 * math.cos(ang) + 0.05, 0.9, 0.45 * math.sin(ang) + 0.05, GL)
    elif kind == "Conveyor":
        bevel_box(m, -1.0, 0.25, -0.3, 1.0, 0.4, 0.3, 0.03, D)
        for x in (-0.9, 0.9):
            bevel_box(m, x - 0.06, 0.0, -0.25, x + 0.06, 0.28, 0.25, 0.02, M)
        for i in range(5):
            box(m, -0.8 + 0.4 * i, 0.4, -0.2, -0.7 + 0.4 * i, 0.43, 0.2, AC)
    else:   # Hopper
        bevel_box(m, -0.4, 0.0, -0.4, 0.4, 0.5, 0.4, 0.04, D)
        spike(m, (0.0, 0.5, 0.0), (0.0, 1.1, 0.0), 0.8, M, 0.8)
        box(m, -0.1, 0.0, 0.4, 0.1, 0.3, 0.48, GL)
    return _spec("Item_Mine_" + kind, m, ["mining", kind.lower()], {"kind": kind})


def fab(kind):
    m = MeshData()
    if kind == "Assembler":
        bevel_box(m, -0.7, 0.0, -0.5, 0.7, 0.7, 0.5, 0.05, D)
        bevel_box(m, -0.5, 0.7, -0.3, 0.5, 1.1, 0.3, 0.04, M)
        for i in range(3):
            spike(m, (-0.3 + 0.3 * i, 1.1, 0.0), (-0.3 + 0.3 * i, 1.6, 0.0), 0.1, AC, 0.1)
        box(m, -0.5, 0.2, 0.5, 0.5, 0.35, 0.56, GL)
    elif kind == "Smelter":
        bevel_box(m, -0.6, 0.0, -0.6, 0.6, 0.9, 0.6, 0.06, S)
        prism(m, 0.0, 0.0, 0.9, 0.35, 0.8, 8, D)
        box(m, -0.25, 0.2, 0.6, 0.25, 0.55, 0.66, GL)
    elif kind == "Refinery":
        bevel_box(m, -0.8, 0.0, -0.5, 0.8, 0.25, 0.5, 0.04, D)
        for x in (-0.45, 0.0, 0.45):
            prism(m, x, 0.0, 0.25, 0.2, 1.1 + 0.3 * abs(x), 8, M)
            prism(m, x, 0.0, 1.35 + 0.3 * abs(x), 0.1, 0.2, 6, AC)
        box(m, -0.7, 0.25, 0.35, 0.7, 0.32, 0.45, GL)
    else:   # Storage
        bevel_box(m, -0.55, 0.0, -0.4, 0.55, 0.8, 0.4, 0.05, D)
        for i in range(3):
            bevel_box(m, -0.5 + 0.35 * i, 0.8, -0.35, -0.24 + 0.35 * i, 1.1, 0.35, 0.03, AC)
        box(m, -0.3, 0.2, 0.4, 0.3, 0.5, 0.45, GL)
    return _spec("Item_Fab_" + kind, m, ["manufacturing", kind.lower()], {"kind": kind})


MINE = ["Drill", "Extractor", "Conveyor", "Hopper"]
FAB = ["Assembler", "Smelter", "Refinery", "Storage"]

BUILDERS = {}
for _o in ORES:
    BUILDERS["Item_Ore_" + _o] = (lambda k: (lambda: ore(k)))(_o)
for _f in FORMS:
    BUILDERS["Item_Mat_" + _f] = (lambda k: (lambda: mat(k)))(_f)
BUILDERS.update(trophies())
for _s in range(7):
    BUILDERS["Item_Pet_%d" % _s] = (lambda k: (lambda: pet(k)))(_s)
for _a in ("Ring", "Amulet"):
    BUILDERS["Item_Acc_" + _a] = (lambda k: (lambda: acc(k)))(_a)
for _k in MINE:
    BUILDERS["Item_Mine_" + _k] = (lambda k: (lambda: mine(k)))(_k)
for _k in FAB:
    BUILDERS["Item_Fab_" + _k] = (lambda k: (lambda: fab(k)))(_k)
