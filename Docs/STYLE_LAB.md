# Style Lab (V1.1)

Isolated test area for comparing the three candidate art styles (A Faceted Clean, B Industrial Moody, C Toon Bold). It does not touch gameplay, saves or the Arena scene.

## Build and open
Menu **Tools > Infinity Forge > Style Lab > Build Style Lab shell (V1.1)** creates:
- `Assets/Game/Data/Visual/{A_FacetedClean,B_IndustrialMoody,C_ToonBold}.asset` (kept if they already exist, so your tweaks survive a rebuild)
- `Assets/Game/Materials/StyleLab/*.mat`
- `Assets/Game/Scenes/Dev/StyleLab.unity` (not in Build Settings; rebuilt each time)
Open the scene and press Play.

## Keys (Style Lab and, for the tools, every scene in Editor/dev builds)
| Key | Action |
|---|---|
| 0 / 1 / 2 / 3 | Plain / Faceted Clean / Industrial Moody / Toon Bold (Style Lab only) |
| Home | Show/hide performance overlay |
| Shift+Home | Start/stop a baseline recording (2 s warm-up + 30 s) |
| End | Capture PNG 1920x1080 |
| Shift+End | Capture PNG 1280x720 |
| Ctrl+End | Both |

## Files
- Captures: `StyleLab/Captures/` (git-ignored). Name: `scenario_style_camera_WxH_timestamp.png`.
- Contact sheets: `python Tools/StyleLab/make_contact_sheet.py [--filter text] [--cols N] [--sort style]` -> `StyleLab/Contact/` (git-ignored). Needs Pillow.
- Baselines: `StyleLab/Baselines/baseline_<scenario>_<time>.md/.csv` (committed). See `Docs/PERFORMANCE_BASELINE.md`.

## Limits
- Main light + ambient only (no point/spot lights) until V1.2.
- Outline on hard-edged meshes (cubes) shows gaps; the lab outlines only capsules/spheres/cylinders. Smooth-normal handling arrives with the V2 models.
- Captures are 3D only (UI boards in V1.3). Capture uses `Camera.Render()` into a RenderTexture; keep the scene still.
- Editor frame numbers are indicative; use a Development Build for real baselines. GPU timing needs Player Settings > Frame Timing Stats.
