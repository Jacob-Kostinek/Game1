using System;
using InfinityForge.Inventory;
using InfinityForge.Presentation;
using InfinityForge.Progression;
using InfinityForge.Saving;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Runtime-created host (no scene setup) for the interface layers that sit above every page: notifications (toasts) and the
    /// confirmation dialog. It owns its own UIDocument that borrows the PanelSettings and theme of the existing UI, and listens
    /// to one-way gameplay events (level up, loot, full inventory, saves) without ever changing gameplay. Pages post their own
    /// messages (purchases, insufficient funds, errors) through <see cref="Notify"/>. If the scene has no UI at all it stays silent.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class UiOverlay : MonoBehaviour
    {
        public static UiOverlay Instance { get; private set; }

        private readonly NotificationQueue queue = new NotificationQueue(4);
        private UIDocument document;
        private VisualElement stack, scrim, dialog;
        private Label dialogTitle, dialogBody;
        private Button confirmButton, cancelButton;
        private Action onConfirm;
        private int renderedVersion = -1;
        private int attempts;
        private float nextAttempt;
        private float nextDiscover;
        private PlayerCharacterLevel levelSource;
        private CharacterLevel subscribedLevel;
        private GameSaveController saves;
        private long lastSaveSeen = -1;
        private NavigationController navigation;

        public NotificationQueue Queue => queue;
        public bool DialogOpen => scrim != null && scrim.style.display == DisplayStyle.Flex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("UiOverlay");
            DontDestroyOnLoad(go);
            go.AddComponent<UiOverlay>();
        }

        private void Awake() => Instance = this;

        private void OnEnable()
        {
            PresentationEvents.LootCollected += OnLoot;
            PresentationEvents.InventoryFull += OnInventoryFull;
        }

        private void OnDisable()
        {
            PresentationEvents.LootCollected -= OnLoot;
            PresentationEvents.InventoryFull -= OnInventoryFull;
            if (subscribedLevel != null) subscribedLevel.LevelUp -= OnLevelUp;
            subscribedLevel = null;
            if (saves != null) saves.StateChanged -= OnSaveState;
            saves = null;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Shows a notification (presentation only). Safe to call at any time; does nothing if there is no UI.</summary>
        public static void Notify(string key, string title, string body = null, NotificationKind kind = NotificationKind.Info,
            NotificationPriority priority = NotificationPriority.Normal, string icon = "info", double amount = 0d,
            Func<int, double, string> formatter = null, string titleColorHex = null)
        {
            if (Instance == null) return;
            Instance.queue.Post(Time.unscaledTime, key, title, body, kind, priority, icon, amount, formatter, titleColorHex);
        }

        public static void Error(string text) => Notify("error:" + text, "Error", text, NotificationKind.Bad, NotificationPriority.High, "warning");

        /// <summary>The standard "you cannot afford that" message.</summary>
        public static void InsufficientFunds() => Notify("funds", "Not enough money", null, NotificationKind.Bad, NotificationPriority.Normal, "coin");

        /// <summary>Opens the modal confirmation dialog. Escape or Cancel closes it without doing anything.</summary>
        public static void Confirm(string title, string body, string confirmText, bool destructive, Action onConfirm, string cancelText = "Cancel")
        {
            if (Instance == null || !Instance.EnsureDocument())
            {
                Debug.LogWarning("UiOverlay: cannot show the confirmation dialog (no UI document); the action was NOT performed.");
                return;
            }
            Instance.ShowDialog(title, body, confirmText, destructive, onConfirm, cancelText);
        }

        public static void CloseDialog() => Instance?.HideDialog();

        // ------------------------------------------------------------------ frame

        private void Update()
        {
            if (!EnsureDocument()) return;

            if (Time.unscaledTime >= nextDiscover)
            {
                nextDiscover = Time.unscaledTime + 1f;
                Discover();
            }

            queue.Tick(Time.unscaledTime);
            if (queue.Version != renderedVersion) Render();
        }

        private bool EnsureDocument()
        {
            if (document != null) return true;
            if (attempts >= 120 || Time.unscaledTime < nextAttempt) return false;
            attempts++;
            nextAttempt = Time.unscaledTime + 0.5f; // the scene's UI may take a moment to appear; keep looking for about a minute

            UIDocument themed = null;
            foreach (UIDocument d in FindObjectsByType<UIDocument>())
            {
                if (d == document || d.panelSettings == null || d.rootVisualElement == null) continue;
                if (d.rootVisualElement.ClassListContains(UiToolkitSetup.ThemeClass)) { themed = d; break; }
            }
            if (themed == null) return false;

            var go = new GameObject("UiOverlayDocument");
            go.transform.SetParent(transform, false);
            document = go.AddComponent<UIDocument>();
            document.panelSettings = themed.panelSettings;
            document.sortingOrder = 45;

            VisualElement root = document.rootVisualElement;
            root.AddToClassList(UiToolkitSetup.ThemeClass);
            UiLayout.Register(root);
            for (int i = 0; i < themed.rootVisualElement.styleSheets.count; i++) root.styleSheets.Add(themed.rootVisualElement.styleSheets[i]);
            root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.top = 0; root.style.right = 0; root.style.bottom = 0;

            stack = new VisualElement { pickingMode = PickingMode.Ignore };
            stack.AddToClassList("toast-stack");
            root.Add(stack);

            BuildDialog(root);
            go.AddComponent<UiToolkitPointerGate>(); // clicks on the dialog never fire the weapon
            return true;
        }

        private void Discover()
        {
            if (navigation == null) navigation = FindAnyObjectByType<NavigationController>();

            if (levelSource == null) levelSource = FindAnyObjectByType<PlayerCharacterLevel>();
            if (levelSource != null && levelSource.Level != null && subscribedLevel != levelSource.Level)
            {
                if (subscribedLevel != null) subscribedLevel.LevelUp -= OnLevelUp;
                subscribedLevel = levelSource.Level;
                subscribedLevel.LevelUp += OnLevelUp;
            }

            if (saves == null)
            {
                saves = FindAnyObjectByType<GameSaveController>();
                if (saves != null)
                {
                    lastSaveSeen = saves.LastSaveUnixSeconds;
                    saves.StateChanged += OnSaveState;
                }
            }
        }

        // ------------------------------------------------------------------ gameplay events -> notifications

        private void OnLevelUp(int level)
            => queue.Post(Time.unscaledTime, "levelup", $"Level {level}", "Level up! Your character grew stronger.", NotificationKind.Major, NotificationPriority.High, "level");

        private void OnLoot(LootEvent e)
        {
            string name = string.IsNullOrEmpty(e.label) ? e.rarity + " weapon" : e.label;
            bool notable = e.rarity >= Rarity.Rare;
            string hex = "#" + ColorUtility.ToHtmlStringRGB(UiColors.Readable(e.color));
            queue.Post(Time.unscaledTime, notable ? "loot:" + name : "loot", notable ? name : "Items picked up", notable ? "Rare loot collected" : null,
                notable ? NotificationKind.Major : NotificationKind.Info,
                e.rarity >= Rarity.Epic ? NotificationPriority.High : (notable ? NotificationPriority.Normal : NotificationPriority.Low),
                "weapon", 1d, notable ? null : (Func<int, double, string>)((count, amount) => count + (count == 1 ? " weapon" : " weapons")),
                notable ? hex : null);
        }

        private void OnInventoryFull(LootEvent e)
            => queue.Post(Time.unscaledTime, "inv-full", "Inventory full", "Sell or lock-manage items to make room for loot.", NotificationKind.Bad, NotificationPriority.High, "inventory");

        private void OnSaveState()
        {
            if (saves == null) return;
            long now = saves.LastSaveUnixSeconds;
            if (now > 0L && now != lastSaveSeen)
                queue.Post(Time.unscaledTime, "saved", "Game saved", null, NotificationKind.Good, NotificationPriority.Low, "save");
            lastSaveSeen = now;
        }

        // ------------------------------------------------------------------ rendering

        private void Render()
        {
            renderedVersion = queue.Version;
            stack.Clear();
            for (int i = queue.Active.Count - 1; i >= 0; i--) stack.Add(BuildToast(queue.Active[i]));
        }

        private static VisualElement BuildToast(Notification n)
        {
            var toast = new VisualElement { pickingMode = PickingMode.Ignore };
            toast.AddToClassList("toast");
            switch (n.Kind)
            {
                case NotificationKind.Good: toast.AddToClassList("toast--good"); break;
                case NotificationKind.Bad: toast.AddToClassList("toast--bad"); break;
                case NotificationKind.Money: toast.AddToClassList("toast--money"); break;
                case NotificationKind.Major: toast.AddToClassList("toast--major"); toast.AddToClassList("toast--info"); break;
                default: toast.AddToClassList("toast--info"); break;
            }

            toast.Add(UiIcons.Create(n.Icon ?? "info", n.Kind == NotificationKind.Major ? 32f : 24f));
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("toast__text");
            var title = new Label(n.DisplayTitle) { pickingMode = PickingMode.Ignore, enableRichText = false };
            title.AddToClassList("toast__title");
            if (!string.IsNullOrEmpty(n.TitleColorHex) && ColorUtility.TryParseHtmlString(n.TitleColorHex, out Color c)) title.style.color = c;
            text.Add(title);
            if (!string.IsNullOrEmpty(n.Body))
            {
                var body = new Label(n.Body) { pickingMode = PickingMode.Ignore };
                body.AddToClassList("toast__body");
                text.Add(body);
            }
            toast.Add(text);
            return toast;
        }

        private void BuildDialog(VisualElement root)
        {
            scrim = new VisualElement();
            scrim.AddToClassList("dialog-scrim");
            scrim.RegisterCallback<ClickEvent>(e => { if (e.target == scrim) HideDialog(); });

            dialog = new VisualElement();
            dialog.AddToClassList("dialog");
            dialogTitle = new Label();
            dialogTitle.AddToClassList("dialog__title");
            dialogBody = new Label();
            dialogBody.AddToClassList("dialog__body");
            var buttons = new VisualElement();
            buttons.AddToClassList("dialog__buttons");
            cancelButton = UiKit.MakeButton("Cancel", HideDialog);
            confirmButton = UiKit.MakeButton("Confirm", OnConfirmClicked, ButtonKind.Primary);
            buttons.Add(cancelButton);
            buttons.Add(confirmButton);
            dialog.Add(dialogTitle);
            dialog.Add(dialogBody);
            dialog.Add(buttons);
            scrim.Add(dialog);
            root.Add(scrim);
        }

        private void ShowDialog(string title, string body, string confirmText, bool destructive, Action confirmed, string cancelText)
        {
            onConfirm = confirmed;
            dialogTitle.text = title;
            dialogBody.text = body;
            confirmButton.text = confirmText;
            cancelButton.text = cancelText;
            confirmButton.EnableInClassList("button--danger", destructive);
            confirmButton.EnableInClassList("button--primary", !destructive);
            dialog.EnableInClassList("dialog--danger", destructive);
            scrim.style.display = DisplayStyle.Flex;
            if (navigation == null) navigation = FindAnyObjectByType<NavigationController>();
            navigation?.RegisterEscapeHandler(CloseOnEscape);
        }

        private bool CloseOnEscape()
        {
            if (!DialogOpen) return false;
            HideDialog();
            return true;
        }

        private void HideDialog()
        {
            if (scrim != null) scrim.style.display = DisplayStyle.None;
            onConfirm = null;
            navigation?.UnregisterEscapeHandler(CloseOnEscape);
        }

        private void OnConfirmClicked()
        {
            Action action = onConfirm;
            HideDialog();
            action?.Invoke();
        }
    }
}
