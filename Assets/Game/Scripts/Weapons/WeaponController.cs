using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Fires the equipped weapon while the left mouse button is held, in the player's aim direction.
    /// For now the weapon is assigned directly; the equipment system will replace this later.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponConfig weapon;
        [Tooltip("How far in front of the player's center bullets appear.")]
        [SerializeField] private float muzzleDistance = 1f;

        private readonly FireRateLimiter limiter = new FireRateLimiter();
        private PlayerController player;
        private PlayerCharacterUpgrades characterUpgrades;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            characterUpgrades = GetComponent<PlayerCharacterUpgrades>(); // optional

            if (weapon == null) Debug.LogError("WeaponController: no WeaponConfig assigned.", this);
            else if (weapon.bulletPrefab == null) Debug.LogError("WeaponController: the weapon has no bullet prefab.", this);
        }

        private void Update()
        {
            if (weapon == null || weapon.bulletPrefab == null) return;

            Mouse mouse = Mouse.current;
            bool triggerHeld = player.InputEnabled && !UiPointer.IsOverUi && mouse != null && mouse.leftButton.isPressed;

            // Permanent character upgrades apply on top of whatever weapon is equipped.
            float shotsPerSecond = weapon.shotsPerSecond * (float)FireRateMultiplier;
            int shots = limiter.Tick(Time.deltaTime, triggerHeld, shotsPerSecond);
            for (int i = 0; i < shots; i++) Fire();
        }

        private double DamageMultiplier =>
            characterUpgrades != null ? characterUpgrades.State.GetMultiplier(CharacterStat.Damage) : 1d;

        private double FireRateMultiplier =>
            characterUpgrades != null ? characterUpgrades.State.GetMultiplier(CharacterStat.FireRate) : 1d;

        private void Fire()
        {
            Vector3 direction = player.AimDirection;
            Vector3 position = transform.position + direction * muzzleDistance;

            Bullet bullet = Instantiate(weapon.bulletPrefab, position, Quaternion.LookRotation(direction));
            bullet.Launch(direction, weapon.bulletSpeed, weapon.damage * DamageMultiplier, weapon.range, transform);
        }
    }
}
