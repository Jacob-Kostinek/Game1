"""
Infinity Forge asset pipeline core (pure Python; bpy is reached only through an injected `adapter`).

Responsibilities: asset specs, validation, catalog + JSON sidecars, protection of manually edited sources,
staged export with rollback, run reports and logs. Testable with plain Python (tests/run_tests.py) using a fake adapter.
"""
import argparse
import datetime
import hashlib
import json
import os
import shutil
import sys
import time
import traceback
from pathlib import Path

import if_geo as geo

SMOKE_SCHEMA = 2   # bump when the smoke test checks something new; older passes then no longer unlock generation
SCHEMA = 1
CHEST_HEIGHT = 1.0      # default projectile height (V2.5 decision)
BULLET_RADIUS = 0.12


class PipelineError(Exception):
    pass


class AssetSpec:
    """Everything the pipeline needs to know about one generated asset (authoring space = Unity axes)."""

    def __init__(self, name, category, mesh, colliders, params=None, seed=None, nominal=None, tol=0.03,
                 budget=(100, 300), blocks_movement=True, tags=None, notes="", parts=None, attachments=None, ground_pivot=True):
        """parts: optional list of {'name', 'mesh', 'pivot'}; each becomes its own object whose origin is `pivot` (so Unity can rotate it
        about that joint). All part meshes are authored in the asset's own (Unity-axes) coordinates. When parts are given, `mesh` is
        built as their union (used for budgets, bounds and validation). attachments: optional list of {'name', 'pos'} (ATT_* points,
        stored in the sidecar and the .blend; Unity creates the empty child objects when it builds the prefab)."""
        self.name = name
        self.category = category
        self.parts = parts or []
        self.attachments = attachments or []
        self.ground_pivot = ground_pivot            # False for held items (weapons): their origin is a grip point, not the base
        if self.parts:
            mesh = geo.MeshData()
            for p in self.parts:
                mesh.append(p["mesh"])
        self.mesh = mesh
        self.colliders = colliders                  # [{'type':'box','center':[x,y,z],'size':[x,y,z]}] in Unity local space
        self.params = params or {}
        self.seed = seed
        self.nominal = nominal                      # expected body size (x, y, z) or None
        self.tol = tol
        self.budget = budget                        # (min, max) triangles; only exceeding max warns
        self.blocks_movement = blocks_movement
        self.tags = tags or []
        self.notes = notes

    @property
    def asset_id(self):
        parts = self.name.split("_", 1)
        return (parts[0].lower() + "." + parts[1].lower()) if len(parts) == 2 else self.name.lower()


class Paths:
    def __init__(self, root):
        self.root = Path(root).resolve()
        self.source = self.root / "SourceAssets" / "Blender"
        self.logs = self.root / "Logs" / "blender"
        self.staging = self.root / "SourceAssets" / "_staging"
        self.catalog = self.source / "catalog.json"
        self.config = self.source / "pipeline_config.json"

    def blend(self, cat, name): return self.source / "blend" / cat / (name + ".blend")
    def blend_backups(self, cat): return self.source / "blend" / "_backup" / cat
    def fbx(self, cat, name): return self.root / "Assets" / "Game" / "Models" / "Generated" / cat / (name + ".fbx")
    def sidecar(self, cat, name): return self.root / "Assets" / "Game" / "Models" / "Generated" / cat / (name + ".asset.json")

    def rel(self, p):
        try:
            return Path(p).resolve().relative_to(self.root).as_posix()
        except ValueError:
            return Path(p).as_posix()

    def prefab_rel(self, cfg, cat, name):
        folder = cfg.get("unity", {}).get("categoryPrefabFolders", {}).get(cat, cat)
        return "%s/%s/%s.prefab" % (cfg.get("unity", {}).get("prefabRoot", "Assets/Game/Prefabs"), folder, name)


def default_root():
    return Path(__file__).resolve().parents[3]


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def load_json(path, default):
    try:
        with open(path, "r", encoding="utf-8") as f:
            return json.load(f)
    except FileNotFoundError:
        return default


def write_json(path, data):
    Path(path).parent.mkdir(parents=True, exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, sort_keys=True)
        f.write("\n")


def utc_now():
    return datetime.datetime.utcnow().strftime("%Y-%m-%dT%H:%M:%SZ")


class Context:
    def __init__(self, kit, paths, cfg, args, adapter):
        self.kit, self.paths, self.cfg, self.args, self.adapter = kit, paths, cfg, args, adapter
        self.stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
        paths.logs.mkdir(parents=True, exist_ok=True)
        self.log_path = paths.logs / ("%s_%s.log" % (kit, self.stamp))
        self._log = open(self.log_path, "a", encoding="utf-8")

    def log(self, msg):
        line = "[%s] %s" % (self.kit, msg)
        print(line)
        sys.stdout.flush()
        self._log.write(line + "\n")
        self._log.flush()

    def close(self):
        self._log.close()


# --------------------------------------------------------------------------- derived data

def collider_box_range(c):
    cy, sy = c["center"][1], c["size"][1]
    return cy - sy / 2.0, cy + sy / 2.0


def chest_band_blocked(colliders):
    lo, hi = CHEST_HEIGHT - BULLET_RADIUS, CHEST_HEIGHT + BULLET_RADIUS
    for c in colliders:
        b, t = collider_box_range(c)
        if b <= hi and t >= lo:
            return True
    return False


def nav_info(spec_colliders, blocks_movement):
    foot, top = [], 0.0
    for c in spec_colliders:
        foot.append({"center": [round(c["center"][0], 4), round(c["center"][2], 4)],
                     "size": [round(c["size"][0], 4), round(c["size"][2], 4)]})
        top = max(top, collider_box_range(c)[1])
    return {"blocksMovement": bool(blocks_movement and spec_colliders), "height": round(top, 4), "footprint": foot}


def spec_meta(spec):
    """The part of the spec stored inside the .blend (custom property) so manually edited sources can be re-exported."""
    parts = [{"name": p["name"], "pivot": [round(v, 4) for v in p["pivot"]], "materials": list(p["mesh"].roles),
              "tris": geo.tri_count(p["mesh"])} for p in spec.parts]
    atts = [{"name": a["name"], "pos": [round(v, 4) for v in a["pos"]]} for a in spec.attachments]
    return {"name": spec.name, "category": spec.category, "params": spec.params, "seed": spec.seed,
            "colliders": spec.colliders, "nominal": spec.nominal, "tol": spec.tol, "budget": list(spec.budget),
            "blocksMovement": spec.blocks_movement, "tags": spec.tags, "notes": spec.notes,
            "parts": parts, "attachments": atts}


def make_sidecar(paths, cfg, kit, meta, tris, lo, hi, roles, geometry, blender_version, blend_hash, warnings):
    size, center = geo.size_center(lo, hi)
    cat, name = meta["category"], meta["name"]
    colliders = meta["colliders"]
    parts = name.split("_", 1)
    return {
        "schema": SCHEMA,
        "id": (parts[0].lower() + "." + parts[1].lower()) if len(parts) == 2 else name.lower(),
        "name": name,
        "category": cat,
        "script": "SourceAssets/Blender/scripts/%s.py" % kit,
        "blend": paths.rel(paths.blend(cat, name)),
        "fbx": paths.rel(paths.fbx(cat, name)),
        "prefab": paths.prefab_rel(cfg, cat, name),
        "params": meta["params"],
        "seed": meta["seed"],
        "tris": tris,
        "size": [round(v, 4) for v in size],
        "boundsCenter": [round(v, 4) for v in center],
        "materials": list(roles),
        "parts": meta.get("parts", []),
        "attachments": meta.get("attachments", []),
        "colliders": colliders,
        "nav": nav_info(colliders, meta["blocksMovement"]),
        "chestBandBlocked": chest_band_blocked(colliders),
        "budget": list(meta["budget"]),
        "nominal": meta["nominal"],
        "tags": meta["tags"],
        "geometry": {k: geometry[k] for k in ("degenerateFaces", "looseVerts", "openEdges")},
        "license": cfg.get("license", "Original"),
        "blenderVersion": blender_version,
        "blendSha256": blend_hash,
        "warnings": warnings,
    }


# --------------------------------------------------------------------------- checks

def check_spec(spec, mesh_stats):
    errors, warnings, notes = [], [], []
    tris = geo.tri_count(spec.mesh)
    g = mesh_stats
    errors += g["errors"]
    warnings += g["warnings"]

    lo, hi = geo.bounds(spec.mesh, exclude_roles=(geo.MOSS,))
    size, _ = geo.size_center(lo, hi)
    if spec.ground_pivot and (lo[1] < -0.001 or lo[1] > 0.05):
        warnings.append("pivot: lowest point is at y=%.3f; props should sit on y=0 (pivot = base centre)" % lo[1])
    if spec.nominal:
        for k, axis in enumerate("XYZ"):
            nom = spec.nominal[k]
            if abs(size[k] - nom) > spec.tol * nom + 0.02:
                errors.append("size %s = %.3f m but nominal is %.3f m (tolerance %.0f%%): scale or orientation problem in the script"
                              % (axis, size[k], nom, spec.tol * 100))
    if tris > spec.budget[1]:
        warnings.append("triangles %d exceed the budget maximum %d (allowed as an artistic exception, review it)" % (tris, spec.budget[1]))
    elif tris < spec.budget[0]:
        notes.append("triangles %d are below the budget minimum %d (fine, just simple)" % (tris, spec.budget[0]))
    if spec.blocks_movement and not spec.colliders:
        errors.append("asset blocks movement but defines no colliders")
    for i, c in enumerate(spec.colliders):
        if c.get("type") != "box":
            errors.append("collider %d: unsupported type '%s' (only 'box' in this pipeline version)" % (i, c.get("type")))
            continue
        if min(c["size"]) <= 0:
            errors.append("collider %d has a non-positive size" % i)
        for k in range(3):
            if c["center"][k] - c["size"][k] / 2 < lo[k] - 0.08 or c["center"][k] + c["size"][k] / 2 > hi[k] + 0.08:
                warnings.append("collider %d extends more than 8 cm outside the visible mesh on axis %s" % (i, "XYZ"[k]))
                break
    role_limit = 10 if (spec.parts or "multi-role" in spec.tags) else 6
    if len(spec.mesh.roles) > role_limit:
        warnings.append("%d material roles in one asset (more than %d): consider merging roles" % (len(spec.mesh.roles), role_limit))
    seen = set()
    for p in spec.parts:
        n = p["name"]
        if n in seen:
            errors.append("duplicate part name '%s'" % n)
        seen.add(n)
        if not p["mesh"].faces:
            errors.append("part '%s' has no faces" % n)
        if len(p["mesh"].roles) > 8:
            warnings.append("part '%s' uses %d material slots (more than 8)" % (n, len(p["mesh"].roles)))
        plo, phi = geo.bounds(p["mesh"])
        if any(p["pivot"][k] < lo[k] - 0.3 or p["pivot"][k] > hi[k] + 0.3 for k in range(3)):
            warnings.append("part '%s' pivot %s is more than 30 cm outside the asset bounds" % (n, [round(v, 2) for v in p["pivot"]]))
    for a in spec.attachments:
        if not a["name"].startswith("ATT_"):
            errors.append("attachment '%s' must be named ATT_<Name>" % a["name"])
    return errors, warnings, notes, tris


# --------------------------------------------------------------------------- run

def parse_args(argv):
    p = argparse.ArgumentParser(prog="generation script")
    p.add_argument("--assets", default="", help="comma separated asset names (default: all)")
    p.add_argument("--force", action="store_true", help="allow overwriting a manually edited .blend (it is backed up first)")
    p.add_argument("--export-from-blend", action="store_true", help="re-export FBX from the existing (possibly hand-edited) .blend files")
    p.add_argument("--dry-run", action="store_true", help="build and validate in memory only, write nothing")
    p.add_argument("--list", action="store_true", help="list the assets this script can generate")
    p.add_argument("--skip-smoke-check", action="store_true")
    p.add_argument("--project-root", default="")
    return p.parse_args(argv)


def script_args():
    return sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]


def check_smoke_gate(ctx):
    f = ctx.paths.logs / "smoke_passed.json"
    data = load_json(f, None)
    if not data or not data.get("passed"):
        raise PipelineError("The pipeline smoke test has not passed yet. Run it first (Unity: Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test; or SourceAssets\\smoke_test.ps1 then 'Validate smoke test' in Unity). Expected file: %s" % f)
    if int(data.get("smokeSchema", 1)) < SMOKE_SCHEMA:
        raise PipelineError("The smoke test must be re-run: it was extended (version %d: multi-part pivots and attachment points). Run Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test." % SMOKE_SCHEMA)
    cur = ctx.adapter.info()["blenderVersion"]
    if data.get("blenderVersion") != cur:
        raise PipelineError("The smoke test passed with Blender %s but this is Blender %s. Re-run the smoke test." % (data.get("blenderVersion"), cur))


def _backup_blend(ctx, spec_cat, name, blend):
    d = ctx.paths.blend_backups(spec_cat)
    d.mkdir(parents=True, exist_ok=True)
    dst = d / ("%s_%s.blend" % (name, ctx.stamp))
    shutil.copyfile(blend, dst)
    return dst


def _promote(pairs):
    """Copies staged files over their destinations; on any failure restores what was replaced. pairs = [(src, dst)]"""
    saved = []
    try:
        for src, dst in pairs:
            dst.parent.mkdir(parents=True, exist_ok=True)
            prev = None
            if dst.exists():
                prev = dst.with_name(dst.name + ".prev")
                shutil.copyfile(dst, prev)
            saved.append((dst, prev))
            shutil.copyfile(src, dst)
    except Exception:
        for dst, prev in reversed(saved):
            try:
                if prev is not None and prev.exists():
                    shutil.copyfile(prev, dst)
                elif prev is None and dst.exists():
                    dst.unlink()
            except Exception:
                pass
        raise
    finally:
        for _, prev in saved:
            if prev is not None and prev.exists():
                try:
                    prev.unlink()
                except Exception:
                    pass


def process_generate(ctx, name, builder, catalog, protect):
    res = {"name": name, "status": "OK", "messages": [], "tris": 0, "size": [0, 0, 0]}
    msgs = res["messages"]
    spec = builder()
    geo.compact_roles(spec.mesh)
    for p in spec.parts:
        geo.compact_roles(p["mesh"])
    stats = geo.validate_mesh(spec.mesh)
    errors, warnings, notes, tris = check_spec(spec, stats)
    lo, hi = geo.bounds(spec.mesh)
    size, _ = geo.size_center(lo, hi)
    res["tris"], res["size"] = tris, [round(v, 3) for v in size]
    msgs += ["ERROR: " + e for e in errors] + ["WARN: " + w for w in warnings] + ["note: " + n for n in notes]
    if errors:
        res["status"] = "ERROR"
        ctx.log("%s: validation failed, nothing written (previous asset kept)" % name)
        return res

    paths, cfg = ctx.paths, ctx.cfg
    blend = paths.blend(spec.category, name)
    rec = catalog.get(spec.asset_id)
    backup_note = None
    if protect and blend.exists():
        current = sha256(blend)
        untouched = rec is not None and rec.get("blendSha256") == current
        if not untouched:
            if not ctx.args.force:
                res["status"] = "SKIPPED_MANUAL"
                msgs.append("SKIPPED: %s was edited by hand (or has no catalog record). Nothing overwritten. "
                            "Use --export-from-blend to export your edited file, or --force to regenerate (the edited file is backed up first)." % paths.rel(blend))
                ctx.log("%s: skipped, source edited manually" % name)
                return res
            if not ctx.args.dry_run:
                backup_note = paths.rel(_backup_blend(ctx, spec.category, name, blend))
                msgs.append("note: --force: edited source backed up to " + backup_note)

    if ctx.args.dry_run:
        res["status"] = "WARN" if warnings else "OK"
        msgs.append("note: dry run, nothing written")
        return res

    stage = paths.staging / ctx.stamp / name
    stage.mkdir(parents=True, exist_ok=True)
    s_blend, s_fbx, s_side = stage / (name + ".blend"), stage / (name + ".fbx"), stage / (name + ".asset.json")
    meta = spec_meta(spec)
    info = ctx.adapter.build_and_save(spec, meta, s_blend, s_fbx, cfg)
    for f in (s_blend, s_fbx):
        if not f.exists() or f.stat().st_size < 200:
            raise PipelineError("export produced no usable file: %s" % f)
    blend_hash = sha256(s_blend)
    sidecar = make_sidecar(paths, cfg, ctx.kit, meta, tris, lo, hi, spec.mesh.roles, stats,
                           info["blenderVersion"], blend_hash, warnings)
    write_json(s_side, sidecar)
    _promote([(s_blend, blend), (s_fbx, paths.fbx(spec.category, name)), (s_side, paths.sidecar(spec.category, name))])
    catalog[spec.asset_id] = dict(sidecar, generatedUtc=utc_now())
    catalog[spec.asset_id].pop("colliders", None)
    res["status"] = "WARN" if warnings else "OK"
    ctx.log("%s: OK  %d tris  %s m" % (name, tris, res["size"]))
    return res


def process_reexport(ctx, name, category, catalog):
    res = {"name": name, "status": "OK", "messages": [], "tris": 0, "size": [0, 0, 0]}
    paths, cfg = ctx.paths, ctx.cfg
    blend = paths.blend(category, name)
    if not blend.exists():
        res["status"] = "ERROR"
        res["messages"].append("ERROR: source not found: %s (generate it first)" % paths.rel(blend))
        return res
    if ctx.args.dry_run:
        res["messages"].append("note: dry run, nothing written")
        return res
    stage = paths.staging / ctx.stamp / name
    stage.mkdir(parents=True, exist_ok=True)
    s_fbx, s_side = stage / (name + ".fbx"), stage / (name + ".asset.json")
    info = ctx.adapter.reexport(blend, name, s_fbx, cfg)
    if not s_fbx.exists() or s_fbx.stat().st_size < 200:
        raise PipelineError("export produced no usable file: %s" % s_fbx)
    meta = info["meta"]
    lo, hi = info["bounds"]
    geom = {"degenerateFaces": 0, "looseVerts": 0, "openEdges": 0}
    warnings = []
    if info["tris"] > meta["budget"][1]:
        warnings.append("triangles %d exceed the budget maximum %d" % (info["tris"], meta["budget"][1]))
    blend_hash = sha256(blend)
    sidecar = make_sidecar(paths, cfg, ctx.kit, meta, info["tris"], lo, hi, info["roles"], geom,
                           info["blenderVersion"], blend_hash, warnings)
    sidecar["exportedFromEditedBlend"] = True
    write_json(s_side, sidecar)
    _promote([(s_fbx, paths.fbx(category, name)), (s_side, paths.sidecar(category, name))])
    catalog[sidecar["id"]] = dict(sidecar, generatedUtc=utc_now())
    catalog[sidecar["id"]].pop("colliders", None)
    res["tris"], res["size"] = info["tris"], sidecar["size"]
    res["status"] = "WARN" if warnings else "OK"
    res["messages"] += ["WARN: " + w for w in warnings] + ["note: exported from the current .blend (hand edits included); catalog now treats it as the source of truth"]
    ctx.log("%s: re-exported from .blend, %d tris" % (name, info["tris"]))
    return res


def run_kit(kit, builders, argv=None, adapter=None, root=None, catalog_enabled=True, protect=True, gate=True,
            extra_report=None):
    """builders: dict name -> callable returning AssetSpec (category taken from the spec; for re-export pass `categories`)."""
    args = parse_args(argv if argv is not None else script_args())
    paths = Paths(args.project_root or root or default_root())
    cfg = load_json(paths.config, {})
    if args.list:
        for n in builders:
            print(n)
        return 0
    ctx = Context(kit, paths, cfg, args, adapter)
    exit_code = 0
    results = []
    try:
        if adapter is None and not args.dry_run:
            raise PipelineError("no Blender adapter available (run inside Blender, or use --dry-run)")
        info = adapter.info() if adapter is not None else {"blenderVersion": "none", "python": sys.version.split()[0]}
        ctx.log("Infinity Forge asset pipeline  |  script %s  |  Blender %s  |  project %s" % (kit, info["blenderVersion"], paths.root))
        if gate and not args.skip_smoke_check and not args.dry_run:
            check_smoke_gate(ctx)
        wanted = [a.strip() for a in args.assets.split(",") if a.strip()]
        unknown = [a for a in wanted if a not in builders]
        if unknown:
            raise PipelineError("unknown asset(s): %s. Available: %s" % (", ".join(unknown), ", ".join(builders)))
        names = wanted or list(builders)
        catalog = load_json(paths.catalog, {"schema": SCHEMA, "assets": {}}) if catalog_enabled else {"assets": {}}
        assets = catalog.setdefault("assets", {})
        for name in names:
            try:
                if args.export_from_blend:
                    cat = builders[name].category if hasattr(builders[name], "category") else None
                    if cat is None:
                        cat = builders[name]().category
                    r = process_reexport(ctx, name, cat, assets)
                else:
                    r = process_generate(ctx, name, builders[name], assets, protect)
            except Exception as e:
                ctx.log(traceback.format_exc())
                r = {"name": name, "status": "ERROR", "messages": ["ERROR: %s: %s" % (type(e).__name__, e)], "tris": 0, "size": [0, 0, 0]}
            results.append(r)
            for m in r["messages"]:
                ctx.log("  %s: %s" % (name, m))
        if catalog_enabled and not args.dry_run and any(r["status"] in ("OK", "WARN") for r in results):
            catalog["schema"] = SCHEMA
            write_json(paths.catalog, catalog)
    except Exception as e:
        ctx.log(traceback.format_exc())
        results.append({"name": "(pipeline)", "status": "ERROR", "messages": ["ERROR: %s" % e], "tris": 0, "size": [0, 0, 0]})
    finally:
        statuses = [r["status"] for r in results]
        overall = "ERROR" if "ERROR" in statuses else ("WARN" if any(s in ("WARN", "SKIPPED_MANUAL") for s in statuses) else "OK")
        report = {"schema": SCHEMA, "script": kit, "status": overall, "startedUtc": utc_now(),
                  "blenderVersion": (adapter.info()["blenderVersion"] if adapter is not None else "none"),
                  "mode": "export-from-blend" if args.export_from_blend else ("dry-run" if args.dry_run else "generate"),
                  "log": paths.rel(ctx.log_path), "assets": results}
        if extra_report:
            report.update(extra_report)
        write_json(paths.logs / (kit + "_latest.json"), report)
        ctx.log("RESULT: %s  (%d asset(s): %s)" % (overall, len(results), ", ".join("%s=%s" % (r["name"], r["status"]) for r in results)))
        try:
            shutil.rmtree(paths.staging / ctx.stamp, ignore_errors=True)
        except Exception:
            pass
        ctx.close()
        exit_code = 1 if overall == "ERROR" else 0
    return exit_code
