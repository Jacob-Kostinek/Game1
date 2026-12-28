#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.StyleLab.UIBoards
{
    public enum BoardPage { Components = 0, Icons = 1, Fonts = 2, Cards = 3, Inventory = 4, Range = 5 }

    /// <summary>Mock data only. Nothing here touches production data, saves or balance.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MockData
    {
        public class Weapon
        {
            public string name; public int rarity; public int level; public string type;
            public double damage, fireRate, crit, value;
        }

        public static readonly string[] Types = { "Pistol", "SMG", "Assault Rifle", "Shotgun", "Sniper" };
        private static readonly string[] Prefix = { "Ember", "Rift", "Vanta", "Halcyon", "Gale", "Obsidian", "Nova", "Kestrel", "Warden", "Aurora" };

        public static List<Weapon> Weapons(int count)
        {
            System.Random rng = new System.Random(4242);
            List<Weapon> l = new List<Weapon>();
            for (int i = 0; i < count; i++)
            {
                int rarity = LabLoot.Roll(rng);
                Weapon w = new Weapon();
                w.type = Types[rng.Next(Types.Length)];
                w.name = Prefix[rng.Next(Prefix.Length)] + " " + w.type;
                w.rarity = rarity;
                w.level = 1 + rng.Next(60);
                w.damage = Math.Round(40 * Math.Pow(1.8, rarity) * (0.8 + rng.NextDouble() * 0.5) * (1 + w.level * 0.05));
                w.fireRate = Math.Round(1 + rng.NextDouble() * 9, 1);
                w.crit = Math.Round(2 + rng.NextDouble() * 18, 1);
                w.value = Math.Round(w.damage * 12);
                l.Add(w);
            }
            // a couple of huge values to exercise the large-number formatter
            l[0].damage = 4.2e9; l[0].value = 8.8e12; l[0].rarity = 6; l[0].name = "Aurora Rifle";
            if (count > 3) { l[3].damage = 1.5e6; l[3].rarity = 4; }
            return l;
        }

        public class Robot { public string name; public int level; public double dps, kills, upkeep; public int weaponRarity; public string weapon, target; public float progress; }

        public static List<Robot> Robots(int count)
        {
            System.Random rng = new System.Random(777);
            string[] targets = { "Nearest", "Strongest", "Weakest", "Boss first" };
            List<Robot> l = new List<Robot>();
            for (int i = 0; i < count; i++)
            {
                Robot r = new Robot();
                r.name = "Range Bot " + (i + 1).ToString("00");
                r.level = 1 + rng.Next(40);
                r.weaponRarity = Math.Min(6, rng.Next(7));
                r.weapon = Prefix[rng.Next(Prefix.Length)] + " " + Types[rng.Next(Types.Length)];
                r.dps = Math.Round(100 * Math.Pow(2.2, r.weaponRarity) * (1 + r.level * 0.1));
                r.kills = Math.Round(r.dps * (3 + rng.NextDouble() * 5));
                r.upkeep = Math.Round(r.level * 3.5);
                r.target = targets[rng.Next(targets.Length)];
                r.progress = (float)rng.NextDouble();
                l.Add(r);
            }
            return l;
        }
    }

    /// <summary>Builds the comparison pages for one theme. Pass narrow=true to stack columns (small windows).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BoardPages
    {
        public static VisualElement Build(BoardPage page, BoardTheme theme, VisualElement tooltipRoot, bool narrow)
        {
            BoardKit k = new BoardKit(theme);
            VisualElement root = new VisualElement();
            root.style.flexGrow = 1;
            root.style.minHeight = 0;
            root.style.minWidth = 0;
            root.style.backgroundColor = theme.pal.bg;
            BoardKit.Pad(root, 10);
            // header strip identifying the variant being shown
            Label tag = k.Text(theme.Label, TextRole.Small, theme.pal.accentText);
            tag.style.marginBottom = 6; tag.style.flexShrink = 0;
            root.Add(tag);
            if (theme.fonts.anyMissing)
            {
                Label warn = k.Text("Font files missing (" + theme.fonts.note + ") - Unity default shown instead. See Docs/STYLE_LAB.md.", TextRole.Small, theme.pal.negative);
                warn.style.flexShrink = 0; warn.style.marginBottom = 6;
                root.Add(warn);
            }
            VisualElement body = null;
            switch (page)
            {
                case BoardPage.Components: body = Components(k, tooltipRoot); break;
                case BoardPage.Icons: body = Icons(k); break;
                case BoardPage.Fonts: body = Fonts(k); break;
                case BoardPage.Cards: body = Cards(k); break;
                case BoardPage.Inventory: body = Inventory(k, tooltipRoot, narrow); break;
                case BoardPage.Range: body = Range(k, tooltipRoot, narrow); break;
            }
            body.style.flexGrow = 1;
            body.style.minHeight = 0;
            root.Add(body);
            return root;
        }

        private static ScrollView PageScroll(BoardKit k)
        {
            ScrollView sv = k.Scroll();
            return sv;
        }

        // ================================================================= Components
        private static VisualElement Components(BoardKit k, VisualElement tipRoot)
        {
            BoardPalette P = k.t.pal;
            ScrollView sv = PageScroll(k);

            VisualElement s = k.Section("Buttons", "Default, hover, selected, disabled. Disabled buttons always show a reason.");
            VisualElement r = k.Row(); r.style.flexWrap = Wrap.Wrap;
            VisualElement b1 = k.Button("Upgrade", "upgrade", BoardKit.BtnState.Default, false);
            VisualElement b2 = k.Button("Upgrade", "upgrade", BoardKit.BtnState.Hover, false);
            VisualElement b3 = k.Button("Equipped", "equipment", BoardKit.BtnState.Selected, false);
            VisualElement b4 = k.Button("Upgrade", "lock", BoardKit.BtnState.Disabled, false);
            foreach (VisualElement b in new[] { b1, b2, b3, b4 }) { b.style.marginRight = 10; b.style.marginBottom = 6; r.Add(b); }
            s.Add(r);
            s.Add(k.Text("Disabled reason: Requires 1.25K coins (you have 840).", TextRole.Small, P.negative));
            VisualElement live = k.Row(); live.style.marginTop = 8;
            live.Add(k.Text("Live (hover me):", TextRole.Small));
            VisualElement lb = k.Button("Hover test", "range", BoardKit.BtnState.Default, true);
            lb.style.marginLeft = 8; live.Add(lb);
            s.Add(live);
            sv.Add(s);

            s = k.Section("Progress bars", "Value label is inside the bar (no colour-only meaning).");
            s.Add(k.ProgressBar(0.72f, "72%")); s.Add(k.Gap(6));
            s.Add(k.ProgressBar(0.25f, "XP 2.5K / 10K", P.currency)); s.Add(k.Gap(6));
            s.Add(k.ProgressBar(0.9f, "Upkeep 90%", P.negative)); s.Add(k.Gap(6));
            s.Add(k.ProgressBar(0.4f, "", P.positive, 8));
            sv.Add(s);

            s = k.Section("Scrollbars", "Always visible, 14 px wide, min thumb size, no arrow buttons.");
            ScrollView demo = k.Scroll(110);
            demo.style.backgroundColor = P.panelRaised;
            for (int i = 0; i < 12; i++) demo.Add(k.Text("List row " + (i + 1) + " - scroll with the wheel or drag the thumb", TextRole.Body));
            s.Add(demo);
            sv.Add(s);

            s = k.Section("Tooltips", "Static preview + real hover tooltip on the weapon chip below.");
            VisualElement tip = k.Panel(10, true);
            tip.style.maxWidth = 300; tip.style.marginBottom = 8;
            tip.Add(k.Text("Obsidian SMG", TextRole.BodyBold));
            tip.Add(k.RarityTag(3));
            tip.Add(k.StatRow("Damage", "1.23K", BoardKit.Delta.Better));
            tip.Add(k.StatRow("Fire rate", "6.5/s", BoardKit.Delta.Worse));
            tip.Add(k.StatRow("Crit", "9.0%", BoardKit.Delta.Same));
            s.Add(tip);
            VisualElement hoverTarget = k.Chip("Hover for tooltip", false, "weapon");
            k.AttachTooltip(hoverTarget, tipRoot, "Rift Rifle", new[] { "Damage 4.20B", "Fire rate 5.0/s", "Sell value 8.80T" });
            s.Add(hoverTarget);
            sv.Add(s);

            s = k.Section("Currency and large numbers", "Single formatter: NumberFormatter.Format (gold coin icon + gold text).");
            double[] nums = { 12, 999, 1234, 56789, 1.23e6, 7.5e9, 3.2e15, 4.1e33, 9.9e70 };
            VisualElement nr = k.Row(); nr.style.flexWrap = Wrap.Wrap;
            foreach (double n in nums) { VisualElement c = k.Currency(n, TextRole.NumberBig); c.style.marginRight = 20; c.style.marginBottom = 6; nr.Add(c); }
            s.Add(nr);
            sv.Add(s);

            s = k.Section("Positive / negative / neutral comparisons", "Colour plus marker: ^ better, v worse, = unchanged (ASCII markers for now; real arrow icons come with final art).");
            VisualElement cmp = k.Panel(10, true); cmp.style.maxWidth = 360;
            cmp.Add(k.StatRow("Damage", "+1.5K", BoardKit.Delta.Better));
            cmp.Add(k.StatRow("Fire rate", "-0.8/s", BoardKit.Delta.Worse));
            cmp.Add(k.StatRow("Reload", "0.0s", BoardKit.Delta.Same));
            cmp.Add(k.StatRow("Upkeep", "+120", BoardKit.Delta.Worse));
            s.Add(cmp);
            sv.Add(s);

            s = k.Section("Rarity", "Seven rarities. Chip shape + letter + pips + name tint: never colour alone. Left = raw colour, right = palette text tint.");
            for (int i = 0; i < 7; i++)
            {
                VisualElement rr = k.Row(); rr.style.height = 30;
                VisualElement a = k.RarityTag(i, null, true); a.style.width = 230;
                VisualElement b = k.RarityTag(i, null, false);
                rr.Add(a); rr.Add(b);
                Label ratio = k.Text("raw " + BoardPalette.Contrast(LabLoot.Colors[i], P.panel).ToString("0.0") + ":1 | tint " + BoardPalette.Contrast(P.RarityText(i), P.panel).ToString("0.0") + ":1", TextRole.Small);
                ratio.style.marginLeft = 16; rr.Add(ratio);
                s.Add(rr);
            }
            sv.Add(s);
            return sv;
        }

        // ================================================================= Icons
        private static VisualElement Icons(BoardKit k)
        {
            BoardPalette P = k.t.pal;
            ScrollView sv = PageScroll(k);
            foreach (IconStyle st in new[] { IconStyle.Outline, IconStyle.Filled, IconStyle.Duotone })
            {
                VisualElement s = k.Section("Icons - " + st, "Original shapes on a 24 px grid, drawn at 16 / 24 / 32 px. Same definitions export to SVG.");
                VisualElement grid = k.Row(); grid.style.flexWrap = Wrap.Wrap; grid.style.alignItems = Align.FlexStart;
                foreach (IconLibrary.IconDef def in IconLibrary.All)
                {
                    VisualElement cell = k.Col(); cell.style.alignItems = Align.Center; cell.style.width = 96; cell.style.marginBottom = 10;
                    VisualElement sizes = k.Row();
                    foreach (float sz in new[] { 16f, 24f, 32f })
                    {
                        VisualElement ic = IconLibrary.Create(def.name, st, sz, P.text, P.accentText);
                        ic.style.marginRight = 6; sizes.Add(ic);
                    }
                    cell.Add(sizes);
                    cell.Add(k.Text(def.name, TextRole.Small));
                    grid.Add(cell);
                }
                s.Add(grid);
                sv.Add(s);
            }
            return sv;
        }

        // ================================================================= Fonts
        private static VisualElement Fonts(BoardKit k)
        {
            BoardPalette P = k.t.pal;
            ScrollView sv = PageScroll(k);
            VisualElement s = k.Section("Font pairing: " + k.t.fonts.name, k.t.fonts.note.Length > 0 ? k.t.fonts.note : "All requested files loaded.");
            s.Add(k.Text("Infinity Forge", TextRole.Title));
            s.Add(k.Text("Inventory & Equipment  -  Shooting Range", TextRole.Heading));
            s.Add(k.Text("Weapon comparison, robot upgrades, facility levels", TextRole.Subheading));
            s.Add(k.Gap(6));
            s.Add(k.Text("Body: The quick brown fox jumps over the lazy dog. 0123456789 - Damage 1.23K, Fire rate 6.5/s, Upkeep 3.2B.", TextRole.Body));
            s.Add(k.Text("Bold body: Equip Obsidian SMG? Replaces Ember Pistol.", TextRole.BodyBold));
            s.Add(k.Text("Small / secondary: Requires level 20. Cooldown 4.5 s. Sell value 12.5K.", TextRole.Small));
            s.Add(k.Gap(6));
            VisualElement nums = k.Row(); nums.style.flexWrap = Wrap.Wrap;
            foreach (string n in new[] { "1,234", "12.3K", "4.56M", "7.89B", "1.11T", "9.99Qa", "2.50e+75", "0.00", "11111", "88888" })
            { Label l = k.Text(n, TextRole.NumberBig, P.currency); l.style.marginRight = 18; nums.Add(l); }
            s.Add(nums);
            s.Add(k.Text("Digit alignment check: stacked numbers (Unity UI does not use tabular figures by default):", TextRole.Small));
            foreach (string n in new[] { "1,111", "8,888", "10.0K", "88.8K" }) s.Add(k.Text(n, TextRole.Number, P.currency));
            s.Add(k.Gap(6));
            s.Add(k.Text("Legibility at small size (13 px): Illegal 1 l I O 0 o - ilI1 O0 B8 S5 Z2", TextRole.Small));
            sv.Add(s);
            return sv;
        }

        // ================================================================= Cards
        private static VisualElement Cards(BoardKit k)
        {
            BoardPalette P = k.t.pal;
            ScrollView sv = PageScroll(k);
            VisualElement s = k.Section("Character training card");
            VisualElement c = k.Card(2, false);
            VisualElement hd = k.Row(); hd.style.justifyContent = Justify.SpaceBetween;
            VisualElement left = k.Row(); left.Add(k.Icon("training", 28)); left.Add(k.Gap(8)); left.Add(k.Text("Marksmanship", TextRole.Subheading));
            hd.Add(left); hd.Add(k.Text("Lv 14 / 50", TextRole.Number));
            c.Add(hd);
            c.Add(k.Text("Increases damage dealt by all weapons.", TextRole.Small));
            c.Add(k.Gap(4));
            c.Add(k.ProgressBar(0.28f, "28%"));
            c.Add(k.Gap(4));
            c.Add(k.StatRow("Damage bonus", "+42% > +45%", BoardKit.Delta.Better));
            VisualElement fr = k.Row(); fr.style.justifyContent = Justify.SpaceBetween; fr.style.marginTop = 6;
            fr.Add(k.Currency(12500)); fr.Add(k.Button("Train", "upgrade", BoardKit.BtnState.Default, true));
            c.Add(fr);
            s.Add(c); sv.Add(s);

            s = k.Section("Shooting Range robot card");
            c = k.Card(4, true);
            hd = k.Row(); hd.style.justifyContent = Justify.SpaceBetween;
            left = k.Row(); left.Add(k.Icon("robot", 28)); left.Add(k.Gap(8)); left.Add(k.Text("Range Bot 07", TextRole.Subheading));
            hd.Add(left); hd.Add(k.Chip("Selected", true, "check"));
            c.Add(hd);
            c.Add(k.RarityTag(4, "Aurora Rifle"));
            c.Add(k.StatRow("DPS", "1.23M", BoardKit.Delta.Better));
            c.Add(k.StatRow("Upkeep", "420/min", BoardKit.Delta.Worse));
            c.Add(k.StatRow("Target", "Nearest", BoardKit.Delta.Same, false));
            s.Add(c); sv.Add(s);

            s = k.Section("Facility upgrade card");
            c = k.Card(0, false);
            hd = k.Row(); hd.style.justifyContent = Justify.SpaceBetween;
            left = k.Row(); left.Add(k.Icon("range", 28)); left.Add(k.Gap(8)); left.Add(k.Text("Auto-Loader", TextRole.Subheading));
            hd.Add(left); hd.Add(k.Text("Lv 3 > 4", TextRole.Number));
            c.Add(hd);
            c.Add(k.StatRow("Ammo capacity", "+25%", BoardKit.Delta.Better));
            c.Add(k.StatRow("Power draw", "+8", BoardKit.Delta.Worse));
            c.Add(k.StatRow("Reload speed", "no change", BoardKit.Delta.Same));
            fr = k.Row(); fr.style.justifyContent = Justify.SpaceBetween; fr.style.marginTop = 6;
            fr.Add(k.Currency(3.4e6));
            VisualElement bt = k.Button("Upgrade", "lock", BoardKit.BtnState.Disabled, false);
            fr.Add(bt);
            c.Add(fr);
            c.Add(k.Text("Cannot upgrade: need 3.40M coins (you have 1.20M).", TextRole.Small, P.negative));
            s.Add(c); sv.Add(s);
            return sv;
        }

        private static string[] NavIcons = { "inventory", "equipment", "range", "training", "research", "crafting", "settings" };
        private static string[] NavLabels = { "Inventory", "Equipment", "Range", "Training", "Research", "Crafting", "Settings" };

        // ================================================================= Inventory & Equipment mockup
        private static VisualElement Inventory(BoardKit k, VisualElement tipRoot, bool narrow)
        {
            BoardPalette P = k.t.pal;
            List<MockData.Weapon> weapons = MockData.Weapons(120);
            int selectedIndex = 3;
            MockData.Weapon equipped = weapons[1];

            VisualElement page = new VisualElement();
            page.style.flexDirection = narrow ? FlexDirection.Column : FlexDirection.Row;
            page.style.flexGrow = 1; page.style.minHeight = 0;

            if (!narrow) { VisualElement nav = k.NavBar(NavIcons, NavLabels, 0); nav.style.marginRight = 8; page.Add(nav); }

            // ---- list column
            VisualElement listCol = k.Panel(10);
            listCol.style.flexGrow = 1; listCol.style.flexBasis = narrow ? 200 : 0; listCol.style.minHeight = 0; listCol.style.minWidth = 0;
            if (!narrow) listCol.style.marginRight = 8; else listCol.style.marginBottom = 8;
            VisualElement hdr = k.Row(); hdr.style.justifyContent = Justify.SpaceBetween; hdr.style.flexShrink = 0;
            hdr.Add(k.Text("Inventory", TextRole.Heading));
            hdr.Add(k.Text(weapons.Count + " weapons", TextRole.Small));
            listCol.Add(hdr);
            VisualElement sort = k.Row(); sort.style.flexWrap = Wrap.Wrap; sort.style.marginTop = 6; sort.style.marginBottom = 6; sort.style.flexShrink = 0;
            string[] sorts = { "Rarity", "Damage", "Level", "Value" };
            VisualElement search = k.Chip("Search", false, "search"); search.style.marginRight = 6; sort.Add(search);
            for (int i = 0; i < sorts.Length; i++) { VisualElement c = k.Chip(sorts[i] + (i == 0 ? " (v)" : ""), i == 0, "sort"); c.style.marginRight = 6; sort.Add(c); }
            listCol.Add(sort);
            ScrollView list = k.Scroll();
            for (int i = 0; i < weapons.Count; i++)
            {
                MockData.Weapon w = weapons[i];
                VisualElement card = k.Card(w.rarity, i == selectedIndex);
                VisualElement r1 = k.Row(); r1.style.justifyContent = Justify.SpaceBetween;
                r1.Add(k.RarityTag(w.rarity, w.name));
                r1.Add(k.Text("Lv " + w.level, TextRole.Small));
                card.Add(r1);
                VisualElement r2 = k.Row(); r2.style.justifyContent = Justify.SpaceBetween;
                r2.Add(k.Text("DMG " + NumberFormatter.Format(w.damage), TextRole.Small, P.text));
                r2.Add(k.Compare(NumberFormatter.Format(Math.Abs(w.damage - equipped.damage)), w.damage > equipped.damage ? BoardKit.Delta.Better : w.damage < equipped.damage ? BoardKit.Delta.Worse : BoardKit.Delta.Same));
                card.Add(r2);
                MockData.Weapon wcap = w;
                k.AttachTooltip(card, tipRoot, w.name, new[] { w.type + " | Lv " + w.level, "Damage " + NumberFormatter.Format(w.damage), "Sell value " + NumberFormatter.Format(w.value) });
                list.Add(card);
            }
            listCol.Add(list);
            page.Add(listCol);

            // ---- detail column (pinned header + comparison, independent scroll for stats)
            MockData.Weapon sel = weapons[selectedIndex];
            VisualElement det = k.Panel(10);
            det.style.flexGrow = 1; det.style.flexBasis = narrow ? 260 : 0; det.style.minHeight = 0; det.style.minWidth = 0;
            det.Add(k.Text("Selected weapon", TextRole.Small, P.textSecondary));
            det.Add(k.RarityTag(sel.rarity, sel.name));
            det.Add(k.Text(sel.type + " | Level " + sel.level, TextRole.Small));
            det.Add(k.Divider());
            VisualElement hdrRow = k.Row(); hdrRow.style.flexShrink = 0;
            Label h1 = k.Text("Stat", TextRole.Small, P.textSecondary); h1.style.flexGrow = 1;
            Label h2 = k.Text("Selected", TextRole.Small, P.textSecondary); h2.style.width = 90;
            Label h3 = k.Text("Equipped", TextRole.Small, P.textSecondary); h3.style.width = 90;
            Label h4 = k.Text("Change", TextRole.Small, P.textSecondary); h4.style.width = 110;
            hdrRow.Add(h1); hdrRow.Add(h2); hdrRow.Add(h3); hdrRow.Add(h4);
            det.Add(hdrRow);
            ScrollView stats = k.Scroll();
            AddCompareRow(k, stats, "Damage", sel.damage, equipped.damage, true);
            AddCompareRow(k, stats, "Fire rate", sel.fireRate, equipped.fireRate, true);
            AddCompareRow(k, stats, "Crit chance %", sel.crit, equipped.crit, true);
            AddCompareRow(k, stats, "Sell value", sel.value, equipped.value, true);
            AddCompareRow(k, stats, "Level", sel.level, equipped.level, true);
            AddCompareRow(k, stats, "Upkeep", 40, 40, false);
            AddCompareRow(k, stats, "Heat per shot", 12, 9, false);
            det.Add(stats);
            VisualElement actions = k.Row(); actions.style.flexShrink = 0; actions.style.marginTop = 8; actions.style.flexWrap = Wrap.Wrap;
            VisualElement eq = k.Button("Equip", "equipment", BoardKit.BtnState.Default, true); eq.style.marginRight = 8;
            VisualElement up = k.Button("Upgrade", "lock", BoardKit.BtnState.Disabled, false); up.style.marginRight = 8;
            actions.Add(eq); actions.Add(up); actions.Add(k.Currency(sel.value));
            det.Add(actions);
            det.Add(k.Text("Upgrade unavailable: weapon is at the level cap for your character level.", TextRole.Small, P.textDisabled));
            page.Add(det);
            return page;
        }

        private static void AddCompareRow(BoardKit k, VisualElement parent, string name, double a, double b, bool higherBetter)
        {
            VisualElement r = k.Row(); r.style.minHeight = 28; r.style.flexShrink = 0;
            Label n = k.Text(name, TextRole.Body); n.style.flexGrow = 1;
            Label va = k.Text(NumberFormatter.Format(a), TextRole.Number); va.style.width = 90;
            Label vb = k.Text(NumberFormatter.Format(b), TextRole.Number, k.t.pal.textSecondary); vb.style.width = 90;
            double d = a - b;
            BoardKit.Delta dl = Math.Abs(d) < 1e-9 ? BoardKit.Delta.Same : ((d > 0) == higherBetter ? BoardKit.Delta.Better : BoardKit.Delta.Worse);
            Label c = k.Compare(dl == BoardKit.Delta.Same ? "0" : (d > 0 ? "+" : "-") + NumberFormatter.Format(Math.Abs(d)), dl); c.style.width = 110;
            r.Add(n); r.Add(va); r.Add(vb); r.Add(c);
            parent.Add(r);
        }

        // ================================================================= Shooting Range mockup
        private static VisualElement Range(BoardKit k, VisualElement tipRoot, bool narrow)
        {
            BoardPalette P = k.t.pal;
            List<MockData.Robot> robots = MockData.Robots(80);
            List<MockData.Weapon> weapons = MockData.Weapons(60);
            int selRobot = 6;
            MockData.Robot rb = robots[selRobot];

            VisualElement page = new VisualElement();
            page.style.flexDirection = narrow ? FlexDirection.Column : FlexDirection.Row;
            page.style.flexGrow = 1; page.style.minHeight = 0;
            if (!narrow) { VisualElement nav = k.NavBar(NavIcons, NavLabels, 2); nav.style.marginRight = 8; page.Add(nav); }

            // ---- robot list
            VisualElement listCol = k.Panel(10);
            listCol.style.flexGrow = 1; listCol.style.flexBasis = narrow ? 180 : 0; listCol.style.minHeight = 0; listCol.style.minWidth = 0;
            if (!narrow) listCol.style.marginRight = 8; else listCol.style.marginBottom = 8;
            VisualElement hdr = k.Row(); hdr.style.justifyContent = Justify.SpaceBetween; hdr.style.flexShrink = 0;
            hdr.Add(k.Text("Robots", TextRole.Heading)); hdr.Add(k.Text(robots.Count + " active", TextRole.Small));
            listCol.Add(hdr);
            VisualElement sort = k.Row(); sort.style.flexWrap = Wrap.Wrap; sort.style.marginTop = 6; sort.style.marginBottom = 6; sort.style.flexShrink = 0;
            string[] sorts = { "Level", "DPS", "Upkeep", "Name" };
            for (int i = 0; i < sorts.Length; i++) { VisualElement c = k.Chip(sorts[i], i == 1, "sort"); c.style.marginRight = 6; sort.Add(c); }
            listCol.Add(sort);
            ScrollView list = k.Scroll();
            for (int i = 0; i < robots.Count; i++)
            {
                MockData.Robot r = robots[i];
                VisualElement card = k.Card(r.weaponRarity, i == selRobot);
                VisualElement r1 = k.Row(); r1.style.justifyContent = Justify.SpaceBetween;
                VisualElement nm = k.Row(); nm.Add(k.Icon("robot", 20)); nm.Add(k.Gap(6)); nm.Add(k.Text(r.name, TextRole.BodyBold));
                r1.Add(nm); r1.Add(k.Text("Lv " + r.level, TextRole.Small));
                card.Add(r1);
                card.Add(k.Text(r.weapon + " | " + r.target, TextRole.Small));
                card.Add(k.Gap(3));
                card.Add(k.ProgressBar(r.progress, "", null, 6));
                list.Add(card);
            }
            listCol.Add(list);
            page.Add(listCol);

            // ---- right column: PINNED robot summary + comparison (always visible), weapon chooser scrolls underneath
            VisualElement det = k.Panel(10);
            det.style.flexGrow = 1.3f; det.style.flexBasis = narrow ? 300 : 0; det.style.minHeight = 0; det.style.minWidth = 0;
            VisualElement pinned = k.Panel(10, true); pinned.style.flexShrink = 0; pinned.style.marginBottom = 8;
            VisualElement p1 = k.Row(); p1.style.justifyContent = Justify.SpaceBetween;
            VisualElement pn = k.Row(); pn.Add(k.Icon("robot", 28)); pn.Add(k.Gap(8)); pn.Add(k.Text(rb.name + "  (Lv " + rb.level + ")", TextRole.Subheading));
            p1.Add(pn); p1.Add(k.Chip("Selected", true, "check"));
            pinned.Add(p1);
            pinned.Add(k.RarityTag(rb.weaponRarity, rb.weapon));
            VisualElement stats = k.Row(); stats.style.flexWrap = Wrap.Wrap;
            Action<string, string> add = (n, v) => { VisualElement c = k.Col(); c.style.marginRight = 20; c.Add(k.Text(n, TextRole.Small, P.textSecondary)); c.Add(k.Text(v, TextRole.Number)); stats.Add(c); };
            add("DPS", NumberFormatter.Format(rb.dps)); add("Kills/min", NumberFormatter.Format(rb.kills)); add("Upkeep", NumberFormatter.Format(rb.upkeep)); add("Target", rb.target);
            pinned.Add(stats);
            det.Add(pinned);

            VisualElement tgt = k.Row(); tgt.style.flexShrink = 0; tgt.style.flexWrap = Wrap.Wrap; tgt.style.marginBottom = 6;
            tgt.Add(k.Text("Target:", TextRole.Small)); tgt.Add(k.Gap(6));
            string[] targets = { "Nearest", "Strongest", "Weakest", "Boss first" };
            for (int i = 0; i < targets.Length; i++) { VisualElement c = k.Chip(targets[i], targets[i] == rb.target); c.style.marginRight = 6; tgt.Add(c); }
            det.Add(tgt);

            det.Add(k.Text("Change weapon (comparison vs current)", TextRole.Subheading));
            ScrollView wl = k.Scroll();
            for (int i = 0; i < weapons.Count; i++)
            {
                MockData.Weapon w = weapons[i];
                VisualElement card = k.Card(w.rarity, false);
                VisualElement r1 = k.Row(); r1.style.justifyContent = Justify.SpaceBetween;
                r1.Add(k.RarityTag(w.rarity, w.name));
                BoardKit.Delta d = w.damage > rb.dps / 10 ? BoardKit.Delta.Better : BoardKit.Delta.Worse;
                r1.Add(k.Compare("DPS " + NumberFormatter.Format(w.damage * w.fireRate), d));
                card.Add(r1);
                VisualElement r2 = k.Row(); r2.style.justifyContent = Justify.SpaceBetween;
                r2.Add(k.Text(w.type + " | Lv " + w.level, TextRole.Small));
                bool canEquip = i % 5 != 0;
                VisualElement btn = k.Button(canEquip ? "Assign" : "In use", canEquip ? "check" : "lock", canEquip ? BoardKit.BtnState.Default : BoardKit.BtnState.Disabled, true);
                r2.Add(btn);
                card.Add(r2);
                if (!canEquip) card.Add(k.Text("Already assigned to Range Bot 0" + (i % 9 + 1) + ".", TextRole.Small, P.textDisabled));
                wl.Add(card);
            }
            det.Add(wl);
            page.Add(det);
            return page;
        }
    }
}
#endif
