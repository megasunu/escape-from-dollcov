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

        /// <summary>살 수 있는 가장 싼 상품으로 계획을 세운다.</summary>
        public static PlanResult Plan(PlayerProfile p, IList<Trader> traders)
        {
            var res = new PlanResult();
            foreach (var e in p.LastKit)
            {
                Trader bestT = null;
                TraderOffer best = null;
                foreach (var t in traders)
                {
                    int ll = t.LoyaltyOf(p);
                    foreach (var o in t.Offers)
                    {
                        if (o.ItemId != e.Id || p.Level < o.RequiredLevel || ll < o.RequiredLoyalty) continue;
                        double unit = o.Price / (double)o.Count;
                        if (best == null || unit < best.Price / (double)best.Count) { best = o; bestT = t; }
                    }
                }
                if (best == null) { res.Missing.Add(ItemDatabase.Get(e.Id)?.Name ?? e.Id); continue; }
                int times = (int)Math.Ceiling(e.Count / (double)best.Count);
                var line = new Line { Entry = e, Trader = bestT, Offer = best, Times = times };
                res.Lines.Add(line);
                res.Total += line.Cost;
            }
            return res;
        }

        /// <summary>
        /// 계획대로 사서 장착한다. 칸이 차 있으면 창고로 보낸다. 돈이 모자라면 아무것도 사지 않고 false.
        /// </summary>
        public static bool Execute(PlayerProfile p, PlanResult plan)
        {
            if (plan.Total > p.Money || plan.Lines.Count == 0) return false;
            var lo = p.Loadout;
            // 장비 칸 먼저 (배낭이 있어야 안에 넣을 수 있다)
            var ordered = new List<Line>(plan.Lines);
            ordered.Sort((a, b) => Rank(a.Entry).CompareTo(Rank(b.Entry)));
            foreach (var l in ordered)
            {
                long cost = l.Cost;
                p.Money -= cost;
                p.TraderSpent[l.Trader.Id ?? ""] = l.Trader.SpentBy(p) + cost;
                int total = l.Offer.Count * l.Times;
                var e = l.Entry;
                if (e.Slot >= 0 && e.Slot < Loadout.SlotCount)
                {
                    var it = ItemDatabase.Create(e.Id);
                    var slot = (EquipSlot)e.Slot;
                    if (lo.Get(slot) == null && Loadout.Accepts(slot, it.Def)) lo.Equip(slot, it);
                    else p.Stash.TryAdd(it);
                }
                else if (e.AttachTo >= 0)
                {
                    var att = ItemDatabase.Create(e.Id);
                    var gun = lo.Slots[e.AttachTo];
                    // 부착물과 총검(근접 무기)을 같은 자리 규칙으로 붙인다 (기억한 자리 먼저, 안 되면 빈 알맞은 자리)
                    AttachmentSlot? slot = null;
                    if (gun != null && e.AttachSlot >= 0 && e.AttachSlot < AttachmentSlots.Count && gun.GetAttachment((AttachmentSlot)e.AttachSlot) == null
                        && WeaponRules.CheckAt(gun, att, (AttachmentSlot)e.AttachSlot) == null) slot = (AttachmentSlot)e.AttachSlot;
                    else if (gun != null)
                    {
                        var f = WeaponRules.FindSlot(gun, att, out _);
                        if (f.HasValue && gun.GetAttachment(f.Value) == null) slot = f;
                    }
                    if (slot.HasValue) gun.AttachAt(att, slot.Value);
                    else p.Stash.TryAdd(att);
                }
                else
                {
                    var def = ItemDatabase.Get(e.Id);
                    int left = total;
                    while (left > 0)
                    {
                        int n = Math.Min(left, Math.Max(1, def.MaxStack));
                        left -= n;
                        var it = ItemDatabase.Create(e.Id, n);
                        if (!lo.TryAddCarried(it)) p.Stash.TryAdd(it);
                    }
                }
            }
            return true;
        }

        /// <summary>장비 칸 → 부착물(자리 순서: 총열 덮개가 부착물 1~4보다 먼저) → 주머니·배낭.</summary>
        static int Rank(KitEntry e) => e.Slot >= 0 ? 0 : e.AttachTo >= 0 ? 100 + (e.AttachSlot >= 0 ? e.AttachSlot : 50) : 1000;
    }
}
