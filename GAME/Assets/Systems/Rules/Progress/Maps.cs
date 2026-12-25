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
        /// <summary>인형 병원과 별채들 (고정 배치)</summary>
        Hospital,
        /// <summary>고급 휴양지: 큰 숙박 건물, 별장, 수영장</summary>
        Resort,
        /// <summary>빌딩 숲과 큰 공원</summary>
        Downtown,
        /// <summary>눈 덮인 고원: 비행장과 군 기지</summary>
        Snow,
        /// <summary>물길과 둑길로 나뉜 늪지: 물에 잠겨 가는 마을</summary>
        Marsh,
    }

    public sealed class MapDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public MapLayout Layout;
        /// <summary>고정 배치 설계도. 있으면 Layout 은 겉모습·소리만 정하고 배치는 늘 이 설계도를 따른다.</summary>
        public MapPlan Plan
        {
            get
            {
                if (m_Plan == null && PlanSource != null) m_Plan = PlanSource();
                return m_Plan;
            }
            set => m_Plan = value;
        }
        MapPlan m_Plan;
        /// <summary>설계도를 만드는 함수. 큰 지도는 만드는 데 시간이 걸리므로 처음 쓸 때 한 번만 만든다.</summary>
        public System.Func<MapPlan> PlanSource;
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

    /// <summary>지도 등록부. 목록은 Data/Maps 에 있다.</summary>
    public static class MapDatabase
    {
        static readonly List<MapDefinition> s_Maps = new List<MapDefinition>();

        /// <summary>합쳐지거나 없어진 지도의 옛 이름표 → 지금 이름표 (예전 저장 파일의 생환 기록을 이어 준다).</summary>
        public static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>
        {
            { "hospital", "factory" }, { "port", "factory" }, { "factory_night", "factory" },
        };

        public static string Resolve(string id) => id != null && Renamed.TryGetValue(id, out var now) ? now : id;

        public static IReadOnlyList<MapDefinition> All => s_Maps;

        /// <summary>없는 이름표면 첫 지도를 돌려준다.</summary>
        public static MapDefinition Get(string id)
        {
            foreach (var m in s_Maps) if (m.Id == id) return m;
            return s_Maps.Count > 0 ? s_Maps[0] : null;
        }

        public static MapDefinition Find(string id)
        {
            foreach (var m in s_Maps) if (m.Id == id) return m;
            return null;
        }

        public static void Register(MapDefinition m) => Registry.Put(s_Maps, m, x => x.Id);
        public static bool Remove(string id) => s_Maps.RemoveAll(m => m.Id == id) > 0;
        public static void Clear() => s_Maps.Clear();
    }
}
