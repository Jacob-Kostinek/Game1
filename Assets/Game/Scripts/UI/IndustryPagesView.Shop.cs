using System;
using System.Collections.Generic;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        // ======================================================================= Shop
        private string shopCat = "Weapons", shopSel;
        private static readonly string[] ShopCats = { "Weapons", "Armour", "Accessories", "Materials", "Consumables", "Expansions", "Pets", "Cosmetics" };
        private readonly List<ShopOffer> shopShown = new List<ShopOffer>();
        private VisualElement shopDetail;

        private UiCards.CardGrid<ShopOffer> shopGrid;
        private void BuildShopPage(VisualElement root)
        {
            ExtReset(); var sh = ExtendedRuntime.Shop;
            Header(root, "Everything here costs in-game money only. Prices are always well above what the same item sells for, so buying never loops into profit.");
            var tabs = Toolbar(root);
            foreach (string c0 in ShopCats) { string c = c0; Chip(tabs, c, shopCat == c, () => { shopCat = c; shopSel = null; Rebuild(); }); }
            Split(root, 0.62f, out VisualElement left, out VisualElement right);
            shopGrid = new UiCards.CardGrid<ShopOffer>(190f, 214f,
                () => { var c = new UiCards.ItemCard(190f, 92f, true); return c; },
                (el, o, idx) =>
                {
                    var c = (UiCards.ItemCard)el; bool seen = sh.CanSee(o); bool maxed = o.limit > 0 && sh.Bought(o.id) >= o.limit;
                    c.Title.text = o.name; c.SetRarity(0, Color.white, false);
                    bool shown = ShopArt(c, o); c.SetLocked(!seen);
                    c.Line1.text = o.description; c.Line2.text = o.limit > 0 ? sh.Bought(o.id) + " / " + o.limit + " bought" : "";
                    c.Price.text = maxed ? "Owned" : seen ? UiFormat.Number(o.Price) : "Locked"; c.Price.style.color = maxed ? UiCards.Good : (seen && Money < o.Price ? new Color(0.98f, 0.48f, 0.48f) : new Color(0.96f, 0.77f, 0.26f));
                    UiCards.SetClass(c, "uc-card--selected", shopSel == o.id);
                    c.Btn.text = maxed ? "Owned" : "View item"; c.Btn.userData = o.id;
                    if (c.Btn.userData is string && c.Btn.ClassListContains("uc-bound") == false) { c.Btn.AddToClassList("uc-bound"); c.Btn.clicked += () => { if (c.userData is int ix && ix >= 0 && ix < shopShown.Count) { shopSel = shopShown[ix].id; shopGrid.Refresh(); BuildShopDetail(); } }; }
                }, o => { shopSel = o.id; shopGrid.Refresh(); BuildShopDetail(); }, 8f);
            left.Add(shopGrid);
            shopDetail = right; RefreshShop(); BuildShopDetail();
            extRefresh = () => { RefreshShop(); BuildShopDetail(); };
            if (shopCat == "Consumables") { left.Add(Section("Your consumables")); BuildConsumableStrip(left); }
        }

        /// <summary>Real thumbnails for weapons; category icons for everything else (never an invented picture).</summary>
        private bool ShopArt(UiCards.ItemCard c, ShopOffer o)
        {
            c.Art.style.backgroundImage = StyleKeyword.Null; c.ShowIcon(null, Color.white);
            if (o.id.StartsWith("weapon:") && IndustryContext.Equipment != null && IndustryContext.Equipment.Catalog.TryGetDefinition(o.id.Substring(7), out WeaponDefinition def)) { SetThumb(c.Art, def, Rarity.Common); return true; }
            string icon = "star"; Color tint = new Color(0.62f, 0.72f, 0.86f);
            if (o.id.StartsWith("armor:")) icon = o.id.Substring(6) == "chestplate" ? "chestplate" : o.id.Substring(6);
            else if (o.id.StartsWith("accessory:")) icon = o.id.Contains("ring") ? "ring" : "amulet";
            else if (o.id.StartsWith("material:")) icon = "mining"; else if (o.id.StartsWith("consumable:")) { ConsumableDef cd = ConsumableState.Get(o.id.Substring(11)); icon = cd != null ? cd.icon : "burst"; tint = new Color(0.96f, 0.77f, 0.26f); }
            else if (o.id.StartsWith("pet:")) icon = "pet"; else if (o.id.StartsWith("essence:")) icon = "pet"; else if (o.id == "expansion") icon = "inventory"; else if (o.id.StartsWith("title:")) icon = "trophy";
            c.ShowIcon(UiIcons.Has(icon) ? icon : "star", tint); return false;
        }

        private void RefreshShop()
        {
            shopShown.Clear(); foreach (ShopOffer o in ExtendedRuntime.Shop.Offers) if (o.category == shopCat) shopShown.Add(o);
            if (shopGrid != null) shopGrid.SetItems(shopShown);
        }

        private void BuildConsumableStrip(VisualElement host)
        {
            var cs = ExtendedRuntime.Consumables;
            foreach (ConsumableDef d0 in ConsumableState.Defs)
            {
                ConsumableDef d = d0; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 50; row.style.flexShrink = 0f; host.Add(row);
                Stack(row, "", out Label a, out Label b);
                var btn = LiveBtn(pageLive, () => "Use", () => { if (!cs.Use(d.id, out string why)) UiOverlay.Error(why); }, ButtonKind.Secondary, () => ChallengeRuntime.BlocksConsumables ? "Disabled in this challenge." : cs.Count(d.id) <= 0 ? "You have none." : null);
                row.Add(btn);
                pageLive.Add(() => { double rem = cs.RemainingOf(d.id); SetText(a, d.name + " ×" + cs.Count(d.id)); SetText(b, rem > 0d ? "Active: " + UiFormat.Duration(rem) + " of gameplay left" : "Not active"); SetClass(b, "ind-good", rem > 0d); });
            }
            host.Add(Hint("Durations count gameplay time only (paused, in menus and offline time do not drain them). Using an active one refreshes its duration; effects never stack with themselves."));
        }

        private void BuildShopDetail()
        {
            if (shopDetail == null) return;
            DetailFrame(shopDetail, out VisualElement body, out VisualElement actions); detailLive.Clear(); var sh = ExtendedRuntime.Shop;
            ShopOffer o = null; foreach (ShopOffer x in sh.Offers) if (x.id == shopSel) o = x;
            if (shopCat == "Expansions")
            {
                body.Add(L("Inventory expansion", "ind-head2__name")); body.Add(Hint("Adds " + ShopState.ExpansionSlots + " item slots. Weapons, armour and accessories share the space. Materials have no storage limit."));
                body.Add(Kv(detailLive, "Current capacity", () => ExtendedRuntime.Gear.Capacity.ToString()));
                body.Add(Kv(detailLive, "After next expansion", () => sh.Expansions >= ShopState.MaxExpansions ? "maximum reached" : (ExtendedRuntime.Gear.Capacity + ShopState.ExpansionSlots).ToString()));
                body.Add(Kv(detailLive, "Expansions bought", () => sh.Expansions + " / " + ShopState.MaxExpansions));
                body.Add(Kv(detailLive, "Maximum capacity", () => (sh.BaseCapacity + ShopState.MaxExpansions * ShopState.ExpansionSlots).ToString()));
                body.Add(Section("Next cost")); body.Add(MoneyLine(detailLive, ShopState.ExpansionCost(sh.Expansions)));
                actions.Add(LiveBtn(detailLive, () => "Buy expansion", () => { if (!sh.TryBuy("expansion", out string why)) UiOverlay.Error(why); }, ButtonKind.Primary, () => sh.Expansions >= ShopState.MaxExpansions ? "Fully expanded." : Money < ShopState.ExpansionCost(sh.Expansions) ? "Not enough money." : null));
                return;
            }
            if (o == null) { body.Add(L("Select an offer to see what is fixed and what is randomised.", "ind-muted")); return; }
            body.Add(L(o.name, "ind-head2__name")); body.Add(Hint(o.description));
            if (!string.IsNullOrEmpty(o.detail)) { body.Add(Section("Fixed and random parts")); body.Add(Hint(o.detail)); }
            if (!sh.CanSee(o)) body.Add(L(o.requirementText ?? "Not available yet.", "ind-bad"));
            body.Add(Section("Cost")); body.Add(MoneyLine(detailLive, o.Price));
            if (o.materialId != null) body.Add(CostLine(detailLive, o.materialId, o.materialAmount, true));
            if (o.limit > 0) body.Add(KvStatic("Purchase limit", sh.Bought(o.id) + " / " + o.limit));
            string id = o.id;
            actions.Add(LiveBtn(detailLive, () => "Buy", () => { if (!sh.TryBuy(id, out string why)) UiOverlay.Error(why); }, ButtonKind.Primary, () => { if (!sh.CanSee(o)) return o.requirementText ?? "Not available yet."; if (o.limit > 0 && sh.Bought(o.id) >= o.limit) return "Already purchased."; if (Money < o.Price) return "Not enough money."; return null; }));
        }

        // ======================================================================= Challenges
        private string chSel; private int chTier;
        private static readonly Color[] TierColors = { new Color(0.48f, 0.66f, 0.84f), new Color(0.38f, 0.78f, 0.55f), new Color(0.66f, 0.51f, 0.94f), new Color(0.96f, 0.77f, 0.26f) };
        private static string ChallengeIcon(string category)
        {
            switch (category) { case "Survival": return "survival"; case "Time Trial": return "timer"; case "Horde": return "horde"; case "Boss Rush": return "bosses"; case "Damage Trial": return "burst"; case "Endurance": return "shield"; default: return "restricted"; }
        }
        private static string TargetText(ChallengeDef d, int tier)
        {
            double t = ChallengeRuntime.TargetFor(d, tier);
            switch (d.kind) { case ChallengeKind.Damage: return "Deal " + UiFormat.Number(t) + " damage"; case ChallengeKind.BossFight: return t <= 1d ? "Defeat the boss" : "Defeat the boss " + UiFormat.Number(t) + " times"; case ChallengeKind.Survive: return "Survive " + UiFormat.Duration(t); default: return "Defeat " + UiFormat.Number(t) + " enemies"; }
        }
        /// <summary>Survival challenges have no separate time limit (the target IS the time), so they never show "0 seconds".</summary>
        private static string LimitText(ChallengeDef d, int tier)
        {
            double lim = ChallengeRuntime.TimeLimitFor(d, tier);
            if (d.kind == ChallengeKind.Survive || lim <= 0d) return "No separate limit";
            return UiFormat.Duration(lim);
        }

        private void BuildChallengesPage(VisualElement root)
        {
            ExtReset();
            Header(root, "Fixed-difficulty trials. The first clear of each tier pays its full reward; repeat clears pay 10%. Records are kept forever.");
            var banner = new VisualElement(); banner.AddToClassList("ind-banner"); root.Add(banner); Label bl = L("", "ind-l1"); banner.Add(bl); var bb = Toolbar(banner);
            var abort = Btn("Abort challenge", () => { ChallengeRuntime.Abort("Challenge aborted."); RefreshAll(); }, ButtonKind.Danger); bb.Add(abort); var dismiss = Btn("Dismiss result", () => { ChallengeRuntime.DismissResult(); RefreshAll(); }); bb.Add(dismiss);
            pageLive.Add(() =>
            {
                bool act = ChallengeRuntime.IsActive, res = ChallengeRuntime.HasResult; banner.style.display = act || res ? DisplayStyle.Flex : DisplayStyle.None; abort.style.display = act ? DisplayStyle.Flex : DisplayStyle.None; dismiss.style.display = res ? DisplayStyle.Flex : DisplayStyle.None;
                if (act) { SetText(bl, ChallengeRuntime.Active.name + " (" + ChallengeCatalog.Tiers[ChallengeRuntime.ActiveTier].name + "): " + N(ChallengeRuntime.Progress) + " / " + N(ChallengeRuntime.Target) + (ChallengeRuntime.TimeLimit > 0d ? " \u00B7 " + UiFormat.Duration(Math.Max(0d, ChallengeRuntime.TimeLimit - ChallengeRuntime.Elapsed)) + " left" : " \u00B7 " + UiFormat.Duration(ChallengeRuntime.Elapsed) + " elapsed")); SetClass(bl, "ind-good", false); SetClass(bl, "ind-bad", false); }
                else if (res) { SetText(bl, (ChallengeRuntime.LastSuccess ? "Challenge complete! " : "Challenge failed. ") + ChallengeRuntime.LastMessage); SetClass(bl, "ind-good", ChallengeRuntime.LastSuccess); SetClass(bl, "ind-bad", !ChallengeRuntime.LastSuccess); }
            });
            Split(root, 0.40f, out VisualElement left, out VisualElement right);
            var sc = PageScroll(left); string lastCat = null;
            foreach (ChallengeDef d0 in ChallengeCatalog.All)
            {
                ChallengeDef d = d0; if (d.category != lastCat) { lastCat = d.category; var hd = new VisualElement(); hd.style.flexDirection = FlexDirection.Row; hd.style.alignItems = Align.Center; hd.style.marginTop = 6; hd.style.flexShrink = 0f; hd.Add(UiIcons.Create(ChallengeIcon(d.category), 20f)); var ht = Section(d.category); ht.style.marginLeft = 6; hd.Add(ht); sc.Add(hd); }
                var row = new VisualElement(); row.AddToClassList("ind-row"); row.AddToClassList("ind-row--tall"); row.style.height = 64; row.style.flexShrink = 0f; sc.Add(row);
                var tile = UiCards.IconTile(ChallengeIcon(d.category), 42f); tile.style.marginRight = 8; row.Add(tile);
                Stack(row, "", out Label a, out Label b); var pips = new VisualElement(); pips.style.flexDirection = FlexDirection.Row; row.Add(pips); var pipEls = new List<VisualElement>();
                for (int ti = 0; ti < ChallengeCatalog.Tiers.Length; ti++) { var pip = new VisualElement(); pip.style.width = 12; pip.style.height = 12; pip.style.marginLeft = 3; pip.style.borderTopLeftRadius = 6; pip.style.borderTopRightRadius = 6; pip.style.borderBottomLeftRadius = 6; pip.style.borderBottomRightRadius = 6; UiCards.SetBorder(pip, TierColors[ti]); pip.style.borderTopWidth = 2; pip.style.borderBottomWidth = 2; pip.style.borderLeftWidth = 2; pip.style.borderRightWidth = 2; pips.Add(pip); pipEls.Add(pip); }
                pageLive.Add(() => { bool ok = ChallengeRuntime.Unlocked(d, out string why); ArenaData ar; WorldCatalog.TryArena(d.arenaId, out ar); SetText(a, d.name); SetText(b, ok ? (ar != null ? ar.name : d.arenaId) : why); SetClass(b, "ind-bad", !ok); SetClass(row, "ind-row--selected", chSel == d.id); SetClass(row, "ind-row--locked", !ok); for (int ti = 0; ti < pipEls.Count; ti++) pipEls[ti].style.backgroundColor = ChallengeRuntime.TierCleared(d.id, ti) ? TierColors[ti] : new Color(0f, 0f, 0f, 0f); });
                row.RegisterCallback<ClickEvent>(e => { chSel = d.id; BuildChallengeDetail(right); });
            }
            BuildChallengeDetail(right);
            extRefresh = () => BuildChallengeDetail(right);
        }

        private void BuildChallengeDetail(VisualElement host)
        {
            DetailFrame(host, out VisualElement body, out VisualElement actions); detailLive.Clear();
            ChallengeDef d = chSel != null ? ChallengeCatalog.Get(chSel) : null;
            if (d == null) { body.Add(UiKit.MakeEmptyState("challenges", "Pick a challenge", "Each challenge has four fixed difficulty tiers with their own rewards.")); return; }
            ArenaData arena; WorldCatalog.TryArena(d.arenaId, out arena);
            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; body.Add(head);
            var tile = UiCards.IconTile(ChallengeIcon(d.category), 56f); tile.style.marginRight = 10; head.Add(tile);
            var tx = new VisualElement(); head.Add(tx); tx.Add(L(d.name, "ind-head2__name")); tx.Add(L(d.category + " \u00B7 " + (arena != null ? arena.name : d.arenaId), "uc-muted"));
            bool unlocked = ChallengeRuntime.Unlocked(d, out string whyLocked);
            body.Add(Hint(d.description));
            var pills = new VisualElement(); pills.AddToClassList("uc-row"); body.Add(pills);
            pills.Add(UiCards.Pill("Level " + d.minLevel + "+")); pills.Add(UiCards.Pill(arena != null ? arena.name + " required" : "Arena required"));
            if (d.noPets) pills.Add(UiCards.Pill("No pets", "uc-pill--bad")); if (d.noConsumables) pills.Add(UiCards.Pill("No consumables", "uc-pill--bad")); if (d.noAutomation) pills.Add(UiCards.Pill("No combat automation", "uc-pill--bad")); if (d.primaryOnly) pills.Add(UiCards.Pill("Primary weapon only", "uc-pill--bad"));
            pills.Add(UiCards.Pill("Loadout locked while running"));
            if (!unlocked) body.Add(L(whyLocked, "ind-bad"));
            body.Add(Section("Difficulty"));
            var tiers = new VisualElement(); tiers.style.flexDirection = FlexDirection.Row; tiers.style.flexShrink = 0f; body.Add(tiers);
            int tier = Mathf.Clamp(chTier, 0, ChallengeCatalog.Tiers.Length - 1);
            for (int i = 0; i < ChallengeCatalog.Tiers.Length; i++)
            {
                int ti = i; var tc = new VisualElement(); tc.AddToClassList("uc-card"); tc.style.flexGrow = 1f; tc.style.flexBasis = 0f; tc.style.marginRight = 6; UiCards.SetBorder(tc, TierColors[ti]); UiCards.SetClass(tc, "uc-card--selected", ti == tier);
                var th = new VisualElement(); th.style.flexDirection = FlexDirection.Row; th.style.justifyContent = Justify.SpaceBetween; tc.Add(th);
                Label tn = L(ChallengeCatalog.Tiers[ti].name, "uc-card__title"); tn.style.color = TierColors[ti]; th.Add(tn); th.Add(UiCards.Mark(ChallengeRuntime.TierCleared(d.id, ti)));
                tc.Add(L(TargetText(d, ti), "uc-card__line")); tc.Add(L(d.kind == ChallengeKind.Survive ? "Limit: none" : "Limit: " + LimitText(d, ti), "uc-card__line"));
                if (d.kind == ChallengeKind.Endurance) tc.Add(L("Damage budget " + N(ChallengeRuntime.BudgetFor(d, ti)), "uc-card__line"));
                tc.Add(L(N(ChallengeCatalog.Tiers[ti].rewardMoney) + " money", "uc-card__price")); tc.Add(L(ChallengeRuntime.TierCleared(d.id, ti) ? "Cleared" : "Not cleared", "uc-card__line"));
                tc.RegisterCallback<ClickEvent>(e => { chTier = ti; BuildChallengeDetail(host); }); tiers.Add(tc);
            }
            body.Add(Section("Personal record"));
            ChallengeRecord rec = ChallengeRuntime.Record(d.id); var stats = new VisualElement(); stats.AddToClassList("uc-row"); body.Add(stats);
            var c1 = UiCards.StatCard("Attempts", out Label v1, out Label s1); var c2 = UiCards.StatCard("Completions", out Label v2, out Label s2); var c3 = UiCards.StatCard(d.kind == ChallengeKind.Damage ? "Best damage" : d.kind == ChallengeKind.Survive ? "Longest survived" : "Best time", out Label v3, out Label s3);
            v1.text = rec.attempts.ToString(); v2.text = rec.completions.ToString(); v3.text = rec.best > 0d ? (d.kind == ChallengeKind.Damage ? N(rec.best) : UiFormat.Duration(rec.best)) : "None"; v1.style.fontSize = 24; v2.style.fontSize = 24; v3.style.fontSize = 24; stats.Add(c1); stats.Add(c2); stats.Add(c3);
            string id = d.id;
            var binder = FindAnyObjectByType<ExtendedBinder>();
            actions.Add(LiveBtn(detailLive, () => binder != null && binder.CurrentArenaId == d.arenaId ? "Start " + ChallengeCatalog.Tiers[tier].name : "Travel to arena", () =>
            {
                if (binder == null) return; string m = null;
                if (binder.CurrentArenaId != d.arenaId) { var r = binder.Director != null ? binder.Director.RequestTravel(d.arenaId, true, out m) : TravelResult.Unknown; if (r != TravelResult.Ok) UiOverlay.Error(m ?? "Cannot travel right now."); RefreshAll(); return; }
                if (!ChallengeRuntime.TryStart(id, tier, binder.CurrentArenaId, out string why)) UiOverlay.Error(why); else UiOverlay.Notify("challenge_start", "Challenge started", d.name + " (" + ChallengeCatalog.Tiers[tier].name + ")", NotificationKind.Info, NotificationPriority.Normal, "challenges");
                RefreshAll();
            }, ButtonKind.Primary, () => { if (ChallengeRuntime.IsActive) return "Another challenge is running."; string r; if (!ChallengeRuntime.Unlocked(d, out r)) return r; return null; }));
            actions.Add(Btn(ExtendedPrefs.ShowChallengeHud ? "Tracker: on" : "Tracker: off", () => { ExtendedPrefs.ShowChallengeHud = !ExtendedPrefs.ShowChallengeHud; BuildChallengeDetail(host); }, ButtonKind.Ghost, "Shows or hides the compact on-screen tracker."));
        }
    }
}
