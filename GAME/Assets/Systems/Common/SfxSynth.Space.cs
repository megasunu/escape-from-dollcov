using System;

namespace Dollcov.Game
{
    /// <summary>
    /// 공간감용 다른 판. 브라우저판에는 엔진의 거르개와 울림이 없어서 이미 만든 소리에서 미리 뽑아 둔다.
    ///   이름.back: 뒤에서 난 소리 (귓바퀴에 가려 높은 소리가 깎이고 1kHz 둘레가 도드라진다). 원래 소리 대신 튼다.
    ///   이름.room: 건물 안 울림만 (원래 소리는 들어 있지 않다). 원래 소리와 같이 튼다.
    /// 둘 다 높은 소리가 적어 표본 빈도를 반으로 낮춰 메모리를 아낀다.
    /// </summary>
    public static partial class SfxSynth
    {
        /// <summary>뒤 소리의 평균 크기 (원래 소리에 견준 비율, 약 -1.4dB). 뒤라고 안 들리면 안 된다.</summary>
        public const float BackLevel = 0.85f;
        /// <summary>울림의 평균 크기 (원래 소리에 견준 비율, 약 -7dB).</summary>
        public const float RoomLevel = 0.45f;

        static readonly float[] HalfFir = MakeHalfFir();

        static float[] MakeHalfFir()
        {
            const int M = 11;
            var h = new float[M * 2 + 1];
            float sum = 0f;
            for (int i = -M; i <= M; i++)
            {
                float s = i == 0 ? 0.44f : MathF.Sin(MathF.PI * 0.44f * i) / (MathF.PI * i);
                h[i + M] = s * (0.54f + 0.46f * MathF.Cos(MathF.PI * i / (M + 1)));
                sum += h[i + M];
            }
            for (int i = 0; i < h.Length; i++) h[i] /= sum;
            return h;
        }

        /// <summary>표본 빈도를 반으로 (높은 소리가 접혀 들리지 않게 먼저 거른다). 소리 시작 자리는 그대로다.</summary>
        static float[] Halve(float[] d, int take)
        {
            int m = HalfFir.Length / 2, n = take / 2;
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float s = 0f;
                int c = i * 2, k0 = Math.Max(-m, -c), k1 = Math.Min(m, d.Length - 1 - c);
                for (int k = k0; k <= k1; k++) s += d[c + k] * HalfFir[k + m];
                o[i] = s;
            }
            return o;
        }

        /// <summary>소리 전체의 힘 (제곱을 시간으로 더한 것).</summary>
        public static double Energy(Wave w)
        {
            double e = 0;
            foreach (var x in w.Data) e += x * x;
            return e / w.Rate;
        }

        /// <summary>원래 소리에 견준 평균 크기를 ratio 로 맞춘다 (가장 큰 값은 peakCap 을 넘지 않게).</summary>
        static Wave MatchLevel(Wave w, Wave src, float ratio, float peakCap)
        {
            float k = ratio * (float)Math.Sqrt(Energy(src) / Math.Max(1e-12, Energy(w)));
            Scale(w.Data, Math.Min(k, peakCap / Math.Max(1e-6f, Peak(w.Data))));
            return w;
        }

        /// <summary>뒤에서 난 소리. shelf 위쪽을 keep 배로 줄인다.</summary>
        static Wave BackOf(Wave src, float shelf, float keep, float presence)
        {
            var b = new Buf(src.Data.Length / 2 / (src.Rate / 2f), src.Rate / 2);
            var d = Halve(src.Data, src.Data.Length);
            var lo = new Pole(shelf, b.Rate);
            var lo2 = new Pole(shelf * 1.6f, b.Rate);
            var mid = new Biq();
            mid.Set(2, 1000f, 0.9f, b.Rate);
            for (int i = 0; i < b.N && i < d.Length; i++)
            {
                float x = d[i], l = lo2.Run(lo.Run(x));
                b.D[i] = l + (x - l) * keep + mid.Run(x) * presence;
            }
            return MatchLevel(Finish(b, src.Name + ".back", 1f), src, BackLevel, 0.97f);
        }

        // 벽에서 처음 돌아오는 소리 (초, 크기). 원래 소리보다 늦게 와서 방향은 먼저 온 소리로 알아챈다
        static readonly float[] EarlyT = { 0.0071f, 0.0113f, 0.0167f, 0.0229f, 0.0311f };
        static readonly float[] EarlyG = { 0.8f, -0.62f, 0.55f, 0.42f, -0.35f };
        // 서로 나누어떨어지지 않는 길이로 돌려 쇳소리처럼 울리지 않게 한다
        static readonly float[] CombT = { 0.0197f, 0.0233f, 0.0271f, 0.0307f, 0.0353f, 0.0409f };
        static readonly float[] AllT = { 0.0051f, 0.0017f };

        /// <summary>건물 안 울림만. use 초까지의 원래 소리가 t60 초 동안 잦아든다.</summary>
        static Wave RoomOf(Wave src, float use, float t60)
        {
            int rate = src.Rate / 2;
            var x = Halve(src.Data, Math.Min(src.Data.Length, (int)(use * src.Rate)));
            int cut = Math.Min(x.Length / 3, rate / 25);
            if (src.Seconds > use) for (int i = 0; i < cut; i++) x[x.Length - 1 - i] *= i / (float)cut;
            var b = new Buf(x.Length / (float)rate + t60, rate);
            var early = new int[EarlyT.Length];
            for (int e = 0; e < early.Length; e++) early[e] = (int)(EarlyT[e] * rate);
            // 1. 처음 돌아오는 소리 몇 번
            var wall = new Pole(3800f, rate);
            for (int i = 0; i < b.N; i++)
            {
                float s = 0f;
                for (int e = 0; e < early.Length; e++) { int k = i - early[e]; if (k >= 0 && k < x.Length) s += x[k] * EarlyG[e]; }
                b.D[i] = wall.Run(s);
            }
            // 2. 그것이 방 안을 돌며 잦아드는 꼬리 (높은 소리가 먼저 사라진다)
            var tail = new float[b.N];
            foreach (float t in CombT)
            {
                var line = new float[(int)(t * rate)];
                float g = MathF.Pow(10f, -3f * t / t60), damp = 0f;
                int p = 0;
                for (int i = 0; i < b.N; i++)
                {
                    float o = line[p];
                    damp += 0.62f * (o - damp);
                    line[p] = b.D[i] + damp * g;
                    if (++p == line.Length) p = 0;
                    tail[i] += o;
                }
            }
            foreach (float t in AllT)
            {
                var line = new float[(int)(t * rate)];
                int p = 0;
                for (int i = 0; i < b.N; i++)
                {
                    float o = line[p], v = tail[i] + o * 0.6f;
                    line[p] = v;
                    if (++p == line.Length) p = 0;
                    tail[i] = o - v * 0.6f;
                }
            }
            for (int i = 0; i < b.N; i++) b.D[i] += tail[i] * 0.4f;
            return MatchLevel(Finish(b, src.Name + ".room", 1f), src, RoomLevel, 0.5f);
        }
    }
}
