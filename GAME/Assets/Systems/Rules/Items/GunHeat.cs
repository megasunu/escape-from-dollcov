using System;

namespace Dollcov.Core.Items
{
    /// <summary>
    /// 총기 과열. 쏠 때마다 열이 오르고 (총기 분류와 총열이 빠르기를 정함), 늘 같은 빠르기로 식는다.
    /// 열이 오르면 내구도가 빨리 닳고 (최대 4배), 열 40을 넘으면 명중률이 깎인다 (열 100에서 -35%).
    /// 열은 저장하지 않고, 마지막으로 잰 시각과 함께 두어 쏘지 않는 동안 저절로 식은 값을 계산한다.
    /// </summary>
    public static class GunHeat
    {
        public const float Max = 100f;
        /// <summary>초당 식는 양.</summary>
        public const float CoolPerSecond = 12f;
        /// <summary>이 열부터 명중률이 깎인다.</summary>
        public const float AccuracyFrom = 40f;
        /// <summary>열 100에서 깎이는 명중률 비율.</summary>
        public const float AccuracyLossAtMax = 0.35f;
        /// <summary>이 열부터 화면에 '과열'이라 적는다.</summary>
        public const float Warn = 70f;

        /// <summary>총기 분류별 한 발의 열. 무거운 총열의 기관총은 느리게, 한 발이 센 저격총은 한 발에 많이 오른다.</summary>
        public static float DefaultHeatPerShot(WeaponClass c)
        {
            switch (c)
            {
                case WeaponClass.MG: return 1.6f;
                case WeaponClass.SMG: return 2.2f;
                case WeaponClass.AR: return 2.6f;
                case WeaponClass.HG: return 3f;
                case WeaponClass.RF: return 3.5f;
                case WeaponClass.DMR: return 5f;
                case WeaponClass.SG: return 6f;
                case WeaponClass.SR: return 8f;
                default: return 3f;
            }
        }

        /// <summary>이 총이 한 발에 올리는 열 (총열 배율 반영).</summary>
        public static float PerShot(WeaponStats w)
        {
            if (w == null) return 0f;
            float h = w.HeatPerShot > 0f ? w.HeatPerShot : DefaultHeatPerShot(w.Class);
            return h * Math.Max(0f, w.HeatMul);
        }

        /// <summary>지금(now 초) 열. 마지막으로 잰 뒤 식은 만큼 뺀다.</summary>
        public static float Current(ItemInstance gun, double now)
        {
            if (gun == null) return 0f;
            double dt = Math.Max(0.0, now - gun.HeatAt);
            return (float)Math.Max(0.0, gun.Heat - dt * CoolPerSecond);
        }

        /// <summary>한 발 쏜다: 식은 만큼 빼고 한 발의 열을 더한다. 새 열을 돌려준다.</summary>
        public static float Shot(ItemInstance gun, double now)
        {
            if (gun?.Def.Weapon == null) return 0f;
            float h = Math.Min(Max, Current(gun, now) + PerShot(gun.Weapon));
            gun.Heat = h;
            gun.HeatAt = now;
            return h;
        }

        /// <summary>열 때문에 깎이는 명중률 비율 0~0.35.</summary>
        public static float AccuracyLoss(float heat)
            => heat <= AccuracyFrom ? 0f : AccuracyLossAtMax * Math.Min(1f, (heat - AccuracyFrom) / (Max - AccuracyFrom));

        /// <summary>
        /// 열 때문에 넓어지는 퍼짐 배율: 최종 명중률이 AccuracyLoss 만큼 깎였을 때의 퍼짐 ÷ 지금 퍼짐.
        /// </summary>
        public static float SpreadMul(float heat, float finalAccuracy)
        {
            float loss = AccuracyLoss(heat);
            if (loss <= 0f) return 1f;
            return WeaponRules.SpreadOf(finalAccuracy * (1f - loss)) / WeaponRules.SpreadOf(finalAccuracy);
        }

        /// <summary>열에 따른 내구도 소모 배율: 1 + 3 × (열/100)² (열 100에서 4배).</summary>
        public static float WearMul(float heat)
        {
            float x = Math.Max(0f, Math.Min(1f, heat / Max));
            return 1f + 3f * x * x;
        }
    }
}
