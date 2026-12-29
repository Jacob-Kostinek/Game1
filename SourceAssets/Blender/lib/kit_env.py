"""
Environmental kit (V2.2C): original low-poly ruins/wood/rock props for the Grasslands (Faceted Natural) look.
All assets: Unity axes, metres, pivot = base centre, designed on a 2 m modular grid, flat colour material roles only.
Colliders are simple boxes in local space. Seeds are fixed so every run produces identical geometry.

Design rule (V2.5): flat projectiles fly at 1.0 m (+/- 0.12 m bullet radius). Blockers must clearly exceed 1.12 m;
Env_Wall_Low_4m is deliberately 0.55 m so ordinary projectiles pass over it.
"""
import random

import if_geo as geo
from if_geo import MeshData, box, prism, STONE, STONE_DARK, WOOD, WOOD_DARK, ROCK, MOSS, METAL
from if_pipeline import AssetSpec

CATEGORY = "Env"
SMALL_PROP = (100, 300)
WALL_PIECE = (150, 500)


# --------------------------------------------------------------------------- building blocks

def _course(m, rng, x0, x1, y, h, half_t, wmin, wmax, stagger, gap=0.03):
    """One course of stone blocks along X. Seams are real gaps (dark core shows through); wall ends stay exactly on x0/x1."""
    cursor = x0
    first = True
    while cursor < x1 - 1e-6:
        w = rng.uniform(wmin, wmax)
        if first and stagger:
            w *= 0.55
        first = False
        if x1 - (cursor + w) < wmin * 0.6:
            w = x1 - cursor
        end = cursor + w
        a = cursor + (gap / 2 if cursor > x0 + 1e-6 else 0.0)
        b = end - (gap / 2 if end < x1 - 1e-6 else 0.0)
        pf, pb = rng.uniform(0.0, 0.02), rng.uniform(0.0, 0.02)
        role = STONE_DARK if rng.random() < 0.12 else STONE
        box(m, a, y + 0.0125, -(half_t + pb), b, y + h - 0.0125, half_t + pf, role)
        cursor = end


def wall_run(m, rng, x0, x1, thick, y0, heights, wmin=0.7, wmax=1.3, stagger_start=False):
    """Stack of stone courses with a dark mortar core. Returns the top y."""
    half_t = thick / 2.0
    total = sum(heights)
    box(m, x0, y0, -(half_t - 0.045), x1, y0 + total, half_t - 0.045, STONE_DARK)
    y = y0
    for i, h in enumerate(heights):
        _course(m, rng, x0, x1, y, h, half_t, wmin, wmax, stagger=(i % 2 == 1) != stagger_start)
        y += h
    return y


def plinth(m, x0, x1, thick, h, over=0.04):
    box(m, x0, 0.0, -(thick / 2 + over), x1, h, thick / 2 + over, STONE_DARK)


def cap(m, x0, x1, thick, y, h, over=0.06):
    lo = h * 0.6
    box(m, x0, y, -(thick / 2 + over), x1, y + lo, thick / 2 + over, STONE)
    box(m, x0, y + lo, -(thick / 2 + over * 0.35), x1, y + h, thick / 2 + over * 0.35, STONE)


def moss_top(m, rng, x0, x1, y, half_z, count):
    for _ in range(count):
        w, d = rng.uniform(0.25, 0.6), rng.uniform(0.12, 0.28)
        x = rng.uniform(x0 + 0.05, max(x0 + 0.05, x1 - w - 0.05))
        z = rng.uniform(-half_z + 0.02, max(-half_z + 0.02, half_z - d - 0.02))
        box(m, x, y - 0.008, z, min(x + w, x1 - 0.02), y + 0.016, z + d, MOSS)


def moss_strips(m, rng, x0, x1, y0, height_max, face_z, count):
    """Vertical moss strips creeping up a wall face (face_z is the signed face position; strip protrudes outward)."""
    s = 1.0 if face_z > 0 else -1.0
    for _ in range(count):
        w, h = rng.uniform(0.15, 0.4), rng.uniform(0.25, height_max)
        x = rng.uniform(x0 + 0.05, max(x0 + 0.05, x1 - w - 0.05))
        z0, z1 = (face_z - 0.015 * s, face_z + 0.03 * s)
        box(m, x, y0, min(z0, z1), x + w, y0 + h, max(z0, z1), MOSS)


def _box_collider(x0, x1, y0, y1, z0, z1):
    return {"type": "box", "center": [round((x0 + x1) / 2, 4), round((y0 + y1) / 2, 4), round((z0 + z1) / 2, 4)],
            "size": [round(x1 - x0, 4), round(y1 - y0, 4), round(z1 - z0, 4)]}


# --------------------------------------------------------------------------- walls

def _plain_wall(name, length, thick, plinth_h, heights, cap_h, seed, moss_top_n, moss_face_n, budget, params_extra=None):
    rng = random.Random(seed)
    m = MeshData()
    x0, x1 = -length / 2, length / 2
    height = plinth_h + sum(heights) + cap_h
    plinth(m, x0, x1, thick, plinth_h)
    top = wall_run(m, rng, x0, x1, thick, plinth_h, heights)
    cap(m, x0, x1, thick, top, cap_h)
    moss_top(m, rng, x0, x1, height, thick / 2, moss_top_n)
    for s in (1, -1):
        moss_strips(m, rng, x0, x1, plinth_h, sum(heights) * 0.8, s * thick / 2, moss_face_n)
    params = {"length": length, "thickness": thick, "height": height, "courses": heights, "plinth": plinth_h, "cap": cap_h}
    if params_extra:
        params.update(params_extra)
    return AssetSpec(name, CATEGORY, m, [_box_collider(x0, x1, 0, height, -thick / 2, thick / 2)], params=params, seed=seed,
                     nominal=(length, height, thick + 0.12), tol=0.02, budget=budget,
                     tags=["wall", "grasslands", "blocks-chest-projectiles" if height > 1.12 else "low-cover"])


def build_wall_short():
    # 1.25 m: clearly taller than the 1.0 m (+0.12 m radius) projectile band
    return _plain_wall("Env_Wall_Short_4m", 4.0, 0.6, 0.15, [0.45, 0.45], 0.20, 101, 3, 2, WALL_PIECE)


def build_wall_low():
    # 0.55 m: ordinary flat projectiles pass over it (V2.5 chest-height decision); still blocks movement
    return _plain_wall("Env_Wall_Low_4m", 4.0, 0.6, 0.08, [0.33], 0.14, 102, 3, 1, WALL_PIECE)


def build_wall_tall():
    rng = random.Random(103)
    m = MeshData()
    length, thick, hp, hc = 4.0, 0.8, 0.20, 0.20
    heights = [0.52] * 5
    x0, x1 = -length / 2, length / 2
    height = hp + sum(heights) + hc
    plinth(m, x0, x1, thick, hp)
    # freestanding ruin: the top course and cap stop short of the right end (broken top), rubble lies at the foot
    wall_run(m, rng, x0, x1, thick, hp, heights[:-1])
    y_top_full = hp + sum(heights[:-1])
    broken_x = 1.0
    wall_run(m, rng, x0, broken_x, thick, y_top_full, [heights[-1]], wmin=0.8, wmax=1.2)
    cap(m, x0, broken_x, thick, hp + sum(heights), hc)
    # the broken part is capped lower so the silhouette reads as a ruin
    cap(m, broken_x, x1, thick, y_top_full, 0.12, over=0.04)
    for (rx, rz, s) in ((1.35, 0.47, 0.26), (1.75, -0.7, 0.22)):
        box(m, rx, 0.0, rz, rx + s, s * 0.8, rz + s * 0.9, STONE)
    moss_top(m, rng, x0, broken_x, height, thick / 2, 3)
    for s in (1, -1):
        moss_strips(m, rng, x0, x1, hp, 1.6, s * thick / 2, 3)
    params = {"length": length, "thickness": thick, "height": height, "brokenTopFromX": broken_x}
    return AssetSpec("Env_Wall_Tall_4m", CATEGORY, m, [_box_collider(x0, x1, 0, height, -thick / 2, thick / 2)], params=params,
                     seed=103, nominal=(length, height, 1.40), tol=0.03, budget=WALL_PIECE,
                     tags=["wall", "ruin", "grasslands", "blocks-chest-projectiles"])


def build_wall_section():
    rng = random.Random(104)
    m = MeshData()
    length, thick, hp, hc = 4.0, 0.8, 0.20, 0.20
    heights = [0.52] * 5
    x0, x1 = -length / 2, length / 2
    height = hp + sum(heights) + hc
    plinth(m, x0, x1, thick, hp)
    top = wall_run(m, rng, x0, x1, thick, hp, heights, wmin=1.1, wmax=2.0)
    cap(m, x0, x1, thick, top, hc)
    # pilasters sit half on each side of the module boundary so neighbouring sections form one 0.5 m pilaster
    for xa, xb in ((x0, x0 + 0.25), (x1 - 0.25, x1)):
        box(m, xa, hp, -(thick / 2 + 0.07), xb, hp + sum(heights), thick / 2 + 0.07, STONE_DARK)
    # horizontal band that continues from section to section
    box(m, x0, 2.0, -(thick / 2 + 0.035), x1, 2.14, thick / 2 + 0.035, STONE_DARK)
    moss_top(m, rng, x0, x1, height, thick / 2, 2)
    for s in (1, -1):
        moss_strips(m, rng, x0 + 0.3, x1 - 0.3, hp, 1.0, s * thick / 2, 2)
    params = {"length": length, "thickness": thick, "height": height, "gridModule": 2.0}
    return AssetSpec("Env_Wall_Section_4m", CATEGORY, m, [_box_collider(x0, x1, 0, height, -thick / 2, thick / 2)], params=params,
                     seed=104, nominal=(length, height, thick + 0.14), tol=0.03, budget=WALL_PIECE,
                     tags=["wall", "modular", "grasslands", "blocks-chest-projectiles"])


def build_wall_corner():
    rng = random.Random(105)
    m = MeshData()
    thick, hp, hc = 0.8, 0.20, 0.20
    heights = [0.52] * 5
    height = hp + sum(heights) + hc
    h = thick / 2
    # corner post (one big block per course) + two arms of 1.6 m reaching the 2 m grid lines
    box(m, -h - 0.04, 0, -h - 0.04, h + 0.04, hp, h + 0.04, STONE_DARK)
    top = wall_run(m, rng, -h, h, thick, hp, heights, wmin=0.8, wmax=0.8)
    box(m, -h - 0.06, top, -h - 0.06, h + 0.06, top + hc * 0.6, h + 0.06, STONE)
    box(m, -h - 0.02, top + hc * 0.6, -h - 0.02, h + 0.02, top + hc, h + 0.02, STONE)
    arm = MeshData()
    plinth(arm, h + 0.04, 2.0, thick, hp)
    t2 = wall_run(arm, rng, h, 2.0, thick, hp, heights)
    cap(arm, h + 0.06, 2.0, thick, t2, hc)
    moss_strips(arm, rng, h, 2.0, hp, 1.2, thick / 2, 1)
    m.append(arm)
    arm2 = MeshData()
    plinth(arm2, h + 0.04, 2.0, thick, hp)
    t3 = wall_run(arm2, rng, h, 2.0, thick, hp, heights)
    cap(arm2, h + 0.06, 2.0, thick, t3, hc)
    moss_strips(arm2, rng, h, 2.0, hp, 1.2, -thick / 2, 1)
    arm2.rotate("y", -90.0)          # second arm runs along +Z
    m.append(arm2)
    moss_top(m, rng, -h, h, height, h, 1)
    colliders = [_box_collider(-h, 2.0, 0, height, -h, h), _box_collider(-h, h, 0, height, h, 2.0)]
    params = {"thickness": thick, "height": height, "armLength": 2.0, "pivot": "centre of the corner post; arms run +X and +Z"}
    return AssetSpec("Env_Wall_Corner", CATEGORY, m, colliders, params=params, seed=105,
                     nominal=(2.0 + h + 0.06, height, 2.0 + h + 0.06), tol=0.03, budget=WALL_PIECE,
                     tags=["wall", "corner", "modular", "grasslands", "blocks-chest-projectiles"])


def build_wall_doorway():
    rng = random.Random(106)
    m = MeshData()
    length, thick, hp, hc = 4.0, 0.8, 0.20, 0.20
    opening_w, opening_h = 2.0, 2.4
    x0, x1 = -length / 2, length / 2
    pier_h = [0.55] * 4                     # 2.2 + plinth 0.2 = 2.4 = opening height
    height = opening_h + 0.4 + hc
    for xa, xb in ((x0, -opening_w / 2), (opening_w / 2, x1)):
        plinth(m, xa, xb, thick, hp)
        wall_run(m, rng, xa, xb, thick, hp, pier_h, wmin=0.9, wmax=1.0)
    top = wall_run(m, rng, x0, x1, thick, opening_h, [0.4], wmin=0.9, wmax=1.4)
    cap(m, x0, x1, thick, top, hc)
    for sx in (-1, 1):                       # raised jamb strips on both faces
        for sz in (1, -1):
            xa = sx * opening_w / 2
            lo, hi = (xa - 0.12, xa) if sx < 0 else (xa, xa + 0.12)
            z0, z1 = (thick / 2, thick / 2 + 0.04) if sz > 0 else (-thick / 2 - 0.04, -thick / 2)
            box(m, lo, hp, z0, hi, opening_h, z1, STONE_DARK)
    box(m, -0.3, opening_h, -(thick / 2 + 0.04), 0.3, opening_h + 0.4, thick / 2 + 0.04, STONE_DARK)   # keystone
    moss_top(m, rng, x0, x1, height, thick / 2, 2)
    for s in (1, -1):
        moss_strips(m, rng, x0, -opening_w / 2, hp, 1.2, s * thick / 2, 1)
        moss_strips(m, rng, opening_w / 2, x1, hp, 1.2, s * thick / 2, 1)
    colliders = [_box_collider(x0, -opening_w / 2, 0, height, -thick / 2, thick / 2),
                 _box_collider(opening_w / 2, x1, 0, height, -thick / 2, thick / 2),
                 _box_collider(-opening_w / 2, opening_w / 2, opening_h, height, -thick / 2, thick / 2)]
    params = {"length": length, "thickness": thick, "height": height, "openingWidth": opening_w, "openingHeight": opening_h}
    return AssetSpec("Env_Wall_Doorway_4m", CATEGORY, m, colliders, params=params, seed=106,
                     nominal=(length, height, thick + 0.12), tol=0.03, budget=WALL_PIECE,
                     tags=["wall", "doorway", "modular", "grasslands", "opening-2.0x2.4"])


# --------------------------------------------------------------------------- props

def build_pillar():
    rng = random.Random(107)
    m = MeshData()
    box(m, -0.6, 0, -0.6, 0.6, 0.2, 0.6, STONE_DARK)
    box(m, -0.52, 0.2, -0.52, 0.52, 0.3, 0.52, STONE)
    y = 0.3
    for i in range(4):
        prism(m, 0.0, 0.0, y + 0.0125, 0.43 + rng.uniform(-0.01, 0.015), 0.575, 8, STONE if i != 2 else STONE_DARK, rot_deg=22.5 + rng.choice((0, 0, 7.5)))
        y += 0.6
    box(m, -0.52, y, -0.52, 0.52, y + 0.1, 0.52, STONE)
    box(m, -0.6, y + 0.1, -0.6, 0.6, y + 0.3, 0.6, STONE)
    height = y + 0.3
    moss_top(m, rng, -0.6, 0.6, height, 0.6, 1)
    for s in (1, -1):
        moss_strips(m, rng, -0.35, 0.35, 0.3, 0.9, s * 0.45, 1)
    colliders = [_box_collider(-0.55, 0.55, 0, height, -0.55, 0.55)]
    return AssetSpec("Env_Pillar", CATEGORY, m, colliders, params={"height": height, "sides": 8}, seed=107,
                     nominal=(1.2, 3.0, 1.2), tol=0.03, budget=SMALL_PROP,
                     tags=["pillar", "grasslands", "blocks-chest-projectiles"])


def build_crate():
    rng = random.Random(108)
    m = MeshData()
    box(m, -0.52, 0.0, -0.52, 0.52, 1.16, 0.52, WOOD)
    for sx in (-1, 1):
        for sz in (-1, 1):
            xa, xb = (0.46, 0.6) if sx > 0 else (-0.6, -0.46)
            za, zb = (0.46, 0.6) if sz > 0 else (-0.6, -0.46)
            box(m, xa, 0.0, za, xb, 1.2, zb, WOOD_DARK)
    for y0, y1 in ((0.0, 0.14), (1.06, 1.2)):
        box(m, -0.46, y0, 0.46, 0.46, y1, 0.6, WOOD_DARK)
        box(m, -0.46, y0, -0.6, 0.46, y1, -0.46, WOOD_DARK)
        box(m, -0.6, y0, -0.46, -0.46, y1, 0.46, WOOD_DARK)
        box(m, 0.46, y0, -0.46, 0.6, y1, 0.46, WOOD_DARK)
    for z0, z1, ang in ((0.52, 0.555, 45.0), (-0.555, -0.52, -45.0)):
        b = MeshData()
        box(b, -0.55, 0.55, z0, 0.55, 0.65, z1, WOOD)
        b.rotate("z", ang, center=(0.0, 0.6, (z0 + z1) / 2))
        m.append(b)
    for x0, x1, ang in ((0.52, 0.555, 45.0), (-0.555, -0.52, -45.0)):
        b = MeshData()
        box(b, x0, 0.55, -0.55, x1, 0.65, 0.55, WOOD)
        b.rotate("x", ang, center=((x0 + x1) / 2, 0.6, 0.0))
        m.append(b)
    for sx in (-1, 1):
        xa = 0.30 * sx
        box(m, xa - 0.07, 0.97, 0.6, xa + 0.07, 1.08, 0.615, METAL)
    colliders = [_box_collider(-0.6, 0.6, 0, 1.2, -0.6, 0.6)]
    return AssetSpec("Env_Crate_1p2m", CATEGORY, m, colliders, params={"size": 1.2}, seed=108,
                     nominal=(1.2, 1.2, 1.2), tol=0.04, budget=SMALL_PROP, tags=["crate", "wood", "stackable", "blocks-chest-projectiles"])


def _rock(name, seed, size, roughness, moss_chance):
    rng = random.Random(seed)
    m = MeshData()
    ROCK_I = m.role(ROCK)
    m.role(MOSS)
    geo.icosphere(m, 1, ROCK)
    sx, sy, sz = size
    verts = []
    for x, y, z in m.verts:
        r = 1.0 + rng.uniform(-roughness, roughness)
        verts.append((x * r * sx / 2, y * r * sy / 2, z * r * sz / 2))
    flat = -0.55 * sy / 2
    verts = [(x, max(y, flat), z) for x, y, z in verts]
    ymin = min(v[1] for v in verts)
    ymax = max(v[1] for v in verts)
    k = sy / (ymax - ymin)
    m.verts = [(x, (y - ymin) * k, z) for x, y, z in verts]
    moss_i = m.role(MOSS)
    for i, f in enumerate(m.faces):          # moss on upward facing faces
        nx, ny, nz = geo._newell([m.verts[j] for j in f])
        ln = (nx * nx + ny * ny + nz * nz) ** 0.5 or 1.0
        if ny / ln > 0.68 and rng.random() < moss_chance:
            m.mat[i] = moss_i
    lo, hi = geo.bounds(m)
    s, c = geo.size_center(lo, hi)
    col = _box_collider(c[0] - s[0] * 0.42, c[0] + s[0] * 0.42, 0.0, s[1] * 0.92, c[2] - s[2] * 0.42, c[2] + s[2] * 0.42)
    return AssetSpec(name, CATEGORY, m, [col], params={"size": list(size), "roughness": roughness, "mossChance": moss_chance},
                     seed=seed, nominal=None, tol=0.2, budget=SMALL_PROP,
                     tags=["rock", "natural", "grasslands", "blocks-chest-projectiles" if s[1] > 1.12 else "low"])


def build_rock_a():
    return _rock("Env_Rock_A", 11, (1.9, 1.5, 1.5), 0.20, 0.7)


def build_rock_b():
    return _rock("Env_Rock_B", 23, (1.4, 1.35, 1.2), 0.22, 0.5)


BUILDERS = {
    "Env_Wall_Short_4m": build_wall_short,
    "Env_Wall_Tall_4m": build_wall_tall,
    "Env_Wall_Section_4m": build_wall_section,
    "Env_Wall_Corner": build_wall_corner,
    "Env_Wall_Doorway_4m": build_wall_doorway,
    "Env_Wall_Low_4m": build_wall_low,
    "Env_Pillar": build_pillar,
    "Env_Crate_1p2m": build_crate,
    "Env_Rock_A": build_rock_a,
    "Env_Rock_B": build_rock_b,
}
