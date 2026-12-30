"""Dimension enemy generator (Phase 11): 42 creature variants. Dry run: python3 scripts/chr_dims_kit.py --dry-run"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_chr_dims


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("chr_dims_kit", kit_chr_dims.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
