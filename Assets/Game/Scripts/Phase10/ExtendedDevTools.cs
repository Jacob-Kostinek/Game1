#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Extended
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 10). Ctrl+F6 opens a panel to grant gear, sets, pets, essence, consumables and money, simulate kill history for bestiary mastery, evaluate achievements and
    /// collections, start challenges, load representative test states and inspect stat sources and the save migration. Editor / debug builds only. Every button that changes state first
    /// blocks saving for the rest of the session, so test data can never reach a real save.
    /// </summary>
    public sealed class ExtendedDevTools : MonoBehaviour
    {
        private bool open, blocked; private Vector2 scroll; private string report = "";
        private string status = "Saving is NOT blocked yet. Any button that changes Phase 10 state blocks saving until you restart.";
        private int rarity = 3, itemLevel = 40, typeIndex, setIndex, arenaIndex, speciesIndex, killCount = 1000; private string petId = "forest_sprite", money = "1000000", challengeId = "surv_greenfields";
        private static readonly GearType[] Types = { GearType.Helmet, GearType.Chestplate, GearType.Gloves, GearType.Leggings, GearType.Boots, GearType.Amulet, GearType.Ring };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<ExtendedDevTools>() != null) return;
            var go = new GameObject("ExtendedDevTools"); DontDestroyOnLoad(go); go.AddComponent<ExtendedDevTools>();
        }

        private void Update()
        {
            Keyboard k = Keyboard.current; if (k == null) return;
            if ((k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) && k.f6Key.wasPressedThisFrame) open = !open;
        }

        private void Block(string why)
        {
            if (blocked) return;
            GameSaveController save = FindAnyObjectByType<GameSaveController>(); if (save != null) save.BlockSavingForThisSession("Phase 10 dev tools: " + why);
            blocked = true; InfinityForge.Industry.IndustryRuntime.SuppressStatistics = true; ExtendedRuntime.RewardsSuppressed = false;
            status = "SAVING IS BLOCKED for this session (dev tools changed Phase 10 state). Restart to play normally.";
        }

        private static void Changed() { ProgressionRuntime.NotifyBonusesChanged(); ExtendedEvents.RaiseChanged(); ExtendedRuntime.MarkDirty(); }

        private GearInstance Grant(GearDef def, Rarity r, int level)
        {
            GearInstance g = GearGenerator.GenerateRandom(def, r, level, new SystemRandomSource());
            return ExtendedRuntime.Gear.TryAdd(g) ? g : null;
        }

        private int GrantRandom(int n, Rarity minR, Rarity maxR, int level)
        {
            int added = 0; var rng = new System.Random(12345);
            for (int i = 0; i < n; i++)
            {
                GearDef def = GearCatalog.All[rng.Next(GearCatalog.All.Count)]; Rarity r = (Rarity)rng.Next((int)minR, (int)maxR + 1);
                GearInstance g = Grant(def, r, Math.Max(1, level + rng.Next(-5, 6))); if (g == null) break; ExtendedRuntime.DiscoverGear(g); added++;
            }
            return added;
        }

        private void GrantSet(GearSetDef set, Rarity r, int level, bool equip)
        {
            foreach (string pid in set.pieceIds)
            {
                GearCatalog.TryGet(pid, out GearDef d); GearInstance g = Grant(d, r, level); if (g == null) continue; ExtendedRuntime.DiscoverGear(g);
                if (equip) ExtendedRuntime.Gear.TryEquip(g.Id, null, out _);
            }
        }

        private void State(int level)
        {
            Block("test state " + level);
            ExtendedRuntime.Shop.Expansions = level >= 3 ? ShopState.MaxExpansions : level; ExtendedRuntime.Shop.ApplyCapacity();
            switch (level)
            {
                case 0: break;
                case 1: GrantRandom(8, Rarity.Common, Rarity.Uncommon, 5); GrantPetByRarity(Rarity.Rare); break;
                case 2: GrantRandom(60, Rarity.Common, Rarity.Epic, 30); GrantPetByRarity(Rarity.Epic); GrantSet(GearCatalog.Sets[0], Rarity.Rare, 30, true); break;
                case 3: GrantRandom(200, Rarity.Rare, Rarity.Legendary, 70); foreach (PetDef p in PetCatalog.All) if (p.Craftable) ExtendedRuntime.GrantPet(p.id); GrantSet(GearCatalog.Sets[3], Rarity.Legendary, 70, true); break;
                case 4: GrantRandom(250, Rarity.Epic, Rarity.Divine, 100); foreach (PetDef p in PetCatalog.All) ExtendedRuntime.GrantPet(p.id); foreach (GearSetDef s in GearCatalog.Sets) GrantSet(s, Rarity.Divine, 100, false); GrantSet(GearCatalog.Sets[1], Rarity.Divine, 100, true); break;
            }
            Changed(); status = "Test state " + level + " loaded (saving blocked).";
        }
        private void GrantPetByRarity(Rarity r) { foreach (PetDef p in PetCatalog.All) if (p.rarity == r && p.Craftable) { ExtendedRuntime.GrantPet(p.id); return; } }

        private string Sources()
        {
            var sb = new StringBuilder(); var list = new List<StatBonus>();
            void Dump(string label, IBonusProvider p) { list.Clear(); p.Collect(list); sb.AppendLine(label + ": " + list.Count + " bonuses"); foreach (StatBonus b in list) sb.AppendLine("   " + StatInfo.Name(b.stat) + " " + b.kind + " " + b.value.ToString("0.####") + " [" + b.source + "] " + b.name); }
            Dump("Gear", ExtendedRuntime.Gear); Dump("Pets", ExtendedRuntime.Pets); Dump("Mastery", ExtendedRuntime.Mastery); Dump("Collections", ExtendedRuntime.Collections);
            Dump("Achievements", ExtendedRuntime.Achievements); Dump("Consumables", ExtendedRuntime.Consumables); Dump("Endgame", ExtendedRuntime.Endgame);
            sb.AppendLine("Final values: damage x" + ProgressionRuntime.Stats.Get(StatId.WeaponDamage).ToString("0.###") + ", health " + ProgressionRuntime.Stats.Get(StatId.MaxHealth).ToString("0.#") + ", defense " + ProgressionRuntime.Stats.Get(StatId.Defense).ToString("0.#"));
            return sb.ToString();
        }

        private string Migration()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Save version in code: " + SaveData.CurrentVersion);
            sb.AppendLine("Gear pieces: " + ExtendedRuntime.Gear.Count + ", pets: " + ExtendedRuntime.Pets.Pets.Count + ", achievements: " + ExtendedRuntime.Achievements.UnlockedCount + ", collection entries: " + ExtendedRuntime.Collections.DiscoveredCount);
            sb.AppendLine("Lifetime counters: " + ExtendedRuntime.Lifetime.Count + ", titles: " + ExtendedRuntime.Titles.UnlockedCount + ", purchases: " + ExtendedRuntime.Shop.TotalPurchases);
            sb.AppendLine("Premigration backups are written beside the save as *.premigration-vN by SaveService.");
            return sb.ToString();
        }

        private void OnGUI()
        {
            if (!open) return;
            GUILayout.BeginArea(new Rect(20, 20, 700, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("PHASE 10 DEV TOOLS (Ctrl+F6 closes)   " + status);
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("Test states (all block saving)");
            GUILayout.BeginHorizontal();
            string[] names = { "Fresh", "Early", "Mid", "Late", "Endgame" };
            for (int i = 0; i < names.Length; i++) if (GUILayout.Button(names[i])) State(i);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Large inventory (+250 gear)")) { Block("large inventory"); ExtendedRuntime.Shop.Expansions = ShopState.MaxExpansions; ExtendedRuntime.Shop.ApplyCapacity(); int n = GrantRandom(250, Rarity.Common, Rarity.Divine, 60); Changed(); status = "Added " + n + " gear."; }
            if (GUILayout.Button("Large pet collection")) { Block("pets"); foreach (PetDef p in PetCatalog.All) ExtendedRuntime.GrantPet(p.id); Changed(); }
            GUILayout.EndHorizontal();

            GUILayout.Label("Gear");
            GUILayout.BeginHorizontal(); GUILayout.Label("Rarity 0-6"); rarity = IntField(rarity, 0, 6); GUILayout.Label("Item level"); itemLevel = IntField(itemLevel, 1, 200); GUILayout.Label("Type 0-6"); typeIndex = IntField(typeIndex, 0, 6); GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grant gear piece")) { Block("grant gear"); GearDef d = null; foreach (GearDef x in GearCatalog.All) if (x.type == Types[typeIndex] && x.setId == null) { d = x; break; } if (d != null) { GearInstance g = Grant(d, (Rarity)rarity, itemLevel); if (g != null) ExtendedRuntime.DiscoverGear(g); } Changed(); }
            if (GUILayout.Button("Grant 25 random")) { Block("random gear"); status = "Added " + GrantRandom(25, Rarity.Common, Rarity.Divine, itemLevel); Changed(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Set index"); setIndex = IntField(setIndex, 0, GearCatalog.Sets.Count - 1); GUILayout.Label(GearCatalog.Sets[setIndex].name);
            if (GUILayout.Button("Grant set")) { Block("grant set"); GrantSet(GearCatalog.Sets[setIndex], (Rarity)rarity, itemLevel, false); Changed(); }
            if (GUILayout.Button("Grant and equip set")) { Block("equip set"); GrantSet(GearCatalog.Sets[setIndex], (Rarity)rarity, itemLevel, true); Changed(); }
            GUILayout.EndHorizontal();

            GUILayout.Label("Pets, consumables, money");
            GUILayout.BeginHorizontal(); GUILayout.Label("Pet id"); petId = GUILayout.TextField(petId, GUILayout.Width(150));
            if (GUILayout.Button("Grant pet")) { Block("grant pet"); ExtendedRuntime.GrantPet(petId); Changed(); }
            if (GUILayout.Button("+1000 Pet Essence")) { Block("essence"); ExtendedRuntime.Pets.Essence += 1000; ExtendedRuntime.Pets.RaiseChanged(); }
            if (GUILayout.Button("Pets to cap")) { Block("pet levels"); foreach (PetInstance p in ExtendedRuntime.Pets.Pets) p.level = p.LevelCap; Changed(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Grant 5 of every consumable")) { Block("consumables"); foreach (ConsumableDef c in ConsumableState.Defs) ExtendedRuntime.Consumables.Add(c.id, 5); }
            GUILayout.Label("Money"); money = GUILayout.TextField(money, GUILayout.Width(120));
            if (GUILayout.Button("Add money") && double.TryParse(money, out double m)) { Block("money"); ExtendedRuntime.PayMoney(m); }
            GUILayout.EndHorizontal();

            GUILayout.Label("Bestiary mastery simulation (adds to the real arena statistics; saving blocked)");
            GUILayout.BeginHorizontal(); GUILayout.Label("Arena"); arenaIndex = IntField(arenaIndex, 0, WorldCatalog.Arenas.Count - 1); GUILayout.Label("Species 0-5"); speciesIndex = IntField(speciesIndex, 0, 5); GUILayout.Label("Kills"); killCount = IntField(killCount, 1, 1000000);
            if (GUILayout.Button("Add kills"))
            {
                Block("simulated kills"); SavedArenaStats s = WorldRuntime.Progress(WorldCatalog.Arena(arenaIndex).id).stats; s.kills[0] += killCount; s.killsBySpecies[speciesIndex] += killCount;
                ExtendedRuntime.Mastery.Refresh(true); Changed();
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("Achievements, collections, challenges");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Evaluate achievements (pay rewards)")) { Block("achievements"); int n = ExtendedRuntime.Achievements.Evaluate(true); status = n + " newly unlocked."; Changed(); }
            if (GUILayout.Button("Evaluate again (must unlock 0 and pay nothing)")) { Block("achievements"); int n = ExtendedRuntime.Achievements.Evaluate(true); status = "Second evaluation unlocked " + n + " (expected 0)."; }
            if (GUILayout.Button("Discover all collections")) { Block("collections"); foreach (CollectionCategory c in ExtendedRuntime.Collections.Categories) foreach (var kv in ExtendedRuntime.Collections.EntriesOf(c.id)) ExtendedRuntime.Collections.Discover(kv.Key); ExtendedRuntime.Collections.EvaluateMilestones(); Changed(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal(); GUILayout.Label("Challenge id"); challengeId = GUILayout.TextField(challengeId, GUILayout.Width(180));
            if (GUILayout.Button("Start Rookie")) { Block("challenge"); var b = FindAnyObjectByType<ExtendedBinder>(); if (b != null && !ChallengeRuntime.TryStart(challengeId, 0, b.CurrentArenaId, out string why)) status = why; }
            if (GUILayout.Button("Abort")) ChallengeRuntime.Abort("Aborted from dev tools.");
            GUILayout.EndHorizontal();

            GUILayout.Label("Inspection");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Stat sources")) report = Sources(); if (GUILayout.Button("Migration info")) report = Migration();
            if (GUILayout.Button("Run Phase 10 self-test")) report = ExtendedSelfTest.RunAll();
            GUILayout.EndHorizontal();
            GUILayout.TextArea(report, GUILayout.MinHeight(180));
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }

        private static int IntField(int value, int min, int max)
        {
            string s = GUILayout.TextField(value.ToString(), GUILayout.Width(60)); return int.TryParse(s, out int v) ? Mathf.Clamp(v, min, max) : value;
        }
    }
}
#endif
