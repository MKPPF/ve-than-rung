using System.Collections;
using System.Collections.Generic;
using TopDownGame.Audio;
using TopDownGame.Combat;
using TopDownGame.Core;
using TopDownGame.Enemies;
using TopDownGame.Skills;
using UnityEngine;

namespace TopDownGame.Player
{
    public sealed partial class ThanhGiongHeroController
    {
        private static readonly SkillId[] HeroSlotIds =
            { SkillId.Fireball, SkillId.IceDash, SkillId.SwordSpin, SkillId.LightningStrike };
        private static readonly int[] CloseCavalry = { 0, 3, 2, 1 };
        private static readonly int[] DistantCavalry = { 1, 0, 2, 3 };
        private static readonly int[] MountainOrder = { 0, 1, 2, 3 };
        private static readonly int[] CloseCrossbow = { 2, 0, 1, 3 };
        private static readonly int[] DistantCrossbow = { 0, 1, 2, 3 };
        private int lastAutoSlot = -1;

        internal bool TryAutoCastCombatSkill(Vector2 target, float distance)
        {
            if (!IsCustomHeroActive || isExecutingSkill)
                return false;

            bool needsGuard = IsSonTinhActive && distance <= 3.3f &&
                health != null && stats != null && health.CurrentHealth < stats.MaxHealth * 0.65f;
            if (needsGuard && TryCastActiveHeroSkill(3, target, ~0))
            {
                lastAutoSlot = 3;
                return true;
            }

            int[] order = currentHero switch
            {
                HeroCharacterId.ThanhGiong => distance < 2.6f ? CloseCavalry : DistantCavalry,
                HeroCharacterId.SonTinh => MountainOrder,
                HeroCharacterId.AnDuongVuong => distance < 2.2f ? CloseCrossbow : DistantCrossbow,
                _ => MountainOrder
            };
            foreach (int slot in order)
            {
                if (slot == lastAutoSlot)
                    continue;
                SkillData skill = GetActiveHeroSkillData(slot);
                if (skill == null || distance > skill.RangeAtLevel(GetEffectiveSkillLevel(slot)))
                    continue;
                if (TryCastActiveHeroSkill(slot, target, ~0))
                {
                    lastAutoSlot = slot;
                    return true;
                }
            }

            if (lastAutoSlot >= 0)
            {
                SkillData fallbackSkill = GetActiveHeroSkillData(lastAutoSlot);
                if (fallbackSkill != null &&
                    distance <= fallbackSkill.RangeAtLevel(GetEffectiveSkillLevel(lastAutoSlot)) &&
                    TryCastActiveHeroSkill(lastAutoSlot, target, ~0))
                {
                    return true;
                }
            }

            // An attack can fill the opening before the same skill is considered again.
            lastAutoSlot = -1;
            return false;
        }

        public void EnsureSkillDefinitions()
        {
            thanhGiongSkills ??= new[]
            {
                MakeMove("ThanhGiong", 0, "Tre Ngà Phá Thế", "Quét tre hai nhịp. Nhịp sau đẩy lùi địch ở gần.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.ThanhGiong, 0) ??
                    ThanhGiongVisualFactory.GetSkillIcon(1), 68f, 15f, 2.8f, 2.55f, HeroCombatCue.Jade),
                MakeMove("ThanhGiong", 1, "Thiết Mã Phá Tuyến", "Phi theo hướng ngắm, quét dọc đường và dừng khi chạm địa hình.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.ThanhGiong, 1) ??
                    ThanhGiongVisualFactory.GetSkillIcon(3), 84f, 20f, 4.5f, 5.4f, HeroCombatCue.Ember),
                MakeMove("ThanhGiong", 2, "Hồi Mã Phản Kích", "Lùi một đoạn rồi chém về hướng đã ngắm từ vị trí mới.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.ThanhGiong, 2) ??
                    ThanhGiongVisualFactory.GetSkillIcon(0), 93f, 23f, 5.2f, 2.35f, HeroCombatCue.Bronze),
                MakeMove("ThanhGiong", 3, "Hỏa Kỵ Trấn Trận", "Quét quanh ngựa sắt rồi dậm vó. Vòng ngoài nổ sau nhịp quét.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.ThanhGiong, 3) ??
                    ThanhGiongVisualFactory.GetSkillIcon(2), 148f, 32f, 8f, 3.75f, HeroCombatCue.Ember)
            };
            sonTinhSkills ??= new[]
            {
                MakeMove("SonTinh", 0, "Thạch Quyền Chấn Địa", "Đấm xuống đất, làm đá trồi theo hình quạt trước mặt.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.SonTinh, 0) ??
                    SonTinhVisualFactory.GetSkillIcon(2), 82f, 14f, 2.9f, 3.2f, HeroCombatCue.Jade),
                MakeMove("SonTinh", 1, "Trụ Đá Khóa Chân", "Dựng trụ ở điểm ngắm. Địch trong vòng bị làm chậm, rồi trụ sập.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.SonTinh, 1) ??
                    SonTinhVisualFactory.GetSkillIcon(1), 96f, 19f, 4.6f, 6.3f, HeroCombatCue.Jade),
                MakeMove("SonTinh", 2, "Đại Thạch Hội Tụ", "Ném đá vào vùng đánh dấu. Vụ va chạm kéo địch về tâm trước khi đá vỡ.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.SonTinh, 2) ??
                    SonTinhVisualFactory.GetSkillIcon(0), 125f, 25f, 6.1f, 6.7f, HeroCombatCue.Bronze),
                MakeMove("SonTinh", 3, "Sơn Thành Hộ Thân", "Phủ giáp đá giảm 45% sát thương trong 2,6 giây và đẩy địch ra xa.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.SonTinh, 3) ??
                    SonTinhVisualFactory.GetSkillIcon(3), 104f, 28f, 7.8f, 3.8f, HeroCombatCue.Jade)
            };
            anDuongVuongSkills ??= new[]
            {
                MakeMove("AnDuongVuong", 0, "Liên Châu Song Tiễn", "Bắn hai tên đồng liên tiếp trên cùng đường ngắm. Mỗi tên dừng ở mục tiêu đầu tiên.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.AnDuongVuong, 0) ??
                    AnDuongVuongVisualFactory.GetSkillIcon(0), 83f, 14f, 2.6f, 7.5f, HeroCombatCue.Bronze),
                MakeMove("AnDuongVuong", 1, "Tam Tiễn Khóa Lối", "Ba đường tên hình quạt giữ lối hẹp. Mỗi mục tiêu chỉ chịu một loạt sát thương.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.AnDuongVuong, 1) ??
                    AnDuongVuongVisualFactory.GetSkillIcon(1), 79f, 19f, 4.2f, 6.4f, HeroCombatCue.Bronze),
                MakeMove("AnDuongVuong", 2, "Thoái Bộ Phản Tiễn", "Lùi khỏi địch áp sát rồi bắn một tên xuyên theo hướng đã ngắm.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.AnDuongVuong, 2) ??
                    AnDuongVuongVisualFactory.GetSkillIcon(0), 90f, 23f, 5.5f, 7f, HeroCombatCue.Bronze),
                MakeMove("AnDuongVuong", 3, "Thiên Tiễn Định Thành", "Đánh dấu vùng nhỏ. Một thần tiễn giáng xuống tâm, gây sát thương mạnh hơn ở vòng trong.",
                    HeroTechniqueVfx.Icon(HeroCharacterId.AnDuongVuong, 3) ??
                    AnDuongVuongVisualFactory.GetSkillIcon(3), 186f, 33f, 9f, 9.4f, HeroCombatCue.Bronze)
            };
        }

        private static SkillData MakeMove(string kit, int slot, string name, string description, Sprite icon,
            float damage, float mana, float cooldown, float range, Color color)
        {
            SkillId id = HeroSlotIds[slot];
            return SkillData.CreateRuntime(kit + "_" + id, id, name, description, icon,
                damage, mana, cooldown, range, color, 0.04f);
        }

        private IEnumerator ExecuteCombatSkill(HeroCharacterId hero, int slot, SkillData data, int level,
            Vector2 aim, Vector2? target, LayerMask enemies)
        {
            Vector2 origin = transform.position;
            float reach = data.RangeAtLevel(level);
            Vector2 center = origin + Vector2.ClampMagnitude(target.GetValueOrDefault(origin + aim * (reach * 0.70f)) - origin, reach);
            float damage = data.DamageAtLevel(level) + stats.BaseDamage * (slot == 3 ? 1.1f : 0.8f);
            bool critical = Random.value < stats.CriticalChance;
            if (critical)
                damage *= 1.5f;
            Color tint = data.EffectColor;

            switch (hero)
            {
                case HeroCharacterId.ThanhGiong:
                    yield return PerformCavalryMove(slot, origin, aim, reach, damage, tint, critical, enemies);
                    break;
                case HeroCharacterId.SonTinh:
                    yield return PerformMountainMove(slot, origin, center, aim, reach, damage, tint, critical, enemies);
                    break;
                case HeroCharacterId.AnDuongVuong:
                    yield return PerformCrossbowMove(slot, origin, center, aim, reach, damage, tint, critical, enemies);
                    break;
            }

            FinishSkillExecution();
        }

        private void CommitPose(Vector2 aim, HeroTechnique technique, float windup, float duration,
            bool mounted = false, bool travel = false, float? releaseAt = null)
        {
            // Keep the feet planted until release. Dashes use the same collision solver as walking.
            ownsSkillMovementLock = movement != null;
            movement?.LockMovement(windup);
            characterAnimator?.PlayHeroAction(aim, duration, releaseAt ?? windup, running: travel,
                signature: true, mounted: mounted, technique: technique);
        }

        private IEnumerator PerformCavalryMove(int slot, Vector2 origin, Vector2 aim, float reach, float damage,
            Color tint, bool critical, LayerMask enemies)
        {
            switch (slot)
            {
                case 0:
                    CommitPose(aim, HeroTechnique.Second, 0.12f, 0.41f);
                    movement?.LockMovement(0.23f);
                    HeroCombatCue.Sector(gameObject, origin, aim, reach, 110f, tint, 0.12f);
                    yield return new WaitForSeconds(0.12f);

                    characterAnimator?.ImpactHeroAction(aim, 0.23f);
                    HeroTechniqueVfx.Sweep(gameObject, origin, aim, reach * 0.84f, 85f,
                        HeroEffectStyle.Bamboo, 0.15f);
                    GameAudioManager.PlayCue("Player_SwordSwing", origin);
                    Slash(origin, aim, reach * 0.84f, 85f, damage * 0.42f, critical, enemies, 0f,
                        playContactSound: true);
                    yield return new WaitForSeconds(0.11f);

                    characterAnimator?.ImpactHeroAction(aim, 0.15f);
                    HeroTechniqueVfx.Sweep(gameObject, origin, aim, reach, 110f,
                        HeroEffectStyle.Bamboo, 0.21f, reverse: true);
                    GameAudioManager.PlayCue("Player_SwordSwing", origin);
                    Slash(origin, aim, reach, 110f, damage * 0.58f, critical, enemies, 4f,
                        playContactSound: true);
                    break;
                case 1:
                    const float chargeWindup = 0.18f;
                    const float chargeDuration = 0.34f;
                    CommitPose(aim, HeroTechnique.Fourth, chargeWindup, 0.69f, mounted: true, travel: true);
                    HeroCombatCue.Lane(gameObject, origin, aim, reach, 1.55f, tint, chargeWindup);
                    HeroTechniqueVfx.Ground(gameObject, origin, -aim, 0.58f, HeroEffectStyle.Dust, chargeWindup);
                    yield return new WaitForSeconds(chargeWindup);

                    var swept = new HashSet<IDamageable>();
                    Vector2 lastHoof = origin;
                    float nextHoofSound = Time.time;
                    yield return Travel(aim, reach, chargeDuration, point =>
                    {
                        AreaStrike(point, 0.78f, damage * 0.72f, critical, enemies, 2f, alreadyHit: swept);
                        if ((point - lastHoof).sqrMagnitude < 0.64f)
                            return;

                        HeroTechniqueVfx.Trail(gameObject, lastHoof - aim * 0.28f, point - aim * 0.28f,
                            HeroEffectStyle.Hoof);
                        if (Time.time >= nextHoofSound)
                        {
                            GameAudioManager.PlayCue("Skill_HoofImpact", point);
                            nextHoofSound = Time.time + 0.13f;
                        }
                        lastHoof = point;
                    });

                    characterAnimator?.ImpactHeroAction(aim, 0.14f);
                    Vector2 landing = transform.position;
                    HeroTechniqueVfx.Ground(gameObject, landing, aim, 1.35f, HeroEffectStyle.Hoof, 0.26f);
                    GameAudioManager.PlayCue("Skill_HoofImpact", landing);
                    CombatFeedback.WorldImpact(landing, 0.085f);
                    Burst(landing, 1.35f, damage * 0.28f, critical, enemies, 4f);
                    break;
                case 2:
                    const float retreat = 1.4f;
                    const float retreatTime = 0.15f;
                    CommitPose(aim, HeroTechnique.First, 0.12f, 0.57f, mounted: true, travel: true);
                    HeroCombatCue.Lane(gameObject, origin, -aim, retreat, 0.64f, tint, 0.12f);
                    yield return new WaitForSeconds(0.12f);

                    HeroTechniqueVfx.Ground(gameObject, origin, aim, 0.48f, HeroEffectStyle.Dust, 0.18f);
                    GameAudioManager.PlayCue("Player_Dodge", origin);
                    yield return Travel(-aim, retreat, retreatTime);
                    characterAnimator?.ImpactHeroAction(aim, 0.20f);
                    Vector2 counterOrigin = transform.position;
                    if ((counterOrigin - origin).sqrMagnitude > 0.02f)
                        HeroTechniqueVfx.Trail(gameObject, origin, counterOrigin, HeroEffectStyle.Sword);

                    float counterReach = reach + 1.15f;
                    HeroTechniqueVfx.Sweep(gameObject, counterOrigin, aim, counterReach, 92f,
                        HeroEffectStyle.Sword, 0.22f);
                    GameAudioManager.PlayCue("Player_SwordSwing", counterOrigin);
                    Slash(counterOrigin, aim, counterReach, 92f, damage, critical, enemies, 4.8f,
                        playContactSound: true);
                    break;
                case 3:
                    CommitPose(aim, HeroTechnique.Third, 0.23f, 0.76f, mounted: true);
                    movement?.LockMovement(0.45f);
                    HeroCombatCue.Ring(gameObject, origin, reach, tint, 0.44f);
                    yield return new WaitForSeconds(0.23f);

                    characterAnimator?.ImpactHeroAction(aim, 0.31f);
                    HeroTechniqueVfx.Sweep(gameObject, origin, aim, reach * 0.64f, 360f,
                        HeroEffectStyle.Bamboo, 0.23f);
                    GameAudioManager.PlayCue("Player_SwordSwing", origin);
                    AreaStrike(origin, reach * 0.64f, damage * 0.38f, critical, enemies, 0f,
                        playContactSound: true);
                    yield return new WaitForSeconds(0.21f);

                    characterAnimator?.ImpactHeroAction(aim, 0.17f);
                    HeroTechniqueVfx.Ground(gameObject, origin + aim * 0.30f, aim, 0.55f,
                        HeroEffectStyle.Hoof, 0.23f);
                    HeroTechniqueVfx.Ground(gameObject, origin, aim, reach, HeroEffectStyle.Hoof, 0.36f);
                    GameAudioManager.PlayCue("Skill_HoofImpact", origin);
                    CombatFeedback.WorldImpact(origin, 0.11f);
                    Burst(origin, reach, damage * 0.62f, critical, enemies, 6f);
                    break;
            }
            yield return new WaitForSeconds(0.12f);
        }

        private IEnumerator PerformMountainMove(int slot, Vector2 origin, Vector2 center, Vector2 aim, float reach,
            float damage, Color tint, bool critical, LayerMask enemies)
        {
            switch (slot)
            {
                case 0:
                    CommitPose(aim, HeroTechnique.Third, 0.19f, 0.43f);
                    HeroCombatCue.Sector(gameObject, origin, aim, reach, 92f, tint, 0.19f);
                    yield return new WaitForSeconds(0.19f);

                    characterAnimator?.ImpactHeroAction(aim, 0.16f);
                    Vector2 fist = origin + aim * 0.55f;
                    HeroTechniqueVfx.Ground(gameObject, fist, aim, 0.61f, HeroEffectStyle.Earth, 0.18f);
                    HeroTechniqueVfx.Sweep(gameObject, origin, aim, reach, 92f, HeroEffectStyle.Earth, 0.31f);
                    GameAudioManager.PlayCue("Skill_StoneImpact", fist);
                    CombatFeedback.WorldImpact(fist, 0.067f);
                    Slash(origin, aim, reach, 92f, damage, critical, enemies, 4.2f);
                    break;
                case 1:
                    const float pillarRadius = 2.05f;
                    CommitPose(aim, HeroTechnique.Second, 0.20f, 0.62f);
                    HeroCombatCue.Ring(gameObject, center, pillarRadius, tint, 0.42f);
                    yield return new WaitForSeconds(0.20f);

                    characterAnimator?.ImpactHeroAction(aim, 0.33f);
                    HeroTechniqueVfx.Ground(gameObject, center, aim, pillarRadius, HeroEffectStyle.StoneRise, 0.27f);
                    GameAudioManager.PlayCue("Skill_StoneRise", center);
                    CombatFeedback.WorldImpact(center, 0.058f);
                    AreaStrike(center, pillarRadius, damage * 0.28f, critical, enemies, 0f, slow: 0.52f);
                    yield return new WaitForSeconds(0.22f);

                    HeroTechniqueVfx.Ground(gameObject, center, aim, pillarRadius, HeroEffectStyle.Earth, 0.31f);
                    GameAudioManager.PlayCue("Skill_StoneImpact", center);
                    CombatFeedback.WorldImpact(center, 0.083f);
                    Burst(center, pillarRadius, damage * 0.72f, critical, enemies, 4f, 0.72f);
                    break;
                case 2:
                    CommitPose(aim, HeroTechnique.First, 0.21f, 0.79f);
                    SonTinhVfx.SpawnBoulderLift(transform, aim, 0.21f);
                    GameAudioManager.PlayCue("Skill_StoneRise", origin);
                    HeroCombatCue.Ring(gameObject, center, 2.5f, tint, 0.40f);
                    yield return new WaitForSeconds(0.21f);

                    characterAnimator?.ImpactHeroAction(aim, 0.44f);
                    SonTinhVfx.SpawnSkill1BoulderThrow(origin, center, 0.19f, 2.5f);
                    GameAudioManager.PlayCue("Player_Dodge", origin);
                    yield return new WaitForSeconds(0.19f);

                    HeroTechniqueVfx.Ground(gameObject, center, aim, 2.5f, HeroEffectStyle.StonePull, 0.20f);
                    GameAudioManager.PlayCue("Skill_StoneImpact", center);
                    CombatFeedback.WorldImpact(center, 0.065f);
                    Burst(center, 2.5f, damage * 0.30f, critical, enemies, 5f, 0.68f, inward: true);
                    HeroCombatCue.Ring(gameObject, center, 1.8f, tint, 0.20f);
                    yield return new WaitForSeconds(0.20f);

                    HeroTechniqueVfx.Ground(gameObject, center, aim, 1.8f, HeroEffectStyle.Earth, 0.32f);
                    GameAudioManager.PlayCue("Skill_StoneImpact", center);
                    CombatFeedback.WorldImpact(center, 0.10f);
                    Burst(center, 1.8f, damage * 0.70f, critical, enemies, 5f);
                    break;
                case 3:
                    CommitPose(aim, HeroTechnique.Fourth, 0.17f, 0.46f);
                    HeroCombatCue.Ring(gameObject, origin, reach, tint, 0.17f);
                    yield return new WaitForSeconds(0.17f);

                    characterAnimator?.ImpactHeroAction(aim, 0.18f);
                    GrantGuard(0.45f, 2.6f, tint);
                    HeroTechniqueVfx.Ground(gameObject, origin, aim, 1.42f, HeroEffectStyle.StoneGuard, 0.52f);
                    HeroTechniqueVfx.Ground(gameObject, origin, aim, reach, HeroEffectStyle.Earth, 0.32f);
                    GameAudioManager.PlayCue("Skill_StoneRise", origin);
                    CombatFeedback.WorldImpact(origin, 0.095f);
                    Burst(origin, reach, damage, critical, enemies, 6f, 0.75f);
                    break;
            }
            yield return new WaitForSeconds(0.12f);
        }

        private IEnumerator PerformCrossbowMove(int slot, Vector2 origin, Vector2 center, Vector2 aim, float reach,
            float damage, Color tint, bool critical, LayerMask enemies)
        {
            switch (slot)
            {
                case 0:
                    CommitPose(aim, HeroTechnique.First, 0.10f, 0.40f);
                    HeroCombatCue.Lane(gameObject, origin, aim, reach, 0.14f, tint, 0.10f);
                    yield return new WaitForSeconds(0.10f);

                    FireBolt(aim, reach, damage * 0.50f, tint, critical, enemies);
                    yield return new WaitForSeconds(0.10f);
                    FireBolt(aim, reach, damage * 0.50f, tint, critical, enemies);
                    break;
                case 1:
                    CommitPose(aim, HeroTechnique.Second, 0.17f, 0.52f);
                    var volley = new HashSet<IDamageable>();
                    for (int shot = -1; shot <= 1; shot++)
                        HeroCombatCue.Lane(gameObject, origin, FanDirection(aim, shot), reach, 0.13f, tint, 0.17f);
                    yield return new WaitForSeconds(0.17f);

                    for (int shot = -1; shot <= 1; shot++)
                    {
                        FireBolt(FanDirection(aim, shot), reach, damage, tint, critical, enemies, sharedHits: volley);
                        if (shot != 1)
                            yield return new WaitForSeconds(0.05f);
                    }
                    break;
                case 2:
                    const float crossbowRetreat = 1.6f;
                    CommitPose(aim, HeroTechnique.First, 0.13f, 0.54f, releaseAt: 0.29f);
                    HeroCombatCue.Lane(gameObject, origin, -aim, crossbowRetreat, 0.55f, tint, 0.13f);
                    yield return new WaitForSeconds(0.13f);

                    HeroTechniqueVfx.Ground(gameObject, origin, aim, 0.44f, HeroEffectStyle.Dust, 0.19f);
                    GameAudioManager.PlayCue("Player_Dodge", origin);
                    yield return Travel(-aim, crossbowRetreat, 0.16f);
                    Vector2 braced = transform.position;
                    if ((braced - origin).sqrMagnitude > 0.02f)
                        HeroTechniqueVfx.Trail(gameObject, origin, braced, HeroEffectStyle.Bronze);

                    FireBolt(aim, reach + crossbowRetreat, damage, tint, critical, enemies, piercing: true);
                    break;
                case 3:
                    const float outerRadius = 2.65f;
                    const float innerRadius = 1.25f;
                    const float fallTime = 0.27f;
                    CommitPose(aim, HeroTechnique.Fourth, 0.26f, 0.75f);
                    HeroCombatCue.Ring(gameObject, center, outerRadius, tint, 0.52f);
                    HeroCombatCue.Ring(gameObject, center, innerRadius, tint, 0.52f);
                    yield return new WaitForSeconds(0.26f);

                    characterAnimator?.ImpactHeroAction(aim, 0.30f);
                    Vector2 skyAim = (aim * 0.55f + Vector2.up).normalized;
                    Vector2 muzzle = BoltMuzzle(skyAim);
                    HeroTechniqueVfx.Muzzle(gameObject, muzzle, skyAim, HeroEffectStyle.Bronze, 1.25f);
                    GameAudioManager.PlayCue("Player_Crossbow", muzzle);
                    AnDuongVuongVfx.SpawnFocusedSkyfall(transform, center, outerRadius, fallTime);
                    yield return new WaitForSeconds(fallTime);

                    HeroTechniqueVfx.Ground(gameObject, center, aim, outerRadius, HeroEffectStyle.BronzeFall, 0.38f);
                    GameAudioManager.PlayCue("Skill_BronzeImpact", center);
                    CombatFeedback.WorldImpact(center, 0.12f);
                    Burst(center, outerRadius, damage * 0.42f, critical, enemies, 0f, 0.72f);
                    Burst(center, innerRadius, damage * 0.58f, critical, enemies, 5f);
                    break;
            }
            yield return new WaitForSeconds(0.12f);
        }

        private IEnumerator Travel(Vector2 heading, float distance, float duration, System.Action<Vector2> onStep = null)
        {
            SuspendMovementForCharge();
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            float elapsed = 0f;
            while (elapsed < duration && distance > 0.01f)
            {
                yield return new WaitForFixedUpdate();
                float dt = Mathf.Min(Time.fixedDeltaTime, duration - elapsed);
                elapsed += dt;
                Vector2 previous = body != null ? body.position : (Vector2)transform.position;
                Vector2 step = heading * (distance * dt / duration);
                Vector2 next = AdvanceMountedStep(body, step);
                onStep?.Invoke(next);
                if (Vector2.Dot(next - previous, heading) < step.magnitude * 0.12f)
                    break;
            }
            yield return new WaitForFixedUpdate();
            ReleaseChargeMovement();
        }

        private static Vector2 FanDirection(Vector2 direction, int offset)
            => Quaternion.Euler(0f, 0f, offset * 15f) * direction;

        private void GrantGuard(float reduction, float duration, Color tint)
        {
            health?.SetHeroGuard(reduction, duration);
            if (heroGuardVisual != null)
                Destroy(heroGuardVisual);
            heroGuardVisual = HeroCombatCue.Guard(gameObject, tint, duration);
        }

        private void FireBolt(Vector2 aim, float reach, float damage, Color tint, bool critical, LayerMask enemies,
            bool piercing = false, HashSet<IDamageable> sharedHits = null)
        {
            characterAnimator?.ImpactHeroAction(combat != null ? combat.AimDirection : aim, 0.16f);
            Vector2 muzzle = BoltMuzzle(aim);
            HeroTechniqueVfx.Muzzle(gameObject, muzzle, aim, HeroEffectStyle.Bronze, piercing ? 1.5f : 1f);
            PlayerShot.SpawnBronzeBolt(gameObject, aim, 34f, reach, damage, piercing ? 5f : 2f,
                critical, enemies, tint, CrossbowVisualHeight, piercing, sharedHits);
            GameAudioManager.PlayCue("Player_Crossbow", muzzle);
        }

        internal float CrossbowVisualHeight => usesHumanAnimator
            ? transform.TransformVector(Vector3.up * HumanHeroArt.CrossbowMuzzleLocalY).y
            : 0.38f;

        internal Vector2 BoltMuzzle(Vector2 aim)
            => (Vector2)transform.position + aim * 0.42f + Vector2.up * CrossbowVisualHeight;

        private void Slash(Vector2 center, Vector2 aim, float reach, float arc, float damage,
            bool critical, LayerMask enemies, float knockback, bool playContactSound = false)
        {
            AreaStrike(center, reach, damage, critical, enemies, knockback, direction: aim, arc: arc,
                playContactSound: playContactSound);
        }

        private void Burst(Vector2 center, float reach, float damage, bool critical,
            LayerMask enemies, float knockback, float slow = 1f, bool inward = false)
        {
            AreaStrike(center, reach, damage, critical, enemies, knockback, slow: slow, inward: inward);
        }

        private void AreaStrike(Vector2 center, float radius, float damage, bool critical, LayerMask enemies,
            float knockback, Vector2 direction = default, float arc = 360f, float slow = 1f,
            bool inward = false, HashSet<IDamageable> alreadyHit = null, bool playContactSound = false)
        {
            HashSet<IDamageable> hits = alreadyHit ?? new HashSet<IDamageable>();
            foreach (Collider2D collider in Physics2D.OverlapCircleAll(center, radius, enemies))
            {
                if (collider == null || collider.transform.IsChildOf(transform) || collider.CompareTag("Player"))
                    continue;
                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive)
                    continue;
                Vector2 delta = (Vector2)collider.bounds.center - center;
                if (arc < 360f && (Vector2.Angle(direction, delta) > arc * 0.5f ||
                    movement != null && !movement.HasClearLineOfSightTo(collider.ClosestPoint(center))))
                    continue;
                if (!hits.Add(target))
                    continue;
                Vector2 push = direction.sqrMagnitude > 0f ? direction : delta.normalized;
                Vector2 contact = collider.ClosestPoint(center);
                if (playContactSound)
                {
                    GameAudioManager.PlayCue("Player_MeleeImpact", contact);
                    playContactSound = false;
                }
                target.TakeDamage(new DamageInfo(damage, gameObject, contact,
                    inward ? -push : push, knockback, critical));
                if (slow < 1f)
                    collider.GetComponentInParent<EnemyMovement>()?.ApplySlow(slow, 1.15f);
            }
        }
    }
}
