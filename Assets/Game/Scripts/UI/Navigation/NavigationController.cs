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
        }

        private void OnDestroy() => State.Changed -= ApplyCombatBehavior;

        private void OnDisable() => SetPaused(false); // never leave combat paused behind

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || config == null) return;

            if (keyboard.tabKey.wasPressedThisFrame) State.ToggleSidebar();
            if (keyboard.escapeKey.wasPressedThisFrame) HandleEscape();

            foreach (PageDefinition page in config.pages)
            {
                bool pressed = (page.shortcut != Key.None && keyboard[page.shortcut].wasPressedThisFrame)
                               || (page.alternateShortcut != Key.None && keyboard[page.alternateShortcut].wasPressedThisFrame);
                if (pressed) TryOpen(page);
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
