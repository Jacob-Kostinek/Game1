#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>Holds the animated characters/loot of one board so they can be re-collected when the board is activated.</summary>
    public class LabActorHolder : MonoBehaviour
    {
        [System.NonSerialized] public List<LabActor> actors = new List<LabActor>();
        [System.NonSerialized] public List<LootVisual> loot = new List<LootVisual>();
    }
}
#endif
