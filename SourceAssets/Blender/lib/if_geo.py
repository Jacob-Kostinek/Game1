"""
Infinity Forge pure-Python geometry kit (no bpy, no dependencies).

Authoring space = UNITY axes in metres: X right, Y up, Z forward. Asset pivot = base centre (0, 0, 0).
Faces are wound so the numeric (right-handed) cross product points OUTWARD; the Blender adapter converts axes
and winding. Because this module never imports bpy it can be unit-tested with plain Python (tests/run_tests.py).
Everything is deterministic: randomness only comes from a seeded random.Random passed in by the caller.
"""
import math
import random
from collections import Counter

# Material roles (names are the Unity material names; defaults for Unity live in EnvMaterialLibrary.cs).
STONE = "IF_Env_Stone"
STONE_DARK = "IF_Env_StoneDark"
WOOD = "IF_Env_Wood"
WOOD_DARK = "IF_Env_WoodDark"
ROCK = "IF_Env_Rock"
MOSS = "IF_Env_Moss"
METAL = "IF_Env_Metal"

# Character roles (V2.3). Players and enemies share nothing with the environment kit materials.
C_SUIT = "IF_Chr_Suit"
C_ARMOR = "IF_Chr_Armor"
C_TRIM = "IF_Chr_Trim"
C_VISOR = "IF_Chr_Visor"
C_METAL = "IF_Chr_Metal"
S_HIDE = "IF_Chr_SwarmerHide"
S_DARK = "IF_Chr_SwarmerDark"
S_BONE = "IF_Chr_SwarmerBone"
S_EYE = "IF_Chr_SwarmerEye"
# weapons (V4/V5). W_ACCENT and W_GLOW are the two rarity-tinted roles (Unity swaps them per rarity); everything else is fixed.
W_BODY = "IF_Wpn_Body"
W_DARK = "IF_Wpn_Dark"
W_GRIP = "IF_Wpn_Grip"
W_ACCENT = "IF_Wpn_Accent"
W_GLOW = "IF_Wpn_Glow"
# extra creature roles (V4/V5): Grasslands plant/stone accents for the larger archetypes
# V6-V8 Grasslands (vegetation, ground, landmarks)
BARK = "IF_Env_Bark"
BARK_DARK = "IF_Env_BarkDark"
BIRCH = "IF_Env_Birch"
LEAF_A = "IF_Env_LeafA"
LEAF_B = "IF_Env_LeafB"
LEAF_DARK = "IF_Env_LeafDark"
LEAF_WARM = "IF_Env_LeafWarm"
PINE = "IF_Env_Pine"
GRASS = "IF_Env_Grass"
GRASS_DARK = "IF_Env_GrassDark"
GRASS_DRY = "IF_Env_GrassDry"
DIRT = "IF_Env_Dirt"
DIRT_DARK = "IF_Env_DirtDark"
FLOWER_WHITE = "IF_Env_FlowerWhite"
FLOWER_YELLOW = "IF_Env_FlowerYellow"
FLOWER_PINK = "IF_Env_FlowerPink"
FLOWER_BLUE = "IF_Env_FlowerBlue"
RUNE = "IF_Env_Rune"

# V6-V8 facility (Industrial Moody) and robots / targets
F_FLOOR = "IF_Fac_Floor"
F_FLOOR_DARK = "IF_Fac_FloorDark"
F_WALL = "IF_Fac_Wall"
F_STEEL = "IF_Fac_Steel"
F_DARK = "IF_Fac_Dark"
F_HAZARD = "IF_Fac_Hazard"
F_HAZARD_DARK = "IF_Fac_HazardDark"
F_PIPE = "IF_Fac_Pipe"
F_LIGHT = "IF_Fac_Light"
F_CYAN = "IF_Fac_Cyan"
F_AMBER = "IF_Fac_Amber"
F_SCREEN = "IF_Fac_Screen"
R_BODY = "IF_Rbt_Body"
R_DARK = "IF_Rbt_Dark"
R_ACCENT = "IF_Rbt_Accent"
R_LIGHT = "IF_Rbt_Light"
R_STATUS = "IF_Rbt_Status"
T_PAPER = "IF_Tgt_Paper"
T_INK = "IF_Tgt_Ink"
T_WOOD = "IF_Tgt_Wood"
T_WOOD_DARK = "IF_Tgt_WoodDark"
T_STEEL = "IF_Tgt_Steel"
T_STEEL_DARK = "IF_Tgt_SteelDark"
T_PAINT = "IF_Tgt_Paint"

S_MOSS = "IF_Chr_SwarmerMoss"
S_GLOW = "IF_Chr_SwarmerGlow"

# Preview colours used only for the editable .blend (viewport). Unity uses its own material library.
ROLE_COLORS = {
    STONE: (0.58, 0.58, 0.55), STONE_DARK: (0.40, 0.41, 0.41), WOOD: (0.55, 0.38, 0.22),
    WOOD_DARK: (0.36, 0.24, 0.14), ROCK: (0.50, 0.49, 0.47), MOSS: (0.30, 0.50, 0.22), METAL: (0.38, 0.40, 0.43),
    C_SUIT: (0.20, 0.24, 0.30), C_ARMOR: (0.23, 0.51, 0.96), C_TRIM: (0.86, 0.58, 0.22), C_VISOR: (0.30, 0.85, 1.0),
    C_METAL: (0.45, 0.47, 0.52), S_HIDE: (0.60, 0.24, 0.17), S_DARK: (0.30, 0.13, 0.10), S_BONE: (0.85, 0.78, 0.60),
    S_EYE: (1.0, 0.55, 0.10),
    W_BODY: (0.40, 0.43, 0.48), W_DARK: (0.16, 0.17, 0.20), W_GRIP: (0.45, 0.30, 0.18), W_ACCENT: (0.75, 0.75, 0.75), W_GLOW: (0.60, 0.90, 1.0),
    S_MOSS: (0.32, 0.46, 0.24), S_GLOW: (0.70, 1.00, 0.35),
    BARK: (0.42, 0.30, 0.20), BARK_DARK: (0.28, 0.20, 0.14), BIRCH: (0.86, 0.85, 0.79),
    LEAF_A: (0.27, 0.55, 0.22), LEAF_B: (0.40, 0.67, 0.27), LEAF_DARK: (0.19, 0.42, 0.19), LEAF_WARM: (0.78, 0.60, 0.20), PINE: (0.13, 0.37, 0.24),
    GRASS: (0.42, 0.70, 0.28), GRASS_DARK: (0.28, 0.54, 0.21), GRASS_DRY: (0.72, 0.66, 0.34),
    DIRT: (0.52, 0.40, 0.27), DIRT_DARK: (0.40, 0.30, 0.20),
    FLOWER_WHITE: (0.96, 0.95, 0.90), FLOWER_YELLOW: (0.98, 0.82, 0.20), FLOWER_PINK: (0.93, 0.46, 0.62), FLOWER_BLUE: (0.45, 0.56, 0.95),
    RUNE: (0.35, 0.90, 0.78),
    F_FLOOR: (0.20, 0.22, 0.26), F_FLOOR_DARK: (0.12, 0.13, 0.16), F_WALL: (0.28, 0.31, 0.36), F_STEEL: (0.45, 0.48, 0.53), F_DARK: (0.10, 0.11, 0.13),
    F_HAZARD: (0.95, 0.72, 0.10), F_HAZARD_DARK: (0.08, 0.08, 0.09), F_PIPE: (0.72, 0.42, 0.20), F_LIGHT: (1.0, 0.92, 0.75),
    F_CYAN: (0.30, 0.85, 1.0), F_AMBER: (1.0, 0.62, 0.15), F_SCREEN: (0.25, 0.95, 0.70),
    R_BODY: (0.74, 0.77, 0.82), R_DARK: (0.17, 0.19, 0.23), R_ACCENT: (0.95, 0.55, 0.15), R_LIGHT: (0.35, 0.90, 1.0), R_STATUS: (0.30, 0.95, 0.45),
    T_PAPER: (0.94, 0.91, 0.80), T_INK: (0.62, 0.15, 0.13), T_WOOD: (0.58, 0.40, 0.23), T_WOOD_DARK: (0.38, 0.25, 0.15),
    T_STEEL: (0.58, 0.67, 0.80), T_STEEL_DARK: (0.28, 0.33, 0.42), T_PAINT: (0.88, 0.25, 0.20),
}


def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _newell(pts):
    """Polygon normal (not normalised); its length is twice the polygon area."""
    nx = ny = nz = 0.0
    n = len(pts)
    for i in range(n):
        c, d = pts[i], pts[(i + 1) % n]
        nx += (c[1] - d[1]) * (c[2] + d[2])
        ny += (c[2] - d[2]) * (c[0] + d[0])
        nz += (c[0] - d[0]) * (c[1] + d[1])
    return (nx, ny, nz)


class MeshData:
    """Plain mesh: vertex tuples, faces (3+ vertex indices), one role index per face."""

    def __init__(self, roles=None):
        self.verts = []
        self.faces = []
        self.mat = []
        self.roles = list(roles) if roles else []

    def role(self, name):
        if name not in self.roles:
            self.roles.append(name)
        return self.roles.index(name)

    def add_vert(self, x, y, z):
        self.verts.append((float(x), float(y), float(z)))
        return len(self.verts) - 1

    def add_face(self, idx, role_index, ref):
        """Adds a face wound so its normal points away from `ref` (a point inside the convex shape)."""
        pts = [self.verts[i] for i in idx]
        n = _newell(pts)
        c = (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts), sum(p[2] for p in pts) / len(pts))
        if _dot(n, _sub(c, ref)) < 0:
            idx = tuple(reversed(idx))
        self.faces.append(tuple(idx))
        self.mat.append(role_index)

    def append(self, other):
        remap = {i: self.role(r) for i, r in enumerate(other.roles)}
        base = len(self.verts)
        self.verts.extend(other.verts)
        for f, m in zip(other.faces, other.mat):
            self.faces.append(tuple(i + base for i in f))
            self.mat.append(remap[m])

    def translate(self, dx, dy, dz):
        self.verts = [(x + dx, y + dy, z + dz) for x, y, z in self.verts]
        return self

    def rotate(self, axis, degrees, center=(0.0, 0.0, 0.0)):
        """Proper rotation (winding preserved). axis: 'x', 'y' or 'z'."""
        a = math.radians(degrees)
        c, s = math.cos(a), math.sin(a)
        out = []
        for x, y, z in self.verts:
            x -= center[0]; y -= center[1]; z -= center[2]
            if axis == "y":
                x, z = c * x + s * z, -s * x + c * z
            elif axis == "x":
                y, z = c * y - s * z, s * y + c * z
            else:
                x, y = c * x - s * y, s * x + c * y
            out.append((x + center[0], y + center[1], z + center[2]))
        self.verts = out
        return self


# --------------------------------------------------------------------------- primitives

def box(m, x0, y0, z0, x1, y1, z1, role):
    """Axis-aligned box from min corner to max corner. 8 vertices, 6 quads (12 triangles)."""
    r = m.role(role)
    v = [m.add_vert(x, y, z) for x in (x0, x1) for y in (y0, y1) for z in (z0, z1)]
    # index = xi*4 + yi*2 + zi
    ref = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    faces = [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)]
    for f in faces:
        m.add_face(tuple(v[i] for i in f), r, ref)
    return m


def prism(m, cx, cz, y0, radius, height, sides, role, rot_deg=0.0):
    """Upright regular prism (sides >= 3). Side quads + two n-gon caps."""
    r = m.role(role)
    bottom, top = [], []
    for i in range(sides):
        a = math.radians(rot_deg) + 2 * math.pi * i / sides
        x, z = cx + radius * math.cos(a), cz + radius * math.sin(a)
        bottom.append(m.add_vert(x, y0, z))
        top.append(m.add_vert(x, y0 + height, z))
    ref = (cx, y0 + height / 2, cz)
    for i in range(sides):
        j = (i + 1) % sides
        m.add_face((bottom[i], bottom[j], top[j], top[i]), r, ref)
    m.add_face(tuple(bottom), r, ref)
    m.add_face(tuple(top), r, ref)
    return m


def icosphere(m, subdivisions, role):
    """Unit icosphere (80 triangles for subdivisions=1). Returns the list of vertex indices created."""
    r = m.role(role)
    t = (1.0 + math.sqrt(5.0)) / 2.0
    base = [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t),
            (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
             (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
             (8, 6, 7), (9, 8, 1)]
    verts = [tuple(c / math.sqrt(x * x + y * y + z * z) for c in (x, y, z)) for x, y, z in base]
    for _ in range(subdivisions):
        cache, new_faces = {}, []

        def mid(a, b):
            key = (min(a, b), max(a, b))
            if key not in cache:
                p = tuple((verts[a][k] + verts[b][k]) / 2 for k in range(3))
                n = math.sqrt(sum(c * c for c in p))
                verts.append(tuple(c / n for c in p))
                cache[key] = len(verts) - 1
            return cache[key]
        for a, b, c in faces:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            new_faces += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        faces = new_faces
    idx = [m.add_vert(*v) for v in verts]
    for f in faces:
        m.add_face(tuple(idx[i] for i in f), r, (0.0, 0.0, 0.0))
    return idx



# --------------------------------------------------------------------------- character helpers (V2.3)

def _vadd(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def _vscale(a, k): return (a[0] * k, a[1] * k, a[2] * k)


def _vnorm(a):
    l = math.sqrt(_dot(a, a)) or 1.0
    return (a[0] / l, a[1] / l, a[2] / l)


def bevel_box(m, x0, y0, z0, x1, y1, z1, bevel, role):
    """Box with all 12 edges chamfered (26 faces, 44 triangles). Convex, so face winding is derived from the centre."""
    r = m.role(role)
    b = min(bevel, (x1 - x0) / 2.5, (y1 - y0) / 2.5, (z1 - z0) / 2.5)
    X = (x0, x1); Y = (y0, y1); Z = (z0, z1)
    ref = ((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)
    vx, vy, vz = {}, {}, {}
    for sx in (0, 1):
        for sy in (0, 1):
            for sz in (0, 1):
                ex, ey, ez = (1 if sx else -1), (1 if sy else -1), (1 if sz else -1)
                vx[(sx, sy, sz)] = m.add_vert(X[sx], Y[sy] - ey * b, Z[sz] - ez * b)   # lies on the x face
                vy[(sx, sy, sz)] = m.add_vert(X[sx] - ex * b, Y[sy], Z[sz] - ez * b)   # lies on the y face
                vz[(sx, sy, sz)] = m.add_vert(X[sx] - ex * b, Y[sy] - ey * b, Z[sz])   # lies on the z face
    for sx in (0, 1):                                    # six inset rectangles
        m.add_face(tuple(vx[(sx, a, c)] for a, c in ((0, 0), (1, 0), (1, 1), (0, 1))), r, ref)
    for sy in (0, 1):
        m.add_face(tuple(vy[(a, sy, c)] for a, c in ((0, 0), (1, 0), (1, 1), (0, 1))), r, ref)
    for sz in (0, 1):
        m.add_face(tuple(vz[(a, c, sz)] for a, c in ((0, 0), (1, 0), (1, 1), (0, 1))), r, ref)
    for sx in (0, 1):                                    # edges parallel to z (between x and y faces)
        for sy in (0, 1):
            m.add_face((vx[(sx, sy, 0)], vx[(sx, sy, 1)], vy[(sx, sy, 1)], vy[(sx, sy, 0)]), r, ref)
    for sx in (0, 1):                                    # edges parallel to y (between x and z faces)
        for sz in (0, 1):
            m.add_face((vx[(sx, 0, sz)], vx[(sx, 1, sz)], vz[(sx, 1, sz)], vz[(sx, 0, sz)]), r, ref)
    for sy in (0, 1):                                    # edges parallel to x (between y and z faces)
        for sz in (0, 1):
            m.add_face((vy[(0, sy, sz)], vy[(1, sy, sz)], vz[(1, sy, sz)], vz[(0, sy, sz)]), r, ref)
    for sx in (0, 1):                                    # eight corner triangles
        for sy in (0, 1):
            for sz in (0, 1):
                m.add_face((vx[(sx, sy, sz)], vy[(sx, sy, sz)], vz[(sx, sy, sz)]), r, ref)
    return m


def limb(m, p0, p1, w0, w1, role, d0=None, d1=None):
    """Tapered square-section bar from p0 to p1 (width w0 -> w1, depth d0 -> d1; depth defaults to width). 12 triangles."""
    r = m.role(role)
    d0 = w0 if d0 is None else d0
    d1 = w1 if d1 is None else d1
    axis = _vnorm(_sub(p1, p0))
    up = (0.0, 1.0, 0.0) if abs(axis[1]) < 0.95 else (0.0, 0.0, 1.0)
    side = _vnorm(_cross(up, axis))
    front = _vnorm(_cross(axis, side))
    ring = []
    for p, w, d in ((p0, w0, d0), (p1, w1, d1)):
        ring.append([m.add_vert(*_vadd(_vadd(p, _vscale(side, sw * w / 2)), _vscale(front, sf * d / 2)))
                     for sw, sf in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    ref = _vscale(_vadd(p0, p1), 0.5)
    for i in range(4):
        j = (i + 1) % 4
        m.add_face((ring[0][i], ring[0][j], ring[1][j], ring[1][i]), r, ref)
    m.add_face(tuple(ring[0]), r, ref)
    m.add_face(tuple(ring[1]), r, ref)
    return m


def spike(m, base, tip, width, role, depth=None):
    """Four-sided pyramid with a square base centred on `base`, pointing at `tip` (6 triangles)."""
    r = m.role(role)
    depth = width if depth is None else depth
    axis = _vnorm(_sub(tip, base))
    up = (0.0, 1.0, 0.0) if abs(axis[1]) < 0.95 else (0.0, 0.0, 1.0)
    side = _vnorm(_cross(up, axis))
    front = _vnorm(_cross(axis, side))
    ring = [m.add_vert(*_vadd(_vadd(base, _vscale(side, sw * width / 2)), _vscale(front, sf * depth / 2)))
            for sw, sf in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    t = m.add_vert(*tip)
    ref = _vadd(base, _vscale(_sub(tip, base), 0.3))
    for i in range(4):
        m.add_face((ring[i], ring[(i + 1) % 4], t), r, ref)
    m.add_face(tuple(ring), r, ref)
    return m


def scaled(m, kx, ky=None, kz=None):
    """Returns a copy of `m` scaled about the origin (positive factors keep the winding)."""
    ky = kx if ky is None else ky
    kz = kx if kz is None else kz
    out = MeshData(m.roles)
    out.verts = [(x * kx, y * ky, z * kz) for x, y, z in m.verts]
    out.faces = list(m.faces)
    out.mat = list(m.mat)
    return out


def ring(m, center, radius, thickness, role, sides=8):
    """Thin flat ring in the XY plane at z = center[2], made of `sides` bars (sides * 12 triangles)."""
    import math as _m
    cx, cy, cz = center
    pts = [(cx + radius * _m.cos(2 * _m.pi * i / sides), cy + radius * _m.sin(2 * _m.pi * i / sides)) for i in range(sides)]
    for i in range(sides):
        a, b = pts[i], pts[(i + 1) % sides]
        limb(m, (a[0], a[1], cz), (b[0], b[1], cz), thickness, thickness, role)
    return m


def mirror_x(m):
    """Mirror across the YZ plane (x -> -x) and flip the winding so normals stay outward."""
    out = MeshData(m.roles)
    out.verts = [(-x, y, z) for x, y, z in m.verts]
    out.faces = [tuple(reversed(f)) for f in m.faces]
    out.mat = list(m.mat)
    return out


# --------------------------------------------------------------------------- statistics / validation

def tri_count(m):
    return sum(len(f) - 2 for f in m.faces)


def bounds(m, exclude_roles=()):
    """(min, max) over faces whose role is not excluded (so thin moss patches do not change nominal sizes)."""
    skip = {i for i, r in enumerate(m.roles) if r in exclude_roles}
    used = set()
    for f, mat in zip(m.faces, m.mat):
        if mat not in skip:
            used.update(f)
    pts = [m.verts[i] for i in used] or m.verts
    lo = tuple(min(p[k] for p in pts) for k in range(3))
    hi = tuple(max(p[k] for p in pts) for k in range(3))
    return lo, hi


def size_center(lo, hi):
    return tuple(hi[k] - lo[k] for k in range(3)), tuple((hi[k] + lo[k]) / 2 for k in range(3))


def validate_mesh(m):
    """Geometry checks. errors make the asset fail, warnings are reported."""
    errors, warnings = [], []
    if not m.faces:
        errors.append("mesh has no faces")
        return {"degenerateFaces": 0, "looseVerts": 0, "openEdges": 0, "errors": errors, "warnings": warnings}
    bad_coord = sum(1 for v in m.verts for c in v if c != c or abs(c) > 1e4)
    if bad_coord:
        errors.append("%d vertex coordinates are NaN or absurdly large" % bad_coord)
    degenerate = 0
    for f in m.faces:
        nx, ny, nz = _newell([m.verts[i] for i in f])
        if math.sqrt(nx * nx + ny * ny + nz * nz) < 1e-9:
            degenerate += 1
    used = {i for f in m.faces for i in f}
    loose = len(m.verts) - len(used)
    edges = Counter()
    for f in m.faces:
        for i in range(len(f)):
            a, b = f[i], f[(i + 1) % len(f)]
            edges[(min(a, b), max(a, b))] += 1
    open_edges = sum(1 for c in edges.values() if c != 2)
    if degenerate:
        errors.append("%d zero-area faces" % degenerate)
    if loose:
        warnings.append("%d unused vertices" % loose)
    if open_edges:
        warnings.append("%d edges are not shared by exactly two faces (mesh not closed)" % open_edges)
    for idx in m.mat:
        if idx < 0 or idx >= len(m.roles):
            errors.append("face with invalid material index")
            break
    return {"degenerateFaces": degenerate, "looseVerts": loose, "openEdges": open_edges, "errors": errors, "warnings": warnings}


def compact_roles(m):
    """Drops material roles no face uses (keeps first-use order = Blender slot order = Unity submesh order)."""
    order = []
    for idx in m.mat:
        if idx not in order:
            order.append(idx)
    remap = {old: new for new, old in enumerate(order)}
    m.mat = [remap[i] for i in m.mat]
    m.roles = [m.roles[i] for i in order]
    return m
