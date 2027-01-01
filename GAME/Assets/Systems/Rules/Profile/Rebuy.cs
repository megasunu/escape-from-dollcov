using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Profile
{
    /// <summary>출격할 때 챙긴 장비 목록의 한 줄.</summary>
    public sealed class KitEntry
    {
        /// <summary>장비 칸 번호. -1이면 주머니·배낭에 넣는 물건.</summary>
        public int Slot = -1;
        /// <summary>부착물이면 붙일 무기의 칸 번호, 아니면 -1.</summary>
        public int AttachTo = -1;
        /// <summary>부착물이면 달려 있던 자리 (AttachmentSlot 번호). -1이면 알맞은 자리를 고른다.</summary>
        public int AttachSlot = -1;
        public string Id;
        public int Count = 1;
    }

    /// <summary>지난 출격 장비를 상인에게서 그대로 다시 사기.</summary>
    public static class Rebuy
    {
        /// <summary>지금 몸에 지닌 장비를 목록으로 기억한다 (출격 직전에 부른다).</summary>
        public static void Remember(PlayerProfile p)
        {
            var kit = p.LastKit;
            kit.Clear();
            var lo = p.Loadout;
            for (int i = 0; i < lo.Slots.Length; i++)
            {
                var it = lo.Slots[i];
                if (it == null) continue;
                kit.Add(new KitEntry { Slot = i, Id = it.Def.Id });
                if (it.Attachments != null)
                    for (int j = 0; j < it.Attachments.Length; j++)
                        if (it.Attachments[j] != null) kit.Add(new KitEntry { AttachTo = i, AttachSlot = j, Id = it.Attachments[j].Def.Id });
            }
            void Carried(GridInventory g)
            {
                if (g == null) return;
                foreach (var it in g.Items) Merge(kit, it.Def.Id, it.Count);
            }
            Carried(lo.Pockets);
            Carried(lo.BackpackGrid);
        }

        static void Merge(List<KitEntry> kit, string id, int count)
        {
            foreach (var e in kit)
                if (e.Slot < 0 && e.AttachTo < 0 && e.Id == id) { e.Count += count; return; }
            kit.Add(new KitEntry { Id = id, Count = count });
        }

        public sealed class Line
        {
            public KitEntry Entry;
            public Trader Trader;
            public TraderOffer Offer;
            /// <summary>몇 번 사야 하는지 (묶음 단위).</summary>
            public int Times;
            public long Cost => (long)Offer.Price * Times;
        }

        public sealed class PlanResult
        {
            public readonly List<Line> Lines = new List<Line>();
            public readonly List<string> Missing = new List<string>();
            public long Total;
        }

        /// <summary>살 수 있는 가장 싼 상품으로 계획을 세운다. 재고가 모자라면 다음으로 싼 상품으로 채우고, 그래도 모자란 것은 Missing 에 적는다.</summary>
        public static PlanResult Plan(PlayerProfile p, IList<Trader> traders)
        {
            var res = new PlanResult();
            var planned = new Dictionary<TraderOffer, int>();
            int LeftOf(Trader t, TraderOffer o)
            {
                int left = t.StockLeft(p, o);
                return left == int.MaxValue || !planned.TryGetValue(o, out int n) ? left : left - n;
            }
            foreach (var e in p.LastKit)
            {
                int need = e.Count;
                while (need > 0)
                {
                    Trader bestT = null;
                    TraderOffer best = null;
                    foreach (var t in traders)
                    {
                        int ll = t.LoyaltyOf(p);
                        foreach (var o in t.Offers)
                        {
                            if (o.ItemId != e.Id || p.Level < o.RequiredLevel || ll < o.RequiredLoyalty || LeftOf(t, o) <= 0) continue;
                            double unit = o.Price / (double)o.Count;
                            if (best == null || unit < best.Price / (double)best.Count) { best = o; bestT = t; }
                        }
                    }
                    if (best == null)
                    {
                        string name = ItemDatabase.Get(e.Id)?.Name ?? e.Id;
                        res.Missing.Add(need < e.Count ? name + " " + need + "개" : name);
                        break;
                    }
                    int times = Math.Min((int)Math.Ceiling(need / (double)best.Count), LeftOf(bestT, best));
                    var line = new Line { Entry = e, Trader = bestT, Offer = best, Times = times };
                    res.Lines.Add(line);
                    res.Total += line.Cost;
                    planned.TryGetValue(best, out int before);
                    planned[best] = before + times;
                    need -= times * best.Count;
                }
            }
            return res;
        }

        /// <summary>
        /// 계획대로 사서 장착한다. 칸이 차 있으면 창고로 보낸다. 돈이 모자라면 아무것도 사지 않고 false.
        /// 창고에도 둘 자리가 없는 것은 사지 않고(돈도 내지 않고) Missing 에 적는다. 하나도 못 샀으면 false.
        /// </summary>
        public static bool Execute(PlayerProfile p, PlanResult plan)
        {
            if (plan.Total > p.Money || plan.Lines.Count == 0) return false;
            var lo = p.Loadout;
            // 장비 칸 먼저 (배낭이 있어야 안에 넣을 수 있다)
            var ordered = new List<Line>(plan.Lines);
            ordered.Sort((a, b) => Rank(a.Entry).CompareTo(Rank(b.Entry)));
            bool any = false;
            foreach (var l in ordered)
            {
                var e = l.Entry;
                int bought = 0;
                // 계획을 세운 뒤 상인에게서 먼저 샀으면 남은 재고까지만
                int times = Math.Min(l.Times, l.Trader.StockLeft(p, l.Offer));
                if (times <= 0) { plan.Missing.Add((ItemDatabase.Get(e.Id)?.Name ?? e.Id) + " (품절)"); continue; }
                if (e.Slot >= 0 && e.Slot < Loadout.SlotCount)
                {
                    var it = ItemDatabase.Create(e.Id);
                    var slot = (EquipSlot)e.Slot;
                    if (lo.Get(slot) == null && Loadout.Accepts(slot, it.Def)) { lo.Equip(slot, it); bought = 1; }
                    else if (p.Stash.TryAdd(it)) bought = 1;
                }
                else if (e.AttachTo >= 0)
                {
                    var att = ItemDatabase.Create(e.Id);
                    var gun = e.AttachTo < lo.Slots.Length ? lo.Slots[e.AttachTo] : null;
                    // 부착물과 총검(근접 무기)을 같은 자리 규칙으로 붙인다 (기억한 자리 먼저, 안 되면 빈 알맞은 자리)
                    AttachmentSlot? slot = null;
                    if (gun != null && e.AttachSlot >= 0 && e.AttachSlot < AttachmentSlots.Count && gun.GetAttachment((AttachmentSlot)e.AttachSlot) == null
                        && WeaponRules.CheckAt(gun, att, (AttachmentSlot)e.AttachSlot) == null) slot = (AttachmentSlot)e.AttachSlot;
                    else if (gun != null)
                    {
                        var f = WeaponRules.FindSlot(gun, att, out _);
                        if (f.HasValue && gun.GetAttachment(f.Value) == null) slot = f;
                    }
                    if (slot.HasValue) { gun.AttachAt(att, slot.Value); bought = 1; }
                    else if (p.Stash.TryAdd(att)) bought = 1;
                }
                else
                {
                    // 상품 묶음 하나씩, 통째로 들어갈 곳이 있을 때만 산다
                    while (bought < times)
                    {
                        var it = ItemDatabase.Create(e.Id, l.Offer.Count);
                        bool fits = lo.Pockets.CanFit(it) || (lo.BackpackGrid != null && lo.BackpackGrid.CanFit(it)) || p.Stash.CanFit(it);
                        if (!fits) break;
                        if (!lo.TryAddCarried(it)) p.Stash.TryAdd(it);
                        bought++;
                    }
                }
                if (bought < times) plan.Missing.Add((ItemDatabase.Get(e.Id)?.Name ?? e.Id) + " (둘 자리 없음)");
                if (bought == 0) continue;
                any = true;
                long cost = (long)l.Offer.Price * bought;
                p.Money -= cost;
                p.TraderSpent[l.Trader.Id ?? ""] = l.Trader.SpentBy(p) + cost;
                l.Trader.TakeStock(p, l.Offer, bought);
            }
            return any;
        }

        /// <summary>장비 칸 → 부착물(자리 순서: 총열 덮개가 부착물 1~4보다 먼저) → 주머니·배낭.</summary>
        static int Rank(KitEntry e) => e.Slot >= 0 ? 0 : e.AttachTo >= 0 ? 100 + (e.AttachSlot >= 0 ? e.AttachSlot : 50) : 1000;
    }
}
