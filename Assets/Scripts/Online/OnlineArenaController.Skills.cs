using TMPro;
using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TopDownGame.Online
{
    public sealed partial class OnlineArenaController
    {
        private static readonly string[] SkillNames = { "Cầu Lửa", "Lướt Băng", "Hồi Phục", "Hộ Thuẫn" };
        private static readonly string[] SkillKeys = { "Q", "E", "R", "F" };
        private static readonly Color[] SkillColors =
        {
            new Color(1f, 0.56f, 0.27f), new Color(0.38f, 0.84f, 1f),
            new Color(0.51f, 0.95f, 0.61f), new Color(0.64f, 0.67f, 1f)
        };
        private static readonly string[] SkillSounds = { "Skill_FireballLaunch", "Skill_IceDash", "Skill_Heal", "Skill_Shield" };
        private readonly Button[] skillButtons = new Button[4];
        private readonly TMP_Text[] skillReadouts = new TMP_Text[4];
        private RectTransform skillPanel;
        private TMP_Text manaReadout;
        private Image manaFill;
        private ArenaSkill touchSkill;
        private bool mobileSkillLayout;

        private void BuildSkillHud()
        {
            skillPanel = FantasyEquipmentUI.Rect(safeArea, "DuelSkills", 0, 0, 248, 174);
            for (int i = 0; i < skillButtons.Length; i++)
            {
                int index = i;
                Button button = FantasyEquipmentUI.Button(skillPanel, "DuelSkill" + SkillKeys[i],
                    SkillKeys[i] + "  " + SkillNames[i], 0, 0, 116, 62, () => touchSkill = (ArenaSkill)(index + 1));
                button.navigation = NoNavigation();
                skillButtons[i] = button;
                TMP_Text label = button.transform.Find("Label").GetComponent<TMP_Text>();
                label.rectTransform.anchoredPosition = new Vector2(8, -6);
                label.rectTransform.sizeDelta = new Vector2(100, 26);
                label.color = SkillColors[i];
                skillReadouts[i] = FantasyEquipmentUI.Text(button.transform, "Readout", "", 6, 32, 104, 22,
                    16, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
            }

            manaReadout = FantasyEquipmentUI.Text(skillPanel, "DuelMana", "", 0, 0, 230, 26,
                18, SkillColors[1], TextAlignmentOptions.Center);
            Image track = FantasyEquipmentUI.Box(manaReadout.transform, "ManaTrack", 15, 24, 200, 5, FantasyEquipmentUI.Ink);
            manaFill = FantasyEquipmentUI.Box(track.transform, "ManaFill", 0, 0, 200, 5, SkillColors[1]);
            Stretch(manaFill.rectTransform);
            LayoutSkillHud(MobileInputState.Enabled);
            skillPanel.gameObject.SetActive(false);
        }

        private void LayoutSkillHud(bool mobile)
        {
            mobileSkillLayout = mobile;
            Vector2 anchor = new Vector2(mobile ? 1f : 0.5f, 0f);
            Pin(skillPanel, anchor, new Vector2(mobile ? -132f : 0f, mobile ? 237f : 103f));
            for (int i = 0; i < skillButtons.Length; i++)
            {
                float x = mobile ? (i % 2 - 0.5f) * 122f : (i - 1.5f) * 122f;
                float y = mobile ? 53f - i / 2 * 68f : -12f;
                Pin((RectTransform)skillButtons[i].transform, Vector2.one * 0.5f, new Vector2(x, y));
            }
            Pin(manaReadout.rectTransform, Vector2.one * 0.5f, new Vector2(0f, mobile ? 101f : 36f));
        }

        private void RenderSkillHud(OnlineArenaState arena)
        {
            bool supported = arena?.manaCosts?.Length == skillButtons.Length && arena.you?.cooldowns?.Length == skillButtons.Length;
            bool visible = supported && arena.status == "active";
            if (skillPanel.gameObject.activeSelf != visible) skillPanel.gameObject.SetActive(visible);
            if (!visible) return;
            if (mobileSkillLayout != MobileInputState.Enabled) LayoutSkillHud(!mobileSkillLayout);

            OnlineFighter self = arena.you;
            manaReadout.text = $"Mana  {Mathf.FloorToInt(self.mana)} / {self.maxMana}";
            manaFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(self.mana / Mathf.Max(1, self.maxMana)), 1f);
            bool canCast = arena.started && session.IsAuthenticated && session.LastContactAge < ReconnectThreshold &&
                           !confirmingLeave && !leaving && isFocused && !isPaused;
            for (int i = 0; i < skillButtons.Length; i++)
            {
                skillButtons[i].interactable = canCast && IsSkillReady(arena, i);
                string message = self.cooldowns[i] > 0.05f ? $"{self.cooldowns[i]:0.0} giây" : $"{arena.manaCosts[i]} mana";
                if (i == 2 && self.hp >= self.maxHp && self.cooldowns[i] <= 0.05f) message = "Đầy HP";
                if (skillReadouts[i].text != message) skillReadouts[i].text = message;
            }
        }

        private static bool IsSkillReady(OnlineArenaState arena, int slot) =>
            arena.you.cooldowns[slot] <= 0.05f && arena.you.mana >= arena.manaCosts[slot] &&
            (slot != 2 || arena.you.hp < arena.you.maxHp);

        private ArenaSkill ReadSkill(OnlineArenaState arena)
        {
            ArenaSkill skill = touchSkill;
            touchSkill = ArenaSkill.None;
            if (!skillPanel.gameObject.activeSelf) return ArenaSkill.None;
            if (skill == ArenaSkill.None && Keyboard.current is Keyboard keyboard)
            {
                if (keyboard.qKey.wasPressedThisFrame) skill = ArenaSkill.Fireball;
                else if (keyboard.eKey.wasPressedThisFrame) skill = ArenaSkill.IceDash;
                else if (keyboard.rKey.wasPressedThisFrame) skill = ArenaSkill.Heal;
                else if (keyboard.fKey.wasPressedThisFrame) skill = ArenaSkill.Shield;
            }
            return skill != ArenaSkill.None && IsSkillReady(arena, (int)skill - 1) ? skill : ArenaSkill.None;
        }

        private sealed class FighterSkillView
        {
            private readonly Transform actor;
            private readonly SpriteRenderer projectile;
            private readonly SpriteRenderer projectileCore;
            private readonly SpriteRenderer ward;
            private readonly SpriteRenderer castEffect;
            private readonly SpriteRenderer impact;
            private int lastCast, lastImpact;
            private float castTime, impactTime;
            private bool dashEffect;

            public FighterSkillView(Transform actor)
            {
                this.actor = actor;
                projectile = Effect("FireballGlow", RuntimeSpriteFactory.SoftGlowSprite, new Vector2(1.25f, 1.25f), 155);
                projectileCore = Effect("FireballCore", RuntimeSpriteFactory.CircleSprite, new Vector2(0.32f, 0.32f), 156);
                ward = Effect("ShieldAura", RuntimeSpriteFactory.RingSprite, new Vector2(1.55f, 1.7f), 154);
                castEffect = Effect("SkillCast", RuntimeSpriteFactory.RingSprite, Vector2.one, 150);
                impact = Effect("FireballImpact", RuntimeSpriteFactory.SoftGlowSprite, Vector2.one, 153);
                Clear();
            }

            public void Clear()
            {
                projectile.enabled = projectileCore.enabled = ward.enabled = castEffect.enabled = impact.enabled = false;
                castTime = impactTime = 0;
            }

            public bool Render(OnlineFighter player, bool firstSnapshot, float delta)
            {
                bool fired = !firstSnapshot && player.skillSeq > lastCast &&
                             player.lastSkill >= ArenaSkill.Fireball && player.lastSkill <= ArenaSkill.Shield;
                if (fired) PlayCast(player);
                if (!firstSnapshot && player.impactSeq > lastImpact)
                {
                    impactTime = 0.28f;
                    impact.transform.position = new Vector2(player.impactX, player.impactY + 0.60f);
                    GameAudioManager.PlayCue("Skill_FireballImpact", impact.transform.position);
                }
                lastCast = player.skillSeq;
                lastImpact = player.impactSeq;
                RenderFireball(player.fireball, delta);
                ward.enabled = player.shieldRemaining > 0 && player.hp > 0;
                ward.transform.position = actor.position + Vector3.up * 0.70f;
                ward.color = WithAlpha(SkillColors[3], 0.58f + 0.26f * Mathf.Sin(11f * Time.unscaledTime));
                castTime = Mathf.Max(0, castTime - delta);
                impactTime = Mathf.Max(0, impactTime - delta);
                castEffect.enabled = castTime > 0;
                impact.enabled = impactTime > 0;
                if (castEffect.enabled)
                {
                    float scale = 1.9f - castTime * 2.8f;
                    if (!dashEffect) castEffect.transform.localScale = Vector3.one * scale;
                    castEffect.color = WithAlpha(castEffect.color, Mathf.Clamp01(castTime * 2.6f));
                }
                if (impact.enabled)
                {
                    impact.transform.localScale = Vector3.one * (2.2f - impactTime * 3f);
                    impact.color = WithAlpha(SkillColors[0], impactTime / 0.28f);
                }
                return fired && player.lastSkill <= ArenaSkill.IceDash;
            }

            private void PlayCast(OnlineFighter player)
            {
                int slot = (int)player.lastSkill - 1;
                Vector2 origin = new Vector2(player.skillOriginX, player.skillOriginY);
                GameAudioManager.PlayCue(SkillSounds[slot], origin);
                castTime = 0.44f;
                castEffect.color = SkillColors[slot];
                dashEffect = player.lastSkill == ArenaSkill.IceDash;
                if (dashEffect)
                {
                    Vector2 target = new Vector2(player.x, player.y);
                    Vector2 direction = target - origin;
                    castEffect.sprite = RuntimeSpriteFactory.SoftGlowSprite;
                    castEffect.transform.position = (origin + target) * 0.5f + Vector2.up * 0.42f;
                    castEffect.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                    castEffect.transform.localScale = new Vector3(direction.magnitude + 1f, 0.74f, 1f);
                    return;
                }
                castEffect.sprite = RuntimeSpriteFactory.RingSprite;
                castEffect.transform.position = (Vector2)actor.position + Vector2.up * 0.26f;
                castEffect.transform.rotation = Quaternion.identity;
            }

            private void RenderFireball(OnlineFireball fireball, float delta)
            {
                if (fireball?.active != true)
                {
                    projectile.enabled = projectileCore.enabled = false;
                    return;
                }
                var target = new Vector3(fireball.x, fireball.y + 0.65f);
                projectile.transform.position = projectile.enabled
                    ? Vector3.Lerp(projectile.transform.position, target, 1f - Mathf.Exp(-27f * delta))
                    : target;
                projectileCore.transform.position = projectile.transform.position;
                projectile.enabled = projectileCore.enabled = true;
                projectile.color = SkillColors[0];
                projectileCore.color = new Color(1f, 0.84f, 0.46f);
            }

            private SpriteRenderer Effect(string name, Sprite sprite, Vector2 scale, int sortingOrder) =>
                CreateActorSprite(actor.parent, actor.name + name, sprite, Color.white, scale, sortingOrder);

            private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
        }
    }
}
