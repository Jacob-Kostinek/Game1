# Current Task

## Objective
Visual Development Milestone, **V1.4 Camera Lab** is implemented (2026-12-28) as an isolated lab and awaits compile, the director's testing, aim/camera reports and feedback (see Docs/CAMERA_LAB.md). The production gameplay camera, aiming and everything else are unchanged. V1.5 (STYLE_GUIDE.md) has NOT started and waits for the director's approval. Outstanding tests: Docs/VISUAL_TESTS_OUTSTANDING.md. Phase 7 is not started.

## What V1.3 added
See Docs/STYLE_LAB.md (Faceted Natural, UI boards, palette boards) and Docs/VISUAL_DIRECTION.md. Fonts must be downloaded by the director.

## What V1.2 added
See Docs/STYLE_LAB.md: runtime-built Grassland and Facility, procedural Player/Swarmer/Brute/Spitter, Pistol/SMG/Assault Rifle, pooled effects, mock damage numbers, loot beams for 7 rarities, stress presets, camera modes (gameplay/rarity row/inspect), lab panel (F1), point/spot lights in the Stylized shader, fair-comparison tools. No gameplay, economy, save or existing scene/asset changed.

## Honest status
V1.2 could not be compiled or run by Claude (no Unity, no C# or shader compiler); only brace/#if balance was checked. The first Unity import is the first compile; expect fix-up iterations. No performance numbers exist yet.

## Housekeeping (V2.0)
Done in V2.0 (see DEV_TOOLS.md): obsolete script removed, dev tools hardened, company name verified. Still open for the director: assign a Base Material (Unlit) to the Range View settings before the first build (needed for V2.7), and note the product-name/save-folder caveat.

## Note
If UI text ever disappears in Play mode, restart the Unity Editor (font atlas glitch seen 2026-12-27; not a project bug).


## Update 2026-12-28
Director chose C1 Tactical as the intended default camera (CAMERA_DIRECTION.md). V1.4 closeout scope and the V1.5 proposal (V1_5_PROPOSAL.md) are presented and await approval. Production camera unchanged; Settings page not started.


## Update 2026-12-28 (later)
V1.4 closeout implemented in the lab (obstacle collision, guided collider-aim test, ground ring options, font cleanup). Awaiting compile + director testing/feedback (see CAMERA_LAB.md "V1.4 closeout additions"). After feedback: V1.5 STYLE_GUIDE.md, then the V2 Technical Foundation proposal. Production unchanged.


## Update 2026-12-28 (V1.5)
V1.4 closed (director: manual testing satisfied; formal measurements not reviewed). V1.5 delivered: `Docs/STYLE_GUIDE.md` is the single authority; older docs reconciled (Chest aiming replaces Collider as preferred default; Faceted Natural preliminarily approved). Awaiting the director's review of the guide and approval of `Docs/V2_PROPOSAL.md`. Nothing in V2 is started. Production unchanged.


## Update 2026-12-28 (V2)
V2 Technical Foundation approved, one subtask at a time; order V2.0, V2.1, V2.4, V2.5, V2.2, V2.3, V2.6, V2.7. **Current: V2.0 Housekeeping implemented, awaiting the director's test and approval before V2.1.** Production gameplay, saves, economy, progression and UI unchanged.


## Update 2026-12-28 (V2.1)
V2.0 approved. V2.1 Production Visual Foundation is implemented and awaits compile + the director's test (Docs/V2_1_VISUAL_FOUNDATION.md). Next after approval: V2.4 Camera Adoption. Nothing else started.


## Update 2026-12-28 (V2.4)
V2.1 approved. V2.4 Camera Adoption is implemented and awaits compile + the director's test (Docs/V2_4_CAMERA_ADOPTION.md). Next after approval: V2.5 Chest Aiming and Projectile Collision.


## Update 2026-12-28 (V2.5)
V2.4 approved. V2.5 implemented, awaiting compile + self-test + play test and the director's flat-vs-aimed / chest height decision (Docs/V2_5_AIMING_COLLISION.md). Next after approval: V2.2 Asset Pipeline (needs the Blender version).


## Update 2026-12-28 (V2.2 proposal)
V2.5 defaults recorded. Director confirmed Blender 5.3.1. Detailed V2.2 proposal written (Docs/V2_2_PROPOSAL.md); nothing implemented. Waiting for approval.



## Update 2026-12-28 (V2.2)
**V2.2 Asset Pipeline is IMPLEMENTED in one pass (director-approved), not yet compiled or run.** Next: the director compiles, runs the smoke test, generates the kit, tests the AssetPreview scene (Docs/V2_2_ASSET_PIPELINE_TESTS.md), then we review the whole milestone together before V2.3. V2.3, V2.6, V2.7 not started. V2.5 obstacle/accuracy/performance tests ride on this scene and stay UNVERIFIED.


## Update 2026-12-29 (V2.2 close-out)
Director verified: smoke test passes, kit generates/imports, prefabs work and look good, player cannot walk through obstacles, ordinary bullets stop at blocking obstacles. Enemies walking through obstacles is the known deferred limitation (future navigation with exceptions for flying/teleporting/phasing/obstacle-destroying enemies). Remaining before closing V2.2: the AssetPreview close-out checklist (low obstacle, doorway, cover, regeneration without breaking references, save protection, Git/LFS) in Docs/V2_2_ASSET_PIPELINE_TESTS.md. Performance and formal aim-accuracy tests are deferred to V2.7. Next: V2.3 Production Player and Swarmer Models after V2.2 is closed.
Working agreement (2026-12-29): approved milestones are implemented in ONE development pass without separate approval of internal subtasks, unless a significant technical blocker or design decision needs the director.
