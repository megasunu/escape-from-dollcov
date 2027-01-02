using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 눈높이에서 보는 하늘의 빛깔과 구름, 맑은 날의 안개. 보기만 하는 값이다: 적의 눈은 <see cref="DayClock"/> 과 <see cref="WeatherRules"/> 만 따른다.
    /// 맑음과 흐림의 낮에만 모습을 바꾸고, 비·안개·눈보라와 밤은 바탕 셈 그대로다.
    /// 지도의 분위기는 받은 하늘빛과 안개 빛깔에 배수로 얹으므로 그대로 남는다.
    /// </summary>
    public struct SkyPaint
    {
        /// <summary>천정, 지평선과 천정 사이에 더하는 빛(0 이면 없음), 구름의 밝은 쪽과 그늘진 밑.</summary>
        public Tint High, Band, Cloud, Under;
        /// <summary>해 둘레에 더하는 햇빛의 몫.</summary>
        public float Glow;
        /// <summary>구름: 짙기, 시작하는 잡음의 높이, 가장자리의 또렷함, 밑이 어두워지는 빠르기, 빛 쪽으로 더듬는 거리, 다 드러나는 높이, 무늬의 잘기.</summary>
        public float Ink, From, Edge, Shade, Reach, Rise, Scale;

        /// <summary>낮의 하늘을 얹는 정도 (0~1). 밤과 해와 달이 바뀌는 순간에는 0.</summary>
        public static float DayPart(Weather w, float dark) => w == Weather.Clear || w == Weather.Cloudy ? 1f - Smooth(0f, 0.5f, dark) : 0f;

        /// <param name="low">지평선(안개) 빛깔.</param>
        /// <param name="sky">하늘에서 오는 주변광.</param>
        /// <param name="glow">노을의 짙기 (날씨가 가린 뒤).</param>
        public static SkyPaint Of(Weather w, float dark, float glow, Tint low, Tint sky, Tint sun)
        {
            var white = new Tint(1f, 1f, 1f);
            bool clear = w == Weather.Clear;
            float show = HorizonRules.Show(w);
            // 바탕: 비와 밤. 구름은 낮에는 희고, 해 질 녘에는 노을을 받고, 밤에는 하늘보다 조금 밝다
            var cloud = Tint.Mix(Tint.Mix(low, white, clear ? 0.55f : 0.15f), sun, glow * 0.45f);
            cloud = Tint.Mix(cloud, low * 1.5f, dark);
            var p = new SkyPaint
            {
                High = Tint.Mix(low, sky * HorizonRules.ZenithGain(dark), 0.35f + 0.65f * show), Cloud = cloud, Under = cloud, Glow = 0.1f + 0.2f * glow,
                Ink = HorizonRules.CloudInk(w), From = HorizonRules.CloudFrom(w), Edge = 2.8f, Shade = 0f, Reach = 0f, Rise = 0.22f, Scale = 1f,
            };
            float day = DayPart(w, dark);
            if (day <= 0f) return p;
            SkyPaint q;
            if (clear)
            {
                // 짙푸른 천정, 윤곽이 선 흰 뭉게구름. 노을에는 구름의 해 쪽 가장자리만 달아오르고 밑은 식은 빛이다
                var high = Times(sky, 0.48f, 0.74f + 0.08f * glow, 1.08f - 0.16f * glow);
                q = new SkyPaint
                {
                    High = high, Band = new Tint(0.24f * glow, 0.09f * glow, -0.05f * glow), Glow = 0.2f + 0.04f * glow,
                    Cloud = Tint.Mix(Tint.Mix(low, white, 0.9f), sun, glow * 0.45f),
                    Under = Tint.Mix(Tint.Mix(high, low, 0.65f), white, 0.22f * (1f - glow)),
                    Ink = 0.94f, From = 0.55f, Edge = 9f, Shade = 3.2f, Reach = 0.05f, Rise = 0.1f, Scale = 1.5f,
                };
            }
            else
            {
                // 낮은 구름이 켜켜이 덮은 잿빛: 푸른 틈이 없고 겹의 밑이 어둡다
                float g = low.R * 0.3f + low.G * 0.59f + low.B * 0.11f;
                var grey = Tint.Mix(low, new Tint(g, g, g), 0.5f);
                q = new SkyPaint
                {
                    High = grey * 0.86f, Glow = 0.06f + 0.16f * glow,
                    Cloud = Tint.Mix(Tint.Mix(low, white, 0.22f), sun, glow * 0.35f), Under = grey * 0.74f,
                    Ink = 0.9f, From = 0.16f, Edge = 3.5f, Shade = 1.5f, Reach = 0.045f, Rise = 0.16f, Scale = 1.15f,
                };
            }
            return Mix(p, q, day);
        }

        // ── 맑은 날의 안개 ─────────────────────

        /// <summary>눈높이로 보는 정도 (0~1). 위에서 내려다보는 기울기에서는 0 이라 그 화면의 빛깔은 바뀌지 않는다.</summary>
        public static float Eye(float pitch) => 1f - Smooth(28f, 42f, pitch);

        /// <summary>안개를 물리는 정도 (0~1).</summary>
        public static float Thin(Weather w, float dark, float eye) => w == Weather.Clear ? DayPart(w, dark) * eye : 0f;

        /// <summary>맑은 낮의 안개는 더 밝고 푸르다. 지평선도 이 빛깔이다. 노을 때는 노을빛을 그대로 둔다.</summary>
        public static Tint Fog(Tint fog, float thin, float glow) => Tint.Mix(fog, Times(fog, 1.06f, 1.1f, 1.14f), thin * (1f - glow));

        /// <summary>멀리 그리는 끝은 안개의 끝보다 이만큼 멀다. 물러난 안개도 그 안에서 다 덮어, 그리는 물체가 늘거나 잘린 끝이 드러나지 않는다.</summary>
        public const float FarMargin = 40f;

        /// <summary>안개의 시작과 끝을 물린다.</summary>
        public static void Push(ref float start, ref float end, float thin)
        {
            start += (end - start) * 0.4f * thin;
            end += Math.Min(end * 0.3f, FarMargin - 2f) * thin;
        }

        static SkyPaint Mix(SkyPaint a, SkyPaint b, float t)
        {
            float L(float x, float y) => x + (y - x) * t;
            return new SkyPaint
            {
                High = Tint.Mix(a.High, b.High, t), Band = Tint.Mix(a.Band, b.Band, t), Cloud = Tint.Mix(a.Cloud, b.Cloud, t), Under = Tint.Mix(a.Under, b.Under, t),
                Glow = L(a.Glow, b.Glow), Ink = L(a.Ink, b.Ink), From = L(a.From, b.From), Edge = L(a.Edge, b.Edge), Shade = L(a.Shade, b.Shade),
                Reach = L(a.Reach, b.Reach), Rise = L(a.Rise, b.Rise), Scale = L(a.Scale, b.Scale),
            };
        }

        static Tint Times(Tint c, float r, float g, float b) => new Tint(Math.Min(1f, c.R * r), Math.Min(1f, c.G * g), Math.Min(1f, c.B * b));

        static float Smooth(float a, float b, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }
    }
}
