using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>
/// 경제 모의 계산: 상인·제작·상자·시설 값을 게임 규칙 그대로 계산해 표로 보인다.
/// 실행: bash ETC/Tools/economy_sim.sh
/// </summary>
static class Program
{
    static PlayerProfile s_Max;
    static IReadOnlyList<Trader> T => TraderDatabase.All;

    /// <summary>모든 판매 보너스를 받은 프로필 (거래소 5단계, 공동체 가지). 허점은 가장 유리한 조건에서 찾는다.</summary>
    static readonly Dictionary<Branch, PlayerProfile> s_Profiles = new Dictionary<Branch, PlayerProfile>();
    static PlayerProfile MaxProfile(Branch b) => s_Profiles.TryGetValue(b, out var p) ? p : s_Profiles[b] = MakeMax(b);

    static PlayerProfile MakeMax(Branch b)
    {
        var p = PlayerProfile.CreateNew();
        for (int i = 0; i < p.StationLevels.Length; i++) p.StationLevels[i] = 5;
        foreach (var c in CompanionDatabase.All)
        {
            var s = CompanionLogic.StateOf(p, c.Id);
            s.Joined = true; s.Trust = 100000; s.StoryDone = true;
        }
        foreach (var x in CompanionDatabase.Pairs) p.PairCount[x.Id] = 99;
        // 아늑함도 끝까지: 방마다 가구를 채운다
        foreach (var x in DwellingDatabase.Rooms)
        {
            p.RestoredRooms.Add(x.Id);
            foreach (var d in ItemDatabase.All.Where(d => d.Decor != null).OrderByDescending(d => d.Decor.Comfort))
                DwellingLogic.GridOf(p, x).TryAdd(ItemDatabase.Create(d.Id));
        }
        p.Branch = (int)b;
        return p;
    }

    static int Sell(string id, int count, PlayerProfile p)
    {
        int total = 0, stack = Math.Max(1, ItemDatabase.Get(id).MaxStack);
        while (count > 0)
        {
            var it = ItemDatabase.Create(id, Math.Min(count, stack));
            count -= it.Count;
            total += (int)(Trader.BestBuyer(T.ToList(), it).SellPriceOf(it) * HideoutLogic.SellMultiplier(p));
        }
        return total;
    }

    /// <summary>상인에게 사는 한 개 값 (팔지 않으면 무한대).</summary>
    static double Buy(string id)
    {
        double best = double.PositiveInfinity;
        foreach (var t in T) foreach (var o in t.Offers) if (o.ItemId == id) best = Math.Min(best, o.Price / (double)o.Count);
        return best;
    }

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        BaseContent.Register();

        Console.WriteLine("== 1. 사서 바로 되팔기 (이득이면 허점) ==");
        s_Max = MaxProfile(Branch.Community);
        Console.WriteLine($"최대 판매 배율 {HideoutLogic.SellMultiplier(s_Max):0.00} (아늑함 {DwellingLogic.CozyLevel(s_Max)}단계)");
        int bad = 0;
        foreach (var t in T) foreach (var o in t.Offers)
        {
            int back = Sell(o.ItemId, o.Count, s_Max);
            if (back >= o.Price) { bad++; Console.WriteLine($"  허점 {o.ItemId} ×{o.Count}: {o.Price} → {back}"); }
        }
        Console.WriteLine(bad == 0 ? "  없음" : $"  {bad}개");

        Console.WriteLine("== 2. 제작 (재료를 모두 살 수 있으면 사서 만든 이득, 아니면 재료를 팔 때와 견줌) ==");
        Console.WriteLine("  제작법            만드는 수(처음→최대)  재료 살 값   재료 팔 값   결과 팔 값(처음→최대)");
        var fresh = PlayerProfile.CreateNew();
        foreach (var r in HideoutDatabase.Recipes)
        {
            int max = 0; PlayerProfile bestP = null; int bestSell = -1;
            foreach (Branch b in Enum.GetValues(typeof(Branch)))
            {
                var p = MaxProfile(b);
                int n = HideoutLogic.OutputCount(p, r);
                int v = Sell(r.OutputId, n, p);
                if (v > bestSell) { bestSell = v; max = n; bestP = p; }
            }
            var used = HideoutLogic.InputsFor(bestP, r);
            double buy = used.Sum(kv => Cheapest(kv.Key) * kv.Value);
            int inputs = used.Sum(kv => Sell(kv.Key, kv.Value, bestP));
            int first = Sell(r.OutputId, r.OutputCount, fresh), inFirst = r.Inputs.Sum(kv => Sell(kv.Key, kv.Value, fresh));
            string flag = bestSell > buy ? "  ★사서 만들면 이득 " + (int)(bestSell - buy) : first < inFirst && bestSell < inputs ? "  (팔려고 만들면 늘 손해)" : "";
            Console.WriteLine($"  {r.Id,-16} {r.OutputCount,3}→{max,-3} {(double.IsInfinity(buy) ? "-" : buy.ToString("0")),10} {inFirst,8}→{inputs,-8} {first,8}→{bestSell,-8}{flag}");
        }

        Console.WriteLine("== 3. 상자 하나에서 나오는 물건의 평균 판매가 (4만 번) ==");
        foreach (var c in ContainerDatabase.All)
        {
            var rng = new Random(7);
            double sum = 0; var vals = new List<int>();
            for (int i = 0; i < 40000; i++)
            {
                var g = new GridInventory(c.Width, c.Height);
                LootTable.Fill(g, c.Kind, rng);
                int v = 0;
                foreach (var it in g.Items) v += Trader.BestBuyer(T.ToList(), it).SellPriceOf(it);
                vals.Add(v); sum += v;
            }
            vals.Sort();
            Console.WriteLine($"  {c.Name,-10} 평균 {sum / vals.Count,8:0}  중간 {vals[vals.Count / 2],7}  상위 5% {vals[vals.Count * 95 / 100],8}");
        }

        Console.WriteLine("== 4. 돈이 드는 곳 ==");
        long st = 0;
        for (int lv = 0; lv < 5; lv++)
        {
            long m = HideoutDatabase.Stations.Where(s => s.MaxLevel > lv).Sum(s => (long)s.Levels[lv].Money);
            st += m;
            Console.WriteLine($"  시설 {lv + 1}단계 모두 {m,10:N0}  (합 {st:N0}, 필요한 등급 {HideoutDatabase.Stations.Where(s => s.MaxLevel > lv).Max(s => s.Levels[lv].RequiredPlayerLevel)})");
        }
        Console.WriteLine($"  방 되찾기 {DwellingDatabase.Rooms.Sum(r => (long)r.Money),10:N0}");
        Console.WriteLine("  등급별 필요 경험치: " + string.Join(" · ", new[] { 2, 3, 4, 5, 6, 8, 10, 15 }.Select(l => l + "등급 " + PlayerProfile.XpForLevel(l).ToString("N0"))));
        Console.WriteLine($"  임무 보상 합: 돈 {QuestDatabase.All.Sum(q => (long)q.RewardMoney):N0}, 경험치 {QuestDatabase.All.Sum(q => (long)q.RewardXp):N0}");
        for (int lv = 1; lv <= 10; lv += 3)
        {
            double m = 0, x = 0; int n = 400;
            for (int d = 0; d < n; d++) foreach (var t in Dailies.Generate(20000 + d, lv)) { m += t.Money; x += t.Xp; }
            Console.WriteLine($"  일일 의뢰 셋 하루 평균 ({lv}등급): 돈 {m / n:N0}, 경험치 {x / n:N0}");
        }

        Console.WriteLine("== 5. 일일 납품을 상인에게 사서 채우기 ==");
        double worst = 0; string what = "";
        for (int d = 0; d < 3000; d++)
            foreach (var t in Dailies.Generate(20000 + d, 10))
                if (t.Goal == QuestGoal.Deliver && !double.IsInfinity(Buy(t.ItemId)))
                {
                    double gain = t.Money - Buy(t.ItemId) * t.Count;
                    if (gain > worst) { worst = gain; what = t.ItemId + " ×" + t.Count; }
                }
        Console.WriteLine($"  가장 큰 이득 {worst:N0} ({what}) — 하루 한 번뿐");
    }

    /// <summary>한 개를 마련하는 가장 싼 값: 사거나, 살 수 있는 재료로 만들거나 (만드는 수는 최대로).</summary>
    static double Cheapest(string id, int depth = 0)
    {
        double best = Buy(id);
        if (depth >= 3) return best;
        foreach (var r in HideoutDatabase.Recipes)
        {
            if (r.OutputId != id) continue;
            double c = HideoutLogic.InputsFor(MaxProfile(default), r).Sum(kv => Cheapest(kv.Key, depth + 1) * kv.Value);
            int n = Enum.GetValues(typeof(Branch)).Cast<Branch>().Max(b => HideoutLogic.OutputCount(MaxProfile(b), r));
            best = Math.Min(best, c / n);
        }
        return best;
    }
}
