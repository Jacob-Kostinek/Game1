using System;
using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Loot;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.Extended
{
    public static partial class ExtendedRuntime
    {
        public static double EnemyDamageScale(Damageable target)
        {
            if (target == null) return 1d;
            ArenaEnemy e = target.GetComponent<ArenaEnemy>();
            if (e == null || e.Species == null) return 1d;
            return Mastery.DamageScale(e.Species.id, e.Classification, e.Boss != null ? e.Boss.id : null);
        }
    }

    /// <summary>Player-facing options for Phase 10 (stored in PlayerPrefs, never in the save).</summary>
    public static class ExtendedPrefs
    {
        public static readonly Key[] SwitchChoices = { Key.Q, Key.E, Key.R, Key.F, Key.Z, Key.X, Key.V, Key.H, Key.Y };
        public static Key SwitchKey { get { return (Key)PlayerPrefs.GetInt("if_switch_key", (int)Key.Q); } set { if (IsAllowed(value)) PlayerPrefs.SetInt("if_switch_key", (int)value); } }
        /// <summary>Keys already used by movement, pages, map, sidebar or dev tools. Weapon switching can never bind to them.</summary>
        public static bool IsAllowed(Key k)
        {
            switch (k)
            {
                case Key.W: case Key.A: case Key.S: case Key.D: case Key.C: case Key.B: case Key.I: case Key.K: case Key.T: case Key.G: case Key.M: case Key.U: case Key.P:
                case Key.Tab: case Key.Escape: case Key.UpArrow: case Key.DownArrow: case Key.LeftArrow: case Key.RightArrow: case Key.None: return false;
            }
            return true;
        }
        public static Key NextAllowed(Key current)
        {
            int i = Array.IndexOf(SwitchChoices, current);
            for (int n = 1; n <= SwitchChoices.Length; n++) { Key k = SwitchChoices[(i + n + SwitchChoices.Length) % SwitchChoices.Length]; if (IsAllowed(k)) return k; }
            return current;
        }
        // ---- tracked achievements (saved in ui_preferences.json; older files simply have none) ----
        public const int MaxTracked = 3;
        public static IReadOnlyList<string> Tracked { get { var l = InfinityForge.UI.UiPreferencesStore.Current.trackedAchievements; if (l == null) InfinityForge.UI.UiPreferencesStore.Current.trackedAchievements = l = new List<string>(); return l; } }
        public static bool IsTracked(string id) { return ((List<string>)Tracked).Contains(id); }
        public static bool Track(string id) { var l = (List<string>)Tracked; if (l.Contains(id)) return true; if (l.Count >= MaxTracked) return false; l.Add(id); InfinityForge.UI.UiPreferencesStore.Save(); ExtendedEvents.RaiseChanged(); return true; }
        public static void Untrack(string id) { var l = (List<string>)Tracked; if (l.Remove(id)) { InfinityForge.UI.UiPreferencesStore.Save(); ExtendedEvents.RaiseChanged(); } }
        public static bool PetVisuals { get { return PlayerPrefs.GetInt("if_pet_visuals", 1) == 1; } set { PlayerPrefs.SetInt("if_pet_visuals", value ? 1 : 0); } }
        public static bool ShowChallengeHud { get { return PlayerPrefs.GetInt("if_challenge_hud", 1) == 1; } set { PlayerPrefs.SetInt("if_challenge_hud", value ? 1 : 0); } }
    }

    /// <summary>
    /// Scene glue for Phase 10 (created automatically). Reads real gameplay events, runs the small timers (consumables, challenge, pet abilities), evaluates achievements/collections
    /// in batches (about once a second, only when something changed) and handles the weapon switch key. Never runs per-frame searches.
    /// </summary>
    public sealed class ExtendedBinder : MonoBehaviour
    {
        private PlayerInventory inventory; private PlayerEquipment equipment; private PlayerWallet wallet; private PlayerController player; private WeaponController weapons;
        private ArenaDirector director; private Damageable playerHealth; private LootSpawner spawner;
        private float evalTimer, slowTimer, switchCooldown, strikeTimer, petScanTimer; private bool wasDead; private string lastArena;
        private readonly List<PetFollower> followers = new List<PetFollower>();
        private bool petsDirty = true; private bool subscribed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (FindAnyObjectByType<ExtendedBinder>() != null) return;
            if (FindAnyObjectByType<PlayerInventory>() == null) return;
            new GameObject("ExtendedBinder").AddComponent<ExtendedBinder>();
        }

        private void Start() { TryBind(); }

        private bool TryBind()
        {
            if (inventory != null) return true;
            inventory = FindAnyObjectByType<PlayerInventory>(); if (inventory == null) return false;
            equipment = inventory.GetComponent<PlayerEquipment>(); player = inventory.GetComponent<PlayerController>(); weapons = inventory.GetComponent<WeaponController>();
            wallet = FindAnyObjectByType<PlayerWallet>(); director = FindAnyObjectByType<ArenaDirector>(); spawner = FindAnyObjectByType<LootSpawner>();
            playerHealth = inventory.GetComponent<Damageable>();
            ExtendedRuntime.Bind(inventory, equipment, wallet != null ? wallet.Wallet : null);
            Subscribe();
            ExtendedRuntime.Mastery.Refresh(false);
            ExtendedRuntime.Pets.TrimSlots();
            ExtendedRuntime.MarkDirty(); ExtendedRuntime.CollectionsDirty = true;
            return true;
        }

        private void Subscribe()
        {
            if (subscribed) return; subscribed = true;
            CombatEvents.PlayerHitEnemy += OnHit; CombatEvents.PlayerTookDamage += OnTook;
            Presentation.PresentationEvents.LootCollected += OnLoot;
            ExtendedRuntime.Pets.Changed += MarkPets;
            if (equipment != null) { equipment.Changed += OnEquipmentChanged; }
        }
        private void OnDestroy()
        {
            if (!subscribed) return;
            CombatEvents.PlayerHitEnemy -= OnHit; CombatEvents.PlayerTookDamage -= OnTook; Presentation.PresentationEvents.LootCollected -= OnLoot;
            ExtendedRuntime.Pets.Changed -= MarkPets; if (equipment != null) equipment.Changed -= OnEquipmentChanged;
        }
        private void MarkPets() { petsDirty = true; }
        private void OnEquipmentChanged() { ExtendedRuntime.MarkDirty(); ExtendedRuntime.CollectionsDirty = true; }

        private void OnHit(PlayerHitInfo h)
        {
            if (h.critical) ExtendedRuntime.Add("crits", 1);
            ChallengeRuntime.OnDamageDealt(h.applied);
        }
        private void OnTook(double amount, double max) { ChallengeRuntime.OnDamageTaken(amount); }
        private void OnLoot(Presentation.LootEvent e) { ExtendedRuntime.Add("weapons_found", 1); ExtendedRuntime.CollectionsDirty = true; }

        private void Update()
        {
            if (!TryBind()) return;
            float dt = Time.deltaTime;
            bool paused = CombatPause.IsPaused;
            HandleSwitchKey(paused);
            if (!paused)
            {
                ExtendedRuntime.Consumables.Tick(dt);
                ChallengeRuntime.Tick(dt);
                UpdatePetAbilities(dt);
            }
            DetectDeathAndArena();
            if (petsDirty || (petScanTimer -= dt) <= 0f) { petScanTimer = 1f; ReconcilePets(); }

            evalTimer += dt;
            if (evalTimer >= 1f)
            {
                evalTimer = 0f;
                if (ExtendedRuntime.CollectionsDirty || slowTimer > 4f) { slowTimer = 0f; ScanCollections(); }
                slowTimer += 1f;
                if (ExtendedRuntime.Dirty)
                {
                    ExtendedRuntime.ClearDirty();
                    ExtendedRuntime.Pets.TrimSlots();
                    int newAchievements = ExtendedRuntime.Achievements.Evaluate(true);
                    ExtendedRuntime.Endgame.Evaluate();
                    newAchievements += ExtendedRuntime.Achievements.Evaluate(true);       // endgame/collections may have unlocked chains that depend on them
                    if (newAchievements > 0) InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.Achievement);
                }
            }
        }

        // ---------------------------------------------------------------------------------------------------------- weapon switching
        private void HandleSwitchKey(bool paused)
        {
            switchCooldown -= Time.unscaledDeltaTime;
            Keyboard kb = Keyboard.current; if (kb == null || equipment == null || player == null || InfinityForge.Core.KeyBindings.Capturing) return;
            if (ChallengeRuntime.BlocksSecondary && equipment.Slots.SecondaryActive) { equipment.Slots.SetSecondaryActive(false); }
            if (paused || !player.InputEnabled || InfinityForge.UI.UiTextFocus.Active || switchCooldown > 0f || ChallengeRuntime.BlocksSecondary) return;
            InfinityForge.Core.KeyBindings.Define("weapon_switch", "Switch primary / secondary weapon", "Combat", Key.Q);
            Key key = InfinityForge.Core.KeyBindings.Get("weapon_switch", ExtendedPrefs.SwitchKey);
            if (key != Key.None && kb[key].wasPressedThisFrame) { Switch(); }
        }

        /// <summary>Switches primary/secondary. The fire-rate limiter is shared, so switching can never skip a cooldown. Only the weapon in hand contributes weapon stats.</summary>
        public bool Switch()
        {
            if (equipment == null || equipment.Slots.SecondaryWeapon == null || equipment.Slots.PrimaryWeapon == null) return false;
            equipment.Slots.SetSecondaryActive(!equipment.Slots.SecondaryActive);
            switchCooldown = 0.35f;
            ProgressionRuntime.NotifyBonusesChanged();
            return true;
        }

        // ---------------------------------------------------------------------------------------------------------- death / arena / challenge
        private void DetectDeathAndArena()
        {
            if (playerHealth != null)
            {
                bool dead = playerHealth.Health.IsDead;
                if (dead && !wasDead) ChallengeRuntime.OnPlayerDied();
                wasDead = dead;
            }
            if (director != null && director.ActiveArena != null && director.ActiveArena.id != lastArena) { lastArena = director.ActiveArena.id; ChallengeRuntime.OnArenaChanged(lastArena); }
        }
        public string CurrentArenaId { get { return director != null && director.ActiveArena != null ? director.ActiveArena.id : null; } }
        public ArenaDirector Director { get { return director; } }

        // ---------------------------------------------------------------------------------------------------------- pets
        private void UpdatePetAbilities(float dt)
        {
            if (ChallengeRuntime.BlocksPets) return;
            PetState pets = ExtendedRuntime.Pets; if (pets.ActiveIds.Count == 0 || player == null) return;
            double collector = pets.AbilityPower(PetAbility.Collector);
            if (collector > 0d)
            {
                float radius = 1.5f + (float)Math.Min(2.5d, 0.4d * collector); float r2 = radius * radius; Vector3 pp = player.transform.position;
                for (int i = GearPickup.All.Count - 1; i >= 0; i--) { GearPickup g = GearPickup.All[i]; if (g == null) continue; Vector3 d = g.transform.position - pp; d.y = 0; if (d.sqrMagnitude <= r2) g.TryCollect(); }
                var scratch = LootRegistry.All; // weapons: only within the pet's small radius, never the whole arena (Auto Collection stays the automation unlock)
                foreach (LootPickup p in scratch) { if (p == null || p.Weapon == null) continue; Vector3 d = p.transform.position - pp; d.y = 0; if (d.sqrMagnitude <= r2 && !inventory.Inventory.IsFull) { p.ForceCollect(); break; } }
            }
            double striker = Math.Min(PetConfig.StrikerCap, pets.AbilityPower(PetAbility.Striker) * PetConfig.StrikerFractionOfDps);
            strikeTimer += dt;
            if (striker > 0d && strikeTimer >= PetConfig.StrikerInterval && director != null && weapons != null && weapons.HasEquippedWeapon)
            {
                strikeTimer = 0f;
                ArenaEnemy near = null; float best = 12f * 12f; Vector3 pp = player.transform.position;
                IReadOnlyList<ArenaEnemy> list = director.Enemies;
                for (int i = 0; i < list.Count; i++) { ArenaEnemy e = list[i]; if (e == null || e.IsDead) continue; float d = (e.transform.position - pp).sqrMagnitude; if (d < best) { best = d; near = e; } }
                if (near != null && near.Health != null)
                {
                    WeaponStats s = weapons.EffectiveStats;
                    double dmg = s.Damage * s.ShotsPerSecond * PetConfig.StrikerInterval * striker;       // a fraction of the player's own effective damage over the interval
                    double applied = near.Health.TakeDamage(dmg * ExtendedRuntime.EnemyDamageScale(near.Health), false);
                    if (applied > 0d) { director.RecordDamageDealt(near, applied); InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.PetAbility, 0.8f); }
                }
            }
        }

        private void ReconcilePets()
        {
            petsDirty = false;
            PetState pets = ExtendedRuntime.Pets;
            bool show = ExtendedPrefs.PetVisuals && !ChallengeRuntime.BlocksPets;
            for (int i = followers.Count - 1; i >= 0; i--)
            {
                PetFollower f = followers[i];
                bool keep = f != null && show && pets.IsActive(f.InstanceId);
                if (!keep) { if (f != null) Destroy(f.gameObject); followers.RemoveAt(i); }
            }
            if (!show || player == null) return;
            for (int i = 0; i < pets.ActiveIds.Count; i++)
            {
                string id = pets.ActiveIds[i]; bool has = false;
                foreach (PetFollower f in followers) if (f.InstanceId == id) { has = true; f.Index = i; }
                if (has) continue;
                PetInstance inst = pets.Find(id); if (inst == null || inst.Def == null) continue;
                followers.Add(PetFollower.Create(inst, player, i, spawner != null ? spawner.PickupMaterial : null));
            }
        }

        // ---------------------------------------------------------------------------------------------------------- collection discovery (permanent; selling/salvaging never removes)
        private void ScanCollections()
        {
            ExtendedRuntime.CollectionsDirty = false;
            CollectionState c = ExtendedRuntime.Collections;
            if (inventory != null)
            {
                foreach (WeaponInstance w in inventory.Inventory.Items) ExtendedRuntime.DiscoverWeapon(w);
                if (equipment != null) { if (equipment.Slots.PrimaryWeapon != null) ExtendedRuntime.DiscoverWeapon(equipment.Slots.PrimaryWeapon); if (equipment.Slots.SecondaryWeapon != null) ExtendedRuntime.DiscoverWeapon(equipment.Slots.SecondaryWeapon); }
            }
            foreach (GearInstance g in ExtendedRuntime.Gear.Items) ExtendedRuntime.DiscoverGear(g);
            for (int i = 2; i < 10; i++) { GearInstance g = ExtendedRuntime.Gear.Equipped((GearSlot)i); if (g != null) ExtendedRuntime.DiscoverGear(g); }
            foreach (GearSetDef s in GearCatalog.Sets) if (ExtendedRuntime.Gear.OwnedSetPieces(s.id) >= 5) c.Discover("set:" + s.id);
            foreach (PetInstance p in ExtendedRuntime.Pets.Pets) c.Discover("pet:" + p.speciesId);
            foreach (InfinityForge.Industry.MaterialDef m in InfinityForge.Industry.MaterialCatalog.All) if (InfinityForge.Industry.IndustryRuntime.Materials.Get(m.id) > 0) c.Discover("mat:" + m.id);
            foreach (BestiaryEntry e in ExtendedRuntime.Mastery.Entries) if (ExtendedRuntime.Mastery.Discovered(e)) c.Discover("be:" + e.id);
            foreach (ArenaData a in WorldCatalog.Arenas) if (WorldRuntime.IsUnlocked(a.id)) c.Discover("arena:" + a.id);
            foreach (string t in ExtendedRuntime.Titles.UnlockedIds) c.Discover("title:" + t);
            c.EvaluateMilestones();
            if (c.Overall() >= 0.5d) ExtendedRuntime.GrantReward("collection:50");
            ProgressionRuntime.NotifyBonusesChanged();
            ExtendedRuntime.MarkDirty();
        }
    }

    /// <summary>A pet that follows the player: simple smoothed offset movement, no pathfinding, no colliders. Built from primitives (original procedural low-poly shapes).</summary>
    public sealed class PetFollower : MonoBehaviour
    {
        public string InstanceId; public int Index;
        private Transform target; private PlayerController controller; private float phase; private Vector3 velocityLook;

        public static PetFollower Create(PetInstance inst, PlayerController player, int index, Material baseMaterial)
        {
            PetDef def = inst.Def;
            var root = new GameObject("Pet " + def.name);
            PetFollower f = root.AddComponent<PetFollower>();
            f.InstanceId = inst.id; f.Index = index; f.target = player.transform; f.controller = player; f.phase = index * 1.7f;
            float scale = 0.55f + 0.07f * (int)def.rarity + (def.shape == 5 ? 0.35f : 0f);
            Color c = def.color; Color accent = Color.Lerp(c, Color.white, 0.45f);
            GameObject model = ItemModels.Pet(def.shape, root.transform, c, scale * 1.15f);       // generated low-poly pet (Item_Pet_<shape>), when present
            if (model != null)
            {
                if ((int)def.rarity >= 3) Part(root, PrimitiveType.Cube, new Vector3(0, 1.45f * scale + 0.1f, 0), new Vector3(0.14f, 0.14f, 0.14f), ExtendedUi.RarityColor(def.rarity), baseMaterial, new Vector3(45, 45, 0));
                root.transform.position = player.transform.position;
                return f;
            }
            switch (def.shape)
            {
                case 1: Part(root, PrimitiveType.Capsule, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.45f, 0.9f) * scale, c, baseMaterial, new Vector3(90, 0, 0)); Part(root, PrimitiveType.Sphere, new Vector3(0, 0.55f, 0.55f * scale), Vector3.one * 0.38f * scale, accent, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0, 0.55f, -0.6f * scale), new Vector3(0.12f, 0.12f, 0.5f) * scale, accent, baseMaterial); break;
                case 2: Part(root, PrimitiveType.Sphere, new Vector3(0, 0.4f, 0), Vector3.one * 0.7f * scale, c, baseMaterial); Part(root, PrimitiveType.Sphere, new Vector3(0, 0.8f * scale, 0.15f * scale), Vector3.one * 0.35f * scale, accent, baseMaterial); break;
                case 3: Part(root, PrimitiveType.Cube, new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.45f, 0.85f) * scale, c, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0, 0.7f * scale + 0.1f, 0.55f * scale), new Vector3(0.38f, 0.35f, 0.38f) * scale, accent, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0.18f * scale, 0.2f, 0.3f * scale), new Vector3(0.14f, 0.35f, 0.14f) * scale, c * 0.8f, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(-0.18f * scale, 0.2f, 0.3f * scale), new Vector3(0.14f, 0.35f, 0.14f) * scale, c * 0.8f, baseMaterial); break;
                case 4: Part(root, PrimitiveType.Sphere, new Vector3(0, 1.0f, 0), Vector3.one * 0.45f * scale, accent, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0, 1.0f, 0), new Vector3(0.7f, 0.06f, 0.7f) * scale, c, baseMaterial, new Vector3(0, 45, 0)); break;
                case 5: Part(root, PrimitiveType.Cube, new Vector3(0, 0.6f * scale, 0), new Vector3(0.7f, 0.65f, 1.0f) * scale, c, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0, 0.95f * scale, 0.7f * scale), new Vector3(0.5f, 0.45f, 0.5f) * scale, accent, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0.22f * scale, 1.3f * scale, 0.7f * scale), new Vector3(0.1f, 0.3f, 0.1f) * scale, Color.white, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(-0.22f * scale, 1.3f * scale, 0.7f * scale), new Vector3(0.1f, 0.3f, 0.1f) * scale, Color.white, baseMaterial); break;
                case 6: Part(root, PrimitiveType.Sphere, new Vector3(0, 0.9f, 0), new Vector3(0.45f, 0.45f, 0.6f) * scale, c, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0.45f * scale, 0.95f, -0.05f), new Vector3(0.7f, 0.05f, 0.45f) * scale, accent, baseMaterial, new Vector3(0, 0, 18)); Part(root, PrimitiveType.Cube, new Vector3(-0.45f * scale, 0.95f, -0.05f), new Vector3(0.7f, 0.05f, 0.45f) * scale, accent, baseMaterial, new Vector3(0, 0, -18)); break;
                default: Part(root, PrimitiveType.Sphere, new Vector3(0, 0.35f, 0), Vector3.one * 0.55f * scale, c, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(0.14f * scale, 0.7f * scale, 0.1f * scale), new Vector3(0.12f, 0.22f, 0.08f) * scale, accent, baseMaterial); Part(root, PrimitiveType.Cube, new Vector3(-0.14f * scale, 0.7f * scale, 0.1f * scale), new Vector3(0.12f, 0.22f, 0.08f) * scale, accent, baseMaterial); break;
            }
            if ((int)def.rarity >= 3) Part(root, PrimitiveType.Cube, new Vector3(0, 1.25f * scale + 0.1f, 0), new Vector3(0.14f, 0.14f, 0.14f), ExtendedUi.RarityColor(def.rarity), baseMaterial, new Vector3(45, 45, 0));   // rarity crest
            root.transform.position = player.transform.position;
            return f;
        }

        private static void Part(GameObject root, PrimitiveType type, Vector3 localPos, Vector3 localScale, Color color, Material mat, Vector3? euler = null)
        {
            GameObject g = GameObject.CreatePrimitive(type); g.transform.SetParent(root.transform, false);
            g.transform.localPosition = localPos; g.transform.localScale = localScale; if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            Collider col = g.GetComponent<Collider>(); if (col != null) Destroy(col);
            Renderer r = g.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock(); r.GetPropertyBlock(block); block.SetColor("_BaseColor", color); block.SetColor("_Color", color); r.SetPropertyBlock(block);
        }

        private void LateUpdate()
        {
            if (target == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            int slot = Index; float side = (slot % 2 == 0 ? 1f : -1f); float row = 1f + slot / 2;
            Vector3 desired = target.position - target.forward * (1.5f * row) + target.right * (1.3f * side);
            desired.y = controller != null ? controller.GroundY : target.position.y - 1f;
            phase += dt * 3f;
            desired.y += 0.06f + Mathf.Sin(phase) * 0.06f;
            Vector3 old = transform.position;
            transform.position = Vector3.Lerp(old, desired, 1f - Mathf.Exp(-6f * dt));
            Vector3 move = transform.position - old; move.y = 0f;
            if (move.sqrMagnitude > 0.00001f) { velocityLook = Vector3.Lerp(velocityLook, move.normalized, 0.2f); transform.rotation = Quaternion.LookRotation(velocityLook == Vector3.zero ? target.forward : velocityLook, Vector3.up); }
        }
    }

    /// <summary>HUD additions: active-weapon indicator and the compact challenge tracker. Presentation only (reads state, writes nothing).</summary>
    public static class ExtendedHud
    {
        public static void Attach(VisualElement root)
        {
            if (root == null || root.Q("ex-hud") != null) return;
            var hud = new VisualElement { name = "ex-hud" }; hud.pickingMode = PickingMode.Ignore;
            hud.style.position = Position.Absolute; hud.style.left = 0; hud.style.right = 0; hud.style.top = 0; hud.style.bottom = 0;
            VisualElement stack = root.Q("hud-bl-stack");   // Phase 11: weapon lines and effects live in the same column as the weapon card

            var weapon = new VisualElement { name = "ex-weapon" }; weapon.AddToClassList("ex-weapon"); weapon.pickingMode = PickingMode.Ignore;
            var wPrimary = new Label(); wPrimary.AddToClassList("ex-weapon__line"); var wSecondary = new Label(); wSecondary.AddToClassList("ex-weapon__line");
            weapon.Add(wPrimary); weapon.Add(wSecondary); if (stack != null) stack.Insert(0, weapon); else hud.Add(weapon);

            var challenge = new VisualElement { name = "ex-challenge" }; challenge.AddToClassList("ex-challenge"); challenge.pickingMode = PickingMode.Ignore;
            var cTitle = new Label(); cTitle.AddToClassList("ex-challenge__title"); var cLine = new Label(); cLine.AddToClassList("ex-challenge__line"); var cBar = new VisualElement(); cBar.AddToClassList("ex-challenge__bar"); var cFill = new VisualElement(); cFill.AddToClassList("ex-challenge__fill"); cBar.Add(cFill);
            challenge.Add(cTitle); challenge.Add(cLine); challenge.Add(cBar); hud.Add(challenge);

            // active consumable effects (icon + remaining time); rebuilt only when the set of effects changes
            var effects = new VisualElement { name = "uc-effects" }; effects.AddToClassList("uc-effects"); effects.pickingMode = PickingMode.Ignore; if (stack != null) stack.Insert(0, effects); else hud.Add(effects);
            var effectTimes = new List<Label>(); string effectKey = null;
            // optional tracked achievements (max 3), set from the Achievements page
            var tracker = new VisualElement { name = "uc-tracker" }; tracker.AddToClassList("uc-tracker"); tracker.pickingMode = PickingMode.Ignore; hud.Add(tracker);
            var trackLines = new List<Label>(); string trackKey = null;
            root.Add(hud);

            hud.schedule.Execute(() =>
            {
                PlayerEquipment eq = ExtendedRuntime.Equipment;
                bool has = eq != null && eq.Slots != null && eq.Slots.SecondaryWeapon != null;
                var hudPrefs = InfinityForge.UI.UiPreferencesStore.Current;
                weapon.style.display = has && hudPrefs.hudWeaponLines ? DisplayStyle.Flex : DisplayStyle.None;
                if (has)
                {
                    bool sec = eq.Slots.SecondaryActive; string key = ExtendedPrefs.SwitchKey.ToString();
                    wPrimary.text = (sec ? "  " : "> ") + "Primary: " + WeaponName(eq, eq.Slots.PrimaryWeapon);
                    wSecondary.text = (sec ? "> " : "  ") + "Secondary: " + WeaponName(eq, eq.Slots.SecondaryWeapon) + "   [" + key + "] switch";
                    wPrimary.EnableInClassList("ex-weapon__line--active", !sec); wSecondary.EnableInClassList("ex-weapon__line--active", sec);
                }
                bool show = ChallengeRuntime.IsActive && ExtendedPrefs.ShowChallengeHud;
                challenge.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show)
                {
                    ChallengeDef d = ChallengeRuntime.Active;
                    cTitle.text = d.name + " – " + ChallengeCatalog.Tiers[ChallengeRuntime.ActiveTier].name;
                    string time = d.kind == ChallengeKind.Survive ? "Survive " + InfinityForge.UI.UiFormat.Duration(Math.Max(0d, ChallengeRuntime.Target - ChallengeRuntime.Elapsed)) : "Time left " + InfinityForge.UI.UiFormat.Duration(Math.Max(0d, ChallengeRuntime.TimeLimit - ChallengeRuntime.Elapsed));
                    string prog = d.kind == ChallengeKind.Survive ? "" : "   " + InfinityForge.UI.UiFormat.Number(ChallengeRuntime.Progress) + " / " + InfinityForge.UI.UiFormat.Number(ChallengeRuntime.Target);
                    cLine.text = time + prog + (d.kind == ChallengeKind.Endurance ? "   Damage left " + InfinityForge.UI.UiFormat.Number(ChallengeRuntime.DamageBudgetLeft) : "");
                    double frac = ChallengeRuntime.Target > 0d ? Math.Min(1d, ChallengeRuntime.Progress / ChallengeRuntime.Target) : 0d;
                    cFill.style.width = Length.Percent((float)(frac * 100d));
                }

                // ---- active effects
                var act = ExtendedRuntime.Consumables.Active; string ek = ""; for (int i = 0; i < act.Count; i++) ek += act[i].id + ";";
                if (ek != effectKey)
                {
                    effectKey = ek; effects.Clear(); effectTimes.Clear();
                    for (int i = 0; i < act.Count; i++)
                    {
                        ConsumableDef cd = ConsumableState.Get(act[i].id); var chip = new VisualElement(); chip.AddToClassList("uc-effect"); chip.pickingMode = PickingMode.Ignore;
                        string icon = cd != null && InfinityForge.UI.UiIcons.Has(cd.icon) ? cd.icon : "star"; chip.Add(InfinityForge.UI.UiIcons.Create(icon, 20f));
                        var nm = new Label(cd != null ? cd.name : act[i].id); nm.AddToClassList("ex-weapon__line"); chip.Add(nm); var tl = new Label(); tl.AddToClassList("uc-effect__time"); chip.Add(tl); effectTimes.Add(tl); effects.Add(chip);
                    }
                }
                for (int i = 0; i < act.Count && i < effectTimes.Count; i++) { string t = InfinityForge.UI.UiFormat.Duration(Math.Max(0d, act[i].remaining)); if (effectTimes[i].text != t) effectTimes[i].text = t; }
                effects.style.display = act.Count > 0 && hudPrefs.hudEffects ? DisplayStyle.Flex : DisplayStyle.None;

                // ---- tracked achievements
                var ids = ExtendedPrefs.Tracked; var ac = ExtendedRuntime.Achievements; string tk = string.Join(",", ids);
                if (tk != trackKey) { trackKey = tk; tracker.Clear(); trackLines.Clear(); if (ids.Count > 0) { var tt = new Label("Tracking"); tt.AddToClassList("uc-tracker__title"); tracker.Add(tt); } for (int i = 0; i < ids.Count; i++) { var nl = new Label(); nl.AddToClassList("uc-tracker__name"); var pl = new Label(); pl.AddToClassList("uc-tracker__line"); tracker.Add(nl); tracker.Add(pl); trackLines.Add(nl); trackLines.Add(pl); } }
                bool anyTracked = false;
                for (int i = 0; i < ids.Count && i * 2 + 1 < trackLines.Count; i++)
                {
                    List<AchievementDef> ch; if (!ac.Chains.TryGetValue(ids[i], out ch)) continue; AchievementDef cur = null; foreach (AchievementDef x in ch) if (!ac.IsUnlocked(x.id)) { cur = x; break; }
                    if (cur == null) { trackLines[i * 2].text = ch[0].name + " (complete)"; trackLines[i * 2 + 1].text = ""; continue; }
                    anyTracked = true; trackLines[i * 2].text = cur.name; trackLines[i * 2 + 1].text = InfinityForge.UI.UiFormat.Number(Math.Min(ac.ProgressOf(cur), cur.target)) + " / " + InfinityForge.UI.UiFormat.Number(cur.target);
                }
                tracker.EnableInClassList("uc-tracker--visible", ids.Count > 0 && anyTracked && hudPrefs.hudTracker);
            }).Every(250);
        }
        private static string WeaponName(PlayerEquipment eq, WeaponInstance w)
        {
            if (w == null) return "empty";
            WeaponCatalog cat = ExtendedRuntime.WeaponCatalog; WeaponDefinition d = null;
            if (cat != null) cat.TryGetDefinition(w.DefinitionId, out d);
            return w.Rarity + " " + (d != null ? d.displayName : w.DefinitionId);
        }
    }
}
