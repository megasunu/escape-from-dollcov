using System.Collections.Generic;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>기본 은신처 시설 단계와 제작법.</summary>
    public static class BaseHideout
    {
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
            }) HideoutDatabase.RegisterRecipe(r);
        }
    }
}
