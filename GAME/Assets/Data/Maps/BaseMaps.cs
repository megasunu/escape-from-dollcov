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
                Id = "factory", Name = "공업 항만 지구", Layout = MapLayout.Factory, PlanSource = IndustrialPlan.Create, Danger = 2,
                Description = "공장지대와 인형 병원, 녹슨 항구가 이어진 넓은 공업 도시. 조차장과 창고 줄, 노동자 주택가가 그 사이를 채운다. 공장·병원·관제동의 금고를 정예 인형이 지킨다.",
                Enemies = 60, Elites = 9, Rushers = 12, Snipers = 7, DurationMinutes = 40, LootRichness = 1f, BossChance = 0.4f,
            });
            R(new MapDefinition
            {
                Id = "residential", Name = "폐쇄 주거 구역", Layout = MapLayout.Residential, PlanSource = SuburbPlan.Create, Danger = 3, RequiredLevel = 3,
                Description = "담장 두른 저택이 있는 옛 동네를 주택가와 아파트 단지, 상점가, 학교, 시장이 둘러쌌다. 가까운 거리 교전이 잦고 상자가 많다.",
                Enemies = 64, Elites = 5, Rushers = 18, Snipers = 5, DurationMinutes = 40, LootRichness = 1.25f, BossChance = 0.45f,
            });
            R(new MapDefinition
            {
                Id = "woods", Name = "안개 숲 연구소", Layout = MapLayout.Woods, PlanSource = ForestPlan.Create, Danger = 3, RequiredLevel = 4,
                Description = "안개 짙은 넓은 숲. 가운데 버려진 연구소를 제재소, 폐마을, 큰 호수, 채석장, 통신 기지가 멀찍이 둘러싼다. 저격수를 조심할 것.",
                Enemies = 50, Elites = 5, Rushers = 8, Snipers = 14, DurationMinutes = 40, LootRichness = 1.3f, BossChance = 0.45f,
            });
            R(new MapDefinition
            {
                Id = "resort", Name = "산속 리조트", Layout = MapLayout.Resort, PlanSource = ResortPlan.Create, Danger = 3, RequiredLevel = 5,
                Description = "버려진 고급 리조트. 본관과 객실동이 수영장을 감싸고 별장과 온천이 늘어섰다. 뒤편 깊은 숲을 지나면 담장 두른 연구소가 숨어 있다.",
                Enemies = 60, Elites = 6, Rushers = 12, Snipers = 9, DurationMinutes = 40, LootRichness = 1.45f, BossChance = 0.55f,
            });
            R(new MapDefinition
            {
                Id = "downtown", Name = "도심지", Layout = MapLayout.Downtown, PlanSource = DowntownPlan.Create, Danger = 4, RequiredLevel = 6,
                Description = "호수와 저수지, 대잔디밭이 있는 큰 공원을 호텔과 미술관, 은행, 아파트가 둘러싼 도심. 트인 공원과 좁은 건물 속 싸움이 번갈아 벌어진다. 귀한 물건이 많다.",
                Enemies = 75, Elites = 10, Rushers = 18, Snipers = 11, DurationMinutes = 45, LootRichness = 1.6f, BossChance = 0.7f,
            });
            R(new MapDefinition
            {
                Id = "airfield", Name = "눈 덮인 고원 비행장", Layout = MapLayout.Snow, PlanSource = AirfieldPlan.Create, Danger = 5, RequiredLevel = 7,
                Description = "눈보라 치는 고원의 버려진 비행장. 활주로 북쪽에 군 기지와 빙하 연구소, 남쪽에 공항 마을과 얼어붙은 호수가 있다. 트인 활주로를 건널 때 저격수를 조심할 것.",
                Enemies = 72, Elites = 10, Rushers = 12, Snipers = 16, DurationMinutes = 45, LootRichness = 1.75f, BossChance = 0.75f,
            });
            R(new MapDefinition
            {
                Id = "marsh", Name = "가라앉은 습지", Layout = MapLayout.Marsh, PlanSource = MarshPlan.Create, Danger = 5, RequiredLevel = 8,
                Description = "물길이 땅을 조각낸 늪. 잠겨 가는 마을을 농장 저택과 요양원, 벌목장, 새우 가공 공장이 둘러싼다. 섬을 오가려면 다리를 건너야 하니 매복을 조심할 것.",
                Enemies = 70, Elites = 10, Rushers = 20, Snipers = 11, DurationMinutes = 45, LootRichness = 1.8f, BossChance = 0.8f,
            });
        }
    }
}
