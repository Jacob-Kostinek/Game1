# V2.6 Presentation Services

Status: IMPLEMENTED 2026-12-29 (expanded scope approved by the director). Not compiled or run in Unity yet; no performance numbers exist (V2.7).

## What it does
| Area | Behaviour |
|---|---|
| Pooled effects | Shared particle systems (flash, spark, puff, ember) and pooled trail objects. Muzzle flash, projectile trail, enemy hit, critical hit (data ready, no crits exist), obstacle hit, ground hit, enemy death, generic burst, loot drop/collect burst, loot embers. |
| Weapon presentation | Data-driven per weapon: Pistol (one clean flash, short bright trail), SMG (small quick flash, thin short trail, smaller impacts), Assault rifle (medium flash, forward sparks, longest but still short trail). Key = weapon id or `category:<Category>`; new weapon types add an entry, the service is unchanged. |
| Impacts | Red sparks and a dark-red puff on enemies (brief flash); pale sparks and grey dust on obstacles; brown sparks and dust on ground; yellow larger burst for crits. |
| Damage numbers | Pooled UI Toolkit labels, Barlow Condensed Bold, outlined. Show the damage actually applied (`Damageable`). Dealt = warm white, taken by the player = red, critical = gold (data only). Large values use `NumberFormatter` (e.g. 2.50M). Modes: All, Combined (first hit at once, later hits within 0.2 s update the same number), Critical only, Minimal (first hit at once, 0.5 s per-target window, smaller, no player damage), Disabled. Overflow (cap 40 labels, 6 new per frame) is merged or skipped, never queued. CHANGED in V2.7: the V2.6 version held hits for 0.35 s / 1 s before showing them; see V2_7_PERFORMANCE.md section 1. |
| Loot | Colour = the existing rarity tier colour. Beyond colour: Common = faint ring only; Uncommon = low beam + ring; Rare = taller beam + embers; Epic = double ring + 2 orbiting crystals; Legendary = 6.5 m beam, 3 crystals, pulse; Mythic = 9.5 m beam, 3 rings, halo, 4 crystals; Divine = 14 m beam, 6 crystals, strongest pulse and embers. Pooled (cap 60; a higher rarity replaces the lowest when full; far pickups hidden). |
| Screen shake | Position-only trauma model, weapons capped at 0.30, events at 0.55, max 0.35 m at full trauma; off with Reduced Motion or setting 0. |
| Preferences | `visual_preferences.json` in `Application.persistentDataPath`, version 1, clamped, missing -> defaults, invalid -> kept as `.invalid` + defaults, newer -> loaded, older -> migrated. Never part of the character save. |
| Settings page | Graphics, Visual Effects, Combat Presentation, Camera, Accessibility; sliders/toggles/dropdown, live effect, saved 0.6 s after the last change and when the page closes, Reset button. |
| Accessibility | Reduced flashes: dimmer smaller muzzle flash, at most about 6 per second, no hit/death/burst flashes, no loot pulse. Reduced motion: no shake, numbers do not drift, loot crystals/rings still. |

## Safety rules (presentation never changes gameplay)
- Gameplay only raises `PresentationEvents` (damage already applied, shot, impact, loot). Nothing is read back.
- Every raise is wrapped in try/catch; an exception in a listener is logged once and swallowed (self-test proves a throwing listener does not change health).
- When limits are hit effects are skipped or recycled; results are identical.
- Pause (`CombatPause`): particles pause, damage numbers freeze and hide, loot animation freezes.
- Scene unload clears particles, numbers, trails and loot visuals.

## Limits (defaults in `EffectLimits`, editable in the optional library asset)
Flashes 24, impacts 48, deaths 16, embers 64, trails 48; particle caps flash 96, spark 700, puff 220, ember 400; cull beyond 70 m, halve beyond 38 m, skip outside the screen + 12% margin; 40 damage numbers; 60 loot visuals.

## Files
New (`Assets/Game/Scripts/Presentation/`): `VisualPreferences.cs`, `PresentationEvents.cs`, `EffectDefinitions.cs`, `EffectBudget.cs`, `FxMaterials.cs`, `ParticleChannel.cs`, `TrailFollower.cs`, `EffectsService.cs`, `DamageNumbers.cs`, `LootPresentation.cs`, `ScreenShake.cs`, `PresentationRoot.cs`, `PresentationDiagnostics.cs` (dev), `PresentationSelfTest.cs` (dev); `Scripts/Editor/PresentationMenu.cs`.
Modified (notification hooks only): `Combat/Damageable.cs`, `Weapons/Bullet.cs`, `Weapons/WeaponController.cs`, `Loot/LootSpawner.cs`, `Loot/LootPickup.cs`, `Player/FollowCamera.cs`, `UI/SettingsPageView.cs`, `UI/USS/Theme.uss`, `Utilities/DevRangeHotkeys.cs` (self-test list).

## Tuning
Create the optional asset with `Tools > Infinity Forge > Presentation > Create editable Presentation Library` (saved to `Assets/Game/Resources/Presentation/PresentationLibrary.asset`). Edit weapon flashes/trails, surface styles, death, damage-number styles and limits. Delete the asset to return to built-in defaults.

## Known limitations
- Not compiled or run. Particle sizes, colours, label sizes and loot proportions are first guesses and will need your eye; all are data, not code.
- No critical hits or other damage categories exist in the combat system, so crit numbers/effects are wired but never triggered (Critical-only mode shows nothing today).
- Ground impacts: the Arena has no ground collider and bullets fly flat, so they show up in Aimed mode (F9) or on floors with colliders; the showcase plays them.
- Bullets are still instantiated/destroyed (gameplay objects, deliberately untouched).
- Effects use `Sprites/Default` (alpha blended), not additive, so glow comes from bloom only.
- Each loot visual is several small unbatched meshes; the cost is unmeasured.
- Screen shake moves the camera, so the mouse aim point moves by about the same few centimetres while shaking; at normal weapon shake it is negligible.
- No audio (out of scope), no equipment-driven weapon visuals on the player model.
