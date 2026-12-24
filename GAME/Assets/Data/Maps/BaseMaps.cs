using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>기본 지도 목록. 지도의 모양은 배치 방식(Layout)에 따라 코드가 만들고, 설계도(Plan)가 있으면 그대로 짓는다.</summary>
    public static class BaseMaps
    {
        static void R(MapDefinition m) => MapDatabase.Register(m);

        public static void Register()
        {
            R(new MapDefinition
            {
                Id = "factory", Name = "외곽 공장지대", Layout = MapLayout.Factory, Plan = FactoryPlan.Create(), Danger = 2,
                Description = "버려진 인형 공장과 창고, 가마실, 화물 철로. 건물과 길이 늘 그대로다. 공장 작업실에 정예 인형이 지키는 금고가 있다.",
                Enemies = 12, Elites = 1, Rushers = 2, Snipers = 1, DurationMinutes = 20, BossChance = 0.25f,
            });
            R(new MapDefinition
            {
                Id = "hospital", Name = "폐쇄 인형 병원", Layout = MapLayout.Hospital, Plan = HospitalPlan.Create(), Danger = 2, RequiredLevel = 2,
                Description = "고장 난 인형을 고치던 병원. 건물과 길이 늘 그대로라 익힐수록 유리하다. 본관 수술실에 정예 인형이 지키는 금고가 있다.",
                Enemies = 14, Elites = 1, Rushers = 3, Snipers = 1, DurationMinutes = 22, LootRichness = 1.15f, BossChance = 0.35f,
            });
            R(new MapDefinition
            {
                Id = "residential", Name = "폐쇄 주거 구역", Layout = MapLayout.Residential, Plan = ResidentialPlan.Create(), Danger = 3, RequiredLevel = 3,
                Description = "집이 빽빽한 동네. 건물과 길이 늘 그대로다. 가까운 거리 교전이 잦고 상자가 많다. 담장 두른 저택에 정예 인형이 지키는 금고가 있다.",
                Enemies = 16, Elites = 1, Rushers = 5, Snipers = 1, DurationMinutes = 22, LootRichness = 1.25f, BossChance = 0.45f,
            });
            R(new MapDefinition
            {
                Id = "port", Name = "녹슨 항구", Layout = MapLayout.Port, Plan = PortPlan.Create(), Danger = 3, RequiredLevel = 4,
                Description = "화물선이 멈춰 선 부두. 컨테이너가 미로처럼 쌓였지만 길은 늘 그대로다. 관제실에 정예 인형이 지키는 금고가 있다. 모퉁이마다 조심할 것.",
                Enemies = 15, Elites = 1, Rushers = 3, Snipers = 3, DurationMinutes = 24, LootRichness = 1.35f, BossChance = 0.5f,
            });
            R(new MapDefinition
            {
                Id = "woods", Name = "안개 숲 연구소", Layout = MapLayout.Woods, Plan = WoodsPlan.Create(), Danger = 3, RequiredLevel = 4,
                Description = "나무가 빽빽한 숲. 안개가 짙지만 길과 오두막은 늘 그대로다. 가운데 버려진 연구소에 정예 인형이 지키는 금고가 있다. 저격수를 조심할 것.",
                Enemies = 13, Elites = 1, Rushers = 2, Snipers = 4, DurationMinutes = 24, LootRichness = 1.3f, BossChance = 0.45f,
            });
            R(new MapDefinition
            {
                Id = "factory_night", Name = "한밤의 공장지대", Layout = MapLayout.Factory, Plan = FactoryPlan.Create(), Night = true, Danger = 4, RequiredLevel = 5,
                Description = "외곽 공장지대의 밤. 길은 낮과 똑같다. 시야가 좁지만 적도 나를 잘 보지 못한다. 귀한 물건이 더 많이 나온다.",
                Enemies = 14, Elites = 2, Rushers = 4, Snipers = 2, DurationMinutes = 25, LootRichness = 1.6f, BossChance = 0.7f,
            });
        }
    }
}
