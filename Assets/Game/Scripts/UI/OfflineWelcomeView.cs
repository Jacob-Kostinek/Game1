using InfinityForge.Automation;
using InfinityForge.Saving;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The small "Welcome back" panel (UI Toolkit, shared theme). Presentation only: the offline earnings were already
    /// credited (and saved) at startup, and dismissing the panel never pays anything. Put it on the HUD object (it
    /// uses that object's UIDocument). It only reads the summary; sections are listed from the summary, so new
    /// facilities or systems just add entries. Simple placeholder styling until the visual milestone.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(UiToolkitPointerGate))] // clicking the panel must not also fire the weapon
    public class OfflineWelcomeView : MonoBehaviour
    {
        private UIDocument document;
        private GameSaveController saveController;
        private OfflineAwardSession shownSession;
        private VisualElement panel;
        private Label statusLabel;
        private bool statusCommitted;

        private void Awake() => document = GetComponent<UIDocument>();

        private void Update()
        {
            if (saveController == null) saveController = FindAnyObjectByType<GameSaveController>();
            if (saveController == null) return;

            OfflineAwardSession session = saveController.OfflineSession;
            if (session == null) return;

            if (shownSession != session)
            {
                // Each payout is announced at most once, and only for a real absence with money earned.
                shownSession = session;
                if (session.Award.ShowPanel && !session.Acknowledged) Show(session);
                return;
            }

            if (panel != null && statusLabel != null && statusCommitted != session.Committed) ShowStatus(session);
        }

        private void Show(OfflineAwardSession session)
        {
            VisualElement root = document.rootVisualElement;
            if (root == null) return;

            OfflineSummary summary = session.Summary;
            Hide();

            panel = new VisualElement { name = "offline-panel" };
            panel.AddToClassList("panel");
            panel.AddToClassList("offline-panel");

            var title = new Label("Welcome back!");
            title.AddToClassList("text");
            title.AddToClassList("offline-title");
            panel.Add(title);

            AddRow("Time away", UiFormat.Duration(summary.AwaySeconds), null);
            AddRow("Production time", summary.CapReached
                ? $"{UiFormat.Duration(summary.ProducedSeconds)} (offline limit reached)"
                : UiFormat.Duration(summary.ProducedSeconds), null);
            AddRow("Average production", $"+{UiFormat.Number(summary.AverageMoneyPerSecond)}/s", "text--money");

            // One line per source (more facilities and systems add entries to the summary later).
            foreach (OfflineSourceSummary source in summary.Sources)
                AddRow(source.Name, $"+{UiFormat.Number(source.MoneyEarned)}", "text--money");
            AddRow("Total earned", $"+{UiFormat.Number(summary.TotalMoneyEarned)}", "text--money");

            if (summary.CapReached)
            {
                var note = new Label($"Offline production stops after {UiFormat.Duration(summary.CapSeconds)} away.");
                note.AddToClassList("text");
                note.AddToClassList("text--muted");
                panel.Add(note);
            }

            statusLabel = new Label();
            statusLabel.AddToClassList("text");
            panel.Add(statusLabel);
            ShowStatus(session);

            var button = new Button(() => Dismiss(session)) { text = "Continue" };
            button.AddToClassList("button");
            button.AddToClassList("button--primary");
            panel.Add(button);

            root.Add(panel);
        }

        private void ShowStatus(OfflineAwardSession session)
        {
            statusCommitted = session.Committed;
            statusLabel.text = session.Committed ? "Progress saved." : "Could not save yet. The game keeps trying; your earnings are safe in memory.";
            statusLabel.EnableInClassList("text--muted", session.Committed);
            statusLabel.style.color = session.Committed ? StyleKeyword.Null : new StyleColor(new Color(1f, 0.35f, 0.35f));
        }

        private void AddRow(string label, string value, string valueClass)
        {
            var row = new VisualElement();
            row.AddToClassList("offline-row");

            var name = new Label(label);
            name.AddToClassList("text");
            name.AddToClassList("text--muted");
            var amount = new Label(value);
            amount.AddToClassList("text");
            if (valueClass != null) amount.AddToClassList(valueClass);

            row.Add(name);
            row.Add(amount);
            panel.Add(row);
        }

        private void Dismiss(OfflineAwardSession session)
        {
            session.Acknowledge(); // display only: no payout happens here
            Hide();
        }

        private void Hide()
        {
            if (panel != null && panel.parent != null) panel.RemoveFromHierarchy();
            panel = null;
            statusLabel = null;
        }
    }
}
