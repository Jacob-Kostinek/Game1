"""
Pipeline smoke test (V2.2A). Run BEFORE generating real assets.
Builds one tiny asymmetric marker asset (1 m cube + 'nose' toward +Z + 'ear' toward +X), saves a .blend, exports an FBX,
writes a sidecar, and records Blender environment checks. Unity then verifies scale, orientation and import settings.
  Unity: Tools > Infinity Forge > Assets > Pipeline > 1 Run smoke test
  or:    powershell -File SourceAssets\\smoke_test.ps1   then  Unity: ... > 2 Validate smoke test result
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_geo as geo
import if_pipeline as pipe
from if_geo import MeshData, box
from if_pipeline import AssetSpec

NAME = "Smoke_Marker"
PARTS_NAME = "Smoke_Parts"


def build():
    m = MeshData()
    box(m, -0.5, 0.0, -0.5, 0.5, 1.0, 0.5, geo.STONE)              # 1 m cube, pivot at base centre
    box(m, -0.15, 0.3, 0.5, 0.15, 0.6, 0.9, geo.WOOD)              # nose toward +Z (forward)
    box(m, 0.5, 0.6, -0.15, 0.75, 0.9, 0.15, geo.METAL)             # ear toward +X (right)
    col = {"type": "box", "center": [0.125, 0.5, 0.2], "size": [1.25, 1.0, 1.4]}
    return AssetSpec(NAME, "_Smoke", m, [col], params={"purpose": "pipeline smoke test"}, nominal=None,
                     budget=(1, 100), tags=["smoke"])


def build_parts():
    """Multi-part asset (V2.3 smoke check): three parts with pivots away from the origin, one with two materials, plus an attachment point.
    Unity verifies the child objects sit at the pivots, each part has the right submesh count, and the union bounds/volume are right."""
    base = MeshData(); box(base, -0.5, 0.0, -0.5, 0.5, 1.0, 0.5, geo.STONE)
    arm = MeshData(); box(arm, 0.5, 0.55, -0.1, 1.1, 0.85, 0.1, geo.WOOD)
    head = MeshData(); box(head, -0.25, 1.0, -0.25, 0.25, 1.4, 0.25, geo.METAL); box(head, -0.08, 1.1, 0.25, 0.08, 1.25, 0.45, geo.WOOD)
    parts = [{"name": "Base", "mesh": base, "pivot": (0.0, 0.0, 0.0)},
             {"name": "Arm", "mesh": arm, "pivot": (0.5, 0.8, 0.0)},
             {"name": "Head", "mesh": head, "pivot": (0.0, 1.0, 0.0)}]
    return AssetSpec(PARTS_NAME, "_Smoke", None, [], params={"purpose": "pipeline smoke test (parts, pivots, attachments)"}, nominal=None,
                     budget=(1, 200), blocks_movement=False, tags=["smoke"], parts=parts,
                     attachments=[{"name": "ATT_Test", "pos": (0.0, 1.4, 0.5)}])


def main():
    argv = pipe.script_args()
    try:
        import if_bpy as adapter
    except ImportError as e:
        adapter = None
        import_error = e
    if adapter is None and "--dry-run" not in argv:
        print("This script must run inside Blender (use smoke_test.ps1 or the Unity menu), or pass --dry-run. (%s)" % import_error)
        return 2
    paths = pipe.Paths(pipe.default_root())
    extra = {}
    if adapter is not None:
        checks = adapter.environment_checks(paths)
        extra["environment"] = checks
        failed = [c for c in checks if not c["ok"]]
        for c in checks:
            print("[smoke] %-28s %s  %s" % (c["name"], "OK  " if c["ok"] else "FAIL", c["detail"]))
        pipe.write_json(paths.logs / "smoke_blender.json", {"blenderVersion": adapter.info()["blenderVersion"], "checks": checks,
                                                             "ok": not failed})
        if failed:
            print("[smoke] Blender environment checks failed; not exporting.")
            return 1
    code = pipe.run_kit("smoke_test", {NAME: build, PARTS_NAME: build_parts}, argv=argv, adapter=adapter, catalog_enabled=False, protect=False,
                        gate=False, extra_report=extra)
    return code


if __name__ == "__main__":
    sys.exit(main())
