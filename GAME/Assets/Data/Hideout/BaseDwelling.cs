using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>
    /// 은신처 건물의 방, 가구, 주제 묶음. 설정은 ETC/Docs/Design/safehouse/01_시스템_개요.md 를 따른다.
    /// 가구는 창고(결의 공방)에서 만들거나 출격 중 잡동사니 상자에서 줍는다.
    /// </summary>
    public static class BaseDwelling
    {
        static List<KeyValuePair<string, int>> Items(params (string id, int n)[] items)
        {
            var l = new List<KeyValuePair<string, int>>();
            foreach (var (id, n) in items) l.Add(new KeyValuePair<string, int>(id, n));
            return l;
        }

        static void Room(string id, string name, Floor floor, RoomKind kind, int w, int h, int cap, int money, string desc,
            params (string id, int n)[] items)
            => DwellingDatabase.RegisterRoom(new RoomDefinition
            {
                Id = id, Name = name, Floor = floor, Kind = kind, Width = w, Height = h, ComfortCap = cap, Money = money,
                Description = desc, Items = Items(items),
            });

        // 가구: 이름표, 이름, 짧은 이름, 주제, 가로, 세로, 아늑함, 색, 설명
        static readonly (string id, string name, string shortName, string theme, int w, int h, int comfort, int color, string desc)[] s_Furniture =
        {
            ("deco_home_table", "옛 가정집 식탁", "식탁", "home", 2, 2, 6, 0xB08050, "네 식구가 둘러앉던 원목 식탁."),
            ("deco_home_sofa", "낡은 흔들 소파", "소파", "home", 3, 2, 8, 0xA06060, "앉으면 천천히 흔들린다. 쿠션이 꺼져 있다."),
            ("deco_home_clock", "벽시계", "벽시계", "home", 1, 1, 3, 0xD0B080, "아직 똑딱거린다. 시간은 조금 틀린다."),
            ("deco_bar_cot", "야전 침대", "야전침대", "barracks", 3, 1, 5, 0x607050, "접이식 군용 침대. 딱딱하지만 튼튼하다."),
            ("deco_bar_crate", "탄약 상자 탁자", "상자탁자", "barracks", 2, 1, 4, 0x6A7040, "빈 탄약 상자를 엎어 만든 탁자."),
            ("deco_bar_flag", "부대 깃발", "깃발", "barracks", 1, 2, 3, 0x405080, "주인 잃은 부대의 깃발."),
            ("deco_shop_bench", "원목 작업대", "작업대", "workshop", 3, 2, 6, 0x9A7040, "결이 깎은 단단한 작업대."),
            ("deco_shop_tools", "공구 벽걸이", "공구걸이", "workshop", 2, 1, 4, 0x707070, "공구가 가지런히 걸린 판."),
            ("deco_shop_lamp", "작업등", "작업등", "workshop", 1, 1, 3, 0xE0C060, "목이 꺾이는 노란 작업등."),
            ("deco_doll_case", "유리 진열장", "진열장", "dollshop", 2, 2, 8, 0xC0E0F0, "인형 가게에 있던 반짝이는 진열장."),
            ("deco_doll_mannequin", "작은 마네킹", "마네킹", "dollshop", 1, 2, 5, 0xE8D0C0, "옷을 입혀 두는 작은 마네킹."),
            ("deco_doll_curtain", "레이스 커튼", "커튼", "dollshop", 2, 1, 4, 0xF0E0F0, "고운이 손질한 레이스 커튼."),
            ("deco_cabin_stove", "무쇠 난로", "난로", "cabin", 2, 2, 9, 0x403838, "불씨가 가장 좋아하는 따뜻한 난로."),
            ("deco_cabin_rug", "털 깔개", "깔개", "cabin", 2, 2, 5, 0xC0A080, "포근한 털 깔개."),
            ("deco_cabin_wood", "장작 바구니", "장작", "cabin", 1, 1, 3, 0x8A6040, "마른 장작이 가득하다."),
            ("deco_garden_pot", "큰 화분", "화분", "garden", 1, 2, 4, 0x50A050, "잎이 넓은 식물이 자라는 화분."),
            ("deco_garden_arch", "덩굴 아치", "덩굴아치", "garden", 2, 2, 6, 0x408040, "푸름이 덩굴을 감아 만든 아치."),
            ("deco_garden_cage", "빈 새장", "새장", "garden", 1, 1, 3, 0xD0C080, "새는 없지만 문은 열려 있다."),
            ("deco_lib_shelf", "책장", "책장", "library", 2, 2, 7, 0x704830, "낡은 책이 빼곡한 책장."),
            ("deco_lib_chair", "독서 의자", "독서의자", "library", 2, 1, 5, 0x803040, "팔걸이가 넓은 독서 의자."),
            ("deco_lib_globe", "지구본", "지구본", "library", 1, 1, 4, 0x4080C0, "장벽 너머의 땅이 그려져 있다."),
        };

        public static void Register()
        {
            // ── 주제 묶음 ──
            var themes = new Dictionary<string, ThemeDefinition>
            {
                { "home", new ThemeDefinition { Id = "home", Name = "옛 가정집" } },
                { "barracks", new ThemeDefinition { Id = "barracks", Name = "군용 막사" } },
                { "workshop", new ThemeDefinition { Id = "workshop", Name = "낡은 공방" } },
                { "dollshop", new ThemeDefinition { Id = "dollshop", Name = "인형 가게" } },
                { "cabin", new ThemeDefinition { Id = "cabin", Name = "겨울 산장" } },
                { "garden", new ThemeDefinition { Id = "garden", Name = "정원" } },
                { "library", new ThemeDefinition { Id = "library", Name = "서재" } },
            };

            // ── 가구 ──
            foreach (var f in s_Furniture)
            {
                ItemDatabase.Register(new ItemDefinition
                {
                    Id = f.id, Name = f.name, ShortName = f.shortName, Category = ItemCategory.Furniture,
                    Width = f.w, Height = f.h, BasePrice = f.comfort * 1500, LootWeight = 3, Color = f.color,
                    Rarity = f.comfort >= 8 ? ItemRarity.Rare : f.comfort >= 5 ? ItemRarity.Uncommon : ItemRarity.Common,
                    Weight = 1.5f * f.w * f.h,
                    Description = f.desc + $" 은신처 방에 놓으면 아늑함 {f.comfort} ({themes[f.theme].Name}).",
                    Decor = new DecorStats { Comfort = f.comfort, Theme = f.theme },
                });
                themes[f.theme].Items.Add(f.id);

                // 제작: 아늑함이 클수록 높은 단계. 인형 가게 가구는 고운과 함께, 정원 가구는 푸름과 함께 만든다.
                int level = f.comfort >= 9 ? 4 : f.comfort >= 7 ? 3 : f.comfort >= 5 ? 2 : 1;
                var r = new Recipe { Id = "r_" + f.id, OutputId = f.id, OutputCount = 1, WorkbenchLevel = level, Station = StationType.Storage };
                r.Inputs.Add(new KeyValuePair<string, int>("mat_bolts", 1 + f.comfort / 3));
                if (f.theme == "dollshop" || f.theme == "cabin" || f.theme == "home") r.Inputs.Add(new KeyValuePair<string, int>("mat_cloth", 1 + f.comfort / 3));
                if (f.theme == "workshop" || f.theme == "barracks" || f.theme == "library") r.Inputs.Add(new KeyValuePair<string, int>("mat_wire", 1 + f.comfort / 4));
                if (f.theme == "garden") r.Inputs.Add(new KeyValuePair<string, int>("crop_veg", 2));
                if (f.comfort >= 7) r.Inputs.Add(new KeyValuePair<string, int>("mat_joint", f.comfort / 4));
                if (f.theme == "dollshop") { r.Partner = "goun"; r.WorkbenchLevel = System.Math.Max(level, 2); }
                if (f.theme == "garden") r.Partner = "pureum";
                HideoutDatabase.RegisterRecipe(r);
            }
            foreach (var t in themes.Values) DwellingDatabase.RegisterTheme(t);

            // ── 방 (1층은 시작, 지하 2등급, 2층 3등급, 3층·옥상 4등급) ──
            DwellingDatabase.RegisterRoom(new RoomDefinition
            {
                Id = "g_hall", Name = "현관 거실", Floor = Floor.Ground, Kind = RoomKind.Living, Width = 6, Height = 4, ComfortCap = 60,
                Description = "처음 숨어든 곳. 잔해를 겨우 치운 거실.", StartsRestored = true,
            });
            Room("g_work", "작업실", Floor.Ground, RoomKind.Work, 5, 4, 40, 15000, "작업대를 들인 방.", ("mat_bolts", 2));
            Room("g_kitchen", "부엌", Floor.Ground, RoomKind.Work, 5, 4, 40, 15000, "가스레인지가 아직 살아 있다.", ("mat_bolts", 2));
            Room("g_store", "창고방", Floor.Ground, RoomKind.Work, 5, 3, 30, 12000, "선반을 들일 수 있는 좁은 방.", ("mat_bolts", 1));
            Room("g_side", "복도 끝 방", Floor.Ground, RoomKind.Living, 5, 4, 50, 20000, "창문이 하나 있는 작은 방.", ("mat_cloth", 2), ("mat_bolts", 2));

            Room("b_boiler", "보일러실", Floor.Basement, RoomKind.Work, 5, 4, 30, 30000, "멈춘 보일러가 있다.", ("mat_wire", 2), ("mat_bolts", 2));
            Room("b_cellar", "저장고", Floor.Basement, RoomKind.Work, 6, 4, 40, 30000, "서늘해서 음식을 두기 좋다.", ("mat_bolts", 3));
            Room("b_power", "발전기실", Floor.Basement, RoomKind.Work, 5, 4, 30, 40000, "굵은 전선이 벽을 타고 지나간다.", ("mat_wire", 3), ("mat_battery", 1));
            Room("b_lab", "지하 실험실", Floor.Basement, RoomKind.Work, 6, 4, 40, 45000, "타일 벽이 깨끗하게 남았다.", ("mat_chem", 1), ("mat_bolts", 3));

            for (int i = 1; i <= 6; i++)
                Room("s_bed" + i, "2층 침실 " + i, Floor.Second, RoomKind.Living, 5, 4, 70, 50000 + i * 5000, "동료에게 내줄 수 있는 침실.",
                    ("mat_cloth", 3), ("mat_bolts", 3), ("mat_wire", 1));
            Room("s_living", "2층 거실", Floor.Second, RoomKind.Living, 7, 5, 100, 80000, "모두가 모이는 넓은 거실.", ("mat_cloth", 4), ("mat_joint", 2));
            Room("s_bath", "욕실", Floor.Second, RoomKind.Work, 4, 3, 30, 40000, "물이 나오면 좋겠다.", ("mat_bolts", 3), ("mat_wire", 2));

            Room("t_study", "서재", Floor.Third, RoomKind.Living, 6, 4, 90, 120000, "책장이 벽을 덮은 방.", ("mat_joint", 3), ("mat_cloth", 3));
            Room("t_research", "연구 방", Floor.Third, RoomKind.Work, 6, 4, 50, 120000, "칠판에 누군가의 계산이 남아 있다.", ("mat_battery", 2), ("mat_wire", 3));
            Room("t_gallery", "전시실", Floor.Third, RoomKind.Display, 8, 4, 160, 160000, "유물을 걸어 두는 방. 유물의 아늑함이 1.5배.", ("mat_joint", 3), ("mat_battery", 1));
            Room("t_attic", "다락", Floor.Third, RoomKind.Living, 6, 3, 70, 100000, "비스듬한 천장 아래 아늑한 다락.", ("mat_cloth", 4), ("mat_bolts", 3));

            Room("r_garden", "옥상 정원", Floor.Roof, RoomKind.Living, 8, 5, 140, 200000, "하늘이 보이는 옥상. 장벽도 보인다.", ("mat_fuel", 1), ("mat_joint", 3), ("mat_cloth", 4));
        }
    }
}
