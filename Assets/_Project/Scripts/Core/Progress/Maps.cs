using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    public enum MapLayout
    {
        /// <summary>가운데 큰 공장과 주변 건물</summary>
        Factory,
        /// <summary>작은 집이 빽빽한 주거 구역</summary>
        Residential,
        /// <summary>화물 컨테이너가 미로처럼 쌓인 항구 부두</summary>
        Port,
        /// <summary>빽빽한 숲 속 오두막들과 가운데 연구소</summary>
        Woods,
    }

    public sealed class MapDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public MapLayout Layout;
        public bool Night;
        public float DurationMinutes = 20f;
        public int Enemies = 13;
        public int Elites = 1;
        public int Rushers = 2;
        public int Snipers = 1;
        public float LootRichness = 1f;
        public int RequiredLevel = 1;
        /// <summary>1~5</summary>
        public int Danger = 2;
        /// <summary>우두머리(인형사)가 호위와 함께 나타날 확률 0~1.</summary>
        public float BossChance = 0.3f;
    }

    public static class MapDatabase
    {
        static List<MapDefinition> s_Maps;

        public static IReadOnlyList<MapDefinition> All
        {
            get
            {
                if (s_Maps == null) Build();
                return s_Maps;
            }
        }

        public static MapDefinition Get(string id)
        {
            foreach (var m in All) if (m.Id == id) return m;
            return All[0];
        }

        static void Build()
        {
            s_Maps = new List<MapDefinition>
            {
                new MapDefinition
                {
                    Id = "factory", Name = "외곽 공장지대", Layout = MapLayout.Factory, Danger = 2,
                    Description = "버려진 인형 공장과 창고들. 공장 작업실에 정예 인형이 지키는 금고가 있다.",
                    Enemies = 12, Elites = 1, Rushers = 2, Snipers = 1, DurationMinutes = 20, BossChance = 0.25f,
                },
                new MapDefinition
                {
                    Id = "residential", Name = "폐쇄 주거 구역", Layout = MapLayout.Residential, Danger = 3, RequiredLevel = 3,
                    Description = "좁은 골목과 집이 빽빽하다. 가까운 거리 교전이 잦고 상자가 많다.",
                    Enemies = 16, Elites = 1, Rushers = 5, Snipers = 1, DurationMinutes = 22, LootRichness = 1.25f, BossChance = 0.45f,
                },
                new MapDefinition
                {
                    Id = "port", Name = "녹슨 항구", Layout = MapLayout.Port, Danger = 3, RequiredLevel = 4,
                    Description = "컨테이너가 미로처럼 쌓인 부두. 창고 세 곳과 관제실이 있다. 모퉁이마다 조심할 것.",
                    Enemies = 15, Elites = 1, Rushers = 3, Snipers = 3, DurationMinutes = 24, LootRichness = 1.35f, BossChance = 0.5f,
                },
                new MapDefinition
                {
                    Id = "woods", Name = "안개 숲 연구소", Layout = MapLayout.Woods, Danger = 3, RequiredLevel = 4,
                    Description = "나무가 빽빽한 숲. 사냥꾼 오두막이 흩어져 있고, 가운데 버려진 인형 연구소가 있다. 저격수를 조심할 것.",
                    Enemies = 13, Elites = 1, Rushers = 2, Snipers = 4, DurationMinutes = 24, LootRichness = 1.3f, BossChance = 0.45f,
                },
                new MapDefinition
                {
                    Id = "factory_night", Name = "한밤의 공장지대", Layout = MapLayout.Factory, Night = true, Danger = 4, RequiredLevel = 5,
                    Description = "어둠 속 공장. 시야가 좁지만 적도 나를 잘 보지 못한다. 귀한 물건이 더 많이 나온다.",
                    Enemies = 14, Elites = 2, Rushers = 4, Snipers = 2, DurationMinutes = 25, LootRichness = 1.6f, BossChance = 0.7f,
                },
            };
        }
    }
}
