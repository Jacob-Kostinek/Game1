using System;
using System.Globalization;
using InfinityForge.Saving;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The Save management page (UI Toolkit). Presentation only: it shows the save status and forwards
    /// requests to GameSaveController. It reports exactly what the controller reports, so a failed save or
    /// reload is never shown as a success. Reloading and deleting both need a confirmation click, and a
    /// pending confirmation is cancelled when the page closes. Delete exists only in the Editor and
    /// development builds.
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    public class SavePageView : MonoBehaviour
    {
        private enum Pending { None, Reload, Delete }

        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "save";

        private PageHost host;
        private GameSaveController controller;

        private bool isOpen;
        private bool bound;
        private bool dirty;
        private float nextRefresh;
        private Pending pending;
        private string message;
        private bool messageIsError;

        private Label lastSaveValue, versionValue, autosaveValue, pathValue, statusLabel, confirmText;
        private VisualElement pathRow, confirmCard;
        private Button saveButton, reloadButton, deleteButton, confirmButton, cancelButton;

        private void Awake() => host = GetComponent<PageHost>();

        private void OnEnable()
        {
            host.PageOpened += OnPageOpened;
            host.PageClosed += OnPageClosed;
        }

        private void OnDisable()
        {
            host.PageOpened -= OnPageOpened;
            host.PageClosed -= OnPageClosed;
            Unsubscribe();
        }

        private void OnPageOpened(PageDefinition page, VisualElement content)
        {
            if (page.id != pageId) return;
            if (!bound && !Bind(content)) return;

            pending = Pending.None;
            message = null;
            controller.StateChanged += MarkDirty;
            isOpen = true;
            dirty = true;
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != pageId) return;

            isOpen = false;
            pending = Pending.None; // a pending reload or delete never survives closing the page
            UiOverlay.CloseDialog();
            Unsubscribe();
        }

        private void Unsubscribe()
        {
            if (controller != null) controller.StateChanged -= MarkDirty;
        }

        private void MarkDirty() => dirty = true;

        private void Update()
        {
            if (!isOpen) return;

            // Refresh when something changed, and once a second so "2 minutes ago" stays correct.
            if (dirty || Time.unscaledTime >= nextRefresh)
            {
                dirty = false;
                nextRefresh = Time.unscaledTime + 1f;
                Refresh();
            }
        }

        private bool Bind(VisualElement root)
        {
            controller = FindAnyObjectByType<GameSaveController>();
            if (controller == null)
            {
                Debug.LogWarning("SavePageView: no GameSaveController found.", this);
                return false;
            }

            lastSaveValue = ValueOf(root, "row-last-save");
            versionValue = ValueOf(root, "row-version");
            autosaveValue = ValueOf(root, "row-autosave");
            pathValue = ValueOf(root, "row-path");
            pathRow = root.Q("row-path");
            statusLabel = root.Q<Label>("status-label");
            confirmCard = root.Q("confirm-card");
            confirmText = root.Q<Label>("confirm-text");
            saveButton = root.Q<Button>("save-button");
            reloadButton = root.Q<Button>("reload-button");
            deleteButton = root.Q<Button>("delete-button");
            confirmButton = root.Q<Button>("confirm-button");
            cancelButton = root.Q<Button>("cancel-button");

            foreach (Button button in new[] { saveButton, reloadButton, deleteButton, confirmButton, cancelButton }) button.focusable = false;

            saveButton.clicked += OnSaveClicked;
            reloadButton.clicked += () => Ask(Pending.Reload);
            cancelButton.clicked += () => { pending = Pending.None; dirty = true; };
            confirmButton.clicked += OnConfirmClicked;

#if UNITY_EDITOR || DEBUG
            deleteButton.clicked += () => Ask(Pending.Delete);
#else
            // Delete Save does not exist for players.
            deleteButton.style.display = DisplayStyle.None;
            pathRow.style.display = DisplayStyle.None;
#endif

            bound = true;
            return true;
        }

        private static Label ValueOf(VisualElement root, string rowName)
            => root.Q(rowName).Q<Label>(className: "stat-line__value");

        // ---------- Actions ----------

        // V3: confirmations use the shared modal dialog (UiOverlay). The old inline card stays hidden. If the dialog cannot be
        // shown, nothing happens (a destructive action is never performed without its confirmation).
        private void Ask(Pending what)
        {
            message = null;
            long saved = controller.LastSaveUnixSeconds;
            if (what == Pending.Reload)
            {
                UiOverlay.Confirm("Reload last save?",
                    $"Reloading will DISCARD all progress you made since your last save ({(saved > 0L ? TimeAgo(saved) : "never saved")}). This cannot be undone.",
                    "Reload last save", true, () => { Show(controller.ReloadLastSave()); });
            }
#if UNITY_EDITOR || DEBUG
            else if (what == Pending.Delete)
            {
                UiOverlay.Confirm("Delete save? (developer)",
                    "DEVELOPER: this permanently deletes your save file and its backups, and switches saving off until the game restarts. This cannot be undone.",
                    "Delete my save", true, () => { Show(controller.DeleteSaveAndSuppress()); });
            }
#endif
            dirty = true;
        }

        private void OnSaveClicked()
        {
            Show(controller.SaveNow());
        }

        private void OnConfirmClicked()
        {
            Pending what = pending;
            pending = Pending.None;

            if (what == Pending.Reload)
            {
                Show(controller.ReloadLastSave());
            }
#if UNITY_EDITOR || DEBUG
            else if (what == Pending.Delete)
            {
                Show(controller.DeleteSaveAndSuppress());
            }
#endif
            dirty = true;
        }

        private void Show(SaveActionResult result)
        {
            message = result.Message;
            messageIsError = !result.Success;
            dirty = true;
            if (result.Success) UiOverlay.Notify("save-action", "Save Management", result.Message, NotificationKind.Good, NotificationPriority.Normal, "save");
            else UiOverlay.Error(result.Message);
        }

        // ---------- Drawing ----------

        private void Refresh()
        {
            long saved = controller.LastSaveUnixSeconds;

            lastSaveValue.text = saved > 0L
                ? $"{DateTimeOffset.FromUnixTimeSeconds(saved).ToLocalTime().ToString("g", CultureInfo.CurrentCulture)} ({TimeAgo(saved)})"
                : "No successful save yet";
            versionValue.text = controller.LastSaveVersion > 0 ? $"Version {controller.LastSaveVersion}" : "-";

            autosaveValue.text = controller.PausedByDevTools
                ? "Paused this session (developer tools in use, your save file is untouched)"
                : controller.SavingBlocked
                    ? "Off: saving is blocked, see the message below"
                    : $"Every {UiFormat.Number(controller.AutosaveIntervalSeconds)} seconds";

#if UNITY_EDITOR || DEBUG
            pathValue.text = controller.SaveFilePath ?? "-";
#endif

            // Status line: the result of the last action, or why saving is off.
            string status = message;
            bool error = messageIsError;
            if (string.IsNullOrEmpty(status) && controller.SavingBlocked)
            {
                status = controller.SavingBlockedReason;
                error = true;
            }
            statusLabel.text = string.IsNullOrEmpty(status) ? " " : status;
            statusLabel.EnableInClassList("status--error", error && !string.IsNullOrEmpty(status));
            statusLabel.EnableInClassList("status--ok", !error && !string.IsNullOrEmpty(status));

            bool asking = pending != Pending.None;
            confirmCard.style.display = asking ? DisplayStyle.Flex : DisplayStyle.None;
            if (asking)
            {
                confirmText.text = pending == Pending.Reload
                    ? $"Reloading will DISCARD all progress you made since your last save ({(saved > 0L ? TimeAgo(saved) : "never saved")}). This cannot be undone."
                    : "DEVELOPER: this permanently deletes your save file and its backups, and switches saving off until the game restarts. This cannot be undone.";
                confirmButton.text = pending == Pending.Reload ? "Yes, reload last save" : "Yes, delete my save";
            }

            // While a confirmation is showing, the other actions wait.
            saveButton.SetEnabled(!asking && !controller.SavingBlocked);
            reloadButton.SetEnabled(!asking && saved > 0L);
            deleteButton.SetEnabled(!asking);
        }

        private static string TimeAgo(long unixSeconds)
        {
            long seconds = Math.Max(0L, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - unixSeconds);
            if (seconds < 5L) return "just now";
            if (seconds < 60L) return $"{seconds} seconds ago";
            if (seconds < 3600L) return $"{seconds / 60L} min ago";
            if (seconds < 86400L) return $"{seconds / 3600L} h ago";
            return $"{seconds / 86400L} days ago";
        }
    }
}
