using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 은신처의 선반과 벽에 내보일 것: 창고에 모은 유물과 전리품, 읽은 쪽지, 이룬 업적, 살아 돌아온 지역, 먹을 것과 총과 재료.
    /// 프로필을 읽기만 한다. 받침대에 올려 둔 유물은 창고에서 나갔으므로 여기 다시 나오지 않는다.
    /// </summary>
    public sealed class HideoutKeep
    {
        /// <summary>물건의 이름표 (정해진 차례라 같은 창고면 늘 같은 자리에 놓인다).</summary>
        public readonly List<string> Relics = new List<string>(), Loot = new List<string>();
        /// <summary>찬장의 먹을 것, 선반의 약과 재료: 이름표와 개수.</summary>
        public readonly List<(string id, int count)> Foods = new List<(string, int)>(), Stocks = new List<(string, int)>();
        public readonly List<WeaponClass> Guns = new List<WeaponClass>();
        /// <summary>업적마다 이뤘는지 (목록 차례 그대로).</summary>
        public readonly List<bool> Medals = new List<bool>();
        /// <summary>읽은 쪽지마다 그 쪽지의 지역 번호.</summary>
        public readonly List<int> Notes = new List<int>();
        /// <summary>지역마다 살아 돌아온 적이 있는지.</summary>
        public readonly List<bool> Maps = new List<bool>();

        public static HideoutKeep Of(PlayerProfile p)
        {
            var k = new HideoutKeep();
            if (p == null) return k;
            var count = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
            var defs = new Dictionary<string, ItemDefinition>();
            foreach (var it in p.Stash.Items)
            {
                if (it?.Def?.Id == null) continue;
                count.TryGetValue(it.Def.Id, out int n);
                count[it.Def.Id] = n + System.Math.Max(1, it.Count);
                defs[it.Def.Id] = it.Def;
            }
            foreach (var kv in count)
            {
                var d = defs[kv.Key];
                if (d.IsRelic) k.Relics.Add(kv.Key);
                else if (d.Category == ItemCategory.Valuable) k.Loot.Add(kv.Key);
                else if (d.Category == ItemCategory.Food) k.Foods.Add((kv.Key, kv.Value));
                else if (d.Category == ItemCategory.Material || d.Category == ItemCategory.Medical) k.Stocks.Add((kv.Key, kv.Value));
                else if (d.Category == ItemCategory.Weapon && d.Weapon != null) k.Guns.Add(d.Weapon.Class);
            }
            // 모습이 뚜렷한 것을 앞에 놓는다
            k.Loot.Sort((a, b) => HideoutDecor.Shaped(a) != HideoutDecor.Shaped(b) ? HideoutDecor.Shaped(b).CompareTo(HideoutDecor.Shaped(a)) : string.CompareOrdinal(a, b));
            foreach (var a in Achievements.All) k.Medals.Add(p.Achievements.Contains(a.Id));
            var maps = new List<string>();
            foreach (var m in MapDatabase.All) { maps.Add(m.Id); k.Maps.Add(p.Stats.EscapedMaps.Contains(m.Id)); }
            foreach (var n in NoteDatabase.All) if (p.ReadNotes.Contains(n.Id)) k.Notes.Add(System.Math.Max(0, maps.IndexOf(n.Map)));
            return k;
        }
    }
}
