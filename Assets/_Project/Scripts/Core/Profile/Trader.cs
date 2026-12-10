using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Profile
{
    public sealed class TraderOffer
    {
        public string ItemId;
        public int Count = 1;
        public int Price;
    }

    /// <summary>
    /// 은신처 상인. 물건을 팔고, 플레이어의 물건을 기본가의 일정 비율로 사들인다.
    /// </summary>
    public sealed class Trader
    {
        public string Name;
        public string Greeting;
        public float BuyRate = 0.55f;
        public readonly List<TraderOffer> Offers = new List<TraderOffer>();

        public static Trader CreateDefault()
        {
            var t = new Trader { Name = "보급상 미라", Greeting = "살아서 돌아왔네? 필요한 거 있으면 말해." };
            void Offer(string id, int count = 1, float markup = 1.25f)
            {
                var d = ItemDatabase.Get(id);
                t.Offers.Add(new TraderOffer { ItemId = id, Count = count, Price = (int)(d.BasePrice * count * markup) });
            }
            Offer("wpn_p9");
            Offer("wpn_mk");
            Offer("wpn_sg");
            Offer("wpn_ar", 1, 1.4f);
            Offer("ammo_9", 30);
            Offer("ammo_12g", 10);
            Offer("ammo_556", 30);
            Offer("ammo_762", 10);
            Offer("med_bandage");
            Offer("med_tourniquet");
            Offer("med_splint");
            Offer("med_kit");
            Offer("med_painkiller");
            Offer("arm_light");
            Offer("arm_tactical", 1, 1.4f);
            Offer("bag_small");
            Offer("bag_tactical");
            return t;
        }

        public int SellPriceOf(ItemInstance item) => (int)(item.Value * BuyRate);

        public enum BuyResult { Ok, NoMoney, NoSpace }

        public BuyResult Buy(PlayerProfile profile, TraderOffer offer)
        {
            if (profile.Money < offer.Price) return BuyResult.NoMoney;
            var item = ItemDatabase.Create(offer.ItemId, offer.Count);
            if (!profile.Stash.TryAdd(item)) return BuyResult.NoSpace;
            profile.Money -= offer.Price;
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
