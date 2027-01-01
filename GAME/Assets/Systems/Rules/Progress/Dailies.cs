using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    public sealed class DailyTask
    {
        public QuestGoal Goal;
        public string MapId;
        public string ItemId;
        public int Count;
        public int Money;
        public int Xp;
        public string Title;
        public string Description;
    }

    /// <summary>날마다 바뀌는 의뢰 세 가지. 날짜와 그날 처음 본 등급으로 정해진다.</summary>
    public static class Dailies
    {
        public const int PerDay = 3;

        public static int DayOf(long unixSeconds) => (int)(unixSeconds / 86400);

        /// <summary>다음 의뢰가 바뀔 때까지 남은 초.</summary>
        public static long SecondsToNext(long unixSeconds) => 86400 - unixSeconds % 86400;

        /// <summary>날짜가 바뀌었으면 새 의뢰로 바꾼다.</summary>
        public static void Refresh(PlayerProfile p, long now)
        {
            int day = DayOf(now);
            if (p.DailyDay == day) return;
            p.DailyDay = day;
            p.DailyLevel = p.Level;
            for (int i = 0; i < PerDay; i++) { p.DailyProgress[i] = 0; p.DailyClaimed[i] = false; }
        }

        /// <summary>의뢰가 무엇을 하라는 것인지 나타내는 이름표들 (저장에 함께 적는다). 만들 수 없으면 null.</summary>
        public static string[] KeysOf(PlayerProfile p)
        {
            if (p.DailyDay < 0) return null;
            try { return TasksOf(p).Select(t => t.Goal + "|" + t.MapId + "|" + t.ItemId).ToArray(); }
            catch (ArgumentException) { return null; } // 모드가 지역이나 물건을 모두 지워 의뢰를 만들 수 없어도 저장은 되어야 한다
        }

        /// <summary>저장한 뒤 모드가 바뀌어 같은 날의 의뢰가 다른 것이 되었으면, 그 의뢰의 진행을 처음부터 센다 (받은 보상은 받은 채로).</summary>
        public static void DropChanged(PlayerProfile p, string[] savedKeys)
        {
            if (savedKeys == null || savedKeys.Length != PerDay) return; // 이름표가 없던 예전 저장은 그대로 믿는다
            var now = KeysOf(p);
            if (now == null) return;
            for (int i = 0; i < PerDay; i++)
                if (savedKeys[i] != now[i]) p.DailyProgress[i] = 0;
        }

        public static List<DailyTask> TasksOf(PlayerProfile p) => Generate(p.DailyDay, Math.Max(1, p.DailyLevel));

        public static List<DailyTask> Generate(int day, int level)
        {
            var rng = new Random(day * 7919 + 13);
            var goals = new List<QuestGoal> { QuestGoal.Kill, QuestGoal.Extract, QuestGoal.Deliver };
            if (level >= 3) goals.Add(QuestGoal.KillElite);
            for (int i = goals.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (goals[i], goals[j]) = (goals[j], goals[i]); }

            var maps = MapDatabase.All.Where(m => m.RequiredLevel <= level).ToList();
            if (maps.Count == 0) maps.Add(MapDatabase.All[0]); // 첫 지역을 모드가 지웠을 때
            var tasks = new List<DailyTask>();
            for (int i = 0; i < PerDay; i++)
            {
                var g = goals[i];
                var t = new DailyTask { Goal = g };
                switch (g)
                {
                    case QuestGoal.Kill:
                        t.Count = rng.Next(6, 13);
                        if (maps.Count > 1 && rng.Next(2) == 0) t.MapId = maps[rng.Next(maps.Count)].Id;
                        t.Money = t.Count * (t.MapId != null ? 1300 : 1000);
                        t.Xp = t.Count * 40;
                        t.Title = "인형 정리";
                        t.Description = (t.MapId != null ? MapDatabase.Get(t.MapId).Name + "에서 " : "") + $"인형 {t.Count}기를 쓰러뜨려.";
                        break;
                    case QuestGoal.Extract:
                    {
                        var m = maps[rng.Next(maps.Count)];
                        t.MapId = m.Id;
                        t.Count = 1;
                        t.Money = 12000 + 6000 * m.Danger;
                        t.Xp = 300 + 100 * m.Danger;
                        t.Title = "정찰 보고";
                        t.Description = m.Name + "에서 살아 돌아와.";
                        break;
                    }
                    case QuestGoal.KillElite:
                        t.Count = 1;
                        t.Money = 35000;
                        t.Xp = 900;
                        t.Title = "정예 제거";
                        t.Description = "어느 지역에서든 정예 인형 하나를 쓰러뜨려.";
                        break;
                    default:
                    {
                        var pool = ItemDatabase.All.Where(d => d.LootWeight >= 8 && d.BasePrice <= 20000 &&
                            (d.Category == ItemCategory.Material || d.Category == ItemCategory.Valuable || d.Category == ItemCategory.Medical || d.Category == ItemCategory.Food))
                            .OrderBy(d => d.Id).ToList();
                        var d0 = pool[rng.Next(pool.Count)];
                        t.Goal = QuestGoal.Deliver;
                        t.ItemId = d0.Id;
                        t.Count = d0.BasePrice < 4000 ? rng.Next(3, 6) : d0.BasePrice < 10000 ? rng.Next(2, 4) : 1;
                        t.Money = (int)(d0.BasePrice * t.Count * 1.7f / 100) * 100 + 2000;
                        t.Xp = 250;
                        t.Title = "급한 주문";
                        t.Description = $"{d0.Name} {t.Count}개를 가져와.";
                        break;
                    }
                }
                tasks.Add(t);
            }
            return tasks;
        }

        public static bool IsComplete(PlayerProfile p, int i) => p.DailyProgress[i] >= TasksOf(p)[i].Count;

        public static void OnRaidEnded(PlayerProfile p, string mapId, bool survived, int kills, int eliteKills)
        {
            var tasks = TasksOf(p);
            for (int i = 0; i < PerDay; i++)
            {
                var t = tasks[i];
                if (p.DailyClaimed[i] || p.DailyProgress[i] >= t.Count) continue;
                if (t.MapId != null && t.MapId != mapId) continue;
                int add = 0;
                switch (t.Goal)
                {
                    case QuestGoal.Kill: add = kills; break;
                    case QuestGoal.KillElite: add = eliteKills; break;
                    case QuestGoal.Extract: add = survived ? 1 : 0; break;
                }
                p.DailyProgress[i] = Math.Min(t.Count, p.DailyProgress[i] + add);
            }
        }

        /// <summary>창고에서 물건을 넘긴다. 넘긴 개수.</summary>
        public static int Deliver(PlayerProfile p, int i)
        {
            var t = TasksOf(p)[i];
            if (t.Goal != QuestGoal.Deliver || p.DailyClaimed[i]) return 0;
            int got = p.Stash.Consume(t.ItemId, t.Count - p.DailyProgress[i]);
            p.DailyProgress[i] += got;
            return got;
        }

        public static bool Claim(PlayerProfile p, int i)
        {
            if (p.DailyClaimed[i] || !IsComplete(p, i)) return false;
            var t = TasksOf(p)[i];
            p.DailyClaimed[i] = true;
            p.Money += t.Money;
            p.AddXp(t.Xp);
            QuestLogic.Refresh(p); // 등급이 올라 열리는 임무
            return true;
        }
    }
}
