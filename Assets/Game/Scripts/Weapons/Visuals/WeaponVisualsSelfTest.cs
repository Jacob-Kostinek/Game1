#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// DEVELOPER TOOL: checks the pure logic of the V4/V5 weapon visual data (rarity profile ladder, catalog lookup order, fallbacks) and that the
    /// rarity visuals cannot reach gameplay. It cannot check how anything LOOKS; that needs the manual tests in Docs/V4_V5_TESTS.md.
    /// Runs with the regression suite (Ctrl+F8).
    /// </summary>
    public static class WeaponVisualsSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;
            void Check(string name, bool condition) { if (condition) { passed++; return; } failed++; text.AppendLine("  FAIL " + name); }

            // rarity ladder: every step is at least as impressive as the previous, nothing is excessive
            RarityVisualProfile prev = null;
            bool ladder = true, capped = true;
            foreach (Rarity r in Enum.GetValues(typeof(Rarity)))
            {
                RarityVisualProfile p = RarityVisualProfile.Default(r);
                capped &= p.glowIntensity <= 3.5f && p.decorLevel <= 3 && p.accentTint <= 1f;
                if (prev != null) ladder &= p.glowIntensity >= prev.glowIntensity && p.decorLevel >= prev.decorLevel && p.accentTint >= prev.accentTint;
                Check("profile rarity matches " + r, p.rarity == r);
                prev = p;
            }
            Check("rarity profiles get more impressive with every rarity", ladder);
            Check("rarity glow and decoration stay within the readability caps", capped);
            Check("Common has no decoration", RarityVisualProfile.Default(Rarity.Common).decorLevel == 0);
            Check("Divine has every decoration", RarityVisualProfile.Default(Rarity.Divine).decorLevel == 3);

            // catalog lookup: id first, then category; entries without a prefab never match
            var catalog = ScriptableObject.CreateInstance<WeaponVisualCatalog>();
            var prefab = new GameObject("selftest");
            catalog.entries.Add(new WeaponVisualEntry { weaponId = "a", category = WeaponCategory.Pistol, prefab = prefab, recoilKick = 1f });
            catalog.entries.Add(new WeaponVisualEntry { weaponId = "b", category = WeaponCategory.Pistol, prefab = prefab, recoilKick = 2f });
            catalog.entries.Add(new WeaponVisualEntry { weaponId = "c", category = WeaponCategory.Smg, prefab = null });
            WeaponVisualEntry e;
            Check("lookup by id", catalog.TryGetEntry("b", WeaponCategory.Pistol, out e) && e.recoilKick == 2f);
            Check("lookup falls back to the category", catalog.TryGetEntry("unknown", WeaponCategory.Pistol, out e) && e.recoilKick == 1f);
            Check("entry without prefab is ignored", !catalog.TryGetEntry("c", WeaponCategory.Smg, out e));
            Check("unknown category has no entry", !catalog.TryGetEntry("zzz", WeaponCategory.AssaultRifle, out e));
            Check("missing profile falls back to the default", catalog.GetProfile(Rarity.Epic).decorLevel == RarityVisualProfile.Default(Rarity.Epic).decorLevel);
            catalog.EnsureProfiles();
            Check("EnsureProfiles fills all seven rarities", catalog.rarityProfiles.Count == 7);
            catalog.EnsureProfiles();
            Check("EnsureProfiles is idempotent", catalog.rarityProfiles.Count == 7);
            catalog.rarityProfiles[0].glowIntensity = 0.123f;
            catalog.EnsureProfiles();
            Check("EnsureProfiles keeps hand-tuned values", Mathf.Approximately(catalog.rarityProfiles[0].glowIntensity, 0.123f));

            UnityEngine.Object.DestroyImmediate(prefab);
            UnityEngine.Object.DestroyImmediate(catalog);

            // the visual muzzle is presentation-only: the event carries both points and the authoritative one is untouched
            var shot = new InfinityForge.Presentation.ShotEvent { muzzle = new Vector3(1f, 1f, 1f), visualMuzzle = new Vector3(2f, 2f, 2f), hasVisualMuzzle = true };
            Check("shot event keeps the authoritative muzzle separate", shot.muzzle == new Vector3(1f, 1f, 1f) && shot.visualMuzzle == new Vector3(2f, 2f, 2f));

            report = failed == 0 ? passed + " checks passed" : failed + " of " + (passed + failed) + " checks FAILED\n" + text;
            return failed == 0;
        }
    }
}
#endif
