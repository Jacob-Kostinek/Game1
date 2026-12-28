# Visual milestone - outstanding tests (kept separate from decisions)

Nothing below is marked verified. Status as of 2026-12-27 (end of V1.3 review).

## Reviewed by the director (qualitative)
- V1.3 UI boards, icon styles, font pairings and the nine palette boards: reviewed visually, direction approved (see VISUAL_DIRECTION.md). No measurements were taken.

## Still outstanding
### Layout tests (UI boards, `StyleLabUI.unity`)
- [ ] P2 + Barlow Condensed/Barlow + Duotone at 1920x1080 and 1280x720: Components, Cards, Inventory, Shooting Range pages (overlap, clipping, scrolling, pinned summary).
- [ ] Narrow frames (S key: 1280 / 800) for Inventory and Shooting Range.
- [ ] Hundreds of items: Inventory (120 mock weapons) and Range (80 robots + 60 weapons) scroll comfortably.
- [ ] Digit alignment / small-text legibility on the Fonts page.
- [ ] Hover, selected, disabled states and the real hover tooltip.

### Visual comparisons
- [ ] Plain (0) vs Faceted Clean (1) vs Faceted Natural (4) in Grassland and Facility, preset Heavy, same lighting; rarity-row and inspect cameras. Faceted Natural verdict is OPEN.
- [ ] Combat readability after the tracer/bloom toning-down (Heavy and Extreme, both environments).
- [ ] Palette boards: both camera angles for all nine boards (character and loot-rarity readability).

### Performance (no numbers exist)
- [ ] V1.2 plan in PERFORMANCE_BASELINE.md (Grassland/Facility Heavy x styles A/B/C; Facility Extreme style B; Stress style A; optional 1280x720).
- [ ] Faceted Natural vs Plain vs Faceted Clean, Grassland and Facility, Heavy: 30 s baselines.
- [ ] Palette boards Inferno, Cyberworld, Automation Facility (point lights + bloom): overlay screenshot; Cyberworld 30 s baseline.
- [ ] UI boards Inventory/Range overlay at 1920x1080 and 1280x720 (page rebuild hitch on palette switch is not representative).

### Functional (V1.2)
- [ ] Formal confirmation of the V1.2 functional test list (presets, environment switch, camera modes, capture, baseline recorder).


## V1.4 Camera Lab (nothing run yet; nothing verified)
### Functional
- [ ] Camera Lab scene builds and plays; all keys/panel controls respond; split view, aspect override, reports (F11/F12), capture in single view.
- [ ] Reset-to-preset restores the original values; each feature (damping, look-ahead, dynamic zoom, shake, yaw) can be disabled independently.
### Visual / readability (each preset C0-C6, Grassland and Facility, loads Light/Normal/Heavy/Extreme/Stress where practical)
- [ ] Player, enemy, projectile and loot visibility; environmental obstruction; clutter; off-screen indicator grouping with hundreds of enemies; ground ring; prop fade stand-in.
- [ ] Dynamic zoom does not constantly zoom in high-density combat; shake comfort at fire-rate x10 / shake power x10.
### Aim accuracy (F11 reports)
- [ ] Feet/Chest/Head/Collider x aimed/flat bullets, per preset; moving + shooting; zoomed; damping on; look-ahead on; shake in aim ray; moving enemies; different enemy heights (aim-test layout); cursor at screen edges.
- [ ] Optional assist experiment feel (off by default).
### Resolutions / aspects (single camera)
- [ ] 1280x720, 1920x1080, 2560x1440; 16:10; 21:9 (F10).
### Performance (no numbers exist)
- [ ] Single-camera 30 s baselines (Shift+Home) for the two preferred presets and C3 Wide scouting in Facility Extreme (wider view = more enemies/shadows/effects on screen); record enemies-in-view alongside frame times; note 21:9 and 2560x1440 impact. Split view is not for performance.
