#if UNITY_EDITOR || DEBUG
using InfinityForge.Loot;
using InfinityForge.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL (Editor and debug builds only).
    /// F7: drop one guaranteed weapon near the player. Shift+F7: drop 10 (to test a full inventory).
    /// </summary>
    public class DevLootHotkey : MonoBehaviour
    {
        [SerializeField] private LootTableConfig lootTable;

        private LootSpawner spawner;
        private PlayerController player;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f7Key.wasPressedThisFrame) return;

            if (lootTable == null)
            {
                Debug.LogWarning("DevLootHotkey: assign a Loot Table Config.", this);
                return;
            }

            if (spawner == null) spawner = FindAnyObjectByType<LootSpawner>();
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (spawner == null || player == null) return;

            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            int count = shift ? 10 : 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(3f, 5f);
                Vector3 position = player.transform.position + new Vector3(ring.x, 0f, ring.y);
                spawner.TryDrop(lootTable, position, guaranteed: true);
            }
        }
    }
}
#endif
