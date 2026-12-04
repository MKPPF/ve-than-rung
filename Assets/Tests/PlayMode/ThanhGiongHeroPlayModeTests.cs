using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TopDownGame.Core;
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

            foreach (KoalaokeVfx vfx in Object.FindObjectsByType<KoalaokeVfx>())
            {
                Object.Destroy(vfx.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator ThanhGiongExecutesAllFiveIronSwordIronHorseAndBambooMoves()
        {
            SetupTestPlayer("ThanhGiongTestPlayer", out SpriteRenderer sr, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager skillManager, out ThanhGiongHeroController hero);

            yield return null;

            hero.SelectHero(HeroCharacterId.ThanhGiong, false);
            Assert.That(hero.IsThanhGiongActive, Is.True);
            Assert.That(skillManager.GetSkillData(0).DisplayName, Is.EqualTo("Kiếm Sắt Chiến Mã"));
            Assert.That(skillManager.GetSkillData(1).DisplayName, Is.EqualTo("Tre Ngà Quật Địch"));
            Assert.That(skillManager.GetSkillData(2).DisplayName, Is.EqualTo("Thần Mã Quật Tre 360°"));
            Assert.That(skillManager.GetSkillData(3).DisplayName, Is.EqualTo("Thiết Mã Càn Lướt"));

            yield return null;
            Assert.That(sr.sprite, Is.Not.Null);
            Assert.That(sr.sprite.texture.name, Does.Contain("ThanhGiong_Hero"));

            // 1. Move 0 (Normal Attack): Iron Sword
            EnemyHealth frontEnemy = SpawnDummyEnemy(new Vector2(401.4f, 400f), 2000f);
            float hpBefore = frontEnemy.CurrentHealth;
            MethodInfo attackRoutine = typeof(PlayerCombat).GetMethod("AttackRoutine",
                BindingFlags.Instance | BindingFlags.NonPublic);
            yield return player.GetComponent<MonoBehaviour>().StartCoroutine(
                (IEnumerator)attackRoutine.Invoke(combat, new object[] { Vector2.right, false }));
            Assert.That(frontEnemy.CurrentHealth, Is.LessThan(hpBefore),
                "Normal attack with Iron Sword must damage enemies in front.");

            // 2. Move 1 (Q - Slot 0): Iron Sword + Iron Horse
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth horseSwordTarget = SpawnDummyEnemy(new Vector2(402.8f, 400f), 2000f);
            hpBefore = horseSwordTarget.CurrentHealth;
            Assert.That(hero.TryCastThanhGiongSkill(0, new Vector2(403f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.45f);
            Assert.That(horseSwordTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 1 (Iron Sword + Iron Horse) must lunge and cleave enemies ahead.");

            // 3. Move 2 (E - Slot 1): Single Bamboo Smash
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth bambooSmashTarget = SpawnDummyEnemy(new Vector2(403.5f, 400f), 2000f);
            hpBefore = bambooSmashTarget.CurrentHealth;
            Assert.That(hero.TryCastThanhGiongSkill(1, new Vector2(404f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.45f);
            Assert.That(bambooSmashTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 2 (Single Bamboo Smash) must hit enemies along the forward line.");

            // 4. Move 3 (R - Slot 2): 360-degree Mounted Bamboo Bundle Spin
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth northEnemy = SpawnDummyEnemy(new Vector2(400f, 402.2f), 2000f);
            EnemyHealth westEnemy = SpawnDummyEnemy(new Vector2(397.8f, 400f), 2000f);
            float northBefore = northEnemy.CurrentHealth;
            float westBefore = westEnemy.CurrentHealth;
            Assert.That(hero.TryCastThanhGiongSkill(2, null, ~0), Is.True);
            yield return new WaitForSeconds(1.5f);
            Assert.That(northEnemy.CurrentHealth, Is.LessThan(northBefore),
                "Skill 3 (360° Mounted Bamboo Spin) must hit enemies to the north.");
            Assert.That(westEnemy.CurrentHealth, Is.LessThan(westBefore),
                "Skill 3 (360° Mounted Bamboo Spin) must hit enemies behind/west (360 degrees).");

            // 5. Move 4 (F - Slot 3): Iron Horse + Bamboo Bundle Charge
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth chargeEnemy = SpawnDummyEnemy(new Vector2(403.2f, 400f), 2000f);
            hpBefore = chargeEnemy.CurrentHealth;
            float startX = rb.position.x;
            Assert.That(hero.TryCastThanhGiongSkill(3, new Vector2(406f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.55f);
            Assert.That(rb.position.x, Is.GreaterThan(startX + 3.5f),
                "Skill 4 (Iron Horse + Bamboo Bundle Charge) must charge a long distance forward.");
            Assert.That(chargeEnemy.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 4 must sweep and damage enemies along the charge path.");
        }

        [UnityTest]
        public IEnumerator SonTinhExecutesNormalAttackAndAllFourMountainSkills()
        {
            SetupTestPlayer("SonTinhTestPlayer", out SpriteRenderer sr, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager skillManager, out ThanhGiongHeroController hero);

            yield return null;

            hero.SelectHero(HeroCharacterId.SonTinh, false);
            Assert.That(hero.IsSonTinhActive, Is.True);
            Assert.That(skillManager.GetSkillData(0).DisplayName, Is.EqualTo("Ném Đại Thạch"));
            Assert.That(skillManager.GetSkillData(1).DisplayName, Is.EqualTo("Dâng Núi Trấn Địch"));
            Assert.That(skillManager.GetSkillData(2).DisplayName, Is.EqualTo("Đấm Đất Dựng Núi"));
            Assert.That(skillManager.GetSkillData(3).DisplayName, Is.EqualTo("Bát Phương Quần Sơn"));

            yield return null;
            Assert.That(sr.sprite, Is.Not.Null);
            Assert.That(sr.sprite.texture.name, Does.Contain("SonTinh_Hero"));

            // 1. Normal Attack: Stone Fist Strike
            EnemyHealth meleeTarget = SpawnDummyEnemy(new Vector2(401.5f, 400f), 2000f);
            float hpBefore = meleeTarget.CurrentHealth;
            MethodInfo attackRoutine = typeof(PlayerCombat).GetMethod("AttackRoutine",
                BindingFlags.Instance | BindingFlags.NonPublic);
            yield return player.GetComponent<MonoBehaviour>().StartCoroutine(
                (IEnumerator)attackRoutine.Invoke(combat, new object[] { Vector2.right, false }));
            Assert.That(meleeTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Son Tinh normal attack must damage enemies in front.");
            Object.Destroy(meleeTarget.gameObject);

            // 2. Skill 1 (Q - Slot 0): Throw Giant Boulder at Enemy
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth boulderEnemy = SpawnDummyEnemy(new Vector2(404.2f, 400f), 2000f);
            hpBefore = boulderEnemy.CurrentHealth;
            Assert.That(hero.TryCastSonTinhSkill(0, new Vector2(404.2f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.50f);
            Assert.That(boulderEnemy.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 1 (Q - Nem Dai Thach) must hurl giant boulder and damage the target enemy.");
            Object.Destroy(boulderEnemy.gameObject);

            // 3. Skill 2 (E - Slot 1): Skyward Upturned Palms -> Raise Mountain at Enemy Area
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth zoneEnemyA = SpawnDummyEnemy(new Vector2(404.6f, 402.2f), 2000f);
            EnemyHealth zoneEnemyB = SpawnDummyEnemy(new Vector2(405.1f, 401.8f), 2000f);
            float hpA = zoneEnemyA.CurrentHealth;
            float hpB = zoneEnemyB.CurrentHealth;
            Assert.That(hero.TryCastSonTinhSkill(1, null, ~0), Is.True);
            yield return new WaitForSeconds(0.58f);
            Assert.That(zoneEnemyA.CurrentHealth, Is.LessThan(hpA),
                "Skill 2 (E - Dang Nui Tran Dich) must automatically raise a mountain at the enemy cluster.");
            Assert.That(zoneEnemyB.CurrentHealth, Is.LessThan(hpB),
                "Skill 2 AoE mountain eruption must hit nearby enemies in that zone.");
            Object.Destroy(zoneEnemyA.gameObject);
            Object.Destroy(zoneEnemyB.gameObject);

            // 4. Skill 3 (R - Slot 2): Slam Ground -> Cascading Mountain Ridges Forward
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth nearRidgeEnemy = SpawnDummyEnemy(new Vector2(402.4f, 400f), 2000f);
            EnemyHealth farRidgeEnemy = SpawnDummyEnemy(new Vector2(405.8f, 400f), 2000f);
            float nearBefore = nearRidgeEnemy.CurrentHealth;
            float farBefore = farRidgeEnemy.CurrentHealth;
            Assert.That(hero.TryCastSonTinhSkill(2, new Vector2(406f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.68f);
            Assert.That(nearRidgeEnemy.CurrentHealth, Is.LessThan(nearBefore),
                "Skill 3 (R - Dam Dat Dung Nui) must hit enemies near the start of the advancing mountain chain.");
            Assert.That(farRidgeEnemy.CurrentHealth, Is.LessThan(farBefore),
                "Skill 3 advancing mountain chain must progress forward and hit distant enemies.");
            Object.Destroy(nearRidgeEnemy.gameObject);
            Object.Destroy(farRidgeEnemy.gameObject);

            // 5. Skill 4 (F - Slot 3): Skyward Upturned Palms -> 360° Surrounding Mountains
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth surroundNorth = SpawnDummyEnemy(new Vector2(400f, 402.6f), 2000f);
            EnemyHealth surroundSouth = SpawnDummyEnemy(new Vector2(400f, 397.4f), 2000f);
            EnemyHealth surroundEast = SpawnDummyEnemy(new Vector2(402.6f, 400f), 2000f);
            EnemyHealth surroundWest = SpawnDummyEnemy(new Vector2(397.4f, 400f), 2000f);
            float nBefore = surroundNorth.CurrentHealth;
            float sBefore = surroundSouth.CurrentHealth;
            float eBefore = surroundEast.CurrentHealth;
            float wBefore = surroundWest.CurrentHealth;

            Assert.That(hero.TryCastSonTinhSkill(3, null, ~0), Is.True);
            yield return new WaitForSeconds(1.05f);
            Assert.That(surroundNorth.CurrentHealth, Is.LessThan(nBefore), "Skill 4 (F) must hit North enemy.");
            Assert.That(surroundSouth.CurrentHealth, Is.LessThan(sBefore), "Skill 4 (F) must hit South enemy.");
            Assert.That(surroundEast.CurrentHealth, Is.LessThan(eBefore), "Skill 4 (F) must hit East enemy.");
            Assert.That(surroundWest.CurrentHealth, Is.LessThan(wBefore), "Skill 4 (F) must hit West enemy.");
        }

        [UnityTest]
        public IEnumerator AnDuongVuongExecutesNormalAttackAndAllFourNoThanSkills()
        {
            SetupTestPlayer("AnDuongVuongTestPlayer", out SpriteRenderer sr, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager skillManager, out ThanhGiongHeroController hero);

            yield return null;

            hero.SelectHero(HeroCharacterId.AnDuongVuong, false);
            Assert.That(hero.IsAnDuongVuongActive, Is.True);
            Assert.That(skillManager.GetSkillData(0).DisplayName, Is.EqualTo("Nhất Tiễn Thấu Giáp"));
            Assert.That(skillManager.GetSkillData(1).DisplayName, Is.EqualTo("Tam Tiễn Tề Phát"));
            Assert.That(skillManager.GetSkillData(2).DisplayName, Is.EqualTo("Hô Thiên Giáng Tiễn"));
            Assert.That(skillManager.GetSkillData(3).DisplayName, Is.EqualTo("Thiên Tru Thần Tiễn"));

            yield return null;
            Assert.That(sr.sprite, Is.Not.Null);
            Assert.That(sr.sprite.texture.name, Does.Contain("AnDuongVuong_Hero"));

            // 1. Normal Attack: Bronze Arrow from No Than Lien Chau
            EnemyHealth rangedTarget = SpawnDummyEnemy(new Vector2(404.0f, 400f), 2000f);
            float hpBefore = rangedTarget.CurrentHealth;
            MethodInfo attackRoutine = typeof(PlayerCombat).GetMethod("AttackRoutine",
                BindingFlags.Instance | BindingFlags.NonPublic);
            yield return player.GetComponent<MonoBehaviour>().StartCoroutine(
                (IEnumerator)attackRoutine.Invoke(combat, new object[] { Vector2.right, false }));
            Assert.That(rangedTarget.CurrentHealth, Is.LessThan(hpBefore),
                "An Duong Vuong normal arrow attack must damage enemies at long range.");
            Object.Destroy(rangedTarget.gameObject);

            // 2. Skill 1 (Q - Slot 0): Nhat Tien Thau Giap (Single Piercing Bronze Arrow)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth singleArrowTarget = SpawnDummyEnemy(new Vector2(405.5f, 400f), 2000f);
            hpBefore = singleArrowTarget.CurrentHealth;
            Assert.That(hero.TryCastAnDuongVuongSkill(0, new Vector2(405.5f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.40f);
            Assert.That(singleArrowTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 1 (Q - Nhat Tien Thau Giap) must shoot 1 piercing arrow and damage target enemy.");
            Object.Destroy(singleArrowTarget.gameObject);

            // 3. Skill 2 (E - Slot 1): Tam Tien Te Phat (3 Arrows Spread in 3 Directions)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth tripleArrowTarget = SpawnDummyEnemy(new Vector2(404.5f, 401.5f), 2000f);
            hpBefore = tripleArrowTarget.CurrentHealth;
            Assert.That(hero.TryCastAnDuongVuongSkill(1, new Vector2(404.5f, 401.5f), ~0), Is.True);
            yield return new WaitForSeconds(0.40f);
            Assert.That(tripleArrowTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 2 (E - Tam Tien Te Phat) must shoot 3 spread arrows and damage enemies in the forward cone.");
            Object.Destroy(tripleArrowTarget.gameObject);

            // 4. Skill 3 (R - Slot 2): Ho Thien Giang Tien (Frontal Arrow Rain)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth rainTarget = SpawnDummyEnemy(new Vector2(404.0f, 400f), 2000f);
            hpBefore = rainTarget.CurrentHealth;
            Assert.That(hero.TryCastAnDuongVuongSkill(2, new Vector2(404.0f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.70f);
            Assert.That(rainTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 3 (R - Ho Thien Giang Tien) must call arrow rain down on frontal enemy area.");
            Object.Destroy(rainTarget.gameObject);

            // 5. Skill 4 (F - Slot 3): Thien Tru Than Tien (Long-Range Celestial Strike, longer cooldown)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth longRangeTarget = SpawnDummyEnemy(new Vector2(408.0f, 400f), 2000f);
            hpBefore = longRangeTarget.CurrentHealth;
            Assert.That(hero.GetAnDuongVuongSkillData(3).Cooldown, Is.GreaterThan(10f),
                "Skill 4 (F) must have a longer cooldown as requested.");
            Assert.That(hero.TryCastAnDuongVuongSkill(3, new Vector2(408.0f, 400f), ~0), Is.True);
            yield return new WaitForSeconds(0.85f);
            Assert.That(longRangeTarget.CurrentHealth, Is.LessThan(hpBefore),
                "Skill 4 (F - Thien Tru Than Tien) must bombard distant enemy from afar.");
            Object.Destroy(longRangeTarget.gameObject);
        }

        [UnityTest]
        public IEnumerator KoalaokeExecutesNormalAttackAndAllFourMicrophoneSkillsAndAutoCombatMovesToEnemy()
        {
            SetupTestPlayer("KoalaokeTestPlayer", out SpriteRenderer sr, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat combat, out SkillManager skillManager, out ThanhGiongHeroController hero);

            yield return null;

            hero.SelectHero(HeroCharacterId.Koalaoke, false);
            Assert.That(hero.IsKoalaokeActive, Is.True);
            Assert.That(skillManager.GetSkillData(0).DisplayName, Is.EqualTo("Micro Tát Bát Phương"));
            Assert.That(skillManager.GetSkillData(1).DisplayName, Is.EqualTo("Khúc Ca Vang Vọng"));
            Assert.That(skillManager.GetSkillData(2).DisplayName, Is.EqualTo("Tốc Biến Du Kích"));
            Assert.That(skillManager.GetSkillData(3).DisplayName, Is.EqualTo("Bầy Koala Hộ Vệ"));

            yield return null;
            Assert.That(sr.sprite, Is.Not.Null);
            Assert.That(sr.sprite.texture.name, Does.Contain("Koalaoke_Hero"));

            // 1. Skill 1 (Q - Slot 0): Micro Tat Bat Phuong (360-degree Omni Mic Slap)
            stats.RestoreFullMana();
            EnemyHealth eastEnemy = SpawnDummyEnemy(new Vector2(402.2f, 400f), 2000f);
            EnemyHealth westEnemy = SpawnDummyEnemy(new Vector2(397.8f, 400f), 2000f);
            float eastBefore = eastEnemy.CurrentHealth;
            float westBefore = westEnemy.CurrentHealth;
            Assert.That(hero.TryCastKoalaokeSkill(0, null, ~0), Is.True);
            yield return new WaitForSeconds(0.35f);
            Assert.That(eastEnemy.CurrentHealth, Is.LessThan(eastBefore), "Q must slap enemies to the east.");
            Assert.That(westEnemy.CurrentHealth, Is.LessThan(westBefore), "Q must slap enemies to the west (all directions).");
            Object.Destroy(eastEnemy.gameObject);
            Object.Destroy(westEnemy.gameObject);

            // 2. Skill 2 (E - Slot 1): Khuc Ca Vang Vong (Echoing Singing Sound Waves)
            stats.RestoreFullMana();
            EnemyHealth northEnemy = SpawnDummyEnemy(new Vector2(400f, 403.2f), 2000f);
            float northBefore = northEnemy.CurrentHealth;
            Assert.That(hero.TryCastKoalaokeSkill(1, null, ~0), Is.True);
            yield return new WaitForSeconds(0.55f);
            Assert.That(northEnemy.CurrentHealth, Is.LessThan(northBefore), "E must damage enemies with multi-directional sound waves.");
            Object.Destroy(northEnemy.gameObject);

            // 3. Skill 3 (R - Slot 2): Toc Bien Du Kich (Guerrilla Teleport Blitz across huge radius)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth blitzEnemyA = SpawnDummyEnemy(new Vector2(406.0f, 402.0f), 2000f);
            EnemyHealth blitzEnemyB = SpawnDummyEnemy(new Vector2(414.0f, 396.0f), 2000f);
            float hpA = blitzEnemyA.CurrentHealth;
            float hpB = blitzEnemyB.CurrentHealth;
            Assert.That(hero.TryCastKoalaokeSkill(2, null, ~0), Is.True);
            yield return new WaitForSeconds(0.45f);
            Assert.That(blitzEnemyA.CurrentHealth, Is.LessThan(hpA), "R must teleport to and strike enemy A.");
            Assert.That(blitzEnemyB.CurrentHealth, Is.LessThan(hpB), "R must teleport across huge radius to enemy B's coordinate and strike it.");
            Assert.That(Vector2.Distance(player.transform.position, new Vector2(414.0f, 396.0f)), Is.LessThan(2.0f),
                "Koalaoke should arrive at the final enemy coordinate after teleport blitz.");
            Object.Destroy(blitzEnemyA.gameObject);
            Object.Destroy(blitzEnemyB.gameObject);

            // 4. Skill 4 (F - Slot 3): Bay Koala Ho Ve (Baby Koala Flock protecting and pushing enemies far away with 2x damage)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            EnemyHealth pushTarget = SpawnDummyEnemy(new Vector2(401.8f, 400f), 2000f);
            float pushHpBefore = pushTarget.CurrentHealth;
            float distBefore = Vector2.Distance(player.transform.position, pushTarget.transform.position);
            Assert.That(hero.TryCastKoalaokeSkill(3, null, ~0), Is.True);
            yield return new WaitForSeconds(0.65f);
            Assert.That(pushTarget.CurrentHealth, Is.LessThan(pushHpBefore), "F must deal double damage to enemies.");
            Assert.That(Vector2.Distance(player.transform.position, pushTarget.transform.position), Is.GreaterThan(distBefore + 1.5f),
                "F must push enemies far away from the main character.");
            Object.Destroy(pushTarget.gameObject);

            // 5. Auto-Combat Auto-Move Gated by First Enemy Detection
            typeof(PlayerCombat).GetField("hasDetectedEnemyOnce", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(combat, false);
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();

            // Far enemy at 12m (outside initial 7m detection radius): should NOT auto-move before first detection
            EnemyHealth farEnemy = SpawnDummyEnemy(new Vector2(412.0f, 400f), 2000f);
            combat.SetAutoAttackEnabled(true);
            yield return new WaitForSeconds(0.45f);
            Assert.That(combat.HasDetectedEnemyOnce, Is.False);
            Assert.That(rb.position.x, Is.EqualTo(400f).Within(0.05f),
                "Before detecting an enemy for the first time, character must NOT auto-move.");

            // Once an enemy enters initial detection range (<= 7m), HasDetectedEnemyOnce unlocks auto-movement!
            EnemyHealth firstDetectedEnemy = SpawnDummyEnemy(new Vector2(406.0f, 400f), 2000f);
            yield return new WaitForSeconds(0.95f);
            Assert.That(combat.HasDetectedEnemyOnce, Is.True, "Detecting an enemy for the first time unlocks auto-move.");
            Assert.That(rb.position.x, Is.GreaterThan(401.0f),
                "After first enemy detection, auto-combat must move the character toward enemies.");
            Object.Destroy(firstDetectedEnemy.gameObject);
            Object.Destroy(farEnemy.gameObject);

            // 6. Auto-Combat Obstacle Avoidance (navigates around a solid wall blocking direct path)
            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();
            GameObject blockerWall = new GameObject("AutoMoveBlockerWall");
            blockerWall.transform.position = new Vector3(402.5f, 400f, 0f);
            blockerWall.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 3.0f);
            EnemyHealth walledEnemy = SpawnDummyEnemy(new Vector2(405.5f, 400f), 2000f);
            Physics2D.SyncTransforms();

            float startY = rb.position.y;
            yield return new WaitForSeconds(1.0f);
            Assert.That(Mathf.Abs(rb.position.y - startY), Is.GreaterThan(0.45f),
                "Auto-combat steering must dodge sideways around the solid wall instead of getting stuck.");
            Object.Destroy(blockerWall);
            Object.Destroy(walledEnemy.gameObject);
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
                HeroCharacterId.AnDuongVuong,
                HeroCharacterId.Koalaoke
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

            // Observe for 0.85s: character must stay committed to that same target without oscillating up & down
            int targetSwitches = 0;
            float observeUntil = Time.time + 0.85f;
            while (Time.time < observeUntil)
            {
                if (combat.CurrentAutoTarget != null && combat.CurrentAutoTarget != lockedTarget)
                {
                    targetSwitches++;
                    lockedTarget = combat.CurrentAutoTarget;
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
        public IEnumerator KoalaokeTeleportBlitzHandlesMidSkillEnemyDeathWithoutIndexOutOfRange()
        {
            SetupTestPlayer("KoalaokeBlitzSafetyPlayer", out SpriteRenderer _, out Rigidbody2D rb,
                out PlayerStats stats, out PlayerCombat _, out SkillManager _, out ThanhGiongHeroController hero);

            hero.SelectHero(HeroCharacterId.Koalaoke, false);
            yield return null;

            rb.position = new Vector2(400f, 400f);
            player.transform.position = new Vector3(400f, 400f, 0f);
            stats.RestoreFullMana();

            // First target dies in 1 hit (low HP), second target is further away
            EnemyHealth lowHpFirst = SpawnDummyEnemy(new Vector2(402.0f, 400f), 10f);
            EnemyHealth sturdySecond = SpawnDummyEnemy(new Vector2(406.0f, 400f), 5000f);
            EnemyHealth sturdyThird = SpawnDummyEnemy(new Vector2(410.0f, 400f), 5000f);
            Physics2D.SyncTransforms();

            Assert.That(hero.TryCastKoalaokeSkill(2, null, ~0), Is.True);
            yield return null;

            // Kill an enemy mid-blitz to ensure RemoveAt does not shift indices out of range
            Object.Destroy(sturdySecond.gameObject);
            yield return new WaitForSeconds(0.45f);

            Assert.That(lowHpFirst == null || !lowHpFirst.IsAlive, Is.True);
            Assert.That(sturdyThird.CurrentHealth, Is.LessThan(5000f),
                "Koalaoke must safely finish teleporting to remaining live targets without IndexOutOfRangeException.");
            Assert.That(hero.IsExecutingSkill, Is.False);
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
