# Phase 9 - Crafting, Salvaging, Research and Industrial Automation

STATUS: IMPLEMENTED (written), NOT COMPILED, NOT RUN, NOT MEASURED. Nothing below has been verified in Unity yet.

## Systems
- **Materials** (`Industry/Materials.cs`): 8 raw, 9 refined, 8 component (+ Research Data), 7 rarity fragments, 8 boss materials. Stored as whole units + fractional carry, no storage cap, lifetime statistics by source. Unknown ids in a save are preserved.
- **Drops** (`MaterialDrops.cs`, `DropTables`): per-arena-range chances by enemy classification; first / repeat boss drops. World piles merge, cap 60 per arena, can be picked up manually, by magnet or auto-collect.
- **Salvaging** (`SalvageService`): exact preview, atomic, protected items (equipped, locked, robot-assigned) can never be salvaged; Epic+ needs an extra confirmation; yield scales with the Salvaging skill and research.
- **Crafting** (`CraftService`): immediate, never fails; weapon item level capped by unlocked arenas; blueprints gate recipes; rarity crafting path Common..Divine through blueprints from first boss clears.
- **Enhancement** (`EnhanceService`, `EnhancementMath`): rank 0-25 on the same weapon instance, +8 % damage per rank compounded, no failure/destruction, 30 % scrap refund on salvage. Damage multiplier is applied only in `WeaponInstance.Damage`.
- **Production engine** (`ProductionEngine`): one `Advance` is used online (1 s chunks) and offline (60 s chunks): mining, machines (priority order, reserves, shortage tracking), research stations. Settings are captured once per settlement (no retroactive bonuses). Chunk-size approximation: results can differ by small rounding amounts; the self-test allows 1 %.
- **Offline**: `SettleOffline` sets the timestamp first (cannot pay twice), caps by research tier (12/24/48/72/168/336 h), runs from `GameSaveController.ProcessOfflineProduction`. Welcome panel shows an Industry section.
- **Research** (`ResearchData.cs`): 62 nodes in 6 branches (3 marked future/unavailable). Costs paid at start; cancelling refunds everything.
- **Automation** (`Automation.cs`): magnet, auto fire/target/collect/sell/salvage/move, full farming. Sell/salvage act on NEW items only; rules run top-down, Keep wins, Legendary+ never auto-processed; "run on existing" is an explicit confirmed action. Automatic Reload is listed but unavailable (the game has no reload).
- **Save**: version 6, `industry` section; migration 5 -> 6 only adds the section.
- **Skills activated**: salvaging, scavenging, mining, crafting, smithing, manufacturing, research.

## UI
`UI/IndustryPagesView*.cs`: Materials, Salvaging, Crafting (Craft / Enhance / Blueprints), Mining, Manufacturing, Research (tree + queue + stations), Automation (features / rules / activity). New navigation ids `materials`, `automation`.

## Known gaps / honest limitations
- No facility 3D visuals or Blender assets were made (presentation-only; not started).
- Mining/Manufacturing pages are condensed: no separate Facility View or Statistics tab; recipes are chosen per machine; production chains are not drawn as a graph.
- Research tree has no zoom control (scroll both axes only).
- Auto-sell/salvage rules editor uses +/- buttons rather than text fields.
- The balancing report (`IndustrySimulator`) is arithmetic over data tables, not a play simulation.
- Theme.uss was not extended: pages reuse existing `wp-*`, `pg-*`, chip and card classes, so layout may need tuning after first look (1920x1080 no-scroll rule for detail panels is NOT yet checked).
