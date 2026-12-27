# Current Task

## Objective
Phase 6, Task 6.1 — Production simulation core (approved; code written, awaiting verification).

## Scope
- Target definitions and catalog (data), production calculator (expected values, whole shots, overkill, accuracy, respawn), modifier hooks, target ranking.
- Developer tools: self-test, F8 report for the equipped weapon, Shift+F8 benchmark.

## Out of scope
Facility, robots, lanes, saving, wallet payouts, UI, visuals (Tasks 6.2 to 6.8).

## Acceptance criteria
- The self-test log at play start says "Production self-test: N passed, 0 failed".
- F8 and Shift+F8 print sensible numbers that match the BALANCING.md findings.
- No Console errors or warnings.

## Open question for the director
With the preliminary target values Steel is the best target for every weapon. Decide how to get weapon-dependent target choice before Task 6.2 (see the 6.1 report).
