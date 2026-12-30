"""
Grasslands kit (V6-V8): trees, bushes, grass, flowers, rocks, logs, ruins, landmarks, boundaries and ground pieces.
Original low-poly "Faceted Natural" assets by Infinity Forge Games. Unity axes, metres, pivot = base centre, flat colour roles only.
All geometry is deterministic: every asset has a fixed seed, so a rebuild produces identical meshes (variations are different seeds / parameters).

COLLISION CLASSES (decided here, per asset; Unity reads the sidecar, never guesses):
  decorative  no colliders, does not block movement or projectiles (grass, flowers, bushes, ground patches, small rocks, platforms, signposts)
  low         blocks movement but projectiles fly over it (collider top < 0.88 m: below the 1.0 m projectile band minus its 0.12 m radius)
  solid       blocks movement AND projectiles (collider crosses the 0.88 - 1.12 m band)
Tall objects (trees, arches, monoliths) carry the tag "fadeable": the game shrinks / lowers them while they hide the player from the camera.
Trees are two parts: Trunk (collides) and Canopy (never collides, pivot = the canopy's base so Unity can scale it and sway it).
"""
import math
import random

import if_geo as geo
from if_geo import MeshData, box, bevel_box, prism, limb, spike
from if_geo import (STONE, STONE_DARK, WOOD, WOOD_DARK, ROCK, MOSS, METAL, BARK, BARK_DARK, BIRCH, LEAF_A, LEAF_B, LEAF_DARK, LEAF_WARM,
                    PINE, GRASS, GRASS_DARK, GRASS_DRY, DIRT, DIRT_DARK, FLOWER_WHITE, FLOWER_YELLOW, FLOWER_PINK, FLOWER_BLUE, RUNE)
from if_pipeline import AssetSpec
import kit_env

CATEGORY = "Env"
PROP = (60, 400)
TREE = (150, 900)
BIG = (200, 1100)


# --------------------------------------------------------------------------- helpers

def _part(name, mesh, pivot):
    return {"name": name, "mesh": mesh, "pivot": pivot}


def _box_col(x0, x1, y0, y1, z0, z1):
    return kit_env._box_collider(x0, x1, y0, y1, z0, z1)


def _frustum(m, cx, cz, y0, r0, r1, height, sides, role, rot_deg=0.0):
    """Upright frustum (r1 = 0 gives a cone). Closed."""
    r = m.role(role)
    a0 = math.radians(rot_deg)
    bottom = [m.add_vert(cx + r0 * math.cos(a0 + 2 * math.pi * i / sides), y0, cz + r0 * math.sin(a0 + 2 * math.pi * i / sides)) for i in range(sides)]
    ref = (cx, y0 + height * 0.35, cz)
    if r1 <= 1e-4:
        apex = m.add_vert(cx, y0 + height, cz)
        for i in range(sides):
            m.add_face((bottom[i], bottom[(i + 1) % sides], apex), r, ref)
    else:
        top = [m.add_vert(cx + r1 * math.cos(a0 + 2 * math.pi * i / sides), y0 + height, cz + r1 * math.sin(a0 + 2 * math.pi * i / sides)) for i in range(sides)]
        for i in range(sides):
            j = (i + 1) % sides
            m.add_face((bottom[i], bottom[j], top[j], top[i]), r, ref)
        m.add_face(tuple(top), r, ref)
    m.add_face(tuple(bottom), r, ref)
    return m


def _blob(m, rng, cx, cy, cz, rx, ry, rz, role_hi, role_lo, rough=0.16, sub=1, flat_bottom=None):
    """Jittered icosphere. Upward faces use role_hi, the rest role_lo (two-tone faceted foliage / rock)."""
    n0 = len(m.faces)
    idx = geo.icosphere(m, sub, role_lo)
    hi = m.role(role_hi)
    for i in idx:
        x, y, z = m.verts[i]
        k = 1.0 + rng.uniform(-rough, rough)
        yy = cy + y * ry * k
        if flat_bottom is not None:
            yy = max(yy, flat_bottom)
        m.verts[i] = (cx + x * rx * k, yy, cz + z * rz * k)
    for f in range(n0, len(m.faces)):
        nx, ny, nz = geo._newell([m.verts[j] for j in m.faces[f]])
        ln = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
        if ny / ln > 0.22:
            m.mat[f] = hi
    return m


def _outline_slab(m, pts, y0, y1, role):
    """Closed prism over a star-shaped / gently curved outline (list of (x, z)). Used for ground patches and paths."""
    r = m.role(role)
    bottom = [m.add_vert(x, y0, z) for x, z in pts]
    top = [m.add_vert(x, y1, z) for x, z in pts]
    cx = sum(p[0] for p in pts) / len(pts)
    cz = sum(p[1] for p in pts) / len(pts)
    ref = (cx, (y0 + y1) / 2, cz)
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        m.add_face((bottom[i], bottom[j], top[j], top[i]), r, ref)
    m.add_face(tuple(top), r, ref)
    m.add_face(tuple(bottom), r, ref)
    return m


def _spec(name, mesh, colliders, tags, nominal=None, tol=0.25, budget=PROP, params=None, seed=None, parts=None, blocks=None, notes=""):
    if blocks is None:
        blocks = bool(colliders)
    if mesh is not None and mesh.verts:           # lean grass blades / stump roots dip a few mm below 0: lift the asset so its lowest point is exactly on the ground
        lowest = min(v[1] for v in mesh.verts)
        if -0.05 < lowest < 0.05 and abs(lowest) > 1e-6:
            mesh.translate(0.0, -lowest, 0.0)
    return AssetSpec(name, CATEGORY, mesh, colliders, params=params or {}, seed=seed, nominal=nominal, tol=tol, budget=budget,
                     blocks_movement=blocks, tags=["grasslands"] + tags, parts=parts, notes=notes)


def _decor(name, mesh, tags, seed, budget=PROP, params=None, nominal=None, tol=0.4):
    return _spec(name, mesh, [], ["decorative"] + tags, nominal=nominal, tol=tol, budget=budget, params=params, seed=seed, blocks=False)


# --------------------------------------------------------------------------- trees (Trunk + Canopy)

def _trunk(m, rng, height, r0, r1, bark, bark_dark, lean=0.0, flare=True, sides=6):
    _frustum(m, 0.0, 0.0, 0.0, r0 * 1.25 if flare else r0, r0, 0.35, sides, bark_dark, rot_deg=15)
    _frustum(m, lean * 0.4, 0.0, 0.30, r0, (r0 + r1) / 2, height * 0.5, sides, bark, rot_deg=15)
    _frustum(m, lean, 0.0, 0.30 + height * 0.5 - 0.02, (r0 + r1) / 2, r1, height * 0.5 - 0.1, sides, bark, rot_deg=15)


def _tree(name, seed, height, trunk_r, canopy, roles, tags_extra=(), lean=0.0, branch=True):
    """canopy: list of (dx, dy, dz, rx, ry, rz) relative to the canopy base; roles = (hi, lo)."""
    rng = random.Random(seed)
    trunk = MeshData()
    _trunk(trunk, rng, height, trunk_r, trunk_r * 0.62, BARK, BARK_DARK, lean)
    base_y = height * 0.78
    cm = MeshData()
    for dx, dy, dz, rx, ry, rz in canopy:
        _blob(cm, rng, lean + dx, base_y + dy, dz, rx, ry, rz, roles[0], roles[1], rough=0.17)
    if branch:   # a short branch stub into the canopy reads from the camera as structure
        limb(trunk, (lean, base_y - 0.45, 0.0), (lean + 0.55, base_y + 0.15, 0.25), trunk_r * 0.5, trunk_r * 0.28, BARK)
    trunk_cols = [_box_col(-trunk_r * 0.95, trunk_r * 0.95, 0.0, height * 0.9, -trunk_r * 0.95, trunk_r * 0.95)]
    parts = [_part("Trunk", trunk, (0.0, 0.0, 0.0)), _part("Canopy", cm, (lean, base_y - 0.2, 0.0))]
    return _spec(name, None, trunk_cols, ["tree", "fadeable", "sway", "blocks-chest-projectiles"] + list(tags_extra), tol=0.5, budget=TREE,
                 params={"height": height, "trunkRadius": trunk_r, "seed": seed, "canopyPart": "Canopy"}, seed=seed, parts=parts)


def build_tree_oak_a():
    return _tree("Env_Tree_OakA", 201, 3.0, 0.30, [(0, 1.7, 0, 1.9, 1.45, 1.8), (-1.2, 1.1, 0.4, 1.2, 1.0, 1.2), (1.2, 1.0, -0.5, 1.3, 1.1, 1.25), (0.2, 2.5, 0.2, 1.1, 0.9, 1.1)], (LEAF_B, LEAF_A))


def build_tree_oak_b():
    return _tree("Env_Tree_OakB", 202, 2.4, 0.38, [(0, 1.4, 0, 2.3, 1.2, 2.2), (-1.6, 0.8, 0.8, 1.3, 0.9, 1.2), (1.5, 0.9, -0.9, 1.4, 0.95, 1.3)], (LEAF_A, LEAF_DARK), lean=0.12)


def build_tree_oak_c():
    return _tree("Env_Tree_OakC", 203, 3.9, 0.26, [(0, 1.9, 0, 1.3, 1.6, 1.3), (0.5, 3.0, 0.2, 1.0, 1.1, 1.0), (-0.9, 1.3, -0.4, 1.0, 1.1, 1.0), (0.9, 1.1, 0.6, 0.95, 0.95, 0.95)], (LEAF_B, LEAF_A), lean=-0.15)


def build_tree_autumn():
    return _tree("Env_Tree_Autumn", 204, 3.2, 0.32, [(0, 1.6, 0, 1.9, 1.4, 1.8), (-1.1, 1.0, 0.5, 1.2, 1.0, 1.1), (1.1, 1.1, -0.4, 1.2, 1.0, 1.2)], (LEAF_WARM, LEAF_A))


def build_tree_birch():
    rng = random.Random(205)
    trunk = MeshData()
    h, r = 3.6, 0.17
    _frustum(trunk, 0.0, 0.0, 0.0, r * 1.2, r, 0.3, 6, geo.BIRCH, 0)
    _frustum(trunk, 0.04, 0.0, 0.28, r, r * 0.7, h * 0.55, 6, geo.BIRCH, 0)
    _frustum(trunk, 0.1, 0.0, 0.28 + h * 0.55 - 0.02, r * 0.7, r * 0.42, h * 0.45, 6, geo.BIRCH, 0)
    for y in (0.7, 1.3, 1.9, 2.5):   # dark bark marks
        box(trunk, 0.0 + y * 0.03 - 0.09, y, 0.1, 0.0 + y * 0.03 + 0.09, y + 0.07, r + 0.025, BARK_DARK)
    cm = MeshData()
    base_y = 2.7
    for dx, dy, dz, rx, ry, rz in ((0.1, 1.0, 0, 1.2, 1.3, 1.2), (-0.6, 0.5, 0.4, 0.8, 0.8, 0.8), (0.7, 0.6, -0.3, 0.85, 0.85, 0.85)):
        _blob(cm, rng, dx + 0.1, base_y + dy, dz, rx, ry, rz, LEAF_B, LEAF_A, rough=0.16)
    cols = [_box_col(-0.2, 0.2, 0.0, 3.2, -0.2, 0.2)]
    return _spec("Env_Tree_Birch", None, cols, ["tree", "fadeable", "sway", "blocks-chest-projectiles"], tol=0.5, budget=TREE,
                 params={"height": 4.4, "canopyPart": "Canopy"}, seed=205,
                 parts=[_part("Trunk", trunk, (0.0, 0.0, 0.0)), _part("Canopy", cm, (0.1, 2.9, 0.0))])


def build_tree_pine():
    rng = random.Random(206)
    trunk = MeshData()
    _frustum(trunk, 0.0, 0.0, 0.0, 0.34, 0.22, 1.6, 6, BARK, 15)
    cm = MeshData()
    y = 0.9
    for i, (r, h) in enumerate(((1.7, 1.3), (1.4, 1.2), (1.1, 1.1), (0.75, 1.0), (0.4, 0.9))):
        jitter = rng.uniform(-0.04, 0.04)
        _frustum(cm, jitter, 0.0, y, r, 0.0, h, 7, PINE if i % 2 == 0 else LEAF_DARK, rot_deg=rng.uniform(0, 40))
        y += h * 0.62
    cols = [_box_col(-0.28, 0.28, 0.0, 1.6, -0.28, 0.28)]
    return _spec("Env_Tree_Pine", None, cols, ["tree", "fadeable", "sway", "blocks-chest-projectiles"], tol=0.5, budget=TREE,
                 params={"height": y + 0.4, "canopyPart": "Canopy"}, seed=206,
                 parts=[_part("Trunk", trunk, (0.0, 0.0, 0.0)), _part("Canopy", cm, (0.0, 0.9, 0.0))])


def build_tree_dead():
    rng = random.Random(207)
    m = MeshData()
    _trunk(m, rng, 3.0, 0.30, 0.14, BARK_DARK, BARK_DARK, lean=0.15)
    limb(m, (0.15, 1.8, 0.0), (1.0, 2.9, 0.3), 0.18, 0.07, BARK_DARK)
    limb(m, (0.12, 2.2, 0.0), (-0.9, 3.2, -0.2), 0.16, 0.06, BARK_DARK)
    limb(m, (0.15, 2.6, 0.0), (0.4, 3.9, -0.3), 0.12, 0.05, BARK_DARK)
    limb(m, (0.7, 2.5, 0.2), (1.3, 2.7, 0.6), 0.07, 0.03, BARK)
    cols = [_box_col(-0.28, 0.28, 0.0, 2.6, -0.28, 0.28)]
    return _spec("Env_Tree_Dead", m, cols, ["tree", "dead", "blocks-chest-projectiles"], params={"height": 3.9}, seed=207, budget=TREE)


def build_tree_stump():
    rng = random.Random(208)
    m = MeshData()
    _frustum(m, 0.0, 0.0, 0.0, 0.62, 0.50, 0.55, 8, BARK, 10)
    _frustum(m, 0.0, 0.0, 0.53, 0.48, 0.46, 0.06, 8, BIRCH if False else WOOD, 10)    # cut top
    for ang in (20, 140, 250):
        a = math.radians(ang)
        limb(m, (0.45 * math.cos(a), 0.15, 0.45 * math.sin(a)), (0.85 * math.cos(a), 0.0, 0.85 * math.sin(a)), 0.2, 0.09, BARK_DARK)
    box(m, -0.25, 0.55, -0.2, 0.2, 0.585, 0.25, MOSS)
    # a stump blocks movement but is low enough for projectiles to fly over it
    return _spec("Env_Tree_Stump", m, [_box_col(-0.55, 0.55, 0.0, 0.58, -0.55, 0.55)], ["stump", "low"], tol=0.25, params={"height": 0.58}, seed=208)


# --------------------------------------------------------------------------- bushes (decorative)

def _bush(name, seed, blobs, roles, berries=None):
    rng = random.Random(seed)
    m = MeshData()
    for dx, dy, dz, rx, ry, rz in blobs:
        _blob(m, rng, dx, dy, dz, rx, ry, rz, roles[0], roles[1], rough=0.15, flat_bottom=0.0)
    if berries:
        for i in range(7):
            a = rng.uniform(0, 6.28)
            rad = rng.uniform(0.3, 0.7)
            box(m, math.cos(a) * rad - 0.035, 0.35 + rng.uniform(0, 0.3), math.sin(a) * rad - 0.035,
                math.cos(a) * rad + 0.035, 0.42 + rng.uniform(0, 0.3), math.sin(a) * rad + 0.035, berries)
    return _decor(name, m, ["bush"], seed)


def build_bush_a():
    return _bush("Env_Bush_A", 211, [(0, 0.42, 0, 0.8, 0.5, 0.75), (0.6, 0.3, 0.3, 0.5, 0.35, 0.5)], (LEAF_B, LEAF_A))


def build_bush_b():
    return _bush("Env_Bush_B", 212, [(0, 0.5, 0, 1.0, 0.6, 0.9), (-0.7, 0.35, 0.3, 0.55, 0.4, 0.55), (0.5, 0.4, -0.5, 0.6, 0.45, 0.55)], (LEAF_A, LEAF_DARK))


def build_bush_flowering():
    return _bush("Env_Bush_Flowering", 213, [(0, 0.45, 0, 0.9, 0.55, 0.85), (0.6, 0.3, -0.3, 0.5, 0.35, 0.5)], (LEAF_B, LEAF_A), berries=FLOWER_PINK)


# --------------------------------------------------------------------------- grass and flowers (decorative)

def _tuft(m, rng, count, height, spread, roles, blade_w=0.07):
    for i in range(count):
        a = rng.uniform(0, 6.283)
        d = rng.uniform(0.0, spread)
        bx, bz = math.cos(a) * d, math.sin(a) * d
        h = height * rng.uniform(0.55, 1.15)
        lean = rng.uniform(0.04, 0.16) * h
        la = rng.uniform(0, 6.283)
        tip = (bx + math.cos(la) * lean, h, bz + math.sin(la) * lean)
        spike(m, (bx, 0.0, bz), tip, blade_w * rng.uniform(0.8, 1.2), roles[i % len(roles)], blade_w * 0.45)


def build_grass_a():
    rng = random.Random(221)
    m = MeshData()
    _tuft(m, rng, 9, 0.38, 0.22, (GRASS, GRASS_DARK, GRASS))
    return _decor("Env_Grass_A", m, ["grass", "vegetation"], 221)


def build_grass_b():
    rng = random.Random(222)
    m = MeshData()
    _tuft(m, rng, 12, 0.55, 0.3, (GRASS, GRASS_DARK, GRASS_DRY))
    return _decor("Env_Grass_B", m, ["grass", "vegetation"], 222)


def build_grass_tall():
    rng = random.Random(223)
    m = MeshData()
    _tuft(m, rng, 11, 0.95, 0.3, (GRASS_DARK, GRASS, GRASS_DRY), blade_w=0.09)
    return _decor("Env_Grass_Tall", m, ["grass", "vegetation", "sway"], 223)


def _flower(m, rng, x, z, h, head_role, centre_role=FLOWER_YELLOW):
    limb(m, (x, 0.0, z), (x + rng.uniform(-0.03, 0.03), h, z + rng.uniform(-0.03, 0.03)), 0.035, 0.025, GRASS_DARK)
    s = rng.uniform(0.085, 0.12)
    prism(m, x, z, h - 0.01, s, 0.05, 5, head_role, rot_deg=rng.uniform(0, 70))
    prism(m, x, z, h + 0.035, s * 0.38, 0.03, 4, centre_role)
    spike(m, (x + 0.05, 0.0, z), (x + 0.12, 0.18, z + 0.02), 0.06, GRASS, 0.02)
    spike(m, (x - 0.05, 0.0, z), (x - 0.12, 0.2, z - 0.02), 0.06, GRASS, 0.02)


def _flowers(name, seed, count, roles, spread=0.55):
    rng = random.Random(seed)
    m = MeshData()
    for i in range(count):
        a = rng.uniform(0, 6.283)
        d = rng.uniform(0.0, spread)
        _flower(m, rng, math.cos(a) * d, math.sin(a) * d, rng.uniform(0.28, 0.5), roles[i % len(roles)])
    _tuft(m, rng, 5, 0.25, spread * 0.8, (GRASS, GRASS_DARK))
    return _decor(name, m, ["flowers", "vegetation"], seed)


def build_flowers_a():
    return _flowers("Env_Flowers_A", 231, 6, (FLOWER_WHITE, FLOWER_YELLOW))


def build_flowers_b():
    return _flowers("Env_Flowers_B", 232, 6, (FLOWER_PINK, FLOWER_WHITE, FLOWER_PINK))


def build_flowers_c():
    return _flowers("Env_Flowers_C", 233, 7, (FLOWER_BLUE, FLOWER_YELLOW, FLOWER_BLUE))


# --------------------------------------------------------------------------- rocks and logs

def _decor_rock(name, seed, size, rough, moss):
    """A small rock: walk-through decoration (no collider)."""
    spec = kit_env._rock(name, seed, size, rough, moss)
    spec.colliders = []
    spec.blocks_movement = False
    spec.tags = ["grasslands", "rock", "decorative"]
    return spec


def _low_rock(name, seed, size, rough, moss):
    """A medium rock: blocks movement with its own collider, but it is under 0.88 m so projectiles fly over it."""
    spec = kit_env._rock(name, seed, size, rough, moss)
    spec.tags = ["grasslands", "rock", "low"]
    return spec


def _solid_rock(name, seed, size, rough, moss, extra):
    spec = kit_env._rock(name, seed, size, rough, moss)
    spec.tags = ["grasslands", "rock"] + extra
    return spec


def build_rock_c():
    return _low_rock("Env_Rock_C", 31, (1.8, 0.5, 1.3), 0.12, 0.8)


def build_rock_d():
    return _solid_rock("Env_Rock_D", 32, (1.0, 2.0, 0.9), 0.14, 0.45, ["standing-stone", "blocks-chest-projectiles"])


def build_rock_e():
    return _decor_rock("Env_Rock_E", 33, (0.6, 0.45, 0.55), 0.22, 0.6)


def build_rock_f():
    return _decor_rock("Env_Rock_F", 34, (0.4, 0.3, 0.38), 0.25, 0.3)


def build_rock_cluster():
    rng = random.Random(35)
    m = MeshData()
    for dx, dz, sx, sy, sz in ((0.0, 0.0, 1.5, 1.35, 1.3), (1.2, 0.5, 0.9, 0.8, 0.85), (-0.9, 0.85, 0.75, 0.6, 0.7), (0.5, -1.0, 0.5, 0.38, 0.5)):
        _blob(m, rng, dx, sy * 0.45, dz, sx * 0.5, sy * 0.55, sz * 0.5, ROCK, geo.STONE_DARK if False else ROCK, rough=0.2, sub=1, flat_bottom=0.0)
    n = len(m.faces)
    mossi = m.role(MOSS)
    for f in range(n):
        nx, ny, nz = geo._newell([m.verts[j] for j in m.faces[f]])
        ln = math.sqrt(nx * nx + ny * ny + nz * nz) or 1.0
        if ny / ln > 0.7 and rng.random() < 0.55:
            m.mat[f] = mossi
    cols = [_box_col(-0.7, 0.7, 0.0, 1.2, -0.7, 0.7), _box_col(0.7, 1.7, 0.0, 0.7, 0.0, 1.0)]
    return _spec("Env_Rock_Cluster", m, cols, ["rock", "blocks-chest-projectiles"], params={"rocks": 4}, seed=35, budget=BIG)


def build_boulder():
    spec = _solid_rock("Env_Boulder_Large", 36, (3.2, 2.7, 2.8), 0.16, 0.6, ["boulder", "blocks-chest-projectiles"])
    spec.budget = BIG
    return spec


def _log(name, seed, length, radius, branch):
    rng = random.Random(seed)
    m = MeshData()
    sides = 7
    a0 = math.radians(10)
    r = m.role(BARK)
    ends = []
    for x in (-length / 2, length / 2):
        ends.append([m.add_vert(x, radius + radius * math.sin(a0 + 2 * math.pi * i / sides) * 1.0, radius * math.cos(a0 + 2 * math.pi * i / sides)) for i in range(sides)])
    ref = (0.0, radius, 0.0)
    for i in range(sides):
        j = (i + 1) % sides
        m.add_face((ends[0][i], ends[0][j], ends[1][j], ends[1][i]), r, ref)
    m.add_face(tuple(ends[0]), r, ref)
    m.add_face(tuple(ends[1]), r, ref)
    _frustum_flat = None
    # cut faces (lighter wood) as slim caps and moss on top
    box(m, -length / 2 - 0.02, radius * 0.4, -radius * 0.6, -length / 2, radius * 1.6, radius * 0.6, WOOD)
    box(m, length / 2, radius * 0.4, -radius * 0.6, length / 2 + 0.02, radius * 1.6, radius * 0.6, WOOD)
    box(m, -length * 0.25, radius * 2.0 - 0.02, -radius * 0.45, length * 0.2, radius * 2.0 + 0.05, radius * 0.2, MOSS)
    if branch:
        limb(m, (length * 0.1, radius * 1.4, radius * 0.7), (length * 0.28, radius * 1.1, radius * 1.9), radius * 0.45, radius * 0.2, BARK_DARK)
    ymax = 2 * radius
    cols = [_box_col(-length / 2, length / 2, 0.0, ymax, -radius, radius)]
    return _spec(name, m, cols, ["log", "low"], params={"length": length, "radius": radius}, seed=seed)


def build_log_a():
    return _log("Env_Log_Fallen_A", 241, 3.4, 0.36, False)


def build_log_b():
    return _log("Env_Log_Fallen_B", 242, 2.4, 0.3, True)


# --------------------------------------------------------------------------- ruins (stone, moss)

def build_ruin_wall_broken_a():
    rng = random.Random(251)
    m = MeshData()
    length, thick = 4.0, 0.7
    x0, x1 = -length / 2, length / 2
    kit_env.plinth(m, x0, x1, thick, 0.18)
    # stepped heights per 1 m section: a broken skyline
    heights = [1.45, 0.95, 1.7, 0.5]
    for i, h in enumerate(heights):
        xa, xb = x0 + i * 1.0, x0 + (i + 1) * 1.0
        course = [0.45] * int(h // 0.45)
        rest = h - 0.45 * len(course)
        if rest > 0.12:
            course.append(rest)
        kit_env.wall_run(m, rng, xa, xb, thick, 0.18, course, wmin=0.45, wmax=0.55)
    for i, h in enumerate(heights):
        xa = x0 + i * 1.0
        box(m, xa + 0.1, 0.18 + h, -0.28, xa + 0.5, 0.18 + h + 0.05, 0.28, MOSS)
    for rx, rz, s in ((2.35, 0.55, 0.3), (-2.4, -0.6, 0.26), (0.7, -0.62, 0.22)):
        box(m, rx - s / 2, 0.0, rz - s / 2, rx + s / 2, s * 0.8, rz + s / 2, STONE)
    cols = [_box_col(x0, x1, 0, 1.0, -thick / 2, thick / 2), _box_col(x0, x0 + 1.0, 0, 1.45 + 0.18, -thick / 2, thick / 2), _box_col(x0 + 2.0, x0 + 3.0, 0, 1.7 + 0.18, -thick / 2, thick / 2)]
    return _spec("Env_Ruin_Wall_Broken_A", m, cols, ["wall", "ruin", "blocks-chest-projectiles"], params={"length": length}, seed=251, budget=BIG)


def build_ruin_wall_broken_b():
    rng = random.Random(252)
    m = MeshData()
    length, thick = 3.0, 0.6
    x0, x1 = -length / 2, length / 2
    kit_env.plinth(m, x0, x1, thick, 0.14)
    kit_env.wall_run(m, rng, x0, x1, thick, 0.14, [0.4, 0.4], wmin=0.5, wmax=0.8)
    kit_env.wall_run(m, rng, x0, x0 + 1.1, thick, 0.94, [0.4, 0.4], wmin=0.5, wmax=0.8)
    kit_env.moss_top(m, rng, x0, x1, 0.94, thick / 2, 2)
    for rx, rz, s in ((0.9, 0.5, 0.3), (1.3, -0.45, 0.24)):
        box(m, rx - s / 2, 0.0, rz - s / 2, rx + s / 2, s * 0.8, rz + s / 2, STONE_DARK)
    cols = [_box_col(x0, x1, 0, 0.8, -thick / 2, thick / 2)]
    return _spec("Env_Ruin_Wall_Broken_B", m, cols, ["wall", "ruin", "low"], params={"length": length}, seed=252, budget=BIG)


def _drum(m, rng, cx, cz, y0, r, h, role, sides=8):
    _frustum(m, cx, cz, y0, r, r * 0.98, h, sides, role, rot_deg=22.5 + rng.choice((0, 5, 10)))


def build_ruin_pillar_broken_a():
    rng = random.Random(253)
    m = MeshData()
    box(m, -0.6, 0.0, -0.6, 0.6, 0.2, 0.6, STONE_DARK)
    box(m, -0.52, 0.2, -0.52, 0.52, 0.3, 0.52, STONE)
    y = 0.3
    for i in range(2):
        _drum(m, rng, 0.0, 0.0, y, 0.43, 0.6, STONE if i == 0 else STONE_DARK)
        y += 0.6
    # jagged break: a half drum
    _frustum(m, 0.1, 0.05, y, 0.3, 0.22, 0.28, 5, STONE, 12)
    box(m, -0.3, y, -0.5, 0.1, y + 0.02, -0.3, MOSS)
    for s in (1, -1):
        kit_env.moss_strips(m, rng, -0.3, 0.3, 0.3, 0.8, s * 0.42, 1)
    cols = [_box_col(-0.55, 0.55, 0, y + 0.28, -0.55, 0.55)]
    return _spec("Env_Ruin_Pillar_Broken_A", m, cols, ["pillar", "ruin", "blocks-chest-projectiles"], params={"height": y + 0.28}, seed=253)


def build_ruin_pillar_broken_b():
    rng = random.Random(254)
    m = MeshData()
    box(m, -0.55, 0.0, -0.55, 0.55, 0.2, 0.55, STONE_DARK)
    _drum(m, rng, 0.0, 0.0, 0.2, 0.42, 0.45, STONE)
    _frustum(m, 0.05, 0.0, 0.65, 0.34, 0.25, 0.1, 5, STONE_DARK, 7)
    box(m, -0.2, 0.74, -0.15, 0.2, 0.77, 0.2, MOSS)
    cols = [_box_col(-0.5, 0.5, 0, 0.75, -0.5, 0.5)]
    return _spec("Env_Ruin_Pillar_Broken_B", m, cols, ["pillar", "ruin", "low"], params={"height": 0.77}, seed=254)


def build_ruin_pillar_fallen():
    rng = random.Random(255)
    m = MeshData()
    # three drums lying along X, slightly offset, one tilted
    for i, (x, dz, yaw) in enumerate(((-1.0, 0.0, 0), (0.0, 0.12, 8), (1.0, -0.05, -6))):
        drum = MeshData()
        r = 0.4
        sides = 8
        role = drum.role(STONE if i != 1 else STONE_DARK)
        ends = [[drum.add_vert(xx, r + r * math.sin(2 * math.pi * k / sides + 0.39), r * math.cos(2 * math.pi * k / sides + 0.39)) for k in range(sides)] for xx in (-0.5, 0.5)]
        ref = (0.0, r, 0.0)
        for k in range(sides):
            j = (k + 1) % sides
            drum.add_face((ends[0][k], ends[0][j], ends[1][j], ends[1][k]), role, ref)
        drum.add_face(tuple(ends[0]), role, ref)
        drum.add_face(tuple(ends[1]), role, ref)
        drum.rotate("y", yaw)
        drum.translate(x, 0.0, dz)
        m.append(drum)
    box(m, -0.6, 0.78, -0.2, 0.3, 0.82, 0.12, MOSS)
    cols = [_box_col(-1.5, 1.5, 0.0, 0.8, -0.42, 0.42)]
    return _spec("Env_Ruin_Pillar_Fallen", m, cols, ["pillar", "ruin", "low"], params={"drums": 3}, seed=255)


def build_ruin_arch():
    rng = random.Random(256)
    m = MeshData()
    # two piers + lintel + keystone; opening 2.2 wide, 2.9 high
    for sx in (-1, 1):
        xa = sx * 1.6
        box(m, xa - 0.7, 0.0, -0.55, xa + 0.7, 0.22, 0.55, STONE_DARK)
        y = 0.22
        for i in range(5):
            w = 0.58 if i % 2 == 0 else 0.62
            box(m, xa - w, y + 0.01, -0.45, xa + w, y + 0.52, 0.45, STONE if i != 3 else STONE_DARK)
            y += 0.53
        box(m, xa - 0.75, y, -0.5, xa + 0.75, y + 0.2, 0.5, STONE)
        for s in (1, -1):
            kit_env.moss_strips(m, rng, xa - 0.5, xa + 0.5, 0.3, 1.4, s * 0.45, 1)
    top = 0.22 + 5 * 0.53 + 0.2
    kit_env.wall_run(m, rng, -2.3, 2.3, 0.9, top, [0.5, 0.45], wmin=0.9, wmax=1.5)
    box(m, -0.45, top - 0.2, -0.5, 0.45, top, 0.5, STONE_DARK)          # keystone
    box(m, -2.4, top + 0.95, -0.5, 2.4, top + 1.15, 0.5, STONE)
    kit_env.moss_top(m, rng, -2.4, 2.4, top + 1.15, 0.5, 3)
    height = top + 1.15
    cols = [_box_col(-2.35, -0.85, 0, top, -0.55, 0.55), _box_col(0.85, 2.35, 0, top, -0.55, 0.55), _box_col(-2.4, 2.4, top - 0.25, height, -0.5, 0.5)]
    return _spec("Env_Ruin_Arch", m, cols, ["arch", "ruin", "fadeable", "blocks-chest-projectiles", "opening"], params={"openingWidth": 1.7, "openingHeight": top - 0.25}, seed=256, budget=BIG)


def build_ruin_platform():
    rng = random.Random(257)
    m = MeshData()
    size = 4.0
    n = 4
    cell = size / n
    for ix in range(n):
        for iz in range(n):
            if (ix, iz) in ((0, 3), (3, 0)) and rng.random() < 2:     # two chipped corner slabs sit lower
                top = 0.1
            else:
                top = 0.2 + rng.uniform(-0.015, 0.015)
            x0, z0 = -size / 2 + ix * cell, -size / 2 + iz * cell
            box(m, x0 + 0.02, 0.0, z0 + 0.02, x0 + cell - 0.02, top, z0 + cell - 0.02, STONE if (ix + iz) % 3 else STONE_DARK)
            if rng.random() < 0.3:
                box(m, x0 + 0.2, top - 0.005, z0 + 0.2, x0 + cell - 0.3, top + 0.012, z0 + cell - 0.2, MOSS)
    return _decor("Env_Ruin_Platform", m, ["ruin", "platform"], 257, budget=BIG, params={"size": size}, nominal=None)


def build_ruin_steps():
    m = MeshData()
    for i in range(3):
        box(m, -1.2, 0.0, -0.45 + i * 0.5, 1.2, 0.07 * (i + 1), 0.05 + i * 0.5, STONE if i % 2 == 0 else STONE_DARK)
    box(m, -1.2, 0.2, 0.0, -0.9, 0.24, 0.5, MOSS)
    return _decor("Env_Ruin_Steps", m, ["ruin", "steps"], 258)


# --------------------------------------------------------------------------- landmarks

def build_landmark_monolith():
    rng = random.Random(261)
    m = MeshData()
    box(m, -0.9, 0.0, -0.9, 0.9, 0.18, 0.9, STONE_DARK)
    limb(m, (0.0, 0.18, 0.0), (0.05, 3.0, 0.0), 1.0, 0.72, STONE, 0.7, 0.5)
    spike(m, (0.05, 3.0, 0.0), (0.08, 3.5, 0.0), 0.72, STONE, 0.5)
    for y in (0.9, 1.5, 2.1, 2.6):       # glowing runes (emissive role)
        w = 0.34 if y < 2 else 0.24
        box(m, -w / 2, y, 0.33 - 0.02, w / 2, y + 0.07, 0.38, RUNE)
        box(m, -0.06, y + 0.12, 0.33 - 0.02, 0.06, y + 0.28, 0.38, RUNE)
    for s in (1, -1):
        kit_env.moss_strips(m, rng, -0.35, 0.35, 0.18, 1.2, s * 0.34, 2)
    cols = [_box_col(-0.55, 0.55, 0.0, 3.4, -0.55, 0.55)]
    return _spec("Env_Landmark_Monolith", m, cols, ["landmark", "fadeable", "emissive-runes", "blocks-chest-projectiles"], params={"height": 3.5}, seed=261, budget=BIG)


def build_landmark_cairn():
    rng = random.Random(262)
    m = MeshData()
    y = 0.0
    for i, (rx, ry) in enumerate(((0.62, 0.3), (0.5, 0.26), (0.39, 0.24), (0.28, 0.22), (0.18, 0.2))):
        _blob(m, rng, rng.uniform(-0.04, 0.04), y + ry * 0.7, rng.uniform(-0.04, 0.04), rx, ry, rx, ROCK, STONE_DARK, rough=0.14, flat_bottom=y)
        y += ry * 1.25
    cols = [_box_col(-0.5, 0.5, 0.0, y, -0.5, 0.5)]
    return _spec("Env_Landmark_Cairn", m, cols, ["landmark", "cairn", "blocks-chest-projectiles"], params={"height": y}, seed=262)


def build_landmark_signpost():
    m = MeshData()
    limb(m, (0.0, 0.0, 0.0), (0.0, 2.0, 0.0), 0.16, 0.14, WOOD_DARK)
    box(m, -0.62, 1.55, -0.04, 0.5, 1.8, 0.08, WOOD)
    spike(m, (0.5, 1.675, 0.02), (0.78, 1.675, 0.02), 0.25, WOOD, 0.12)
    box(m, -0.5, 1.2, -0.04, 0.62, 1.42, 0.08, WOOD)
    spike(m, (-0.5, 1.31, 0.02), (-0.76, 1.31, 0.02), 0.22, WOOD, 0.12)
    box(m, -0.3, 1.62, 0.08, 0.2, 1.68, 0.1, WOOD_DARK)
    box(m, -0.3, 1.3, 0.08, 0.3, 1.34, 0.1, WOOD_DARK)
    box(m, -0.25, 0.0, -0.25, 0.25, 0.12, 0.25, STONE_DARK)
    return _spec("Env_Landmark_Signpost", m, [_box_col(-0.15, 0.15, 0.0, 2.0, -0.15, 0.15)], ["landmark", "signpost", "blocks-chest-projectiles"], params={"height": 2.0}, seed=263)


def build_landmark_well():
    rng = random.Random(264)
    m = MeshData()
    sides = 8
    for i in range(3):
        _frustum(m, 0.0, 0.0, i * 0.32, 0.95, 0.95, 0.30, sides, STONE if i != 1 else STONE_DARK, rot_deg=11 * i)
    _frustum(m, 0.0, 0.0, 0.94, 0.7, 0.7, 0.04, sides, geo.STONE_DARK, 0)
    box(m, -0.9, 0.0, -0.1, -0.7, 1.9, 0.1, WOOD_DARK)
    box(m, 0.7, 0.0, -0.1, 0.9, 1.9, 0.1, WOOD_DARK)
    box(m, -1.0, 1.9, -0.12, 1.0, 2.05, 0.12, WOOD)
    limb(m, (0.0, 1.88, 0.0), (0.0, 1.4, 0.0), 0.03, 0.03, WOOD_DARK)
    box(m, -0.12, 1.2, -0.12, 0.12, 1.4, 0.12, WOOD)
    kit_env.moss_top(m, rng, -0.4, 0.4, 0.97, 0.5, 2)
    cols = [_box_col(-1.0, 1.0, 0.0, 1.0, -1.0, 1.0)]
    return _spec("Env_Landmark_Well", m, cols, ["landmark", "well", "blocks-chest-projectiles"], params={"height": 2.05}, seed=264, budget=BIG)


def build_landmark_respawn_circle():
    """The recognisable starting / respawn area: a worn stone ring with a glowing rune circle. Walkable (decorative, no colliders)."""
    rng = random.Random(265)
    m = MeshData()
    sides = 16
    r_out, r_in = 3.4, 2.5
    for i in range(sides):
        a0 = 2 * math.pi * i / sides
        a1 = 2 * math.pi * (i + 1) / sides
        pts = [(r_in * math.cos(a0), r_in * math.sin(a0)), (r_out * math.cos(a0), r_out * math.sin(a0)),
               (r_out * math.cos(a1), r_out * math.sin(a1)), (r_in * math.cos(a1), r_in * math.sin(a1))]
        _outline_slab(m, pts, 0.0, 0.14 + rng.uniform(0.0, 0.03), STONE if i % 3 else STONE_DARK)
    glow = 2.0
    for i in range(sides):
        a0 = 2 * math.pi * (i + 0.15) / sides
        a1 = 2 * math.pi * (i + 0.85) / sides
        pts = [(glow * math.cos(a0), glow * math.sin(a0)), ((glow + 0.14) * math.cos(a0), (glow + 0.14) * math.sin(a0)),
               ((glow + 0.14) * math.cos(a1), (glow + 0.14) * math.sin(a1)), (glow * math.cos(a1), glow * math.sin(a1))]
        _outline_slab(m, pts, 0.0, 0.17, RUNE)
    for k in range(4):                        # four rune stones at the compass points
        a = math.radians(45 + 90 * k)
        cx, cz = (r_out + 0.35) * math.cos(a), (r_out + 0.35) * math.sin(a)
        stone = MeshData()
        box(stone, -0.22, 0.0, -0.22, 0.22, 0.7 + 0.15 * (k % 2), 0.22, STONE)
        box(stone, -0.08, 0.3, 0.2, 0.08, 0.5, 0.24, RUNE)
        stone.rotate("y", -math.degrees(a) + 90)
        stone.translate(cx, 0.0, cz)
        m.append(stone)
    return _decor("Env_Landmark_RespawnCircle", m, ["landmark", "spawn", "emissive-runes"], 265, budget=BIG, params={"outerRadius": r_out})


# --------------------------------------------------------------------------- boundaries

def build_boundary_cliff():
    rng = random.Random(271)
    m = MeshData()
    length, depth = 6.0, 2.4
    x0 = -length / 2
    x = x0
    while x < length / 2 - 0.1:
        w = min(rng.uniform(1.0, 1.7), length / 2 - x)
        h = rng.uniform(2.6, 3.6)
        d = rng.uniform(depth * 0.7, depth)
        z0 = -d / 2 + rng.uniform(-0.1, 0.1)
        box(m, x + 0.01, 0.0, z0, x + w - 0.01, h, z0 + d, ROCK)
        box(m, x + 0.02, h - 0.02, z0 + 0.1, x + w - 0.02, h + 0.1, z0 + d - 0.1, MOSS if rng.random() < 0.8 else GRASS_DARK)
        yy = rng.uniform(0.6, 1.2)
        while yy < h - 0.5:
            box(m, x + 0.1, yy, z0 - 0.04, x + w - 0.1, yy + 0.11, z0 + d + 0.04, geo.STONE_DARK if rng.random() < 0.5 else ROCK)
            yy += rng.uniform(0.7, 1.1)
        x += w
    cols = [_box_col(x0, length / 2, 0.0, 3.2, -depth / 2 + 0.2, depth / 2 - 0.2)]
    return _spec("Env_Boundary_Cliff_6m", m, cols, ["boundary", "cliff", "blocks-chest-projectiles"], params={"length": length}, seed=271, budget=(200, 1000))


def build_boundary_hedge():
    rng = random.Random(272)
    m = MeshData()
    length = 4.0
    for i in range(4):
        _blob(m, rng, -1.5 + i * 1.0, 0.85, 0.0, 0.72, 0.9, 0.65, LEAF_B, LEAF_DARK, rough=0.12, flat_bottom=0.0)
    for i in range(3):
        _blob(m, rng, -1.0 + i * 1.0, 1.3, 0.0, 0.6, 0.55, 0.5, LEAF_B, LEAF_A, rough=0.12)
    cols = [_box_col(-length / 2, length / 2, 0.0, 1.7, -0.6, 0.6)]
    return _spec("Env_Boundary_Hedge_4m", m, cols, ["boundary", "hedge", "blocks-chest-projectiles"], params={"length": length}, seed=272, budget=BIG)


# --------------------------------------------------------------------------- ground pieces (flat, decorative, lie 2 - 4 cm above the floor)

def _patch(name, seed, radius, sides, role, y1, jitter=0.22):
    rng = random.Random(seed)
    pts = []
    for i in range(sides):
        a = 2 * math.pi * i / sides
        r = radius * (1.0 + rng.uniform(-jitter, jitter))
        pts.append((r * math.cos(a), r * math.sin(a)))
    m = MeshData()
    _outline_slab(m, pts, 0.0, y1, role)
    return _decor(name, m, ["ground"], seed, params={"radius": radius})


def build_ground_grass_light():
    return _patch("Env_Ground_GrassLight", 281, 5.0, 12, LEAF_B, 0.02)


def build_ground_grass_dark():
    return _patch("Env_Ground_GrassDark", 282, 5.0, 12, GRASS_DARK, 0.02)


def build_ground_dirt_a():
    return _patch("Env_Ground_Dirt_A", 283, 2.6, 11, DIRT, 0.035)


def build_ground_dirt_b():
    return _patch("Env_Ground_Dirt_B", 284, 1.7, 9, DIRT_DARK, 0.03)


def _path(name, seed, centre_points, width, role):
    rng = random.Random(seed)
    left, right = [], []
    for i, (x, z) in enumerate(centre_points):
        if i == 0:
            dx, dz = centre_points[1][0] - x, centre_points[1][1] - z
        elif i == len(centre_points) - 1:
            dx, dz = x - centre_points[i - 1][0], z - centre_points[i - 1][1]
        else:
            dx, dz = centre_points[i + 1][0] - centre_points[i - 1][0], centre_points[i + 1][1] - centre_points[i - 1][1]
        ln = math.hypot(dx, dz) or 1.0
        nx, nz = -dz / ln, dx / ln
        w = width / 2 * (1.0 + rng.uniform(-0.06, 0.06)) if 0 < i < len(centre_points) - 1 else width / 2
        left.append((x + nx * w, z + nz * w))
        right.append((x - nx * w, z - nz * w))
    pts = left + list(reversed(right))
    m = MeshData()
    _outline_slab(m, pts, 0.0, 0.03, role)
    return _decor(name, m, ["ground", "path"], seed, params={"width": width})


def build_path_straight():
    pts = [(-2.0 + i * 1.0, 0.0) for i in range(5)]
    return _path("Env_Path_Straight_4m", 291, pts, 2.0, DIRT)


def build_path_bend():
    pts = [(0.0 + 2.0 * math.sin(math.radians(a)) - 2.0 * 0, 0) for a in ()]
    r = 2.0
    pts = [(-2.0, 0.0), (-1.0, 0.0)]
    for a in (15, 35, 55, 75):
        t = math.radians(a)
        pts.append((-1.0 + r * math.sin(t) * 0.5, r * (1 - math.cos(t)) * 0.5))
    pts.append((0.0, 1.0))
    pts.append((0.0, 2.0))
    return _path("Env_Path_Bend_90", 292, pts, 2.0, DIRT)


# --------------------------------------------------------------------------- registry

BUILDERS = {
    "Env_Tree_OakA": build_tree_oak_a, "Env_Tree_OakB": build_tree_oak_b, "Env_Tree_OakC": build_tree_oak_c,
    "Env_Tree_Autumn": build_tree_autumn, "Env_Tree_Birch": build_tree_birch, "Env_Tree_Pine": build_tree_pine,
    "Env_Tree_Dead": build_tree_dead, "Env_Tree_Stump": build_tree_stump,
    "Env_Bush_A": build_bush_a, "Env_Bush_B": build_bush_b, "Env_Bush_Flowering": build_bush_flowering,
    "Env_Grass_A": build_grass_a, "Env_Grass_B": build_grass_b, "Env_Grass_Tall": build_grass_tall,
    "Env_Flowers_A": build_flowers_a, "Env_Flowers_B": build_flowers_b, "Env_Flowers_C": build_flowers_c,
    "Env_Rock_C": build_rock_c, "Env_Rock_D": build_rock_d, "Env_Rock_E": build_rock_e, "Env_Rock_F": build_rock_f,
    "Env_Rock_Cluster": build_rock_cluster, "Env_Boulder_Large": build_boulder,
    "Env_Log_Fallen_A": build_log_a, "Env_Log_Fallen_B": build_log_b,
    "Env_Ruin_Wall_Broken_A": build_ruin_wall_broken_a, "Env_Ruin_Wall_Broken_B": build_ruin_wall_broken_b,
    "Env_Ruin_Pillar_Broken_A": build_ruin_pillar_broken_a, "Env_Ruin_Pillar_Broken_B": build_ruin_pillar_broken_b,
    "Env_Ruin_Pillar_Fallen": build_ruin_pillar_fallen, "Env_Ruin_Arch": build_ruin_arch,
    "Env_Ruin_Platform": build_ruin_platform, "Env_Ruin_Steps": build_ruin_steps,
    "Env_Landmark_Monolith": build_landmark_monolith, "Env_Landmark_Cairn": build_landmark_cairn,
    "Env_Landmark_Signpost": build_landmark_signpost, "Env_Landmark_Well": build_landmark_well,
    "Env_Landmark_RespawnCircle": build_landmark_respawn_circle,
    "Env_Boundary_Cliff_6m": build_boundary_cliff, "Env_Boundary_Hedge_4m": build_boundary_hedge,
    "Env_Ground_GrassLight": build_ground_grass_light, "Env_Ground_GrassDark": build_ground_grass_dark,
    "Env_Ground_Dirt_A": build_ground_dirt_a, "Env_Ground_Dirt_B": build_ground_dirt_b,
    "Env_Path_Straight_4m": build_path_straight, "Env_Path_Bend_90": build_path_bend,
}
