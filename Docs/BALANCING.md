# Balancing

> Placeholder. No balancing values are final or implemented yet.

## Rules
- All balancing values are data-driven and live in ScriptableObjects or config, never in code.
- Three profiles: Development, Playtesting, Production.

## Data to centralize
Enemy stats, money rewards, XP requirements, loot probabilities, weapon stats, arena unlock costs, facility upgrade costs, robot production rates, skill progression, research requirements, offline production.

## Preliminary economy targets (set by the game director, 2026-12-26)
The production economy must be significantly grindier than development. Numbers are preliminary; revisit as systems are added.
- Grunt kill reward: 10 money (EnemyConfig.moneyReward).
- First minor upgrade: about 250 money. Significant weapon upgrades: 1,000+ money.
- Repeatable upgrades: cost grows by about 25% per level (multiplier 1.25), configurable.
- Rewards, upgrade costs and cost scaling live in settings assets, never in code.
- Development/testing: cheaper upgrades and developer tools (e.g. F2 adds money) so testing does not require grinding.

## Character training (Task 2.6, preliminary, revised 2026-12-26)
Supersedes the earlier 250 / 1,000 placeholder, which now belongs to future per-weapon upgrades.
- Damage Training: base cost 2,500, +5% damage per level.
- Rapid Fire: base cost 5,000, +5% fire rate per level.
- Cost growth 1.25x per level (2,500; 3,125; 3,906; ...), rounded to whole money. Bonuses add within an upgrade; the stat multiplier is 1 + total bonus.
- Grunt reward stays 10 money (about 250 kills for the first Damage Training level).
- Per-weapon upgrades (later): cheaper (basic damage upgrades from about 250), cost scales with item level, rarity and upgrade level.
- Testing: use the F2 dev hotkey (adds 1,000 money) until balancing profiles exist.

## Character XP curve (Task 3.1, preliminary)
- XP from level L to L+1 = 100 * 1.12^(L-1), max level 100 (LevelCurveConfig).
- Grunt gives 5 XP (about 20 kills for level 2). Production values will be far grindier; revisit with the economy simulation tools.

## Open questions / targets
- Time to first robot unlock for testing: a few minutes (Development profile). Production target: roughly 1–3 hours.
- Skill XP totals for maxing all skills need to be decided (see DECISIONS.md).
- Inflation control: limit how multipliers stack.

## Future
Economy simulation tools to estimate progression time and find imbalances.
