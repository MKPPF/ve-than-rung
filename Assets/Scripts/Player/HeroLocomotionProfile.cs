namespace TopDownGame.Player
{
    /// <summary>Defines each hero's acceleration and time to settle after a step.</summary>
    internal readonly struct HeroLocomotionProfile
    {
        private static readonly HeroLocomotionProfile Baseline = new HeroLocomotionProfile(
            topSpeed: 1f, acceleration: 1f, deceleration: 1f, turnSpeed: 1f,
            settle: 0f);
        private static readonly HeroLocomotionProfile Crossbow = new HeroLocomotionProfile(
            topSpeed: 0.92f, acceleration: 0.62f, deceleration: 1.25f, turnSpeed: 0.73f,
            settle: 0.1f);
        private static readonly HeroLocomotionProfile Mountain = new HeroLocomotionProfile(
            topSpeed: 0.86f, acceleration: 0.34f, deceleration: 0.52f, turnSpeed: 0.33f,
            settle: 0.1f);
        private static readonly HeroLocomotionProfile Iron = new HeroLocomotionProfile(
            topSpeed: 1.12f, acceleration: 0.53f, deceleration: 0.70f, turnSpeed: 0.49f,
            settle: 0.1f);

        internal float TopSpeedScale { get; }
        internal float AccelerationScale { get; }
        internal float DecelerationScale { get; }
        internal float ReversalSpeedScale { get; }
        internal float SettleDuration { get; }
        internal bool HasDistinctGait => SettleDuration > 0f;

        private HeroLocomotionProfile(float topSpeed, float acceleration, float deceleration, float turnSpeed,
            float settle)
        {
            TopSpeedScale = topSpeed;
            AccelerationScale = acceleration;
            DecelerationScale = deceleration;
            ReversalSpeedScale = turnSpeed;
            SettleDuration = settle;
        }

        internal static HeroLocomotionProfile For(HeroCharacterId hero) => hero switch
        {
            HeroCharacterId.AnDuongVuong => Crossbow,
            HeroCharacterId.SonTinh => Mountain,
            HeroCharacterId.ThanhGiong => Iron,
            _ => Baseline
        };
    }
}
