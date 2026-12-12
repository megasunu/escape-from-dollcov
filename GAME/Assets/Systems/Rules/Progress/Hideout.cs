using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    public enum StationType
    {
        /// <summary>작업대: 제작 단계를 연다</summary>
        Workbench,
        /// <summary>창고 확장</summary>
        Storage,
        /// <summary>의무실: 출격 때 구급 물품 지급</summary>
        Infirmary,
        /// <summary>훈련실: 경험치 증가</summary>
        Training,
        /// <summary>발전기: 시간이 지나면 돈이 쌓인다</summary>
        Generator,
        /// <summary>주방: 음식을 만든다</summary>
        Kitchen,
    }

    /// <summary>시설 단계를 올릴 때 맡은 동료 인형에게 필요한 것.</summary>
    public enum CompanionNeed
    {
        None,
        /// <summary>맡은 동료가 합류해 있어야 한다 (4단계).</summary>
        Joined,
        /// <summary>맡은 동료의 신뢰도 최대 + 전용 의뢰 완료 (5단계).</summary>
        Bonded,
    }

    public sealed class StationLevel
    {
        public int Money;
        public List<KeyValuePair<string, int>> Items = new List<KeyValuePair<string, int>>();
        public int RequiredPlayerLevel = 1;
        public string Effect;
        public CompanionNeed Companion;
    }

    public sealed class StationDefinition
    {
        public StationType Type;
        public string Name;
        public string Description;
        /// <summary>[0]은 1단계로 올리는 비용</summary>
        public List<StationLevel> Levels = new List<StationLevel>();
        public int MaxLevel => Levels.Count;
    }

    public sealed class Recipe
    {
        public string Id;
        public string OutputId;
        public int OutputCount = 1;
        /// <summary>이 단계 이상인 시설(Station)에서 만든다. 이름은 예전 모드와 맞추려고 그대로 둔다.</summary>
        public int WorkbenchLevel = 1;
        public StationType Station = StationType.Workbench;
        public List<KeyValuePair<string, int>> Inputs = new List<KeyValuePair<string, int>>();
    }

    /// <summary>은신처 시설과 제작법 등록부. 목록은 Data/Hideout 에 있다.</summary>
    public static class HideoutDatabase
    {
        static readonly List<StationDefinition> s_Stations = new List<StationDefinition>();
        static readonly List<Recipe> s_Recipes = new List<Recipe>();

        public static IReadOnlyList<StationDefinition> Stations => s_Stations;
        public static IReadOnlyList<Recipe> Recipes => s_Recipes;

        public static StationDefinition Get(StationType t)
        {
            foreach (var s in s_Stations) if (s.Type == t) return s;
            return null;
        }

        public static Recipe GetRecipe(string id)
        {
            foreach (var r in s_Recipes) if (r.Id == id) return r;
            return null;
        }

        public static void RegisterStation(StationDefinition st) => Registry.Put(s_Stations, st, x => x.Type.ToString());
        public static void RegisterRecipe(Recipe r) => Registry.Put(s_Recipes, r, x => x.Id);
        public static bool RemoveRecipe(string id) => s_Recipes.RemoveAll(r => r.Id == id) > 0;

        public static void Clear()
        {
            s_Stations.Clear();
            s_Recipes.Clear();
        }
    }

    public static class HideoutLogic
    {
        /// <summary>시설 종류 수 (프로필의 단계 칸 수).</summary>
        public const int StationCount = 6;

        public static int LevelOf(PlayerProfile p, StationType t)
        {
            int i = (int)t;
            return i < p.StationLevels.Length ? p.StationLevels[i] : 0;
        }

        /// <summary>발전기가 한 시간에 버는 돈.</summary>
        public static int GeneratorRate(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Generator);
            int[] rate = { 0, 1500, 4000, 5500, 7000, 9000 };
            return rate[System.Math.Max(0, System.Math.Min(lv, rate.Length - 1))];
        }

        public const long GeneratorCapSeconds = 24 * 3600;

        /// <summary>지금 거둘 수 있는 돈.</summary>
        public static long GeneratorPending(PlayerProfile p, long now)
        {
            int rate = GeneratorRate(p);
            if (rate <= 0 || p.GeneratorSince <= 0) return 0;
            long secs = System.Math.Min(GeneratorCapSeconds, System.Math.Max(0, now - p.GeneratorSince));
            return secs * rate / 3600;
        }

        /// <summary>쌓인 돈을 거둔다. 거둔 금액.</summary>
        public static long CollectGenerator(PlayerProfile p, long now)
        {
            long got = GeneratorPending(p, now);
            p.Money += got;
            p.GeneratorSince = now;
            return got;
        }

        static bool HasItems(PlayerProfile p, List<KeyValuePair<string, int>> items)
        {
            foreach (var kv in items) if (p.Stash.CountOf(kv.Key) < kv.Value) return false;
            return true;
        }

        static void TakeItems(PlayerProfile p, List<KeyValuePair<string, int>> items)
        {
            foreach (var kv in items) p.Stash.Consume(kv.Key, kv.Value);
        }

        public enum Result { Ok, MaxLevel, NoMoney, NoItems, LowLevel, NoSpace, NoCompanion, NoBond }

        public static Result CanUpgrade(PlayerProfile p, StationType t)
        {
            var def = HideoutDatabase.Get(t);
            int lv = LevelOf(p, t);
            if (lv >= def.MaxLevel) return Result.MaxLevel;
            var next = def.Levels[lv];
            if (p.Level < next.RequiredPlayerLevel) return Result.LowLevel;
            if (next.Companion == CompanionNeed.Joined && !CompanionLogic.StationHasCompanion(p, t)) return Result.NoCompanion;
            if (next.Companion == CompanionNeed.Bonded && !CompanionLogic.StationBonded(p, t)) return Result.NoBond;
            if (p.Money < next.Money) return Result.NoMoney;
            if (!HasItems(p, next.Items)) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Upgrade(PlayerProfile p, StationType t)
        {
            var r = CanUpgrade(p, t);
            if (r != Result.Ok) return r;
            var next = HideoutDatabase.Get(t).Levels[LevelOf(p, t)];
            p.Money -= next.Money;
            TakeItems(p, next.Items);
            p.StationLevels[(int)t]++;
            if (t == StationType.Storage) p.ApplyStashSize();
            return Result.Ok;
        }

        public static Result CanCraft(PlayerProfile p, Recipe r)
        {
            if (LevelOf(p, r.Station) < r.WorkbenchLevel) return Result.LowLevel;
            if (!HasItems(p, r.Inputs)) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Craft(PlayerProfile p, Recipe r)
        {
            var c = CanCraft(p, r);
            if (c != Result.Ok) return c;
            var item = ItemDatabase.Create(r.OutputId, OutputCount(p, r));
            // 공간 먼저 확인: 임시로 넣어 보고 실패하면 취소
            if (!p.Stash.TryAdd(item)) return Result.NoSpace;
            TakeItems(p, r.Inputs);
            CompanionLogic.OnCrafted(p, r.Station);
            return Result.Ok;
        }

        /// <summary>실제로 만들어지는 수: 맡은 동료가 있으면 조금 더 나온다.</summary>
        public static int OutputCount(PlayerProfile p, Recipe r)
            => CompanionLogic.BonusCount(r.OutputCount, CompanionLogic.CraftBonus(p, r.Station));

        public static int ExtraStashRows(int storageLevel)
        {
            int[] rows = { 0, 8, 16, 26, 34, 44 };
            return rows[System.Math.Max(0, System.Math.Min(storageLevel, rows.Length - 1))];
        }

        public static float XpMultiplier(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Training);
            float[] mul = { 1f, 1.1f, 1.25f, 1.35f, 1.45f, 1.6f };
            return mul[System.Math.Max(0, System.Math.Min(lv, mul.Length - 1))];
        }

        /// <summary>의무실 출격 지원품.</summary>
        public static void GiveRaidSupplies(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Infirmary);
            if (lv >= 1) p.Loadout.TryAddCarried(ItemDatabase.Create("med_bandage"));
            if (lv >= 2) p.Loadout.TryAddCarried(ItemDatabase.Create("med_painkiller"));
            if (lv >= 3) p.Loadout.TryAddCarried(ItemDatabase.Create("med_splint"));
            if (lv >= 4) p.Loadout.TryAddCarried(ItemDatabase.Create("med_tourniquet"));
            if (lv >= 5) p.Loadout.TryAddCarried(ItemDatabase.Create("med_kit"));
        }
    }
}
