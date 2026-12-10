using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TopDownGame.Core;
using TopDownGame.Combat;
using TopDownGame.Enemies;
using TopDownGame.Enemies.Progression;
using TopDownGame.Player;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    public sealed class ThanhGiongHeroPlayModeTests
    {
        private GameObject player;
        private readonly List<GameObject> spawnedEnemies = new List<GameObject>();
        private readonly List<EnemyData> runtimeData = new List<EnemyData>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            PlayerPrefs.DeleteKey(GamePreferences.Key("TopDownGame.SelectedHero"));
            if (player != null)
            {
                Object.Destroy(player);
            }

            foreach (GameObject enemy in spawnedEnemies)
            {
                if (enemy != null)
                {
                    Object.Destroy(enemy);
                }
            }
            spawnedEnemies.Clear();

            foreach (EnemyData data in runtimeData)
            {
                if (data != null)
                {
                    Object.Destroy(data);
                }
            }
            runtimeData.Clear();

            foreach (ThanhGiongVfx vfx in Object.FindObjectsByType<ThanhGiongVfx>())
            {
                Object.Destroy(vfx.gameObject);
            }

            foreach (SonTinhVfx vfx in Object.FindObjectsByType<SonTinhVfx>())
            {
                Object.Destroy(vfx.gameObject);
            }

            foreach (AnDuongVuongVfx vfx in Object.FindObjectsByType<AnDuongVuongVfx>())
            {
                Object.Destroy(vfx.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator CavalryKitSweepsAdvancesRetreatsAndFinishes()
        {
            yield return VerifyKit(HeroCharacterId.ThanhGiong,
                new[] { 2.0f, 3.4f, 1.4f, 3.1f }, new[] { 0, 1, -1, 0 });
        }

        [UnityTest]
        public IEnumerator MountainKitControlsTheMarkedAreaAndGrantsGuard()
        {
            yield return VerifyKit(HeroCharacterId.SonTinh,
                new[] { 2.5f, 5.1f, 5.4f, 3.2f }, new[] { 0, 0, 0, 0 }, 0.45f);
        }

        [UnityTest]
        public IEnumerator CrossbowKitFiresAtRangeAndRetreatsBeforeThePiercingShot()
        {
            yield return VerifyKit(HeroCharacterId.AnDuongVuong,
                new[] { 5.6f, 4.8f, 2.0f, 7.4f }, new[] { 0, 0, -1, 0 });
        }

        [UnityTest]
        public IEnumerator RemovedHeroSaveLoadsForestWarriorAndCannotSelectRemovedId()
        {
            const int removedHeroId = 4;
            string key = GamePreferences.Key("TopDownGame.SelectedHero");
            PlayerPrefs.SetInt(key, removedHeroId);

            SetupTestPlayer("LegacyHeroSavePlayer", out _, out _, out _, out _, out _, out var hero);
            yield return null;

            Assert.That(hero.CurrentHero, Is.EqualTo(HeroCharacterId.ForestWarrior));
            Assert.That(PlayerPrefs.GetInt(key, -1),
                Is.EqualTo((int)HeroCharacterId.ForestWarrior));
            Assert.That(ThanhGiongHeroController.IsHeroUnlocked((HeroCharacterId)removedHeroId), Is.False);
            hero.SelectHero(HeroCharacterId.SonTinh, false);
            hero.SelectHero((HeroCharacterId)removedHeroId, false);
            Assert.That(hero.CurrentHero, Is.EqualTo(HeroCharacterId.SonTinh));
        }

        private IEnumerator VerifyKit(HeroCharacterId id, float[] hitDistances, int[] expectedMotion,
            float guard = 0f)
        {
            SetupTestPlayer("CombatKit" + id, out _, out Rigidbody2D body, out PlayerStats stats,
                out _, out _, out ThanhGiongHeroController hero);
            player.AddComponent<CircleCollider2D>().radius = 0.35f;
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            yield return null;
            hero.SelectHero(id, false);
            Vector2 origin = new Vector2(400f, 400f);

            for (int slot = 0; slot < 4; slot++)
            {
                body.position = origin;
                player.transform.position = origin;
                stats.RestoreFullMana();
                var target = SpawnDummyEnemy(origin + Vector2.right * hitDistances[slot], 5000f);
                var outside = SpawnDummyEnemy(origin + Vector2.left * 6f, 5000f);
                Vector2 aim = target.transform.position;
                Physics2D.SyncTransforms();

                float mana = stats.CurrentMana;
                float baseHp = target.CurrentHealth;
                Assert.That(hero.TryCastActiveHeroSkill(slot, aim, ~0), Is.True, $"{id} slot {slot}");
                Assert.That(hero.TryCastActiveHeroSkill((slot + 1) % 4, aim, ~0), Is.False,
                    "A new skill cannot overlap an active windup.");
                Assert.That(stats.CurrentMana, Is.EqualTo(mana - hero.GetActiveHeroSkillData(slot).ManaCost).Within(0.01f));
                Assert.That(hero.GetSlotCooldownRemaining(slot), Is.GreaterThan(0f));

                string poseAtlas = id == HeroCharacterId.ThanhGiong && slot > 0
                    ? "ThanhGiongChibiMounted" : id + "ChibiAction";
                bool showedAction = false;
                float deadline = Time.time + 1.5f;
                while (hero.IsExecutingSkill && Time.time < deadline)
                {
                    yield return null;
                    Sprite pose = movement.VisualRenderer.sprite;
                    if (pose != null && pose.texture.name == poseAtlas)
                        showedAction = true;
                }
                Assert.That(hero.IsExecutingSkill, Is.False);
                Assert.That(showedAction, Is.True, $"{id} slot {slot} never presented {poseAtlas}.");
                Assert.That(target.CurrentHealth, Is.LessThan(baseHp), $"{id} slot {slot}");
                Assert.That(outside.CurrentHealth, Is.EqualTo(5000f), $"{id} slot {slot} reached outside its footprint");

                float travel = body.position.x - origin.x;
                if (expectedMotion[slot] == 0)
                    Assert.That(travel, Is.EqualTo(0).Within(0.12f), $"{id} slot {slot}");
                else
                    Assert.That(travel * expectedMotion[slot], Is.GreaterThan(0.75f), $"{id} slot {slot}");

                if (slot == 3 && guard > 0f)
                {
                    PlayerHealth health = player.GetComponent<PlayerHealth>();
                    float before = health.CurrentHealth;
                    health.TakeDamage(new DamageInfo(100f, target.gameObject, body.position, Vector2.right,
                        ignoreArmor: true));
                    Assert.That(before - health.CurrentHealth, Is.EqualTo(100f * (1f - guard)).Within(0.08f));
                }
                Object.Destroy(target.gameObject);
                Object.Destroy(outside.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AllHeroesChargeFirstEnemyAndRerouteToNearestEnemyWhenOpponentDodges()
        {
            SetupTestPlayer("AllHeroesSmartAutoPlayer", out SpriteRenderer _, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager _, out ThanhGiongHeroController hero);

            CircleCollider2D playerCol = player.AddComponent<CircleCollider2D>();
            playerCol.radius = 0.42f;
            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            yield return null;

            HeroCharacterId[] allHeroes =
            {
                HeroCharacterId.ForestWarrior,
                HeroCharacterId.ThanhGiong,
                HeroCharacterId.SonTinh,
                HeroCharacterId.AnDuongVuong
            };

            foreach (HeroCharacterId heroId in allHeroes)
            {
                hero.SelectHero(heroId, false);
                typeof(PlayerCombat).GetField("hasDetectedEnemyOnce", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(combat, false);
                rb.position = new Vector2(400f, 400f);
                player.transform.position = new Vector3(400f, 400f, 0f);
                movement.CancelMovement();
                stats.RestoreFullMana();
                combat.SetAutoAttackEnabled(true);

                // 1. Encounter first enemy -> hero immediately locks on, charges in, and deals damage
                EnemyHealth primaryEnemy = SpawnDummyEnemy(new Vector2(406.5f, 400f), 5000f);
                float primaryHpInitial = primaryEnemy.CurrentHealth;
                Physics2D.SyncTransforms();

                float deadline = Time.time + 2.2f;
                while (Time.time < deadline && primaryEnemy.CurrentHealth >= primaryHpInitial &&
                       rb.position.x < 401.2f)
                {
                    yield return null;
                }

                Assert.That(combat.HasDetectedEnemyOnce, Is.True,
                    $"{heroId} must detect the first enemy in range.");
                Assert.That(rb.position.x > 400.6f || primaryEnemy.CurrentHealth < primaryHpInitial, Is.True,
                    $"{heroId} must charge in and attack upon encountering the first enemy.");

                // 2. Opponent dodges far away behind a wall while a nearby enemy appears ->
                //    hero detects the dodge, finds the nearby enemy, plans an obstacle-free route, and attacks it!
                GameObject obstacleWall = new GameObject("DodgeTestWall_" + heroId);
                obstacleWall.transform.position = new Vector3(rb.position.x + 2.2f, rb.position.y + 1.8f, 0f);
                obstacleWall.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 2.8f);
                spawnedEnemies.Add(obstacleWall);

                // Primary enemy dodges far away (18m east)
                Vector2 dodgedFarPos = rb.position + new Vector2(18f, 0f);
                primaryEnemy.GetComponent<Rigidbody2D>().position = dodgedFarPos;
                primaryEnemy.transform.position = new Vector3(dodgedFarPos.x, dodgedFarPos.y, 0f);

                // Nearby enemy behind/around the wall at ~4.6m northeast
                Vector2 nearbyPos = rb.position + new Vector2(4.4f, 2.0f);
                EnemyHealth nearbyEnemy = SpawnDummyEnemy(nearbyPos, 5000f);
                float nearbyHpBefore = nearbyEnemy.CurrentHealth;
                Physics2D.SyncTransforms();

                float retargetDeadline = Time.time + 3.0f;
                while (Time.time < retargetDeadline && nearbyEnemy.CurrentHealth >= nearbyHpBefore)
                {
                    yield return null;
                }

                Assert.That(combat.CurrentAutoTarget, Is.EqualTo(nearbyEnemy),
                    $"{heroId} must switch to the nearer enemy when the first opponent dodges away.");
                Assert.That(nearbyEnemy.CurrentHealth, Is.LessThan(nearbyHpBefore),
                    $"{heroId} must build a route around obstacles to the nearby enemy and continue attacking.");

                Object.Destroy(obstacleWall);
                Object.Destroy(primaryEnemy.gameObject);
                Object.Destroy(nearbyEnemy.gameObject);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AutoCombatRandomlyPicksOneNearbyEnemyAndCommitsWithoutOscillating()
        {
            SetupTestPlayer("SmartRandomCommitPlayer", out SpriteRenderer _, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager _, out ThanhGiongHeroController hero);

            CircleCollider2D playerCol = player.AddComponent<CircleCollider2D>();
            playerCol.radius = 0.42f;
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            hero.SelectHero(HeroCharacterId.ForestWarrior, false);
            yield return null;

            EnemyHealth northEnemy = SpawnDummyEnemy(new Vector2(400f, 404.2f), 5000f);
            EnemyHealth southEnemy = SpawnDummyEnemy(new Vector2(400f, 395.8f), 5000f);
            Physics2D.SyncTransforms();

            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            movement.CancelMovement();
            stats.RestoreFullMana();
            combat.SetAutoAttackEnabled(true);

            // Wait until character locks onto 1 target and charges toward it
            float lockDeadline = Time.time + 1.0f;
            while (Time.time < lockDeadline && combat.CurrentAutoTarget == null)
            {
                yield return null;
            }

            EnemyHealth lockedTarget = combat.CurrentAutoTarget;
            Assert.That(lockedTarget == northEnemy || lockedTarget == southEnemy, Is.True,
                "Auto-combat must pick one of the nearby enemies.");

            // Allow time to approach the target, slow into melee range, and complete the attack windup.
            float distanceToAttackRange = Mathf.Max(0f,
                Vector2.Distance(rb.position, lockedTarget.transform.position) - combat.ResolveEffectiveAutoAttackRange());
            int targetSwitches = 0;
            float observeUntil = Time.time + distanceToAttackRange / stats.MoveSpeed + 0.65f;
            while (Time.time < observeUntil)
            {
                if (combat.CurrentAutoTarget != null && combat.CurrentAutoTarget != lockedTarget)
                {
                    targetSwitches++;
                }
                yield return null;
            }

            Assert.That(targetSwitches, Is.EqualTo(0),
                "Character must commit to the chosen nearby enemy instead of oscillating up and down.");
            Assert.That(lockedTarget.CurrentHealth, Is.LessThan(5000f),
                "Character must charge in and damage the committed enemy.");

            Object.Destroy(northEnemy.gameObject);
            Object.Destroy(southEnemy.gameObject);
        }

        [UnityTest]
        public IEnumerator PiercingCrossbowBoltHitsTwoEnemiesAndStopsAtATileWall()
        {
            SetupTestPlayer("CrossbowLinePlayer", out _, out _, out _, out _, out _, out var hero);
            yield return null;
            hero.SelectHero(HeroCharacterId.AnDuongVuong, false);

            EnemyHealth front = SpawnDummyEnemy(new Vector2(402f, 400f), 1000f);
            EnemyHealth second = SpawnDummyEnemy(new Vector2(404f, 400f), 1000f);
            EnemyHealth behindWall = SpawnDummyEnemy(new Vector2(407f, 400f), 1000f);
            var wall = new GameObject("CrossbowTestWall", typeof(BoxCollider2D));
            wall.transform.position = new Vector2(405.5f, 400f);
            wall.GetComponent<BoxCollider2D>().size = new Vector2(0.16f, 4f);
            spawnedEnemies.Add(wall);
            yield return new WaitForFixedUpdate();
            float frontHealth = front.CurrentHealth;
            float secondHealth = second.CurrentHealth;
            float blockedHealth = behindWall.CurrentHealth;

            Assert.That(hero.TryCastAnDuongVuongSkill(2, new Vector2(402f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.55f);
            Assert.That(front.CurrentHealth, Is.LessThan(frontHealth));
            Assert.That(second.CurrentHealth, Is.LessThan(secondHealth));
            Assert.That(behindWall.CurrentHealth, Is.EqualTo(blockedHealth));
        }

        [UnityTest]
        public IEnumerator CrossbowFanReleasesThreeBoltsOnSeparateFrames()
        {
            SetupTestPlayer("CrossbowFanPlayer", out _, out _, out _, out _, out _, out var hero);
            yield return null;
            hero.SelectHero(HeroCharacterId.AnDuongVuong, false);

            var knownBolts = new HashSet<PlayerShot>();
            foreach (PlayerShot shot in Object.FindObjectsByType<PlayerShot>())
                knownBolts.Add(shot);

            float originalCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                Assert.That(hero.TryCastAnDuongVuongSkill(1, new Vector2(406f, 400f), ~0), Is.True);

                int left = 0, center = 0, right = 0;
                var releaseFrames = new HashSet<int>();
                for (int frame = 0; frame < 60 && left + center + right < 3; frame++)
                {
                    yield return null;
                    foreach (PlayerShot shot in Object.FindObjectsByType<PlayerShot>())
                    {
                        if (!knownBolts.Add(shot))
                            continue;

                        releaseFrames.Add(Time.frameCount);
                        float angle = Vector2.SignedAngle(Vector2.right, shot.Direction);
                        if (angle < -5f) left++;
                        else if (angle > 5f) right++;
                        else center++;
                    }
                }

                Assert.That(releaseFrames.Count, Is.EqualTo(3), "Each fan bolt should have its own release beat.");
                Assert.That(left, Is.EqualTo(1));
                Assert.That(center, Is.EqualTo(1));
                Assert.That(right, Is.EqualTo(1));
                yield return new WaitForSeconds(0.32f);
            }
            finally
            {
                Time.captureDeltaTime = originalCapture;
            }
        }

        [UnityTest]
        public IEnumerator MountainBoulderLandsAtTheMarkedPointAfterTheTargetMoves()
        {
            SetupTestPlayer("MountainBoulderPlayer", out _, out _, out _, out _, out _, out var hero);
            yield return null;
            hero.SelectHero(HeroCharacterId.SonTinh, false);

            var markedPoint = new Vector2(404f, 400f);
            EnemyHealth dodgingTarget = SpawnDummyEnemy(markedPoint, 1000f);
            Physics2D.SyncTransforms();
            float healthBefore = dodgingTarget.CurrentHealth;

            Assert.That(hero.TryCastSonTinhSkill(2, markedPoint, ~0), Is.True);
            dodgingTarget.GetComponent<Rigidbody2D>().position = new Vector2(404f, 403.8f);
            yield return new WaitForSeconds(0.25f);

            EnemyHealth lateArrival = SpawnDummyEnemy(markedPoint, 1000f);
            Physics2D.SyncTransforms();
            float arrivalHealth = lateArrival.CurrentHealth;
            yield return new WaitForSeconds(0.30f);

            Assert.That(dodgingTarget.CurrentHealth, Is.EqualTo(healthBefore));
            Assert.That(lateArrival.CurrentHealth, Is.LessThan(arrivalHealth));
        }

        [UnityTest]
        public IEnumerator NorthFacingHumanSignaturesUseTwoDirectionalActionPoses()
        {
            float originalCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                foreach (HeroCharacterId heroId in new[]
                {
                    HeroCharacterId.AnDuongVuong, HeroCharacterId.SonTinh, HeroCharacterId.ThanhGiong
                })
                {
                    SetupTestPlayer("NorthFacing" + heroId, out SpriteRenderer renderer,
                        out Rigidbody2D body, out _, out _, out _, out var hero);
                    yield return null;
                    hero.SelectHero(heroId, false);

                    Vector2 target = body.position + Vector2.up * 4f;
                    // Thánh Gióng's second slot now displays the directional mounted atlas.
                    int onFootSlot = heroId == HeroCharacterId.ThanhGiong ? 0 : 1;
                    Assert.That(hero.TryCastActiveHeroSkill(onFootSlot, target, ~0), Is.True, heroId.ToString());

                    var poses = new HashSet<Sprite>();
                    string expectedAtlas = heroId + "ChibiVertical";
                    for (int frame = 0; frame < 48 && poses.Count < 2; frame++)
                    {
                        yield return null;
                        if (renderer.sprite != null && renderer.sprite.texture.name == expectedAtlas)
                        {
                            Assert.That(renderer.sprite.name.EndsWith("_2") ||
                                renderer.sprite.name.EndsWith("_3"), Is.True, renderer.sprite.name);
                            poses.Add(renderer.sprite);
                        }
                    }

                    Assert.That(poses.Count, Is.EqualTo(2),
                        $"{heroId} should keep its north-facing windup and release poses.");
                    Object.Destroy(player);
                    player = null;
                    yield return null;
                }
            }
            finally
            {
                Time.captureDeltaTime = originalCapture;
            }
        }

        [UnityTest]
        public IEnumerator ReplacingTheHeroDuringChargeRestoresMovement()
        {
            SetupTestPlayer("ChargeCancellationPlayer", out _, out _, out _, out _, out _, out var hero);
            yield return null;
            hero.SelectHero(HeroCharacterId.ThanhGiong, false);
            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            Vector2 target = (Vector2)player.transform.position + Vector2.right * 6f;
            Assert.That(hero.TryCastThanhGiongSkill(1, target, ~0), Is.True);
            float takeoverDeadline = Time.realtimeSinceStartup + 0.75f;
            while (movement.enabled && hero.IsExecutingSkill && Time.realtimeSinceStartup < takeoverDeadline)
                yield return null;
            Assert.That(movement.enabled, Is.False, "The charge must have taken control of movement.");

            hero.SelectHero(HeroCharacterId.ForestWarrior, false);
            Assert.That(movement.enabled, Is.True);
            Assert.That(hero.IsExecutingSkill, Is.False);
            yield return new WaitForSeconds(0.1f);
            Assert.That(movement.enabled, Is.True);

            hero.SelectHero(HeroCharacterId.ThanhGiong, false);
            Assert.That(hero.GetSlotCooldownRemaining(1), Is.GreaterThan(0f),
                "Switching heroes must not reset a committed skill cooldown.");
            Assert.That(hero.TryCastThanhGiongSkill(1, target, ~0), Is.False);
        }

        [UnityTest]
        public IEnumerator AllHeroesAutoCastSkillsDuringAutoCombatIncludingMobileMode()
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            player = Object.Instantiate(prefab, new Vector3(400f, 400f, 0f), Quaternion.identity);
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            SkillManager skillManager = player.GetComponent<SkillManager>();
            ThanhGiongHeroController hero = player.GetComponent<ThanhGiongHeroController>();

            bool previousMobilePreview = MobileInputState.PreviewInEditor;
            try
            {
                yield return null;
                HeroCharacterId[] allHeroes =
                {
                    HeroCharacterId.ForestWarrior,
                    HeroCharacterId.ThanhGiong,
                    HeroCharacterId.SonTinh,
                    HeroCharacterId.AnDuongVuong
                };

                foreach (bool mobileMode in new[] { false, true })
                {
                    MobileInputState.PreviewInEditor = mobileMode;
                    foreach (HeroCharacterId heroId in allHeroes)
                    {
                        hero.SelectHero(heroId, false);
                        rb.position = new Vector2(400f, 400f);
                        player.transform.position = new Vector3(400f, 400f, 0f);
                        stats.RestoreFullMana();
                        combat.SetAutoAttackEnabled(true);

                        EnemyHealth enemy = SpawnDummyEnemy(new Vector2(402.2f, 400f), 5000f);
                        Physics2D.SyncTransforms();

                        bool sawSkillCast = false;
                        float deadline = Time.time + 1.5f;
                        while (Time.time < deadline)
                        {
                            if (skillManager.IsCasting ||
                                skillManager.GetCooldownRemaining(0) > 0f ||
                                skillManager.GetCooldownRemaining(1) > 0f ||
                                skillManager.GetCooldownRemaining(2) > 0f ||
                                skillManager.GetCooldownRemaining(3) > 0f)
                            {
                                sawSkillCast = true;
                                break;
                            }
                            yield return null;
                        }

                        Assert.That(sawSkillCast, Is.True,
                            $"{heroId} (mobile={mobileMode}) must automatically cast a skill during auto-combat.");

                        Object.Destroy(enemy.gameObject);
                        // Wait briefly for any active skill cast to finish before switching hero
                        float finishDeadline = Time.time + 1.5f;
                        while (Time.time < finishDeadline && skillManager.IsCasting)
                        {
                            yield return null;
                        }
                    }
                }
            }
            finally
            {
                MobileInputState.PreviewInEditor = previousMobilePreview;
            }
        }

        [UnityTest]
        public IEnumerator ManaDrainsGraduallyAfterSkillCastAndRegeneratesFasterThanDrain()
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            player = Object.Instantiate(prefab, new Vector3(400f, 400f, 0f), Quaternion.identity);
            PlayerStats stats = player.GetComponent<PlayerStats>();
            yield return null;

            Assert.That(stats.EffectiveManaRegeneration, Is.GreaterThan(stats.EffectiveManaDrainRate),
                "Mana regeneration rate must always be faster than the gradual mana drain rate.");

            GameObject canvasObj = new GameObject("ManaHudProbeCanvas", typeof(Canvas));
            TopDownGame.UI.GameplayHUD hud = canvasObj.AddComponent<TopDownGame.UI.GameplayHUD>();
            UnityEngine.UI.Slider manaSlider = new GameObject("ManaBarProbe", typeof(RectTransform), typeof(UnityEngine.UI.Slider)).GetComponent<UnityEngine.UI.Slider>();
            manaSlider.transform.SetParent(canvasObj.transform, false);
            typeof(TopDownGame.UI.GameplayHUD).GetField("manaBar", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(hud, manaSlider);
            yield return null;

            try
            {
                float initialMax = stats.MaxMana;
                Assert.That(manaSlider.value, Is.EqualTo(initialMax).Within(0.1f));

                // Spend a chunk of mana (simulating casting a skill)
                float spendAmount = 40f;
                Assert.That(stats.SpendMana(spendAmount), Is.True);
                yield return null;

                // Visual mana bar must decrease gradually rather than dropping by all 40 in one frame
                Assert.That(manaSlider.value, Is.LessThan(initialMax),
                    "Mana bar must begin draining after spending mana.");
                Assert.That(manaSlider.value, Is.GreaterThan(initialMax - spendAmount + 1f),
                    "Mana bar must drain gradually at a moderate rate instead of snapping down instantaneously.");
            }
            finally
            {
                Object.Destroy(canvasObj);
            }
        }

        [UnityTest]
        public IEnumerator AllHeroesWeaveNormalAttacksAndSkillsDuringAutoCombat()
        {
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.That(prefab, Is.Not.Null);
            player = Object.Instantiate(prefab, new Vector3(400f, 400f, 0f), Quaternion.identity);
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            PlayerStats stats = player.GetComponent<PlayerStats>();
            PlayerCombat combat = player.GetComponent<PlayerCombat>();
            SkillManager skillManager = player.GetComponent<SkillManager>();
            ThanhGiongHeroController hero = player.GetComponent<ThanhGiongHeroController>();

            yield return null;
            HeroCharacterId[] allHeroes =
            {
                HeroCharacterId.ForestWarrior,
                HeroCharacterId.ThanhGiong,
                HeroCharacterId.SonTinh,
                HeroCharacterId.AnDuongVuong
            };

            foreach (HeroCharacterId heroId in allHeroes)
            {
                hero.SelectHero(heroId, false);
                rb.position = new Vector2(400f, 400f);
                player.transform.position = new Vector3(400f, 400f, 0f);
                stats.RestoreFullMana();
                combat.SetAutoAttackEnabled(true);

                // Place enemy inside normal attack + skill range so both can weave
                EnemyHealth enemy = SpawnDummyEnemy(new Vector2(401.2f, 400f), 10000f);
                Physics2D.SyncTransforms();

                bool sawSkillCast = false;
                bool sawNormalAttack = false;
                float deadline = Time.time + 2.5f;
                while (Time.time < deadline && (!sawSkillCast || !sawNormalAttack))
                {
                    if (skillManager.IsCasting ||
                        skillManager.GetCooldownRemaining(0) > 0f ||
                        skillManager.GetCooldownRemaining(1) > 0f ||
                        skillManager.GetCooldownRemaining(2) > 0f ||
                        skillManager.GetCooldownRemaining(3) > 0f)
                    {
                        sawSkillCast = true;
                    }
                    if (combat.IsAttacking)
                    {
                        sawNormalAttack = true;
                    }
                    yield return null;
                }

                Assert.That(sawSkillCast, Is.True, $"{heroId} must cast skills during auto-combat.");
                Assert.That(sawNormalAttack, Is.True, $"{heroId} must also perform normal attacks during auto-combat.");

                Object.Destroy(enemy.gameObject);
                float finishDeadline = Time.time + 1.5f;
                while (Time.time < finishDeadline && (skillManager.IsCasting || combat.IsAttacking))
                {
                    yield return null;
                }
            }
        }

        private void SetupTestPlayer(string name, out SpriteRenderer sr, out Rigidbody2D rb,
            out PlayerStats stats, out PlayerCombat combat, out SkillManager skillManager, out ThanhGiongHeroController hero)
        {
            player = new GameObject(name);
            player.tag = "Player";
            player.transform.position = new Vector3(400f, 400f, 0f);
            sr = player.AddComponent<SpriteRenderer>();
            rb = player.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            stats = player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerCharacterAnimator>();
            combat = player.AddComponent<PlayerCombat>();
            combat.SetAutoAttackEnabled(false);
            player.AddComponent<SkillInventory>();
            skillManager = player.AddComponent<SkillManager>();
            hero = player.AddComponent<ThanhGiongHeroController>();
        }

        private EnemyHealth SpawnDummyEnemy(Vector2 position, float maxHp)
        {
            GameObject enemy = new GameObject("DummyEnemy");
            enemy.transform.position = position;
            CircleCollider2D col = enemy.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            Rigidbody2D body = enemy.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;

            EnemyData data = ScriptableObject.CreateInstance<EnemyData>();
            runtimeData.Add(data);
            typeof(EnemyData).GetField("maxHealth", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(data, maxHp);

            EnemyRuntimeProfile profile = enemy.AddComponent<EnemyRuntimeProfile>();
            profile.Configure(data, 1, EnemyVariant.Normal);
            EnemyHealth health = enemy.AddComponent<EnemyHealth>();
            health.ResetForSpawn(data, profile);

            spawnedEnemies.Add(enemy);
            return health;
        }
    }
}
