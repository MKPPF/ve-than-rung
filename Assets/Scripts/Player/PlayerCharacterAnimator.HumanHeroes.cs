using UnityEngine;

namespace TopDownGame.Player
{
    public sealed partial class PlayerCharacterAnimator
    {
        private HumanHeroArt humanArt;
        private SpriteRenderer humanRootRenderer;
        private float humanActionStart, humanRelease, humanActionEnd, humanActionBeat;
        private bool humanActionRuns, humanActionSignature;
        private HumanHeroArt humanActionArt;
        private Vector2 humanActionFacing;
        private HeroTechnique humanTechnique;
        private float mountedGaitPhase;
        private float humanStride;
        private float humanTurnTime = float.NegativeInfinity;

        internal bool SetHeroArt(HumanHeroArt art)
        {
            CancelDodgePose();
            CancelSwordPose();
            CancelMagicPose();
            castEndTime = 0f;
            ApplyCastPose();
            if (humanArt != art) displayedGaitPhase = 0f;
            humanArt = art;
            humanActionEnd = 0f;
            lastPresentedPosition = transform.position;
            presentedDistance = 0f;
            walking = false;
            humanStride = 0f;
            humanTurnTime = float.NegativeInfinity;
            if (art == null)
                return false;

            ResolveVisualRenderer();
            if (visualRenderer == null)
            {
                humanArt = null;
                return false;
            }

            enabled = true;
            humanRootRenderer = GetComponent<SpriteRenderer>();
            ApplyHumanSprite(humanArt.Walk(facingDirection, 0f, 0f, out bool mirror), mirror);
            return true;
        }

        internal void PlayHeroAction(Vector2 direction, float duration, float windup,
            float repeatBeat = 0f, bool running = false, bool signature = false, bool mounted = false,
            HeroTechnique technique = HeroTechnique.Default)
        {
            if (humanArt == null || dying)
                return;

            humanActionStart = Time.time;
            humanRelease = humanActionStart + Mathf.Min(windup, duration);
            humanActionEnd = humanActionStart + Mathf.Max(0.02f, duration);
            humanActionBeat = repeatBeat;
            humanActionRuns = running;
            humanActionSignature = signature;
            humanTechnique = technique;
            mountedGaitPhase = 0f;
            humanActionArt = mounted ? HumanHeroArt.Mounted() ?? humanArt : humanArt;
            AimHeroAction(direction);
        }

        internal void AimHeroAction(Vector2 direction)
        {
            if (Time.time >= humanActionEnd || direction.sqrMagnitude < 0.001f)
                return;

            humanActionFacing = facingDirection = direction.normalized;
        }

        internal void ImpactHeroAction(Vector2 direction, float recovery)
        {
            AimHeroAction(direction);
            if (Time.time >= humanActionEnd)
                return;

            humanRelease = Time.time;
            humanActionRuns = false;
            humanActionEnd = Time.time + Mathf.Max(0.08f, recovery);
        }

        internal void CancelHeroAction() => humanActionEnd = 0f;

        private void PresentHumanHero()
        {
            ResolveVisualRenderer();
            if (visualRenderer == null)
                return;

            SamplePresentation();
            UpdateHumanWalkingState();
            float now = Time.time;
            bool acting = !dying && now < humanActionEnd;
            bool dodging = now < dodgeEndTime;
            bool walkingPose = !dying && !acting && !dodging && walking;
            if (walkingPose)
            {
                Vector2 direction = movement.ObservedLocomotionVelocity;
                if (presentedDistance > 0f && Vector2.Dot(presentedDirection, direction.normalized) >= 0.7f)
                    direction = presentedDirection;
                if (direction.sqrMagnitude > 0.001f)
                {
                    if (humanStride >= 0.45f && Vector2.Dot(facingDirection, direction.normalized) < 0.45f)
                    {
                        // Replant with a shorter step when the solver rounds a corner at speed.
                        humanStride = Mathf.Min(humanStride, 0.58f);
                        humanTurnTime = now;
                    }
                    facingDirection = direction.normalized;
                }
            }
            UpdateHumanStride(walkingPose, acting || dodging || dying);

            Sprite frame;
            bool mirror;
            if (acting && humanActionRuns && now >= humanRelease)
            {
                const float GallopCyclesPerUnit = 0.52f;
                mountedGaitPhase = Mathf.Repeat(mountedGaitPhase + presentedDistance * GallopCyclesPerUnit, 1f);
                bool galloping = presentedDistance > 0f || now - lastPresentedMotionTime < Time.fixedDeltaTime * 1.5f;
                frame = humanActionArt.Locomotion(humanActionFacing, mountedGaitPhase, galloping, out mirror);
            }
            else if (acting)
            {
                int phase;
                if (now < humanRelease)
                {
                    phase = now - humanActionStart < (humanRelease - humanActionStart) * 0.35f ? 0 : 1;
                }
                else
                {
                    float releaseAge = now - humanRelease;
                    if (humanActionBeat > 0f)
                        releaseAge = Mathf.Repeat(releaseAge, humanActionBeat);
                    phase = releaseAge < 0.09f ? 2 : 3;
                }

                frame = humanActionArt.Action(humanActionFacing, phase, humanActionSignature, out mirror,
                    technique: humanTechnique);
            }
            else if (dodging && !dying)
            {
                float phase = Mathf.InverseLerp(dodgeStartTime, dodgeEndTime, now) * 0.85f;
                frame = humanArt.Locomotion(dodgeDirection, phase, true, out mirror);
            }
            else
            {
                frame = humanArt.Walk(facingDirection, displayedGaitPhase, humanStride, out mirror);
            }

            ApplyHumanSprite(frame, mirror);

            if (dying)
            {
                float fall = Mathf.SmoothStep(0f, 1f, (now - deathStartTime) / deathDuration);
                visualRenderer.color = Color.Lerp(restColor, new Color(0.48f, 0.44f, 0.46f, 0.85f), fall);
                visualRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, (mirror ? 1f : -1f) * fall * 70f);
            }
            else
            {
                visualRenderer.color = now < hitEndTime ? Color.Lerp(restColor, new Color(1f, 0.32f, 0.25f), 0.55f)
                    : now < dodgeEndTime ? Color.Lerp(restColor, new Color(0.45f, 0.9f, 1f), 0.25f) : restColor;
            }
        }

        private void UpdateHumanWalkingState()
        {
            if (movement == null || !movement.enabled || movement.IsMovementLocked)
            {
                walking = false;
                return;
            }

            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;
            float motionSpeed = movement.ObservedLocomotionVelocity.magnitude;
            float distance = Mathf.Min(presentedDistance, motionSpeed * delta);
            float threshold = walking ? walkStopSpeed : walkStartSpeed;
            bool moved = distance >= threshold * delta;
            walking = moved || (walking && motionSpeed >= threshold &&
                Time.time - lastPresentedMotionTime < Time.fixedDeltaTime * 1.5f);
            if (moved)
            {
                // Read the same interpolated phase that emitted the two foot contacts.
                displayedGaitPhase = movement.GaitPhase;
            }
        }

        private void UpdateHumanStride(bool walkingPose, bool interrupted)
        {
            if (interrupted || movement == null || !movement.enabled || movement.IsMovementLocked)
            {
                humanStride = 0f;
                return;
            }

            // Shorten the same step as speed drops. If the body stops between
            // two poses, keep its phase fixed while the feet come together.
            const float ShortStride = 0.25f;
            float turning = Mathf.Clamp01((Time.time - humanTurnTime) / 0.11f);
            float strideLimit = Mathf.SmoothStep(0.58f, 1f, turning);
            float target = walkingPose
                ? Mathf.Clamp(movement.LocomotionSpeedRatio, ShortStride, strideLimit)
                : 0f;
            float duration = target > humanStride ? 0.07f : movement.LocomotionProfile.SettleDuration;
            humanStride = Mathf.MoveTowards(humanStride, target, Time.deltaTime / Mathf.Max(0.01f, duration));
            if (walkingPose)
                humanStride = Mathf.Max(ShortStride, humanStride);
        }

        private void ApplyHumanSprite(Sprite sprite, bool mirror)
        {
            ShowSprite(sprite);
            visualRenderer.flipX = mirror;
            if (humanRootRenderer != null && humanRootRenderer != visualRenderer)
                humanRootRenderer.sprite = sprite;
        }
    }
}
