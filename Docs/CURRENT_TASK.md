# Current Task

## Objective
Phase 6 — Automated shooting range. PROPOSED breakdown, awaiting approval. No code until approved.

## Proposed breakdown
- 6.1 Production simulation core: target definitions (data) and an expected-value production calculator (weapon damage, fire rate, accuracy, target health, respawn time) plus a dev simulator. Plain C#, no scenes.
- 6.2 Facility and ownership: facility unlock, lanes, robots, purchase costs, saving (save version 3 with migration).
- 6.3 Robot weapon assignment: give an owned weapon to a robot; it is removed from the inventory list but stays owned, and is protected from selling, equipping and double assignment.
- 6.4 Passive income runtime: timestamp-based production added to the wallet, running while pages are open and while you fight.
- 6.5 Offline production: saved timestamps, 12 h cap (configurable), return summary.
- 6.6 Range management page (UI Toolkit): facility overview, lanes, robots, weapon assignment, target selection, income per second. First real use of the Locked page state.
- 6.7 Facility upgrades: data-driven, expensive, grindy upgrades (more lanes and robots, accuracy, fire rate, rewards, respawn speed).
- 6.8 Optional visual range: a simple 3D room that only displays the simulation and never awards rewards itself.

## Out of scope
Mining, crafting, research, additional robot tiers, robot XP and mastery, per-weapon upgrades, energy systems.
