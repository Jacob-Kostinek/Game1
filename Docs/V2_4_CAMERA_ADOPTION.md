# V2.4 Camera Adoption

Status: IMPLEMENTED 2026-12-28, not compiled or run by Claude.

## Behaviour
- Camera: C1 Tactical (pitch 65 deg, distance 20 m, FOV 45), rigid follow of the player.
- Zoom: mouse wheel, distance multiplier 0.75x-1.5x, 0.05 per notch, smoothed; up = closer. Session-only.
- Wheel is ignored when the pointer is over interface, when a page that pauses combat is open, and when the window is unfocused. Mouse wheel has no other gameplay use today.
- Ground ring: cyan (0.3, 0.85, 1), 50% opacity, 2.4 m, enabled; public API for the future settings page.
- Rollback: FollowCamera > Use Legacy Camera, or Tools > Infinity Forge > Camera > Remove player ground ring.

## Unchanged
Aiming (flat plane at player height), projectile logic, weapon stats, economy, saves, UI. The aim ray goes through the active camera, so aim stays consistent at every zoom; accuracy at the new pitch is unmeasured (V2.5 compares flat vs chest-plane aiming).

## Limitations / unverified
- No damping, look-ahead, dynamic zoom, shake, prop fading or reticle (all deferred by decision).
- The ring uses Sprites/Default; the material asset is referenced so it should ship in builds, to be verified in V2.7.
- Ring on slopes/uneven ground is not handled (Arena is flat).
- Performance and weaker-hardware behaviour unmeasured.
