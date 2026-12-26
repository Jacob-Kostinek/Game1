using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Data for one weapon type. Create via Assets > Create > Infinity Forge > Weapon Config.
    /// Different guns are different assets, not different code.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponConfig", menuName = "Infinity Forge/Weapon Config")]
    public class WeaponConfig : ScriptableObject
    {
        public string displayName = "Pistol";

        [Tooltip("Damage per bullet.")]
        public double damage = 10d;

        [Tooltip("Shots per second while the trigger is held.")]
        [Min(0.01f)] public float shotsPerSecond = 4f;

        [Tooltip("Bullet speed in world units per second.")]
        [Min(0.1f)] public float bulletSpeed = 30f;

        [Tooltip("Maximum distance a bullet travels before disappearing.")]
        [Min(0.1f)] public float range = 40f;

        [Tooltip("Prefab with a Bullet component.")]
        public Bullet bulletPrefab;
    }
}
