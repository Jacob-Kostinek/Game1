# Architecture

> Describes the intended architecture. Nothing here is implemented unless CHANGELOG.md says so.

## Stack
Unity 6.7 LTS, URP, C#, Input System, UI Toolkit (menus) and TextMeshPro (floating numbers), Newtonsoft JSON for saves.

## Principles
- Plain C# classes for rules (damage, economy, production, progression). No Unity dependencies where practical, so they can be tested.
- MonoBehaviours for input, physics, rendering, and presentation.
- One centralized Bootstrap creates and connects systems. Avoid scattering singletons.
- Events drive UI updates; UI never owns game state.
- ScriptableObjects define static data (weapons, enemies, arenas, balancing). Each has a permanent, unique ID that is never reused.
- Owned items are separate runtime instances (unique ID, rolled stats, assignment: player / robot / storage), saved separately from definitions.
- Automation is simulated from rates (time-to-kill, reloads, respawn), not by simulating bullets. Online and offline use the same code. Visuals only display the result.

## Numbers
- `double` for money, damage, health, production; `long` for XP and kill counts.
- Known limits: `double` has about 15–16 significant digits, so very small amounts can be lost when added to huge balances. Never use floating-point equality in economy validation. Revisit exact integer or big-number types if the economy needs them.
- All number formatting is centralized.

## Saving
Versioned JSON, written to a temp file then swapped in, with rotating backups. Migrations per version. Offline reward and the new timestamp are saved together so rewards cannot be claimed twice.

## Balancing profiles
Development (extreme acceleration), Playtesting (accelerated, representative), Production (intended). Selected by data/config, not code branches.

## Developer tools
Cheat/testing tools (add money, XP, levels, items, spawn enemies, unlock content, simulate offline time, change sim speed, test large numbers and save migrations) are added incrementally and compiled out of release builds.

## Folder layout
See Assets/Game/ (Scripts by system, Scenes, Prefabs, Data, Models, Materials, Textures, Animations, Audio, Effects, UI) and Assets/ThirdParty/.

## Implemented so far (keep this section accurate)
- `Bootstrap` MonoBehaviour (Assets/Game/Scripts/Core/Bootstrap.cs, namespace `InfinityForge.Core`): loads the Arena scene. It is the future place where core systems are created and connected.
- Player (Assets/Game/Scripts/Player, namespace `InfinityForge.Player`): `PlayerController` (input + aiming, exposes `AimDirection`), `MovementMath` (pure rule), `PlayerMovementConfig` (ScriptableObject data), `FollowCamera` (presentation).
- Combat (Assets/Game/Scripts/Combat, namespace `InfinityForge.Combat`): `Health` (plain C# rule: Max/Current/Damaged/Died), `Damageable` (MonoBehaviour wrapper; anything hurtable carries one).
- Weapons (Assets/Game/Scripts/Weapons, namespace `InfinityForge.Weapons`): `WeaponDefinition`/`WeaponInstance` (data per weapon; the old prototype `WeaponConfig` was removed in V2.0), `WeaponController` (trigger input -> shots), `FireRateLimiter` (pure rule), `Bullet` (projectile; prefab must have no collider; damages the first `Damageable` it sweeps into). Weapon is assigned directly for now; the equipment system will replace that.
- Player death: `PlayerDeathHandler` listens to the player's `Health.Died`, sets `PlayerController.InputEnabled=false`, waits `RespawnConfig.respawnDelaySeconds`, teleports to a respawn point, restores health.
- `EnemySpawner` (+ `EnemySpawnerConfig`) tracks pending spawn times and subscribes to each spawned enemy's `Health.Died` to schedule replacements.
- Progression (Assets/Game/Scripts/Progression, namespace `InfinityForge.Progression`): `CharacterStat` (enum), `CharacterUpgradeDefinition` (ScriptableObject with permanent id, base cost, cost growth, bonus per level, max level), `CharacterUpgrades` (plain C#: levels by id, purchase through the Wallet, additive multipliers), `PlayerCharacterUpgrades` (scene wrapper). `WeaponController` multiplies the equipped weapon's damage and fire rate by these character multipliers; weapons themselves know nothing about them. Per-weapon upgrades will live on weapon instances, and robots will not read character upgrades.
- `PlayerController` input uses a block counter: `BlockInput()` / `UnblockInput()` (death, menus, shop).
- `DebugUpgradeShop` (UI, temporary IMGUI, key B). It does not block movement; it sets `UiPointer.IsOverUi` (Utilities) while the mouse is over the panel, and `WeaponController` does not fire while that is true.
- Saving (Assets/Game/Scripts/Saving, namespace `InfinityForge.Saving`): `SaveData` (versioned plain data: money, character upgrade levels by id, last-saved time), `SaveMigration` (version-by-version upgrades), `SaveService` (plain C#: temp-file write with read-back check, atomic swap, rotating `.bakN` backups made at most every `backupMinIntervalSeconds`, load with backup fallback, quarantine of unreadable files, never deletes progression), `SaveConfig` (ScriptableObject), `GameSaveController` (loads on start, autosaves on an interval and on quit; blocks saving if the save is from a newer game version). Saves live in `Application.persistentDataPath`. Serialization uses Newtonsoft.Json (`com.unity.nuget.newtonsoft-json`). Unknown upgrade ids in a save are preserved. Dev tool `DevSaveHotkeys` (F5 save, F9 delete saves) is Editor/development only.
- Character level: `CharacterLevel` (plain C#) stores `long` total XP and derives level/progress from an `ILevelCurve` (`LevelCurveConfig` ScriptableObject: XP to next level = baseXp * growth^(level-1), max level). Because the level is derived, changing the curve never loses progress. `PlayerCharacterLevel` is the scene wrapper; enemies grant `EnemyConfig.xpReward`. Levels have no gameplay effect yet.
- Economy (Assets/Game/Scripts/Economy, namespace `InfinityForge.Economy`): `Wallet` (plain C# rule: Balance, CanAfford, Add, TrySpend, Changed event), `PlayerWallet` (scene wrapper on the Player). Enemies pay `EnemyConfig.moneyReward` to the player's wallet when they die.
- Utilities (Assets/Game/Scripts/Utilities, namespace `InfinityForge.Utilities`): `NumberFormatter` (the single place numbers become display text); `DevMoneyHotkey` (F2 adds money; Editor/development builds only).
- Enemies (Assets/Game/Scripts/Enemies, namespace `InfinityForge.Enemies`): `EnemyConfig` (data), `EnemyController` (chase + melee; finds `PlayerController` if no target is set; no pathfinding yet).
- UI (temporary): `DebugHealthLabel` draws player health with IMGUI; to be replaced by the real HUD.
- Input: Input System, actions created in code for now (WASD/arrows, mouse position).
- Scenes: `Bootstrap` (build index 0), `Arena` (index 1).
Everything else in this document is still planned.

## Weapon data (Task 4.1)
- `WeaponDefinition` (ScriptableObject, permanent string id) is the template of a weapon type. `WeaponInstance` is one generated weapon (GUID id, definition id, rarity, item level, rolled damage and shots/s, roll qualities). Instances are immutable: rolled values stay permanently attached to the weapon.
- `WeaponGenerator` (plain C#) = definition base x item level multiplier x rarity roll multiplier. Randomness comes from `IRandomSource` so it can be tested with a fixed seed.
- Rarity and item level are independent. Item level scales exponentially (damage x1.10 per level, fire rate x1.01 per level); rarity only adds a bounded roll multiplier. Adjacent rarity roll ranges overlap. The config warns if they do not.
- Character training and future per-weapon upgrades are applied on top of the rolled values and never modify the instance's rolls. (The old prototype `WeaponConfig` was replaced by equipped instances in Task 4.3 and deleted in V2.0.)
- Future extension points (not built): more rolled stats (crit, magazine, reload, elemental), upgrade level, special attributes, lock flag, robot assignment, arena loot tables (they will choose rarity weights/item levels and call the generator).
- `WeaponInstance` has one constructor with matching parameter names so Newtonsoft can load it in Task 4.5.

## Loot and inventory (Task 4.2)
- Drop flow: `EnemyController.OnDied` -> `LootSpawner.TryDrop(enemyConfig.lootTable, position)` -> chance roll -> `LootTableConfig.PickDefinition` -> `WeaponGenerator.GenerateRandom` -> `LootPickup` cube in the world -> player walks close -> `WeaponInventory.TryAdd`.
- One `LootSpawner` per scene owns the random source and the generator (avoids identical random seeds per enemy).
- `WeaponCatalog` is the single place that maps stored ids back to definitions and rarity colors; saves (4.5) and equipping (4.3) will use it.
- `WeaponInventory` is plain C# (capacity, add/remove/find by weapon id, Changed event). `PlayerInventory` is the scene wrapper.
- `UiPointer.ReportOver()`: any temporary panel calls it every frame while the mouse is over it; `IsOverUi` stays true for about one frame.
- Pickups are collected by distance (no physics collider). Auto loot as an unlockable feature, loot filters, and salvage come later.

## Equipment (Task 4.3)
- Three layers of numbers: (1) the instance's rolled values (permanent, immutable), (2) `WeaponStats.FromInstance` = base stats with the definition's bullet speed and range, (3) effective stats = `WeaponStats.WithMultipliers(characterDamage, characterFireRate)`, built fresh each time by `WeaponController`. Bonuses cannot stack or modify the weapon because each calculation starts from the base values.
- `EquipmentSlots` holds the equipped weapon outside the inventory list, so an equipped weapon cannot be sold or assigned elsewhere. `WeaponEquipper.TryEquip` removes the chosen weapon first, then returns the old one to the inventory (works when full), and rolls back on failure. Weapon ids stay unique.
- `WeaponController` owns the `FireRateLimiter`; changing weapons never resets or bypasses the cooldown.
- UI principles (director, 2026-12-27): UI presentation is separate from gameplay logic; comparison and stat rules live in plain C# (`WeaponComparison`, `WeaponStats`); shared colors/scale in `UiTheme`, rarity colors in the Weapon Generation Config; placeholder models and icons must be easy to replace; support different resolutions. Final UI is one 3D arena plus a collapsible management sidebar (UI Toolkit, Phase 5). A visual development milestone follows Phase 6.

## Selling and locking (Task 4.4)
- `ItemLocks` stores locked weapon ids. A lock belongs to the weapon instance id for its whole lifetime, not to the rolled stats and not to a place (inventory, equipped slot, later robots). Equipping/unequipping never changes it. Locks do not block equipping, upgrading or robot assignment.
- Every future system that removes weapons (manual/auto/bulk selling, salvaging, destruction) must check `ItemLocks.IsLocked`. `WeaponSeller.TrySell` is the only selling path and automatic/bulk selling must call it.
- `WeaponSeller` removes the weapon before paying, so repeated requests cannot pay twice. The equipped weapon is refused because it is outside the inventory.
- Sell value = `SellValueConfig.baseValues[rarity] x itemLevelGrowth^(level-1)`, rounded. Later roll quality and weapon upgrades may add to it (not implemented).
- IMGUI note: temporary panels queue button actions and apply them in `Update` so the control list never changes between Layout and Repaint.
- Other uses of a weapon (salvage for materials, robot assignment for passive income) are planned; selling is one part of the economy.

## Saving weapons (Task 4.5)
- Saves store each weapon's exact rolled values (not a recipe), so rebalancing never changes owned weapons. Rarity is saved as its permanent integer.
- The equipped weapon is saved separately from the inventory list; load rejects duplicate ids so a weapon can never exist twice.
- Nothing is silently discarded: unloadable weapon entries are preserved in the save (`preservedWeapons`) and retried on later loads (for example when a newer game version knows the weapon type).
- Locks are saved as a list of weapon ids and restored for any id; only ids of existing weapons are written back.
- The whole game state is still one atomic file write with verification and backups, so money, weapons and locks stay consistent (selling can never save the money without the weapon removal).

## Interface architecture (Phase 5)
- Technology: UI Toolkit for the HUD, sidebar, inventory, character, shops, automation, research and all management pages. World-space elements (floating damage numbers, enemy health bars) may use other Unity UI technologies where better suited.
- Files: layout in UXML (`Assets/Game/UI/UXML`), look in one shared stylesheet (`Assets/Game/UI/USS/Theme.uss`), code in `Scripts/UI`. Colors, text sizes and spacing live only in `Theme.uss` as variables on the `.theme` class (applied to every document root by `UiToolkitSetup`). Rarity colors come from the Weapon Generation Config and are applied by code.
- Views only present state: `HudView` reads existing gameplay objects each frame and updates elements only when a value changed. No gameplay calculation lives in UI code. Reusable parts: `StatBarView` (any `.bar` element), later list rows and tooltips.
- Resolution: PanelSettings uses Scale With Screen Size, reference 1920x1080, so layouts are authored once and scale to other sizes and aspect ratios.
- Input safety: display-only layers ignore the mouse; interactive documents get a `UiToolkitPointerGate` which reports to `UiPointer` so the weapon never fires through the interface. Keyboard shortcuts stay in input code, independent of any panel.
- Numbers: all displayed money, health and XP use `NumberFormatter` (compatible with the large-number economy).
- Navigation (5.2) must be data-driven: pages are registered in a list so adding a future page (skills, marketplace, research, ...) needs a new page definition, not changes to the navigation code. Opening a page must not pause passive income or automation; combat behavior is decided per page later.
- Reusable tooltips are planned with the first screens that need them (5.2/5.3).

## Navigation and combat pause (Task 5.2)
- Data: `NavigationConfig` lists the pages. Adding a page = a new `PageDefinition` entry (plus its UXML and code); the navigation code is not changed. Categories: Gameplay, Character, Economy, Automation, Progress, General (enum values are permanent).
- Rules vs presentation: `NavigationState` (plain C#) holds the open page and sidebar state; `NavigationController` owns it and the key handling; `NavigationView` (sidebar) and `PageHost` (page area) only display it. Page content code subscribes to `PageHost.PageOpened/PageClosed` (used from 5.3).
- Unlocking: the navigation asks `IPageAvailability`. The default reads `startsLocked`/`lockedHint` from the data; real progression rules later implement the interface and call `NavigationController.SetAvailabilityProvider`. Locked pages stay visible, greyed, with the reason as a tooltip.
- Many pages: the sidebar list scrolls and each category can be folded by clicking its heading.
- Combat pause: `CombatPause.Push/Pop` (counter, never Time.timeScale). Opening a page with `PauseCombat` (the default) stops player movement and shooting, enemy movement and attacks, enemy spawning and bullets. Passive income, future facility automation, saving and the UI are unaffected. With only the sidebar visible (no page) combat runs normally. The player respawn timer keeps counting. Pages can opt into `ContinueCombat` for later auto-farming.
- Tooltips: one `TooltipController` per UI document; any view calls `Register(element, () => text)`.
- Keys: Tab = sidebar, Escape = close page; per-page shortcuts are data (none set yet, B and I still belong to the temporary panels until 5.3/5.4).

## Inventory page (Task 5.3)
- `InventoryPageView` binds to `InventoryPage.uxml` when `PageHost` opens the page (`PageOpened`) and refreshes (once per frame, only when something changed) when the inventory, locks or equipment raise `Changed`. It forwards clicks to existing rules: `PlayerEquipment.TryEquip` (WeaponEquipper), `PlayerWeaponTrading.TrySell` (WeaponSeller), `ItemLocks`, `SaleConfirmation`, `InventorySorter`. It never calculates gameplay.
- Stats shown are base stats (`WeaponStats`). Character training is shown separately on the equipped card via `WeaponController.EffectiveStats` and is never applied to a weapon.
- Roll quality = average of damage and fire rate roll quality, each inside the weapon's rarity range. "Newest" order is inventory order (an unequipped weapon counts as newly added).
- Sorting only changes the displayed order. Sort choice is page state and is not saved yet.
- Expandable: the page layout (UXML) is a left column (equipment and list) and a right column (details/actions); future armor, accessories, secondary weapon, upgrade, salvage and robot-assignment sections are added as new elements or sections there, using the shared styles (`card`, `button`, `chip`, `stat-row`).

## Character page (Task 5.4)
- `CharacterPageView` binds to `CharacterPage.uxml` when the "character" page opens. Upgrade cards are created from `PlayerCharacterUpgrades.Definitions`, so adding an upgrade asset adds a card. Category grouping (Combat, Survival, Economy, Utility) and bulk buying can be added later around the card list without touching purchase rules.
- Rules reused, never duplicated: `CharacterUpgrades.TryPurchase/CanPurchase/NextCost`, `WeaponController.DamageMultiplier/FireRateMultiplier/EffectiveStats`, `PlayerEquipment.BaseStats`, `CharacterLevel`.
- The page redraws when upgrades, wallet or equipment raise `Changed`, and when a cheap signature (money, XP, health) changes while it is open.
- Training is character-wide and not applied to robots; per-weapon upgrades will be a separate, cheaper system attached to weapon instances.

## Save management, settings and page states (Task 5.5)
- `GameSaveController` is the only code that touches the save service from the UI. `SavePageView` asks it to save, reload or delete and shows the returned `SaveActionResult`. Reload order: read and check the file, then clear the live state, then apply. Locks, inventory, equipment (starter weapon), upgrades and preserved weapons are cleared; money and XP are set from the save.
- Reload does not restore health, position, enemies or ground loot (not saved).
- `PageAvailability.State` is `Available`, `Locked` or `ComingSoon`. `IsUnlocked` is false only for `Locked`. `DataPageAvailability` reads `comingSoon` first, then `startsLocked`; future progression systems replace it through `IPageAvailability` and return `Locked` with a reason. Coming Soon is data only (`PageDefinition.comingSoon`) because those features have no requirement to unlock.
- Settings: `SettingsRow.Create(label, description, control)` is the single way to add a setting row; real settings will also need a settings service for storage and applying values.

## Shooting range production core (Task 6.1)
- `Scripts/Automation`: `TargetDefinition`/`TargetCatalog` (data), `ProductionCalculator` (the only production formula), `ProductionResult`, `ProductionModifiers`, `TargetRanking`. Plain C#, no scene or save dependencies, so the simulation can run with or without the visual range and while the arena is paused.
- Future mechanics extend the calculator in one place: reload (time added to the shot cycle), critical hits (expected damage per shot), weapon upgrades, robot bonuses and facility upgrades (through `ProductionModifiers`). Robot accuracy comes from the robot (Task 6.2); character training is never passed in.
- Production is a rate (money per second). Runtime (6.4) and offline (6.5) will accumulate `MoneyOver(seconds)` and settle before any change that alters the rate.
- Dev tools (`ProductionSelfTest`, `DevRangeHotkeys`) are compiled only in the Editor and development builds.

## Shooting range facility and save v3 (Task 6.2)
- `Automation/ShootingRangeFacility` (plain C#): all facility rules. Takes a `Wallet` per call, never holds one. `RangeResult` says why a request failed. `ExportState` / `RestoreState` use `FacilityState` (plain data); `Saving/ShootingRangeSaveMapper` converts it to `SavedShootingRange`.
- `PlayerShootingRange` (MonoBehaviour on Player) wires facility, wallet, character level and `ShootingRangeConfig`. The page UI (6.6) will call its methods only.
- `GameSaveController` captures/restores the range after the weapons; a restore failure blocks saving (never overwrite a save we could not read). Without the component, the saved section is preserved unchanged.
- Page availability: `CompositePageAvailability` (per-page providers + data fallback) installed by `PageAvailabilityHub`; `ShootingRangeAvailability` gives the level lock.
- `ProductionCalculator` takes target armor (min 1 damage per hit).

## Robot weapon assignment (Task 6.3)
- Weapons on robots live in `RangeRobot.Weapon` (the same immutable `WeaponInstance`). Ownership is exactly one of: inventory list, equipped slot, robot. `ShootingRangeFacility.TryAssign/TryUnassign` are the only way to move a weapon between inventory and robot; they take the `WeaponInventory` and `EquipmentSlots` as arguments and check everything before changing anything.
- `WeaponInventory.TrySwap` replaces a weapon in place (atomic swap, no capacity needed).
- `PlayerShootingRange` wraps assign/unassign for the UI. `PlayerWeaponTrading` passes an "is on a robot" check to `WeaponSeller`.
- Saving: `SavedRangeRobot.weapon` (optional). `ShootingRangeSaveMapper.FromSaved(saved, definitionExists, usedWeaponIds, unloadable)` validates robot weapons against the ids already loaded; `GameSaveController` shares one id set between inventory, equipment and robots and keeps unloadable weapons in `preservedWeapons`.

## Passive income runtime (Task 6.4)
- `Automation/RangeProduction` (plain C#) owns income: cached rate, pending money, payout timer, `RangeStatistics`, UTC settle time. Inputs are injected (facility, target lookup, wallet, clock, UTC clock) so tests use a fake clock. `PlayerShootingRange` creates it lazily (`Production`), ticks it in `Update`, and exposes `FlushProduction()`.
- Settle-before-change works through the facility's `Changed` event: the handler accrues elapsed time with the cached OLD rate, then recomputes the rate.
- `GameSaveController.SaveNow` flushes before reading the wallet; the range section stores the snapshot (`ProductionSnapshot`: remainder, last settled UTC, lifetime earnings); loading calls `ImportSnapshot`, which restarts the runtime clock.
- `IPassiveIncomeSource` (implemented by `PlayerShootingRange`) is what `HudView` sums for the income line.

## Offline production (Task 6.5)
- `OfflineProductionCalculator` (pure maths), `RangeProduction.SettleOffline()` (applies it), `OfflineStartup.Run(production, commit)` (settle then commit through a save callback) and `OfflineAwardSession` (committed / acknowledged flags, `OfflineSummary` for the UI). All plain C#.
- `GameSaveController.LoadGame` -> `ProcessOfflineProduction()` (once) -> `SaveNow()` as the commit; `SaveNow` marks the session committed on any later success. `ReloadLastSave` never calls it.
- `OfflineWelcomeView` polls `GameSaveController.OfflineSession` and builds the panel on the HUD document; it only reads.
- Offline cap and efficiency live in `RangeSettings` (from the config asset), so permanent upgrades can later change them without touching the engine.

## Shooting Range management page (Task 6.6)
- `RangeProjection` (Automation, plain C#, read-only): `Income(weapon, accuracy, target)`, `Compare` (difference + optional percent), `AssignableWeapons`, `RankWeapons` (income order or `InventorySorter`), `EvaluateTargets` (best unlocked target), `Summarize` (overview counts from `RangeProduction.GetRobotMoneyPerSecond`), `PreviewBuyLane/Robot`.
- `ShootingRangePageView` (UI): a page view on the PageHost object, `pageId = "shooting_range"`. Binds on first open. Subscribes to range, inventory, lock and equipment changes only while open and sets a dirty flag. Dirty = rebuild robot cards and the picker; otherwise only `UpdateLive` (numbers and button states) runs every 0.25 s. All actions go through `PlayerShootingRange`. Layout: `UI/UXML/ShootingRangePage.uxml`.

## Shooting Range page layout (Task 6.7A)
- `ShootingRangePage.uxml` has fixed regions: status line, locked card, a pinned overview row (tiles built in code), a tab bar, and three tab bodies (Robots split panel, Upgrades placeholder, Expansion). The Robots tab: `range-left` (robot list ScrollView) and `range-right` (title, pinned summary, action buttons, picker controls, content ScrollView).
- `ShootingRangePageView`: `UpdateLive` (4x/s) only writes changed text and button states. `RebuildAll` (on dirty) rebuilds only the visible tab's lists and keeps selection, mode, sort and scroll offsets. A GeometryChanged callback switches the right panel to a drawer below 1000 px.
- `NavigationController.RegisterEscapeHandler(Func<bool>)`: pages register inner-layer handlers; Escape asks the newest first and closes the page only if none consumed it.
- `HudView.UpdateVisibility` hides `hud-root` while `NavigationState.CurrentPageStopsCombat`.

## Facility upgrades (Task 6.7B)
- Data: `UpgradeDefinition` (serializable, on `ShootingRangeConfig.upgrades`) -> `RangeSettings.Upgrades` (sanitized copies, one per id and per kind, plus `AccuracyCap`, `MinRespawnFraction`).
- Rules: `FacilityUpgrades` (levels by id, costs, `EffectAt`, `Modifiers`, `ModifiersAfterPurchase`, `PreviewBuy`, export/restore). `ShootingRangeFacility` owns it: `Upgrades`, `MaxLanes`, `MaxRobots`, `BaseAccuracy`, `EffectiveAccuracy`, `Modifiers`, `TryBuyUpgrade`.
- Production: `RangeProduction.GetRobotMoneyPerSecond` -> `RangeProjection.Income(weapon, facility, target)` -> `ProductionCalculator` with `facility.Modifiers`. Offline production multiplies the same rate. `RangeProjection.TotalIncome` / `PreviewUpgrade` give before/after without changing anything.
- Saving: `FacilityState.UpgradeLevels` <-> `SavedShootingRange.upgrades` (optional list) via `ShootingRangeSaveMapper`.
- UI: Upgrades tab cards are generated from the definitions in `ShootingRangePageView`.

## Shared comparison styles (Task 6.7B)
- `StatComparison` (UI, pure rules) + Theme.uss classes `delta--better / delta--worse / delta--same`. Every page that shows a before/after change uses it. `UiColors.Readable` for rarity text colours.

## Range View (Task 6.8)
- `Scripts/RangeView` (namespace `InfinityForge.RangeView`): `RangeViewSettings` (serialized on the Shooting Range page), `RangeViewLogic` (pure: `RangeViewPaging`, `TargetLook`, `LaneVisualParams`, `LaneCycle`), `RangeViewScene` (builds the pooled placeholder objects far from the arena, own camera -> RenderTexture, Show / Hide / Refresh / Tick), `RangeViewSelfTest`.
- `UI/RangeViewTab`: the tab's UI (picture, Previous / Next, zoom, lane list). `ShootingRangePageView` only creates it, calls Refresh when the page is dirty and Tick each frame, and shows / hides it with the tab.
- Data flow is one way: facility (read) -> `RangeProjection.Evaluate` (read-only) -> `LaneVisualParams` -> `LaneCycle` -> objects. Nothing flows back. Economy code does not know the view exists.

## UI layout rules (learned from the inventory overlap bug)
1. UI Toolkit shrinks every flex item by default. A fixed section (header, card, chip row, button row) must be `no-shrink` (flex-shrink 0). A long list must use `flex-basis: 0; flex-grow: 1; min-height: <something>` so its content size never competes with the sections around it.
2. A class meant for a horizontal row (flex-basis 0, flex-grow 1 such as `.wrap-title`) must not be used inside a vertical container, where it can collapse the height.
3. Only intended areas scroll (ScrollView). Page panels clip overflow rather than letting it paint over neighbours.
4. Text that can be long (names, notes) wraps (`white-space: normal`) and sits in an element that may shrink in width (`min-width: 0`), next to a `no-shrink` element for the short value.
5. Narrow windows (< 1000 px page width) switch pages to a stacked layout with the `--narrow` class.



## Visual foundation (V1.1)
- `Scripts/StyleLab` (namespace `InfinityForge.StyleLab`) is isolated from gameplay: nothing in Combat/Economy/Saving/Automation references it. Dev tools are `#if UNITY_EDITOR || DEBUG`.
- **Visual Profile** (`VisualProfile` ScriptableObject, `Data/Visual/`) = palette + lighting + atmosphere + shader switches + post-processing. `ProfileApplier` pushes it to the scene and to GLOBAL shader properties (`_IF_Faceting`, `_IF_ToonBands`, `_IF_RimStrength`, `_IF_EmissionScale`, `_IF_OutlineWidth`, `_IF_OutlineStrength`), restores everything on `Reset()`/disable.
- **Shaders**: `InfinityForge/Stylized` (flat facets, optional toon bands, rim, emission; main light + ambient + shadows + fog; per-material `_BaseColor`, `_EmissionColor`, `_SpecColor.a` = rim amount) and `InfinityForge/Outline` (inverted hull in an extra material slot). Both only read globals. `StyleMaterialFactory` falls back to URP/Lit.
- **VisualIntensity**: the single place later effect systems must read particle density, bloom, shake, flashing, damage number visibility, outline strength, UI scale and colour mode from. No UI yet.
- **Measurement**: `DevVisualTools` (overlay + baseline recorder, reports in `StyleLab/Baselines/`), `CaptureTool` (PNGs in git-ignored `StyleLab/Captures/`), `Tools/StyleLab/make_contact_sheet.py`.


## Style Lab content (V1.2)
- `StyleLabStage` builds everything at runtime under one root (materials via `LabMaterials`, shared meshes via `LabMeshes`): `LabEnvironments` (two roots toggled with SetActive), `LabSimulation` (one loop for all enemies/loot/player; no per-enemy MonoBehaviours), `LabEffects` (fixed-capacity `FxPool`s stepped by one loop, drop-on-full), `LabLoot`/`LabModels` (procedural primitives).
- Determinism: one seed (`LabEnvironments.Seed`), 60 Hz fixed step with an accumulator, `Reset()` restores t=0. Style switching only changes global shader properties/profile, never object placement.
- `ProfileApplier` holds an environment base look; `UseProfileLighting` false means all styles share the environment's lighting.
- Nothing in StyleLab is referenced by gameplay code; the only gameplay types it reads are in `DevVisualTools` (object counts).


## Style Lab V1.3 additions
- `Scripts/StyleLab/UIBoards/` (dev only, `#if UNITY_EDITOR || DEBUG`): `BoardTheme` (palette + fonts + icon style), `IconLibrary`, `BoardKit` (widget builders), `BoardPages` + `MockData` (pages), `UIBoardsStage` (UIDocument host). Scene `StyleLabUI.unity` built by `UIBoardsBuilder`.
- `Scripts/StyleLab/PaletteBoards.cs`: `PaletteBoardStage` reuses `LabMaterials`, `LabModels`, `LabLoot`, `ProfileApplier`; scene `StyleLabPalettes.unity` built by `StyleLabBuilder.BuildPaletteBoards`.
- Faceted Natural: `_IF_SMOOTH` keyword, `_IF_SmoothCharacters`, `_IF_OutlineSpecialStrength` globals; `LabOutlinePart`/`LabActor.SetOutline` for ordinary vs selected outlines.
- Nothing in the production game references these classes.


## Camera Lab (V1.4)
- `Scripts/StyleLab/CameraLab/` (dev only): `CameraSettings`/`CameraProfile`/`CameraPresets` (data), `CameraLabRig` (plain class; pose computed in LateUpdate, shake applied after the aim ray is taken), `CameraLabAim`/`LabCollision` (aim strategies and cylinder ray tests), `AimRecorder`, `CameraLabStage`.
- `LabSimulation` manual-aim API: `ManualAim`, `AimPoint`, `FireHeld`, `FlatBullets`, `IntendedEnemy`, `HighlightEnemy`, `FireRateMultiplier`, `SetStaticLayout`, `TryGetEnemy`, `ShotResolved(LabShot)`. Shots are resolved analytically at fire time; visual tracer only.
- Production `FollowCamera`/`PlayerController.Aim` are not referenced by the lab. Future production camera = a small `CameraProfile`-driven follow camera plus player preferences (not built).


### Camera Lab shot resolution (V1.4 closeout)
`LabSimulation.RaycastShot(origin, dir, range, results)` fills a list of `LabRayHit` (enemy or obstacle, distance, point, normal) sorted nearest-first. `FireManual` applies the ordinary-projectile rule (first entry stops the bullet; an obstacle impact only spawns sparks). Future weapon behaviours are consumers of the same list (pierce = continue past entries, ricochet = re-cast from point with a reflected direction, explosive/area/chain = search from point/index). `LabObstacle` = vertical cylinder or AABB box. The production game has no such system yet; adopting collider aiming and projectile collision in production is a separate approved task.


## Dev tools and release safety (V2.0)
Dev code is wrapped in `#if UNITY_EDITOR || DEBUG`; `Editor/ReleaseBuildGuard.cs` strips `DevTools` scene objects from non-development builds and blocks release builds that include `Scenes/Dev` scenes. See DEV_TOOLS.md.

## Production visual foundation (V2.1)
- `Scripts/Visual/` (`InfinityForge.Visual`): `VisualProfile` (data), `ProfileApplier` (sets global shader properties, scene lighting, runtime bloom/vignette volume), `VisualIntensity` (accessibility multipliers), `StyleMaterialFactory` (creates InfinityForge materials with URP Lit fallback), `SceneVisuals` (per-scene component that owns a ProfileApplier and applies a profile; `Apply(profile)` can switch profiles at runtime, e.g. per dimension).
- Shaders `InfinityForge/Stylized` and `/Outline` are referenced by production materials in `Materials/Visual/` (so they ship in builds); the old lab reference materials remain as a safety net.
- Arena: `Visuals` object (SceneVisuals) + profile `Data/Visual/Production/Arena_FacetedNatural.asset`. Lab scenes (Style Lab, Palette, UI Boards, Camera Lab) still use the same classes through `using InfinityForge.Visual;`.
- Editor tooling: `Editor/VisualFoundationTools.cs` (apply/revert).

## Production camera (V2.4)
- `Player/FollowCamera`: C1 Tactical pose from pitch/distance/FOV, zoom multiplier smoothed, wheel gated by `UiPointer` + `CombatPause`. `PlayerController.Aim` still raycasts through `Camera.main`, so it follows the camera automatically.
- `Player/PlayerGroundRing`: runtime-built annulus mesh, not parented to the player (does not rotate with aim), placed at the capsule bottom + 4 cm.

## Aiming and projectiles (V2.5)
- `PlayerController.Aim` -> chest-plane `AimPoint` + flat `AimDirection`. `WeaponController.Fire` -> origin (ground + muzzle height), direction via `ComputeDirection`, `Bullet.Launch(..., spawnSweepFrom)`. `Bullet.Update` -> `ProjectileHitQuery.Query` (sorted hits) -> first valid hit.



## Asset pipeline (V2.2)
- `SourceAssets/Blender/` (outside Assets): `lib/if_geo.py` pure geometry, `lib/if_pipeline.py` pipeline core, `lib/if_bpy.py` the only bpy code, `lib/kit_env.py` asset definitions, `scripts/` entry points, `pipeline_config.json`. Output: `.blend` in `SourceAssets/Blender/blend/`, FBX + `.asset.json` sidecar in `Assets/Game/Models/Generated/`.
- Unity: `Scripts/Editor/AssetPipeline/` (runner, importer, materials, prefab builder, validator, window, preview builder). Runtime: `InfinityForge.EnvironmentKit.GeneratedAssetInfo` (metadata only). Dev: `AssetPreviewController` (`UNITY_EDITOR || DEBUG`, object under `DevTools`).
- Read-only production hooks for tools: `WeaponController.GetShotPreview`, `Bullet.Radius`; dev guard `GameSaveController.BlockSavingForThisSession`.
- Details: Docs/ASSET_PIPELINE.md and Docs/ASSET_STANDARDS.md.

## Presentation services (V2.6)
`Scripts/Presentation/`. One hidden `PresentationServices` object is created at runtime (`PresentationRoot`) and hosts `EffectsService`, `DamageNumbers`, `LootVisuals` and (dev only) `PresentationDiagnostics`. Gameplay raises one-way `PresentationEvents` (shot, impact, damage applied, loot dropped/collected); services listen. Data: `PresentationLibrary` (optional asset, code defaults otherwise), `VisualPreferences` in its own JSON file via `VisualPreferencesStore`. `PresentationRoot.ApplyPreferences` pushes camera zoom/wheel, ground ring and `VisualIntensity` values into the existing systems. The Settings page edits the preferences live. See `V2_6_PRESENTATION.md`.

## Benchmarks (V2.7)
`Scripts/Benchmarks/` (namespace `InfinityForge.Benchmarks`, no asmdef). Dev-only (`UNITY_EDITOR || DEBUG`): `ArenaBenchmark` (runner and IMGUI panel, DontDestroyOnLoad object created at runtime), `BenchmarkScenarios`, `BenchmarkSelfTest`, `RegressionSuite`. Always compiled: `BenchmarkData` (`FrameStats`, `BenchmarkResult`, `BenchmarkReport`), `ReleaseFrameLogger` (inert without `-ifFrameLog`). The tool only calls public dev hooks on gameplay classes and reads presentation counters; gameplay never references it (except `DevRangeHotkeys` calling `RegressionSuite`).

## Production UI (V3)
- `Theme.uss`: P2 tokens on `.theme`; component classes at the bottom. Fonts via `-unity-font` (Barlow Regular body, SemiBold emphasis, Condensed Bold/SemiBold headings).
- `Scripts/UI/Kit/`: `UiIcons`/`UiIcon` (Painter2D icon set), `UiKit` (button/chip/card/empty/locked/search/key-value factories, `UiTabs`, `CurrencyDisplay`, `UpgradeCard`), `UiTextFocus` (typing suppresses shortcuts), `InventoryViewFilter` (pure).
- `Scripts/UI/Notifications/`: `NotificationQueue` (pure rules: merge, priority, max visible), `UiOverlay` (runtime host: toasts + modal dialog; subscribes to `CharacterLevel.LevelUp`, `PresentationEvents.LootCollected/InventoryFull`, `GameSaveController.StateChanged`; pages call `UiOverlay.Notify/Confirm`).
- Navigation: `NavigationConfig.EffectivePages` is the sidebar list; `NavigationView` draws icons by page id; `TooltipController.Current` is the shared tooltip service.
- Pages never contain gameplay rules; they call existing services and show results.

## V4/V5 weapon and character visuals (2026-12-29)
Data: `WeaponVisualCatalog` (entries per weapon id + 7 rarity profiles). Runtime: `PlayerWeaponVisuals` (Player) -> `WeaponVisualRig` (per model) -> `RarityMaterials` (shared per-rarity materials); `CharacterArmIK` + `ProceduralCharacterAnimator` on the Chr_Player prefab; `CorpseEffects` for enemy death copies; `WeaponPreviewService` for UI art. All one-way: they read equipment / presentation events and never write gameplay. See Docs/V4_V5_VISUALS.md.

## Environments, facility and audio (V6-V8, 2026-12-29)
- `EnvironmentKit` namespace: `EnvironmentDefinition` (data per dimension), `EnvironmentRuntime` (hidden auto-created services: `OcclusionFader`, `SwayManager`, `AmbientEffects`), `Fadeable` / `VegetationSway` components added to prefabs by `KitPrefabBuilder` from sidecar tags, `GrasslandsLayout` (pure, deterministic arena layout + validation) instantiated by the editor `GrasslandsArenaBuilder`. Collision classes (decorative / low / solid) are carried by `GeneratedAssetInfo.collisionClass`.
- Range View: `RangeViewScene` optionally uses `RangeFacilityKit` (prefab references) with `RangeFacilityVisuals` (room dressing) and `RangeRobotRig` (procedural robot animation). Read-only with respect to the facility; the primitive look is the fallback.
- `Audio` namespace: `ProceduralAudio` (synthesis), `SoundTable` / `AudioLimiter` (limits), `AudioService` (auto-created pool, subscribes to `PresentationEvents`, level-up and UI), `AudioPreferencesStore` (own JSON file). Presentation only: nothing reads from it.
- Dependency rule unchanged: gameplay raises one-way events; environment, range visuals and audio only listen.

## V6-V8 revision architecture (2026-12-29)
- `Environment/ArenaDefinition.cs`: `ArenaDefinition` (ScriptableObject), `ArenaBounds`, `ArenaRuntime` (current bounds, 25 m legacy fallback).
- `Environment/GrasslandsLayout.cs`: layout generated for an `ArenaSpec`; `Validate` checks open fraction.
- `Environment/SpawnPresentation.cs`, `EnemyRise.cs`, `DecorCuller.cs`; `SpawnStyle` / `SpawnTier` in `EnvironmentDefinition.cs`.
- `Enemies/SpawnPlanner.cs` (pure scoring) and `EnemySpawner.cs` (camera-aware placement).
- `Maps/`: `MapMarkers` (registry), `MapPreferences`, `ArenaMapData`, `MinimapRaster`, `MapService` (HUD binding, M key), `MapSelfTest`.
- Markers: enemies register in `OnEnable`, loot in `LootSpawner`; future kinds (elite, boss, objective, portal, resource, interactive) have styles and filters but no gameplay.

---
## Phase 7 architecture (progression)
`ProgressionRuntime` (static hub) owns the `StatEngine`, `AttributeAllocation`, `SkillState`, `TalentState`, the XP curve and the balance. Providers (`IBonusProvider`) list bonuses into the engine; consumers (WeaponController, PlayerController, Damageable filter, EnemyController rewards, LootSpawner, trading, automation facility, UI previews) only READ the engine. `ProgressionBinder` (auto-created) binds the live Level/Training/Wallet, applies max health and regeneration, feeds skill XP and connects the Shooting Range. Combat events (`CombatEvents`) carry real hits and damage taken. Save format v4 adds a `progression` section (attributes by name, talent ranks by id, skills) plus migration from v3; `GameSaveController` captures and restores it, `SaveService` writes the pre-migration backup. UI: `ProgressionPagesView` (partial) builds the Character tabs, Skills and Talents pages. Dev tooling in `Progression/Dev/` is excluded from release builds.

## Phase 8 architecture (world)
See PHASE8_WORLD.md. `WorldCatalog`/`BossCatalog` (data) -> `WorldRuntime` (progress, unlocks, upgrades, mastery, stats; saved as `SaveData.world`) -> `ArenaDirector` (single Update driving `ArenaEnemy`/`BossController`, `NavGrid`, `CombatFx`; travel via `ArenaEnvironmentBuilder`). UI pages in `UI/WorldPagesView*`. Save version 5.

## UI density architecture
See UI_DENSITY.md. `UiPreferencesStore` (own file) -> `UiLayout` (density class on registered roots, PanelSettings reference resolution) driven by `UiLayoutRunner`; Theme.uss density blocks; reusable `UiUpgradeRow`.

## Phase 10 layer
`Phase10/` namespace `InfinityForge.Extended`: `GearStore`, `PetState`, `MasteryState`, `CollectionState`, `AchievementState`, `ConsumableState`, `ShopState`, `ChallengeRuntime`, `EndgameState` are stat-engine providers or services held by the static hub `ExtendedRuntime`; `ExtendedBinder` is the scene glue; UI pages are partials of `IndustryPagesView` using the 9.1 build-once / live-binding helpers. See `PHASE10_EXTENDED.md`.

## UI overhaul
`UI/Kit/UiCards.cs` holds shared cards/bars/grid; pages in `IndustryPagesView.*.cs` use it. `ExtendedHud` renders active effects and tracked achievements. Tracking is stored in `UiPreferences.trackedAchievements`.

## Phase 11 additions
`World/WorldExpansion.cs` (data tables, kit remap, bosses), `World/DimensionAtmosphere.cs`, `Core/KeyBindings.cs`, `Core/GraphicsPreferences.cs` (+ `GraphicsApplier`), `UI/WorldPagesView.Dimensions.cs`, `UI/SettingsPageView.Phase11.cs`, `World/Dev/Phase11SelfTest.cs`, `World/Dev/WorldProgressionReport.cs`, `SourceAssets/Blender/lib/kit_dims.py`. HUD: `hud-bl-stack` column + `HudView.ApplySafeInset()`.
