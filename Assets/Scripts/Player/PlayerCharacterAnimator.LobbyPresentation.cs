using UnityEngine;

namespace TopDownGame.Player
{
    public sealed partial class PlayerCharacterAnimator
    {
        /// <summary>Samples the authored Forest Warrior frames for a peer without changing this animator's state.</summary>
        internal Sprite SampleForestWarriorLobbySprite(Vector2 facing, float gaitPhase, bool moving, out bool mirror)
        {
            bool sideways = Mathf.Abs(facing.x) >= Mathf.Abs(facing.y) && Mathf.Abs(facing.x) > 0.001f;
            mirror = sideways && facing.x < 0f;
            Sprite[] directional = sideways
                ? (mirror ? walkLeftFrames : walkRightFrames)
                : (facing.y > 0f ? walkUpFrames : walkDownFrames);

            if (!HasFrames(directional) && sideways)
                directional = mirror ? walkRightFrames : walkLeftFrames;

            if (!moving && !sideways && facing.y <= 0f)
                return idleSprite;

            Sprite[] frames = HasFrames(directional) ? directional : walkFrames;
            if (!HasFrames(frames))
                return idleSprite;

            int frame = moving ? ResolveWalkFrameIndex(gaitPhase, frames.Length) : frames.Length / 4;
            return frames[frame] != null ? frames[frame] : idleSprite;
        }
    }
}
