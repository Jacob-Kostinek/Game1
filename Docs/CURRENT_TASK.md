# Current Task

## Objective
Phase 5, Task 5.2 — Collapsible sidebar, page switching, per-page combat pause, tooltips (approved; code written, awaiting verification).

## Scope
- Data-driven navigation (`NavigationConfig`), sidebar by category (Tab collapses, click a heading to fold), selected page highlighted, Escape closes a page, locked-page support with tooltips, reusable tooltips.
- `CombatPause` (no Time.timeScale), configurable per page, default PauseCombat.
- Temporary B and I panels keep working.

## Out of scope
Real page contents (5.3 to 5.5), real unlock rules, saving sidebar state, final art and icons.

## Acceptance criteria
- Sidebar lists pages; clicking opens a placeholder page; Combat entry or Escape returns to the arena.
- Tab collapses/expands; collapsed buttons show name tooltips; the locked Research entry is greyed and shows its hint.
- While a page is open: player, enemies, spawning and bullets are frozen; money from other sources is unaffected; closing resumes combat.
- With only the sidebar visible, combat runs normally.
- Clicking the sidebar or a page never fires the weapon; clicking the arena still shoots.
- No Console errors; gameplay and saving unchanged.
