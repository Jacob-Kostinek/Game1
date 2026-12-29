"""
Character kit generator (V2.3): Chr_Player and Chr_Swarmer (multi-part, pivoted, with attachment points).
Run through Unity (Tools > Infinity Forge > Assets > Pipeline > 3d Generate characters) or:
  powershell -File SourceAssets\\generate.ps1 -Script chr_kit [-Assets Chr_Swarmer] [-Force] [-ExportFromBlend]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_chr


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("chr_kit", kit_chr.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
