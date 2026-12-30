using InfinityForge.EnvironmentKit;
using UnityEngine;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// The prefabs the cosmetic Range View is dressed with (V6-V8): lane tiles, walls, lights, machinery, the Basic Training Bot and the three
    /// target models, all from the Blender facility kit (Industrial Moody). One asset, created and filled by
    /// Tools &gt; Infinity Forge &gt; Environment &gt; Create and assign Range facility kit. Without it (or with missing prefabs) the Range View falls back to the
    /// plain primitive look, so nothing can break. Data only.
    /// </summary>
    [CreateAssetMenu(menuName = "Infinity Forge/Range Facility Kit", fileName = "RangeFacilityKit")]
    public sealed class RangeFacilityKit : ScriptableObject
    {
        [Header("Lane")]
        public GameObject laneFloor;        // Fac_Lane_Floor_3x16
        public GameObject lanePad;          // Fac_Lane_Pad (parts Pad, Ring)
        public GameObject laneDivider;      // Fac_Lane_Divider_16m
        public GameObject expansionBay;     // Fac_Expansion_Bay

        [Header("Room")]
        public GameObject wallBack;         // Fac_Wall_Back_3m
        public GameObject wallSide;         // Fac_Wall_Side_4m
        public GameObject truss;            // Fac_Truss_3m (parts Truss, Lamp)
        public GameObject pipeRun;          // Fac_Pipe_Run_4m
        public GameObject cableBundle;      // Fac_Cable_Bundle_3m
        public GameObject hazardStrip;      // Fac_Hazard_Strip_3m
        public GameObject floorPlain;       // Fac_Floor_Plain_6x6

        [Header("Machinery and props")]
        public GameObject generator;        // Fac_Machine_Generator (part Fan spins)
        public GameObject compressor;       // Fac_Machine_Compressor
        public GameObject console;          // Fac_Console
        public GameObject weaponRack;       // Fac_Weapon_Rack (ATT_Slot1..4 show unassigned weapons)
        public GameObject crate;            // Fac_Crate_Industrial
        public GameObject barrel;           // Fac_Barrel

        [Header("Robot and targets")]
        public GameObject robot;            // Rbt_TrainingBot
        public GameObject targetPaper;      // Tgt_Paper
        public GameObject targetWood;       // Tgt_Wood
        public GameObject targetSteel;      // Tgt_Steel

        [Header("Atmosphere")]
        [Tooltip("Dust motes / sparks and the sound ambience id of the facility.")]
        public EnvironmentDefinition environment;
        [Tooltip("Up to two real point lights over the lanes (everything else is emissive material). Off = no real lights at all.")]
        public bool useLights = true;
        [Range(0f, 8f)] public float lightIntensity = 3.2f;

        /// <summary>True when everything the lane view needs is assigned (props are optional).</summary>
        public bool IsUsable
        {
            get { return laneFloor != null && lanePad != null && robot != null && targetPaper != null && targetWood != null && targetSteel != null; }
        }

        public GameObject TargetFor(int kind)
        {
            return kind == 0 ? targetPaper : kind == 1 ? targetWood : targetSteel;
        }
    }
}
