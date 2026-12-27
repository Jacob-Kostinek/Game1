# Current Task

## Objective
Phase 4, Task 4.1 — Weapon definitions and weapon instances (PROPOSED, awaiting director confirmation of the details below).

## Proposed scope
- `WeaponDefinition` (ScriptableObject, permanent id): category, base damage, fire rate, bullet speed, range, bullet prefab, base item level range. Three starter types: Pistol, SMG, Assault Rifle (all projectile weapons).
- `Rarity` enum (Common, Uncommon, Rare, Epic, Legendary, Mythic, Divine) and a `RarityConfig` asset: color, drop weight (starting from the design document's distribution 60 / 25 / 10 / 4 / 0.9 / 0.099 / 0.001 %), stat roll range per rarity.
- `WeaponInstance` (plain C# data): unique id (GUID), definition id, rarity, item level, per-stat roll quality, upgrade level (0 for now). Individual instances differ.
- `WeaponGenerator` (plain C#, injectable random source so it is testable): creates an instance from a definition, rarity and item level.
- Replaces the single directly-assigned Pistol with equipped weapon instances in Task 4.3.

## Out of scope
Drops and pickups (4.2), equipping UI (4.3), selling (4.4), saving items (4.5), armor, sockets, enchantments, per-weapon upgrades.

## Acceptance criteria (draft)
- A dev hotkey generates a weapon and logs its rarity and stats; many generations match the configured rarity weights.
- Two generated weapons of the same type can have different stats.
- All numbers come from assets. No Console errors; docs updated.

## Done recently
- Phase 3 complete: money, rewards, shop, character training, saving, XP and levels.

## Known notes
- A Windows build test of saving is still pending (remember: untag the DevTools object from EditorOnly for development builds).
