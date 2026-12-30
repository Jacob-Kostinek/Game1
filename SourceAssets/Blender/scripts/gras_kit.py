"""
Grasslands kit (V6-V8): 46 trees, bushes, grass, flowers, rocks, logs, ruins, landmarks, boundaries and ground pieces. Menu: 3f Generate Grasslands kit
Run through Unity (Tools > Infinity Forge > Assets > Pipeline) or:
  powershell -File SourceAssets\\generate.ps1 -Script gras_kit [-Assets Name1,Name2] [-Force] [-ExportFromBlend]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_gras


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("gras_kit", kit_gras.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
