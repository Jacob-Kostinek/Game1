using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>Scene wrapper that gives the player a CharacterLevel using the configured XP curve.</summary>
    public class PlayerCharacterLevel : MonoBehaviour
    {
        [SerializeField] private LevelCurveConfig curve;

        public CharacterLevel Level { get; private set; }

        private void Awake()
        {
            if (curve == null)
            {
                Debug.LogError("PlayerCharacterLevel: no LevelCurveConfig assigned.", this);
                return;
            }

            Level = new CharacterLevel(curve);
            Level.LevelUp += level => Debug.Log($"Level up! You are now level {level}.", this);
        }
    }
}
