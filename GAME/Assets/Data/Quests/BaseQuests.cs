using System.Collections.Generic;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>기본 임무 목록.</summary>
    public static class BaseQuests
    {
        static void R(QuestDefinition q) => QuestDatabase.Register(q);

        static QuestDefinition Q(string id, string title, string desc, QuestGoal goal, int count, int money, int xp,
            string requires = null, string item = null, string map = null, int level = 1)
        {
            return new QuestDefinition
            {
                Id = id, Title = title, Description = desc, Goal = goal, Count = count, RewardMoney = money, RewardXp = xp,
                RequiresQuest = requires, ItemId = item, MapId = map, RequiredLevel = level,
            };
        }

        public static void Register()
        {
            var q1 = Q("q_first_steps", "첫 출격", "아무 지도에서나 살아서 돌아와.", QuestGoal.Extract, 1, 8000, 300);
            q1.RewardItems.Add(new KeyValuePair<string, int>("med_kit", 1));
            R(q1);
            R(Q("q_cull", "고장 난 병사 정리", "인형 병사를 5기 쓰러뜨려.", QuestGoal.Kill, 5, 15000, 600, "q_first_steps"));
            var q3 = Q("q_heads", "수집가의 부탁", "도자기 인형 머리 3개를 가져와.", QuestGoal.Deliver, 3, 20000, 500, "q_first_steps", "val_dollhead");
            q3.RewardItems.Add(new KeyValuePair<string, int>("bag_tactical", 1));
            R(q3);
            R(Q("q_wires", "전선 보급", "구리 전선 4개를 가져와. 작업대 수리에 쓸 거야.", QuestGoal.Deliver, 4, 9000, 400, "q_first_steps", "mat_wire"));
            var q5 = Q("q_foreman", "작업반장 해체", "공업 항만 지구의 정예 인형을 쓰러뜨려. 공장 작업실, 병원 수술실, 항구 관제동 같은 금고 곁을 지키고 있어.", QuestGoal.KillElite, 1, 45000, 1500, "q_cull", map: "factory", level: 2);
            q5.RewardItems.Add(new KeyValuePair<string, int>("arm_head_t1", 1));
            R(q5);
            R(Q("q_survivor", "살아남는 법", "생존 귀환 3회.", QuestGoal.Extract, 3, 25000, 900, "q_cull"));
            R(Q("q_hospital", "병원 정찰", "공업 항만 지구 북동쪽의 인형 병원을 살펴보고 살아 돌아와. 두 번이면 돼. 출발한 곳마다 열리는 탈출구가 정해져 있으니 외워 둬.", QuestGoal.Extract, 2, 30000, 1100, "q_cull", map: "factory", level: 2));
            var q7 = Q("q_streets", "골목 청소", "주거 구역에서 인형 병사 8기를 쓰러뜨려.", QuestGoal.Kill, 8, 40000, 1500, "q_survivor", map: "residential", level: 3);
            q7.RewardItems.Add(new KeyValuePair<string, int>("thr_frag", 2));
            R(q7);
            var q8 = Q("q_cores", "심장 회수", "인형 동력 핵 2개를 가져와.", QuestGoal.Deliver, 2, 90000, 2500, "q_foreman", "val_core", level: 4);
            q8.RewardItems.Add(new KeyValuePair<string, int>("wpn_dmr_t2", 1));
            R(q8);
            var qp = Q("q_port", "부두 정찰", "공업 항만 지구 남쪽의 항구를 살펴보고 살아 돌아와. 세 번. 컨테이너 사이를 조심해.", QuestGoal.Extract, 3, 50000, 2000, "q_streets", map: "factory", level: 4);
            qp.RewardItems.Add(new KeyValuePair<string, int>("key_cache", 1));
            R(qp);
            R(Q("q_port_hunt", "부두의 저격수", "공업 항만 지구에서 인형 20기를 쓰러뜨려. 부두와 컨테이너 터미널에 특히 많아.", QuestGoal.Kill, 20, 70000, 2500, "q_port", map: "factory", level: 4));
            var q9 = Q("q_night", "숲 너머의 불빛", "산속 리조트에서 살아 돌아와. 뒤편 숲 너머에 연구소가 있다는 소문이야.", QuestGoal.Extract, 1, 60000, 2500, "q_streets", map: "resort", level: 5);
            q9.RewardItems.Add(new KeyValuePair<string, int>("arm_body_t2", 1));
            R(q9);
            var qb = Q("q_boss", "인형사 사냥", "호위를 거느리고 다니는 우두머리 '인형사'를 쓰러뜨려. 어느 지역에나 나타날 수 있어.", QuestGoal.KillBoss, 1, 150000, 5000, "q_foreman", level: 4);
            qb.RewardItems.Add(new KeyValuePair<string, int>("att_scope", 1));
            R(qb);
            var qd = Q("q_dresses", "인형 옷장", "수제 인형 드레스 2벌을 가져와. 손님이 기다리고 있어.", QuestGoal.Deliver, 2, 35000, 1200, "q_heads", "val_dress", level: 2);
            qd.RewardItems.Add(new KeyValuePair<string, int>("wpn_hg_t2", 1));
            R(qd);
            var qc = Q("q_camera", "기록 보관", "필름 사진기 2대를 가져와.", QuestGoal.Deliver, 2, 30000, 1000, "q_survivor", "val_camera", level: 3);
            qc.RewardItems.Add(new KeyValuePair<string, int>("thr_smoke", 2));
            R(qc);
            var qv = Q("q_veteran", "베테랑", "살아서 탈출 10회.", QuestGoal.Extract, 10, 80000, 3000, "q_survivor", level: 5);
            qv.RewardItems.Add(new KeyValuePair<string, int>("wpn_ar_t1", 1));
            R(qv);
            var qe = Q("q_elite_hunt", "정예 사냥꾼", "어느 지역에서든 정예 인형 5기를 쓰러뜨려.", QuestGoal.KillElite, 5, 120000, 4000, "q_foreman", level: 6);
            qe.RewardItems.Add(new KeyValuePair<string, int>("thr_flash", 3));
            R(qe);
            var qw = Q("q_woods", "안개 속 연구소", "안개 숲 연구소에서 인형 8기를 쓰러뜨려. 나무 위 망루의 저격수를 조심해.", QuestGoal.Kill, 8, 75000, 2600, "q_streets", map: "woods", level: 4);
            qw.RewardItems.Add(new KeyValuePair<string, int>("wpn_sr_t2", 1));
            R(qw);
            R(Q("q_final", "도심의 주인", "도심지에서 정예 인형 2기를 쓰러뜨려. 미술관과 은행의 금고를 지키고 있어.", QuestGoal.KillElite, 2, 200000, 6000, "q_night", map: "downtown", level: 6));
            var qa = Q("q_airfield", "끊긴 교신", "눈 덮인 고원 비행장에서 살아 돌아와. 두 번. 추락한 여객기와 관제탑 둘레에 무슨 일이 있었는지 알고 싶어.", QuestGoal.Extract, 2, 160000, 6000, "q_final", map: "airfield", level: 7);
            qa.RewardItems.Add(new KeyValuePair<string, int>("arm_body_t2", 1));
            R(qa);
            R(Q("q_airfield_hunt", "하얀 사냥터", "눈 덮인 고원 비행장에서 정예 인형 3기를 쓰러뜨려. 격납고와 무기고, 빙하 연구소의 금고를 지키고 있어.", QuestGoal.KillElite, 3, 260000, 8000, "q_airfield", map: "airfield", level: 7));
            var qm = Q("q_marsh", "물에 잠긴 마을", "가라앉은 습지에서 살아 돌아와. 두 번. 마을 사람들이 떠난 뒤로 성당 종소리가 들린다는 소문이 있어.", QuestGoal.Extract, 2, 180000, 7000, "q_airfield", map: "marsh", level: 8);
            qm.RewardItems.Add(new KeyValuePair<string, int>("thr_flash", 4));
            R(qm);
            R(Q("q_marsh_hunt", "늪의 포식자", "가라앉은 습지에서 정예 인형 3기를 쓰러뜨려. 성당과 가공 공장, 양수장의 금고를 지키고 있어.", QuestGoal.KillElite, 3, 280000, 9000, "q_marsh", map: "marsh", level: 8));
        }
    }
}
