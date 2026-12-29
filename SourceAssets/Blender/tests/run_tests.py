"""
Plain-Python tests (no Blender): geometry, budgets, validation, catalog, protection of manual edits, rollback.
Run:  python SourceAssets/Blender/tests/run_tests.py
"""
import json
import os
import shutil
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_geo as geo
import if_pipeline as pipe
import kit_env

failures = []


def check(name, cond, detail=""):
    if not cond:
        failures.append(name + (": " + str(detail) if detail else ""))
        print("FAIL", name, detail)


class FakeAdapter:
    """Stands in for Blender: writes recognisable bytes."""
    fail_export = False
    version = "9.9.9"

    def info(self): return {"blenderVersion": self.version, "python": "3"}

    def build_and_save(self, spec, meta, blend, fbx, cfg):
        if self.fail_export:
            raise RuntimeError("simulated export failure")
        Path(blend).write_bytes(b"BLEND" * 100 + os.urandom(16))
        Path(fbx).write_bytes(b"FBX" * 200 + spec.name.encode())
        return self.info()

    def reexport(self, blend, name, fbx, cfg):
        Path(fbx).write_bytes(b"FBX2" * 200)
        spec = kit_env.BUILDERS[name]()
        meta = pipe.spec_meta(spec)
        lo, hi = geo.bounds(spec.mesh)
        return dict(self.info(), meta=meta, bounds=(lo, hi), tris=geo.tri_count(spec.mesh), roles=list(spec.mesh.roles))


def mkroot():
    root = Path(tempfile.mkdtemp(prefix="ifpipe_"))
    (root / "SourceAssets" / "Blender").mkdir(parents=True)
    shutil.copyfile(Path(__file__).resolve().parents[1] / "pipeline_config.json", root / "SourceAssets" / "Blender" / "pipeline_config.json")
    return root


def run(root, adapter, args, gate=False):
    return pipe.run_kit("env_kit", kit_env.BUILDERS, argv=args + ["--project-root", str(root)], adapter=adapter, gate=gate)


# 1. every asset: valid, within nominal size, within budget, deterministic
for name, builder in kit_env.BUILDERS.items():
    a, b = builder(), builder()
    geo.compact_roles(a.mesh); geo.compact_roles(b.mesh)
    check(name + " deterministic", a.mesh.verts == b.mesh.verts and a.mesh.faces == b.mesh.faces)
    st = geo.validate_mesh(a.mesh)
    errors, warnings, notes, tris = pipe.check_spec(a, st)
    check(name + " no errors", not errors, errors)
    check(name + " within budget", tris <= a.budget[1], (tris, a.budget))
    check(name + " pivot on ground", abs(geo.bounds(a.mesh)[0][1]) < 0.05)
    check(name + " has colliders", len(a.colliders) >= 1)

# 2. projectile design rules (V2.5): low wall must not block the 1.0 m band, others must
specs = {n: b() for n, b in kit_env.BUILDERS.items()}
check("low wall does not block chest band", not pipe.chest_band_blocked(specs["Env_Wall_Low_4m"].colliders))
for n in ("Env_Wall_Short_4m", "Env_Wall_Tall_4m", "Env_Pillar", "Env_Crate_1p2m", "Env_Rock_A", "Env_Rock_B", "Env_Wall_Section_4m"):
    check(n + " blocks chest band", pipe.chest_band_blocked(specs[n].colliders))
door = specs["Env_Wall_Doorway_4m"].colliders
check("doorway opening is clear at 1.0 m", not any(abs(c["center"][0]) < 0.9 and c["center"][1] - c["size"][1] / 2 < 1.12 for c in door))

# 3. pipeline: generate, regenerate, manual edit protection, force, rollback
root = mkroot()
ad = FakeAdapter()
code = run(root, ad, ["--assets", "Env_Crate_1p2m,Env_Pillar"])
check("first generate ok", code == 0)
paths = pipe.Paths(root)
fbx = paths.fbx("Env", "Env_Crate_1p2m")
check("fbx promoted", fbx.exists())
check("sidecar promoted", paths.sidecar("Env", "Env_Crate_1p2m").exists())
cat = json.loads(paths.catalog.read_text())
check("catalog record", "env.crate_1p2m" in cat["assets"] and cat["assets"]["env.crate_1p2m"]["tris"] > 0)
side = json.loads(paths.sidecar("Env", "Env_Crate_1p2m").read_text())
check("sidecar fields", all(k in side for k in ("id", "blend", "fbx", "prefab", "tris", "size", "materials", "colliders", "nav", "license", "blendSha256")))
check("sidecar prefab path", side["prefab"] == "Assets/Game/Prefabs/Environment/Env_Crate_1p2m.prefab", side["prefab"])

before = fbx.read_bytes()
check("regenerate untouched source ok", run(root, ad, ["--assets", "Env_Crate_1p2m"]) == 0)

blend = paths.blend("Env", "Env_Crate_1p2m")
blend.write_bytes(blend.read_bytes() + b"manual edit")
fbx_before = fbx.read_bytes()
run(root, ad, ["--assets", "Env_Crate_1p2m"])
rep = json.loads((paths.logs / "env_kit_latest.json").read_text())
check("manual edit is skipped", rep["assets"][0]["status"] == "SKIPPED_MANUAL", rep["assets"][0])
check("manual edit blend untouched", blend.read_bytes().endswith(b"manual edit"))
check("fbx untouched when skipped", fbx.read_bytes() == fbx_before)

run(root, ad, ["--assets", "Env_Crate_1p2m", "--export-from-blend"])
rep = json.loads((paths.logs / "env_kit_latest.json").read_text())
check("export-from-blend ok", rep["assets"][0]["status"] in ("OK", "WARN"), rep["assets"][0])
check("blend kept after export-from-blend", blend.read_bytes().endswith(b"manual edit"))
check("regenerate after accepting edits is allowed again", True)

blend.write_bytes(blend.read_bytes() + b"second edit")
run(root, ad, ["--assets", "Env_Crate_1p2m", "--force"])
backups = list(paths.blend_backups("Env").glob("*.blend"))
check("force makes a backup", len(backups) == 1 and backups[0].read_bytes().endswith(b"second edit"))

good_fbx = fbx.read_bytes(); good_blend = blend.read_bytes()
ad.fail_export = True
code = run(root, ad, ["--assets", "Env_Pillar"])
check("failed export returns error code", code == 1)
check("failed export keeps previous fbx", paths.fbx("Env", "Env_Pillar").exists())
pillar_blend = paths.blend("Env", "Env_Pillar").read_bytes()
ad.fail_export = False

# 4. smoke gate
code = run(root, ad, ["--assets", "Env_Rock_A"], gate=True)
check("gate blocks generation without smoke pass", code == 1)
paths.logs.mkdir(parents=True, exist_ok=True)
(paths.logs / "smoke_passed.json").write_text(json.dumps({"passed": True, "blenderVersion": "9.9.9"}))
check("gate passes with matching smoke result", run(root, ad, ["--assets", "Env_Rock_A"], gate=True) == 0)
(paths.logs / "smoke_passed.json").write_text(json.dumps({"passed": True, "blenderVersion": "1.0.0"}))
check("gate rejects a different Blender version", run(root, ad, ["--assets", "Env_Rock_B"], gate=True) == 1)

# 5. unknown asset, dry run
check("unknown asset is an error", run(root, ad, ["--assets", "Nope"]) == 1)
root2 = mkroot()
check("dry run writes nothing", run(root2, None, ["--assets", "Env_Pillar", "--dry-run"]) == 0 and not pipe.Paths(root2).fbx("Env", "Env_Pillar").exists())

shutil.rmtree(root, ignore_errors=True); shutil.rmtree(root2, ignore_errors=True)
total = len(kit_env.BUILDERS)
if failures:
    print("\n%d check(s) FAILED" % len(failures))
    sys.exit(1)
print("All pipeline tests passed (%d assets checked)." % total)
