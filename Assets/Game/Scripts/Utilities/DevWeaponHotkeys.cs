#if UNITY_EDITOR || DEBUG
using System.Globalization;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL (Editor and debug builds only).
    /// F4: generate one test weapon and log it.
    /// F6: simulate 100,000 rarity rolls. Shift+F6: simulate 1,000,000. Only a summary is logged.
    /// </summary>
    public class DevWeaponHotkeys : MonoBehaviour
    {
        [SerializeField] private WeaponGenerationConfig generationConfig;
        [SerializeField] private WeaponDefinition[] definitions;
        [SerializeField, Min(1)] private int testItemLevel = 1;

        [Tooltip("When on, F4 always generates this rarity instead of rolling one.")]
        [SerializeField] private bool forceRarity;
        [SerializeField] private Rarity forcedRarity = Rarity.Legendary;

        [SerializeField] private long simulationRolls = 100000L;
        [SerializeField] private long bigSimulationRolls = 1000000L;

        private WeaponGenerator generator;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f4Key.wasPressedThisFrame && !keyboard.leftCtrlKey.isPressed && !keyboard.rightCtrlKey.isPressed) GenerateOne();   // Ctrl+F4 = Phase 8 world dev panel

            if (keyboard.f6Key.wasPressedThisFrame)
            {
                bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                Simulate(shift ? bigSimulationRolls : simulationRolls);
            }
        }

        private bool EnsureGenerator()
        {
            if (generationConfig == null)
            {
                Debug.LogWarning("DevWeaponHotkeys: assign a Weapon Generation Config.", this);
                return false;
            }
            if (generator == null) generator = new WeaponGenerator(generationConfig, new SystemRandomSource());
            return true;
        }

        private void GenerateOne()
        {
            if (!EnsureGenerator()) return;
            if (definitions == null || definitions.Length == 0)
            {
                Debug.LogWarning("DevWeaponHotkeys: add at least one Weapon Definition.", this);
                return;
            }

            WeaponDefinition definition = definitions[Random.Range(0, definitions.Length)];
            if (definition == null) return;

            WeaponInstance weapon = forceRarity
                ? generator.Generate(definition, forcedRarity, testItemLevel)
                : generator.GenerateRandom(definition, testItemLevel);

            CultureInfo c = CultureInfo.InvariantCulture;
            Debug.Log(string.Format(c,
                "[Weapon] {0} {1}  Lv {2} | Damage {3} (roll {4:P0}) | Fire rate {5}/s (roll {6:P0}) | id {7}",
                generationConfig.GetTier(weapon.Rarity).displayName, definition.displayName, weapon.ItemLevel,
                weapon.Damage.ToString("F2", c), weapon.DamageRollQuality,
                weapon.ShotsPerSecond.ToString("F2", c), weapon.FireRateRollQuality, weapon.Id));
        }

        private void Simulate(long rolls)
        {
            if (!EnsureGenerator()) return;
            Debug.Log(RarityRollSimulator.Run(generationConfig, generator, rolls));
        }
    }
}
#endif
