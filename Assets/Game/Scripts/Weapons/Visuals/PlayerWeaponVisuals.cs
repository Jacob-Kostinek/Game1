using InfinityForge.Characters;
using InfinityForge.Inventory;
using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Shows the player's ACTUALLY equipped weapon in the character's hands (V4/V5). It follows PlayerEquipment.Changed, so the model always
    /// matches the equipped WeaponInstance (including after a save is loaded, a swap in the inventory, or a dev-generated weapon). It builds the
    /// model from the Weapon Visual Catalog, applies the rarity look, points the arm IK at the weapon's grips, plays a short draw animation on
    /// switching and a visual-only recoil kick on every shot.
    ///
    /// VISUAL vs AUTHORITATIVE MUZZLE: gameplay bullets still spawn at WeaponController's own muzzle point (1.0 m high, 1.0 m ahead, approved V2.5).
    /// This component only exposes the weapon model's visual muzzle (flash origin); it never changes where bullets start, aim, damage or fire rate.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public class PlayerWeaponVisuals : MonoBehaviour
    {
        [SerializeField] private WeaponVisualCatalog catalog;
        [Tooltip("If empty, the arm IK in the player's children is used (its weapon mount).")]
        [SerializeField] private CharacterArmIK arms;
        [Tooltip("Seconds of the draw animation after switching weapons.")]
        [SerializeField] private float drawSeconds = 0.22f;

        private PlayerEquipment equipment;
        private GameObject current;
        private WeaponVisualRig rig;
        private WeaponVisualEntry entry;
        private Transform mount;
        private float recoil, draw = 1f;
        private bool subscribed;

        public bool HasVisual => rig != null && current != null;
        public WeaponVisualRig Rig => rig;
        public string CurrentWeaponId { get; private set; }
        public WeaponVisualCatalog Catalog { get => catalog; set => catalog = value; }

        private void Awake()
        {
            equipment = GetComponent<PlayerEquipment>();
            if (arms == null) arms = GetComponentInChildren<CharacterArmIK>(true);
        }

        private void OnEnable()
        {
            PresentationEvents.Shot -= OnShot; PresentationEvents.Shot += OnShot;
        }

        private void OnDisable() { PresentationEvents.Shot -= OnShot; }

        private void Start()
        {
            if (equipment != null) { equipment.Changed += Refresh; subscribed = true; }
            Refresh();
        }

        private void OnDestroy()
        {
            if (subscribed && equipment != null) equipment.Changed -= Refresh;
        }

        /// <summary>Rebuilds the held model from the equipped weapon. Called on every equipment change; also usable after assigning a catalog.</summary>
        public void Refresh()
        {
            if (equipment != null && equipment.HasWeapon) Build(equipment.Definition, equipment.Weapon.Rarity);
            else { ResolveArms(); Clear(); }
        }

        private void ResolveArms()
        {
            if (arms == null) arms = GetComponentInChildren<CharacterArmIK>(true);
            mount = arms != null ? arms.WeaponMount : null;
        }

        private void Build(WeaponDefinition def, Rarity rarity)
        {
            ResolveArms();
            Clear();
            if (catalog == null || mount == null || def == null) return;
            if (!catalog.TryGetEntry(def.id, def.category, out entry)) return;

            current = Instantiate(entry.prefab, mount);
            current.name = "HeldWeapon_" + def.id;
            current.transform.localScale = Vector3.one;
            rig = WeaponVisualRig.Bind(current);
            CurrentWeaponId = def.id;

            RarityTier tier = equipment != null && equipment.Catalog != null ? equipment.Catalog.FindTier(rarity) : null;
            Color color = tier != null ? tier.color : Color.white;
            rig.ApplyRarity(rarity, color, catalog.GetProfile(rarity));

            arms.SetTargets(rig.GripR, entry.twoHanded ? rig.GripL : null);
            draw = 0f;
            recoil = 0f;
            ApplyPose();
        }

#if UNITY_EDITOR || DEBUG
        /// <summary>Dev tool only: shows another weapon type / rarity in the hands WITHOUT changing the equipped weapon or any stat. The next real equipment change replaces it.</summary>
        public void DevShow(WeaponDefinition def, Rarity rarity) { Build(def, rarity); }

        /// <summary>Dev tool only: fires the recoil animation once, without shooting.</summary>
        public void DevKick() { if (entry != null) recoil = Mathf.Min(1.25f, recoil + entry.recoilPerShot); }
#endif

        /// <summary>Where the weapon model's barrel is right now (visual only). False when no model is shown.</summary>
        public bool TryGetVisualMuzzle(out Vector3 position)
        {
            if (rig != null && rig.Muzzle != null)
            {
                position = rig.Muzzle.position;
                return true;
            }
            position = default;
            return false;
        }

        public float FlashScale => entry != null ? entry.flashScale : 1f;

        private void Clear()
        {
            if (arms != null) arms.SetTargets(null, null);
            if (current != null) Destroy(current);
            current = null; rig = null; entry = null; CurrentWeaponId = null;
        }

        private void OnShot(ShotEvent e)
        {
            if (entry == null || e.weaponId != CurrentWeaponId) return;
            recoil = Mathf.Min(1.25f, recoil + entry.recoilPerShot);
        }

        private void LateUpdate()
        {
            if (current == null || entry == null) return;
            float dt = Time.deltaTime;
            if (recoil > 0f) recoil = Mathf.Max(0f, recoil - recoil * entry.recoilRecovery * dt - 0.05f * dt);
            if (draw < 1f) draw = Mathf.Min(1f, draw + dt / Mathf.Max(0.05f, drawSeconds));
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (current == null || entry == null) return;
            float drawEase = 1f - (1f - draw) * (1f - draw);
            float lower = (1f - drawEase);
            Vector3 pos = entry.positionOffset + new Vector3(0f, -0.14f * lower, -entry.recoilKick * recoil - 0.06f * lower);
            Quaternion rot = Quaternion.Euler(entry.rotationOffset) * Quaternion.Euler(-entry.recoilPitch * recoil + 28f * lower, 0f, 0f);
            Transform t = current.transform;
            t.localPosition = pos;
            t.localRotation = rot;
        }
    }
}
