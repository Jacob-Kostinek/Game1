> Historical proposal. Final outcome: C1 Tactical default, Chest aiming preferred (not Collider), projectile collision separate. See CAMERA_DIRECTION.md and STYLE_GUIDE.md.

# V1.4 - Camera Lab (APPROVED 2026-12-28; implemented in the lab only - see CAMERA_LAB.md)

Status: approved by the director (all seven presets, aim assist experiment OFF by default, yaw as test-only, zoom 0.75-1.5); implemented as an isolated lab. The production gameplay camera (`FollowCamera`, `PlayerController.Aim`) is NOT changed by V1.4. All changes are made in an isolated lab scene and only proposed for production after the director has tested and approved them.

## 1. Facts about the current camera (read from the project)
- `FollowCamera`: perspective, **FOV 60**, near 0.3, far 1000, fixed offset **(0, 14, -9)** from the player => distance 16.6 m, pitch 57.3 degrees, yaw 0, rigid follow (no smoothing, no zoom, no look-ahead). Presentation only.
- Aiming (`PlayerController.Aim`): mouse ray cast onto a flat plane at the player's height; player faces that point; no aim assist; no reticle on the plane.
- Calculated for the current camera at 16:9 (my arithmetic, not measured in game): visible ground depth about 26 m, width about 29 m at the bottom of the screen but about 63 m at the top (2.2x), so enemies at the top look much smaller than at the bottom. Aiming at an enemy's head 2 m up lands 1.3 m beyond its feet on the ground plane.

## 2. What the lab will test
### 2.1 Camera presets (all perspective unless noted; yaw 0; player at screen centre)
Numbers are ground metrics calculated from the geometry (16:9); the lab will display the real values live.
| Preset | Pitch | Distance | FOV | Visible depth | Width bottom / top | Head-aim error (2 m) | Idea |
|---|---|---|---|---|---|---|---|
| C0 Current | 57.3 | 16.6 | 60 | 26.5 m | 28.8 / 62.7 m | 1.28 m | reference, never edited |
| C1 Tactical | 65 | 20 | 45 | 19.0 m | 26.7 / 39.5 m | 0.93 m | flatter perspective, more uniform enemy size, better aim |
| C2 Close action | 55 | 13 | 55 | 19.1 m | 19.9 / 42.7 m | 1.40 m | bigger characters, readable silhouettes, less awareness |
| C3 Wide scouting | 62 | 24 | 50 | 27.0 m | 35.2 / 58.4 m | 1.06 m | maximum awareness for crowds / ranged enemies |
| C4 Steep | 70 | 18 | 50 | 18.4 m | 28.2 / 39.7 m | 0.73 m | most accurate aim, least depth cue |
| C5 Low | 48 | 15 | 50 | 22.9 m | 19.3 / 47.3 m | 1.80 m | most "3D" look; worst aim parallax (control case) |
| C6 Orthographic | 55 | size 9.5 (tunable) | - | tunable | constant | 1.40 m | no perspective distortion; tests whether it looks too flat |
Each preset is editable live (pitch, distance, FOV, ortho size, yaw) and the panel can print the current values for copy/paste into a decision.

### 2.2 Zoom
- Mouse wheel zoom with a clamp (default range: 0.75x to 1.5x of the preset distance, tunable) and optional smoothing.
- Proposal to evaluate: **player-adjustable zoom range** vs **fixed**. Zoom changes only the view, never the simulation or combat ranges. Recommend a modest range (about 0.8x-1.3x) so the in-game "visible range" stays comparable between players (note: the Range View/automation does not depend on this camera).

### 2.3 Aiming accuracy
- **Aim plane height**: test the plane at feet / chest (about 1.0 m) / head height, plus an on-ground reticle and a 3D marker at the plane hit, so the director can judge which feels most accurate. Recommendation to evaluate: chest-height plane + reticle (reduces the head/feet parallax error by about half at no gameplay cost; flagged for approval because it changes where shots land relative to the cursor).
- **Aim test mode**: fixed target rings at 4/8/12/16 m in 8 directions. The lab records the click-to-intended-target error in world units per screen region (centre, edges, corners) and per preset, and writes a Markdown report to `StyleLab/Baselines/`. Manual testing by the director; results reported as measured only.
- **Optional soft aim assist** (default OFF, lab-only, clearly labelled as GAMEPLAY-AFFECTING): snap aim to the nearest enemy within N screen pixels of the cursor. Included only so the director can feel it; not recommended for production unless approved. No gameplay balance is touched in the lab.
- Reticle styles (dot / ring / ring + spread) to compare readability against dark and bright environments.

### 2.4 Combat visibility
- Presets are tested in both environments at Light/Normal/Heavy/Extreme, with the existing styles (Plain, Faceted Clean/Natural, Moody) so camera and visual style are judged together.
- Visibility aids to compare (all visual-only, individually toggleable): player ground ring, off-screen enemy/boss edge indicators, subtle camera-facing "occlusion fade" of tall props between camera and player, enemy-projectile contrast, density of enemies visible vs on screen.
- Measured in the lab with real numbers: number of enemies on screen, enemies on screen smaller than N pixels tall, projected size of Swarmer/Brute/Spitter in pixels at screen centre and top edge (calculated from the actual camera), player pixel height.

### 2.5 Additional recommended camera improvements (each a separate toggle in the lab)
1. **Look-ahead**: camera shifts toward the aim direction up to a tunable distance (default 0-3 m) with smoothing, so more space is visible in the firing direction. Recommended to evaluate; default OFF.
2. **Smoothing/damping**: position damping (tunable, 0 = current rigid follow) to reduce jitter. Fixed-step safe (LateUpdate).
3. **Dynamic zoom-out with enemy count** (small, bounded, smoothed): evaluated as visual-only; must never change gameplay values.
4. **Screen shake hook** driven by `VisualIntensity.ScreenShake` (accessibility multiplier; 0 disables).
5. **Camera yaw rotation (Q/E)**: evaluated only as a test; recommend NOT adopting for production unless the director wants it (aiming and WASD would need rework).
6. **Boss/arena framing** (larger FOV or distance for large arenas): record as a future per-arena camera profile, not built.
7. **Camera profiles as data**: a `CameraProfile` ScriptableObject (pitch, distance, FOV, zoom range, damping, look-ahead) so dimensions/arenas can later have their own camera, matching the Visual Profile approach. Proposed as the production architecture; not applied.

## 3. Lab scene design (isolated)
- Scene `Assets/Game/Scenes/Dev/CameraLab.unity`, built by menu `Tools > Infinity Forge > Style Lab > Build Camera Lab scene (V1.4)`; runtime-built content like the Style Lab; reuses the lab models, environments (Grassland, Facility), effects, presets, profiles and manual WASD play (mouse aiming + click to fire at mock enemies; fixed 60 Hz deterministic sim, seed 12345).
- Keys/panel: 1-7 presets, Q/E yaw (test only), wheel zoom, V toggle look-ahead, B damping, T aim-test mode, G plane height cycle, R reset, F1 panel, Home perf overlay, End capture (reuse). A side-by-side "split camera" view (C0 left, selected preset right) driven by one simulation, to compare directly.
- Reports: `StyleLab/Baselines/camera_*.md` (preset values, projected enemy pixel sizes, enemies on screen statistics, aim-test error table, frame-time percentiles). Camera performance should be identical across presets; will be recorded, not assumed.
- Files (new, dev-only `#if UNITY_EDITOR || DEBUG`): `CameraPreset`, `CameraLabRig`, `CameraAimTest`, `CameraLabStage`, `CameraLabBuilder` (Editor). No change to `FollowCamera`, `PlayerController`, scenes or saves.

## 4. Deliverables and limits
- Docs: CAMERA_LAB.md (how to use), DECISIONS, ROADMAP, CHANGELOG, VISUAL_TESTS_OUTSTANDING (camera tests listed as outstanding until run).
- Claude cannot compile or play; the director tests. Tests needed from the director after V1.4: each preset in Grassland and Facility at Heavy/Extreme (screenshots with the split view), the aim test report per preset, one performance baseline for the preferred two presets.
- Production camera stays unchanged until the director approves specific numbers; a later task would then add a `CameraProfile` asset and update `FollowCamera` (small, separate approval).

## 5. Questions for the director (answers shape the lab; defaults in brackets)
1. Preset set OK, or add/remove presets? [as listed]
2. Should the lab include the gameplay-affecting soft aim assist as an experiment? [yes, OFF by default, labelled]
3. Include camera yaw rotation as a test only? [yes, test only]
4. Zoom: player-adjustable range to test? [yes, 0.75x-1.5x tunable]
