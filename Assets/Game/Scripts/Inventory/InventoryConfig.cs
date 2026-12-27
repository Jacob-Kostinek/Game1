using UnityEngine;

namespace InfinityForge.Inventory
{
    /// <summary>Inventory settings. Create via Assets > Create > Infinity Forge > Inventory Config.</summary>
    [CreateAssetMenu(fileName = "InventoryConfig", menuName = "Infinity Forge/Inventory Config")]
    public class InventoryConfig : ScriptableObject
    {
        [Tooltip("How many weapons the inventory can hold. Storage expansion comes later.")]
        [Min(1)] public int capacity = 50;
    }
}
