using System;
using InfinityForge.Audio;
using InfinityForge.Progression;
using InfinityForge.UI;
using InfinityForge.World;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>
    /// Drives the unified production engine online: every real second (unscaled, so it keeps running with a page open, while paused and in any arena) it advances mining, machines and
    /// research. It also connects industry events to the existing notification and audio services and keeps blueprints in step with boss clears.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class IndustryTicker : MonoBehaviour
    {
        private double accum;
        private ProductionContext ctx;
        private int statsVersion = -1;
        private bool subscribed;

        public static IndustryTicker Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            if (FindAnyObjectByType<IndustryTicker>() != null) return;
            new GameObject("IndustryTicker").AddComponent<IndustryTicker>();
        }

        private void OnEnable()
        {
            Instance = this;
            FacilityService.SettleNow = SettleFraction;
            if (subscribed) return; subscribed = true;
            IndustryRuntime.Toast += OnToast; IndustryRuntime.Milestone += OnMilestone;
            WorldRuntime.BossDefeated += OnBossDefeated; WorldRuntime.ArenaUnlocked += OnArenaUnlocked;
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (FacilityService.SettleNow == (Action)SettleFraction) FacilityService.SettleNow = null;
            if (!subscribed) return; subscribed = false;
            IndustryRuntime.Toast -= OnToast; IndustryRuntime.Milestone -= OnMilestone;
            WorldRuntime.BossDefeated -= OnBossDefeated; WorldRuntime.ArenaUnlocked -= OnArenaUnlocked;
        }

        private void Start() { IndustryRuntime.RefreshBlueprints(false); }

        private void OnBossDefeated(BossData b, bool first) { IndustryRuntime.RefreshBlueprints(true); }
        private void OnArenaUnlocked(ArenaData a) { IndustryRuntime.RaiseChanged(); }

        private void OnToast(string text) { UiOverlay.Notify("industry:" + text, text, null, NotificationKind.Info, NotificationPriority.Normal, "inventory"); }

        private void OnMilestone(string kind, string text)
        {
            AudioService a = AudioService.Instance; if (a == null) return;
            switch (kind)
            {
                case "craft": a.Play(SoundId.Craft); break;
                case "enhance": a.Play(SoundId.Enhance); break;
                case "research": a.Play(SoundId.ResearchDone); break;
                case "salvage": a.Play(SoundId.Salvage); break;
                case "blueprint": case "facility": case "automation": a.Play(SoundId.WorldUnlock); break;
                case "facility_upgrade": a.Play(SoundId.FacilityUpgrade); break;
            }
        }

        private void Update()
        {
            double dt = Math.Min(0.5d, Time.unscaledDeltaTime);       // a long frame (alt-tab, breakpoint) is not replayed as a burst: the clock below keeps real time for saving
            accum += dt;
            int guard = 0;
            while (accum >= ProductionEngine.OnlineChunk && guard++ < 4) { accum -= ProductionEngine.OnlineChunk; Step(ProductionEngine.OnlineChunk); }
            IndustryRuntime.LastSettledUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private void SettleFraction()
        {
            if (accum <= 0.001d) return;
            double d = accum; accum = 0d; Step(d);
        }

        private void Step(double seconds)
        {
            bool any = IndustryRuntime.Mining.unlocked || IndustryRuntime.Manufacturing.unlocked || IndustryRuntime.Research.unlocked;
            if (!any) return;
            if (ctx == null || statsVersion != ProgressionRuntime.Stats.Version) { ctx = ProductionContext.Capture(); statsVersion = ProgressionRuntime.Stats.Version; }
            else ctx = ProductionContext.Capture();         // upgrade ranks can change without a stats event; capture is cheap (a few dictionary reads)
            var rep = new ProductionReport();
            ProductionEngine.Advance(seconds, ctx, rep);
            ProductionEngine.Finish(rep, true);
            IndustryRates.Update(rep, seconds);
        }
    }
}
