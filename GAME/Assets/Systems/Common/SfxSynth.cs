using System;
using System.Collections.Generic;

namespace Dollcov.Game
{
    /// <summary>합성한 소리 하나 (한 채널). 엔진과 상관없는 숫자 배열이다.</summary>
    public sealed class Wave
    {
        public string Name;
        public int Rate;
        public float[] Data;
        public bool Loop;
        public float Seconds => Data.Length / (float)Rate;
    }

    /// <summary>
    /// 효과음 합성 도구. 엔진(UnityEngine)을 쓰지 않아 개발용 검사 도구(ETC/Tools/SfxCheck)가
    /// 이 파일을 그대로 컴파일해 소리를 WAV 로 뽑고 길이·크기·잘림을 숫자로 점검한다.
    /// 소리는 잡음 덩어리·사인 음·쇳소리 배음·짧은 메아리를 겹쳐 만들고, 끝에서 최대 크기를 맞춘다.
    /// </summary>
    public static partial class SfxSynth
    {
        /// <summary>효과음 표본 빈도.</summary>
        public const int Rate = 32000;
        /// <summary>먼 소리·환경음 표본 빈도 (높은 소리가 없어서 낮춰도 된다).</summary>
        public const int SlowRate = 22050;
        const float Tau = 6.2831853f;

        // ── 난수 ─────────────────────────────

        /// <summary>빠르고 언제나 같은 결과를 내는 난수 (씨앗이 같으면 소리도 같다).</summary>
        public sealed class Rng
        {
            uint m_S;
            public Rng(int seed) { m_S = (uint)seed * 2654435761u + 0x9E3779B9u; if (m_S == 0) m_S = 1; F(); F(); }
            public float F() { m_S ^= m_S << 13; m_S ^= m_S >> 17; m_S ^= m_S << 5; return (m_S & 0xFFFFFF) / 16777216f; }
            public float N() => F() * 2f - 1f;
            public float R(float a, float b) => a + (b - a) * F();
            public int I(int a, int b) => b <= a ? a : a + Math.Min(b - a - 1, (int)(F() * (b - a)));
        }

        // ── 소리 버퍼 ─────────────────────────

        sealed class Buf
        {
            public readonly float[] D;
            public readonly int Rate;
            public Buf(float seconds, int rate) { Rate = rate; D = new float[Math.Max(16, (int)(seconds * rate))]; }
            public int N => D.Length;
            public int I(float t) => (int)(t * Rate);
            public float[] Copy() => (float[])D.Clone();
        }

        // ── 걸러 내기 ─────────────────────────

        /// <summary>2차 걸러 내기 (0 저역 통과, 1 고역 통과, 2 대역 통과).</summary>
        struct Biq
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;
            public float Gain;

            public void Set(int type, float f, float q, int rate)
            {
                f = Math.Clamp(f, 12f, rate * 0.45f);
                q = Math.Max(0.2f, q);
                float w = Tau * f / rate, cs = MathF.Cos(w), sn = MathF.Sin(w), al = sn / (2f * q);
                float a0 = 1f + al;
                float nb0, nb1, nb2;
                float nyq = rate * 0.5f, bw;
                if (type == 0) { nb0 = (1f - cs) * 0.5f; nb1 = 1f - cs; nb2 = nb0; bw = f; }
                else if (type == 1) { nb0 = (1f + cs) * 0.5f; nb1 = -(1f + cs); nb2 = nb0; bw = nyq - f; }
                else { nb0 = al; nb1 = 0f; nb2 = -al; bw = f / q; }
                b0 = nb0 / a0; b1 = nb1 / a0; b2 = nb2 / a0; a1 = -2f * cs / a0; a2 = (1f - al) / a0;
                // 걸러 낸 잡음의 크기가 대역 넓이와 상관없이 비슷하게 들리도록 맞춘다
                Gain = Math.Clamp(MathF.Sqrt(nyq / (1.3f * Math.Max(20f, bw))), 1f, 9f);
            }

            public float Run(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        /// <summary>1차 저역 통과.</summary>
        struct Pole
        {
            float m_A, m_Y;
            public Pole(float f, int rate) { m_A = 1f - MathF.Exp(-Tau * Math.Clamp(f, 5f, rate * 0.45f) / rate); m_Y = 0f; }
            public float Run(float x) { m_Y += m_A * (x - m_Y); return m_Y; }
        }

        // ── 소리 조각 ─────────────────────────

        /// <summary>
        /// 잡음 덩어리. atk 동안 커지고 dec(시간 상수)로 줄어든다.
        /// type 0 저역·1 고역·2 대역 통과, 걸러 내는 주파수는 f0 에서 f1 으로 ftau 시간 상수로 옮겨 간다.
        /// </summary>
        static void Noise(Buf b, Rng r, float t0, float dur, float amp, float atk, float dec,
            int type, float f0, float f1, float ftau, float q = 0.707f)
        {
            int s0 = b.I(t0), n = (int)(dur * b.Rate);
            if (n <= 0 || amp == 0f) return;
            int fade = Math.Min(n / 3, b.Rate / 500 + 1);
            var flt = new Biq();
            float inv = 1f / b.Rate, decK = dec > 0f ? 1f / dec : 0f, atkK = atk > 0f ? 1f / atk : 1e9f;
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k >= b.N) break;
                float t = i * inv;
                if ((i & 15) == 0)
                {
                    float f = ftau > 0f ? f1 + (f0 - f1) * MathF.Exp(-t / ftau) : f0;
                    flt.Set(type, f, q, b.Rate);
                }
                float env = (t < atk ? t * atkK : 1f) * MathF.Exp(-MathF.Max(0f, t - atk) * decK);
                if (n - i < fade) env *= (n - i) / (float)fade;
                if (k >= 0) b.D[k] += flt.Run(r.N()) * flt.Gain * env * amp;
            }
        }

        /// <summary>사인 음. 높이는 f0 에서 f1 으로 ftau 시간 상수로 미끄러진다. vib 는 떨림 (빠르기 vibHz).</summary>
        static void Tone(Buf b, float t0, float dur, float amp, float f0, float f1, float ftau, float atk, float dec,
            float vib = 0f, float vibHz = 0f, float harm2 = 0f, float harm3 = 0f)
        {
            int s0 = b.I(t0), n = (int)(dur * b.Rate);
            int fade = Math.Min(n / 3, b.Rate / 400 + 1);
            float ph = 0f, inv = 1f / b.Rate, decK = dec > 0f ? 1f / dec : 0f;
            for (int i = 0; i < n; i++)
            {
                int k = s0 + i;
                if (k >= b.N) break;
                float t = i * inv;
                float f = ftau > 0f ? f1 + (f0 - f1) * MathF.Exp(-t / ftau) : f0;
                if (vib != 0f) f *= 1f + vib * MathF.Sin(Tau * vibHz * t);
                ph += Tau * f * inv;
                if (ph > Tau) ph -= Tau;
                float env = (atk > 0f && t < atk ? t / atk : 1f) * MathF.Exp(-MathF.Max(0f, t - atk) * decK);
                if (n - i < fade) env *= (n - i) / (float)fade;
                float s = MathF.Sin(ph);
                if (harm2 != 0f) s += harm2 * MathF.Sin(2f * ph);
                if (harm3 != 0f) s += harm3 * MathF.Sin(3f * ph);
                if (k >= 0) b.D[k] += s * env * amp;
            }
        }

        static readonly float[] MetalR = { 1f, 2.32f, 4.25f, 6.63f };
        static readonly float[] MetalG = { 1f, 0.6f, 0.4f, 0.25f };

        /// <summary>쇠·나무가 울리는 소리 (배음이 정수배가 아니다). 높은 배음일수록 빨리 사라진다.</summary>
        static void Ring(Buf b, float t0, float amp, float f, float dec, float[] ratios = null, float[] gains = null, float dur = 0f)
        {
            ratios = ratios ?? MetalR;
            gains = gains ?? MetalG;
            if (dur <= 0f) dur = dec * 6f;
            float sum = 0f;
            for (int p = 0; p < ratios.Length; p++) sum += gains[p];
            for (int p = 0; p < ratios.Length; p++)
                if (f * ratios[p] < b.Rate * 0.45f) // 표본 빈도의 절반을 넘는 배음은 엉뚱한 낮은 소리로 접혀 들리므로 뺀다
                    Tone(b, t0, dur, amp * gains[p] / sum * 1.6f, f * ratios[p], f * ratios[p], 0f, 0.0004f, dec / (1f + 0.5f * p));
        }

        /// <summary>아주 짧은 딸깍 (높은 소리 위주).</summary>
        static void Click(Buf b, Rng r, float t0, float amp, float len = 0.0015f, float hp = 2500f)
            => Noise(b, r, t0, len * 6f + 0.002f, amp, 0.00005f, len, 1, hp, hp, 0f);

        /// <summary>자잘한 부스러기 소리: count 개의 짧은 딱딱 소리를 흩뿌린다 (densTau 가 있으면 앞쪽에 몰린다).</summary>
        static void Ticks(Buf b, Rng r, float t0, float dur, int count, float amp, float fLo, float fHi, float dec, float densTau = 0f)
        {
            for (int k = 0; k < count; k++)
            {
                float u = r.F();
                float t = densTau > 0f ? -densTau * MathF.Log(1f - u * (1f - MathF.Exp(-dur / densTau))) : u * dur;
                float a = amp * r.R(0.3f, 1f) * (densTau > 0f ? MathF.Exp(-t / (densTau * 2.5f)) : 1f);
                float f = fLo * MathF.Pow(fHi / fLo, r.F());
                Noise(b, r, t0 + t, dec * 5f + 0.001f, a, 0.00008f, dec, 2, f, f, 0f, 1.6f);
            }
        }

        /// <summary>초음속 탄이 내는 날카로운 'N' 모양 충격파.</summary>
        static void NWave(Buf b, float t0, float amp, float width)
        {
            int s0 = b.I(t0), n = Math.Max(3, (int)(width * b.Rate));
            for (int i = 0; i <= n + 2 && s0 + i < b.N; i++)
            {
                float v = i < n ? 1f - 2f * i / n : i == n ? -0.6f : -0.2f;
                b.D[s0 + i] += v * amp;
            }
        }

        /// <summary>앞서 만든 소리를 늦춰서 둔하게 한 번 더 겹친다 (메아리).</summary>
        static void Echo(Buf b, float[] dry, float delay, float gain, float lp)
        {
            int d = (int)(delay * b.Rate);
            var f = new Pole(lp, b.Rate);
            var f2 = new Pole(lp, b.Rate);
            for (int i = 0; i + d < b.N && i < dry.Length; i++) b.D[i + d] += f2.Run(f.Run(dry[i])) * gain;
        }

        static void LowPass(Buf b, float f)
        {
            var p = new Pole(f, b.Rate);
            var p2 = new Pole(f, b.Rate);
            for (int i = 0; i < b.N; i++) b.D[i] = p2.Run(p.Run(b.D[i]));
        }

        static float Peak(float[] d)
        {
            float m = 0f;
            for (int i = 0; i < d.Length; i++) { float a = Math.Abs(d[i]); if (a > m) m = a; }
            return m;
        }

        static void Scale(float[] d, float k) { for (int i = 0; i < d.Length; i++) d[i] *= k; }

        static void Normalize(Buf b, float peak)
        {
            float m = Peak(b.D);
            if (m > 1e-6f) Scale(b.D, peak / m);
        }

        /// <summary>부드럽게 눌러 펀치감을 준다 (큰 값만 둥글게 깎는다).</summary>
        static void Saturate(Buf b, float drive)
        {
            if (drive <= 1.01f) return;
            Normalize(b, 1f);
            float k = 1f / MathF.Tanh(drive);
            for (int i = 0; i < b.N; i++) b.D[i] = MathF.Tanh(b.D[i] * drive) * k;
        }

        /// <summary>마무리: 직류 성분 제거, 뒤쪽 조용한 부분 자르기, 끝 흐리기, 최대 크기 맞추기.</summary>
        static Wave Finish(Buf b, string name, float peak)
        {
            var d = b.D;
            float x1 = 0f, y1 = 0f, kdc = 1f - Tau * 18f / b.Rate;
            for (int i = 0; i < d.Length; i++) { float y = d[i] - x1 + kdc * y1; x1 = d[i]; y1 = y; d[i] = y; }
            float m = Peak(d);
            if (m < 1e-6f) return new Wave { Name = name, Rate = b.Rate, Data = new float[b.Rate / 50] };
            int last = d.Length - 1;
            float floor = m * 0.0015f;
            while (last > b.Rate / 50 && Math.Abs(d[last]) < floor) last--;
            int n = Math.Min(d.Length, last + b.Rate / 100);
            var o = new float[n];
            Array.Copy(d, o, n);
            int fade = Math.Min(n / 4, b.Rate / 60);
            for (int i = 0; i < fade; i++) o[n - 1 - i] *= i / (float)fade;
            float k = peak / m;
            for (int i = 0; i < n; i++) o[i] *= k;
            return new Wave { Name = name, Rate = b.Rate, Data = o };
        }

        /// <summary>반복 소리 마무리: 끝을 처음에 겹쳐(같은 힘 겹치기) 이음매를 없애고 평균 크기를 맞춘다.</summary>
        static Wave FinishLoop(Buf raw, string name, float seconds, float rms)
        {
            int n = (int)(seconds * raw.Rate), fade = Math.Min(raw.N - n, raw.Rate);
            var d = new float[n];
            Array.Copy(raw.D, d, n);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                d[i] = raw.D[i] * MathF.Sin(k * 1.5707963f) + raw.D[n + i] * MathF.Cos(k * 1.5707963f);
            }
            double s = 0;
            for (int i = 0; i < n; i++) s += d[i] * d[i];
            float cur = (float)Math.Sqrt(s / n);
            float g = cur > 1e-6f ? rms / cur : 1f;
            float pk = Peak(d) * g;
            if (pk > 0.9f) g *= 0.9f / pk;
            Scale(d, g);
            return new Wave { Name = name, Rate = raw.Rate, Data = d, Loop = true };
        }

        /// <summary>느리게 출렁이는 0~1 값 (step 초마다 새 목표, 코사인으로 잇는다).</summary>
        sealed class Drift
        {
            readonly float[] m_P;
            readonly float m_Step;
            public Drift(Rng r, float seconds, float step, float lo = 0f, float hi = 1f)
            {
                m_Step = step;
                m_P = new float[(int)(seconds / step) + 3];
                for (int i = 0; i < m_P.Length; i++) m_P[i] = r.R(lo, hi);
            }
            public float At(float t)
            {
                float x = t / m_Step;
                int i = Math.Min((int)x, m_P.Length - 2);
                float f = x - i, w = (1f - MathF.Cos(f * 3.1415927f)) * 0.5f;
                return m_P[i] + (m_P[i + 1] - m_P[i]) * w;
            }
        }
    }
}
