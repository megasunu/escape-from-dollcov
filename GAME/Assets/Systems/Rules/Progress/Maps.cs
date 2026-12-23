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
    }

    public sealed class MapDefinition
    {
        public string Id;
        public string Name;
        public string Description;
        public MapLayout Layout;
        /// <summary>고정 배치 설계도. 있으면 Layout 은 겉모습·소리만 정하고 배치는 늘 이 설계도를 따른다.</summary>
        public MapPlan Plan;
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

    /// <summary>지도 등록부. 목록은 Data/Maps 에 있다.</summary>
    public static class MapDatabase
    {
        static readonly List<MapDefinition> s_Maps = new List<MapDefinition>();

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
