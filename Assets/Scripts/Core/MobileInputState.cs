using UnityEngine;

namespace TopDownGame.Core
{
    /// <summary>Shares touch intent with the existing locomotion pipeline without creating virtual keyboard devices.</summary>
    public static class MobileInputState
    {
        public static bool PreviewInEditor { get; set; }
        public static bool Enabled => Application.isMobilePlatform || PreviewInEditor;
        public static Vector2 Movement { get; private set; }
        public static bool AttackHeld { get; private set; }

        public static void SetMovement(Vector2 value) => Movement = Vector2.ClampMagnitude(value, 1f);
        public static void SetAttackHeld(bool value) => AttackHeld = value;
        public static void Clear() { Movement = Vector2.zero; AttackHeld = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { PreviewInEditor = false; Clear(); }
    }
}
