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

    public static class QuestDatabase
    {
        static List<QuestDefinition> s_All;

        public static IReadOnlyList<QuestDefinition> All
        {
            get { if (s_All == null) Build(); return s_All; }
        }

        public static QuestDefinition Get(string id)
        {
            foreach (var q in All) if (q.Id == id) return q;
            return null;
        }

        static QuestDefinition Q(string id, string title, string desc, QuestGoal goal, int count, int money, int xp,
            string requires = null, string item = null, string map = null, int level = 1)
        {
            return new QuestDefinition
            {
                Id = id, Title = title, Description = desc, Goal = goal, Count = count, RewardMoney = money, RewardXp = xp,
                RequiresQuest = requires, ItemId = item, MapId = map, RequiredLevel = level,
            };
        }

        static void Build()
        {
            s_All = new List<QuestDefinition>();
            var q1 = Q("q_first_steps", "첫 출격", "아무 지도에서나 살아서 돌아와.", QuestGoal.Extract, 1, 8000, 300);
            q1.RewardItems.Add(new KeyValuePair<string, int>("med_kit", 1));
            s_All.Add(q1);
            s_All.Add(Q("q_cull", "고장 난 병사 정리", "인형 병사를 5기 쓰러뜨려.", QuestGoal.Kill, 5, 15000, 600, "q_first_steps"));
            var q3 = Q("q_heads", "수집가의 부탁", "도자기 인형 머리 3개를 가져와.", QuestGoal.Deliver, 3, 20000, 500, "q_first_steps", "val_dollhead");
            q3.RewardItems.Add(new KeyValuePair<string, int>("bag_tactical", 1));
            s_All.Add(q3);
            s_All.Add(Q("q_wires", "전선 보급", "구리 전선 4개를 가져와. 작업대 수리에 쓸 거야.", QuestGoal.Deliver, 4, 9000, 400, "q_first_steps", "mat_wire"));
            var q5 = Q("q_foreman", "작업반장 해체", "공장지대의 정예 인형을 쓰러뜨려.", QuestGoal.KillElite, 1, 45000, 1500, "q_cull", map: "factory", level: 2);
            q5.RewardItems.Add(new KeyValuePair<string, int>("hel_light", 1));
            s_All.Add(q5);
            s_All.Add(Q("q_survivor", "살아남는 법", "생존 귀환 3회.", QuestGoal.Extract, 3, 25000, 900, "q_cull"));
            var q7 = Q("q_streets", "골목 청소", "주거 구역에서 인형 병사 8기를 쓰러뜨려.", QuestGoal.Kill, 8, 40000, 1500, "q_survivor", map: "residential", level: 3);
            q7.RewardItems.Add(new KeyValuePair<string, int>("thr_frag", 2));
            s_All.Add(q7);
            var q8 = Q("q_cores", "심장 회수", "인형 동력 핵 2개를 가져와.", QuestGoal.Deliver, 2, 90000, 2500, "q_foreman", "val_core", level: 4);
            q8.RewardItems.Add(new KeyValuePair<string, int>("wpn_dmr", 1));
            s_All.Add(q8);
            var qp = Q("q_port", "부두 정찰", "녹슨 항구에서 살아 돌아와. 컨테이너 사이를 조심해.", QuestGoal.Extract, 1, 50000, 2000, "q_streets", map: "port", level: 4);
            qp.RewardItems.Add(new KeyValuePair<string, int>("key_cache", 1));
            s_All.Add(qp);
            s_All.Add(Q("q_port_hunt", "부두의 저격수", "녹슨 항구에서 인형 10기를 쓰러뜨려.", QuestGoal.Kill, 10, 70000, 2500, "q_port", map: "port", level: 4));
            var q9 = Q("q_night", "어둠 속으로", "한밤의 공장지대에서 살아 돌아와.", QuestGoal.Extract, 1, 60000, 2500, "q_streets", map: "factory_night", level: 5);
            q9.RewardItems.Add(new KeyValuePair<string, int>("arm_tactical", 1));
            s_All.Add(q9);
            var qb = Q("q_boss", "인형사 사냥", "호위를 거느리고 다니는 우두머리 '인형사'를 쓰러뜨려. 어느 지역에나 나타날 수 있어.", QuestGoal.KillBoss, 1, 150000, 5000, "q_foreman", level: 4);
            qb.RewardItems.Add(new KeyValuePair<string, int>("att_scope", 1));
            s_All.Add(qb);
            var qd = Q("q_dresses", "인형 옷장", "수제 인형 드레스 2벌을 가져와. 손님이 기다리고 있어.", QuestGoal.Deliver, 2, 35000, 1200, "q_heads", "val_dress", level: 2);
            qd.RewardItems.Add(new KeyValuePair<string, int>("wpn_mp", 1));
            s_All.Add(qd);
            var qc = Q("q_camera", "기록 보관", "필름 사진기 2대를 가져와.", QuestGoal.Deliver, 2, 30000, 1000, "q_survivor", "val_camera", level: 3);
            qc.RewardItems.Add(new KeyValuePair<string, int>("thr_smoke", 2));
            s_All.Add(qc);
            var qv = Q("q_veteran", "베테랑", "살아서 탈출 10회.", QuestGoal.Extract, 10, 80000, 3000, "q_survivor", level: 5);
            qv.RewardItems.Add(new KeyValuePair<string, int>("wpn_carbine", 1));
            s_All.Add(qv);
            var qe = Q("q_elite_hunt", "정예 사냥꾼", "어느 지역에서든 정예 인형 5기를 쓰러뜨려.", QuestGoal.KillElite, 5, 120000, 4000, "q_foreman", level: 6);
            qe.RewardItems.Add(new KeyValuePair<string, int>("thr_flash", 3));
            s_All.Add(qe);
            var qw = Q("q_woods", "안개 속 연구소", "안개 숲 연구소에서 인형 8기를 쓰러뜨려. 나무 위 망루의 저격수를 조심해.", QuestGoal.Kill, 8, 75000, 2600, "q_streets", map: "woods", level: 4);
            qw.RewardItems.Add(new KeyValuePair<string, int>("wpn_bolt", 1));
            s_All.Add(qw);
            s_All.Add(Q("q_final", "공장의 주인", "한밤의 공장지대에서 정예 인형 2기를 쓰러뜨려.", QuestGoal.KillElite, 2, 200000, 6000, "q_night", map: "factory_night", level: 6));
        }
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
