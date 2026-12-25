namespace Dollcov.Core.Progress
{
    /// <summary>출격 지역의 날씨. 판마다 하나로 정해져 끝날 때까지 이어진다.</summary>
    public enum Weather { Clear, Cloudy, Fog, Rain, Blizzard }

    /// <summary>
    /// 날씨 고르기와 날씨가 감각에 주는 영향. 모두에게 똑같이 먹힌다: 안개와 눈보라는 멀리 못 보게 하고,
    /// 비와 눈보라는 소리를 덮는다. 길과 엄폐물은 날씨에 따라 달라지지 않는다.
    /// </summary>
    public static class WeatherRules
    {
        /// <summary>판의 씨앗으로 날씨를 고른다 (같은 씨앗이면 늘 같다). 눈 덮인 지도에는 눈과 눈보라뿐이다.</summary>
        public static Weather Pick(int seed, MapLayout layout)
        {
            uint h = unchecked((uint)seed * 2654435761u);
            h ^= h >> 15;
            h = unchecked(h * 2246822519u);
            h ^= h >> 13;
            int roll = (int)(h % 100u);
            if (layout == MapLayout.Snow) return roll < 68 ? Weather.Clear : Weather.Blizzard;
            if (roll < 48) return Weather.Clear;
            if (roll < 66) return Weather.Cloudy;
            return roll < 78 ? Weather.Fog : Weather.Rain;
        }

        public static string Name(Weather w, bool snowy)
        {
            switch (w)
            {
                case Weather.Cloudy: return "흐림";
                case Weather.Fog: return "안개";
                case Weather.Rain: return "비";
                case Weather.Blizzard: return "눈보라";
                default: return snowy ? "눈" : "맑음";
            }
        }

        /// <summary>눈으로 알아보는 거리에 곱하는 값.</summary>
        public static float Sight(Weather w) => w == Weather.Fog ? 0.72f : w == Weather.Blizzard ? 0.75f : w == Weather.Rain ? 0.88f : 1f;

        /// <summary>소리가 들리는 거리에 곱하는 값.</summary>
        public static float Hearing(Weather w) => w == Weather.Rain ? 0.75f : w == Weather.Blizzard ? 0.7f : 1f;
    }
}
