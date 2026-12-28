using System.Collections.Generic;
using InfinityForge.Automation;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>
    /// Routes each page's availability question to the system that owns the rule. Pages without a rule fall
    /// back to the data in the Navigation Config (Starts Locked / Coming Soon). Future systems register here.
    /// </summary>
    public sealed class CompositePageAvailability : IPageAvailability
    {
        private readonly IPageAvailability fallback;
        private readonly Dictionary<string, IPageAvailability> byPage = new Dictionary<string, IPageAvailability>();

        public CompositePageAvailability(IPageAvailability fallback = null)
            => this.fallback = fallback ?? new DataPageAvailability();

        public void Register(string pageId, IPageAvailability provider) => byPage[pageId] = provider;

        public PageAvailability Get(PageDefinition page)
            => byPage.TryGetValue(page.id, out IPageAvailability provider) ? provider.Get(page) : fallback.Get(page);
    }

    /// <summary>The Shooting Range page is locked until the character reaches the required level.</summary>
    public sealed class ShootingRangeAvailability : IPageAvailability
    {
        private readonly PlayerShootingRange range;

        public ShootingRangeAvailability(PlayerShootingRange range) => this.range = range;

        public PageAvailability Get(PageDefinition page)
        {
            if (range == null || range.Facility == null) return PageAvailability.Unlocked;

            return range.MeetsLevelRequirement
                ? PageAvailability.Unlocked
                : PageAvailability.Locked($"Requires character level {range.RequiredCharacterLevel} (you are level {range.CharacterLevel}).");
        }
    }

    /// <summary>
    /// Installs the page availability rules into the navigation. Put it on the Navigation object.
    /// Registers the Shooting Range page ("shooting_range").
    /// </summary>
    [RequireComponent(typeof(NavigationController))]
    public class PageAvailabilityHub : MonoBehaviour
    {
        [SerializeField] private string shootingRangePageId = "shooting_range";

        private void Start()
        {
            var composite = new CompositePageAvailability();

            var range = FindAnyObjectByType<PlayerShootingRange>();
            if (range != null) composite.Register(shootingRangePageId, new ShootingRangeAvailability(range));
            else Debug.LogWarning("PageAvailabilityHub: no PlayerShootingRange found, the Shooting Range page stays available.", this);

            GetComponent<NavigationController>().SetAvailabilityProvider(composite);
        }
    }
}
