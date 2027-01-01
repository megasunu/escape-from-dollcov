using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>은신처 건물의 층. 아래부터 차례로 열린다.</summary>
    public enum Floor
    {
        Ground,
        Basement,
        Second,
        Third,
        Roof,
    }

    public enum RoomKind
    {
        /// <summary>작업과 시설을 들이는 방</summary>
        Work,
        /// <summary>생활 방: 동료의 개인 방으로 내줄 수 있다</summary>
        Living,
        /// <summary>전시 방: 유물의 아늑함이 더 크다</summary>
        Display,
    }

    /// <summary>되찾을 수 있는 방 하나.</summary>
    public sealed class RoomDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public Floor Floor;
        public RoomKind Kind;
        /// <summary>가구를 놓는 격자 크기.</summary>
        public int Width = 6;
        public int Height = 4;
        /// <summary>이 방이 낼 수 있는 아늑함 상한.</summary>
        public int ComfortCap = 60;
        public int Money;
        public List<KeyValuePair<string, int>> Items = new List<KeyValuePair<string, int>>();
        /// <summary>처음부터 쓸 수 있는 방.</summary>
        public bool StartsRestored;
    }

    /// <summary>주제 묶음: 같은 주제 가구를 함께 놓으면 아늑함이 더 오른다.</summary>
    public sealed class ThemeDefinition
    {
        public string Id;
        public string Name;
        /// <summary>묶음을 완성하는 가구 이름표.</summary>
        public List<string> Items = new List<string>();
    }

    /// <summary>은신처 전체의 방향. 4등급에서 하나를 고른다.</summary>
    public enum Branch
    {
        None,
        /// <summary>정비: 작업대·의무실·재봉실 제작 증가</summary>
        Maintenance,
        /// <summary>보급: 주방·화학실 제작 증가, 재배실 상한 증가</summary>
        Supply,
        /// <summary>정찰: 경험치와 해독 경험치 증가</summary>
        Recon,
        /// <summary>공동체: 신뢰도 오름 증가, 판매가 증가</summary>
        Community,
    }

    public static class DwellingDatabase
    {
        static readonly List<RoomDefinition> s_Rooms = new List<RoomDefinition>();
        static readonly List<ThemeDefinition> s_Themes = new List<ThemeDefinition>();

        public static IReadOnlyList<RoomDefinition> Rooms => s_Rooms;
        public static IReadOnlyList<ThemeDefinition> Themes => s_Themes;

        public static RoomDefinition GetRoom(string id)
        {
            foreach (var r in s_Rooms) if (r.Id == id) return r;
            return null;
        }

        public static ThemeDefinition GetTheme(string id)
        {
            foreach (var t in s_Themes) if (t.Id == id) return t;
            return null;
        }

        public static void RegisterRoom(RoomDefinition r) => Registry.Put(s_Rooms, r, x => x.Id);
        public static void RegisterTheme(ThemeDefinition t) => Registry.Put(s_Themes, t, x => x.Id);
        public static bool RemoveRoom(string id) => s_Rooms.RemoveAll(r => r.Id == id) > 0;

        public static void Clear()
        {
            s_Rooms.Clear();
            s_Themes.Clear();
        }
    }

    public static class DwellingLogic
    {
        public static readonly string[] FloorNames = { "1층", "지하", "2층", "3층", "옥상" };
        public static readonly string[] GradeNames = { "", "은신처", "임시 거처", "거처", "보금자리", "거점" };
        public static readonly string[] BranchNames = { "고르지 않음", "정비", "보급", "정찰", "공동체" };
        public static readonly string[] BranchEffects =
        {
            "",
            "작업대·의무실·재봉실 제작 +10%",
            "주방·화학실 제작 +10%, 재배실 수확 상한 +2",
            "경험치 +10%, 유물 해독 경험치 +50%",
            "대화·선물·이야기 신뢰도 1.5배, 판매가 +2%",
        };
        public const int MaxGrade = 5;
        /// <summary>등급별 필요 조건: 되찾은 방, 시설 단계 합계, 동료 수.</summary>
        public static readonly int[] GradeRooms = { 0, 0, 4, 8, 13, 18 };
        public static readonly int[] GradeStations = { 0, 0, 6, 15, 28, 45 };
        public static readonly int[] GradeCompanions = { 0, 0, 1, 2, 5, 8 };
        public const int BranchGrade = 4;
        public const int BranchChangeCost = 50000;
        /// <summary>아늑함 단계별 은신처 전체 점수.</summary>
        public static readonly int[] CozySteps = { 0, 100, 250, 500, 800, 1200 };
        public static readonly string[] CozyEffects =
        {
            "",
            "대화 신뢰도 +2",
            "경험치 +3%",
            "재배실 수확 상한 +1",
            "판매가 +3%",
            "출격 지원 동료 +1명",
        };

        public enum Result { Ok, Locked, NoMoney, NoItems, AlreadyDone, NotRestored, NotJoined, NotLiving, LowGrade, Same }

        /// <summary>층이 열리는 은신처 등급.</summary>
        public static int FloorGrade(Floor f)
        {
            switch (f)
            {
                case Floor.Basement: return 2;
                case Floor.Second: return 3;
                case Floor.Third:
                case Floor.Roof: return 4;
                default: return 1;
            }
        }

        public static bool IsRestored(PlayerProfile p, RoomDefinition r) => r.StartsRestored || p.RestoredRooms.Contains(r.Id);

        public static int RestoredCount(PlayerProfile p)
        {
            int n = 0;
            foreach (var r in DwellingDatabase.Rooms) if (IsRestored(p, r)) n++;
            return n;
        }

        public static Result CanRestore(PlayerProfile p, RoomDefinition r)
        {
            if (IsRestored(p, r)) return Result.AlreadyDone;
            if (Grade(p) < FloorGrade(r.Floor)) return Result.Locked;
            if (p.Money < r.Money) return Result.NoMoney;
            foreach (var kv in r.Items) if (p.Stash.CountOf(kv.Key) < kv.Value) return Result.NoItems;
            return Result.Ok;
        }

        public static Result Restore(PlayerProfile p, RoomDefinition r)
        {
            var res = CanRestore(p, r);
            if (res != Result.Ok) return res;
            p.Money -= r.Money;
            foreach (var kv in r.Items) p.Stash.Consume(kv.Key, kv.Value);
            p.RestoredRooms.Add(r.Id);
            return Result.Ok;
        }

        // ── 꾸미기 ──

        public static bool Placeable(ItemDefinition d) => d != null && (d.Decor != null || d.IsRelic);

        /// <summary>방의 가구 격자 (없으면 만든다).</summary>
        public static GridInventory GridOf(PlayerProfile p, RoomDefinition r)
        {
            if (!p.RoomItems.TryGetValue(r.Id, out var g))
            {
                g = new GridInventory(r.Width, r.Height, r.Name) { Accept = it => Placeable(it.Def) && it.Contents == null };
                p.RoomItems[r.Id] = g;
            }
            return g;
        }

        /// <summary>물건 하나의 아늑함. 유물은 귀할수록 크고, 전시 방에서는 1.5배.</summary>
        public static int ComfortOf(ItemDefinition d, RoomKind kind)
        {
            if (d == null) return 0;
            if (d.Decor != null) return d.Decor.Comfort;
            if (d.IsRelic)
            {
                int c = 8 + 4 * (RelicLogic.RequiredStudyLevel(d) - 1);
                return kind == RoomKind.Display ? c * 3 / 2 : c;
            }
            return 0;
        }

        /// <summary>
        /// 방의 아늑함: 같은 물건은 두 번째부터 절반, 세 번째부터 0.
        /// 같은 주제 3개 +10%, 5개 +25%, 묶음 완성 +50%. 방마다 상한이 있다.
        /// </summary>
        public static int RoomComfort(PlayerProfile p, RoomDefinition r)
        {
            if (!IsRestored(p, r) || !p.RoomItems.TryGetValue(r.Id, out var g)) return 0;
            var seen = new Dictionary<string, int>();
            var themeCount = new Dictionary<string, int>();
            float sum = 0;
            foreach (var it in g.Items)
            {
                seen.TryGetValue(it.Def.Id, out int n);
                seen[it.Def.Id] = n + 1;
                int c = ComfortOf(it.Def, r.Kind);
                sum += n == 0 ? c : n == 1 ? c * 0.5f : 0f;
                if (n == 0 && it.Def.Decor != null && !string.IsNullOrEmpty(it.Def.Decor.Theme))
                {
                    themeCount.TryGetValue(it.Def.Decor.Theme, out int t);
                    themeCount[it.Def.Decor.Theme] = t + 1;
                }
            }
            sum *= ThemeMultiplier(seen, themeCount);
            return System.Math.Min(r.ComfortCap, (int)System.Math.Round(sum, System.MidpointRounding.AwayFromZero));
        }

        static float ThemeMultiplier(Dictionary<string, int> seen, Dictionary<string, int> themeCount)
        {
            float best = 1f;
            foreach (var kv in themeCount)
            {
                float m = kv.Value >= 5 ? 1.25f : kv.Value >= 3 ? 1.1f : 1f;
                var th = DwellingDatabase.GetTheme(kv.Key);
                if (th != null && th.Items.Count > 0)
                {
                    bool all = true;
                    foreach (var id in th.Items) if (!seen.ContainsKey(id)) { all = false; break; }
                    if (all) m = 1.5f;
                }
                if (m > best) best = m;
            }
            return best;
        }

        /// <summary>완성한 주제 묶음 수 (방마다 따로 센다).</summary>
        public static List<string> CompletedThemes(PlayerProfile p, RoomDefinition r)
        {
            var res = new List<string>();
            if (!p.RoomItems.TryGetValue(r.Id, out var g)) return res;
            foreach (var th in DwellingDatabase.Themes)
            {
                if (th.Items.Count == 0) continue;
                bool all = true;
                foreach (var id in th.Items) if (g.CountOf(id) <= 0) { all = false; break; }
                if (all) res.Add(th.Name);
            }
            return res;
        }

        public static int TotalComfort(PlayerProfile p)
        {
            int s = 0;
            foreach (var r in DwellingDatabase.Rooms) s += RoomComfort(p, r);
            return s;
        }

        public static int CozyLevel(PlayerProfile p)
        {
            int total = TotalComfort(p), lv = 0;
            while (lv < CozySteps.Length - 1 && total >= CozySteps[lv + 1]) lv++;
            return lv;
        }

        // ── 은신처 등급 ──

        public static int StationSum(PlayerProfile p)
        {
            int s = 0;
            foreach (var v in p.StationLevels) s += v;
            return s;
        }

        public static int Grade(PlayerProfile p)
        {
            int rooms = RestoredCount(p), st = StationSum(p), comp = CompanionLogic.JoinedCount(p);
            int g = 1;
            while (g < MaxGrade && rooms >= GradeRooms[g + 1] && st >= GradeStations[g + 1] && comp >= GradeCompanions[g + 1]) g++;
            return g;
        }

        // ── 특화 가지 ──

        public static Branch BranchOf(PlayerProfile p) => (Branch)p.Branch;

        public static Result ChooseBranch(PlayerProfile p, Branch b)
        {
            if (Grade(p) < BranchGrade) return Result.LowGrade;
            if (b == Branch.None) return Result.Locked;
            if ((Branch)p.Branch == b) return Result.Same;
            int cost = p.Branch == 0 ? 0 : BranchChangeCost;
            if (p.Money < cost) return Result.NoMoney;
            p.Money -= cost;
            p.Branch = (int)b;
            return Result.Ok;
        }

        /// <summary>특화 가지가 주는 제작 배율 덧셈.</summary>
        public static float BranchCraftBonus(PlayerProfile p, StationType t)
        {
            switch (BranchOf(p))
            {
                case Branch.Maintenance: return t == StationType.Workbench || t == StationType.Infirmary || t == StationType.Tailor ? 0.1f : 0f;
                case Branch.Supply: return t == StationType.Kitchen || t == StationType.Lab ? 0.1f : 0f;
                default: return 0f;
            }
        }

        public static float TrustMultiplier(PlayerProfile p) => BranchOf(p) == Branch.Community ? 1.5f : 1f;

        // ── 개인 방 ──

        /// <summary>이 동료의 개인 방 (없으면 null).</summary>
        public static RoomDefinition RoomOfCompanion(PlayerProfile p, string companionId)
        {
            foreach (var kv in p.RoomOwner)
                if (kv.Value == companionId)
                {
                    var r = DwellingDatabase.GetRoom(kv.Key);
                    if (r != null) return r; // 모드가 지운 방은 건너뛴다
                }
            return null;
        }

        public static string OwnerOf(PlayerProfile p, RoomDefinition r) => p.RoomOwner.TryGetValue(r.Id, out var c) ? c : null;

        /// <summary>생활 방을 동료의 개인 방으로 내준다. 동료가 쓰던 방은 비운다. companionId 가 null 이면 방을 비운다.</summary>
        public static Result AssignRoom(PlayerProfile p, RoomDefinition r, string companionId)
        {
            if (!IsRestored(p, r)) return Result.NotRestored;
            if (r.Kind != RoomKind.Living) return Result.NotLiving;
            if (companionId == null) { p.RoomOwner.Remove(r.Id); return Result.Ok; }
            if (!CompanionLogic.IsJoined(p, companionId)) return Result.NotJoined;
            var old = RoomOfCompanion(p, companionId);
            if (old != null) p.RoomOwner.Remove(old.Id);
            p.RoomOwner[r.Id] = companionId;
            return Result.Ok;
        }

        /// <summary>개인 방이 동료 취향에 맞는 정도 (0~1): 놓인 가구 가운데 좋아하는 주제의 비율.</summary>
        public static float TasteMatch(PlayerProfile p, CompanionDefinition c)
        {
            var r = RoomOfCompanion(p, c.Id);
            if (r == null || string.IsNullOrEmpty(c.LikedTheme) || !p.RoomItems.TryGetValue(r.Id, out var g)) return 0f;
            int all = 0, liked = 0;
            foreach (var it in g.Items)
            {
                if (it.Def.Decor == null) continue;
                all++;
                if (it.Def.Decor.Theme == c.LikedTheme) liked++;
            }
            return all == 0 ? 0f : liked / (float)all;
        }

        /// <summary>개인 방이 있는 동료가 귀환마다 얻는 신뢰도: 방이 있으면 5, 취향에 꼭 맞으면 최대 20.</summary>
        public static int RoomTrust(PlayerProfile p, CompanionDefinition c)
        {
            if (RoomOfCompanion(p, c.Id) == null) return 0;
            return 5 + (int)System.Math.Round(15 * TasteMatch(p, c));
        }

        /// <summary>출격에서 돌아올 때마다: 개인 방 신뢰도.</summary>
        public static void OnRaidReturn(PlayerProfile p)
        {
            foreach (var c in CompanionDatabase.All)
            {
                if (!CompanionLogic.IsJoined(p, c.Id)) continue;
                int t = RoomTrust(p, c);
                if (t > 0) CompanionLogic.GiveTrust(p, c.Id, t);
            }
        }
    }
}
