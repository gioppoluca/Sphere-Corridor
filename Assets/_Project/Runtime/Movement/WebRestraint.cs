namespace SphereCorridor.Movement
{
    /// <summary>Linear deceleration, a finite stop and unconditional release.</summary>
    public static class WebRestraint
    {
        public static float Factor(float elapsed, float tighten, float hold)
        {
            if (elapsed < 0f || tighten <= 0f || elapsed >= tighten + hold) return 1f;
            return elapsed >= tighten ? 0f : 1f - elapsed / tighten;
        }
    }
}
