using System;
using TopDownGame.Maps;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    public static partial class TopDownGameBuilder
    {
        private const string LisaPosesPath = CharacterArtRoot + "/LisaMerchantPosesV1.png";
        private const string SmithPosesPath = CharacterArtRoot + "/LobbySmithTongsV2.png";
        private const string ForgePatchPath = LobbyArtRoot + "/LobbyForgeCleanPlateV1.png";
        private const string ForgeAnvilPath = PropsArtRoot + "/LobbyForgeAnvilV2.png";

        private static void ConfigureLisaActivity(Transform merchant, SpriteRenderer visual)
        {
            LobbyMerchantActivity activity = AddMerchantActivity(merchant.gameObject, new Vector2(0.66f, 1.85f), 0.5f,
                new Color(0.51f, 0.8f, 0.67f),
                "Thuốc, đồ đi đường có đủ đây!",
                "Ghé quầy xem hàng nhé!",
                "Thử vận may ở vòng quay nào!");
            Sprite[] frames = CreateMerchantFrames(LisaPosesPath, "LisaWork",
                new[] { new Vector2(325, 595), new Vector2(325, 595), new Vector2(325, 595), new Vector2(325, 595) },
                582f / 1.38f);
            visual.transform.localScale = Vector3.one;
            visual.transform.localPosition = Vector3.down * 0.16f;
            visual.sprite = frames[0];
            Set(activity, "merchantVisual", visual);
            SetArray(activity, "actionFrames", frames);
        }

        private static void ConfigureSmithActivity(GameObject merchant)
        {
            LobbyMerchantActivity activity = AddMerchantActivity(merchant, new Vector2(0f, 1.43f), 1.45f,
                new Color(0.99f, 0.75f, 0.45f),
                "Đồ mới ra lò, xem thử nào!",
                "Vũ khí và giáp ở đây!",
                "Đi săn nhớ xem lại giáp nhé!");
            Sprite[] frames = CreateMerchantFrames(SmithPosesPath, "SmithWork",
                new[] { new Vector2(326, 580), new Vector2(295, 580), new Vector2(326, 554), new Vector2(298, 553) },
                541f / 1.42f);
            Vector3 feet = merchant.transform.position + new Vector3(-0.05f, -0.57f);
            SpriteRenderer visual = CreateMerchantVisual(merchant.transform, "Appearance", frames[0], feet, 12);
            // The top supports the steel throughout the motion. The strike lands on its nearer end.
            Sprite anvil = CreateForgeAnvil();
            var workbench = CreateMerchantVisual(merchant.transform, "ForgeAnvil", anvil,
                feet + new Vector3(0.48f, 0.39f), 11);
            Transform impact = new GameObject("HammerContact").transform;
            impact.SetParent(workbench.transform, false);
            impact.position = feet + new Vector3(0.30f, 0.40f);
            Set(activity, "merchantVisual", visual);
            SetArray(activity, "actionFrames", frames);
            Set(activity, "forgeImpact", impact);
        }

        private static SpriteRenderer CreateMerchantVisual(Transform parent, string name, Sprite sprite,
            Vector3 position, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.position = position;
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private static Sprite[] CreateMerchantFrames(string path, string label, Vector2[] feet, float pixelsPerUnit)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null || texture.width < 1000 || texture.height < 1000 ||
                texture.width % 2 != 0 || texture.height % 2 != 0)
                throw new InvalidOperationException("Missing or resized merchant pose atlas: " + path);

            int width = texture.width / 2;
            int height = texture.height / 2;
            var frames = new Sprite[feet.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                var rect = new Rect(i % 2 * width, (1 - i / 2) * height, width, height);
                var pivot = new Vector2(feet[i].x / width, 1f - feet[i].y / height);
                frames[i] = SaveMerchantSprite(label + "_" + i, texture, rect, pivot, pixelsPerUnit);
            }
            return frames;
        }

        private static Sprite CreateForgeAnvil()
        {
            Texture2D texture = LoadReadableLobbyAtlas(ForgeAnvilPath);
            // The pivot marks the center of the anvil face.
            Rect rect = new Rect(0, 0, texture.width, texture.height);
            return SaveMerchantSprite("SmithAnvil", texture, rect, new Vector2(0.46f, 0.70f), texture.height / 0.88f);
        }

        private static void CreateForgeBackdropPatch(SpriteRenderer ground)
        {
            Texture2D source = LoadReadableLobbyAtlas(ForgePatchPath);
            const int side = 640;
            var plate = new Texture2D(side, side, TextureFormat.RGBA32, true)
            {
                name = "LobbyForgePlate",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float edgeX = Mathf.Min(x - 137f, 480f - x);
                float topY = side - 1 - y;
                float edgeY = Mathf.Min(topY - 154f, 598f - topY);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Min(edgeX, edgeY) / 30f);
                if (alpha <= 0f) continue;
                Color pixel = source.GetPixelBilinear((x + 0.5f) / side, (y + 0.5f) / side);
                pixel.a = alpha;
                pixels[y * side + x] = pixel;
            }
            plate.SetPixels32(pixels);
            plate.Apply();
            const string path = "Assets/Settings/LobbyForgePlate.asset";
            Texture2D asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(plate, path);
                asset = plate;
            }
            else
            {
                EditorUtility.CopySerialized(plate, asset);
                UnityEngine.Object.DestroyImmediate(plate);
                EditorUtility.SetDirty(asset);
            }

            // The clean plate was painted against this exact 640px cut of the backplate.
            Bounds floor = ground.bounds;
            float pixelsPerUnit = 6476f / floor.size.x;
            Vector3 position = new Vector3(floor.min.x + 2950f / pixelsPerUnit,
                floor.max.y - 1410f * floor.size.y / 3884f, ground.transform.position.z);
            Sprite sprite = SaveMerchantSprite("ForgePatch", asset,
                new Rect(0, 0, side, side), Vector2.one * 0.5f, pixelsPerUnit);
            CreateMerchantVisual(ground.transform.parent, "ForgeCleanPlate", sprite, position, ground.sortingOrder + 1);
        }

        private static Sprite SaveMerchantSprite(string label, Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit)
        {
            Sprite sprite = Sprite.Create(texture, rect, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = label;
            string path = "Assets/Settings/Lobby" + label + ".asset";
            Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(sprite, path);
                return sprite;
            }
            EditorUtility.CopySerialized(sprite, asset);
            UnityEngine.Object.DestroyImmediate(sprite);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static LobbyMerchantActivity AddMerchantActivity(GameObject merchant, Vector2 bubbleOffset,
            float firstCallDelay, Color accent, params string[] calls)
        {
            LobbyMerchantActivity activity = merchant.AddComponent<LobbyMerchantActivity>();
            var authoring = new SerializedObject(activity);
            authoring.FindProperty("bubbleOffset").vector2Value = bubbleOffset;
            authoring.FindProperty("firstCallDelay").floatValue = firstCallDelay;
            authoring.FindProperty("accent").colorValue = accent;
            SerializedProperty messages = authoring.FindProperty("calls");
            messages.arraySize = calls.Length;
            for (int i = 0; i < calls.Length; i++)
                messages.GetArrayElementAtIndex(i).stringValue = calls[i];
            authoring.ApplyModifiedPropertiesWithoutUndo();
            return activity;
        }
    }
}
