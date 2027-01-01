using System;
using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 임시 대원 출격: 내 장비 대신 보급받은 허름한 장비로 나간다.
    /// 죽어도 잃는 것이 없고, 살아 나오면 가져온 것을 모두 창고에 넣는다. 다시 나가려면 대기 시간이 필요하다.
    /// </summary>
    public static class OperatorRun
    {
        public const long CooldownSeconds = 15 * 60;

        /// <summary>출격 동안 맡아 두는 원래 장비.</summary>
        public sealed class Held
        {
            public readonly ItemInstance[] Slots = new ItemInstance[Loadout.SlotCount];
            public readonly List<ItemInstance> Pockets = new List<ItemInstance>();
            public readonly List<ItemInstance> Secure = new List<ItemInstance>();
        }

        /// <summary>남은 대기 시간. 대기 시간보다 길게 남았으면 컴퓨터 시계가 뒤로 바로잡힌 것이므로 기다리지 않는다.</summary>
        public static long SecondsLeft(PlayerProfile p, long nowUnix)
        {
            long left = p.OperatorReadyAt - nowUnix;
            return left > CooldownSeconds ? 0 : Math.Max(0, left);
        }

        public static bool IsReady(PlayerProfile p, long nowUnix) => SecondsLeft(p, nowUnix) == 0;

        /// <summary>원래 장비를 맡기고 임시 장비를 입힌다.</summary>
        public static Held Begin(PlayerProfile p, Random rng, long nowUnix)
        {
            var lo = p.Loadout;
            var held = new Held();
            for (int i = 0; i < lo.Slots.Length; i++)
            {
                held.Slots[i] = lo.Slots[i];
                lo.Slots[i] = null;
            }
            foreach (var it in new List<ItemInstance>(lo.Pockets.Items))
            {
                lo.Pockets.Remove(it);
                held.Pockets.Add(it);
            }
            foreach (var it in new List<ItemInstance>(lo.Secure.Items))
            {
                lo.Secure.Remove(it);
                held.Secure.Add(it);
            }
            Equip(p, rng);
            p.OperatorReadyAt = nowUnix + CooldownSeconds;
            return held;
        }

        static void Equip(PlayerProfile p, Random rng)
        {
            var lo = p.Loadout;
            int lv = p.Level;
            string[] guns = lv >= 4 ? new[] { "wpn_hg_t1", "wpn_smg_t2", "wpn_sg_t2", "wpn_ar_t2" } : new[] { "wpn_hg_t1", "wpn_smg_t2", "wpn_sg_t2" };
            // 모드가 지운 총은 빼고 고른다. 하나도 없으면 등록된 첫 총
            guns = Array.FindAll(guns, id => ItemDatabase.Get(id)?.Weapon != null);
            if (guns.Length == 0)
                foreach (var d in ItemDatabase.All) if (d.Weapon != null) { guns = new[] { d.Id }; break; }
            var gun = guns.Length > 0 ? ItemDatabase.Create(guns[rng.Next(guns.Length)]) : null;
            var w = gun?.Def.Weapon;
            lo.Equip(EquipSlot.Primary1, gun);
            if (w != null && w.Class != WeaponClass.HG && rng.NextDouble() < 0.35)
            {
                var side = ItemDatabase.Create("wpn_hg_t1");
                lo.Equip(EquipSlot.Primary2, side);
            }
            if (rng.NextDouble() < 0.4) lo.Equip(EquipSlot.Armor, Worn(ItemDatabase.Create("arm_body_t1"), rng));
            if (rng.NextDouble() < 0.25) lo.Equip(EquipSlot.Helmet, Worn(ItemDatabase.Create("arm_head_t1"), rng));
            if (rng.NextDouble() < 0.3) lo.Equip(EquipSlot.Boots, ItemDatabase.Create("arm_feet_t1"));
            if (rng.NextDouble() < 0.55) lo.Equip(EquipSlot.Backpack, ItemDatabase.Create("bag_small"));

            if (w != null) lo.TryAddCarried(ItemDatabase.Create(w.AmmoId, Math.Max(w.MagazineSize, w.MagazineSize * (1 + rng.Next(2)))));
            lo.TryAddCarried(ItemDatabase.Create("med_bandage"));
            if (rng.NextDouble() < 0.5) lo.TryAddCarried(ItemDatabase.Create(rng.NextDouble() < 0.5 ? "med_kit" : "med_tourniquet"));
            if (rng.NextDouble() < 0.2) lo.TryAddCarried(ItemDatabase.Create("thr_frag"));
            lo.TryAddCarried(ItemDatabase.Create(rng.NextDouble() < 0.5 ? "drink_water" : "drink_soda"));
            // 임시 대원도 절반은 식칼을 3번 근접 무기 칸에 찬다 (앞의 난수 순서를 바꾸지 않게 맨 뒤에서 뽑는다)
            if (rng.NextDouble() < 0.5) lo.Equip(EquipSlot.Melee, ItemDatabase.Create("mel_kitchen"));
        }

        static ItemInstance Worn(ItemInstance it, Random rng)
        {
            if (it?.Def.Armor != null) it.Durability = it.Def.Armor.MaxDurability * (0.35f + 0.4f * (float)rng.NextDouble());
            return it;
        }

        /// <summary>지역에 들어가지도 못했을 때: 원래 장비를 돌려주고, 나가지 않았으므로 대기 시간도 물린다.</summary>
        public static void Cancel(PlayerProfile p, Held held)
        {
            Finish(p, held, false, null);
            p.OperatorReadyAt = 0;
        }

        /// <summary>
        /// 출격이 끝나면 부른다. 살아 나왔으면 가지고 온 물건을 창고에 넣고, 자리가 없으면 상인에게 팔아 돈으로 받는다.
        /// 원래 장비는 그대로 돌려준다. 판 금액을 돌려준다.
        /// </summary>
        public static long Finish(PlayerProfile p, Held held, bool survived, Trader trader)
        {
            var lo = p.Loadout;
            long sold = 0;
            if (survived)
            {
                foreach (var it in new List<ItemInstance>(lo.AllTopLevel()))
                {
                    var slot = lo.SlotOf(it);
                    if (slot.HasValue) lo.Unequip(slot.Value);
                    else it.Owner?.Remove(it);
                    if (!p.Stash.TryAdd(it))
                    {
                        long price = trader != null ? trader.SellPriceOf(it) : it.Value / 2;
                        p.Money += price;
                        sold += price;
                    }
                }
            }
            // 죽었어도 보안 상자에 넣어 온 것은 창고로
            foreach (var it in new List<ItemInstance>(lo.Secure.Items))
            {
                lo.Secure.Remove(it);
                if (!p.Stash.TryAdd(it))
                {
                    long price = trader != null ? trader.SellPriceOf(it) : it.Value / 2;
                    p.Money += price;
                    sold += price;
                }
            }
            lo.Clear();
            lo.Secure.Clear();
            if (held != null)
            {
                for (int i = 0; i < lo.Slots.Length; i++) lo.Slots[i] = held.Slots[i];
                foreach (var it in held.Pockets)
                    if (!lo.Pockets.TryPlace(it, it.X, it.Y, it.Rotated) && !lo.Pockets.TryAdd(it) && !p.Stash.TryAdd(it))
                        p.Money += it.Value / 2;
                foreach (var it in held.Secure)
                    if (!lo.Secure.TryPlace(it, it.X, it.Y, it.Rotated) && !lo.Secure.TryAdd(it) && !p.Stash.TryAdd(it))
                        p.Money += it.Value / 2;
            }
            return sold;
        }
    }
}
