using System;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    public enum SkillType
    {
        /// <summary>달리면 오른다. 달리기 체력 소모 감소.</summary>
        Endurance,
        /// <summary>무겁게 들고 다니면 오른다. 느려지기 시작하는 무게 증가.</summary>
        Strength,
        /// <summary>의료품을 쓰면 오른다. 사용 시간 감소.</summary>
        Medic,
        /// <summary>적을 맞히면 오른다. 탄 퍼짐 감소.</summary>
        Marksman,
    }

    /// <summary>쓸수록 오르는 능력치.</summary>
    public static class Skills
    {
        public const int MaxLevel = 10;
        public static readonly string[] Names = { "지구력", "힘", "응급 처치", "사격" };
        public static readonly string[] Effects = { "달리기 체력 소모 -4%", "느려지는 무게 +1.5kg", "의료품 사용 시간 -5%", "탄 퍼짐 -3%" };

        public static int Count => Names.Length;

        /// <summary>그 단계에 오르는 데 필요한 누적 경험치.</summary>
        public static int XpFor(int level) => level <= 0 ? 0 : 60 * level * (level + 1);

        public static int LevelOf(PlayerProfile p, SkillType s)
        {
            int xp = p.SkillXp[(int)s];
            int lv = 0;
            while (lv < MaxLevel && xp >= XpFor(lv + 1)) lv++;
            return lv;
        }

        /// <summary>0~1: 다음 단계까지 진행도.</summary>
        public static float Progress(PlayerProfile p, SkillType s)
        {
            int lv = LevelOf(p, s);
            if (lv >= MaxLevel) return 1f;
            int a = XpFor(lv), b = XpFor(lv + 1);
            return (p.SkillXp[(int)s] - a) / (float)(b - a);
        }

        /// <summary>경험치를 더한다. 단계가 올랐으면 true.</summary>
        public static bool Add(PlayerProfile p, SkillType s, int xp)
        {
            if (xp <= 0) return false;
            int before = LevelOf(p, s);
            p.SkillXp[(int)s] = Math.Min(p.SkillXp[(int)s] + xp, XpFor(MaxLevel));
            return LevelOf(p, s) > before;
        }

        public static float StaminaDrainMul(PlayerProfile p) => 1f - 0.04f * LevelOf(p, SkillType.Endurance);
        public static float ExtraCarry(PlayerProfile p) => 1.5f * LevelOf(p, SkillType.Strength);
        public static float MedicTimeMul(PlayerProfile p) => 1f - 0.05f * LevelOf(p, SkillType.Medic);
        public static float SpreadMul(PlayerProfile p) => 1f - 0.03f * LevelOf(p, SkillType.Marksman);
    }
}
