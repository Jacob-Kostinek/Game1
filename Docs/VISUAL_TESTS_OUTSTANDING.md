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
- [ ] Plain (0) vs Faceted Clean (1) vs Faceted Natural (4) in Grassland and Facility, preset Heavy, same lighting; rarity-row and inspect cameras. Faceted Natural is preliminarily approved for natural environments (2026-12-28); these comparison screenshots are still not done.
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


## Chest aiming + projectile collision adoption conditions (recorded 2026-12-28; all UNVERIFIED, none run formally; originally written for Collider aiming, now apply to Chest aiming, the director's preferred default)
- [ ] C1 Tactical + Chest aim (collider mode no longer the candidate): moving and shooting; zoomed (0.75x/1.0x/1.5x); enemies of different sizes (Swarmer/Spitter/Brute); shooting into groups; enemies near screen edges; with and without damping/look-ahead/shake.
- [ ] Obstacles: the lab currently resolves shots against enemies only. Projectile-vs-environment collision is NOT implemented or tested in the lab.
- [ ] Accessibility: aim assist (optional, off by default) comfort and separation from automation; reticle appearance options; shake and dynamic-zoom comfort.
- [ ] Performance of C1 at 1080p/1440p/21:9 in Facility Extreme/Stress (single camera).


## V1.4 closeout tests (2026-12-28; none run, all UNVERIFIED)
- [ ] Lab compiles; CameraLab scene still builds and plays; Style Lab, UI Boards (font toggle now approved/default) and Palette Boards still work after the font deletion.
- [ ] Guided collider-aim test (M): all 12 steps, report `camera_guided_C1_*.md` reviewed.
- [ ] Obstacle behaviour: bullets stop at walls/props, enemies behind low/tall cover, enemies in lines, groups, moving+zooming; aimed vs flat bullets over the 1.0 m wall.
- [ ] Ground ring: default subtlety, opacity/size/colour in Grassland and Facility.
- [ ] Per-shot "hit other enemy" cases reviewed for real aim error vs overlapping cylinders.


## Director's qualitative feedback after V1.4 closeout (2026-12-28)
Manual testing of the Camera Lab closeout: everything appeared to work well; satisfied with the camera experience, functionality and appearance; Chest aiming preferred over Collider aiming. This is an impression only. **Not verified / not reviewed:** guided test reports, aim accuracy measurements, projectile-collision edge cases, performance baselines, resolution/aspect tests, ground ring subtlety measurements. These remain required technical validation when the systems are adopted into production. The guided test (M) remains available in the lab and uses Collider mode; Chest-mode checks are done with the free lab tools (G, T, F11).


## V2.5 tests (2026-12-28; none run, all UNVERIFIED)
- [ ] Projectile collision self-test passes (15 checks) in Play Mode.
- [ ] Obstacle collision in production: bullets stop at walls/props, enemies behind cover protected, shooting through openings, groups, while moving and zooming (needs the V2.2 kit + preview scene; the Arena Cube has no collider).
- [ ] Formal aim accuracy measurements at C1 (zoom extremes, screen edges, moving).
- [ ] Projectile performance (60+ enemies, SMG, high fire rates): frame time of the per-bullet overlap + sphere cast.
- [ ] Aimed path vs flat path with muzzle heights 1.3 / 0.7 (experimental, optional).



## V2.2 tests (2026-12-28; none run, all UNVERIFIED) - full list in Docs/V2_2_ASSET_PIPELINE_TESTS.md
- [ ] Unity compile of the pipeline, importer, validator, preview scene code.
- [ ] Blender 5.3.1 smoke test (scale, orientation, handedness, winding) and the gated generation.
- [ ] Kit generation, prefabs, validation report, protection of edited .blend/prefabs, failure rollback.
- [ ] AssetPreview scene: obstacle collision (also closes the V2.5 obstacle test), low-wall pass-through, doorway, player collision, shot-line agreement, reset, release-build exclusion.
- [ ] Visual review of the kit (silhouette, scale, moss, flat shading) in the Arena lighting.


## Status update 2026-12-29 (director-verified vs outstanding)
VERIFIED: V2.2 Unity compile, Blender 5.3.1 smoke test (after two fixes), kit generation/import, prefabs, kit appearance, player collision with obstacles, ordinary bullets stopped by blocking obstacles (basic case).
OUTSTANDING for closing V2.2: low-obstacle clearance, doorway shooting, enemies behind cover, regeneration keeping references, preview-scene save protection, reset, release-build exclusion, Git/LFS check (see V2_2_ASSET_PIPELINE_TESTS.md).
DEFERRED to V2.7 Production Baseline (stay UNVERIFIED): projectile performance under load, formal aim-accuracy measurements at C1, weaker-hardware validation, aimed-path vs flat-path experiments.
DEFERRED to a future gameplay milestone: enemy navigation around obstacles.

## V2.3 (2026-12-29) - all UNVERIFIED until the director reports
Smoke test schema 2, character generation/import, pivots, prefabs, adoption, silhouette readability at 1280x720/1920x1080, group readability, animation, no gameplay change. Frame time and many-enemy cost are deferred to V2.7.

## V2.6 (2026-12-29) - all UNVERIFIED until the director reports
Compile; self-test; weapon effects per weapon; impacts (enemy, obstacle, ground via showcase/Aimed mode); death; damage numbers in all modes and with large values; loot per rarity (Ctrl+F12 and real drops); every Settings control; persistence across sessions; reset; reduced flashes/motion; screen shake; combat pause behaviour; scene change cleanup. Performance (frame time with hundreds of enemies, high fire rate, large loot piles, particle/draw-call cost, allocation) is deferred to V2.7 and unmeasured.

## V2.6 feedback and V2.7 (2026-12-29) - all UNVERIFIED until the director reports
Damage number timing after the fix (see V2_7_TESTS.md B); compile of the benchmark tools; all benchmark suites in Play Mode and in a Development Build; release-build frame log; cleanup/reload check; soak. Still manual/human: formal aim accuracy at C1, flat vs aimed path, enemy density readability, weaker hardware. V2.7 is the last milestone before V3; V3 starts only after the director reviews the V2.7 results.

## V3 (2026-12-29) - all UNVERIFIED until the director reports
Compile; Barlow fonts applied through USS; icons drawn correctly; every page at 1280x720 / 1920x1080 / 2560x1440 / 16:10 / 21:9; sidebar expanded/collapsed; notifications and dialog; inventory search/filters/virtualized list with a full inventory; tooltips at screen edges; combat-input blocking over pages; save/reload dialog flow. Full list: Docs/V3_TESTS.md. V3 performance is unmeasured; the V2.7 benchmark numbers are still outstanding.

## V4+V5 (2026-12-29) - all UNVERIFIED until the director reports
Blender generation of the weapon, player and archetype assets; prefab build + validation; compile of all new C#; held weapon correctness (type, rarity, switching, save load); arm IK looks right for pistol / SMG / rifle; strafe-aware legs; recoil and flash from the barrel; hit detection still identical to V2.5; rarity ladder readability; inventory thumbnails and rotatable preview; range robots' weapons; loot models; enemy hit/death presentation; archetype silhouettes; performance (the V2.7 benchmark numbers are still outstanding). Full list: Docs/V4_V5_TESTS.md.


## Status note 2026-12-29
V4+V5 closed on the director's qualitative approval. The itemised tests in Docs/V4_V5_TESTS.md were not individually reported and remain unverified, as do V3's and V2.7's benchmark numbers.

## V6+V8+V7 (added 2026-12-29)
All items in Docs/V6_V8_TESTS.md are outstanding (nothing generated, compiled or run). Performance numbers for the new environments, the Range View and audio are not measured.

## V6-V8 revision (2026-12-29) - all unverified
Compile; arena build and open-space percentage; collision feel around small and large decoration; minimap (compact, expanded, settings, persistence, clustering, loot colours); spawn placement off camera, in-view emergence effect, no stall when zoomed out; benchmark scenarios; audio self-test re-run (EnemyCritical fix). See Docs/V6_V8_TESTS.md section G. No performance number has been measured.

## Milestone closure note (2026-12-29)
The director closed the Visual Development Milestone on qualitative approval. Every item in this file that was not individually reported remains UNVERIFIED; closing the milestone does not mark any test or performance measurement as performed.
