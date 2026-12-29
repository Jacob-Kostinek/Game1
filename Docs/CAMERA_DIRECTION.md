# Camera direction (FINAL, director-approved 2026-12-28)

Authoritative summary is STYLE_GUIDE.md section 11-14. Status: **direction decided; the production camera, aiming and projectiles are NOT changed yet.** All numbers are the director's choices after manual play in the Camera Lab, not measurements.

## Default gameplay camera: C1 Tactical [approved]
- Pitch 65 deg, distance 20, field of view 45 (perspective).
- Mouse-wheel zoom enabled; configurable zoom range 0.75x-1.5x (distance multiplier).
- Player ground ring enabled; existing lab defaults preserved for now (cyan, opacity 0.50, diameter 2.4 m).
- Other presets (C0, C2-C6) and the experimental features (damping, look-ahead, dynamic zoom, shake, yaw test, off-screen indicators, prop fading, aim assist experiment) are preserved in the lab for future player customisation. None are forced on players.

## Aiming: Chest is the preferred default [approved, changed on 2026-12-28]
After comparing the modes, the director prefers **Chest aiming** (aim plane about 1.0 m above the ground) over Collider aiming. Collider aiming is **no longer the preferred candidate**; it remains an optional lab experiment (and the guided test in the lab still exercises it).
- Manual aiming must feel accurate without aim assist. Optional aim assist is a separate gameplay-affecting feature, subject to later approval, distinct from visual settings and from future unlockable combat automation. No unintended automatic targeting.
- Open: production bullet path (flat at muzzle height as today, or aimed in 3D toward the chest point) and the exact chest height.

## Projectile collision [approved direction]
Aiming and projectile collision are **separate mechanics**. Ordinary projectiles hit the first valid enemy or blocking obstacle in their path. Keep the design open for piercing/armour penetration, ricochet, explosive, area-of-effect, chain and special energy weapons; none of these is implemented or designed yet. The lab's `RaycastShot` (all hits sorted by distance, with point and normal) is the reference approach.

## Future Settings: "Camera & Combat" section [plan only]
Camera preset, zoom and zoom speed, damping, look-ahead, dynamic zoom, screen shake, ground ring customisation, reticle customisation, off-screen enemy indicators, environmental prop fading, advanced camera customisation (pitch, distance, FOV), optional aim assist (subject to later approval), reset to defaults, persistent player preferences. Standard settings stay simple; advanced options are separate.

## Rules
- Camera and visual settings never change gameplay calculations, weapon range, damage, enemy behaviour or progression.
- The Camera Lab is considered complete; it is not expanded further unless a production decision needs it.

## Validation still required before adoption into production (all UNVERIFIED)
Chest aiming accuracy and predictability: moving and shooting, zooming, different enemy sizes, groups, near obstacles, enemies at screen edges; projectile collision with enemies and obstacles in production; frame-time impact of C1 (wider view = more enemies on screen) at 1080p/1440p/21:9; 1280x720 readability; zoom extremes. The director's manual play found the lab working well; no formal report, measurement or benchmark has been reviewed.
