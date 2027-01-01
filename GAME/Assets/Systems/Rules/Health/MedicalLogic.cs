using Dollcov.Core.Items;

namespace Dollcov.Core.Health
{
    /// <summary>의료품 사용 규칙.</summary>
    public static class MedicalLogic
    {
        /// <summary>지금 이 의료품을 쓸 이유가 있는지. 없으면 reason에 이유를 담는다.</summary>
        public static bool IsUseful(HealthModel h, ItemInstance item, out string reason)
        {
            reason = null;
            var m = item.Def.Medical;
            if (m == null) { reason = "의료품이 아닙니다."; return false; }
            if (m.StopsHeavyBleeding && h.HasHeavyBleeding) return true;
            if (m.StopsLightBleeding && HasLightBleeding(h)) return true;
            if (m.FixesFracture && h.HasFixableFracture) return true;
            if (m.RestoresDestroyed && h.HasDestroyedLimb) return true;
            if (m.HealPool > 0 && item.Durability > 0 && h.Healable > 0.5f) return true;
            if (m.PainkillerDuration > 0) return true;
            if (m.Energy > 0 && h.Energy < HealthModel.MaxEnergy - 1f) return true;
            if (m.Hydration > 0 && h.Hydration < HealthModel.MaxHydration - 1f) return true;
            reason = m.Energy > 0 || m.Hydration > 0 ? "지금은 배부르고 목마르지 않습니다." : "지금은 쓸 필요가 없습니다.";
            return false;
        }

        public static bool HasLightBleeding(HealthModel h)
        {
            foreach (var p in h.Parts) if (p.Bleeding == BleedLevel.Light) return true;
            return false;
        }

        /// <summary>지혈 키를 눌렀을 때 쓸 의료품: 심한 출혈이 있으면 그것을 멎게 하는 것 먼저, 그다음 가벼운 출혈용 (구급상자는 아껴 둔다). 없으면 null.</summary>
        public static ItemInstance PickForBleeding(HealthModel h, System.Func<System.Predicate<ItemInstance>, ItemInstance> find)
        {
            ItemInstance Find(System.Predicate<MedicalStats> match) => find(i => i.Def.Medical != null && match(i.Def.Medical));
            var heavy = h.HasHeavyBleeding ? Find(m => m.StopsHeavyBleeding) : null;
            if (heavy != null || (h.HasHeavyBleeding && !HasLightBleeding(h))) return heavy;
            return Find(m => m.StopsLightBleeding && m.HealPool <= 0) ?? Find(m => m.StopsLightBleeding);
        }

        /// <summary>
        /// 효과를 적용하고 의료품을 소모한다. 다 쓰면 true(가방에서 빼야 함).
        /// </summary>
        public static bool Apply(HealthModel h, ItemInstance item)
        {
            var m = item.Def.Medical;
            if (m == null) return false;
            if (m.StopsHeavyBleeding || m.StopsLightBleeding)
            {
                // 한 번에 가능한 출혈을 모두 멈춘다
                while (h.StopBleeding(m.StopsLightBleeding, m.StopsHeavyBleeding)) { }
            }
            if (m.FixesFracture) h.FixFracture();
            if (m.RestoresDestroyed) h.RestoreDestroyed();
            if (m.PainkillerDuration > 0) h.PainkillerTime = System.Math.Max(h.PainkillerTime, m.PainkillerDuration); // 오래가는 약 뒤에 짧은 것을 써도 줄지 않는다
            if (m.Energy != 0) h.Energy = System.Math.Max(0f, System.Math.Min(HealthModel.MaxEnergy, h.Energy + m.Energy));
            if (m.Hydration != 0) h.Hydration = System.Math.Max(0f, System.Math.Min(HealthModel.MaxHydration, h.Hydration + m.Hydration));

            if (m.HealPool > 0)
            {
                float healed = h.Heal(item.Durability);
                item.Durability -= healed;
                return item.Durability <= 0.5f;
            }
            item.UsesLeft--;
            if (item.UsesLeft > 0) return false;
            if (item.Count <= 1) return true;
            // 묶음이면 하나만 쓰고 나머지는 남긴다
            item.Count--;
            item.UsesLeft = m.Uses;
            return false;
        }
    }
}
