namespace InfinityForge.Weapons
{
    /// <summary>
    /// Pure rule that turns "trigger held" plus elapsed time into a number of shots to fire this frame.
    /// Handles fire rates higher than the frame rate and stops rapid tapping from beating the fire rate.
    /// </summary>
    public class FireRateLimiter
    {
        private const int MaxShotsPerTick = 10;
        private float cooldown;

        public int Tick(float deltaTime, bool triggerHeld, float shotsPerSecond)
        {
            if (shotsPerSecond <= 0f) return 0;

            cooldown -= deltaTime;

            if (!triggerHeld)
            {
                if (cooldown < 0f) cooldown = 0f;
                return 0;
            }

            float interval = 1f / shotsPerSecond;
            int shots = 0;
            while (cooldown <= 0f && shots < MaxShotsPerTick)
            {
                shots++;
                cooldown += interval;
            }

            if (cooldown < 0f) cooldown = 0f; // only reached if the per-frame cap was hit
            return shots;
        }
    }
}
