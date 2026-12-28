using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Automation
{
    /// <summary>
    /// All shooting range target types. Create via Assets > Create > Infinity Forge > Target Catalog, then
    /// right-click the asset header in the Inspector and choose "Add Default Targets".
    /// </summary>
    [CreateAssetMenu(fileName = "TargetCatalog", menuName = "Infinity Forge/Target Catalog")]
    public class TargetCatalog : ScriptableObject
    {
        public List<TargetDefinition> targets = new List<TargetDefinition>();

        public bool TryGet(string id, out TargetDefinition target)
        {
            foreach (TargetDefinition candidate in targets)
            {
                if (candidate != null && candidate.id == id)
                {
                    target = candidate;
                    return true;
                }
            }

            target = null;
            return false;
        }

#if UNITY_EDITOR
        /// <summary>Editor helper: adds the agreed preliminary targets that are not in the list yet. Existing entries are never changed.</summary>
        [ContextMenu("Add Default Targets")]
        private void AddDefaultTargets()
        {
            foreach (TargetDefinition fresh in TargetDefinition.DefaultTargets())
            {
                if (!TryGet(fresh.id, out _)) targets.Add(fresh);
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"{name}: default targets added.", this);
        }

        /// <summary>
        /// Editor helper: copies the default ARMOR values onto existing targets with the same id
        /// (targets created before armor existed have armor 0). Health, reward and costs are not changed.
        /// </summary>
        [ContextMenu("Apply Default Armor")]
        private void ApplyDefaultArmor()
        {
            foreach (TargetDefinition fresh in TargetDefinition.DefaultTargets())
            {
                if (TryGet(fresh.id, out TargetDefinition existing)) existing.armor = fresh.armor;
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"{name}: default armor applied.", this);
        }
#endif

        private void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (TargetDefinition target in targets)
            {
                if (target == null) continue;

                if (string.IsNullOrWhiteSpace(target.id)) Debug.LogWarning($"{name}: a target has no id.", this);
                else if (!seen.Add(target.id)) Debug.LogWarning($"{name}: duplicate target id '{target.id}'.", this);

                if (target.health <= 0d) Debug.LogWarning($"{name}: target '{target.id}' needs health above 0.", this);
            }
        }
    }
}
