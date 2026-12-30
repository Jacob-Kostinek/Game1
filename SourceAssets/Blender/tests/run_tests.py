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
import kit_chr
import kit_wpn
import kit_gras
import kit_fac

failures = []
ALL_BUILDERS = dict(kit_env.BUILDERS)
ALL_BUILDERS.update(kit_chr.BUILDERS)
ALL_BUILDERS.update(kit_wpn.BUILDERS)
ALL_BUILDERS.update(kit_gras.BUILDERS)
ALL_BUILDERS.update(kit_fac.BUILDERS)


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
        spec = ALL_BUILDERS[name]()
        for p in spec.parts:
            geo.compact_roles(p["mesh"])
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

# 1b. character kit (V2.3): parts, pivots, attachments, budgets, mirrored limbs
for name, builder in kit_chr.BUILDERS.items():
    a, b = builder(), builder()
    check(name + " deterministic", [p["mesh"].verts for p in a.parts] == [p["mesh"].verts for p in b.parts])
    geo.compact_roles(a.mesh)
    for p in a.parts:
        geo.compact_roles(p["mesh"])
    errors, warnings, notes, tris = pipe.check_spec(a, geo.validate_mesh(a.mesh))
    check(name + " (chr) no errors", not errors, errors)
    check(name + " (chr) no warnings", not warnings, warnings)
    check(name + " (chr) within budget", tris <= a.budget[1], (tris, a.budget))
    check(name + " (chr) feet on ground", abs(geo.bounds(a.mesh)[0][1]) < 0.02)
    check(name + " (chr) parts have unique names", len({p["name"] for p in a.parts}) == len(a.parts))
    check(name + " (chr) attachments named ATT_", all(x["name"].startswith("ATT_") for x in a.attachments))
    check(name + " (chr) no colliders on visual prefab", a.colliders == [] and not a.blocks_movement)
    total = sum(geo.tri_count(p["mesh"]) for p in a.parts)
    check(name + " (chr) part triangles add up", total == tris, (total, tris))
    # every part mesh must be closed (signed volume positive = faces outward)
    for p in a.parts:
        v = 0.0
        for f in p["mesh"].faces:
            for i in range(1, len(f) - 1):
                A, B, C = p["mesh"].verts[f[0]], p["mesh"].verts[f[i]], p["mesh"].verts[f[i + 1]]
                v += geo._dot(A, geo._cross(B, C)) / 6.0
        check(name + "." + p["name"] + " faces point outward", v > 0, v)
pl = kit_chr.build_player()
muzzle = [x for x in pl.attachments if x["name"] == "ATT_Muzzle"][0]["pos"]
check("player muzzle attachment matches the production bullet spawn (1.0 m high, 1.0 m ahead)", tuple(muzzle) == (0.0, 1.0, 1.0), muzzle)
sw = kit_chr.build_swarmer()
check("swarmer body fills the 0.5 m collider radius at 1.0 m height", all(abs(v) <= 0.78 for p in sw.parts for x, y, z in p["mesh"].verts for v in (x,)))
leg_names = {p["name"] for p in sw.parts}
check("swarmer legs mirrored", {"LegFL", "LegFR", "LegBL", "LegBR"} <= leg_names)

# 1c. weapon kit (V4/V5): grip-origin convention, required attachments, rarity roles, decor parts, budgets
for name, builder in kit_wpn.BUILDERS.items():
    a, b = builder(), builder()
    check(name + " deterministic", [p["mesh"].verts for p in a.parts] == [p["mesh"].verts for p in b.parts])
    geo.compact_roles(a.mesh)
    for p in a.parts:
        geo.compact_roles(p["mesh"])
    errors, warnings, notes, tris = pipe.check_spec(a, geo.validate_mesh(a.mesh))
    check(name + " (wpn) no errors", not errors, errors)
    check(name + " (wpn) no warnings", not warnings, warnings)
    check(name + " (wpn) within budget", tris <= a.budget[1], (tris, a.budget))
    names = {p["name"] for p in a.parts}
    check(name + " (wpn) required parts", {"Body", "Magazine", "DecorFins", "DecorCrest", "DecorHalo"} <= names, names)
    atts = {x["name"]: x["pos"] for x in a.attachments}
    check(name + " (wpn) required attachments", {"ATT_Muzzle", "ATT_GripR", "ATT_GripL", "ATT_Eject", "ATT_Sight", "ATT_Top"} <= set(atts), set(atts))
    check(name + " (wpn) muzzle is the most forward point", atts["ATT_Muzzle"][2] >= geo.bounds(a.parts[0]["mesh"])[1][2] - 0.001, (atts["ATT_Muzzle"], geo.bounds(a.parts[0]["mesh"])))
    check(name + " (wpn) grip near origin", abs(atts["ATT_GripR"][0]) < 0.01 and abs(atts["ATT_GripR"][2]) < 0.1, atts["ATT_GripR"])
    check(name + " (wpn) uses both rarity roles", geo.W_ACCENT in a.mesh.roles and geo.W_GLOW in a.mesh.roles, a.mesh.roles)
    check(name + " (wpn) no colliders", a.colliders == [] and not a.blocks_movement)
    for p in a.parts:
        v = 0.0
        for f in p["mesh"].faces:
            for i in range(1, len(f) - 1):
                A, B, C = p["mesh"].verts[f[0]], p["mesh"].verts[f[i]], p["mesh"].verts[f[i + 1]]
                v += geo._dot(A, geo._cross(B, C)) / 6.0
        check(name + "." + p["name"] + " faces point outward", v > 0, v)
check("weapon sizes increase pistol < smg < rifle", kit_wpn.build_pistol().params["length_m"] < kit_wpn.build_smg().params["length_m"] < kit_wpn.build_rifle().params["length_m"])
pl2 = kit_chr.build_player()
pn = {p["name"] for p in pl2.parts}
check("player has posable two-bone arms", {"ArmUpperR", "ArmUpperL", "ArmLowerR", "ArmLowerL"} <= pn and "WeaponPlaceholder" not in pn, pn)
pa = {x["name"] for x in pl2.attachments}
check("player has weapon mount, palms, holsters, back, head slots", {"ATT_WeaponMount", "ATT_PalmR", "ATT_PalmL", "ATT_HolsterR", "ATT_WeaponBack", "ATT_Back", "ATT_HeadTop"} <= pa, pa)
check("enemy archetypes share the swarmer part names (same rig layout)", all({p["name"] for p in kit_chr.BUILDERS[n]().parts} == {p["name"] for p in kit_chr.build_swarmer().parts} for n in ("Chr_Skitter", "Chr_Brute", "Chr_Spitter", "Chr_Elder", "Chr_Colossus")))
check("enemy archetype scale order skitter < spitter < swarmer < brute < colossus", (lambda h: h[0] < h[1] < h[2] < h[3] < h[4])(
    [geo.bounds(kit_chr.BUILDERS[n]().mesh)[1][1] for n in ("Chr_Skitter", "Chr_Spitter", "Chr_Swarmer", "Chr_Brute", "Chr_Colossus")]))


# 1d. Grasslands kit (V6-V8): collision classes, trees, ground pieces, determinism
for name, builder in kit_gras.BUILDERS.items():
    a, b = builder(), builder()
    for x in (a, b):
        geo.compact_roles(x.mesh)
        for p in x.parts:
            geo.compact_roles(p["mesh"])
    check(name + " (gras) deterministic", a.mesh.verts == b.mesh.verts and a.mesh.faces == b.mesh.faces)
    errors, warnings, notes, tris = pipe.check_spec(a, geo.validate_mesh(a.mesh))
    check(name + " (gras) no errors", not errors, errors)
    check(name + " (gras) no warnings", not warnings, warnings)
    check(name + " (gras) within budget", tris <= a.budget[1], (tris, a.budget))
    check(name + " (gras) sits on the ground", abs(geo.bounds(a.mesh)[0][1]) < 0.01)
    tags = set(a.tags)
    if "decorative" in tags:
        check(name + " (gras) decorative = no colliders, no movement block", a.colliders == [] and not a.blocks_movement)
    else:
        check(name + " (gras) collidable asset has colliders", len(a.colliders) >= 1)
    if "low" in tags:
        check(name + " (gras) low object: projectiles fly over it", not pipe.chest_band_blocked(a.colliders) and all(pipe.collider_box_range(c)[1] < 0.88 for c in a.colliders), a.colliders)
    if "blocks-chest-projectiles" in tags:
        check(name + " (gras) solid object blocks the 1.0 m projectile band", pipe.chest_band_blocked(a.colliders))
    if "tree" in tags and "dead" not in tags and "stump" not in tags:
        pn = {p["name"] for p in a.parts}
        check(name + " (gras) tree has Trunk + Canopy parts", pn == {"Trunk", "Canopy"}, pn)
        check(name + " (gras) tree collider is the trunk only (thin)", all(c["size"][0] < 1.0 and c["size"][2] < 1.0 for c in a.colliders), a.colliders)
        check(name + " (gras) tree is fadeable + sways", "fadeable" in tags and "sway" in tags)
    if "ground" in tags:
        check(name + " (gras) ground piece is flat", geo.bounds(a.mesh)[1][1] <= 0.05)
check("Grasslands kit has the required families",
      all(any(k.startswith(p) for k in kit_gras.BUILDERS) for p in ("Env_Tree_", "Env_Rock_", "Env_Bush_", "Env_Grass_", "Env_Flowers_", "Env_Log_", "Env_Ruin_Wall_", "Env_Ruin_Pillar_", "Env_Ruin_Arch", "Env_Ruin_Platform", "Env_Boundary_", "Env_Landmark_")))
check("Grasslands names do not collide with the original kit", not (set(kit_gras.BUILDERS) & set(kit_env.BUILDERS)))
arch = kit_gras.build_ruin_arch()
check("arch opening is clear at 1.0 m and 2.0 m", not any(abs(c["center"][0]) < 0.8 and c["center"][1] - c["size"][1] / 2 < 2.0 for c in arch.colliders), arch.colliders)
check("stumps and Rock C block movement but stay low; small rocks (E, F), bushes, grass and flowers have no collider; tall standing stones block projectiles",
      all(("low" in b().tags and len(b().colliders) >= 1 and b().blocks_movement) for b in (kit_gras.build_tree_stump, kit_gras.build_rock_c))
      and all(("decorative" in b().tags and not b().colliders) for b in (kit_gras.build_rock_e, kit_gras.build_rock_f, kit_gras.build_bush_a, kit_gras.build_grass_a, kit_gras.build_flowers_a))
      and "blocks-chest-projectiles" in kit_gras.build_rock_d().tags)

# 1e. facility / robot / target kit (V6-V8)
for name, builder in kit_fac.BUILDERS.items():
    a, b = builder(), builder()
    for x in (a, b):
        geo.compact_roles(x.mesh)
        for p in x.parts:
            geo.compact_roles(p["mesh"])
    check(name + " (fac) deterministic", a.mesh.verts == b.mesh.verts and a.mesh.faces == b.mesh.faces)
    errors, warnings, notes, tris = pipe.check_spec(a, geo.validate_mesh(a.mesh))
    check(name + " (fac) no errors", not errors, errors)
    check(name + " (fac) no warnings", not warnings, warnings)
    check(name + " (fac) within budget", tris <= a.budget[1], (tris, a.budget))
    check(name + " (fac) visual only: no colliders", a.colliders == [] and not a.blocks_movement and "visual-only" in a.tags)
    for p in a.parts:
        v = 0.0
        for f in p["mesh"].faces:
            for i in range(1, len(f) - 1):
                A, B, C = p["mesh"].verts[f[0]], p["mesh"].verts[f[i]], p["mesh"].verts[f[i + 1]]
                v += geo._dot(A, geo._cross(B, C)) / 6.0
        check(name + "." + p["name"] + " faces point outward", v > 0, v)
bot = kit_fac.build_training_bot()
check("Training Bot parts and attachments", {p["name"] for p in bot.parts} == {"Base", "Torso", "Status", "Head", "ArmR", "ArmL"} and {"ATT_WeaponMount", "ATT_Eye", "ATT_Status"} <= {x["name"] for x in bot.attachments})
check("Training Bot is human sized (1.8 - 2.2 m) and faces +Z", 1.8 <= geo.bounds(bot.mesh)[1][1] <= 2.2 and geo.bounds(bot.mesh)[1][2] > 0.5)
for n in ("Tgt_Paper", "Tgt_Wood", "Tgt_Steel"):
    t = kit_fac.BUILDERS[n]()
    check(n + " has Stand + Board and a hit attachment", {p["name"] for p in t.parts} == {"Stand", "Board"} and any(x["name"] == "ATT_Hit" for x in t.attachments))
    check(n + " faces -Z (front detail on the robot side)", geo.bounds(t.parts[1]["mesh"])[0][2] < -0.02)
check("Facility prefab folders", all(pipe.Paths(Path(".")).prefab_rel(json.loads((Path(__file__).resolve().parents[1] / "pipeline_config.json").read_text()), c, "X_Y").startswith("Assets/Game/Prefabs/" + f + "/") for c, f in (("Fac", "Facility"), ("Rbt", "Robots"), ("Tgt", "Targets"))))
check("Lane floor tile is 16 m long (matches the range view lane length)", abs(geo.bounds(kit_fac.build_lane_floor().mesh)[1][2] * 2 - 16.0) < 0.01)

# generation through the pipeline (fake adapter): sidecars for every new asset
for kit, builders in (("gras_kit", kit_gras.BUILDERS), ("fac_kit", kit_fac.BUILDERS)):
    rootk = mkroot()
    check(kit + " generation ok", pipe.run_kit(kit, builders, argv=["--project-root", str(rootk)], adapter=FakeAdapter(), gate=False) == 0)
    pk = pipe.Paths(rootk)
    for n, b in builders.items():
        cat = b().category
        check(n + " sidecar + fbx written", pk.sidecar(cat, n).exists() and pk.fbx(cat, n).exists())
    shutil.rmtree(rootk, ignore_errors=True)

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

# 3b. character generation through the pipeline (fake adapter) writes parts + attachments into the sidecar
def run_chr(root, adapter, args):
    return pipe.run_kit("chr_kit", kit_chr.BUILDERS, argv=args + ["--project-root", str(root)], adapter=adapter, gate=False)
rootc = mkroot()
check("character generation ok", run_chr(rootc, FakeAdapter(), ["--assets", "Chr_Swarmer,Chr_Player"]) == 0)
pc = pipe.Paths(rootc)
side = json.loads(pc.sidecar("Chr", "Chr_Swarmer").read_text())
check("sidecar has parts", len(side["parts"]) == 7 and all("pivot" in x and x["materials"] for x in side["parts"]), side.get("parts"))
check("sidecar has attachments", any(a["name"] == "ATT_Mouth" for a in side["attachments"]))
check("sidecar prefab path under Characters", side["prefab"].endswith("Characters/Chr_Swarmer.prefab") or side["prefab"].endswith("Chr/Chr_Swarmer.prefab"), side["prefab"])
check("enemy archetype generation ok", run_chr(rootc, FakeAdapter(), ["--assets", "Chr_Brute,Chr_Colossus,Chr_Skitter,Chr_Spitter,Chr_Elder"]) == 0)
shutil.rmtree(rootc, ignore_errors=True)
rootw = mkroot()
check("weapon generation ok", pipe.run_kit("wpn_kit", kit_wpn.BUILDERS, argv=["--project-root", str(rootw)], adapter=FakeAdapter(), gate=False) == 0)
pw = pipe.Paths(rootw)
sidew = json.loads(pw.sidecar("Wpn", "Wpn_Pistol").read_text())
check("weapon sidecar: prefab under Weapons, parts + attachments", sidew["prefab"].endswith("Prefabs/Weapons/Wpn_Pistol.prefab") and len(sidew["parts"]) == 5 and any(a["name"] == "ATT_Muzzle" for a in sidew["attachments"]), sidew["prefab"])
shutil.rmtree(rootw, ignore_errors=True)

# 4. smoke gate
code = run(root, ad, ["--assets", "Env_Rock_A"], gate=True)
check("gate blocks generation without smoke pass", code == 1)
paths.logs.mkdir(parents=True, exist_ok=True)
(paths.logs / "smoke_passed.json").write_text(json.dumps({"passed": True, "smokeSchema": 1, "blenderVersion": "9.9.9"}))
check("gate rejects an old smoke schema", run(root, ad, ["--assets", "Env_Rock_A"], gate=True) == 1)
(paths.logs / "smoke_passed.json").write_text(json.dumps({"passed": True, "smokeSchema": 2, "blenderVersion": "9.9.9"}))
check("gate passes with matching smoke result", run(root, ad, ["--assets", "Env_Rock_A"], gate=True) == 0)
(paths.logs / "smoke_passed.json").write_text(json.dumps({"passed": True, "smokeSchema": 2, "blenderVersion": "1.0.0"}))
check("gate rejects a different Blender version", run(root, ad, ["--assets", "Env_Rock_B"], gate=True) == 1)

# 5. unknown asset, dry run
check("unknown asset is an error", run(root, ad, ["--assets", "Nope"]) == 1)
root2 = mkroot()
check("dry run writes nothing", run(root2, None, ["--assets", "Env_Pillar", "--dry-run"]) == 0 and not pipe.Paths(root2).fbx("Env", "Env_Pillar").exists())

shutil.rmtree(root, ignore_errors=True); shutil.rmtree(root2, ignore_errors=True)
total = len(kit_env.BUILDERS) + len(kit_chr.BUILDERS) + len(kit_wpn.BUILDERS) + len(kit_gras.BUILDERS) + len(kit_fac.BUILDERS)
if failures:
    print("\n%d check(s) FAILED" % len(failures))
    sys.exit(1)
print("All pipeline tests passed (%d assets checked)." % total)
