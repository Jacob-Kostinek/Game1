using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.RangeView
{
    /// <summary>
    /// The static dressing of the Range View room (V6-V8): lane dividers, back and side walls, overhead trusses with at most two real lights,
    /// machinery bays, the weapon rack for unassigned weapons and the empty expansion bay. Everything is pooled by prefab and only
    /// re-arranged when the visible page changes, so nothing is created per frame. Purely visual: no colliders, nothing is saved.
    /// </summary>
    public sealed class RangeFacilityVisuals
    {
        public const float PadZ = 0.8f;
        private const float WallInset = 3.6f;

        private readonly RangeFacilityKit kit;
        private readonly Transform root;
        private readonly Dictionary<GameObject, List<GameObject>> pool = new Dictionary<GameObject, List<GameObject>>();
        private readonly Dictionary<GameObject, int> used = new Dictionary<GameObject, int>();
        private readonly Dictionary<GameObject, Vector3> sizes = new Dictionary<GameObject, Vector3>();
        private readonly List<Transform> fans = new List<Transform>();
        private readonly List<Transform> rackSlots = new List<Transform>();
        private readonly Light[] lights = new Light[2];

        private float expansionX;

        public RangeFacilityVisuals(RangeFacilityKit kit, Transform parent)
        {
            this.kit = kit;
            var go = new GameObject("FacilityDressing");
            go.transform.SetParent(parent, false);
            root = go.transform;
            if (kit.useLights)
                for (int i = 0; i < lights.Length; i++)
                {
                    var l = new GameObject("FacilityLight" + (i + 1));
                    l.transform.SetParent(root, false);
                    Light light = l.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.shadows = LightShadows.None;
                    light.color = i == 0 ? new Color(1f, 0.90f, 0.74f) : new Color(0.74f, 0.88f, 1f);
                    lights[i] = light;
                }
        }

        /// <summary>The weapon rack's four attachment points (valid after Layout; empty when there is no rack).</summary>
        public IReadOnlyList<Transform> RackSlots { get { return rackSlots; } }

        /// <summary>The expansion bay's world-local x (valid after Layout), or NaN when none is shown.</summary>
        public float ExpansionX { get { return expansionX; } }

        /// <summary>Total width the room needs on each side of the lanes (used to frame the camera).</summary>
        public static float SideRoom { get { return WallInset + 0.4f; } }

        /// <summary>Arranges the room for <paramref name="lanes"/> visible lanes. Cheap: pooled objects are only moved and switched on/off.</summary>
        public void Layout(int lanes, float spacing, float length, bool showExpansion, bool showRack)
        {
            ResetUsed();
            fans.Clear();
            rackSlots.Clear();
            expansionX = float.NaN;

            lanes = Mathf.Max(1, lanes);
            float half = lanes * spacing * 0.5f;
            float lengthScale = length / 16f;

            // lane dividers
            for (int k = 0; k <= lanes; k++)
                Place(kit.laneDivider, new Vector3((k - lanes * 0.5f) * spacing, 0f, length * 0.5f), 0f, new Vector3(1f, 1f, lengthScale));

            // hazard strips at the front edge of every lane
            for (int i = 0; i < lanes; i++)
                Place(kit.hazardStrip, new Vector3((i - (lanes - 1) * 0.5f) * spacing, 0f, -0.25f), 0f, Vector3.one);

            // overhead trusses. The camera looks down from the front, so a truss over the lanes would hide robots and targets:
            // the two rows hang in front of the pads and behind the targets, where they frame the view instead of blocking it.
            for (int row = 0; row < 2; row++)
            {
                float trussZ = row == 0 ? -3.2f : length - 0.4f;
                for (int i = 0; i < lanes; i++)
                    Place(kit.truss, new Vector3((i - (lanes - 1) * 0.5f) * spacing, 0f, trussZ), 0f, Vector3.one);

                // the two real lights sit over the middle of the lanes (a light has no mesh to get in the way)
                float lightZ = length * (row == 0 ? 0.30f : 0.75f);
                if (lights[row] != null)
                {
                    lights[row].transform.localPosition = new Vector3(0f, 3.9f, lightZ);
                    lights[row].range = Mathf.Max(8f, half + length * 0.6f);
                    lights[row].intensity = kit.lightIntensity;
                    lights[row].enabled = kit.lightIntensity > 0.01f;
                }
            }

            // back wall, pipes and cables along it
            float wallZ = length + 0.4f;
            float roomHalf = half + WallInset;
            Tile(kit.wallBack, -roomHalf, roomHalf, wallZ, 0f, 0f);
            Tile(kit.pipeRun, -half - 0.5f, half + 0.5f, wallZ - 0.35f, 0f, 0f);
            Tile(kit.cableBundle, -half, half, wallZ - 0.2f, 0f, 0f);

            // side walls
            float sideLen = Mathf.Max(4f, MeasureAlongX(kit.wallSide));
            int segs = Mathf.Max(1, Mathf.CeilToInt((length + 0.6f) / sideLen));
            for (int s = 0; s < segs; s++)
            {
                float z = (s + 0.5f) * sideLen - 0.3f;
                Place(kit.wallSide, new Vector3(-roomHalf, 0f, z), 270f, Vector3.one);
                Place(kit.wallSide, new Vector3(roomHalf, 0f, z), 90f, Vector3.one);
            }

            // machinery bay on the left, console / rack bay on the right
            float bay = half + 1.9f;
            PlaceMachine(kit.generator, new Vector3(-bay, 0f, 3.6f), 270f);
            PlaceMachine(kit.compressor, new Vector3(-bay, 0f, 8.6f), 270f);
            Place(kit.crate, new Vector3(-bay - 0.3f, 0f, 12.0f), 270f, Vector3.one);
            Place(kit.crate, new Vector3(-bay - 0.3f, 0f, 13.2f), 250f, Vector3.one);
            Place(kit.barrel, new Vector3(-bay + 0.2f, 0f, 11.6f), 0f, Vector3.one);
            Place(kit.console, new Vector3(bay, 0f, 5.2f), 90f, Vector3.one);
            Place(kit.floorPlain, new Vector3(-bay, -0.01f, 8f), 0f, new Vector3(0.65f, 1f, 2.6f));
            Place(kit.floorPlain, new Vector3(bay, -0.01f, 8f), 0f, new Vector3(0.65f, 1f, 2.6f));

            if (showRack && kit.weaponRack != null)
            {
                GameObject rack = Place(kit.weaponRack, new Vector3(roomHalf - 0.3f, 0f, 10.0f), 90f, Vector3.one);
                if (rack != null)
                    for (int i = 1; i <= 4; i++)
                    {
                        Transform slot = FindDeep(rack.transform, "ATT_Slot" + i);
                        if (slot != null) rackSlots.Add(slot);
                    }
            }

            if (showExpansion && kit.expansionBay != null)
            {
                expansionX = half + 1.5f;
                Place(kit.expansionBay, new Vector3(expansionX, 0f, PadZ), 0f, Vector3.one);
            }

            Trim();
        }

        /// <summary>Spins the generator fans. Call once per frame while the view is visible.</summary>
        public void Tick(float dt, bool reducedMotion)
        {
            if (reducedMotion) return;
            for (int i = 0; i < fans.Count; i++)
                if (fans[i] != null) fans[i].Rotate(0f, 0f, 160f * dt, Space.Self);
        }

        public void SetActive(bool on) { if (root != null) root.gameObject.SetActive(on); }

        // ------------------------------------------------------------------

        private void PlaceMachine(GameObject prefab, Vector3 pos, float yaw)
        {
            GameObject g = Place(prefab, pos, yaw, Vector3.one);
            if (g == null) return;
            Transform fan = FindDeep(g.transform, "Fan");
            if (fan != null) fans.Add(fan);
        }

        /// <summary>Lays pieces of one prefab edge to edge from x0 to x1 (pieces are 3 to 6 m wide; the last one may overhang a little behind the wall).</summary>
        private void Tile(GameObject prefab, float x0, float x1, float z, float yaw, float y)
        {
            if (prefab == null) return;
            float w = Mathf.Max(1f, MeasureAlongX(prefab));
            int n = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / w));
            float start = (x0 + x1) * 0.5f - n * w * 0.5f + w * 0.5f;
            for (int i = 0; i < n; i++) Place(prefab, new Vector3(start + i * w, y, z), yaw, Vector3.one);
        }

        private float MeasureAlongX(GameObject prefab)
        {
            if (prefab == null) return 4f;
            Vector3 size;
            if (!sizes.TryGetValue(prefab, out size))
            {
                // measure the prefab asset itself: its renderers' mesh bounds (no instance needed)
                Bounds b = new Bounds(Vector3.zero, Vector3.zero);
                bool any = false;
                foreach (MeshFilter mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    Bounds mb = mf.sharedMesh.bounds;
                    Vector3 c = prefab.transform.InverseTransformPoint(mf.transform.TransformPoint(mb.center));
                    Vector3 e = mb.extents;
                    Bounds wb = new Bounds(c, e * 2f);
                    if (!any) { b = wb; any = true; } else b.Encapsulate(wb);
                }
                size = any ? b.size : new Vector3(4f, 1f, 1f);
                sizes[prefab] = size;
            }
            return size.x;
        }

        private GameObject Place(GameObject prefab, Vector3 pos, float yaw, Vector3 scale)
        {
            if (prefab == null) return null;
            List<GameObject> list;
            if (!pool.TryGetValue(prefab, out list)) { list = new List<GameObject>(); pool[prefab] = list; used[prefab] = 0; }
            int index = used[prefab];
            GameObject go;
            if (index < list.Count) go = list[index];
            else
            {
                go = Object.Instantiate(prefab, root);
                list.Add(go);
            }
            used[prefab] = index + 1;
            Transform t = go.transform;
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localScale = scale;
            if (!go.activeSelf) go.SetActive(true);
            return go;
        }

        private void ResetUsed()
        {
            var keys = new List<GameObject>(used.Keys);
            for (int i = 0; i < keys.Count; i++) used[keys[i]] = 0;
        }

        /// <summary>Switches off pooled objects that this layout did not use.</summary>
        private void Trim()
        {
            foreach (var kv in pool)
            {
                int u = used[kv.Key];
                for (int i = u; i < kv.Value.Count; i++)
                    if (kv.Value[i] != null && kv.Value[i].activeSelf) kv.Value[i].SetActive(false);
            }
        }

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
