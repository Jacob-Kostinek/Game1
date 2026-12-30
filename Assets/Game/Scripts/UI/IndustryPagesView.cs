using System;
using System.Collections.Generic;
using System.Globalization;
using InfinityForge.Industry;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Phase 9 / 9.1 interface for Materials, Salvaging, Crafting, Mining, Manufacturing, Research and Automation.
    ///
    /// ARCHITECTURE (9.1): a page is BUILT ONCE when it opens (and again only when something structural changes: a facility unlock, a machine bought, a rule added ...).
    /// Everything that changes continuously (quantities, rates, progress, button enabled states) is a "live binding": a small closure registered at build time that writes into an
    /// existing element, and only when the value actually changed. A timer calls the bindings (twice a second, a quarter second after an industry event); it never clears or rebuilds
    /// lists, so scroll offsets, selections, search text, filters, hover and open panels are untouched while production runs. Selection / filter / mode state lives in fields of this
    /// component, which outlives the pages, so it is also there when the player comes back.
    ///
    /// The 1.0 version cleared and rebuilt the whole page every 2 seconds and tried to put the scroll offset back afterwards: that was the cause of the lag and of the list jumping to the top.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public partial class IndustryPagesView : MonoBehaviour
    {
        private static readonly HashSet<string> PageIds = new HashSet<string> { "materials", "salvaging", "crafting", "mining", "manufacturing", "research", "automation",
            "equipment", "pets", "bestiary", "collections", "achievements", "statistics", "shop", "challenges", "endgame" };

        private PageHost host; private NavigationController nav;
        private string openPage; private VisualElement content, pageRoot;
        private readonly LiveSet pageLive = new LiveSet(), detailLive = new LiveSet(), listLive = new LiveSet();
        private float tickTimer; private bool eventDirty; private int lastSignature;

        /// <summary>A set of closures that refresh existing elements. Running it allocates nothing.</summary>
        private sealed class LiveSet
        {
            private readonly List<Action> items = new List<Action>();
            public void Add(Action a) { items.Add(a); a(); }
            public void Clear() { items.Clear(); }
            public void Run() { for (int i = 0; i < items.Count; i++) items[i](); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            PageHost h = FindAnyObjectByType<PageHost>();
            if (h != null && h.GetComponent<IndustryPagesView>() == null) h.gameObject.AddComponent<IndustryPagesView>();
        }

        private void Awake() { host = GetComponent<PageHost>(); nav = GetComponent<NavigationController>(); }
        private void OnEnable() { host.PageOpened += OnPageOpened; host.PageClosed += OnPageClosed; }
        private void OnDisable() { host.PageOpened -= OnPageOpened; host.PageClosed -= OnPageClosed; IndustryRuntime.Changed -= MarkEvent; UnsubscribeExtended(); }

        private void OnPageOpened(PageDefinition page, VisualElement root)
        {
            if (!PageIds.Contains(page.id)) return;
            openPage = page.id; content = root; tickTimer = 0f;
            IndustryRuntime.Changed -= MarkEvent; IndustryRuntime.Changed += MarkEvent;
            SubscribeExtended();
            Build();
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != openPage) return;
            SaveScroll();
            openPage = null; content = null; pageRoot = null; pageLive.Clear(); detailLive.Clear(); listLive.Clear(); IndustryRuntime.Changed -= MarkEvent; UnsubscribeExtended();
            OnPageClosedPage();
        }

        private void MarkEvent() { eventDirty = true; }

        private void Update()
        {
            if (openPage == null) return;
            tickTimer += Time.unscaledDeltaTime;
            if (tickTimer < (eventDirty ? 0.25f : 0.5f)) return;
            tickTimer = 0f; eventDirty = false;
            int sig = Signature();
            if (sig != lastSignature && !UiTextFocus.Active) { Build(); return; }       // structural change only
            pageLive.Run(); listLive.Run(); detailLive.Run(); TickPage();
        }

        /// <summary>Rebuilds the whole page (structure only). Called on open, on a changed signature, and by structural user actions (tab switch, unlock, add machine ...).</summary>
        // Scroll offsets survive structural rebuilds and page navigation: remembered per page and per ScrollView (by order), restored once the new content has been laid out.
        private readonly Dictionary<string, float> scrollMemory = new Dictionary<string, float>();

        private void SaveScroll()
        {
            if (pageRoot == null || openPage == null) return;
            int i = 0;
            foreach (ScrollView sv in pageRoot.Query<ScrollView>().ToList()) { scrollMemory[openPage + ":" + i] = sv.scrollOffset.y; i++; }
        }

        private void ForgetScroll()
        {
            if (openPage == null) return;
            for (int i = 0; i < 12; i++) scrollMemory.Remove(openPage + ":" + i);
        }

        private void RestoreScroll()
        {
            if (pageRoot == null || openPage == null) return;
            int i = 0;
            foreach (ScrollView sv in pageRoot.Query<ScrollView>().ToList())
            {
                if (scrollMemory.TryGetValue(openPage + ":" + i, out float y) && y > 0.5f)
                {
                    ScrollView target = sv; float want = y; int tries = 0;
                    EventCallback<GeometryChangedEvent> cb = null;
                    cb = e =>
                    {
                        // the content may still be growing (filters, lazy layout): keep trying for a few layout passes
                        float max = Mathf.Max(0f, target.contentContainer.layout.height - target.contentViewport.layout.height);
                        if (max <= 0.5f && tries++ < 6) return;
                        target.scrollOffset = new Vector2(0f, Mathf.Min(want, max));
                        if (max >= want - 0.5f || tries++ >= 6) target.contentContainer.UnregisterCallback(cb);
                    };
                    target.contentContainer.RegisterCallback(cb);
                }
                i++;
            }
        }

        private void Build()
        {
            if (content == null) return;
            SaveScroll();
            pageLive.Clear(); detailLive.Clear(); listLive.Clear(); content.Clear(); content.style.flexGrow = 1f;
            pageRoot = new VisualElement(); pageRoot.AddToClassList("ind-root"); content.Add(pageRoot);
            switch (openPage)
            {
                case "materials": BuildMaterials(pageRoot); break;
                case "salvaging": BuildSalvage(pageRoot); break;
                case "crafting": BuildCrafting(pageRoot); break;
                case "mining": BuildMining(pageRoot); break;
                case "manufacturing": BuildManufacturing(pageRoot); break;
                case "research": BuildResearch(pageRoot); break;
                case "equipment": BuildEquipmentPage(pageRoot); break;
                case "pets": BuildPetsPage(pageRoot); break;
                case "bestiary": BuildBestiaryPage(pageRoot); break;
                case "collections": BuildCollectionsPage(pageRoot); break;
                case "achievements": BuildAchievementsPage(pageRoot); break;
                case "statistics": BuildStatisticsPage(pageRoot); break;
                case "shop": BuildShopPage(pageRoot); break;
                case "challenges": BuildChallengesPage(pageRoot); break;
                case "endgame": BuildEndgamePage(pageRoot); break;
                default: BuildAutomation(pageRoot); break;
            }
            lastSignature = Signature();
            RestoreScroll();
        }

        /// <summary>Hash of what decides the SHAPE of the open page (not any quantity). A different value triggers one rebuild.</summary>
        private int Signature()
        {
            unchecked
            {
                int h = 17;
                var mn = IndustryRuntime.Mining; var mf = IndustryRuntime.Manufacturing; var rs = IndustryRuntime.Research; var au = IndustryRuntime.Automation;
                switch (openPage)
                {
                    case "mining": h = h * 31 + (mn.unlocked ? 1 : 0); h = h * 31 + mn.ops.Count; break;
                    case "manufacturing": h = h * 31 + (mf.unlocked ? 1 : 0); h = h * 31 + mf.machines.Count; break;
                    case "research": h = h * 31 + (rs.unlocked ? 1 : 0); h = h * 31 + rs.active.Count; h = h * 31 + rs.queue.Count; foreach (var kv in rs.ranks) h = h * 31 + kv.Value; break;
                    case "automation": h = h * 31 + au.rules.Count; foreach (var kv in au.features) h = h * 31 + (kv.Value.unlocked ? 2 : 1); break;
                    case "crafting": h = h * 31 + IndustryRuntime.Blueprints.Count; break;
                    default: h = ExtendedSignature(h); break;
                }
                return h;
            }
        }

        private void Rebuild() { Build(); }

        private void OnPageClosedPage() { }

        private void TickPage()
        {
            switch (openPage)
            {
                case "salvaging": TickSalvage(); break;
                case "research": TickResearch(); break;
                case "mining": TickMining(); break;
                case "manufacturing": TickManufacturing(); break;
                case "automation": TickAutomation(); break;
                default: TickExtended(); break;
            }
        }

        // ------------------------------------------------------------------ small helpers

        private static CultureInfo Inv { get { return CultureInfo.InvariantCulture; } }
        /// <summary>Adds a column of labels to a row: line 1 (name) and line 2 on separate lines, never stretched (layout fix 9.1.1).</summary>
        private static VisualElement Stack(VisualElement row, string text1, out Label l1, out Label l2, bool wrap = false)
        {
            var st = new VisualElement { pickingMode = PickingMode.Ignore }; st.AddToClassList("ind-stack"); row.Add(st);
            l1 = new Label(text1); l1.AddToClassList("text"); l1.AddToClassList("ind-l1"); if (wrap) l1.AddToClassList("ind-l1--wrap"); l1.pickingMode = PickingMode.Ignore; st.Add(l1);
            l2 = new Label(""); l2.AddToClassList("text"); l2.AddToClassList("ind-l2"); l2.pickingMode = PickingMode.Ignore; st.Add(l2);
            return st;
        }
        private static string N(double v) { return UiFormat.Number(v); }
        private static string Rate(double perSecond)
        {
            double a = Math.Abs(perSecond); if (a < 0.005) return "0/s";
            return (perSecond < 0 ? "-" : "") + (a >= 100 ? N(a) : a.ToString(a >= 10 ? "0.#" : "0.##", Inv)) + "/s";
        }
        private static string Signed(double v) { return (v > 0.005 ? "+" : "") + Rate(v); }
        private static double Money { get { return IndustryContext.Money; } }
        private static void SetText(Label l, string s) { if (l.text != s) l.text = s; }

        private static Label L(string text, params string[] classes)
        {
            Label l = new Label(text) { pickingMode = PickingMode.Ignore }; l.AddToClassList("text");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) l.AddToClassList(c);
            return l;
        }

        private Label LiveLabel(LiveSet set, Func<string> get, params string[] classes)
        {
            Label l = L("", classes); set.Add(() => SetText(l, get())); return l;
        }

        private static void SetClass(VisualElement e, string cls, bool on) { if (e.ClassListContains(cls) != on) e.EnableInClassList(cls, on); }

        /// <summary>Colours a label by sign: green when positive, red when negative, plain when zero.</summary>
        private static void Tone(Label l, double v) { SetClass(l, "ind-good", v > 0.005); SetClass(l, "ind-bad", v < -0.005); }

        private VisualElement Kv(LiveSet set, string key, Func<string> val, Func<double> tone = null)
        {
            var row = new VisualElement(); row.AddToClassList("ind-kv");
            row.Add(L(key, "ind-kv__key"));
            Label v = L("", "ind-kv__value"); row.Add(v);
            set.Add(() => { SetText(v, val()); if (tone != null) Tone(v, tone()); });
            return row;
        }
        private static VisualElement KvStatic(string key, string val)
        {
            var row = new VisualElement(); row.AddToClassList("ind-kv"); row.Add(L(key, "ind-kv__key")); row.Add(L(val, "ind-kv__value")); return row;
        }
        private static Label Section(string text) { return L(text.ToUpperInvariant(), "ind-section"); }

        private static Button Btn(string text, Action act, ButtonKind kind = ButtonKind.Secondary, string tip = null)
        {
            Button b = UiKit.MakeButton(text, act, kind); b.focusable = false; if (!string.IsNullOrEmpty(tip)) UiKit.Tip(b, () => tip); return b;
        }

        /// <summary>A button whose label and enabled state follow live data. A disabled button always says WHY in its tooltip.</summary>
        private Button LiveBtn(LiveSet set, Func<string> text, Action act, ButtonKind kind, Func<string> disabledReason)
        {
            string reason = null; Button b = UiKit.MakeButton("", act, kind); b.focusable = false;
            UiKit.Tip(b, () => reason);
            set.Add(() => { string r = disabledReason != null ? disabledReason() : null; reason = r; if (b.text != text()) b.text = text(); if (b.enabledSelf != (r == null)) b.SetEnabled(r == null); });
            return b;
        }

        private VisualElement ProgressRow(LiveSet set, Func<float> fraction, Func<string> left, Func<string> right, string fillClass = null)
        {
            var wrap = new VisualElement(); wrap.AddToClassList("ind-barrow");
            var lab = new VisualElement(); lab.AddToClassList("ind-barrow__label"); wrap.Add(lab);
            Label a = L("", "ind-muted"), b = L("", "ind-muted"); a.style.fontSize = 14; b.style.fontSize = 14; lab.Add(a); lab.Add(b);
            var bar = new VisualElement(); bar.AddToClassList("ind-bar"); var fill = new VisualElement(); fill.AddToClassList("ind-bar__fill"); if (fillClass != null) fill.AddToClassList(fillClass); bar.Add(fill); wrap.Add(bar);
            set.Add(() => { float f = Mathf.Clamp01(fraction()); fill.style.width = Length.Percent(f * 100f); SetText(a, left()); SetText(b, right != null ? right() : ""); });
            return wrap;
        }

        private VisualElement MatIconRow(string id, float size = 26f)
        {
            var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.Add(MaterialIconCatalog.Create(id, size)); return r;
        }

        /// <summary>One required material: icon, full name, "owned / needed" in green or red with a tick or cross. Quantity colours are live.</summary>
        private VisualElement CostLine(LiveSet set, string id, long need, bool link = false)
        {
            var row = new VisualElement(); row.AddToClassList("ind-cost");
            Label mark = L("", "ind-cost__mark"); row.Add(mark); row.Add(MaterialIconCatalog.Create(id, 24f)); row.Add(L(MaterialCatalog.NameOf(id), "ind-cost__name"));
            Label q = L("", "ind-cost__qty"); row.Add(q);
            if (link) { VisualElement lk = Link("Where?", () => { matSelected = id; NavigateTo("materials"); }); lk.style.marginLeft = 8; lk.style.marginRight = 0; row.Add(lk); }
            set.Add(() => { long have = IndustryRuntime.Materials.Get(id); bool ok = have >= need; SetText(q, N(have) + " / " + N(need)); SetText(mark, ok ? "\u2713" : "\u2717"); SetClass(q, "ind-good", ok); SetClass(q, "ind-bad", !ok); SetClass(mark, "ind-good", ok); SetClass(mark, "ind-bad", !ok); });
            return row;
        }
        private VisualElement MoneyLine(LiveSet set, double need)
        {
            var row = new VisualElement(); row.AddToClassList("ind-cost");
            Label mark = L("", "ind-cost__mark"); row.Add(mark); row.Add(UiIcons.Create("coin", 22f, new Color(0.96f, 0.77f, 0.26f), new Color(0.96f, 0.77f, 0.26f))); row.Add(L("Money", "ind-cost__name"));
            Label q = L("", "ind-cost__qty"); row.Add(q);
            set.Add(() => { bool ok = Money >= need; SetText(q, N(Money) + " / " + N(need)); SetText(mark, ok ? "\u2713" : "\u2717"); SetClass(q, "ind-good", ok); SetClass(q, "ind-bad", !ok); SetClass(mark, "ind-good", ok); SetClass(mark, "ind-bad", !ok); });
            return row;
        }
        private VisualElement ReqLine(LiveSet set, Req r)
        {
            var row = new VisualElement(); row.AddToClassList("ind-cost");
            Label mark = L("", "ind-cost__mark"); row.Add(mark); Label t = L("", "ind-cost__name"); t.style.marginLeft = 4; t.style.whiteSpace = WhiteSpace.Normal; row.Add(t);
            set.Add(() => { bool ok = IndustryRuntime.Check(r, out string text); SetText(t, text); SetText(mark, ok ? "\u2713" : "\u2717"); SetClass(t, "ind-bad", !ok); SetClass(mark, "ind-good", ok); SetClass(mark, "ind-bad", !ok); });
            return row;
        }
        private void CostBlock(LiveSet set, VisualElement parent, IList<Cost> costs, double money, long mult = 1L, bool link = false)
        {
            if (money > 0d) parent.Add(MoneyLine(set, money * mult));
            if (costs != null) foreach (Cost c in costs) parent.Add(CostLine(set, c.id, c.amount * mult, link));
            if ((money <= 0d) && (costs == null || costs.Count == 0)) parent.Add(L("No cost", "ind-muted"));
        }

        private static VisualElement Link(string text, Action act)
        {
            Label l = new Label(text); l.AddToClassList("text"); l.AddToClassList("ind-link"); l.RegisterCallback<ClickEvent>(e => act()); return l;
        }

        // ------------------------------------------------------------------ layout helpers

        private VisualElement Header(VisualElement root, string hint)
        {
            var head = new VisualElement(); head.AddToClassList("ind-head"); root.Add(head);
            head.Add(L(hint, "ind-head__hint"));
            Label money = LiveLabel(pageLive, () => "Money " + N(Money), "ind-money"); head.Add(money);
            return head;
        }

        /// <summary>Two-panel body: the selection panel takes <paramref name="ratio"/> of the width (35-45 %), the detail panel takes the rest.</summary>
        private void Split(VisualElement root, float ratio, out VisualElement left, out VisualElement right)
        {
            var split = new VisualElement(); split.AddToClassList("ind-split"); root.Add(split);
            left = new VisualElement(); left.AddToClassList("ind-left"); left.style.width = Length.Percent(ratio * 100f); split.Add(left);
            right = new VisualElement(); right.AddToClassList("ind-right"); split.Add(right);
        }

        /// <summary>Scrollable body plus a pinned action bar, so the primary buttons are always visible and the body only scrolls on small screens.</summary>
        private void DetailFrame(VisualElement host, out VisualElement body, out VisualElement actions)
        {
            host.Clear();
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; host.Add(scroll);
            body = scroll.contentContainer; actions = new VisualElement(); actions.AddToClassList("ind-actions"); host.Add(actions);
        }

        private Button Chip(VisualElement parent, string text, bool active, Action act)
        {
            Button b = UiKit.MakeChip(text, act); b.focusable = false; if (active) b.AddToClassList("chip--active"); parent.Add(b); return b;
        }
        private static VisualElement Toolbar(VisualElement parent) { var t = new VisualElement(); t.AddToClassList("ind-toolbar"); parent.Add(t); return t; }
        private static VisualElement Pill(string text, string cls) { return L(text, "ind-pill", cls); }

        private UiTabs MakeTabs(VisualElement parent, string current, Action<string> set, params string[] idAndName)
        {
            var tabs = new UiTabs(); tabs.AddToClassList("wp-tabs");
            for (int i = 0; i + 1 < idAndName.Length; i += 2) tabs.Add(idAndName[i], idAndName[i + 1]);
            tabs.Select(current, false); tabs.Changed += id => { set(id); ForgetScroll(); Rebuild(); };
            parent.Add(tabs); return tabs;
        }

        private static void Notify(string key, string title, string body, bool good)
        {
            UiOverlay.Notify(key, title, body, good ? NotificationKind.Good : NotificationKind.Bad, NotificationPriority.Normal, "inventory");
        }

        // ------------------------------------------------------------------ navigation between industry pages

        /// <summary>Opens another page (never closes the current one by toggling). The caller sets any selection fields BEFORE calling.</summary>
        private void NavigateTo(string pageId)
        {
            if (nav == null || nav.Config == null) return;
            foreach (PageDefinition p in nav.Config.EffectivePages)
            {
                if (p.id != pageId) continue;
                if (nav.State.CurrentPage != null && nav.State.CurrentPage.id == pageId) { Rebuild(); return; }
                nav.State.TryOpen(p, nav.GetAvailability(p));
                return;
            }
        }

        // ------------------------------------------------------------------ weapon artwork / colours (same sources as the Inventory page)

        private WeaponPreviewService Previews()
        {
            PlayerWeaponVisuals visuals = FindAnyObjectByType<PlayerWeaponVisuals>();
            var inv = IndustryContext.Inventory;
            return WeaponPreviewService.Get(visuals != null ? visuals.Catalog : null, inv != null ? inv.Catalog : null);
        }

        private bool TryDefinition(WeaponInstance w, out WeaponDefinition def)
        {
            def = null; var cat = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : null;
            return w != null && cat != null && cat.TryGetDefinition(w.DefinitionId, out def);
        }

        private void SetThumb(VisualElement target, WeaponDefinition def, Rarity rarity)
        {
            Texture2D tex = def != null ? Previews().GetThumbnail(def, rarity) : null;
            if (tex != null) target.style.backgroundImage = new StyleBackground(tex); else target.style.backgroundImage = StyleKeyword.Null;
        }

        private Color RarityColor(Rarity r)
        {
            var cat = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : null; RarityTier t = cat != null ? cat.FindTier(r) : null;
            return t != null ? UiColors.Readable(t.color) : Color.white;
        }
        private string RarityName(Rarity r)
        {
            var cat = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : null; RarityTier t = cat != null ? cat.FindTier(r) : null;
            return t != null ? t.displayName : r.ToString();
        }
        private string WeaponTypeName(WeaponInstance w) { return TryDefinition(w, out WeaponDefinition d) ? d.displayName : w.DefinitionId; }
    }
}
