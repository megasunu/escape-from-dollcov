using System;
using Dollcov.Core.Health;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 방어구가 맞은 피해를 줄이는 계산. 엔진과 떨어져 있어 규칙 검사로 시험할 수 있다.
    /// 머리: 머리 맞음 피해에 배율을 곱한다 (내구도 없음).
    /// 몸통: 방호 등급·내구도로 막고 내구도가 닳는다 (예전 방탄복과 같은 계산).
    /// 신발: 피해를 막지 않는다 (속도·발소리만 정한다).
    /// </summary>
    public static class ArmorLogic
    {
        /// <summary>이 부위를 막는 방어구 자리. 막는 자리가 없는 부위(팔다리)면 null.</summary>
        public static ArmorSlot? SlotFor(BodyPartType part)
        {
            if (part == BodyPartType.Head) return ArmorSlot.Head;
            if (part == BodyPartType.Chest || part == BodyPartType.Stomach) return ArmorSlot.Body;
            return null;
        }

        /// <summary>
        /// 방어구를 거친 뒤의 피해를 돌려준다. absorbed 에는 막은 양을 넣는다.
        /// 몸통 방어구는 내구도가 닳는다. 방어구가 그 부위를 막는 자리가 아니면 그대로 돌려준다.
        /// </summary>
        public static float Absorb(ItemInstance armor, BodyPartType part, float damage, float penetration, out float absorbed)
        {
            absorbed = 0f;
            var a = armor?.Def?.Armor;
            if (a == null || damage <= 0f || SlotFor(part) != a.Slot) return damage;
            switch (a.Slot)
            {
                case ArmorSlot.Head:
                    {
                        float mul = Math.Max(0f, Math.Min(1f, a.HeadDamageMul));
                        absorbed = damage * (1f - mul);
                        return damage - absorbed;
                    }
                case ArmorSlot.Body:
                    {
                        if (armor.Durability <= 0f || a.MaxDurability <= 0f) return damage;
                        float strength = a.ArmorClass * 0.16f * (float)Math.Sqrt(Math.Min(1f, armor.Durability / a.MaxDurability));
                        float block = Math.Max(0.05f, Math.Min(0.85f, strength - penetration * 0.7f));
                        absorbed = damage * block;
                        armor.Durability = Math.Max(0f, armor.Durability - damage * 0.3f * (1f - penetration * 0.4f));
                        return damage - absorbed;
                    }
                default:
                    return damage;
            }
        }
    }
}
