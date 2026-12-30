"""
Phase 11 dimension environment kits: Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void, Celestial Realm.
Original low-poly assets by Infinity Forge Games. One kit per dimension, named Env_<Key>_<Piece> (the same piece vocabulary the arena layout uses, see
WorldExpansion.RemapKit in Unity), built by REUSING the proven Grasslands builders (kit_gras) with
  1. a different silhouette source for the big pieces (trees: dead / pine / monolith / pillar shapes, scaled per variant),
  2. the dimension's own material roles (IF_Env_<Key>_<Slot>, palettes below; emissive accents for Frozen, Inferno, Cyberworld, Void and Celestial),
  3. the same collision classes, footprints and tags as the Grasslands piece, so the layout generator and the validator keep working unchanged.
Everything is deterministic (the base builders use fixed seeds). STATUS: written, NOT run: no Blender was available while this was authored. Run it from
Unity (Tools > Infinity Forge > Assets > Pipeline > 3g Generate dimension kits) or:  powershell -File SourceAssets\\generate.ps1 -Script dims_kit [-Assets Env_Inferno_Tree_A,...]
The Unity side of the palettes is generated from PALETTES by scripts/export_dim_palettes.py (Assets/Game/Scripts/Editor/AssetPipeline/DimensionMaterials.cs).
"""
import copy

import if_geo as geo
import kit_gras

KEYS = ["Wasteland", "Sands", "Frozen", "Inferno", "Cyber", "Void", "Celestial"]

SLOTS = ["Foliage", "FoliageDark", "FoliageWarm", "Trunk", "TrunkDark", "Stone", "StoneDark", "Moss", "Ground", "GroundDark", "Path", "PathDark", "Accent", "Glow", "Metal"]
EMISSIVE = {"Glow", "Accent"}      # slots that glow in the dimensions listed in GLOWS
GLOWS = {"Wasteland": {"Glow"}, "Sands": {"Glow"}, "Frozen": {"Glow", "Accent"}, "Inferno": {"Glow", "Accent"}, "Cyber": {"Glow", "Accent"}, "Void": {"Glow", "Accent"}, "Celestial": {"Glow", "Accent"}}

# hex colours per slot, in SLOTS order
PALETTES = {
    "Wasteland": "6b6a3a 4d4a2a 8a6a34 4a3a2c 2e251c 6d6258 463e37 5c5a30 5a4634 46362a 7a5c3e 5e452f a8652a e0a030 7a5a46",
    "Sands":     "8c9a4a 6a7438 c9a24a 8a6a45 5e452c c9a672 9c7c4c 7e8a40 d8b96e c29f56 e6cf8e c8aa66 d86a3a ffd36a 8a7a5a",
    "Frozen":    "7ab0b8 4f8190 a6d0e0 6c7684 454d5a 9fb4c6 6c8096 8fc0cc e8f1f6 c4d8e4 d6e6ee a9c0d0 8fe0ff 7fd8ff 8a9bb0",
    "Inferno":   "4a2a22 2c1a16 9a3a1c 2e2624 1c1614 3a3434 221e1e 5a2a1a 2a2422 1c1816 463630 2e2420 ff6a1a ff8a30 3e3a3c",
    "Cyber":     "1f8f9a 126070 3fd0d8 2a3441 171e29 3a4658 232c3b 2a5a6a 141c27 0d131c 1d2a3a 121b28 20e0e8 30f0ff 54627a",
    "Void":      "5a3a8a 3a2563 8a5ac0 3a3048 221b2e 4a4260 2c2640 5a3f8a 241a38 190f2a 33264d 241938 9a60ff b27aff 4a4458",
    "Celestial": "e0cf8a b8a45a f5e3a0 e8dfc8 c4b894 f0ead6 d2c8aa d8c070 f4efe0 e2d9bd f8e7ac e0cb86 ffd860 fff0a0 d8b45a",
}


def role_name(key, slot):
    return "IF_Env_%s_%s" % (key, slot)


def _rgb(h):
    return tuple(int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))


for _k in KEYS:                                   # viewport preview colours for the editable .blend files
    for _slot, _hex in zip(SLOTS, PALETTES[_k].split()):
        geo.ROLE_COLORS[role_name(_k, _slot)] = _rgb(_hex)

# Grasslands role -> palette slot (ground pieces use the ground slots instead of the foliage ones, see _slot_for)
ROLE_SLOT = {
    geo.LEAF_A: "Foliage", geo.LEAF_B: "Foliage", geo.PINE: "Foliage", geo.GRASS: "Foliage", geo.BIRCH: "TrunkDark",
    geo.LEAF_DARK: "FoliageDark", geo.GRASS_DARK: "FoliageDark", geo.LEAF_WARM: "FoliageWarm", geo.GRASS_DRY: "FoliageWarm",
    geo.BARK: "Trunk", geo.WOOD: "Trunk", geo.BARK_DARK: "TrunkDark", geo.WOOD_DARK: "TrunkDark",
    geo.STONE: "Stone", geo.ROCK: "Stone", geo.STONE_DARK: "StoneDark", geo.MOSS: "Moss", geo.METAL: "Metal",
    geo.DIRT: "Path", geo.DIRT_DARK: "PathDark",
    geo.FLOWER_WHITE: "Accent", geo.FLOWER_YELLOW: "Accent", geo.FLOWER_PINK: "Accent", geo.FLOWER_BLUE: "Accent", geo.RUNE: "Glow",
}
GROUND_ROLE_SLOT = {geo.GRASS: "Ground", geo.GRASS_DARK: "GroundDark", geo.LEAF_A: "Ground", geo.LEAF_B: "Ground", geo.LEAF_DARK: "GroundDark"}


def _slot_for(asset_base, role):
    if asset_base.startswith("Env_Ground_") and role in GROUND_ROLE_SLOT:
        return GROUND_ROLE_SLOT[role]
    return ROLE_SLOT.get(role)


def _remap_mesh(mesh, key, asset_base):
    new_roles, index, mapping = [], {}, {}
    for i, r in enumerate(mesh.roles):
        slot = _slot_for(asset_base, r)
        name = role_name(key, slot) if slot else r
        if name not in index:
            index[name] = len(new_roles)
            new_roles.append(name)
        mapping[i] = index[name]
    mesh.roles = new_roles
    mesh.mat = [mapping[m] for m in mesh.mat]


def _scale_mesh(mesh, sx, sy, sz):
    mesh.verts = [(x * sx, y * sy, z * sz) for x, y, z in mesh.verts]


def _scale_spec(spec, sx, sy, sz):
    if spec.mesh is not None:
        _scale_mesh(spec.mesh, sx, sy, sz)
    for p in spec.parts:
        _scale_mesh(p["mesh"], sx, sy, sz)
        px, py, pz = p["pivot"]
        p["pivot"] = (px * sx, py * sy, pz * sz)
    for c in spec.colliders:
        if c.get("type") == "box":
            c["center"] = [round(c["center"][0] * sx, 4), round(c["center"][1] * sy, 4), round(c["center"][2] * sz, 4)]
            c["size"] = [round(c["size"][0] * sx, 4), round(c["size"][1] * sy, 4), round(c["size"][2] * sz, 4)]
    spec.nominal = None            # the Grasslands bounds no longer apply


# neutral piece name -> (base Grasslands asset, per-dimension override table key)
NEUTRAL = {
    "Tree_A": "Env_Tree_OakA", "Tree_B": "Env_Tree_OakB", "Tree_C": "Env_Tree_OakC", "Tree_D": "Env_Tree_Autumn", "Tree_E": "Env_Tree_Birch", "Tree_F": "Env_Tree_Pine",
    "Tree_Dead": "Env_Tree_Dead", "Tree_Stump": "Env_Tree_Stump",
    "Plant_A": "Env_Bush_A", "Plant_B": "Env_Bush_B", "Plant_C": "Env_Bush_Flowering",
    "Tuft_A": "Env_Grass_A", "Tuft_B": "Env_Grass_B", "Tuft_Tall": "Env_Grass_Tall",
    "Accent_A": "Env_Flowers_A", "Accent_B": "Env_Flowers_B", "Accent_C": "Env_Flowers_C",
    "Rock_C": "Env_Rock_C", "Rock_D": "Env_Rock_D", "Rock_E": "Env_Rock_E", "Rock_F": "Env_Rock_F", "Rock_Cluster": "Env_Rock_Cluster", "Boulder_Large": "Env_Boulder_Large",
    "Log_Fallen_A": "Env_Log_Fallen_A", "Log_Fallen_B": "Env_Log_Fallen_B",
    "Ruin_Wall_Broken_A": "Env_Ruin_Wall_Broken_A", "Ruin_Wall_Broken_B": "Env_Ruin_Wall_Broken_B",
    "Ruin_Pillar_Broken_A": "Env_Ruin_Pillar_Broken_A", "Ruin_Pillar_Broken_B": "Env_Ruin_Pillar_Broken_B", "Ruin_Pillar_Fallen": "Env_Ruin_Pillar_Fallen",
    "Ruin_Arch": "Env_Ruin_Arch", "Ruin_Platform": "Env_Ruin_Platform", "Ruin_Steps": "Env_Ruin_Steps",
    "Landmark_Monolith": "Env_Landmark_Monolith", "Landmark_Cairn": "Env_Landmark_Cairn", "Landmark_Signpost": "Env_Landmark_Signpost", "Landmark_Well": "Env_Landmark_Well",
    "Landmark_RespawnCircle": "Env_Landmark_RespawnCircle",
    "Boundary_Tall_6m": "Env_Boundary_Cliff_6m", "Boundary_Low_4m": "Env_Boundary_Hedge_4m",
    "Ground_Light": "Env_Ground_GrassLight", "Ground_Dark": "Env_Ground_GrassDark", "Ground_Dirt_A": "Env_Ground_Dirt_A", "Ground_Dirt_B": "Env_Ground_Dirt_B",
    "Path_Straight_4m": "Env_Path_Straight_4m", "Path_Bend_90": "Env_Path_Bend_90",
}

# the six tall "tree" silhouettes per dimension: (base Grasslands asset, sx, sy, sz). Wasteland / Sands / Inferno: dead trunks and stone; Frozen: pines;
# Cyberworld / Void / Celestial: monoliths, pillars and boulders (no organic trees there).
TREES = {
    "Wasteland": [("Env_Tree_Dead", 1.0, 1.0, 1.0), ("Env_Tree_Dead", 0.85, 1.25, 0.85), ("Env_Tree_Dead", 1.2, 0.8, 1.2), ("Env_Tree_Dead", 0.9, 1.5, 0.9), ("Env_Tree_Dead", 1.1, 1.1, 0.9), ("Env_Tree_Dead", 0.8, 0.9, 0.8)],
    "Sands":     [("Env_Tree_Dead", 0.9, 1.1, 0.9), ("Env_Tree_Dead", 0.75, 1.4, 0.75), ("Env_Tree_Dead", 1.1, 0.8, 1.1), ("Env_Landmark_Monolith", 0.9, 1.0, 0.9), ("Env_Tree_Dead", 1.0, 1.25, 1.0), ("Env_Landmark_Monolith", 0.7, 1.3, 0.7)],
    "Frozen":    [("Env_Tree_Pine", 1.0, 1.0, 1.0), ("Env_Tree_Pine", 0.85, 1.3, 0.85), ("Env_Tree_Pine", 1.15, 0.85, 1.15), ("Env_Tree_Pine", 0.95, 1.5, 0.95), ("Env_Tree_Dead", 1.0, 1.0, 1.0), ("Env_Tree_Pine", 0.75, 0.9, 0.75)],
    "Inferno":   [("Env_Tree_Dead", 1.0, 1.0, 1.0), ("Env_Tree_Dead", 0.8, 1.4, 0.8), ("Env_Rock_D", 1.1, 2.4, 1.1), ("Env_Landmark_Monolith", 1.0, 1.0, 1.0), ("Env_Tree_Dead", 1.2, 0.9, 1.2), ("Env_Rock_D", 0.9, 3.0, 0.9)],
    "Cyber":     [("Env_Landmark_Monolith", 1.0, 1.0, 1.0), ("Env_Landmark_Monolith", 0.7, 1.4, 0.7), ("Env_Ruin_Pillar_Broken_A", 1.0, 1.6, 1.0), ("Env_Landmark_Monolith", 1.2, 0.8, 1.2), ("Env_Ruin_Pillar_Broken_A", 0.8, 2.0, 0.8), ("Env_Landmark_Monolith", 0.9, 1.2, 0.9)],
    "Void":      [("Env_Landmark_Monolith", 0.8, 1.5, 0.8), ("Env_Rock_D", 1.0, 2.2, 1.0), ("Env_Boulder_Large", 0.9, 1.2, 0.9), ("Env_Landmark_Monolith", 1.1, 1.0, 1.1), ("Env_Rock_D", 0.8, 2.8, 0.8), ("Env_Ruin_Pillar_Broken_A", 0.9, 1.8, 0.9)],
    "Celestial": [("Env_Ruin_Pillar_Broken_A", 1.0, 1.5, 1.0), ("Env_Ruin_Pillar_Broken_A", 0.85, 2.0, 0.85), ("Env_Landmark_Monolith", 0.8, 1.2, 0.8), ("Env_Ruin_Pillar_Broken_A", 1.1, 1.2, 1.1), ("Env_Landmark_Monolith", 1.0, 1.0, 1.0), ("Env_Ruin_Pillar_Broken_A", 0.9, 1.7, 0.9)],
}
TREE_ORDER = ["Tree_A", "Tree_B", "Tree_C", "Tree_D", "Tree_E", "Tree_F"]


def _make(key, neutral):
    def build():
        base_name = NEUTRAL[neutral]
        sx = sy = sz = 1.0
        if neutral in TREE_ORDER:
            base_name, sx, sy, sz = TREES[key][TREE_ORDER.index(neutral)]
        spec = kit_gras.BUILDERS[base_name]()
        spec = copy.deepcopy(spec)
        if (sx, sy, sz) != (1.0, 1.0, 1.0):
            _scale_spec(spec, sx, sy, sz)
        asset_base = NEUTRAL[neutral] if neutral not in TREE_ORDER else base_name
        for mesh in ([spec.mesh] if spec.mesh is not None else []) + [p["mesh"] for p in spec.parts]:
            _remap_mesh(mesh, key, NEUTRAL[neutral] if neutral.startswith("Ground") else asset_base)
        spec.name = "Env_%s_%s" % (key, neutral)
        spec.tags = [t for t in spec.tags if t != "grasslands"] + ["dimension:" + key.lower()]
        spec.seed = (spec.seed or 0) + 1000 * (KEYS.index(key) + 1)
        return spec
    return build


def build_all():
    builders = {}
    for key in KEYS:
        for neutral in NEUTRAL:
            builders["Env_%s_%s" % (key, neutral)] = _make(key, neutral)
    return builders


BUILDERS = build_all()
