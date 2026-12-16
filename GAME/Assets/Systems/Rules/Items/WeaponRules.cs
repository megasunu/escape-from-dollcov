using System;
using Dollcov.Core.Health;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 무기의 주무기·보조무기 성격, 부착물·총검 끼우기 규칙. 엔진과 떨어져 있어 규칙 검사로 시험할 수 있다.
    /// </summary>
    public static class WeaponRules
    {
        /// <summary>
        /// 총에 성격을 정하지 않았을 때(모드 총 등) 쓰는 기본값: 권총·기관단총은 보조무기, 나머지는 주무기.
        /// 기본 총 24종은 모두 총마다 직접 정해 둔다.
        /// </summary>
        public static WeaponRole DefaultRole(WeaponClass c)
            => c == WeaponClass.HG || c == WeaponClass.SMG ? WeaponRole.Secondary : WeaponRole.Primary;

        /// <summary>이 물건을 이 총에 끼울 수 있는가 (부착물이면 그 자리, 총검이면 총검 자리가 있는 총만).</summary>
        public static bool CanAttach(ItemDefinition gun, ItemDefinition att)
        {
            if (gun?.Weapon == null || att == null || att == gun) return false;
            var slot = att.AttachSlotOf;
            if (!slot.HasValue) return false;
            if (slot.Value == AttachmentSlot.Bayonet) return gun.Weapon.HasBayonetMount;
            return true;
        }
    }

    /// <summary>한 번의 근접 공격: 무엇으로, 얼마나 세게, 어디까지 닿는지.</summary>
    public sealed class MeleeAttack
    {
        /// <summary>휘두르는 근접 무기 물건 (총검이면 총에 붙은 근접 무기).</summary>
        public ItemInstance Weapon;
        public MeleeStats Stats;
        /// <summary>실제로 닿는 거리 (총검이면 근접 무기 사거리 + 총검 추가 거리).</summary>
        public float Range;
        /// <summary>총에 붙은 총검으로 찌른다.</summary>
        public bool Bayonet;
        /// <summary>손에 들지 않고 근접 무기 칸(4번)에서 바로 꺼내 휘두른다.</summary>
        public bool Quick;
        public float Damage => Stats.Damage;
        public float Interval => Stats.AttackInterval;
    }

    /// <summary>
    /// 근접 공격 규칙.
    /// - 근접 무기를 손에 들면 사격 버튼이나 근접 공격 키로 휘두른다.
    /// - 총검을 단 총을 들고 근접 공격 키를 누르면 총검으로 찌른다 (피해는 그 근접 무기와 같고 사거리만 BayonetReach 만큼 길다).
    /// - 근접 무기 칸(4번)에 보조무기인 근접 무기가 있으면 손에 들지 않아도 근접 공격 키로 바로 휘두른다.
    ///   주무기 근접 무기는 손에 들어야만 휘두른다.
    /// </summary>
    public static class MeleeLogic
    {
        /// <summary>총검으로 찌를 때 근접 무기 사거리에 더하는 거리(미터).</summary>
        public const float BayonetReach = 0.55f;

        /// <summary>근접 공격 키로 바로 휘두를 수 있는 근접 무기 칸 물건인가 (보조무기 근접 무기).</summary>
        public static bool IsQuickMelee(ItemDefinition def)
            => def?.Melee != null && def.Melee.Role == WeaponRole.Secondary;

        /// <summary>손에 든 물건으로 하는 근접 공격 (근접 무기 또는 총검 단 총). 없으면 null.</summary>
        public static MeleeAttack ForHeld(ItemInstance held)
        {
            if (held == null) return null;
            var m = held.Def.Melee;
            if (m != null) return new MeleeAttack { Weapon = held, Stats = m, Range = m.Range };
            if (held.Def.Weapon != null)
            {
                var b = held.GetAttachment(AttachmentSlot.Bayonet);
                var bm = b?.Def.Melee;
                if (bm != null) return new MeleeAttack { Weapon = b, Stats = bm, Range = bm.Range + BayonetReach, Bayonet = true };
            }
            return null;
        }

        /// <summary>
        /// 근접 공격 키를 눌렀을 때 하는 공격. 손에 든 것(근접 무기·총검) 먼저, 없으면 근접 무기 칸(4번)의 보조무기 근접 무기.
        /// 아무것도 없으면 null.
        /// </summary>
        public static MeleeAttack ForKey(ItemInstance held, ItemInstance meleeSlot)
        {
            var a = ForHeld(held);
            if (a != null) return a;
            if (meleeSlot != null && IsQuickMelee(meleeSlot.Def))
                return new MeleeAttack { Weapon = meleeSlot, Stats = meleeSlot.Def.Melee, Range = meleeSlot.Def.Melee.Range, Quick = true };
            return null;
        }

        /// <summary>근접 공격 키로 공격할 수 있는가.</summary>
        public static bool CanUseKey(ItemInstance held, ItemInstance meleeSlot) => ForKey(held, meleeSlot) != null;

        /// <summary>
        /// 맞힌 뒤 근접 무기의 덧붙은 효과 (칼의 출혈, 둔기의 골절). 피해 계산(HealthModel.ApplyDamage) 뒤에 부른다.
        /// roll01 은 0~1 난수. 일으킨 효과를 결과에 적는다.
        /// </summary>
        public static void ApplyEffects(HealthModel health, BodyPartType part, MeleeStats m, Func<float> roll01, ref DamageResult r)
        {
            if (health == null || m == null || health.IsDead) return;
            var p = health[part];
            if (m.BleedChance > 0f && p.Bleeding == BleedLevel.None && roll01() < m.BleedChance)
            {
                p.Bleeding = BleedLevel.Light;
                r.CausedBleeding = true;
            }
            if (m.FractureChance > 0f && p.IsLimb && !p.Fractured && roll01() < m.FractureChance)
            {
                p.Fractured = true;
                r.CausedFracture = true;
            }
        }

        /// <summary>근접 무기가 맞히는 부위를 0~1 난수로 고른다 (몸통을 가장 많이, 머리는 드물게).</summary>
        public static BodyPartType PickPart(float roll)
        {
            if (roll < 0.08f) return BodyPartType.Head;
            if (roll < 0.40f) return BodyPartType.Chest;
            if (roll < 0.60f) return BodyPartType.Stomach;
            if (roll < 0.70f) return BodyPartType.LeftArm;
            if (roll < 0.80f) return BodyPartType.RightArm;
            if (roll < 0.90f) return BodyPartType.LeftLeg;
            return BodyPartType.RightLeg;
        }
    }
}
