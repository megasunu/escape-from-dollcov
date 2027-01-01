using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Profile
{
    public sealed class TraderOffer
    {
        public string ItemId;
        public int Count = 1;
        public int Price;
        /// <summary>살 수 있는 최소 등급</summary>
        public int RequiredLevel = 1;
        /// <summary>필요한 상인 신뢰도 (1~3)</summary>
        public int RequiredLoyalty = 1;
        /// <summary>재입고 사이에 살 수 있는 수 (0이면 무제한).</summary>
        public int Stock;
    }

    /// <summary>
    /// 은신처 상인. 물건을 팔고, 플레이어의 물건을 종류별 비율로 사들인다.
    /// 이 상인에게 쓴 돈과 플레이어 등급에 따라 신뢰도가 오르고, 더 좋은 물건을 판다.
    /// </summary>
    public sealed class Trader
    {
        public string Id;
        public string Name;
        public string Greeting;
        public string Specialty;
        public float BuyRate = 0.5f;
        public readonly Dictionary<ItemCategory, float> CategoryRates = new Dictionary<ItemCategory, float>();
        public readonly List<TraderOffer> Offers = new List<TraderOffer>();

        public const int MaxLoyalty = 3;
        /// <summary>신뢰도 단계별로 필요한 누적 구매액과 등급.</summary>
        public static readonly long[] LoyaltySpend = { 0, 0, 120000, 450000 };
        public static readonly int[] LoyaltyLevel = { 0, 1, 3, 6 };

        public long SpentBy(PlayerProfile p) => p.TraderSpent.TryGetValue(Id ?? "", out var v) ? v : 0;

        public int LoyaltyOf(PlayerProfile p)
        {
            long spent = SpentBy(p);
            int ll = 1;
            for (int i = 2; i <= MaxLoyalty; i++)
                if (spent >= LoyaltySpend[i] && p.Level >= LoyaltyLevel[i]) ll = i;
            return ll;
        }

        /// <summary>판매 목록에 물건을 더한다. 값은 물건 기본값 × 개수 × 웃돈 비율.</summary>
        public void Offer(string id, int count = 1, float markup = 1.25f, int level = 1, int loyalty = 1)
        {
            var d = ItemDatabase.Get(id);
            if (d == null) return;
            // 탄과 1등급은 무제한, 2등급 5개, 3등급 3개, 그보다 높은 등급은 1개
            int stock = d.Category == ItemCategory.Ammo || d.Tier <= ItemTier.T1 ? 0
                : d.Tier == ItemTier.T2 ? 5 : d.Tier == ItemTier.T3 ? 3 : 1;
            Offers.Add(new TraderOffer { ItemId = id, Count = count, Price = (int)(d.BasePrice * count * markup), RequiredLevel = level, RequiredLoyalty = loyalty, Stock = stock });
        }

        /// <summary>재입고 간격 (초).</summary>
        public const long RestockSeconds = 3600;

        /// <summary>재입고 시각이 지났으면 모든 상인의 재고를 채운다.</summary>
        public static void Restock(PlayerProfile p, long now)
        {
            // 간격보다 오래 남았으면 컴퓨터 시계가 뒤로 바로잡힌 것이다
            if (now < p.RestockAt && p.RestockAt - now <= RestockSeconds) return;
            p.StockBought.Clear();
            p.RestockAt = now + RestockSeconds;
        }

        string StockKey(TraderOffer o) => (Id ?? "") + ":" + o.ItemId + ":" + o.Count;

        /// <summary>남은 재고 (무제한이면 int.MaxValue).</summary>
        public int StockLeft(PlayerProfile p, TraderOffer o)
        {
            if (o.Stock <= 0) return int.MaxValue;
            p.StockBought.TryGetValue(StockKey(o), out int bought);
            return System.Math.Max(0, o.Stock - bought);
        }

        /// <summary>산 만큼 재고를 줄인다.</summary>
        public void TakeStock(PlayerProfile p, TraderOffer o, int times = 1)
        {
            if (o.Stock <= 0) return;
            p.StockBought.TryGetValue(StockKey(o), out int b);
            p.StockBought[StockKey(o)] = b + times;
        }

        /// <summary>등록된 모든 상인 (목록은 Data/Traders 에 있다).</summary>
        public static List<Trader> CreateAll() => new List<Trader>(TraderDatabase.All);

        public float RateFor(ItemDefinition d) => CategoryRates.TryGetValue(d.Category, out var r) ? r : BuyRate;

        /// <summary>물건 하나의 매입가. 배낭 내용물과 부착물은 각자 종류에 맞는 비율로 더한다.</summary>
        public int SellPriceOf(ItemInstance item)
        {
            int inner = 0, innerPrice = 0;
            if (item.Attachments != null)
                foreach (var a in item.Attachments) if (a != null) { inner += a.Value; innerPrice += SellPriceOf(a); }
            if (item.Contents != null)
                foreach (var it in item.Contents.Items) { inner += it.Value; innerPrice += SellPriceOf(it); }
            int own = item.Value - inner;
            return (int)(own * RateFor(item.Def)) + innerPrice;
        }

        /// <summary>가장 비싸게 사 주는 상인.</summary>
        public static Trader BestBuyer(IList<Trader> traders, ItemInstance item)
        {
            Trader best = null;
            int bestPrice = -1;
            foreach (var t in traders)
            {
                int p = t.SellPriceOf(item);
                if (p > bestPrice) { bestPrice = p; best = t; }
            }
            return best;
        }

        public enum BuyResult { Ok, NoMoney, NoSpace, LowLevel, LowLoyalty, OutOfStock }

        public BuyResult Buy(PlayerProfile profile, TraderOffer offer)
        {
            if (profile.Level < offer.RequiredLevel) return BuyResult.LowLevel;
            if (LoyaltyOf(profile) < offer.RequiredLoyalty) return BuyResult.LowLoyalty;
            if (StockLeft(profile, offer) <= 0) return BuyResult.OutOfStock;
            if (profile.Money < offer.Price) return BuyResult.NoMoney;
            var item = ItemDatabase.Create(offer.ItemId, offer.Count);
            if (item == null) return BuyResult.NoSpace;
            // 일부만 기존 묶음에 합쳐지고 실패하면 돈을 내지 않고 물건을 얻게 되므로, 통째로 들어갈 때만 산다
            if (!profile.Stash.CanFit(item) || !profile.Stash.TryAdd(item)) return BuyResult.NoSpace;
            TakeStock(profile, offer);
            profile.Money -= offer.Price;
            profile.TraderSpent[Id ?? ""] = SpentBy(profile) + offer.Price;
            return BuyResult.Ok;
        }

        /// <summary>창고에 있는 물건을 판다. 배낭 내용물도 함께 팔린다.</summary>
        public int Sell(PlayerProfile profile, ItemInstance item)
        {
            if (!ItemMoves.Exists(profile.Loadout, item)) return 0; // 그 사이 건네주거나 써 버린 물건
            int price = (int)(SellPriceOf(item) * HideoutLogic.SellMultiplier(profile));
            item.Owner?.Remove(item);
            var slot = profile.Loadout.SlotOf(item);
            if (slot.HasValue) profile.Loadout.Unequip(slot.Value);
            profile.Money += price;
            return price;
        }
    }

    /// <summary>상인 등록부.</summary>
    public static class TraderDatabase
    {
        static readonly List<Trader> s_All = new List<Trader>();

        public static IReadOnlyList<Trader> All => s_All;

        public static Trader Get(string id)
        {
            foreach (var t in s_All) if (t.Id == id) return t;
            return null;
        }

        public static void Register(Trader t) => Registry.Put(s_All, t, x => x.Id);
        public static bool Remove(string id) => s_All.RemoveAll(t => t.Id == id) > 0;
        public static void Clear() => s_All.Clear();
    }
}
