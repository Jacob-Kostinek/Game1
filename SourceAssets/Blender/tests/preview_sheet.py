"""Optional developer aid: renders a contact sheet PNG of the kit with matplotlib (plain Python, no Blender).
Usage: python tests/preview_sheet.py out.png     (needs matplotlib; not used by the pipeline)"""
import math, sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), "..", "lib"))
import if_geo as geo, kit_env
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection


def _norm(v):
    l = math.sqrt(sum(c * c for c in v)) or 1.0
    return tuple(c / l for c in v)


def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def draw(ax, spec, yaw=math.radians(35), pitch=math.radians(35)):
    m = spec.mesh
    cam = _norm((math.sin(yaw) * math.cos(pitch), math.sin(pitch), math.cos(yaw) * math.cos(pitch)))   # direction to the camera
    right = _norm(_cross((0, 1, 0), cam))
    up = _cross(cam, right)
    light = _norm((-0.4, 0.8, 0.45))
    items = []
    for f, mat in zip(m.faces, m.mat):
        pts = [m.verts[i] for i in f]
        n = _norm(geo._newell(pts))
        if _dot(n, cam) <= 0:
            continue
        base = geo.ROLE_COLORS[m.roles[mat]]
        k = 0.45 + 0.55 * max(0.0, _dot(n, light))
        scr = [(_dot(p, right), _dot(p, up)) for p in pts]
        dist = sum(_dot(p, cam) for p in pts) / len(pts)
        items.append((dist, scr, tuple(min(1, c * k) for c in base)))
    items.sort(key=lambda t: t[0])           # far first
    ax.add_collection(PolyCollection([i[1] for i in items], facecolors=[i[2] for i in items], edgecolors=(0, 0, 0, 0.3), linewidths=0.3))
    ax.set_xlim(-3.0, 3.0); ax.set_ylim(-0.6, 3.6); ax.set_aspect("equal"); ax.axis("off")
    ax.set_title("%s  %d tris" % (spec.name, geo.tri_count(m)), fontsize=7)


import kit_chr
specs = [b() for b in kit_env.BUILDERS.values()]
if "--chr" in sys.argv:
    # characters: front-quarter and back-quarter views of each
    specs = []
    for b in kit_chr.BUILDERS.values():
        specs.append((b(), math.radians(35))); specs.append((b(), math.radians(215))); specs.append((b(), math.radians(100)))
    fig, axes = plt.subplots(2, 3, figsize=(15, 11), dpi=90)
    for ax, (spec, yaw) in zip(axes.flat, specs):
        geo.compact_roles(spec.mesh)
        draw(ax, spec, yaw=yaw, pitch=math.radians(25))
        ax.set_xlim(-1.9, 1.9); ax.set_ylim(-0.3, 3.1)
    fig.tight_layout()
    fig.savefig([a for a in sys.argv[1:] if not a.startswith("--")][0] if len(sys.argv) > 2 else "chr_preview.png")
    sys.exit(0)
fig, axes = plt.subplots(2, 5, figsize=(20, 7.5), dpi=90)
for ax, s in zip(axes.flat, specs):
    geo.compact_roles(s.mesh)
    draw(ax, s)
fig.tight_layout()
fig.savefig(sys.argv[1] if len(sys.argv) > 1 else "kit_preview.png")
