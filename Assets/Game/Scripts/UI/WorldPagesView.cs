using System;
using System.Collections.Generic;
using System.Globalization;
using InfinityForge.Economy;
using InfinityForge.Progression;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Phase 8 interface: the Dimensions, Arenas (with the arena management tabs) and Bosses pages. Added to the scene's PageHost automatically. Presentation only: every
    /// purchase, unlock, travel and encounter start goes through WorldRuntime / ArenaDirector, and every number shown is either a definition value, a saved lifetime
    /// value or a labelled recorded rate. Nothing here is a placeholder: a control that cannot work shows why and is disabled.
    /// </summary>
    public partial class WorldPagesView : MonoBehaviour
    {
        private PageHost host;
        private NavigationController navigation;
        private string openPage;
        private VisualElement content;
        private bool dirty;
        private float refreshTimer;
        private float savedScroll;
        private ScrollView activeScroll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            PageHost h = FindAnyObjectByType<PageHost>();
            if (h != null && h.GetComponent<WorldPagesView>() == null) h.gameObject.AddComponent<WorldPagesView>();
        }

        private void Awake() { host = GetComponent<PageHost>(); navigation = GetComponent<NavigationController>(); }
        private void OnEnable() { host.PageOpened += OnPageOpened; host.PageClosed += OnPageClosed; }
        private void OnDisable() { host.PageOpened -= OnPageOpened; host.PageClosed -= OnPageClosed; WorldRuntime.Changed -= MarkDirty; }

        private void OnPageOpened(PageDefinition page, VisualElement root)
        {
            if (page.id != "dimensions" && page.id != "arenas" && page.id != "bosses") return;
            openPage = page.id; content = root;
            WorldRuntime.Changed -= MarkDirty; WorldRuntime.Changed += MarkDirty;
            if (page.id == "arenas" && string.IsNullOrEmpty(selectedArena)) selectedArena = WorldRuntime.CurrentArenaId;
            Build();
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != openPage) return;
            openPage = null; content = null;
            WorldRuntime.Changed -= MarkDirty;
        }

        private void MarkDirty() { dirty = true; }

        private void Update()
        {
            if (openPage == null) return;
            refreshTimer += Time.unscaledDeltaTime;
            if (!dirty || refreshTimer < 0.15f || sliderDragging) return;
            dirty = false; refreshTimer = 0f;
            Build();
        }

        private void Build()
        {
            if (content == null) return;
            if (activeScroll != null) savedScroll = activeScroll.scrollOffset.y;
            content.Clear();
            content.style.flexGrow = 1f;
            var root = new VisualElement(); root.AddToClassList("pg-root");
            content.Add(root);
            activeScroll = null;
            switch (openPage)
            {
                case "dimensions": BuildDimensions(root); break;
                case "arenas": BuildArenas(root); break;
                default: BuildBosses(root); break;
            }
            if (activeScroll != null) { float y = savedScroll; activeScroll.schedule.Execute(() => activeScroll.scrollOffset = new Vector2(0f, y)); }
        }

        // ------------------------------------------------------------------ helpers

        private static string N(double v) { return UiFormat.Number(v); }
        private static CultureInfo Inv { get { return CultureInfo.InvariantCulture; } }
        private static double Money { get { return ProgressionRuntime.Money != null ? ProgressionRuntime.Money.Balance : 0d; } }

        private static Label Wrap(string text, params string[] classes)
        {
            Label l = UiKit.MakeLabel(text, classes);
            l.style.whiteSpace = WhiteSpace.Normal; l.style.flexShrink = 1f;
            return l;
        }

        private static VisualElement Row(string key, string value)
        {
            var row = new VisualElement(); row.AddToClassList("pg-row"); row.style.flexShrink = 0f;
            row.Add(UiKit.MakeLabel(key, "pg-row__name", "wp-key"));
            var v = Wrap(value, "pg-row__desc", "wp-val");
            row.Add(v);
            return row;
        }

        private static VisualElement Card(string title)
        {
            var c = new VisualElement(); c.AddToClassList("card"); c.AddToClassList("wp-card"); c.style.flexShrink = 0f;
            if (!string.IsNullOrEmpty(title)) c.Add(UiKit.MakeLabel(title, "wp-card__title"));
            return c;
        }

        private static VisualElement Bar(float fraction, string text)
        {
            // shared bar rule: the text sits above the bar, right-aligned (percentage added to "x / y" progress texts), the bar stays clean
            var wrap = new VisualElement(); wrap.style.flexShrink = 0f;
            fraction = float.IsNaN(fraction) ? 0f : Mathf.Clamp01(fraction);
            string shown = !string.IsNullOrEmpty(text) && text.Contains(" / ") ? text + "  (" + (fraction * 100f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%)" : text;
            wrap.Add(UiKit.MakeLabel(shown, "bar-label"));
            var bar = new VisualElement(); bar.AddToClassList("bar"); bar.AddToClassList("bar--slim"); bar.style.flexShrink = 0f;
            if (fraction >= 1f) bar.AddToClassList("bar--full");
            var fill = new VisualElement(); fill.AddToClassList("bar__fill"); fill.AddToClassList("bar__fill--xp"); fill.style.width = Length.Percent(fraction * 100f); fill.style.minWidth = fraction > 0f ? 3f : 0f;
            bar.Add(fill);
            wrap.Add(bar);
            return wrap;
        }

        private static VisualElement RequirementRow(RequirementStatus s)
        {
            string mark = !s.available ? "\u2022 " : s.met ? "\u2713 " : "\u2717 ";
            Label l = Wrap(mark + s.text, "text", "text--small");
            l.style.color = s.met ? new Color(0.29f, 0.87f, 0.5f) : (s.available ? new Color(0.98f, 0.48f, 0.48f) : new Color(0.66f, 0.71f, 0.79f));
            l.style.marginBottom = 2f;
            return l;
        }

        private void OpenPage(string id)
        {
            if (navigation == null || navigation.Config == null) return;
            PageDefinition p = null;
            foreach (PageDefinition candidate in navigation.Config.EffectivePages) if (candidate != null && candidate.id == id) { p = candidate; break; }   // Find() only sees the asset's own list
            if (p == null) { UiOverlay.Error("That page is not available."); return; }
            if (!navigation.TryOpen(p)) UiOverlay.Error("That page is locked.");
        }

        private void ClosePages() { if (navigation != null) navigation.State.Close(); }

        private static string Pct(double fraction) { return (fraction * 100d).ToString("0.##", Inv) + "%"; }

        // ------------------------------------------------------------------ Dimensions page

        private void BuildDimensions(VisualElement root)
        {
            root.Add(Wrap("Each dimension is a themed set of arenas with its own enemies, rewards and a final boss. Only Grasslands is playable in this version.", "text", "text--small", "text--muted", "wp-intro-line"));
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("pg-scroll"); root.Add(scroll); activeScroll = scroll;
            VisualElement body = scroll.contentContainer; body.AddToClassList("pg-body"); body.AddToClassList("wp-cols");
            foreach (DimensionData d in WorldCatalog.Dimensions)
            {
                VisualElement card = Card(d.name); card.AddToClassList("wp-col");
                var accent = new VisualElement(); accent.style.height = 4f; accent.style.backgroundColor = d.color; accent.style.marginBottom = 6f; accent.style.flexShrink = 0f; card.Add(accent);
                card.Add(Wrap(d.description, "text", "text--small", "text--muted"));
                bool playable = d.playable;
                card.Add(Row("Status", playable ? (WorldRuntime.IsDimensionCompleted(d.id) ? "Completed" : "In progress") : "Locked"));
                if (playable)
                {
                    long kills = 0; double money = 0d;
                    foreach (ArenaData a in WorldCatalog.ArenasOf(d.id)) { ArenaProgress p = WorldRuntime.Progress(a.id); kills += WorldRuntime.TotalKills(a.id); money += p.stats.money; }
                    card.Add(Row("Arenas unlocked", WorldRuntime.UnlockedArenaCount(d.id) + " / " + d.arenaIds.Count));
                    card.Add(Row("Bosses defeated", WorldRuntime.DefeatedBossCount(d.id) + " / " + d.arenaIds.Count));
                    card.Add(Row("Dimension boss", d.bossId != null && BossCatalog.TryGet(d.bossId, out BossData b) ? b.name + (WorldRuntime.IsBossDefeated(d.bossId) ? " (defeated)" : " (not defeated)") : "-"));
                    card.Add(Row("Lifetime kills", N(kills)));
                    card.Add(Row("Lifetime combat money", N(money)));
                    string dimId = d.id;
                    var open = UiKit.MakeButton("Open arenas", () => OpenPage("arenas"), ButtonKind.Primary); open.style.marginTop = 6f; open.style.alignSelf = Align.FlexStart; card.Add(open);
                }
                else
                {
                    card.Add(Wrap(string.IsNullOrEmpty(d.lockedText) ? "This dimension arrives in a later update." : d.lockedText, "text", "text--small"));
                    if (d.requirements.Count > 0) { card.Add(UiKit.MakeLabel("Requirements", "text", "text--small", "text--muted")); foreach (Requirement r in d.requirements) card.Add(RequirementRow(WorldRuntime.Evaluate(r))); }
                    Label note = Wrap("Not playable yet. Nothing can be bought or entered here in this version.", "text", "text--small", "text--muted"); card.Add(note);
                }
                body.Add(card);
            }
        }

        // ------------------------------------------------------------------ Bosses page

        private void BuildBosses(VisualElement root)
        {
            root.Add(Wrap("Bosses are started on purpose from here, in their own arena. Normal spawning pauses during the fight. First clears pay big once; repeat clears pay less and can be farmed.", "text", "text--small", "text--muted", "wp-intro-line"));
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("pg-scroll"); root.Add(scroll); activeScroll = scroll;
            VisualElement body = scroll.contentContainer; body.AddToClassList("pg-body"); body.AddToClassList("wp-cols");

            ArenaDirector director = ArenaDirector.Instance;
            if (director != null && director.BossEncounterActive)
            {
                var banner = new VisualElement(); banner.AddToClassList("pg-banner"); banner.AddToClassList("pg-banner--warn"); banner.style.width = Length.Percent(100f);
                banner.Add(UiKit.MakeLabel("Encounter running: " + director.ActiveBossData.name, "pg-banner__text"));
                banner.Add(UiKit.MakeButton("Abandon (no rewards)", () => { director.AbandonBoss(); }, ButtonKind.Danger));
                body.Add(banner);
            }

            foreach (BossData b in BossCatalog.All)
            {
                WorldCatalog.TryArena(b.arenaId, out ArenaData a);
                BossProgress prog = WorldRuntime.BossState(b.id);
                VisualElement card = Card(b.name + (b.dimensionBoss ? "  \u2022  Dimension boss" : "")); card.AddToClassList("wp-col");
                card.Add(Wrap(b.mechanics, "text", "text--small", "text--muted"));
                card.Add(Row("Arena", a != null ? a.name + (WorldRuntime.IsUnlocked(a.id) ? "" : " (locked)") : b.arenaId));
                card.Add(Row("Health / damage", a != null ? N(b.HealthIn(a)) + " / " + N(b.DamageIn(a)) + " per hit" : "-"));
                card.Add(Row("Phases", b.phases.Count + (b.phases.Count > 1 ? " (damage-reduced shield and helpers at each change)" : "")));
                card.Add(Row("Status", prog.completions > 0 ? "Defeated " + prog.completions + (prog.completions == 1 ? " time" : " times") : "Not defeated"));
                card.Add(Row("Best time", prog.bestSeconds > 0d ? prog.bestSeconds.ToString("0.0", Inv) + " s" : "-"));
                if (a != null)
                {
                    card.Add(Row("First clear", N(a.moneyPerKill * b.firstClearMoneyMultiplier) + " money, " + N(a.xpPerKill * b.firstClearXpMultiplier) + " XP, " + b.firstClearDrops + " guaranteed drops" + (prog.firstClearGranted ? " (already collected)" : "")));
                    card.Add(Row("Repeat clear", N(a.moneyPerKill * b.repeatMoneyMultiplier) + " money, " + N(a.xpPerKill * b.repeatXpMultiplier) + " XP, " + b.repeatDrops + " guaranteed drop(s)"));
                    card.Add(Row("Recommended damage", N(b.RecommendedDps(a)) + " per second (advisory only)"));
                    long kills = WorldRuntime.TotalKills(a.id);
                    card.Add(RequirementRow(new RequirementStatus { available = true, met = WorldRuntime.IsUnlocked(a.id), text = a.name + " unlocked" }));
                    card.Add(RequirementRow(new RequirementStatus { available = true, met = kills >= b.requiredArenaKills, text = "Defeat " + b.requiredArenaKills + " enemies there  (" + Math.Min(kills, b.requiredArenaKills) + " / " + b.requiredArenaKills + ")" }));
                }
                var buttons = new VisualElement(); buttons.style.flexDirection = FlexDirection.Row; buttons.style.marginTop = 6f; buttons.style.flexShrink = 0f; card.Add(buttons);
                bool here = director != null && director.ActiveArena != null && a != null && director.ActiveArena.id == a.id;
                string reason = null;
                bool can = here && director.CanStartBoss(out reason);
                if (!here) reason = a != null && WorldRuntime.IsUnlocked(a.id) ? "Travel to " + a.name + " first." : "Unlock " + (a != null ? a.name : "the arena") + " first.";
                var start = UiKit.MakeButton(prog.completions > 0 ? "Fight again" : "Start encounter", () =>
                {
                    if (director.TryStartBoss(out string why)) ClosePages(); else UiOverlay.Error(why);
                }, ButtonKind.Primary);
                start.SetEnabled(can);
                buttons.Add(start);
                if (!can && reason != null) { Label r = Wrap(reason, "text", "text--small", "text--muted"); r.style.marginLeft = 8f; r.style.alignSelf = Align.Center; buttons.Add(r); }
                if (a != null && !here && WorldRuntime.IsUnlocked(a.id))
                {
                    string target = a.id;
                    var go = UiKit.MakeButton("Travel there", () => TryTravel(target)); go.style.marginLeft = 8f; buttons.Add(go);
                }
                body.Add(card);
            }
        }
    }
}
