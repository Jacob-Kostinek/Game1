using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.RangeView;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The "Range View" tab of the Shooting Range page (Task 6.8): the picture drawn by <see cref="RangeViewScene"/>,
    /// Previous / Next buttons for lane groups, zoom buttons / mouse wheel and a list of what each visible lane holds.
    /// Display only: it reads the facility, never changes it, and never touches money. The page view creates it
    /// once, calls Refresh() when the facility changed and Tick() every frame while the tab is shown.
    /// </summary>
    public sealed class RangeViewTab : IDisposable
    {
        private readonly PlayerShootingRange range;
        private readonly Func<WeaponInstance, Color> weaponColor;
        private readonly Func<WeaponInstance, string> weaponName;
        private readonly RangeViewScene scene;

        private readonly VisualElement body;
        private readonly VisualElement image;
        private readonly ScrollView info;
        private readonly Label pageLabel;
        private readonly Button previous, next;

        private int pageIndex;
        private bool shown;

        public RangeViewTab(VisualElement tabView, RangeViewSettings settings, PlayerShootingRange range,
            Func<WeaponInstance, Color> weaponColor, Func<WeaponInstance, string> weaponName)
        {
            this.range = range;
            this.weaponColor = weaponColor;
            this.weaponName = weaponName;
            scene = new RangeViewScene(settings);

            VisualElement bar = tabView.Q("view-bar");
            body = tabView.Q("view-body");
            image = tabView.Q("view-image");
            info = tabView.Q<ScrollView>("view-info");

            previous = MakeButton("< Previous", () => { pageIndex--; Refresh(); });
            next = MakeButton("Next >", () => { pageIndex++; Refresh(); });
            pageLabel = new Label(" ");
            pageLabel.AddToClassList("range-view__page");
            var spacer = new VisualElement();
            spacer.AddToClassList("range-view__spacer");

            bar.Add(previous);
            bar.Add(pageLabel);
            bar.Add(next);
            bar.Add(spacer);
            bar.Add(MakeButton("Zoom -", () => scene.ZoomSteps(-1)));
            bar.Add(MakeButton("Zoom +", () => scene.ZoomSteps(1)));
            bar.Add(MakeButton("Reset view", scene.ResetZoom));

            image.RegisterCallback<WheelEvent>(evt =>
            {
                scene.ZoomSteps(evt.delta.y < 0f ? 1 : -1);
                evt.StopPropagation();
            });
        }

        /// <summary>V4/V5: lets the picture show each robot's real weapon model (no catalogs = the old gun block).</summary>
        public void SetWeaponVisuals(WeaponVisualCatalog visuals, WeaponCatalog weapons) { scene.WeaponVisuals = visuals; scene.WeaponCatalog = weapons; }

        private Func<IReadOnlyList<WeaponInstance>> unassignedProvider;

        /// <summary>V6-V8: where the weapon rack gets the weapons that are neither equipped nor on a robot (read only).</summary>
        public void SetUnassignedProvider(Func<IReadOnlyList<WeaponInstance>> provider) { unassignedProvider = provider; }

        public void SetNarrow(bool narrow) => body.EnableInClassList("range-view__body--narrow", narrow);

        /// <summary>Starts or stops drawing. While not shown, no camera renders, nothing ticks and the picture is freed.</summary>
        public void SetShown(bool want)
        {
            if (want == shown) return;
            shown = want;
            InfinityForge.Audio.AudioContext.RangeViewOpen = want;      // V6-V8: the facility hum fades in while the picture is drawn
            if (want)
            {
                scene.Show();
                image.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(scene.Texture));
                Refresh();
            }
            else
            {
                scene.Hide();
                image.style.backgroundImage = new StyleBackground(StyleKeyword.None);
            }
        }

        /// <summary>Reads the facility again (call when it changed). Cheap: pooled lane objects are only reconfigured.</summary>
        public void Refresh()
        {
            if (!shown) return;
            ShootingRangeFacility facility = range.Facility;

            scene.UnassignedWeapons = unassignedProvider != null ? unassignedProvider() : null;
            LanePage page = scene.Refresh(facility, range.FindTarget, weaponColor, pageIndex);
            pageIndex = page.PageIndex;

            string text = page.Describe();
            if (page.PageCount > 1) text += $"   (group {page.PageIndex + 1} of {page.PageCount})";
            if (pageLabel.text != text) pageLabel.text = text;

            previous.style.display = page.PageCount > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            next.style.display = page.PageCount > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            previous.SetEnabled(page.HasPrevious);
            next.SetEnabled(page.HasNext);

            BuildInfo(facility, page);
        }

        public void Tick(float deltaTime)
        {
            if (shown) scene.Tick(deltaTime);
        }

        public void Dispose()
        {
            shown = false;
            InfinityForge.Audio.AudioContext.RangeViewOpen = false;
            scene.Dispose();
        }

        // ---------- Lane list ----------

        private void BuildInfo(ShootingRangeFacility facility, LanePage page)
        {
            Vector2 offset = info.scrollOffset;
            info.contentContainer.Clear();

            info.Add(Line("Gun colour = weapon rarity. Targets: Paper (cream), Wooden (brown), Steel (blue-grey). The bar above a target is its health.",
                "range-view__line", "range-view__line--muted"));

            for (int i = 0; i < page.LaneCount; i++)
            {
                int laneIndex = page.FirstIndex + i;
                RangeLane lane = facility.Lanes[laneIndex];
                RangeRobot robot = FindRobot(facility, lane.Id);

                var row = new VisualElement();
                row.AddToClassList("range-view__row");
                row.Add(Line($"Lane {laneIndex + 1}", "range-view__lane"));

                if (robot == null)
                {
                    row.Add(Line("Empty - no robot in this lane.", "range-view__line", "range-view__line--muted"));
                }
                else if (robot.Weapon == null)
                {
                    row.Add(Line("Robot idle - no weapon assigned.", "range-view__line", "stat--worse"));
                }
                else
                {
                    Label weapon = Line(weaponName(robot.Weapon), "range-view__line");
                    weapon.style.color = weaponColor(robot.Weapon);
                    row.Add(weapon);

                    TargetDefinition target = range.FindTarget(robot.TargetId);
                    row.Add(Line(target != null ? $"Target: {target.displayName}" : "No target selected.", "range-view__line", "range-view__line--muted"));

                    double income = target != null && facility.IsTargetUnlocked(target) ? RangeProjection.Income(robot.Weapon, facility, target) : 0d;
                    row.Add(income > 0d
                        ? Line($"Earning {UiFormat.Number(income)}/s", "range-view__line", "text--money")
                        : Line("Not earning (target locked or unusable).", "range-view__line", "stat--worse"));
                }

                info.Add(row);
            }

            if (page.LaneCount == 0) info.Add(Line("No lanes yet.", "range-view__line", "range-view__line--muted"));

            // Restore on the next layout pass so the list does not jump when it is rebuilt.
            info.schedule.Execute(() => info.scrollOffset = offset);
        }

        private static RangeRobot FindRobot(ShootingRangeFacility facility, string laneId)
        {
            foreach (RangeRobot robot in facility.Robots)
                if (robot != null && robot.LaneId == laneId) return robot;
            return null;
        }

        private static Label Line(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (string c in classes) label.AddToClassList(c);
            return label;
        }

        private static Button MakeButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text, focusable = false };
            button.AddToClassList("button");
            button.AddToClassList("button--small");
            return button;
        }
    }
}
