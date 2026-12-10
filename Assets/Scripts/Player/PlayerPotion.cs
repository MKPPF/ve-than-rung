using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Save;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TopDownGame.Player
{
    /// <summary>Uses the supply Lisa assigned to the player's shared keyboard and touch shortcut.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats), typeof(PlayerHealth), typeof(SkillInventory))]
    public sealed class PlayerPotion : MonoBehaviour
    {
        private PlayerStats stats;
        private PlayerHealth health;
        private SkillInventory skills;
        private int lastUseFrame = -1;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            health = GetComponent<PlayerHealth>();
            skills = GetComponent<SkillInventory>();
        }

        private void Update()
        {
            if (Keyboard.current?.gKey.wasPressedThisFrame == true) TryUse();
        }

        public bool TryUse()
        {
            if (!isActiveAndEnabled || GameplayState.IsInputBlocked ||
                GameplayState.ModalClosedThisFrame || Time.timeScale <= 0f ||
                lastUseFrame == Time.frameCount) return false;
            GameProgressManager progress = GameProgressManager.Instance;
            if (progress == null) return false;

            LobbyGoodId id = progress.QuickLobbyGood;
            if (!progress.TryUseLobbyGood(id, stats, health, skills)) return false;
            lastUseFrame = Time.frameCount;
            GameAudioManager.PlayCue(id == LobbyGoodId.WardCharm ? "Skill_Shield" : "Skill_Heal", transform.position);
            return true;
        }
    }
}
