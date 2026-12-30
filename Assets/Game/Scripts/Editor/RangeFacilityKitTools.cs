#if UNITY_EDITOR
using System.Collections.Generic;
using InfinityForge.EnvironmentKit;
using InfinityForge.RangeView;
using InfinityForge.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// V6-V8: creates the RangeFacilityKit asset from the generated facility / robot / target prefabs and assigns it to the Shooting Range page
    /// (RangeViewSettings.facilityKit) in the Arena scene. Safe to run again: it refills the same asset.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RangeFacilityKitTools
    {
        private const string ArenaScenePath = "Assets/Game/Scenes/Arena.unity";
        private const string KitPath = "Assets/Game/Data/Environment/RangeFacilityKit.asset";
        private const string FacilityDefinition = "Assets/Game/Data/Environment/Env_ShootingRange.asset";

        [MenuItem("Tools/Infinity Forge/Environment/Create and assign Range facility kit (V7)")]
        public static void CreateAndAssign()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[V7] Leave Play Mode first."); return; }
            GrasslandsArenaBuilder.CreateDefinitions();

            var missing = new List<string>();
            RangeFacilityKit kit = AssetDatabase.LoadAssetAtPath<RangeFacilityKit>(KitPath);
            if (kit == null)
            {
                kit = ScriptableObject.CreateInstance<RangeFacilityKit>();
                AssetDatabase.CreateAsset(kit, KitPath);
            }

            kit.laneFloor = Load("Facility", "Fac_Lane_Floor_3x16", missing);
            kit.lanePad = Load("Facility", "Fac_Lane_Pad", missing);
            kit.laneDivider = Load("Facility", "Fac_Lane_Divider_16m", missing);
            kit.expansionBay = Load("Facility", "Fac_Expansion_Bay", missing);
            kit.wallBack = Load("Facility", "Fac_Wall_Back_3m", missing);
            kit.wallSide = Load("Facility", "Fac_Wall_Side_4m", missing);
            kit.truss = Load("Facility", "Fac_Truss_3m", missing);
            kit.pipeRun = Load("Facility", "Fac_Pipe_Run_4m", missing);
            kit.cableBundle = Load("Facility", "Fac_Cable_Bundle_3m", missing);
            kit.hazardStrip = Load("Facility", "Fac_Hazard_Strip_3m", missing);
            kit.floorPlain = Load("Facility", "Fac_Floor_Plain_6x6", missing);
            kit.generator = Load("Facility", "Fac_Machine_Generator", missing);
            kit.compressor = Load("Facility", "Fac_Machine_Compressor", missing);
            kit.console = Load("Facility", "Fac_Console", missing);
            kit.weaponRack = Load("Facility", "Fac_Weapon_Rack", missing);
            kit.crate = Load("Facility", "Fac_Crate_Industrial", missing);
            kit.barrel = Load("Facility", "Fac_Barrel", missing);
            kit.robot = Load("Robots", "Rbt_TrainingBot", missing);
            kit.targetPaper = Load("Targets", "Tgt_Paper", missing);
            kit.targetWood = Load("Targets", "Tgt_Wood", missing);
            kit.targetSteel = Load("Targets", "Tgt_Steel", missing);
            kit.environment = AssetDatabase.LoadAssetAtPath<EnvironmentDefinition>(FacilityDefinition);
            EditorUtility.SetDirty(kit);
            AssetDatabase.SaveAssets();

            if (missing.Count > 0)
                Debug.LogWarning("[V7] Missing prefabs (run 3g Generate facility, robot and targets, then 4 Build missing prefabs): " + string.Join(", ", missing)
                                 + "\nThe kit asset exists but the Range View keeps the plain look until the lane essentials (floor, pad, robot, three targets) are present.");

            if (SceneManager.GetActiveScene().path != ArenaScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ArenaScenePath, OpenSceneMode.Single);
            }
            var page = Object.FindAnyObjectByType<ShootingRangePageView>(FindObjectsInactive.Include);
            if (page == null) { Debug.LogError("[V7] No ShootingRangePageView found in the Arena scene."); return; }
            var so = new SerializedObject(page);
            SerializedProperty prop = so.FindProperty("rangeViewSettings.facilityKit");
            if (prop == null) { Debug.LogError("[V7] RangeViewSettings.facilityKit not found (did the scripts compile?)."); return; }
            prop.objectReferenceValue = kit;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[V7] Range facility kit assigned to the Shooting Range page. Usable: " + kit.IsUsable + ". Scene saved.");
        }

        private static GameObject Load(string folder, string name, List<string> missing)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/" + folder + "/" + name + ".prefab");
            if (go == null) missing.Add(name);
            return go;
        }
    }
}
#endif
