"""
Facility, robot and target kit (V6-V8): Fac_*, Rbt_TrainingBot, Tgt_*. Menu: 3g Generate facility, robots and targets
Run through Unity (Tools > Infinity Forge > Assets > Pipeline) or:
  powershell -File SourceAssets\\generate.ps1 -Script fac_kit [-Assets Name1,Name2] [-Force] [-ExportFromBlend]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_fac


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("fac_kit", kit_fac.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
