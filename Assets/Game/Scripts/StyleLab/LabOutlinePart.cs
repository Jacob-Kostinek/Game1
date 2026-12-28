#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>Marks a part that may carry an outline (the outline slot is added/removed by <see cref="LabActor.SetOutline"/>).</summary>
    public class LabOutlinePart : MonoBehaviour
    {
        public float width;
    }
}
#endif
