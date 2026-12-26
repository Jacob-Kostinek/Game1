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

## Open questions / targets
- Time to first robot unlock for testing: a few minutes (Development profile). Production target: roughly 1–3 hours.
- Skill XP totals for maxing all skills need to be decided (see DECISIONS.md).
- Inflation control: limit how multipliers stack.

## Future
Economy simulation tools to estimate progression time and find imbalances.
