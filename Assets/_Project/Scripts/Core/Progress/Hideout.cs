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
    }

    public sealed class StationLevel
    {
        public int Money;
        public List<KeyValuePair<string, int>> Items = new List<KeyValuePair<string, int>>();
        public int RequiredPlayerLevel = 1;
        public string Effect;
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
        public int WorkbenchLevel = 1;
        public List<KeyValuePair<string, int>> Inputs = new List<KeyValuePair<string, int>>();
    }

    public static class HideoutDatabase
    {
        static List<StationDefinition> s_Stations;
        static List<Recipe> s_Recipes;

        public static IReadOnlyList<StationDefinition> Stations { get { Build(); return s_Stations; } }
        public static IReadOnlyList<Recipe> Recipes { get { Build(); return s_Recipes; } }

        public static StationDefinition Get(StationType t)
        {
            foreach (var s in Stations) if (s.Type == t) return s;
            return null;
        }

        static StationLevel L(int money, int playerLevel, string effect, params (string id, int n)[] items)
        {
            var l = new StationLevel { Money = money, RequiredPlayerLevel = playerLevel, Effect = effect };
            foreach (var (id, n) in items) l.Items.Add(new KeyValuePair<string, int>(id, n));
            return l;
        }

        static Recipe R(string id, string output, int count, int bench, params (string id, int n)[] inputs)
        {
            var r = new Recipe { Id = id, OutputId = output, OutputCount = count, WorkbenchLevel = bench };
            foreach (var (iid, n) in inputs) r.Inputs.Add(new KeyValuePair<string, int>(iid, n));
            return r;
        }

        static void Build()
        {
            if (s_Stations != null) return;
            s_Stations = new List<StationDefinition>
            {
                new StationDefinition
                {
                    Type = StationType.Workbench, Name = "작업대", Description = "재료로 탄약, 의료품, 수류탄을 만든다.",
                    Levels =
                    {
                        L(15000, 1, "기본 제작 (탄약, 붕대)", ("mat_bolts", 2)),
                        L(45000, 3, "고급 제작 (구급상자, 수류탄, 소총탄)", ("mat_wire", 3), ("mat_battery", 1)),
                        L(120000, 5, "정밀 제작 (저격탄, 수술 도구)", ("mat_joint", 3), ("val_gpu", 1)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Storage, Name = "창고", Description = "창고 칸을 늘린다.",
                    Levels =
                    {
                        L(30000, 2, "창고 +8줄", ("mat_bolts", 3)),
                        L(90000, 4, "창고 +8줄", ("mat_bolts", 5), ("mat_fuel", 1)),
                        L(200000, 6, "창고 +10줄", ("mat_joint", 3), ("mat_battery", 2)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Infirmary, Name = "의무실", Description = "출격할 때마다 주머니에 의료품을 챙겨 준다.",
                    Levels =
                    {
                        L(20000, 2, "출격 시 붕대 1개", ("mat_cloth", 3)),
                        L(70000, 4, "출격 시 붕대 1개 + 진통제 1개", ("mat_chem", 2)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Training, Name = "훈련실", Description = "얻는 경험치가 늘어난다.",
                    Levels =
                    {
                        L(25000, 2, "경험치 +10%", ("mat_bolts", 2), ("mat_wire", 1)),
                        L(80000, 4, "경험치 +25%", ("val_music_box", 1)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Generator, Name = "인형 핵 발전기", Description = "인형 동력 핵으로 전기를 팔아 돈을 모은다. 최대 24시간분까지 쌓인다.",
                    Levels =
                    {
                        L(60000, 3, "시간당 1,500", ("val_core", 1), ("mat_fuel", 2)),
                        L(160000, 5, "시간당 4,000", ("val_core", 2), ("mat_battery", 2)),
                    },
                },
            };

            s_Recipes = new List<Recipe>
            {
                R("r_ammo9", "ammo_9", 40, 1, ("mat_powder", 1), ("mat_bolts", 1)),
                R("r_ammo12", "ammo_12g", 15, 1, ("mat_powder", 1), ("mat_bolts", 1)),
                R("r_bandage", "med_bandage", 2, 1, ("mat_cloth", 2)),
                R("r_splint", "med_splint", 1, 1, ("mat_bolts", 1), ("mat_cloth", 1)),
                R("r_ammo556", "ammo_556", 40, 2, ("mat_powder", 2), ("mat_bolts", 1)),
                R("r_frag", "thr_frag", 1, 2, ("mat_powder", 2), ("mat_bolts", 1)),
                R("r_medkit", "med_kit", 1, 2, ("mat_chem", 1), ("mat_cloth", 2)),
                R("r_tourniquet", "med_tourniquet", 1, 2, ("mat_cloth", 2), ("mat_wire", 1)),
                R("r_ammo762", "ammo_762", 20, 3, ("mat_powder", 3), ("mat_joint", 1)),
                R("r_surgery", "med_surgery", 1, 3, ("mat_chem", 2), ("mat_joint", 1)),
                R("r_painkiller", "med_painkiller", 1, 2, ("mat_chem", 1)),
                R("r_smoke", "thr_smoke", 1, 2, ("mat_chem", 1), ("mat_powder", 1)),
                R("r_flash", "thr_flash", 1, 2, ("mat_powder", 1), ("mat_battery", 1)),
                R("r_ammo9ap", "ammo_9_ap", 30, 3, ("mat_powder", 2), ("mat_joint", 1)),
                R("r_slug", "ammo_12g_slug", 10, 2, ("mat_powder", 1), ("mat_bolts", 2)),
            };
        }
    }

    public static class HideoutLogic
    {
        public static int LevelOf(PlayerProfile p, StationType t)
        {
            int i = (int)t;
            return i < p.StationLevels.Length ? p.StationLevels[i] : 0;
        }

        /// <summary>발전기가 한 시간에 버는 돈.</summary>
        public static int GeneratorRate(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Generator);
            return lv >= 2 ? 4000 : lv == 1 ? 1500 : 0;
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

        public enum Result { Ok, MaxLevel, NoMoney, NoItems, LowLevel, NoSpace }

        public static Result CanUpgrade(PlayerProfile p, StationType t)
        {
            var def = HideoutDatabase.Get(t);
            int lv = LevelOf(p, t);
            if (lv >= def.MaxLevel) return Result.MaxLevel;
            var next = def.Levels[lv];
            if (p.Level < next.RequiredPlayerLevel) return Result.LowLevel;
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
            if (LevelOf(p, StationType.Workbench) < r.WorkbenchLevel) return Result.LowLevel;
            if (!HasItems(p, r.Inputs)) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Craft(PlayerProfile p, Recipe r)
        {
            var c = CanCraft(p, r);
            if (c != Result.Ok) return c;
            var item = ItemDatabase.Create(r.OutputId, r.OutputCount);
            // 공간 먼저 확인: 임시로 넣어 보고 실패하면 취소
            if (!p.Stash.TryAdd(item)) return Result.NoSpace;
            TakeItems(p, r.Inputs);
            return Result.Ok;
        }

        public static int ExtraStashRows(int storageLevel)
        {
            int[] rows = { 0, 8, 16, 26 };
            return rows[System.Math.Max(0, System.Math.Min(storageLevel, rows.Length - 1))];
        }

        public static float XpMultiplier(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Training);
            return lv >= 2 ? 1.25f : lv == 1 ? 1.1f : 1f;
        }

        /// <summary>의무실 출격 지원품.</summary>
        public static void GiveRaidSupplies(PlayerProfile p)
        {
            int lv = LevelOf(p, StationType.Infirmary);
            if (lv >= 1) p.Loadout.TryAddCarried(ItemDatabase.Create("med_bandage"));
            if (lv >= 2) p.Loadout.TryAddCarried(ItemDatabase.Create("med_painkiller"));
        }
    }
}
