using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Loot
{
    public enum ContainerKind
    {
        /// <summary>잡동사니 상자</summary>
        Junk,
        /// <summary>무기 상자</summary>
        Weapons,
        /// <summary>의료 상자</summary>
        Medical,
        /// <summary>금고</summary>
        Safe,
        /// <summary>적 인형의 잔해</summary>
        EnemyBody,
    }

    public static class LootTable
    {
        public static string KindName(ContainerKind k)
        {
            switch (k)
            {
                case ContainerKind.Junk: return "잡동사니 상자";
                case ContainerKind.Weapons: return "무기 상자";
                case ContainerKind.Medical: return "의료 상자";
                case ContainerKind.Safe: return "금고";
                default: return "인형 잔해";
            }
        }

        public static void GridSize(ContainerKind k, out int w, out int h)
        {
            switch (k)
            {
                case ContainerKind.Weapons: w = 6; h = 4; break;
                case ContainerKind.Safe: w = 3; h = 3; break;
                case ContainerKind.Medical: w = 4; h = 3; break;
                case ContainerKind.EnemyBody: w = 6; h = 5; break;
                default: w = 5; h = 4; break;
            }
        }

        static bool Allowed(ContainerKind k, ItemDefinition d)
        {
            switch (k)
            {
                case ContainerKind.Junk: return d.Category == ItemCategory.Material || d.Category == ItemCategory.Valuable
                                                || d.Category == ItemCategory.Ammo || d.Category == ItemCategory.Food || d.Category == ItemCategory.Key || d.Id == "med_bandage";
                case ContainerKind.Weapons: return d.Category == ItemCategory.Weapon || d.Category == ItemCategory.Ammo
                                                   || d.Category == ItemCategory.Armor || d.Category == ItemCategory.Helmet
                                                   || d.Category == ItemCategory.Throwable || d.Category == ItemCategory.Attachment;
                case ContainerKind.Medical: return d.Category == ItemCategory.Medical || d.Id == "mat_chem" || d.Id == "mat_cloth" || d.Id == "drink_water";
                case ContainerKind.Safe: return d.Category == ItemCategory.Valuable;
                default: return d.Category != ItemCategory.Backpack;
            }
        }

        public static ItemDefinition Pick(ContainerKind k, Random rng)
        {
            int total = 0;
            var pool = new List<ItemDefinition>();
            foreach (var d in ItemDatabase.All)
            {
                if (!Allowed(k, d) || d.LootWeight <= 0) continue;
                int w = d.LootWeight;
                // 금고는 비싼 물건 가중
                if (k == ContainerKind.Safe && d.Rarity >= ItemRarity.Rare) w *= 3;
                pool.Add(d);
                total += w;
            }
            if (pool.Count == 0) return null;
            int roll = rng.Next(total);
            foreach (var d in pool)
            {
                int w = d.LootWeight;
                if (k == ContainerKind.Safe && d.Rarity >= ItemRarity.Rare) w *= 3;
                if (roll < w) return d;
                roll -= w;
            }
            return pool[pool.Count - 1];
        }

        public static ItemInstance MakeInstance(ItemDefinition d, Random rng)
        {
            int count = 1;
            if (d.Category == ItemCategory.Ammo) count = Math.Max(5, rng.Next(d.MaxStack / 3, d.MaxStack + 1));
            else if (d.IsStackable) count = rng.Next(1, d.MaxStack + 1);
            var it = new ItemInstance(d, count);
            if (d.Weapon != null)
            {
                it.LoadedAmmo = rng.Next(0, d.Weapon.MagazineSize + 1);
                it.Durability = Repair.GunMax * (0.45f + 0.5f * (float)rng.NextDouble());
            }
            if (d.Armor != null) it.Durability = d.Armor.MaxDurability * (0.4f + 0.6f * (float)rng.NextDouble());
            if (d.Medical != null && d.Medical.HealPool > 0)
                it.Durability = d.Medical.HealPool * (0.5f + 0.5f * (float)rng.NextDouble());
            return it;
        }

        /// <summary>상자를 채운다.</summary>
        public static void Fill(GridInventory grid, ContainerKind k, Random rng, float richness = 1f)
        {
            int min, max;
            switch (k)
            {
                case ContainerKind.Safe: min = 1; max = 3; break;
                case ContainerKind.Weapons: min = 1; max = 4; break;
                case ContainerKind.EnemyBody: min = 1; max = 3; break;
                default: min = 1; max = 5; break;
            }
            int n = (int)Math.Round(rng.Next(min, max + 1) * richness);
            for (int i = 0; i < n; i++)
            {
                var d = Pick(k, rng);
                if (d == null) continue;
                grid.TryAdd(MakeInstance(d, rng));
            }
        }
    }
}
