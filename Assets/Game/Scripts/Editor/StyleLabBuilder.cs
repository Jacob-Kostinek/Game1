#if UNITY_EDITOR
using System.IO;
using InfinityForge.StyleLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using InfinityForge.Visual;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Editor menu that builds the Style Lab scene (Tasks V1.1/V1.2):
    /// Tools > Infinity Forge > Style Lab > Build Style Lab shell (V1.1).
    /// Creates (only if missing) three VisualProfile assets in Assets/Game/Data/Visual and the scene Assets/Game/Scenes/Dev/StyleLab.unity (NOT added to Build Settings).
    /// Existing profile assets are never overwritten (so your tweaks survive a rebuild); the scene is rebuilt each time.
    /// All content (environments, models, effects) is generated at runtime by StyleLabStage, so the scene stays tiny. Does not touch the Arena/Bootstrap scenes or any gameplay asset.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class StyleLabBuilder
    {
        private const string ProfileFolder = "Assets/Game/Data/Visual";
        private const string SceneFolder = "Assets/Game/Scenes/Dev";
        private const string ScenePath = SceneFolder + "/StyleLab.unity";

        [MenuItem("Tools/Infinity Forge/Style Lab/Build Style Lab scene (V1.2)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Game", "Data");
            EnsureFolder("Assets/Game/Data", "Visual");
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game/Scenes", "Dev");

            VisualProfile a = EnsureProfile("A_FacetedClean", MakeFacetedClean);
            VisualProfile b = EnsureProfile("B_IndustrialMoody", MakeIndustrialMoody);
            VisualProfile c = EnsureProfile("C_ToonBold", MakeToonBold);
            VisualProfile d = EnsureProfile("D_FacetedNatural", MakeFacetedNatural);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // light + camera
            GameObject lightGo = new GameObject("Key Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.fieldOfView = 60f;
            camGo.transform.position = new Vector3(0f, 14f, -9f);
            camGo.transform.rotation = Quaternion.Euler(57.3f, 0f, 0f);

            // controller + applier
            GameObject lab = new GameObject("StyleLab");
            ProfileApplier applier = lab.AddComponent<ProfileApplier>();
            applier.Configure(light, cam);
            StyleLabController controller = lab.AddComponent<StyleLabController>();
            controller.Configure(new[] { a, b, c, d }, applier);

            // V1.2: all lab content (environments, characters, effects) is built at runtime by the stage.
            StyleLabStage stage = lab.AddComponent<StyleLabStage>();
            stage.Configure(controller, applier, cam, MakeShaderReferences());

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Built " + ScenePath + ". Press Play; F1 = lab panel, keys 0-4 style, 5/6 environment, Home = perf overlay, End = capture.");
        }

        [MenuItem("Tools/Infinity Forge/Style Lab/Reset visual profiles A-D to defaults")]
        public static void ResetProfiles()
        {
            if (!EditorUtility.DisplayDialog("Reset visual profiles",
                "Overwrite A_FacetedClean, B_IndustrialMoody, C_ToonBold and D_FacetedNatural with the built-in defaults? Your edits to those four assets are lost.", "Reset", "Cancel")) return;
            EnsureFolder("Assets/Game", "Data");
            EnsureFolder("Assets/Game/Data", "Visual");
            OverwriteProfile("A_FacetedClean", MakeFacetedClean);
            OverwriteProfile("B_IndustrialMoody", MakeIndustrialMoody);
            OverwriteProfile("C_ToonBold", MakeToonBold);
            OverwriteProfile("D_FacetedNatural", MakeFacetedNatural);
            AssetDatabase.SaveAssets();
            Debug.Log("[StyleLab] Visual profiles A-D reset to defaults.");
        }

        private static void OverwriteProfile(string fileName, System.Action<VisualProfile> fill)
        {
            string path = ProfileFolder + "/" + fileName + ".asset";
            VisualProfile p = AssetDatabase.LoadAssetAtPath<VisualProfile>(path);
            if (p == null) { EnsureProfile(fileName, fill); return; }
            VisualProfile fresh = ScriptableObject.CreateInstance<VisualProfile>();
            fill(fresh);
            EditorUtility.CopySerialized(fresh, p);
            EditorUtility.SetDirty(p);
            Object.DestroyImmediate(fresh);
        }

        // Reference materials keep the lab shaders (and URP Lit fallback) inside development builds.
        private static Material[] MakeShaderReferences()
        {
            EnsureFolder("Assets/Game", "Materials");
            EnsureFolder("Assets/Game/Materials", "StyleLab");
            string[] shaderNames = { "InfinityForge/Stylized", "InfinityForge/Outline", "Universal Render Pipeline/Lit" };
            string[] fileNames = { "IF_Stylized_Reference", "IF_Outline_Reference", "URP_Lit_Reference" };
            System.Collections.Generic.List<Material> result = new System.Collections.Generic.List<Material>();
            for (int i = 0; i < shaderNames.Length; i++)
            {
                Shader sh = Shader.Find(shaderNames[i]);
                if (sh == null) continue;
                string path = "Assets/Game/Materials/StyleLab/" + fileNames[i] + ".mat";
                Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(sh);
                    AssetDatabase.CreateAsset(m, path);
                }
                result.Add(m);
            }
            return result.ToArray();
        }

        // ---------------- profiles ----------------

        private static VisualProfile EnsureProfile(string fileName, System.Action<VisualProfile> fill)
        {
            string path = ProfileFolder + "/" + fileName + ".asset";
            VisualProfile existing = AssetDatabase.LoadAssetAtPath<VisualProfile>(path);
            if (existing != null) return existing;
            VisualProfile p = ScriptableObject.CreateInstance<VisualProfile>();
            fill(p);
            AssetDatabase.CreateAsset(p, path);
            return p;
        }

        private static void MakeFacetedClean(VisualProfile p)
        {
            p.displayName = "A - Faceted Clean";
            p.style = VisualStyleId.FacetedClean;
            p.ground = new Color(0.36f, 0.55f, 0.32f);
            p.keyLightColor = new Color(1f, 0.96f, 0.88f);
            p.keyLightIntensity = 1.15f;
            p.keyLightEuler = new Vector3(50f, -30f, 0f);
            p.ambientColor = new Color(0.5f, 0.55f, 0.65f);
            p.backgroundColor = new Color(0.56f, 0.76f, 0.95f);
            p.fog = true;
            p.fogColor = new Color(0.65f, 0.8f, 0.92f);
            p.fogDensity = 0.006f;
            p.faceting = true;
            p.toonBands = 0;
            p.rimStrength = 0.35f;
            p.emissionScale = 1f;
            p.additionalLightStrength = 0.8f;
            p.outlineWidth = 1f;
            p.outlineStrength = 0.35f;
            p.bloomIntensity = 0.25f;
            p.vignetteIntensity = 0.12f;
        }

        private static void MakeIndustrialMoody(VisualProfile p)
        {
            p.displayName = "B - Industrial Moody";
            p.style = VisualStyleId.IndustrialMoody;
            p.ground = new Color(0.16f, 0.18f, 0.22f);
            p.keyLightColor = new Color(0.75f, 0.85f, 1f);
            p.keyLightIntensity = 0.8f;
            p.keyLightEuler = new Vector3(55f, 40f, 0f);
            p.ambientColor = new Color(0.12f, 0.15f, 0.2f);
            p.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
            p.fog = true;
            p.fogColor = new Color(0.06f, 0.08f, 0.11f);
            p.fogDensity = 0.02f;
            p.faceting = true;
            p.toonBands = 0;
            p.rimStrength = 0.6f;
            p.emissionScale = 2.2f;
            p.additionalLightStrength = 1.3f;
            p.outlineWidth = 1f;
            p.outlineStrength = 0.15f;
            p.bloomIntensity = 0.5f;
            p.vignetteIntensity = 0.35f;
        }

        private static void MakeFacetedNatural(VisualProfile p)
        {
            p.displayName = "D - Faceted Natural";
            p.style = VisualStyleId.FacetedNatural;
            p.ground = new Color(0.36f, 0.55f, 0.32f);
            p.keyLightColor = new Color(1f, 0.95f, 0.84f);
            p.keyLightIntensity = 1.25f;
            p.keyLightEuler = new Vector3(50f, -30f, 0f);
            p.ambientColor = new Color(0.5f, 0.56f, 0.66f);
            p.backgroundColor = new Color(0.56f, 0.76f, 0.95f);
            p.fog = true;
            p.fogColor = new Color(0.7f, 0.82f, 0.93f);
            p.fogDensity = 0.005f;
            p.faceting = true;          // environment keeps Faceted Clean's shaded detail
            p.smoothCharacters = true;  // characters/weapons keep Plain's natural smooth shading
            p.toonBands = 0;
            p.rimStrength = 0.22f;      // subtle
            p.emissionScale = 1f;
            p.additionalLightStrength = 0.8f;
            p.outlineWidth = 1f;
            p.outlineStrength = 0f;     // no outlines on ordinary characters/enemies
            p.specialOutlineStrength = 1f; // reserved: selected / interactable / important
            p.bloomIntensity = 0.12f;
            p.vignetteIntensity = 0.08f;
        }

        private static void MakeToonBold(VisualProfile p)
        {
            p.displayName = "C - Toon Bold";
            p.style = VisualStyleId.ToonBold;
            p.ground = new Color(0.4f, 0.7f, 0.35f);
            p.keyLightColor = Color.white;
            p.keyLightIntensity = 1.3f;
            p.keyLightEuler = new Vector3(50f, -30f, 0f);
            p.ambientColor = new Color(0.55f, 0.55f, 0.6f);
            p.backgroundColor = new Color(0.45f, 0.7f, 1f);
            p.fog = false;
            p.faceting = false;
            p.toonBands = 3;
            p.rimStrength = 0.8f;
            p.emissionScale = 1.3f;
            p.additionalLightStrength = 0.8f;
            p.outlineWidth = 1.2f;
            p.outlineStrength = 1f;
            p.bloomIntensity = 0.15f;
            p.vignetteIntensity = 0.1f;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        // ------------------------------------------------------------------ V1.3 dimension palette boards
        private const string DimFolder = "Assets/Game/Data/Visual/Dimensions";
        private const string PaletteScenePath = SceneFolder + "/StyleLabPalettes.unity";

        [MenuItem("Tools/Infinity Forge/Style Lab/Build palette boards scene (V1.3)")]
        public static void BuildPaletteBoards()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder("Assets/Game", "Data");
            EnsureFolder("Assets/Game/Data", "Visual");
            EnsureFolder("Assets/Game/Data/Visual", "Dimensions");
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game/Scenes", "Dev");

            VisualProfile[] profiles = new VisualProfile[PaletteDefs.Length];
            for (int i = 0; i < PaletteDefs.Length; i++)
            {
                PaletteDef d = PaletteDefs[i];
                string path = DimFolder + "/Dim_" + d.file + ".asset";
                VisualProfile p = AssetDatabase.LoadAssetAtPath<VisualProfile>(path);
                if (p == null)
                {
                    p = ScriptableObject.CreateInstance<VisualProfile>();
                    d.Fill(p);
                    AssetDatabase.CreateAsset(p, path);
                }
                profiles[i] = p;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject lightGo = new GameObject("Key Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            GameObject lab = new GameObject("PaletteBoards");
            ProfileApplier applier = lab.AddComponent<ProfileApplier>();
            applier.Configure(light, cam);
            PaletteBoardStage stage = lab.AddComponent<PaletteBoardStage>();
            stage.Configure(profiles, applier, cam, MakeShaderReferences());

            EditorSceneManager.SaveScene(scene, PaletteScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Built " + PaletteScenePath + ". Profiles in " + DimFolder + " (delete an asset to regenerate its default). Keys: [ ] or arrows = board, 1/2 camera, L swatches, Home perf, End capture.");
        }

        private class PaletteDef
        {
            public string file;
            public System.Action<VisualProfile> Fill;
        }

        private static PaletteDef Dim(string file, string style, Color ground, Color primary, Color secondary, Color accent, Color emissive,
            Color key, float keyI, Vector3 keyEuler, Color ambient, Color bg, Color fog, float fogDensity,
            float rim, float emission, float addLight, float bloom, float vignette, float envEffects)
        {
            return new PaletteDef
            {
                file = file,
                Fill = p =>
                {
                    p.displayName = file + " (" + style + ")";
                    p.style = VisualStyleId.Custom;
                    p.ground = ground; p.primary = primary; p.secondary = secondary; p.accent = accent; p.emissive = emissive;
                    p.keyLightColor = key; p.keyLightIntensity = keyI; p.keyLightEuler = keyEuler; p.ambientColor = ambient;
                    p.backgroundColor = bg; p.fog = true; p.fogColor = fog; p.fogDensity = fogDensity;
                    p.faceting = true; p.smoothCharacters = true; p.toonBands = 0;
                    p.rimStrength = rim; p.emissionScale = emission; p.additionalLightStrength = addLight;
                    p.outlineWidth = 1f; p.outlineStrength = 0f; p.specialOutlineStrength = 1f;
                    p.bloomIntensity = bloom; p.vignetteIntensity = vignette; p.environmentEffectIntensity = envEffects;
                }
            };
        }

        // Preliminary starting points taken from the director's creative direction (V1.3). Review and tweak the assets freely.
        private static readonly PaletteDef[] PaletteDefs =
        {
            Dim("Grasslands", "Faceted Natural", new Color(0.36f, 0.58f, 0.3f), new Color(0.28f, 0.55f, 0.25f), new Color(0.45f, 0.32f, 0.2f), new Color(0.62f, 0.6f, 0.52f), new Color(1f, 0.9f, 0.5f),
                new Color(1f, 0.95f, 0.84f), 1.25f, new Vector3(50f, -30f, 0f), new Color(0.5f, 0.56f, 0.66f), new Color(0.56f, 0.76f, 0.95f), new Color(0.7f, 0.82f, 0.93f), 0.005f, 0.22f, 1f, 0.8f, 0.12f, 0.08f, 1f),
            Dim("Wasteland", "Industrial Weathered", new Color(0.45f, 0.36f, 0.27f), new Color(0.55f, 0.3f, 0.18f), new Color(0.38f, 0.37f, 0.36f), new Color(0.8f, 0.5f, 0.2f), new Color(1f, 0.6f, 0.2f),
                new Color(1f, 0.8f, 0.6f), 1.0f, new Vector3(35f, -50f, 0f), new Color(0.45f, 0.4f, 0.36f), new Color(0.72f, 0.6f, 0.48f), new Color(0.7f, 0.6f, 0.48f), 0.014f, 0.2f, 1f, 0.8f, 0.1f, 0.18f, 1f),
            Dim("ForgottenSands", "Ancient Mystical", new Color(0.86f, 0.7f, 0.45f), new Color(0.8f, 0.65f, 0.42f), new Color(0.65f, 0.5f, 0.32f), new Color(0.95f, 0.75f, 0.25f), new Color(0.2f, 0.85f, 0.8f),
                new Color(1f, 0.88f, 0.65f), 1.4f, new Vector3(55f, -20f, 0f), new Color(0.6f, 0.55f, 0.5f), new Color(0.95f, 0.85f, 0.65f), new Color(0.93f, 0.82f, 0.62f), 0.006f, 0.25f, 1.1f, 0.8f, 0.2f, 0.1f, 1f),
            Dim("FrozenRealm", "Crystal Frost", new Color(0.85f, 0.9f, 0.95f), new Color(0.6f, 0.8f, 0.95f), new Color(0.75f, 0.82f, 0.9f), new Color(0.8f, 0.85f, 0.9f), new Color(0.4f, 0.8f, 1f),
                new Color(0.8f, 0.9f, 1f), 1.15f, new Vector3(60f, -25f, 0f), new Color(0.5f, 0.6f, 0.75f), new Color(0.72f, 0.84f, 0.95f), new Color(0.78f, 0.87f, 0.95f), 0.014f, 0.25f, 1.2f, 0.8f, 0.25f, 0.1f, 1f),
            Dim("Inferno", "Volcanic Moody", new Color(0.14f, 0.1f, 0.1f), new Color(0.2f, 0.15f, 0.15f), new Color(0.3f, 0.14f, 0.12f), new Color(0.7f, 0.2f, 0.1f), new Color(1f, 0.4f, 0.1f),
                new Color(1f, 0.45f, 0.3f), 0.6f, new Vector3(40f, -35f, 0f), new Color(0.22f, 0.14f, 0.14f), new Color(0.1f, 0.04f, 0.04f), new Color(0.2f, 0.07f, 0.05f), 0.016f, 0.3f, 1.4f, 1f, 0.45f, 0.3f, 1f),
            Dim("Cyberworld", "Industrial Moody", new Color(0.08f, 0.09f, 0.12f), new Color(0.14f, 0.16f, 0.22f), new Color(0.2f, 0.22f, 0.3f), new Color(0.6f, 0.3f, 1f), new Color(0.2f, 0.7f, 1f),
                new Color(0.55f, 0.65f, 0.9f), 0.55f, new Vector3(50f, -30f, 0f), new Color(0.16f, 0.18f, 0.28f), new Color(0.03f, 0.04f, 0.08f), new Color(0.05f, 0.07f, 0.14f), 0.012f, 0.3f, 1.3f, 1f, 0.4f, 0.25f, 1f),
            Dim("Void", "Cosmic Surreal", new Color(0.07f, 0.05f, 0.12f), new Color(0.16f, 0.12f, 0.26f), new Color(0.25f, 0.16f, 0.4f), new Color(0.7f, 0.3f, 0.9f), new Color(0.65f, 0.35f, 1f),
                new Color(0.7f, 0.55f, 1f), 0.5f, new Vector3(30f, 40f, 0f), new Color(0.2f, 0.14f, 0.32f), new Color(0.02f, 0.01f, 0.05f), new Color(0.08f, 0.04f, 0.16f), 0.012f, 0.3f, 1.3f, 1f, 0.4f, 0.25f, 1f),
            Dim("CelestialRealm", "Divine Radiance", new Color(0.95f, 0.95f, 0.98f), new Color(0.96f, 0.96f, 0.98f), new Color(0.8f, 0.88f, 0.98f), new Color(1f, 0.82f, 0.35f), new Color(1f, 0.95f, 0.7f),
                new Color(1f, 0.96f, 0.85f), 1.35f, new Vector3(65f, -15f, 0f), new Color(0.7f, 0.72f, 0.8f), new Color(0.8f, 0.9f, 1f), new Color(0.9f, 0.94f, 1f), 0.008f, 0.2f, 1.2f, 0.8f, 0.3f, 0.05f, 1f),
            Dim("AutomationFacility", "Industrial Moody", new Color(0.17f, 0.18f, 0.2f), new Color(0.3f, 0.32f, 0.36f), new Color(0.22f, 0.24f, 0.28f), new Color(0.95f, 0.75f, 0.1f), new Color(0.25f, 0.65f, 1f),
                new Color(0.7f, 0.78f, 0.95f), 0.7f, new Vector3(55f, -25f, 0f), new Color(0.28f, 0.3f, 0.38f), new Color(0.05f, 0.06f, 0.09f), new Color(0.08f, 0.1f, 0.14f), 0.008f, 0.3f, 1.2f, 1f, 0.3f, 0.2f, 1f),
        };

        // ------------------------------------------------------------------ V1.4 Camera Lab
        private const string CameraProfileFolder = "Assets/Game/Data/Camera";
        private const string CameraLabScenePath = SceneFolder + "/CameraLab.unity";

        [MenuItem("Tools/Infinity Forge/Style Lab/Build Camera Lab scene (V1.4)")]
        public static void BuildCameraLab()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureFolder("Assets/Game", "Data");
            EnsureFolder("Assets/Game/Data", "Visual");
            EnsureFolder("Assets/Game/Data", "Camera");
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game/Scenes", "Dev");

            VisualProfile a = EnsureProfile("A_FacetedClean", MakeFacetedClean);
            VisualProfile b = EnsureProfile("B_IndustrialMoody", MakeIndustrialMoody);
            VisualProfile c = EnsureProfile("C_ToonBold", MakeToonBold);
            VisualProfile d = EnsureProfile("D_FacetedNatural", MakeFacetedNatural);

            // seven camera profiles (created only if missing, so your tuning of the assets survives rebuilds; C0 mirrors the production camera)
            CameraProfile[] cams = new CameraProfile[CameraPresets.Names.Length];
            for (int i = 0; i < cams.Length; i++)
            {
                string file = "C" + i + "_" + CameraPresets.Names[i].Substring(3).Replace(" ", "");
                string path = CameraProfileFolder + "/" + file + ".asset";
                CameraProfile p = AssetDatabase.LoadAssetAtPath<CameraProfile>(path);
                if (p == null)
                {
                    p = ScriptableObject.CreateInstance<CameraProfile>();
                    p.displayName = CameraPresets.Names[i];
                    p.note = CameraPresets.Notes[i];
                    p.settings = CameraPresets.Make(i);
                    AssetDatabase.CreateAsset(p, path);
                }
                cams[i] = p;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject lightGo = new GameObject("Key Light");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.fieldOfView = 60f;
            camGo.transform.position = new Vector3(0f, 14f, -9f);
            camGo.transform.rotation = Quaternion.Euler(57.3f, 0f, 0f);

            GameObject lab = new GameObject("CameraLab");
            ProfileApplier applier = lab.AddComponent<ProfileApplier>();
            applier.Configure(light, cam);
            StyleLabController controller = lab.AddComponent<StyleLabController>();
            controller.Configure(new[] { a, b, c, d }, applier);
            CameraLabStage stage = lab.AddComponent<CameraLabStage>();
            stage.Configure(controller, applier, cam, cams, MakeShaderReferences());

            EditorSceneManager.SaveScene(scene, CameraLabScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Built " + CameraLabScenePath + ". Camera profiles in " + CameraProfileFolder + " (delete an asset to regenerate). Press Play: F1 panel, F2-F8 presets, WASD + mouse, End capture, Home overlay.");
        }
    }
}
#endif
