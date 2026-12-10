using System.Collections.Generic;
using Dollcov.Core.Items;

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

        void Offer(string id, int count = 1, float markup = 1.25f, int level = 1, int loyalty = 1)
        {
            var d = ItemDatabase.Get(id);
            int stock = d.Category == ItemCategory.Ammo || d.Rarity == ItemRarity.Common ? 0
                : d.Rarity == ItemRarity.Uncommon ? 5 : d.Rarity == ItemRarity.Rare ? 3 : 1;
            Offers.Add(new TraderOffer { ItemId = id, Count = count, Price = (int)(d.BasePrice * count * markup), RequiredLevel = level, RequiredLoyalty = loyalty, Stock = stock });
        }

        /// <summary>재입고 간격 (초).</summary>
        public const long RestockSeconds = 3600;

        /// <summary>재입고 시각이 지났으면 모든 상인의 재고를 채운다.</summary>
        public static void Restock(PlayerProfile p, long now)
        {
            if (now < p.RestockAt) return;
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

        /// <summary>보급상: 의료품, 음식, 방어구, 가방, 재료.</summary>
        public static Trader CreateDefault()
        {
            var t = new Trader
            {
                Id = "mira", Name = "보급상 미라", Specialty = "의료품 · 음식 · 방어구 · 가방 · 재료",
                Greeting = "살아서 돌아왔네? 필요한 거 있으면 말해.", BuyRate = 0.55f,
            };
            t.CategoryRates[ItemCategory.Medical] = 0.6f;
            t.CategoryRates[ItemCategory.Food] = 0.6f;
            t.CategoryRates[ItemCategory.Weapon] = 0.45f;
            t.CategoryRates[ItemCategory.Attachment] = 0.45f;
            t.Offer("wpn_p9");
            t.Offer("ammo_9", 30);
            t.Offer("food_bar", 1, 1.3f);
            t.Offer("drink_water", 1, 1.3f);
            t.Offer("drink_soda", 1, 1.3f);
            t.Offer("food_can", 1, 1.3f, 2);
            t.Offer("med_bandage");
            t.Offer("med_tourniquet");
            t.Offer("med_splint");
            t.Offer("med_kit");
            t.Offer("med_painkiller", 1, 1.25f, 2);
            t.Offer("med_surgery", 1, 1.4f, 5, 2);
            t.Offer("hel_light", 1, 1.25f, 2);
            t.Offer("hel_heavy", 1, 1.4f, 5, 2);
            t.Offer("arm_light");
            t.Offer("arm_tactical", 1, 1.4f, 4, 2);
            t.Offer("arm_heavy", 1, 1.55f, 7, 3);
            t.Offer("bag_small");
            t.Offer("bag_tactical", 1, 1.25f, 2);
            t.Offer("mat_powder", 1, 1.4f, 2);
            t.Offer("mat_cloth", 2, 1.4f);
            t.Offer("mat_chem", 1, 1.5f, 3, 2);
            t.Offer("mat_battery", 1, 1.5f, 4, 3);
            t.Offer("key_cache", 1, 1.6f, 3, 2);
            return t;
        }

        /// <summary>총포상: 무기, 탄, 부착물, 수류탄.</summary>
        public static Trader CreateGunsmith()
        {
            var t = new Trader
            {
                Id = "kasha", Name = "총포상 카샤", Specialty = "무기 · 탄 · 부착물 · 수류탄",
                Greeting = "총은 거짓말을 안 해. 돈만 제대로 내면 나도 안 하지.", BuyRate = 0.4f,
            };
            t.CategoryRates[ItemCategory.Weapon] = 0.62f;
            t.CategoryRates[ItemCategory.Ammo] = 0.6f;
            t.CategoryRates[ItemCategory.Attachment] = 0.62f;
            t.CategoryRates[ItemCategory.Throwable] = 0.6f;
            t.CategoryRates[ItemCategory.Valuable] = 0.5f;
            t.Offer("wpn_p9", 1, 1.2f);
            t.Offer("wpn_mk");
            t.Offer("wpn_mp", 1, 1.25f, 2);
            t.Offer("wpn_carbine", 1, 1.35f, 3, 2);
            t.Offer("wpn_bolt", 1, 1.45f, 5, 2);
            t.Offer("wpn_lmg", 1, 1.6f, 8, 3);
            t.Offer("wpn_sg", 1, 1.25f, 2);
            t.Offer("wpn_ar", 1, 1.4f, 3, 2);
            t.Offer("wpn_dmr", 1, 1.5f, 6, 3);
            t.Offer("ammo_9", 30, 1.2f);
            t.Offer("ammo_12g", 10, 1.25f, 2);
            t.Offer("ammo_556", 30, 1.25f, 3);
            t.Offer("ammo_762", 10, 1.3f, 5, 2);
            t.Offer("ammo_12g_slug", 10, 1.3f, 2, 2);
            t.Offer("ammo_9_ap", 30, 1.35f, 3, 2);
            t.Offer("ammo_556_ap", 30, 1.4f, 5, 3);
            t.Offer("ammo_762_ap", 10, 1.5f, 7, 3);
            t.Offer("thr_frag", 1, 1.3f, 2);
            t.Offer("thr_smoke", 1, 1.3f, 2);
            t.Offer("thr_flash", 1, 1.3f, 3);
            t.Offer("att_comp", 1, 1.3f, 2);
            t.Offer("att_dot", 1, 1.3f, 3);
            t.Offer("att_suppressor", 1, 1.4f, 4, 2);
            t.Offer("att_mag", 1, 1.35f, 4, 2);
            t.Offer("att_scope", 1, 1.5f, 6, 3);
            return t;
        }

        public static List<Trader> CreateAll() => new List<Trader> { CreateDefault(), CreateGunsmith() };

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
            if (!profile.Stash.TryAdd(item)) return BuyResult.NoSpace;
            if (offer.Stock > 0)
            {
                profile.StockBought.TryGetValue(StockKey(offer), out int b);
                profile.StockBought[StockKey(offer)] = b + 1;
            }
            profile.Money -= offer.Price;
            profile.TraderSpent[Id ?? ""] = SpentBy(profile) + offer.Price;
            return BuyResult.Ok;
        }

        /// <summary>창고에 있는 물건을 판다. 배낭 내용물도 함께 팔린다.</summary>
        public int Sell(PlayerProfile profile, ItemInstance item)
        {
            int price = SellPriceOf(item);
            item.Owner?.Remove(item);
            var slot = profile.Loadout.SlotOf(item);
            if (slot.HasValue) profile.Loadout.Unequip(slot.Value);
            profile.Money += price;
            return price;
        }
    }
}
