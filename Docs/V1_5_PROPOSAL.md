# V1.5 - Visual Style Guide (DELIVERED 2026-12-28 as STYLE_GUIDE.md; this file is the historical proposal)

Goal: consolidate every approved visual decision into one authoritative `Docs/STYLE_GUIDE.md` so later phases (UI stage, Blender pipeline, environments, camera adoption) can follow it without re-reading the history.

## Contents of STYLE_GUIDE.md
1. Visual philosophy and pillars (readability first, stylized low-poly, performance).
2. Rendering style: Stylized shader parameters, profile values for the chosen look (profile status: Faceted Natural preliminarily approved), outline rules incl. reserved gold selected-target outline, bloom/vignette limits, visual intensity/accessibility settings.
3. Camera: C1 Tactical default, zoom, ground ring, optional features (from CAMERA_DIRECTION.md).
4. Colour: palette P2 tokens with contrast values, dimension palette boards (marked preliminary), rarity colours, damage/status colours.
5. Typography: Barlow Condensed / Barlow roles and size rules.
6. Iconography: Duotone style, grid, stroke, naming, SVG export.
7. UI direction: components, spacing, frames, tooltips, comparison markers; QoL patterns from the UI boards.
8. Characters, enemies, weapons, loot, effects, damage numbers: silhouette/readability rules, budgets from the lab.
9. Environments: Grassland/Facility direction, dimension identity table.
10. Performance budgets with *measured* values only where measurements exist; everything else listed as unverified targets.
11. Status table: every decision marked Approved / Preliminary / Open / Unverified.

## Housekeeping included
- Unselected fonts: already deleted in the V1.4 closeout (approved 2026-12-28).
- Reconcile ASSET_LICENSES.md, VISUAL_DIRECTION.md and STYLE_LAB.md with the guide (guide becomes the single source; others link to it).
- Update VISUAL_TESTS_OUTSTANDING.md so it maps 1:1 to the guide's Unverified items.

## Not included
Production camera/aiming changes, Settings page, applying P2/Barlow to production UI, new environments, Blender pipeline, audio, Phase 7.

## Deliverables
STYLE_GUIDE.md, cleaned fonts + licences, updated docs, short final report, git commands. Docs and file cleanup only (no new code unless you want a small in-lab "style reference" scene, which I would propose separately).

## Questions for you
1. Delete the unselected fonts (needs delete permission) or move them to `_to_delete/`?
2. Should the guide mark Faceted Natural as Open, or do you want to decide after more comparisons first?
3. Do you want the closeout items below done before V1.5, or after?
