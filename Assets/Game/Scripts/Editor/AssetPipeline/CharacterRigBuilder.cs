#if UNITY_EDITOR
using InfinityForge.Characters;
using UnityEditor;
using UnityEngine;

namespace InfinityForge.EditorTools.AssetPipeline
{
    /// <summary>
    /// Adds and configures the ProceduralCharacterAnimator on a freshly built character prefab (V2.3). The rig layout (which part is a leg,
    /// how far it swings) is data kept here per asset; the animator component then lives on the prefab and can be tuned in the Inspector.
    /// </summary>
    public static class CharacterRigBuilder
    {
        public static void Configure(GameObject root, GameObject visual, AssetSidecar side)
        {
            switch (side.name)
            {
                case "Chr_Player":
                    Build(root, visual, body: "Torso", head: "Head", tail: null,
                        bobbing: new[] { "Torso", "Head", "ArmUpperR", "ArmUpperL" },
                        limbs: new[] { L("LegR", 0f, 38f), L("LegL", 180f, 38f) },
                        stride: 1.9f, refSpeed: 6f, bob: 0.035f, lean: 5f, jitter: 0f);
                    BuildPlayerArms(root, visual);
                    break;
                case "Chr_Swarmer":
                case "Chr_Skitter":
                case "Chr_Brute":
                case "Chr_Spitter":
                case "Chr_Elder":
                case "Chr_Colossus":
                {
                    // same creature rig for every archetype; speed/stride scale with the model so heavy things stomp and small things scurry
                    float k = side.name == "Chr_Skitter" ? 0.62f : side.name == "Chr_Brute" ? 1.35f : side.name == "Chr_Spitter" ? 0.95f : side.name == "Chr_Elder" ? 1.25f : side.name == "Chr_Colossus" ? 2.2f : 1f;
                    float swing = side.name == "Chr_Skitter" ? 42f : side.name == "Chr_Brute" || side.name == "Chr_Colossus" ? 24f : 32f;
                    Build(root, visual, body: "Body", head: "Head", tail: "Tail",
                        bobbing: new[] { "Body", "Head", "Tail" },
                        limbs: new[] { L("LegFR", 0f, swing), L("LegBL", 0f, swing), L("LegFL", 180f, swing), L("LegBR", 180f, swing) },
                        stride: 1.3f * k, refSpeed: 3f, bob: 0.05f * k, lean: side.name == "Chr_Colossus" ? 4f : 8f, jitter: side.name == "Chr_Swarmer" ? 0.06f : 0.03f);
                    break;
                }
                default:
                    if (side.name.StartsWith("Chr_") && side.name.Split('_').Length == 3)
                    {
                        // Phase 11 dimension variant Chr_<Key>_<Species>: same rig as the Grasslands creature of that species
                        string sp = side.name.Substring(side.name.LastIndexOf('_') + 1);
                        float dk = sp == "Skitter" ? 0.62f : sp == "Brute" ? 1.35f : sp == "Spitter" ? 0.95f : sp == "Elder" ? 1.25f : sp == "Colossus" ? 2.2f : 1f;
                        float dswing = sp == "Skitter" ? 42f : sp == "Brute" || sp == "Colossus" ? 24f : 32f;
                        Build(root, visual, body: "Body", head: "Head", tail: "Tail",
                            bobbing: new[] { "Body", "Head", "Tail" },
                            limbs: new[] { L("LegFR", 0f, dswing), L("LegBL", 0f, dswing), L("LegFL", 180f, dswing), L("LegBR", 180f, dswing) },
                            stride: 1.3f * dk, refSpeed: 3f, bob: 0.05f * dk, lean: sp == "Colossus" ? 4f : 8f, jitter: 0.03f);
                        break;
                    }
                    Debug.LogWarning("[AssetPipeline] No rig layout defined for " + side.name + " (tag 'procedural-animation'); add one in CharacterRigBuilder.");
                    break;
            }
        }

        private static readonly string[][] AttachmentParents =
        {
            new[] { "ATT_WeaponMount", "Torso" }, new[] { "ATT_WeaponBack", "Torso" }, new[] { "ATT_HolsterR", "Torso" }, new[] { "ATT_HolsterL", "Torso" },
            new[] { "ATT_Back", "Torso" }, new[] { "ATT_Chest", "Torso" }, new[] { "ATT_ShoulderR", "Torso" }, new[] { "ATT_ShoulderL", "Torso" },
            new[] { "ATT_HipR", "Torso" }, new[] { "ATT_HipL", "Torso" }, new[] { "ATT_HeadTop", "Head" }, new[] { "ATT_Visor", "Head" },
            new[] { "ATT_PalmR", "ArmLowerR" }, new[] { "ATT_PalmL", "ArmLowerL" },
        };

        /// <summary>Player arms (V4/V5): moves the equipment attachment empties under the part they belong to (so they bob, lean and animate with it,
        /// keeping their world position), and wires the two-bone arm IK. ATT_Muzzle stays on the root: it documents the authoritative projectile origin.</summary>
        private static void BuildPlayerArms(GameObject root, GameObject visual)
        {
            Transform vt = visual.transform;
            foreach (string[] pair in AttachmentParents)
            {
                Transform att = Find(root.transform, pair[0]);
                Transform parent = Find(vt, pair[1]);
                if (att != null && parent != null) att.SetParent(parent, true);
                else Debug.LogWarning("[AssetPipeline] rig: attachment '" + pair[0] + "' or part '" + pair[1] + "' not found in " + root.name);
            }

            var ik = root.GetComponent<InfinityForge.Characters.CharacterArmIK>();
            if (ik == null) ik = root.AddComponent<InfinityForge.Characters.CharacterArmIK>();
            var so = new SerializedObject(ik);
            SetArm(so, "right", Find(vt, "ArmUpperR"), Find(vt, "ArmLowerR"), Find(root.transform, "ATT_PalmR"), new Vector3(0.35f, -1f, -0.25f));
            SetArm(so, "left", Find(vt, "ArmUpperL"), Find(vt, "ArmLowerL"), Find(root.transform, "ATT_PalmL"), new Vector3(-0.35f, -1f, -0.25f));
            so.FindProperty("weaponMount").objectReferenceValue = Find(root.transform, "ATT_WeaponMount");
            so.FindProperty("referencePart").objectReferenceValue = Find(vt, "Torso");
            Transform torso = Find(vt, "Torso");
            so.FindProperty("visibilityRenderer").objectReferenceValue = torso != null ? torso.GetComponent<Renderer>() : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArm(SerializedObject so, string field, Transform upper, Transform lower, Transform palm, Vector3 pole)
        {
            SerializedProperty a = so.FindProperty(field);
            a.FindPropertyRelative("upper").objectReferenceValue = upper;
            a.FindPropertyRelative("lower").objectReferenceValue = lower;
            a.FindPropertyRelative("palm").objectReferenceValue = palm;
            a.FindPropertyRelative("pole").vector3Value = pole;
        }

        private struct LimbDef { public string name; public float phase, swing; }
        private static LimbDef L(string name, float phase, float swing) { return new LimbDef { name = name, phase = phase, swing = swing }; }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { Transform r = Find(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        private static void Build(GameObject root, GameObject visual, string body, string head, string tail, string[] bobbing, LimbDef[] limbs,
                                  float stride, float refSpeed, float bob, float lean, float jitter)
        {
            var anim = root.GetComponent<ProceduralCharacterAnimator>();
            if (anim == null) anim = root.AddComponent<ProceduralCharacterAnimator>();
            var so = new SerializedObject(anim);
            Transform vt = visual.transform;

            Transform bodyT = Find(vt, body);
            so.FindProperty("body").objectReferenceValue = bodyT;
            so.FindProperty("head").objectReferenceValue = Find(vt, head);
            so.FindProperty("tail").objectReferenceValue = tail != null ? Find(vt, tail) : null;

            SerializedProperty bp = so.FindProperty("bobbing");
            bp.arraySize = bobbing.Length;
            for (int i = 0; i < bobbing.Length; i++)
            {
                Transform t = Find(vt, bobbing[i]);
                bp.GetArrayElementAtIndex(i).objectReferenceValue = t;
                if (t == null) Debug.LogWarning("[AssetPipeline] rig: part '" + bobbing[i] + "' not found in " + root.name);
            }

            SerializedProperty lp = so.FindProperty("limbs");
            lp.arraySize = limbs.Length;
            for (int i = 0; i < limbs.Length; i++)
            {
                SerializedProperty e = lp.GetArrayElementAtIndex(i);
                Transform t = Find(vt, limbs[i].name);
                e.FindPropertyRelative("joint").objectReferenceValue = t;
                e.FindPropertyRelative("phaseDegrees").floatValue = limbs[i].phase;
                e.FindPropertyRelative("swingDegrees").floatValue = limbs[i].swing;
                e.FindPropertyRelative("axis").vector3Value = Vector3.right;
                if (t == null) Debug.LogWarning("[AssetPipeline] rig: limb '" + limbs[i].name + "' not found in " + root.name);
            }

            Renderer vr = bodyT != null ? bodyT.GetComponent<Renderer>() : null;
            so.FindProperty("visibilityRenderer").objectReferenceValue = vr;
            so.FindProperty("strideLength").floatValue = stride;
            so.FindProperty("referenceSpeed").floatValue = refSpeed;
            so.FindProperty("bobHeight").floatValue = bob;
            so.FindProperty("leanDegrees").floatValue = lean;
            so.FindProperty("scaleJitter").floatValue = jitter;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
