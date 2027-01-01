using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 시각과 날씨에 따른 화면의 분위기: 해의 높이, 새벽의 푸른빛과 노을, 구름 그림자, 안개의 흐름, 날리는 잎.
    /// 보기만 하는 값이다. 적의 눈과 귀는 <see cref="DayClock"/> 과 <see cref="WeatherRules"/> 만 따른다.
    /// </summary>
    public static class SkyRules
    {
        /// <summary>바람이 부는 쪽 (길이 1). 구름 그림자·안개·눈보라·잎이 함께 따른다.</summary>
        public const float WindX = 0.894f, WindZ = -0.447f;
        /// <summary>뜨고 지는 해의 가장 낮은 높이(도).</summary>
        public const float LowSun = 13f;

        /// <summary>해의 높이(도). high: 하늘 한가운데에 가까운 정도(0~1), noon: 그 지도의 한낮 높이. 낮을수록 그림자가 길다.</summary>
        public static float SunHeight(float high, float noon) => LowSun + (noon - LowSun) * (float)Math.Pow(Clamp(high), 1.25);

        /// <summary>
        /// 해가 낮아지면 땅은 빛을 비스듬히 받아 어두워진다. 그 몫의 일부를 해의 세기로 되돌린다
        /// (모두 되돌리면 해를 마주 보는 벽이 하얗게 뜨므로 나머지는 하늘빛이 채운다).
        /// </summary>
        public static float LowSunGain(float height) => Math.Min(1.45f, (float)Math.Pow(Math.Sin(30f * Rad) / Math.Sin(Math.Min(30f, height) * Rad), 0.7));

        /// <summary>해 뜨기 앞과 해 진 뒤의 푸른 어스름 (0~1).</summary>
        public static float BlueHour(float hour)
        {
            hour = DayClock.Wrap(hour);
            return hour < 12f ? Smooth(3.9f, 5.1f, hour) * (1f - Smooth(5.7f, 7.2f, hour))
                : 0.6f * Smooth(19.2f, 20f, hour) * (1f - Smooth(20.3f, 21.4f, hour));
        }

        /// <summary>그 날씨에 노을이 비치는 정도 (구름과 안개가 가린다).</summary>
        public static float GlowThrough(Weather w)
            => w == Weather.Clear ? 1f : w == Weather.Cloudy ? 0.6f : w == Weather.Fog ? 0.5f : 0.35f;

        /// <summary>땅을 지나가는 구름 그림자의 짙기. 흐린 낮에만 있고, 밤에는 없다 (달밤을 더 어둡게 하지 않는다).</summary>
        public static float CloudShade(Weather w, float darkness) => w == Weather.Cloudy ? 0.62f * (1f - Smooth(0.15f, 0.5f, darkness)) : 0f;

        /// <summary>바닥을 훑고 가는 안개(또는 눈보라에 날리는 눈)의 짙기.</summary>
        public static float Mist(Weather w) => w == Weather.Fog ? 0.5f : w == Weather.Blizzard ? 0.45f : 0f;

        /// <summary>안개가 천천히 짙어졌다 옅어지는 배수 (안개 거리에 곱한다). 옅어지는 쪽이 더 커서 평소보다 답답해지지 않는다.</summary>
        public static float Breath(Weather w, float seconds)
            => w != Weather.Fog ? 1f : 1.07f + 0.09f * (float)(Math.Sin(seconds * 0.11) * 0.65 + Math.Sin(seconds * 0.047 + 1.3) * 0.35);

        /// <summary>바람의 세기 (맑은 날을 1로).</summary>
        public static float Wind(Weather w) => w == Weather.Cloudy ? 1.7f : w == Weather.Fog ? 0.45f : w == Weather.Blizzard ? 5f : 1f;

        /// <summary>바람에 날리는 잎의 많기 (0~1). 젖은 날과 눈밭에는 날리지 않는다.</summary>
        public static float Leaves(MapLayout l, Weather w)
        {
            if (l == MapLayout.Snow || w == Weather.Rain || w == Weather.Blizzard) return 0f;
            float k = l == MapLayout.Woods ? 0.8f : l == MapLayout.Resort ? 0.7f : l == MapLayout.Residential || l == MapLayout.Hospital ? 0.55f
                : l == MapLayout.Marsh ? 0.45f : l == MapLayout.Downtown ? 0.35f : 0.25f;
            return Math.Min(1f, k * (w == Weather.Cloudy ? 1.25f : w == Weather.Fog ? 0.5f : 1f));
        }

        const double Rad = Math.PI / 180.0;
        static float Clamp(float x) => Math.Max(0f, Math.Min(1f, x));

        static float Smooth(float a, float b, float x)
        {
            float t = Clamp((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
