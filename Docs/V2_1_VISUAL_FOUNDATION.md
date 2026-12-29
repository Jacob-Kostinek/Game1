# V2.1 Production Visual Foundation

Status: IMPLEMENTED 2026-12-28, not compiled or run by Claude. Needs the director's compile and test.

## What changed
1. Core visual classes moved from the lab into production: `Assets/Game/Scripts/Visual/` (namespace `InfinityForge.Visual`): VisualProfile, ProfileApplier, VisualIntensity, StyleMaterialFactory (+ new SceneVisuals). .meta files moved with them, so GUID references (profile assets, lab scenes) stay valid.
2. `SceneVisuals`: per-scene component; assigns a `VisualProfile` (lighting, fog, shader switches, bloom, vignette, outlines). Profile is pure data so each dimension picks its own look; nothing forces one profile everywhere.
3. Arena proof: Faceted Natural (copy `Data/Visual/Production/Arena_FacetedNatural.asset`): faceted environment, smooth characters, no ordinary outlines, controlled bloom (0.12), warm key light.
4. Shared material library `Materials/Visual/`: IF_Arena_Ground, IF_Arena_Prop, IF_Player, IF_Enemy, IF_Bullet, IF_Pickup.
5. URP review (`Assets/Settings/PC_RPAsset.asset`): Forward+ confirmed; shadow distance 50 -> 40, cascades 4 -> 2. SSAO in PC_Renderer is active and unchanged. All unmeasured.

## Not changed
Gameplay, economy, progression, automation, saves, UI, production camera, aiming, projectile logic, labs' behaviour.

## Fallbacks
- No profile / shaders unsupported: `SceneVisuals` logs one warning and the scene renders as before.
- Menu `Tools > Infinity Forge > Visual > Revert Arena to plain URP Lit (V2.1)` restores the original materials and removes the Visuals object.

## Known limitations
- Player/enemy/bullet colours were chosen to keep their current identities (blue player, red enemy, yellow emissive bullet); final art comes in V2.3.
- Pickups keep tier colours through the existing property block (`_BaseColor`); verify they still tint.
- SSAO behaviour with the Stylized shader and all performance effects are unverified; no numbers exist (PERFORMANCE_BASELINE.md).
- Arena key light intensity changes from 2 (old) to the profile's 1.25 because the profile drives lighting; adjust the profile asset if too dark.
