# Current Task

## Objective
Phase 6, Task 6.2 — Facility and ownership. PROPOSED, awaiting approval. No code until approved.

## Proposed scope
- `ShootingRangeConfig` (asset): unlock level 10, unlock cost 25,000, starting lanes 1 and robots 1, extra robot cost 25,000, extra lane cost 50,000, cost growth per purchase, maximum lanes and robots, Basic Training Bot base accuracy, target catalog reference. Everything configurable.
- Plain C# `ShootingRangeFacility`: unlocked flag, lanes, robots (each on its own lane, with a selected target id, no weapon yet), unlocked target ids. Rules: unlock facility (level and money checked), buy lane, buy robot (needs a free lane), unlock target. All purchases through the existing wallet.
- `PlayerShootingRange` scene wrapper on the Player with a `Changed` event.
- Saving version 3 with migration from version 2 (adds a shooting range section; nothing existing changes).
- Page availability: the Shooting Range sidebar entry is Locked until character level 10 (first real use of the Locked state), via a small composite availability provider. The page content itself comes in Task 6.6.
- Dev tools: F10 prints the facility state, Shift+F10 buys the next step (unlock, lane, robot) and a dev key to give money/level is not needed (F2 and F3 exist).

## Out of scope
Weapon assignment (6.3), income (6.4), offline (6.5), the management page (6.6), accuracy/fire rate/reward/respawn upgrades (6.7), visuals (6.8).

## Decisions needed
Armor option from the 6.1 report; default Basic Training Bot accuracy; cost growth per purchase; maximum lanes and robots for now.
