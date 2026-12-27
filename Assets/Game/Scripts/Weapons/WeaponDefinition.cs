using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// The unchanging template for one weapon type (Pistol, SMG, ...). Individual dropped weapons are
    /// WeaponInstance objects that point back to this by id. Base values are the item level 1,
    /// average-roll reference; rolls and item level scale them when an instance is generated.
    /// Create via Assets > Create > Infinity Forge > Weapon Definition.
    ///
    /// Suggested starting values (all editable):
    ///   Pistol         damage 10, 4 shots/s, bullet speed 30, range 40
    ///   SMG            damage 5,  10 shots/s, bullet speed 32, range 35
    ///   Assault Rifle  damage 14, 6 shots/s, bullet speed 40, range 50
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponDefinition", menuName = "Infinity Forge/Weapon Definition")]
    public class WeaponDefinition : ScriptableObject
    {
        [Tooltip("Permanent unique id, used in saves. Lowercase, no spaces, e.g. weapon_pistol. Never change it after release.")]
        public string id = "weapon_pistol";

        public string displayName = "Pistol";
        public WeaponCategory category = WeaponCategory.Pistol;

        [Tooltip("Damage per bullet at item level 1 with an average roll.")]
        public double baseDamage = 10d;

        [Tooltip("Shots per second at item level 1 with an average roll.")]
        public double baseShotsPerSecond = 4d;

        [Tooltip("Bullet speed in world units per second. Not rolled.")]
        [Min(0.1f)] public float bulletSpeed = 30f;

        [Tooltip("Maximum bullet travel distance. Not rolled.")]
        [Min(0.1f)] public float range = 40f;

        [Tooltip("Prefab with a Bullet component (and no collider). Placeholder art is fine.")]
        public Bullet bulletPrefab;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"WeaponDefinition '{name}' has no id.", this);
            if (baseDamage < 0d) baseDamage = 0d;
            if (baseShotsPerSecond < 0.01d) baseShotsPerSecond = 0.01d;
        }
    }
}
