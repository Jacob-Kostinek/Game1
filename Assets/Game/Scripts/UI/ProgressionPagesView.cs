using System;
using System.Collections.Generic;
using System.Globalization;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Phase 7 interface: extra tabs on the Character page (Attributes, Detailed Statistics), the Skills page and the Talents page. Added to the
    /// scene's PageHost automatically when the game starts (no scene setup). Presentation only: every number comes from ProgressionRuntime / the
    /// stat engine, every purchase goes through the progression rules. Event driven: it redraws only when something changed, at most about 8 times a second.
    /// </summary>
    public partial class ProgressionPagesView : MonoBehaviour
    {
        private PageHost host;
        private string openPage;
        private bool dirty;
        private float refreshTimer;
        private bool subscribed;

        private PlayerEquipment equipment;
        private InfinityForge.Automation.PlayerShootingRange shootingRange;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            PageHost h = FindAnyObjectByType<PageHost>();
            if (h != null && h.GetComponent<ProgressionPagesView>() == null) h.gameObject.AddComponent<ProgressionPagesView>();
        }

        private void Awake() { host = GetComponent<PageHost>(); }
        private void OnEnable() { host.PageOpened += OnPageOpened; host.PageClosed += OnPageClosed; }
        private void OnDisable() { host.PageOpened -= OnPageOpened; host.PageClosed -= OnPageClosed; Unsubscribe(); }

        private void OnPageOpened(PageDefinition page, VisualElement content)
        {
            if (page.id != "character" && page.id != "skills" && page.id != "talents") return;
            if (equipment == null) equipment = FindAnyObjectByType<PlayerEquipment>();
            if (shootingRange == null) shootingRange = FindAnyObjectByType<InfinityForge.Automation.PlayerShootingRange>();
            openPage = page.id;
            Subscribe();
            if (page.id == "character") content.schedule.Execute(() => { SetupCharacter(content); dirty = true; });
            else if (page.id == "skills") { SetupSkills(content); dirty = true; }
            else { SetupTalents(content); dirty = true; }
            refreshTimer = 1f;   // refresh at once
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != openPage) return;
            openPage = null;
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            ProgressionRuntime.StatsChanged += MarkDirty;
            ProgressionRuntime.PointsChanged += MarkDirty;
            ProgressionRuntime.Skills.XpChanged += MarkDirty;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            ProgressionRuntime.StatsChanged -= MarkDirty;
            ProgressionRuntime.PointsChanged -= MarkDirty;
            ProgressionRuntime.Skills.XpChanged -= MarkDirty;
        }

        private void MarkDirty() { dirty = true; }

        private void Update()
        {
            if (openPage == null) return;
            HandleKeys();
            refreshTimer += Time.unscaledDeltaTime;
            if (!dirty || refreshTimer < 0.12f) return;
            dirty = false; refreshTimer = 0f;
            switch (openPage)
            {
                case "character": RefreshCharacter(); break;
                case "skills": RefreshSkills(); break;
                case "talents": RefreshTalents(); break;
            }
        }

        // ------------------------------------------------------------------ shared helpers

        private static StatEngine Engine => ProgressionRuntime.Stats;
        private static ProgressionBalance Bal => ProgressionRuntime.Balance;
        private static string N(double v) => UiFormat.Number(v);
        private static CultureInfo Inv => CultureInfo.InvariantCulture;

        /// <summary>Category of the equipped weapon, or -1.</summary>
        private int EquippedCategory => equipment != null && equipment.HasWeapon && equipment.Definition != null ? (int)equipment.Definition.category : -1;

        private bool TryEquippedBase(out WeaponStats stats)
        {
            stats = default;
            if (equipment == null || !equipment.HasWeapon) return false;
            stats = equipment.BaseStats;
            return true;
        }

        private static string Pct(double fraction, int decimals = 2) => (fraction * 100d).ToString("0." + new string('#', decimals), Inv) + "%";

        /// <summary>Shows "current -> projected" with the existing better/worse colours, or just the current value when nothing is pending.</summary>
        private static string Change(string current, string projected, bool changed, bool higherIsBetter, double cur, double proj)
        {
            if (!changed || Math.Abs(proj - cur) < 1e-12) return current;
            bool better = higherIsBetter ? proj > cur : proj < cur;
            return current + "  \u2192  " + UiKit.Tint(projected, better ? DeltaKind.Better : DeltaKind.Worse);
        }

        private static Label RichLabel(string text, params string[] classes)
        {
            Label l = UiKit.MakeLabel(text, classes);
            l.enableRichText = true;
            return l;
        }

        private static string RarityLine(double[] probs)
        {
            string[] names = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
            var parts = new List<string>();
            for (int i = 0; i < probs.Length && i < names.Length; i++) parts.Add(names[i] + " " + (probs[i] * 100d).ToString(probs[i] < 0.001d ? "0.0000" : "0.###", Inv) + "%");
            return string.Join("   ", parts);
        }

        private static void ConfirmRespec(string what, double cost, Action apply)
        {
            string body = cost > 0d
                ? "This returns every " + what + " point so you can spend them again. It costs " + N(cost) + " money. Nothing else changes."
                : "This returns every " + what + " point so you can spend them again. It is free at your level. Nothing else changes.";
            UiOverlay.Confirm("Respec " + what + "s?", body, "Respec", true, apply);
        }
    }
}
