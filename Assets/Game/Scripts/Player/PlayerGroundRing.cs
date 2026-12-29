using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>
    /// Thin ring on the ground around the player (Task V2.4), approved in the Camera Lab: cyan, 50% opacity, 2.4 m.
    /// Purely visual (no collider, no shadows). Colour, opacity, size and visibility are public so the future Camera &amp; Combat
    /// settings page can drive them; defaults are the approved values. Put it on the Player object.
    /// </summary>
    public class PlayerGroundRing : MonoBehaviour
    {
        public static readonly Color DefaultColor = new Color(0.3f, 0.85f, 1f);
        public const float DefaultOpacity = 0.5f;
        public const float DefaultSize = 2.4f;

        [SerializeField] private bool ringVisible = true;
        [SerializeField] private Color ringColor = new Color(0.3f, 0.85f, 1f);
        [Range(0f, 1f)] [SerializeField] private float opacity = DefaultOpacity;
        [Tooltip("Outer diameter in metres.")]
        [Range(0.5f, 6f)] [SerializeField] private float size = DefaultSize;
        [Tooltip("Transparent material (Sprites/Default based). Created by the V2.4 editor tool; if empty a fallback is built at runtime.")]
        [SerializeField] private Material ringMaterial;

        [System.NonSerialized] private Transform ring;
        [System.NonSerialized] private Material runtimeMaterial;
        [System.NonSerialized] private CharacterController controller;

        public bool Visible { get { return ringVisible; } set { ringVisible = value; } }
        public Color RingColor { get { return ringColor; } set { ringColor = value; } }
        public float Opacity { get { return opacity; } set { opacity = Mathf.Clamp01(value); } }
        public float Size { get { return size; } set { size = Mathf.Clamp(value, 0.5f, 6f); } }

        public void ResetToDefaults()
        {
            ringVisible = true; ringColor = DefaultColor; opacity = DefaultOpacity; size = DefaultSize;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Build();
        }

        private void OnDestroy()
        {
            if (ring != null) Destroy(ring.gameObject);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        private void OnEnable() { if (ring != null) ring.gameObject.SetActive(ringVisible); }
        private void OnDisable() { if (ring != null) ring.gameObject.SetActive(false); }

        private void LateUpdate()
        {
            if (ring == null) return;
            if (ring.gameObject.activeSelf != ringVisible) ring.gameObject.SetActive(ringVisible);
            if (!ringVisible) return;

            float groundY = transform.position.y;
            if (controller != null) groundY += controller.center.y - controller.height * 0.5f;
            ring.position = new Vector3(transform.position.x, groundY + 0.04f, transform.position.z);
            ring.localScale = new Vector3(size, 1f, size);
            Color c = new Color(ringColor.r, ringColor.g, ringColor.b, opacity);
            Material m = ring.GetComponent<MeshRenderer>().sharedMaterial;
            if (m != null)
            {
                if (m.HasProperty("_Color")) m.color = c;
                else if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            }
        }

        private void Build()
        {
            const int segs = 56;
            Vector3[] v = new Vector3[segs * 2];
            int[] t = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = i / (float)segs * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v[i * 2] = d * 0.5f;
                v[i * 2 + 1] = d * 0.45f;
            }
            for (int i = 0; i < segs; i++)
            {
                int o0 = i * 2, i0 = i * 2 + 1, o1 = ((i + 1) % segs) * 2, i1 = ((i + 1) % segs) * 2 + 1;
                int k = i * 6;
                t[k] = o0; t[k + 1] = i0; t[k + 2] = o1;
                t[k + 3] = i0; t[k + 4] = i1; t[k + 5] = o1;
            }
            Mesh mesh = new Mesh { name = "PlayerGroundRing" };
            mesh.vertices = v; mesh.triangles = t; mesh.RecalculateNormals(); mesh.RecalculateBounds();

            Material mat = ringMaterial;
            if (mat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) { Debug.LogWarning("[PlayerGroundRing] No ring material and Sprites/Default not found: ring disabled.", this); return; }
                runtimeMaterial = new Material(sh) { name = "PlayerGroundRing (runtime)" };
                mat = runtimeMaterial;
            }
            else
            {
                runtimeMaterial = new Material(ringMaterial) { name = ringMaterial.name + " (instance)" };
                mat = runtimeMaterial;
            }

            // Not a child of the player: it must not rotate with the aim direction.
            GameObject go = new GameObject("Player Ground Ring");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            ring = go.transform;
            ring.gameObject.SetActive(ringVisible);
        }
    }
}
