using System;
using System.Collections.Generic;
using InfinityForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// Owns the navigation state and the keyboard shortcuts, and applies each page's combat behavior.
    /// Views (sidebar, page host) only display the state. Tab collapses the sidebar, Escape closes the page.
    /// Arena combat is paused through CombatPause, never through Time.timeScale.
    /// </summary>
    public class NavigationController : MonoBehaviour
    {
        [SerializeField] private NavigationConfig config;

        private IPageAvailability availability = new DataPageAvailability();
        private bool pauseApplied;
        private readonly List<Func<bool>> escapeHandlers = new List<Func<bool>>();

        public NavigationConfig Config => config;
        public NavigationState State { get; } = new NavigationState();

        /// <summary>Future systems (progression, research) call this to supply real unlock rules.</summary>
        public void SetAvailabilityProvider(IPageAvailability provider)
            => availability = provider ?? new DataPageAvailability();

        public PageAvailability GetAvailability(PageDefinition page) => availability.Get(page);

        /// <summary>
        /// A page registers a handler for its own inner layers (an open picker, a drawer). Escape asks the most recently
        /// registered handler first; a handler returns true when it closed something, which consumes the key press.
        /// When no handler consumes it, Escape closes the page. Pages unregister when they close.
        /// </summary>
        public void RegisterEscapeHandler(Func<bool> handler)
        {
            if (handler != null && !escapeHandlers.Contains(handler)) escapeHandlers.Add(handler);
        }

        public void UnregisterEscapeHandler(Func<bool> handler) => escapeHandlers.Remove(handler);

        private void HandleEscape()
        {
            for (int i = escapeHandlers.Count - 1; i >= 0; i--)
                if (escapeHandlers[i]()) return;
            State.Close();
        }

        public bool TryOpen(PageDefinition page) => State.TryOpen(page, GetAvailability(page));

        private void Awake()
        {
            if (config == null) Debug.LogError("NavigationController: no NavigationConfig assigned.", this);
            State.Changed += ApplyCombatBehavior;
            DefineKeyBindings();
        }

        /// <summary>Phase 11: registers every page shortcut and the fixed sidebar keys so the Controls tab can list, rebind and conflict-check them.</summary>
        private void DefineKeyBindings()
        {
            if (config == null) return;
            foreach (PageDefinition page in config.EffectivePages)
                if (page.shortcut != Key.None) InfinityForge.Core.KeyBindings.Define("page_" + page.id, "Open " + page.displayName, "Pages", page.shortcut);
        }

        private void OnDestroy() => State.Changed -= ApplyCombatBehavior;

        private void OnDisable() => SetPaused(false); // never leave combat paused behind

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || config == null) return;
            if (InfinityForge.Core.KeyBindings.Capturing) return;      // Phase 11: the Controls tab is waiting for a key; no shortcut may fire

            if (keyboard.escapeKey.wasPressedThisFrame) HandleEscape();
            if (UiTextFocus.Active) return; // typing in a search box: letters and Tab are text, not shortcuts

            if (keyboard.tabKey.wasPressedThisFrame) State.ToggleSidebar();

            // Keyboard navigation of the sidebar (V3): while a page is open, Page Down / Page Up move to the next / previous
            // available page. (Arrow keys stay free: they move the player in combat.)
            if (State.IsPageOpen)
            {
                if (keyboard.pageDownKey.wasPressedThisFrame) CyclePage(1);
                if (keyboard.pageUpKey.wasPressedThisFrame) CyclePage(-1);
            }

            foreach (PageDefinition page in config.EffectivePages)
            {
                Key primary = InfinityForge.Core.KeyBindings.Get("page_" + page.id, page.shortcut);      // Phase 11: rebindable primary shortcut
                bool pressed = (primary != Key.None && keyboard[primary].wasPressedThisFrame)
                               || (page.alternateShortcut != Key.None && keyboard[page.alternateShortcut].wasPressedThisFrame);
                if (pressed) TryOpen(page);
            }
        }

        /// <summary>Opens the next (or previous) page that can be opened, in sidebar order. Skips Coming Soon and locked pages.</summary>
        public void CyclePage(int direction)
        {
            IReadOnlyList<PageDefinition> list = config.EffectivePages;
            int start = -1;
            for (int i = 0; i < list.Count; i++)
                if (State.CurrentPage != null && list[i].id == State.CurrentPage.id) { start = i; break; }
            if (start < 0) return;

            for (int step = 1; step < list.Count; step++)
            {
                PageDefinition candidate = list[((start + direction * step) % list.Count + list.Count) % list.Count];
                if (candidate.showsArena || GetAvailability(candidate).State != PageState.Available) continue;
                TryOpen(candidate);
                return;
            }
        }

        private void ApplyCombatBehavior() => SetPaused(State.CurrentPageStopsCombat);

        private void SetPaused(bool paused)
        {
            if (paused == pauseApplied) return;
            pauseApplied = paused;
            if (paused) CombatPause.Push();
            else CombatPause.Pop();
        }
    }
}
