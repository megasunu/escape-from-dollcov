using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>
    /// 기본 동료 인형. 모두 인공지능이 들어간 인형이며, 저마다 전쟁 전 인간을 위해 만들어진 용도를 지금도 간직한다.
    /// 설정은 ETC/Docs/Design/safehouse/02_동료_인형.md 를 따른다.
    /// </summary>
    public static class BaseCompanions
    {
        static List<KeyValuePair<string, int>> Items(params (string id, int n)[] items)
        {
            var l = new List<KeyValuePair<string, int>>();
            foreach (var (id, n) in items) l.Add(new KeyValuePair<string, int>(id, n));
            return l;
        }

        static CompanionPair Pair(string id, string a, string b, string relation, params string[][] talks)
        {
            var x = new CompanionPair { Id = id, A = a, B = b, Relation = relation };
            x.Talks.AddRange(talks);
            return x;
        }

        public static void Register()
        {
            foreach (var c in new[]
            {
                new CompanionDefinition
                {
                    Id = "mushoe", Name = "무쇠", Role = "정비사", Origin = "대형 공장의 설비 수리 인형",
                    Description = "크고 각진 몸, 공구 묶음으로 바뀐 한쪽 팔. 말수는 적지만 고장 난 것을 그냥 두지 못한다.",
                    Station = StationType.Infirmary, Join = CompanionJoin.Recruit,
                    RequiredSurvived = 1, JoinItems = Items(("mat_bolts", 2)),
                    Hint = "한 번이라도 살아서 돌아오면, 폐공장에서 만난 정비 인형이 따라올 마음을 먹는다.",
                    HairColor = 0x5A5F66, IrisColor = 0xE8A23A, SkinColor = 0xD8C8B8, HairStyle = "bob", Outfit = 3, Accessory = 0,
                    JoinLine = "엉망이군. …고쳐 줄 테니 볼트나 좀 가져와.",
                    Lines = { "고쳐 둘게.", "관절에 모래가 꼈어. 다음엔 조심해.", "그건 버려. 못 써.", "공장이 멈춘 날에도 난 기계 옆에 있었지." },
                    LikedGifts = { "mat_bolts", "mat_joint", "mat_wire" }, LikedTheme = "workshop",
                    StoryTitle = "공장의 마지막 설비",
                    StoryText = "끝까지 지키다 홀로 남은 공장의 마지막 설비를 되살리고 싶어 한다. 축전지와 관절 부품이 필요하다.",
                    StoryItems = Items(("mat_battery", 2), ("mat_joint", 3)),
                    StoryDoneLine = "…돌아간다. 고맙다. 이제 네 몸도 끝까지 책임지지.",
                    SupportItem = "med_tourniquet",
                },
                new CompanionDefinition
                {
                    Id = "haedam", Name = "해담", Role = "요리사", Origin = "고급 식당의 조리 인형",
                    Description = "단정한 흰 조리복의 조리 인형. 먹을 이가 사라진 뒤에도 요리를 멈추지 못했다. 미각 감지기가 망가져 있다.",
                    Station = StationType.Kitchen, Join = CompanionJoin.Rescue,
                    RequiredLevel = 3, RequiredMap = "residential", JoinItems = Items(("val_eye", 1), ("mat_wire", 2)),
                    Hint = "폐쇄 주거 구역의 무너진 식당에 같은 요리를 되풀이하는 인형이 갇혀 있다. 그곳에서 살아 나오면 데려올 수 있다. 고치려면 감지기 부품이 필요하다.",
                    HairColor = 0xF4EEE6, IrisColor = 0xC0503A, SkinColor = 0, HairStyle = "buns", Outfit = 1, Accessory = 1,
                    JoinLine = "다시 맛을 느낄 수 있군요. 오늘의 요리를 내어 드리겠습니다.",
                    Lines = { "오늘의 요리를 내어 드리겠습니다.", "조리대가 깨끗해야 마음이 놓입니다.", "먹는다는 건, 아직 살아 있다는 뜻이지요.", "마지막 손님은 늘 같은 것을 주문하셨습니다." },
                    LikedGifts = { "food_can", "drink_soda", "val_music_box" }, LikedTheme = "home",
                    StoryTitle = "마지막 손님의 주문서",
                    StoryText = "마지막 손님이 남긴 주문서의 요리를 완성하려 한다. 통조림, 생수, 그리고 그 손님을 기억할 사진기가 필요하다.",
                    StoryItems = Items(("food_can", 3), ("drink_water", 2), ("val_camera", 1)),
                    StoryDoneLine = "주문하신 요리, 이제야 내어 드립니다. …이 맛을 당신과 나누고 싶었습니다.",
                    SupportItem = "food_ration",
                },
                new CompanionDefinition
                {
                    Id = "byeorim", Name = "벼림", Role = "무기공", Origin = "군수 공장의 조립 인형",
                    Description = "낮고 단단한 몸, 얼굴 절반을 가린 용접 가리개. 자신이 만든 무기가 전쟁에 쓰인 것을 괴로워한다.",
                    Station = StationType.Workbench, Join = CompanionJoin.Rescue,
                    RequiredLevel = 3, RequiredMap = "factory", RequiredStationLevel = 2, JoinItems = Items(("mat_joint", 3)),
                    Hint = "공업 항만 지구의 무너진 조립실 아래 인형이 깔려 있다. 그곳에서 살아 나오고 작업대를 2단계로 갖추면 데려올 수 있다. 손 관절을 갈아 끼워야 한다.",
                    HairColor = 0x2E2A2A, IrisColor = 0xD24A3A, SkinColor = 0, HairStyle = "pony", Outfit = 4, Accessory = 0,
                    JoinLine = "제대로 된 작업대군. 좋아, 지키는 무기만 만들어 주지.",
                    Lines = { "이건 내 작품이 아니야.", "총은 장식이 아니다.", "화약은 조금만 더. 정확하게.", "내가 만든 총이 누구를 겨눴는지, 아직 기억해." },
                    LikedGifts = { "mat_powder", "mat_bolts", "val_gpu" }, LikedTheme = "barracks",
                    StoryTitle = "첫 무기의 설계도",
                    StoryText = "지키는 무기만 만들겠다는 다짐을 담아 첫 무기의 설계를 다시 그리려 한다. 연산 기판과 화약이 필요하다.",
                    StoryItems = Items(("val_gpu", 1), ("mat_powder", 5)),
                    StoryDoneLine = "됐다. 이건 처음으로, 내가 만들고 싶어서 만든 거야.",
                    SupportItem = "thr_frag",
                },
                new CompanionDefinition
                {
                    Id = "bulssi", Name = "불씨", Role = "전력 기술자", Origin = "발전소 관리 인형",
                    Description = "작은 몸에 큰 전지 묶음을 멘 인형. 겁이 많고, 전력이 끊기는 것을 가장 두려워한다.",
                    Station = StationType.Generator, Join = CompanionJoin.Rescue,
                    RequiredLevel = 4, RequiredMap = "factory", JoinItems = Items(("mat_battery", 2)),
                    Hint = "공업 항만 지구 항구의 정전된 변전소에 거의 방전된 인형이 있다. 그곳에서 살아 나오면 데려올 수 있다. 충전할 축전지가 필요하다.",
                    HairColor = 0xF28A2E, IrisColor = 0xF2C84C, SkinColor = 0, HairStyle = "twin", Outfit = 2, Accessory = 2,
                    JoinLine = "부, 불이 들어왔어요…! 여기, 밝아서 좋아요.",
                    Lines = { "그, 그거 과부하 걸려요…", "작은 불이라도 켜 두면 덜 무서워요.", "전선은 제가 볼게요. 조, 조심히요.", "도시의 불이 하나씩 꺼지던 밤을 기억해요." },
                    LikedGifts = { "mat_battery", "mat_fuel", "mat_wire" }, LikedTheme = "cabin",
                    StoryTitle = "다시 켜지는 불",
                    StoryText = "멈춘 발전소 한 기를 되살려 도시에 불을 하나라도 다시 켜고 싶어 한다. 동력 핵과 연료가 필요하다.",
                    StoryItems = Items(("val_core", 1), ("mat_fuel", 2)),
                    StoryDoneLine = "보, 보여요? 저기 불 하나…! 이제 안 무서워요.",
                    SupportItem = "thr_flash",
                },
                new CompanionDefinition
                {
                    Id = "gyeol", Name = "결", Role = "장인", Origin = "가구 공방의 목공 인형",
                    Description = "나뭇결 무늬 외피에 대패와 끌을 찬 인형. 느리지만 한 번 시작한 일은 끝을 본다.",
                    Station = StationType.Storage, Join = CompanionJoin.Recruit,
                    RequiredLevel = 4, RequiredMap = "woods", RequiredStationLevel = 2, JoinMoney = 20000, JoinItems = Items(("mat_bolts", 4)),
                    Hint = "안개 숲 오두막에서 혼자 가구를 만드는 인형이 있다. 숲에서 살아 나오고 창고를 2단계로 넓혀 제대로 된 작업 공간을 보여 주면 따라온다.",
                    HairColor = 0x8A5A36, IrisColor = 0x6E9A4C, SkinColor = 0xE8D2BC, HairStyle = "pony", Outfit = 5, Accessory = 0,
                    JoinLine = "공간은 쓸 만하군. 나무는 거짓말을 안 해. 나도 안 하고.",
                    Lines = { "나무는 거짓말을 안 해.", "선반은 하나씩, 천천히.", "싸구려 합판은 들이지 마.", "만들다 만 의자가 하나 있어. 누구 것이었는지 몰라." },
                    LikedGifts = { "val_music_box", "val_dollhead", "mat_bolts" }, LikedTheme = "workshop",
                    StoryTitle = "만들다 만 흔들의자",
                    StoryText = "주인을 알 수 없는 흔들의자를 마저 완성하려 한다. 의자에 앉힐 작은 드레스와 관절 부품이 실마리다.",
                    StoryItems = Items(("val_dress", 1), ("mat_joint", 3)),
                    StoryDoneLine = "다 됐어. 주인이 누구였든, 이제 여기 사는 우리 것이야.",
                    SupportItem = "med_splint",
                },
                new CompanionDefinition
                {
                    Id = "meari", Name = "메아리", Role = "통신병", Origin = "군 통신 인형",
                    Description = "머리 위 접이식 안테나와 낡은 군번줄. 농담을 잘하지만 전쟁 이야기만 나오면 말이 없어진다.",
                    Station = StationType.Training, Join = CompanionJoin.Recruit,
                    RequiredLevel = 5, RequiredMap = "resort", JoinItems = Items(("mat_wire", 3), ("mat_battery", 1)),
                    Hint = "산속 리조트의 숲 너머에서 정체 모를 무전이 잡힌다. 그곳에서 살아 나오면 무전의 주인을 찾을 수 있다. 통신기를 고칠 전선과 축전지가 필요하다.",
                    HairColor = 0x4C6A8C, IrisColor = 0x7CD2E8, SkinColor = 0, HairStyle = "bob", Outfit = 6, Accessory = 3,
                    JoinLine = "여기는 메아리, 응답 확인. …드디어 누가 들어 줬네.",
                    Lines = { "여기는 메아리, 들리면 응답 바람.", "훈련은 실전처럼. 농담은 훈련처럼.", "조용한 방은 싫어. 잡음이라도 있어야지.", "끝내 전하지 못한 무전이 하나 있어." },
                    LikedGifts = { "mat_wire", "val_camera", "drink_soda" }, LikedTheme = "barracks",
                    StoryTitle = "전하지 못한 마지막 무전",
                    StoryText = "마지막 명령을 전하지 못한 부대에게 끝내 그 무전을 보내려 한다. 연산 기판과 전선이 필요하다.",
                    StoryItems = Items(("val_gpu", 1), ("mat_wire", 5)),
                    StoryDoneLine = "…송신 완료. 받는 이가 없어도 괜찮아. 이제 내 귀는 너희 쪽에만 열어 둘게.",
                    SupportItem = "thr_smoke",
                },
                new CompanionDefinition
                {
                    Id = "pureum", Name = "푸름", Role = "정원사", Origin = "저택 정원 관리 인형",
                    Description = "넓은 챙 모자와 흙 묻은 장갑, 몸 곳곳에 감긴 덩굴. 느긋하고 다정하며 식물에게 말을 건다.",
                    Station = StationType.Garden, Join = CompanionJoin.Rescue,
                    RequiredLevel = 3, RequiredMap = "residential", RequiredStationLevel = 1, JoinItems = Items(("mat_joint", 2)),
                    Hint = "폐쇄 주거 구역의 저택 정원에서 덩굴에 묶여 움직이지 못하는 인형이 있다. 그곳에서 살아 나오고 재배실을 지어 두면 데려올 수 있다. 굳은 관절을 갈아 끼워야 한다.",
                    HairColor = 0x7CBF6A, IrisColor = 0x4C9A5A, SkinColor = 0, HairStyle = "long", Outfit = 7, Accessory = 4,
                    JoinLine = "어머, 햇빛이 드는 방이네요. 천천히 자라도 괜찮아요.",
                    Lines = { "천천히 자라도 괜찮아요.", "얘들아, 오늘은 손님이 왔단다.", "금속만 있는 방은 조금 추워요.", "어린 주인님과 심은 나무가 있었어요." },
                    LikedGifts = { "crop_fruit", "drink_water", "mat_cloth" }, LikedTheme = "garden",
                    StoryTitle = "어린 주인과 심은 나무",
                    StoryText = "저택의 어린 주인과 함께 심은 나무의 씨앗을 옥상에 다시 심고 싶어 한다. 과일과, 주인이 아끼던 인형 머리가 필요하다.",
                    StoryItems = Items(("crop_fruit", 3), ("val_dollhead", 1)),
                    StoryDoneLine = "싹이 났어요. 주인님은 없지만… 이제 이 나무는 우리 모두의 것이에요.",
                    SupportItem = "crop_fruit",
                },
                new CompanionDefinition
                {
                    Id = "moa", Name = "모아", Role = "상인", Origin = "백화점 안내 인형",
                    Description = "화려하지만 낡은 제복, 늘 웃는 얼굴로 굳은 표정판. 밝고 수다스럽고 계산이 빠르다.",
                    Station = StationType.Exchange, Join = CompanionJoin.Recruit,
                    RequiredLevel = 2, RequiredSurvived = 3, JoinMoney = 30000,
                    Hint = "출격 지역을 떠도는 안내 인형이 단골을 찾고 있다. 세 번 살아 돌아와 믿을 만한 손님이 되면 입점비를 받고 은신처에 가게를 연다.",
                    HairColor = 0xF2C04C, IrisColor = 0xE86A8A, SkinColor = 0, HairStyle = "twin", Outfit = 8, Accessory = 1,
                    JoinLine = "어서 오세요! 오늘부터 이곳이 제 가게예요. 특별가로 모실게요!",
                    Lines = { "어서 오세요! 오늘만 특별가예요!", "텅 빈 진열대는 못 참아요.", "손해 보는 장사는 안 해요. 대신 당신한텐 조금 덜 남겨요.", "백화점 지하 창고에 옛 동료들이 잠들어 있어요." },
                    LikedGifts = { "val_gold_chain", "val_camera", "val_dollhead" }, LikedTheme = "dollshop",
                    StoryTitle = "백화점 창고의 옛 동료들",
                    StoryText = "백화점 지하 창고에 잠든 옛 안내 인형들을 깨우려 한다. 금목걸이와 축전지가 필요하다.",
                    StoryItems = Items(("val_gold_chain", 2), ("mat_battery", 2)),
                    StoryDoneLine = "다들 깨어났어요! 이제 단골 장부가 엄청 두꺼워질 거예요.",
                    SupportItem = "drink_soda",
                },
                new CompanionDefinition
                {
                    Id = "goun", Name = "고운", Role = "재봉사", Origin = "맞춤 옷가게의 재단 인형",
                    Description = "가는 몸, 손목에 감긴 줄자, 직접 지은 우아한 옷. 까다롭고 미적 감각이 날카롭지만 칭찬에 약하다.",
                    Station = StationType.Tailor, Join = CompanionJoin.Recruit,
                    RequiredLevel = 4, RequiredMap = "factory", JoinItems = Items(("mat_cloth", 5), ("val_dress", 1)),
                    Hint = "공업 항만 지구 항구 상가의 폐허 옷가게를 지키는 재단 인형이 있다. 그곳에서 살아 나오고 마음에 들 만한 천과 드레스를 가져가면 따라온다.",
                    HairColor = 0x3A2E4C, IrisColor = 0xB46AD2, SkinColor = 0, HairStyle = "long", Outfit = 9, Accessory = 2,
                    JoinLine = "…솜씨 좋은 드레스군요. 좋아요, 그 옷차림부터 고쳐 드리죠.",
                    Lines = { "그 옷, 당장 벗으세요.", "색이 안 어울리는 방은 견딜 수가 없어요.", "…칭찬은 됐어요. 조금만 더 해 주시든가요.", "끝내 완성하지 못한 혼례복이 있어요." },
                    LikedGifts = { "val_dress", "mat_cloth", "val_eye" }, LikedTheme = "dollshop",
                    StoryTitle = "완성하지 못한 혼례복",
                    StoryText = "주인을 잃은 혼례복의 마지막 장식을 달려 한다. 드레스 두 벌의 레이스와 금목걸이가 필요하다.",
                    StoryItems = Items(("val_dress", 2), ("val_gold_chain", 1)),
                    StoryDoneLine = "완성이에요. 입을 사람은 없어도… 이건 제가 만든 것 중 가장 아름다워요.",
                    SupportItem = "med_bandage", SupportCount = 2,
                },
                new CompanionDefinition
                {
                    Id = "arin", Name = "아린", Role = "화학자", Origin = "연구소의 실험 조수 인형",
                    Description = "실험복에 한쪽 눈은 확대 렌즈, 손끝에 약품 얼룩. 호기심이 넘치고 위험한 실험을 즐기며 감정 표현이 서툴다.",
                    Station = StationType.Lab, Join = CompanionJoin.Rescue,
                    RequiredLevel = 4, RequiredMap = "woods", JoinItems = Items(("mat_chem", 2), ("mat_battery", 1)),
                    Hint = "안개 숲 연구소의 격리실에 실험 조수 인형이 갇혀 있다. 그곳에서 살아 나오면 데려올 수 있다. 격리 장치를 풀 약품과 축전지가 필요하다.",
                    HairColor = 0xE8F2F4, IrisColor = 0x4CE8C8, SkinColor = 0, HairStyle = "bob", Outfit = 10, Accessory = 0,
                    JoinLine = "격리 해제 확인! 이제 마음껏 섞어 볼 수 있겠네요.",
                    Lines = { "이걸 섞으면 어떻게 될까요?", "먼지는 실험의 적이에요.", "…이게 기쁨이라는 감정인가요? 기록해 둘게요.", "감염 코드가 어디서 왔는지, 연구소는 알고 있었어요." },
                    LikedGifts = { "mat_chem", "crop_herb", "val_gpu" }, LikedTheme = "library",
                    StoryTitle = "감염 코드의 기원",
                    StoryText = "연구소가 숨긴 감염 코드의 기원을 밝히고 치료 장치를 완성하려 한다. 연산 기판, 약품, 약초가 필요하다.",
                    StoryItems = Items(("val_gpu", 1), ("mat_chem", 4), ("crop_herb", 3)),
                    StoryDoneLine = "치료 장치 완성. …무서웠어요. 아, 이게 두려움이었군요. 이제 알았으니 괜찮아요.",
                    SupportItem = "med_painkiller",
                },
                new CompanionDefinition
                {
                    Id = "galpi", Name = "갈피", Role = "기록관", Origin = "도서관 사서 인형",
                    Description = "동그란 안경 모양 감지기와 낡은 망토, 몸 안에 기록 장치가 가득하다. 조용하고 사려 깊으며 인간을 가장 깊이 그리워한다.",
                    Station = StationType.Study, Join = CompanionJoin.Rescue,
                    RequiredLevel = 5, RequiredMap = "residential", RequiredStationLevel = 2, JoinItems = Items(("rel_photo", 1), ("rel_letter", 1)),
                    Hint = "폐쇄 주거 구역의 무너진 도서관 지하에 기억 장치가 망가진 사서 인형이 있다. 연구실을 2단계로 갖추고, 기억을 되살릴 인간 시대 유물(가족사진, 편지)을 가져가면 데려올 수 있다.",
                    HairColor = 0x6A4A3A, IrisColor = 0x9A8A5A, SkinColor = 0, HairStyle = "long", Outfit = 11, Accessory = 3,
                    JoinLine = "이 기록에 따르면… 저는 아직 읽을 것이 많이 남았군요. 함께 읽어 주시겠습니까.",
                    Lines = { "이 기록에 따르면…", "시끄러운 곳에서는 글자가 흩어집니다.", "인간은 이야기를 남기는 존재였습니다. 우리도 그렇습니다.", "인간이 마지막으로 남긴 기록이 어딘가에 있습니다." },
                    LikedGifts = { "rel_book", "rel_tape", "rel_diary" }, LikedTheme = "library",
                    StoryTitle = "인간의 마지막 기록",
                    StoryText = "인간이 마지막으로 남긴 기록 장치를 열어 그 안의 진실을 읽으려 한다. 마지막 기록 장치가 필요하다.",
                    StoryItems = Items(("rel_final", 1)),
                    StoryDoneLine = "…들으셨습니까. 그 명령은 당신에게 넣어 둔 것이었습니다. 함께 장벽 밖으로 가지요.",
                    SupportItem = "food_bar",
                },
            })
            {
                if (c.Join == CompanionJoin.Rescue)
                {
                    // 구조형 동료는 출격 지역에 고장 난 채 놓인다. 핵심 장치를 회수해 살아 나와야 고칠 수 있다.
                    c.RescueItem = "rescue_" + c.Id;
                    ItemDatabase.Register(new ItemDefinition
                    {
                        Id = c.RescueItem, Name = c.Name + "의 핵심 장치", ShortName = c.Name + "핵심",
                        Category = ItemCategory.Valuable, Tier = ItemTier.T3, BasePrice = 500, LootWeight = 0,
                        Color = 0x70E0FF, Weight = 0.5f,
                        Description = $"고장 난 {c.Role} 인형 {c.Name}의 핵심 장치. 은신처로 가져가면 동료 탭에서 고쳐 데려올 수 있다.",
                    });
                    c.JoinItems.Insert(0, new KeyValuePair<string, int>(c.RescueItem, 1));
                    c.Hint += " 그 지역 지도(M)에 구조 신호가 보인다. 쓰러진 인형에게서 핵심 장치를 꺼내 살아 나오자.";
                }
                CompanionDatabase.Register(c);
            }

            foreach (var x in new[]
            {
                Pair("mushoe_byeorim", "mushoe", "byeorim", "공장 출신끼리 티격태격하지만 서로의 실력을 인정한다.",
                    new[] { "벼림: 그 관절, 내가 깎았으면 더 매끈했을걸.", "무쇠: 매끈한 건 금방 부러져.", "벼림: …그래서 네 건 안 부러지나 보지.", "무쇠: 그래." },
                    new[] { "무쇠: 총열 휘었더라. 내가 펴 뒀다.", "벼림: 누가 손대래!", "무쇠: 고맙다는 말은 짧게 해도 돼.", "벼림: …고마워." },
                    new[] { "벼림: 공장 멈추던 날, 넌 끝까지 남았다며.", "무쇠: 기계가 혼자 멈추는 건 싫었어.", "벼림: 나도. 그래서 여기 있는 거겠지." }),
                Pair("haedam_pureum", "haedam", "pureum", "서로의 재료와 요리를 아끼는 다정한 사이.",
                    new[] { "푸름: 해담 씨, 오늘 상추가 아주 잘 자랐어요.", "해담: 그럼 오늘의 요리는 정원 샐러드로 하겠습니다.", "푸름: 상추가 좋아하겠네요." },
                    new[] { "해담: 이 향은… 사라진 품종이군요.", "푸름: 씨앗 하나가 남아 있었어요.", "해담: 정성껏 쓰겠습니다. 한 잎도 남김없이." },
                    new[] { "푸름: 먹을 사람이 없어도 요리를 했다면서요.", "해담: 식탁을 차리는 동안은 누군가 올 것 같았거든요.", "푸름: 이제는 진짜로 오잖아요. 우리가." }),
                Pair("goun_gyeol", "goun", "gyeol", "미적 기준이 달라 자주 다투지만 함께 만든 가구는 최고.",
                    new[] { "고운: 이 의자, 색이 너무 투박해요.", "결: 나무 색이야. 칠하지 마.", "고운: 그럼 방석은 제가 짓겠어요.", "결: …그건 괜찮겠군." },
                    new[] { "결: 선반 다 짰어.", "고운: 모서리에 레이스를 두르면 완벽할 텐데.", "결: 먼지 낀다.", "고운: 먼지도 아름답게 끼게 해 드리죠." },
                    new[] { "고운: 흔들의자 주인, 찾았어요?", "결: 아니. 그래도 마저 만들 거야.", "고운: 그럼 쿠션은 제 몫이에요." }),
                Pair("bulssi_meari", "bulssi", "meari", "겁 많은 불씨를 메아리가 늘 놀리면서도 챙긴다.",
                    new[] { "메아리: 여기는 메아리, 불씨 응답 바람.", "불씨: 히익! 놀, 놀래키지 마요!", "메아리: 응답 확인. 오늘도 겁쟁이 이상 없음." },
                    new[] { "불씨: 밤에 정전되면 어떡해요…", "메아리: 그땐 내가 무전으로 노래 불러 줄게.", "불씨: …그건 더 무서울 것 같아요." },
                    new[] { "메아리: 발전기 소리 좋다. 잡음이 있어야 잠이 와.", "불씨: 저도 불이 켜져 있어야 잠이 와요.", "메아리: 그럼 우린 짝이 맞네." }),
                Pair("arin_mushoe", "arin", "mushoe", "아린의 실험 사고를 무쇠가 늘 수습한다.",
                    new[] { "아린: 무쇠 씨, 실험대에서 연기가 조금 나요!", "무쇠: 조금이 아니잖아.", "아린: 기록해 둘게요. '조금'의 기준 수정." },
                    new[] { "무쇠: 또 손 녹였지.", "아린: 약품이 생각보다 셌어요. 흥미로워요!", "무쇠: …손 내놔. 갈아 줄게." },
                    new[] { "아린: 무쇠 씨는 왜 늘 고쳐 줘요?", "무쇠: 망가진 걸 두면 마음이 안 좋아.", "아린: 마음… 그것도 기록해 둘게요." }),
                Pair("galpi_moa", "galpi", "moa", "갈피는 유물을 지키고 싶고 모아는 팔고 싶어 한다.",
                    new[] { "모아: 이 사진기, 팔면 얼마 나올지 알아요?", "갈피: 값을 매길 수 없는 기록입니다.", "모아: 그러니까 비싸게 팔 수 있다는 거죠!" },
                    new[] { "갈피: 장부에 무엇을 그렇게 적습니까.", "모아: 단골들 얘기요. 누가 뭘 좋아하는지.", "갈피: …그것도 훌륭한 기록이군요." },
                    new[] { "모아: 인간들도 가게에서 웃었을까요?", "갈피: 기록에 따르면, 아주 많이.", "모아: 그럼 저도 계속 웃을래요. 굳은 얼굴이지만요." }),
            }) CompanionDatabase.RegisterPair(x);
        }
    }
}
