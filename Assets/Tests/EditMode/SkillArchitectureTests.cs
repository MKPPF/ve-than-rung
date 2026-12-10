using NUnit.Framework;
using TopDownGame.Skills;
using UnityEditor;
using UnityEngine;

namespace TopDownGame.Tests.EditMode
{
    public sealed class SkillArchitectureTests
    {
        [Test]
        public void PaintedForestSkillFramesShareTheIdleGroundLine()
        {
            var idle = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Generated/Characters/PlayerV2/Idle_00.png");
            var fireball = AssetDatabase.LoadAssetAtPath<SkillData>("Assets/ScriptableObjects/Skills/Fireball.asset");
            var sword = AssetDatabase.LoadAssetAtPath<SwordComboProfile>("Assets/ScriptableObjects/Skills/SwordComboV3.asset");
            float idleGroundLine = (9f - idle.pivot.y) / idle.pixelsPerUnit;

            AssertFramesGrounded(fireball.Presentation.ActorFrames, new[] { 45f, 44f, 44f, 119f, 119f, 118f }, idleGroundLine);
            AssertFramesGrounded(sword.ActorFrames, new[] { 45f, 49f, 49f, 118f, 118f, 114f }, idleGroundLine);
        }

        private static void AssertFramesGrounded(Sprite[] frames, float[] bootInsets, float idleGroundLine)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                Sprite frame = frames[i];
                float visibleBootY = frame.rect.height * bootInsets[i] / 512f;
                float groundLine = (visibleBootY - frame.pivot.y) / frame.pixelsPerUnit;
                Assert.That(groundLine, Is.EqualTo(idleGroundLine).Within(0.015f), frame.name);
            }
        }

        [Test]
        public void AllSkillsHaveIndependentPresentationProfiles()
        {
            foreach(SkillId id in System.Enum.GetValues(typeof(SkillId)))
            {
                var data=AssetDatabase.LoadAssetAtPath<SkillData>("Assets/ScriptableObjects/Skills/"+id+".asset");
                Assert.That(data,Is.Not.Null);
                Assert.That(data.Presentation,Is.Not.Null,id.ToString());
                Assert.That(data.Presentation.Shader,Is.Not.Null);
                Assert.That(data.Presentation.Shader.isSupported,Is.True);
                Assert.That(data.Presentation.Windup,Is.InRange(0.04f,0.5f));
                Assert.That(data.Presentation.Recovery,Is.GreaterThan(0));
                Assert.That(AssetDatabase.GetAssetPath(data.Icon),Does.Contain("SkillIconV4_"));
                if(id!=SkillId.SwordSpin)
                {
                    Assert.That(data.Presentation.HasPaintedArt,Is.True,id.ToString());
                    Assert.That(data.Presentation.ActorFrames.Length,Is.EqualTo(6));
                    Assert.That(data.Presentation.PaintedFrames[0].rect.width,Is.GreaterThan(400));
                    Assert.That(data.Presentation.PaintedMaterial.shader.isSupported,Is.True);
                }
                Assert.That(AssetDatabase.GetAssetPath(data.Presentation),Does.Contain(id+"Presentation"));
            }
        }
    }
}
