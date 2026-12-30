"""Item model generator (Phase 11): ores, material forms, boss trophies, pet shapes, accessories, mining and manufacturing equipment.
Dry run: python3 scripts/items_kit.py --dry-run"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "lib"))
import if_pipeline as pipe
import kit_items


def main():
    argv = pipe.script_args()
    adapter = None
    if "--dry-run" not in argv and "--list" not in argv:
        import if_bpy as adapter
    return pipe.run_kit("items_kit", kit_items.BUILDERS, argv=argv, adapter=adapter)


if __name__ == "__main__":
    sys.exit(main())
