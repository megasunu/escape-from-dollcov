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
            }) CompanionDatabase.Register(c);
        }
    }
}
