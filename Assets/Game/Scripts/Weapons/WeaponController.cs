using InfinityForge.Inventory;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Fires the equipped weapon while the left mouse button is held, in the player's aim direction.
    /// Effective stats = the weapon's base stats x permanent character training, calculated fresh every
    /// time, so bonuses never change the weapon and never stack. The fire rate limiter lives here (not on
    /// the weapon), so swapping weapons cannot reset the cooldown.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class WeaponController : MonoBehaviour
    {
        [Tooltip("How far in front of the player's center bullets appear.")]
        [SerializeField] private float muzzleDistance = 1f;

        private readonly FireRateLimiter limiter = new FireRateLimiter();
        private PlayerController player;
        private PlayerCharacterUpgrades characterUpgrades;
        private PlayerEquipment equipment;
        private bool warnedMissingPrefab;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            characterUpgrades = GetComponent<PlayerCharacterUpgrades>(); // optional
            equipment = GetComponent<PlayerEquipment>();

            if (equipment == null) Debug.LogError("WeaponController: add a Player Equipment component to the Player.", this);
        }

        /// <summary>Equipped weapon's stats with character training applied. Check HasEquippedWeapon first.</summary>
        public WeaponStats EffectiveStats => equipment.BaseStats.WithMultipliers(DamageMultiplier, FireRateMultiplier);

        public bool HasEquippedWeapon => equipment != null && equipment.HasWeapon;

        private void Update()
        {
            if (!HasEquippedWeapon) return;

            Bullet bulletPrefab = equipment.Definition.bulletPrefab;
            if (bulletPrefab == null)
            {
                if (!warnedMissingPrefab)
                {
                    Debug.LogError($"WeaponController: '{equipment.Definition.displayName}' has no Bullet Prefab.", equipment.Definition);
                    warnedMissingPrefab = true;
                }
                return;
            }

            Mouse mouse = Mouse.current;
            bool triggerHeld = player.InputEnabled && !UiPointer.IsOverUi && mouse != null && mouse.leftButton.isPressed;

            WeaponStats stats = EffectiveStats;
            int shots = limiter.Tick(Time.deltaTime, triggerHeld, (float)stats.ShotsPerSecond);
            for (int i = 0; i < shots; i++) Fire(bulletPrefab, stats);
        }

        private double DamageMultiplier =>
            characterUpgrades != null ? characterUpgrades.State.GetMultiplier(CharacterStat.Damage) : 1d;

        private double FireRateMultiplier =>
            characterUpgrades != null ? characterUpgrades.State.GetMultiplier(CharacterStat.FireRate) : 1d;

        private void Fire(Bullet bulletPrefab, WeaponStats stats)
        {
            Vector3 direction = player.AimDirection;
            Vector3 position = transform.position + direction * muzzleDistance;

            Bullet bullet = Instantiate(bulletPrefab, position, Quaternion.LookRotation(direction));
            bullet.Launch(direction, stats.BulletSpeed, stats.Damage, stats.Range, transform);
        }
    }
}
