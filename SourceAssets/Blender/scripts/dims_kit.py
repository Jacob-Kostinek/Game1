"""
Phase 11 dimension environment kits (7 dimensions x 46 pieces = 322 assets). Menu: 3g Generate dimension kits
Run through Unity (Tools > Infinity Forge > Assets > Pipeline) or:
  powershell -File SourceAssets\\generate.ps1 -Script dims_kit [-Assets Env_Inferno_Tree_A,Env_Inferno_Rock_D] [-Force] [-ExportFromBlend]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_dims


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("dims_kit", kit_dims.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
