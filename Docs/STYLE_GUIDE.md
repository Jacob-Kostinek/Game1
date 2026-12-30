# Infinity Forge Games - Style Guide (V1.5)

Single authority for the game's visual direction. Written 2026-12-28 from the director's approvals during the Visual Development Milestone (V1.1-V1.4). Where another document disagrees with this one, **this guide wins**; DECISIONS.md keeps the dated history. Nothing here changes production code: the production camera, aiming, combat, economy, automation, progression, saves and UI are unchanged until the production tasks listed in section 22.

## How to read the status tags
- **[A] Approved** - decided by the director; build to it.
- **[P] Preliminary** - direction approved, exact values expected to evolve during production asset development.
- **[O] Open** - not decided yet.
- **[U] Unverified** - a requirement or claim that no test has confirmed. Nothing measured exists unless a table says so. The director's manual play impressions are recorded as impressions, not measurements.

Source of truth for tests: VISUAL_TESTS_OUTSTANDING.md. Dev tooling reference: STYLE_LAB.md, CAMERA_LAB.md.

---

## 1. Artistic philosophy [A]
Clean, readable, stylized **low-poly 3D** with a sci-fi fantasy mood. One underlying art style, many identities ("consistency without repetition"): every dimension, arena, boss room and automation facility has its own palette, lighting, shading, materials, atmosphere and architecture, while sharing:
- stylized low-poly modelling, recognisable and natural-looking characters and enemies, distinct weapon silhouettes;
- detailed, intentionally designed environments (composed, not scattered);
- minimal outlines, controlled bloom, readable combat effects, consistent rarity indicators;
- one management interface, shared quality, performance and accessibility standards.
Readability beats spectacle: with many enemies, projectiles, loot and damage numbers on screen the player must still find themselves, threats and loot. Avoid a generic "Unity low-poly demo" look; inspiration only (never copying): Risk of Rain 2, The Ascent, Gunfire Reborn, Satisfactory.

## 2. Rendering and Visual Profile architecture
### 2.1 Shaders and profiles [A]
- `InfinityForge/Stylized` (derived from URP 17.7 Simple Lit, Unity Companion License) and `InfinityForge/Outline`; URP Lit fallback; a shader failure must never break the playable game.
- Style is data: a `VisualProfile` ScriptableObject (palette/ambient/key and additional lights, fog, shadows, bloom, vignette, emission scale, rim, faceting, toon bands, outline width/strength, smooth-character switch, environment-effect intensity) applied by `ProfileApplier` through global shader properties (`_IF_Faceting`, `_IF_ToonBands`, `_IF_RimStrength`, `_IF_EmissionScale`, `_IF_AddLightStrength`, `_IF_OutlineWidth`, `_IF_OutlineStrength`, `_IF_SmoothCharacters`, `_IF_OutlineSpecialStrength`; keyword `_IF_SMOOTH`).
- One profile system for dimensions, arenas, boss rooms, facilities, special environments and variations. No separate rendering architectures, no shader duplication, no environment editor. [A]
- Current code lives in the dev-only `StyleLab` namespace; promoting it to production code is a V2 task (section 22). [U: production use]

### 2.2 Reference profiles [P]
| Profile | Role | Status |
|---|---|---|
| D Faceted Natural | Grasslands and other appropriate natural environments: faceted environment, smooth natural characters, ordinary outlines off, warm key light, rim 0.22, bloom 0.12 | **[P] preliminarily approved; NOT the mandatory style for the whole game** |
| B Industrial Moody | Automation facilities and suitable dimensions; default bloom reduced 0.9 -> 0.5 after heavy-combat feedback | [P] important direction |
| A Faceted Clean | Environment reference (liked for environments) | reference only |
| C Toon Bold | Thick black outlines | **[A] rejected** as a general style |
| Plain | Natural shading baseline | reference only |
Exact rendering parameters are expected to keep evolving while production assets are built. [P]

### 2.3 Outlines, bloom, lighting [A]
- No ordinary outlines on characters/enemies (unnatural, distracting in crowds). Outlines are **reserved** for: selected objects/targets (gold, implemented for the auto/selected target in the lab), interactables, characters hidden behind props (x-ray outline NOT implemented), important loot, other genuinely helpful cases.
- Bloom controlled and only on emissive; Industrial Moody bloom must never overwhelm heavy combat. One key directional light, soft ambient, simple emissive accents; additional point/spot lights allowed where the profile enables them (Facility), strength per profile.
- Same combat readability rules in every environment.

## 3. Dimension identities [P]
Creative starting points; only nine palette boards exist (preliminary vignettes, not environments). Each unlock should feel like entering a different world.
| Dimension | Style | Keywords |
|---|---|---|
| Grasslands | Faceted Natural | bright, colourful, green vegetation, warm sunlight, trees/rocks/flowers/bushes, ancient ruins, adventurous |
| Wasteland | Industrial Weathered | abandoned machinery, rusted metal, dust/haze, desaturated brown/orange/grey |
| Forgotten Sands | Ancient Mystical | sandstone temples, golden sun, gold + turquoise accents, magical energy |
| Frozen Realm | Crystal Frost | snow, glaciers, ice crystals, cool blue light, fog, subtle snowfall, glowing frozen objects |
| Inferno | Volcanic Moody | dark volcanic terrain, lava, glowing cracks, embers/smoke, demonic architecture |
| Cyberworld | Industrial Moody | dark metal, neon, robotic enemies, blue/purple accents, emissive materials |
| Void | Cosmic Surreal | floating structures, deep purple/black, cosmic energy, unusual lighting, glowing crystals |
| Celestial Realm | Divine Radiance | white/gold architecture, floating islands, soft light, divine energy, clouds |
Profiles: `Assets/Game/Data/Visual/Dimensions/Dim_*.asset` (style = Custom). Environment polish requirements (Grasslands, future [O] exact timing): multiple grass/terrain shades, dirt patches, paths, flowers, bushes, detailed low-poly trees, rock formations, ruins and landmarks, natural shadows, subtle movement, designed composition, optimised.

## 4. Automation facility appearance [A direction, P details]
Dark industrial: industrial flooring, hazard markings, machinery, pipes, robots, emissive strips, blue tech accents, visible machine movement; looks increasingly impressive as operations expand (shooting range now; mining, manufacturing, research later). Must stay **readable although dark**. Facility Range View stays a read-only cosmetic simulation (no economy access); walkable/expanding facilities are future work. Professional dark management UI is used regardless of how bright the combat scenes are.

## 5. Character design
- **Player [A direction, P model]:** stylized dimensional explorer: futuristic tech, armour, adventure equipment (visor helmet, shoulder armour, energy-cell backpack, antenna in the lab model). Recognisable in heavy combat: explorer silhouette, distinctive helmet/armour, clearly visible weapon, natural shading, subtle ground indicator (ground ring, section 13), clear move/shoot animation. Visual equipment progression later [O: not designed]. Lab models are procedural placeholders, not final art.
- Natural character shading, no default outlines (section 2.3).

## 6. Enemy design [P]
Keep the size language: **Swarmer** small, fast, recognisable (lab 0.75 m); **Spitter** ranged, hovering, distinct projectile (1.7 m); **Brute** large, heavy, intimidating (2.6 m). Readable silhouette, colour, movement and attack animation; clear enemy projectiles that cannot be confused with player tracers; enemies reflect their dimension's identity. Heights above are the lab's collision/readability values, not production stats.

## 7. Weapons and equipment [P]
One distinct, readable silhouette per weapon family (Pistol, SMG, Assault Rifle; more later); rarity shown by trim, glow and particles rather than a different model; weapons clearly visible in the player's hands; powerful weapons visually distinctive. Equipment on the player later [O].

## 8. Loot rarity effects [P]
Seven rarities: Common, Uncommon, Rare, Epic, Legendary, Mythic, Divine. Rarer = increasingly distinctive (colour, beams, particles, shapes, rings, glow, animation, later sound); **Divine must feel exceptional**, not just another colour. Ordinary loot stays uncluttered; rare effects must not obscure combat; rarity is never conveyed by colour alone (letter chip, shape, pips in the UI). Rarity data colours and drop probabilities are unchanged by visuals. Loot effects scale with an intensity setting (section 17).

## 9. Combat effects [P]
Muzzle flash, tracer, hit spark, death burst, spit, loot beam. Ordinary tracers are short, thin and dimmer (already toned down); per-weapon recognisable effects; powerful weapons distinctive; effects scale with weapon strength/rarity; readable at extreme fire rates; pooled, configurable and capped. Lab caps (testing values, not requirements): muzzle flash 64, tracers 700, spit 120, sparks 800, death bursts 300 per enemy type. **Effect limits are visual only and must never reduce damage or alter combat calculations.** [A]

## 10. Damage numbers [P direction; not implemented]
Modes: All Damage, Combined Damage, Critical Hits Only, Minimal, Disabled. Critical hits distinct; fast fade, avoid overlap; must work with huge values via `NumberFormatter`; settings never affect calculations. Production implementation is a future task; the lab uses IMGUI numbers (CPU cost is an upper bound).

## 11. Camera
### 11.1 Default production camera: C1 Tactical [A]
Pitch **65 deg**, distance **20**, field of view **45**, perspective. Mouse-wheel zoom enabled, player-configurable zoom multiplier range **0.75x-1.5x** (distance multiplier; 0.75 closer, 1.5 farther). Ordinary play never forces camera changes; player preferences win except for deliberate special encounters/environments.
- Chosen by the director after manual play in the Camera Lab. [A] The production camera is currently still the old one (offset 0,14,-9, FOV 60); adopting C1 is a separate approved task. [U: production adoption]
- Other presets and experiments are preserved for future customisation: C0 Current (57.3 deg / 16.6 / 60), C2 Close action (55 / 13 / 55), C3 Wide scouting (62 / 24 / 50), C4 Steep (70 / 18 / 50), C5 Low (48 / 15 / 50), C6 Orthographic (55 deg, size 9.5); damping, look-ahead, dynamic zoom (banded, hysteresis), screen shake, yaw (test only), off-screen indicators grouped by direction, environmental prop fading. All optional, none forced. [A]
### 11.2 Aiming [A direction, U verification]
- **Preferred default aiming mode: Chest** (aim plane about 1.0 m above the ground; lab planes Feet 0.05 / Chest 1.0 / Head 1.7). The director preferred Chest over Collider aiming after trying both. **Collider aiming is no longer the preferred candidate**; it stays an optional lab experiment.
- Manual aiming must feel accurate without aim assist. Optional aim assist is a separate gameplay-affecting feature, subject to later approval, clearly distinguished from visual settings and from the future unlockable combat automation. No unintended automatic targeting.
- [O] Bullet path in production (flat at muzzle height as today vs aimed in 3D toward the chest point) and the exact chest height are not decided.
### 11.3 Projectile collision [A direction, U]
Aiming and projectile collision are **separate mechanics**. Ordinary projectiles hit the **first valid enemy or blocking obstacle** on their path. The lab's collision query returns all intersections along the shot line sorted by distance (with point and normal) so future weapons (piercing/armour penetration, ricochet, explosive, area-of-effect, chain attacks, special energy weapons) can be built on the same data. **None of those mechanics are implemented or designed yet.**
### 11.4 Camera, visual and accessibility settings never alter gameplay calculations, weapon range, damage, enemy behaviour or progression. [A]

## 12. Player-adjustable zoom [A]
Mouse wheel, 0.75x-1.5x, smoothed; zoom speed configurable in future Settings; lab default feel approved by manual testing (qualitative). [U: formal accuracy/performance at the zoom extremes]

## 13. Player ground ring [A]
Enabled by default; thin, subtle, clean ring around the player to identify the character in combat. Existing lab defaults are preserved for now (colour cyan, opacity 0.50, diameter 2.4 m). Future settings: visibility, opacity, size, possibly colour, reset to default. Must follow the overall visual direction without clutter.

## 14. Future camera and combat customisation (Settings) [A plan, not built]
A dedicated **Camera & Combat** section of the future Settings page, standard options kept simple: camera preset, zoom and zoom speed, damping, look-ahead, dynamic zoom, screen shake, ground ring customisation, reticle customisation (styles deferred to the Settings stage), off-screen enemy indicators, environmental prop fading, optional aim assist (subject to approval), reset to defaults, persistent player preferences. An **Advanced Camera Settings** area holds pitch, distance and FOV. Most additional features are optional rather than forced. Proper dither/alpha prop fading is a future visual task (the lab fade is a height cut-down stand-in).

## 15. UI palette P2 [A]
Dark professional management interface. Tokens (computed contrast on the panel):
| Token | Hex |
|---|---|
| background / panel / raised panel | #0A0E15 / #1B2432 / #263349 |
| border / strong border | #52647C / #6B7F99 |
| accent / accent text | #3B82F6 / #60A5FA (6.1:1) |
| button fill / hover / text | #2563EB / #3B7BF5 / white (5.17:1) |
| text / secondary / disabled | #F8FAFC / #A9B6CA (7.6:1) / #7B8BA1 on #202A39 (4.2:1) |
| currency / positive / negative / neutral | #F4C542 / #4ADE80 / #FB7B7B (6.1:1) / #A9B6CA |
| selected / hover fill | #1D3A66 / #2C3B52 |
P1 remains only a comparison reference. Rarity data colours unchanged; P2 shows lightened **text tints** for low-contrast rarities (Rare, Epic, Mythic) as a display layer only. Not applied to production UI yet. [U: production layout/contrast checks]

## 16. Icons and typography [A]
- **Duotone** icons: original code-defined shapes (`IconLibrary`, 24x24 grid, 16 icons, SVG export to `Assets/Game/UI/Icons/`); consistent sizing; no third-party artwork. Further icons follow the same grid and style.
- **Barlow Condensed** (SemiBold/Bold): titles, headings, nav labels, major statistics, progression indicators. **Barlow** (Regular/SemiBold): body, descriptions, tooltips, weapon statistics, comparison tables, buttons. Readability first: no condensed face for small body text; minimum 13 px small / 16 px body at the 1920x1080 reference. SIL OFL 1.1, files and licences in `Assets/Game/StyleLab/Resources/Fonts/`. Rajdhani, Chakra Petch and Titillium Web were deleted. Digit alignment (no tabular figures by default in Unity UI) [U: to be checked in production UI].

## 17. Management interface and quality-of-life [A]
- Professional dark interface, consistent spacing/typography, clear hierarchy; same UI in every dimension; usability over decoration.
- Preserve existing QoL: split-panel Inventory & Equipment and Shooting Range, independently scrolling lists, **pinned selection summary/comparison** (no scrolling to the page bottom to see consequences), sorting, search, locking, comparison styling (green better / red worse / neutral), gold currency, clear hover/selected/disabled states with reasons, responsive layouts (stack below ~760 px per pane), always-visible scrollbars, tooltips.
- Hundreds of weapons, robots, upgrades and large inventories must remain comfortable.
- **Inventory/automation QoL requirements** (carried forward from design): comparison against equipped item, filters/sort, bulk actions with safeguards, robot-weapon assignment without page-bottom scrolling, offline/online consistency of numbers shown; production UI work is a later dedicated stage. [P]

## 18. Accessibility [P, architecture only]
`VisualIntensity` holds the hooks: particle density, bloom intensity, screen shake, damage-number visibility, outline strength, UI scale (0.75-1.5), reduced flashing, colour mode. Also planned: loot effect intensity, environmental effect intensity, projectile effect intensity, damage-number mode. Dimension effects may vary but settings apply consistently. No settings UI exists; shake is capped and scaled by its multiplier. Rarity never by colour alone. [U: colour-blind mode content, flashing review]

## 19. Performance targets [P, nothing measured]
1920x1080 stable 60 FPS (higher refresh where practical); 1280x720 minimum; preliminary minimum GPU GTX 1050 Ti class, recommended GTX 1660 class; 8 GB minimum / 16 GB recommended RAM; a 60-enemy swarm must be supportable. These are **not final Steam requirements**. Dev PC (i7-14650HX, RTX 5060 Laptop, 16 GB) is far stronger than the targets, so results from it prove nothing about minimum hardware. **No frame-time, draw-call or memory result exists yet** (PERFORMANCE_BASELINE.md is empty). Rules: object pooling, shared materials, capped and configurable effects, measure frame time (not only FPS), never claim unmeasured results, effect limits never touch gameplay math. Wider cameras show more enemies/shadows/effects, so camera choice must be re-measured in production. [U]

## 20. Asset licensing and sourcing [A]
Hybrid sourcing, priority to original procedural Blender and Unity-generated assets, modular low-poly environments, shared materials/palettes, original UI icons and effects, reusable generation scripts (source files preserved). Commercially licensed assets only when appropriate; **never purchase anything without the director's approval; always send the download link and get confirmation before downloading from the internet.** Everything must be legal for a commercial Steam release and logged in ASSET_LICENSES.md before use. Current third-party items: Barlow and Barlow Condensed (SIL OFL 1.1). Blender pipeline starts in V2 once the installed Blender version is confirmed by the director. Captures and generated reports stay out of Git where specified (StyleLab/Captures).

## 21. Future visual development requirements (recorded, not built)
Grassland polish; production player, enemy and weapon models; visual equipment progression; per-weapon effect set; damage-number system; loot rarity effect set (all seven); proper dither/alpha prop fading; reticle styles; off-screen indicators in production; occluded-character x-ray outline; dimension environments beyond the nine palette boards; first polished arena as the quality benchmark; shooting range kit restyle (read-only Range View); audio pass (separate task, after the visual milestone's V6 equivalent); colour-accessibility mode; production UI theme application.

## 22. Status summary
### Approved [A]
Philosophy, per-dimension identities as a principle, Visual Profile architecture, outline rules, Toon Bold rejected, C1 Tactical default (65 / 20 / 45), wheel zoom 0.75-1.5x, Chest aiming as preferred default, ground ring enabled with current defaults, separate aiming and projectile collision with first-valid-hit rule, Camera & Combat settings plan, P2, Duotone icons, Barlow Condensed + Barlow, dark management UI and QoL rules, hybrid asset sourcing and licensing rules.
### Preliminary [P]
Faceted Natural (for natural environments), Industrial Moody details, dimension palettes and keywords, character/enemy/weapon/loot/effect designs, damage-number modes, effect caps, performance targets, accessibility scope.
### Open [O]
Production bullet path (flat vs aimed) and chest height; aim assist design (if ever); exact numeric profile values per dimension; visual equipment design; colour-accessibility mode; first polished arena choice and composition; Blender version (director to supply); audio direction.
### Unverified [U]
All formal aiming accuracy measurements (lab guided report not reviewed), projectile-collision behaviour in production, all performance baselines and frame times, 1280x720/1440p/16:10/21:9 checks, UI layout/contrast checks of P2 + Barlow in production, Faceted Natural vs Plain visual comparison screenshots, effect cap adequacy at Stress loads, production adoption of every item above. The director's manual Camera Lab play (2026-12-28) found everything working well and the camera experience satisfying; that is a qualitative impression only.
### Production tasks still to be approved separately
Adopt C1 + zoom + ground ring in the production camera; adopt Chest aiming; production projectile collision (first valid hit, extensible); Settings page; apply P2 + Barlow + Duotone to production UI; promote shaders/profiles to production; first production assets.

## V3 implementation status (2026-12-29)
P2 palette, Barlow fonts, duotone icons and the management-interface patterns above were implemented as production UI in V3 (Docs/V3_UI.md). Unverified until the director reviews it in Unity.

## 21. Environments, facilities and audio (V6-V8, 2026-12-29)
- **Grasslands (Faceted Natural):** greens with warm accents (autumn leaves, dry grass, flowers); stone is grey with moss; soft emissive runes only on landmarks (monolith, respawn circle). Readability first: the combat centre has no tall plants and no solid obstacles.
- **Shooting Range (Industrial Moody):** dark steel floors, hazard stripes (amber/black), cyan and amber emissive accents kept low, two real lights at most. Robots: pale body, dark joints, one status light (green shooting, amber waiting, dark inactive). Targets: paper = cream, wood = brown, steel = blue-grey; silhouettes differ.
- **Roles:** `IF_Env_*`, `IF_Fac_*`, `IF_Rbt_*`, `IF_Tgt_*` (see `if_geo.ROLE_COLORS`); one shared material per role.
- **Effects:** restrained; pollen / dust / sparks only through `AmbientEffects`; sway only near the player; all of it respects Environment effects, Particle density and Reduced motion.
- **Audio:** procedural, short, soft; combat sounds are never louder than 0.6 of full scale before the player's settings; ambience stays under the effects.
- **Future dimensions:** same architecture (kit + layout + `EnvironmentDefinition`); each keeps its own profile and palette.

## 22. Minimap and arena map (2026-12-29)
P2 theme panels and Barlow type; the compact map sits under the currency panel (right 24 px, top 104 px). Colours: enemies red, loot by rarity tier colour, landmarks gold diamonds, respawn teal ring, player light arrow with aim line. Future marker kinds already have colours and shapes (elite, rare, miniboss, boss, objective, portal, resource, interactive). Spawn effect: ground emergence with earthy dust and grass blades; other dimensions use `SpawnStyle` data.

---
## Density (UI density phase)
The theme, palette, fonts and icons are unchanged. Spacing is governed by the density class on the document root (`density--compact` default, `--standard`, `--comfortable`); new components use the `wp-*` and `upg-*` classes. Prefer the shared classes over per-page spacing. Scale is separate (Settings > Interface).
