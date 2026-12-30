using System.Collections.Generic;
using InfinityForge.Enemies;
using InfinityForge.World;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools
{
    /// <summary>Creates or refreshes Assets/Game/Resources/Phase8Registry.asset and the two small materials the combat presentation uses.</summary>
    public static class Phase8RegistryTools
    {
        private const string RegistryPath = "Assets/Game/Resources/Phase8Registry.asset";
        private const string KitFolder = "Assets/Game/Prefabs/Environment";
        private const string CharFolder = "Assets/Game/Prefabs/Characters";
        private const string EnemyPrefabPath = "Assets/Game/Prefabs/Enemy.prefab";
        private const string MaterialFolder = "Assets/Game/Materials/Phase8";

        [MenuItem("Infinity Forge/Phase 8/Create or Update World Registry")]
        public static void CreateOrUpdate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Game/Resources")) AssetDatabase.CreateFolder("Assets/Game", "Resources");
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Game/Materials", "Phase8");

            var reg = AssetDatabase.LoadAssetAtPath<Phase8Registry>(RegistryPath);
            if (reg == null) { reg = ScriptableObject.CreateInstance<Phase8Registry>(); AssetDatabase.CreateAsset(reg, RegistryPath); }

            reg.kitPrefabs = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { KitFolder }))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (go != null) reg.kitPrefabs.Add(go);
            }
            reg.characterPrefabs = new GameObject[6];
            string[] names = { "Swarmer", "Skitter", "Spitter", "Brute", "Elder", "Colossus" };
            for (int i = 0; i < 6; i++) reg.characterPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(CharFolder + "/Chr_" + names[i] + ".prefab");
            reg.dimensionCharacterPrefabs = new List<GameObject>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab Chr_", new[] { CharFolder }))
            {
                var cg = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (cg != null && cg.name.Split('_').Length == 3) reg.dimensionCharacterPrefabs.Add(cg);
            }
            var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            reg.enemyPrefab = enemy != null ? enemy.GetComponent<EnemyController>() : null;
            reg.telegraphMaterial = EnsureMaterial("Phase8_Telegraph", new Color(1f, 0.25f, 0.15f, 0.45f), true);
            reg.projectileMaterial = EnsureMaterial("Phase8_Projectile", new Color(1f, 0.55f, 0.2f, 1f), false);
            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            int chars = 0; for (int i = 0; i < 6; i++) if (reg.characterPrefabs[i] != null) chars++;
            Debug.Log("[Phase 8] Registry updated: " + reg.kitPrefabs.Count + " kit prefabs, " + chars + "/6 character prefabs, enemy prefab " + (reg.enemyPrefab != null ? "found" : "MISSING") + ".");
        }

        private static Material EnsureMaterial(string name, Color color, bool transparent)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh) { name = name };
            m.SetColor("_BaseColor", color); m.SetColor("_Color", color);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
