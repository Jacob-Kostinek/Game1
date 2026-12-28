# Camera Lab (V1.4)

Isolated dev scene for testing camera presets, aiming accuracy and combat visibility. **Nothing here changes the production camera, aiming, combat, economy, automation, progression, saves or UI.** The production `FollowCamera` (offset 0,14,-9, FOV 60, rigid follow) and `PlayerController.Aim` are untouched; camera values only move to production after the director has tested and approved specific numbers (separate small task).

## Build and open
1. Let Unity compile. Run `Tools > Infinity Forge > Style Lab > Build Camera Lab scene (V1.4)`. It creates (only if missing) `Assets/Game/Data/Camera/C0..C6` CameraProfile assets and `Assets/Game/Scenes/Dev/CameraLab.unity` (not in Build Settings), reusing the Style Lab visual profiles A-D.
2. Open the scene, click the **Game** tab, press Play. Everything is built at runtime.
3. Edit a `CameraProfile` asset to change a preset's starting values (delete the asset and rebuild to regenerate the default). Live edits in the panel do not modify assets; use the panel readout/report to copy values.

## Controls
| Key | Action |
|---|---|
| WASD | move (world-relative; camera-relative while the yaw test is on and the option is enabled) |
| Mouse / LMB (hold) | aim / fire |
| Mouse wheel | zoom (distance multiplier 0.75 close - 1.5 far) |
| F1 | panel |
| F2-F8 | presets C0 Current, C1 Tactical, C2 Close action, C3 Wide scouting, C4 Steep, C5 Low, C6 Orthographic |
| C | reset camera to the preset defaults and switch all features off |
| F9 | split view (C0 reference left, current right) |
| F10 | aspect override: native / 16:9 / 16:10 / 21:9 (letterbox) |
| K / L / J / H / Y | toggle follow damping / look-ahead / dynamic zoom / screen shake / yaw test |
| Q / E | rotate yaw (yaw test on) |
| G | aim mode: Feet, Chest, Head (planes at 0.05 / 1.0 / 1.7 m) or Collider (cursor ray vs enemy cylinders) |
| B | bullet path: aimed 3D toward the aim point / flat at muzzle height (production-like) |
| V | aim assist EXPERIMENT (snap to the nearest enemy centre within the radius; gameplay-affecting, off by default) |
| T | aim test layout: 32 static targets, 8 directions x rings at 4/8/12/16 m, mixed heights |
| Z / X / I | weapon / fire-rate multiplier x1,3,10 / shake power x1,3,10 |
| N / O / U / F | player ground ring / off-screen indicators / test occluder props / prop fade |
| Tab | Grassland / Facility |
| [ and ] | stress load down/up (Light, Normal, Heavy, Extreme, Stress) |
| 0-4 | visual style (Plain, A Clean, B Moody, C Toon, D Natural) |
| R / P | reset simulation / pause |
| F11 / F12 | write aim report / camera report to `StyleLab/Baselines/` |
| Home, Shift+Home, End | performance overlay, 30 s baseline recorder, capture (same tools as the Style Lab; embedded camera setup) |

## What is implemented
- **Rig** (`CameraLabRig`): follow damping (time constant), look-ahead toward the aim point (smoothed, up to a tunable distance), zoom smoothing and speed, banded dynamic zoom (40-enemy bands, hysteresis, 1.8 s smoothing so it does not zoom with every spawn/death), trauma-based shake (capped, so very high fire rates cannot become violent), optional yaw. Every feature has its own on/off switch; all values (pitch, distance, FOV, ortho size, zoom, zoom speed, damping, look-ahead, dynamic zoom, shake) are sliders. The shake can be excluded from or included in the aim ray to measure its effect.
- **Aiming**: the cursor ray is taken from the unshaken camera pose of the current frame (documented one-frame latency, as the sim reads it next frame). Aim strategies per G. Shots are resolved analytically (ray vs vertical cylinder per enemy: Swarmer 0.75 m, Spitter 1.7 m, Brute 2.6 m) and visualised with the pooled tracer. For every shot the lab records the enemy under the cursor ("intended", independent of the aim mode), the enemy actually hit, the angle between the bullet and the direction to the intended enemy's centre, and the closest-approach distance of the bullet line to that centre, tagged by: aim mode, assist, bullet path, moving/standing, zoom state, damping, look-ahead, shake-in-aim, cursor region (centre/mid/edge) and intended enemy kind (height).
- **Visibility**: player ground ring; off-screen indicators grouped into 16 direction sectors (one marker per sector, size by count, red when a Brute is among them, count label); test occluder props with a lab "fade" (height cut-down, because a real fade needs an alpha/dither shader - future work); measured enemies in view and enemies under 24 px tall (1080p scale); projected pixel height of Swarmer/Player/Brute and visible ground width at the bottom, centre and top of the screen, from the live camera.
- **Views**: single camera (default) or split view. Split view uses two cameras and halves the horizontal field, so it is for visual comparison only: **take performance measurements with split view off.**
- **Camera profile data**: `CameraSettings` + `CameraProfile` ScriptableObject (like `VisualProfile`), seven assets. Intended future: dimensions/arenas/boss rooms/facilities may offer a recommended profile, but ordinary play never forces camera changes; player preferences win except for deliberate special encounters. Not wired into the game.

## Recommended test scenarios
1. **Preset sweep**: for each preset F2-F8, Grassland and Facility, loads Light / Normal / Heavy / Extreme (/ Stress): note player visibility, enemy readability at the top edge, projectile readability, loot, clutter. Press F12 per case. Split view (F9) against C0 for screenshots.
2. **Aim accuracy**: press T (static rings). For each preset and each aim mode (Feet/Chest/Head/Collider; plus aimed vs flat bullets): shoot targets at all distances with the cursor at screen centre, mid and edges; then repeat while moving, zoomed (wheel), with damping on, with look-ahead on, with shake included. Press F11 after each configuration group and keep the file.
3. **Moving enemies**: leave T off, load Heavy, shoot while strafing; F11.
4. **Late-game stress**: Extreme/Stress, fire-rate x10, shake power x10 with shake ON; judge comfort; try dynamic zoom ON (watch that it does not constantly zoom).
5. **Obstruction**: U on; walk behind/among the props with F off and on; check blockers count and visibility.
6. **Resolutions/aspects**: set the Game view to 1280x720, 1920x1080, 2560x1440; F10 cycles native/16:9/16:10/21:9. Single camera only for performance (Shift+Home).

## Limits (honest)
- Claude cannot run Unity: the lab is uncompiled/unplayed until you import it. All numbers in the proposal were calculated; the lab measures the real ones.
- Resolution changes are done with the Game view dropdown (the Editor ignores `Screen.SetResolution`).
- IMGUI cost of the panel/numbers inflates CPU slightly (upper bound).
- Prop fade is a stand-in; the aim-assist experiment and collider aiming are labelled experiments only; accessibility aim assist must stay separate from future progression-based auto-targeting and automation.
