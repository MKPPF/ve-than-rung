using TMPro;
using TopDownGame.Core;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownGame.Player
{
    /// <summary>Temporarily rides an owned travel horse using the regular collision-resolved locomotion.</summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerHealth))]
    public sealed class PlayerMount : MonoBehaviour
    {
        public const float MountedSpeedMultiplier = 1.25f;

        [SerializeField] private Sprite mountSprite;

        private PlayerMovement movement;
        private PlayerHealth health;
        private PlayerCombat combat;
        private PlayerDodge dodge;
        private SkillCastController skillCast;
        private ThanhGiongHeroController hero;
        private PlayerCharacterAnimator characterAnimator;
        private SpriteRenderer characterVisual;
        private SpriteRenderer horseVisual;
        private SpriteRenderer riderVisual;
        private float lastHealth;
        private bool characterWasHidden;
        private bool facingLeft;

        public bool HasMountSprite => mountSprite != null;
        public bool IsMounted { get; private set; }
        public bool CanMount => CanUseControls && HasMountSprite &&
            GameProgressManager.Instance?.OwnsTravelMount == true && IsSafeToRide;
        public float SpeedMultiplier => IsMounted && IsSafeToRide ? MountedSpeedMultiplier : 1f;

        private bool CanUseControls => isActiveAndEnabled && movement.isActiveAndEnabled &&
            Time.timeScale > 0f && !GameplayState.IsInputBlocked && !GameplayState.ModalClosedThisFrame &&
            (gameObject.scene.name is "Lobby" or "Map01" or "Map02" or "Map03" or "BossMap01" or "CaveMap01" or "RiftMap01");

        private bool IsSafeToRide => health.IsAlive && !movement.IsMovementLocked &&
            !movement.IsAutoCombatMoving && combat?.IsAttacking != true && dodge?.IsDodging != true &&
            skillCast?.IsCasting != true && hero?.IsExecutingSkill != true;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            health = GetComponent<PlayerHealth>();
            combat = GetComponent<PlayerCombat>();
            dodge = GetComponent<PlayerDodge>();
            skillCast = GetComponent<SkillCastController>();
            hero = GetComponent<ThanhGiongHeroController>();
            characterAnimator = GetComponent<PlayerCharacterAnimator>();
        }

        private void OnEnable()
        {
            lastHealth = health.CurrentHealth;
            health.HealthChanged += OnHealthChanged;
        }

        private void OnDisable()
        {
            health.HealthChanged -= OnHealthChanged;
            Dismount();
        }

        private void Update()
        {
            // Equipment windows can suspend PlayerMovement during pause. The ride can resume on close.
            if (IsMounted && (!IsSafeToRide || GameProgressManager.Instance?.OwnsTravelMount != true))
                Dismount();

            if (Keyboard.current?.mKey.wasPressedThisFrame != true) return;
            GameObject selection = EventSystem.current?.currentSelectedGameObject;
            if (selection != null && (selection.GetComponentInParent<TMP_InputField>() != null ||
                selection.GetComponentInParent<InputField>() != null)) return;
            TryToggle();
        }

        public bool TryToggle()
        {
            if (!CanUseControls) return false;
            if (IsMounted)
            {
                Dismount();
                return true;
            }

            if (!CanMount || movement.VisualRenderer == null) return false;
            characterVisual = movement.VisualRenderer;
            if (horseVisual == null) horseVisual = CreateRenderer("TravelHorse");
            if (riderVisual == null) riderVisual = CreateRenderer("TravelRider");
            characterWasHidden = characterVisual.forceRenderingOff;
            characterVisual.forceRenderingOff = true;
            horseVisual.gameObject.SetActive(true);
            riderVisual.gameObject.SetActive(true);
            IsMounted = true;
            PresentMountedVisual();
            return true;
        }

        private void Dismount()
        {
            if (!IsMounted) return;
            IsMounted = false;
            movement.ClampTravelSpeed();
            if (characterVisual != null) characterVisual.forceRenderingOff = characterWasHidden;
            horseVisual.gameObject.SetActive(false);
            riderVisual.gameObject.SetActive(false);
        }

        private void OnHealthChanged(float current, float maximum)
        {
            if (current < lastHealth - 0.001f) Dismount();
            lastHealth = current;
        }

        private void LateUpdate()
        {
            if (IsMounted) PresentMountedVisual();
        }

        private SpriteRenderer CreateRenderer(string childName)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.AddComponent<SpriteRenderer>();
        }

        private void PresentMountedVisual()
        {
            Vector2 facing = characterAnimator != null ? characterAnimator.FacingDirection : movement.MoveDirection;
            if (Mathf.Abs(facing.x) > 0.12f) facingLeft = facing.x < 0f;

            float stride = Mathf.Sin(movement.GaitPhase * Mathf.PI * 4f) *
                (movement.LocomotionSpeedRatio * 0.055f);
            horseVisual.sprite = mountSprite;
            horseVisual.flipX = facingLeft;
            horseVisual.sortingLayerID = characterVisual.sortingLayerID;
            horseVisual.sortingOrder = characterVisual.sortingOrder;
            horseVisual.color = characterVisual.color;
            float horseScale = 2.25f / mountSprite.bounds.size.x;
            horseVisual.transform.localScale = Vector3.one * horseScale;
            horseVisual.transform.localPosition = Vector3.up * (stride - 0.30f - mountSprite.bounds.min.y * horseScale);

            riderVisual.sprite = characterVisual.sprite;
            riderVisual.flipX = characterVisual.flipX;
            riderVisual.sortingLayerID = horseVisual.sortingLayerID;
            riderVisual.sortingOrder = horseVisual.sortingOrder + 1;
            riderVisual.color = characterVisual.color;
            riderVisual.sharedMaterial = characterVisual.sharedMaterial;
            if (riderVisual.sprite == null) return;
            float riderScale = 0.89f / riderVisual.sprite.bounds.size.y;
            riderVisual.transform.localScale = Vector3.one * riderScale;
            float saddleHeight = horseScale * mountSprite.bounds.size.y * 0.57f;
            riderVisual.transform.localPosition = new Vector3(facingLeft ? 0.24f : -0.24f,
                saddleHeight - 0.30f + stride - riderVisual.sprite.bounds.min.y * riderScale);
        }
    }
}
