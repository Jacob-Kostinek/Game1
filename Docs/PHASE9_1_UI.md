# Phase 9.1: Industrial UI and Usability Refinement

STATUS: IMPLEMENTED, **NOT COMPILED, NOT RUN, NOT MEASURED**. Nothing here is verified until it has been compiled in the Editor and walked through with `PHASE9_TESTS.md`.

## 1. The scrolling bug (Materials list jumping / lagging)
**Cause (read from the 1.0 code, not yet reproduced in a profiler):** `IndustryPagesView.Update` marked the page dirty every 2 s and on every `IndustryRuntime.Changed`, and `Build()` did `content.Clear()` and recreated the whole page (lists, rows, scroll views), then tried to restore the scroll offset on the next frame. A full visual-tree rebuild every ~2 s caused the stutter, interrupted hover/click, and made the list snap back toward the top before the offset restore ran.

**Fix:** pages are built once. Anything that changes continuously is a *live binding* (a closure that writes into an existing element only when the value changed). A timer (0.5 s, 0.25 s after an industry event) runs the bindings; it rebuilds only when `Signature()` (facility unlocked flags, machine/drill counts, research ranks/active/queue counts, automation features/rules, blueprint count) changes, and never while a text field has focus. Filtering/sorting toggles `display` and re-sorts existing elements instead of recreating them. Selection, search, filters, tab, zoom and scroll live in fields of `IndustryPagesView` (which outlives the pages) so they are there when you return.

## 2. Files
New: `UI/MaterialIcons.cs`, `UI/FacilityPreviews.cs`, `UI/IndustryPagesView.Manufacturing.cs`. Rewritten: `UI/IndustryPagesView.cs` (+ `.Materials`, `.Crafting`, `.Salvage`, `.Facilities` (locked screens, Mining, upgrade list), `.Research`, `.Automation`). Edited: `UI/USS/Theme.uss` (appended `ind-*` section), `UI/Kit/UiIcons.cs` (icons magnet, footsteps, collect), `Industry/IndustryRules.cs` (`SalvageMath.EnhancementScrapRecovered`, same value BaseYield adds), `Industry/FacilityService.cs` (Auto Collection text, `MagnetRadiusFor`), `Industry/Automation.cs` (comment only), `Industry/IndustryDevTools.cs` (presets), `Industry/IndustrySelfTest.cs` (2 new tests).

## 3. Per page
- **Materials:** grid and list views (preference saved in PlayerPrefs `ind.materials.grid`), search, category chips, owned-only, sort (name/owned/tier/production), production dot per item; overview = counts only (discovered, owned, being produced, running short) so units of different materials are never summed. "Running short" = consumed faster than produced AND stock lasts < 120 s. Detail: large icon, quantity, production/consumption/net (colour plus text), source links, recipes that make/use it (links open the owning page with the recipe selected), lifetime acquired/consumed, reserve.
- **Crafting:** Craft / Enhance / Blueprints kept. Filters per spec; weapon recipes show exact min..max roll ranges (computed from the real generator at roll quality 0 and 1, labelled "not guaranteed"); input -> output layout for fragments/components; Enhance shows Rolled / Now / After +1 / Change including "DPS with your bonuses" (`WeaponController.EffectiveFor`); Blueprints shows collection progress and how to obtain each. No formulas or costs changed.
- **Salvaging:** virtualized `ListView` (fixed 54 px rows, thumbnails, rarity-coloured names, level, roll %, enhancement rank, protection tag, checkbox). Nothing is auto-selected. Bulk criteria default to **max rarity Common**; "Select matching" / "Select shown" / "Clear". Preview: count, per-rarity counts, yield multiplier, material icons with exact amounts, enhancement scrap recovered (shown as part of the Metal Scrap total), Epic+ confirmation, 0.6 s double-click guard. Reward formulas untouched.
- **Locked facilities:** one screen for Mining/Manufacturing/Research: name, procedural isometric preview (presentation only), description, requirements with tick/cross and links, money and materials (owned/needed with icons, "Where?" links), what it unlocks, Unlock button with disabled reason.
- **Mining:** stat strip (active drills, total output, output vs base, lifetime), production by resource (click opens the material), drill list + detail (deposit chips, base vs bonus output, applied upgrades, next drill projected output and costs), expansion, Upgrades tab (quantity x1/5/10 with true cumulative cost), Facility view (actual drills, green = producing).
- **Manufacturing:** stat strip, machine list + detail (recipe chips, inputs -> outputs, cycle progress with the label above the bar, theoretical max vs sustained right now, limiting input, priority, tier upgrade, enable/disable), buy machine/floor slot, Upgrades, Reserves, Facility view.
- **Production chains:** pick a product; the graph is built from the real machine recipes (raw -> intermediates -> product, left to right). Box = icon, name, stock, net rate; green outline = net positive, red = shortage or a machine on that recipe is missing input. Lines run only in the gutters between columns. Click a box for owned/produced/consumed/net, recipe, machines on it. Rates come from `IndustryRates` (the engine's measured values); there is no separate calculation system.
- **Research:** stat strip, active projects with progress (label above bar) and cancel (full refund), queue chips, branch tabs with ranks done/total, zoom (wheel, +/-) and drag-pan tree (nodes 204x66 with icon, full name wrapping inside the node, rank/max and status; connection lines only in gutters), detail (current/next effect, prerequisites, requirements, cost of next rank, duration at your speed, Research button), Laboratory upgrades tab.
- **Automation:** 3-column feature grid + detail (effect, requirements, cost, settings, unlock/upgrade, enable). Master switch kept. **Automatic Reload is hidden** (definition kept as extension point). Rules tab: ordered rules with match counts, editor with chip groups, matching-item preview with protected items marked, confirmation (with counts) before applying to existing inventory. Activity tab: aggregated recent actions.

## 4. Gameplay corrections (the only ones)
1. **Auto Collection:** investigated. Material piles are collected by `MaterialDrops` independently of the equipment inventory, so a full inventory never blocked materials in the code; the description wrongly said it did. Fixed the text, and the page now warns when the equipment inventory is full (equipment skipped, materials still collected). Equipment pickups are still blocked only when there is no free slot; no item is destroyed.
2. Default bulk salvage rarity is Common; nothing is pre-selected.
3. Automatic Reload hidden from the UI.

## 5. Material icon catalog
Procedural Painter2D, flat-shaded low-poly, per family: ore, coal, log, planks, stone, scrap, droplet, crystal, ingot, plates, coil, gears, electrical, barrels, boards, piston, precision, robot, data, per-boss glyph, rarity fragments (shared crystal shape in the rarity colour; higher ranks add glints, glow ring, sparkles, a Divine halo). Unknown ids fall back to a crate (and the self-test fails if any catalog material has none). `MaterialIconCatalog.Create(id, size)`. Used on Materials, Crafting, Salvaging, Mining, Manufacturing, chains, Research costs, Automation costs. **Not yet used** in loot toasts (UiOverlay takes an icon *name*) or the offline welcome rows.

## 6. Known limitations
- Facility previews are simple procedural isometric drawings, not Blender models; no Blender work was needed or done.
- Loot toasts and offline summary rows have no material icons yet.
- Mining output "bonus" values are derived from the engine's own rate function; the Mining upgrade percentages shown come from the upgrade definitions.
- Research zoom keeps the scroll offset in pixels, not relative to the zoom centre.
- Machine priority is a simple earlier/later nudge.
- Everything above is unverified until compiled and played; performance is NOT measured.

## 7. Dev states (Ctrl+F9, blocks saving)
"State: early / middle / advanced / all facilities locked" prepare representative industrial states for visual review.
