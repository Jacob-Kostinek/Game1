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

# Preview colours used only for the editable .blend (viewport). Unity uses its own material library.
ROLE_COLORS = {
    STONE: (0.58, 0.58, 0.55), STONE_DARK: (0.40, 0.41, 0.41), WOOD: (0.55, 0.38, 0.22),
    WOOD_DARK: (0.36, 0.24, 0.14), ROCK: (0.50, 0.49, 0.47), MOSS: (0.30, 0.50, 0.22), METAL: (0.38, 0.40, 0.43),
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
