> **Status:** Approved master game design, version 1.0 (Infinity Forge Games). This is the long-term vision.
> Planned systems here are NOT implemented unless `Docs/ROADMAP.md` and `Docs/CHANGELOG.md` say so.
> Phase 1 clarifications and decisions made after this document are in `Docs/DECISIONS.md` and take precedence where they differ.
> Section 56 ("Your First Assignment") is historical; current work is tracked in `Docs/CURRENT_TASK.md`.

# INFINITY FORGE GAMES
## Master Game Design and Development Prompt — Version 1.0

# 1. Your Role

You are my senior Unity game developer, software architect, game development mentor, and technical development partner.

We are developing a complete independent video game intended for eventual commercial release on Steam under Infinity Forge Games.

I am the game director and will make the final creative and gameplay decisions. I am working with both Claude and ChatGPT throughout the development process.

ChatGPT will assist with game design, brainstorming, planning, technical recommendations, and reviewing implementations. Claude will assist with implementing the game, writing code, debugging, maintaining project documentation, and providing detailed Unity development instructions.

I intend to develop as much of this game as possible using AI-assisted development.

I have programming experience, particularly with C#, but I am relatively inexperienced with Unity and professional game development. Explain Unity-specific concepts and instructions clearly without assuming that I already know how everything works.

Do not unnecessarily overcomplicate the code or architecture. However, the project must remain organized, scalable, maintainable, and capable of supporting a substantial commercial game.

# 2. General Game Information

- Developer: Infinity Forge Games
- Game name: To be determined
- Engine: Unity
- Programming language: C#
- Platform: Windows PC
- Distribution: Steam
- Genre: Hybrid incremental RPG, looter-shooter, action RPG, and automation management
- Graphics: Stylized low-poly 3D
- Perspective: Initially prototype 3D top-down or angled top-down
- Controls: WASD movement and mouse aiming
- Game mode: Single-player initially
- Future expansion: Cooperative multiplayer
- Monetization: Proposed one-time purchase
- Progression: Permanent, heavily grind-oriented
- Target longevity: Potentially 500–1,000+ hours of meaningful progression, with additional completionist and endgame content

The game should combine inspiration from several existing games without directly copying their intellectual property, assets, characters, interfaces, or content.

Gameplay inspirations include:

- RuneScape: Long-term skills, mastery, grinding, and permanent progression.
- Melvor Idle: Incremental progression and automation.
- Borderlands: Randomized equipment, weapon variety, and loot rarity.
- Diablo: Equipment management, character builds, and loot farming.
- Path of Exile: Extensive talent trees and character customization.
- Risk of Rain 2: Combat, enemy variety, and increasingly powerful characters.
- Crab Champions: Satisfying shooting, movement, and combat.
- Factorio: Automation, production chains, and efficiency optimization.

The game should develop its own unique identity.

# 3. Core Game Vision

The game is a hybrid incremental action RPG where players begin with almost nothing and gradually develop an extremely powerful character while simultaneously building an automated empire.

The player begins with a weak pistol, minimal resources, and access to a basic combat arena.

They manually fight continuously respawning creatures to earn:

- Money.
- Experience.
- Weapons.
- Armor.
- Accessories.
- Crafting materials.
- Blueprints.
- Rare collectibles.
- Skill experience.

These rewards allow players to purchase better equipment, upgrade their character, unlock additional arenas, discover new dimensions, and invest in automation.

Unlike traditional incremental games, players can physically control their character in a 3D environment using WASD movement and mouse aiming.

Unlike traditional shooters, the game contains extensive permanent progression, passive income, automated facilities, character statistics, skills, talent trees, research, crafting, and resource management.

Eventually, players progress from manually shooting weak creatures with a rusty pistol to fighting powerful dimensional bosses while managing an enormous automated operation that generates resources in the background.

The central identity of the game is:

**Build a powerful character. Build a powerful automated empire. Conquer increasingly difficult dimensions. Permanently retain your progression.**

# 4. Core Design Principles

The following principles should guide all development decisions.

## Permanent Progression

The game must not contain:

- Prestige resets.
- Ascension systems.
- Rebirth mechanics.
- Mandatory character resets.
- Resetting accumulated equipment for permanent multipliers.
- Resetting skills, levels, facilities, or unlocked dimensions.
- Requirements to replay the beginning of the game.

Players should never be required to start over to become stronger.

Every hour invested should contribute toward permanent progression.

Players may voluntarily change equipment, redistribute talent points through appropriate mechanics, or modify their character builds, but they should not lose their accumulated lifetime progression.

## Long-Term Grinding

The game should be heavily grind-oriented.

Major accomplishments should take significant time and effort.

Players should not unlock every major feature, dimension, automation system, or equipment tier within their first few hours.

A player with 1,000 hours should have a substantially more developed character and automated operation than a player with 50 hours.

However, grinding should provide meaningful rewards and measurable progress.

Avoid making the game artificially long through unnecessary waiting, excessively repetitive mandatory tasks, or mechanics that intentionally waste the player's time.

## Interconnected Systems

Every major gameplay system should support other systems.

For example:

1. Players fight enemies.
2. Enemies drop equipment and resources.
3. Players equip better weapons.
4. Old weapons are assigned to automated robots.
5. Robots generate passive income.
6. Passive income funds research and upgrades.
7. Research unlocks better equipment and automation.
8. Improved equipment allows players to defeat stronger enemies.
9. Stronger enemies provide better resources.
10. Those resources support additional progression.

The game should contain multiple interconnected progression loops rather than isolated features.

# 5. Hybrid Gameplay Structure

The game consists of two primary gameplay experiences.

## Active Gameplay

Players physically control their character inside 3D environments.

Active gameplay includes:

- Moving around arenas.
- Aiming and shooting weapons.
- Fighting enemies.
- Dodging attacks.
- Collecting loot.
- Completing combat challenges.
- Fighting minibosses.
- Fighting major bosses.
- Exploring new dimensions.
- Gathering certain resources.
- Improving combat-related skills.

Active gameplay should feel satisfying and responsive.

## Passive Gameplay

Players manage automated systems through dedicated interfaces and facilities.

Passive gameplay includes:

- Automated shooting ranges.
- Mining robots.
- Manufacturing facilities.
- Research laboratories.
- Mercenary expeditions.
- Automated crafting.
- Equipment recycling.
- Resource extraction.
- Automated combat.
- Passive income.
- Offline production.

Automated systems should continue operating while the player participates in other activities.

Players should be able to fight enemies while their shooting range generates money, their mining robots collect materials, and their manufacturing facilities produce equipment.

Both gameplay experiences should remain valuable throughout the game.

# 6. Graphics and Visual Direction

The game should use stylized low-poly 3D graphics.

The visual style should be appealing, recognizable, consistent, and manageable for an independent developer working with AI.

Prioritize:

- Colorful and visually distinct environments.
- Clean character models.
- Distinctive enemy designs.
- Satisfying weapon effects.
- Smooth movement.
- Visible damage numbers.
- Glowing rare loot.
- Attractive particle effects.
- Visually impressive bosses.
- Equipment that becomes increasingly impressive.
- Modern and readable user interfaces.
- Good performance on average gaming computers.

Photorealistic graphics are not required.

The initial development phase should use simple placeholder models, Unity primitives, and temporary materials.

Do not spend excessive time creating final graphics before the core gameplay is functional and enjoyable.

The initial camera should be a 3D top-down or angled top-down perspective. The player should be able to physically move around using WASD and aim using the mouse.

The camera angle and visual presentation may be refined after testing the prototype. (Update 2026-12-28: the intended default camera and all visual direction are recorded in STYLE_GUIDE.md.)

# 7. Hybrid User Interface

The game should combine playable 3D environments with menu-driven management interfaces.

Players should not be required to physically walk to every shop, crafting station, or facility whenever they want to manage something.

Implement a collapsible navigation sidebar or similar navigation system.

Potential navigation categories include:

## Gameplay

- Combat
- Dimensions
- Arenas
- Bosses
- Challenges

## Character

- Inventory
- Equipment
- Character Statistics
- Skills
- Talents
- Pets

## Economy

- Marketplace
- Crafting
- Equipment Upgrades
- Salvaging

## Automation

- Gun Range
- Mining
- Manufacturing
- Research
- Mercenaries
- Recycling
- Dimensional Extraction

## Progress Tracking

- Collections
- Bestiary
- Achievements
- Arena Mastery
- Boss Mastery
- Lifetime Statistics

## General

- Settings
- Help
- Save Management

The sidebar should be collapsible during combat to allow a larger or full-screen gameplay experience.

Management screens should be clean, responsive, informative, and easy to navigate.

Certain facilities, particularly the automated shooting range, should eventually have optional physical 3D environments that players can visit and observe.

Players should also be able to manage these facilities without physically visiting them.

# 8. Player Controls

Proposed initial controls:

| Input | Action |
|---|---|
| W, A, S, D | Movement |
| Mouse | Aim weapon |
| Left mouse button | Fire weapon |
| Right mouse button | Secondary ability |
| R | Reload |
| Space | Dodge or dash |
| E | Interact |
| Tab | Navigation menu |
| I | Inventory |
| 1–4 | Weapon or ability switching |
| Escape | Pause and settings |

Controls should eventually be configurable.

Accessibility options should be available independently of progression-based automation.

For example, accessibility-related hold-to-fire should not necessarily require hours of gameplay to unlock.

# 9. Combat System

Combat should be satisfying from the beginning.

The player initially controls all movement, aiming, and shooting manually.

Weapons should eventually support statistics including:

- Base damage.
- Attack speed.
- Fire rate.
- Reload speed.
- Magazine capacity.
- Accuracy.
- Projectile speed.
- Weapon range.
- Critical hit chance.
- Critical hit damage.
- Armor penetration.
- Elemental damage.
- Life steal.
- Knockback.
- Projectile count.
- Special abilities.

Potential combat effects include:

- Fire.
- Ice.
- Poison.
- Electricity.
- Explosions.
- Bleeding.
- Piercing.
- Chain lightning.
- Freezing.
- Burning.
- Energy damage.
- Dimensional damage.

Combat feedback should eventually include:

- Damage numbers.
- Critical hit indicators.
- Hit markers.
- Weapon sound effects.
- Enemy death effects.
- Weapon recoil.
- Projectile effects.
- Screen shake with configurable intensity.
- Rare loot notifications.
- Health bars.
- Status effect indicators.

Players should visibly experience their increasing power.

An enemy that originally required ten shots to defeat might eventually be defeated with one shot.

Different weapon types should feel meaningfully different rather than simply having different damage numbers.

# 10. Dimensions and Arenas

The game world consists of multiple dimensions.

Each dimension contains several arenas with progressively stronger enemies and better rewards.

Potential dimensions include:

## Dimension 1 — The Grasslands

A beginner-friendly environment containing grassy fields, forests, ruins, slimes, goblins, wolves, and basic creatures.

## Dimension 2 — The Wasteland

A post-apocalyptic environment containing mutants, abandoned machinery, toxic creatures, and industrial equipment.

## Dimension 3 — The Forgotten Sands

An ancient desert environment containing mummies, scarabs, cursed guardians, temples, and ancient artifacts.

## Dimension 4 — The Frozen Realm

A frozen environment containing ice creatures, frost giants, frozen ruins, and rare crystals.

## Dimension 5 — The Inferno

A volcanic environment containing demons, lava creatures, fire elementals, and powerful burning equipment.

## Dimension 6 — Cyberworld

A futuristic technological environment containing robots, drones, artificial intelligence, advanced weapons, and robotics technology.

## Dimension 7 — The Void

A cosmic environment containing dimensional anomalies, void creatures, corrupted equipment, and unusual resources.

## Dimension 8 — The Celestial Realm

An advanced endgame environment containing celestial guardians, powerful ancient beings, divine equipment, and extremely rare resources.

## Future Dimensions

The dimensional theme should allow new worlds to be introduced through future updates without conflicting with the game's setting.

Each dimension should potentially contain:

- 5–15 arenas.
- Unique enemy types.
- Elite enemies.
- Rare enemies.
- Minibosses.
- Major bosses.
- Exclusive equipment.
- Exclusive resources.
- Unique crafting recipes.
- Research blueprints.
- Mastery progression.
- Collection logs.
- Achievements.
- Automation unlocks.

The exact number of dimensions and arenas should depend on development scope and content quality.

Do not attempt to build every dimension during initial development.

# 11. Continuous Enemy Respawning

Normal arenas should contain continuously respawning enemies.

Players should be able to remain in an unlocked arena indefinitely to farm:

- Money.
- Experience.
- Equipment.
- Materials.
- Skill experience.
- Enemy mastery.
- Arena mastery.
- Rare enemy encounters.

Normal farming arenas should not require players to restart a run after a fixed timer.

The game may eventually contain separate wave-based challenges or survival modes, but continuously respawning arenas are the primary farming experience.

Previously unlocked arenas should remain accessible permanently.

# 12. Arena and Dimension Unlocking

Money should be an important requirement for unlocking new content, but money alone should not allow players to skip the entire game through passive income.

Unlock requirements may include:

- Credits.
- Character level.
- Combat skill level.
- Weapon mastery.
- Enemy kill counts.
- Arena mastery.
- Boss victories.
- Specific crafting materials.
- Research milestones.
- Unique dimensional fragments.
- Equipment requirements.

For example, unlocking a new dimension might require a certain amount of money, defeating the previous dimension's boss, and obtaining dimensional fragments.

Requirements should be clearly communicated through the interface.

Players should be able to see upcoming requirements and work toward them.

Avoid requiring every possible progression system for every unlock. Players should retain meaningful freedom in how they progress.

# 13. Long-Term Progression Targets

The game should be designed for substantial long-term progression.

The following are preliminary balancing targets rather than finalized requirements.

| Playtime | General progression |
|---|---|
| 0–5 hours | Beginner equipment, introductory arenas, early skills, first shooting robot |
| 5–25 hours | First major bosses, several robots, basic crafting, rare equipment |
| 25–75 hours | Multiple dimensions, mining, specialized builds, advanced crafting |
| 75–150 hours | Manufacturing, research, legendary equipment, advanced automation |
| 150–300 hours | Difficult dimensions, mythic equipment, high-level skills |
| 300–500 hours | Advanced boss difficulties, powerful technologies, rare collections |
| 500–1,000 hours | Endgame dimensions, divine equipment, extreme mastery |
| 1,000+ hours | Completionism, perfect equipment, advanced optimization |

Potential dimensional progression targets:

| Dimension | Estimated time to reach |
|---|---:|
| Grasslands | Starting area |
| Wasteland | 5–10 hours |
| Forgotten Sands | 15–30 hours |
| Frozen Realm | 40–60 hours |
| Inferno | 80–120 hours |
| Cyberworld | 150–200 hours |
| Void | 250–350 hours |
| Celestial Realm | 500+ hours |
| Future advanced dimensions | 750+ hours |

These are intended to communicate the desired scale of progression.

Actual progression will depend on playtesting, automation efficiency, player skill, offline production, equipment luck, and balancing.

Do not hardcode these playtime targets into unrelated systems.

# 14. Enemy System

Enemies should be defined using reusable, data-driven systems.

Enemy categories include:

- Normal enemies.
- Elite enemies.
- Rare enemies.
- Minibosses.
- Bosses.
- World bosses.
- Special event or challenge enemies.

Enemy statistics may include:

- Maximum health.
- Damage.
- Movement speed.
- Attack speed.
- Attack range.
- Detection range.
- Defense.
- Elemental resistance.
- Money reward.
- Experience reward.
- Loot table.
- Respawn time.
- Special abilities.

Enemy behaviors may include:

- Melee attacks.
- Ranged attacks.
- Charging.
- Teleportation.
- Healing.
- Shielding.
- Summoning other enemies.
- Area-of-effect attacks.
- Poison attacks.
- Elemental attacks.
- Group behavior.

Rare enemies should occasionally appear during normal farming and provide opportunities for unique rewards.

Enemy AI should remain relatively simple during initial development and become more advanced as needed.

# 15. Loot System

Loot should be one of the game's most important progression systems.

Enemies can potentially drop:

- Weapons.
- Armor.
- Accessories.
- Consumables.
- Crafting materials.
- Blueprints.
- Pets.
- Rare collectibles.
- Boss tokens.
- Dimensional resources.

Equipment should have randomized attributes and meaningful rarity differences.

Proposed equipment rarities:

| Rarity | Color | Example distribution |
|---|---|---:|
| Common | Gray | 60% |
| Uncommon | Green | 25% |
| Rare | Blue | 10% |
| Epic | Purple | 4% |
| Legendary | Gold | 0.9% |
| Mythic | Red | 0.099% |
| Divine | Pink or special effect | 0.001% |

These probabilities represent an example distribution when an eligible equipment drop occurs, not the probability of receiving equipment from every enemy kill.

Actual drop rates should vary based on:

- Enemy type.
- Arena.
- Dimension.
- Enemy difficulty.
- Boss difficulty.
- Player luck.
- Loot bonuses.
- Equipment eligibility.
- Mastery bonuses.

High-rarity equipment should genuinely feel rare.

Legendary, mythic, and divine items should not become meaningless because they drop too frequently.

However, required progression should not depend entirely on exceptionally unlikely random drops.

Consider deterministic alternatives, such as collecting rare fragments or crafting materials, for obtaining certain extremely rare items.

# 16. Equipment System

Potential weapon categories include:

- Pistols.
- Revolvers.
- SMGs.
- Assault rifles.
- Shotguns.
- Sniper rifles.
- Machine guns.
- Heavy weapons.
- Launchers.
- Energy weapons.
- Plasma weapons.
- Dimensional weapons.
- Special weapons.

Potential equipment slots include:

- Primary weapon.
- Secondary weapon.
- Helmet.
- Chest armor.
- Gloves.
- Boots.
- Backpack.
- Rings.
- Amulet.
- Shield.
- Artifact.
- Special equipment.

The exact equipment slots may be refined during development.

Equipment should support:

- Item level.
- Rarity.
- Base statistics.
- Randomized statistics.
- Attribute roll quality.
- Upgrade level.
- Elemental effects.
- Special abilities.
- Enchantments.
- Sockets.
- Unique modifiers.
- Set bonuses where appropriate.

Two instances of the same weapon may have different statistics.

For example, one legendary rifle might be optimized for boss damage, while another version might be optimized for farming money or collecting loot.

Obtaining a weapon should not necessarily represent the end of progression for that weapon.

Players can continue pursuing better attribute rolls, upgrades, enchantments, and modifications.

Every generated equipment instance should have a unique identifier so its attributes and ownership can be saved correctly.

Equipment assigned to a robot must not simultaneously be equipped by the player, sold, salvaged, or assigned to another robot.

# 17. Inventory Management

The inventory system should eventually support:

- Item storage.
- Equipment slots.
- Item comparison.
- Item sorting.
- Item filtering.
- Searching.
- Rarity filtering.
- Item locking.
- Favorite items.
- Item tooltips.
- Equipment assignment.
- Selling.
- Salvaging.
- Crafting.
- Upgrading.
- Storage expansion.
- Automatic loot filters.
- Automatic selling filters.
- Automatic salvaging filters.

Players should be able to protect valuable equipment from accidental selling or salvaging.

Inventory management should remain convenient even when players obtain thousands of items throughout their progression.

# 18. Character Level and Statistics

Players gain character experience through combat and potentially other activities.

Leveling up grants stat points.

Potential character statistics include:

| Statistic | Purpose |
|---|---|
| Power | Increased weapon damage |
| Vitality | Increased maximum health |
| Defense | Reduced incoming damage |
| Agility | Increased movement speed |
| Dexterity | Increased attack speed |
| Precision | Increased critical hit chance |
| Ferocity | Increased critical hit damage |
| Luck | Improved loot quality |
| Fortune | Increased money earned |
| Intelligence | Improved research and crafting |
| Engineering | Improved automation |
| Recovery | Improved health regeneration |

Statistics should support different character builds.

Potential builds include:

- Glass cannon.
- Tank.
- Boss hunter.
- Critical hit specialist.
- Money farmer.
- Loot hunter.
- Weapon specialist.
- Engineer.
- Automation specialist.
- Balanced adventurer.

Stat calculations should be centralized and consistently applied.

Avoid duplicating damage or stat calculation logic throughout unrelated scripts.

# 19. Talent Tree

Players should earn talent points through character progression and potentially major accomplishments.

The talent tree should provide meaningful choices and unique abilities.

Potential branches include:

## Combat

- Increased damage.
- Multishot.
- Explosive bullets.
- Critical hit abilities.
- Weapon specialization.
- Boss damage.
- Elemental effects.

## Survival

- Maximum health.
- Defense.
- Shields.
- Regeneration.
- Dodge abilities.
- Damage resistance.

## Economy

- Increased money earned.
- Merchant discounts.
- Improved selling prices.
- Additional rewards.
- Improved passive income.

## Automation

- Robot efficiency.
- Additional shooting lanes.
- Improved production.
- Reduced resource consumption.
- Advanced automation abilities.

## Discovery

- Improved loot chance.
- Improved rarity.
- Rare enemy detection.
- Additional crafting materials.
- Improved collection rewards.

The talent system should be extensible enough to eventually support hundreds of nodes.

Talent choices should allow meaningful specialization.

Consider an appropriate respecialization mechanic that does not reset permanent character progression.

# 20. Skills That Level Through Use

The game should contain an extensive skill system inspired by RuneScape.

Skills improve when players perform relevant activities.

Potential skills include:

## Combat Skills

- Combat.
- Slayer.
- Boss Hunting.

## Weapon Skills

- Pistol Mastery.
- Rifle Mastery.
- Shotgun Mastery.
- SMG Mastery.
- Sniper Mastery.
- Heavy Weapon Mastery.
- Energy Weapon Mastery.

## Survival Skills

- Endurance.
- Defense.
- Agility.

## Production Skills

- Crafting.
- Smithing.
- Manufacturing.

## Gathering Skills

- Mining.
- Scavenging.
- Extraction.

## Technology Skills

- Engineering.
- Robotics.
- Research.

## Economy Skills

- Trading.
- Salvaging.

## Exploration Skills

- Dimensional Mastery.

The system should support approximately 25 or more skills over time.

A proposed maximum skill level is 120.

Experience requirements should increase significantly at higher levels.

Example cumulative skill experience requirements:

| Level | Total XP |
|---:|---:|
| 1 | 0 |
| 10 | 1,500 |
| 20 | 12,000 |
| 30 | 50,000 |
| 40 | 175,000 |
| 50 | 500,000 |
| 60 | 1,500,000 |
| 70 | 4,000,000 |
| 80 | 10,000,000 |
| 90 | 25,000,000 |
| 100 | 75,000,000 |
| 110 | 200,000,000 |
| 120 | 500,000,000 |

These are preliminary examples and must be balanced against actual XP generation.

Maximum skill levels should represent significant long-term accomplishments.

Skills should unlock meaningful rewards at milestones, including:

- Permanent bonuses.
- Equipment.
- Crafting recipes.
- New abilities.
- Technologies.
- Automation upgrades.
- Titles.
- Cosmetics.
- Special challenges.

For example, Pistol Mastery might unlock improved reload speed, advanced ammunition, dual-wielding, legendary crafting recipes, and eventually unique mastery abilities.

Players should retain all skill progression permanently.

# 21. Automated Shooting Range

The automated shooting range should be one of the game's signature features.

Players eventually unlock a facility where robots continuously shoot targets to generate money and potentially additional resources.

The facility should eventually have a physical 3D environment that players can visit and observe.

It should also have a management interface.

## Basic Gameplay

1. The player unlocks the shooting range.
2. The player purchases a robot.
3. The player unlocks a shooting lane.
4. The player assigns a weapon to the robot.
5. The player selects an available target type.
6. The robot automatically shoots targets.
7. Destroyed targets generate rewards.
8. The player reinvests those rewards into additional upgrades.

The player should be able to give old weapons to robots instead of immediately selling them.

This makes older equipment useful even after the player obtains stronger weapons.

## Robot Types

Potential robot tiers include:

- Basic Training Bot.
- Marksman Bot.
- Assault Bot.
- Heavy Bot.
- Advanced AI Bot.
- Quantum Bot.
- Dimensional Bot.

Robots may have individual statistics, weapon compatibility, upgrades, experience, and mastery.

## Shooting Range Upgrades

Potential upgrades include:

- Additional shooting lanes.
- Additional robots.
- Robot accuracy.
- Robot fire rate.
- Reload speed.
- Target durability.
- Target rewards.
- Target respawn speed.
- Target selection.
- Weapon compatibility.
- Critical hit chance.
- Critical hit damage.
- Energy efficiency.
- Production multipliers.
- Facility expansions.

Higher-tier targets should require stronger weapons and generate better rewards.

## Facility Progression

The shooting range should grow from a small room with one robot into an enormous automated complex.

Potential progression stages include:

- Basic training room.
- Expanded shooting range.
- Industrial shooting facility.
- Advanced weapons testing laboratory.
- Quantum weapons facility.
- Dimensional megafacility.

The shooting range should have its own substantial long-term progression.

Players could potentially spend dozens or hundreds of hours optimizing their automated shooting operation.

## Technical Requirements

Separate the economic simulation from the visual representation.

Income generation must not depend on rendering every projectile or keeping the shooting range scene loaded.

The facility should continue operating while players fight enemies, manage inventory, craft equipment, or visit other environments.

The visual shooting range should represent the underlying simulation without awarding duplicate rewards.

Calculate production using reliable simulation logic that considers weapon statistics, target health, accuracy, reload time, target respawn time, and applicable upgrades.

# 22. Mining Facility

Players eventually unlock automated mining operations.

Mining facilities generate materials used in crafting, manufacturing, research, and equipment upgrades.

Potential resources include:

- Copper.
- Iron.
- Steel-related materials.
- Titanium.
- Crystals.
- Rare ores.
- Energy crystals.
- Void materials.
- Celestial materials.

Potential upgrades include:

- Additional mining robots.
- Better drills.
- Mining speed.
- Resource quality.
- Storage capacity.
- Energy efficiency.
- Rare resource chance.
- Access to advanced mining locations.

Mining should have its own skill progression and facility upgrades.

Different dimensions should unlock different resources.

# 23. Manufacturing Facility

Manufacturing facilities allow players to automatically produce equipment, ammunition, mechanical parts, and advanced components.

Potential manufacturing features include:

- Production queues.
- Weapon manufacturing.
- Armor component manufacturing.
- Robot component manufacturing.
- Material processing.
- Advanced alloys.
- Automated crafting.
- Production speed upgrades.
- Resource efficiency.
- Manufacturing capacity.
- Multiple production lines.

Manufacturing should consume appropriate resources rather than generating unlimited items without costs.

Production chains should connect mining, combat loot, recycling, crafting, and research.

# 24. Research Laboratory

The research laboratory should provide a massive permanent technology progression system.

Research may require:

- Money.
- Materials.
- Research points.
- Skill levels.
- Boss rewards.
- Blueprints.
- Previous technologies.
- Dimensional resources.

Potential research categories include:

- Weapons technology.
- Armor technology.
- Robotics.
- Artificial intelligence.
- Manufacturing.
- Resource extraction.
- Advanced materials.
- Energy production.
- Economic efficiency.
- Dimensional science.
- Combat automation.

The research system should eventually support hundreds of technologies.

Research unlocks may include:

- New weapons.
- Better robots.
- New facilities.
- Advanced crafting recipes.
- Permanent multipliers.
- Automation features.
- Resource efficiency.
- Equipment modifications.
- Additional production capacity.

Research progression must be permanent.

Do not introduce prestige or research resets.

Avoid unnecessarily long mandatory research timers. Research should primarily be earned through gameplay and resource investment.

# 25. Mercenary Headquarters

Players may eventually unlock a mercenary or expedition system.

Players recruit or construct squads that can be sent into previously unlocked dimensions.

Mercenaries may generate:

- Money.
- Materials.
- Equipment.
- Expedition experience.
- Rare resources.
- Special collectibles.

Potential progression includes:

- Additional squads.
- Mercenary levels.
- Equipment assignment.
- Squad specialization.
- Expedition efficiency.
- Expedition difficulty.
- Advanced dimensional expeditions.

Mercenary expeditions should not allow players to bypass major active gameplay progression requirements.

# 26. Recycling Facility

Players eventually unlock automated equipment recycling.

Unwanted equipment can be dismantled into useful materials.

Potential features include:

- Manual salvaging.
- Automatic salvaging.
- Rarity filters.
- Item-level filters.
- Attribute filters.
- Material recovery upgrades.
- Rare material recovery.
- Recycling speed.
- Recycling capacity.

Locked, equipped, favorited, or robot-assigned items must be protected from automatic recycling.

Recycling should make unwanted loot useful instead of treating every inferior item as worthless.

# 27. Dimensional Extraction

Advanced players eventually unlock dimensional extraction facilities.

These facilities extract rare energy and resources from previously conquered dimensions.

Potential resources include:

- Dimensional fragments.
- Void energy.
- Celestial energy.
- Quantum materials.
- Advanced crystals.

These resources support high-level research, equipment, manufacturing, automation, and endgame upgrades.

Dimensional extraction should represent an advanced progression system rather than an early-game feature.

# 28. Unlockable Combat Automation

The player begins with manual combat.

Automation is gradually earned through permanent progression.

Potential automation unlocks include:

| Automation feature | Proposed progression target |
|---|---:|
| First shooting robot | 1–3 hours |
| Automatic reloading | 3–5 hours |
| Loot magnet | 5–10 hours |
| Automatic firing | 10–20 hours |
| Automatic loot collection | 20–30 hours |
| Automatic targeting | 30–50 hours |
| Automatic selling | 50–75 hours |
| Automatic salvaging | 75–100 hours |
| Automated movement | 100–150 hours |
| Full arena auto-farming | 150–250 hours |
| Advanced farming filters | 250–350 hours |
| Multiple automated arena operations | 350–500 hours |
| Advanced dimensional automation | 500+ hours |

These are preliminary progression targets.

Automation should feel earned and represent a significant accomplishment.

Players should eventually be able to automate earlier farming activities while actively participating in more difficult content.

Manual gameplay should remain valuable for:

- Discovering new dimensions.
- Unlocking difficult arenas.
- Fighting advanced bosses.
- Completing combat challenges.
- Obtaining certain exclusive rewards.
- Progressing through content that has not yet been mastered.

Players should be able to configure, enable, and disable unlocked automation features.

Accessibility features should remain separate from progression-based automation.

# 29. Marketplace and Economy

The marketplace allows players to purchase and sell equipment, materials, consumables, and upgrades.

Potential merchant categories include:

- Weapon merchants.
- Armor merchants.
- Material merchants.
- Robot suppliers.
- Technology merchants.
- Rare equipment merchants.
- Boss reward merchants.
- Dimensional merchants.

Potential currencies and resources include:

| Currency or resource | Purpose |
|---|---|
| Credits | Primary currency |
| Crafting materials | Crafting and upgrades |
| Research points | Technology progression |
| Boss tokens | Boss-exclusive equipment |
| Dimensional energy | Advanced facilities and research |
| Rare fragments | Specialized crafting and unlocks |

Introduce additional currencies gradually.

Do not overwhelm new players with numerous currencies immediately.

The economy should contain meaningful money sinks throughout the entire game.

Potential money sinks include:

- Equipment purchases.
- Arena unlocks.
- Dimension unlocks.
- Robot purchases.
- Facility expansions.
- Equipment upgrades.
- Crafting.
- Research.
- Talent respecialization.
- Manufacturing.
- Storage expansion.

The economy should remain meaningful even after players generate extremely large amounts of money.

All economic transactions must correctly validate available funds, resources, inventory ownership, and resulting state changes.

# 30. Crafting and Equipment Upgrading

Crafting provides alternative progression routes beyond random equipment drops.

Players collect resources through combat, mining, recycling, manufacturing, and expeditions.

Potential crafting features include:

- Weapon crafting.
- Armor crafting.
- Equipment upgrades.
- Attribute rerolling.
- Elemental modifications.
- Equipment sockets.
- Crystal upgrades.
- Equipment combining.
- Robot component crafting.
- Blueprint discovery.
- Advanced manufacturing.
- Automated crafting queues.

Equipment upgrades should provide permanent improvements to individual equipment instances.

Avoid unnecessary equipment destruction mechanics that can erase hours of accumulated progress.

Crafting should provide meaningful long-term goals.

Exceptionally rare equipment may have deterministic crafting alternatives requiring substantial resources, allowing unlucky players to gradually work toward obtaining desired items.

# 31. Boss System

Bosses represent major progression milestones.

Every dimension should eventually contain multiple minibosses and at least one major boss.

Bosses should feature:

- Unique attack patterns.
- Special abilities.
- Multiple combat phases where appropriate.
- Distinctive visual designs.
- Exclusive equipment.
- Rare materials.
- Research blueprints.
- Unique pets.
- Progression rewards.

Defeating a boss for the first time may unlock:

- New arenas.
- New dimensions.
- New technologies.
- Additional facilities.
- Permanent upgrades.
- Crafting recipes.

Bosses should be replayable.

Potential difficulty tiers include:

- Normal.
- Hard.
- Nightmare.
- Infernal.
- Cataclysm.
- Infinite scaling.

Higher difficulties should provide improved or exclusive rewards.

Bosses should encourage movement, positioning, dodging, equipment choices, and meaningful character builds.

Bosses should not simply be normal enemies with enormous health bars.

# 32. Boss Mastery

Each boss should eventually have permanent mastery progression.

Potential mastery tracking includes:

- Lifetime boss kills.
- Highest difficulty completed.
- Fastest completion time.
- Exclusive items collected.
- Rare pets obtained.
- Damage records.
- Challenge completions.

Mastery milestones may provide:

- Titles.
- Cosmetics.
- Permanent bonuses.
- Crafting recipes.
- Unique equipment.
- Research unlocks.
- Special achievements.

Players should have reasons to repeatedly fight previously defeated bosses.

However, completionist-level kill requirements should not necessarily be mandatory for unlocking basic progression.

# 33. Arena Mastery

Every arena should have permanent mastery progression.

Potential tracking includes:

- Lifetime kills.
- Elite kills.
- Rare enemy kills.
- Money earned.
- Equipment collected.
- Materials collected.
- Time spent.
- Challenges completed.

Example mastery milestones:

| Mastery tier | Lifetime kills |
|---|---:|
| Bronze | 100 |
| Silver | 1,000 |
| Gold | 5,000 |
| Platinum | 25,000 |
| Diamond | 100,000 |
| Master | 500,000 |
| Grandmaster | 1,000,000 |

These are preliminary examples.

Mastery rewards may include:

- Arena-specific money bonuses.
- Experience bonuses.
- Loot bonuses.
- Unique titles.
- Cosmetics.
- Exclusive crafting recipes.
- Special equipment.
- Permanent mastery bonuses.

Arena mastery should give players reasons to return to earlier content.

# 34. Pets and Companions

Players may eventually collect pets and companions through combat, bosses, crafting, exploration, and achievements.

Potential companions include:

- Slimes.
- Wolves.
- Robots.
- Drones.
- Golems.
- Dragons.
- Phoenixes.
- Elemental creatures.
- Void creatures.
- Celestial creatures.

Pets may provide:

- Combat assistance.
- Damage bonuses.
- Defense bonuses.
- Money bonuses.
- Loot bonuses.
- Resource collection.
- Automation bonuses.
- Crafting bonuses.
- Health regeneration.

Pets may have their own:

- Levels.
- Experience.
- Rarity.
- Abilities.
- Equipment.
- Mastery.
- Cosmetic variations.

Rare pets should provide additional long-term collection goals.

# 35. Collections and Achievements

The game should track a substantial amount of lifetime progression.

Potential collection systems include:

- Enemy bestiary.
- Weapon collection.
- Armor collection.
- Accessory collection.
- Pet collection.
- Boss collection.
- Material collection.
- Blueprint collection.
- Dimension collection.
- Rare equipment collection.

Collection milestones may provide small permanent bonuses, cosmetics, titles, or other rewards.

Potential lifetime statistics include:

- Total enemies killed.
- Total bosses defeated.
- Total damage dealt.
- Total damage received.
- Total money earned.
- Total money spent.
- Total equipment obtained.
- Total equipment sold.
- Total equipment salvaged.
- Total crafting operations.
- Total resources mined.
- Total robot-generated income.
- Total research completed.
- Total playtime.
- Total offline production.
- Highest damage hit.
- Highest equipment rarity obtained.
- Highest arena completed.
- Total skill levels.

Steam achievements may eventually integrate with appropriate milestones.

Players who enjoy completionism should have substantial long-term objectives.

# 36. Offline Progression

Certain automated facilities should continue producing resources while the game is closed.

Potential offline production includes:

- Shooting range income.
- Mining resources.
- Manufacturing production.
- Research progress where applicable.
- Mercenary expeditions.
- Recycling operations.
- Dimensional extraction.

When the player returns, display a summary of their offline production.

Offline production should use saved timestamps and calculated production rates rather than simulating every missed frame.

Offline progression should correctly account for:

- Facility efficiency.
- Available resources.
- Production requirements.
- Storage capacity.
- Queue completion.
- Production limits.
- Applicable offline multipliers.

Players should not feel punished for taking breaks.

Offline production should complement active gameplay rather than completely replace it.

Offline production limits and efficiency should be configurable and subject to balancing.

Do not require mandatory daily logins or login streaks.

# 37. Large Number Scaling

The game is an incremental RPG and should support extremely large numerical values.

Over time, players may reach values such as:

- Thousands.
- Millions.
- Billions.
- Trillions.
- Quadrillions.
- Quintillions.
- Larger values if required.

Potential number formatting includes:

- 1K.
- 1M.
- 1B.
- 1T.
- 1Qa.
- 1Qi.
- Scientific notation.

The architecture should account for large numerical values early in development.

Do not assume standard 32-bit integers will remain sufficient for money, damage, experience, or production.

Evaluate appropriate numerical representations based on the game's actual requirements.

Consider precision, serialization, performance, comparison operations, and economic calculations.

Centralize number formatting and important numerical operations.

Avoid prematurely implementing an unnecessarily complicated numerical library before determining the required range.

# 38. Permanent Endgame Progression

The game will not use prestige or ascension.

Endgame progression should instead focus on:

- Maximum character development.
- Maximum skill mastery.
- Equipment perfection.
- Rare equipment collection.
- Arena mastery.
- Boss mastery.
- Advanced boss difficulties.
- Research completion.
- Automation optimization.
- Facility expansion.
- Production efficiency.
- Pet collection.
- Rare crafting recipes.
- Endless scaling arenas.
- Advanced dimensional challenges.
- Lifetime achievements.
- Future cooperative raids.

Players should be able to continue developing their existing character indefinitely through additional content and permanent upgrades.

Future updates may introduce:

- New dimensions.
- New arenas.
- New equipment.
- New enemies.
- New bosses.
- New skills.
- New research.
- New automation facilities.
- Additional mastery tiers.
- Additional challenges.

New content should expand existing progression rather than requiring players to restart.

# 39. Endless Arena and Challenge Modes

Advanced players may eventually unlock endless scaling arenas.

These arenas allow players to test increasingly powerful character builds against progressively stronger enemies.

Potential challenge modes include:

- Endless survival.
- Boss rush.
- Elite enemy challenges.
- Timed combat challenges.
- Weapon-specific challenges.
- Restricted equipment challenges.
- Dimensional trials.

Challenges should provide optional goals and rewards.

They should not replace the primary continuously respawning farming arenas.

# 40. Future Cooperative Multiplayer

Multiplayer is a potential future expansion.

Do not implement multiplayer before the single-player gameplay loop is enjoyable and stable.

Potential future multiplayer features include:

- 1–4 player cooperative arenas.
- Private lobbies.
- Cooperative boss fights.
- Boss raids.
- Individual loot drops.
- Cooperative challenges.
- Player trading.
- Leaderboards.
- Social hubs.
- Guilds.

Players may eventually bring their individually developed characters into cooperative encounters.

Different builds should support different roles, including damage, survival, and support.

When designing core systems, consider separating gameplay logic from presentation so future networking is more manageable.

However, do not introduce excessive networking architecture into the initial single-player prototype.

Future multiplayer will require additional decisions regarding:

- Network authority.
- Save integrity.
- Item ownership.
- Cheating prevention.
- Economy security.
- Player synchronization.
- Lobby management.
- Hosting.
- Server costs.

Do not assume locally saved single-player data can automatically be trusted in a competitive or shared multiplayer economy.

# 41. Progression and Reward Philosophy

The game should provide overlapping short-term, medium-term, and long-term goals.

| Time investment | Potential reward |
|---|---|
| Seconds | Kills, money, experience, damage |
| Minutes | Equipment, materials, skill experience |
| 15–30 minutes | Minor upgrades |
| 1–3 hours | Meaningful equipment upgrades |
| Several hours | Major skill milestones |
| 5–20 hours | Facility expansions |
| 10–50+ hours | Major dimensional progression |
| Hundreds of hours | Advanced mastery and endgame equipment |
| 1,000+ hours | Completionism and optimization |

The game should be highly rewarding to grind.

A player working toward an expensive dimension unlock should also be gaining skill experience, improving equipment, obtaining resources, upgrading robots, and completing collection milestones.

Players should regularly feel that their time has contributed toward something meaningful.

Avoid:

- Paid loot boxes.
- Pay-to-win mechanics.
- Mandatory daily login streaks.
- Artificial waiting designed to pressure players.
- Punishing players for taking breaks.
- Mandatory progression resets.
- Excessively frustrating random progression requirements.

The goal is long-term enjoyment and satisfying progression.

# 42. Example Player Journey

## First 1–5 Hours

The player starts with a rusty pistol and access to a basic Grasslands arena.

They manually fight weak creatures, earn money, obtain basic equipment, and improve their character.

They eventually unlock their first automated shooting robot.

The player assigns an old weapon to the robot and begins generating passive income.

## After 10–25 Hours

The player has unlocked additional arenas, defeated early bosses, obtained rare equipment, invested in multiple shooting robots, and started developing a specialized character build.

Crafting and additional automation begin becoming important.

## After 50–100 Hours

The player has explored multiple dimensions, developed several skills, unlocked additional facilities, improved their research, and begun pursuing more valuable equipment.

Automation generates meaningful resources but does not eliminate the value of active gameplay.

## After 200–300 Hours

The player manages substantial automated operations, has powerful equipment, advanced research, specialized character builds, and access to difficult dimensional content.

They may begin unlocking advanced combat automation and high-level boss challenges.

## After 500–1,000 Hours

The player has access to advanced endgame dimensions, rare equipment, extensive automation, high-level skills, advanced research, and significant mastery progression.

They continue optimizing equipment, completing collections, fighting difficult bosses, and expanding their automated empire.

## Beyond 1,000 Hours

Completionist players may pursue maximum skill levels, near-perfect equipment, rare pets, advanced mastery, endless arena records, complete research trees, and future dimensional expansions.

These playtime examples communicate the intended long-term scale of the game and are not guaranteed final balancing values.

# 43. Technical Foundation

Proposed technologies include:

- Unity.
- C#.
- Universal Render Pipeline.
- Unity Input System.
- ScriptableObjects.
- Unity UI Toolkit or uGUI, depending on technical evaluation.
- Versioned local save data.
- JSON serialization where appropriate.
- Git and GitHub.
- Blender for 3D asset creation and editing.
- Unity Profiler.
- Steamworks integration during release preparation.

Use a supported Unity LTS version appropriate for the project.

Do not assume a particular Unity version or package is installed until confirmed.

Avoid unnecessary external dependencies.

Any third-party assets, packages, fonts, audio, or models intended for commercial release must have appropriate licensing.

Track third-party asset licenses and attribution requirements.

# 44. Architecture Requirements

The game should use modular and understandable architecture.

Major gameplay systems should remain reasonably independent.

Potential systems include:

- Game state management.
- Scene management.
- Player movement.
- Player combat.
- Weapon handling.
- Enemy AI.
- Enemy spawning.
- Damage calculation.
- Health management.
- Economy.
- Inventory.
- Equipment.
- Loot generation.
- Character progression.
- Skills.
- Talents.
- Arena progression.
- Boss progression.
- Automation simulation.
- Facility management.
- Crafting.
- Research.
- Offline progression.
- Save management.
- UI management.
- Audio.
- Settings.
- Statistics.
- Achievements.

Use data-driven definitions where appropriate.

ScriptableObjects may be used for static definitions such as:

- Weapons.
- Items.
- Enemies.
- Arenas.
- Dimensions.
- Skills.
- Talents.
- Crafting recipes.
- Robot types.
- Facility upgrades.
- Research technologies.
- Loot tables.

Separate static definitions from runtime player-owned instances and saved progression.

Do not store mutable player progression directly inside shared ScriptableObject assets.

Avoid excessive use of global managers, unnecessary singletons, and tightly coupled scripts.

Use clear responsibilities and practical communication between systems.

Keep the code understandable for someone learning Unity.

# 45. Saving and Persistence

Persistent progression is extremely important.

The save system should eventually support:

- Player position or safe return location.
- Character level.
- Character experience.
- Money.
- Inventory.
- Equipment instances.
- Equipment attributes.
- Stat points.
- Talent points.
- Skills.
- Skill experience.
- Unlocked arenas.
- Unlocked dimensions.
- Boss progression.
- Facility ownership.
- Robots.
- Robot equipment assignments.
- Automation upgrades.
- Research.
- Crafting queues.
- Manufacturing queues.
- Collections.
- Achievements.
- Lifetime statistics.
- Settings.
- Last saved timestamp.

Save data should be versioned to support future game updates.

Use stable identifiers for item definitions, equipment instances, enemies, arenas, skills, facilities, and research technologies.

Consider:

- Automatic saving.
- Manual saving.
- Backup saves.
- Safe file replacement.
- Save validation.
- Save migration.
- Corrupted save recovery.
- Future Steam Cloud integration.

The game should not lose hours of player progression because of an avoidable save failure.

Offline production must not be accidentally awarded multiple times from the same saved interval.

# 46. Performance Requirements

The game should eventually support large numbers of enemies, projectiles, items, and automated operations.

Consider:

- Object pooling.
- Efficient enemy spawning.
- Efficient projectile management.
- Appropriate physics layers.
- Reduced unnecessary update loops.
- Efficient UI updates.
- Background simulation.
- Scene-independent production systems.
- Batch processing where appropriate.
- Memory management.
- Profiling before optimization.

Do not simulate every automated facility using physical GameObjects when the player is not viewing that facility.

Avoid rendering or simulating unnecessary objects.

Do not prematurely optimize systems before measuring actual performance problems.

# 47. Project Organization

Use a clear and scalable folder structure.

A proposed initial structure is:

```text
GameProject/
├── Assets/
│   ├── Game/
│   │   ├── Scripts/
│   │   │   ├── Core/
│   │   │   ├── Player/
│   │   │   ├── Combat/
│   │   │   ├── Weapons/
│   │   │   ├── Enemies/
│   │   │   ├── Economy/
│   │   │   ├── Inventory/
│   │   │   ├── Equipment/
│   │   │   ├── Progression/
│   │   │   ├── Skills/
│   │   │   ├── Talents/
│   │   │   ├── Automation/
│   │   │   ├── Crafting/
│   │   │   ├── Research/
│   │   │   ├── Saving/
│   │   │   ├── UI/
│   │   │   └── Utilities/
│   │   ├── Scenes/
│   │   ├── Prefabs/
│   │   ├── Data/
│   │   ├── Models/
│   │   ├── Materials/
│   │   ├── Textures/
│   │   ├── Animations/
│   │   ├── Audio/
│   │   ├── Effects/
│   │   └── UI/
│   └── ThirdParty/
├── Docs/
│   ├── GAME_DESIGN.md
│   ├── ARCHITECTURE.md
│   ├── ROADMAP.md
│   ├── CURRENT_TASK.md
│   ├── BALANCING.md
│   ├── DECISIONS.md
│   ├── ASSET_LICENSES.md
│   └── CHANGELOG.md
├── README.md
└── .gitignore
```

This is a proposed structure.

Adjust it if there is a practical reason, but avoid constantly reorganizing the project unnecessarily.

# 48. Documentation Requirements

Because multiple AI assistants will be involved in development, documentation is essential.

Maintain the following files.

## GAME_DESIGN.md

Contains the current approved game vision, gameplay systems, progression philosophy, and planned features.

## ARCHITECTURE.md

Contains the technical architecture, system responsibilities, data flow, and important technical conventions.

## ROADMAP.md

Contains development phases, planned features, priorities, and implementation status.

## CURRENT_TASK.md

Contains the current development objective, relevant files, acceptance criteria, and remaining work.

## BALANCING.md

Contains experience curves, economy formulas, loot rates, progression targets, and balancing decisions.

## DECISIONS.md

Contains important design and technical decisions, their rationale, and unresolved questions.

## ASSET_LICENSES.md

Contains third-party asset sources, licenses, and attribution requirements.

## CHANGELOG.md

Contains completed changes, fixes, additions, and important implementation history.

Documentation must accurately reflect the actual project.

Do not describe planned features as already implemented.

Update relevant documentation when completing significant development tasks.

The documentation should allow another AI assistant to understand the current project without relying on an entire previous conversation.

# 49. AI-Assisted Development Rules

Follow these rules throughout development.

1. Do not attempt to implement the entire game simultaneously.
2. Work on one manageable development objective at a time.
3. Inspect the existing project before modifying files when project access is available.
4. Do not invent existing files, classes, methods, scenes, or configurations.
5. Do not unnecessarily rewrite working systems.
6. Explain significant architecture decisions.
7. Identify potential conflicts with existing systems.
8. Keep code readable and maintainable.
9. Avoid unnecessary complexity.
10. Use meaningful names for files, classes, methods, and variables.
11. Keep balancing values configurable.
12. Separate gameplay logic from presentation where practical.
13. Provide clear Unity Editor instructions.
14. Provide testing instructions.
15. Identify dependencies.
16. Report known bugs, limitations, and unfinished work.
17. Do not claim that code has been tested unless it has actually been tested.
18. Do not claim to have created or modified files without access to those files.
19. Ask for clarification when a decision significantly changes the approved game design.
20. Keep documentation synchronized with implementation.
21. Preserve existing player progression when updating save-related systems.
22. Do not introduce prestige, ascension, rebirths, or mandatory progression resets.
23. Do not silently change approved gameplay requirements.
24. Stop after completing the requested development objective.

If a simpler implementation is sufficient, prefer the simpler implementation.

If a more complex implementation is necessary for scalability or correctness, explain why.

# 50. Code Delivery Requirements

When implementing a feature, provide the following information:

## Feature Overview

Explain what is being implemented and why it is needed.

## Files

Identify which files need to be created or modified.

## Code

Provide complete working code for relevant files when I am manually implementing the changes.

Avoid giving disconnected code fragments without explaining where they belong.

When direct project access is available, make focused changes to the relevant files and summarize them.

## Unity Configuration

Explain exactly how to configure:

- GameObjects.
- Components.
- Inspector fields.
- Prefabs.
- Scenes.
- Layers.
- Tags.
- Input actions.
- Materials.
- References.
- UI elements.

Do not assume I already know the Unity Editor workflow.

## Testing

Provide clear steps for testing the feature.

Explain the expected behavior and common potential problems.

## Completion

Summarize:

- What was implemented.
- What was changed.
- What was tested.
- What remains unfinished.
- Any known limitations.
- The recommended next development task.

# 51. Development Roadmap

The game should be developed in manageable phases.

## Phase 1 — Project Foundation

- Install and configure Unity.
- Create the Unity project.
- Configure rendering.
- Configure Git.
- Establish folder structure.
- Create documentation.
- Configure basic project settings.
- Establish initial scene structure.

## Phase 2 — Core Combat Prototype

- Create a basic 3D arena.
- Create a placeholder player.
- Implement WASD movement.
- Implement camera following.
- Implement mouse aiming.
- Implement a basic pistol.
- Implement shooting.
- Implement damage.
- Implement health.
- Create a basic enemy.
- Implement basic enemy movement.
- Implement enemy attacks.
- Implement enemy death.
- Implement continuous respawning.

## Phase 3 — Economy and Saving

- Implement money.
- Implement enemy rewards.
- Implement basic character experience.
- Implement a basic shop.
- Implement purchasing.
- Implement simple upgrades.
- Implement initial persistent save data.

## Phase 4 — Inventory, Equipment, and Loot

- Implement item definitions.
- Implement equipment instances.
- Implement loot tables.
- Implement item rarity.
- Implement randomized statistics.
- Implement inventory.
- Implement equipment slots.
- Implement item comparison.
- Implement buying and selling.

## Phase 5 — Hybrid Interface

- Implement the combat HUD.
- Implement navigation.
- Implement the inventory interface.
- Implement equipment management.
- Implement shop interfaces.
- Implement management screens.
- Implement basic scene or view switching.

## Phase 6 — Automated Shooting Range

- Implement facility ownership.
- Implement shooting lanes.
- Implement robot ownership.
- Implement weapon assignment.
- Implement target definitions.
- Implement production calculations.
- Implement passive income.
- Implement facility upgrades.
- Implement the management interface.
- Implement an optional visual shooting range.

## Phase 7 — Character Progression

- Implement character levels.
- Implement stat points.
- Implement character statistics.
- Implement skills.
- Implement weapon mastery.
- Implement talent points.
- Implement an initial talent tree.

## Phase 8 — Arenas, Dimensions, and Bosses

- Implement arena definitions.
- Implement arena unlocking.
- Implement dimensional progression.
- Add additional enemy types.
- Implement elite enemies.
- Implement rare enemies.
- Implement minibosses.
- Implement major bosses.
- Implement arena mastery.
- Implement boss mastery.

## Phase 9 — Crafting and Additional Automation

- Implement crafting.
- Implement equipment upgrades.
- Implement salvaging.
- Implement mining.
- Implement manufacturing.
- Implement research.
- Implement additional automation facilities.
- Implement unlockable combat automation.

## Phase 10 — Extended Progression

- Implement pets.
- Implement collections.
- Implement achievements.
- Implement lifetime statistics.
- Implement offline production.
- Implement advanced mastery.
- Implement endless arenas.
- Implement advanced endgame systems.

## Phase 11 — Content, Balancing, and Polish

- Expand dimensions.
- Expand enemies.
- Expand equipment.
- Expand crafting recipes.
- Expand skills.
- Expand research.
- Expand automation.
- Balance the economy.
- Balance progression.
- Improve graphics.
- Add animations.
- Add audio.
- Improve accessibility.
- Optimize performance.
- Fix bugs.
- Improve save reliability.
- Conduct playtesting.

## Phase 12 — Steam Preparation and Release

- Configure builds.
- Configure Steam integration.
- Implement Steam achievements where appropriate.
- Consider Steam Cloud saves.
- Prepare store assets.
- Prepare trailers and screenshots.
- Test installation.
- Test different hardware configurations.
- Prepare release documentation.
- Conduct final testing.

## Phase 13 — Potential Multiplayer Expansion

- Evaluate networking architecture.
- Evaluate save integrity.
- Implement cooperative lobbies.
- Implement synchronized combat.
- Implement cooperative arenas.
- Implement cooperative bosses.
- Evaluate trading and shared economy requirements.
- Conduct multiplayer testing.

The roadmap is subject to refinement.

Do not attempt to implement all phases simultaneously.

# 52. Minimum Playable Prototype

The first playable prototype should be intentionally small.

It should contain:

- One basic 3D arena.
- One controllable player.
- WASD movement.
- Mouse aiming.
- One basic pistol.
- One enemy type.
- Enemy movement.
- Enemy attacks.
- Player health.
- Enemy health.
- Shooting and damage.
- Enemy death.
- Continuous enemy respawning.
- Money rewards.
- A basic money display.
- A simple weapon upgrade or shop.
- Basic saving.

After this core prototype is stable, expand it into the first hybrid vertical slice by adding:

- Basic inventory.
- A small number of weapons.
- Basic loot drops.
- One automated shooting robot.
- Passive income.
- A shooting range management screen.
- One additional arena unlock.

The objective is to prove that active combat and passive automation work together and create an enjoyable progression loop.

Do not prioritize final graphics, hundreds of weapons, advanced research, extensive dimensions, or multiplayer before this foundation is functional.

# 53. Initial Balancing Requirements

All numerical values in this document are preliminary.

Do not treat example values as finalized balancing.

The project should support configurable values for:

- Enemy health.
- Enemy damage.
- Enemy rewards.
- Enemy spawn rates.
- Equipment drop rates.
- Rarity probabilities.
- Weapon damage.
- Fire rates.
- Experience curves.
- Skill progression.
- Arena unlock costs.
- Dimension unlock costs.
- Robot costs.
- Robot efficiency.
- Facility upgrade costs.
- Production rates.
- Crafting requirements.
- Research requirements.
- Offline production.
- Mastery milestones.

Use data-driven balancing rather than scattering hardcoded values throughout scripts.

We should eventually evaluate progression using actual playtesting and economy simulations.

The goal is a substantial, rewarding grind without requiring hundreds of hours of repetitive placeholder content.

# 54. Commercial Development Considerations

The intended release platform is Steam.

The proposed business model is a premium game purchased once.

Do not introduce pay-to-win mechanics, paid randomized loot boxes, or mandatory microtransactions.

Potential future expansions or additional content may be evaluated separately.

The game should eventually support:

- Graphics settings.
- Audio settings.
- Configurable controls.
- Resolution settings.
- Windowed and fullscreen modes.
- Accessibility options.
- Reliable saving.
- Performance optimization.
- Steam achievements.
- Appropriate commercial asset licensing.

The game should be developed as an original commercial product rather than a temporary demonstration.

# 55. Final Game Vision

The player begins with a rusty pistol and access to a small arena.

They fight weak creatures, earn money, collect equipment, and gradually improve their character.

They unlock additional arenas and dimensions containing increasingly powerful enemies and valuable resources.

They develop permanent skills, specialized character builds, extensive talent trees, and increasingly powerful equipment.

They construct automated shooting ranges, mining facilities, manufacturing facilities, research laboratories, mercenary operations, recycling facilities, and dimensional extractors.

Their automated systems continue generating resources while they actively fight enemies or manage other activities.

Over hundreds or potentially thousands of hours, the player develops an enormous collection of equipment, powerful companions, advanced technology, high-level skills, and a massive automated empire.

There are no prestige resets.

There are no ascension resets.

There are no mandatory character resets.

Everything the player accomplishes contributes toward their permanent progression.

The ultimate objective is to become increasingly powerful, master the game's systems, discover rare equipment, conquer difficult dimensions, defeat powerful bosses, and build an increasingly efficient automated operation.

# 56. Your First Assignment

Do not begin implementing the entire game.

First, carefully review this complete game design document.

Provide the following:

1. Your understanding of the game's overall vision.
2. Your understanding of the hybrid active and passive gameplay structure.
3. Your assessment of the project's technical feasibility.
4. Your recommended Unity project setup.
5. Your recommended Unity version and rendering configuration.
6. Your recommended initial architecture.
7. Your recommended approach to large numerical values.
8. Your recommended approach to persistent save data.
9. Your recommended approach to background automation simulation.
10. Your recommended approach to data-driven equipment, enemies, arenas, and progression.
11. Any significant technical concerns or design conflicts.
12. Recommendations for keeping the project manageable for an independent developer using AI.
13. A detailed Phase 1 development plan.
14. A detailed minimum playable prototype plan.
15. Any essential questions that must be answered before development begins.

Be realistic about the project's scope.

Identify features that should be postponed until the core gameplay is proven.

Do not remove major approved features without discussing them with me.

Treat this document as the initial master game vision.

Specific names, numerical values, visual details, implementation methods, and proposed future features may be refined throughout development.

Wait for my approval before beginning implementation.
---
## Phase 7 - Character progression (summary)
Implemented per `PHASE7_PROGRESSION.md` (not yet compiled or run). Upgrade feel targets: early attribute points should be noticeable within a few levels (+7.5% damage per 5 Power points); mid-game skills and talents add distinct build identity; late game stacks pools multiplicatively into very large numbers while soft caps keep speed, attack rate, defense and rarity bounded. Arena philosophy for Phase 8: fixed enemy stats per arena, power grows by earning, old arenas remain useful, nothing is ever reset. Illustrative arena table: arena 1 enemy 100 HP / 5 dmg / 10 money ... arena 8 500,000 HP / 3,000 dmg / 15,000 money.

## Phase 8 world (implemented, unverified)
Eight dimensions (Grasslands playable), eight Grasslands arenas with fixed enemy stats, six enemy species, elite/rare/miniboss classes, per-arena population/respawn/reward upgrades, Arena Mastery to 120, one boss per arena. Full numbers: PHASE8_WORLD.md.

## Phase 11 world
Eight dimensions in sequence (Grasslands 8 arenas, Wasteland 6, Forgotten Sands 7, Frozen Realm 8, Inferno 9, Cyberworld 10, Void 11, Celestial Realm 12), each ending in a ruler boss that opens the next. No prestige or reset. See `PHASE11_WORLD_EXPANSION.md`.
