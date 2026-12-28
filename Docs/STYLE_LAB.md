# Style Lab (V1.1 + V1.2 + Faceted Natural + V1.3)

Isolated test area for comparing the three candidate art styles (A Faceted Clean, B Industrial Moody, C Toon Bold). It does not touch gameplay, saves, game scripts or the Arena scene. All lab content is generated at runtime (the scene file stays tiny).

## Build and open
Menu **Tools > Infinity Forge > Style Lab > Build Style Lab scene (V1.2)** (re-run it after updating; it replaces the V1.1 menu item) creates:
- `Assets/Game/Data/Visual/{A_FacetedClean,B_IndustrialMoody,C_ToonBold}.asset` (kept if they already exist, so tweaks survive a rebuild)
- three small reference materials in `Assets/Game/Materials/StyleLab/` (they keep the lab shaders inside development builds)
- `Assets/Game/Scenes/Dev/StyleLab.unity` (not in Build Settings; rebuilt each time)
Open the scene and press Play. Set the Game view to 1920x1080 for comparisons.

## What is in it (V1.2)
- **Grassland** (bright, colourful: low-poly trees, rocks, bushes, flowers, ancient ruins with glowing runes) and **Facility** (dark, metal floor, hazard markings, pipes, machinery, catwalk, emissive strips, 7 point lights + 1 spot light). Switch any time; nothing is rebuilt.
- **Characters**: Player (dimensional explorer: helmet visor, shoulder armor, backpack with energy cells, antenna), Swarmer (small orange insect), Brute (large hunched, glowing cracks, spiked shoulders), Spitter (hovering, pulsing acid sac, nozzle head). Cosmetic walk/bob/pulse animation.
- **Weapons** on the player and on the inspect pedestal: Pistol, SMG, Assault Rifle.
- **Mock combat**: the player auto-fires at the nearest enemy; muzzle flashes, tracers, hit sparks, damage numbers, death bursts, loot drops with beams, Spitters spit. Loot beams/gems get taller, wider and more elaborate with rarity (Divine: crossed beam, halo, pulsing).
- **Rarity row**: all seven rarities in a fixed row (camera mode 7 / "Rarity row") in both environments.
- **Inspect**: a pedestal with all 7 models; orbit, zoom, "Close" and "Gameplay distance" (57.3 deg pitch, 16.6 m: same pixel size as the real camera).
- **Load presets**: Light 10/25/10/20, Normal 30/75/20/60, Heavy 60/150/30/120, Extreme 150/300/100/250, Stress 300/600/200/400 (enemies / projectiles / loot / damage numbers; damage-number counts are my assumption). Sliders make every count custom. These are test scenarios, not gameplay requirements.
- **Pools and caps**: muzzle flash 64, tracers 700, spit 120, sparks 800, death bursts 300 per enemy type. A full pool drops the spawn (counted as "dropped" in the panel and reports). Particle density is a central multiplier (VisualIntensity).

## Fair comparison
- Everything uses one fixed seed (12345) and a fixed 60 Hz simulation step, so Reset gives the identical state every time.
- Panel button **Reset + settle 3 s + freeze** fast-forwards 3 simulated seconds and pauses: switch styles 0-4 and capture the identical frame. 
- **Same lighting for all styles** (default ON): the environment supplies light/ambient/fog/background, so only the style (shading, rim, outline, emission, bloom, vignette) differs. Turn it OFF to see each profile's own atmosphere.
- "Point/spot lights on" toggles the extra-lights loop in the shader (profile field Additional Light Strength).

## Keys and panel
F1 shows/hides the lab panel (buttons/sliders for everything). 0/1/2/3/4 style (4 = Faceted Natural), 5/6 Grassland/Facility, 7/8/9 camera (Gameplay C0, Rarity row, Inspect), [ ] inspect model, Q/E or right-drag orbit, Z/X or wheel zoom, P pause, R reset. Tools from V1.1: Home overlay, Shift+Home 30 s baseline, End/Shift+End/Ctrl+End capture.

## Files
- Captures: `StyleLab/Captures/` (git-ignored). Name: `scenario_style_camera_WxH_timestamp.png`; scenario = `Environment-Load[-frozen]`, camera = `C0-current` / `Showcase-rarity` / `Inspect-Model-...`.
- Contact sheets: `python Tools/StyleLab/make_contact_sheet.py [--filter text] [--cols N] [--sort style]` -> `StyleLab/Contact/` (git-ignored).
- Baselines: `StyleLab/Baselines/baseline_<scenario>_<time>.md/.csv` (committed). The report now also lists the lab load. See `Docs/PERFORMANCE_BASELINE.md`.

## Limits
- Captures are 3D only: the IMGUI damage numbers and panels do not appear in PNGs (use a normal screenshot of the Game view for numbers). UI boards are V1.3.
- Outlines are only on rounded shapes; hard-edged cubes would show gaps.
- Enemies overlap each other and walk through props (cosmetic test only).
- Models are procedural placeholders from primitives, not final art. The Blender pipeline starts in V2.
- Editor frame numbers are indicative; use a Development Build for real baselines (add the scene to a build; the reference materials keep the shaders in). In a build, runtime-created materials need the shaders from the reference materials; if anything looks pink, tell me.


## Faceted Natural (4th profile, experiment)
Goal: Faceted Clean environment shading + Plain's natural characters, without a new shader.
- Profile asset `D_FacetedNatural` (key 4): faceting ON for the environment, `smoothCharacters` ON, ordinary outline strength 0, `specialOutlineStrength` 1 (reserved outline), rim 0.22, bloom 0.12, warm key light.
- How: materials created with `LitSmooth` carry the local keyword `_IF_SMOOTH`; when the profile switch `_IF_SmoothCharacters` is on, they skip faceting. Outlines on ordinary characters follow `outlineStrength`; the reserved outline (`_Special` material flag, global `_IF_OutlineSpecialStrength`) is used for the currently **selected target** (the enemy the player auto-aims at). Other future uses: interactables, important loot, occluded characters (x-ray outline NOT implemented).
- Result for the director to confirm: no new shader was needed (one keyword + one property on the existing shaders).
- Other profiles are unchanged (smooth characters off; ordinary outlines as before). "Reset visual profiles A-D to defaults" menu re-creates A-D with current defaults (Industrial Moody bloom 0.9 -> 0.5 after the heavy-combat feedback). Ordinary tracers are now shorter, thinner and dimmer.

### How to compare Plain vs Faceted Clean vs Faceted Natural
1. Run `Tools > Infinity Forge > Style Lab > Build Style Lab scene (V1.2)` again (creates profile D; existing A-C kept). Optionally run `Reset visual profiles A-D to defaults` to pick up the tuned Moody bloom (this overwrites your edits to A-D).
2. Open `Assets/Game/Scenes/Dev/StyleLab.unity`, Play. F1 panel: "Lab lighting same for all styles" ON, preset Heavy.
3. Press 5 (Grassland). Panel **Reset + settle 3 s + freeze**. Press 0 -> End; 1 -> End; 4 -> End (Plain, Faceted Clean, Faceted Natural). Repeat in Facility (6) and in the Rarity row camera (8) and Inspect camera (9).
4. Run `python Tools/StyleLab/make_contact_sheet.py` for a side-by-side sheet. Look at: characters vs ground contrast, enemy silhouettes in heavy combat, tracer dominance, the gold outline on the auto-targeted enemy.

## V1.3 - UI boards, icons, fonts (scene `StyleLabUI.unity`)
Build: `Tools > Infinity Forge > Style Lab > Build UI boards scene (V1.3)` then open `Assets/Game/Scenes/Dev/StyleLabUI.unity` and press Play. The scene reuses `Assets/Game/UI/GamePanelSettings.asset` (1920x1080 reference scaling). Nothing here touches production pages.
- Keys: 1-6 page (Components, Icons, Fonts, Cards, Inventory, Shooting Range); **P** palette (P1 / P2 / side by side); **F** font pairing (A, B, C, Unity default); **I** icon style (Outline / Filled / Duotone); **S** frame width (fit / 1280 / 800 - narrow layouts stack columns below ~760 px per pane); **Alt+End** UI screenshot to `StyleLab/Captures/ui_*.png` (git-ignored). The top bar buttons do the same by mouse.
- Pages: component states (buttons default/hover/selected/disabled with reason text, progress bars, always-visible scrollbars, tooltips - static and real hover, currency, large numbers via `NumberFormatter`, positive/negative/neutral comparisons, seven rarities raw vs text-adjusted tint with letter chip + shape + pips); icon sheets at 16/24/32 px; font specimens; training / robot / facility upgrade cards; **Inventory & Equipment** mockup (120 mock weapons, search/sort chips, independently scrolling list, comparison table vs equipped); **Shooting Range** mockup (80 mock robots; selected-robot summary and comparison **pinned** above the weapon list so changing a weapon never needs scrolling to the page bottom).
- Mock data only (deterministic seeds). Production pages, saves, economy: untouched.

### Fonts (director action)
Claude cannot download fonts here. Download from Google Fonts (all SIL OFL 1.1) and place the TTFs in `Assets/Game/StyleLab/Resources/Fonts/` (see README.txt there): Rajdhani SemiBold/Bold, Barlow Regular/SemiBold, Chakra Petch SemiBold/Bold, Titillium Web Regular/SemiBold, Barlow Condensed SemiBold/Bold, plus each OFL.txt. Missing files fall back to Unity's default font and a red notice is shown. Pairings: A Rajdhani + Barlow, B Chakra Petch + Titillium Web, C Barlow Condensed + Barlow, D Unity default (baseline). Note: Unity UI does not use tabular figures by default - check the digit-alignment block on the Fonts page.

### Icons
Original shapes defined once in `IconLibrary` (24x24 grid, 16 icons) and drawn with `Painter2D` in three styles. `Tools > Infinity Forge > Style Lab > Export icon SVGs (V1.3)` writes the same definitions as SVG files into `Assets/Game/UI/Icons/` (white strokes). No third-party artwork.

### Palettes (contrast computed with the WCAG formula)
| | P1 original | P2 adjusted |
|---|---|---|
| text on panel | 14.3 | 14.9 |
| secondary text on panel | 6.1 | 7.6 |
| accent text on panel | 4.2 (#3B82F6) | 6.1 (#60A5FA) |
| white on button fill | 3.68 (#3B82F6) | 5.17 (#2563EB) |
| negative on panel | 5.6 | 6.1 |
| disabled text on disabled fill | 2.6 | 4.2 |
| border vs panel | 1.51 | 2.58 |
Rarity text vs panel (raw): Common 6.4, Uncommon 7.5, Rare 4.3, Epic 3.6, Legendary 10.4, Mythic 3.5, Divine 6.9. P2 shows lightened text tints for Rare/Epic/Mythic (4.9 / 4.8 / 4.8); rarity DEFINITIONS (data colours) are unchanged. Recommendation: P2, pending director review.

## V1.3 - dimension palette boards (scene `StyleLabPalettes.unity`)
Build: `Tools > Infinity Forge > Style Lab > Build palette boards scene (V1.3)`, open `Assets/Game/Scenes/Dev/StyleLabPalettes.unity`, Play. Nine boards: Grasslands, Wasteland, Forgotten Sands, Frozen Realm, Inferno, Cyberworld, Void, Celestial Realm, Automation Facility. Each is a small vignette (ground, a few primitive props, Player/Swarmer/Brute/Spitter, seven loot rarities, capped atmospheric particles) driven by its own `VisualProfile` in `Assets/Game/Data/Visual/Dimensions/Dim_*.asset` (created only if missing; tweak freely, delete to regenerate). Overlay shows primary/secondary/accent/emissive/light/fog hex values plus lighting, shadow, atmosphere, materials and props notes. Keys: [ ] or arrows board, 1/2 camera (gameplay C0 / closer), L swatches, Home perf overlay, End capture. These are preliminary palettes and NOT environments.
