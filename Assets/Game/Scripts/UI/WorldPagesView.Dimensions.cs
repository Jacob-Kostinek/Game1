using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Phase 11 Dimensions page: a list of illustrated dimension cards on the left and the selected dimension on the right (summary, requirements, enemies, rewards,
    /// recommended progression and every arena with a travel button). Presentation only; travel and unlocking go through WorldRuntime exactly as before.
    /// The banners are procedural landscape illustrations (DimensionArt) drawn from the dimension style; they are not hand-painted artwork.
    /// </summary>
    public partial class WorldPagesView
    {
        private string selectedDimension;

        private void BuildDimensions(VisualElement root)
        {
            if (string.IsNullOrEmpty(selectedDimension) || !WorldCatalog.TryDimension(selectedDimension, out _))
            {
                WorldCatalog.TryArena(WorldRuntime.CurrentArenaId, out ArenaData cur);
                selectedDimension = cur != null ? cur.dimensionId : WorldCatalog.GrasslandsId;
            }
            root.Add(Wrap("Each dimension is a themed set of arenas with its own enemies, rewards and a ruler. Defeat a dimension's ruler to open the next one.", "text", "text--small", "text--muted", "wp-intro"));
            var cols = new VisualElement(); cols.style.flexDirection = FlexDirection.Row; cols.style.flexGrow = 1f; cols.style.flexShrink = 1f; cols.style.minHeight = 0f; root.Add(cols);

            var list = new ScrollView(ScrollViewMode.Vertical); list.style.width = 310f; list.style.flexShrink = 0f; list.style.marginRight = 8f; cols.Add(list);
            foreach (DimensionData d in WorldCatalog.Dimensions) list.Add(DimensionCard(d));

            var detail = new ScrollView(ScrollViewMode.Vertical); detail.AddToClassList("pg-scroll"); detail.style.flexGrow = 1f; detail.style.flexShrink = 1f; cols.Add(detail); activeScroll = detail;
            if (WorldCatalog.TryDimension(selectedDimension, out DimensionData sel)) DimensionDetail(detail.contentContainer, sel);
        }

        private static Color Shade(Color c, float m) { return new Color(Mathf.Clamp01(c.r * m), Mathf.Clamp01(c.g * m), Mathf.Clamp01(c.b * m), 1f); }

        private VisualElement DimensionBanner(DimensionData d, float height, int variant = 0) { return new DimensionArt(d, height, variant); }

        private VisualElement DimensionCard(DimensionData d)
        {
            bool sel = d.id == selectedDimension;
            var card = new VisualElement(); card.AddToClassList("card"); card.AddToClassList("wp-card"); card.style.flexShrink = 0f; card.style.marginBottom = 6f;
            if (sel) { card.style.borderLeftColor = card.style.borderRightColor = card.style.borderTopColor = card.style.borderBottomColor = d.color; card.style.borderLeftWidth = card.style.borderRightWidth = card.style.borderTopWidth = card.style.borderBottomWidth = 2f; }
            card.Add(DimensionBanner(d, 54f));
            bool entered = DimensionEntered(d);
            card.Add(UiKit.MakeLabel(d.name, "wp-card__title"));
            int total = d.arenaIds.Count, unlocked = WorldRuntime.UnlockedArenaCount(d.id);
            card.Add(UiKit.MakeLabel(entered ? unlocked + " / " + total + " arenas unlocked" : "Locked  \u2022  " + total + " arenas", "text", "text--small", "text--muted"));
            card.Add(Bar(total > 0 ? (float)unlocked / total : 0f, ""));
            string id = d.id;
            card.RegisterCallback<ClickEvent>(e => { selectedDimension = id; Build(); });
            return card;
        }

        /// <summary>True when the player has met the dimension's entry requirements (Grasslands: always).</summary>
        private static bool DimensionEntered(DimensionData d)
        {
            if (d.id == WorldCatalog.GrasslandsId) return true;
            for (int i = 0; i < d.requirements.Count; i++) if (!WorldRuntime.Evaluate(d.requirements[i]).met) return false;
            return true;
        }

        private void DimensionDetail(VisualElement body, DimensionData d)
        {
            List<ArenaData> arenas = WorldCatalog.ArenasOf(d.id);
            VisualElement head = Card(d.name);
            head.Add(DimensionBanner(d, 110f));
            head.Add(Wrap(d.description, "text", "text--small", "text--muted"));
            bool entered = DimensionEntered(d);
            head.Add(Row("Status", WorldRuntime.IsDimensionCompleted(d.id) ? "Completed" : entered ? "Open" : "Locked"));
            head.Add(Row("Design target", WorldExpansion.TargetHours(d.id) + (d.id == WorldCatalog.GrasslandsId ? "" : "  (a balance target, not a measurement)")));
            if (arenas.Count > 0)
            {
                ArenaData first = arenas[0], last = arenas[arenas.Count - 1];
                head.Add(Row("Recommended level", first.recommendedLevel + " - " + last.recommendedLevel));
                head.Add(Row("Item levels dropped", first.itemLevelMin + " - " + last.itemLevelMax));
                head.Add(Row("Money per kill", N(first.moneyPerKill) + " - " + N(last.moneyPerKill)));
                head.Add(Row("XP per kill", N(first.xpPerKill) + " - " + N(last.xpPerKill)));
            }
            long kills = 0; double money = 0d;
            foreach (ArenaData a in arenas) { kills += WorldRuntime.TotalKills(a.id); money += WorldRuntime.Progress(a.id).stats.money; }
            head.Add(Row("Arenas unlocked", WorldRuntime.UnlockedArenaCount(d.id) + " / " + arenas.Count));
            head.Add(Row("Bosses defeated", WorldRuntime.DefeatedBossCount(d.id) + " / " + CountBosses(arenas)));
            head.Add(Row("Ruler", d.bossId != null && BossCatalog.TryGet(d.bossId, out BossData rb) ? rb.name + (WorldRuntime.IsBossDefeated(d.bossId) ? " (defeated)" : " (not defeated)") : "-"));
            head.Add(Row("Lifetime kills", N(kills)));
            head.Add(Row("Lifetime combat money", N(money)));
            if (d.requirements.Count > 0 && !entered)
            {
                head.Add(UiKit.MakeLabel("To enter", "text", "text--small", "text--muted"));
                foreach (Requirement r in d.requirements) head.Add(RequirementRow(WorldRuntime.Evaluate(r)));
            }
            body.Add(head);

            VisualElement en = Card("Enemies");
            var seen = new bool[6];
            foreach (ArenaData a in arenas) for (int i = 0; i < 6 && i < a.speciesWeights.Length; i++) if (a.speciesWeights[i] > 0d) seen[i] = true;
            for (int i = 0; i < 6; i++) if (seen[i]) en.Add(Row(WorldExpansion.EnemyName(d.id, (SpeciesId)i), InfinityForge.World.Species.Get((SpeciesId)i).description));
            body.Add(en);

            VisualElement ar = Card("Arenas");
            foreach (ArenaData a in arenas)
            {
                bool unlocked = WorldRuntime.IsUnlocked(a.id);
                var row = new VisualElement(); row.style.flexShrink = 0f; row.style.marginBottom = 6f;
                var top = new VisualElement(); top.style.flexDirection = FlexDirection.Row; top.style.alignItems = Align.Center; top.style.flexShrink = 0f; row.Add(top);
                Label name = UiKit.MakeLabel(a.name + (a.bossId != null ? "   \u2022  Boss" : ""), "text"); name.style.flexGrow = 1f; top.Add(name);
                string aid = a.id; bool current = a.id == WorldRuntime.CurrentArenaId;
                Button go = UiKit.MakeButton(current ? "You are here" : unlocked ? "Travel" : "View", () => { if (unlocked) TryTravel(aid); else { selectedArena = aid; OpenPage("arenas"); } }, unlocked ? ButtonKind.Primary : ButtonKind.Secondary);
                go.SetEnabled(!current); top.Add(go);
                row.Add(Wrap(a.description, "text", "text--small", "text--muted"));
                row.Add(Wrap("Level " + a.recommendedLevel + "  \u2022  item level " + a.itemLevelMin + "-" + a.itemLevelMax + "  \u2022  " + N(a.moneyPerKill) + " money, " + N(a.xpPerKill) + " XP per kill  \u2022  mastery " + WorldRuntime.MasteryLevel(a.id), "text", "text--small"));
                if (!unlocked) { foreach (RequirementStatus s in WorldRuntime.Evaluate(a)) row.Add(RequirementRow(s)); }
                ar.Add(row);
            }
            body.Add(ar);
        }

        private static int CountBosses(List<ArenaData> arenas) { int n = 0; foreach (ArenaData a in arenas) if (a.bossId != null) n++; return n; }
    }
}
