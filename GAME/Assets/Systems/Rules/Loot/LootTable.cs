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

    /// <summary>상자 종류 하나의 설정: 이름, 칸 크기, 들어가는 물건 개수와 종류.</summary>
    public sealed class ContainerDefinition
    {
        public ContainerKind Kind;
        public string Name;
        public int Width = 5;
        public int Height = 4;
        public int MinItems = 1;
        public int MaxItems = 5;
        /// <summary>들어갈 수 있는 물건 종류. 비우면 모든 종류.</summary>
        public List<ItemCategory> Categories = new List<ItemCategory>();
        /// <summary>종류와 상관없이 들어갈 수 있는 물건 이름표.</summary>
        public List<string> ExtraItems = new List<string>();
        /// <summary>들어갈 수 없는 물건 종류.</summary>
        public List<ItemCategory> Excluded = new List<ItemCategory>();
        /// <summary>가장 높은 등급(3등급) 물건이 뽑힐 가중치 배수.</summary>
        public int RareWeightMul = 1;

        public bool Allows(ItemDefinition d)
        {
            if (Excluded.Contains(d.Category)) return false;
            if (ExtraItems.Contains(d.Id)) return true;
            return Categories.Count == 0 || Categories.Contains(d.Category);
        }
    }

    /// <summary>상자 종류 등록부. 목록은 Data/Loot 에 있다.</summary>
    public static class ContainerDatabase
    {
        static readonly List<ContainerDefinition> s_All = new List<ContainerDefinition>();
        static readonly ContainerDefinition s_Fallback = new ContainerDefinition { Name = "상자" };

        public static IReadOnlyList<ContainerDefinition> All => s_All;

        public static ContainerDefinition Get(ContainerKind k)
        {
            foreach (var c in s_All) if (c.Kind == k) return c;
            return s_Fallback;
        }

        public static void Register(ContainerDefinition c) => Registry.Put(s_All, c, x => x.Kind.ToString());
        public static void Clear() => s_All.Clear();
    }

    public static class LootTable
    {
        public static string KindName(ContainerKind k) => ContainerDatabase.Get(k).Name;

        public static void GridSize(ContainerKind k, out int w, out int h)
        {
            var c = ContainerDatabase.Get(k);
            w = c.Width;
            h = c.Height;
        }

        static int WeightOf(ContainerDefinition c, ItemDefinition d)
            => d.Tier >= ItemTiers.Highest ? d.LootWeight * c.RareWeightMul : d.LootWeight;

        public static ItemDefinition Pick(ContainerKind k, Random rng)
        {
            var c = ContainerDatabase.Get(k);
            int total = 0;
            var pool = new List<ItemDefinition>();
            foreach (var d in ItemDatabase.All)
            {
                if (!c.Allows(d) || d.LootWeight <= 0) continue;
                pool.Add(d);
                total += WeightOf(c, d);
            }
            if (pool.Count == 0) return null;
            int roll = rng.Next(total);
            foreach (var d in pool)
            {
                int w = WeightOf(c, d);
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

        /// <summary>
        /// 꼭 나와야 하는 전리품(왕관·동력핵 등)을 오른쪽 아래 구석부터 놓는다.
        /// 다른 물건은 왼쪽 위부터 채워지므로, 먼저 구석에 두면 큰 장비가 들어갈 자리를 덜 깎는다.
        /// </summary>
        public static bool PlaceInCorner(GridInventory grid, ItemInstance item)
        {
            if (item == null) return false; // 모드가 지운 물건
            for (int y = grid.Height - item.Def.Height; y >= 0; y--)
                for (int x = grid.Width - item.Def.Width; x >= 0; x--)
                    if (grid.TryPlace(item, x, y, false)) return true;
            return grid.TryAdd(item);
        }

        /// <summary>상자를 채운다.</summary>
        public static void Fill(GridInventory grid, ContainerKind k, Random rng, float richness = 1f)
        {
            var c = ContainerDatabase.Get(k);
            int n = (int)Math.Round(rng.Next(c.MinItems, c.MaxItems + 1) * richness);
            for (int i = 0; i < n; i++)
            {
                var d = Pick(k, rng);
                if (d == null) continue;
                grid.TryAdd(MakeInstance(d, rng));
            }
        }
    }
}
