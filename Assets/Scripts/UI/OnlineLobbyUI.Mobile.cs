using UnityEngine;
using UnityEngine.UI;

namespace TopDownGame.UI
{
    public sealed partial class OnlineLobbyUI
    {
        private const float PhoneWidth = 1600f;
        private const float PhoneAccountHeight = 520f;
        private const float PhoneMinimumHubHeight = 490f;
        private const float PhoneListTop = 165f;
        private const float PhoneComposerHeight = 64f;
        private RectTransform phoneViewport;
        private RectTransform statusLine;
        private RectTransform invitationsHeading;
        private Vector2 previousPhoneViewportSize;
        private float chatRowsHeight;
        private float playerRowsHeight;
        private float invitationRowsHeight;
#if UNITY_ANDROID && !UNITY_EDITOR
        private volatile float androidKeyboardFraction;
        private float nextKeyboardSample;
        private int phoneHeightBeforeKeyboard;
        private bool androidSupportsImeInsets;
#endif

        private Transform CreatePhoneSurface(RectTransform parent)
        {
            parent.GetComponent<Image>().color = new Color(0.012f, 0.016f, 0.027f, 0.94f);
            phoneViewport = FantasyEquipmentUI.Rect(parent, "OnlineSafeArea", 0, 0, 0, 0);
#if UNITY_ANDROID && !UNITY_EDITOR
            phoneHeightBeforeKeyboard = Screen.height;
            androidSupportsImeInsets = UnityEngine.Android.AndroidBuild.Version.apiLevel >= 30;
#endif
            FitPhoneViewport();
            RectTransform phoneSurface = FantasyEquipmentUI.Rect(phoneViewport, "Surface", 0, 0, PhoneWidth, PhoneAccountHeight);
            phoneSurface.anchorMin = phoneSurface.anchorMax = phoneSurface.pivot = new Vector2(0.5f, 0.5f);
            return phoneSurface;
        }

        private void LateUpdate()
        {
            if (!phoneLayout || !IsOpen || phoneViewport == null) return;
            FitPhoneViewport();
            if (phoneViewport.rect.size != previousPhoneViewportSize) ResizePhone();
        }

        private void FitPhoneViewport()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool editing = IsEditing(endpoint) || IsEditing(username) || IsEditing(password) || IsEditing(composer);
            if (editing || TouchScreenKeyboard.visible)
            {
                if (Time.unscaledTime >= nextKeyboardSample)
                {
                    nextKeyboardSample = Time.unscaledTime + 0.1f;
                    UnityEngine.Android.AndroidApplication.InvokeOnUIThread(ReadAndroidKeyboardFraction);
                }

                Rect area = MobileSafeArea.Normalized;
                float availableHeight = phoneHeightBeforeKeyboard * (1f - androidKeyboardFraction);
                // GameActivity can either resize the render surface or overlay the keyboard in immersive mode.
                float covered = 1f - availableHeight / Mathf.Max(1, Screen.height);
                Vector2 minimum = new Vector2(area.xMin, Mathf.Clamp(covered, area.yMin, area.yMax - 0.05f));
                if (phoneViewport.anchorMin != minimum || phoneViewport.anchorMax != area.max)
                {
                    phoneViewport.anchorMin = minimum;
                    phoneViewport.anchorMax = area.max;
                    phoneViewport.offsetMin = phoneViewport.offsetMax = Vector2.zero;
                }
                return;
            }
            phoneHeightBeforeKeyboard = Screen.height;
            androidKeyboardFraction = 0f;
#endif
            MobileSafeArea.Fit(phoneViewport);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void ReadAndroidKeyboardFraction()
        {
            try
            {
                using AndroidJavaObject window = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
                using AndroidJavaObject view = window.Call<AndroidJavaObject>("getDecorView");
                int height = view.Call<int>("getHeight");
                if (height <= 0) return;

                // Only call Android view APIs here. Unity's API level getter requires its main thread.
                if (androidSupportsImeInsets)
                {
                    using AndroidJavaObject insets = view.Call<AndroidJavaObject>("getRootWindowInsets");
                    using AndroidJavaClass types = new AndroidJavaClass("android.view.WindowInsets$Type");
                    using AndroidJavaObject keyboard = insets?.Call<AndroidJavaObject>("getInsets", types.CallStatic<int>("ime"));
                    androidKeyboardFraction = keyboard != null ? keyboard.Get<int>("bottom") / (float)height : 0f;
                }
                else
                {
                    using AndroidJavaObject visible = new AndroidJavaObject("android.graphics.Rect");
                    view.Call("getWindowVisibleDisplayFrame", visible);
                    androidKeyboardFraction = Mathf.Max(0f, 1f - visible.Call<int>("height") / (float)height);
                }
            }
            catch (AndroidJavaException)
            {
                androidKeyboardFraction = 0f;
            }
        }
#endif

        private void ResizePhone()
        {
            var rect = (RectTransform)panel;
            var phoneSurface = (RectTransform)surface;
            Vector2 available = phoneViewport.rect.size;
            previousPhoneViewportSize = available;
            float minimumHeight = showingHub ? PhoneMinimumHubHeight : PhoneAccountHeight;

            // Keep the width and text stable while Android's keyboard steals vertical space.
            float scale = Mathf.Max(0.01f, Mathf.Min(available.x / (PhoneWidth + 28f),
                available.y / (minimumHeight + 20f)));
            float height = showingHub ? Mathf.Clamp(available.y / scale - 20f, minimumHeight, 1020f) : minimumHeight;
            phoneSurface.localScale = Vector3.one * scale;
            phoneSurface.sizeDelta = new Vector2(PhoneWidth, height);
            rect.sizeDelta = phoneSurface.sizeDelta;
            ((RectTransform)panel.Find("Brass")).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 4f);
            ((RectTransform)panel.Find("Inset")).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 8f);
            if (!showingHub) return;

            float workspace = height - PhoneListTop - 137f;
            float playerSpace = Mathf.Clamp(workspace * 0.64f, 82f, workspace - 58f);
            PlaceY(chatScroll.transform, PhoneListTop);
            ResizeList(chatScroll, workspace, chatRowsHeight);
            PlaceY(composer.transform, height - 125f);
            PlaceY(sendButton.transform, height - 125f);
            ResizeList(playersScroll, playerSpace, playerRowsHeight);
            PlaceY(invitationsHeading, PhoneListTop + playerSpace + 5f);
            PlaceY(invitationsScroll.transform, PhoneListTop + playerSpace + 42f);
            ResizeList(invitationsScroll, height - PhoneListTop - playerSpace - 106f, invitationRowsHeight);
            PlaceY(statusLine, height - 61f);
            PlaceY(status.transform, height - 57f);
            PlaceY(logoutButton.transform, height - 56f);
        }

        private static void PlaceY(Transform target, float top)
        {
            var rect = (RectTransform)target;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
        }

        private static void ResizeList(ScrollRect scroll, float height, float rowsHeight)
        {
            float position = scroll.verticalNormalizedPosition;
            ((RectTransform)scroll.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            scroll.viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height - 12f);
            FinishList(scroll, rowsHeight, position);
        }
    }
}
