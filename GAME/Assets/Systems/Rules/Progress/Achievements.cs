using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    public sealed class AchievementDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public Func<PlayerProfile, bool> Done;
    }

    /// <summary>기록을 보고 저절로 풀리는 업적. (나중에 상점 업적과 이어 붙일 수 있게 이름표를 고정해 둔다)</summary>
    public static class Achievements
    {
        static List<AchievementDefinition> s_All;

        public static IReadOnlyList<AchievementDefinition> All
        {
            get
            {
                if (s_All == null) Build();
                return s_All;
            }
        }

        static void Add(string id, string name, string desc, Func<PlayerProfile, bool> done)
            => s_All.Add(new AchievementDefinition { Id = id, Name = name, Description = desc, Done = done });

        static void Build()
        {
            s_All = new List<AchievementDefinition>();
            Add("first_raid", "첫 출격", "처음으로 출격한다.", p => p.Stats.Raids >= 1);
            Add("first_escape", "무사 귀환", "처음으로 살아서 탈출한다.", p => p.Stats.Survived >= 1);
            Add("escape_25", "노련한 생존자", "25번 살아서 탈출한다.", p => p.Stats.Survived >= 25);
            Add("kills_50", "인형 사냥꾼", "적 인형 50기를 쓰러뜨린다.", p => p.Stats.Kills >= 50);
            Add("kills_300", "고철 산맥", "적 인형 300기를 쓰러뜨린다.", p => p.Stats.Kills >= 300);
            Add("elite_10", "정예 격파", "정예 인형 10기를 쓰러뜨린다.", p => p.Stats.EliteKills >= 10);
            Add("boss", "줄을 끊다", "인형사를 쓰러뜨린다.", p => p.Stats.BossKills >= 1);
            Add("haul", "한탕", "한 번의 출격에서 30만 이상을 벌어 탈출한다.", p => p.Stats.BestHaul >= 300000);
            Add("rich", "백만장자", "돈을 100만 이상 모은다.", p => p.Money >= 1000000);
            Add("all_maps", "모든 길을 걷다", "모든 지역에서 한 번씩 살아서 탈출한다.",
                p => MapDatabase.All.All(m => p.Stats.EscapedMaps.Contains(m.Id)));
            Add("level_15", "숙련 대원", "대원 등급 15에 오른다.", p => p.Level >= 15);
            Add("skill_max", "달인", "능력치 하나를 끝까지 올린다.",
                p => Enumerable.Range(0, Skills.Count).Any(i => Skills.LevelOf(p, (SkillType)i) >= Skills.MaxLevel));
            Add("quests_10", "해결사", "의뢰 10개를 마친다.", p => p.Quests.Count(q => q.Status == QuestStatus.Done) >= 10);
            Add("hideout_max", "편안한 은신처", "은신처 시설을 모두 끝까지 올린다.",
                p => HideoutDatabase.Stations.All(s => HideoutLogic.LevelOf(p, s.Type) >= s.MaxLevel));
            Add("operator", "빌린 목숨", "임시 대원으로 살아서 탈출한다.", p => p.Stats.OperatorEscapes >= 1);
        }

        public static bool IsUnlocked(PlayerProfile p, string id) => p.Achievements.Contains(id);

        /// <summary>새로 이룬 업적을 기록하고 그 목록을 돌려준다.</summary>
        public static List<AchievementDefinition> Check(PlayerProfile p)
        {
            var got = new List<AchievementDefinition>();
            foreach (var a in All)
            {
                if (p.Achievements.Contains(a.Id)) continue;
                bool done;
                try { done = a.Done(p); } catch { done = false; }
                if (!done) continue;
                p.Achievements.Add(a.Id);
                got.Add(a);
            }
            return got;
        }
    }
}
