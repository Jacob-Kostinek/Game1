using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Runtime handle on one spawned weapon model (V4/V5): finds the grips / muzzle / decoration parts by name, applies the rarity look and
    /// spins the halo. Added automatically by whoever spawns the model (player, loot, previews, range), so prefabs stay plain pipeline output.
    /// The muzzle found here is the VISUAL muzzle (flash origin). Gameplay projectiles keep their own authoritative spawn point.
    /// </summary>
    public class WeaponVisualRig : MonoBehaviour
    {
        public Transform GripR { get; private set; }
        public Transform GripL { get; private set; }
        public Transform Muzzle { get; private set; }
        public Transform Magazine { get; private set; }
        public Rarity Rarity { get; private set; }

        private Transform fins, crest, halo;
        private float haloSpin;
        private Renderer[] renderers;

        public static WeaponVisualRig Bind(GameObject instance)
        {
            WeaponVisualRig rig = instance.GetComponent<WeaponVisualRig>();
            if (rig == null) rig = instance.AddComponent<WeaponVisualRig>();
            rig.Find();
            return rig;
        }

        private void Find()
        {
            GripR = FindDeep(transform, "ATT_GripR");
            GripL = FindDeep(transform, "ATT_GripL");
            Muzzle = FindDeep(transform, "ATT_Muzzle");
            Magazine = FindDeep(transform, "Magazine");
            fins = FindDeep(transform, "DecorFins");
            crest = FindDeep(transform, "DecorCrest");
            halo = FindDeep(transform, "DecorHalo");
            renderers = GetComponentsInChildren<Renderer>(true);
            enabled = false;   // only spins when a halo is visible
        }

        /// <summary>Applies a rarity look: swaps the accent/glow materials and shows the decoration parts. Safe to call repeatedly.</summary>
        public void ApplyRarity(Rarity rarity, Color tierColor, RarityVisualProfile profile)
        {
            Rarity = rarity;
            if (profile == null) profile = RarityVisualProfile.Default(rarity);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                Material[] shared = r.sharedMaterials;
                bool changed = false;
                for (int k = 0; k < shared.Length; k++)
                {
                    Material source = shared[k];
                    if (source == null) continue;
                    string n = source.name;
                    if (n.StartsWith(RarityMaterials.AccentRole) || n.StartsWith(RarityMaterials.GlowRole))
                    {
                        // keep the ORIGINAL role material reachable: a rarity material is derived from the kit material the first time, then reused by name
                        Material tinted = RarityMaterials.For(source, rarity, tierColor, profile);
                        if (tinted != source) { shared[k] = tinted; changed = true; }
                    }
                }
                if (changed) r.sharedMaterials = shared;
            }
            SetActive(fins, profile.decorLevel >= 1);
            SetActive(crest, profile.decorLevel >= 2);
            SetActive(halo, profile.decorLevel >= 3);
            haloSpin = profile.haloSpin;
            enabled = halo != null && profile.decorLevel >= 3 && haloSpin > 0.01f;
        }

        private void Update()
        {
            if (halo != null) halo.Rotate(0f, 0f, haloSpin * Time.deltaTime, Space.Self);
        }

        /// <summary>Hides/shows the whole weapon (used while a preview or the dead player needs it hidden).</summary>
        public void SetVisible(bool visible)
        {
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = visible;
        }

        /// <summary>Switches off shadow casting and the decoration (cheap far-away / loot representation).</summary>
        public void SetSimplified(bool simplified)
        {
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].shadowCastingMode = simplified ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private static void SetActive(Transform t, bool on) { if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform r = FindDeep(root.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
