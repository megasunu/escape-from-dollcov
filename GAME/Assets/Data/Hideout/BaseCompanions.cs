using System.Collections.Generic;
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
                    JoinLine = "엉망이군. …고쳐 줄 테니 볼트나 좀 가져와.",
                    Lines = { "고쳐 둘게.", "관절에 모래가 꼈어. 다음엔 조심해.", "그건 버려. 못 써.", "공장이 멈춘 날에도 난 기계 옆에 있었지." },
                    LikedGifts = { "mat_bolts", "mat_joint", "mat_wire" },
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
                    JoinLine = "다시 맛을 느낄 수 있군요. 오늘의 요리를 내어 드리겠습니다.",
                    Lines = { "오늘의 요리를 내어 드리겠습니다.", "조리대가 깨끗해야 마음이 놓입니다.", "먹는다는 건, 아직 살아 있다는 뜻이지요.", "마지막 손님은 늘 같은 것을 주문하셨습니다." },
                    LikedGifts = { "food_can", "drink_soda", "val_music_box" },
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
                    Hint = "외곽 공장지대의 무너진 조립실 아래 인형이 깔려 있다. 그곳에서 살아 나오고 작업대를 2단계로 갖추면 데려올 수 있다. 손 관절을 갈아 끼워야 한다.",
                    JoinLine = "제대로 된 작업대군. 좋아, 지키는 무기만 만들어 주지.",
                    Lines = { "이건 내 작품이 아니야.", "총은 장식이 아니다.", "화약은 조금만 더. 정확하게.", "내가 만든 총이 누구를 겨눴는지, 아직 기억해." },
                    LikedGifts = { "mat_powder", "mat_bolts", "val_gpu" },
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
                    RequiredLevel = 4, RequiredMap = "port", JoinItems = Items(("mat_battery", 2)),
                    Hint = "녹슨 항구의 정전된 변전소에 거의 방전된 인형이 있다. 그곳에서 살아 나오면 데려올 수 있다. 충전할 축전지가 필요하다.",
                    JoinLine = "부, 불이 들어왔어요…! 여기, 밝아서 좋아요.",
                    Lines = { "그, 그거 과부하 걸려요…", "작은 불이라도 켜 두면 덜 무서워요.", "전선은 제가 볼게요. 조, 조심히요.", "도시의 불이 하나씩 꺼지던 밤을 기억해요." },
                    LikedGifts = { "mat_battery", "mat_fuel", "mat_wire" },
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
                    JoinLine = "공간은 쓸 만하군. 나무는 거짓말을 안 해. 나도 안 하고.",
                    Lines = { "나무는 거짓말을 안 해.", "선반은 하나씩, 천천히.", "싸구려 합판은 들이지 마.", "만들다 만 의자가 하나 있어. 누구 것이었는지 몰라." },
                    LikedGifts = { "val_music_box", "val_dollhead", "mat_bolts" },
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
                    RequiredLevel = 5, RequiredMap = "factory_night", JoinItems = Items(("mat_wire", 3), ("mat_battery", 1)),
                    Hint = "한밤의 공장지대에서 정체 모를 무전이 잡힌다. 그곳에서 살아 나오면 무전의 주인을 찾을 수 있다. 통신기를 고칠 전선과 축전지가 필요하다.",
                    JoinLine = "여기는 메아리, 응답 확인. …드디어 누가 들어 줬네.",
                    Lines = { "여기는 메아리, 들리면 응답 바람.", "훈련은 실전처럼. 농담은 훈련처럼.", "조용한 방은 싫어. 잡음이라도 있어야지.", "끝내 전하지 못한 무전이 하나 있어." },
                    LikedGifts = { "mat_wire", "val_camera", "drink_soda" },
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
                    JoinLine = "어머, 햇빛이 드는 방이네요. 천천히 자라도 괜찮아요.",
                    Lines = { "천천히 자라도 괜찮아요.", "얘들아, 오늘은 손님이 왔단다.", "금속만 있는 방은 조금 추워요.", "어린 주인님과 심은 나무가 있었어요." },
                    LikedGifts = { "crop_fruit", "drink_water", "mat_cloth" },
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
                    JoinLine = "어서 오세요! 오늘부터 이곳이 제 가게예요. 특별가로 모실게요!",
                    Lines = { "어서 오세요! 오늘만 특별가예요!", "텅 빈 진열대는 못 참아요.", "손해 보는 장사는 안 해요. 대신 당신한텐 조금 덜 남겨요.", "백화점 지하 창고에 옛 동료들이 잠들어 있어요." },
                    LikedGifts = { "val_gold_chain", "val_camera", "val_dollhead" },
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
                    RequiredLevel = 4, RequiredMap = "port", JoinItems = Items(("mat_cloth", 5), ("val_dress", 1)),
                    Hint = "녹슨 항구 상가의 폐허 옷가게를 지키는 재단 인형이 있다. 그곳에서 살아 나오고 마음에 들 만한 천과 드레스를 가져가면 따라온다.",
                    JoinLine = "…솜씨 좋은 드레스군요. 좋아요, 그 옷차림부터 고쳐 드리죠.",
                    Lines = { "그 옷, 당장 벗으세요.", "색이 안 어울리는 방은 견딜 수가 없어요.", "…칭찬은 됐어요. 조금만 더 해 주시든가요.", "끝내 완성하지 못한 혼례복이 있어요." },
                    LikedGifts = { "val_dress", "mat_cloth", "val_eye" },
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
                    JoinLine = "격리 해제 확인! 이제 마음껏 섞어 볼 수 있겠네요.",
                    Lines = { "이걸 섞으면 어떻게 될까요?", "먼지는 실험의 적이에요.", "…이게 기쁨이라는 감정인가요? 기록해 둘게요.", "감염 코드가 어디서 왔는지, 연구소는 알고 있었어요." },
                    LikedGifts = { "mat_chem", "crop_herb", "val_gpu" },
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
                    JoinLine = "이 기록에 따르면… 저는 아직 읽을 것이 많이 남았군요. 함께 읽어 주시겠습니까.",
                    Lines = { "이 기록에 따르면…", "시끄러운 곳에서는 글자가 흩어집니다.", "인간은 이야기를 남기는 존재였습니다. 우리도 그렇습니다.", "인간이 마지막으로 남긴 기록이 어딘가에 있습니다." },
                    LikedGifts = { "rel_book", "rel_tape", "rel_diary" },
                    StoryTitle = "인간의 마지막 기록",
                    StoryText = "인간이 마지막으로 남긴 기록 장치를 열어 그 안의 진실을 읽으려 한다. 마지막 기록 장치가 필요하다.",
                    StoryItems = Items(("rel_final", 1)),
                    StoryDoneLine = "…들으셨습니까. 그 명령은 당신에게 넣어 둔 것이었습니다. 함께 장벽 밖으로 가지요.",
                    SupportItem = "food_bar",
                },
            }) CompanionDatabase.Register(c);
        }
    }
}
