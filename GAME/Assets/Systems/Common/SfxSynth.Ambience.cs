using System;

namespace Dollcov.Game
{
    /// <summary>
    /// 환경음: 길게 반복하는 바탕(바람·숲·기계·파도·풀벌레)과 가끔 끼어드는 짧은 소리(새·까마귀·갈매기·부엉이·쇳소리…).
    /// 지도에 들어갈 때 필요한 것만 만든다.
    /// </summary>
    public static partial class SfxSynth
    {
        /// <summary>반복 바탕 소리 이름.</summary>
        public static readonly string[] BedNames = { "wind", "forest", "machine", "waves", "crickets", "breeze", "rain" };

        /// <summary>끼어드는 소리 이름과 갈래 수.</summary>
        public static readonly string[] EventNames = { "bird", "crow", "gull", "owl", "clank", "hammer", "woodpecker", "twig", "dog", "bell", "leaves", "foghorn", "thunder", "frog" };
        public static readonly int[] EventVariants = { 3, 2, 2, 1, 2, 1, 1, 2, 1, 1, 1, 1, 2, 3 };

        /// <summary>반복 바탕 소리 (끝과 처음이 이어진다). 길이가 서로 달라 겹쳐 틀면 같은 무늬가 늦게 돌아온다.</summary>
        public static Wave Bed(string name)
        {
            switch (name)
            {
                case "forest": return Wind(name, 13.1f, 4, 0.7f, true);
                case "breeze": return Wind(name, 9.7f, 5, 0.35f, false);
                case "machine": return Machine();
                case "waves": return Waves();
                case "crickets": return Crickets();
                case "rain": return Rain();
                default: return Wind("wind", 11.3f, 3, 1f, false);
            }
        }

        /// <summary>바람: 흔들리는 저역 잡음에 돌풍 세기를 곱한다. leaves 면 나뭇잎 사각거림을 얹는다.</summary>
        static Wave Wind(string name, float sec, int seed, float gusty, bool leaves)
        {
            var r = new Rng(500 + seed);
            var b = new Buf(sec + 1.2f, SlowRate);
            var gust = new Drift(r, sec + 2f, 1.3f, 0.25f, 1f);
            var flutter = new Drift(r, sec + 2f, 0.11f, 0f, 1f);
            var lp = new Biq();
            var bp = new Biq();
            var hp = new Biq();
            float inv = 1f / b.Rate;
            for (int i = 0; i < b.N; i++)
            {
                float t = i * inv;
                float g = 1f - gusty + gusty * gust.At(t);
                if ((i & 31) == 0)
                {
                    lp.Set(0, 110f + 520f * g * g, 0.9f, b.Rate);
                    bp.Set(2, 520f + 420f * g, 7f, b.Rate);
                    hp.Set(1, 2600f, 0.7f, b.Rate);
                }
                float n = r.N();
                float s = lp.Run(n) * lp.Gain * (0.35f + 0.65f * g * g);
                s += bp.Run(r.N()) * bp.Gain * 0.05f * g * g * g;
                if (leaves)
                {
                    float f = flutter.At(t);
                    s += hp.Run(r.N()) * hp.Gain * 0.11f * g * g * (0.3f + 0.7f * f * f);
                }
                b.D[i] = s;
            }
            if (leaves) Ticks(b, r, 0f, sec, (int)(sec * 30), 0.04f, 3000f, 7000f, 0.002f);
            return FinishLoop(b, "amb." + name, sec, leaves ? 0.15f : 0.13f);
        }

        /// <summary>먼 공장 기계: 낮은 웅웅거림(맥놀이) + 공기 흐르는 소리 + 가끔 쿵·철컥.</summary>
        static Wave Machine()
        {
            const float sec = 9.6f;
            var r = new Rng(510);
            var b = new Buf(sec + 1.2f, SlowRate);
            float inv = 1f / b.Rate;
            var air = new Biq();
            air.Set(0, 260f, 0.7f, b.Rate);
            var wob = new Drift(r, sec + 2f, 0.8f, 0.85f, 1f);
            for (int i = 0; i < b.N; i++)
            {
                float t = i * inv;
                float w = wob.At(t);
                float hum = MathF.Sin(Tau * 49.6f * t) * 0.5f + MathF.Sin(Tau * 50.35f * t) * 0.35f
                    + MathF.Sin(Tau * 99.2f * t) * 0.28f + MathF.Sin(Tau * 148.8f * t) * 0.14f
                    + MathF.Sin(Tau * 1190f * t + 0.6f * MathF.Sin(Tau * 0.3f * t)) * 0.012f;
                b.D[i] = hum * 0.55f * w + air.Run(r.N()) * air.Gain * 0.3f;
            }
            // 멀리서 되풀이되는 쿵과 철컥 (간격을 흔들어 박자가 딱 맞지 않게)
            for (float t = 0.4f; t < sec; t += r.R(1.2f, 1.7f))
                Tone(b, t, 0.3f, r.R(0.25f, 0.4f), 75f, 52f, 0.05f, 0.004f, 0.07f, 0f, 0f, 0.4f);
            for (float t = 1.1f; t < sec; t += r.R(2.4f, 3.6f))
                Ring(b, t, r.R(0.08f, 0.14f), r.R(300f, 420f), 0.12f);
            LowPass(b, 1500f);
            return FinishLoop(b, "amb.machine", sec, 0.12f);
        }

        /// <summary>부두 파도: 불규칙하게 밀려왔다 부서지는 물결 + 거품 쏴아.</summary>
        static Wave Waves()
        {
            const float sec = 14.3f;
            var r = new Rng(520);
            var b = new Buf(sec + 1.2f, SlowRate);
            var env = new float[b.N];
            var crest = new float[b.N];
            for (float t = -2f; t < sec + 1.2f; t += r.R(3.3f, 6.2f))
            {
                float rise = r.R(1.1f, 2f), fall = r.R(1.8f, 3f), a = r.R(0.6f, 1f);
                for (int i = Math.Max(0, b.I(t)); i < b.N; i++)
                {
                    float x = i / (float)b.Rate - t;
                    if (x > rise + fall * 4f) break;
                    float e = x < rise ? MathF.Pow(x / rise, 2f) : MathF.Exp(-(x - rise) / fall);
                    env[i] = Math.Max(env[i], e * a);
                    if (x > rise * 0.5f)
                    {
                        // 물결이 부서지며 거품 소리가 천천히 커졌다 잦아든다
                        float u = Math.Min(1f, (x - rise * 0.5f) / 1.2f);
                        crest[i] = Math.Max(crest[i], u * u * (3f - 2f * u) * MathF.Exp(-Math.Max(0f, x - rise) / (fall * 0.6f)) * a);
                    }
                }
            }
            var lp = new Biq();
            var hp = new Biq();
            var low = new Biq();
            low.Set(0, 140f, 0.7f, b.Rate);
            hp.Set(1, 2200f, 0.7f, b.Rate);
            for (int i = 0; i < b.N; i++)
            {
                float e = env[i];
                if ((i & 31) == 0) lp.Set(0, 260f + 900f * e, 0.8f, b.Rate);
                b.D[i] = lp.Run(r.N()) * lp.Gain * (0.12f + 0.8f * e) + hp.Run(r.N()) * hp.Gain * 0.12f * crest[i]
                    + low.Run(r.N()) * low.Gain * 0.25f;
            }
            return FinishLoop(b, "amb.waves", sec, 0.16f);
        }

        /// <summary>비: 고르게 쏴 하는 소리에 가까이 떨어지는 굵은 방울 소리를 얹는다.</summary>
        static Wave Rain()
        {
            const float sec = 10.7f;
            var r = new Rng(560);
            var b = new Buf(sec + 1.2f, SlowRate);
            var swell = new Drift(r, sec + 2f, 1.7f, 0.65f, 1f);
            Biq mid = new Biq(), high = new Biq(), low = new Biq();
            mid.Set(2, 1500f, 0.6f, b.Rate);
            high.Set(1, 3800f, 0.7f, b.Rate);
            low.Set(0, 320f, 0.7f, b.Rate);
            for (int i = 0; i < b.N; i++)
            {
                float g = swell.At(i / (float)b.Rate);
                b.D[i] = (mid.Run(r.N()) * mid.Gain * 0.35f + high.Run(r.N()) * high.Gain * 0.22f + low.Run(r.N()) * low.Gain * 0.2f) * g;
            }
            Ticks(b, r, 0f, sec, (int)(sec * 120), 0.12f, 1400f, 5200f, 0.004f);
            return FinishLoop(b, "amb.rain", sec, 0.15f);
        }

        /// <summary>밤 풀벌레: 여러 마리가 제각각의 높이·빠르기로 '찌르르' 운다. 아래에 옅은 바람.</summary>
        static Wave Crickets()
        {
            const float sec = 11.7f;
            var r = new Rng(530);
            var b = new Buf(sec + 1.2f, SlowRate);
            var lp = new Biq();
            lp.Set(0, 180f, 0.7f, b.Rate);
            for (int i = 0; i < b.N; i++) b.D[i] = lp.Run(r.N()) * lp.Gain * 0.1f;
            for (int c = 0; c < 6; c++)
            {
                float f = r.R(3600f, 4900f), pulse = r.R(24f, 36f), amp = r.R(0.15f, 0.5f);
                int pulses = r.I(2, 5);
                float t = r.R(0f, 1f);
                while (t < sec + 1f)
                {
                    float burst = r.F() < 0.15f ? r.R(1.2f, 3f) : 0f; // 가끔 쉰다
                    for (int p = 0; p < pulses; p++)
                        Tone(b, t + p / pulse, 0.6f / pulse, amp * r.R(0.8f, 1f), f, f, 0f, 0.25f / pulse, 0.12f / pulse);
                    t += r.R(0.45f, 0.75f) + burst;
                }
            }
            return FinishLoop(b, "amb.crickets", sec, 0.09f);
        }

        // ── 끼어드는 소리 ─────────────────────

        /// <summary>끼어드는 짧은 소리 하나 ("bird", 1 처럼 이름과 갈래).</summary>
        public static Wave Event(string name, int variant)
        {
            var r = new Rng(600 + name.Length * 31 + name[0] * 7 + variant * 101);
            Buf b;
            float peak = 0.7f;
            switch (name)
            {
                case "frog":
                {
                    // 개구리: 짧게 떨리는 울음을 몇 번 되풀이한다 (갈래마다 높이가 다르다)
                    b = new Buf(1.9f, SlowRate);
                    float f0 = variant == 0 ? 520f : variant == 1 ? 310f : 170f, len = variant == 2 ? 0.34f : 0.13f;
                    int calls = variant == 2 ? 2 : r.I(3, 6);
                    float at = 0.02f;
                    for (int i = 0; i < calls; i++)
                    {
                        for (float u = 0f; u < len; u += 0.022f) Tone(b, at + u, 0.03f, 0.7f * (0.5f + u / len * 0.5f), f0 * (0.9f + 0.25f * u / len), f0, 0.02f, 0.003f, 0.012f, 0f, 0f, 0.5f, 0.3f);
                        at += len + r.R(0.12f, 0.24f);
                    }
                    peak = 0.45f;
                    break;
                }
                case "thunder":
                {
                    // 먼 천둥: 낮은 울림이 몇 번 겹쳐 구르다 잦아든다
                    b = new Buf(4.4f, SlowRate);
                    var lp = new Biq();
                    int rolls = r.I(3, 6);
                    var at = new float[rolls];
                    var amp = new float[rolls];
                    for (int k = 0; k < rolls; k++) { at[k] = k == 0 ? 0.05f : r.R(0.3f, 1.7f); amp[k] = k == 0 ? 1f : r.R(0.35f, 0.8f); }
                    for (int i = 0; i < b.N; i++)
                    {
                        float t = i / (float)b.Rate, e = 0f;
                        for (int k = 0; k < rolls; k++)
                        {
                            float u = t - at[k];
                            if (u > 0f) e += amp[k] * Math.Min(1f, u / 0.12f) * MathF.Exp(-u / 0.6f);
                        }
                        e *= Math.Min(1f, (4.4f - t) / 0.8f);
                        if ((i & 31) == 0) lp.Set(0, 90f + 260f * Math.Min(1f, e), 0.8f, b.Rate);
                        b.D[i] = lp.Run(r.N()) * lp.Gain * e;
                    }
                    peak = 0.6f;
                    break;
                }
                case "bird":
                    b = new Buf(1.6f, SlowRate);
                    if (variant == 0)
                    {
                        // 참새: 짧은 짹짹을 여러 번
                        int n = r.I(4, 9);
                        float t = 0f;
                        for (int i = 0; i < n; i++)
                        {
                            float f = r.R(3800f, 5200f);
                            Tone(b, t, 0.07f, r.R(0.5f, 1f), f, f * r.R(0.7f, 0.85f), 0.02f, 0.006f, 0.02f);
                            t += r.R(0.09f, 0.17f);
                        }
                    }
                    else if (variant == 1)
                    {
                        // 떨며 지저귀기
                        Tone(b, 0f, 0.6f, 0.9f, 3200f, 2600f, 0.4f, 0.03f, 0.25f, 0.12f, 22f);
                        Tone(b, 0.75f, 0.3f, 0.7f, 3600f, 3000f, 0.2f, 0.02f, 0.12f, 0.1f, 26f);
                    }
                    else
                    {
                        // 두 음 부르기 '피-비'
                        for (int k = 0; k < 2; k++)
                        {
                            float t = k * 0.7f;
                            Tone(b, t, 0.28f, 0.8f, 3150f, 3100f, 0.2f, 0.03f, 0.2f, 0.01f, 8f);
                            Tone(b, t + 0.3f, 0.3f, 0.7f, 2650f, 2500f, 0.2f, 0.03f, 0.2f, 0.01f, 8f);
                        }
                    }
                    peak = 0.45f;
                    break;
                case "crow":
                    b = new Buf(1.4f, SlowRate);
                    {
                        int n = r.I(2, 4);
                        for (int i = 0; i < n; i++)
                        {
                            float t = i * r.R(0.38f, 0.48f), f = r.R(420f, 520f);
                            Tone(b, t, 0.3f, 0.6f, f * 1.15f, f, 0.1f, 0.02f, 0.18f, 0.03f, 47f, 0.8f, 0.7f);
                            Noise(b, r, t, 0.3f, 0.35f, 0.02f, 0.15f, 2, 1300f, 1100f, 0.2f, 2.5f);
                        }
                    }
                    LowPass(b, 2500f);
                    peak = 0.55f;
                    break;
                case "gull":
                    b = new Buf(1.8f, SlowRate);
                    {
                        int n = r.I(2, 4);
                        float t = 0f, a = 1f;
                        for (int i = 0; i < n; i++)
                        {
                            float f = r.R(1500f, 1800f);
                            Tone(b, t, 0.12f, a * 0.8f, f * 0.8f, f * 1.25f, 0.04f, 0.01f, 0.08f, 0.02f, 18f, 0.5f, 0.3f);
                            Tone(b, t + 0.1f, 0.4f, a, f * 1.25f, f * 0.7f, 0.12f, 0.01f, 0.2f, 0.03f, 16f, 0.5f, 0.3f);
                            t += r.R(0.42f, 0.55f);
                            a *= 0.8f;
                        }
                    }
                    peak = 0.5f;
                    break;
                case "owl":
                    b = new Buf(1.6f, SlowRate);
                    Tone(b, 0f, 0.35f, 0.8f, 400f, 380f, 0.2f, 0.06f, 0.2f, 0f, 0f, 0.1f);
                    Tone(b, 0.55f, 0.22f, 0.6f, 390f, 370f, 0.2f, 0.04f, 0.12f, 0f, 0f, 0.1f);
                    Tone(b, 0.82f, 0.5f, 0.75f, 395f, 360f, 0.3f, 0.05f, 0.25f, 0.01f, 5f, 0.1f);
                    peak = 0.45f;
                    break;
                case "clank":
                    b = new Buf(1.6f, SlowRate);
                    Click(b, r, 0f, 0.3f, 0.002f, 1500f);
                    Ring(b, 0f, 0.9f, r.R(260f, 520f), 0.25f, null, null, 1.4f);
                    {
                        var dry = b.Copy();
                        Echo(b, dry, r.R(0.18f, 0.3f), 0.4f, 700f);
                        Echo(b, dry, r.R(0.45f, 0.6f), 0.2f, 500f);
                    }
                    LowPass(b, 1800f);
                    peak = 0.55f;
                    break;
                case "hammer":
                    b = new Buf(2.6f, SlowRate);
                    {
                        int n = r.I(3, 6);
                        for (int i = 0; i < n; i++)
                        {
                            float t = i * r.R(0.5f, 0.62f);
                            Click(b, r, t, 0.3f, 0.002f, 1500f);
                            Ring(b, t, 0.7f, 620f, 0.06f);
                            Tone(b, t, 0.1f, 0.4f, 160f, 120f, 0.03f, 0.001f, 0.03f);
                        }
                        var dry = b.Copy();
                        Echo(b, dry, 0.21f, 0.35f, 600f);
                    }
                    LowPass(b, 1600f);
                    peak = 0.5f;
                    break;
                case "woodpecker":
                    b = new Buf(1.3f, SlowRate);
                    {
                        int n = r.I(12, 19);
                        float rate = r.R(14f, 19f), a = 1f;
                        for (int i = 0; i < n; i++)
                        {
                            Ring(b, i / rate, a, 950f, 0.012f, new[] { 1f, 2.4f }, new[] { 1f, 0.4f }, 0.05f);
                            a *= 0.94f;
                        }
                    }
                    peak = 0.5f;
                    break;
                case "twig":
                    b = new Buf(0.4f, SlowRate);
                    Click(b, r, 0f, 1f, 0.0015f, 1800f);
                    Ticks(b, r, 0.003f, 0.06f, 7, 0.4f, 1500f, 5000f, 0.002f, 0.02f);
                    Ring(b, 0f, 0.4f, r.R(700f, 900f), 0.015f, new[] { 1f, 2.7f }, new[] { 1f, 0.4f });
                    peak = 0.6f;
                    break;
                case "dog":
                    b = new Buf(1.4f, SlowRate);
                    for (int i = 0; i < 2; i++)
                    {
                        float t = i * r.R(0.3f, 0.4f);
                        Tone(b, t, 0.16f, 0.7f, 620f, 430f, 0.05f, 0.01f, 0.06f, 0f, 0f, 0.7f, 0.5f);
                        Noise(b, r, t, 0.16f, 0.45f, 0.01f, 0.05f, 2, 1100f, 800f, 0.05f, 2f);
                    }
                    {
                        var dry = b.Copy();
                        Echo(b, dry, 0.24f, 0.35f, 700f);
                    }
                    LowPass(b, 1400f);
                    peak = 0.45f;
                    break;
                case "bell":
                    b = new Buf(4f, SlowRate);
                    Ring(b, 0f, 0.9f, 523f, 0.8f, new[] { 1f, 2.0f, 2.4f, 3.0f, 4.2f }, new[] { 1f, 0.5f, 0.4f, 0.25f, 0.15f }, 3.4f);
                    Ring(b, 1.6f, 0.6f, 523f, 0.7f, new[] { 1f, 2.0f, 2.4f, 3.0f, 4.2f }, new[] { 1f, 0.5f, 0.4f, 0.25f, 0.15f }, 2.3f);
                    LowPass(b, 2000f);
                    peak = 0.45f;
                    break;
                case "leaves":
                    b = new Buf(2.6f, SlowRate);
                    Noise(b, r, 0f, 2.6f, 0.6f, 0.9f, 0.6f, 1, 2800f, 3400f, 1f);
                    Ticks(b, r, 0.2f, 2.2f, 70, 0.18f, 2500f, 7000f, 0.002f);
                    peak = 0.5f;
                    break;
                default: // foghorn: 먼 뱃고동
                    b = new Buf(3.6f, SlowRate);
                    Tone(b, 0f, 3.2f, 0.9f, 108f, 110f, 0.4f, 0.5f, 1.2f, 0.004f, 4f, 0.8f, 0.6f);
                    {
                        var dry = b.Copy();
                        Echo(b, dry, 0.6f, 0.35f, 300f);
                    }
                    LowPass(b, 500f);
                    peak = 0.5f;
                    break;
            }
            return Finish(b, "amb." + name + "." + variant, peak);
        }
    }
}
