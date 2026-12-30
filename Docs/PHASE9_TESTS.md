# Phase 9 tests

Automated (written, NOT executed): `IndustrySelfTest` is in the regression suite (Ctrl+F8) and in the Ctrl+F9 panel: material store, enhancement math, catalog integrity, research graph, null-weapon rule safety, online-vs-offline production equivalence, save round trip.

Manual checklist (all UNVERIFIED):
1. Project compiles; Console clean.
2. Load an existing v5 save: it migrates to v6, nothing lost.
3. Kill enemies: material piles drop; pick up manually, via magnet, via auto-collect.
4. Salvage: preview matches the result; protected items cannot be selected; Epic+ asks for confirmation; double click salvages once.
5. Craft Pistol / fragments; quantity max matches affordability; inventory-full blocks craft.
6. Enhance a weapon to +1..+25: damage in inventory/character/robot matches the preview; quit and reload keeps the rank.
7. Unlock Mining, buy slot/drill/upgrade; materials grow; same totals after quitting for N minutes (offline panel).
8. Manufacturing: buy machine, choose recipe, shortage shows "Waiting for inputs"; reserves keep a floor.
9. Research: queue, cancel (full refund), complete; bonuses appear in Character stats.
10. Automation: unlock each feature; rules Keep > Sell/Salvage; Legendary+ untouched; "apply to existing" confirms.
11. Ctrl+F9 dev tools block saving.
12. 1920x1080: no detail panel needs scrolling (fix if it does).

---
## Phase 9.1 checklist (ALL UNVERIFIED; nothing below has been run)
Use Ctrl+F9 presets (early / middle / advanced / locked) at 1920x1080 and a smaller window, UI scale and density Compact/Standard/Comfortable, sidebar expanded and collapsed.
- [ ] Materials: scroll the list while production runs (Mining unlocked): no jump to top, no stutter; hover and click stay responsive for 2+ minutes.
- [ ] Materials: search text, category, owned-only, sort, grid/list and selection survive leaving and returning, and survive a save/reload (view mode).
- [ ] Materials: long names do not clip; huge quantities (1e9) format; source/recipe links open the right page with the recipe selected; returning keeps the previous selection.
- [ ] Crafting: filters, locked indicators, quantity chips and Max, roll ranges, fragment input->output layout, craft button always visible.
- [ ] Enhance: Rolled/Now/After columns and DPS match the weapon after the rank-up; costs unchanged.
- [ ] Blueprints: collection bar, locked inspection, links; previewing never grants.
- [ ] Salvaging: opens with NOTHING selected; bulk max rarity = Common; selecting Epic+ asks to confirm; equipped/locked/robot weapons cannot be ticked; preview totals equal what is received; enhancement scrap is included; big inventories (hundreds) scroll smoothly; double click does not salvage twice.
- [ ] Locked Mining/Manufacturing/Research screens show requirements, owned/needed, links, working Unlock button; preview visible.
- [ ] Mining: up to 12 drills, deposit change, drill upgrade, slot purchase, Facility view colours follow active/idle, Upgrades x1/5/10.
- [ ] Manufacturing: recipe change, machine disabled, missing input state, tier upgrade, reserves, priority; shortage reads clearly; sustained vs theoretical differ when starved.
- [ ] Chains: every product opens without overlap; red/green outlines follow real shortages; clicking boxes works; no per-frame hitching while open.
- [ ] Research: all six branches readable, zoom 60-160 %, drag pan, queue/cancel/refund, lab upgrades; no text outside nodes; lines never cross labels.
- [ ] Automation: grid fits 3 columns without scrolling at 1920x1080; Automatic Reload is not shown; rules preview; apply-to-existing confirmation counts; Activity aggregates.
- [ ] Auto Collection with the equipment inventory FULL: materials still collected, equipment not, warning shown, no item lost or duplicated.
- [ ] Save, quit, reload: industry state unchanged; presets never saved (saving blocked).
- [ ] Regression suite (Ctrl+F8): Industry self-test now also covers "material icons" and "recipe graph is acyclic".
