#if UNITY_EDITOR || DEBUG
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Orchestrates the V1.2 Style Lab: builds the content at runtime (nothing is saved into the scene), switches between
    /// Grassland and Facility, runs the deterministic mock-combat simulation at a fixed 60 Hz, drives three camera modes
    /// (gameplay C0, showcase, inspect) and shows the lab control panel (F1). Isolated from gameplay: no game scripts, assets
    /// or saves are touched.
    /// Keys: 5/6 environment, 7/8/9 camera (gameplay/showcase/inspect), [ ] inspect model, Q/E orbit, Z/X (or wheel) zoom,
    /// P pause, R reset, F1 panel. Style keys 0-4 live in StyleLabController.
    /// </summary>
    public class StyleLabStage : MonoBehaviour
    {
        public enum CameraMode { Gameplay, Showcase, Inspect }

        [SerializeField] private StyleLabController controller;
        [SerializeField] private ProfileApplier applier;
        [SerializeField] private Camera cam;
        [Tooltip("Keeps the lab shaders in development builds (Shader.Find needs them referenced). Filled by the builder.")]
        [SerializeField] private Material[] shaderReferences;

        private LabMaterials mats;
        private LabEffects fx;
        private LabEnvironments envs;
        private LabSimulation sim;

        private int envIndex;                 // 0 Grassland, 1 Facility
        private int presetIndex = 1;          // Normal
        private bool custom;
        private int enemies, projectiles, loot, numbers;
        private CameraMode camMode = CameraMode.Gameplay;
        private int inspectIndex;
        private float yaw = 30f, pitch = 20f, dist = 4f;
        private bool autoOrbit = true;
        private bool paused;
        private bool panelVisible = true;
        private bool lockLighting = true;
        private float accumulator;
        private Vector2 scroll;
        private GameObject contentRoot;

        public void Configure(StyleLabController c, ProfileApplier a, Camera camera, Material[] references)
        {
            controller = c; applier = a; cam = camera; shaderReferences = references;
        }

        private void Start()
        {
            mats = new LabMaterials();
            contentRoot = new GameObject("Lab Content (runtime)");
            fx = new LabEffects(mats, contentRoot.transform, applier.Intensity);
            envs = new LabEnvironments(mats, contentRoot.transform);
            sim = new LabSimulation(mats, contentRoot.transform, fx);

            applier.UseProfileLighting = !lockLighting;
            SetEnvironment(0);
            SetPreset(presetIndex);
            sim.Reset();
            SetCameraMode(CameraMode.Gameplay);
        }

        private void OnDestroy()
        {
            if (contentRoot != null) Destroy(contentRoot);
            if (mats != null) mats.DestroyAll();
        }

        // ------------------------------------------------------------------ state changes
        public void SetEnvironment(int index)
        {
            envIndex = index;
            envs.Grassland.gameObject.SetActive(index == 0);
            envs.Facility.gameObject.SetActive(index == 1);
            applier.SetBaseLook(index == 0 ? envs.GrassLook : envs.FacilityLook);
            UpdateLabels();
        }

        public void SetPreset(int index)
        {
            presetIndex = Mathf.Clamp(index, 0, LabSimulation.Presets.Length - 1);
            LabPreset p = LabSimulation.Presets[presetIndex];
            enemies = p.enemies; projectiles = p.projectiles; loot = p.loot; numbers = p.numbers;
            custom = false;
            sim.SetTargets(enemies, projectiles, loot, numbers);
            UpdateLabels();
        }

        private void ApplyCustom()
        {
            custom = true;
            sim.SetTargets(enemies, projectiles, loot, numbers);
            UpdateLabels();
        }

        public void SetCameraMode(CameraMode mode)
        {
            camMode = mode;
            sim.SetInspect(mode == CameraMode.Inspect ? inspectIndex : -1);
            UpdateLabels();
        }

        private void SelectInspect(int delta)
        {
            int n = sim.InspectCount;
            inspectIndex = (inspectIndex + delta + n) % n;
            sim.SetInspect(camMode == CameraMode.Inspect ? inspectIndex : -1);
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (controller == null || sim == null) return;
            string env = envIndex == 0 ? "Grassland" : "Facility";
            string load = custom ? "Custom" : LabSimulation.Presets[presetIndex].name;
            string camLabel = camMode == CameraMode.Gameplay ? "C0-current"
                : camMode == CameraMode.Showcase ? "Showcase-rarity"
                : "Inspect-" + sim.InspectName(inspectIndex) + (dist > 8f ? "-gameplaydist" : "-close");
            controller.SetLabels(env + "-" + load + (paused ? "-frozen" : ""), camLabel);
        }

        private void ResetScenario(bool settleAndFreeze)
        {
            accumulator = 0f;
            sim.Reset();
            if (settleAndFreeze)
            {
                sim.FastForward(3f);
                paused = true;
            }
            UpdateLabels();
        }

        // ------------------------------------------------------------------ frame
        private void Update()
        {
            HandleKeys();

            if (!paused)
            {
                accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
                while (accumulator >= LabSimulation.Dt)
                {
                    sim.Step();
                    accumulator -= LabSimulation.Dt;
                }
            }
        }

        private void HandleKeys()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit5Key.wasPressedThisFrame) SetEnvironment(0);
            if (k.digit6Key.wasPressedThisFrame) SetEnvironment(1);
            if (k.digit7Key.wasPressedThisFrame) SetCameraMode(CameraMode.Gameplay);
            if (k.digit8Key.wasPressedThisFrame) SetCameraMode(CameraMode.Showcase);
            if (k.digit9Key.wasPressedThisFrame) SetCameraMode(CameraMode.Inspect);
            if (k.pKey.wasPressedThisFrame) { paused = !paused; UpdateLabels(); }
            if (k.rKey.wasPressedThisFrame) ResetScenario(false);
            if (k.f1Key.wasPressedThisFrame) panelVisible = !panelVisible;
            if (k.leftBracketKey.wasPressedThisFrame) SelectInspect(-1);
            if (k.rightBracketKey.wasPressedThisFrame) SelectInspect(1);

            if (camMode == CameraMode.Inspect)
            {
                float dt = Time.unscaledDeltaTime;
                if (k.qKey.isPressed) yaw -= 90f * dt;
                if (k.eKey.isPressed) yaw += 90f * dt;
                if (k.zKey.isPressed) dist = Mathf.Max(1.2f, dist - 6f * dt);
                if (k.xKey.isPressed) dist = Mathf.Min(24f, dist + 6f * dt);
                Mouse m = Mouse.current;
                if (m != null)
                {
                    float wheel = m.scroll.ReadValue().y;
                    if (Mathf.Abs(wheel) > 0.01f) dist = Mathf.Clamp(dist - Mathf.Sign(wheel) * 0.6f, 1.2f, 24f);
                    if (m.rightButton.isPressed)
                    {
                        Vector2 d = m.delta.ReadValue();
                        yaw += d.x * 0.25f;
                        pitch = Mathf.Clamp(pitch - d.y * 0.25f, -10f, 85f);
                    }
                }
                if (autoOrbit) yaw += 18f * dt;
            }

            if (sim.Manual)
            {
                Vector2 mv = Vector2.zero;
                if (k.wKey.isPressed) mv.y += 1f;
                if (k.sKey.isPressed) mv.y -= 1f;
                if (k.aKey.isPressed) mv.x -= 1f;
                if (k.dKey.isPressed) mv.x += 1f;
                sim.SetManualInput(mv);
            }
        }

        private void LateUpdate()
        {
            if (cam == null || sim == null) return;
            cam.fieldOfView = 60f;
            switch (camMode)
            {
                case CameraMode.Gameplay:
                    // exactly the current gameplay camera (FollowCamera offset 0,14,-9; pitch ~57.3 deg)
                    cam.transform.position = sim.PlayerPosition + new Vector3(0f, 14f, -9f);
                    cam.transform.rotation = Quaternion.Euler(57.3f, 0f, 0f);
                    break;
                case CameraMode.Showcase:
                {
                    Vector3 pos = new Vector3(0f, 10f, -39f);
                    Vector3 look = LabSimulation.ShowcaseCenter + new Vector3(0f, 1.2f, 0f);
                    cam.transform.position = pos;
                    cam.transform.rotation = Quaternion.LookRotation(look - pos);
                    break;
                }
                default:
                {
                    Vector3 target = sim.InspectLookPoint(inspectIndex);
                    Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
                    cam.transform.position = target + rot * new Vector3(0f, 0f, -dist);
                    cam.transform.rotation = rot;
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ info for baseline reports
        public string DescribeLoad()
        {
            if (sim == null) return "- (lab not running)\n";
            StringBuilder sb = new StringBuilder();
            sb.Append("- Environment: ").Append(envIndex == 0 ? "Grassland" : "Facility").Append('\n');
            sb.Append("- Load: ").Append(custom ? "Custom" : LabSimulation.Presets[presetIndex].name)
              .Append(" (targets: enemies ").Append(sim.EnemyTarget).Append(", projectiles ").Append(sim.ProjectileTarget)
              .Append(", loot ").Append(sim.LootTarget).Append(", damage numbers ").Append(sim.NumberTarget).Append(")\n");
            sb.Append("- Actual now: enemies alive ").Append(sim.AliveEnemies).Append(", projectiles ").Append(fx.ProjectileCount)
              .Append(", loot ").Append(sim.LootCount).Append(", damage numbers ").Append(fx.NumberCount)
              .Append(", dropped spawns (pool caps) ").Append(fx.tracer.Dropped + fx.spark.Dropped + fx.spit.Dropped).Append('\n');
            sb.Append("- Weapon: ").Append(LabSimulation.WeaponNames[sim.WeaponIndex]).Append(", camera: ").Append(camMode).Append('\n');
            sb.Append("- Same lighting for all styles: ").Append(lockLighting).Append(", point/spot lights: ").Append(applier.ExtraLightsEnabled)
              .Append(", particle density: ").Append(applier.Intensity.ParticleDensity.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("- Simulation paused: ").Append(paused).Append(", sim time ").Append(sim.SimTime.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(" s\n");
            sb.Append("- Note: damage numbers are drawn with IMGUI here, which overstates their cost versus a final implementation.\n");
            return sb.ToString();
        }

        // ------------------------------------------------------------------ GUI
        private void OnGUI()
        {
            if (fx == null) return;
            fx.DrawNumbers(cam);
            if (!panelVisible)
            {
                GUI.Label(new Rect(Screen.width - 200, 10, 190, 22), "F1: lab panel");
                return;
            }

            Rect r = new Rect(Screen.width - 316, 8, 308, Screen.height - 16);
            GUI.Box(r, "Style Lab V1.2");
            GUILayout.BeginArea(new Rect(r.x + 8, r.y + 24, r.width - 16, r.height - 30));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("Style (keys 0-4)");
            GUILayout.BeginHorizontal();
            string[] styleNames = { "Plain", "A Clean", "B Moody", "C Toon", "D Natural" };
            for (int i = 0; i < 5; i++)
                if (GUILayout.Button(styleNames[i])) controller.SetStyle(i);
            GUILayout.EndHorizontal();
            bool newLock = GUILayout.Toggle(lockLighting, "Same lighting for all styles");
            if (newLock != lockLighting) { lockLighting = newLock; applier.UseProfileLighting = !lockLighting; }
            applier.ExtraLightsEnabled = GUILayout.Toggle(applier.ExtraLightsEnabled, "Point/spot lights on");

            GUILayout.Space(6);
            GUILayout.Label("Environment (keys 5/6)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grassland")) SetEnvironment(0);
            if (GUILayout.Button("Facility")) SetEnvironment(1);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("Load: " + (custom ? "Custom" : LabSimulation.Presets[presetIndex].name));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < LabSimulation.Presets.Length; i++)
                if (GUILayout.Button(LabSimulation.Presets[i].name)) SetPreset(i);
            GUILayout.EndHorizontal();
            bool changed = false;
            changed |= IntSlider("Enemies", ref enemies, 300);
            changed |= IntSlider("Projectiles", ref projectiles, 700);
            changed |= IntSlider("Loot", ref loot, 250);
            changed |= IntSlider("Damage numbers", ref numbers, 400);
            if (changed) ApplyCustom();
            GUILayout.Label("Alive: " + sim.AliveEnemies + "  Proj: " + fx.ProjectileCount + "  Loot: " + sim.LootCount + "  Nums: " + fx.NumberCount
                + "  Dropped: " + (fx.tracer.Dropped + fx.spark.Dropped + fx.spit.Dropped));

            GUILayout.Space(6);
            GUILayout.Label("Effect intensity (VisualIntensity)");
            VisualIntensity vi = applier.Intensity;
            vi.ParticleDensity = Slider("Particles", vi.ParticleDensity);
            float outline = Slider("Outline", vi.OutlineStrength);
            float bloomK = Slider("Bloom", vi.BloomIntensity);
            vi.DamageNumberVisibility = Slider("Number alpha", vi.DamageNumberVisibility);
            if (!Mathf.Approximately(outline, vi.OutlineStrength) || !Mathf.Approximately(bloomK, vi.BloomIntensity))
            {
                vi.OutlineStrength = outline;
                vi.BloomIntensity = bloomK;
                applier.ReapplyIntensity();
            }

            GUILayout.Space(6);
            GUILayout.Label("Weapon");
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3; i++)
                if (GUILayout.Button(LabSimulation.WeaponNames[i])) sim.SetWeapon(i);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label("Camera (keys 7/8/9)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Gameplay C0")) SetCameraMode(CameraMode.Gameplay);
            if (GUILayout.Button("Rarity row")) SetCameraMode(CameraMode.Showcase);
            if (GUILayout.Button("Inspect")) SetCameraMode(CameraMode.Inspect);
            GUILayout.EndHorizontal();
            if (camMode == CameraMode.Inspect)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<")) SelectInspect(-1);
                GUILayout.Label(sim.InspectName(inspectIndex), GUILayout.Width(110));
                if (GUILayout.Button(">")) SelectInspect(1);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Close")) { pitch = 20f; dist = sim.InspectName(inspectIndex).Contains("Brute") ? 7f : 4f; UpdateLabels(); }
                if (GUILayout.Button("Gameplay distance")) { pitch = 57.3f; dist = 16.6f; UpdateLabels(); }
                GUILayout.EndHorizontal();
                autoOrbit = GUILayout.Toggle(autoOrbit, "Auto orbit (Q/E, right-drag, wheel/Z/X)");
            }

            GUILayout.Space(6);
            GUILayout.Label("Simulation (P pause, R reset)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(paused ? "Resume" : "Pause")) { paused = !paused; UpdateLabels(); }
            if (GUILayout.Button("Reset")) ResetScenario(false);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Reset + settle 3 s + freeze (for fair captures)")) ResetScenario(true);
            sim.Manual = GUILayout.Toggle(sim.Manual, "Manual player (WASD; breaks determinism)");

            GUILayout.Space(6);
            GUILayout.Label("Home overlay  Shift+Home baseline  End capture  F1 panel");

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static float Slider(string label, float value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(90));
            value = GUILayout.HorizontalSlider(value, 0f, 1f);
            GUILayout.EndHorizontal();
            return value;
        }

        private static bool IntSlider(string label, ref int value, int max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(110));
            int v = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0, max));
            GUILayout.Label(v.ToString(), GUILayout.Width(36));
            GUILayout.EndHorizontal();
            bool changed = v != value;
            value = v;
            return changed;
        }
    }
}
#endif
