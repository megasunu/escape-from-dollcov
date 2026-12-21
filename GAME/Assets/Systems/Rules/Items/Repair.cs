using System;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Items
{
    /// <summary>총과 방어구의 닳음, 고장, 수리.</summary>
    public static class Repair
    {
        /// <summary>총의 최대 내구도.</summary>
        public const float GunMax = 100f;
        /// <summary>한 발 쏠 때 닳는 양.</summary>
        public const float WearPerShot = 0.06f;
        /// <summary>이 내구도 아래부터 총이 고장 나기 시작한다.</summary>
        public const float JamBelow = 70f;

        public static float MaxOf(ItemInstance it)
        {
            if (it == null) return 0f;
            if (it.Def.Weapon != null) return GunMax;
            if (it.Def.Armor != null) return it.Def.Armor.MaxDurability;
            return 0f;
        }

        /// <summary>내구도 비율 (0~1). 닳지 않는 물건은 1.</summary>
        public static float Ratio(ItemInstance it)
        {
            float max = MaxOf(it);
            return max > 0f ? Math.Max(0f, Math.Min(1f, it.Durability / max)) : 1f;
        }

        public static bool CanRepair(ItemInstance it)
        {
            float max = MaxOf(it);
            return max > 0f && it.Durability < max - 0.5f;
        }

        public static int CostOf(ItemInstance it)
        {
            float max = MaxOf(it);
            if (max <= 0f) return 0;
            float missing = Math.Max(0f, (max - it.Durability) / max);
            return Math.Max(200, (int)(it.Def.BasePrice * 0.35f * missing / 10f) * 10);
        }

        public static bool Fix(PlayerProfile p, ItemInstance it)
        {
            if (!CanRepair(it)) return false;
            int cost = CostOf(it);
            if (p.Money < cost) return false;
            p.Money -= cost;
            it.Durability = MaxOf(it);
            return true;
        }

        /// <summary>한 발 쏜 만큼 닳게 한다.</summary>
        /// <summary>한 발 쏠 때 닳는다. mul 은 과열 배율 (GunHeat.WearMul).</summary>
        public static void Wear(ItemInstance gun, float mul = 1f)
        {
            if (gun?.Def.Weapon == null) return;
            gun.Durability = Math.Max(1f, gun.Durability - WearPerShot * Math.Max(0f, mul));
        }

        /// <summary>이번 발에서 고장 날 확률.</summary>
        public static float JamChance(ItemInstance gun)
        {
            if (gun?.Def.Weapon == null || gun.Durability >= JamBelow) return 0f;
            return (JamBelow - gun.Durability) / JamBelow * 0.05f;
        }
    }
}
