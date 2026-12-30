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

        public List<GameObject> dimensionCharacterPrefabs = new List<GameObject>();   // Chr_<Key>_<Species> (Phase 11), looked up by name

        private Dictionary<string, GameObject> kit;
        private Dictionary<string, GameObject> dimChars;

        /// <summary>The dimension-specific model of a species, or the Grasslands model when that variant has not been generated yet.</summary>
        /// <summary>The unique model of a boss (new dimensions), or null when it is not generated or the boss is a Grasslands boss.</summary>
        public GameObject BossCharacter(string bossId)
        {
            string n = WorldExpansion.BossModelName(bossId);
            if (n == null) return null;
            Character(null, SpeciesId.Swarmer);                      // builds the lookup
            return dimChars.TryGetValue(n, out GameObject go) ? go : null;
        }

        public GameObject Character(string dimensionId, SpeciesId s)
        {
            if (dimChars == null)
            {
                dimChars = new Dictionary<string, GameObject>();
                for (int i = 0; i < dimensionCharacterPrefabs.Count; i++) if (dimensionCharacterPrefabs[i] != null) dimChars[dimensionCharacterPrefabs[i].name] = dimensionCharacterPrefabs[i];
            }
            string key = WorldExpansion.ModelKey(dimensionId);
            if (key != null && dimChars.TryGetValue("Chr_" + key + "_" + s, out GameObject go)) return go;
            return Character(s);
        }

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
