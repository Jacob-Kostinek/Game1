#if UNITY_EDITOR || DEBUG
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Saving;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// DEVELOPER TOOL (Editor and development builds only). Ctrl+F1 opens a small panel for testing the V3 interface:
    /// sample and burst notifications, the confirmation dialog, filling the inventory (full-inventory layouts), and huge money
    /// amounts (large-number layouts). Anything that changes inventory or money first switches SAVING OFF for the rest of the
    /// session (same rule as the benchmark), so test data can never reach the real save.
    /// </summary>
    public sealed class DevUiTools : MonoBehaviour
    {
        private bool open;
        private Rect window = new Rect(20f, 20f, 330f, 420f);
        private string status = string.Empty;
        private bool saveBlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindAnyObjectByType<DevUiTools>() != null) return;
            DontDestroyOnLoad(new GameObject("DevUiTools", typeof(DevUiTools)));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed))
                open = !open;
        }

        private void OnGUI()
        {
            if (!open) return;
            window = GUILayout.Window(0x5549, window, Draw, "V3 UI test tools (Ctrl+F1)");
        }

        private void Draw(int id)
        {
            GUILayout.Label("Saving is switched off the first time you change inventory or money here.");

            if (GUILayout.Button("Sample notifications (all kinds)"))
            {
                UiOverlay.Notify("t1", "Level 12", "Level up! Your character grew stronger.", NotificationKind.Major, NotificationPriority.High, "level");
                UiOverlay.Notify("t2", "Legendary Assault Rifle", "Rare loot collected", NotificationKind.Major, NotificationPriority.High, "weapon", 1d, null, "#FFB020");
                UiOverlay.Notify("t3", "Weapon sold", "+12,400 money", NotificationKind.Money, NotificationPriority.Normal, "coin");
                UiOverlay.InsufficientFunds();
                UiOverlay.Notify("t5", "Inventory full", "Sell items to make room for loot.", NotificationKind.Bad, NotificationPriority.High, "inventory");
            }
            if (GUILayout.Button("Burst: 60 loot pickups in one second"))
                for (int i = 0; i < 60; i++)
                    UiOverlay.Notify("loot", "Items picked up", null, NotificationKind.Info, NotificationPriority.Low, "weapon", 1d, (c, a) => c + " weapons");
            if (GUILayout.Button("Burst: 20 different notifications"))
                for (int i = 0; i < 20; i++)
                    UiOverlay.Notify("spam" + i, "Notification " + i, "Only the most important stay visible.", NotificationKind.Info, (NotificationPriority)(i % 4), "info");
            if (GUILayout.Button("Open confirmation dialog"))
                UiOverlay.Confirm("Test confirmation", "This dialog does nothing. Escape or Cancel closes it.", "Confirm", true, () => status = "Confirmed");

            GUILayout.Space(6f);
            PlayerInventory inventory = FindAnyObjectByType<PlayerInventory>();
            if (inventory != null && GUILayout.Button("Fill inventory to capacity with random weapons"))
                if (Guard()) Fill(inventory, int.MaxValue);
            if (inventory != null && GUILayout.Button("Add 25 random weapons"))
                if (Guard()) Fill(inventory, 25);

            PlayerWallet wallet = inventory != null ? inventory.GetComponent<PlayerWallet>() : null;
            if (wallet != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("+1e6") && Guard()) wallet.Wallet.Add(1e6);
                if (GUILayout.Button("+1e12") && Guard()) wallet.Wallet.Add(1e12);
                if (GUILayout.Button("+1e18") && Guard()) wallet.Wallet.Add(1e18);
                GUILayout.EndHorizontal();
            }

            GUILayout.Label(status);
            GUI.DragWindow();
        }

        private bool Guard()
        {
            if (saveBlocked) return true;
            GameSaveController saves = FindAnyObjectByType<GameSaveController>();
            if (saves != null) saves.BlockSavingForThisSession("UI test tools changed inventory or money.");
            saveBlocked = true;
            status = "Saving is now OFF for this session.";
            return true;
        }

        private void Fill(PlayerInventory inventory, int count)
        {
            WeaponCatalog catalog = inventory.Catalog;
            if (catalog == null || catalog.generationConfig == null || catalog.definitions.Count == 0) { status = "No weapon catalog."; return; }

            var generator = new WeaponGenerator(catalog.generationConfig, new SystemRandomSource());
            int added = 0;
            while (added < count && !inventory.Inventory.IsFull)
            {
                WeaponDefinition definition = catalog.definitions[Random.Range(0, catalog.definitions.Count)];
                if (definition == null) continue;
                if (!inventory.Inventory.TryAdd(generator.GenerateRandom(definition, Random.Range(1, 60)))) break;
                added++;
            }
            status = $"Added {added} weapons ({inventory.Inventory.Count}/{inventory.Inventory.Capacity}).";
        }
    }
}
#endif
