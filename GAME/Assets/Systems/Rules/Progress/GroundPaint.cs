using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>바닥 꾸밈을 담는 그물의 갈래. 밑에 깔린 바닥과 같은 무늬를 써야 얼룩의 가장자리가 이어져 보인다.</summary>
    public enum GroundSurf { Asphalt, Concrete, Dirt, Wood, Grass }

    /// <summary>바닥 꾸밈을 받아 그리는 쪽: 게임에서는 그물에 담고, 검사에서는 면을 센다.</summary>
    public interface IGroundPen
    {
        int Vert(GroundSurf s, float x, float y, float z, float nx, float ny, float nz, Tint c, float tex);
        void Face(GroundSurf s, int a, int b, int c);
    }

    /// <summary>지도의 바닥 색 (RaidWorld 의 GroundLook 과 같은 값).</summary>
    public struct GroundTints { public Tint Grass, Asphalt, Dirt, Concrete, Pier; }

    /// <summary>
    /// 길과 포장과 건물 바닥의 세월: 금, 때운 자리, 팬 곳, 바랜 선, 맨홀, 배수구, 보도블록, 바퀴 자국, 얼룩, 낙엽, 방마다 다른 바닥재.
    /// 겉모습뿐이라 설계도도 충돌도 건드리지 않는다. 자리마다 제 난수를 쓰고, 칸(네모) 하나에 드는 것만 그리므로
    /// 어느 칸부터 만들어도 같은 모습이 나온다. 엔진을 쓰지 않아 면 수와 높이를 규칙 검사로 잴 수 있다.
    /// </summary>
    public sealed partial class GroundPaint
    {
        /// <summary>그 자리에서 맨 위에 보이는 바닥.</summary>
        public enum Top { Bare, Asphalt, Slab, Paved, Dirt, Other }

        // 높이: 길 윗면은 0.018~0.042, 차선은 0.047, 인도 윗면은 0.056, 연석은 0.09, 건물 바닥은 0.1, 깔개는 0.104 부터다.
        // 겹칠 수 있는 것끼리는 높이를 적어도 Gap 만큼 달리해 번쩍이지 않게 한다 (GroundTests 가 지도를 찍어 본다).
        const float ToneY = 0.0432f, PatchY = 0.0444f, JointY = 0.0452f, StainY = 0.0460f, PaintY = 0.0468f, ChipY = 0.0482f, SkidY = 0.0490f, CrackY = 0.0500f, PitY = 0.0510f,
            WalkY = 0.0590f, StoneY = 0.0602f, WalkMarkY = 0.0614f, CurbY = 0.0912f, FloorY = 0.1010f, BoardY = 0.1018f, SeamY = 0.1026f, DustY = 0.1040f, SillY = 0.1052f;
        /// <summary>겹친 면이 번쩍이지 않는 가장 작은 높이 차이. 카메라에서 30m 떨어지면 깊이 눈금이 이쯤 된다.</summary>
        public const float Gap = 0.00025f;
        /// <summary>바깥과 안에서 꾸밈이 놓이는 가장 높은 자리 (풀잎, 자갈, 들뜬 돌은 빼고).</summary>
        public const float OutdoorTop = CurbY, IndoorTop = SillY;

        readonly MapPlan m_Plan;
        readonly MapLayout m_Layout;
        readonly GroundTints m_C;
        readonly bool m_Snow;
        IGroundPen m_Pen;
        GroundSurf m_S;
        float m_X0, m_Z0, m_X1, m_Z1;

        public GroundPaint(MapPlan plan, MapLayout layout, GroundTints tints)
        {
            m_Plan = plan; m_Layout = layout; m_C = tints; m_Snow = layout == MapLayout.Snow;
            foreach (var q in plan.Bridges) m_Shut.Add(new PlanRoad(q.X0 - 0.3f, q.Z0 - 0.3f, q.X1 + 0.3f, q.Z1 + 0.3f));
            foreach (var q in plan.Marks) if (q.Look == MarkLook.Turf || q.Look == MarkLook.Sand) m_Shut.Add(new PlanRoad(q.X0, q.Z0, q.X1, q.Z1));
            FindArms();
        }

        /// <summary>한 칸(x0~x1, z0~z1)의 꾸밈을 그린다. 여러 번에 나눠 이어 돌릴 수 있다.</summary>
        public IEnumerable<int> Draw(IGroundPen pen, float x0, float z0, float x1, float z1)
        {
            m_Pen = m_Used.Over(pen); m_X0 = x0; m_Z0 = z0; m_X1 = x1; m_Z1 = z1;
            for (int i = 0; i < m_Plan.Roads.Count; i++)
            {
                var r = m_Plan.Roads[i];
                if (r.X0 - 4f > x1 || r.X1 + 4f < x0 || r.Z0 - 4f > z1 || r.Z1 + 4f < z0) continue;
                foreach (int k in Road(i, r)) yield return k;
                yield return i;
            }
            foreach (int k in Paving()) yield return k;
            foreach (var a in m_Arms) if (a.Near(x0, z0, x1, z1)) { Crossing(a); yield return 1; }
            if (m_Snow) foreach (int k in SnowTracks()) yield return k;
            foreach (var b in m_Plan.Buildings)
            {
                if (b.X0 >= x1 || b.X1 <= x0 || b.Z0 >= z1 || b.Z1 <= z0) continue;
                foreach (int k in Floors(b)) yield return k;
                yield return 2;
            }
            foreach (int k in Borders()) yield return k;
        }

        // ── 자리 ───────────────────────────────

        const float Bucket = 16f;
        readonly List<PlanRoad> m_Shut = new List<PlanRoad>();

        static int Floor(float v) => (int)Math.Floor(v);
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        /// <summary>그 자리의 맨 위 길의 번호 (없으면 -1). 겹친 길은 나중 것이 위에 깔린다.</summary>
        int RoadAt(float x, float z)
        {
            if (Math.Abs(x) < m_Plan.Half && Math.Abs(z) < m_Plan.Half) return PatchAt(x, z, out _).Road(x, z);
            for (int i = m_Plan.Roads.Count - 1; i >= 0; i--) if (m_Plan.Roads[i].Contains(x, z, 0f)) return i;
            return -1;
        }

        static Top KindOf(PlanRoad r) => r.Dirt ? Top.Dirt : r.Asphalt ? Top.Asphalt : Top.Slab;

        /// <summary>그 자리에 보이는 바닥. 건물, 물, 철로, 다리, 잔디 깐 자리는 Other.</summary>
        public Top TopAt(float x, float z)
        {
            if (Math.Abs(x) > m_Plan.Half - 0.3f || Math.Abs(z) > m_Plan.Half - 0.3f) return Top.Other;
            var b = PatchAt(x, z, out int tile);
            byte known = b.Tiles[tile];
            if (known != Torn) return (Top)known;
            foreach (var q in b.Shade) if (q.Contains(x, z, 0f)) return Top.Other;
            int r = b.Road(x, z);
            if (r >= 0) return KindOf(m_Plan.Roads[r]);
            foreach (var q in b.Flats) if (q.Contains(x, z, 0f)) return Top.Paved;
            return Top.Bare;
        }

        // ── 조각별 기억 ──
        // 꾸밈은 바닥을 수십만 번 묻는다. 어떤 네모의 변도 지나지 않는 2m 조각은 온통 같은 바닥이므로 답을 적어 두고,
        // 변이 지나는 조각에서만 그 둘레(16m)의 네모를 다시 본다. 답은 설계도의 네모를 모두 훑은 것과 같다. 설계도는 그리는 동안 바뀌지 않는다.

        const float TileSize = 2f;
        const int TileRun = 8;
        /// <summary>조각 안에 변이 지나가 자리마다 다시 봐야 한다는 표시.</summary>
        const byte Torn = 250;

        /// <summary>16m 네모 하나: 그 안의 조각들의 바닥과, 둘레에 닿는 네모들. Shade 는 바닥을 가리는 것(건물, 물…)을 제 여유만큼 넓힌 것.</summary>
        sealed class Patch
        {
            public readonly byte[] Tiles = new byte[TileRun * TileRun];
            public PlanRoad[] Shade, Under, Flats;
            /// <summary>길과 넓은 포장의 번호 (Under, Flats 와 같은 차례).</summary>
            public int[] UnderAt, FlatsAt;
            /// <summary>그 자리의 맨 위 길의 번호. 나중 길이 위에 깔린다.</summary>
            public int Road(float x, float z)
            {
                for (int i = Under.Length - 1; i >= 0; i--) if (Under[i].Contains(x, z, 0f)) return UnderAt[i];
                return -1;
            }
        }
        Patch[] m_Patches;
        int m_PatchSpan;
        readonly List<PlanRoad> m_Near = new List<PlanRoad>();
        readonly List<int> m_NearAt = new List<int>();

        /// <summary>그 자리의 네모. 지도 안(Half)의 자리만 묻는다.</summary>
        Patch PatchAt(float x, float z, out int tile)
        {
            if (m_Patches == null)
            {
                m_PatchSpan = ((int)Math.Ceiling(m_Plan.Half / Bucket) + 1) * 2;
                m_Patches = new Patch[m_PatchSpan * m_PatchSpan];
            }
            // 가운데를 더한 뒤에는 0 보다 크므로 버림이 곧 내림이다
            int mid = m_PatchSpan / 2 * TileRun, tx = (int)((double)x / TileSize + mid), tz = (int)((double)z / TileSize + mid), n = tx / TileRun * m_PatchSpan + tz / TileRun;
            tile = tx % TileRun * TileRun + tz % TileRun;
            return m_Patches[n] ??= LookPatch((tx / TileRun - m_PatchSpan / 2) * Bucket, (tz / TileRun - m_PatchSpan / 2) * Bucket);
        }

        Patch LookPatch(float ox, float oz)
        {
            const float pad = 0.01f;   // 셈의 끝자리가 기계마다 달라도 조각의 답이 갈리지 않게 두는 여유
            var p = new Patch();
            void Near(float x0, float z0, float x1, float z1, float r, int at)
            {
                if (ox + Bucket < x0 - r - pad || ox > x1 + r + pad || oz + Bucket < z0 - r - pad || oz > z1 + r + pad) return;
                m_Near.Add(new PlanRoad(x0 - r, z0 - r, x1 + r, z1 + r)); m_NearAt.Add(at);
            }
            m_Near.Clear(); m_NearAt.Clear();
            foreach (var b in m_Plan.Buildings) Near(b.X0, b.Z0, b.X1, b.Z1, 0.05f, 0);
            foreach (var q in m_Plan.Waters) Near(q.X0, q.Z0, q.X1, q.Z1, 0.3f, 0);
            foreach (var q in m_Plan.Rails) Near(q.X0, q.Z0, q.X1, q.Z1, 0.1f, 0);
            foreach (var q in m_Plan.Ice) Near(q.X0, q.Z0, q.X1, q.Z1, 0f, 0);
            foreach (var q in m_Shut) Near(q.X0, q.Z0, q.X1, q.Z1, 0f, 0);
            p.Shade = m_Near.ToArray();
            m_Near.Clear(); m_NearAt.Clear();
            for (int i = 0; i < m_Plan.Roads.Count; i++) { var q = m_Plan.Roads[i]; Near(q.X0, q.Z0, q.X1, q.Z1, 0f, i); }
            p.Under = m_Near.ToArray(); p.UnderAt = m_NearAt.ToArray();
            m_Near.Clear(); m_NearAt.Clear();
            for (int i = 0; i < m_Plan.Paved.Count; i++) { var q = m_Plan.Paved[i]; Near(q.X0, q.Z0, q.X1, q.Z1, 0f, i); }
            p.Flats = m_Near.ToArray(); p.FlatsAt = m_NearAt.ToArray();
            for (int tx = 0; tx < TileRun; tx++) for (int tz = 0; tz < TileRun; tz++) p.Tiles[tx * TileRun + tz] = LookTile(ox + tx * TileSize, oz + tz * TileSize);
            return p;

            byte LookTile(float x0, float z0)
            {
                float x1 = x0 + TileSize, z1 = z0 + TileSize;
                bool torn = false;
                // 통째로 덮으면 1, 걸치면 -1, 닿지 않으면 0
                int Over(PlanRoad q)
                {
                    if (x1 < q.X0 - pad || x0 > q.X1 + pad || z1 < q.Z0 - pad || z0 > q.Z1 + pad) return 0;
                    return x0 > q.X0 + pad && x1 < q.X1 - pad && z0 > q.Z0 + pad && z1 < q.Z1 - pad ? 1 : -1;
                }
                foreach (var q in p.Shade) { int k = Over(q); if (k > 0) return (byte)Top.Other; torn |= k < 0; }
                if (torn) return Torn;
                for (int i = p.Under.Length - 1; i >= 0; i--) { int k = Over(p.Under[i]); if (k > 0) return (byte)KindOf(m_Plan.Roads[p.UnderAt[i]]); if (k < 0) return Torn; }
                foreach (var q in p.Flats) { int k = Over(q); if (k > 0) return (byte)Top.Paved; torn |= k < 0; }
                return torn ? Torn : (byte)Top.Bare;
            }
        }

        /// <summary>가운데와 네 귀퉁이가 모두 그 바닥인지.</summary>
        bool Lies(Top k, float x, float z, float hx, float hz)
            => TopAt(x, z) == k && TopAt(x - hx, z - hz) == k && TopAt(x + hx, z - hz) == k && TopAt(x - hx, z + hz) == k && TopAt(x + hx, z + hz) == k;

        bool Mine(float x, float z) => x >= m_X0 && x < m_X1 && z >= m_Z0 && z < m_Z1;
        MapLayout Zone(float x, float z) => m_Plan.LayoutAt(x, z, m_Layout);
        static bool Town(MapLayout l) => l == MapLayout.Factory || l == MapLayout.Residential || l == MapLayout.Downtown;

        // ── 난수 ───────────────────────────────

        uint m_R;

        uint Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791) ^ (uint)(m_Plan.LookSeed * 2654435);
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return h == 0 ? 1u : h;
            }
        }
        float Hash01(int a, int b, int c) => (Hash(a, b, c) & 0xffffff) / 16777216f;
        void Seed(int a, int b, int c) => m_R = Hash(a, b, c);
        float Next() { m_R ^= m_R << 13; m_R ^= m_R >> 17; m_R ^= m_R << 5; return (m_R & 0xffffff) / 16777216f; }
        float F(float a, float b) => a + (b - a) * Next();
        bool C(float p) => Next() < p;
        int N(int a, int b) => a + (int)(Next() * (b - a));
        static float Mix(float a, float b, float t) => a + (b - a) * t;
        static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);

        /// <summary>부드럽게 오르내리는 값 (-1~1). 눈금은 1.</summary>
        float Wave(int seed, float t)
        {
            int i = Floor(t);
            float f = t - i;
            f = f * f * (3f - 2f * f);
            return Mix(Hash01(seed, i, 91), Hash01(seed, i + 1, 91), f) * 2f - 1f;
        }

        // ── 모양 ───────────────────────────────

        static readonly Tint s_White = new Tint(0.8f, 0.79f, 0.74f), s_Yellow = new Tint(0.78f, 0.62f, 0.24f), s_Snow = new Tint(0.84f, 0.88f, 0.94f), s_Iron = new Tint(0.3f, 0.29f, 0.28f),
            s_Black = new Tint(0.07f, 0.07f, 0.08f), s_Grit = new Tint(0.5f, 0.48f, 0.44f), s_Puddle = new Tint(0.3f, 0.36f, 0.38f), s_Moss = new Tint(0.27f, 0.36f, 0.18f);

        int V(float x, float y, float z, Tint c, float tex) => m_Pen.Vert(m_S, x, y, z, 0f, 1f, 0f, c, tex);

        /// <summary>위를 보는 네모. 귀퉁이는 어느 쪽으로 돌아도 된다.</summary>
        void Quad(float ax, float az, float bx, float bz, float cx, float cz, float dx, float dz, float y, Tint a, Tint b, Tint c, Tint d, float tex)
        {
            int i = V(ax, y, az, a, tex);
            V(bx, y, bz, b, tex); V(cx, y, cz, c, tex); V(dx, y, dz, d, tex);
            Close4(i, (bz - az) * (cx - ax) - (bx - ax) * (cz - az) + (cz - az) * (dx - ax) - (cx - ax) * (dz - az) > 0f);
        }
        void Close4(int i, bool up)
        {
            if (up) { m_Pen.Face(m_S, i, i + 1, i + 2); m_Pen.Face(m_S, i, i + 2, i + 3); }
            else { m_Pen.Face(m_S, i, i + 2, i + 1); m_Pen.Face(m_S, i, i + 3, i + 2); }
        }

        void Rect(float x0, float z0, float x1, float z1, float y, Tint c, float tex)
        {
            if (x1 - x0 < 0.004f || z1 - z0 < 0.004f) return;
            Quad(x0, z0, x0, z1, x1, z1, x1, z0, y, c, c, c, c, tex);
        }

        /// <summary>가운데와 반쪽 크기, 방향(라디안)으로 놓는 네모.</summary>
        void Plate(float x, float z, float hx, float hz, float yaw, float y, Tint c, float tex)
        {
            float ca = Cos(yaw), sa = Sin(yaw);
            void P(float a, float b, out float px, out float pz) { px = x + a * ca - b * sa; pz = z + a * sa + b * ca; }
            P(-hx, -hz, out float ax, out float az); P(-hx, hz, out float bx, out float bz); P(hx, hz, out float cx, out float cz); P(hx, -hz, out float dx, out float dz);
            Quad(ax, az, bx, bz, cx, cz, dx, dz, y, c, c, c, c, tex);
        }

        /// <summary>두 점을 잇는 띠. 두 끝의 너비와 색이 다를 수 있다.</summary>
        void Bar(float ax, float az, float bx, float bz, float w0, float w1, float y, Tint c0, Tint c1, float tex)
        {
            float dx = bx - ax, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dz * dz);
            if (l < 1e-4f) return;
            float sx = dz / l * 0.5f, sz = -dx / l * 0.5f;
            Quad(ax - sx * w0, az - sz * w0, bx - sx * w1, bz - sz * w1, bx + sx * w1, bz + sz * w1, ax + sx * w0, az + sz * w0, y, c0, c1, c1, c0, tex);
        }
        void Bar(float ax, float az, float bx, float bz, float w, float y, Tint c, float tex = 0.3f) => Bar(ax, az, bx, bz, w, w, y, c, c, tex);

        /// <summary>속이 고른 얼룩 (가장자리가 또렷하다).</summary>
        void Spot(float x, float z, float rx, float rz, float yaw, int sides, float rough, float y, Tint c, float tex)
        {
            int m = V(x, y, z, c, tex);
            float ca = Cos(yaw), sa = Sin(yaw);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 6.2832f / sides, k = 1f + F(-rough, rough), px = Cos(a) * rx * k, pz = Sin(a) * rz * k;
                V(x + px * ca - pz * sa, y, z + px * sa + pz * ca, c, tex);
            }
            for (int i = 0; i < sides; i++) m_Pen.Face(m_S, m, m + 1 + (i + 1) % sides, m + 1 + i);
        }

        /// <summary>손바닥만 한 얼룩: <see cref="Spot"/> 과 같은 모양이되 가운데 꼭짓점을 두지 않아 면이 적다. rough 는 오목해지지 않을 만큼만 준다.</summary>
        void Fleck(float x, float z, float rx, float rz, float yaw, int sides, float rough, float y, Tint c, float tex)
        {
            float ca = Cos(yaw), sa = Sin(yaw); int first = 0;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 6.2832f / sides, k = 1f + F(-rough, rough), px = Cos(a) * rx * k, pz = Sin(a) * rz * k;
                int v = V(x + px * ca - pz * sa, y, z + px * sa + pz * ca, c, tex);
                if (i == 0) first = v;
            }
            for (int i = 2; i < sides; i++) m_Pen.Face(m_S, first, first + i, first + i - 1);
        }

        /// <summary>가장자리가 바탕(rim)으로 스며드는 얼룩.</summary>
        void Blot(float x, float z, float rx, float rz, float yaw, int sides, float y, Tint c, Tint rim, float tex, float rimTex = 1f)
        {
            int m = V(x, y, z, c, tex);
            float ca = Cos(yaw), sa = Sin(yaw);
            for (int i = 0; i < sides; i++)
            {
                float a = i * 6.2832f / sides, k = F(0.74f, 1.12f), px = Cos(a) * rx * k, pz = Sin(a) * rz * k, dx = px * ca - pz * sa, dz = px * sa + pz * ca;
                V(x + dx * 0.55f, y, z + dz * 0.55f, c, tex);
                V(x + dx, y, z + dz, rim, rimTex);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = m + 1 + i * 2, b = m + 1 + (i + 1) % sides * 2;
                m_Pen.Face(m_S, m, b, a);
                m_Pen.Face(m_S, a, b, b + 1); m_Pen.Face(m_S, a, b + 1, a + 1);
            }
        }

        /// <summary>양면 풀잎 한 포기.</summary>
        void Sprout(float x, float z, float y, int blades, float h)
        {
            if (m_Snow) return;
            var root = m_C.Grass * 0.6f;
            for (; blades > 0; blades--)
            {
                float a = F(0f, 6.28f), dx = Cos(a), dz = Sin(a), lean = F(0.2f, 0.7f) * h, px = x + F(-0.05f, 0.05f), pz = z + F(-0.05f, 0.05f);
                var tip = Tint.Mix(m_C.Grass * 1.45f, new Tint(0.7f, 0.62f, 0.38f), F(0f, 0.6f));
                int i = V(px - dz * 0.014f, y, pz + dx * 0.014f, root, 0.3f);
                V(px + dz * 0.014f, y, pz - dx * 0.014f, root, 0.3f); V(px + dx * lean, y + h * F(0.6f, 1f), pz + dz * lean, tip, 0.3f);
                m_Pen.Face(m_S, i, i + 1, i + 2); m_Pen.Face(m_S, i, i + 2, i + 1);
            }
        }

        /// <summary>자갈 한 알 (네 모 뿔).</summary>
        void Pebble(float x, float z, float y, float s, Tint c)
        {
            int t = V(x, y + s * 0.45f, z, c * 1.1f, 0.3f);
            float yaw = F(0f, 1.57f);
            for (int i = 0; i < 4; i++) V(x + Cos(yaw + i * 1.5708f) * s * 0.6f, y, z + Sin(yaw + i * 1.5708f) * s * 0.5f, c * (i % 2 == 0 ? 0.62f : 0.8f), 0.3f);
            for (int i = 0; i < 4; i++) m_Pen.Face(m_S, t, t + 1 + (i + 1) % 4, t + 1 + i);
        }
        void Grit(float x, float z, float y, int n, float spread, float size, Tint c) { for (; n > 0; n--) Pebble(x + F(-spread, spread), z + F(-spread, spread), y, size * F(0.5f, 1.2f), c * F(0.8f, 1.1f)); }

        /// <summary>꺾이며 뻗는 금. 곁가지와 틈의 풀이 함께 난다. ok 가 거짓인 자리에서 멈춘다.</summary>
        void Crack(float x, float z, float yaw, int parts, float step, float wide, float y, Tint c, Top on, float weed = 0f, int depth = 0)
        {
            for (; parts > 0; parts--)
            {
                float l = step * F(0.6f, 1.3f), nx = x + Cos(yaw) * l, nz = z + Sin(yaw) * l;
                if (on != Top.Other && TopAt(nx, nz) != on) return;
                Bar(x, z, nx, nz, wide * F(0.6f, 1.2f), wide * F(0.4f, 1f), y, c, c, 0.2f);
                if (weed > 0f && C(weed)) Sprout((x + nx) * 0.5f, (z + nz) * 0.5f, y - 0.01f, N(3, 6), F(0.07f, 0.2f));
                if (depth == 0 && C(0.28f)) Crack(nx, nz, yaw + (C(0.5f) ? 1f : -1f) * F(0.6f, 1.2f), N(1, 4), step * 0.7f, wide * 0.7f, y, c, on, 0f, 1);
                x = nx; z = nz; yaw += F(-0.75f, 0.75f);
            }
        }
    }
}
