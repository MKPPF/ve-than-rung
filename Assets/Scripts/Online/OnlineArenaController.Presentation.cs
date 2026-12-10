using TMPro;
using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TopDownGame.Online
{
    public sealed partial class OnlineArenaController
    {
        private static readonly Color LocalAccent = FantasyEquipmentUI.Hex("65D6C0");
        private static readonly Color OpponentAccent = FantasyEquipmentUI.Hex("F1A188");

        private void BuildHud()
        {
            if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
            {
                var system = new GameObject("DuelEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                system.transform.SetParent(transform, false);
            }

            var overlay = new GameObject("DuelHud", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            CanvasScaler scale = overlay.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 800);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            safeArea = FantasyEquipmentUI.Rect(overlay.transform, "SafeArea", 0, 0, 0, 0);
            Stretch(safeArea);
            TMP_Text title = FantasyEquipmentUI.Text(safeArea, "DuelTitle", "Đấu trường", 0, 0, 330, 48,
                34, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            Pin(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -43f));
            title.fontStyle = FontStyles.Bold;
            connectionLabel = FantasyEquipmentUI.Text(safeArea, "DuelStatus", "", 0, 0, 488, 32,
                20, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
            Pin(connectionLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -79f));

            localView = CreateFighterView(true);
            opponentView = CreateFighterView(false);
            leaveButton = FantasyEquipmentUI.Button(safeArea, "LeaveDuel", "Rời trận", 0, 0, 152, 46, RequestLeave);
            Pin((RectTransform)leaveButton.transform, Vector2.one, new Vector2(-108f, -129f));
            leaveButton.navigation = NoNavigation();

            if (!Application.isMobilePlatform)
            {
                TMP_Text hint = FantasyEquipmentUI.Text(safeArea, "DuelControls",
                    "WASD / Mũi tên: di chuyển   •   J / Chuột phải: đánh", 0, 0, 578, 35,
                    20, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
                Pin(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f));
            }
            BuildTouchControls();
            BuildSkillHud();
            BuildDialog();
        }

        private FighterView CreateFighterView(bool local)
        {
            Color accent = local ? LocalAccent : OpponentAccent;
            string role = local ? "DuelLocal" : "DuelOpponent";
            Transform panel = FantasyEquipmentUI.Frame(safeArea, role + "Card", 0, 0, 322, 78, FantasyEquipmentUI.Ink);
            Pin((RectTransform)panel, local ? new Vector2(0f, 1f) : Vector2.one,
                new Vector2(local ? 194f : -194f, -63f));
            FantasyEquipmentUI.Box(panel, "TeamColor", 4, 5, 4, 68, accent);
            TMP_Text name = FantasyEquipmentUI.Text(panel, "FighterName", local ? "Bạn" : "Đối thủ",
                16, 10, 208, 32, 23);
            name.richText = false;
            TMP_Text health = FantasyEquipmentUI.Text(panel, "FighterHealth", "—", 226, 10, 80, 32,
                20, accent, TextAlignmentOptions.MidlineRight);
            Image track = FantasyEquipmentUI.Box(panel, "HealthTrack", 16, 50, 290, 12,
                FantasyEquipmentUI.Hex("383441"));
            Image fill = FantasyEquipmentUI.Box(track.transform, "HealthFill", 0, 0, 290, 12, accent);
            Stretch(fill.rectTransform);

            Transform actor = new GameObject(role + "Fighter").transform;
            actor.SetParent(transform, false);
            SpriteRenderer shadow = CreateActorSprite(actor, "Shadow", RuntimeSpriteFactory.CircleSprite,
                new Color(0.05f, 0.06f, 0.08f, 0.76f), new Vector2(0.76f, 0.29f), 48);
            shadow.transform.localPosition = new Vector3(0f, -0.045f);
            Color trim = new Color(accent.r, accent.g, accent.b, 0.85f);
            SpriteRenderer ring = CreateActorSprite(actor, "TeamRing", RuntimeSpriteFactory.RingSprite,
                trim, new Vector2(0.9f, 0.37f), 49);
            ring.transform.localPosition = shadow.transform.localPosition;
            Sprite sprite = fighterIdle != null ? fighterIdle : RuntimeSpriteFactory.CircleSprite;
            float bodySize = 1.55f / Mathf.Max(sprite.bounds.size.y, 0.01f);
            Color bodyColor = local ? Color.white : new Color(1f, 0.80f, 0.61f);
            SpriteRenderer body = CreateActorSprite(actor, "Body", sprite,
                bodyColor, new Vector2(bodySize, bodySize), 100);
            body.transform.localPosition = new Vector3(0f, 0.69f);
            actor.gameObject.SetActive(false);

            return new FighterView(actor, body, name, health, fill, bodyColor,
                sprite, fighterWalk, fighterAttack, local);
        }

        private void BuildTouchControls()
        {
            RectTransform root = FantasyEquipmentUI.Rect(safeArea, "DuelTouchControls", 0, 0, 0, 0);
            Stretch(root);
            touchControls = root.gameObject;
            Image pad = FantasyEquipmentUI.Box(root, "DuelJoystick", 0, 0, 190, 190,
                new Color(0.095f, 0.122f, 0.15f, 0.84f));
            pad.sprite = RuntimeSpriteFactory.CircleSprite;
            pad.raycastTarget = true;
            Pin(pad.rectTransform, Vector2.zero, new Vector2(125f, 125f));
            Image thumb = FantasyEquipmentUI.Box(pad.transform, "Thumb", 0, 0, 68, 68, FantasyEquipmentUI.Gold);
            thumb.sprite = RuntimeSpriteFactory.CircleSprite;
            Pin(thumb.rectTransform, Vector2.one * 0.5f, Vector2.zero);
            joystick = pad.gameObject.AddComponent<OnlineArenaJoystick>();
            joystick.Configure(thumb.rectTransform);
            touchAttack = FantasyEquipmentUI.Button(root, "DuelAttack", "Đánh",
                0, 0, 148, 108, () => touchAttackQueued = true, true);
            Pin((RectTransform)touchAttack.transform, new Vector2(1f, 0f), new Vector2(-113f, 100f));
            touchAttack.navigation = NoNavigation();
            EquipmentPanelLayout.StyleText(touchAttack.GetComponentInChildren<TMP_Text>(), 29f);
            touchControls.SetActive(false);
        }

        private void BuildDialog()
        {
            RectTransform backdrop = FantasyEquipmentUI.Rect(safeArea, "DuelDialogOverlay", 0, 0, 0, 0);
            Stretch(backdrop);
            Image darken = backdrop.gameObject.AddComponent<Image>();
            darken.color = new Color(0.025f, 0.030f, 0.042f, 0.69f);

            Transform card = FantasyEquipmentUI.Frame(backdrop, "DuelDialog", 0, 0, 476, 216, FantasyEquipmentUI.Ink);
            Pin((RectTransform)card, Vector2.one * 0.5f, Vector2.zero);
            dialog = backdrop.gameObject;
            dialogTitle = FantasyEquipmentUI.Text(card, "Title", "", 20, 20, 436, 50,
                32, FantasyEquipmentUI.Gold, TextAlignmentOptions.Center);
            dialogTitle.fontStyle = FontStyles.Bold;
            dialogDetail = FantasyEquipmentUI.Text(card, "Detail", "", 20, 71, 436, 48,
                22, FantasyEquipmentUI.TextColor, TextAlignmentOptions.Center);
            dialogBack = FantasyEquipmentUI.Button(card, "CancelLeave", "Ở lại", 28, 145, 160, 52, CancelLeave);
            dialogAction = FantasyEquipmentUI.Button(card, "ConfirmLeave", "", 205, 145, 243, 52, Leave, true);
            dialogActionLabel = dialogAction.GetComponentInChildren<TMP_Text>();
            EquipmentPanelLayout.StyleText(dialogBack.GetComponentInChildren<TMP_Text>(), 22f);
            EquipmentPanelLayout.StyleText(dialogActionLabel, 22f);
            dialog.SetActive(false);
        }

        private static SpriteRenderer CreateActorSprite(Transform parent, string name, Sprite sprite, Color color,
            Vector2 scale, int order)
        {
            SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Navigation NoNavigation() => new Navigation { mode = Navigation.Mode.None };

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = offset;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private sealed class FighterView
        {
            private const float AttackAnimationSeconds = 0.32f;
            private const float DamageFlashSeconds = 0.22f;
            private readonly Transform actor;
            private readonly SpriteRenderer body;
            private readonly TMP_Text name;
            private readonly TMP_Text health;
            private readonly Image fill;
            private readonly Color tint;
            private readonly Sprite idle;
            private readonly Sprite[] walk;
            private readonly Sprite[] attack;
            private readonly bool local;
            private string previousUsername;
            private int previousAttack;
            private int previousHealth;
            private int previousMaxHealth;
            private float swingTime;
            private float flashTime;
            private float walkTime;
            private readonly FighterSkillView skills;

            public FighterView(Transform actor, SpriteRenderer body, TMP_Text name, TMP_Text health, Image fill,
                Color tint, Sprite idle, Sprite[] walk, Sprite[] attack, bool local)
            {
                this.actor = actor;
                this.body = body;
                this.name = name;
                this.health = health;
                this.fill = fill;
                this.tint = tint;
                this.idle = idle;
                this.walk = walk;
                this.attack = attack;
                this.local = local;
                skills = new FighterSkillView(actor);
                body.flipX = !local;
                SetHealthFraction(0f);
            }

            public void Render(OnlineFighter player, float delta)
            {
                if (player == null)
                {
                    if (actor.gameObject.activeSelf) actor.gameObject.SetActive(false);
                    skills.Clear();
                    return;
                }

                var target = new Vector3(player.x, player.y);
                bool firstSnapshot = !actor.gameObject.activeSelf;
                Vector3 oldPosition = actor.position;
                if (firstSnapshot)
                {
                    actor.gameObject.SetActive(true);
                    previousAttack = player.attackSeq;
                    swingTime = flashTime = walkTime = 0f;
                    oldPosition = target;
                }
                actor.position = Vector3.Lerp(oldPosition, target, 1f - Mathf.Exp(-18f * delta));
                float movementThreshold = 0.14f * delta;
                bool moving = (actor.position - oldPosition).sqrMagnitude > movementThreshold * movementThreshold;
                body.sortingOrder = 100 - Mathf.RoundToInt(actor.position.y * 10f);
                if (Mathf.Abs(player.facingX) > 0.20f) body.flipX = player.facingX < 0;

                if (skills.Render(player, firstSnapshot, delta)) swingTime = AttackAnimationSeconds;
                if (player.attackSeq > previousAttack)
                {
                    swingTime = AttackAnimationSeconds;
                    GameAudioManager.PlayCue("Player_SwordSwing", actor.position);
                }
                if (!firstSnapshot && player.hp < previousHealth)
                {
                    flashTime = DamageFlashSeconds;
                    GameAudioManager.PlayCue(local ? "Player_Hit" : "Player_MeleeImpact", actor.position);
                }
                previousAttack = player.attackSeq;
                if (firstSnapshot || player.hp != previousHealth || player.maxHp != previousMaxHealth)
                {
                    previousHealth = player.hp;
                    previousMaxHealth = player.maxHp;
                    health.text = player.hp + " / " + player.maxHp;
                    SetHealthFraction(player.maxHp > 0 ? Mathf.Clamp01((float)player.hp / player.maxHp) : 0f);
                }
                if (firstSnapshot || previousUsername != player.username)
                {
                    previousUsername = player.username;
                    name.text = local ? player.username + "  •  Bạn" : player.username;
                }

                walkTime = moving ? walkTime + delta : 0f;
                if (swingTime > 0f) body.sprite = FrameAt(attack, 1f - swingTime / AttackAnimationSeconds, idle);
                else body.sprite = moving ? FrameAt(walk, Mathf.Repeat(walkTime * 2.5f, 1f), idle) : idle;
                Color aliveColor = Color.Lerp(tint, OpponentAccent, flashTime / DamageFlashSeconds);
                body.color = player.hp > 0 ? aliveColor : new Color(0.55f, 0.53f, 0.58f, 0.74f);
                swingTime = Mathf.Max(0f, swingTime - delta);
                flashTime = Mathf.Max(0f, flashTime - delta);
            }

            private void SetHealthFraction(float fraction)
            {
                fill.rectTransform.anchorMax = new Vector2(fraction, 1f);
                fill.rectTransform.offsetMax = Vector2.zero;
            }

            private static Sprite FrameAt(Sprite[] frames, float fraction, Sprite fallback)
            {
                if (frames == null || frames.Length == 0) return fallback;
                Sprite selected = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(fraction * frames.Length))];
                return selected != null ? selected : fallback;
            }
        }
    }
}
