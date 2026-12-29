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
                        bobbing: new[] { "Torso", "Head", "ArmR", "ArmL", "WeaponPlaceholder" },
                        limbs: new[] { L("LegR", 0f, 38f), L("LegL", 180f, 38f) },
                        stride: 1.9f, refSpeed: 6f, bob: 0.035f, lean: 5f, jitter: 0f);
                    break;
                case "Chr_Swarmer":
                    Build(root, visual, body: "Body", head: "Head", tail: "Tail",
                        bobbing: new[] { "Body", "Head", "Tail" },
                        limbs: new[] { L("LegFR", 0f, 32f), L("LegBL", 0f, 32f), L("LegFL", 180f, 32f), L("LegBR", 180f, 32f) },
                        stride: 1.3f, refSpeed: 3f, bob: 0.05f, lean: 8f, jitter: 0.06f);
                    break;
                default:
                    Debug.LogWarning("[AssetPipeline] No rig layout defined for " + side.name + " (tag 'procedural-animation'); add one in CharacterRigBuilder.");
                    break;
            }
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
