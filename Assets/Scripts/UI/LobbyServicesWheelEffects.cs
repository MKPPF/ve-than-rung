using TopDownGame.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    /// <summary>Keeps wheel feedback on unscaled time so the shop can pause the world during a spin.</summary>
    public sealed class LobbyServicesWheelEffects : MonoBehaviour
    {
        internal const int PegCount = 24;
        internal static readonly Color PegBrass = FantasyEquipmentUI.Hex("AE8E5E");
        private const float PegStep = 360f / PegCount;
        private const float TickInterval = 0.18f;
        private const float BurstDuration = 0.94f;
        private static readonly Color BrassLight = FantasyEquipmentUI.Hex("FFE7AF");
        private static readonly Color JadeLight = FantasyEquipmentUI.Hex("A0DCCC");

        private readonly Image[] sparks = new Image[18];
        private RectTransform pointer;
        private Image halo;
        private Image[] pegs;
        private float radius;
        private int lastPeg;
        private float impactTime, nextTickTime, resultTime;
        private bool celebrating;

        internal void Initialize(RectTransform root, RectTransform pointer, Image halo, Image[] pegs, float radius)
        {
            this.pointer = pointer;
            this.halo = halo;
            this.pegs = pegs;
            this.radius = radius;
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = LobbyServicesWheelGraphic.Element(root, "WheelSpark" + i,
                    new Vector2(5f + i % 3 * 2f, 4f + i % 3), Vector2.zero, Color.clear);
                sparks[i].gameObject.SetActive(false);
            }
        }

        internal void BeginSpin(float angle)
        {
            ResetEffects();
            impactTime = float.NegativeInfinity;
            nextTickTime = Time.unscaledTime + 0.08f;
            lastPeg = Mathf.FloorToInt(angle / PegStep);
        }

        internal void UpdateSpin(float angle, float progress)
        {
            float now = Time.unscaledTime;
            int peg = Mathf.FloorToInt(angle / PegStep);
            if (peg != lastPeg)
            {
                lastPeg = peg;
                impactTime = now;
                if (now >= nextTickTime)
                {
                    GameAudioManager.PlayCue("UI_Click", Vector3.zero);
                    nextTickTime = now + TickInterval;
                }
            }

            float recoil = 1f - Mathf.Clamp01((now - impactTime) / 0.12f);
            pointer.localRotation = Quaternion.Euler(0f, 0f, recoil * recoil * 11f);
            int litPeg = ((lastPeg % PegCount) + PegCount) % PegCount;
            for (int i = 0; i < pegs.Length; i++)
            {
                int stepsBehind = (litPeg - i + PegCount) % PegCount;
                float light = Mathf.Clamp01(recoil - stepsBehind * 0.18f);
                pegs[i].color = Color.Lerp(PegBrass, BrassLight, light);
            }

            float charge = Mathf.Sin(progress * Mathf.PI);
            Color glow = FantasyEquipmentUI.Gold;
            glow.a = 0.10f + charge * 0.22f;
            halo.color = glow;
            halo.rectTransform.localScale = Vector3.one * (1f + 0.035f * charge);
        }

        internal void ShowResult(bool celebrate, bool itemReward)
        {
            ResetEffects();
            if (!celebrate) return;

            celebrating = true;
            resultTime = Time.unscaledTime;
            foreach (Image spark in sparks)
                spark.gameObject.SetActive(true);
            ApplyCelebration(0f);
            GameAudioManager.PlayCue(itemReward ? "Pickup_Equipment" : "Pickup_Gold", Vector3.zero);
        }

        private void Update()
        {
            if (!celebrating) return;
            float time = (Time.unscaledTime - resultTime) / BurstDuration;
            if (time >= 1f)
                ResetEffects();
            else
                ApplyCelebration(time);
        }

        private void ApplyCelebration(float time)
        {
            float ease = 1f - Mathf.Pow(1f - time, 3f);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, time);
            Color glow = BrassLight;
            glow.a = 0.62f * fade;
            halo.color = glow;
            halo.rectTransform.localScale = Vector3.one * (1f + 0.072f * ease);
            for (int i = 0; i < pegs.Length; i++)
                pegs[i].color = Color.Lerp(PegBrass, BrassLight, fade * (i % 2 == 0 ? 1f : 0.55f));

            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = 360f * i / sparks.Length + 5f * Mathf.Sin(i);
                float distance = radius + 3f + (17f + i % 6 * 3f) * ease;
                RectTransform rect = sparks[i].rectTransform;
                rect.anchoredPosition = LobbyServicesWheelGraphic.Point(angle + 8f * ease, distance);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f + 95f * ease);
                rect.localScale = Vector3.one * (1f + ease * 0.28f);
                Color color = i % 5 == 0 ? JadeLight : BrassLight;
                color.a = fade * (0.78f + i % 3 * 0.09f);
                sparks[i].color = color;
            }
        }

        private void ResetEffects()
        {
            celebrating = false;
            pointer.localRotation = Quaternion.identity;
            halo.color = Color.clear;
            halo.rectTransform.localScale = Vector3.one;
            foreach (Image peg in pegs)
                peg.color = PegBrass;
            foreach (Image spark in sparks)
                spark.gameObject.SetActive(false);
        }
    }
}
