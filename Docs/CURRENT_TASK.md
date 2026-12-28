# Current Task

## Objective
Phase 6, Task 6.6 — Shooting Range management page. IMPLEMENTED, awaiting the director's Editor test report. Task 6.7 is not started.

## Editor steps
1. In the Navigation Config asset: right-click its header > Add Missing Default Pages (sets shortcut G on the Shooting Range page if it has none), or set Shortcut = G manually.
2. In the same asset, set the Shooting Range page's Content to `UI/UXML/ShootingRangePage.uxml`. Make sure it is not Coming Soon and, if "Starts Locked" is on, that the lock is released by the existing availability hub.
3. Add the `ShootingRangePageView` component to the object that has PageHost (it adds a TooltipController if missing). Page Id stays `shooting_range`.

## Tests
- Play start: seven green self-test lines, including "Range projection self-test: all N checks passed".
- See the test list in the task report.
