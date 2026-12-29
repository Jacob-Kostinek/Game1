#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using InfinityForge.Visual;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Camera Lab (Task V1.4). Isolated dev scene: reuses the Style Lab environments, models, effects and stress presets, adds manual
    /// WASD + mouse play, seven camera presets with live-tunable values, aim-accuracy measurement, visibility aids and reports.
    /// Never touches the production camera, aiming, combat, economy, saves or UI.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class CameraLabStage : MonoBehaviour
    {
        [SerializeField] private StyleLabController controller;
        [SerializeField] private ProfileApplier applier;
        [SerializeField] private Camera cam;
        [SerializeField] private CameraProfile[] profiles;
        [SerializeField] private Material[] shaderReferences;

        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        // content
        private LabMaterials mats;
        private LabEffects fx;
        private LabEnvironments envs;
        private LabSimulation sim;
        private GameObject contentRoot;
        private Camera refCam, barsCam;
        private UniversalAdditionalCameraData mainData, refData;
        private Transform aimMarker, groundRing;
        private readonly List<Transform> occluders = new List<Transform>();
        private readonly List<Vector3> occluderBase = new List<Vector3>();
        private readonly List<Vector3> occluderScale = new List<Vector3>();
        private readonly List<float> occluderFade = new List<float>();
        private readonly List<float> occluderRadius = new List<float>();

        // camera state
        private readonly CameraLabRig rig = new CameraLabRig();
        private readonly CameraLabRig rigRef = new CameraLabRig();
        private int presetIndex;
        private bool splitView;
        private int aspectIndex;            // 0 native, 1 16:9, 2 16:10, 3 21:9
        private bool cameraRelativeMove = true;
        private bool shakeInAim;
        private float shakePower = 1f;

        // aim state
        private AimPlaneMode aimMode = AimPlaneMode.Chest;
        private bool flatBullets;
        private bool assistOn;
        private float assistPx = 60f;
        private int layoutMode;   // 0 off, 1 rings, 2 lines, 3 group, 4 cover
        private static readonly string[] LayoutNames = { "moving enemies", "static rings", "two lines", "dense group", "cover" };
        private static readonly int[] LayoutEnemies = { 0, 32, 14, 40, 12 };
        private readonly List<LabObstacle> coverObstacles = new List<LabObstacle>();
        private readonly List<LabObstacle> propObstacles = new List<LabObstacle>();
        private GameObject coverRoot;
        private readonly CameraLabGuidedTest guided = new CameraLabGuidedTest();
        private bool guidedStarted;
        private int guidedPrevLayout, guidedPrevLoad;
        private Material ringMat;
        private float ringOpacity = RingDefaultOpacity, ringSize = RingDefaultSize;
        private Color ringColor = RingDefaultColor;
        private const float RingDefaultOpacity = 0.5f, RingDefaultSize = 2.4f;
        private static readonly Color RingDefaultColor = new Color(0.3f, 0.85f, 1f);
        private Ray rayBase, rayShaken;
        private readonly AimRecorder recorder = new AimRecorder();
        private string lastShot = "-";
        private bool moving;
        private int lastShotCount;

        // scenario
        private int envIndex;
        private int loadIndex = 1;
        private bool paused;
        private float accumulator;
        private bool panelVisible = true;
        private Vector2 scroll;
        private int weaponIndex = 1;
        private float fireMult = 1f;

        // visibility aids
        private bool showRing = true, showOffscreen = true, showOccluders, fadeProps;
        private readonly int[] indCount = new int[16];
        private readonly float[] indNearest = new float[16];
        private readonly int[] indHeavy = new int[16];
        private int enemiesInView, enemiesSmall, enemiesOffscreen, blockers;
        private long statFrames; private double statOnSum, statSmallSum; private int statOnMin = int.MaxValue, statOnMax;
        private readonly float[,] projPx = new float[3, 3];
        private readonly float[] groundWidth = new float[3];
        private int measureCounter;

        private string status = ""; private float statusUntil;

        public void Configure(StyleLabController c, ProfileApplier a, Camera camera, CameraProfile[] p, Material[] references)
        {
            controller = c; applier = a; cam = camera; profiles = p; shaderReferences = references;
        }

        // ------------------------------------------------------------------ setup
        private void Start()
        {
            mats = new LabMaterials();
            contentRoot = new GameObject("Camera Lab Content (runtime)");
            fx = new LabEffects(mats, contentRoot.transform, applier.Intensity);
            envs = new LabEnvironments(mats, contentRoot.transform);
            sim = new LabSimulation(mats, contentRoot.transform, fx);
            sim.Manual = true;
            sim.ManualAim = true;
            sim.SetWeapon(weaponIndex);
            sim.ShotResolved = OnShot;

            applier.UseProfileLighting = false;
            SetEnvironment(0);
            SetLoad(loadIndex);
            sim.Reset();

            CreateCameras();
            CreateAidObjects();
            CreateCover();
            ApplyPreset(0, true);
            LayoutCameras();
            Vector2 centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            rayBase = cam.ScreenPointToRay(centre);
            rayShaken = rayBase;
        }

        private void OnDestroy()
        {
            if (sim != null) sim.ShotResolved = null;
            if (contentRoot != null) Destroy(contentRoot);
            if (mats != null) mats.DestroyAll();
        }

        private void CreateCameras()
        {
            GameObject refGo = new GameObject("Reference Camera (C0)");
            refCam = refGo.AddComponent<Camera>();
            refGo.AddComponent<UniversalAdditionalCameraData>();
            refCam.CopyFrom(cam);
            refCam.tag = "Untagged";
            refCam.depth = cam.depth;
            refCam.enabled = false;
            mainData = cam.GetComponent<UniversalAdditionalCameraData>();
            refData = refGo.GetComponent<UniversalAdditionalCameraData>();
            rigRef.s = CameraPresets.Make(0);

            GameObject barsGo = new GameObject("Letterbox Bars");
            barsCam = barsGo.AddComponent<Camera>();
            barsGo.AddComponent<UniversalAdditionalCameraData>();
            barsCam.clearFlags = CameraClearFlags.SolidColor;
            barsCam.backgroundColor = Color.black;
            barsCam.cullingMask = 0;
            barsCam.depth = cam.depth - 100f;
        }

        private void CreateAidObjects()
        {
            CreateRing();
            Material markMat = mats.Lit(new Color(0.2f, 0.5f, 0.2f), new Color(0.3f, 1f, 0.4f) * 2f, 0f);
            aimMarker = LabBuild.Part(contentRoot.transform, LabMeshes.Sphere, "Aim Marker", Vector3.zero, Vector3.one * 0.22f, Vector3.zero, markMat, null, false);

            // test occluders: tall props on a ring (the camera looks from -z, so some will stand between camera and player)
            Material stone = mats.Lit(new Color(0.45f, 0.47f, 0.5f), 0.1f);
            Material leaf = mats.Lit(new Color(0.2f, 0.5f, 0.25f), 0.1f);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                float r = 7f + (i % 3) * 2f;
                bool tree = i % 2 == 0;
                Vector3 pos = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r - 2f);
                float h = tree ? 6f : 5f;
                Transform t = tree
                    ? LabBuild.Part(contentRoot.transform, LabMeshes.Cone, "Occluder Tree", pos + Vector3.up * h * 0.5f, new Vector3(2.4f, h, 2.4f), leaf)
                    : LabBuild.Part(contentRoot.transform, LabMeshes.Cylinder, "Occluder Pillar", pos + Vector3.up * h * 0.5f, new Vector3(1.4f, h * 0.5f, 1.4f), stone);
                LabObstacle ob = LabObstacle.Cylinder(tree ? "Tree" : "Pillar", pos, 0.7f, h);
                ob.active = false; propObstacles.Add(ob); sim.Obstacles.Add(ob);
                occluders.Add(t); occluderBase.Add(t.position); occluderScale.Add(t.localScale);
                occluderFade.Add(1f); occluderRadius.Add(tree ? 1.2f : 0.7f);
                t.gameObject.SetActive(false);
            }
        }

        // Thin flat annulus with a transparent unlit material, so opacity works without an alpha version of the Stylized shader.
        private void CreateRing()
        {
            const int segs = 56;
            Vector3[] v = new Vector3[segs * 2];
            int[] t = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * 0.5f;        // outer
                v[i * 2 + 1] = d * 0.45f;   // inner
            }
            for (int i = 0; i < segs; i++)
            {
                int o0 = i * 2, i0 = i * 2 + 1, o1 = ((i + 1) % segs) * 2, i1 = ((i + 1) % segs) * 2 + 1;
                int k = i * 6;
                t[k] = o0; t[k + 1] = i0; t[k + 2] = o1;
                t[k + 3] = i0; t[k + 4] = i1; t[k + 5] = o1;
            }
            Mesh m = new Mesh { name = "LabRing" };
            m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            Shader sh = Shader.Find("Sprites/Default");
            ringMat = sh != null ? new Material(sh) : mats.Lit(new Color(0.2f, 0.4f, 0.5f), new Color(0.3f, 0.85f, 1f) * 1.6f, 0f);
            if (sh == null) Debug.LogWarning("[CameraLab] Sprites/Default not found: ground ring opacity is unavailable (fallback emissive ring).");
            GameObject go = new GameObject("Player Ring");
            go.transform.SetParent(contentRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            groundRing = go.transform;
            ApplyRing();
        }

        private void ApplyRing()
        {
            if (ringMat == null || groundRing == null) return;
            ringMat.color = new Color(ringColor.r, ringColor.g, ringColor.b, ringOpacity);
            groundRing.localScale = new Vector3(ringSize, 1f, ringSize);
        }

        private void ResetRing()
        {
            showRing = true; ringOpacity = RingDefaultOpacity; ringSize = RingDefaultSize; ringColor = RingDefaultColor;
            ApplyRing();
        }

        private void CreateCover()
        {
            coverRoot = new GameObject("Cover Test Obstacles");
            coverRoot.transform.SetParent(contentRoot.transform, false);
            Material wall = mats.Lit(new Color(0.5f, 0.52f, 0.56f), 0.2f);
            foreach (LabObstacle o in LabCoverLayout.Build())
            {
                o.active = false;
                Transform t = o.box
                    ? LabBuild.Part(coverRoot.transform, LabMeshes.Cube, o.name, o.pos + Vector3.up * o.height * 0.5f, new Vector3(o.half.x * 2f, o.height, o.half.y * 2f), wall)
                    : LabBuild.Part(coverRoot.transform, LabMeshes.Cylinder, o.name, o.pos + Vector3.up * o.height * 0.5f, new Vector3(o.radius * 2f, o.height * 0.5f, o.radius * 2f), wall);
                coverObstacles.Add(o);
                sim.Obstacles.Add(o);
            }
            coverRoot.SetActive(false);
        }

        private void SetLayoutMode(int mode)
        {
            layoutMode = Mathf.Clamp(mode, 0, 4);
            if (layoutMode == 0) { SetLoad(loadIndex); }
            else sim.SetTargets(LayoutEnemies[layoutMode], 0, 0, 40);
            sim.SetLayout(layoutMode);
            coverRoot.SetActive(layoutMode == 4);
            foreach (LabObstacle o in coverObstacles) o.active = layoutMode == 4;
            rig.Reset();
            UpdateLabels();
        }

        // ------------------------------------------------------------------ guided collider-aim test
        private void StartGuided()
        {
            guidedPrevLayout = layoutMode; guidedPrevLoad = loadIndex;
            guided.Start();
            guidedStarted = true;
            ApplyGuidedStep();
        }

        private void StopGuided(bool writeReport)
        {
            if (!guidedStarted) return;
            guided.Stop();
            guidedStarted = false;
            if (writeReport) WriteGuidedReport();
            loadIndex = guidedPrevLoad;
            SetLayoutMode(guidedPrevLayout);
        }

        private void ApplyGuidedStep()
        {
            GuidedStep st = guided.Current;
            ApplyPreset(1, true);                       // C1 Tactical, every optional feature off, zoom 1.0
            aimMode = AimPlaneMode.Collider; flatBullets = false; assistOn = false; shakeInAim = false;
            weaponIndex = 1; sim.SetWeapon(weaponIndex); fireMult = 1f; sim.FireRateMultiplier = 1f;
            showOccluders = false;
            if (envIndex != st.environment) SetEnvironment(st.environment);
            layoutMode = st.layout;
            sim.SetTargets(st.enemies, 0, 0, 40);
            sim.SetLayout(st.layout);
            coverRoot.SetActive(st.layout == 4);
            foreach (LabObstacle o in coverObstacles) o.active = st.layout == 4;
            ResetScenario();
            UpdateLabels();
        }

        private void WriteGuidedReport()
        {
            Directory.CreateDirectory(BaselineFolder);
            string name = "camera_guided_C1_" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string header = "Generated " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ". Weapon " + LabSimulation.WeaponNames[weaponIndex] + ", screen " + Screen.width + "x" + Screen.height + ".\n";
            File.WriteAllText(Path.Combine(BaselineFolder, name + ".md"), guided.BuildMarkdown(header));
            File.WriteAllText(Path.Combine(BaselineFolder, name + ".csv"), guided.BuildCsv());
            Say("Wrote StyleLab/Baselines/" + name + ".md/.csv");
        }

        // ------------------------------------------------------------------ state changes
        private CameraSettings SettingsFor(int i)
        {
            if (profiles != null && i < profiles.Length && profiles[i] != null) return profiles[i].settings.Clone();
            return CameraPresets.Make(i);
        }

        private void ApplyPreset(int i, bool fullReset)
        {
            presetIndex = Mathf.Clamp(i, 0, CameraPresets.Names.Length - 1);
            CameraSettings old = rig.s;
            CameraSettings n = SettingsFor(presetIndex);
            if (!fullReset)
            {
                n.dampingOn = old.dampingOn; n.lookAheadOn = old.lookAheadOn; n.dynamicZoomOn = old.dynamicZoomOn;
                n.shakeOn = old.shakeOn; n.yawOn = old.yawOn;
            }
            else { n.dampingOn = n.lookAheadOn = n.dynamicZoomOn = n.shakeOn = n.yawOn = false; n.zoom = 1f; n.yaw = 0f; }
            rig.s = n;
            rig.Reset();
            UpdateLabels();
        }

        private void SetEnvironment(int index)
        {
            envIndex = index;
            envs.Grassland.gameObject.SetActive(index == 0);
            envs.Facility.gameObject.SetActive(index == 1);
            applier.SetBaseLook(index == 0 ? envs.GrassLook : envs.FacilityLook);
            UpdateLabels();
        }

        private void SetLoad(int index)
        {
            loadIndex = Mathf.Clamp(index, 0, LabSimulation.Presets.Length - 1);
            LabPreset p = LabSimulation.Presets[loadIndex];
            sim.SetTargets(p.enemies, p.projectiles, p.loot, p.numbers);
            UpdateLabels();
        }

        private void UpdateLabels()
        {
            if (controller == null) return;
            controller.SetLabels((envIndex == 0 ? "Grassland" : "Facility") + "-" + LabSimulation.Presets[loadIndex].name + (layoutMode != 0 ? "-" + LayoutNames[layoutMode].Replace(" ", "") : ""),
                CameraPresets.Names[presetIndex].Replace(' ', '-') + (splitView ? "-split" : ""));
        }

        private void ResetScenario()
        {
            accumulator = 0f;
            sim.Reset();
            rig.Reset();
            rigRef.Reset();
        }

        private void LayoutCameras()
        {
            float screenAspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float target = aspectIndex == 1 ? 16f / 9f : aspectIndex == 2 ? 16f / 10f : aspectIndex == 3 ? 21f / 9f : screenAspect;
            Rect region = new Rect(0f, 0f, 1f, 1f);
            if (target > screenAspect + 0.001f) { float h = screenAspect / target; region = new Rect(0f, (1f - h) * 0.5f, 1f, h); }
            else if (target < screenAspect - 0.001f) { float w = target / screenAspect; region = new Rect((1f - w) * 0.5f, 0f, w, 1f); }
            if (splitView)
            {
                refCam.enabled = true;
                refCam.rect = new Rect(region.x, region.y, region.width * 0.5f, region.height);
                cam.rect = new Rect(region.x + region.width * 0.5f, region.y, region.width * 0.5f, region.height);
            }
            else { refCam.enabled = false; cam.rect = region; }
        }

        // ------------------------------------------------------------------ frame
        private void Update()
        {
            Keyboard k = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (k == null || mouse == null) return;
            HandleKeys(k);

            Vector2 mp = mouse.position.ReadValue();
            bool overPanel = panelVisible && mp.x > Screen.width - 340f;

            // movement (optionally camera-relative so yaw tests stay playable)
            Vector2 mv = Vector2.zero;
            if (k.wKey.isPressed) mv.y += 1f;
            if (k.sKey.isPressed) mv.y -= 1f;
            if (k.aKey.isPressed) mv.x -= 1f;
            if (k.dKey.isPressed) mv.x += 1f;
            moving = mv.sqrMagnitude > 0.01f;
            if (cameraRelativeMove && rig.s.yawOn && moving)
            {
                Vector3 w = Quaternion.Euler(0f, rig.s.yaw, 0f) * new Vector3(mv.x, 0f, mv.y);
                mv = new Vector2(w.x, w.z);
            }
            sim.SetManualInput(mv);

            // wheel zoom (distance multiplier) and yaw test
            if (!overPanel)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) rig.s.zoom = Mathf.Clamp(rig.s.zoom - Mathf.Sign(wheel) * 0.05f, rig.s.zoomMin, rig.s.zoomMax);
            }
            if (rig.s.yawOn)
            {
                if (k.qKey.isPressed) rig.s.yaw -= 90f * Time.deltaTime;
                if (k.eKey.isPressed) rig.s.yaw += 90f * Time.deltaTime;
                rig.s.yaw = Mathf.Repeat(rig.s.yaw + 180f, 360f) - 180f;
            }

            // aim
            Ray ray = shakeInAim ? rayShaken : rayBase;
            int assisted;
            float assistScaled = assistPx * Screen.height / 1080f;
            Vector3 aimPt = CameraLabAim.Solve(ray, cam, mp, sim, aimMode, assistOn, assistScaled, out assisted);
            Vector3 hit;
            int intended = CameraLabAim.PickEnemy(ray, sim, out hit);
            sim.AimPoint = aimPt;
            sim.IntendedEnemy = intended;
            sim.HighlightEnemy = assisted >= 0 ? assisted : intended;
            sim.FireHeld = mouse.leftButton.isPressed && !overPanel;
            aimMarker.position = aimPt;

            if (!paused)
            {
                accumulator = Mathf.Min(accumulator + Time.deltaTime, 0.1f);
                while (accumulator >= LabSimulation.Dt) { sim.Step(); accumulator -= LabSimulation.Dt; }
            }

            // shake from firing (capped inside the rig so extreme fire rates cannot become violent)
            int shots = sim.ShotsFired;
            if (shots > lastShotCount)
            {
                float per = weaponIndex == 0 ? 0.12f : weaponIndex == 1 ? 0.035f : 0.06f;
                rig.AddTrauma(per * Mathf.Min(shots - lastShotCount, 6) * shakePower);
            }
            lastShotCount = shots;

            // player ring + occluders
            groundRing.gameObject.SetActive(showRing);
            groundRing.position = sim.PlayerPosition + Vector3.up * 0.04f;
            ApplyRing();
            for (int i = 0; i < propObstacles.Count; i++) propObstacles[i].active = showOccluders;
            UpdateOccluders();
        }

        private void LateUpdate()
        {
            if (cam == null || sim == null) return;
            if (Screen.width != lastW || Screen.height != lastH) { lastW = Screen.width; lastH = Screen.height; LayoutCameras(); }
            Mouse mouse = Mouse.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float dt = Time.deltaTime;

            Vector3 aimOffset = sim.AimPoint - sim.PlayerPosition;
            aimOffset.y = 0f;
            rig.Update(cam, sim.PlayerPosition, aimOffset, enemiesInView, dt);
            rayBase = cam.ScreenPointToRay(mp);
            rig.ApplyShake(cam, dt);
            rayShaken = cam.ScreenPointToRay(mp);
            if (splitView)
            {
                rigRef.Update(refCam, sim.PlayerPosition, Vector3.zero, 0, dt);
                if (mainData != null && refData != null) refData.renderPostProcessing = mainData.renderPostProcessing;
            }

            UpdateVisibility();
        }

        private int lastW, lastH;

        private void HandleKeys(Keyboard k)
        {
            if (k.f1Key.wasPressedThisFrame) panelVisible = !panelVisible;
            if (k.f2Key.wasPressedThisFrame) ApplyPreset(0, false);
            if (k.f3Key.wasPressedThisFrame) ApplyPreset(1, false);
            if (k.f4Key.wasPressedThisFrame) ApplyPreset(2, false);
            if (k.f5Key.wasPressedThisFrame) ApplyPreset(3, false);
            if (k.f6Key.wasPressedThisFrame) ApplyPreset(4, false);
            if (k.f7Key.wasPressedThisFrame) ApplyPreset(5, false);
            if (k.f8Key.wasPressedThisFrame) ApplyPreset(6, false);
            if (k.f9Key.wasPressedThisFrame) { splitView = !splitView; LayoutCameras(); UpdateLabels(); }
            if (k.f10Key.wasPressedThisFrame) { aspectIndex = (aspectIndex + 1) % 4; LayoutCameras(); }
            if (k.f11Key.wasPressedThisFrame) WriteAimReport();
            if (k.f12Key.wasPressedThisFrame) WriteCameraReport();
            if (k.tabKey.wasPressedThisFrame) SetEnvironment(1 - envIndex);
            if (k.leftBracketKey.wasPressedThisFrame) SetLoad(loadIndex - 1);
            if (k.rightBracketKey.wasPressedThisFrame) SetLoad(loadIndex + 1);
            if (k.rKey.wasPressedThisFrame) ResetScenario();
            if (k.pKey.wasPressedThisFrame) paused = !paused;
            if (k.cKey.wasPressedThisFrame) { ApplyPreset(presetIndex, true); }
            if (k.lKey.wasPressedThisFrame) rig.s.lookAheadOn = !rig.s.lookAheadOn;
            if (k.kKey.wasPressedThisFrame) rig.s.dampingOn = !rig.s.dampingOn;
            if (k.jKey.wasPressedThisFrame) rig.s.dynamicZoomOn = !rig.s.dynamicZoomOn;
            if (k.hKey.wasPressedThisFrame) rig.s.shakeOn = !rig.s.shakeOn;
            if (k.yKey.wasPressedThisFrame) rig.s.yawOn = !rig.s.yawOn;
            if (k.gKey.wasPressedThisFrame) aimMode = (AimPlaneMode)(((int)aimMode + 1) % 4);
            if (k.bKey.wasPressedThisFrame) flatBullets = !flatBullets;
            if (k.vKey.wasPressedThisFrame) assistOn = !assistOn;
            if (k.tKey.wasPressedThisFrame && !guidedStarted) SetLayoutMode((layoutMode + 1) % 5);
            if (k.mKey.wasPressedThisFrame) { if (guidedStarted) StopGuided(true); else StartGuided(); }
            if (guidedStarted && k.enterKey.wasPressedThisFrame) { if (guided.Next()) ApplyGuidedStep(); else StopGuided(true); }
            if (guidedStarted && k.backspaceKey.wasPressedThisFrame) { guided.RestartStep(); ApplyGuidedStep(); }
            if (k.zKey.wasPressedThisFrame) { weaponIndex = (weaponIndex + 1) % 3; sim.SetWeapon(weaponIndex); }
            if (k.xKey.wasPressedThisFrame) CycleFireMult();
            if (k.iKey.wasPressedThisFrame) shakePower = shakePower < 2f ? 3f : shakePower < 5f ? 10f : 1f;
            if (k.nKey.wasPressedThisFrame) showRing = !showRing;
            if (k.oKey.wasPressedThisFrame) showOffscreen = !showOffscreen;
            if (k.uKey.wasPressedThisFrame) showOccluders = !showOccluders;
            if (k.fKey.wasPressedThisFrame) fadeProps = !fadeProps;
        }

        private void CycleFireMult()
        {
            fireMult = fireMult < 2f ? 3f : fireMult < 5f ? 10f : 1f;
            sim.FireRateMultiplier = fireMult;
        }

        // ------------------------------------------------------------------ occluders (lab fade = height cut-down; real fade needs an alpha/dither shader later)
        private void UpdateOccluders()
        {
            blockers = 0;
            Vector3 c = cam.transform.position;
            Vector3 p = sim.PlayerPosition + Vector3.up * 1f;
            for (int i = 0; i < occluders.Count; i++)
            {
                Transform t = occluders[i];
                if (t.gameObject.activeSelf != showOccluders) t.gameObject.SetActive(showOccluders);
                if (!showOccluders) continue;
                // horizontal distance of the prop axis from the camera->player segment, only where the segment is below the prop top
                Vector3 axis = new Vector3(occluderBase[i].x, 0f, occluderBase[i].z);
                Vector2 a2 = new Vector2(c.x, c.z), b2 = new Vector2(p.x, p.z), q2 = new Vector2(axis.x, axis.z);
                Vector2 ab = b2 - a2;
                float len2 = ab.sqrMagnitude;
                float tt = len2 > 0.0001f ? Mathf.Clamp01(Vector2.Dot(q2 - a2, ab) / len2) : 0f;
                float dist = (a2 + ab * tt - q2).magnitude;
                float yAt = Mathf.Lerp(c.y, p.y, tt);
                float height = occluderScale[i].y * (t.name.Contains("Pillar") ? 2f : 1f);
                bool blocked = dist < occluderRadius[i] + 0.9f && yAt < height && tt > 0.05f && tt < 0.98f;
                if (blocked) blockers++;
                float target = (fadeProps && blocked) ? 0.2f : 1f;
                occluderFade[i] = Mathf.MoveTowards(occluderFade[i], target, Time.deltaTime * 4f);
                float f = occluderFade[i];
                Vector3 s = occluderScale[i];
                t.localScale = new Vector3(s.x, s.y * f, s.z);
                t.position = new Vector3(occluderBase[i].x, occluderBase[i].y * f, occluderBase[i].z);
            }
        }

        // ------------------------------------------------------------------ visibility measurements
        private void UpdateVisibility()
        {
            for (int s = 0; s < 16; s++) { indCount[s] = 0; indNearest[s] = 9999f; indHeavy[s] = 0; }
            int on = 0, small = 0, off = 0;
            Rect pr = cam.pixelRect;
            float smallPx = 24f * Screen.height / 1080f;
            for (int i = 0; i < sim.EnemySlots; i++)
            {
                Vector3 pos; LabKind kind;
                if (!sim.TryGetEnemy(i, out pos, out kind)) continue;
                Vector3 v = cam.WorldToViewportPoint(pos + Vector3.up * (LabSimulation.EnemyHeight(kind) * 0.5f));
                bool inside = v.z > 0f && v.x >= -0.01f && v.x <= 1.01f && v.y >= -0.01f && v.y <= 1.01f;
                if (inside)
                {
                    on++;
                    Vector3 b = cam.WorldToScreenPoint(pos);
                    Vector3 t = cam.WorldToScreenPoint(pos + Vector3.up * LabSimulation.EnemyHeight(kind));
                    if (Mathf.Abs(t.y - b.y) < smallPx) small++;
                }
                else
                {
                    off++;
                    Vector2 d = new Vector2((v.x - 0.5f) * pr.width, (v.y - 0.5f) * pr.height);
                    if (v.z < 0f) d = -d;
                    int sector = Mathf.FloorToInt((Mathf.Atan2(d.y, d.x) + Mathf.PI) / (2f * Mathf.PI) * 16f) % 16;
                    indCount[sector]++;
                    float dist = (pos - sim.PlayerPosition).magnitude;
                    if (dist < indNearest[sector]) indNearest[sector] = dist;
                    if (kind == LabKind.Brute) indHeavy[sector]++;
                }
            }
            enemiesInView = on; enemiesSmall = small; enemiesOffscreen = off;
            statFrames++; statOnSum += on; statSmallSum += small;
            statOnMin = Mathf.Min(statOnMin, on); statOnMax = Mathf.Max(statOnMax, on);

            if (++measureCounter >= 15) { measureCounter = 0; MeasureProjection(); }
        }

        /// <summary>Projected pixel heights of reference sizes at the bottom, centre and top of the playfield, from the actual camera.</summary>
        private void MeasureProjection()
        {
            Rect pr = cam.pixelRect;
            float[] rows = { 0.08f, 0.5f, 0.92f };
            float[] heights = { 0.75f, 1.8f, 2.6f };
            for (int r = 0; r < 3; r++)
            {
                Vector3 g;
                Ray ray = cam.ScreenPointToRay(new Vector2(pr.x + pr.width * 0.5f, pr.y + pr.height * rows[r]));
                LabCollision.RayVsPlaneY(ray, 0f, out g);
                for (int h = 0; h < 3; h++)
                {
                    Vector3 b = cam.WorldToScreenPoint(g);
                    Vector3 t = cam.WorldToScreenPoint(g + Vector3.up * heights[h]);
                    projPx[h, r] = b.z > 0f ? Mathf.Abs(t.y - b.y) : 0f;
                }
                Vector3 gl, gr;
                LabCollision.RayVsPlaneY(cam.ScreenPointToRay(new Vector2(pr.x, pr.y + pr.height * rows[r])), 0f, out gl);
                LabCollision.RayVsPlaneY(cam.ScreenPointToRay(new Vector2(pr.xMax, pr.y + pr.height * rows[r])), 0f, out gr);
                groundWidth[r] = (gr - gl).magnitude;
            }
        }

        // ------------------------------------------------------------------ shots
        private void OnShot(LabShot s)
        {
            Mouse mouse = Mouse.current;
            Vector2 mp = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            Rect pr = cam.pixelRect;
            float nx = (mp.x - (pr.x + pr.width * 0.5f)) / (pr.width * 0.5f);
            float ny = (mp.y - (pr.y + pr.height * 0.5f)) / (pr.height * 0.5f);
            float norm = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
            AimRecord r = new AimRecord
            {
                mode = aimMode, flatBullets = flatBullets, assist = assistOn, moving = moving,
                zoom = rig.EffectiveZoom, zoomed = Mathf.Abs(rig.EffectiveZoom - 1f) > 0.03f,
                damped = rig.s.dampingOn, lookAhead = rig.s.lookAheadOn, dynamicZoom = rig.s.dynamicZoomOn, shakeInAim = shakeInAim && rig.s.shakeOn,
                cursorDist = norm, region = norm < 0.35f ? 0 : norm < 0.75f ? 1 : 2,
                preset = CameraPresets.Names[presetIndex], shot = s
            };
            recorder.Add(r);
            if (guidedStarted) guided.Add(r);
            lastShot = s.intended < 0 ? "no intended target (" + (s.hit >= 0 ? "hit enemy " + s.hit : s.obstacle >= 0 ? "blocked by obstacle" : "hit nothing") + ")"
                : (s.outcome == LabShotOutcome.HitIntended ? "HIT intended" : s.outcome == LabShotOutcome.HitFrontEnemy ? "hit enemy in front of intended" : s.outcome == LabShotOutcome.HitOtherEnemy ? "hit OTHER enemy (not in line)" : s.outcome == LabShotOutcome.BlockedByObstacle ? "BLOCKED by obstacle" : "MISSED") + ", angle " + s.angleErrorDeg.ToString("0.0", Ci) + " deg, line miss " + s.lineMiss.ToString("0.00", Ci) + " m";
        }

        // ------------------------------------------------------------------ reports
        private static string BaselineFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.dataPath), "StyleLab", "Baselines"); }
        }

        private string SettingsText()
        {
            CameraSettings s = rig.s;
            StringBuilder sb = new StringBuilder();
            sb.Append("- Preset: ").Append(CameraPresets.Names[presetIndex]).Append(IsModified() ? " (MODIFIED live values)" : " (unmodified)").Append('\n');
            sb.Append("- Pitch ").Append(s.pitch.ToString("0.0", Ci)).Append(" deg, distance ").Append(s.distance.ToString("0.00", Ci)).Append(" m, FOV ").Append(s.fov.ToString("0.0", Ci))
              .Append(", orthographic ").Append(s.orthographic).Append(" (size ").Append(s.orthoSize.ToString("0.0", Ci)).Append("), yaw ").Append(s.yaw.ToString("0", Ci)).Append(" (test ").Append(s.yawOn).Append(")\n");
            sb.Append("- Zoom multiplier ").Append(s.zoom.ToString("0.00", Ci)).Append(" (range ").Append(s.zoomMin).Append("-").Append(s.zoomMax).Append(", speed ").Append(s.zoomSpeed.ToString("0.0", Ci)).Append("), effective ").Append(rig.EffectiveZoom.ToString("0.00", Ci)).Append('\n');
            sb.Append("- Damping ").Append(s.dampingOn ? s.followDamping.ToString("0.00", Ci) + " s" : "off").Append(", look-ahead ").Append(s.lookAheadOn ? s.lookAhead.ToString("0.0", Ci) + " m" : "off")
              .Append(", dynamic zoom ").Append(s.dynamicZoomOn ? s.dynamicZoom.ToString("0.00", Ci) : "off").Append(" (band ").Append(rig.DensityBand).Append("), shake ").Append(s.shakeOn ? s.shake.ToString("0.00", Ci) : "off")
              .Append(" (power x").Append(shakePower).Append(", in aim ray: ").Append(shakeInAim).Append(")\n");
            sb.Append("- Screen ").Append(Screen.width).Append("x").Append(Screen.height).Append(" (aspect ").Append(((float)Screen.width / Screen.height).ToString("0.000", Ci)).Append("), aspect override ").Append(new[] { "native", "16:9", "16:10", "21:9" }[aspectIndex])
              .Append(", camera pixel rect ").Append(Mathf.RoundToInt(cam.pixelRect.width)).Append("x").Append(Mathf.RoundToInt(cam.pixelRect.height)).Append(", split view ").Append(splitView).Append('\n');
            sb.Append("- Aim: ").Append(aimMode).Append(", ").Append(flatBullets ? "flat bullets" : "aimed bullets").Append(", assist ").Append(assistOn ? "ON (" + assistPx.ToString("0") + " px)" : "off").Append('\n');
            return sb.ToString();
        }

        private bool IsModified()
        {
            CameraSettings d = SettingsFor(presetIndex), s = rig.s;
            return !Mathf.Approximately(d.pitch, s.pitch) || !Mathf.Approximately(d.distance, s.distance) || !Mathf.Approximately(d.fov, s.fov)
                || !Mathf.Approximately(d.orthoSize, s.orthoSize) || d.orthographic != s.orthographic;
        }

        public string DescribeLoad()
        {
            if (sim == null) return "- (camera lab not running)\n";
            StringBuilder sb = new StringBuilder();
            sb.Append("- Camera Lab, environment: ").Append(envIndex == 0 ? "Grassland" : "Facility").Append(", load ").Append(LabSimulation.Presets[loadIndex].name)
              .Append(", weapon ").Append(LabSimulation.WeaponNames[weaponIndex]).Append(" x").Append(fireMult).Append(" fire rate, layout ").Append(LayoutNames[layoutMode]).Append('\n');
            sb.Append(SettingsText());
            sb.Append("- Enemies alive ").Append(sim.AliveEnemies).Append(", on screen ").Append(enemiesInView).Append(" (small: ").Append(enemiesSmall).Append("), off screen ").Append(enemiesOffscreen).Append('\n');
            sb.Append("- Single-camera measurements are only valid with split view OFF (two cameras roughly double render cost).\n");
            return sb.ToString();
        }

        public void WriteCameraReport()
        {
            MeasureProjection();
            Directory.CreateDirectory(BaselineFolder);
            string name = "camera_" + CameraPresets.Names[presetIndex].Replace(' ', '-') + "_" + (envIndex == 0 ? "Grassland" : "Facility") + "_" + LabSimulation.Presets[loadIndex].name + "_" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            StringBuilder sb = new StringBuilder();
            sb.Append("# Camera Lab report\n\n").Append("Generated ").Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(". Values below are from the running lab camera (not production).\n\n");
            sb.Append("## Setup\n").Append(DescribeLoad()).Append('\n');
            sb.Append("## Enemy visibility (since last report/reset, ").Append(statFrames).Append(" frames)\n");
            if (statFrames > 0)
                sb.Append("- Enemies on screen: avg ").Append((statOnSum / statFrames).ToString("0.0", Ci)).Append(", min ").Append(statOnMin).Append(", max ").Append(statOnMax)
                  .Append("; average enemies smaller than 24 px tall (at 1080p scale): ").Append((statSmallSum / statFrames).ToString("0.0", Ci)).Append('\n');
            sb.Append("- Occluding props between camera and player right now (test props on: ").Append(showOccluders).Append(", fade: ").Append(fadeProps).Append("): ").Append(blockers).Append("\n\n");
            sb.Append("## Projected size (pixels tall) and ground width at three screen heights\n| Object | Bottom (8%) | Centre | Top (92%) |\n|---|---|---|---|\n");
            string[] names = { "Swarmer 0.75 m", "Player 1.8 m", "Brute 2.6 m" };
            for (int h = 0; h < 3; h++)
                sb.Append("| ").Append(names[h]).Append(" | ").Append(projPx[h, 0].ToString("0", Ci)).Append(" | ").Append(projPx[h, 1].ToString("0", Ci)).Append(" | ").Append(projPx[h, 2].ToString("0", Ci)).Append(" |\n");
            sb.Append("| Visible ground width (m) | ").Append(groundWidth[0].ToString("0.0", Ci)).Append(" | ").Append(groundWidth[1].ToString("0.0", Ci)).Append(" | ").Append(groundWidth[2].ToString("0.0", Ci)).Append(" |\n\n");
            sb.Append("## Not measured here\nFrame times: run the Style Lab baseline recorder (Shift+Home, 30 s) with split view OFF; it embeds this setup. Aim accuracy: see the aim report (F11). Nothing in this file is a performance result.\n");
            File.WriteAllText(Path.Combine(BaselineFolder, name + ".md"), sb.ToString());
            statFrames = 0; statOnSum = 0; statSmallSum = 0; statOnMin = int.MaxValue; statOnMax = 0;
            Say("Wrote StyleLab/Baselines/" + name + ".md");
        }

        public void WriteAimReport()
        {
            Directory.CreateDirectory(BaselineFolder);
            string name = "camera_aim_" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss");
            string header = "Generated " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ". Environment " + (envIndex == 0 ? "Grassland" : "Facility") + ", load " + LabSimulation.Presets[loadIndex].name
                + ", weapon " + LabSimulation.WeaponNames[weaponIndex] + " x" + fireMult + ", layout " + LayoutNames[layoutMode] + ".\n\nCurrent camera at report time:\n" + SettingsText();
            File.WriteAllText(Path.Combine(BaselineFolder, name + ".md"), recorder.BuildMarkdown(header));
            File.WriteAllText(Path.Combine(BaselineFolder, name + ".csv"), recorder.BuildCsv());
            Say("Wrote StyleLab/Baselines/" + name + ".md/.csv (" + recorder.Count + " shots; records cleared)");
            recorder.Clear();
        }

        private void Say(string s) { status = s; statusUntil = Time.unscaledTime + 5f; Debug.Log("[CameraLab] " + s); }

        // ------------------------------------------------------------------ GUI
        private void OnGUI()
        {
            if (fx == null) return;
            fx.DrawNumbers(cam);
            DrawCrosshair();
            DrawGuidedBanner();
            if (showOffscreen) DrawOffscreenIndicators();

            GUI.Label(new Rect(10, 6, 760, 22), "Camera Lab | " + CameraPresets.Names[presetIndex] + (IsModified() ? " (modified)" : "") + " | " + (envIndex == 0 ? "Grassland" : "Facility") + " " + LabSimulation.Presets[loadIndex].name
                + " | " + Screen.width + "x" + Screen.height + " | aim " + aimMode + (assistOn ? "+assist" : "") + " | enemies in view " + enemiesInView);
            GUI.Label(new Rect(10, 26, 900, 22), "Last shot: " + lastShot + (Time.unscaledTime < statusUntil ? "   |   " + status : ""));
            if (!panelVisible) { GUI.Label(new Rect(Screen.width - 200, 10, 190, 22), "F1: lab panel"); return; }

            Rect r = new Rect(Screen.width - 336, 8, 328, Screen.height - 16);
            GUI.Box(r, "Camera Lab V1.4");
            GUILayout.BeginArea(new Rect(r.x + 8, r.y + 24, r.width - 16, r.height - 30));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("Presets (F2-F8)");
            for (int i = 0; i < CameraPresets.Names.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(CameraPresets.Names[i])) ApplyPreset(i, false);
                if (i + 1 < CameraPresets.Names.Length && GUILayout.Button(CameraPresets.Names[i + 1])) ApplyPreset(i + 1, false);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label(CameraPresets.Notes[presetIndex]);
            if (GUILayout.Button("Reset camera to preset defaults, features off (C)")) ApplyPreset(presetIndex, true);

            GUILayout.Space(4);
            GUILayout.Label("Geometry (live)");
            Slider("Pitch", ref rig.s.pitch, 30f, 85f, "0.0");
            Slider("Distance", ref rig.s.distance, 6f, 40f, "0.00");
            Slider("Field of view", ref rig.s.fov, 20f, 90f, "0");
            rig.s.orthographic = GUILayout.Toggle(rig.s.orthographic, "Orthographic");
            Slider("Ortho size", ref rig.s.orthoSize, 4f, 20f, "0.0");
            Slider("Zoom x (0.75 close - 1.5 far; wheel)", ref rig.s.zoom, rig.s.zoomMin, rig.s.zoomMax, "0.00");
            Slider("Zoom speed", ref rig.s.zoomSpeed, 1f, 30f, "0.0");

            GUILayout.Space(4);
            GUILayout.Label("Features (each independent)");
            rig.s.dampingOn = GUILayout.Toggle(rig.s.dampingOn, "Follow damping (K)");
            Slider("  damping s", ref rig.s.followDamping, 0f, 0.6f, "0.00");
            rig.s.lookAheadOn = GUILayout.Toggle(rig.s.lookAheadOn, "Look-ahead toward aim (L)");
            Slider("  strength m", ref rig.s.lookAhead, 0f, 6f, "0.0");
            rig.s.dynamicZoomOn = GUILayout.Toggle(rig.s.dynamicZoomOn, "Dynamic zoom, banded (J)");
            Slider("  strength", ref rig.s.dynamicZoom, 0f, 0.6f, "0.00");
            GUILayout.Label("  density band " + rig.DensityBand + "/4, factor " + rig.DynamicZoomFactor.ToString("0.00", Ci));
            rig.s.shakeOn = GUILayout.Toggle(rig.s.shakeOn, "Screen shake (H)");
            Slider("  intensity", ref rig.s.shake, 0f, 1f, "0.00");
            shakeInAim = GUILayout.Toggle(shakeInAim, "  shake moves the aim ray");
            GUILayout.BeginHorizontal();
            GUILayout.Label("  shot power x" + shakePower + " (I)");
            if (GUILayout.Button("cycle")) shakePower = shakePower < 2f ? 3f : shakePower < 5f ? 10f : 1f;
            GUILayout.EndHorizontal();
            rig.s.yawOn = GUILayout.Toggle(rig.s.yawOn, "Yaw rotation test (Y; Q/E)");
            Slider("  yaw", ref rig.s.yaw, -180f, 180f, "0");
            cameraRelativeMove = GUILayout.Toggle(cameraRelativeMove, "  WASD relative to camera yaw");

            GUILayout.Space(4);
            GUILayout.Label("View");
            bool sv = GUILayout.Toggle(splitView, "Split view: C0 left | current right (F9)");
            if (sv != splitView) { splitView = sv; LayoutCameras(); UpdateLabels(); }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Aspect (F10):");
            string[] asp = { "Native", "16:9", "16:10", "21:9" };
            for (int i = 0; i < 4; i++) if (GUILayout.Toggle(aspectIndex == i, asp[i], "Button")) { if (aspectIndex != i) { aspectIndex = i; LayoutCameras(); } }
            GUILayout.EndHorizontal();
            GUILayout.Label("Resolution: set the Game view size (1280x720, 1920x1080, 2560x1440).");

            GUILayout.Space(4);
            GUILayout.Label("Aiming");
            GUILayout.BeginHorizontal();
            string[] am = { "Feet", "Chest", "Head", "Collider" };
            for (int i = 0; i < 4; i++) if (GUILayout.Toggle((int)aimMode == i, am[i], "Button")) aimMode = (AimPlaneMode)i;
            GUILayout.EndHorizontal();
            flatBullets = GUILayout.Toggle(flatBullets, "Flat bullets at muzzle height (B)");
            assistOn = GUILayout.Toggle(assistOn, "Aim assist EXPERIMENT (V) - gameplay-affecting, off by default");
            Slider("  assist radius px", ref assistPx, 10f, 200f, "0");
            GUILayout.Label("Layout (T cycles): " + LayoutNames[layoutMode]);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 5; i++) if (GUILayout.Toggle(layoutMode == i, i == 0 ? "Live" : i == 1 ? "Rings" : i == 2 ? "Lines" : i == 3 ? "Group" : "Cover", "Button") && layoutMode != i && !guidedStarted) SetLayoutMode(i);
            GUILayout.EndHorizontal();
            if (GUILayout.Button(guidedStarted ? "Stop guided test + write report (M)" : "Start guided collider-aim test, C1 (M)")) { if (guidedStarted) StopGuided(true); else StartGuided(); }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Weapon: " + LabSimulation.WeaponNames[weaponIndex] + " (Z)")) { weaponIndex = (weaponIndex + 1) % 3; sim.SetWeapon(weaponIndex); }
            if (GUILayout.Button("Fire rate x" + fireMult + " (X)")) CycleFireMult();
            GUILayout.EndHorizontal();
            GUILayout.Label("Shots recorded: " + recorder.Count);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Write aim report (F11)")) WriteAimReport();
            if (GUILayout.Button("Clear")) recorder.Clear();
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("Visibility aids");
            showRing = GUILayout.Toggle(showRing, "Player ground ring (N)");
            Slider("  opacity", ref ringOpacity, 0.05f, 1f, "0.00");
            Slider("  size (diameter m)", ref ringSize, 1.2f, 4f, "0.0");
            GUILayout.BeginHorizontal();
            GUILayout.Label("  colour");
            if (GUILayout.Button("Cyan")) ringColor = RingDefaultColor;
            if (GUILayout.Button("White")) ringColor = Color.white;
            if (GUILayout.Button("Gold")) ringColor = new Color(1f, 0.82f, 0.3f);
            if (GUILayout.Button("Green")) ringColor = new Color(0.4f, 1f, 0.5f);
            if (GUILayout.Button("Red")) ringColor = new Color(1f, 0.4f, 0.35f);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Reset ground ring to default")) ResetRing();
            showOffscreen = GUILayout.Toggle(showOffscreen, "Off-screen indicators, grouped by direction (O)");
            showOccluders = GUILayout.Toggle(showOccluders, "Test occluder props (U)");
            fadeProps = GUILayout.Toggle(fadeProps, "Prop fade: height cut-down when blocking (F)");
            GUILayout.Label("Blocking props now: " + blockers);

            GUILayout.Space(4);
            GUILayout.Label("Scenario");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grassland (Tab)")) SetEnvironment(0);
            if (GUILayout.Button("Facility (Tab)")) SetEnvironment(1);
            GUILayout.EndHorizontal();
            GUILayout.Label("Load ([ ]): " + LabSimulation.Presets[loadIndex].name);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < LabSimulation.Presets.Length; i++) if (GUILayout.Button(LabSimulation.Presets[i].name)) SetLoad(i);
            GUILayout.EndHorizontal();
            GUILayout.Label("Visual style: keys 0-4 (0 plain, 1 Clean, 2 Moody, 3 Toon, 4 Natural)");
            GUILayout.BeginHorizontal();
            string[] sn = { "Plain", "A", "B", "C", "D" };
            for (int i = 0; i < 5; i++) if (GUILayout.Button(sn[i])) controller.SetStyle(i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset sim (R)")) ResetScenario();
            if (GUILayout.Button(paused ? "Resume (P)" : "Pause (P)")) paused = !paused;
            GUILayout.EndHorizontal();

            GUILayout.Space(4);
            GUILayout.Label("Measured now");
            GUILayout.Label("Enemies in view " + enemiesInView + " (small " + enemiesSmall + "), off screen " + enemiesOffscreen + ", alive " + sim.AliveEnemies);
            GUILayout.Label("Projected px (bottom/centre/top):");
            string[] pn = { "Swarmer", "Player", "Brute" };
            for (int h = 0; h < 3; h++) GUILayout.Label("  " + pn[h] + ": " + projPx[h, 0].ToString("0") + " / " + projPx[h, 1].ToString("0") + " / " + projPx[h, 2].ToString("0"));
            GUILayout.Label("  ground width m: " + groundWidth[0].ToString("0.0") + " / " + groundWidth[1].ToString("0.0") + " / " + groundWidth[2].ToString("0.0"));
            if (GUILayout.Button("Write camera report (F12)")) WriteCameraReport();
            GUILayout.Label("Home overlay, Shift+Home 30 s baseline, End capture (single view only).");

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void Slider(string label, ref float v, float min, float max, string fmt)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150));
            v = GUILayout.HorizontalSlider(v, min, max);
            GUILayout.Label(v.ToString(fmt, Ci), GUILayout.Width(44));
            GUILayout.EndHorizontal();
        }

        private void DrawGuidedBanner()
        {
            if (!guidedStarted) return;
            GuidedStep st = guided.Current;
            float w = Mathf.Min(780f, Screen.width - 380f);
            Rect r = new Rect(Mathf.Max(10f, (Screen.width - (panelVisible ? 340f : 0f) - w) * 0.5f), 54f, w, 112f);
            GUI.Box(r, "");
            GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, 22), "GUIDED TEST (C1 Tactical, Collider aim)  step " + (guided.Index + 1) + "/" + guided.Steps.Count + ": " + st.title);
            GUI.Label(new Rect(r.x + 8, r.y + 26, r.width - 16, 44), st.instruction);
            string prog = "Counted " + guided.Progress + " / " + st.quota + (guided.StepDone ? "   STEP COMPLETE - press Enter for the next step" : "");
            GUI.Label(new Rect(r.x + 8, r.y + 70, r.width - 16, 20), prog);
            GUI.Label(new Rect(r.x + 8, r.y + 90, r.width - 16, 20), "Enter next | Backspace restart step | M stop + write report" + (guided.IgnoredThisStep > 0 ? "   (" + guided.IgnoredThisStep + " shots ignored: configuration changed)" : ""));
        }

        private void DrawCrosshair()
        {
            Mouse m = Mouse.current;
            if (m == null) return;
            Vector2 p = m.position.ReadValue();
            float y = Screen.height - p.y;
            Color old = GUI.color;
            GUI.color = assistOn ? new Color(1f, 0.8f, 0.2f) : Color.white;
            GUI.DrawTexture(new Rect(p.x - 9, y - 1, 18, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(p.x - 1, y - 9, 2, 18), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DrawOffscreenIndicators()
        {
            Rect pr = cam.pixelRect;
            Vector2 c = new Vector2(pr.x + pr.width * 0.5f, pr.y + pr.height * 0.5f);
            float hw = pr.width * 0.5f - 26f, hh = pr.height * 0.5f - 26f;
            Color old = GUI.color;
            for (int s = 0; s < 16; s++)
            {
                if (indCount[s] == 0) continue;
                float a = ((s + 0.5f) / 16f) * Mathf.PI * 2f - Mathf.PI;
                float cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                float tx = Mathf.Abs(cx) > 0.001f ? hw / Mathf.Abs(cx) : float.MaxValue;
                float ty = Mathf.Abs(cy) > 0.001f ? hh / Mathf.Abs(cy) : float.MaxValue;
                float t = Mathf.Min(tx, ty);
                Vector2 pos = c + new Vector2(cx, cy) * t;
                float size = 12f + 5f * Mathf.Log(indCount[s] + 1f, 2f);
                float alpha = Mathf.Lerp(0.95f, 0.4f, Mathf.Clamp01((indNearest[s] - 15f) / 30f));
                GUI.color = indHeavy[s] > 0 ? new Color(1f, 0.35f, 0.3f, alpha) : new Color(1f, 0.9f, 0.4f, alpha);
                GUI.DrawTexture(new Rect(pos.x - size * 0.5f, Screen.height - pos.y - size * 0.5f, size, size), Texture2D.whiteTexture);
                if (indCount[s] > 1)
                {
                    GUI.color = Color.black;
                    GUI.Label(new Rect(pos.x - 14, Screen.height - pos.y - 9, 28, 18), indCount[s].ToString(), CenteredStyle());
                }
            }
            GUI.color = old;
        }

        private GUIStyle centered;
        private GUIStyle CenteredStyle()
        {
            if (centered == null) { centered = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold }; }
            return centered;
        }
    }
}
#endif
