using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 인간 시대 유물 해독. 유물은 해독해도 사라지지 않고, 읽은 기록은 프로필에 남는다.
    /// 흔한 유물은 연구실 1단계, 드문 것 2단계, 귀한 것 3단계, 전설은 4단계(기록관 합류)가 필요하다.
    /// </summary>
    public static class RelicLogic
    {
        public enum Result { Ok, NotRelic, LowLevel, AlreadyRead, NotOwned }

        public static int RequiredStudyLevel(ItemDefinition d) => d == null ? 99 : (int)d.Rarity + 1;

        /// <summary>해독하면 받는 경험치.</summary>
        public static int XpFor(ItemDefinition d) => 150 * ((int)d.Rarity + 1);

        /// <summary>연구실 5단계(갈피의 서고)에서는 경험치가 두 배.</summary>
        public static int XpFor(PlayerProfile p, ItemDefinition d)
            => XpFor(d) * (HideoutLogic.LevelOf(p, StationType.Study) >= 5 ? 2 : 1) * (DwellingLogic.BranchOf(p) == Branch.Recon ? 3 : 2) / 2;

        public static IEnumerable<ItemDefinition> AllRelics()
        {
            foreach (var d in ItemDatabase.All) if (d.IsRelic) yield return d;
        }

        public static int TotalRelics()
        {
            int n = 0;
            foreach (var _ in AllRelics()) n++;
            return n;
        }

        public static bool IsRead(PlayerProfile p, string id) => p.ReadRelics.Contains(id);

        public static Result CanDecode(PlayerProfile p, ItemDefinition d)
        {
            if (d == null || !d.IsRelic) return Result.NotRelic;
            if (IsRead(p, d.Id)) return Result.AlreadyRead;
            if (p.Stash.CountOf(d.Id) <= 0) return Result.NotOwned;
            if (HideoutLogic.LevelOf(p, StationType.Study) < RequiredStudyLevel(d)) return Result.LowLevel;
            return Result.Ok;
        }

        public static Result Decode(PlayerProfile p, ItemDefinition d)
        {
            var r = CanDecode(p, d);
            if (r != Result.Ok) return r;
            p.ReadRelics.Add(d.Id);
            p.AddXp(XpFor(p, d));
            CompanionLogic.OnCrafted(p, StationType.Study);
            return Result.Ok;
        }
    }
}
