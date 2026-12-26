using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>
    /// Pure movement rules with no scene dependencies, so they are easy to test and reuse.
    /// </summary>
    public static class MovementMath
    {
        /// <summary>
        /// Converts a raw 2D input (x = left/right, y = up/down) into a world-space horizontal velocity.
        /// Input is clamped to length 1 so diagonal movement is not faster than straight movement.
        /// </summary>
        public static Vector3 HorizontalVelocity(Vector2 input, float speed)
        {
            Vector2 clamped = Vector2.ClampMagnitude(input, 1f);
            return new Vector3(clamped.x, 0f, clamped.y) * speed;
        }
    }
}
