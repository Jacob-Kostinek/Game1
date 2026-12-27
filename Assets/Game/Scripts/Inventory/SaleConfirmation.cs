namespace InfinityForge.Inventory
{
    /// <summary>
    /// The "click again to confirm" rule for selling. Presentation code asks Press; it returns true when the
    /// sale should go ahead. Reset whenever the selection changes or the page closes.
    /// </summary>
    public sealed class SaleConfirmation
    {
        public string PendingId { get; private set; }

        public bool IsPending(string weaponId) => weaponId != null && PendingId == weaponId;

        public bool Press(string weaponId, bool needsConfirmation)
        {
            if (!needsConfirmation || PendingId == weaponId)
            {
                PendingId = null;
                return true;
            }

            PendingId = weaponId;
            return false;
        }

        public void Reset() => PendingId = null;
    }
}
