"""
Environmental kit generator (V2.2C): 10 original Grasslands ruins/wood/rock assets.
Run through Unity (Tools > Infinity Forge > Assets > Pipeline > 3 Generate environmental kit) or:
  powershell -File SourceAssets\\generate.ps1 -Script env_kit [-Assets Env_Crate_1p2m,Env_Pillar] [-Force] [-ExportFromBlend]
Arguments after '--' (see lib/if_pipeline.parse_args): --assets --force --export-from-blend --dry-run --list
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_env


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("env_kit", kit_env.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
