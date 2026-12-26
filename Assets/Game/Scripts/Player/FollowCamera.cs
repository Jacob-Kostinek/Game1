using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>
    /// Angled top-down camera that follows a target at a fixed offset.
    /// Presentation only: holds no gameplay state.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [Tooltip("Offset from the target. Higher Y and more negative Z = steeper, farther view.")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 14f, -9f);

        private void LateUpdate()
        {
            if (target == null) return;

            transform.position = target.position + offset;
            transform.rotation = Quaternion.LookRotation(-offset.normalized, Vector3.up);
        }
    }
}
