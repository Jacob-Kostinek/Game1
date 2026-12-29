# Visual Development Milestone — proposal (historical; V1 delivered, see STYLE_GUIDE.md; V2 is re-planned in V2_PROPOSAL.md)

Status: APPROVED 2026-12-27 with the director's decisions D1 to D7 (see DECISIONS.md). V1 scope proposed in Docs/V1_PROPOSAL.md. Nothing is built yet. Phase 7 starts only after this milestone (or the part of it the director approves).
Design basis: GAME_DESIGN.md section 6 (stylized low-poly 3D, readable, manageable for one developer working with AI, good performance on average PCs) and the director's request: consistent visual identity, improved UI, proper game assets, a polished first arena, before the game's content grows.

## 1. Goals and non-goals
Goals
1. One recognisable, consistent visual identity (palette, shapes, lighting, UI language) written down as a style guide so every later asset matches.
2. A reusable UI theme v2 and component set, replacing the temporary look without changing any page's logic.
3. A first set of real game assets: player, the existing enemy types, the three weapon families, bullets, pickups, shooting-range kit.
4. A polished first arena that is the new reference quality for every later arena.
5. Combat feel: effects, damage numbers, loot glow by rarity, hit feedback.
6. A repeatable asset pipeline (naming, folders, budgets, licensing log) so Phase 8+ content is cheap to add.
Non-goals (later phases): more arenas or biomes, boss designs (Phase 8), character animation rigs beyond simple procedural motion, cutscenes, localisation, full audio production, multiplayer visuals. No gameplay, economy, balance or save changes in this milestone.

## 2. Honest constraints (how this can actually be built here)
- I write code, shaders, USS/UXML, SVG, Blender Python scripts and Unity editor scripts. I cannot paint textures, sculpt, or open Unity/Blender myself, and I cannot see the game unless you send screenshots. So art decisions are verified by you through screenshots of a Style Test scene, and every step ends with "send me a screenshot of X".
- Recommended asset approach (fits one developer + AI): flat-shaded low-poly models with NO hand-painted textures. Colour comes from one shared palette (a small gradient/palette texture or vertex colours) so models are consistent by construction and recolouring is data, not repainting. Models are built either (a) procedurally by Unity editor scripts from primitives with bevels and trims, or (b) by Blender Python scripts you run headless (needs Blender; the design doc already lists it), or (c) licensed low-poly packs where they fit.
- Licensed packs are allowed by the design doc if commercially licensed and logged in ASSET_LICENSES.md. A pack gives faster variety but risks a generic look; a hybrid (own hero assets, licensed filler props) is often the best value.
- Usage credits: most work is code and data files I write on your device. Claude Code with the Unity plugin is only worth using for large Editor jobs (assembling many prefabs, wiring a whole scene); I will say when.

## 3. Decisions needed from you (with my recommendation)
D1 Mood and palette: (a) bright, saturated, toy-like; (b) dark sci-fi industrial with neon accents (matches the current dark UI and the robot / facility theme); (c) cartoon fantasy. Recommendation: (b) with a bright accent colour per arena, because rarity and money colours must pop and the UI is already dark.
D2 Asset sourcing: (a) fully self-made procedural / Blender-script assets; (b) licensed packs only; (c) hybrid. Recommendation: (c) hybrid, own hero assets, licensed filler props only if the licence allows commercial use.
D3 Camera: keep the current angled top-down, or tilt / zoom? Recommendation: keep, test a slightly steeper angle in the style scene only.
D4 Outlines: add a thin stylised outline / rim light to characters and rare loot for readability? Recommendation: yes for characters and loot, off for environment (cheap in URP, big readability gain).
D5 Audio: include a first sound pass (weapon, hit, pickup, UI) in this milestone or keep it a separate later task? Recommendation: separate small task after V6, using licensed or generated-free-to-use SFX, because it needs its own licensing decisions.
D6 Range View: restyle the Range View with the new kit now (V7) or leave until the facility expansion phase? Recommendation: do the light restyle (shared materials and palette) now, leave "walkable / expanding facility" for its own phase.
D7 Reference images: any games or images whose look you like? Even 3 to 5 screenshots greatly reduces rework in V1.

## 4. Visual identity (what V1 will define, in writing)
- Palette: 1 neutral ramp (dark to light), 1 primary accent, 1 secondary accent, semantic colours kept from the UI (green better, red worse, gold money, blue selected), rarity colours (existing config, tuned for contrast on dark), target colours (paper / wood / steel already used), per-arena key colour.
- Shape language: chunky, simplified silhouettes; player = rounded and friendly, enemies = angular and distinct per type, robots = boxy industrial, weapons = readable silhouette per family (pistol / SMG / assault rifle) and rarity shown by trim, glow and particles, not by a different model.
- Lighting: one key directional light, soft ambient, simple emissive accents; bloom only on emissive. A fixed URP quality baseline (shadows on key light, one shadow cascade range suited to the top-down camera).
- Camera and readability rules: every gameplay-relevant thing (enemies, pickups, hazards, player) must be distinguishable by silhouette and colour at the default camera distance, in a screenshot at 1280x720.
- UI language: dark panels, one accent, consistent corner radius / spacing / type scale (design tokens in the stylesheet), icon style (simple geometric glyphs, one stroke weight), motion rules (short fades only).
- Budgets: triangles per enemy / player / weapon, draw calls and material count targets, texture budget (essentially one palette texture), particle caps. Documented so Phase 8+ content stays inside them.

## 5. Work breakdown (each step small, testable, ends with your screenshot approval)
V1 Art direction and style guide (Style Test scene). Deliver: STYLE_GUIDE.md (palette, shapes, lighting, UI tokens, budgets), a Style Test scene with the same arena patch lit three ways and a palette board, so you choose before anything is mass-produced. Gate: you approve the look.
V2 Technical art foundation. Deliver: shared palette material / shader (URP, flat or toon-lit, optional outline), lighting and URP settings, post-processing profile (restrained), folder and naming conventions, import presets, Assets/Game/Art structure, ASSET_LICENSES.md filled in, a performance baseline measurement (frame time in the current arena). Gate: the existing placeholder arena re-lit with the new foundation looks consistent and runs at least as fast.
V3 UI theme v2 and component kit. Deliver: design tokens in Theme.uss, restyled buttons, cards, tabs / chips, bars, tooltips, scrollbars, sidebar, HUD; an SVG / glyph icon set for the sidebar and stats; consistent states (hover, selected, disabled); readability and contrast checks; no layout logic changes (the new layout rules in ARCHITECTURE.md stay). Gate: all pages (HUD, Inventory, Character, Shooting Range, Save, Settings) restyled and still pass their tests at 1280x720 and 1920x1080.
V4 Characters and creatures. Deliver: player model, the existing enemy types redesigned to the shape language, simple procedural motion (idle bob, hit flash, death shrink / dissolve), death and spawn effects, health feedback. Gate: silhouettes readable at default zoom.
V5 Weapons, projectiles and loot. Deliver: pistol / SMG / assault rifle models (one model per family, rarity via trim and glow), muzzle flash, bullet and tracer look, impact effects, floating damage numbers, rarity-coloured loot with glow and ground beam, pickup feedback. Gate: rarity is recognisable at a glance in play; effect caps keep performance.
V6 First polished arena. Deliver: modular environment kit (floor tiles, walls, props, lights), one composed arena with a clear boundary, spawn visuals, skybox / backdrop, ambient particles; becomes the reference for later arenas. Gate: screenshot review and a frame-time check against the V2 baseline.
V7 Shooting-range kit and Range View restyle. Deliver: robot, lane, target and facility parts rebuilt with the kit (the cosmetic Range View keeps its rules: read-only, no economy access), modular so the future walkable / expanding facility can reuse it. Gate: income-with-tab-open-vs-closed check repeated.
V8 Consistency sweep and close-out. Deliver: placeholder replacement checklist (everything still grey or primitive listed and fixed or consciously deferred), full regression (Phase 5 and 6 checklists plus self-tests), performance report, docs. Gate: your confirmation, then Phase 7.
Optional after V6 (D5): V-A first audio pass.

## 6. Order, dependencies and sizing
V1 -> V2 -> (V3, V4, V5 in any order, V3 first recommended because every screen benefits) -> V6 (needs V4 and V5) -> V7 -> V8.
Rough size (one reply = one small task as before): V1 small, V2 medium, V3 large (split per page: V3a theme and components, V3b HUD and sidebar, V3c Inventory and Character, V3d Shooting Range, Save and Settings), V4 medium, V5 medium, V6 large (split environment kit / composition), V7 medium, V8 small. About 12 to 14 approval-sized steps.

## 7. Risks and mitigations
- Inconsistent look from many generated assets: mitigated by V1 style guide and the shared palette material; every asset checked against the guide.
- Taste mismatch discovered late: V1 gate and short feedback loops with screenshots; reference images (D7).
- Performance regressions (effects, outlines, shadows): budgets in V1, baseline in V2, caps on particles and effects, a frame-time check at every gate; effects stay optional through quality settings.
- UI restyle breaking layouts: logic untouched, layout rules from ARCHITECTURE.md enforced, test at several resolutions each step.
- Licensing problems: every third-party asset logged in ASSET_LICENSES.md before use; nothing without a commercial licence.
- Scope creep into content: this milestone changes how things look, not what they do; new gameplay requests are parked for Phase 7+.
- Tooling limits (no Blender / Unity access for me): scripts and screenshots loop; big Editor jobs may use Claude Code with the Unity plugin on request.

## 8. Quality gates (every step)
Builds without errors; all ten self-tests green; no gameplay, economy or save change (saves still load); screenshots at 1280x720 and 1920x1080 reviewed by the director; frame time not worse than the V2 baseline; docs and ASSET_LICENSES.md updated.

## 9. After approval
Reply with the decisions D1 to D7 (a short line each, or "use your recommendations") and any reference images. I then propose the exact scope of V1 for approval, as with every earlier task.
