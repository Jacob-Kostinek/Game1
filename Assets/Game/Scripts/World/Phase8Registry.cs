using System.Collections.Generic;
using InfinityForge.Enemies;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// The project assets the runtime world needs, referenced from one asset in a Resources folder (Assets/Game/Resources/Phase8Registry.asset). It is created and
    /// refreshed by the editor menu "Infinity Forge > Phase 8 > Create or Update World Registry". Without it the game still runs: other arenas then have a plain
    /// floor and the base enemy model (see Docs/PHASE8_WORLD.md).
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Phase 8 Registry", fileName = "Phase8Registry")]
    public sealed class Phase8Registry : ScriptableObject
    {
        public const string ResourceName = "Phase8Registry";
        public List<GameObject> kitPrefabs = new List<GameObject>();
        public GameObject[] characterPrefabs = new GameObject[6];   // indexed by SpeciesId
        public EnemyController enemyPrefab;
        public Material telegraphMaterial;
        public Material projectileMaterial;

        private Dictionary<string, GameObject> kit;

        public GameObject Kit(string id)
        {
            if (kit == null)
            {
                kit = new Dictionary<string, GameObject>();
                for (int i = 0; i < kitPrefabs.Count; i++) if (kitPrefabs[i] != null) kit[kitPrefabs[i].name] = kitPrefabs[i];
            }
            return id != null && kit.TryGetValue(id, out GameObject go) ? go : null;
        }

        public GameObject Character(SpeciesId s) { int i = (int)s; return characterPrefabs != null && i >= 0 && i < characterPrefabs.Length ? characterPrefabs[i] : null; }
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldAssets
    {
        private static Phase8Registry cached;
        public static Phase8Registry Registry { get { if (cached == null) cached = Resources.Load<Phase8Registry>(Phase8Registry.ResourceName); return cached; } }
    }
}
