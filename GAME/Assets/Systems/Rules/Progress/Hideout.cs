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
        /// <summary>재배실: 출격할 때마다 작물이 자란다</summary>
        Garden,
        /// <summary>거래소: 팔 때 값을 더 받는다</summary>
        Exchange,
        /// <summary>재봉실: 가방과 방어구를 짓는다</summary>
        Tailor,
        /// <summary>화학실: 약품을 조합한다</summary>
        Lab,
        /// <summary>연구실: 인간 시대 유물을 해독한다</summary>
        Study,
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
        /// <summary>협업 제작: 시설 담당 동료와 함께 이 동료도 합류해 있어야 한다.</summary>
        public string Partner;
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
        public const int StationCount = 11;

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

        /// <summary>발전기를 처음 돌리면 그때부터 돈이 쌓인다. 적힌 시각이 지금보다 뒤면(앞서 가던 컴퓨터 시계가 바로잡힘) 지금으로 고친다. 시각을 새로 적었으면 참 (저장해야 한다).</summary>
        public static bool StartGenerator(PlayerProfile p, long now)
        {
            if (LevelOf(p, StationType.Generator) <= 0 || (p.GeneratorSince > 0 && p.GeneratorSince <= now)) return false;
            p.GeneratorSince = now;
            return true;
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

        /// <summary>
        /// 시설을 한 단계 올린다. now 를 주면 발전기에 쌓여 있던 돈은 옛 단계의 벌이로 셈해 그대로 이어 준다
        /// (그러지 않으면 밀린 시간이 모두 새 단계의 벌이로 바뀐다).
        /// </summary>
        public static Result Upgrade(PlayerProfile p, StationType t, long now = 0)
        {
            var r = CanUpgrade(p, t);
            if (r != Result.Ok) return r;
            var next = HideoutDatabase.Get(t).Levels[LevelOf(p, t)];
            long pending = t == StationType.Generator && now > 0 ? GeneratorPending(p, now) : 0;
            p.Money -= next.Money;
            TakeItems(p, next.Items);
            p.StationLevels[(int)t]++;
            if (pending > 0) p.GeneratorSince = now - pending * 3600 / GeneratorRate(p);
            if (t == StationType.Storage) p.ApplyStashSize();
            if (t == StationType.Garden) StartGarden(p);
            return Result.Ok;
        }

        public static Result CanCraft(PlayerProfile p, Recipe r)
        {
            if (LevelOf(p, r.Station) < r.WorkbenchLevel) return Result.LowLevel;
            if (!string.IsNullOrEmpty(r.Partner))
            {
                var keeper = CompanionDatabase.ForStation(r.Station);
                if ((keeper != null && !CompanionLogic.IsJoined(p, keeper.Id)) || !CompanionLogic.IsJoined(p, r.Partner)) return Result.NoCompanion;
            }
            if (!HasItems(p, InputsFor(p, r))) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Craft(PlayerProfile p, Recipe r)
        {
            var c = CanCraft(p, r);
            if (c != Result.Ok) return c;
            // 묶음 한도에 맞춰 나눠 넣는다. 자리가 모자라면 창고는 그대로 둔다.
            var made = ItemDatabase.CreateStacks(r.OutputId, OutputCount(p, r));
            if (made.Count == 0) return Result.NoItems; // 모드가 지운 물건
            if (!p.Stash.TryAddAll(made)) return Result.NoSpace;
            TakeItems(p, InputsFor(p, r));
            CompanionLogic.OnCrafted(p, r.Station);
            if (!string.IsNullOrEmpty(r.Partner)) CompanionLogic.OnCraftedBy(p, r.Partner);
            return Result.Ok;
        }

        /// <summary>실제로 만들어지는 수: 맡은 동료가 있으면 조금 더 나온다.</summary>
        public static int OutputCount(PlayerProfile p, Recipe r)
        {
            int n = CompanionLogic.BonusCount(r.OutputCount, CompanionLogic.CraftBonus(p, r.Station) + DwellingLogic.BranchCraftBonus(p, r.Station));
            // 협업 제작: 두 동료가 친하면 하나 더. 하나만 나오는 제작은 두 배가 되므로 대신 재료를 아낀다 (InputsFor)
            if (r.OutputCount > 1 && FriendlyCraft(p, r)) n++;
            return n;
        }

        /// <summary>협업 제작의 두 동료가 친한 사이인지.</summary>
        public static bool FriendlyCraft(PlayerProfile p, Recipe r)
        {
            if (string.IsNullOrEmpty(r.Partner)) return false;
            var keeper = CompanionDatabase.ForStation(r.Station);
            return keeper != null && CompanionLogic.PairFriends(p, keeper.Id, r.Partner);
        }

        /// <summary>실제로 드는 재료: 하나만 나오는 협업 제작은 두 동료가 친하면 가장 많이 드는 재료를 하나 덜 쓴다 (하나씩만 들면 그대로).</summary>
        public static List<KeyValuePair<string, int>> InputsFor(PlayerProfile p, Recipe r)
        {
            if (r.OutputCount > 1 || !FriendlyCraft(p, r)) return r.Inputs;
            int most = -1;
            for (int i = 0; i < r.Inputs.Count; i++)
                if (r.Inputs[i].Value > 1 && (most < 0 || r.Inputs[i].Value > r.Inputs[most].Value)) most = i;
            if (most < 0) return r.Inputs;
            var list = new List<KeyValuePair<string, int>>(r.Inputs);
            list[most] = new KeyValuePair<string, int>(list[most].Key, list[most].Value - 1);
            return list;
        }

        // ── 재배실: 출격 횟수로 자란다 ──

        /// <summary>쌓아 둘 수 있는 수확 횟수.</summary>
        public static int GardenCap(int level) => level <= 0 ? 0 : 2 + level;

        /// <summary>아늑함 3단계 +1, 보급 가지 +2.</summary>
        public static int GardenCapOf(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Garden);
            if (lv <= 0) return 0;
            return GardenCap(lv) + (DwellingLogic.CozyLevel(p) >= 3 ? 1 : 0) + (DwellingLogic.BranchOf(p) == Branch.Supply ? 2 : 0);
        }

        /// <summary>지금 거둘 수 있는 수확 횟수.</summary>
        public static int GardenPending(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Garden);
            if (lv <= 0 || p.GardenSince < 0) return 0;
            return System.Math.Min(GardenCapOf(p), System.Math.Max(0, p.Stats.Raids - p.GardenSince));
        }

        /// <summary>수확 한 번에 나오는 것.</summary>
        /// <summary>담당 정원사가 있으면 채소가, 유대가 깊으면 과일도 하나씩 더 자란다 (0·1·2).</summary>
        public static int GardenBonus(PlayerProfile p)
        {
            var c = CompanionDatabase.ForStation(StationType.Garden);
            if (c == null || !CompanionLogic.IsJoined(p, c.Id)) return 0;
            return CompanionLogic.IsBonded(p, c.Id) ? 2 : 1;
        }

        public static List<KeyValuePair<string, int>> GardenYield(int level, int bonus = 0)
        {
            var l = new List<KeyValuePair<string, int>>();
            if (level >= 1) l.Add(new KeyValuePair<string, int>("crop_veg", (level >= 3 ? 2 : 1) + (bonus >= 1 ? 1 : 0)));
            if (bonus >= 2) l.Add(new KeyValuePair<string, int>("crop_fruit", 1));
            if (level >= 2) l.Add(new KeyValuePair<string, int>("crop_herb", level >= 4 ? 2 : 1));
            if (level >= 3) l.Add(new KeyValuePair<string, int>("crop_fruit", level >= 4 ? 2 : 1));
            if (level >= 5) l.Add(new KeyValuePair<string, int>("crop_rare", 1));
            return l;
        }

        /// <summary>재배실을 처음 지으면 그때부터 자란다.</summary>
        public static void StartGarden(PlayerProfile p)
        {
            if (p.GardenSince < 0 && LevelOf(p, StationType.Garden) > 0) p.GardenSince = p.Stats.Raids;
        }

        /// <summary>작물을 거둔다. 창고에 자리가 모자라면 남은 수확은 그대로 둔다. 거둔 수확 횟수.</summary>
        public static int CollectGarden(PlayerProfile p)
        {
            int n = GardenPending(p);
            int lv = LevelOf(p, StationType.Garden);
            int done = 0;
            for (int i = 0; i < n; i++)
            {
                var items = new List<ItemInstance>();
                foreach (var kv in GardenYield(lv, GardenBonus(p)))
                    items.AddRange(ItemDatabase.CreateStacks(kv.Key, kv.Value));
                if (!p.Stash.TryAddAll(items)) break;
                done++;
            }
            // 거둔 만큼만 시계를 당긴다. 상한에 걸려 버려진 몫은 없앤다.
            if (done > 0) p.GardenSince = p.Stats.Raids - (n - done);
            return done;
        }

        // ── 거래소 ──

        /// <summary>팔 때 값 배율.</summary>
        public static float SellMultiplier(PlayerProfile p)
        {
            float[] mul = { 1f, 1.02f, 1.04f, 1.06f, 1.08f, 1.1f };
            return mul[System.Math.Max(0, System.Math.Min(LevelOf(p, StationType.Exchange), mul.Length - 1))]
                   + (DwellingLogic.CozyLevel(p) >= 4 ? 0.03f : 0f) + (DwellingLogic.BranchOf(p) == Branch.Community ? 0.02f : 0f);
        }

        public static int ExtraStashRows(int storageLevel)
        {
            int[] rows = { 0, 8, 16, 26, 34, 44 };
            return rows[System.Math.Max(0, System.Math.Min(storageLevel, rows.Length - 1))];
        }

        public static float XpMultiplier(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Training);
            float[] mul = { 1f, 1.1f, 1.25f, 1.35f, 1.45f, 1.6f };
            return mul[System.Math.Max(0, System.Math.Min(lv, mul.Length - 1))]
                   + (DwellingLogic.CozyLevel(p) >= 2 ? 0.03f : 0f) + (DwellingLogic.BranchOf(p) == Branch.Recon ? 0.1f : 0f);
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
