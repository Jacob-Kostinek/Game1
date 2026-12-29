"""
Weapon kit generator (V4/V5): Wpn_Pistol, Wpn_SMG, Wpn_AssaultRifle (parts + attachment points).
Run through Unity (Tools > Infinity Forge > Assets > Pipeline > 3e Generate weapons) or:
  powershell -File SourceAssets\\generate.ps1 -Script wpn_kit [-Assets Wpn_Pistol] [-Force] [-ExportFromBlend]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_wpn


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("wpn_kit", kit_wpn.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
