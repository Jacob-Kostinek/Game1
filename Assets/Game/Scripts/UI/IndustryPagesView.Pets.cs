using System;
using System.Collections.Generic;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string petTab = "overview", petSel; private int petRarityFilter, petOwnFilter;
        private readonly List<PetDef> petShown = new List<PetDef>();
        private readonly List<PetInstance> petOwned = new List<PetInstance>();
        private VisualElement petDetail;

        private static string AbilityText(PetAbility a)
        {
            switch (a)
            {
                case PetAbility.Scavenger: return "Scavenger: sometimes finds extra money when you defeat an enemy.";
                case PetAbility.Striker: return "Striker: fires small shots at nearby enemies (a fraction of your own damage; total capped).";
                case PetAbility.Collector: return "Collector: picks up drops within a small radius. Auto Collection from the facility is still stronger.";
                default: return "Fortune: slightly improves the chance that a kill drops something.";
            }
        }
        private static string SourceText(PetDef d)
        {
            switch (d.source)
            {
                case PetSource.Drop: return "Drops from " + d.dropFrom + " in " + InfinityForge.World.WorldCatalog.Arena(d.arenaIndex).name + " (" + (d.dropChance * 100d).ToString("0.###", Inv) + "% per kill).";
                case PetSource.BossDrop: return "Drops from boss " + d.dropFrom + " (" + (d.dropChance * 100d).ToString("0.##", Inv) + "% per defeat).";
                case PetSource.Shop: return "Sold in the Shop.";
                default: return "Reward: " + (d.rewardKey ?? "complete a milestone") + ".";
            }
        }
        private static string PetBonusText(PetDef d, double potency) { return FormatLine(d.stat, d.kind, d.baseValue * potency); }

        private void BuildPetsPage(VisualElement root)
        {
            ExtReset();
            Header(root, "Pets follow you, level only while active, and give a stat bonus plus one ability. Duplicates turn into Pet Essence.");
            var bar = new VisualElement(); bar.style.flexDirection = FlexDirection.Row; bar.style.flexShrink = 0f; root.Add(bar);
            MakeTabs(bar, petTab, id => petTab = id, "overview", "Overview", "collection", "Collection", "active", "Active", "training", "Training", "enhancement", "Enhancement", "evolution", "Evolution");
            var body = new VisualElement(); body.style.flexGrow = 1f; body.style.flexShrink = 1f; root.Add(body);
            switch (petTab)
            {
                case "collection": BuildPetCollection(body); break;
                case "active": BuildPetActive(body); break;
                case "training": BuildPetTraining(body); break;
                case "enhancement": BuildPetEnhancement(body); break;
                case "evolution": BuildPetEvolution(body); break;
                default: BuildPetOverview(body); break;
            }
        }

        private void BuildPetOverview(VisualElement body)
        {
            var ps = ExtendedRuntime.Pets; var sc = PageScroll(body);
            sc.Add(Section("Summary"));
            sc.Add(Kv(pageLive, "Species discovered", () => ps.DiscoveredCount + " / " + PetCatalog.All.Count));
            sc.Add(Kv(pageLive, "Pets owned", () => ps.Pets.Count.ToString()));
            sc.Add(Kv(pageLive, "Active slots", () => ps.ActiveIds.Count + " / " + ps.UnlockedSlots + " (more at character level " + NextSlotLevel(ps) + ")"));
            sc.Add(Kv(pageLive, "Pet Essence", () => N(ps.Essence)));
            sc.Add(Kv(pageLive, "Pet Training skill", () => "level " + ExtendedRuntime.SkillLevel("pet_training") + " (+" + (0.5d * ExtendedRuntime.SkillLevel("pet_training")).ToString("0.#", Inv) + "% pet XP)"));
            sc.Add(Kv(pageLive, "Beast Mastery skill", () => "level " + ExtendedRuntime.SkillLevel("beast_mastery") + " (+" + (0.3d * ExtendedRuntime.SkillLevel("beast_mastery")).ToString("0.#", Inv) + "% pet potency)"));
            sc.Add(Section("Abilities of active pets"));
            foreach (PetAbility a in Enum.GetValues(typeof(PetAbility))) { PetAbility ab = a; sc.Add(Kv(pageLive, ab.ToString(), () => ps.AbilityPower(ab) > 0d ? "power " + ps.AbilityPower(ab).ToString("0.##", Inv) : "none active")); sc.Add(Hint(AbilityText(ab))); }
            sc.Add(Section("Visuals"));
            Button vb = null; vb = Btn("Pet models in the arena: " + (ExtendedPrefs.PetVisuals ? "on" : "off"), () => { ExtendedPrefs.PetVisuals = !ExtendedPrefs.PetVisuals; vb.text = "Pet models in the arena: " + (ExtendedPrefs.PetVisuals ? "on" : "off"); }, ButtonKind.Secondary, "Hides the follower models to reduce clutter. Bonuses and abilities keep working.");
            sc.Add(vb);
            sc.Add(Hint("Pet abilities and XP come from real kill events, never from the models. Pets never receive duplicate kill rewards."));
        }
        private static int NextSlotLevel(PetState ps) { int n = ps.UnlockedSlots; return n < PetConfig.SlotUnlockLevel.Length ? PetConfig.SlotUnlockLevel[n] : 0; }

        // collection ---------------------------------------------------------
        private UiCards.CardGrid<PetDef> petGrid;
        private void RefreshPetList()
        {
            petShown.Clear(); var ps = ExtendedRuntime.Pets;
            foreach (PetDef d in PetCatalog.All)
            {
                if (petRarityFilter > 0 && (int)d.rarity != petRarityFilter - 1) continue;
                bool own = ps.Owns(d.id);
                if (petOwnFilter == 1 && !own) continue; if (petOwnFilter == 2 && own) continue;
                petShown.Add(d);
            }
            if (petGrid != null) petGrid.SetItems(petShown);
        }

        private void BuildPetCollection(VisualElement body)
        {
            Split(body, 0.60f, out VisualElement left, out VisualElement right);
            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.justifyContent = Justify.SpaceBetween; head.style.flexShrink = 0f; left.Add(head);
            head.Add(L("PET COLLECTION", "ind-section")); Label disc = L("", "uc-muted"); head.Add(disc);
            pageLive.Add(() => SetText(disc, ExtendedRuntime.Pets.DiscoveredCount + " / " + PetCatalog.All.Count + " discovered"));
            var bar = Toolbar(left);
            CycleButton(bar, "Rarity: ", new[] { "All", "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" }, () => petRarityFilter, v => petRarityFilter = v, RefreshPetList);
            CycleButton(bar, "Show: ", new[] { "All", "Owned", "Missing" }, () => petOwnFilter, v => petOwnFilter = v, RefreshPetList);
            petGrid = new UiCards.CardGrid<PetDef>(150f, 158f,
                () => { var c = new UiCards.ItemCard(150f, 46f, false); c.Art.style.height = 46; c.Title.style.unityTextAlign = TextAnchor.MiddleCenter; return c; },
                (el, d, idx) =>
                {
                    var c = (UiCards.ItemCard)el; var ps = ExtendedRuntime.Pets; bool disc2 = ps.IsDiscovered(d.id); PetInstance inst = null; foreach (PetInstance p in ps.Pets) if (p.speciesId == d.id) { inst = p; break; }
                    Color rc = Rc(d.rarity); UiCards.SetBorder(c, disc2 ? rc : UiCards.LockedBorder); c.ShowIcon(disc2 ? "pet" : "lock", disc2 ? d.color : new Color(0.66f, 0.71f, 0.79f));
                    c.Art.style.backgroundImage = StyleKeyword.None;
                    if (disc2) { Texture2D art = ItemPreviewService.Thumbnail("Item_Pet_" + Mathf.Clamp(d.shape, 0, 6), d.color); if (art != null) { c.Art.style.backgroundImage = new StyleBackground(art); c.ArtIcon.style.display = DisplayStyle.None; } }
                    c.Title.text = disc2 ? d.name : "Undiscovered"; c.SetRarity((int)d.rarity, rc);
                    c.Line1.text = inst != null ? "Lv. " + inst.level + (ps.IsActive(inst.id) ? " \u00B7 Active" : "") : disc2 ? "Not owned" : "???"; c.Line2.text = disc2 ? PetBonusText(d, 1d) : "???";
                    UiCards.SetClass(c, "uc-card--selected", petSel == d.id);
                }, d => { petSel = d.id; petGrid.Refresh(); BuildPetCollectionDetail(); }, 8f);
            left.Add(petGrid);
            petDetail = right; RefreshPetList(); BuildPetCollectionDetail();
            extRefresh = () => { RefreshPetList(); BuildPetCollectionDetail(); };
        }

        private void BuildPetCollectionDetail()
        {
            if (petDetail == null) return;
            DetailFrame(petDetail, out VisualElement body, out VisualElement actions); detailLive.Clear();
            if (petSel == null || !PetCatalog.TryGet(petSel, out PetDef d)) { body.Add(L("Select a species. Undiscovered species can be inspected: you only learn how to find them, they are not marked as discovered.", "ind-muted")); return; }
            var ps = ExtendedRuntime.Pets; bool disc = ps.IsDiscovered(d.id); PetInstance inst = null; foreach (PetInstance p in ps.Pets) if (p.speciesId == d.id) { inst = p; break; }
            Label title = L(disc ? d.name : "Undiscovered pet", "ind-head2__name"); title.style.color = Rc(d.rarity); body.Add(title);
            body.Add(L(RarityNames[(int)d.rarity] + " · ability " + d.ability, "ind-muted"));
            if (disc) body.Add(Hint(d.description));
            body.Add(Section("Bonus"));
            body.Add(L(PetBonusText(d, inst != null ? inst.Potency : 1d) + (inst != null ? " (current)" : " (level 1)"), "ind-l1"));
            body.Add(Hint(AbilityText(d.ability)));
            body.Add(Section("How to get it"));
            body.Add(Hint(SourceText(d)));
            if (d.Craftable)
            {
                body.Add(Hint("Guaranteed alternative: craft it with Monster Essence and money once its arena" + (d.source == PetSource.BossDrop ? " is unlocked and the boss is defeated." : " is unlocked.")));
                body.Add(MoneyLine(detailLive, d.CraftMoney)); body.Add(CostLine(detailLive, "monster_essence", d.CraftEssence, true));
            }
            string id = d.id;
            if (d.Craftable) actions.Add(LiveBtn(detailLive, () => "Craft", () => { if (!GearService.CraftPet(id, out string why)) UiOverlay.Error(why); else RefreshAll(); }, ButtonKind.Primary, () => { GearService.CraftPetCheck(id, out string why); return why; }));
            if (inst != null) { string iid = inst.id; actions.Add(Btn(ps.IsActive(iid) ? "Deactivate" : "Activate", () => { string why; bool ok = ps.IsActive(iid) ? GearService.DeactivatePet(iid, out why) : GearService.ActivatePet(iid, out why); if (!ok) UiOverlay.Error(why); RefreshAll(); }, ButtonKind.Secondary)); }
        }

        // active ----------------------------------------------------------------
        private void BuildPetActive(VisualElement body)
        {
            var ps = ExtendedRuntime.Pets; var sc = PageScroll(body);
            sc.Add(Hint("Active pets level up, apply their bonus and use their ability. Slots unlock at character levels " + string.Join(", ", PetConfig.SlotUnlockLevel) + ". Pets cannot be changed during a challenge that locks the loadout."));
            for (int i = 0; i < PetConfig.SlotUnlockLevel.Length; i++)
            {
                int slot = i; var card = new VisualElement(); card.AddToClassList("ind-card"); sc.Add(card);
                Label t = L("", "ind-card__title"); card.Add(t); Label l = L("", "ind-card__line"); card.Add(l); Label x = L("", "ind-muted"); card.Add(x);
                var xpBar = Bar(); card.Add(xpBar); string pid = null;
                var act = Toolbar(card); var un = Btn("Deactivate", () => { if (pid != null) { if (!GearService.DeactivatePet(pid, out string why)) UiOverlay.Error(why); RefreshAll(); } }); act.Add(un);
                pageLive.Add(() =>
                {
                    bool open = slot < ps.UnlockedSlots; PetInstance p = open && slot < ps.ActiveIds.Count ? ps.Find(ps.ActiveIds[slot]) : null; pid = p != null ? p.id : null;
                    SetText(t, "Slot " + (slot + 1) + (open ? "" : " (locked)")); xpBar.style.display = p != null ? DisplayStyle.Flex : DisplayStyle.None; un.style.display = p != null ? DisplayStyle.Flex : DisplayStyle.None;
                    if (!open) { SetText(l, "Unlocks at character level " + PetConfig.SlotUnlockLevel[slot] + "."); SetText(x, ""); return; }
                    if (p == null) { SetText(l, "Empty. Activate a pet from the list below."); SetText(x, ""); return; }
                    SetText(l, p.Def.name + " · level " + p.level + " / " + p.LevelCap + " · " + PetBonusText(p.Def, p.Potency)); SetText(x, p.level >= p.LevelCap ? "At level cap" : "XP " + N(p.xp) + " / " + N(PetConfig.XpToNext(p.level))); SetBar(xpBar, p.level >= p.LevelCap ? 1d : p.xp / PetConfig.XpToNext(p.level));
                });
            }
            sc.Add(Section("Your pets"));
            var list = new VisualElement(); sc.Add(list);
            ownedPetListBuilder = () =>
            {
                list.Clear(); var all = new List<PetInstance>(ps.Pets); all.Sort((a, b) => ((int)b.Def.rarity).CompareTo((int)a.Def.rarity));
                if (all.Count == 0) list.Add(L("You do not own any pets yet.", "ind-muted"));
                foreach (PetInstance p in all)
                {
                    PetInstance pp = p; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 52; row.style.flexShrink = 0f;
                    Stack(row, "", out Label a, out Label b); a.text = pp.Def.name; a.style.color = Rc(pp.Def.rarity); b.text = "Level " + pp.level + " / " + pp.LevelCap + " · " + PetBonusText(pp.Def, pp.Potency);
                    Button btn = null; btn = Btn(ps.IsActive(pp.id) ? "Deactivate" : "Activate", () => { string why; bool ok = ps.IsActive(pp.id) ? GearService.DeactivatePet(pp.id, out why) : GearService.ActivatePet(pp.id, out why); if (!ok) UiOverlay.Error(why); RefreshAll(); }); row.Add(btn); list.Add(row);
                }
            };
            ownedPetListBuilder(); extRefresh = () => ownedPetListBuilder();
        }
        private Action ownedPetListBuilder;

        // training ---------------------------------------------------------------
        private void BuildPetTraining(VisualElement body)
        {
            var ps = ExtendedRuntime.Pets; var sc = PageScroll(body);
            sc.Add(Hint("Pets gain XP from kills made while they are active. There is no way to buy pet levels, so the pets you actually use are the ones that grow. Pet Training (skill) raises pet XP; Beast Mastery raises pet potency."));
            sc.Add(Kv(pageLive, "XP per normal kill", () => (PetConfig.KillXpNormal * (1d + 0.005d * ExtendedRuntime.SkillLevel("pet_training"))).ToString("0.###", Inv) + " per active pet"));
            foreach (PetInstance p0 in ps.Pets)
            {
                PetInstance p = p0; var card = new VisualElement(); card.AddToClassList("ind-card"); sc.Add(card);
                Label t = L("", "ind-card__title"); card.Add(t); var xpBar = Bar(); card.Add(xpBar); Label x = L("", "ind-muted"); card.Add(x);
                pageLive.Add(() => { SetText(t, p.Def.name + " · level " + p.level + " / " + p.LevelCap + (ps.IsActive(p.id) ? " · active" : " · inactive (not gaining XP)")); t.style.color = Rc(p.Def.rarity); bool cap = p.level >= p.LevelCap; SetBar(xpBar, cap ? 1d : p.xp / PetConfig.XpToNext(p.level)); SetText(x, cap ? "Level cap reached. Evolve to raise it." : "XP " + N(p.xp) + " / " + N(PetConfig.XpToNext(p.level))); });
            }
            if (ps.Pets.Count == 0) sc.Add(L("No pets owned yet.", "ind-muted"));
        }

        // enhancement / evolution -------------------------------------------------
        private void BuildPetEnhancement(VisualElement body)
        {
            var ps = ExtendedRuntime.Pets; var sc = PageScroll(body);
            sc.Add(Hint("Spend Pet Essence to raise a pet's potency by " + (PetConfig.EnhancePotency * 100d).ToString("0") + "% per rank (up to rank " + PetConfig.MaxEnhancement + "). Essence comes from duplicate pets."));
            sc.Add(Kv(pageLive, "Pet Essence", () => N(ps.Essence)));
            foreach (PetInstance p0 in ps.Pets)
            {
                PetInstance p = p0; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 56; row.style.flexShrink = 0f; sc.Add(row);
                Stack(row, "", out Label a, out Label b);
                var btn = LiveBtn(pageLive, () => p.enhancement >= PetConfig.MaxEnhancement ? "Maxed" : "Enhance (" + PetConfig.EnhanceEssence(p.enhancement + 1) + ")", () => { if (!ps.TryEnhance(p.id, out string why)) UiOverlay.Error(why); }, ButtonKind.Primary, () => { if (p.enhancement >= PetConfig.MaxEnhancement) return "Fully enhanced."; long c = PetConfig.EnhanceEssence(p.enhancement + 1); return ps.Essence < c ? "Needs " + c + " Pet Essence." : null; });
                row.Add(btn);
                pageLive.Add(() => { SetText(a, p.Def.name + " · rank " + p.enhancement + " / " + PetConfig.MaxEnhancement); a.style.color = Rc(p.Def.rarity); SetText(b, PetBonusText(p.Def, p.Potency)); });
            }
            if (ps.Pets.Count == 0) sc.Add(L("No pets owned yet.", "ind-muted"));
        }

        private void BuildPetEvolution(VisualElement body)
        {
            var ps = ExtendedRuntime.Pets; var sc = PageScroll(body);
            sc.Add(Hint("A pet at its level cap can evolve (twice at most). Evolution keeps level and rank, raises the level cap by " + PetConfig.EvolutionLevelCap + " and multiplies potency by " + PetConfig.EvolutionPotency[1].ToString("0.0#", Inv) + " then " + PetConfig.EvolutionPotency[2].ToString("0.0#", Inv) + ". Nothing resets."));
            foreach (PetInstance p0 in ps.Pets)
            {
                PetInstance p = p0; var card = new VisualElement(); card.AddToClassList("ind-card"); sc.Add(card);
                Label t = L("", "ind-card__title"); card.Add(t); Label l = L("", "ind-card__line"); card.Add(l);
                var costBox = new VisualElement(); card.Add(costBox); int shownTier = -1;
                var btn = LiveBtn(pageLive, () => p.evolution >= PetConfig.MaxEvolution ? "Fully evolved" : "Evolve", () => { if (!ps.TryEvolve(p.id, out string why)) UiOverlay.Error(why); }, ButtonKind.Primary, () => { if (p.evolution >= PetConfig.MaxEvolution) return "Fully evolved."; if (p.level < p.LevelCap) return "Reach level " + p.LevelCap + " first."; int to = p.evolution + 1; if (ps.Essence < PetConfig.EvolveEssence(to)) return "Needs " + PetConfig.EvolveEssence(to) + " Pet Essence."; if (Money < PetConfig.EvolveMoney(to, p.Def.rarity)) return "Not enough money."; return null; });
                card.Add(btn);
                pageLive.Add(() =>
                {
                    SetText(t, p.Def.name + " · evolution " + p.evolution + " / " + PetConfig.MaxEvolution); t.style.color = Rc(p.Def.rarity); SetText(l, "Level " + p.level + " / " + p.LevelCap + " · " + PetBonusText(p.Def, p.Potency));
                    if (shownTier != p.evolution) { shownTier = p.evolution; costBox.Clear(); if (p.evolution < PetConfig.MaxEvolution) { int to = p.evolution + 1; costBox.Add(MoneyLine(detailLive, PetConfig.EvolveMoney(to, p.Def.rarity))); costBox.Add(L("Pet Essence: " + PetConfig.EvolveEssence(to), "ind-muted")); } }
                });
            }
            if (ps.Pets.Count == 0) sc.Add(L("No pets owned yet.", "ind-muted"));
        }
    }
}
