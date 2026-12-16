using System.Collections.Generic;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>기본 은신처 시설 단계와 제작법.</summary>
    public static class BaseHideout
    {
        static StationLevel L(int money, int playerLevel, string effect, params (string id, int n)[] items)
            => L(money, playerLevel, effect, CompanionNeed.None, items);

        /// <summary>4단계는 맡은 동료 합류, 5단계는 맡은 동료와의 유대가 필요하다.</summary>
        static StationLevel L(int money, int playerLevel, string effect, CompanionNeed need, params (string id, int n)[] items)
        {
            var l = new StationLevel { Money = money, RequiredPlayerLevel = playerLevel, Effect = effect, Companion = need };
            foreach (var (id, n) in items) l.Items.Add(new KeyValuePair<string, int>(id, n));
            return l;
        }

        static Recipe R(string id, string output, int count, int bench, params (string id, int n)[] inputs)
            => R(StationType.Workbench, id, output, count, bench, inputs);

        /// <summary>협업 제작: 시설 담당과 partner 동료가 모두 있어야 한다.</summary>
        static Recipe Co(StationType station, string partner, string id, string output, int count, int level, params (string id, int n)[] inputs)
        {
            var r = R(station, id, output, count, level, inputs);
            r.Partner = partner;
            return r;
        }

        static Recipe R(StationType station, string id, string output, int count, int level, params (string id, int n)[] inputs)
        {
            var r = new Recipe { Id = id, OutputId = output, OutputCount = count, WorkbenchLevel = level, Station = station };
            foreach (var (iid, n) in inputs) r.Inputs.Add(new KeyValuePair<string, int>(iid, n));
            return r;
        }

        public static void Register()
        {
            foreach (var st in new[]
            {
                new StationDefinition
                {
                    Type = StationType.Workbench, Name = "작업대", Description = "재료로 탄약, 의료품, 수류탄을 만든다.",
                    Levels =
                    {
                        L(15000, 1, "기본 제작 (탄약, 붕대)", ("mat_bolts", 2)),
                        L(45000, 3, "고급 제작 (구급상자, 수류탄, 소총탄)", ("mat_wire", 3), ("mat_battery", 1)),
                        L(120000, 5, "정밀 제작 (저격탄, 수술 도구)", ("mat_joint", 3), ("val_gpu", 1)),
                        L(200000, 7, "특수 제작 (5.56 철갑탄)", CompanionNeed.Joined, ("mat_joint", 3), ("val_gpu", 1)),
                        L(350000, 9, "벼림의 비전 (7.62 철갑탄)", CompanionNeed.Bonded, ("val_core", 1), ("mat_joint", 3)),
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
                        L(300000, 7, "창고 +8줄 (결의 맞춤 선반)", CompanionNeed.Joined, ("mat_joint", 3), ("mat_bolts", 5)),
                        L(450000, 9, "창고 +10줄 (결의 걸작 수납장)", CompanionNeed.Bonded, ("mat_fuel", 2), ("mat_joint", 3)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Infirmary, Name = "의무실", Description = "출격할 때마다 주머니에 의료품을 챙겨 준다.",
                    Levels =
                    {
                        L(20000, 2, "출격 시 붕대 1개", ("mat_cloth", 3)),
                        L(70000, 4, "출격 시 붕대 1개 + 진통제 1개", ("mat_chem", 2)),
                        L(110000, 5, "출격 시 부목 1개 더", ("mat_chem", 2), ("mat_joint", 2)),
                        L(180000, 6, "출격 시 지혈대 1개 더 (무쇠의 정비)", CompanionNeed.Joined, ("mat_chem", 3), ("mat_battery", 1)),
                        L(300000, 8, "출격 시 구급상자 1개 더 (무쇠의 완전 정비)", CompanionNeed.Bonded, ("val_gpu", 1), ("mat_chem", 3)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Training, Name = "훈련실", Description = "얻는 경험치가 늘어난다.",
                    Levels =
                    {
                        L(25000, 2, "경험치 +10%", ("mat_bolts", 2), ("mat_wire", 1)),
                        L(80000, 4, "경험치 +25%", ("val_music_box", 1)),
                        L(130000, 5, "경험치 +35%", ("val_camera", 1), ("mat_wire", 2)),
                        L(200000, 7, "경험치 +45% (메아리의 교범)", CompanionNeed.Joined, ("val_music_box", 1), ("mat_battery", 2)),
                        L(320000, 9, "경험치 +60% (메아리의 실전 훈련)", CompanionNeed.Bonded, ("val_gpu", 1), ("val_camera", 1)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Generator, Name = "인형 핵 발전기", Description = "인형 동력 핵으로 전기를 팔아 돈을 모은다. 최대 24시간분까지 쌓인다.",
                    Levels =
                    {
                        L(60000, 3, "시간당 1,500", ("val_core", 1), ("mat_fuel", 2)),
                        L(160000, 5, "시간당 4,000", ("val_core", 2), ("mat_battery", 2)),
                        L(240000, 6, "시간당 5,500", ("val_core", 1), ("mat_battery", 2)),
                        L(340000, 7, "시간당 7,000 (불씨의 출력 조정)", CompanionNeed.Joined, ("val_core", 2), ("mat_fuel", 2)),
                        L(480000, 9, "시간당 9,000 (불씨의 안정 발전)", CompanionNeed.Bonded, ("val_core", 2), ("val_gpu", 1)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Kitchen, Name = "주방", Description = "음식과 음료를 끓여 더 든든한 음식을 만든다.",
                    Levels =
                    {
                        L(10000, 1, "간단한 조리 (건더기 수프)", ("mat_bolts", 1)),
                        L(35000, 2, "조리 (통조림 찌개)", ("mat_wire", 2), ("mat_fuel", 1)),
                        L(80000, 4, "정식 (한 상 차림)", ("mat_battery", 1), ("mat_bolts", 3)),
                        L(150000, 5, "고급 요리 (출격 도시락)", CompanionNeed.Joined, ("mat_fuel", 2), ("mat_chem", 1)),
                        L(260000, 7, "인간 시대 요리 (정찬)", CompanionNeed.Bonded, ("val_music_box", 1), ("mat_fuel", 2)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Garden, Name = "재배실", Description = "옥상에서 작물을 키운다. 출격할 때마다 자라고, 쌓인 만큼 거둔다.",
                    Levels =
                    {
                        L(20000, 2, "채소 수확 (3번까지 쌓임)", ("mat_bolts", 2), ("mat_wire", 1)),
                        L(50000, 3, "약초 수확 추가", ("mat_fuel", 1), ("mat_cloth", 3)),
                        L(100000, 4, "과일 수확 추가, 채소 2배", ("mat_battery", 1), ("mat_joint", 2)),
                        L(170000, 6, "약초·과일 2배 (푸름의 손길)", CompanionNeed.Joined, ("mat_battery", 2), ("mat_chem", 1)),
                        L(280000, 8, "사라진 향신료 복원 (푸름의 씨앗)", CompanionNeed.Bonded, ("val_music_box", 1), ("mat_fuel", 2)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Exchange, Name = "거래소", Description = "물건을 팔 때 값을 더 받는다.",
                    Levels =
                    {
                        L(25000, 2, "판매가 +2%", ("mat_bolts", 2)),
                        L(60000, 3, "판매가 +4%", ("mat_wire", 2), ("mat_battery", 1)),
                        L(120000, 5, "판매가 +6%", ("val_camera", 1)),
                        L(200000, 6, "판매가 +8% (모아의 흥정)", CompanionNeed.Joined, ("val_gold_chain", 1), ("mat_battery", 2)),
                        L(330000, 8, "판매가 +10% (모아의 단골 장부)", CompanionNeed.Bonded, ("val_gold_chain", 2), ("val_gpu", 1)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Tailor, Name = "재봉실", Description = "천과 부품으로 붕대, 가방, 방어구를 짓는다.",
                    Levels =
                    {
                        L(15000, 1, "천 손질 (붕대 넉넉히)", ("mat_cloth", 3)),
                        L(45000, 3, "소형 배낭", ("mat_cloth", 5), ("mat_bolts", 2)),
                        L(95000, 4, "경량 방탄조끼, 경량 방탄모", ("mat_joint", 2), ("mat_wire", 2)),
                        L(170000, 6, "전술 배낭 (고운의 재단)", CompanionNeed.Joined, ("mat_cloth", 5), ("mat_battery", 1)),
                        L(290000, 8, "전술 방탄복 (고운의 걸작)", CompanionNeed.Bonded, ("val_dress", 1), ("mat_joint", 3)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Lab, Name = "화학실", Description = "약초와 약품으로 의료품을 조합한다.",
                    Levels =
                    {
                        L(20000, 2, "약초 진통제", ("mat_chem", 1)),
                        L(55000, 3, "약품 정제", ("mat_chem", 2), ("mat_battery", 1)),
                        L(110000, 5, "구급상자 조합", ("mat_joint", 2), ("mat_chem", 2)),
                        L(190000, 6, "강화 안정제 (아린의 조합)", CompanionNeed.Joined, ("val_gpu", 1), ("mat_chem", 2)),
                        L(310000, 8, "야전 수술 도구 (아린의 비법)", CompanionNeed.Bonded, ("val_core", 1), ("mat_chem", 3)),
                    },
                },
                new StationDefinition
                {
                    Type = StationType.Study, Name = "연구실", Description = "인간 시대 유물을 해독해 기록을 읽는다. 해독해도 유물은 남는다.",
                    Levels =
                    {
                        L(20000, 2, "1등급 유물 해독", ("mat_cloth", 2), ("mat_bolts", 1)),
                        L(50000, 3, "2등급 유물 해독", ("mat_battery", 1), ("mat_wire", 2)),
                        L(110000, 5, "3등급 유물 해독", ("val_gpu", 1)),
                        L(200000, 6, "마지막 기록 해독 (갈피의 기억)", CompanionNeed.Joined, ("val_gpu", 1), ("mat_battery", 2)),
                        L(320000, 8, "해독 경험치 2배 (갈피의 서고)", CompanionNeed.Bonded, ("val_core", 1), ("val_camera", 1)),
                    },
                },
            }) HideoutDatabase.RegisterStation(st);

            foreach (var r in new[]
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
                R("r_ammo556ap", "ammo_556_ap", 20, 4, ("mat_powder", 2), ("mat_joint", 1)),
                R("r_ammo762ap", "ammo_762_ap", 15, 5, ("mat_powder", 3), ("mat_joint", 1), ("mat_bolts", 1)),
                R(StationType.Kitchen, "r_soup", "food_soup", 1, 1, ("food_bar", 2), ("drink_water", 1)),
                R(StationType.Kitchen, "r_stew", "food_stew", 1, 2, ("food_can", 1), ("drink_water", 1)),
                R(StationType.Kitchen, "r_meal", "food_meal", 1, 3, ("food_can", 2), ("drink_soda", 1)),
                R(StationType.Kitchen, "r_ration", "food_ration", 2, 4, ("food_can", 1), ("food_bar", 2), ("drink_water", 1)),
                R(StationType.Kitchen, "r_stirfry", "food_stirfry", 1, 2, ("crop_veg", 3)),
                R(StationType.Tailor, "r_t_bandage", "med_bandage", 3, 1, ("mat_cloth", 2)),
                R(StationType.Tailor, "r_t_bag", "bag_small", 1, 2, ("mat_cloth", 4), ("mat_wire", 1)),
                R(StationType.Tailor, "r_t_vest", "arm_body_t1", 1, 3, ("mat_cloth", 5), ("mat_joint", 2)),
                R(StationType.Tailor, "r_t_helm", "arm_head_t1", 1, 3, ("mat_cloth", 2), ("mat_bolts", 3), ("mat_joint", 1)),
                R(StationType.Tailor, "r_t_boots", "arm_feet_t1", 1, 2, ("mat_cloth", 3), ("mat_joint", 1)),
                R(StationType.Tailor, "r_t_tbag", "bag_tactical", 1, 4, ("mat_cloth", 5), ("mat_wire", 2), ("mat_joint", 2)),
                R(StationType.Tailor, "r_t_tactical", "arm_body_t2", 1, 5, ("mat_cloth", 5), ("mat_joint", 3), ("val_dress", 1)),
                R(StationType.Lab, "r_l_pain", "med_painkiller", 1, 1, ("crop_herb", 2)),
                R(StationType.Lab, "r_l_chem", "mat_chem", 1, 2, ("crop_herb", 2), ("drink_water", 1)),
                R(StationType.Lab, "r_l_kit", "med_kit", 1, 3, ("mat_chem", 1), ("crop_herb", 1), ("mat_cloth", 2)),
                R(StationType.Lab, "r_l_stim", "med_stim", 1, 4, ("mat_chem", 2), ("crop_herb", 1)),
                R(StationType.Lab, "r_l_surgery", "med_surgery", 2, 5, ("mat_chem", 3), ("mat_joint", 2), ("crop_herb", 2)),
                Co(StationType.Kitchen, "pureum", "co_garden", "food_garden", 1, 4, ("crop_veg", 2), ("crop_fruit", 1), ("crop_herb", 1), ("food_can", 1)),
                Co(StationType.Workbench, "mushoe", "co_suppressor", "att_suppressor", 1, 4, ("mat_joint", 2), ("mat_bolts", 3), ("mat_battery", 1)),
                Co(StationType.Lab, "mushoe", "co_nanokit", "med_nanokit", 1, 4, ("mat_chem", 2), ("mat_joint", 2), ("mat_battery", 1)),
                Co(StationType.Training, "galpi", "co_cachekey", "key_cache", 1, 4, ("mat_wire", 3), ("mat_battery", 1), ("val_camera", 1)),
                Co(StationType.Generator, "meari", "co_flash", "thr_flash", 3, 4, ("mat_battery", 1), ("mat_powder", 1)),
                Co(StationType.Workbench, "arin", "co_556ap", "ammo_556_ap", 40, 5, ("mat_powder", 3), ("mat_chem", 1), ("mat_joint", 1)),
                R(StationType.Kitchen, "r_feast", "food_feast", 1, 5, ("food_can", 2), ("drink_soda", 2), ("mat_chem", 1)),
            }) HideoutDatabase.RegisterRecipe(r);
        }
    }
}
