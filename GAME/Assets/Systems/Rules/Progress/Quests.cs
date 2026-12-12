using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    public enum QuestGoal
    {
        /// <summary>적 처치 (지도 지정 가능)</summary>
        Kill,
        /// <summary>정예 처치</summary>
        KillElite,
        /// <summary>생존 귀환</summary>
        Extract,
        /// <summary>물건 납품 (창고에서 넘김)</summary>
        Deliver,
        /// <summary>우두머리 "인형사" 처치</summary>
        KillBoss,
    }

    public enum QuestStatus
    {
        Locked,
        Active,
        ReadyToClaim,
        Done,
    }

    public sealed class QuestDefinition
    {
        public string Id;
        public string Title;
        public string Description;
        public QuestGoal Goal;
        public int Count = 1;
        public string ItemId;
        /// <summary>비우면 아무 지도</summary>
        public string MapId;
        public string RequiresQuest;
        public int RequiredLevel = 1;
        public int RewardMoney;
        public int RewardXp;
        public List<KeyValuePair<string, int>> RewardItems = new List<KeyValuePair<string, int>>();
    }

    public sealed class QuestState
    {
        public string Id;
        public int Progress;
        public QuestStatus Status;
    }

    /// <summary>임무 등록부. 목록은 Data/Quests 에 있다.</summary>
    public static class QuestDatabase
    {
        static readonly List<QuestDefinition> s_All = new List<QuestDefinition>();

        public static IReadOnlyList<QuestDefinition> All => s_All;

        public static QuestDefinition Get(string id)
        {
            foreach (var q in s_All) if (q.Id == id) return q;
            return null;
        }

        public static void Register(QuestDefinition q) => Registry.Put(s_All, q, x => x.Id);
        public static bool Remove(string id) => s_All.RemoveAll(q => q.Id == id) > 0;
        public static void Clear() => s_All.Clear();
    }

    /// <summary>임무 진행 규칙.</summary>
    public static class QuestLogic
    {
        public static QuestState StateOf(PlayerProfile p, string id)
        {
            foreach (var s in p.Quests) if (s.Id == id) return s;
            var st = new QuestState { Id = id, Status = QuestStatus.Locked };
            p.Quests.Add(st);
            return st;
        }

        /// <summary>조건이 맞은 임무를 열어 준다.</summary>
        public static void Refresh(PlayerProfile p)
        {
            foreach (var q in QuestDatabase.All)
            {
                var st = StateOf(p, q.Id);
                if (st.Status != QuestStatus.Locked) continue;
                bool prereq = q.RequiresQuest == null || StateOf(p, q.RequiresQuest).Status == QuestStatus.Done;
                if (prereq && p.Level >= q.RequiredLevel) st.Status = QuestStatus.Active;
            }
        }

        static void Add(PlayerProfile p, QuestDefinition q, int amount)
        {
            var st = StateOf(p, q.Id);
            if (st.Status != QuestStatus.Active || amount <= 0) return;
            st.Progress = System.Math.Min(q.Count, st.Progress + amount);
            if (st.Progress >= q.Count) st.Status = QuestStatus.ReadyToClaim;
        }

        /// <summary>출격 결과를 임무에 반영한다.</summary>
        public static void OnRaidEnded(PlayerProfile p, string mapId, bool survived, int kills, int eliteKills, int bossKills = 0)
        {
            foreach (var q in QuestDatabase.All)
            {
                if (q.MapId != null && q.MapId != mapId) continue;
                switch (q.Goal)
                {
                    case QuestGoal.Kill: Add(p, q, kills); break;
                    case QuestGoal.KillElite: Add(p, q, eliteKills); break;
                    case QuestGoal.KillBoss: Add(p, q, bossKills); break;
                    case QuestGoal.Extract: if (survived) Add(p, q, 1); break;
                }
            }
        }

        /// <summary>창고에서 납품 물건을 넘긴다. 넘긴 개수를 돌려준다.</summary>
        public static int Deliver(PlayerProfile p, QuestDefinition q)
        {
            var st = StateOf(p, q.Id);
            if (q.Goal != QuestGoal.Deliver || st.Status != QuestStatus.Active) return 0;
            int need = q.Count - st.Progress;
            int got = p.Stash.Consume(q.ItemId, need);
            Add(p, q, got);
            return got;
        }

        /// <summary>보상을 받는다. 창고가 꽉 차면 false.</summary>
        public static bool Claim(PlayerProfile p, QuestDefinition q)
        {
            var st = StateOf(p, q.Id);
            if (st.Status != QuestStatus.ReadyToClaim) return false;
            var items = new List<ItemInstance>();
            foreach (var kv in q.RewardItems) items.Add(ItemDatabase.Create(kv.Key, kv.Value));
            var placed = new List<ItemInstance>();
            foreach (var it in items)
            {
                if (!p.Stash.TryAdd(it))
                {
                    foreach (var x in placed) x.Owner?.Remove(x);
                    return false;
                }
                placed.Add(it);
            }
            p.Money += q.RewardMoney;
            p.AddXp(q.RewardXp);
            st.Status = QuestStatus.Done;
            Refresh(p);
            return true;
        }
    }
}
