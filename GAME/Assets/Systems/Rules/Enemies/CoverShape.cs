using System;

namespace Dollcov.Core.Enemies
{
    /// <summary>위에서 내려다본 자리 (미터).</summary>
    public struct Flat
    {
        public float X, Z;
        public Flat(float x, float z) { X = x; Z = z; }
        public static Flat operator +(Flat a, Flat b) => new Flat(a.X + b.X, a.Z + b.Z);
        public static Flat operator -(Flat a, Flat b) => new Flat(a.X - b.X, a.Z - b.Z);
        public static Flat operator *(Flat a, float k) => new Flat(a.X * k, a.Z * k);
        public float Length => (float)Math.Sqrt(X * X + Z * Z);
        public static float Dot(Flat a, Flat b) => a.X * b.X + a.Z * b.Z;
        public static float Cross(Flat a, Flat b) => a.X * b.Z - a.Z * b.X;
        public static float Distance(Flat a, Flat b) => (a - b).Length;
        /// <summary>길이 1 로 (너무 짧으면 0).</summary>
        public Flat Unit { get { float l = Length; return l < 1e-5f ? new Flat(0f, 0f) : new Flat(X / l, Z / l); } }
    }

    /// <summary>물체 뒤에 숨을 자리 하나와, 거기서 옆으로 나가 쏠 자리 (많으면 양쪽 둘).</summary>
    public struct CoverSpot
    {
        public Flat Pos;
        public int Peeks;
        public Flat PeekA, PeekB;
    }

    /// <summary>
    /// 물체를 위에서 내려다본 볼록한 모양. 물체가 실제로 놓인 방향의 모서리를 따라 숨을 자리를 찾는다
    /// (비스듬히 돌린 벽이나 건물 모서리도 면에 붙은 자리가 나온다). 높이와 길, 다른 물체는 게임 쪽(EnemyAI)이 따로 확인한다.
    /// </summary>
    public sealed class CoverShape
    {
        const int MaxPoints = 8;
        /// <summary>면에서 떨어져 서는 거리 (몸 반지름보다 조금 넉넉하게).</summary>
        public const float StandOff = 0.6f;
        /// <summary>숨은 자리에서 쏠 자리까지 걸어 나가는 최대 거리.</summary>
        public const float MaxPeek = 2.2f;
        /// <summary>이보다 가는 것은 몸을 가리지 못한다.</summary>
        public const float MinWidth = 0.55f;
        /// <summary>한 물체에서 나오는 자리 수의 끝.</summary>
        public const int MaxSpots = 6;
        const float Margin = 0.35f;

        readonly Flat[] m_P = new Flat[MaxPoints];
        readonly Flat[] m_Sort = new Flat[MaxPoints];
        readonly Flat[] m_Hull = new Flat[MaxPoints * 2];
        public int Count { get; private set; }
        public Flat this[int i] => m_P[i];

        /// <summary>점들을 감싸는 볼록한 모양으로 정한다 (많으면 앞의 8개까지). 기울어진 상자는 여덟 꼭짓점을 넣으면 된다.</summary>
        public void SetHull(Flat[] pts, int n)
        {
            Count = 0;
            int given = Math.Min(n, MaxPoints);
            n = 0;
            for (int i = 0; i < given; i++)
            {
                // 똑바로 선 상자의 위아래 꼭짓점처럼 겹친 점은 하나만 쓴다
                bool twice = false;
                for (int q = 0; q < n && !twice; q++) twice = Flat.Distance(m_Sort[q], pts[i]) < 0.01f;
                if (twice) continue;
                int j = n++;
                while (j > 0 && (m_Sort[j - 1].X > pts[i].X || (m_Sort[j - 1].X == pts[i].X && m_Sort[j - 1].Z > pts[i].Z))) { m_Sort[j] = m_Sort[j - 1]; j--; }
                m_Sort[j] = pts[i];
            }
            int k = 0;
            for (int i = 0; i < n; i++) k = Push(k, 0, m_Sort[i]);
            int low = k - 1;
            for (int i = n - 2; i >= 0; i--) k = Push(k, low, m_Sort[i]);
            k--; // 처음 점이 끝에 한 번 더 들어 있다
            if (k < 3) return;
            for (int i = 0; i < k; i++) m_P[i] = m_Hull[i];
            Count = k;
        }

        int Push(int k, int low, Flat p)
        {
            // 거의 한 줄인 점은 버린다
            while (k >= low + 2 && Flat.Cross((m_Hull[k - 1] - m_Hull[k - 2]).Unit, p - m_Hull[k - 2]) <= 0.005f) k--;
            m_Hull[k++] = p;
            return k;
        }

        /// <summary>둥근 물체 (바위, 나무): 바깥을 감싸는 팔각형.</summary>
        public void SetRound(Flat c, float radius)
        {
            float r = radius / (float)Math.Cos(Math.PI / MaxPoints);
            for (int i = 0; i < MaxPoints; i++)
            {
                double a = (i + 0.5) * 2.0 * Math.PI / MaxPoints;
                m_P[i] = new Flat(c.X + r * (float)Math.Cos(a), c.Z + r * (float)Math.Sin(a));
            }
            Count = radius > 0.01f ? MaxPoints : 0;
        }

        /// <summary>a 에서 b 로 그은 선을 이 모양이 가로막는지 (한쪽 끝이 안에 있어도 막힌 것).</summary>
        public bool Blocks(Flat a, Flat b)
        {
            if (Count < 3) return false;
            float t0 = 0f, t1 = 1f;
            var d = b - a;
            for (int i = 0; i < Count; i++)
            {
                var n = Normal(i);
                float dist = Flat.Dot(a - m_P[i], n), step = Flat.Dot(d, n);
                if (Math.Abs(step) < 1e-6f) { if (dist >= 0f) return false; continue; }
                float t = -dist / step;
                if (step < 0f) t0 = Math.Max(t0, t); else t1 = Math.Min(t1, t);
                if (t0 >= t1) return false;
            }
            return true;
        }

        /// <summary>i 번째 변의 바깥 방향 (꼭짓점은 반시계 순서).</summary>
        Flat Normal(int i)
        {
            var e = (m_P[(i + 1) % Count] - m_P[i]).Unit;
            return new Flat(e.Z, -e.X);
        }

        /// <summary>상대 쪽에서 본 너비.</summary>
        public float WidthFrom(Flat threat)
        {
            if (Count < 3) return 0f;
            var perp = Perp(threat);
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < Count; i++) { float v = Flat.Dot(m_P[i], perp); lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
            return hi - lo;
        }

        Flat Center
        {
            get
            {
                var c = new Flat(0f, 0f);
                for (int i = 0; i < Count; i++) c += m_P[i];
                return c * (1f / Count);
            }
        }

        Flat Perp(Flat threat) { var away = (Center - threat).Unit; return new Flat(-away.Z, away.X); }

        /// <summary>상대(threat)에게서 가려지는 자리를 찾아 spots 에 넣고 개수를 돌려준다. me 는 내 자리 (긴 벽에서는 가까운 곳도 본다).</summary>
        public int FindSpots(Flat threat, Flat me, CoverSpot[] spots)
        {
            float width = WidthFrom(threat);
            if (Count < 3 || width < MinWidth || Blocks(threat, threat)) return 0;
            int found = 0;
            float margin = Math.Min(Margin, width * 0.35f);
            // 작은 물체: 바로 뒤 한가운데. 양옆 어디로든 나갈 수 있다
            if (width <= 3f)
            {
                var c = Center;
                var away = (c - threat).Unit;
                var perp = new Flat(-away.Z, away.X);
                float lo = float.MaxValue, hi = float.MinValue, back = 0f;
                for (int i = 0; i < Count; i++)
                {
                    var v = m_P[i] - c;
                    float s = Flat.Dot(v, perp);
                    lo = Math.Min(lo, s); hi = Math.Max(hi, s);
                    back = Math.Max(back, Flat.Dot(v, away));
                }
                Add(threat, c + away * (back + StandOff) + perp * ((lo + hi) * 0.5f), perp, true, margin, spots, ref found);
            }
            for (int i = 0; i < Count; i++)
            {
                var a = m_P[i];
                var b = m_P[(i + 1) % Count];
                float len = Flat.Distance(a, b);
                if (len < 1f) continue;
                var n = Normal(i);
                if (Flat.Dot(n, a - threat) <= 0f) continue; // 상대가 보는 면
                var t = (b - a).Unit;
                // 두 모서리 곁: 모서리에서 안으로 들어가며 처음 가려지는 자리. 면을 따라 모서리 밖으로 나가 쏜다
                EndSpot(threat, a + n * StandOff, t, len, margin, spots, ref found);
                EndSpot(threat, b + n * StandOff, t * -1f, len, margin, spots, ref found);
                // 내게서 가장 가까운 자리 (숨기만 하거나, 낮은 벽이면 일어서서 쏜다)
                float along = Math.Max(0.5f, Math.Min(len - 0.5f, Flat.Dot(me - a, t)));
                Add(threat, a + t * along + n * StandOff, t, true, margin, spots, ref found);
            }
            return found;
        }

        void EndSpot(Flat threat, Flat corner, Flat inward, float len, float margin, CoverSpot[] spots, ref int found)
        {
            for (float inset = 0.4f; inset <= len - 0.3f && inset <= 4f; inset += 0.45f)
                if (Add(threat, corner + inward * inset, inward, false, margin, spots, ref found)) return;
        }

        /// <summary>몸 너비만큼 양옆으로 비켜도 가려지는 자리만 넣는다. 이미 있는 자리와 거의 같으면 넣지 않는다.</summary>
        bool Add(Flat threat, Flat p, Flat dir, bool bothWays, float margin, CoverSpot[] spots, ref int found)
        {
            if (!Blocks(threat, p) || !Blocks(threat, p + dir * margin) || !Blocks(threat, p - dir * margin)) return false;
            for (int i = 0; i < found; i++) if (Flat.Distance(spots[i].Pos, p) < 0.5f) return true;
            if (found >= spots.Length || found >= MaxSpots) return true;
            var s = new CoverSpot { Pos = p };
            // 모서리 자리는 모서리 쪽부터 본다
            if (Peek(threat, p, dir * -1f, out var q)) { s.PeekA = q; s.Peeks = 1; }
            if (bothWays && Peek(threat, p, dir, out q)) { if (s.Peeks++ == 0) s.PeekA = q; else s.PeekB = q; }
            spots[found++] = s;
            return true;
        }

        /// <summary>그쪽으로 걸어 나가 상대가 보이기 시작하는 자리. 조금 못 미쳐 멈춰도 보이도록 여유를 둔다.</summary>
        bool Peek(Flat threat, Flat p, Flat dir, out Flat q)
        {
            for (float s = 0.6f; s <= MaxPeek; s += 0.2f)
            {
                q = p + dir * s;
                if (!Blocks(threat, q) && !Blocks(threat, p + dir * (s - Margin))) return true;
            }
            q = p;
            return false;
        }
    }

    /// <summary>값이 작은 것 몇 개만 순서대로 남기는 목록. 물체가 아무리 많아도 뒤의 무거운 확인은 이만큼만 한다.</summary>
    public sealed class BestFew
    {
        readonly int[] m_Id;
        readonly float[] m_Value;
        public int Count { get; private set; }
        public BestFew(int size) { m_Id = new int[size]; m_Value = new float[size]; }
        public void Clear() => Count = 0;
        public int Id(int i) => m_Id[i];
        public float Value(int i) => m_Value[i];

        public void Add(int id, float value)
        {
            int j = Count;
            if (Count == m_Id.Length) { if (value >= m_Value[Count - 1]) return; j--; }
            else Count++;
            for (; j > 0 && m_Value[j - 1] > value; j--) { m_Id[j] = m_Id[j - 1]; m_Value[j] = m_Value[j - 1]; }
            m_Id[j] = id;
            m_Value[j] = value;
        }
    }
}
