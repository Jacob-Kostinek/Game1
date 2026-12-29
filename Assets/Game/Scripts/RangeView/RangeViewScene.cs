using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// The miniature 3D shooting range shown on the Range View tab (Task 6.8). 100% COSMETIC:
    ///  - it only READS the facility (lanes, robots, weapons, targets, upgraded numbers) and never earns, spends,
    ///    settles or changes anything, so opening or closing it can not change income;
    ///  - it is built far away from the arena (settings.WorldOffset) and drawn by its own camera into a texture;
    ///  - it only draws while shown. Objects are pooled per PAGE of lanes (default 10), never per owned lane;
    ///  - nothing here is saved.
    /// Plain C# (no MonoBehaviour): the Shooting Range page owns one instance, feeds it Refresh() when the facility
    /// changed and Tick() each frame while the tab is visible.
    /// </summary>
    public sealed class RangeViewScene : IDisposable
    {
        private const float PadZ = 0.8f;
        private const float MuzzleHeight = 1.0f;
        private const float MuzzleForward = 1.3f;
        private const float BoardHeight = 1.45f;
        private const float BarWidth = 1.5f;
        private const float Pitch = 52f;
        private const float VerticalFov = 35f;
        private const float FlashSeconds = 0.05f;
        private const float HitSeconds = 0.07f;
        private const float DestroySeconds = 0.16f;

        private sealed class LaneVisual
        {
            public Transform Root;
            public Renderer Floor, Pad, Body, Weapon, Board, BarFill;
            public Transform Robot, WeaponTf, TargetRoot, TargetBody, BoardTf, StandTf, BarFillTf, Muzzle, HitFlash, Tracer;
            public Material GunMaterial, BarMaterial;
            public LaneCycle Cycle;
            public bool HasRobot, HasWeapon, HasTarget;
            public TargetKind Kind;
            public float MuzzleTimer, HitTimer, TracerTimer, TargetScale = 1f;
            public bool MuzzleOn, HitOn, TracerOn;
            public Transform ModelHolder;      // V4/V5: the real weapon model of the robot's assigned weapon (child of ModelHolder)
            public GameObject Model;
            public string ModelKey;
            public bool HasModel;
        }

        /// <summary>V4/V5: optional. With both set, each lane's robot holds the real model of its assigned weapon (rarity look included).</summary>
        public WeaponVisualCatalog WeaponVisuals { get; set; }
        public WeaponCatalog WeaponCatalog { get; set; }

        private readonly RangeViewSettings settings;
        private readonly System.Random rng = new System.Random();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<LaneVisual> lanes = new List<LaneVisual>();

        private GameObject root;
        private Camera cam;
        private RenderTexture texture;
        private Mesh cube, sphere;
        private Shader shader;
        private Material floorA, floorB, padOccupied, padEmpty, bodyActive, bodyIdle, headMat, standMat, barBack, muzzleMat, hitMat, tracerMat;
        private readonly Material[] targetMats = new Material[3];
        private bool visible;
        private float zoom = 1f;
        private int shown;

        public RangeViewScene(RangeViewSettings settings)
        {
            this.settings = settings ?? new RangeViewSettings();
        }

        /// <summary>The picture the camera draws (null while hidden). Assign it to a UI element's background.</summary>
        public RenderTexture Texture => texture;

        public bool IsVisible => visible;
        public float Zoom => zoom;

        // ---------- Show / hide ----------

        /// <summary>Starts drawing (creates the picture and turns the camera on).</summary>
        public void Show()
        {
            EnsureBuilt();
            if (texture == null)
            {
                texture = new RenderTexture(settings.TextureWidth, settings.TextureHeight, 24, RenderTextureFormat.Default)
                {
                    name = "RangeViewTexture",
                    antiAliasing = 1,
                    useMipMap = false,
                };
                texture.Create();
            }
            cam.targetTexture = texture;
            cam.enabled = true;
            root.SetActive(true);
            visible = true;
            UpdateCamera();
        }

        /// <summary>Stops all drawing and frees the picture. Lane objects stay pooled (inactive) for the next time.</summary>
        public void Hide()
        {
            visible = false;
            if (cam != null)
            {
                cam.enabled = false;
                cam.targetTexture = null;
            }
            if (root != null) root.SetActive(false);
            if (texture != null)
            {
                texture.Release();
                Object.Destroy(texture);
                texture = null;
            }
        }

        public void Dispose()
        {
            Hide();
            foreach (Material material in materials) if (material != null) Object.Destroy(material);
            materials.Clear();
            lanes.Clear();
            if (root != null) Object.Destroy(root);
            root = null;
            cam = null;
        }

        // ---------- Zoom ----------

        /// <summary>Zooms in (positive) or out (negative) by steps of 12 percent, inside the configured limits.</summary>
        public void ZoomSteps(int steps)
        {
            zoom = Mathf.Clamp(zoom * Mathf.Pow(1.12f, steps), settings.MinZoom, settings.MaxZoom);
            if (cam != null) UpdateCamera();
        }

        public void ResetZoom()
        {
            zoom = 1f;
            if (cam != null) UpdateCamera();
        }

        // ---------- Refresh (when the facility changed) ----------

        /// <summary>
        /// Reads the facility and sets up the visible page of lanes. Only reads: nothing is paid, bought or changed.
        /// Running kill / respawn progress is kept, so upgrades and weapon swaps do not make the picture jump.
        /// </summary>
        public LanePage Refresh(ShootingRangeFacility facility, Func<string, TargetDefinition> findTarget,
            Func<WeaponInstance, Color> weaponColor, int requestedPage)
        {
            EnsureBuilt();

            int total = facility != null && facility.IsUnlocked ? facility.Lanes.Count : 0;
            LanePage page = RangeViewPaging.Compute(total, settings.PageSize, requestedPage);

            var robotByLane = new Dictionary<string, RangeRobot>();
            if (total > 0)
                foreach (RangeRobot robot in facility.Robots)
                    if (robot != null && robot.LaneId != null && !robotByLane.ContainsKey(robot.LaneId)) robotByLane[robot.LaneId] = robot;

            shown = page.LaneCount;
            for (int i = 0; i < lanes.Count; i++)
            {
                LaneVisual v = lanes[i];
                if (i >= page.LaneCount)
                {
                    v.Root.gameObject.SetActive(false);
                    v.Cycle.Configure(LaneVisualParams.Idle);
                    continue;
                }

                v.Root.gameObject.SetActive(true);
                int laneIndex = page.FirstIndex + i;
                RangeLane lane = facility.Lanes[laneIndex];
                robotByLane.TryGetValue(lane.Id, out RangeRobot occupant);
                ConfigureLane(v, laneIndex, i, page.LaneCount, occupant, facility, findTarget, weaponColor);
            }

            UpdateCamera();
            return page;
        }

        private void ConfigureLane(LaneVisual v, int laneIndex, int slot, int count, RangeRobot robot, ShootingRangeFacility facility,
            Func<string, TargetDefinition> findTarget, Func<WeaponInstance, Color> weaponColor)
        {
            v.Root.localPosition = new Vector3((slot - (count - 1) * 0.5f) * settings.LaneSpacing, 0f, 0f);
            v.Floor.sharedMaterial = laneIndex % 2 == 0 ? floorA : floorB;

            v.HasRobot = robot != null;
            v.Robot.gameObject.SetActive(v.HasRobot);
            v.Pad.sharedMaterial = v.HasRobot ? padOccupied : padEmpty;

            WeaponInstance weapon = robot != null ? robot.Weapon : null;
            v.HasWeapon = weapon != null;
            v.WeaponTf.gameObject.SetActive(v.HasWeapon);
            v.Body.sharedMaterial = v.HasWeapon ? bodyActive : bodyIdle;
            if (v.HasWeapon) SetColor(v.GunMaterial, weaponColor != null ? weaponColor(weapon) : Color.white);
            ApplyWeaponModel(v, weapon);

            TargetDefinition target = robot != null && findTarget != null ? findTarget(robot.TargetId) : null;
            v.HasTarget = target != null;
            v.TargetRoot.gameObject.SetActive(v.HasTarget);
            if (v.HasTarget) ApplyTargetLook(v, TargetLook.Classify(target.id, target.armor));

            LaneVisualParams parameters = LaneVisualParams.Idle;
            if (v.HasWeapon && v.HasTarget && facility.IsTargetUnlocked(target))
            {
                ProductionResult result = RangeProjection.Evaluate(weapon, facility, target);
                parameters = LaneVisualParams.From(result, settings.MaxShotsPerSecond, settings.MinKillSeconds, settings.MinRespawnSeconds);
            }

            v.Cycle.Configure(parameters);
            if (!parameters.Armed)
            {
                v.TargetScale = 1f;
                v.TargetBody.localScale = Vector3.one;
                v.TargetBody.gameObject.SetActive(true);
                v.BarFillTf.parent.gameObject.SetActive(false);
            }
            else
            {
                v.BarFillTf.parent.gameObject.SetActive(true);
            }
        }

        private void ApplyTargetLook(LaneVisual v, TargetKind kind)
        {
            v.Kind = kind;
            v.Board.sharedMaterial = targetMats[(int)kind];
            switch (kind)
            {
                case TargetKind.Paper:
                    v.BoardTf.localScale = new Vector3(1.5f, 1.7f, 0.04f);
                    break;
                case TargetKind.Wooden:
                    v.BoardTf.localScale = new Vector3(1.6f, 1.6f, 0.16f);
                    break;
                default:
                    v.BoardTf.localScale = new Vector3(1.3f, 1.5f, 0.32f);
                    break;
            }
        }

        // ---------- Per-frame drawing (only called while shown) ----------

        /// <summary>Advances the cosmetic clock. Does nothing while hidden. dt is clamped so a hitch does not fire a burst of effects.</summary>
        private void ApplyWeaponModel(LaneVisual v, WeaponInstance weapon)
        {
            WeaponDefinition def = null;
            WeaponVisualEntry entry = null;
            bool want = weapon != null && WeaponVisuals != null && WeaponCatalog != null
                        && WeaponCatalog.TryGetDefinition(weapon.DefinitionId, out def) && WeaponVisuals.TryGetEntry(def.id, def.category, out entry);
            if (!want)
            {
                if (v.Model != null) { Object.Destroy(v.Model); v.Model = null; v.ModelKey = null; }
                v.HasModel = false;
                if (v.Weapon != null) v.Weapon.enabled = true;     // fall back to the old gun block
                return;
            }

            string key = def.id + "|" + (int)weapon.Rarity;
            if (v.Model == null || v.ModelKey != key)
            {
                if (v.Model != null) Object.Destroy(v.Model);
                v.Model = Object.Instantiate(entry.prefab, v.ModelHolder);
                v.Model.transform.localPosition = Vector3.zero;
                v.Model.transform.localRotation = Quaternion.identity;
                v.Model.transform.localScale = Vector3.one * Mathf.Max(0.5f, entry.lootScale * 0.85f);
                WeaponVisualRig rig = WeaponVisualRig.Bind(v.Model);
                RarityTier tier = WeaponCatalog.FindTier(weapon.Rarity);
                rig.ApplyRarity(weapon.Rarity, tier != null ? tier.color : Color.white, WeaponVisuals.GetProfile(weapon.Rarity));
                rig.SetSimplified(true);
                v.ModelKey = key;
                // the flash sphere sits at this model's barrel
                if (rig.Muzzle != null && v.Muzzle != null) v.Muzzle.localPosition = v.Robot.InverseTransformPoint(rig.Muzzle.position);
            }
            v.HasModel = true;
            if (v.Weapon != null) v.Weapon.enabled = false;
            v.ModelHolder.gameObject.SetActive(true);
        }

        public void Tick(float dt)
        {
            if (!visible || root == null) return;
            dt = Mathf.Clamp(dt, 0f, 0.1f);

            for (int i = 0; i < shown && i < lanes.Count; i++) TickLane(lanes[i], dt);
        }

        private void TickLane(LaneVisual v, float dt)
        {
            LaneTick tick = v.Cycle.Advance(dt);
            float targetZ = LaneTargetZ();

            if (tick.Shots > 0)
            {
                v.MuzzleTimer = FlashSeconds;
                v.TracerTimer = FlashSeconds;

                bool hit = tick.Hits > 0;
                float jitterX = hit ? Range(-0.45f, 0.45f) : (rng.Next(2) == 0 ? -1f : 1f) * Range(1.0f, 1.5f);
                float jitterY = hit ? Range(-0.45f, 0.45f) : Range(-0.7f, 0.7f);
                Vector3 start = new Vector3(0f, MuzzleHeight, PadZ + MuzzleForward);
                Vector3 end = new Vector3(jitterX, BoardHeight + jitterY, targetZ);
                Vector3 delta = end - start;
                float length = delta.magnitude;
                if (length > 0.01f)
                {
                    v.Tracer.localPosition = (start + end) * 0.5f;
                    v.Tracer.localRotation = Quaternion.LookRotation(delta / length);
                    v.Tracer.localScale = new Vector3(0.05f, 0.05f, length);
                }

                if (hit)
                {
                    v.HitTimer = HitSeconds;
                    v.HitFlash.localPosition = new Vector3(jitterX, BoardHeight + jitterY, -0.12f);
                    v.HitFlash.localScale = Vector3.one * 0.3f;
                }
            }

            if (tick.Destroyed)
            {
                v.HitTimer = DestroySeconds;
                v.HitFlash.localPosition = new Vector3(0f, BoardHeight, -0.2f);
                v.HitFlash.localScale = Vector3.one * 0.9f;
            }

            // The target shrinks away when destroyed and pops back when it respawns.
            float goal = v.Cycle.Current == LaneCycle.Phase.Respawning ? 0f : 1f;
            if (!Mathf.Approximately(v.TargetScale, goal))
            {
                v.TargetScale = Mathf.MoveTowards(v.TargetScale, goal, dt * (goal > 0f ? 5f : 1f / DestroySeconds));
                v.TargetBody.localScale = Vector3.one * Mathf.Max(0.001f, v.TargetScale);
                v.TargetBody.gameObject.SetActive(v.TargetScale > 0.01f);
            }

            if (v.Cycle.Current != LaneCycle.Phase.Idle)
            {
                float remaining = Mathf.Clamp01(1f - (float)v.Cycle.Progress);
                v.BarFillTf.localScale = new Vector3(Mathf.Max(0.001f, BarWidth * remaining), 0.1f, 0.06f);
                v.BarFillTf.localPosition = new Vector3(-BarWidth * 0.5f * (1f - remaining), 0f, -0.02f);
                SetColor(v.BarMaterial, Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.3f, 0.85f, 0.35f), remaining));
            }

            // Effects: kick the gun back a little and show short flashes. Only toggles objects when the state changes.
            v.MuzzleTimer = Mathf.Max(0f, v.MuzzleTimer - dt);
            v.HitTimer = Mathf.Max(0f, v.HitTimer - dt);
            v.TracerTimer = Mathf.Max(0f, v.TracerTimer - dt);
            Toggle(v.Muzzle, ref v.MuzzleOn, v.MuzzleTimer > 0f);
            Toggle(v.HitFlash, ref v.HitOn, v.HitTimer > 0f);
            Toggle(v.Tracer, ref v.TracerOn, v.TracerTimer > 0f);

            if (v.HasWeapon)
            {
                v.WeaponTf.localPosition = new Vector3(0f, 1.0f, 0.65f - 0.12f * (v.MuzzleTimer / FlashSeconds));
                if (v.ModelHolder != null) v.ModelHolder.localPosition = v.WeaponTf.localPosition - new Vector3(0f, 0f, 0.3f);
            }
            if (v.ModelHolder != null && v.ModelHolder.gameObject.activeSelf != (v.HasWeapon && v.HasModel)) v.ModelHolder.gameObject.SetActive(v.HasWeapon && v.HasModel);
        }

        private static void Toggle(Transform tf, ref bool state, bool on)
        {
            if (state == on) return;
            state = on;
            tf.gameObject.SetActive(on);
        }

        private float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private float LaneTargetZ() => settings.LaneLength - 1.6f;

        // ---------- Camera ----------

        private void UpdateCamera()
        {
            if (cam == null) return;
            float aspect = (float)settings.TextureWidth / settings.TextureHeight;
            int n = Mathf.Max(1, shown);
            float length = settings.LaneLength;
            float halfWidth = n * settings.LaneSpacing * 0.5f + 1.2f;
            float halfHeight = length * 0.5f * Mathf.Sin(Pitch * Mathf.Deg2Rad) + 2.2f;
            float t = Mathf.Tan(VerticalFov * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max(halfWidth / (t * aspect), halfHeight / t) * 1.08f / zoom;

            Vector3 center = new Vector3(0f, 0.8f, length * 0.45f);
            Quaternion rotation = Quaternion.Euler(Pitch, 0f, 0f);
            cam.transform.localRotation = rotation;
            cam.transform.localPosition = center - rotation * Vector3.forward * distance;
            cam.farClipPlane = distance + length * 2f + 30f;
        }

        // ---------- Building (once) ----------

        private void EnsureBuilt()
        {
            if (root != null) return;

            root = new GameObject("RangeView (cosmetic)");
            root.transform.position = settings.WorldOffset;
            root.SetActive(false);

            CreateMeshes();
            CreateMaterials();

            var camGo = new GameObject("RangeViewCamera");
            camGo.transform.SetParent(root.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
            cam.fieldOfView = VerticalFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            cam.depth = -50f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.enabled = false;

            for (int i = 0; i < settings.PageSize; i++) lanes.Add(BuildLane(i));
        }

        private void CreateMeshes()
        {
            cube = PrimitiveMesh(PrimitiveType.Cube, out Shader fallback);
            sphere = PrimitiveMesh(PrimitiveType.Sphere, out _);

            shader = settings.BaseMaterial != null ? settings.BaseMaterial.shader : null;
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = fallback;
        }

        /// <summary>Borrows a built-in mesh (and the default shader) from a primitive that is switched off and destroyed at once.</summary>
        private static Mesh PrimitiveMesh(PrimitiveType type, out Shader defaultShader)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            temp.SetActive(false);
            temp.transform.position = new Vector3(0f, -9000f, 0f);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Renderer renderer = temp.GetComponent<Renderer>();
            defaultShader = renderer != null && renderer.sharedMaterial != null ? renderer.sharedMaterial.shader : null;
            Object.Destroy(temp);
            return mesh;
        }

        private void CreateMaterials()
        {
            floorA = Make(new Color(0.16f, 0.18f, 0.22f));
            floorB = Make(new Color(0.20f, 0.22f, 0.27f));
            padOccupied = Make(new Color(0.28f, 0.45f, 0.62f));
            padEmpty = Make(new Color(0.11f, 0.12f, 0.15f));
            bodyActive = Make(new Color(0.78f, 0.80f, 0.88f));
            bodyIdle = Make(new Color(0.34f, 0.36f, 0.42f));
            headMat = Make(new Color(0.92f, 0.92f, 0.97f));
            standMat = Make(new Color(0.30f, 0.30f, 0.33f));
            barBack = Make(new Color(0.04f, 0.04f, 0.05f));
            muzzleMat = Make(new Color(1f, 0.9f, 0.4f));
            hitMat = Make(new Color(1f, 1f, 1f));
            tracerMat = Make(new Color(1f, 0.95f, 0.6f));
            targetMats[(int)TargetKind.Paper] = Make(new Color(0.94f, 0.91f, 0.80f));
            targetMats[(int)TargetKind.Wooden] = Make(new Color(0.56f, 0.36f, 0.20f));
            targetMats[(int)TargetKind.Steel] = Make(new Color(0.55f, 0.64f, 0.78f));
        }

        private Material Make(Color color)
        {
            Material material = settings.BaseMaterial != null ? new Material(settings.BaseMaterial) : new Material(shader);
            SetColor(material, color);
            materials.Add(material);
            return material;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        private LaneVisual BuildLane(int index)
        {
            var v = new LaneVisual { Cycle = new LaneCycle(() => rng.NextDouble()) };
            float length = settings.LaneLength;
            float spacing = settings.LaneSpacing;

            var laneGo = new GameObject("Lane " + (index + 1));
            laneGo.transform.SetParent(root.transform, false);
            v.Root = laneGo.transform;

            v.Floor = Part(v.Root, "Floor", cube, floorA, new Vector3(0f, -0.05f, length * 0.5f), new Vector3(spacing * 0.92f, 0.1f, length)).GetComponent<Renderer>();
            v.Pad = Part(v.Root, "Pad", cube, padEmpty, new Vector3(0f, 0.05f, PadZ), new Vector3(1.7f, 0.1f, 1.7f)).GetComponent<Renderer>();

            var robotGo = new GameObject("Robot");
            robotGo.transform.SetParent(v.Root, false);
            robotGo.transform.localPosition = new Vector3(0f, 0f, PadZ);
            v.Robot = robotGo.transform;
            // Robot parts are positioned relative to the robot, whose origin is on the pad.
            v.Body = Part(v.Robot, "Body", cube, bodyActive, new Vector3(0f, 0.8f, 0f), new Vector3(0.9f, 1.2f, 0.7f)).GetComponent<Renderer>();
            Part(v.Robot, "Head", sphere, headMat, new Vector3(0f, 1.65f, 0f), new Vector3(0.55f, 0.55f, 0.55f));

            v.GunMaterial = Make(Color.white);
            GameObject gun = Part(v.Robot, "Weapon", cube, v.GunMaterial, new Vector3(0f, 1.0f, 0.65f), new Vector3(0.2f, 0.22f, 1.1f));
            v.WeaponTf = gun.transform;
            v.Weapon = gun.GetComponent<Renderer>();
            var holder = new GameObject("WeaponModelHolder");
            holder.transform.SetParent(v.Robot, false);
            holder.transform.localPosition = new Vector3(0f, 1.0f, 0.35f);
            v.ModelHolder = holder.transform;
            holder.SetActive(false);

            GameObject muzzle = Part(v.Robot, "MuzzleFlash", sphere, muzzleMat, new Vector3(0f, MuzzleHeight, MuzzleForward - 0.05f), Vector3.one * 0.4f);
            v.Muzzle = muzzle.transform;
            muzzle.SetActive(false);

            var targetGo = new GameObject("Target");
            targetGo.transform.SetParent(v.Root, false);
            targetGo.transform.localPosition = new Vector3(0f, 0f, LaneTargetZ());
            v.TargetRoot = targetGo.transform;

            var bodyGo = new GameObject("TargetBody");
            bodyGo.transform.SetParent(v.TargetRoot, false);
            v.TargetBody = bodyGo.transform;
            v.StandTf = Part(v.TargetBody, "Stand", cube, standMat, new Vector3(0f, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f)).transform;
            GameObject board = Part(v.TargetBody, "Board", cube, targetMats[0], new Vector3(0f, BoardHeight, 0f), new Vector3(1.5f, 1.7f, 0.04f));
            v.BoardTf = board.transform;
            v.Board = board.GetComponent<Renderer>();

            GameObject barRoot = Part(v.TargetBody, "HealthBar", cube, barBack, new Vector3(0f, 2.6f, 0f), new Vector3(BarWidth + 0.1f, 0.14f, 0.06f));
            // The fill is a sibling (not a child) of the bar back so its scale is not multiplied by the bar's scale.
            var fillHolder = new GameObject("HealthFillHolder");
            fillHolder.transform.SetParent(v.TargetBody, false);
            fillHolder.transform.localPosition = new Vector3(0f, 2.6f, 0f);
            v.BarMaterial = Make(new Color(0.3f, 0.85f, 0.35f));
            GameObject fill = Part(fillHolder.transform, "HealthFill", cube, v.BarMaterial, Vector3.zero, new Vector3(BarWidth, 0.1f, 0.06f));
            v.BarFillTf = fill.transform;
            v.BarFill = fill.GetComponent<Renderer>();
            // Toggle both bar pieces together through the holder's parent object list.
            barRoot.transform.SetParent(fillHolder.transform, false);
            barRoot.transform.localPosition = new Vector3(0f, 0f, 0.02f);

            GameObject hit = Part(v.TargetRoot, "HitFlash", sphere, hitMat, new Vector3(0f, BoardHeight, -0.15f), Vector3.one * 0.3f);
            v.HitFlash = hit.transform;
            hit.SetActive(false);

            GameObject tracer = Part(v.Root, "Tracer", cube, tracerMat, Vector3.zero, new Vector3(0.05f, 0.05f, 1f));
            v.Tracer = tracer.transform;
            tracer.SetActive(false);

            laneGo.SetActive(false);
            return v;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }
    }
}
