#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using TopDownGame.Core;
using TopDownGame.Player;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    /// <summary>Captures the real prefab at a fixed presentation rate so timing changes can be compared visually.</summary>
    public sealed class PlayerWalkContinuityTests
    {
        private GameObject player, cameraObject;
        private RenderTexture target;
        private float oldCapture;
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        [UnityTest]
        public IEnumerator SmoothWalkDoesNotInsertIdleAndReturnsToNeutralAtRest()
        {
            oldCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60;
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab"));
            player.name = "SmoothStatePlayerProbe";
            player.transform.position = new Vector3(40,40);
            player.GetComponent<PlayerCombat>().SetAutoAttackEnabled(false);
            var movement = player.GetComponent<PlayerMovement>();
            var animator = player.GetComponent<PlayerCharacterAnimator>();
            yield return null;
            var hero = player.GetComponent<ThanhGiongHeroController>();
            hero.SelectHero(HeroCharacterId.SonTinh, false);
            Assert.That(movement.VisualRenderer.sprite.name, Does.StartWith("SonTinh"));
            hero.SelectHero(HeroCharacterId.ForestWarrior, false);
            Sprite idle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Generated/Characters/PlayerV2/Idle_00.png");
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle),
                "Switching back to Forest Warrior must restore the original playable sprite.");
            Vector2 start = player.GetComponent<Rigidbody2D>().position;
            movement.TrySetClickDestination(start + Vector2.up * 2);
            yield return new WaitForSeconds(0.12f);
            int samples = 0;
            while (movement.IsFollowingClickPath)
            {
                yield return null;
                Assert.That(movement.VisualRenderer.sprite, Is.Not.SameAs(idle),
                    "No front-facing idle flash during continuous up movement.");
                Assert.That(samples++, Is.LessThan(180));
            }
            yield return new WaitForSeconds(0.2f);
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle),
                "Stopping must restore the original neutral pose.");
            Assert.That(player.GetComponent<Rigidbody2D>().position.y, Is.EqualTo(start.y + 2).Within(0.01));
            float stopPhase = animator.PresentedGaitPhase;
            yield return new WaitForSeconds(0.2f);
            Assert.That(animator.PresentedGaitPhase, Is.EqualTo(stopPhase).Within(0.0001), "Rest must not keep walking.");
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle), "The idle pose must stay still.");
            movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.left);
            yield return new WaitForSeconds(0.15f);
            Assert.That(movement.VisualRenderer.flipX, Is.True);
            Assert.That(animator.IsWalking, Is.True);
            while (movement.IsFollowingClickPath) yield return null;
            yield return new WaitForSeconds(0.2f);
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle));
            movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.right * 0.5f);
            yield return new WaitForSeconds(0.45f);
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle));
            Assert.That(movement.VisualRenderer.flipX, Is.False);
            movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.down * 0.5f);
            yield return new WaitForSeconds(0.45f);
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle));
            Assert.That(animator.IsWalking, Is.False);
        }

        [UnityTest]
        public IEnumerator HeroGaitsShareCadenceAndReachTheSameClickGoal()
        {
            oldCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            HeroCharacterId[] heroes =
            {
                HeroCharacterId.ForestWarrior,
                HeroCharacterId.AnDuongVuong,
                HeroCharacterId.SonTinh,
                HeroCharacterId.ThanhGiong
            };
            var peakSpeeds = new Dictionary<HeroCharacterId, float>();
            var previousHeroesPoses = new HashSet<Sprite>();

            foreach (HeroCharacterId heroId in heroes)
            {
                player = Object.Instantiate(prefab, new Vector3(40f, 40f), Quaternion.identity);
                var body = player.GetComponent<Rigidbody2D>();
                var movement = player.GetComponent<PlayerMovement>();
                var animator = player.GetComponent<PlayerCharacterAnimator>();
                var hero = player.GetComponent<ThanhGiongHeroController>();
                player.GetComponent<PlayerCombat>().SetAutoAttackEnabled(false);
                yield return null;
                hero.SelectHero(heroId, false);

                const float Travel = 4f;
                float startPhase = movement.GaitPhase;
                Vector2 goal = body.position + Vector2.right * Travel;
                Assert.That(movement.TrySetClickDestination(goal), Is.True, heroId.ToString());
                var movingPoses = new HashSet<Sprite>();
                float peakSpeed = 0f;
                for (int frame = 0; frame < 180 && movement.IsFollowingClickPath; frame++)
                {
                    yield return null;
                    if (body.position.x < goal.x - 0.15f)
                        peakSpeed = Mathf.Max(peakSpeed, movement.CurrentVelocity.x);
                    Sprite pose = movement.VisualRenderer.sprite;
                    if (animator.IsWalking && pose != null && !pose.name.Contains("_Idle_"))
                        movingPoses.Add(pose);
                    Assert.That(GameObject.Find("LeftFootstep"), Is.Null, $"{heroId} must not leave a visible footstep.");
                    Assert.That(GameObject.Find("RightFootstep"), Is.Null, $"{heroId} must not leave a visible footstep.");
                }

                yield return new WaitForSeconds(0.24f);
                Assert.That(Vector2.Distance(body.position, goal), Is.LessThan(0.025f), heroId.ToString());
                Assert.That(movement.CurrentVelocity.sqrMagnitude, Is.LessThan(0.001f), heroId.ToString());
                Assert.That(animator.IsWalking, Is.False, heroId.ToString());
                float expectedPhase = startPhase + Travel * movement.GaitCyclesPerUnit;
                float phaseError = Mathf.Abs(Mathf.DeltaAngle(expectedPhase * 360f, movement.GaitPhase * 360f)) / 360f;
                Assert.That(phaseError, Is.LessThan(0.025f), $"{heroId} steps must follow the shared distance cadence.");
                Assert.That(movingPoses.Count, Is.GreaterThanOrEqualTo(3), heroId.ToString());
                if (heroId != HeroCharacterId.ForestWarrior)
                {
                    Assert.That(movingPoses.Count, Is.GreaterThan(8), "Travel must show intermediate poses.");
                    foreach (Sprite pose in movingPoses)
                    {
                        Assert.That(pose.texture.name, Is.EqualTo(heroId + "ChibiWalk"));
                        Assert.That(pose.texture.filterMode, Is.EqualTo(FilterMode.Point));
                        Assert.That(pose.name.Split('_')[1], Is.EqualTo("1").Or.EqualTo("4").Or.EqualTo("7").Or.EqualTo("10"));
                    }
                    Assert.That(movement.VisualRenderer.sprite.name, Is.EqualTo(heroId + "ChibiWalk_Idle_1"));
                    Assert.That(movement.VisualRenderer.flipX, Is.False);

                    yield return VerifyHumanWalkDirection(body, movement, animator, heroId, Vector2.up, 2);
                    yield return VerifyHumanWalkDirection(body, movement, animator, heroId, Vector2.left, 1);
                    yield return VerifyHumanWalkDirection(body, movement, animator, heroId, Vector2.down, 0);
                }
                Assert.That(movingPoses.Overlaps(previousHeroesPoses), Is.False, heroId.ToString());
                previousHeroesPoses.UnionWith(movingPoses);
                peakSpeeds.Add(heroId, peakSpeed);

                Object.Destroy(player);
                player = null;
                yield return null;
            }

            Assert.That(peakSpeeds[HeroCharacterId.SonTinh], Is.LessThan(peakSpeeds[HeroCharacterId.AnDuongVuong]));
            Assert.That(peakSpeeds[HeroCharacterId.AnDuongVuong], Is.LessThan(peakSpeeds[HeroCharacterId.ForestWarrior]));
            Assert.That(peakSpeeds[HeroCharacterId.ThanhGiong], Is.GreaterThan(peakSpeeds[HeroCharacterId.ForestWarrior]));
        }

        private static IEnumerator VerifyHumanWalkDirection(Rigidbody2D body, PlayerMovement movement,
            PlayerCharacterAnimator animator, HeroCharacterId heroId, Vector2 direction, int atlasDirection)
        {
            Vector2 goal = body.position + direction * 3f;
            Assert.That(movement.TrySetClickDestination(goal), Is.True);
            var fullStrideFrames = new HashSet<Sprite>();
            for (int frame = 0; frame < 180 && movement.IsFollowingClickPath; frame++)
            {
                yield return null;
                if (Vector2.Dot(movement.CurrentVelocity, direction) < 1.5f || !animator.IsWalking)
                    continue;

                Sprite pose = movement.VisualRenderer.sprite;
                Assert.That(pose.name, Does.Not.Contain("_Idle_"));
                Assert.That(movement.VisualRenderer.flipX, Is.EqualTo(direction.x < 0f));
                if (pose.name.StartsWith($"{heroId}ChibiWalk_{9 + atlasDirection}_"))
                    fullStrideFrames.Add(pose);
            }

            yield return new WaitForSeconds(0.24f);
            Assert.That(Vector2.Distance(body.position, goal), Is.LessThan(0.025f));
            Assert.That(fullStrideFrames.Count, Is.GreaterThan(8), $"{heroId} {direction}");
            Sprite idle = movement.VisualRenderer.sprite;
            Assert.That(idle.name, Is.EqualTo($"{heroId}ChibiWalk_Idle_{atlasDirection}"));
            float phase = animator.PresentedGaitPhase;
            yield return new WaitForSeconds(0.1f);
            Assert.That(movement.VisualRenderer.sprite, Is.SameAs(idle));
            Assert.That(animator.PresentedGaitPhase, Is.EqualTo(phase).Within(0.0001f));
        }

        [UnityTest]
        public IEnumerator ShortRampBrakesWithinBoundAndNeverDriftsPastClickGoal()
        {
            oldCapture = Time.captureDeltaTime;
            player = new GameObject("ShortRampPlayerProbe");
            player.AddComponent<SpriteRenderer>();
            player.AddComponent<PlayerStats>();
            player.AddComponent<CircleCollider2D>();
            PlayerMovement movement = player.AddComponent<PlayerMovement>();
            typeof(PlayerMovement).GetField("smoothLocomotion", Private).SetValue(movement,true);
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            yield return null;
            movement.TrySetClickDestination(new Vector2(0.4f,0));
            yield return new WaitForFixedUpdate();
            Assert.That(movement.CurrentVelocity.x, Is.GreaterThan(0).And.LessThan(3));
            yield return new WaitForSeconds(0.5f);
            Assert.That(body.position.x, Is.EqualTo(0.4f).Within(0.001));
            Assert.That(movement.IsFollowingClickPath, Is.False);
            yield return new WaitForSeconds(0.2f);
            Assert.That(body.position.x, Is.EqualTo(0.4f).Within(0.001));
            // Isolate the physics response from keyboard polling.
            MethodInfo fixedTick = typeof(PlayerMovement).GetMethod("FixedUpdate", Private);
            FieldInfo intent = typeof(PlayerMovement).GetField("moveDirection", Private);
            for (int i=0; i<4; i++)
            {
                intent.SetValue(movement,Vector2.right);
                fixedTick.Invoke(movement,null);
            }
            intent.SetValue(movement,Vector2.zero);
            fixedTick.Invoke(movement,null);
            Assert.That(movement.CurrentVelocity.x, Is.GreaterThan(0).And.LessThan(3));
            fixedTick.Invoke(movement,null);
            Assert.That(movement.CurrentVelocity.magnitude, Is.LessThan(0.01));
        }

        [UnityTest]
        public IEnumerator CaptureCardinalWalkStopsAndTurns()
        {
            oldCapture = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab"));
            player.name = "WalkContinuityPlayerProbe";
            player.transform.position = new Vector3(40,40,0);
            player.GetComponent<PlayerCombat>().SetAutoAttackEnabled(false);
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            var animator = player.GetComponent<PlayerCharacterAnimator>();
            cameraObject = new GameObject("WalkContinuityCameraProbe", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f,0.14f,0.17f);
            target = new RenderTexture(640,480,24);
            camera.targetTexture = target;
            yield return null;
            string variant = typeof(PlayerCharacterAnimator).GetField("smoothLocomotion", Private) != null ? "After" : "Before";
            string directory = "Captures/WalkContinuity_" + variant;
            Directory.CreateDirectory(directory);
            var trace = new StringBuilder("frame,time,bodyX,bodyY,phase,sprite\n");
            int changes = 0;
            Sprite previousSprite = null;
            for (int i = 0; i < 300; i++)
            {
                if (i == 0) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.right * 2.4f);
                if (i == 75) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.up * 1.6f);
                if (i == 130) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.left * 2.2f);
                if (i == 205) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.down * 1.6f);
                if (i == 255) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.right * 0.35f);
                if (i == 271) movement.TrySetClickDestination((Vector2)player.transform.position + Vector2.right * 0.35f);
                yield return null;
                camera.transform.position = player.transform.position + new Vector3(0,0,-10);
                camera.Render();
                RenderTexture old = RenderTexture.active;
                var image = new Texture2D(640,480,TextureFormat.RGB24,false);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,640,480),0,0);
                image.Apply();
                File.WriteAllBytes(directory + "/frame_" + i.ToString("000") + ".png", image.EncodeToPNG());
                RenderTexture.active = old;
                Object.Destroy(image);
                Sprite sprite = movement.VisualRenderer.sprite;
                if (sprite != previousSprite) changes++;
                previousSprite = sprite;
                trace.Append(i).Append(',').Append(Time.time.ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(player.transform.position.x.ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(player.transform.position.y.ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(movement.GaitPhase.ToString("F4", System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(sprite != null ? sprite.name : "none").AppendLine();
                Assert.That(float.IsNaN(movement.GaitPhase), Is.False);
            }
            File.WriteAllText(directory + "/trace.csv", trace.ToString());
            Assert.That(changes, Is.GreaterThan(20), "The walk sequence must keep changing poses.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.captureDeltaTime = oldCapture;
            if (cameraObject != null) Object.Destroy(cameraObject);
            if (player != null) Object.Destroy(player);
            if (target != null) { target.Release(); Object.Destroy(target); }
            yield return null;
        }
    }
}
#endif
