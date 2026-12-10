using TopDownGame.Maps;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.UI;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.EditorTools
{
    public static partial class TopDownGameBuilder
    {
        private const string TravelHorsePath = CharacterArtRoot + "/TravelHorse.png";
        private const string LisaPortraitPath = CharacterArtRoot + "/LisaMerchant.png";
        private const string ServiceAtlasPath = PropsArtRoot + "/LobbyServiceStalls.png";
        private const string LisaGoodsAtlasPath = PropsArtRoot + "/LisaGoodsAtlas.png";
        private const string LisaMineralsAtlasPath = PropsArtRoot + "/LisaMineralsAtlas.png";

        private static void ConfigurePlayerServices(GameObject player)
        {
            PlayerMount mount = player.AddComponent<PlayerMount>();
            Set(mount, "mountSprite", AssetDatabase.LoadAssetAtPath<Sprite>(TravelHorsePath));
            player.AddComponent<PlayerPotion>();
        }

        private static void CreateLobbyServices(Canvas canvas)
        {
            LobbyServicesUI services = canvas.gameObject.AddComponent<LobbyServicesUI>();
            Set(services, "travelMountSprite", AssetDatabase.LoadAssetAtPath<Sprite>(TravelHorsePath));
            Sprite lisa = AssetDatabase.LoadAssetAtPath<Sprite>(LisaPortraitPath);
            if (lisa == null)
                throw new System.InvalidOperationException("Lisa's merchant sprite is missing: " + LisaPortraitPath);
            Set(services, "potionMerchantSprite", lisa);
            SetArray(services, "goodsIcons", CreateLisaGoodsIcons());

            Texture2D atlas = LoadReadableLobbyAtlas(ServiceAtlasPath);
            Color32[] pixels = atlas.GetPixels32();
            Transform merchant = CreateServiceStation(services, "PotionMerchant", "GIAN HÀNG LISA",
                new Vector2(-6.85f, 1.42f), new Color(1f, 0.79f, 0.51f), lisa);
            Transform merchantVisual = merchant.Find("Appearance");
            merchantVisual.GetComponent<SpriteRenderer>().sortingOrder = 12;
            ConfigureLisaActivity(merchant, merchantVisual.GetComponent<SpriteRenderer>());
            CreateSpriteProp("PotionStall", merchant, CreateLobbyServiceSprite(atlas, pixels, 0, "PotionStall"),
                merchant.position + new Vector3(-0.85f, 0.14f, 0f), 1.35f, 11, false);
            CreateLisaCustomers();
            CreateServiceStation(services, "RewardWheel", "VÒNG QUAY LISA",
                new Vector2(-5.33f, 1.97f), new Color(1f, 0.86f, 0.45f),
                CreateLobbyServiceSprite(atlas, pixels, 1, "RewardWheelStall"), rewardWheel: true);
            CreateServiceStation(services, "MountStable", "TRẠM NGỰA",
                new Vector2(6.35f, -1.73f), new Color(0.68f, 0.93f, 0.72f),
                CreateLobbyServiceSprite(atlas, pixels, 2, "MountStableStall"), mountStable: true);
        }

        private static Sprite CreateLobbyServiceSprite(Texture2D atlas, Color32[] pixels, int column, string name)
        {
            int left = column * atlas.width / 3;
            int right = (column + 1) * atlas.width / 3;
            return CreateLobbyAtlasSprite(atlas, pixels, new RectInt(left, 0, right - left, atlas.height),
                new Vector2(0.5f, 0.12f), 1.35f, name);
        }

        private static Sprite[] CreateLisaGoodsIcons()
        {
            Texture2D atlas = LoadReadableLobbyAtlas(LisaGoodsAtlasPath);
            Color32[] pixels = atlas.GetPixels32();
            Texture2D minerals = LoadReadableLobbyAtlas(LisaMineralsAtlasPath);
            Color32[] mineralPixels = minerals.GetPixels32();
            var goods = LobbyGoods.Catalog;
            var icons = new Sprite[goods.Count];
            for (int i = 0; i < icons.Length; i++)
            {
                string name = "Good" + goods[i].Id;
                icons[i] = goods[i].IsMaterial
                    ? CreateLisaAtlasCell(minerals, mineralPixels, i - LobbyGoods.ConsumableCount, 3, name)
                    : CreateLisaAtlasCell(atlas, pixels, i, 2, name);
            }
            return icons;
        }

        private static Sprite CreateLisaAtlasCell(Texture2D atlas, Color32[] pixels, int index, int columns, string name)
        {
            int column = index % columns;
            int row = 1 - index / columns;
            var cell = new RectInt(column * atlas.width / columns, row * atlas.height / 2,
                atlas.width / columns, atlas.height / 2);
            return CreateLobbyAtlasSprite(atlas, pixels, cell, Vector2.one * 0.5f, 1f, name);
        }

        private static void CreateLisaCustomers()
        {
            var customers = new GameObject("LisaCustomers_Generated");
            CreateLisaCustomer(customers.transform, "Khách mua pha lê", new Vector2[]
            {
                new(-6.62f, -1.72f), new(-7.45f, -1.19f), new(-7.60f, -0.36f),
                new(-6.72f, -0.37f), new(-6.80f, 0.66f), new(-6.48f, 0.11f), new(-6.47f, -0.84f)
            }, new Color(0.42f, 0.58f, 0.68f), 3, 0.35f);
            CreateLisaCustomer(customers.transform, "Khách mua lương khô", new Vector2[]
            {
                new(-3.57f, 0.03f), new(-4.61f, 0.82f), new(-5.61f, 0.57f),
                new(-6.04f, 0.66f), new(-6.17f, 1.20f), new(-5.68f, 1.18f), new(-4.60f, 1.41f)
            }, new Color(0.76f, 0.56f, 0.31f), 4, 2.05f);
        }

        private static void CreateLisaCustomer(Transform parent, string name, Vector2[] route, Color cloth,
            int palette, float delay)
        {
            LobbyVisitor visitor = CreateLobbyWalker(parent, name, route, cloth, palette, 0.86f, delay, 0f);
            // Pause on approach and at the till, with brief stops at the turns.
            var movement = new SerializedObject(visitor);
            var stops = movement.FindProperty("stopDurations");
            float[] durations = { 1.15f, 0.07f, 1.5f, 0.07f, 1.55f, 0.07f, 0.07f };
            stops.arraySize = durations.Length;
            for (int i = 0; i < durations.Length; i++) stops.GetArrayElementAtIndex(i).floatValue = durations[i];
            movement.ApplyModifiedPropertiesWithoutUndo();
            var customer = visitor.gameObject.AddComponent<LobbyShopCustomer>();
            Set(customer, "browseStop", 2);
            Set(customer, "checkoutStop", 4);
        }

        private static Texture2D LoadReadableLobbyAtlas(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                ?? throw new System.InvalidOperationException("Lobby artwork is missing: " + path);
        }

        private static Sprite CreateLobbyAtlasSprite(Texture2D atlas, Color32[] pixels, RectInt cell,
            Vector2 pivot, float worldHeight, string name)
        {
            int left = cell.xMax, right = cell.xMin, bottom = cell.yMax, top = cell.yMin;
            for (int y = cell.yMin; y < cell.yMax; y++)
            for (int x = cell.xMin; x < cell.xMax; x++)
            {
                if (pixels[y * atlas.width + x].a < 12) continue;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
                bottom = Mathf.Min(bottom, y);
                top = Mathf.Max(top, y);
            }
            if (left >= right || bottom >= top)
                throw new System.InvalidOperationException("Lobby service texture has an empty cell: " + name);
            Rect rect = new Rect(left, bottom, right - left + 1, top - bottom + 1);
            Sprite generated = Sprite.Create(atlas, rect, pivot,
                rect.height / worldHeight, 0, SpriteMeshType.FullRect);
            generated.name = name;
            string path = "Assets/Settings/Lobby" + name + ".asset";
            Sprite asset = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(generated, path);
                return generated;
            }

            EditorUtility.CopySerialized(generated, asset);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Transform CreateServiceStation(LobbyServicesUI services, string name, string title,
            Vector2 position, Color accent, Sprite sprite, bool rewardWheel = false, bool mountStable = false)
        {
            GameObject station = new GameObject(name);
            station.transform.position = position;
            GameObject visual = new GameObject("Appearance");
            visual.transform.SetParent(station.transform, false);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 11;
            CircleCollider2D interaction = station.AddComponent<CircleCollider2D>();
            interaction.radius = 0.56f;
            interaction.isTrigger = true;
            LobbyServiceStation controller = station.AddComponent<LobbyServiceStation>();
            Set(controller, "services", services);
            Set(controller, "rewardWheel", rewardWheel);
            Set(controller, "mountStable", mountStable);
            CreateLobbyStationLabel(station.transform, name + "Sign", title, accent, 1.58f);
            return station.transform;
        }
    }
}
