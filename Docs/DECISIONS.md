# Decisions

Decisions here are approved by the game director and override GAME_DESIGN.md where they differ.

## Technical (approved)
- Unity 6.7 LTS with URP; plain C# for rules, MonoBehaviours for presentation; centralized bootstrap; ScriptableObjects for static data; separate runtime instances for owned equipment; event-driven UI; versioned JSON saves with backups; background simulation for automated facilities; single-player before multiplayer; Git; one task at a time.
- `double` for large incremental values and `long` for XP/kill counts as the initial approach. Document precision limits; no floating-point equality in economy validation; re-evaluate exact integer or other representation as the economy develops.

## Controls and automation
- Hold-to-fire is available from the beginning.
- Player starts with manual movement and aiming.
- Auto reload, auto target, auto loot collection, auto movement and fully automated combat are unlockable progression features.
- Accessibility options are separate from progression-based automation.
- Controller support is postponed.

## Player death
- Respawn after about 5 seconds at a safe location.
- Keep money, equipment, experience, skills, research, facilities and all permanent progression.
- Temporary combat buffs may be lost. A boss encounter may reset on death.
- Automated facilities keep running.

## Offline progression
- Start with a 12-hour maximum, configurable.
- Later, permanent upgrades raise capacity: 12h, 24h, 48h, 72h, 7 days, 14 days (preliminary, configurable).
- Offline production respects resource requirements, storage capacity, efficiency and other restrictions.

## Development process
- Flexible pace, no release deadline.
- Developer testing tools added incrementally, excluded from release builds.
- Balancing profiles: Development, Playtesting, Production.
- Only one AI assistant edits project files at a time.

## Economy (preliminary, 2026-12-26)
- Grunt pays 10 money. First minor upgrade ~250; significant weapon upgrades 1,000+; repeatable upgrades +25% cost per level. All configurable. See BALANCING.md.
- Developer tools are built in the Editor/development builds only (compiled out with #if and objects tagged EditorOnly).

## Permanent rule
- No prestige, ascension, rebirth, or mandatory progression resets. Permanent long-term progression is a fundamental requirement.

## Open questions
- Skill XP totals and time to max all skills.
- How multipliers stack to prevent inflation.
- Manual vs automated farming balance (first clears and exclusive drops stay manual).
- Game name.

## Tooling notes
- Windows Build Support (Mono) is not listed as a module for 6000.7.0f1. Confirmed 2026-12-26: a standard Windows build succeeds and runs without installing any module (Mono is built in). CoreCLR (experimental) is not used. IL2CPP can be added later for release if wanted.
