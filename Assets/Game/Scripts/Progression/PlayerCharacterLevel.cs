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
            // Phase 7: the XP curve comes from the central balance (anchored curve, cap 120). The old LevelCurveConfig field is kept only so existing
            // scenes keep their reference; it is no longer used.
            Level = new CharacterLevel(ProgressionRuntime.XpCurve);
            Level.LevelUp += level => Debug.Log($"Level up! You are now level {level}.", this);
        }
    }
}
