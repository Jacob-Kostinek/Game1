using UnityEngine;

namespace InfinityForge.Economy
{
    /// <summary>
    /// Scene wrapper that gives the player a Wallet. Other systems find it with FindAnyObjectByType for now;
    /// when saving is added this will move under the Bootstrap-owned services.
    /// </summary>
    public class PlayerWallet : MonoBehaviour
    {
        public Wallet Wallet { get; } = new Wallet();
    }
}
