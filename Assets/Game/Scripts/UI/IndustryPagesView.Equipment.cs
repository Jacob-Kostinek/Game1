using System;
using System.Collections.Generic;
using System.Linq;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>A simple procedural character figure. Each equipment slot colours its body part with the equipped item's rarity (original shapes, no external art).</summary>
    public sealed class EquipmentFigure : VisualElement
    {
        public Func<GearSlot, Color?> ColorOf;
        public EquipmentFigure() { pickingMode = PickingMode.Ignore; generateVisualContent += OnGenerate; }

        private void Poly(Painter2D p, Color c, params Vector2[] pts)
        {
            p.fillColor = c; p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Length; i++) p.LineTo(pts[i]); p.ClosePath(); p.Fill();
        }

        private void OnGenerate(MeshGenerationContext ctx)
        {
            Rect r = contentRect; if (r.width < 10f || r.height < 10f) return;
            Painter2D p = ctx.painter2D;
            float s = Mathf.Min(r.width / 100f, r.height / 200f); float ox = (r.width - 100f * s) * 0.5f, oy = (r.height - 200f * s) * 0.5f;
            Vector2 V(float x, float y) { return new Vector2(ox + x * s, oy + y * s); }
            Color empty = new Color(0.20f, 0.26f, 0.35f), skin = new Color(0.55f, 0.62f, 0.72f);
            Color C(GearSlot slot) { Color? c = ColorOf != null ? ColorOf(slot) : null; return c ?? empty; }
            // legs, boots
            Poly(p, C(GearSlot.Leggings), V(36, 108), V(50, 108), V(48, 160), V(38, 160)); Poly(p, C(GearSlot.Leggings), V(50, 108), V(64, 108), V(62, 160), V(52, 160));
            Poly(p, C(GearSlot.Boots), V(36, 160), V(48, 160), V(50, 176), V(30, 176)); Poly(p, C(GearSlot.Boots), V(52, 160), V(62, 160), V(70, 176), V(50, 176));
            // torso, arms (gloves on hands)
            Poly(p, C(GearSlot.Chestplate), V(32, 56), V(68, 56), V(64, 110), V(36, 110));
            Poly(p, skin * 0.8f, V(22, 58), V(32, 56), V(34, 100), V(26, 102)); Poly(p, skin * 0.8f, V(68, 56), V(78, 58), V(74, 102), V(66, 100));
            Poly(p, C(GearSlot.Gloves), V(22, 98), V(34, 100), V(34, 116), V(20, 114)); Poly(p, C(GearSlot.Gloves), V(66, 100), V(78, 98), V(80, 114), V(66, 116));
            // head, helmet
            p.fillColor = skin; p.BeginPath(); p.Arc(V(50, 38), 14f * s, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
            Poly(p, C(GearSlot.Helmet), V(35, 36), V(38, 22), V(50, 18), V(62, 22), V(65, 36), V(58, 32), V(42, 32));
            // amulet and rings
            p.fillColor = C(GearSlot.Amulet); p.BeginPath(); p.Arc(V(50, 62), 5f * s, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
            p.fillColor = C(GearSlot.Ring1); p.BeginPath(); p.Arc(V(18, 120), 5f * s, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
            p.fillColor = C(GearSlot.Ring2); p.BeginPath(); p.Arc(V(82, 120), 5f * s, Angle.Degrees(0f), Angle.Degrees(360f)); p.ClosePath(); p.Fill();
        }
    }

    public partial class IndustryPagesView
    {
        private string eqTab = "overview", eqSelGear, eqSelWeapon, eqSetFilter = "";
        private int eqTypeFilter, eqRarityFilter, eqSort; private bool eqLockedOnly; private string eqSearch = "";
        private readonly List<GearInstance> eqShown = new List<GearInstance>();
        private readonly List<WeaponInstance> eqWeapons = new List<WeaponInstance>();
        private ListView eqList, eqWeaponList; private VisualElement eqDetail, eqWeaponDetail;
        private static readonly string[] TypeOptions = { "All types", "Helmet", "Chestplate", "Gloves", "Leggings", "Boots", "Amulet", "Ring" };
        private static readonly string[] SortOptions = { "Rarity", "Item level", "Name", "Enhancement" };

        private static string SlotName(GearSlot s) { switch (s) { case GearSlot.PrimaryWeapon: return "Primary weapon"; case GearSlot.SecondaryWeapon: return "Secondary weapon"; case GearSlot.Ring1: return "Ring 1"; case GearSlot.Ring2: return "Ring 2"; default: return s.ToString(); } }

        private void BuildEquipmentPage(VisualElement root)
        {
            ExtReset();
            Header(root, "Wear armour and accessories, carry two weapons, and complete sets. Every bonus goes through the same stat engine as skills and talents.");
            MakeTabs(root, eqTab, id => eqTab = id, "overview", "Overview", "gear", "Armour & accessories", "sets", "Sets", "weapons", "Weapons");
            var body = new VisualElement(); body.style.flexGrow = 1f; body.style.flexShrink = 1f; root.Add(body);
            switch (eqTab)
            {
                case "gear": BuildGearTab(body); break;
                case "sets": BuildSetsTab(body); break;
                case "weapons": BuildWeaponsTab(body); break;
                default: BuildEquipOverview(body); break;
            }
        }

        // ------------------------------------------------------------------ overview: ten slots, figure, totals
        private void BuildEquipOverview(VisualElement body)
        {
            var sc = PageScroll(body);
            var loadout = new VisualElement(); loadout.AddToClassList("uc-loadout"); sc.Add(loadout);
            var colL = new VisualElement(); colL.AddToClassList("uc-loadout__col"); loadout.Add(colL);
            var center = new VisualElement(); center.AddToClassList("uc-loadout__center"); loadout.Add(center);
            var colR = new VisualElement(); colR.AddToClassList("uc-loadout__col"); loadout.Add(colR);
            GearSlot[] left = { GearSlot.Helmet, GearSlot.Chestplate, GearSlot.Gloves, GearSlot.Leggings, GearSlot.Boots };
            GearSlot[] right = { GearSlot.PrimaryWeapon, GearSlot.SecondaryWeapon, GearSlot.Amulet, GearSlot.Ring1, GearSlot.Ring2 };
            foreach (GearSlot slot in left) colL.Add(MakeSlotTile(slot));
            foreach (GearSlot slot in right) colR.Add(MakeSlotTile(slot));
            var fig = new EquipmentFigure(); fig.style.height = 330; fig.style.width = 200; fig.style.flexShrink = 0f;
            fig.ColorOf = s2 => { GearInstance g = ExtendedRuntime.Gear.Equipped(s2); if (s2 == GearSlot.PrimaryWeapon || s2 == GearSlot.SecondaryWeapon) return null; return g != null ? Rc(g.Rarity) : (Color?)null; };
            center.Add(fig); pageLive.Add(() => fig.MarkDirtyRepaint());
            center.Add(L("Character preview", "uc-muted")); center.Add(L("(armour is not yet drawn in the arena)", "uc-muted"));
            // set banner
            var banner = new VisualElement(); banner.AddToClassList("uc-banner"); sc.Add(banner);
            Label setText = L("", "ind-l1"); banner.Add(setText); Label view = L("View sets", "ind-link"); view.pickingMode = PickingMode.Position; view.RegisterCallback<ClickEvent>(e => { eqTab = "sets"; Rebuild(); }); banner.Add(view);
            var sets = new List<KeyValuePair<GearSetDef, int>>();
            pageLive.Add(() => { ExtendedRuntime.Gear.ActiveSets(sets); if (sets.Count == 0) { SetText(setText, "No set pieces equipped"); setText.style.color = new Color(0.66f, 0.71f, 0.79f); return; } sets.Sort((a, b) => b.Value.CompareTo(a.Value)); SetText(setText, sets[0].Key.name + " set \u00B7 " + sets[0].Value + "/5 equipped"); setText.style.color = UiCards.Good; });
            sc.Add(L("BONUSES FROM EQUIPMENT", "ind-section"));
            var stats = new VisualElement(); stats.AddToClassList("uc-row"); sc.Add(stats);
            foreach (StatId st0 in new[] { StatId.MaxHealth, StatId.Defense, StatId.WeaponDamage, StatId.AttackSpeed, StatId.CritChance, StatId.CritDamage, StatId.MoveSpeed, StatId.HealthRegen })
            {
                StatId st = st0; var card = UiCards.StatCard(StatInfo.Name(st), out Label val, out Label sub); val.style.fontSize = 24; card.style.minWidth = 150; stats.Add(card);
                pageLive.Add(() => { SetText(val, StatInfo.Format(st, ProgressionRuntime.Stats.Get(st))); SetText(sub, "final value"); });
            }
        }

        private static string SlotIcon(GearSlot s)
        {
            switch (s) { case GearSlot.PrimaryWeapon: case GearSlot.SecondaryWeapon: return "weapon"; case GearSlot.Helmet: return "helmet"; case GearSlot.Chestplate: return "chestplate"; case GearSlot.Gloves: return "gloves"; case GearSlot.Leggings: return "leggings"; case GearSlot.Boots: return "boots"; case GearSlot.Amulet: return "amulet"; default: return "ring"; }
        }

        private VisualElement MakeSlotTile(GearSlot slot)
        {
            var tile = new UiCards.SlotTile(SlotName(slot).Replace(" weapon", ""), SlotIcon(slot));
            pageLive.Add(() => { SlotInfo(slot, out string name, out string sub, out Color col, out string tg); bool filled = name != "Empty"; tile.SetState(filled, col, filled ? name : "Empty", false); });
            tile.RegisterCallback<ClickEvent>(e => { if (slot >= GearSlot.Helmet) { eqTab = "gear"; eqTypeFilter = slot == GearSlot.Ring2 ? 7 : TypeIndexFor(slot); } else eqTab = "weapons"; Rebuild(); });
            UiKit.Tip(tile, () => { SlotInfo(slot, out string name, out string sub, out Color col, out string tg); return SlotName(slot) + (name == "Empty" ? ": empty" : ": " + name + "\n" + sub); });
            return tile;
        }

        private static int TypeIndexFor(GearSlot s) { switch (s) { case GearSlot.Helmet: return 1; case GearSlot.Chestplate: return 2; case GearSlot.Gloves: return 3; case GearSlot.Leggings: return 4; case GearSlot.Boots: return 5; case GearSlot.Amulet: return 6; default: return 7; } }

        private void SlotInfo(GearSlot slot, out string name, out string sub, out Color color, out string tag)
        {
            name = "Empty"; sub = "Nothing equipped"; color = new Color(0.62f, 0.68f, 0.78f); tag = "";
            var eq = ExtendedRuntime.Equipment;
            if (slot == GearSlot.PrimaryWeapon || slot == GearSlot.SecondaryWeapon)
            {
                WeaponInstance w = eq != null ? (slot == GearSlot.PrimaryWeapon ? eq.Slots.PrimaryWeapon : eq.Slots.SecondaryWeapon) : null;
                if (w == null) return;
                name = WeaponTypeName(w); color = RarityColor(w.Rarity); sub = RarityName(w.Rarity) + " · item level " + w.ItemLevel + " · " + N(w.Damage) + " damage";
                bool active = eq.Slots.ActiveWeapon == w; tag = active ? "In hand" : "";
                return;
            }
            GearInstance g = ExtendedRuntime.Gear.Equipped(slot); if (g == null) return;
            name = g.DisplayName + (g.EnhancementRank > 0 ? "  +" + g.EnhancementRank : ""); color = Rc(g.Rarity);
            GearSetDef set = null; if (g.SetId != null) GearCatalog.TryGetSet(g.SetId, out set);
            sub = RarityNames[(int)g.Rarity] + " · item level " + g.ItemLevel + (set != null ? " · " + set.name + " set" : "");
        }

        // ------------------------------------------------------------------ gear tab: virtual list, filters, details, comparison
        private bool GearMatches(GearInstance g)
        {
            if (eqTypeFilter > 0 && TypeOptions[eqTypeFilter] != (g.Type == GearType.Chestplate ? "Chestplate" : g.Type.ToString())) return false;
            if (eqRarityFilter > 0 && (int)g.Rarity != eqRarityFilter - 1) return false;
            if (eqLockedOnly && !ExtendedRuntime.Gear.IsLocked(g.Id)) return false;
            if (!string.IsNullOrEmpty(eqSetFilter) && g.SetId != eqSetFilter) return false;
            if (!string.IsNullOrEmpty(eqSearch) && g.DisplayName.IndexOf(eqSearch, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        private void RefreshGearList()
        {
            eqShown.Clear(); foreach (GearInstance g in ExtendedRuntime.Gear.Items) if (GearMatches(g)) eqShown.Add(g);
            switch (eqSort)
            {
                case 1: eqShown.Sort((a, b) => b.ItemLevel.CompareTo(a.ItemLevel)); break;
                case 2: eqShown.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase)); break;
                case 3: eqShown.Sort((a, b) => b.EnhancementRank.CompareTo(a.EnhancementRank)); break;
                default: eqShown.Sort((a, b) => { int c = ((int)b.Rarity).CompareTo((int)a.Rarity); return c != 0 ? c : b.ItemLevel.CompareTo(a.ItemLevel); }); break;
            }
            if (eqList != null) eqList.RefreshItems();
            if (eqSelGear != null && ExtendedRuntime.Gear.Find(eqSelGear) == null) eqSelGear = null;
        }

        private void BuildGearTab(VisualElement body)
        {
            Split(body, 0.44f, out VisualElement left, out VisualElement right);
            var bar = Toolbar(left);
            CycleButton(bar, "", TypeOptions, () => eqTypeFilter, v => eqTypeFilter = v, RefreshGearList);
            CycleButton(bar, "Rarity: ", new[] { "All", "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" }, () => eqRarityFilter, v => eqRarityFilter = v, RefreshGearList);
            var setNames = new List<string> { "Any set" }; var setIds = new List<string> { "" }; foreach (GearSetDef s in GearCatalog.Sets) { setNames.Add(s.name); setIds.Add(s.id); }
            CycleButton(bar, "", setNames.ToArray(), () => Math.Max(0, setIds.IndexOf(eqSetFilter)), v => eqSetFilter = setIds[v], RefreshGearList);
            var bar2 = Toolbar(left);
            CycleButton(bar2, "Sort: ", SortOptions, () => eqSort, v => eqSort = v, RefreshGearList);
            Button lk = null; lk = Btn(eqLockedOnly ? "Locked only: on" : "Locked only: off", () => { eqLockedOnly = !eqLockedOnly; lk.text = eqLockedOnly ? "Locked only: on" : "Locked only: off"; RefreshGearList(); }); bar2.Add(lk);
            bar2.Add(UiKit.MakeSearchField("Search gear", s => { eqSearch = s; RefreshGearList(); }, out TextField field));
            left.Add(L("", "ind-muted")); Label count = (Label)left[left.childCount - 1]; pageLive.Add(() => SetText(count, ExtendedRuntime.Gear.Count + " gear pieces · " + ExtendedRuntime.Gear.Used + " / " + ExtendedRuntime.Gear.Capacity + " inventory slots used (weapons and gear share space)"));
            eqList = VirtualList(left, eqShown, 66f, () => { var r = TwoLineRow(66f, out VisualElement ic, out Label a, out Label b, out Label t); r.userData = new Label[] { a, b, t }; r.Insert(0, new VisualElement()); r[0].style.width = 4; r[0].style.height = 44; r[0].style.marginRight = 6; return r; },
                (el, g) =>
                {
                    var ls = (Label[])el.userData; Color c = Rc(g.Rarity); ls[0].text = g.DisplayName + (g.EnhancementRank > 0 ? "  +" + g.EnhancementRank : ""); ls[0].style.color = c;
                    GearSetDef set = null; if (g.SetId != null) GearCatalog.TryGetSet(g.SetId, out set);
                    ls[1].text = RarityNames[(int)g.Rarity] + " · level " + g.ItemLevel + (set != null ? " · " + set.name : ""); ls[2].text = ExtendedRuntime.Gear.IsLocked(g.Id) ? "Locked" : "";
                    el[0].style.backgroundColor = c;
                }, g => { eqSelGear = g.Id; BuildGearDetail(); });
            eqDetail = right; RefreshGearList(); BuildGearDetail();
            extRefresh = () => { RefreshGearList(); BuildGearDetail(); };
        }

        private void BuildGearDetail()
        {
            if (eqDetail == null) return;
            DetailFrame(eqDetail, out VisualElement body, out VisualElement actions); detailLive.Clear();
            GearInstance g = eqSelGear != null ? ExtendedRuntime.Gear.Find(eqSelGear) : null;
            if (g == null) { body.Add(L("Select a piece to see its details and compare it with what you wear.", "ind-muted")); return; }
            Label title = L(g.DisplayName + (g.EnhancementRank > 0 ? "  +" + g.EnhancementRank : ""), "ind-head2__name"); title.style.color = Rc(g.Rarity); body.Add(title);
            GearSetDef set = null; if (g.SetId != null) GearCatalog.TryGetSet(g.SetId, out set);
            body.Add(L(RarityNames[(int)g.Rarity] + " " + GearCatalog.TypeName(g.Type) + " · item level " + g.ItemLevel + " · roll quality " + UiFormat.Percent(g.RollQuality) + (set != null ? " · " + set.name + " set" : ""), "ind-muted"));
            if (g.Definition != null) body.Add(Hint(g.Definition.description));
            body.Add(Section("Stats"));
            GearSlot cmpSlot = GearStore.SlotFor(g.Type); GearInstance worn = ExtendedRuntime.Gear.Equipped(cmpSlot);
            if (g.Type == GearType.Ring && worn != null && ExtendedRuntime.Gear.Equipped(GearSlot.Ring2) == null) worn = null;
            bool isWorn = ExtendedRuntime.Gear.IsEquipped(g.Id);
            for (int i = 0; i < g.Lines.Length; i++)
            {
                double v = g.LineValue(i); var ln = L(FormatLine(g.Lines[i].stat, g.Lines[i].kind, v), "ind-l1"); ln.style.color = v < 0d ? new Color(0.98f, 0.48f, 0.48f) : Color.white; body.Add(ln);
            }
            if (set != null)
            {
                body.Add(Section("Set: " + set.name));
                body.Add(Kv(detailLive, "Pieces equipped", () => ExtendedRuntime.Gear.SetPieces(set.id) + " / 5"));
                foreach (SetBonusDef b in set.bonuses) { SetBonusDef bb = b; Label t = L("", "ind-l2"); t.style.whiteSpace = WhiteSpace.Normal; body.Add(t); detailLive.Add(() => { bool on = ExtendedRuntime.Gear.SetPieces(set.id) >= bb.pieces; SetText(t, (on ? "\u2713 " : "\u2717 ") + bb.pieces + " pieces: " + bb.text); SetClass(t, "ind-good", on); }); }
            }
            if (!isWorn && ExtendedRuntime.Gear.Equipped(cmpSlot) != null || (!isWorn && g.Type == GearType.Ring && ExtendedRuntime.Gear.Equipped(GearSlot.Ring1) != null))
            {
                GearInstance cur = ExtendedRuntime.Gear.Equipped(cmpSlot);
                body.Add(Section("Compared with " + cur.DisplayName));
                var diff = new Dictionary<string, double>(); var kinds = new Dictionary<string, KeyValuePair<StatId, BonusKind>>();
                void Acc(GearInstance gi, double sign) { for (int i = 0; i < gi.Lines.Length; i++) { string k = (int)gi.Lines[i].stat + ":" + (int)gi.Lines[i].kind; diff.TryGetValue(k, out double d); diff[k] = d + sign * gi.LineValue(i); kinds[k] = new KeyValuePair<StatId, BonusKind>(gi.Lines[i].stat, gi.Lines[i].kind); } }
                Acc(g, 1d); Acc(cur, -1d);
                foreach (var kv in diff)
                {
                    if (Math.Abs(kv.Value) < 1e-9) continue; var kk = kinds[kv.Key]; var t = L(FormatLine(kk.Key, kk.Value, kv.Value), "ind-l2"); SetClass(t, "ind-good", kv.Value > 0d); SetClass(t, "ind-bad", kv.Value < 0d); body.Add(t);
                }
            }
            body.Add(Section("Value"));
            body.Add(KvStatic("Sell value", N(GearService.SellValueOf(g))));
            GearService.EnhanceCost(g, out double em, out long es);
            if (g.EnhancementRank < GearConfig.EnhancementCap) { body.Add(KvStatic("Next enhancement (rank " + (g.EnhancementRank + 1) + ")", "+" + (GearConfig.EnhancementPerRank * 100d).ToString("0") + "% stats"));
                body.Add(MoneyLine(detailLive, em)); body.Add(CostLine(detailLive, "metal_scrap", es, true)); }
            else body.Add(L("Fully enhanced.", "ind-muted"));

            string id = g.Id;
            actions.Add(LiveBtn(detailLive, () => isWorn ? "Unequip" : "Equip", () =>
            {
                string why; bool ok = isWorn ? GearService.Unequip(ExtendedRuntime.Gear.SlotOf(id), out why) : GearService.Equip(id, null, out why);
                if (!ok) UiOverlay.Error(why); else RefreshAll();
            }, ButtonKind.Primary, () => { string r; if (GearService.LoadoutLocked(out r)) return r; return null; }));
            if (g.Type == GearType.Ring && !isWorn) actions.Add(LiveBtn(detailLive, () => "Equip as Ring 2", () => { if (!GearService.Equip(id, GearSlot.Ring2, out string why)) UiOverlay.Error(why); else RefreshAll(); }, ButtonKind.Secondary, () => { string r; if (GearService.LoadoutLocked(out r)) return r; return null; }));
            actions.Add(Btn(ExtendedRuntime.Gear.IsLocked(id) ? "Unlock" : "Lock", () => { GearService.SetLocked(id, !ExtendedRuntime.Gear.IsLocked(id)); RefreshAll(); }));
            actions.Add(LiveBtn(detailLive, () => "Enhance", () => { if (!GearService.Enhance(id, out string why)) UiOverlay.Error(why); else RefreshAll(); }, ButtonKind.Secondary, () => { if (g.EnhancementRank >= GearConfig.EnhancementCap) return "Fully enhanced."; GearService.EnhanceCost(g, out double m, out long s); if (!IndustryRuntime_CanScrap(s)) return "Needs " + s + " Metal Scrap."; if (Money < m) return "Not enough money."; return null; }));
            actions.Add(LiveBtn(detailLive, () => "Sell", () => { double sv = GearService.SellValueOf(g); UiOverlay.Confirm("Sell " + g.DisplayName + "?", "You receive " + N(sv) + " money.", "Sell", true, () => { if (!GearService.Sell(id, out double paid, out string why)) UiOverlay.Error(why); else { eqSelGear = null; RefreshAll(); } }); }, ButtonKind.Danger, () => ExtendedRuntime.Gear.ProtectionReason(g) == null ? null : (isWorn ? "Unequip it first." : "Unlock it first.")));
            actions.Add(LiveBtn(detailLive, () => "Salvage", () => { UiOverlay.Confirm("Salvage " + g.DisplayName + "?", "You receive materials (and part of the enhancement cost back).", "Salvage", true, () => { if (!GearService.Salvage(id, out string sum, out string why)) UiOverlay.Error(why); else { eqSelGear = null; UiOverlay.Notify("gear_salvage", "Salvaged", sum, NotificationKind.Good, NotificationPriority.Low, "salvaging"); RefreshAll(); } }); }, ButtonKind.Danger, () => ExtendedRuntime.Gear.ProtectionReason(g) == null ? null : (isWorn ? "Unequip it first." : "Unlock it first.")));
            detailLive.Run();
        }

        private static bool IndustryRuntime_CanScrap(long amount) { return InfinityForge.Industry.IndustryRuntime.Materials.CanAfford("metal_scrap", amount); }
        private void RefreshAll() { extStamp++; extShownStamp = -1; eventDirty = true; }

        // ------------------------------------------------------------------ sets tab
        private void BuildSetsTab(VisualElement body)
        {
            var scroll = PageScroll(body);
            scroll.Add(Hint("Set bonuses come from the stat engine. Pieces drop in the arenas shown on each card; non-set armour is available everywhere."));
            foreach (GearSetDef set in GearCatalog.Sets)
            {
                GearSetDef s = set; var card = new VisualElement(); card.AddToClassList("ind-card");
                var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; card.Add(head);
                var tile = UiCards.IconTile("shield", 52f, s.color, s.color); tile.style.marginRight = 10; head.Add(tile);
                var txt = new VisualElement(); txt.style.flexGrow = 1f; head.Add(txt); txt.Add(L(s.name + " Set", "ind-card__title")); txt.Add(L(s.description, "uc-muted")); txt.Add(L("Found in " + InfinityForge.World.WorldCatalog.Arena(s.minArena).name + " and later arenas", "uc-muted"));
                Label count = L("", "ind-card__title"); head.Add(count);
                var pieces = new VisualElement(); pieces.style.flexDirection = FlexDirection.Row; pieces.style.marginTop = 8; pieces.style.flexShrink = 0f; card.Add(pieces); var tiles = new List<UiCards.SlotTile>();
                foreach (string pid in s.pieceIds)
                {
                    GearCatalog.TryGet(pid, out GearDef d); var t = new UiCards.SlotTile(d.name.Replace(s.name + " ", ""), SlotIcon(GearStore.SlotFor(d.type))); t.style.flexGrow = 1f; t.style.flexBasis = 0f; t.style.marginRight = 6; t.style.height = 74; pieces.Add(t); tiles.Add(t);
                }
                var bonusRows = new List<Label>();
                foreach (SetBonusDef b in s.bonuses) { Label bl = L("", "ind-l2"); bl.style.whiteSpace = WhiteSpace.Normal; bl.style.marginTop = 4; card.Add(bl); bonusRows.Add(bl); }
                var bar = new UiCards.Bar(8f, null, new[] { 0.4f, 0.6f }); bar.style.marginTop = 8; card.Add(bar); Label next = L("", "uc-muted"); next.style.marginTop = 4; card.Add(next);
                pageLive.Add(() =>
                {
                    int eq = ExtendedRuntime.Gear.SetPieces(s.id); SetText(count, eq + " / 5");
                    for (int i = 0; i < s.pieceIds.Count; i++)
                    {
                        bool worn = false, own = false; string pid2 = s.pieceIds[i];
                        for (int sl = 2; sl < 10; sl++) { GearInstance e = ExtendedRuntime.Gear.Equipped((GearSlot)sl); if (e != null && e.DefinitionId == pid2) worn = true; }
                        if (!worn) foreach (GearInstance g in ExtendedRuntime.Gear.Items) if (g.DefinitionId == pid2) own = true;
                        tiles[i].SetState(worn || own, worn ? UiCards.Good : new Color(0.38f, 0.66f, 0.98f), worn ? "Equipped" : own ? "Owned" : "Locked");
                    }
                    int nxt = 0;
                    for (int i = 0; i < s.bonuses.Count; i++) { bool on = eq >= s.bonuses[i].pieces; SetText(bonusRows[i], (on ? "\u2713 " : "\u2022 ") + s.bonuses[i].pieces + " pieces \u2014 " + s.bonuses[i].text); SetClass(bonusRows[i], "ind-good", on); if (!on && nxt == 0) nxt = s.bonuses[i].pieces; }
                    bar.Set(eq / 5d); SetText(next, nxt == 0 ? "All bonuses active." : "Equip " + (nxt - eq) + " more piece(s) for the next bonus.");
                });
                scroll.Add(card);
            }
        }

        // ------------------------------------------------------------------ weapons tab: primary, secondary, switch key
        private void BuildWeaponsTab(VisualElement body)
        {
            Split(body, 0.44f, out VisualElement left, out VisualElement right);
            var eq = ExtendedRuntime.Equipment;
            left.Add(Section("Equipped weapons"));
            foreach (bool secondary in new[] { false, true })
            {
                bool sec = secondary; var card = new VisualElement(); card.AddToClassList("ind-card"); left.Add(card);
                Label t = L("", "ind-card__title"); card.Add(t); Label l = L("", "ind-card__line"); card.Add(l);
                pageLive.Add(() => { WeaponInstance w = sec ? eq.Slots.SecondaryWeapon : eq.Slots.PrimaryWeapon; bool act = w != null && eq.Slots.ActiveWeapon == w; SetText(t, (sec ? "Secondary: " : "Primary: ") + (w != null ? RarityName(w.Rarity) + " " + WeaponTypeName(w) : "empty") + (act ? "   (in hand)" : "")); if (w != null) t.style.color = RarityColor(w.Rarity); SetText(l, w != null ? DpsText(w) : "Equip a weapon from your inventory below."); });
            }
            var ctl = Toolbar(left);
            ctl.Add(LiveBtn(pageLive, () => "Swap primary and secondary", () => { if (!GearService.SwapWeapons(out string why)) UiOverlay.Error(why); }, ButtonKind.Secondary, () => eq.Slots.SecondaryWeapon == null ? "Equip a secondary weapon first." : null));
            ctl.Add(LiveBtn(pageLive, () => "Remove secondary", () => { if (!GearService.UnequipSecondary(out string why)) UiOverlay.Error(why); RefreshAll(); }, ButtonKind.Secondary, () => eq.Slots.SecondaryWeapon == null ? "No secondary weapon." : null));
            left.Add(Section("Switch key"));
            var keyRow = Toolbar(left); Button kb = null;
            kb = Btn("Weapon switch key: " + ExtendedPrefs.SwitchKey, () => { ExtendedPrefs.SwitchKey = ExtendedPrefs.NextAllowed(ExtendedPrefs.SwitchKey); kb.text = "Weapon switch key: " + ExtendedPrefs.SwitchKey; }, ButtonKind.Secondary, "Click to cycle through keys that no other action uses."); keyRow.Add(kb);
            left.Add(Hint("Switching never skips a fire cooldown, and only the weapon in hand contributes weapon-specific stats and mastery. Both equipped weapons are protected from selling, salvaging and robot assignment."));
            left.Add(Section("Your weapons"));
            eqWeapons.Clear(); eqWeaponList = VirtualList(left, eqWeapons, 62f, () => { var r = TwoLineRow(62f, out VisualElement ic, out Label a, out Label b, out Label t) ; r.userData = new Label[] { a, b, t }; return r; },
                (el, w) => { var ls = (Label[])el.userData; ls[0].text = RarityName(w.Rarity) + " " + WeaponTypeName(w); ls[0].style.color = RarityColor(w.Rarity); ls[1].text = "Level " + w.ItemLevel + " · " + DpsText(w); ls[2].text = ""; }, w => { eqSelWeapon = w.Id; BuildWeaponDetail(); });
            eqWeaponDetail = right; RefreshWeaponList(); BuildWeaponDetail();
            extRefresh = () => { RefreshWeaponList(); BuildWeaponDetail(); };
        }

        private string DpsText(WeaponInstance w)
        {
            if (!TryDefinition(w, out WeaponDefinition d)) return "";
            WeaponStats s = WeaponController.EffectiveFor(WeaponStats.FromInstance(w, d), (int)d.category);
            return N(s.Damage) + " damage · " + s.ShotsPerSecond.ToString("0.##", Inv) + " shots/s · " + N(s.Damage * s.ShotsPerSecond) + " DPS";
        }

        private void RefreshWeaponList()
        {
            eqWeapons.Clear(); var inv = IndustryContext.Inventory; if (inv != null) foreach (WeaponInstance w in inv.Inventory.Items) eqWeapons.Add(w);
            eqWeapons.Sort((a, b) => { int c = ((int)b.Rarity).CompareTo((int)a.Rarity); return c != 0 ? c : b.ItemLevel.CompareTo(a.ItemLevel); });
            if (eqWeaponList != null) eqWeaponList.RefreshItems();
        }

        private void BuildWeaponDetail()
        {
            if (eqWeaponDetail == null) return;
            DetailFrame(eqWeaponDetail, out VisualElement body, out VisualElement actions);
            var inv = IndustryContext.Inventory; WeaponInstance w = inv != null && eqSelWeapon != null ? inv.Inventory.Find(eqSelWeapon) : null;
            if (w == null) { body.Add(L("Select a weapon from your inventory to equip it as primary or secondary.", "ind-muted")); return; }
            Label title = L(RarityName(w.Rarity) + " " + WeaponTypeName(w), "ind-head2__name"); title.style.color = RarityColor(w.Rarity); body.Add(title);
            body.Add(L("Item level " + w.ItemLevel + (w.EnhancementRank > 0 ? " · enhancement +" + w.EnhancementRank : ""), "ind-muted"));
            body.Add(L(DpsText(w), "ind-l1"));
            var eq = ExtendedRuntime.Equipment; string id = w.Id;
            actions.Add(Btn("Equip as primary", () => { if (!GearService.EquipWeaponToSlot(id, false, out string why)) UiOverlay.Error(why); RefreshAll(); }, ButtonKind.Primary));
            actions.Add(Btn("Equip as secondary", () => { if (!GearService.EquipWeaponToSlot(id, true, out string why)) UiOverlay.Error(why); RefreshAll(); }));
        }
    }
}
