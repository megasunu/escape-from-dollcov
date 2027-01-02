using System;

namespace Dollcov.Core.Progress
{
    /// <summary>연기나 불이 나는 곳의 갈래.</summary>
    public enum PlumeKind { Campfire, Drum, House, Stack, Pipe, Manhole, Fireflies }

    /// <summary>셰이더(Dollcov/Plume)가 그리는 조각의 갈래. 번호를 셰이더와 맞춘다.</summary>
    public enum PuffKind { Smoke = 0, Steam = 1, Flame = 2, Coals = 3, Spark = 4, Firefly = 5 }

    /// <summary>한 곳에서 나는 같은 갈래의 조각들: 수, 크기, 오르는 높이, 한 번 도는 시간(초), 빛깔과 짙기, 밑에서의 높이, 벌어진 반지름.</summary>
    public readonly struct PuffSet
    {
        public readonly PuffKind Kind;
        public readonly int Count;
        public readonly float Size, Rise, Life, R, G, B, A, Lift, Spread;
        public PuffSet(PuffKind kind, int count, float size, float rise, float life, float r, float g, float b, float a, float lift, float spread)
        { Kind = kind; Count = count; Size = size; Rise = rise; Life = life; R = r; G = g; B = b; A = a; Lift = lift; Spread = spread; }
    }

    /// <summary>다가가면 달아나는 작은 짐승.</summary>
    public enum Critter { None, Sparrow, Pigeon, Gull, Bunting, Rat, Squirrel, Hare, Frog, Butterfly, Dragonfly, Fish }

    /// <summary>
    /// 지도를 살아 있는 곳처럼 보이게 하는 것들의 셈: 불이 타는 정도, 연기와 천이 바람을 받는 정도, 고장 난 등의 깜박임, 지도마다 나오는 작은 짐승.
    /// 보기만 하는 값이다. 적의 눈과 귀, 길과 충돌은 이것을 읽지 않는다.
    /// </summary>
    public static class LivingRules
    {
        /// <summary>한낮에도 남는 낮은 불꽃과 불씨의 정도.</summary>
        public const float Embers = 0.35f;
        /// <summary>연기 조각 하나의 가장 짙은 정도. 겹쳐도 사람이 비쳐 보여야 한다.</summary>
        public const float MostSmoke = 0.2f;

        /// <summary>켜진 불이 타는 정도(0~1): 낮에는 불씨와 낮은 불꽃만 남고, 해가 지면 등불과 함께 살아난다. 소리(<see cref="SoundSpots.FireLevel"/>)도 이 값을 쓴다.</summary>
        public static float Burn(float darkness, Weather w)
            => Math.Max(Embers, Clamp((darkness - 0.25f) / 0.6f)) * (w == Weather.Rain ? 0.5f : 1f);

        /// <summary>연기와 천이 바람에 밀리는 정도 (맑은 날 0.45, 눈보라 1.3).</summary>
        public static float Gust(Weather w)
            => w == Weather.Blizzard ? 1.3f : w == Weather.Cloudy ? 0.75f : w == Weather.Rain ? 0.6f : w == Weather.Fog ? 0.2f : 0.45f;

        /// <summary>그 날씨에 연기가 보이는 정도. 비에 눌리고 눈보라에 흩어진다.</summary>
        public static float Smoke(Weather w) => w == Weather.Blizzard ? 0.55f : w == Weather.Rain ? 0.7f : w == Weather.Fog ? 0.8f : 1f;

        static readonly PuffSet[][] s_Sets =
        {
            // 모닥불
            new[]
            {
                new PuffSet(PuffKind.Coals, 1, 0.44f, 0f, 1f, 1f, 0.42f, 0.12f, 0.95f, 0.075f, 0f),
                new PuffSet(PuffKind.Flame, 5, 0.17f, 0.62f, 1f, 1f, 0.5f, 0.14f, 0.85f, 0.08f, 0.15f),
                new PuffSet(PuffKind.Spark, 4, 0.022f, 1.7f, 1.9f, 1f, 0.55f, 0.18f, 0.9f, 0.2f, 0.14f),
                new PuffSet(PuffKind.Smoke, 7, 0.3f, 3.2f, 4.6f, 0.72f, 0.72f, 0.73f, 0.17f, 0.42f, 0.08f),
            },
            // 드럼통 불
            new[]
            {
                new PuffSet(PuffKind.Coals, 1, 0.26f, 0f, 1f, 1f, 0.42f, 0.12f, 0.95f, 0.8f, 0f),
                new PuffSet(PuffKind.Flame, 4, 0.16f, 0.6f, 1f, 1f, 0.48f, 0.12f, 0.85f, 0.76f, 0.1f),
                new PuffSet(PuffKind.Spark, 4, 0.022f, 1.6f, 1.7f, 1f, 0.55f, 0.18f, 0.9f, 1f, 0.1f),
                new PuffSet(PuffKind.Smoke, 8, 0.28f, 3.8f, 4.4f, 0.34f, 0.33f, 0.33f, 0.15f, 1.15f, 0.06f),
            },
            // 집 굴뚝
            new[] { new PuffSet(PuffKind.Smoke, 9, 0.34f, 5f, 6.5f, 0.78f, 0.78f, 0.8f, 0.18f, 0.05f, 0.04f) },
            // 공장 굴뚝
            new[] { new PuffSet(PuffKind.Smoke, 12, 0.95f, 9f, 9.5f, 0.5f, 0.49f, 0.48f, 0.19f, 0.1f, 0.15f) },
            // 김 새는 배관
            new[] { new PuffSet(PuffKind.Steam, 7, 0.2f, 1.5f, 1.7f, 0.95f, 0.97f, 1f, 0.18f, 0f, 0.02f) },
            // 맨홀
            new[] { new PuffSet(PuffKind.Steam, 7, 0.36f, 1.9f, 3.2f, 0.9f, 0.92f, 0.95f, 0.13f, 0.03f, 0.2f) },
            // 반딧불
            new[] { new PuffSet(PuffKind.Firefly, 4, 0.05f, 1.5f, 1f, 0.75f, 1f, 0.35f, 0.9f, 0.9f, 2.4f) },
        };

        /// <summary>그곳에서 나는 조각들.</summary>
        public static PuffSet[] Puffs(PlumeKind k) => s_Sets[(int)k];

        /// <summary>자리로 정하는 고른 수 (0 … n-1). 같은 자리는 늘 같다.</summary>
        public static int Pick(float x, float z, int salt, int n)
        {
            unchecked
            {
                // 등처럼 고르게 늘어선 자리에서도 치우치지 않게 축마다 따로 섞는다
                uint h = (uint)((int)Math.Round(x * 4f) * 73856093 ^ salt * 83492791);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                h += (uint)((int)Math.Round(z * 4f) * 19349663);
                h ^= h >> 16; h *= 3266489917u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (int)(h % (uint)n);
            }
        }

        /// <summary>굴뚝에서 연기가 나는 집인지. 사람이 아직 사는 듯한 몇 집뿐이고, 추운 곳일수록 많다.</summary>
        public static bool HearthLit(MapLayout l, float x, float z)
            => Pick(x, z, 41, 100) < (l == MapLayout.Snow ? 60 : l == MapLayout.Woods || l == MapLayout.Marsh ? 50 : l == MapLayout.Hospital ? 15 : l == MapLayout.Downtown ? 20 : 34);

        /// <summary>불을 피운 드럼통인지 (세워 둔 것만 묻는다).</summary>
        public static bool DrumLit(MapLayout l, float x, float z)
            => Pick(x, z, 43, 100) < (l == MapLayout.Factory || l == MapLayout.Port || l == MapLayout.Downtown ? 16 : l == MapLayout.Snow ? 18 : 9);

        /// <summary>벽을 타는 배관에서 김이 새는지.</summary>
        public static bool PipeLeaks(MapLayout l, float x, float z)
            => Pick(x, z, 47, 100) < (l == MapLayout.Factory ? 34 : l == MapLayout.Port || l == MapLayout.Snow ? 20 : l == MapLayout.Hospital || l == MapLayout.Downtown ? 12 : 0);

        /// <summary>벽의 환풍기가 도는지 (나머지는 멈춰 있다).</summary>
        public static bool FanTurns(int seed) => seed % 3 != 0;

        // ── 고장 난 등 ───────────────────────────

        /// <summary>깜박이는 등의 씨앗 (0 이면 멀쩡하다). 열에 하나쯤이다.</summary>
        public static float Faulty(float x, float z)
        {
            int k = Pick(x, z, 53, 100);
            return k < 10 ? 1f + k * 0.61f : 0f;
        }

        /// <summary>고장 난 등이 툭툭 끊기는 동안인지 (나머지 때에는 멀쩡히 켜져 있다).</summary>
        public static bool Failing(float t, float seed) => seed > 0f && Math.Sin(t * 0.61 + seed * 5.1) >= 0.35;

        /// <summary>등의 밝기에 곱하는 값 (0.12 나 1). 셰이더(Dollcov/Glow)의 같은 이름 함수와 셈이 같다: 한동안 멀쩡하다가 몇 번 툭툭 끊긴다.</summary>
        public static float Flicker(float t, float seed)
        {
            if (!Failing(t, seed)) return 1f;
            return Math.Sin(t * 19.0 + seed * 3.0) * Math.Sin(t * 7.3 + seed) > 0.22 ? 0.12f : 1f;
        }

        // ── 작은 짐승 ───────────────────────────

        /// <summary>그 구역에서 만날 땅짐승과 나는 것. roll 은 0~1. 비와 눈보라에는 거의 숨고, 밤에는 쥐와 개구리만 남는다.</summary>
        public static Critter Ground(MapLayout l, bool night, Weather w, float roll)
        {
            if (w == Weather.Blizzard) return Critter.None;
            bool rain = w == Weather.Rain;
            if (night || rain)
            {
                switch (l)
                {
                    case MapLayout.Marsh: return Critter.Frog;
                    case MapLayout.Woods: case MapLayout.Resort: return roll < 0.5f ? Critter.Frog : Critter.None;
                    case MapLayout.Snow: return roll < 0.4f && !rain ? Critter.Hare : Critter.None;
                    case MapLayout.Residential: return roll < 0.5f ? Critter.Rat : Critter.None;
                    default: return Critter.Rat;
                }
            }
            bool still = w != Weather.Fog;   // 나비와 잠자리는 안개 낀 날에 날지 않는다
            switch (l)
            {
                case MapLayout.Woods: return roll < 0.34f ? Critter.Squirrel : roll < 0.52f ? Critter.Hare : roll < 0.78f || !still ? Critter.Sparrow : Critter.Butterfly;
                case MapLayout.Residential: return roll < 0.55f || !still ? Critter.Sparrow : Critter.Butterfly;
                case MapLayout.Resort: return roll < 0.3f ? Critter.Squirrel : roll < 0.55f || !still ? Critter.Sparrow : Critter.Butterfly;
                case MapLayout.Downtown: return roll < 0.78f ? Critter.Pigeon : Critter.Rat;
                case MapLayout.Marsh: return roll < 0.5f || !still ? Critter.Frog : Critter.Dragonfly;
                case MapLayout.Snow: return roll < 0.45f ? Critter.Hare : Critter.Bunting;
                case MapLayout.Port: return roll < 0.72f ? Critter.Gull : Critter.Rat;
                case MapLayout.Hospital: return roll < 0.45f ? Critter.Rat : roll < 0.8f || !still ? Critter.Sparrow : Critter.Butterfly;
                default: return roll < 0.5f ? Critter.Rat : Critter.Sparrow;
            }
        }

        /// <summary>한자리에 모이는 수 (가장 적게, 가장 많게).</summary>
        public static (int least, int most) Group(Critter k)
        {
            switch (k)
            {
                case Critter.Sparrow: case Critter.Bunting: return (3, 5);
                case Critter.Pigeon: return (3, 6);
                case Critter.Gull: return (2, 4);
                case Critter.Butterfly: return (2, 3);
                case Critter.Dragonfly: return (1, 3);
                case Critter.Fish: return (2, 4);
                case Critter.Frog: return (1, 2);
                default: return (1, 1);
            }
        }

        /// <summary>누가 이만큼 다가오면 달아난다 (m).</summary>
        public static float Shy(Critter k)
            => k == Critter.Butterfly || k == Critter.Dragonfly ? 2.4f : k == Critter.Frog || k == Critter.Fish ? 3.2f : k == Critter.Hare ? 8f : k == Critter.Gull ? 6f : 5f;

        /// <summary>달아나는 빠르기 (m/초).</summary>
        public static float Flee(Critter k)
            => k == Critter.Butterfly ? 1.9f : k == Critter.Dragonfly ? 4f : k == Critter.Frog ? 2.4f : k == Critter.Fish ? 3f : k == Critter.Hare ? 7.5f : k == Critter.Rat ? 4.6f : 5.4f;

        public static bool Flies(Critter k) => k == Critter.Sparrow || k == Critter.Pigeon || k == Critter.Gull || k == Critter.Bunting;
        /// <summary>늘 떠 있는 것.</summary>
        public static bool Hovers(Critter k) => k == Critter.Butterfly || k == Critter.Dragonfly;

        static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
