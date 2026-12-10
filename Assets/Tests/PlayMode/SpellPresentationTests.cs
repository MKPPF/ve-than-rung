using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TopDownGame.Audio;
using TopDownGame.Core;
using TopDownGame.Player;
using TopDownGame.Skills;
using UnityEngine;
using UnityEngine.TestTools;

namespace TopDownGame.Tests.PlayMode
{
    public sealed class CastProbeSkill : SkillBase, ITargetedSkill
    {
        public int Casts;
        public Vector2 Point;
        public void SetNextTarget(Vector2 point) {Point=point;}
        public override void Cast() {Casts++;}
    }

    public sealed class SpellPresentationTests
    {
        private GameObject owner;
        private GameObject impactWall;
        private SkillData data;
        private const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if(owner!=null) GameplayState.ExitModal(owner);
            Time.timeScale=1;
            Object.Destroy(owner);Object.Destroy(data);
            Object.Destroy(impactWall);
            foreach (var projectile in Object.FindObjectsByType<FireballProjectile2D>())
                if (typeof(FireballProjectile2D).GetField("owner", Private).GetValue(projectile) == (object)owner)
                    Object.Destroy(projectile.gameObject);
            foreach(var vfx in Object.FindObjectsByType<SpellPresentation>())
                Object.Destroy(vfx.gameObject);
            foreach(var vfx in Object.FindObjectsByType<SpellVfx>()) Object.Destroy(vfx.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FireballSoundFollowsLaunchAndWorldContact()
        {
            const string launchCue = "Skill_FireballLaunch";
            const string impactCue = "Skill_FireballImpact";
            Vector2 origin = new Vector2(400f, 400f);
            owner = new GameObject("FireballAudioProbe");
            owner.transform.position = origin;
            data = ScriptableObject.CreateInstance<SkillData>();
            var fireball = owner.AddComponent<FireballSkill>();
            fireball.Initialize(data, 1);
            typeof(FireballSkill).GetField("collisionLayers", Private)
                .SetValue(fireball, (LayerMask)(1 << 0));
            var cast = owner.AddComponent<SkillCastController>();

            impactWall = new GameObject("FireballAudioImpactWall");
            impactWall.transform.position = origin + Vector2.right * 4.5f;
            impactWall.AddComponent<BoxCollider2D>().size = new Vector2(0.2f, 2f);
            Physics2D.SyncTransforms();

            Assert.That(cast.Begin(fireball, 1, origin + Vector2.right * 5f, Vector2.right), Is.True);
            Assert.That(cast.Phase, Is.EqualTo(SkillCastPhase.Windup));
            Assert.That(ActiveOneShots(launchCue), Is.Empty);
            cast.Cancel();
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(ActiveOneShots(launchCue), Is.Empty, "Cancelling windup must stay silent.");
            Assert.That(ActiveOneShots(impactCue), Is.Empty);

            Assert.That(cast.Begin(fireball, 1, origin + Vector2.right * 5f, Vector2.right), Is.True);
            Assert.That(ActiveOneShots(launchCue), Is.Empty, "Accepting input must not sound like release.");
            yield return WaitForCue(launchCue);
            Assert.That(Object.FindAnyObjectByType<FireballProjectile2D>(), Is.Not.Null);
            Assert.That(ActiveOneShots(impactCue), Is.Empty, "A flying fireball has not impacted.");
            yield return WaitForCue(impactCue);
            AudioSource impact = ActiveOneShots(impactCue).Single();
            Assert.That(impact.transform.position.x, Is.EqualTo(impactWall.transform.position.x).Within(0.75f));
        }

        [UnityTest]
        public IEnumerator MeteorFallAndLandingHaveSeparateSoundEvents()
        {
            const string fallCue = "Skill_MeteorFall";
            const string impactCue = "Skill_MeteorImpact";
            Vector2 origin = new Vector2(410f, 410f);
            Vector2 target = origin + Vector2.right * 3f;
            owner = new GameObject("MeteorAudioProbe");
            owner.transform.position = origin;
            data = ScriptableObject.CreateInstance<SkillData>();
            var meteor = owner.AddComponent<MeteorShowerSkill>();
            meteor.Initialize(data, 1);
            var cast = owner.AddComponent<SkillCastController>();

            Assert.That(cast.Begin(meteor, 1, target, Vector2.right), Is.True);
            Assert.That(ActiveOneShots(fallCue), Is.Empty);
            yield return WaitForCue(fallCue);
            Assert.That(ActiveOneShots(impactCue), Is.Empty, "The warning precedes the meteor landing.");
            yield return WaitForCue(impactCue);
            AudioSource[] impactSounds = ActiveOneShots(impactCue);
            Assert.That(impactSounds, Has.Length.EqualTo(1), "Simultaneous meteors share a single impact cue.");
            Assert.That((Vector2)impactSounds[0].transform.position, Is.EqualTo(target));
        }

        private static IEnumerator WaitForCue(string cueName)
        {
            float deadline = Time.realtimeSinceStartup + 3f;
            while (ActiveOneShots(cueName).Length == 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(ActiveOneShots(cueName), Is.Not.Empty, cueName);
        }

        private static AudioSource[] ActiveOneShots(string cueName)
        {
            GameAudioManager audio = GameAudioManager.Instance;
            if (audio == null) return System.Array.Empty<AudioSource>();

            return audio.GetComponentsInChildren<AudioSource>()
                .Where(source => !source.loop && source.clip != null &&
                    (source.clip.name == cueName || source.clip.name.StartsWith(cueName + "_")))
                .ToArray();
        }

        [UnityTest]
        public IEnumerator WindupLocksTargetBlocksOverlapAndFreezesWithModal()
        {
            owner=new GameObject("CastProbe");
            var stats=owner.AddComponent<PlayerStats>();
            owner.AddComponent<PlayerHealth>();
            var combat=owner.AddComponent<PlayerCombat>();combat.SetAutoAttackEnabled(false);
            var inventory=owner.AddComponent<SkillInventory>();
            data=ScriptableObject.CreateInstance<SkillData>();
            var probe=owner.AddComponent<CastProbeSkill>();probe.Initialize(data,1);
            inventory.AddOrUpgrade("Fireball");inventory.TryEquip("Fireball",0);
            var manager=owner.AddComponent<SkillManager>();
            typeof(SkillManager).GetField("skillDatabase",Private).SetValue(manager,new[]{data});
            yield return null;
            Assert.That(manager.TryAutoCast(new Vector2(3,2),3),Is.True);
            Assert.That(probe.Casts,Is.Zero);
            Assert.That(manager.IsCasting,Is.True);
            Assert.That(manager.TryAutoCast(Vector2.left,1),Is.False);
            GameplayState.EnterModal(owner);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(probe.Casts,Is.Zero);
            GameplayState.ExitModal(owner);
            yield return new WaitForSeconds(0.17f);
            Assert.That(probe.Casts,Is.EqualTo(1));
            Assert.That(probe.Point,Is.EqualTo(new Vector2(3,2)));
            yield return new WaitForSeconds(0.35f);
            Assert.That(manager.IsCasting,Is.False);
            Assert.That(manager.GetCooldownRemaining(0),Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator DisableCancelsPendingCastAndEffectsCleanUp()
        {
            owner=new GameObject("CancelCastProbe");
            owner.AddComponent<PlayerStats>();
            var inventory=owner.AddComponent<SkillInventory>();
            data=ScriptableObject.CreateInstance<SkillData>();
            var probe=owner.AddComponent<CastProbeSkill>();probe.Initialize(data,1);
            inventory.AddOrUpgrade("Fireball");inventory.TryEquip("Fireball",0);
            var manager=owner.AddComponent<SkillManager>();
            typeof(SkillManager).GetField("skillDatabase",Private).SetValue(manager,new[]{data});
            yield return null;
            Assert.That(manager.TryAutoCast(Vector2.right,1),Is.True);
            manager.enabled=false;
            yield return new WaitForSeconds(0.6f);
            Assert.That(probe.Casts,Is.Zero);
            Assert.That(manager.IsCasting,Is.False);
            Assert.That(Object.FindObjectsByType<SpellPresentation>(),Is.Empty);
            Assert.That(Object.FindObjectsByType<SpellVfx>(),Is.Empty);
        }
    }
}
