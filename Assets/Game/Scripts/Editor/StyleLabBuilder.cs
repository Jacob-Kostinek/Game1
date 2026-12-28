#if UNITY_EDITOR
using System.IO;
using InfinityForge.StyleLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InfinityForge.EditorTools
{
    /// <summary>
    /// Editor menu that builds the Style Lab shell scene (Task V1.1):
    /// Tools > Infinity Forge > Style Lab > Build Style Lab shell (V1.1).
    /// Creates (only if missing) three VisualProfile assets in Assets/Game/Data/Visual, placeholder materials in
    /// Assets/Game/Materials/StyleLab, and the scene Assets/Game/Scenes/Dev/StyleLab.unity (NOT added to Build Settings).
    /// Existing profile assets are never overwritten (so your tweaks survive a rebuild); the scene and
    /// lab materials are rebuilt each time. Does not touch the Arena/Bootstrap scenes or any gameplay asset.
    /// </summary>
    public static class StyleLabBuilder
    {
        private const string ProfileFolder = "Assets/Game/Data/Visual";
        private const string MaterialFolder = "Assets/Game/Materials/StyleLab";
        private const string SceneFolder = "Assets/Game/Scenes/Dev";
        private const string ScenePath = SceneFolder + "/StyleLab.unity";

        [MenuItem("Tools/Infinity Forge/Style Lab/Build Style Lab shell (V1.1)")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder("Assets/Game", "Data");
            EnsureFolder("Assets/Game/Data", "Visual");
            EnsureFolder("Assets/Game", "Materials");
            EnsureFolder("Assets/Game/Materials", "StyleLab");
            EnsureFolder("Assets/Game", "Scenes");
            EnsureFolder("Assets/Game/Scenes", "Dev");

            VisualProfile a = EnsureProfile("A_FacetedClean", MakeFacetedClean);
            VisualProfile b = EnsureProfile("B_IndustrialMoody", MakeIndustrialMoody);
            VisualProfile c = EnsureProfile("C_ToonBold", MakeToonBold);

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
            controller.Configure(new[] { a, b, c }, applier);

            BuildPlaceholders();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StyleLab] Built " + ScenePath + ". Press Play; keys 0-3 switch style, Home = perf overlay, End = capture.");
        }

        // ---------------- placeholders ----------------

        private static void BuildPlaceholders()
        {
            Material outline = SaveMaterial(StyleMaterialFactory.CreateOutline("Outline", new Color(0.02f, 0.03f, 0.05f), 0.03f), "Outline");

            Shape(PrimitiveType.Cube, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(44f, 0.5f, 44f),
                Lit("Ground", new Color(0.38f, 0.52f, 0.34f), Color.black, 0f), null);

            Shape(PrimitiveType.Capsule, "Player (placeholder)", new Vector3(0f, 1f, 0f), Vector3.one,
                Lit("Player", new Color(0.72f, 0.78f, 0.9f), new Color(0.05f, 0.15f, 0.3f), 0.5f), outline);
            Shape(PrimitiveType.Sphere, "Player visor", new Vector3(0f, 1.45f, 0.32f), new Vector3(0.45f, 0.18f, 0.3f),
                Lit("Visor", new Color(0.1f, 0.2f, 0.3f), new Color(0.2f, 0.8f, 1f) * 2f, 0f), null);

            Material swarmer = Lit("Swarmer", new Color(0.85f, 0.25f, 0.2f), new Color(0.2f, 0.02f, 0.02f), 0.5f);
            for (int i = 0; i < 4; i++)
                Shape(PrimitiveType.Sphere, "Swarmer " + i, new Vector3(3f + i * 1.1f, 0.4f, 4f - i * 0.6f), Vector3.one * 0.8f, swarmer, outline);

            Shape(PrimitiveType.Capsule, "Brute", new Vector3(-6f, 1.7f, 4f), Vector3.one * 1.9f,
                Lit("Brute", new Color(0.5f, 0.15f, 0.18f), Color.black, 0.4f), outline);

            Shape(PrimitiveType.Cylinder, "Spitter", new Vector3(7f, 1f, 7f), new Vector3(0.9f, 1f, 0.9f),
                Lit("Spitter", new Color(0.35f, 0.7f, 0.25f), Color.black, 0.5f), outline);
            Shape(PrimitiveType.Sphere, "Spitter sac", new Vector3(7f, 2.2f, 7f), Vector3.one * 0.7f,
                Lit("SpitterSac", new Color(0.4f, 0.9f, 0.2f), new Color(0.5f, 1f, 0.1f) * 1.5f, 0f), null);

            Material pillar = Lit("Pillar", new Color(0.5f, 0.52f, 0.58f), Color.black, 0.25f);
            Material strip = Lit("EmissiveStrip", new Color(0.1f, 0.15f, 0.2f), new Color(0.2f, 0.8f, 1f) * 3f, 0f);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 14f, 3f, Mathf.Sin(angle) * 14f);
                Shape(PrimitiveType.Cube, "Pillar " + i, p, new Vector3(1.8f, 6f, 1.8f), pillar, null);
                Shape(PrimitiveType.Cube, "Pillar strip " + i, p + new Vector3(0f, 0.5f, 0f) - p.normalized * 0.95f, new Vector3(0.2f, 4f, 0.2f), strip, null);
            }
            Shape(PrimitiveType.Cube, "Floor strip", new Vector3(0f, 0.03f, -4f), new Vector3(10f, 0.06f, 0.3f), strip, null);

            // weapon rarity colours (WeaponGenerationConfig, enum Rarity order)
            Color[] rarity =
            {
                new Color(0.65f, 0.65f, 0.65f), new Color(0.3f, 0.8f, 0.3f), new Color(0.25f, 0.5f, 1f),
                new Color(0.65f, 0.3f, 0.9f), new Color(1f, 0.8f, 0.2f), new Color(0.9f, 0.15f, 0.15f), new Color(1f, 0.5f, 0.85f)
            };
            string[] names = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
            for (int i = 0; i < 7; i++)
            {
                Material m = Lit("Rarity" + names[i], rarity[i], i >= 2 ? rarity[i] * (0.4f + 0.2f * i) : Color.black, 0.5f);
                Shape(PrimitiveType.Sphere, "Rarity " + names[i], new Vector3(-4.5f + i * 1.5f, 0.45f, -7f), Vector3.one * 0.8f, m, i >= 2 ? outline : null);
            }
        }

        private static Material Lit(string name, Color baseColor, Color emission, float rim)
        {
            return SaveMaterial(StyleMaterialFactory.CreateLit(name, baseColor, emission, rim), name);
        }

        private static GameObject Shape(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material main, Material outline)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterials = outline != null ? new[] { main, outline } : new[] { main };
            return go;
        }

        private static Material SaveMaterial(Material m, string name)
        {
            if (m == null) return null;
            string path = MaterialFolder + "/" + name + ".mat";
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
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
            p.outlineWidth = 1f;
            p.outlineStrength = 0.15f;
            p.bloomIntensity = 0.9f;
            p.vignetteIntensity = 0.35f;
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
    }
}
#endif
