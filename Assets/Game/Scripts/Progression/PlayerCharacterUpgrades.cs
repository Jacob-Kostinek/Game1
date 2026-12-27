using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>Scene wrapper holding the player's permanent character upgrades and which ones exist.</summary>
    public class PlayerCharacterUpgrades : MonoBehaviour
    {
        [SerializeField] private CharacterUpgradeDefinition[] definitions;

        public CharacterUpgrades State { get; private set; }
        public CharacterUpgradeDefinition[] Definitions => definitions;

        private void Awake()
        {
            State = new CharacterUpgrades(definitions);
        }
    }
}
