using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 큰 방의 밝음. 지붕이 해를 통째로 가려 큰 방은 하늘빛만 받는데, 창가에서 먼 가운데는 얹는 빛도 없어 한낮에도 해 질 녘처럼 보였다.
    /// 낮에는 채광창 줄 밑으로 넓고 부드러운 밝음을 얹고(벽 밑과 구석은 어둡게 남긴다), 밤에는 켜진 등 밑의 빛웅덩이를 넓힌다.
    /// </summary>
    public sealed partial class InnerLight
    {
        /// <summary>이 넓이(m²)부터 큰 방으로 친다.</summary>
        public const float HallLeast = 200f;
        /// <summary>넓은 밝음의 가장 밝은 곳(바깥의 볕보다 어둡다)과, 볕 자국까지 겹친 바닥이 원래 바닥의 몇 배까지 밝아지는지.</summary>
        public const float HallMost = 0.46f, HallCap = 2.15f;
        /// <summary>격자가 건물 하나에 쓰는 칸 수의 어림. 큰 방이 여럿이면 넓이대로 나눈다.</summary>
        const float HallCells = 170f;

        /// <summary>큰 방 하나.</summary>
        public sealed class Hall
        {
            public GroundPaint.Room Room;
            public float X0, Z0, X1, Z1;
            /// <summary>맑은 한낮에 바닥이 고르게 밝아지는 정도, 밤의 빛웅덩이의 반지름.</summary>
            public float Mean, Pool;
            internal float Step, Scale;
        }

        readonly List<Hall> m_Halls = new List<Hall>();
        readonly List<(float x, float z0, float z1)> m_Rows = new List<(float, float, float)>();
        float m_HallNow;
        public IReadOnlyList<Hall> Wide => m_Halls;

        /// <summary>넓은 밝음의 세기: 맑은 한낮이 1, 흐리면 약하고 밤에는 0. 해가 지기 전에 미리 옅어진다.</summary>
        public static float HallDay(HideoutSky sky)
        {
            if (DayClock.IsNight(sky.Hour)) return 0f;
            float fair = sky.Weather == Weather.Clear ? 1f : sky.Weather == Weather.Cloudy ? 0.5f : 0.3f;
            return fair * (1f - Smooth(0.05f, 0.48f, sky.Dark));
        }

        /// <summary>하늘빛에 볕의 따뜻함을 조금 섞은 빛깔.</summary>
        public static Tint HallTint(HideoutSky sky) => Tint.Mix(sky.Soft, sky.Beam, 0.4f);

        void Open(List<GroundPaint.Room> rooms, bool skylights)
        {
            float all = 0f;
            foreach (var r in rooms) if (r.Area >= HallLeast) all += r.Area;
            if (all <= 0f) return;
            if (skylights)
            {
                float cx = (m_B.X0 + m_B.X1) * 0.5f, cz = (m_B.Z0 + m_B.Z1) * 0.5f;
                foreach (var l in RoofTop.LightsOf(m_B, out _)) m_Rows.Add((cx + l.X, cz - l.Len * 0.5f, cz + l.Len * 0.5f));
            }
            foreach (var r in rooms) if (r.Area >= HallLeast) Open(r, Math.Max(1.2f, (float)Math.Sqrt(all / HallCells)));
        }

        void Open(GroundPaint.Room r, float step)
        {
            var h = new Hall { Room = r, X0 = 1e9f, Z0 = 1e9f, X1 = -1e9f, Z1 = -1e9f, Scale = 1f, Step = step };
            foreach (var q in r.Parts) { h.X0 = Math.Min(h.X0, q.X0); h.Z0 = Math.Min(h.Z0, q.Z0); h.X1 = Math.Max(h.X1, q.X1); h.Z1 = Math.Max(h.Z1, q.Z1); }
            float big = Smooth(HallLeast, 900f, r.Area);
            h.Mean = 0.36f + 0.04f * big; h.Pool = 3.6f + 2.4f * big;
            // 방의 생김새가 달라도 고른 밝기가 Mean 이 되게 맞춘다
            for (int turn = 0; turn < 6; turn++)
            {
                float sum = 0f, area = 0f;
                foreach (var (x0, z0, x1, z1) in Cells(h))
                {
                    float a = (x1 - x0) * (z1 - z0);
                    sum += a * (Spread(h, x0, z0) + Spread(h, x1, z0) + Spread(h, x0, z1) + Spread(h, x1, z1)) * 0.25f; area += a;
                }
                if (sum < 0.01f) return;
                h.Scale *= h.Mean * area / sum;
            }
            m_Halls.Add(h);
        }

        /// <summary>방의 네모마다 나눈 격자의 칸.</summary>
        static IEnumerable<(float x0, float z0, float x1, float z1)> Cells(Hall h)
        {
            foreach (var q in h.Room.Parts)
            {
                float w = q.X1 - q.X0, d = q.Z1 - q.Z0;
                int n = Math.Max(1, (int)Math.Round(w / h.Step)), m = Math.Max(1, (int)Math.Round(d / h.Step));
                for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) yield return (q.X0 + w * i / n, q.Z0 + d * k / m, q.X0 + w * (i + 1) / n, q.Z0 + d * (k + 1) / m);
            }
        }

        /// <summary>한 자리의 밝음: 채광창 줄에 가까울수록 밝고, 벽에서 3m 안쪽으로 갈수록 어두워진다.</summary>
        float Spread(Hall h, float x, float z)
        {
            float row = m_Rows.Count == 0 ? 0f : 99f, wall = 99f;
            foreach (var (rx, z0, z1) in m_Rows) row = Math.Min(row, Off(x - rx, Math.Max(0f, Math.Max(z0 - z, z - z1))));
            foreach (var w in m_Walls) wall = Math.Min(wall, Off(Math.Max(0f, Math.Max(w.X0 - x, x - w.X1)), Math.Max(0f, Math.Max(w.Z0 - z, z - w.Z1))));
            return Math.Min(HallMost, h.Scale * 0.4f * (1f - 0.45f * Smooth(0.5f, 7f, row)) * Smooth(-0.8f, 3f, wall));
        }

        static float Off(float x, float z) => (float)Math.Sqrt(x * x + z * z);

        Hall HallAt(float x, float z) { foreach (var h in m_Halls) if (h.Room.Holds(x, z, 0f)) return h; return null; }

        void Halls(HideoutSky sky)
        {
            m_HallNow = HallDay(sky);
            if (m_HallNow < 0.02f) { m_HallNow = 0f; return; }
            m_Tint = HallTint(sky);
            foreach (var h in m_Halls)
                foreach (var (x0, z0, x1, z1) in Cells(h))
                {
                    P At(float x, float z) => new P(x, FloorY, z, Spread(h, x, z) * m_HallNow);
                    Lay(new P((x0 + x1) * 0.5f, FloorY, (z0 + z1) * 0.5f, 0f), At(x0, z0), At(x0, z1), At(x1, z1), At(x1, z0));
                }
        }

        /// <summary>그 시각의 넓은 밝음만의 면 수 (검사용).</summary>
        public int HallFaces(HideoutSky sky)
        {
            m_Out = new LightSheet();
            Halls(sky);
            int n = m_Out.Faces.Count / 3;
            m_Out = null;
            return n;
        }

        /// <summary>넓은 밝음 위에 겹치는 볕 자국이 하얗게 날아가지 않게 누른다.</summary>
        P Over(P p)
        {
            if (m_HallNow <= 0f || p.K <= 0f) return p;
            var h = HallAt(p.X, p.Z);
            if (h != null) p.K = Math.Min(p.K, HallCap / (1f + Spread(h, p.X, p.Z) * m_HallNow) - 1f);
            return p;
        }
    }
}
