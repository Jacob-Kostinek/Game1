#if UNITY_EDITOR || DEVELOPMENT_BUILD
using InfinityForge.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL: press F2 to add money for testing. Put it on an object tagged "EditorOnly"
    /// so Unity removes it from builds. It also only compiles in the Editor and development builds.
    /// </summary>
    public class DevMoneyHotkey : MonoBehaviour
    {
        [SerializeField] private double amountPerPress = 1000d;

        private PlayerWallet playerWallet;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f2Key.wasPressedThisFrame) return;

            if (playerWallet == null) playerWallet = FindAnyObjectByType<PlayerWallet>();
            if (playerWallet != null) playerWallet.Wallet.Add(amountPerPress);
        }
    }
}
#endif
