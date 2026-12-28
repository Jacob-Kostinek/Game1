# Visual Direction (director decisions after V1.2 testing, 2026-12-27)

Feeds the future `STYLE_GUIDE.md` (V1.5). Everything below is preliminary until V1.5 unless marked decided.

## Philosophy (decided)
Clean, readable, stylized low-poly 3D sci-fi fantasy. NOT one look for the whole game: each dimension, arena, boss room and automation facility has its own artistic identity ("consistency without repetition") with its own palette, lighting, shadows, atmosphere, fog, materials, particles, emission/bloom, architecture, props and ambient effects. Consistent across all: stylized low-poly modelling, recognisable character designs, clean characters/enemies, distinct weapon silhouettes, readable combat effects, minimal outlines, consistent rarity indicators, one management interface, shared quality, performance and accessibility standards.

## Style feedback (decided)
- Characters/enemies: Plain-style natural shading preferred; no default outlines (they look unnatural and distract in crowds). Environment: Faceted Clean preferred. => 4th profile **Faceted Natural** (see STYLE_LAB.md).
- Industrial Moody: liked for automation facilities and suitable dimensions, but bloom/lighting was overwhelming in heavy combat (default bloom reduced 0.9 -> 0.5).
- Toon Bold thick black outlines: rejected.
- Outlines are reserved for: selected objects, interactables, characters hidden behind props, important loot, other genuinely helpful cases.

## Dimension identities (creative starting points; nothing built beyond palette boards)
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
| Automation Facilities | Industrial Moody | industrial flooring, hazard markings, machinery, pipes, robots, emissive strips, blue tech accents, visible machine movement, increasingly impressive as operations expand; must stay readable although dark (incl. Shooting Range, future mining/manufacturing/research) |

## Visual Profile architecture (decided)
Continue the single profile system: later profiles for dimensions, arenas, boss rooms, facilities, special environments and variations. Controls palette, ambient/directional/additional lights, fog, shadows, bloom, emission, rim, outline strength, material appearance, environment effect intensity. No separate rendering architectures, no shader duplication, no complex environment editor.

## Future requirements (record only - NOT implemented)
- **Grassland polish:** multiple grass/terrain shades, dirt patches, paths, grass clusters, flowers, bushes, more detailed low-poly trees, rock formations, ruins, landmarks, natural shadows, subtle movement, designed composition (not scattered), optimised.
- **Player:** recognisable in heavy combat: explorer silhouette, distinctive armour/helmet, clearly visible weapon, natural shading, subtle ground indicator, clear movement/shooting animation. Visual equipment progression later.
- **Enemies:** keep Swarmer/Brute/Spitter size language; readable silhouette/colour/movement/attack animation; clear enemy projectiles; reflect their dimension.
- **Combat effects:** ordinary tracers shorter/thinner/dimmer; per-weapon recognisable effects; powerful weapons distinctive; enemy projectiles distinguishable; controlled bloom; readable at extreme fire rates; scale with strength/rarity; pooled, configurable, capped. **Effect limits must never reduce damage or change combat calculations.**
- **Damage numbers:** modes All Damage / Combined Damage / Critical Hits Only / Minimal / Disabled; crits distinct; fast fade, avoid overlap; work with huge values and `NumberFormatter`; settings never affect calculations.
- **Loot / rarity:** distinct effects for all seven rarities (colour, beams, particles, shapes, rings, glow, animation, later sound); Divine exceptional; ordinary loot uncluttered; rare effects must not obscure combat; rarity never by colour alone; drop probabilities and economy unchanged.
- **Accessibility settings (architecture only; `VisualIntensity` holds the hooks):** reduced flashing, bloom intensity, screen shake, particle density, projectile effect intensity, damage-number mode, outline strength, UI scaling, colour accessibility, loot effect intensity, environmental effect intensity. Dimension effects vary but settings apply consistently.
- **UI:** professional dark management interface even where combat scenes are bright; same UI across dimensions; usability over decoration; independently scrolling lists; comparison/selected info never requires scrolling to the page bottom; hundreds of weapons/robots/upgrades must stay comfortable.
