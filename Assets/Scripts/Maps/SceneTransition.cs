using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDownGame.Maps
{
    /// <summary>Rejects invalid or duplicate travel before capturing progress; arrival unlocks the destination in MapManager.</summary>
    public static class SceneTransition
    {
        private static bool loading;
        private static bool awaitingCampaignArrival;
        public static bool IsLoading => loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            loading = awaitingCampaignArrival = false;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;

            bool campaignReturn = awaitingCampaignArrival;
            awaitingCampaignArrival = false;
            ResetLoading();
            if (campaignReturn && scene.name == "Lobby" &&
                GameProgressManager.Instance?.CompleteCampaign() == true)
                Object.FindAnyObjectByType<CampaignSummaryUI>()?.ShowOnArrival();
        }

        public static void LoadScene(string sceneName, PlayerInteraction player)
        {
            TryLoadScene(sceneName, player);
        }

        public static bool TryLoadScene(string sceneName, PlayerInteraction player, Object inputOwner = null,
            bool campaignReturn = false)
        {
            if (loading || string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName) ||
                player == null || !player.isActiveAndEnabled || GameplayState.IsBlockedByOther(inputOwner) ||
                Time.timeScale <= 0f) return false;

            PlayerStats stats = player != null ? player.GetComponent<PlayerStats>() : null;
            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            Skills.SkillInventory inventory = player != null
                ? player.GetComponent<Skills.SkillInventory>()
                : null;
            if (stats == null || health == null || !health.IsAlive) return false;

            FadeTransition transition = Object.FindAnyObjectByType<FadeTransition>();
            if (transition != null && (!transition.isActiveAndEnabled || transition.IsTransitioning)) return false;

            loading = true;
            GameAudioManager.PlayCue("Portal_Travel", player.transform.position);
            GameProgressManager.Instance?.CapturePlayer(stats, health, inventory, returningToLobby: sceneName == "Lobby");
            if (transition != null)
            {
                transition.FadeAndLoad(sceneName, campaignReturn);
                if (inputOwner != null) GameplayState.ExitModal(inputOwner);
            }
            else
            {
                LoadDestination(sceneName, campaignReturn);
            }
            return true;
        }

        internal static void LoadDestination(string sceneName, bool campaignReturn)
        {
            awaitingCampaignArrival = campaignReturn && sceneName == "Lobby" &&
                SceneManager.GetActiveScene().name == CampaignSummaryUI.FinalMap;
            SceneManager.LoadScene(sceneName);
        }

        public static void ResetLoading()
        {
            loading = false;
        }
    }
}
