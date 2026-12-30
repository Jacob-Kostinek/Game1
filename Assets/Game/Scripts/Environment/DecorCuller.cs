using System.Collections.Generic;
using InfinityForge.Player;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// Switches off small decorative pieces (grass, flowers, small bushes, small rocks, stumps) that are far from the player (V6-V8 revision), so a big arena
    /// never draws more small meshes than the screen can use. Unity's frustum culling already skips everything off screen; this adds a distance limit for
    /// zoomed-out cameras and shadow casting. A slow timer (4 Hz) checks all registered pieces in one pass; nothing is allocated after the first frame.
    /// Large pieces (trees, rocks, ruins, boundaries) and ground pieces are never touched, and colliders are never touched. Presentation only.
    /// </summary>
    public sealed class DecorCuller : MonoBehaviour
    {
        private const float TickSeconds = 0.25f;
        private const float MaxDecorSize = 3f;

        private sealed class Piece
        {
            public Vector3 position;
            public Renderer[] renderers;
            public bool shown = true;
        }

        [System.NonSerialized] private readonly List<Piece> pieces = new List<Piece>(512);
        [System.NonSerialized] private Transform player;
        [System.NonSerialized] private float distance;
        [System.NonSerialized] private float nextTick;
        [System.NonSerialized] private bool collected;

        public int RegisteredPieces { get { return pieces.Count; } }

        /// <summary>True for a piece the culler may switch off: decorative, small, not ground and not a landmark platform.</summary>
        public static bool IsCullable(string id, EnvCollisionClass cls, Vector3 size)
        {
            if (cls != EnvCollisionClass.Decorative) return false;
            if (string.IsNullOrEmpty(id)) return false;
            if (id.StartsWith("Env_Ground_") || id.StartsWith("Env_Path_") || id.StartsWith("Env_Landmark_") || id.StartsWith("Env_Ruin_")) return false;
            return size.x <= MaxDecorSize && size.z <= MaxDecorSize;
        }

        private void Start()
        {
            EnvironmentRoot root = GetComponent<EnvironmentRoot>();
            distance = (root != null && root.arena != null ? root.arena.decorCullDistance : 70f) * InfinityForge.Core.GraphicsPreferencesStore.Current.environmentDetail;   // Phase 11 setting
            if (distance <= 0f) { enabled = false; return; }
            Collect();
        }

        private void Collect()
        {
            collected = true;
            GeneratedAssetInfo[] infos = GetComponentsInChildren<GeneratedAssetInfo>(false);
            for (int i = 0; i < infos.Length; i++)
            {
                GeneratedAssetInfo info = infos[i];
                string id = !string.IsNullOrEmpty(info.assetId) ? info.assetId : info.name;
                Vector3 scaledSize = Vector3.Scale(info.size, info.transform.lossyScale);
                if (!IsCullable(id, info.collisionClass, scaledSize)) continue;
                Renderer[] renderers = info.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;
                pieces.Add(new Piece { position = info.transform.position, renderers = renderers });
            }
        }

        private void Update()
        {
            if (!collected || pieces.Count == 0) return;
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + TickSeconds;

            if (player == null)
            {
                PlayerController pc = FindAnyObjectByType<PlayerController>();
                if (pc == null) return;
                player = pc.transform;
            }

            Vector3 p = player.position;
            float limit2 = distance * distance;
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                float dx = piece.position.x - p.x, dz = piece.position.z - p.z;
                bool show = dx * dx + dz * dz <= limit2;
                if (show == piece.shown) continue;
                piece.shown = show;
                for (int r = 0; r < piece.renderers.Length; r++) if (piece.renderers[r] != null) piece.renderers[r].enabled = show;
            }
        }

        private void OnDestroy()
        {
            // leave everything visible if the culler is removed
            for (int i = 0; i < pieces.Count; i++)
                if (!pieces[i].shown)
                    for (int r = 0; r < pieces[i].renderers.Length; r++) if (pieces[i].renderers[r] != null) pieces[i].renderers[r].enabled = true;
        }
    }
}
