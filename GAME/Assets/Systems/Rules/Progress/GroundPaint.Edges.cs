using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 땅과 땅이 만나는 곳: 포장과 풀밭 사이의 들쑥날쑥한 흙 띠와 넘어온 풀, 부서진 가장자리, 끊긴 길의 끝, 흙길의 어귀, 모퉁이의 둥근 보도.
    /// 설계도의 네모는 그대로 두고 그 변 위에 선만 다시 긋는다. 선은 세계 좌표의 잡음에서 나오므로 칸이 나뉘어도 이어진다.
    /// </summary>
    public sealed partial class GroundPaint
    {
        /// <summary>풀 띠의 높이. 길의 흔적(ScarPaint.BareY)보다 낮고, 금과 팬 곳보다 높다. 두 변이 만나는 모서리에서 번쩍이지 않게 방향마다 조금 달리한다.</summary>
        public const float FringeY = 0.05135f, FringeTop = FringeY + 0.0003f;
        /// <summary>띠가 안으로 파고드는 가장 깊은 거리 (m).</summary>
        public const float FringeDeep = 0.95f;
        const float EdgeStep = 0.4f, MouthY = 0.0495f, CapY = 0.0575f;

        /// <summary>길이나 포장의 네 변 가운데 하나. 안쪽은 Edge 에서 -Side 쪽이다.</summary>
        readonly struct Rim
        {
            public readonly bool X;
            public readonly float S0, S1, Edge, Side, Deep;
            public readonly int Index, Salt;
            /// <summary>동네에서는 보도가 붙는 큰길의 긴 변인지.</summary>
            public readonly bool Walks;
            public readonly Top On;
            public Rim(PlanRoad r, int index, int side, Top on)
            {
                X = side < 2; On = on; Index = index; Side = side % 2 == 0 ? -1f : 1f;
                S0 = X ? r.X0 : r.Z0; S1 = X ? r.X1 : r.Z1; Edge = side == 0 ? r.Z0 : side == 1 ? r.Z1 : side == 2 ? r.X0 : r.X1;
                float wide = X ? r.Z1 - r.Z0 : r.X1 - r.X0;
                Deep = Math.Min(on == Top.Paved ? 0.95f : on == Top.Dirt ? 0.7f : 0.5f, wide * 0.17f);
                Walks = on == Top.Asphalt && Main(r) && X == r.X1 - r.X0 > r.Z1 - r.Z0;
                Salt = 9000 + (int)Math.Round(Edge * 4f) * 2 + (X ? 1 : 0);
            }
            /// <summary>변을 따라 s, 변에서 바깥으로 u 인 자리.</summary>
            public void At(float s, float u, out float x, out float z) { float e = Edge + Side * u; x = X ? s : e; z = X ? e : s; }
        }

        /// <summary>이 칸에 걸리는 변들. 보도가 붙는 변은 뺀다.</summary>
        IEnumerable<Rim> Rims()
        {
            for (int n = 0; n < m_Plan.Roads.Count + m_Plan.Paved.Count; n++)
            {
                bool road = n < m_Plan.Roads.Count;
                var r = road ? m_Plan.Roads[n] : m_Plan.Paved[n - m_Plan.Roads.Count];
                if (r.X0 - 2f > m_X1 || r.X1 + 2f < m_X0 || r.Z0 - 2f > m_Z1 || r.Z1 + 2f < m_Z0) continue;
                var on = road ? KindOf(r) : Top.Paved;
                // 눈밭의 찻길과 오솔길에는 눈 둔덕(RaidWorld.SnowBank)이 있다
                if (m_Snow && (on == Top.Asphalt || on == Top.Slab)) continue;
                for (int e = 0; e < 4; e++)
                {
                    var rim = new Rim(r, road ? n : ~(n - m_Plan.Roads.Count), e, on);
                    if (rim.Edge < (rim.X ? m_Z0 : m_X0) - 1f || rim.Edge > (rim.X ? m_Z1 : m_X1) + 1f) continue;
                    // 꺾여 이어지는 길의 짧은 변에는 이어진 길의 보도가 붙는다
                    if (on == Top.Asphalt && rim.X != r.X1 - r.X0 > r.Z1 - r.Z0 && Main(r) && Joined(n, rim)) continue;
                    // 끊긴 길의 끝은 Stub 와 Apron 이 맡는다
                    if (on == Top.Asphalt && Ends(n, rim)) continue;
                    yield return rim;
                }
            }
        }

        bool Ends(int road, in Rim r)
        {
            if (m_TailList == null) FindTails();
            foreach (var t in m_TailList) if (t.Id == road * 2 + (r.Side > 0f ? 1 : 0) && t.X != r.X) return true;
            return false;
        }
        bool Joined(int self, in Rim r)
        {
            r.At((r.S0 + r.S1) * 0.5f, -1f, out float x, out float z);
            if (!Town(Zone(x, z))) return false;
            for (int i = 0; i < m_Plan.Roads.Count; i++) if (i != self && Main(m_Plan.Roads[i]) && m_Plan.Roads[i].Contains(x, z, 0f)) return true;
            return false;
        }

        /// <summary>변의 그 자리가 이 네모의 것이고 바로 바깥이 맨땅인지.</summary>
        bool Meets(in Rim r, float s)
        {
            if (s < r.S0 || s > r.S1) return false;
            r.At(s, -0.12f, out float x, out float z);
            if (TopAt(x, z) != r.On || r.Walks && Town(Zone(x, z))) return false;
            if (r.Index >= 0 ? RoadAt(x, z) != r.Index : FirstPaved(x, z) != ~r.Index) return false;
            r.At(s, 0.3f, out x, out z);
            if (TopAt(x, z) != Top.Bare) return false;
            r.At(s, 0.02f, out x, out z);
            return TopAt(x, z) == Top.Bare;
        }
        int FirstPaved(float x, float z)
        {
            // 지도 안에서 포장인 자리만 묻는다 (Meets)
            var p = PatchAt(x, z, out _);
            for (int i = 0; i < p.Flats.Length; i++) if (p.Flats[i].Contains(x, z, 0f)) return p.FlatsAt[i];
            return -1;
        }

        /// <summary>변을 따라 s 인 자리에서 풀과 흙이 안으로 파고든 깊이. 큰 굽이와 작은 결을 섞고, 바깥 모서리는 둥글게 깎는다.</summary>
        float Bite(Rim r, float s)
        {
            float k = 0.44f + 0.44f * Wave(r.Salt, s * 0.27f) + 0.26f * Wave(r.Salt + 3, s * 0.93f) + 0.18f * Wave(r.Salt + 7, s * 2.4f);
            float deep = Math.Max(0.05f, k * r.Deep);
            void Round(float end, float dir)
            {
                float d = Math.Abs(s - end);
                if (d > 1.2f) return;
                r.At(end + dir * 0.3f, -0.3f, out float x, out float z);
                if (TopAt(x, z) == Top.Bare) deep += (1f - d / 1.2f) * (1f - d / 1.2f) * r.Deep;
            }
            Round(r.S0, -1f); Round(r.S1, 1f);
            return Math.Min(deep, FringeDeep);
        }

        /// <summary>n 번째 길(길 다음은 넓은 포장)의 한 변이 맨땅과 만나는 자리들의 파고든 깊이 (검사에서 선의 모양을 잰다).</summary>
        public List<float> Bites(int n, int side)
        {
            bool road = n < m_Plan.Roads.Count; var q = road ? m_Plan.Roads[n] : m_Plan.Paved[n - m_Plan.Roads.Count];
            var r = new Rim(q, road ? n : ~(n - m_Plan.Roads.Count), side, road ? KindOf(q) : Top.Paved); var l = new List<float>();
            for (float s = r.S0; s < r.S1; s += EdgeStep) if (Meets(r, s)) l.Add(Bite(r, s));
            return l;
        }

        /// <summary>눈금 k 의 자리. 간격이 고르지 않아 이가 줄지어 보이지 않는다.</summary>
        float Station(in Rim r, int k) => Math.Min(r.S1, Math.Max(r.S0, (k + 0.3f * (Hash01(r.Salt, k, 61) * 2f - 1f)) * EdgeStep));

        /// <summary>그 변이 포장·아스팔트·보도 없는 길과 맨땅의 경계인 자리에서, 이 칸에 드는 토막마다 부른다.</summary>
        IEnumerable<int> Bits(Rim r)
        {
            float lo = Math.Max(r.S0, r.X ? m_X0 : m_Z0), hi = Math.Min(r.S1, r.X ? m_X1 : m_Z1);
            for (int k = Floor(lo / EdgeStep) - 1; k <= Floor(hi / EdgeStep) + 1; k++)
            {
                float a = Station(r, k), b = Station(r, k + 1);
                if (b - a < 0.02f) continue;
                r.At((a + b) * 0.5f, 0f, out float x, out float z);
                if (Mine(x, z) && Meets(r, (a + b) * 0.5f)) yield return k;
            }
        }

        /// <summary>
        /// 한 칸의 풀과 흙 띠. 땅 빛깔을 칠하는 그물(풀밭 겉면)에 함께 담으므로 그리는 횟수가 늘지 않는다.
        /// 바깥 끝은 땅속으로 비스듬히 들어가 네모의 곧은 옆면을 가리고, 안쪽 끝의 흙이 포장 위에 들쑥날쑥한 선을 낸다.
        /// </summary>
        public IEnumerable<int> Fringe(IGroundPen pen, float x0, float z0, float x1, float z1)
        {
            m_Pen = pen; m_X0 = x0; m_Z0 = z0; m_X1 = x1; m_Z1 = z1; m_S = GroundSurf.Grass;
            foreach (var r in Rims())
            {
                int last = int.MinValue, row = 0;
                float y = r.X ? FringeY : FringeTop;
                foreach (int k in Bits(r))
                {
                    int from = last == k ? row : Cross(r, k, y, true);
                    row = Cross(r, k + 1, y, !(Station(r, k + 2) - Station(r, k + 1) > 0.02f && Meets(r, (Station(r, k + 1) + Station(r, k + 2)) * 0.5f)));
                    last = k + 1;
                    for (int q = 0; q < 3; q++)
                    {
                        // 줄마다 바깥에서 안으로 번호가 는다
                        Weave(from + q, row + q, r.X == r.Side > 0f);
                    }
                }
                yield return 1;
            }
            foreach (var m in Mouths()) { Flare(m); yield return 2; }
            foreach (var t in Tails()) { Apron(t); yield return 2; }
        }

        /// <summary>띠를 가로지르는 꼭짓점 넷. 경계가 끝나는 자리(tip)에서는 이웃한 벽이나 길을 덮지 않게 오므린다.</summary>
        int Cross(in Rim r, int k, float y, bool tip)
        {
            float s = Station(r, k), deep = Bite(r, s);
            // 네모의 모서리에서는 오므리지 않는다: 두 변의 띠가 만나 둥근 모서리가 된다
            if (tip && s > r.S0 + 0.01f && s < r.S1 - 0.01f) deep = Math.Min(deep, 0.06f);
            float bare = Clamp(0.5f + 0.7f * Wave(r.Salt + 11, s * 0.55f)), band = deep * Mix(0.25f, 0.75f, Hash01(r.Salt, k, 62));
            Tint grass = m_Snow ? s_Snow * 0.96f : m_C.Grass, soil = m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.55f) : r.On == Top.Dirt ? m_C.Dirt : m_C.Dirt * 0.82f;
            r.At(s, 0.28f + 0.14f * bare, out float ax, out float az); r.At(s, 0.03f, out float bx, out float bz);
            r.At(s, band - deep, out float cx, out float cz); r.At(s, -deep, out float dx, out float dz);
            int i = m_Pen.Vert(m_S, ax, 0.0125f, az, 0f, 1f, 0f, grass, 1f);
            m_Pen.Vert(m_S, bx, y, bz, 0f, 1f, 0f, Tint.Mix(grass, soil, bare * 0.55f), 1f);
            m_Pen.Vert(m_S, cx, y, cz, 0f, 1f, 0f, Tint.Mix(grass, soil, 0.35f + bare * 0.5f), 0.9f);
            m_Pen.Vert(m_S, dx, y, dz, 0f, 1f, 0f, soil, 0.6f);
            return i;
        }

        /// <summary>이 칸에서 벌써 그물이 있는 겉면을 고른다. 부스러기 몇 개 때문에 그리는 횟수가 늘지 않게 한다. 하나도 없으면 거짓.</summary>
        bool Take(GroundSurf want)
        {
            if (!m_Used.Has(want)) want = m_Used.Has(GroundSurf.Concrete) ? GroundSurf.Concrete : m_Used.Has(GroundSurf.Asphalt) ? GroundSurf.Asphalt : GroundSurf.Dirt;
            m_S = want;
            return m_Used.Has(want);
        }
        readonly UsedPen m_Used = new UsedPen();

        /// <summary>어느 겉면에 그렸는지 적어 두며 그대로 넘기는 펜.</summary>
        sealed class UsedPen : IGroundPen
        {
            IGroundPen m_To; int m_Mask;
            public UsedPen Over(IGroundPen to) { m_To = to; m_Mask = 0; return this; }
            public bool Has(GroundSurf s) => (m_Mask >> (int)s & 1) != 0;
            public int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex) => m_To.Vert(s, x, y, z, nx, ny, nz, c, tex);
            public void Face(GroundSurf s, int a, int b, int c) { m_Mask |= 1 << (int)s; m_To.Face(s, a, b, c); }
        }

        /// <summary>경계의 부스러기: 깨져 나간 돌, 벌어진 틈, 넘어온 풀 포기. 그리고 길 끝과 어귀와 모퉁이.</summary>
        IEnumerable<int> Borders()
        {
            foreach (var r in Rims())
            {
                if (r.On != Top.Dirt)
                    foreach (int k in Bits(r))
                    {
                        Seed(r.Salt, k, 63);
                        float roll = Next(), s = Station(r, k) + F(0f, EdgeStep), deep = Bite(r, s);
                        bool tar = r.On == Top.Asphalt;
                        if (roll < 0.26f)
                        {
                            // 띠의 흙에 박힌 깨진 판 조각
                            if (!Take(tar ? GroundSurf.Asphalt : GroundSurf.Concrete)) continue;
                            r.At(s, F(-deep, -deep * 0.35f), out float x, out float z);
                            Shard(x, z, FringeTop - 0.0002f, F(0.09f, 0.21f), (tar ? m_C.Asphalt : m_C.Pier) * F(0.8f, 1.05f));
                        }
                        else if (roll < 0.36f && deep > 0.15f)
                        {
                            // 띠에서 안으로 벌어져 들어간 틈: 밖이 넓고 안으로 좁아진다
                            if (!Take(tar ? GroundSurf.Asphalt : GroundSurf.Concrete)) continue;
                            float run = F(0.25f, 0.6f), lean = F(-0.2f, 0.2f);
                            r.At(s, 0.02f - deep, out float ax, out float az); r.At(s + lean, -deep - run, out float bx, out float bz);
                            if (TopAt(bx, bz) == r.On) Bar(ax, az, bx, bz, F(0.07f, 0.13f), 0.02f, CrackY + 0.0006f, m_C.Dirt * 0.62f, m_C.Dirt * 0.5f, 0.3f);
                        }
                        else if (roll < 0.66f)
                        {
                            if (!Take(tar ? GroundSurf.Asphalt : GroundSurf.Concrete)) continue;
                            r.At(s, F(-deep, 0.1f), out float x, out float z);
                            Sprout(x, z, 0.045f, N(3, 6), F(0.1f, 0.24f));
                        }
                    }
                yield return 1;
            }
            foreach (var m in Mouths()) { Spill(m); yield return 2; }
            foreach (var t in Tails()) { Stub(t); yield return 2; }
            foreach (var c in Corners()) Elbow(c);
        }

        /// <summary>납작한 조각 하나: 기운 윗면과 밖에서 보이는 짧은 옆면.</summary>
        void Shard(float x, float z, float y, float r, Tint c)
        {
            float yaw = F(0f, 6.28f), lift = F(0.012f, 0.03f);
            var px = new float[5]; var pz = new float[5]; var py = new float[5];
            for (int i = 0; i < 5; i++) { float a = yaw + i * 1.2566f, k = r * F(0.65f, 1.15f); px[i] = x + Cos(a) * k; pz[i] = z + Sin(a) * k * 0.8f; py[i] = y + lift * (0.6f + 0.4f * Cos(a - yaw)); }
            int t = V(px[0], py[0], pz[0], c, 1f);
            for (int i = 1; i < 5; i++) V(px[i], py[i], pz[i], c, 1f);
            for (int i = 2; i < 5; i++) m_Pen.Face(m_S, t, t + i, t + i - 1);
            var dark = c * 0.55f;
            // 남쪽(카메라 쪽)의 옆면만: 반대쪽은 보이지 않는다
            for (int i = 0; i < 5; i++)
            {
                int n = (i + 1) % 5;
                if ((pz[i] + pz[n]) * 0.5f > z) continue;
                int b = V(px[i], py[i], pz[i], dark, 0.4f);
                V(px[n], py[n], pz[n], dark, 0.4f); V(px[n], y - 0.004f, pz[n], dark, 0.4f); V(px[i], y - 0.004f, pz[i], dark, 0.4f);
                m_Pen.Face(m_S, b, b + 1, b + 2); m_Pen.Face(m_S, b, b + 2, b + 3);
            }
        }

        // ── 흙길의 어귀 ─────────────────────────────

        /// <summary>흙길이 단단한 바닥과 만나는 곳. S 는 만나는 자리, Dir 은 단단한 쪽.</summary>
        struct Mouth { public bool X; public float S, Dir, U0, U1; public Top On; public int Id; public void At(float s, float u, out float x, out float z) { x = X ? S + Dir * s : u; z = X ? u : S + Dir * s; } }
        List<Mouth> m_MouthList;

        IEnumerable<Mouth> Mouths()
        {
            if (m_MouthList == null) FindMouths();
            foreach (var m in m_MouthList) { m.At(0f, (m.U0 + m.U1) * 0.5f, out float x, out float z); if (Mine(x, z)) yield return m; }
        }

        static bool Hard(Top k) => k == Top.Asphalt || k == Top.Paved || k == Top.Slab;

        /// <summary>단단한 길이 흙길을 가로지르는 곳의 양쪽 어귀.</summary>
        void Crossed(int i)
        {
            var w = new Way(m_Plan.Roads[i]);
            if (w.Wide < 1.6f || w.Wide > 11f) return;
            Top K(float s) { w.At(s, w.Mid, out float x, out float z); return TopAt(x, z); }
            bool Own(float s) { w.At(s, w.Mid, out float x, out float z); return RoadAt(x, z) == i && TopAt(x, z) == Top.Dirt; }
            const float Step = 0.5f;
            for (float s = w.S0 + 0.6f; s + Step < w.S1 - 0.6f; s += Step)
            {
                bool was = Own(s), now = Own(s + Step);
                var on = K(was ? s + Step : s);
                if (was == now || !Hard(on)) continue;
                float a = s, b = s + Step;
                for (int q = 0; q < 8; q++) { float m = (a + b) * 0.5f; if (Own(m) == was) a = m; else b = m; }
                var mouth = new Mouth { X = w.X, S = (a + b) * 0.5f, Dir = now ? -1f : 1f, U0 = w.U0, U1 = w.U1, On = on, Id = m_MouthList.Count };
                bool whole = true;   // 너비 전체가 그 바닥에 닿아야 흙이 엉뚱한 데 얹히지 않는다
                foreach (float u in new[] { w.U0 + 0.1f, w.U1 - 0.1f }) { mouth.At(0.8f, u, out float x, out float z); whole &= TopAt(x, z) == on; }
                if (whole) m_MouthList.Add(mouth);
            }
        }

        /// <summary>흙길과 흙마당의 네 변에서 단단한 바닥과 맞닿은 구간을 찾는다. 긴 구간은 나눠 어귀 여러 개로 본다.</summary>
        void FindMouths()
        {
            const float Step = 0.5f, Longest = 11f;
            m_MouthList = new List<Mouth>();
            for (int i = 0; i < m_Plan.Roads.Count; i++)
            {
                if (!m_Plan.Roads[i].Dirt) continue;
                Crossed(i);
                for (int e = 0; e < 4; e++)
                {
                    var r = new Rim(m_Plan.Roads[i], i, e, Top.Dirt);
                    Top K(float s)
                    {
                        if (s > r.S1) return Top.Other;
                        r.At(s, -0.3f, out float x, out float z);
                        if (TopAt(x, z) != Top.Dirt || RoadAt(x, z) != i) return Top.Other;
                        r.At(s, 0.9f, out x, out z); var far = TopAt(x, z);
                        r.At(s, 0.05f, out x, out z);
                        return Hard(far) && TopAt(x, z) == far ? far : Top.Other;
                    }
                    var on = Top.Other; float from = 0f;
                    for (float s = r.S0 + 0.05f; ; s += Step)
                    {
                        var k = K(s);
                        if (k != on)
                        {
                            float to = s - Step;
                            if (on != Top.Other && to - from >= 1.5f)
                            {
                                int parts = Math.Max(1, (int)Math.Ceiling((to - from) / Longest));
                                for (int n = 0; n < parts; n++) m_MouthList.Add(new Mouth { X = !r.X, S = r.Edge, Dir = r.Side, U0 = Mix(from, to, n / (float)parts), U1 = Mix(from, to, (n + 1f) / parts), On = on, Id = m_MouthList.Count });
                            }
                            on = k; from = s;
                        }
                        if (s > r.S1) break;
                    }
                }
            }
        }

        /// <summary>어귀의 양옆: 바퀴가 깎아 돌아 벌어진 흙.</summary>
        void Flare(Mouth m)
        {
            var soil = m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.5f) : m_C.Dirt; var grass = m_Snow ? s_Snow * 0.96f : m_C.Grass;
            foreach (float side in new[] { -1f, 1f })
            {
                float edge = side < 0f ? m.U0 : m.U1, size = 1.1f + 0.7f * Hash01(m.Id, side > 0f ? 1 : 0, 64);
                m.At(-0.3f, edge + side * 0.5f, out float x, out float z);
                if (TopAt(x, z) != Top.Bare) continue;
                m.At(-size, edge + side * size * 0.6f, out x, out z);
                if (TopAt(x, z) != Top.Bare) continue;
                // 흙길의 변, 만나는 변, 그 사이의 오목한 활
                const int Steps = 5;
                m.At(0.05f, edge - side * 0.05f, out float cx, out float cz);
                int c = m_Pen.Vert(m_S, cx, 0.0462f, cz, 0f, 1f, 0f, soil, 0.7f);
                for (int k = 0; k <= Steps; k++)
                {
                    float t = k / (float)Steps, bend = 1f - 0.27f * Sin(t * 3.1416f) + 0.12f * (Hash01(m.Id, k, 65) - 0.5f);
                    m.At(0.05f - size * (1f - t) * bend, edge + side * size * t * bend, out float px, out float pz);
                    m_Pen.Vert(m_S, px, 0.0462f, pz, 0f, 1f, 0f, Tint.Mix(soil, grass, 0.65f), 0.9f);
                }
                bool up = m.X == m.Dir * side > 0f;
                for (int k = 1; k <= Steps; k++) { if (up) m_Pen.Face(m_S, c, c + k, c + k + 1); else m_Pen.Face(m_S, c, c + k + 1, c + k); }
            }
        }

        Tint BaseOf(Top k) => k == Top.Asphalt ? m_C.Asphalt : m_C.Pier;

        /// <summary>바퀴에 끌려 나온 흙과 흩어진 자갈: 어귀를 가로지르는 들쑥날쑥한 흙과, 앞으로 옅어지는 두 줄.</summary>
        void Spill(Mouth m)
        {
            Seed(m.Id, 5, 66);
            if (!Take(m.On == Top.Asphalt ? GroundSurf.Asphalt : GroundSurf.Concrete)) return;
            var floor = BaseOf(m.On); var soil = Tint.Mix(m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.5f) : m_C.Dirt, floor, 0.12f);
            float wide = m.U1 - m.U0, mid = (m.U0 + m.U1) * 0.5f;
            bool On(float s, float u) { m.At(s, u, out float x, out float z); return TopAt(x, z) == m.On; }
            int n = Math.Max(3, (int)(wide / 0.6f));
            float y = MouthY + (m.X ? 0f : 0.0002f);
            int row = -1;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = m.U0 + wide * t, body = Sin(Mix(0.35f, 2.79f, t)), far = (0.5f + 1.1f * Next()) * body;
                while (far > 0.25f && !On(far + 0.1f, u)) far *= 0.7f;
                m.At(-0.06f, u, out float ax, out float az); m.At(far * 0.45f, u + F(-0.08f, 0.08f), out float bx, out float bz); m.At(far, u, out float cx, out float cz);
                int v = V(ax, y, az, soil, 0.8f); V(bx, y, bz, Tint.Mix(soil, floor, 0.3f), 0.8f); V(cx, y, cz, floor, 1f);
                if (row >= 0)
                    for (int q = 0; q < 2; q++)
                    { Weave(row + q, v + q, m.X == m.Dir > 0f); }
                row = v;
            }
            float gauge = Math.Min(0.85f, wide * 0.3f);
            if (m.On == Top.Asphalt)
                foreach (float side in new[] { -1f, 1f })
                {
                    float s = 0.3f, u = mid + side * gauge, bend = F(-0.12f, 0.12f);
                    for (int i = 0; i < 4; i++)
                    {
                        float len = F(0.7f, 1.1f), nu = u + bend * (i + 1), h = 0.2f;
                        if (!On(s + len + 0.15f, nu - 0.3f) || !On(s + len + 0.15f, nu + 0.3f)) break;
                        Tint c0 = Tint.Mix(floor, soil, 0.7f - i * 0.17f), c1 = Tint.Mix(floor, soil, 0.53f - i * 0.17f);
                        m.At(s, u, out float ax, out float az); m.At(s + len, nu, out float bx, out float bz);
                        foreach (float q in new[] { -h, h })
                        {
                            m.At(s, u + q, out float cx, out float cz); m.At(s + len, nu + q, out float dx, out float dz);
                            Quad(ax, az, bx, bz, dx, dz, cx, cz, y + 0.0004f, c0, c1, floor, floor, 0.9f);
                        }
                        s += len; u = nu;
                    }
                }
            else
                // 돌바닥에는 바탕빛이 고르지 않아 띠 대신 떨어진 흙덩이로 잇는다
                for (int i = N(3, 7); i > 0; i--)
                {
                    float s = F(0.6f, 2.4f), u = mid + (C(0.5f) ? 1f : -1f) * gauge + F(-0.25f, 0.25f), size = F(0.07f, 0.2f);
                    if (!On(s + size, u - size) || !On(s + size, u + size)) continue;
                    m.At(s, u, out float x, out float z);
                    Spot(x, z, size * 1.3f, size * 0.8f, F(0f, 3.14f), 6, 0.3f, y + 0.0004f, soil * F(0.85f, 1f), 0.8f);
                }
            for (int i = N(7, 13); i > 0; i--)
            {
                float s = F(-0.5f, 2.2f), u = mid + F(-0.6f, 0.6f) * wide;
                m.At(s, u, out float x, out float z);
                var k = TopAt(x, z);
                if (k == m.On || k == Top.Dirt) Pebble(x, z, 0.046f, F(0.05f, 0.12f), s_Grit * F(0.8f, 1.1f));
            }
        }

        // ── 끊긴 길의 끝 ─────────────────────────────

        /// <summary>풀밭에서 끝나는 찻길. S 는 끝, Dir 은 길이 이어졌을 쪽.</summary>
        struct Tail { public bool X; public float S, Dir, U0, U1; public int Id; public void At(float s, float u, out float x, out float z) { x = X ? S + Dir * s : u; z = X ? u : S + Dir * s; } }
        List<Tail> m_TailList;
        List<Elb> m_ElbowList;

        IEnumerable<Tail> Tails()
        {
            if (m_TailList == null) FindTails();
            foreach (var t in m_TailList) { t.At(0f, (t.U0 + t.U1) * 0.5f, out float x, out float z); if (Mine(x, z)) yield return t; }
        }

        /// <summary>끝나는 까닭을 보여 줄 길 끝의 수 (검사에서 센다).</summary>
        public int TailCount { get { if (m_TailList == null) FindTails(); return m_TailList.Count; } }
        public int MouthCount { get { if (m_MouthList == null) FindMouths(); return m_MouthList.Count; } }
        public int ElbowCount { get { if (m_TailList == null) FindTails(); return m_ElbowList.Count; } }
        /// <summary>n 번째 길 끝, 어귀, 모퉁이의 자리.</summary>
        public (float x, float z) TailAt(int n) { var t = m_TailList[n]; t.At(0f, (t.U0 + t.U1) * 0.5f, out float x, out float z); return (x, z); }
        public (float x, float z) MouthAt(int n) { var t = m_MouthList[n]; t.At(0f, (t.U0 + t.U1) * 0.5f, out float x, out float z); return (x, z); }
        public (float x, float z) ElbowAt(int n) => (m_ElbowList[n].PX, m_ElbowList[n].PZ);

        void FindTails()
        {
            m_TailList = new List<Tail>(); m_ElbowList = new List<Elb>();
            for (int i = 0; i < m_Plan.Roads.Count; i++)
            {
                var r = m_Plan.Roads[i]; var w = new Way(r);
                if (!r.Asphalt || r.Dirt || w.Wide < 3.5f || w.Wide > 14f || w.S1 - w.S0 < w.Wide * 2f) continue;
                foreach (float dir in new[] { -1f, 1f })
                {
                    var t = new Tail { X = w.X, S = dir < 0f ? w.S0 : w.S1, Dir = dir, U0 = w.U0, U1 = w.U1, Id = i * 2 + (dir > 0f ? 1 : 0) };
                    int bare = 0;
                    for (int k = 0; k < 5; k++) { t.At(0.6f, w.U0 + w.Wide * (k + 0.5f) / 5f, out float x, out float z); if (TopAt(x, z) == Top.Bare) bare++; }
                    t.At(-1.5f, w.Mid, out float ix, out float iz);
                    // 다른 찻길이 곁에서 가로지르면 끊긴 길이 아니라 모퉁이다
                    bool joined = false;
                    for (int k = 0; k < m_Plan.Roads.Count && !joined; k++) joined = k != i && m_Plan.Roads[k].Asphalt && !m_Plan.Roads[k].Dirt && m_Plan.Roads[k].Contains(ix, iz, 1.5f);
                    if (bare >= 4 && !joined && TopAt(ix, iz) == Top.Asphalt) m_TailList.Add(t);
                    if (!Main(r)) continue;
                    // 두 길이 만나 꺾이는 바깥 모서리: 양쪽 보도 사이가 네모로 비어 있다
                    if (!w.X) continue;
                    for (int k = 0; k < m_Plan.Roads.Count; k++)
                    {
                        var q = m_Plan.Roads[k]; var v = new Way(q);
                        if (k == i || v.X || !Main(q)) continue;
                        foreach (float across in new[] { -1f, 1f })
                            foreach (float along in new[] { -1f, 1f })
                            {
                                float px = across < 0f ? v.U0 : v.U1, pz = along < 0f ? w.U0 : w.U1;
                                float ex = across < 0f ? w.S0 : w.S1, ez = along < 0f ? v.S0 : v.S1;
                                if (dir != across || Math.Abs(px - ex) > 0.3f || Math.Abs(pz - ez) > 0.3f || !Town(Zone(px, pz))) continue;
                                bool open = true;
                                for (int c = 0; c < 4; c++) open &= TopAt(px + across * (c % 2 == 0 ? 0.3f : 1.5f), pz + along * (c < 2 ? 0.3f : 1.5f)) is Top.Bare or Top.Paved;
                                if (open) m_ElbowList.Add(new Elb { PX = px, PZ = pz, DX = across, DZ = along });
                            }
                    }
                }
            }
        }

        /// <summary>길 끝의 바깥으로 쓸려 나가 풀밭에 스며드는 흙.</summary>
        void Apron(Tail t)
        {
            float wide = t.U1 - t.U0; int n = Math.Max(4, (int)(wide / 0.7f)), row = -1;
            Tint soil = m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.6f) : m_C.Dirt * 0.86f, grass = m_Snow ? s_Snow * 0.96f : m_C.Grass;
            for (int i = 0; i <= n; i++)
            {
                float u = t.U0 + wide * i / n, far = (0.5f + 1.3f * Hash01(t.Id, i, 69)) * (0.35f + 0.65f * Sin(3.1416f * i / n));
                t.At(far, u, out float x, out float z); if (TopAt(x, z) != Top.Bare) far = 0.3f;
                t.At(0.03f, u, out float ax, out float az); t.At(far * 0.5f, u, out float bx, out float bz); t.At(far, u, out float cx, out float cz);
                int v = m_Pen.Vert(m_S, ax, 0.0462f, az, 0f, 1f, 0f, soil, 0.7f);
                m_Pen.Vert(m_S, bx, 0.0462f, bz, 0f, 1f, 0f, Tint.Mix(soil, grass, 0.25f), 0.8f); m_Pen.Vert(m_S, cx, 0.0165f, cz, 0f, 1f, 0f, grass, 1f);
                if (row >= 0) for (int q = 0; q < 2; q++) Weave(row + q, v + q, t.X == t.Dir > 0f);
                row = v;
            }
        }

        /// <summary>나란한 두 줄의 꼭짓점 a, a+1 과 b, b+1 을 잇는 네모.</summary>
        void Weave(int a, int b, bool up)
        {
            if (up) { m_Pen.Face(m_S, a, b, b + 1); m_Pen.Face(m_S, a, b + 1, a + 1); }
            else { m_Pen.Face(m_S, a, b + 1, b); m_Pen.Face(m_S, a, a + 1, b + 1); }
        }

        /// <summary>부서진 길 끝: 덮은 흙, 떨어져 나간 아스팔트 조각, 길을 막은 낮은 말뚝.</summary>
        void Stub(Tail t)
        {
            Seed(t.Id, 9, 67);
            if (!Take(GroundSurf.Asphalt)) return;
            float wide = t.U1 - t.U0;
            bool On(float s, float u) { t.At(s, u, out float x, out float z); return TopAt(x, z) == Top.Asphalt; }
            var soil = m_Snow ? Tint.Mix(m_C.Dirt, s_Snow, 0.6f) : m_C.Dirt * 0.86f;
            // 끝에서 길 안으로 옅어지는 흙: 들쑥날쑥한 혀
            int n = Math.Max(4, (int)(wide / 0.55f)), row = -1;
            float y = MouthY + (t.X ? 0f : 0.0002f);
            for (int i = 0; i <= n; i++)
            {
                float u = t.U0 + wide * i / n, far = 0.9f + 0.7f * Wave(t.Id + 8100, u * 0.5f) + F(0f, 0.7f);
                while (far > 0.25f && !On(-far - 0.1f, Math.Min(t.U1 - 0.05f, Math.Max(t.U0 + 0.05f, u)))) far *= 0.7f;
                t.At(0f, u, out float ax, out float az); t.At(-far * 0.5f, u, out float bx, out float bz); t.At(-far, u, out float cx, out float cz);
                int v = V(ax, y, az, soil, 0.7f); V(bx, y, bz, Tint.Mix(soil, m_C.Asphalt, 0.2f), 0.7f); V(cx, y, cz, m_C.Asphalt, 1f);
                if (row >= 0)
                    for (int q = 0; q < 2; q++)
                    { Weave(row + q, v + q, t.X == t.Dir < 0f); }
                row = v;
            }
            for (int i = (int)(wide * 1.6f); i > 0; i--)
            {
                float s = F(-1f, 0.9f), u = F(t.U0 + 0.2f, t.U1 - 0.2f);
                t.At(s, u, out float x, out float z);
                var k = TopAt(x, z);
                if (k == Top.Asphalt) Shard(x, z, 0.0505f, F(0.1f, 0.3f), m_C.Asphalt * F(0.85f, 1.2f));
                else if (k == Top.Bare) Shard(x, z, 0.03f, F(0.12f, 0.34f), m_C.Asphalt * F(0.85f, 1.2f));
            }
            for (int i = 2; i > 0; i--) { float u = F(t.U0 + 0.6f, t.U1 - 0.6f); t.At(-1.2f, u, out float x, out float z); if (On(-1.2f, u)) Crack(x, z, t.X ? (t.Dir > 0f ? 3.14f : 0f) + F(-0.5f, 0.5f) : (t.Dir > 0f ? -1.57f : 1.57f) + F(-0.5f, 0.5f), N(3, 6), 0.45f, 0.06f, CrackY, m_C.Asphalt * 0.5f, Top.Asphalt, 0.3f); }
            // 탈출 지점과 물건 곁에는 말뚝을 세우지 않는다
            Take(GroundSurf.Concrete);
            int posts = Math.Max(2, (int)(wide / 1.5f));
            for (int i = 0; i < posts; i++)
            {
                float u = t.U0 + wide * (i + 0.5f) / posts;
                t.At(-0.45f, u, out float x, out float z);
                if (C(0.12f) || NearExit(x, z, 1f) || m_Plan.HitsItem(x, z, 0.35f) || TopAt(x, z) != Top.Asphalt) continue;
                Post(x, z, 0.07f, F(0.46f, 0.54f), F(-0.05f, 0.05f), F(-0.05f, 0.05f));
            }
        }

        /// <summary>무릎 높이의 네모 말뚝. 흰 띠를 두르고 머리가 조금 뾰족하다. 가늘고 낮아 엄폐물로 보이지 않는다.</summary>
        void Post(float x, float z, float half, float h, float lx, float lz)
        {
            var body = m_C.Concrete * 0.72f; var band = new Tint(0.78f, 0.74f, 0.62f);
            float[] ys = { 0.03f, h * 0.62f, h * 0.62f, h * 0.84f, h * 0.84f, h };
            for (int s = 0; s < 4; s++)
            {
                float nx = s == 0 ? 1f : s == 2 ? -1f : 0f, nz = s == 1 ? 1f : s == 3 ? -1f : 0f;
                for (int k = 0; k < 6; k += 2)
                {
                    var c = k == 2 ? band : body;
                    int i = 0;
                    for (int v = 0; v < 4; v++)
                    {
                        float y = ys[k + (v == 1 || v == 2 ? 1 : 0)], a = v < 2 ? -half : half;
                        int id = m_Pen.Vert(m_S, x + nx * half - nz * a + lx * y, y, z + nz * half + nx * a + lz * y, nx, 0f, nz, c, 0.5f);
                        if (v == 0) i = id;
                    }
                    m_Pen.Face(m_S, i, i + 1, i + 2); m_Pen.Face(m_S, i, i + 2, i + 3);
                }
            }
            int t = V(x + lx * h, h + 0.03f, z + lz * h, body * 1.15f, 0.5f);
            for (int k = 0; k < 4; k++) V(x + (k == 0 || k == 3 ? -half : half) + lx * h, h, z + (k < 2 ? -half : half) + lz * h, body, 0.5f);
            for (int k = 0; k < 4; k++) m_Pen.Face(m_S, t, t + 1 + (k + 1) % 4, t + 1 + k);
        }

        // ── 보도의 모퉁이 ─────────────────────────────

        struct Elb { public float PX, PZ, DX, DZ; }
        IEnumerable<Elb> Corners()
        {
            if (m_TailList == null) FindTails();
            foreach (var e in m_ElbowList) if (Mine(e.PX, e.PZ)) yield return e;
        }

        /// <summary>꺾이는 길의 바깥 모서리를 메우는 둥근 보도: 부챗살로 깐 돌과 갓돌.</summary>
        void Elbow(Elb e)
        {
            if (!Take(GroundSurf.Concrete)) return;
            Seed((int)Math.Round(e.PX), (int)Math.Round(e.PZ), 68);
            bool up = e.DX * e.DZ > 0f;
            const int Steps = 8;
            void Ring(float r0, float r1, float y, Func<int, Tint> tone)
            {
                for (int k = 0; k < Steps; k++)
                {
                    float a = k * 1.5708f / Steps, b = (k + 1) * 1.5708f / Steps; var c = tone(k);
                    Quad(e.PX + e.DX * Cos(a) * r0, e.PZ + e.DZ * Sin(a) * r0, e.PX + e.DX * Cos(a) * r1, e.PZ + e.DZ * Sin(a) * r1,
                        e.PX + e.DX * Cos(b) * r1, e.PZ + e.DZ * Sin(b) * r1, e.PX + e.DX * Cos(b) * r0, e.PZ + e.DZ * Sin(b) * r0, y, c, c, c, c, 1f);
                }
            }
            Ring(0f, 0.95f, CapY, k => m_C.Concrete * F(0.84f, 0.96f));
            Ring(0.95f, 0.99f, CapY, k => m_C.Concrete * 0.5f);
            Ring(0.99f, WalkWidth - 0.16f, CapY, k => m_C.Concrete * F(0.82f, 0.98f));
            Ring(WalkWidth - 0.16f, WalkWidth, CapY, k => m_C.Concrete * 1.08f);
            // 땅까지 내려오는 옆면
            for (int k = 0; k < Steps; k++)
            {
                float a = k * 1.5708f / Steps, b = (k + 1) * 1.5708f / Steps, ax = e.DX * Cos(a), az = e.DZ * Sin(a), bx = e.DX * Cos(b), bz = e.DZ * Sin(b); var c = m_C.Concrete * 0.8f;
                int i = m_Pen.Vert(m_S, e.PX + ax * WalkWidth, CapY, e.PZ + az * WalkWidth, ax, 0f, az, c, 0.6f);
                m_Pen.Vert(m_S, e.PX + bx * WalkWidth, CapY, e.PZ + bz * WalkWidth, bx, 0f, bz, c, 0.6f); m_Pen.Vert(m_S, e.PX + bx * WalkWidth, 0.005f, e.PZ + bz * WalkWidth, bx, 0f, bz, c, 0.6f); m_Pen.Vert(m_S, e.PX + ax * WalkWidth, 0.005f, e.PZ + az * WalkWidth, ax, 0f, az, c, 0.6f);
                Close4(i, up);
            }
        }
    }
}
