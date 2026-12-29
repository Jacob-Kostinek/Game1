using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// Designer-editable presentation data (optional asset at Resources/Presentation/PresentationLibrary, created by
    /// Tools > Infinity Forge > Presentation > Create Library). Without the asset the same defaults come from <see cref="PresentationDefaults"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Presentation Library", fileName = "PresentationLibrary")]
    public class PresentationLibrary : ScriptableObject
    {
        public List<WeaponPresentation> weapons = new List<WeaponPresentation>();
        public SurfaceStyle enemyHit = new SurfaceStyle();
        public SurfaceStyle enemyCritHit = new SurfaceStyle();
        public SurfaceStyle obstacleHit = new SurfaceStyle();
        public SurfaceStyle groundHit = new SurfaceStyle();
        public DeathStyle enemyDeath = new DeathStyle();
        public DamageNumberStyle damageDealt = new DamageNumberStyle();
        public DamageNumberStyle damageCritical = new DamageNumberStyle();
        public DamageNumberStyle damageTaken = new DamageNumberStyle();
        public DamageNumberTiming damageTiming = new DamageNumberTiming();
        public EffectLimits limits = new EffectLimits();

        public static PresentationLibrary CreateDefault()
        {
            var lib = CreateInstance<PresentationLibrary>();
            lib.hideFlags = HideFlags.DontSave;
            PresentationDefaults.Populate(lib);
            return lib;
        }

        public WeaponPresentation Find(string weaponId, WeaponCategory category)
        {
            if (!string.IsNullOrEmpty(weaponId))
                for (int i = 0; i < weapons.Count; i++)
                    if (weapons[i] != null && weapons[i].key == weaponId) return weapons[i];
            string catKey = "category:" + category;
            for (int i = 0; i < weapons.Count; i++)
                if (weapons[i] != null && weapons[i].key == catKey) return weapons[i];
            return weapons.Count > 0 ? weapons[0] : null;
        }
    }
}
