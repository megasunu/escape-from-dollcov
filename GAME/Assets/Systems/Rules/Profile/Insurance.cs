using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Profile
{
    /// <summary>
    /// 장비 보험. 가입한 물건은 출격에서 잃어도 일정 확률로 돌려받는다 (다른 인형이 주워 가지 않았다면).
    /// 돌려받으면 보험은 끝나므로 다시 들어야 한다.
    /// </summary>
    public static class Insurance
    {
        public const float ReturnChance = 0.6f;
        public const float CostRate = 0.12f;

        public static bool CanInsure(ItemInstance it)
            => it != null && !it.Insured && !it.Def.IsStackable && it.Def.Category != ItemCategory.Key
               && it.Def.Category != ItemCategory.Valuable && it.Def.Category != ItemCategory.Material;

        /// <summary>보험료: 물건 자체 가치(내용물 제외, 부착물 포함)의 12%.</summary>
        public static int CostOf(ItemInstance it)
        {
            int inner = 0;
            if (it.Contents != null) foreach (var x in it.Contents.Items) inner += x.Value;
            return Math.Max(300, (int)((it.Value - inner) * CostRate));
        }

        public static bool Insure(PlayerProfile p, ItemInstance it)
        {
            if (!CanInsure(it)) return false;
            int cost = CostOf(it);
            if (p.Money < cost) return false;
            p.Money -= cost;
            it.Insured = true;
            return true;
        }

        /// <summary>
        /// 몸에 지닌 것 중 보험에 든 물건 (배낭 속 포함).
        /// 총이 보험에 들었으면 부착물은 총과 함께 다루고, 총은 안 들고 부착물만 들었으면 부착물을 따로 센다.
        /// </summary>
        public static List<ItemInstance> InsuredCarried(Loadout lo)
        {
            var list = new List<ItemInstance>();
            void Visit(ItemInstance it)
            {
                if (it.Insured) list.Add(it);
                else if (it.Attachments != null) foreach (var a in it.Attachments) if (a != null) Visit(a);
                if (it.Contents != null) foreach (var x in it.Contents.Items) Visit(x);
            }
            foreach (var s in lo.Slots) if (s != null) Visit(s);
            foreach (var it in lo.Pockets.Items) Visit(it);
            return list;
        }

        /// <summary>
        /// 사망으로 잃은 보험 물건을 돌려받는다. 배낭 내용물은 비우고 물건만 돌려준다.
        /// 창고에 자리가 없으면 상인 매입가로 돈을 준다. 돌려받은 물건 목록을 돌려준다.
        /// </summary>
        public static List<ItemInstance> ResolveDeath(PlayerProfile p, List<ItemInstance> insured, Random rng, Func<ItemInstance, int> sellPrice)
        {
            var back = new List<ItemInstance>();
            foreach (var it in insured)
            {
                if (rng.NextDouble() >= ReturnChance) continue;
                it.Owner?.Remove(it);
                it.Insured = false;
                if (it.Contents != null) it.Contents.Clear();
                if (it.Def.Weapon != null) it.LoadedAmmo = 0;
                if (p.Stash.TryAdd(it)) back.Add(it);
                else p.Money += sellPrice != null ? sellPrice(it) : it.Value / 2;
            }
            return back;
        }
    }
}
