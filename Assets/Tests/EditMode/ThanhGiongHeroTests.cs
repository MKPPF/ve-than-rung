using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Save;
using TopDownGame.Skills;
using TopDownGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.EditMode
{
    public sealed class ThanhGiongHeroTests
    {
        [UnityTest]
        public IEnumerator ContinuingInTheSecondPlaySessionRestoresTheSavedHeroSprite()
        {
            Assert.That(GamePreferences.IsAutomatedTestRun, Is.True);
            bool oldOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            EnterPlayModeOptions oldOptions = EditorSettings.enterPlayModeOptions;
            const string saveKey = "TopDownGame.Tests.Progress.v1";
            string[] saveKeys = { saveKey, saveKey + ".Backup", saveKey + ".Unreadable" };
            string[] oldSaves = saveKeys.Select(key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null).ToArray();
            const string heroKey = "TopDownGame.Tests.SelectedHero";
            bool hadHero = PlayerPrefs.HasKey(heroKey);
            int oldHero = PlayerPrefs.GetInt(heroKey);
            const string demoVariable = "TOPDOWN_DEMO_UNLOCK_HEROES";
            string previousDemo = System.Environment.GetEnvironmentVariable(demoVariable);

            try
            {
                System.Environment.SetEnvironmentVariable(demoVariable, null);
                EditorSettings.enterPlayModeOptionsEnabled = true;
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;

                yield return new EnterPlayMode();
                var progress = GameProgressManager.Instance;
                progress.BeginNewGame();
                progress.CompleteTutorial();
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.False);
                Assert.That(ProgressSnapshot.TryDeserialize(PlayerPrefs.GetString(saveKey), out var oldCampaign), Is.True);
                oldCampaign.selectedHero = (int)HeroCharacterId.SonTinh;
                string legacyJson = JsonUtility.ToJson(oldCampaign).Replace(",\"legacyStarterHero\":0", string.Empty);
                Assert.That(legacyJson, Does.Not.Contain("legacyStarterHero"));
                PlayerPrefs.SetString(saveKey, legacyJson);
                Assert.That(progress.LoadProgress(), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.True);
                yield return ContinueIntoLobbyAndCheckSonTinh(1);
                var hero = GameObject.FindWithTag("Player").GetComponent<ThanhGiongHeroController>();
                hero.SelectHero(HeroCharacterId.ForestWarrior);
                progress.CaptureActivePlayer();
                Assert.That(progress.LoadProgress(), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.True);
                hero.SelectHero(HeroCharacterId.SonTinh);
                progress.CaptureActivePlayer();
                yield return new ExitPlayMode();

                yield return new EnterPlayMode();
                yield return ContinueIntoLobbyAndCheckSonTinh(2);
                progress = GameProgressManager.Instance;
                progress.BeginNewGame(HeroCharacterId.AnDuongVuong);
                Assert.That(ThanhGiongHeroController.LoadSavedHero(), Is.EqualTo(HeroCharacterId.ForestWarrior));
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.False);

                System.Environment.SetEnvironmentVariable(demoVariable, "1");
                progress.BeginNewGame(HeroCharacterId.AnDuongVuong);
                Assert.That(ThanhGiongHeroController.LoadSavedHero(), Is.EqualTo(HeroCharacterId.AnDuongVuong));
                System.Environment.SetEnvironmentVariable(demoVariable, null);
                Assert.That(progress.LoadProgress(), Is.True);
                Assert.That(ThanhGiongHeroController.LoadSavedHero(), Is.EqualTo(HeroCharacterId.ForestWarrior));
                progress.UnlockRegion("BossMap01");
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.ThanhGiong), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.AnDuongVuong), Is.False);
                progress.MarkBossDefeated("forest_guardian");
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.AnDuongVuong), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.False);
                progress.UnlockRegion("CaveMap01");
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.SonTinh), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked(HeroCharacterId.AnDuongVuong), Is.True);
                yield return new ExitPlayMode();
            }
            finally
            {
                System.Environment.SetEnvironmentVariable(demoVariable, previousDemo);
                EditorSettings.enterPlayModeOptions = oldOptions;
                EditorSettings.enterPlayModeOptionsEnabled = oldOptionsEnabled;
                for (int i = 0; i < saveKeys.Length; i++)
                {
                    if (oldSaves[i] == null) PlayerPrefs.DeleteKey(saveKeys[i]);
                    else PlayerPrefs.SetString(saveKeys[i], oldSaves[i]);
                }
                if (hadHero) PlayerPrefs.SetInt(heroKey, oldHero);
                else PlayerPrefs.DeleteKey(heroKey);
                PlayerPrefs.Save();
            }
        }

        private static IEnumerator ContinueIntoLobbyAndCheckSonTinh(int session)
        {
            AsyncOperation loadMenu = SceneManager.LoadSceneAsync("MainMenu");
            while (!loadMenu.isDone)
                yield return null;
            yield return null;
            MainMenuController menu = Object.FindAnyObjectByType<MainMenuController>();
            Assert.That(menu, Is.Not.Null, $"Session {session} did not load MainMenu.");
            menu.ContinueGame();
            float deadline = Time.realtimeSinceStartup + 12f;
            while (SceneManager.GetActiveScene().name != "Lobby" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Lobby"));
            yield return null;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Assert.That(player.GetComponent<ThanhGiongHeroController>().CurrentHero, Is.EqualTo(HeroCharacterId.SonTinh));
            SpriteRenderer renderer = player.GetComponent<PlayerMovement>().VisualRenderer;
            Assert.That(renderer.enabled, Is.True);
            Assert.That(renderer.sprite != null, Is.True, $"Session {session}: the saved hero has no live sprite.");
            Assert.That(renderer.sprite.texture.name, Is.EqualTo("SonTinhChibiWalk"));
        }

        [TestCase(HeroCharacterId.AnDuongVuong)]
        [TestCase(HeroCharacterId.SonTinh)]
        [TestCase(HeroCharacterId.ThanhGiong)]
        public void ChibiIdleMatchesTheOriginalVisibleHeightAndHasSolidColor(HeroCharacterId hero)
        {
            const int cellSize = 128;
            string path = $"Assets/Art/Generated/Characters/Resources/HumanHeroes/{hero}ChibiWalk.png";
            Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.That(imported, Is.Not.Null);
            Assert.That(imported.width, Is.EqualTo(cellSize * 16));
            Assert.That(imported.height, Is.EqualTo(cellSize * 13));
            Assert.That(imported.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(imported.mipmapCount, Is.EqualTo(1));

            const string originalPath = "Assets/Art/Generated/Characters/PlayerV2/Idle_00.png";
            Sprite original = AssetDatabase.LoadAssetAtPath<Sprite>(originalPath);
            Assert.That(original, Is.Not.Null);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(decoded.LoadImage(File.ReadAllBytes(originalPath)), Is.True);
                Vector2Int originalExtents = VisibleVerticalExtents(decoded.GetPixels32(), decoded.width,
                    0, decoded.width, decoded.height, out _);
                float originalHeight = (originalExtents.y - originalExtents.x + 1) / original.pixelsPerUnit;

                Assert.That(decoded.LoadImage(File.ReadAllBytes(path)), Is.True);
                Color32[] pixels = decoded.GetPixels32();
                for (int direction = 0; direction < 3; direction++)
                {
                    Vector2Int extents = VisibleVerticalExtents(pixels, decoded.width, direction * cellSize,
                        cellSize, cellSize,
                        out float opaqueShare);
                    int height = extents.y - extents.x + 1;
                    Assert.That(height / 72f, Is.EqualTo(originalHeight).Within(0.04f), $"Direction {direction}");
                    Assert.That(extents.x, Is.EqualTo(18), "All rest poses share the same sole line.");
                    Assert.That(opaqueShare, Is.GreaterThanOrEqualTo(0.98f), "The figure must be opaque.");
                }
            }
            finally
            {
                Object.DestroyImmediate(decoded);
            }
        }

        private static Vector2Int VisibleVerticalExtents(Color32[] pixels, int stride, int left, int width, int height,
            out float opaqueShare)
        {
            int lowest = height;
            int highest = -1;
            int visible = 0;
            int opaque = 0;
            for (int y = 0; y < height; y++)
            {
                int row = y * stride + left;
                for (int x = 0; x < width; x++)
                {
                    byte alpha = pixels[row + x].a;
                    if (alpha <= 8)
                        continue;

                    visible++;
                    if (alpha == byte.MaxValue)
                        opaque++;
                    lowest = Mathf.Min(lowest, y);
                    highest = y;
                }
            }

            Assert.That(visible, Is.GreaterThan(0));
            opaqueShare = (float)opaque / visible;
            return new Vector2Int(lowest, highest);
        }

        [Test]
        public void NewGameStartsWithForestWarriorUnlessDemoUnlockIsExplicitlyEnabled()
        {
            const string variable = "TOPDOWN_DEMO_UNLOCK_HEROES";
            string previous = System.Environment.GetEnvironmentVariable(variable);
            try
            {
                System.Environment.SetEnvironmentVariable(variable, null);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.ForestWarrior), Is.True);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.ThanhGiong), Is.False);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.SonTinh), Is.False);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.AnDuongVuong), Is.False);

                System.Environment.SetEnvironmentVariable(variable, "1");
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.ThanhGiong), Is.True);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.SonTinh), Is.True);
                Assert.That(ThanhGiongHeroController.CanStartNewGameWith(HeroCharacterId.AnDuongVuong), Is.True);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked((HeroCharacterId)4), Is.False);
                Assert.That(ThanhGiongHeroController.IsHeroUnlocked((HeroCharacterId)5), Is.False);
            }
            finally
            {
                System.Environment.SetEnvironmentVariable(variable, previous);
            }
        }

        [TestCase(4)]
        [TestCase(5)]
        public void RetiredHeroSelectionReturnsToForestWarrior(int retiredHeroId)
        {
            Assert.That(System.Enum.GetValues(typeof(HeroCharacterId)).Length, Is.EqualTo(4));
            Assert.That((int)HeroCharacterId.ForestWarrior, Is.EqualTo(0));
            Assert.That((int)HeroCharacterId.ThanhGiong, Is.EqualTo(1));
            Assert.That((int)HeroCharacterId.SonTinh, Is.EqualTo(2));
            Assert.That((int)HeroCharacterId.AnDuongVuong, Is.EqualTo(3));

            string key = GamePreferences.Key("TopDownGame.SelectedHero");
            bool hadSelection = PlayerPrefs.HasKey(key);
            int oldSelection = PlayerPrefs.GetInt(key);
            try
            {
                PlayerPrefs.SetInt(key, retiredHeroId);
                Assert.That(ThanhGiongHeroController.LoadSavedHero(), Is.EqualTo(HeroCharacterId.ForestWarrior));
                Assert.That(PlayerPrefs.GetInt(key), Is.EqualTo((int)HeroCharacterId.ForestWarrior));
            }
            finally
            {
                if (hadSelection)
                    PlayerPrefs.SetInt(key, oldSelection);
                else
                    PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void RetiredHeroSavePreservesCampaignAndOtherSkillLevels()
        {
            var saved = new ProgressSnapshot
            {
                selectedHero = 4,
                currentMap = "CaveMap01",
                currentHealth = 75,
                maxHealth = 120,
                currentMana = 50,
                gold = 412,
                baseDamage = 23,
                armor = 8,
                cooldownRate = 1,
                potentialInitialized = true,
                tutorialInitialized = true,
                equippedSkills = new[] { "Fireball", "KOA_Skill_1", "SwordSpin", "Shield" }
            };
            saved.ownedSkills.Add(new GameProgressManager.SkillProgress { skillId = "KOA_Skill_1", level = 4 });
            saved.ownedSkills.Add(new GameProgressManager.SkillProgress { skillId = "ADV_Skill_1", level = 3 });
            saved.ownedSkills.Add(new GameProgressManager.SkillProgress { skillId = "Fireball", level = 2 });
            saved.items.Add("SampleItem");

            Assert.That(ProgressSnapshot.TryDeserialize(JsonUtility.ToJson(saved), out ProgressSnapshot restored), Is.True);
            Assert.That(restored.needsMigration, Is.True);
            Assert.That(restored.selectedHero, Is.EqualTo((int)HeroCharacterId.ForestWarrior));
            Assert.That(restored.currentMap, Is.EqualTo(saved.currentMap));
            Assert.That(restored.gold, Is.EqualTo(saved.gold));
            Assert.That(restored.items, Is.EqualTo(saved.items));
            Assert.That(restored.ownedSkills.Select(skill => skill.skillId), Is.EqualTo(new[] { "ADV_Skill_1", "Fireball" }));
            Assert.That(restored.ownedSkills.Select(skill => skill.level), Is.EqualTo(new[] { 3, 2 }));
            Assert.That(restored.equippedSkills, Is.EqualTo(new[] { "Fireball", "", "SwordSpin", "Shield" }));
        }

        [Test]
        public void AnDuongVuongVisualFactoryGeneratesAllPosesCrossbowArrowsAndSkillIcons()
        {
            foreach (AnDuongVuongPose pose in System.Enum.GetValues(typeof(AnDuongVuongPose)))
            {
                for (int stride = 0; stride < 4; stride++)
                {
                    Sprite sp = AnDuongVuongVisualFactory.GetHeroSprite(stride, pose);
                    Assert.That(sp, Is.Not.Null, $"Pose {pose} frame {stride}");
                }
            }

            Assert.That(AnDuongVuongVisualFactory.GetBronzeArrowSprite(), Is.Not.Null);
            Assert.That(AnDuongVuongVisualFactory.GetCrossbowSprite(), Is.Not.Null);
            for (int v = 0; v < 3; v++)
            {
                Assert.That(AnDuongVuongVisualFactory.GetArrowRainSprite(v), Is.Not.Null, "Arrow rain variant " + v);
            }
            Assert.That(AnDuongVuongVisualFactory.GetDongSonAuraRingSprite(), Is.Not.Null);
            Assert.That(AnDuongVuongVisualFactory.GetHeroPortraitSprite(), Is.Not.Null);

            for (int slot = 0; slot < 4; slot++)
            {
                Sprite icon = AnDuongVuongVisualFactory.GetSkillIcon(slot);
                Assert.That(icon, Is.Not.Null, "An Duong Vuong Skill Slot " + slot);
            }
        }

        [Test]
        public void ThanhGiongVisualFactoryGeneratesMountedHeroWeaponsAndSkillIcons()
        {
            for (int stride = 0; stride < 4; stride++)
            {
                Assert.That(ThanhGiongVisualFactory.GetMountedHeroSprite(stride, false, false), Is.Not.Null);
                Assert.That(ThanhGiongVisualFactory.GetMountedHeroSprite(stride, true, false), Is.Not.Null);
                Assert.That(ThanhGiongVisualFactory.GetMountedHeroSprite(stride, false, true), Is.Not.Null);
            }

            Assert.That(ThanhGiongVisualFactory.GetIronSwordSprite(), Is.Not.Null);
            Assert.That(ThanhGiongVisualFactory.GetSingleBambooSprite(), Is.Not.Null);
            Assert.That(ThanhGiongVisualFactory.GetBambooBundleSprite(), Is.Not.Null);
            Assert.That(ThanhGiongVisualFactory.GetHeroPortraitSprite(), Is.Not.Null);
            for (int slot = 0; slot < 4; slot++)
            {
                Sprite icon = ThanhGiongVisualFactory.GetSkillIcon(slot);
                Assert.That(icon, Is.Not.Null, "Slot " + slot);
            }
        }

        [Test]
        public void SonTinhVisualFactoryGeneratesAllPosesBoulderMountainsAndSkillIcons()
        {
            foreach (SonTinhPose pose in System.Enum.GetValues(typeof(SonTinhPose)))
            {
                for (int stride = 0; stride < 4; stride++)
                {
                    Sprite sp = SonTinhVisualFactory.GetHeroSprite(stride, pose);
                    Assert.That(sp, Is.Not.Null, $"Pose {pose} frame {stride}");
                }
            }

            Assert.That(SonTinhVisualFactory.GetGiantBoulderSprite(), Is.Not.Null);
            for (int v = 0; v < 3; v++)
            {
                Assert.That(SonTinhVisualFactory.GetMountainPeakSprite(v), Is.Not.Null, "Mountain variant " + v);
            }
            Assert.That(SonTinhVisualFactory.GetEarthFissureSprite(), Is.Not.Null);
            Assert.That(SonTinhVisualFactory.GetRockShardSprite(), Is.Not.Null);
            Assert.That(SonTinhVisualFactory.GetShockwaveRingSprite(), Is.Not.Null);
            Assert.That(SonTinhVisualFactory.GetHeroPortraitSprite(), Is.Not.Null);

            for (int slot = 0; slot < 4; slot++)
            {
                Sprite icon = SonTinhVisualFactory.GetSkillIcon(slot);
                Assert.That(icon, Is.Not.Null, "Son Tinh Skill Slot " + slot);
            }
        }

        [Test]
        public void PlayerPrefabAndLobbySceneIncludeThanhGiongAndSonTinhHeroSystem()
        {
            GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Player/Player.prefab");
            Assert.That(playerPrefab, Is.Not.Null);
            ThanhGiongHeroController hero = playerPrefab.GetComponent<ThanhGiongHeroController>();
            Assert.That(hero, Is.Not.Null);

            string[] expectedThanhGiongNames =
            {
                "Tre Ngà Phá Thế",
                "Thiết Mã Phá Tuyến",
                "Hồi Mã Phản Kích",
                "Hỏa Kỵ Trấn Trận"
            };
            for (int i = 0; i < 4; i++)
            {
                SkillData skill = hero.GetThanhGiongSkillData(i);
                Assert.That(skill, Is.Not.Null);
                Assert.That(skill.DisplayName, Is.EqualTo(expectedThanhGiongNames[i]));
                Assert.That(skill.Icon, Is.Not.Null);
            }

            string[] expectedSonTinhNames =
            {
                "Thạch Quyền Chấn Địa",
                "Trụ Đá Khóa Chân",
                "Đại Thạch Hội Tụ",
                "Sơn Thành Hộ Thân"
            };
            for (int i = 0; i < 4; i++)
            {
                SkillData skill = hero.GetSonTinhSkillData(i);
                Assert.That(skill, Is.Not.Null);
                Assert.That(skill.DisplayName, Is.EqualTo(expectedSonTinhNames[i]));
                Assert.That(skill.Icon, Is.Not.Null);
            }

            string[] expectedAnDuongVuongNames =
            {
                "Liên Châu Song Tiễn",
                "Tam Tiễn Khóa Lối",
                "Thoái Bộ Phản Tiễn",
                "Thiên Tiễn Định Thành"
            };
            for (int i = 0; i < 4; i++)
            {
                SkillData skill = hero.GetAnDuongVuongSkillData(i);
                Assert.That(skill, Is.Not.Null);
                Assert.That(skill.DisplayName, Is.EqualTo(expectedAnDuongVuongNames[i]));
                Assert.That(skill.Icon, Is.Not.Null);
            }

            Scene lobby = EditorSceneManager.OpenScene("Assets/Scenes/Lobby.unity", OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = lobby.GetRootGameObjects();
                HeroSelectionStation station = roots
                    .SelectMany(r => r.GetComponentsInChildren<HeroSelectionStation>(true))
                    .SingleOrDefault();
                HeroSelectionUI selectionUI = roots
                    .SelectMany(r => r.GetComponentsInChildren<HeroSelectionUI>(true))
                    .SingleOrDefault();
                Assert.That(station, Is.Not.Null, "Lobby must contain HeroSelectionStation.");
                Assert.That(station.GetComponent<Collider2D>().isTrigger, Is.True);
                Assert.That(selectionUI, Is.Not.Null, "Lobby must contain HeroSelectionUI.");
            }
            finally
            {
                if (SceneManager.sceneCount > 1)
                {
                    EditorSceneManager.CloseScene(lobby, true);
                }
            }
        }

        [TestCase("MainMenu", typeof(MainMenuController))]
        [TestCase("Lobby", typeof(HeroSelectionUI))]
        public void HeroPickerSerializesOriginalForestWarriorPortrait(string sceneName, System.Type controllerType)
        {
            Sprite original = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Generated/Characters/PlayerV2/Idle_00.png");
            Assert.That(original, Is.Not.Null);
            string path = $"Assets/Scenes/{sceneName}.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool sessionScene = scene.isLoaded;
            if (!sessionScene)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Component controller = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren(controllerType, true)).Single();
                using var serialized = new SerializedObject(controller);
                Object portrait = serialized.FindProperty("forestWarriorPortrait").objectReferenceValue;
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(original, out string originalGuid,
                    out long originalFileId), Is.True);
                Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(portrait, out string portraitGuid,
                    out long portraitFileId), Is.True);
                Assert.That(portraitGuid, Is.EqualTo(originalGuid));
                Assert.That(portraitFileId, Is.EqualTo(originalFileId));
            }
            finally
            {
                if (!sessionScene)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SkillEquipmentUIDisplaysCorrectFourSkillsForEachHero()
        {
            GameObject player = new GameObject("TestPlayer");
            GameObject canvasObj = new GameObject("TestCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            GameObject hud = new GameObject("HUD");
            hud.transform.SetParent(canvas.transform, false);

            try
            {
                player.tag = "Player";
                PlayerStats stats = player.AddComponent<PlayerStats>();
                stats.AddGold(1000);
                SkillInventory inventory = player.AddComponent<SkillInventory>();
                SkillManager manager = player.AddComponent<SkillManager>();

                string[] guids = AssetDatabase.FindAssets("t:SkillData", new[] { "Assets/ScriptableObjects/Skills" });
                SkillData[] allSkills = guids.Select(g => AssetDatabase.LoadAssetAtPath<SkillData>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
                typeof(SkillManager).GetField("skillDatabase", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.SetValue(manager, allSkills);

                ThanhGiongHeroController heroController = player.AddComponent<ThanhGiongHeroController>();
                SkillEquipmentUI ui = hud.AddComponent<SkillEquipmentUI>();

                var method = typeof(SkillEquipmentUI).GetMethod("ResolveSkillData",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);

                // 1. Forest Warrior
                heroController.SelectHero(HeroCharacterId.ForestWarrior, false);
                ui.Open();
                Assert.That(ui.IsOpen, Is.True);

                SkillData fwQ = (SkillData)method.Invoke(ui, new object[] { "Fireball", 0 });
                Assert.That(fwQ, Is.Not.Null);
                Assert.That(fwQ.DisplayName, Is.EqualTo("Cầu Lửa"));
                ui.Close();

                // 2. Thanh Giong
                heroController.SelectHero(HeroCharacterId.ThanhGiong, false);
                ui.Open();
                SkillData tgQ = (SkillData)method.Invoke(ui, new object[] { "ThanhGiong_0", 0 });
                SkillData tgE = (SkillData)method.Invoke(ui, new object[] { "ThanhGiong_1", 1 });
                SkillData tgR = (SkillData)method.Invoke(ui, new object[] { "ThanhGiong_2", 2 });
                SkillData tgF = (SkillData)method.Invoke(ui, new object[] { "ThanhGiong_3", 3 });

                Assert.That(tgQ, Is.Not.Null);
                Assert.That(tgQ.DisplayName, Is.EqualTo("Tre Ngà Phá Thế"));
                Assert.That(tgE.DisplayName, Is.EqualTo("Thiết Mã Phá Tuyến"));
                Assert.That(tgR.DisplayName, Is.EqualTo("Hồi Mã Phản Kích"));
                Assert.That(tgF.DisplayName, Is.EqualTo("Hỏa Kỵ Trấn Trận"));
                ui.Close();

                // 3. Son Tinh
                heroController.SelectHero(HeroCharacterId.SonTinh, false);
                ui.Open();
                SkillData stQ = (SkillData)method.Invoke(ui, new object[] { "SonTinh_0", 0 });
                SkillData stE = (SkillData)method.Invoke(ui, new object[] { "SonTinh_1", 1 });
                SkillData stR = (SkillData)method.Invoke(ui, new object[] { "SonTinh_2", 2 });
                SkillData stF = (SkillData)method.Invoke(ui, new object[] { "SonTinh_3", 3 });

                Assert.That(stQ, Is.Not.Null);
                Assert.That(stQ.DisplayName, Is.EqualTo("Thạch Quyền Chấn Địa"));
                Assert.That(stE.DisplayName, Is.EqualTo("Trụ Đá Khóa Chân"));
                Assert.That(stR.DisplayName, Is.EqualTo("Đại Thạch Hội Tụ"));
                Assert.That(stF.DisplayName, Is.EqualTo("Sơn Thành Hộ Thân"));
                ui.Close();

                // 4. An Duong Vuong
                heroController.SelectHero(HeroCharacterId.AnDuongVuong, false);
                ui.Open();
                SkillData advQ = (SkillData)method.Invoke(ui, new object[] { "AnDuongVuong_0", 0 });
                SkillData advE = (SkillData)method.Invoke(ui, new object[] { "AnDuongVuong_1", 1 });
                SkillData advR = (SkillData)method.Invoke(ui, new object[] { "AnDuongVuong_2", 2 });
                SkillData advF = (SkillData)method.Invoke(ui, new object[] { "AnDuongVuong_3", 3 });

                Assert.That(advQ, Is.Not.Null);
                Assert.That(advQ.DisplayName, Is.EqualTo("Liên Châu Song Tiễn"));
                Assert.That(advE.DisplayName, Is.EqualTo("Tam Tiễn Khóa Lối"));
                Assert.That(advR.DisplayName, Is.EqualTo("Thoái Bộ Phản Tiễn"));
                Assert.That(advF.DisplayName, Is.EqualTo("Thiên Tiễn Định Thành"));
                ui.Close();

            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(canvasObj);
            }
        }
    }
}
