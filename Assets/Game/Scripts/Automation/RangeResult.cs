namespace InfinityForge.Automation
{
    /// <summary>The outcome of a facility request. Anything other than Success changed nothing and cost nothing.</summary>
    public enum RangeResult
    {
        Success = 0,
        FacilityLocked,
        AlreadyUnlocked,
        CharacterLevelTooLow,
        NotEnoughMoney,
        AtMaxCapacity,
        NoFreeLane,
        UnknownTarget,
        TargetAlreadyUnlocked,
        TargetNotUnlocked,
        UnknownRobot,
        WeaponNotFound,
        WeaponIsEquipped,
        WeaponAlreadyAssigned,
        RobotHasNoWeapon,
        InventoryFull,
        DuplicateWeaponId,
        UnknownUpgrade,
        AtMaxLevel
    }

    public static class RangeResultText
    {
        /// <summary>A short player-facing explanation.</summary>
        public static string Describe(this RangeResult result)
        {
            switch (result)
            {
                case RangeResult.Success: return "Done.";
                case RangeResult.FacilityLocked: return "The shooting range has not been bought yet.";
                case RangeResult.AlreadyUnlocked: return "The shooting range is already unlocked.";
                case RangeResult.CharacterLevelTooLow: return "Your character level is too low.";
                case RangeResult.NotEnoughMoney: return "Not enough money.";
                case RangeResult.AtMaxCapacity: return "The facility is at its maximum capacity.";
                case RangeResult.NoFreeLane: return "Every lane already has a robot. Buy another lane first.";
                case RangeResult.UnknownTarget: return "That target does not exist.";
                case RangeResult.TargetAlreadyUnlocked: return "That target is already unlocked.";
                case RangeResult.TargetNotUnlocked: return "That target is not unlocked yet.";
                case RangeResult.UnknownRobot: return "That robot does not exist.";
                case RangeResult.WeaponNotFound: return "That weapon is not in your inventory.";
                case RangeResult.WeaponIsEquipped: return "That weapon is equipped. Equip a different weapon first.";
                case RangeResult.WeaponAlreadyAssigned: return "That weapon is already assigned to a robot.";
                case RangeResult.RobotHasNoWeapon: return "That robot has no weapon.";
                case RangeResult.InventoryFull: return "Your inventory is full. Free a slot first.";
                case RangeResult.DuplicateWeaponId: return "A weapon with the same id already exists. Nothing was changed.";
                case RangeResult.UnknownUpgrade: return "That upgrade does not exist.";
                case RangeResult.AtMaxLevel: return "This upgrade is at its maximum level.";
                default: return result.ToString();
            }
        }
    }
}
