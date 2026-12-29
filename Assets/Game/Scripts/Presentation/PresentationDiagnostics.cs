#if UNITY_EDITOR || DEBUG
using System.Text;
using InfinityForge.Combat;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// DEVELOPER TOOL (V2.6, compiled out of release builds). F12 toggles an overlay with effect, pool, damage-number and loot counters.
    /// Ctrl+F12 plays a showcase of every effect around the player (muzzle flashes of all three weapons, enemy/crit/obstacle/ground impacts,
    /// a death, damage numbers and one loot visual per rarity). Shift+F12 toggles a synthetic stress mode that fires hundreds of impacts and
    /// numbers per second to exercise the limits. Alt+F12 resets the counters. None of this touches gameplay objects.
    /// </summary>
    public sealed class PresentationDiagnostics : MonoBehaviour
    {
        private bool show;
        private bool stress;
        private float stressTimer;
        private GUIStyle style;
        private readonly StringBuilder sb = new StringBuilder(512);

        private void Start()
        {
            if (Application.isPlaying)
            {
                bool ok = PresentationSelfTest.Run(out string report);
                if (ok) Debug.Log(report); else Debug.LogError(report);
            }
        }

        private float nextPlayerCheck;
        private bool inArena;

        private void Update()
        {
            // only active where there is a player (the Arena): the style/camera labs use F12 for their own reports
            if (Time.unscaledTime >= nextPlayerCheck) { nextPlayerCheck = Time.unscaledTime + 1f; inArena = Player() != null; }
            if (!inArena) return;
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f12Key.wasPressedThisFrame)
            {
                bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
                bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                bool alt = k.leftAltKey.isPressed || k.rightAltKey.isPressed;
                if (ctrl) Showcase();
                else if (shift) { stress = !stress; Debug.Log("[Presentation] stress mode " + (stress ? "ON" : "OFF") + " (Shift+F12)"); }
                else if (alt) { if (EffectsService.Instance != null) EffectsService.Instance.ResetCounters(); }
                else show = !show;
            }
            if (stress) Stress();
        }

        private static Transform Player()
        {
            InfinityForge.Player.PlayerController pc = FindAnyObjectByType<InfinityForge.Player.PlayerController>();
            return pc != null ? pc.transform : null;
        }

        private void Stress()
        {
            Transform pl = Player();
            if (pl == null || EffectsService.Instance == null) return;
            stressTimer += Time.deltaTime;
            while (stressTimer > 1f / 300f)
            {
                stressTimer -= 1f / 300f;
                Vector3 pos = pl.position + new Vector3(Random.Range(-14f, 14f), 0.5f, Random.Range(-9f, 9f));
                PresentationEvents.RaiseImpact(new ImpactEvent { point = pos, normal = Vector3.up, surface = (HitSurface)Random.Range(0, 3), category = (WeaponCategory)Random.Range(0, 3) });
                if (Random.value < 0.5f && PresentationRoot.Instance != null)
                    PresentationRoot.Instance.Numbers.ShowDemo(Random.Range(5, 5000), false, false, pos);
            }
        }

        private void Showcase()
        {
            Transform pl = Player();
            if (pl == null || EffectsService.Instance == null || PresentationRoot.Instance == null) { Debug.LogWarning("[Presentation] showcase needs the Arena (player + services)."); return; }
            Vector3 c = pl.position + new Vector3(0f, 0f, 5f);
            EffectsService fx = EffectsService.Instance;

            for (int i = 0; i < 3; i++)
            {
                Vector3 m = c + new Vector3(-6f + i * 1.5f, 1f, -2f);
                var cat = (WeaponCategory)i;
                PresentationEvents.RaiseShot(new ShotEvent { muzzle = m, direction = Vector3.forward, category = cat });
            }
            Vector3 row = c + new Vector3(-1f, 0.6f, 0f);
            PresentationEvents.RaiseImpact(new ImpactEvent { point = row, normal = Vector3.back, surface = HitSurface.Enemy, category = WeaponCategory.Pistol });
            PresentationEvents.RaiseImpact(new ImpactEvent { point = row + Vector3.right * 1.5f, normal = Vector3.back, surface = HitSurface.Enemy, critical = true, category = WeaponCategory.Pistol });
            PresentationEvents.RaiseImpact(new ImpactEvent { point = row + Vector3.right * 3f, normal = Vector3.back, surface = HitSurface.Obstacle, category = WeaponCategory.AssaultRifle });
            PresentationEvents.RaiseImpact(new ImpactEvent { point = row + Vector3.right * 4.5f - Vector3.up * 0.5f, normal = Vector3.up, surface = HitSurface.Ground, category = WeaponCategory.Smg });
            fx.PlayDeath(row + Vector3.right * 6f, PresentationRoot.Instance.Library.enemyDeath, VisualPreferencesStore.Current);

            DamageNumbers n = PresentationRoot.Instance.Numbers;
            n.ShowDemo(12, false, false, row + Vector3.up);
            n.ShowDemo(48250, true, false, row + Vector3.right * 1.5f + Vector3.up);
            n.ShowDemo(7, false, true, row + Vector3.right * 3f + Vector3.up);
            n.ShowDemo(3.4e9, false, false, row + Vector3.right * 4.5f + Vector3.up);

            for (int r = 0; r < 7; r++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(go.GetComponent<Collider>());
                go.name = "PresentationShowcase_" + (Rarity)r;
                go.transform.position = pl.position + new Vector3(-6f + r * 2f, 0.4f, 9f);
                go.transform.localScale = Vector3.one * 0.45f;
                Color col = ShowcaseColor((Rarity)r);
                LootVisual.Attach(go, (Rarity)r, col);
                PresentationEvents.RaiseLootDropped(new LootEvent { position = go.transform.position, rarity = (Rarity)r, color = col });
                Destroy(go, 30f);
            }
            Debug.Log("[Presentation] showcase played (Ctrl+F12). Loot visuals stay 30 seconds.");
        }

        private static Color ShowcaseColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return new Color(0.8f, 0.8f, 0.8f);
                case Rarity.Uncommon: return new Color(0.3f, 0.85f, 0.35f);
                case Rarity.Rare: return new Color(0.25f, 0.55f, 1f);
                case Rarity.Epic: return new Color(0.7f, 0.35f, 0.95f);
                case Rarity.Legendary: return new Color(1f, 0.65f, 0.15f);
                case Rarity.Mythic: return new Color(1f, 0.25f, 0.3f);
                default: return new Color(1f, 0.95f, 0.6f);
            }
        }

        private void OnGUI()
        {
            if (!show || !inArena) return;
            EffectsService fx = EffectsService.Instance;
            PresentationRoot root = PresentationRoot.Instance;
            if (fx == null || root == null) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, richText = false };

            EffectsStats s = fx.GetStats();
            sb.Length = 0;
            sb.AppendLine("PRESENTATION (F12 hide, Ctrl+F12 showcase, Shift+F12 stress " + (stress ? "ON" : "off") + ", Alt+F12 reset counters)");
            sb.AppendLine("Active  flash " + s.activeFlashes + "  impacts " + s.activeImpacts + "  deaths " + s.activeDeaths + "  embers " + s.activeEmbers);
            sb.AppendLine("Trails  active " + s.activeTrails + "  pooled " + s.pooledTrails + "  capacity " + s.trailCapacity);
            sb.AppendLine("Particles  flash " + s.particlesFlash + "  spark " + s.particlesSpark + "  puff " + s.particlesPuff + "  ember " + s.particlesEmber);
            sb.AppendLine("Effects  played " + s.played + "  recycled " + s.recycled + "  skipped " + s.skipped + "  culled(distance) " + s.culledDistance + "  culled(off-screen) " + s.culledOffscreen);
            sb.AppendLine("Damage numbers  active " + root.Numbers.ActiveCount + "/" + root.Numbers.Capacity + "  shown " + root.Numbers.Spawned + "  merged hits " + root.Numbers.AggregatedEvents + "  skipped " + root.Numbers.SkippedOverflow + "  recycled " + root.Numbers.Recycled);
            sb.AppendLine("Loot visuals  active " + root.Loot.ActiveCount + "/" + root.Loot.Capacity + "  pooled " + root.Loot.PooledCount + "  recycled " + root.Loot.Recycled + "  skipped " + root.Loot.Skipped);
            sb.AppendLine("Screen shake trauma " + ScreenShake.Trauma.ToString("0.00") + "   prefs: " + VisualPreferencesStore.LastLoadStatus);
            GUI.Box(new Rect(10, 10, 760, 150), sb.ToString(), style);
        }
    }
}
#endif
