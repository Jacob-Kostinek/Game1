using System;
using System.Collections.Generic;

namespace InfinityForge.Inventory
{
    /// <summary>
    /// Which weapons are locked, by the weapon's unique instance id. The lock belongs to the weapon for its
    /// whole lifetime: it is NOT part of the rolled stats, and it does not depend on where the weapon is
    /// (inventory, equipped, later robots), so equipping or unequipping never changes it.
    /// Locked weapons must be protected from manual, automatic and bulk selling, salvaging and destruction;
    /// every such system must check IsLocked. Locking never blocks equipping, upgrading or robot assignment.
    /// </summary>
    public sealed class ItemLocks
    {
        private readonly HashSet<string> lockedIds = new HashSet<string>();

        public event Action Changed;

        public IReadOnlyCollection<string> LockedIds => lockedIds;

        public bool IsLocked(string weaponId) => weaponId != null && lockedIds.Contains(weaponId);

        /// <summary>Removes every lock (used when a save is reloaded and the saved locks are applied).</summary>
        public void Clear()
        {
            if (lockedIds.Count == 0) return;
            lockedIds.Clear();
            Changed?.Invoke();
        }

        public void SetLocked(string weaponId, bool locked)
        {
            if (weaponId == null) return;
            bool changed = locked ? lockedIds.Add(weaponId) : lockedIds.Remove(weaponId);
            if (changed) Changed?.Invoke();
        }
    }
}
