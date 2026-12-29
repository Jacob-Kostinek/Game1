#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using InfinityForge.Combat;
using InfinityForge.Enemies;
using InfinityForge.Inventory;
using InfinityForge.Player;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// AssetPreview dev scene controller (V2.2D). Lives on an object named "DevTools" (stripped from release builds; dev scenes cannot be built).
    /// Spawns the kit prefabs and Enemy.prefab targets in test areas at runtime from code-defined layouts, so R rebuilds everything without
    /// leaving Play Mode. It reuses the REAL player, weapon, camera and projectiles; it only reads their state (shot-line preview) and never
    /// changes gameplay rules. Saving is blocked for the session so this scene can never overwrite the real save.
    ///
    /// Keys use the NUMPAD (plain letters/digits are taken by the game UI); everything is also clickable in the on-screen panel.
    ///   Num1-9 areas | Num0 inspection camera | Num. reset | Num+ static/active enemies | Num* grid+rulers | Num- shot line | Num/ help | NumEnter colliders
    /// Inspection camera: right mouse = orbit, middle mouse = pan, wheel = zoom, Home = focus area.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class AssetPreviewController : MonoBehaviour
    {
        [Header("Kit prefabs (filled by the AssetPreview builder; missing ones are skipped with a warning)")]
        public GameObject wallShort, wallTall, wallSection, wallCorner, wallDoorway, wallLow, pillar, crate, rockA, rockB;
        [Header("Characters (V2.3, shown in the scale row)")]
        public GameObject chrPlayer, chrSwarmer;
        [Header("Targets")]
        public GameObject enemyPrefab;

        private const int AreaCount = 9;
        private static readonly string[] AreaNames =
        {
            "1 Unobstructed shooting", "2 Short wall (1.25 m)", "3 Tall wall", "4 Low obstacle (flat shots pass)", "5 Crate, pillar, rocks",
            "6 Doorway", "7 Slalom (player collision)", "8 Enemy groups", "9 Scale & inspection row"
        };

        private PlayerController player;
        private WeaponController weapon;
        private PlayerEquipment equipment;
        private FollowCamera followCamera;
        private Camera cam;
        private Transform contentRoot;
        private readonly Vector3[] areaCenters = new Vector3[AreaCount];

        private int currentArea;
        private bool staticEnemies = true, showGrid = true, showShotLine = true, showHelp = true, showColliders;
        private bool inspecting;
        private bool inputBlockedByPanel;
        private int enemyCount;
        private float enemyCountTimer;
        private GeneratedAssetInfo hoverInfo;
        private string hoverName;

        // Inspection camera state
        private Vector3 pivot;
        private float yaw = 20f, pitch = 35f, dist = 14f;

        // Shot line
        private readonly List<ProjectileHit> hits = new List<ProjectileHit>(16);
        private Vector3 shotOrigin, shotMuzzle, shotEnd;
        private bool shotValid, shotHitsEnemy, shotHitsObstacle;
        private string shotLabel = "";
        private float shotRadius = 0.12f;

        private static Material glMaterial;

        private void Awake()
        {
            // Block saving as early as possible (before any Start/Update of the save controller can autosave).
            GameSaveController early = FindAnyObjectByType<GameSaveController>();
            if (early != null) early.BlockSavingForThisSession("AssetPreview test scene: saving and save deletion are switched off so your real save cannot be changed.");
            for (int i = 0; i < 5; i++) areaCenters[i] = new Vector3(-20f + 10f * i, 0f, -14f);
            areaCenters[5] = new Vector3(-10f, 0f, 4f);
            areaCenters[6] = new Vector3(0f, 0f, 4f);
            areaCenters[7] = new Vector3(10f, 0f, 4f);
            areaCenters[8] = new Vector3(0f, 0f, 21f);
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                weapon = player.GetComponent<WeaponController>();
                equipment = player.GetComponent<PlayerEquipment>();
                GameSaveController save = player.GetComponent<GameSaveController>();
                if (save != null) save.BlockSavingForThisSession("AssetPreview test scene: saving is switched off so your real save cannot be changed.");
            }
            else Debug.LogError("[AssetPreview] No PlayerController found in this scene.", this);

            cam = Camera.main;
            if (cam != null) followCamera = cam.GetComponent<FollowCamera>();
            Rebuild();
            Teleport(0);
            Debug.Log("[AssetPreview] Ready. Saving is blocked for this session. Numpad 1-9 = areas, Numpad / = help. Obstacle collision, accuracy and performance are NOT verified by this scene's existence; use the checklist in Docs/V2_2_ASSET_PIPELINE_TESTS.md.");
        }

        private void OnEnable() { RenderPipelineManager.endCameraRendering += OnEndCamera; }

        private void OnDisable()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            SetInspecting(false);
            SetPanelBlock(false);
        }

        // ------------------------------------------------------------------ content

        private void Rebuild()
        {
            if (contentRoot != null) Destroy(contentRoot.gameObject);
            foreach (Bullet b in FindObjectsByType<Bullet>()) Destroy(b.gameObject);
            contentRoot = new GameObject("_PreviewContent").transform;

            Vector3 c;
            // 1 Unobstructed
            c = areaCenters[0];
            Enemy(c + new Vector3(-3f, 0, 6f)); Enemy(c + new Vector3(0, 0, 10f)); Enemy(c + new Vector3(3f, 0, 14f));
            // 2 Short wall
            c = areaCenters[1];
            Place(wallShort, c + new Vector3(0, 0, 4f), 0f); Enemy(c + new Vector3(-1.5f, 0, 7f)); Enemy(c + new Vector3(1.5f, 0, 7f));
            // 3 Tall wall
            c = areaCenters[2];
            Place(wallTall, c + new Vector3(0, 0, 4f), 0f); Enemy(c + new Vector3(-1.5f, 0, 7f)); Enemy(c + new Vector3(1.5f, 0, 7f));
            // 4 Low obstacle
            c = areaCenters[3];
            Place(wallLow, c + new Vector3(0, 0, 4f), 0f); Enemy(c + new Vector3(-1.5f, 0, 7f)); Enemy(c + new Vector3(1.5f, 0, 7f));
            // 5 Crate / pillar / rocks
            c = areaCenters[4];
            Place(crate, c + new Vector3(-2.5f, 0, 4f), 15f); Place(pillar, c + new Vector3(2.5f, 0, 4f), 0f);
            Place(rockA, c + new Vector3(-4.5f, 0, 8f), 40f); Place(rockB, c + new Vector3(4.5f, 0, 8f), 200f);
            Enemy(c + new Vector3(-2.5f, 0, 7f)); Enemy(c + new Vector3(2.5f, 0, 7f)); Enemy(c + new Vector3(0, 0, 11f));
            // 6 Doorway (aligned and off-axis targets)
            c = areaCenters[5];
            Place(wallDoorway, c + new Vector3(0, 0, 5f), 0f);
            Enemy(c + new Vector3(0, 0, 9f)); Enemy(c + new Vector3(-3f, 0, 9f)); Enemy(c + new Vector3(3f, 0, 9f));
            // 7 Slalom
            c = areaCenters[6];
            Place(wallShort, c + new Vector3(-2f, 0, 3f), 0f); Place(wallShort, c + new Vector3(2f, 0, 7f), 0f); Place(wallShort, c + new Vector3(-2f, 0, 11f), 0f);
            Place(crate, c + new Vector3(3.5f, 0, 3f), 0f);
            Enemy(c + new Vector3(0, 0, 14f));
            // 8 Groups
            c = areaCenters[7];
            Place(wallSection, c + new Vector3(-3f, 0, 4f), 0f); Place(wallSection, c + new Vector3(3f, 0, 4f), 0f);
            for (int i = 0; i < 3; i++) { Enemy(c + new Vector3(-4f + i * 1.5f, 0, 7f)); Enemy(c + new Vector3(2f + i * 1.5f, 0, 7f)); }
            for (int i = 0; i < 5; i++) Enemy(c + new Vector3(-3f + i * 1.5f, 0, 12f));
            // 9 Scale row (all kit pieces side by side, 4.5 m apart) + 1.0 m / 1.8 m reference pole
            c = areaCenters[8];
            GameObject[] row = { wallShort, wallTall, wallSection, wallDoorway, wallLow, pillar, crate, rockA, rockB, wallCorner };
            for (int i = 0; i < row.Length; i++)
            {
                float yawDeg = row[i] == wallCorner ? 180f : 0f;
                Place(row[i], new Vector3(-20f + i * 4.5f, 0, c.z), yawDeg);
            }
            Pole(new Vector3(0f, 0f, c.z - 3f));
            Place(chrPlayer, new Vector3(-4f, 0f, c.z - 5f), 0f);      // production character models, idle animation, next to the 1.8 m pole
            Place(chrSwarmer, new Vector3(4f, 0f, c.z - 5f), 0f);
            ApplyEnemyMode();
        }

        private void Place(GameObject prefab, Vector3 pos, float yawDeg)
        {
            if (prefab == null) return;
            Instantiate(prefab, pos, Quaternion.Euler(0f, yawDeg, 0f), contentRoot);
        }

        private void Enemy(Vector3 pos)
        {
            if (enemyPrefab == null) return;
            GameObject e = Instantiate(enemyPrefab, pos + Vector3.up * 1f, Quaternion.identity, contentRoot);
            EnemyController ec = e.GetComponent<EnemyController>();
            if (ec != null) ec.enabled = !staticEnemies;   // disabled before Start: static dummies (Awake still gives them health)
        }

        private void Pole(Vector3 pos)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = "ScaleReferencePole(1.8m)";
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(contentRoot, false);
            p.transform.position = pos + Vector3.up * 0.9f;
            p.transform.localScale = new Vector3(0.1f, 1.8f, 0.1f);
            GameObject m = GameObject.CreatePrimitive(PrimitiveType.Cube);
            m.name = "ChestHeightMarker(1.0m)";
            Destroy(m.GetComponent<Collider>());
            m.transform.SetParent(contentRoot, false);
            m.transform.position = pos + Vector3.up * 1.0f;
            m.transform.localScale = new Vector3(0.5f, 0.04f, 0.04f);
        }

        private void ApplyEnemyMode()
        {
            if (contentRoot == null) return;
            foreach (EnemyController ec in contentRoot.GetComponentsInChildren<EnemyController>(true)) ec.enabled = !staticEnemies;
        }

        private void Teleport(int area)
        {
            currentArea = Mathf.Clamp(area, 0, AreaCount - 1);
            if (player == null) return;
            Vector3 c = areaCenters[currentArea];
            Vector3 pos = new Vector3(c.x, player.transform.position.y, c.z - 4.5f);
            if (currentArea == 8) pos.z = c.z - 5.5f;
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = pos;
            if (cc != null) cc.enabled = true;
            pivot = c + new Vector3(0f, 1f, 5f);
        }

        // ------------------------------------------------------------------ input and UI

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.numpad1Key.wasPressedThisFrame) Teleport(0);
                if (kb.numpad2Key.wasPressedThisFrame) Teleport(1);
                if (kb.numpad3Key.wasPressedThisFrame) Teleport(2);
                if (kb.numpad4Key.wasPressedThisFrame) Teleport(3);
                if (kb.numpad5Key.wasPressedThisFrame) Teleport(4);
                if (kb.numpad6Key.wasPressedThisFrame) Teleport(5);
                if (kb.numpad7Key.wasPressedThisFrame) Teleport(6);
                if (kb.numpad8Key.wasPressedThisFrame) Teleport(7);
                if (kb.numpad9Key.wasPressedThisFrame) Teleport(8);
                if (kb.numpad0Key.wasPressedThisFrame) SetInspecting(!inspecting);
                if (kb.numpadPeriodKey.wasPressedThisFrame) { Rebuild(); }
                if (kb.numpadPlusKey.wasPressedThisFrame) { staticEnemies = !staticEnemies; ApplyEnemyMode(); }
                if (kb.numpadMultiplyKey.wasPressedThisFrame) showGrid = !showGrid;
                if (kb.numpadMinusKey.wasPressedThisFrame) showShotLine = !showShotLine;
                if (kb.numpadDivideKey.wasPressedThisFrame) showHelp = !showHelp;
                if (kb.numpadEnterKey.wasPressedThisFrame) showColliders = !showColliders;
                if (inspecting && kb.homeKey.wasPressedThisFrame) { pivot = areaCenters[currentArea] + new Vector3(0, 1, 5); dist = 14f; }
            }

            if (inspecting && cam != null && mouse != null && !inputBlockedByPanel) UpdateInspectionCamera(mouse);

            enemyCountTimer -= Time.unscaledDeltaTime;
            if (enemyCountTimer <= 0f)
            {
                enemyCountTimer = 0.5f;
                enemyCount = FindObjectsByType<EnemyController>().Length;
            }

            UpdateHover(mouse);
            if (showShotLine) ComputeShot();
        }

        private void UpdateInspectionCamera(Mouse mouse)
        {
            Vector2 delta = mouse.delta.ReadValue();
            if (mouse.rightButton.isPressed) { yaw += delta.x * 0.2f; pitch = Mathf.Clamp(pitch - delta.y * 0.2f, 5f, 89f); }
            if (mouse.middleButton.isPressed)
            {
                Vector3 right = cam.transform.right, fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                pivot += (-right * delta.x - fwd * delta.y) * (dist * 0.002f);
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) dist = Mathf.Clamp(dist * (1f - Mathf.Sign(wheel) * 0.1f), 1.5f, 60f);
        }

        private void LateUpdate()
        {
            if (!inspecting || cam == null) return;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = pivot - rot * Vector3.forward * dist;
        }

        private void SetInspecting(bool on)
        {
            if (inspecting == on) return;
            inspecting = on;
            if (followCamera != null) followCamera.enabled = !on;
            if (player != null) { if (on) player.BlockInput(); else player.UnblockInput(); }
            if (on && cam != null)
            {
                Vector3 e = cam.transform.eulerAngles;
                yaw = e.y; pitch = Mathf.Clamp(e.x, 5f, 89f);
            }
        }

        private void SetPanelBlock(bool on)
        {
            if (inputBlockedByPanel == on) return;
            inputBlockedByPanel = on;
            if (player != null) { if (on) player.BlockInput(); else player.UnblockInput(); }
        }

        private void UpdateHover(Mouse mouse)
        {
            hoverInfo = null; hoverName = null;
            if (cam == null || mouse == null) return;
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (Physics.Raycast(ray, out RaycastHit h, 200f, ~0, QueryTriggerInteraction.Ignore))
            {
                hoverInfo = h.collider.GetComponentInParent<GeneratedAssetInfo>();
                hoverName = h.collider.name;
            }
        }

        private Rect panelRect;

        private void OnGUI()
        {
            panelRect = new Rect(Screen.width - 232f, 8f, 224f, 420f);
            Vector2 mp = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            Vector2 guiMouse = new Vector2(mp.x, Screen.height - mp.y);
            SetPanelBlock(panelRect.Contains(guiMouse));

            GUILayout.BeginArea(panelRect, GUI.skin.box);
            GUILayout.Label("AssetPreview (dev only)");
            for (int i = 0; i < AreaCount; i++) if (GUILayout.Button(AreaNames[i])) Teleport(i);
            if (GUILayout.Button("Reset (rebuild content)")) Rebuild();
            if (GUILayout.Button(inspecting ? "Inspection camera: ON" : "Inspection camera: off")) SetInspecting(!inspecting);
            if (GUILayout.Button(staticEnemies ? "Enemies: STATIC" : "Enemies: ACTIVE (walk through walls)")) { staticEnemies = !staticEnemies; ApplyEnemyMode(); }
            GUILayout.BeginHorizontal();
            showGrid = GUILayout.Toggle(showGrid, "Grid");
            showShotLine = GUILayout.Toggle(showShotLine, "Shot line");
            showColliders = GUILayout.Toggle(showColliders, "Colliders");
            GUILayout.EndHorizontal();
            showHelp = GUILayout.Toggle(showHelp, "Help / stats");
            GUILayout.EndArea();

            if (!showHelp) return;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ASSET PREVIEW  -  area: " + AreaNames[currentArea]);
            sb.AppendLine("Numpad 1-9 areas | 0 inspect cam | . reset | + static/active | * grid | - shot line | / help | Enter colliders");
            sb.AppendLine("Inspect cam: RMB orbit, MMB pan, wheel zoom, Home focus.  Saving is BLOCKED in this scene.");
            sb.AppendLine("Enemies alive: " + enemyCount + "   mode: " + (staticEnemies ? "static" : "active (no navigation: they walk through walls)"));
            if (equipment != null) sb.AppendLine("Weapon: " + (weapon != null && weapon.HasEquippedWeapon ? equipment.Definition.displayName : "NONE equipped (shot line needs a weapon)")
                + "   bullet path: " + (weapon != null ? weapon.BulletPath.ToString() : "?"));
            if (showShotLine) sb.AppendLine("Shot line: " + shotLabel);
            if (hoverInfo != null)
            {
                sb.AppendLine("--- " + hoverInfo.assetName + " (" + hoverInfo.assetId + ")");
                sb.AppendLine("tris " + hoverInfo.triangles + "   size " + hoverInfo.size.x.ToString("0.00") + " x " + hoverInfo.size.y.ToString("0.00") + " x " + hoverInfo.size.z.ToString("0.00") + " m");
                sb.AppendLine("blocks movement: " + hoverInfo.blocksMovement + "   stops chest-height shots: " + hoverInfo.blocksChestBand + "   " + hoverInfo.maintenance);
                sb.AppendLine("materials: " + (hoverInfo.materials != null ? string.Join(", ", hoverInfo.materials) : "-"));
            }
            else if (!string.IsNullOrEmpty(hoverName)) sb.AppendLine("under cursor: " + hoverName);
            GUI.Box(new Rect(8f, 8f, 760f, 20f + 16f * (sb.ToString().Split('\n').Length)), GUIContent.none);
            GUI.Label(new Rect(14f, 12f, 750f, 400f), sb.ToString());
        }

        // ------------------------------------------------------------------ shot-line preview (diagnostic, read-only)

        private void ComputeShot()
        {
            shotValid = false;
            if (weapon == null || !weapon.HasEquippedWeapon || player == null) { shotLabel = "no weapon equipped"; return; }
            weapon.GetShotPreview(out shotOrigin, out shotMuzzle, out Vector3 dir);
            WeaponStats stats = weapon.EffectiveStats;
            float range = (float)stats.Range;
            Bullet bp = equipment != null && equipment.Definition != null ? equipment.Definition.bulletPrefab : null;
            shotRadius = bp != null ? bp.Radius : 0.12f;

            // Same rules as Bullet.Update: the first sweep starts at the player's muzzle origin, the path then continues from the muzzle.
            Vector3 toMuzzle = shotMuzzle - shotOrigin;
            float lenA = toMuzzle.magnitude;
            hits.Clear();
            bool found = false;
            Vector3 segStart = shotOrigin;
            if (lenA > 1e-4f && ProjectileHitQuery.Query(shotOrigin, toMuzzle / lenA, lenA, shotRadius, player.transform, hits) > 0) found = true;
            if (!found)
            {
                segStart = shotMuzzle;
                found = ProjectileHitQuery.Query(shotMuzzle, dir, range, shotRadius, player.transform, hits) > 0;
            }
            shotValid = true;
            shotHitsEnemy = shotHitsObstacle = false;
            if (found)
            {
                ProjectileHit first = hits[0];
                shotEnd = first.point;
                if (first.IsObstacle) { shotHitsObstacle = true; shotLabel = "STOPPED by obstacle '" + first.collider.name + "' at " + first.distance.ToString("0.0") + " m"; }
                else { shotHitsEnemy = true; shotLabel = "HITS enemy '" + first.target.name + "' at " + first.distance.ToString("0.0") + " m"; }
            }
            else
            {
                shotEnd = shotMuzzle + dir * range;
                shotLabel = "nothing hit within range " + range.ToString("0") + " m (approximation of Bullet.cs sweep rules)";
            }
        }

        // ------------------------------------------------------------------ GL drawing

        private static void EnsureMaterial()
        {
            if (glMaterial != null) return;
            Shader sh = Shader.Find("Hidden/Internal-Colored");
            if (sh == null) return;
            glMaterial = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            glMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glMaterial.SetInt("_Cull", (int)CullMode.Off);
            glMaterial.SetInt("_ZWrite", 0);
            glMaterial.SetInt("_ZTest", (int)CompareFunction.Always);
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera != cam || camera == null) return;
            EnsureMaterial();
            if (glMaterial == null) return;
            GL.PushMatrix();
            glMaterial.SetPass(0);
            GL.Begin(GL.LINES);
            if (showGrid) DrawGrid();
            if (showColliders) DrawColliders();
            if (showShotLine && shotValid) DrawShot();
            GL.End();
            GL.PopMatrix();
        }

        private static void L(Vector3 a, Vector3 b, Color c) { GL.Color(c); GL.Vertex(a); GL.Vertex(b); }

        private void DrawGrid()
        {
            Vector3 c = areaCenters[currentArea];
            float y = 0.02f;
            Color minor = new Color(1f, 1f, 1f, 0.12f), major = new Color(1f, 0.9f, 0.3f, 0.35f);
            for (int i = -10; i <= 10; i++)
            {
                Color col = i % 5 == 0 ? major : minor;
                L(new Vector3(c.x + i, y, c.z - 6f), new Vector3(c.x + i, y, c.z + 14f), col);
            }
            for (int j = -6; j <= 14; j++)
            {
                Color col = j % 5 == 0 ? major : minor;
                L(new Vector3(c.x - 10f, y, c.z + j), new Vector3(c.x + 10f, y, c.z + j), col);
            }
            // 1 m rulers (vertical ticks at 1.0 m chest height and 1.8 m player height) at the area origin line
            Vector3 b = new Vector3(c.x - 10f, 0f, c.z);
            L(b, b + Vector3.up * 2f, Color.cyan);
            L(b + new Vector3(0, 1f, 0), b + new Vector3(1f, 1f, 0), Color.green);   // 1.0 m = chest-height projectile plane
            L(b + new Vector3(0, 1.8f, 0), b + new Vector3(1f, 1.8f, 0), Color.white); // 1.8 m = player height
        }

        private void DrawColliders()
        {
            if (contentRoot == null) return;
            Color col = new Color(0.2f, 1f, 0.4f, 0.8f);
            foreach (BoxCollider bc in contentRoot.GetComponentsInChildren<BoxCollider>())
            {
                Matrix4x4 m = bc.transform.localToWorldMatrix;
                Vector3 h = bc.size * 0.5f, ce = bc.center;
                Vector3[] p = new Vector3[8];
                for (int i = 0; i < 8; i++)
                    p[i] = m.MultiplyPoint3x4(ce + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z));
                int[] e = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 1, 3, 4, 6, 5, 7, 0, 4, 1, 5, 2, 6, 3, 7 };
                for (int k = 0; k < e.Length; k += 2) L(p[e[k]], p[e[k + 1]], col);
            }
        }

        private void DrawShot()
        {
            Color c = shotHitsEnemy ? new Color(0.2f, 1f, 0.3f) : shotHitsObstacle ? new Color(1f, 0.55f, 0.1f) : new Color(0.8f, 0.8f, 0.8f, 0.7f);
            L(shotOrigin, shotMuzzle, new Color(1f, 1f, 0f));
            L(shotMuzzle, shotEnd, c);
            // radius indication at the end: a small cross of the bullet radius
            float r = shotRadius;
            L(shotEnd + Vector3.left * r, shotEnd + Vector3.right * r, c);
            L(shotEnd + Vector3.back * r, shotEnd + Vector3.forward * r, c);
            L(shotEnd + Vector3.down * r, shotEnd + Vector3.up * r, c);
        }
    }
}
#endif
