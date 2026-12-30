using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Extended
{
    /// <summary>
    /// Modular armour on the player model (Phase 11). Equipped helmet, chestplate, gloves, leggings and boots each add a low-poly shell to the matching
    /// animated body part of the player prefab (Chr_Player: Head, Torso, ArmLowerR/L, LegR/L), so equipment is visible and moves with the animation.
    /// Set pieces use the set colour and a set-specific silhouette; standard armour is plain steel with the rarity colour as trim. Pieces are built from
    /// primitive shapes in code (no imported art); the part-local offsets come from the Chr_Player model (SourceAssets/Blender/lib/kit_chr.py).
    /// The player visual is found by name (Visual_ProductionPlayer) and the component rebuilds only when the equipped set of items changes.
    /// NOT yet verified in the Editor: needs a visual check of offsets against the real model.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerArmorVisuals : MonoBehaviour
    {
        private const string VisualName = "Visual_ProductionPlayer";
        private readonly List<GameObject> built = new List<GameObject>();
        private string signature = "?";
        private float timer;
        private Transform visual;
        private Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<PlayerArmorVisuals>() != null) return;
            if (FindAnyObjectByType<InfinityForge.Player.PlayerController>() == null) return;
            new GameObject("PlayerArmorVisuals").AddComponent<PlayerArmorVisuals>();
        }

        private void Update()
        {
            timer -= Time.unscaledDeltaTime; if (timer > 0f) return; timer = 0.4f;
            if (visual == null)
            {
                var pc = FindAnyObjectByType<InfinityForge.Player.PlayerController>();
                if (pc == null) return;
                visual = pc.transform.Find(VisualName);
                if (visual == null) return;
                var r = visual.GetComponentInChildren<Renderer>(); material = r != null ? r.sharedMaterial : null;
            }
            string sig = Signature();
            if (sig == signature) return;
            signature = sig; Rebuild();
        }

        private static readonly GearSlot[] Slots = { GearSlot.Helmet, GearSlot.Chestplate, GearSlot.Gloves, GearSlot.Leggings, GearSlot.Boots };

        private static string Signature()
        {
            var sb = new System.Text.StringBuilder();
            foreach (GearSlot s in Slots) { GearInstance g = ExtendedRuntime.Gear.Equipped(s); sb.Append(g != null ? g.DefinitionId + ":" + (int)g.Rarity : "-").Append('|'); }
            return sb.ToString();
        }

        private void Rebuild()
        {
            for (int i = 0; i < built.Count; i++) if (built[i] != null) Destroy(built[i]);
            built.Clear();
            if (visual == null) return;
            foreach (GearSlot s in Slots)
            {
                GearInstance g = ExtendedRuntime.Gear.Equipped(s); if (g == null) continue;
                GearDef def = g.Definition; if (def == null) continue;
                Color main, trim; int style = 0;
                Color rc = ExtendedUi.RarityColor(g.Rarity);
                if (def.setId != null && GearCatalog.TryGetSet(def.setId, out GearSetDef gset)) { main = gset.color; trim = Color.Lerp(gset.color, rc, 0.55f); style = Mathf.Abs(Hash(gset.id)) % 4; }
                else { main = new Color(0.52f, 0.55f, 0.60f); trim = rc; }
                switch (s)
                {
                    case GearSlot.Helmet: Helmet(main, trim, style); break;
                    case GearSlot.Chestplate: Chest(main, trim, style); break;
                    case GearSlot.Gloves: Gloves(main, trim); break;
                    case GearSlot.Leggings: Legs(main, trim); break;
                    case GearSlot.Boots: Boots(main, trim); break;
                }
            }
        }

        private static int Hash(string s) { int h = 17; for (int i = 0; i < s.Length; i++) h = h * 31 + s[i]; return h; }

        // part pivots of Chr_Player (model space), used to convert model-space positions into part-local ones
        private static readonly Vector3 HeadPivot = new Vector3(0f, 1.56f, 0f), TorsoPivot = new Vector3(0f, 1.0f, 0f), ElbowR = new Vector3(0.403f, 1.131f, 0.148f), LegPivot = new Vector3(0.11f, 0.92f, 0f);

        private Transform Part(string name) { return FindDeep(visual, name); }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i); if (c.name == name) return c;
                Transform d = FindDeep(c, name); if (d != null) return d;
            }
            return null;
        }

        private void Block(string part, Vector3 pivot, Vector3 centreModel, Vector3 size, Color c, float yaw = 0f, PrimitiveType type = PrimitiveType.Cube)
        {
            Transform p = Part(part); if (p == null) return;
            GameObject g = GameObject.CreatePrimitive(type); g.name = "Armor_" + part;
            Collider col = g.GetComponent<Collider>(); if (col != null) Destroy(col);
            g.transform.SetParent(p, false); g.transform.localPosition = centreModel - pivot; g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = size;
            Renderer r = g.GetComponent<Renderer>(); if (material != null) r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock(); r.GetPropertyBlock(block); block.SetColor("_BaseColor", c); block.SetColor("_Color", c); r.SetPropertyBlock(block);
            built.Add(g);
        }

        private void Helmet(Color m, Color t, int style)
        {
            Block("Head", HeadPivot, new Vector3(0f, 1.69f, 0f), new Vector3(0.40f, 0.30f, 0.40f), m);                    // shell over the original helmet
            Block("Head", HeadPivot, new Vector3(0f, 1.66f, 0.17f), new Vector3(0.30f, 0.06f, 0.08f), t);                  // brow trim
            if (style == 0) Block("Head", HeadPivot, new Vector3(0f, 1.90f, -0.02f), new Vector3(0.06f, 0.16f, 0.30f), t);  // crest
            else if (style == 1) { Block("Head", HeadPivot, new Vector3(0.19f, 1.86f, 0f), new Vector3(0.06f, 0.20f, 0.06f), t); Block("Head", HeadPivot, new Vector3(-0.19f, 1.86f, 0f), new Vector3(0.06f, 0.20f, 0.06f), t); }   // horns
            else if (style == 2) Block("Head", HeadPivot, new Vector3(0f, 1.83f, 0f), new Vector3(0.20f, 0.06f, 0.20f), t); // flat cap
            else Block("Head", HeadPivot, new Vector3(0f, 1.62f, -0.18f), new Vector3(0.36f, 0.20f, 0.06f), t);            // neck guard
        }

        private void Chest(Color m, Color t, int style)
        {
            Block("Torso", TorsoPivot, new Vector3(0f, 1.27f, 0.02f), new Vector3(0.58f, 0.46f, 0.38f), m);                  // breastplate
            Block("Torso", TorsoPivot, new Vector3(0f, 1.27f, 0.215f), new Vector3(0.14f, 0.36f, 0.04f), t);                  // front stripe
            float sw = style == 1 ? 0.34f : 0.28f;
            Block("Torso", TorsoPivot, new Vector3(0.42f, 1.60f, 0f), new Vector3(sw, 0.12f, 0.30f), m);                      // shoulder plates
            Block("Torso", TorsoPivot, new Vector3(-0.42f, 1.60f, 0f), new Vector3(sw, 0.12f, 0.30f), m);
            if (style == 2 || style == 3) { Block("Torso", TorsoPivot, new Vector3(0.42f, 1.70f, 0f), new Vector3(0.06f, 0.14f, 0.06f), t); Block("Torso", TorsoPivot, new Vector3(-0.42f, 1.70f, 0f), new Vector3(0.06f, 0.14f, 0.06f), t); }  // shoulder spikes
        }

        private void Gloves(Color m, Color t)
        {
            Block("ArmLowerR", ElbowR, new Vector3(0.196f, 1.154f, 0.52f), new Vector3(0.14f, 0.13f, 0.20f), m);
            Block("ArmLowerL", new Vector3(-ElbowR.x, ElbowR.y, ElbowR.z), new Vector3(-0.196f, 1.154f, 0.52f), new Vector3(0.14f, 0.13f, 0.20f), m);
            Block("ArmLowerR", ElbowR, new Vector3(0.20f, 1.16f, 0.37f), new Vector3(0.15f, 0.15f, 0.06f), t);
            Block("ArmLowerL", new Vector3(-ElbowR.x, ElbowR.y, ElbowR.z), new Vector3(-0.20f, 1.16f, 0.37f), new Vector3(0.15f, 0.15f, 0.06f), t);
        }

        private void Legs(Color m, Color t)
        {
            foreach (int sg in new[] { 1, -1 })
            {
                string part = sg > 0 ? "LegR" : "LegL"; Vector3 piv = new Vector3(sg * LegPivot.x, LegPivot.y, LegPivot.z);
                Block(part, piv, new Vector3(sg * 0.11f, 0.74f, 0.02f), new Vector3(0.22f, 0.34f, 0.24f), m);                // thigh guard
                Block(part, piv, new Vector3(sg * 0.11f, 0.50f, 0.09f), new Vector3(0.18f, 0.12f, 0.08f), t);                // knee
                Block(part, piv, new Vector3(sg * 0.11f, 0.30f, 0.05f), new Vector3(0.18f, 0.26f, 0.19f), m);                // shin guard
            }
        }

        private void Boots(Color m, Color t)
        {
            foreach (int sg in new[] { 1, -1 })
            {
                string part = sg > 0 ? "LegR" : "LegL"; Vector3 piv = new Vector3(sg * LegPivot.x, LegPivot.y, LegPivot.z);
                Block(part, piv, new Vector3(sg * 0.11f, 0.07f, 0.06f), new Vector3(0.20f, 0.15f, 0.40f), m);
                Block(part, piv, new Vector3(sg * 0.11f, 0.16f, 0.0f), new Vector3(0.20f, 0.06f, 0.24f), t);
            }
        }
    }
}
