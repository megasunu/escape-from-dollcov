using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>가까이 가야 들리는 작은 소리: 바람에 우는 전선, 펄럭이는 천, 지직거리는 등, 삐걱대는 등잔, 깨진 채광창 밑의 물방울.</summary>
    public enum SmallSound { Wire, Cloth, Buzz, Lantern, Drip }

    /// <summary>
    /// 지도에 놓인 것이 내는 작은 소리의 자리와 크기. 자리는 이미 놓인 것(머리 위의 줄, 고장 난 가로등, 불이 남은 간판, 채광창)에서 가져온다.
    /// 사람 귀에 들려주는 소리일 뿐이고 적의 귀와 소음 반경은 이것을 읽지 않는다. 발소리보다 분명히 작은지는 효과음 검사가 잰다.
    /// </summary>
    public sealed class SmallSounds
    {
        /// <summary>이 거리부터 들리지 않고, Near 안에서는 더 커지지 않는다 (m).</summary>
        public const float Reach = 12f, Near = 1.5f;
        /// <summary>한꺼번에 내는 수.</summary>
        public const int Most = 3;
        /// <summary>같은 방의 물방울끼리 떨어진 거리.</summary>
        const float DripApart = 5f;

        /// <summary>바로 곁에서의 크기 (<see cref="SmallSound"/> 차례).</summary>
        public static readonly float[] Loud = { 0.085f, 0.06f, 0.1f, 0.042f, 0.05f };
        /// <summary>소리 자료의 이름과 갈래 수 (0 이면 되풀이하는 소리).</summary>
        public static readonly string[] Names = { "whine", "flap", "buzz", "squeak", "drip" };
        public static readonly int[] Variants = { 0, 3, 0, 2, 2 };

        public readonly struct Source
        {
            public readonly SmallSound Kind;
            /// <summary>줄이면 두 끝, 아니면 같은 자리.</summary>
            public readonly Vector3 A, B;
            /// <summary>깜박임의 씨앗 (<see cref="LivingRules.Flicker"/>).</summary>
            public readonly float Seed;
            /// <summary>들어 있는 건물. 밖이면 null.</summary>
            public readonly PlanBuilding House;
            public Source(SmallSound kind, Vector3 a, Vector3 b, float seed, PlanBuilding house) { Kind = kind; A = a; B = b; Seed = seed; House = house; }

            /// <summary>위에서 보아 (x, z) 에 가장 가까운 자리.</summary>
            public Vector3 Closest(float x, float z)
            {
                float dx = B.X - A.X, dz = B.Z - A.Z, len = dx * dx + dz * dz;
                return len < 1e-4f ? A : Vector3.Lerp(A, B, Math.Max(0f, Math.Min(1f, ((x - A.X) * dx + (z - A.Z) * dz) / len)));
            }
        }

        /// <summary>지금 들리는 것 하나: 목록의 번호, 거리, 크기.</summary>
        public struct Heard { public int Index; public float Far, Volume; }

        readonly MapPlan m_Plan;
        readonly List<Source> m_All = new List<Source>();
        readonly HashSet<PlanBuilding> m_Halls = new HashSet<PlanBuilding>();
        public IReadOnlyList<Source> All => m_All;

        public SmallSounds(MapPlan plan) { m_Plan = plan; }

        PlanBuilding HouseAt(float x, float z)
        {
            if (m_Plan != null) foreach (var b in m_Plan.Buildings) if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1) return b;
            return null;
        }

        void Add(SmallSound kind, Vector3 a, Vector3 b, float seed = 0f) => m_All.Add(new Source(kind, a, b, seed, HouseAt((a.X + b.X) * 0.5f, (a.Z + b.Z) * 0.5f)));

        // ── 자리 ────────────────────────────

        /// <summary>그 줄이 내는 소리. 소리가 없는 줄이면 거짓.</summary>
        public static bool Of(OverheadKind k, out SmallSound s)
        {
            switch (k)
            {
                case OverheadKind.Wire: case OverheadKind.Cables: case OverheadKind.IceWire: s = SmallSound.Wire; return true;
                case OverheadKind.Laundry: case OverheadKind.Banner: case OverheadKind.Bunting: case OverheadKind.Drape: case OverheadKind.FlagRow: s = SmallSound.Cloth; return true;
                case OverheadKind.Lantern: s = SmallSound.Lantern; return true;
                default: s = default; return false;
            }
        }

        public void Line(OverheadLine l) { if (Of(l.Kind, out var s)) Add(s, l.A, l.B); }

        /// <summary>가로등의 머리. 고장 난 것만 지직거린다.</summary>
        public void Lamp(float x, float y, float z)
        {
            float seed = LivingRules.Faulty(x, z);
            if (seed > 0f) Add(SmallSound.Buzz, new Vector3(x, y, z), new Vector3(x, y, z), seed);
        }

        /// <summary>불이 남은 간판 (<see cref="NightGlow.Neon"/>).</summary>
        public void Sign(Vector4 at) => Add(SmallSound.Buzz, new Vector3(at.X, at.Y, at.Z), new Vector3(at.X, at.Y, at.Z), at.W);

        /// <summary>평지붕 건물의 큰 방에서 유리가 깨진 채광창 밑. 눈 덮인 곳은 얼어 있어 부르지 않는다.</summary>
        public void Hall(PlanBuilding b, List<GroundPaint.Room> rooms)
        {
            if (!m_Halls.Add(b)) return;
            int first = m_All.Count;
            float cx = (b.X0 + b.X1) * 0.5f, cz = (b.Z0 + b.Z1) * 0.5f;
            foreach (var l in RoofTop.LightsOf(b, out _))
                for (int k = 0; k < l.Cells; k++)
                    for (float side = -1f; side < 2f; side += 2f)
                    {
                        if (!l.Glazed(side) || l.State(k, side) != 0) continue;
                        var p = new Vector3(cx + l.X + side * RoofLight.Half * 0.5f, 0.05f, cz + l.Z(k) + l.Step * 0.5f);
                        bool wide = false, close = false;
                        foreach (var r in rooms) wide |= r.Area >= InnerLight.HallLeast && r.Holds(p.X, p.Z, 0f);
                        for (int i = first; i < m_All.Count; i++) close |= Vector3.Distance(m_All[i].A, p) < DripApart;
                        if (wide && !close) m_All.Add(new Source(SmallSound.Drip, p, p, 0f, b));
                    }
        }

        // ── 크기 ────────────────────────────

        /// <summary>바람의 세기(0~1). gust 는 천과 연기를 미는 바람과 같은 값이다.</summary>
        static float Blow(float gust) => Math.Max(0f, Math.Min(1f, (gust - 0.1f) / 1.1f));

        /// <summary>바람과 어둠에 따른 크기(0~1): 전선은 바람이 셀수록 울고, 등은 켜져 있을 때만 지직거린다.</summary>
        public static float Level(SmallSound kind, float gust, float darkness)
        {
            float w = Blow(gust);
            switch (kind)
            {
                case SmallSound.Wire: return w;
                case SmallSound.Cloth: return w <= 0f ? 0f : 0.35f + 0.65f * w;
                case SmallSound.Lantern: return w <= 0f ? 0f : 0.45f + 0.55f * w;
                case SmallSound.Buzz: return NightGlow.LevelAt(darkness);
                default: return 1f;
            }
        }

        /// <summary>다가갈수록 커진다 (0~1).</summary>
        public static float Fall(float d)
        {
            if (d >= Reach) return 0f;
            float k = d <= Near ? 1f : 1f - (d - Near) / (Reach - Near);
            return k * k;
        }

        /// <summary>띄엄띄엄 나는 소리의 간격(초). 천과 등잔은 바람이 셀수록, 물방울은 비가 오면 잦다.</summary>
        public static (float min, float max) Gap(SmallSound kind, float gust, Weather weather)
        {
            if (kind == SmallSound.Drip) return weather == Weather.Rain ? (0.5f, 1.7f) : (3.5f, 9f);
            float calm = 1f - Blow(gust);
            return kind == SmallSound.Cloth ? (0.5f + 1.2f * calm, 1.3f + 3.6f * calm) : (1.3f + 2f * calm, 3f + 5f * calm);
        }

        /// <summary>지직거림에 곱하는 값: 불이 툭툭 끊기는 동안 커지고, 꺼진 순간에는 그친다. 보이는 깜박임과 같은 셈이다.</summary>
        public static float Crackle(float t, float seed)
            => !LivingRules.Failing(t, seed) ? 0.4f : LivingRules.Flicker(t, seed) < 1f ? 0f : 1f;

        /// <summary>들리는 것 가운데 가까운 것부터 <see cref="Most"/> 개까지 담고 그 수를 돌려준다. 벽을 사이에 두면 작아진다.</summary>
        public int Hear(float x, float z, float gust, float darkness, Heard[] into)
        {
            int n = 0;
            bool looked = false;
            PlanBuilding house = null;
            for (int i = 0; i < m_All.Count; i++)
            {
                var s = m_All[i];
                if (Math.Min(s.A.X, s.B.X) > x + Reach || Math.Max(s.A.X, s.B.X) < x - Reach || Math.Min(s.A.Z, s.B.Z) > z + Reach || Math.Max(s.A.Z, s.B.Z) < z - Reach) continue;
                var p = s.Closest(x, z);
                float d = (float)Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z));
                if (d >= Reach) continue;
                if (!looked) { looked = true; house = HouseAt(x, z); }
                float v = Loud[(int)s.Kind] * Level(s.Kind, gust, darkness) * Fall(d) * (s.House == house ? 1f : AmbienceRules.Covered);
                if (v < 0.002f) continue;
                int at = n;
                while (at > 0 && into[at - 1].Far > d) at--;
                if (at >= Most) continue;
                if (n < Most) n++;
                for (int k = n - 1; k > at; k--) into[k] = into[k - 1];
                into[at] = new Heard { Index = i, Far = d, Volume = v };
            }
            return n;
        }
    }
}
