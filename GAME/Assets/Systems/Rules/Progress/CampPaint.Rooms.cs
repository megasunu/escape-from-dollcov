using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 중간 크기 방의 꾸밈(<see cref="RoomDress"/>)의 모양: 닳은 길, 가구가 서 있던 자국, 깔개, 쓸려 모인 부스러기, 쓰러진 작은 물건, 벽에 기댄 것.
    /// 진지의 살림과 같은 붓을 쓰고 방바닥과 같은 그물에 담는다. 트인 바닥에서는 <see cref="Low"/> 를 넘지 않고, 더 솟는 것은 벽에 붙은 것뿐이다.
    /// 뒤질 상자로 보이지 않게 뚜껑 닫힌 네모난 통은 두지 않는다.
    /// </summary>
    public sealed partial class CampPaint
    {
        /// <summary>방에 깔리는 것의 바탕 높이: 바닥의 먼지와 안내선 바로 위, 빛 자국(0.12) 아래.</summary>
        public const float RoomY = 0.1085f;

        RoomSet m_Set;
        RoomPiece m_Q;
        float m_Tex;

        /// <summary>가운데가 이 칸에 드는 것만 그린다.</summary>
        public IEnumerable<int> Rooms(IGroundPen pen, List<RoomSet> sets, float x0, float z0, float x1, float z1)
        {
            bool Here(float x, float z) => x >= x0 && x < x1 && z >= z0 && z < z1;
            foreach (var s in sets)
            {
                var k = s.Room.Kind;
                int done = 0;
                void Open()
                {
                    m_Pen = pen; m_Set = s; m_Base = RoomY; m_Floor = FloorTop;
                    m_Into = k == FloorKind.Boards || k == FloorKind.Parquet ? GroundSurf.Wood : k == FloorKind.Earth ? GroundSurf.Dirt : GroundSurf.Concrete;
                    m_Tex = k == FloorKind.Boards || k == FloorKind.Cement || k == FloorKind.Earth ? 1f : k == FloorKind.Carpet ? 0.45f : 0.28f;
                }
                for (int i = 1; i < s.Steps.Count; i++)
                {
                    var t = s.Steps[i]; var o = s.Steps[i - 1];
                    if (!t.joined || !Here((t.x + o.x) * 0.5f, (t.z + o.z) * 0.5f)) continue;
                    Open();
                    Trodden(i, t.level * 0.0003f);
                    if (++done % 12 == 0) yield return 1;
                }
                foreach (var q in s.Pieces)
                {
                    if (!Here(q.X, q.Z)) continue;
                    Open();
                    m_Q = q;
                    p = new CampPiece(CampThing.Carpet, q.X, q.Z, q.Yaw, q.Hx, q.Hz, q.Hug, q.Seed);
                    m_Sin = q.S; m_Cos = q.C; m_R = q.Seed;
                    for (int i = 0; i < 4; i++) Next();
                    Piece();
                    yield return 2;
                }
            }
        }

        Tint Bed0 => m_Set.Room.A;
        Tint Gay(int i) => s_Gay[((i + m_Set.Turn) % 6 + 6) % 6] * 0.85f;
        bool White => m_Set.Trade == RoomTrade.Ward || m_Set.Trade == RoomTrade.Exam;

        /// <summary>닳은 길의 한 마디(i-1 에서 i 까지): 고른 바닥은 허옇게 번지고, 무늬 있는 바닥은 무늬를 덮지 않게 긁힌 줄만 남는다.</summary>
        void Trodden(int i, float y)
        {
            var l = m_Set.Steps; var a = l[i - 1]; var b = l[i];
            var k = m_Set.Room.Kind;
            float dx = b.x - a.x, dz = b.z - a.z, yaw = (float)Math.Atan2(dx, dz);
            m_R = ScarRules.Mix(b.x, b.z, 83);
            if (k == FloorKind.Checks || k == FloorKind.Marble || k == FloorKind.Parquet || k == FloorKind.Tiles || k == FloorKind.Boards)
            {
                p = new CampPiece(CampThing.Carpet, (a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f, yaw, 0.3f, 0.3f, false, 1u);
                m_Sin = p.S; m_Cos = p.C;
                for (int n = 0; n < 4; n++) Flat(F(-0.19f, 0.19f), y + n * 0.00004f, F(-0.2f, 0.2f), F(0.01f, 0.024f), F(0.06f, 0.15f), Bed0 * (n == 0 ? 0.74f : F(1.06f, 1.16f)), F(-0.25f, 0.25f));
                return;
            }
            // 마디마다 네 꼭짓점: 가장자리는 바닥 빛깔로 스며든다. 길의 끝에서는 가운데도 옅어진다
            float worn = k == FloorKind.Carpet || k == FloorKind.Earth ? 0.86f : 1.09f;
            int Cross(int at)
            {
                var c = l[at];
                bool first = !c.joined, last = at + 1 >= l.Count || !l[at + 1].joined;
                var q = first ? c : l[at - 1]; var r = last ? c : l[at + 1];
                float ux = r.x - q.x, uz = r.z - q.z, d = Math.Max(0.001f, (float)Math.Sqrt(ux * ux + uz * uz)), sway = ScarRules.Mix(c.x, c.z, 84) % 100 / 100f;
                ux /= d; uz /= d;
                var mid = first || last ? Bed0 : Bed0 * (1f + (worn - 1f) * (0.75f + 0.4f * sway));
                int v0 = 0;
                for (int n = 0; n < 4; n++)
                {
                    float off = n == 0 ? -0.26f : n == 1 ? -0.1f - sway * 0.05f : n == 2 ? 0.06f + sway * 0.07f : 0.26f;
                    int v = m_Pen.Vert(m_Into, c.x + uz * off, m_Base + y, c.z - ux * off, 0f, 1f, 0f, n == 1 || n == 2 ? mid : Bed0, m_Tex);
                    if (n == 0) v0 = v;
                }
                return v0;
            }
            int from = Cross(i - 1), to = Cross(i);
            for (int n = 0; n < 3; n++) { m_Pen.Face(m_Into, from + n, to + n, to + n + 1); m_Pen.Face(m_Into, from + n, to + n + 1, from + n + 1); }
        }

        void Piece()
        {
            switch (m_Q.Kind)
            {
                case RoomThing.Ghost: Ghost(); break;
                case RoomThing.Rug: FloorRug(); break;
                case RoomThing.Papers: Strewn(N(5, 9), m_Q.Hx, m_Q.Hz); break;
                case RoomThing.Drift: Drift(); break;
                case RoomThing.Stool: FallenStool(); break;
                case RoomThing.FoldChair: FoldChair(); break;
                case RoomThing.Drawer: Drawer(); break;
                case RoomThing.Drip: Drip(); break;
                case RoomThing.Tray: Tray(); break;
                case RoomThing.Carton: Carton(); break;
                case RoomThing.Pail: Pail(); break;
                case RoomThing.Lamp: FallenLamp(); break;
                case RoomThing.Books: Books(); break;
                case RoomThing.Tools: Tools(); break;
                case RoomThing.Tins: Tins(); break;
                case RoomThing.Plates: Plates(); break;
                case RoomThing.Blocks: ToyBlocks(); break;
                case RoomThing.Satchel: Satchel(); break;
                case RoomThing.Cushion: Cushion(); break;
                case RoomThing.Bottles: Bottles(); break;
                case RoomThing.Pallet: FlatPallet(); break;
                case RoomThing.Rope: Coil(); break;
                case RoomThing.Planks: LeanPlanks(); break;
                case RoomThing.Frames: LeanFrames(); break;
                case RoomThing.Rolls: Rolls(); break;
                case RoomThing.Chairs: LeanChairs(); break;
                case RoomThing.Sacks: Sacks(); break;
                case RoomThing.Mattress: LeanMattress(); break;
                case RoomThing.Broom: LeanBroom(); break;
                case RoomThing.Stand: WallStand(); break;
                case RoomThing.Crutches: LeanCrutches(); break;
                case RoomThing.Blankets: BlanketPile(); break;
                case RoomThing.News: NewsPile(); break;
                default: LeanPipes(); break;
            }
        }

        // ── 납작한 것 ───────────────────────────

        /// <summary>가구를 들어낸 자리: 때가 덜 탄 밝은 네모, 그 둘레의 때, 다리 눌린 자국과 끌어낸 줄.</summary>
        void Ghost()
        {
            float x = m_Q.Hx, z = m_Q.Hz;
            var k = m_Set.Room.Kind;
            Tint dirt = Bed0 * 0.76f;
            // 무늬 있는 바닥은 무늬가 그대로 비치게 둘레의 때만 둔다
            if (k == FloorKind.Cement || k == FloorKind.Sheet || k == FloorKind.Carpet || k == FloorKind.Earth) Flat(0f, 0.0022f, 0f, x - 0.025f, z - 0.025f, Bed0 * 1.07f);
            foreach (float s in s_Two) { float e = F(0.05f, 0.35f), c = F(-e, e) * 0.5f; Flat(s * (x - 0.012f), 0.0026f, z * c, 0.012f, z * (1f - e * 0.5f), dirt); Flat(x * c, 0.0029f, s * (z - 0.012f), x * (1f - e * 0.5f), 0.012f, dirt * 0.94f); }
            foreach (float s in s_Two) foreach (float t in s_Two) Flat(s * (x - 0.1f), 0.0033f, t * (z - 0.1f), 0.032f, 0.032f, dirt * 0.7f);
            // 한쪽 다리가 끌린 줄
            if (z > 0.3f) foreach (float s in s_Two) Band(s * (x - 0.1f), z - 0.12f, s * (x - 0.1f) + F(-0.05f, 0.05f), -z * F(0.1f, 0.5f), 0.018f, 0.0036f, dirt * 0.85f);
            for (int i = 0; i < 3; i++) Flat(F(-x, x) * 0.7f, 0.004f, F(-z, z) * 0.7f, F(0.02f, 0.05f), F(0.01f, 0.03f), i == 0 ? Paper * 0.9f : dirt, F(0f, 3f));
        }

        /// <summary>쓰임과 차림마다 다른 깔개. 한 귀퉁이가 접혔다.</summary>
        void FloorRug()
        {
            float x = m_Q.Hx, z = m_Q.Hz;
            bool rough = m_Set.Trade == RoomTrade.Work || m_Set.Trade == RoomTrade.Store;
            Tint a = rough ? Tint.Mix(Gay(1), Steel, 0.55f) : White ? Tint.Mix(Gay(1), T(0.46f, 0.58f, 0.55f), 0.75f) : Tint.Mix(Gay(0), Wood, 0.35f), b = White || rough ? a * 1.14f : Tint.Mix(Gay(2), Cream, 0.3f);
            if (rough && m_Set.Turn == 2)
            {
                // 펼쳐 깐 종이 상자 (납작하다)
                for (int i = 0; i < 4; i++) { float h = 0.0022f + i * 0.0006f, w = x * 0.5f; Flat((i % 2 - 0.5f) * x * 0.95f, h, (i / 2 - 0.5f) * z * 0.95f, w * 0.96f, z * 0.48f, Card * F(0.72f, 0.95f), F(-0.06f, 0.06f)); }
                for (int i = 0; i < 4; i++) Flat((i % 2 - 0.5f) * x * 0.95f, 0.005f, (i / 2 - 0.5f) * z * 0.95f, 0.006f, z * 0.44f, Card * 0.55f);
                return;
            }
            Flat(0f, 0.0022f, 0f, x, z, a * 0.72f);
            Flat(0f, 0.0028f, 0f, x - 0.06f, z - 0.06f, a);
            if (rough)
            {
                // 덮개 천: 접혔던 금과 가장자리의 고리
                for (int i = -1; i <= 1; i++) Flat(i * x * 0.48f, 0.0034f, 0f, 0.008f, z - 0.06f, i == 0 ? a * 1.16f : a * 0.84f);
                Flat(0f, 0.004f, 0f, x - 0.06f, 0.008f, a * 0.84f);
                for (int i = 0; i < 5; i++) foreach (float q in s_Two) Flat(x * (i - 2) * 0.46f, 0.0046f, q * (z - 0.09f), 0.022f, 0.022f, Brass * 0.7f);
            }
            else switch (m_Set.Turn)
            {
                case 0:
                    Flat(0f, 0.0034f, 0f, x - 0.18f, z - 0.18f, b * 0.9f); Flat(0f, 0.004f, 0f, x - 0.22f, z - 0.22f, a * 0.92f);
                    for (int i = -1; i <= 1; i++) Flat(i * x * 0.5f, 0.0046f, 0f, 0.16f * x, 0.16f * x, b, 0.785f);
                    break;
                case 2: for (int i = 0; i < 6; i++) Flat(-x + x * 2f * (i + 0.5f) / 6f, 0.0034f, 0f, x * 0.075f, z - 0.06f, i % 2 == 0 ? b : a * 0.78f); break;
                default: for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) if ((i + k) % 2 == 0) Flat((i - 1.5f) * x * 0.47f, 0.0034f, (k - 1) * z * 0.62f, x * 0.225f, z * 0.3f, i == k ? b : Tint.Mix(a, b, 0.5f)); break;
            }
            // 얼룩, 접힌 귀퉁이, 닳은 가장자리의 올
            Disc(F(-x, x) * 0.5f, 0.0054f, F(-z, z) * 0.4f, F(0.14f, 0.26f), a * 0.88f, 10);
            float s = Next() < 0.5f ? 1f : -1f, c = F(0.2f, 0.32f);
            Flat(s * (x - c * 0.5f), 0.0058f, z - c * 0.5f, c * 0.52f, c * 0.52f, Bed0 * 0.8f);
            Tri2(s * (x - c), 0.006f, z, s * x, 0.006f, z - c, s * (x - c), 0.03f, z - c, a * 0.62f);
            if (!rough) for (int i = 0; i < 8; i++) Flat((i % 2 == 0 ? 1f : -1f) * (x + 0.015f), 0.0021f, F(-z, z) * 0.95f, 0.025f, 0.006f, Cream * 0.75f);
        }

        /// <summary>흩어진 종이: 병실은 기록지, 교실은 그림, 가게는 전단처럼 쓰임마다 줄과 그림이 다르다.</summary>
        void Strewn(int n, float hx, float hz)
        {
            for (int i = 0; i < n; i++)
            {
                float x = F(-hx, hx) * 0.72f, z = F(-hz, hz) * 0.66f, t = F(0f, 3.14f), y = 0.002f + i * 0.0007f, ca = Cos(t), sa = Sin(t);
                var c = m_Set.Trade == RoomTrade.Work || m_Set.Trade == RoomTrade.Store ? Tint.Mix(Paper, Card, F(0.1f, 0.6f)) : m_Set.Trade == RoomTrade.Shop && i % 3 == 0 ? Gay(i) : Paper * F(0.84f, 1.04f);
                Flat(x, y, z, 0.075f, 0.105f, c, t);
                if (i % 2 == 1) continue;
                // 글줄이나 그림
                if (m_Set.Trade == RoomTrade.Class || m_Set.Trade == RoomTrade.Home) Flat(x, y + 0.0003f, z, 0.035f, 0.035f, Gay(i), t + 0.785f);
                else for (int k = -1; k <= 1; k++) Flat(x - sa * k * 0.045f, y + 0.0003f, z + ca * k * 0.045f, 0.05f, 0.005f, k == 1 && White ? Red : Ink * 1.6f, t);
            }
        }

        /// <summary>벽 아래로 쓸려 모인 부스러기: 벽 쪽이 도톰한 먼지 더미에 종잇조각과 회 조각이 섞였다.</summary>
        void Drift()
        {
            float x = m_Q.Hx, z = m_Q.Hz;
            var dust = Tint.Mix(Bed0 * 0.62f, T(0.42f, 0.39f, 0.35f), 0.5f);
            const int N0 = 5;
            for (int i = 0; i < N0; i++)
            {
                float a = -x + x * 2f * i / N0, b = -x + x * 2f * (i + 1) / N0, ha = Hump(i), hb = Hump(i + 1), za = -z + z * 2f * ha, zb = -z + z * 2f * hb;
                Quad(new P(a, 0.002f + 0.045f * ha, -z), new P(b, 0.002f + 0.045f * hb, -z), new P(b, 0.0015f, zb), new P(a, 0.0015f, za), new P(0f, 1f, 0.15f), dust * F(0.9f, 1.08f));
            }
            float Hump(int i) => i == 0 || i == N0 ? 0.12f : 0.55f + 0.4f * ((m_Q.Seed >> i * 3) % 8) / 8f;
            for (int i = 0; i < 9; i++)
            {
                float u = F(-x, x) * 0.8f, v = -z + z * F(0.15f, 1.1f);
                var c = i % 3 == 0 ? Paper : i % 3 == 1 ? T(0.72f, 0.7f, 0.64f) : m_Set.Trade == RoomTrade.Work ? T(0.5f, 0.34f, 0.22f) : m_Set.Trade == RoomTrade.Diner || m_Set.Trade == RoomTrade.Home ? Gay(i) : dust * 0.7f;
                if (i % 3 == 1) Slab(u, 0f, v, F(0.02f, 0.045f), F(0.05f, 0.065f), F(0.015f, 0.035f), c); else Flat(u, 0.05f + i * 0.0006f, v, F(0.03f, 0.06f), F(0.02f, 0.05f), c * F(0.8f, 1f), F(0f, 3f));
            }
        }

        // ── 쓰러진 낮은 것 ─────────────────────────

        /// <summary>눕힌 대롱: z 쪽으로 뻗은 낮은 원통.</summary>
        void Lying(float x, float z, float r, float half, Tint c, Tint end, int sides = 7)
        {
            float y = r + 0.001f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 6.2832f / sides, b = (i + 1) * 6.2832f / sides, mid = (a + b) * 0.5f;
                if (Sin(mid) < -0.75f) continue;
                Quad(new P(x + Cos(a) * r, y + Sin(a) * r, z - half), new P(x + Cos(b) * r, y + Sin(b) * r, z - half), new P(x + Cos(b) * r, y + Sin(b) * r, z + half), new P(x + Cos(a) * r, y + Sin(a) * r, z + half), new P(Cos(mid), Sin(mid), 0f), c * (0.84f + 0.1f * (i % 3)));
            }
            foreach (float s in s_Two) for (int i = 1; i < sides - 1; i++)
            {
                float a = i * 6.2832f / sides, b = (i + 1) * 6.2832f / sides;
                Tri(new P(x + r, y, z + s * half), new P(x + Cos(a) * r, y + Sin(a) * r, z + s * half), new P(x + Cos(b) * r, y + Sin(b) * r, z + s * half), new P(0f, 0f, s), end);
            }
        }

        /// <summary>옆으로 넘어진 둥근 걸상.</summary>
        void FallenStool()
        {
            var c = White ? T(0.66f, 0.72f, 0.7f) : Gay(1); var leg = White ? Silver * 0.8f : Wood;
            Lying(0f, 0.24f, 0.115f, 0.022f, c, c * 1.1f, 9);
            foreach (float s in s_Two) { Beam(s * 0.07f, 0.03f, 0.22f, s * 0.14f, 0.015f, -0.26f, 0.013f, leg); Beam(s * 0.05f, 0.19f, 0.22f, s * 0.11f, 0.2f, -0.24f, 0.013f, leg * 0.9f); }
            Beam(-0.12f, 0.022f, -0.08f, 0.12f, 0.022f, -0.08f, 0.009f, leg); Beam(-0.085f, 0.19f, -0.06f, 0.085f, 0.19f, -0.06f, 0.009f, leg);
        }

        /// <summary>접힌 채 바닥에 누운 의자.</summary>
        void FoldChair()
        {
            var c = m_Set.Trade == RoomTrade.Class ? T(0.6f, 0.46f, 0.3f) : Gay(0); var pipe = Silver * 0.72f;
            foreach (float s in s_Two) { Beam(s * 0.2f, 0.016f, -0.42f, s * 0.2f, 0.016f, 0.42f, 0.013f, pipe); Beam(s * 0.17f, 0.04f, -0.34f, s * 0.17f, 0.045f, 0.24f, 0.012f, pipe * 0.9f); }
            Beam(-0.2f, 0.016f, 0.41f, 0.2f, 0.016f, 0.41f, 0.013f, pipe); Beam(-0.17f, 0.04f, -0.34f, 0.17f, 0.04f, -0.34f, 0.012f, pipe);
            Block(0f, 0.045f, -0.02f, 0.165f, 0.022f, 0.16f, c); Block(0f, 0.03f, 0.3f, 0.185f, 0.018f, 0.08f, c * 0.92f);
        }

        /// <summary>빼낸 서랍: 속이 보이고 든 것이 쏟아졌다.</summary>
        void Drawer()
        {
            var c = White ? T(0.62f, 0.68f, 0.66f) : m_Set.Trade == RoomTrade.Office ? T(0.46f, 0.5f, 0.48f) : Wood * 1.05f;
            float w = 0.2f, d = 0.16f, h = 0.095f, z = -0.13f;
            Flat(0f, 0.012f, z, w, d, c * 0.55f);
            foreach (float s in s_Two) { Slab(s * w, 0f, z, 0.008f, h, d, c * 0.92f); }
            Slab(0f, 0f, z - d, w, h, 0.008f, c * 0.9f); Slab(0f, 0f, z + d, w + 0.02f, h + 0.02f, 0.01f, c * 1.1f);
            Block(0f, 0.05f, z + d + 0.02f, 0.045f, 0.014f, 0.012f, Brass);
            for (int i = 0; i < 3; i++) Flat(F(-0.1f, 0.1f), 0.03f + i * 0.015f, z + F(-0.05f, 0.05f), 0.07f, 0.09f, i == 1 ? Gay(i) : Paper * F(0.8f, 1f), F(-0.5f, 0.5f));
            for (int i = 0; i < 4; i++) { float x = F(-0.28f, 0.28f), y = 0.002f + i * 0.0008f, q = F(0.12f, 0.26f); if (i % 2 == 0) Flat(x, y, q, 0.06f, 0.085f, Paper * F(0.8f, 1f), F(0f, 3f)); else Slab(x, 0f, q, 0.014f, 0.02f, 0.045f, Gay(i * 2)); }
        }

        /// <summary>넘어진 수액대: 바퀴 달린 다섯 발, 눕힌 대, 갈고리와 납작해진 주머니.</summary>
        void Drip()
        {
            var c = Silver * 0.85f;
            Beam(0f, 0.1f, -0.68f, 0f, 0.016f, 0.66f, 0.011f, c);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 0.3f, x = Cos(a) * 0.105f, y = Math.Max(0.018f, 0.118f + Sin(a) * 0.1f); Beam(0f, 0.112f, -0.68f, x, y, -0.72f, 0.011f, c * 0.8f); Block(x, Math.Max(0.006f, y - 0.014f), -0.735f, 0.014f, 0.028f, 0.012f, Rubber * 1.4f); }
            foreach (float s in s_Two) { Beam(0f, 0.016f, 0.66f, s * 0.1f, 0.016f, 0.72f, 0.007f, c); Beam(s * 0.1f, 0.016f, 0.72f, s * 0.1f, 0.016f, 0.66f, 0.007f, c); }
            Puff(0.1f, 0f, 0.56f, 0.055f, 0.022f, 0.085f, T(0.66f, 0.76f, 0.74f)); Flat(0.1f, 0.0235f, 0.56f, 0.03f, 0.03f, Cream);
            float px = 0.1f, pz = 0.47f;
            for (int i = 0; i < 6; i++) { float x = 0.1f + Sin(i * 1.3f) * 0.08f, z = 0.4f - i * 0.11f; Band(px, pz, x, z, 0.008f, 0.0035f + i * 0.0003f, Glass * 0.9f); px = x; pz = z; }
        }

        void Tray()
        {
            var c = m_Set.Trade == RoomTrade.Diner ? Gay(3) : Silver * 0.9f;
            Slab(-0.06f, 0f, 0f, 0.19f, 0.016f, 0.13f, c); Flat(-0.06f, 0.0172f, 0f, 0.17f, 0.11f, c * 0.78f);
            if (m_Set.Trade == RoomTrade.Diner) { Cyl(-0.12f, 0.018f, 0.02f, 0.05f, 0.075f, 0.018f, 9, Cream, Cream * 0.86f); Mug(0.02f, 0.018f, -0.05f); }
            else
            {
                // 오목한 그릇, 집게와 가위, 붕대 두 말이, 알약
                Puff(-0.12f, 0.018f, 0.02f, 0.07f, 0.03f, 0.04f, Silver); Band(-0.02f, -0.08f, 0.06f, 0.05f, 0.01f, 0.0185f, Steel); Band(0.0f, 0.06f, 0.08f, -0.06f, 0.009f, 0.0189f, Steel * 1.3f);
                foreach (float s in s_Two) Lying(0.22f, s * 0.11f, 0.032f, 0.035f, Cream, Cream * 0.8f, 7);
            }
            for (int i = 0; i < 6; i++) Flat(F(0.12f, 0.32f), 0.003f + i * 0.0002f, F(-0.2f, 0.2f), 0.009f, 0.009f, i % 2 == 0 ? Cream : Gay(i), F(0f, 1.5f));
        }

        /// <summary>뜯겨 찌그러진 빈 종이 상자: 위가 열려 속이 비었다.</summary>
        void Carton()
        {
            var c = Card * F(0.84f, 1f);
            float w = 0.2f, d = 0.15f, h = 0.13f;
            Flat(0f, 0.008f, 0f, w, d, c * 0.5f);
            foreach (float s in s_Two)
            {
                float lean = F(0.01f, 0.05f);
                Sheet(s * w, 0.002f, -d, s * w, 0.002f, d, s * (w + lean), h, d, s * (w + lean), h * 0.9f, -d, c * 0.9f);
                Sheet(-w, 0.002f, s * d, w, 0.002f, s * d, w + lean, h * 0.9f, s * d, -w - lean, h, s * d, c);
                // 젖혀진 날개
                Sheet(s * (w + lean), h, -d * 0.9f, s * (w + lean), h, d * 0.9f, s * (w + lean + 0.11f), h - 0.07f, d * 0.85f, s * (w + lean + 0.11f), h - 0.06f, -d * 0.85f, c * 1.1f);
                Sheet(-w * 0.9f, h * 0.95f, s * d, w * 0.9f, h * 0.95f, s * d, w * 0.85f, 0.05f, s * (d + 0.14f), -w * 0.85f, 0.06f, s * (d + 0.14f), c * 1.05f);
            }
            for (int i = 0; i < 4; i++) Flat(F(-0.12f, 0.12f), 0.012f + i * 0.006f, F(-0.08f, 0.08f), 0.06f, 0.04f, i % 2 == 0 ? Paper : Reed, F(0f, 3f));
        }

        /// <summary>엎어진 양동이와 번진 물자국.</summary>
        void Pail()
        {
            var c = m_Set.Turn % 2 == 0 ? T(0.34f, 0.46f, 0.5f) : Silver * 0.78f;
            Disc(0.12f, 0.0022f, 0.02f, 0.17f, Bed0 * 0.72f, 11); Disc(0.24f, 0.0027f, -0.07f, 0.07f, Bed0 * 0.66f, 8);
            Lying(-0.13f, -0.02f, 0.115f, 0.12f, c, c * 0.5f, 9);
            for (int i = 0; i < 5; i++) { float a = i * 0.5f, b = a + 0.5f; Beam(-0.13f + Cos(a) * 0.13f, 0.01f, 0.11f + Sin(a) * 0.1f, -0.13f + Cos(b) * 0.13f, 0.01f, 0.11f + Sin(b) * 0.1f, 0.005f, Steel * 1.4f); }
            if (m_Set.Trade != RoomTrade.Work) { Puff(0.14f, 0.003f, 0.12f, 0.1f, 0.03f, 0.06f, Cream * 0.72f); }
        }

        /// <summary>넘어진 책상 등.</summary>
        void FallenLamp()
        {
            var c = Gay(4);
            Lying(0f, -0.25f, 0.075f, 0.014f, c * 0.9f, c, 9);
            Beam(0f, 0.075f, -0.24f, 0.02f, 0.1f, 0f, 0.009f, Brass); Beam(0.02f, 0.1f, 0f, 0f, 0.07f, 0.16f, 0.009f, Brass * 0.9f);
            for (int i = 0; i < 7; i++) { float a = i * 6.2832f / 7f, b = (i + 1) * 6.2832f / 7f, m0 = (a + b) * 0.5f; Quad(new P(Cos(a) * 0.035f, 0.09f + Sin(a) * 0.035f, 0.15f), new P(Cos(b) * 0.035f, 0.09f + Sin(b) * 0.035f, 0.15f), new P(Cos(b) * 0.088f, 0.09f + Sin(b) * 0.088f, 0.28f), new P(Cos(a) * 0.088f, 0.09f + Sin(a) * 0.088f, 0.28f), new P(Cos(m0), Sin(m0), -0.3f), c * (0.85f + 0.1f * (i % 2))); }
            for (int i = 0; i < 5; i++) Flat(F(-0.15f, 0.15f), 0.003f + i * 0.0003f, F(0.24f, 0.33f), F(0.008f, 0.02f), F(0.006f, 0.014f), Glass, F(0f, 3f));
            float px = 0f, pz = -0.3f;
            for (int i = 0; i < 4; i++) { float x = Sin(i * 1.7f + 1f) * 0.14f, z = -0.2f + i * 0.1f; Band(px, pz, x, z, 0.009f, 0.004f + i * 0.0003f, Rubber); px = x; pz = z; }
        }

        void Books()
        {
            for (int i = 0; i < 5; i++)
            {
                float x = F(-0.28f, 0.28f), z = -0.22f + i * 0.11f, t = F(-1.4f, 1.4f); var c = Gay(i * 2 + 1);
                if (i == 2) { Flat(x, 0.004f, z, 0.13f, 0.095f, c, t); Flat(x, 0.012f, z, 0.12f, 0.085f, Paper, t); Flat(x, 0.0125f, z, 0.004f, 0.085f, Paper * 0.6f, t); continue; }
                float h = F(0.022f, 0.045f), ca = Cos(t), sa = Sin(t);
                // 비스듬히 놓인 책: 옆면 셋은 종이, 하나는 등
                P On(float a, float b, float y) => new P(x + a * ca - b * sa, y, z + a * sa + b * ca);
                Flat(x, h, z, 0.075f, 0.1f, c, t);
                foreach (float s in s_Two) { Quad(On(s * 0.075f, -0.1f, 0.001f), On(s * 0.075f, 0.1f, 0.001f), On(s * 0.075f, 0.1f, h), On(s * 0.075f, -0.1f, h), new P(s * ca, 0f, s * sa), s > 0f ? c * 0.8f : Paper * 0.9f); Quad(On(-0.075f, s * 0.1f, 0.001f), On(0.075f, s * 0.1f, 0.001f), On(0.075f, s * 0.1f, h), On(-0.075f, s * 0.1f, h), new P(-s * sa, 0f, s * ca), Paper * 0.82f); }
            }
            Strewn(3, 0.38f, 0.3f);
        }

        void Tools()
        {
            Disc(0.05f, 0.0022f, 0f, 0.2f, Bed0 * 0.6f, 11);
            // 기름걸레, 렌치, 망치, 톱니와 나사
            Puff(-0.2f, 0f, 0.1f, 0.1f, 0.025f, 0.08f, Gay(0)); Puff(-0.14f, 0.008f, 0.15f, 0.06f, 0.03f, 0.05f, Gay(0) * 0.9f);
            Beam(-0.02f, 0.012f, -0.18f, 0.08f, 0.012f, 0.06f, 0.011f, Tin * 0.9f); Block(0.09f, 0.003f, 0.09f, 0.032f, 0.02f, 0.028f, Tin * 0.9f);
            Beam(0.14f, 0.014f, -0.2f, 0.26f, 0.014f, 0.08f, 0.013f, Wood * 1.1f); Beam(0.2f, 0.022f, 0.11f, 0.32f, 0.022f, 0.06f, 0.02f, Steel * 1.4f);
            Cyl(-0.18f, 0.001f, -0.14f, 0.06f, 0.06f, 0.022f, 9, T(0.5f, 0.42f, 0.34f), Tin * 0.7f); Disc(-0.18f, 0.0235f, -0.14f, 0.022f, Ink, 6);
            for (int i = 0; i < 6; i++) Slab(F(-0.3f, 0.3f), 0f, F(-0.22f, 0.22f), 0.009f, 0.012f, 0.009f, i % 2 == 0 ? Brass * 0.8f : Tin * 0.7f);
        }

        void Tins()
        {
            for (int i = 0; i < 5; i++)
            {
                float x = -0.24f + i * 0.12f, z = F(-0.14f, 0.14f); var c = Gay(i);
                if (i % 2 == 0) Lying(x, z, 0.04f, 0.05f, c, Tin, 7); else { Cyl(x, 0.001f, z, 0.042f, 0.042f, 0.095f, 7, c, Steel); Ring(x, 0.03f, z, 0.0432f, 0.03f, 7, Cream); }
            }
            if (m_Set.Trade == RoomTrade.Work) { Disc(0.1f, 0.0022f, 0.02f, 0.17f, Gay(2) * 0.9f, 11); Disc(0.24f, 0.0026f, -0.08f, 0.07f, Gay(2) * 0.9f, 8); }
        }

        void Plates()
        {
            Cyl(-0.16f, 0.001f, 0.05f, 0.05f, 0.09f, 0.016f, 10, Cream, Cream * 0.9f); Disc(-0.16f, 0.0178f, 0.05f, 0.055f, Gay(1), 9);
            // 깨진 접시: 서로 떨어진 조각들
            for (int i = 0; i < 6; i++) { float a = i * 1.0472f + F(0f, 0.3f), r = F(0.06f, 0.13f), x = 0.12f + Cos(a) * r, z = -0.06f + Sin(a) * r; Tri2(x, 0.012f, z, x + Cos(a + 0.5f) * 0.07f, 0.004f, z + Sin(a + 0.5f) * 0.07f, x + Cos(a - 0.5f) * 0.07f, 0.004f, z + Sin(a - 0.5f) * 0.07f, i % 2 == 0 ? Cream : Gay(1)); }
            Band(-0.05f, 0.2f, 0.12f, 0.16f, 0.012f, 0.005f, Silver); Flat(0.14f, 0.006f, 0.155f, 0.022f, 0.016f, Silver, -0.2f); Band(-0.28f, -0.16f, -0.12f, -0.2f, 0.011f, 0.005f, Silver * 0.9f);
            Lying(0.02f, 0.06f, 0.036f, 0.04f, Gay(3), Ink, 7);
        }

        /// <summary>쌓다 무너진 나무 토막과 굴러간 공, 종이접기.</summary>
        void ToyBlocks()
        {
            for (int i = 0; i < 7; i++) { float x = F(-0.24f, 0.24f), z = -0.2f + i * 0.055f, s = F(0.026f, 0.04f); Slab(x, 0f, z, s, s * 1.8f, s * 0.68f, Gay(i)); if (i == 2) Block(x + 0.01f, s * 1.8f, z, 0.024f, 0.045f, 0.018f, Gay(5)); }
            Ball(0.22f, 0.052f, 0.18f, 0.058f, Gay(2), 8);
            Tri2(-0.25f, 0.003f, 0.2f, -0.12f, 0.003f, 0.22f, -0.18f, 0.04f, 0.16f, Cream); Tri2(-0.25f, 0.003f, 0.2f, -0.18f, 0.04f, 0.16f, -0.2f, 0.003f, 0.11f, Cream * 0.85f);
        }

        void Satchel()
        {
            var c = Tint.Mix(Gay(4), Wood, 0.3f);
            Puff(-0.08f, 0f, -0.02f, 0.18f, 0.095f, 0.13f, c); Block(-0.08f, 0.088f, -0.06f, 0.15f, 0.014f, 0.08f, c * 0.8f); foreach (float s in s_Two) Flat(-0.08f + s * 0.08f, 0.104f, -0.02f, 0.012f, 0.1f, Brass * 0.8f);
            Beam(0.1f, 0.014f, -0.1f, 0.22f, 0.014f, 0.06f, 0.013f, c * 0.7f); Beam(0.22f, 0.014f, 0.06f, 0.08f, 0.014f, 0.14f, 0.013f, c * 0.7f);
            Flat(0.16f, 0.003f, 0.16f, 0.08f, 0.055f, Paper, 0.4f); Flat(0.24f, 0.004f, -0.14f, 0.055f, 0.075f, Gay(1), 0.7f); Beam(0.02f, 0.008f, 0.2f, 0.16f, 0.008f, 0.23f, 0.006f, Gold);
        }

        /// <summary>떨어진 베개나 방석과 삐져나온 솜.</summary>
        void Cushion()
        {
            var c = White ? Cream * 0.95f : Gay(1);
            Puff(-0.04f, 0f, 0f, 0.2f, 0.085f, 0.15f, c);
            if (White) foreach (float s in s_Two) Flat(-0.04f + s * 0.07f, 0.0865f, 0f, 0.008f, 0.07f, Gay(1)); else Flat(-0.04f, 0.0865f, 0f, 0.05f, 0.05f, Gay(3), 0.785f);
            for (int i = 0; i < 4; i++) Ball(F(0.18f, 0.26f), 0.018f, F(-0.2f, 0.2f), F(0.022f, 0.036f), T(0.86f, 0.84f, 0.78f), 5);
        }

        void Bottles()
        {
            var g = new[] { T(0.26f, 0.42f, 0.28f), T(0.44f, 0.28f, 0.16f), T(0.52f, 0.64f, 0.66f) };
            for (int i = 0; i < 3; i++) { float x = -0.18f + i * 0.17f; var c = g[(i + m_Set.Turn) % 3]; if (i == 1) { Cyl(x, 0.001f, 0.06f, 0.036f, 0.036f, 0.13f, 7, c, c); Cyl(x, 0.131f, 0.06f, 0.03f, 0.013f, 0.06f, 7, c, Cream); } else { Lying(x, -0.05f, 0.036f, 0.075f, c, c * 0.8f, 7); Lying(x, 0.06f, 0.014f, 0.035f, c * 1.1f, Ink, 5); } }
            for (int i = 0; i < 6; i++) Flat(F(-0.26f, 0.26f), 0.004f + i * 0.0003f, F(-0.2f, 0.2f), F(0.01f, 0.025f), F(0.006f, 0.015f), g[i % 3] * 1.2f, F(0f, 3f));
        }

        void FlatPallet()
        {
            var c = T(0.55f, 0.43f, 0.29f);
            for (int i = -1; i <= 1; i++) Slab(0f, 0f, i * 0.38f, 0.52f, 0.075f, 0.04f, c * 0.72f);
            for (int i = 0; i < 6; i++) if (i != (int)(m_Q.Seed % 6)) Block(-0.45f + i * 0.18f, 0.076f, 0f, 0.07f, 0.018f, 0.43f, c * F(0.82f, 1.08f));
            Strewn(2, 0.5f, 0.3f);
        }

        void Coil()
        {
            var c = m_Set.Trade == RoomTrade.Work ? T(0.64f, 0.42f, 0.18f) : Reed;
            for (int k = 0; k < 2; k++) { float r = 0.19f - k * 0.05f, y = 0.018f + k * 0.01f; for (int i = 0; i < 8; i++) { float a = i * 0.7854f, b = a + 0.7854f; Beam(Cos(a) * r, y, Sin(a) * r, Cos(b) * r, y, Sin(b) * r, 0.017f, c * (0.86f + 0.07f * ((i + k) % 3))); } }
            Beam(0.19f, 0.015f, 0f, 0.26f, 0.015f, 0.24f, 0.014f, c);
        }

        // ── 벽에 붙은 것: 뒤(-z)가 벽이다 ─────────────────

        void LeanPlanks()
        {
            float back = -m_Q.Hz + 0.03f;
            for (int i = 0; i < 4; i++) { float x = -0.33f + i * 0.2f + F(-0.03f, 0.03f), h = F(0.75f, 1.3f); Beam(x, 0.01f, m_Q.Hz - 0.05f - i % 2 * 0.06f, x + F(-0.06f, 0.06f), h, back + i % 2 * 0.02f, 0.021f, Plank * F(0.72f, 1f)); Beam(x + 0.045f, 0.01f, m_Q.Hz - 0.05f - i % 2 * 0.06f, x + 0.045f + F(-0.03f, 0.03f), h - 0.02f, back + i % 2 * 0.02f, 0.021f, Plank * F(0.72f, 1f)); }
            Slab(0.22f, 0f, 0.04f, 0.2f, 0.04f, 0.05f, Plank * 0.8f);
        }

        /// <summary>벽에 세워 기댄 네모판: 밑은 앞, 위는 벽에 닿는다.</summary>
        void Leaning(float x, float half, float high, float front, float lift, Tint c, float y0 = 0.004f)
        {
            float back = -m_Q.Hz + 0.03f, k = (front - back) / high;
            P At(float u, float y, float off) => new P(u, y, front - (y - y0) * k + off);
            var n = new P(0f, k, 1f);
            Quad(At(x - half, y0, lift), At(x + half, y0, lift), At(x + half, high, lift), At(x - half, high, lift), n, c);
            if (lift > 0.02f) { foreach (float s in s_Two) Quad(At(x + s * half, y0, 0f), At(x + s * half, y0, lift), At(x + s * half, high, lift), At(x + s * half, high, 0f), new P(s, 0f, 0f), c * 0.76f); Quad(At(x - half, high, 0f), At(x + half, high, 0f), At(x + half, high, lift), At(x - half, high, lift), new P(0f, 1f, 0f), c * 1.1f); }
        }

        void LeanFrames()
        {
            for (int i = 0; i < 3; i++)
            {
                float x = -0.3f + i * 0.26f, w = 0.17f + i % 2 * 0.05f, h = F(0.42f, 0.72f), f = 0.01f + i * 0.045f; var c = i % 2 == 0 ? Wood * 0.9f : Gold * 0.75f;
                Leaning(x, w, h, f, 0.022f, c);
                float y = h * 0.5f;
                Leaning(x, w - 0.035f, h - 0.035f, f, 0.024f, m_Set.Trade == RoomTrade.Class ? T(0.2f, 0.32f, 0.27f) : White ? Cream * 0.9f : Tint.Mix(Gay(i), Paper, 0.35f), 0.04f);
            }
        }

        void Rolls()
        {
            for (int i = 0; i < 3; i++)
            {
                var c = Tint.Mix(Gay(i * 2), Card, 0.3f);
                float r = 0.075f - i * 0.008f, z = -m_Q.Hz + 0.085f + (i == 1 ? 0.145f : i == 2 ? 0.07f : 0f), y = i == 2 ? 0.115f : 0f, l = 0.58f - i * 0.06f;
                // x 쪽으로 누운 두루마리
                for (int k = 0; k < 7; k++) { float a = k * 0.8976f, b = a + 0.8976f, m0 = (a + b) * 0.5f; if (Sin(m0) < -0.7f) continue; Quad(new P(-l, y + r + Sin(a) * r, z + Cos(a) * r), new P(-l, y + r + Sin(b) * r, z + Cos(b) * r), new P(l, y + r + Sin(b) * r, z + Cos(b) * r), new P(l, y + r + Sin(a) * r, z + Cos(a) * r), new P(0f, Sin(m0), Cos(m0)), c * (0.82f + 0.1f * (k % 3))); }
                foreach (float s in s_Two) for (int k = 1; k < 6; k++) { float a = k * 0.8976f, b = a + 0.8976f; Tri(new P(s * l, y + r, z + r), new P(s * l, y + r + Sin(a) * r, z + Cos(a) * r), new P(s * l, y + r + Sin(b) * r, z + Cos(b) * r), new P(s, 0f, 0f), c * 0.6f); }
                foreach (float s in s_Two) Slab(s * l * 0.6f, y + r * 1.98f, z, 0.012f, 0.005f, 0.03f, Cream * 0.8f);
            }
        }

        void LeanChairs()
        {
            for (int i = 0; i < 3; i++)
            {
                float x = -0.14f + i * 0.14f, f = -0.02f + i * 0.06f, back = -m_Q.Hz + 0.04f + i * 0.055f, h = 0.84f; var c = Gay(i == 1 ? 0 : 2); var pipe = Silver * 0.7f;
                foreach (float s in s_Two) Beam(x + s * 0.19f, 0.01f, f, x + s * 0.19f, h, back, 0.012f, pipe);
                Beam(x - 0.19f, h, back, x + 0.19f, h, back, 0.012f, pipe);
                P At(float u, float y) => new P(u, y, f + (back - f) * y / h + 0.016f);
                foreach (var (lo, hi) in new[] { (0.28f, 0.58f), (0.64f, 0.8f) }) Quad(At(x - 0.175f, lo), At(x + 0.175f, lo), At(x + 0.175f, hi), At(x - 0.175f, hi), new P(0f, 0.1f, 1f), lo < 0.5f ? c : c * 0.9f);
            }
        }

        void Sacks()
        {
            var c = m_Set.Trade == RoomTrade.Diner ? T(0.78f, 0.72f, 0.6f) : T(0.58f, 0.48f, 0.34f);
            for (int i = 0; i < 3; i++) { float x = -0.35f + i * 0.35f, h = F(0.17f, 0.24f); Puff(x, 0f, -0.02f, 0.165f, h, 0.17f, c * F(0.85f, 1.05f)); Flat(x, h + 0.002f, -0.02f, 0.055f, 0.055f, Gay(i), 0.3f); }
            Puff(-0.16f, 0.17f, -0.04f, 0.18f, 0.17f, 0.15f, c * 0.95f); Cyl(-0.16f, 0.33f, -0.04f, 0.045f, 0.02f, 0.06f, 7, c * 0.8f, c * 0.7f);
            for (int i = 0; i < 5; i++) Flat(F(-0.4f, 0.4f), 0.003f + i * 0.0003f, F(0.17f, 0.21f), F(0.01f, 0.03f), F(0.006f, 0.014f), m_Set.Trade == RoomTrade.Work ? T(0.62f, 0.6f, 0.56f) : Reed, F(-0.4f, 0.4f));
        }

        void LeanMattress()
        {
            var c = White ? Cream * 0.88f : Tint.Mix(Gay(1), Cream, 0.65f);
            Leaning(0f, 0.86f, 0.86f, 0.0f, 0.13f, c);
            for (int i = 0; i < 6; i++) Leaning(-0.72f + i * 0.288f, 0.035f, 0.85f, 0.0f, 0.132f, Tint.Mix(Gay(1), c, 0.35f), 0.01f);
            Leaning(0.3f, 0.16f, 0.5f, 0.0f, 0.1345f, c * 0.72f, 0.2f);
        }

        void LeanBroom()
        {
            float back = -m_Q.Hz + 0.03f;
            Beam(-0.1f, 0.14f, 0.06f, -0.2f, 1.25f, back, 0.012f, Plank); Tub(-0.1f, 0f, 0.07f, 0.12f, 0.03f, 0.05f, 0.022f, 0.16f, Reed);
            Beam(0.02f, 0.06f, 0.08f, 0.08f, 1.12f, back, 0.011f, Plank * 0.8f); Puff(0.02f, 0f, 0.09f, 0.12f, 0.07f, 0.07f, Cream * 0.66f);
            Slab(0.23f, 0f, 0.06f, 0.1f, 0.02f, 0.1f, Gay(2)); Beam(0.23f, 0.03f, -0.04f, 0.23f, 0.5f, back + 0.02f, 0.01f, Gay(2) * 0.9f);
        }

        /// <summary>벽에 밀어 둔 수액대.</summary>
        void WallStand()
        {
            var c = Silver * 0.88f;
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f; Beam(0f, 0.07f, 0f, Cos(a) * 0.17f, 0.03f, Sin(a) * 0.17f, 0.011f, c * 0.8f); Block(Cos(a) * 0.17f, 0.002f, Sin(a) * 0.17f, 0.013f, 0.024f, 0.013f, Rubber * 1.3f); }
            Beam(0f, 0.06f, 0f, 0f, 1.62f, 0f, 0.011f, c); Beam(-0.12f, 1.6f, 0f, 0.12f, 1.6f, 0f, 0.008f, c);
            foreach (float s in s_Two) Beam(s * 0.12f, 1.6f, 0f, s * 0.12f, 1.55f, 0.02f, 0.006f, c);
            Block(0.12f, 1.32f, 0.02f, 0.05f, 0.22f, 0.016f, T(0.68f, 0.78f, 0.75f)); Face(0.12f, 1.42f, 0.0375f, 0.03f, 0.035f, Cream);
            float py = 1.32f, px = 0.12f;
            for (int i = 0; i < 5; i++) { float y = 1.14f - i * 0.14f, x = 0.12f + Sin(i * 1.2f) * 0.05f; Beam(px, py, 0.02f, x, y, 0.02f, 0.004f, Glass * 0.9f); px = x; py = y; }
        }

        void LeanCrutches()
        {
            float back = -m_Q.Hz + 0.03f;
            foreach (float s in s_Two)
            {
                float x = s * 0.12f, t = x + s * 0.04f, h = s > 0f ? 1.18f : 1.08f;
                foreach (float e in s_Two) Beam(x, 0.02f, 0.08f, t + e * 0.05f, h, back, 0.01f, Plank);
                Beam(t - 0.08f, h + 0.01f, back + 0.01f, t + 0.08f, h + 0.01f, back + 0.01f, 0.021f, Gay(1)); Beam(x - 0.03f, h * 0.55f, -0.01f, x + 0.05f, h * 0.55f, -0.01f, 0.011f, Plank * 0.8f);
                Slab(x, 0f, 0.085f, 0.016f, 0.03f, 0.016f, Rubber * 1.2f);
            }
        }

        void BlanketPile()
        {
            float y = 0f;
            for (int i = 0; i < 4; i++) { float h = F(0.055f, 0.085f); var c = White ? (i % 2 == 0 ? Cream * 0.92f : Tint.Mix(Gay(1), Cream, 0.4f)) : Tint.Mix(Gay(i), Cream, 0.15f); Puff(F(-0.05f, 0.02f), y, -0.02f + F(-0.02f, 0.02f), 0.3f - i * 0.012f, h, 0.18f, c); Block(-0.01f, y + h * 0.2f, 0.145f, 0.27f, h * 0.3f, 0.016f, c * 0.75f); y += h * 0.96f; }
            Puff(0.33f, 0f, 0.05f, 0.085f, 0.09f, 0.12f, White ? Cream * 0.8f : Gay(4));
        }

        void NewsPile()
        {
            for (int k = 0; k < 2; k++)
            {
                float x = -0.22f + k * 0.42f, h = k == 0 ? F(0.24f, 0.4f) : F(0.12f, 0.22f); bool books = m_Set.Trade == RoomTrade.Class || m_Set.Trade == RoomTrade.Exam;
                int n = Math.Max(3, (int)(h / 0.055f));
                for (int i = 0; i < n; i++) Block(x + F(-0.012f, 0.012f), 0.002f + h * i / n, -0.02f + F(-0.01f, 0.01f), 0.15f, h / n * 0.96f, 0.12f, books ? Tint.Mix(Gay(i + k), Card, 0.4f) : Paper * F(0.68f, 0.96f));
                if (!books) { Flat(x, h + 0.004f, -0.02f, 0.165f, 0.006f, Card * 0.7f); Flat(x, h + 0.0046f, -0.02f, 0.006f, 0.135f, Card * 0.7f); Flat(x - 0.06f, h + 0.0034f, 0.03f, 0.06f, 0.035f, Ink * 2.2f); }
            }
            Flat(0.02f, 0.003f, 0.14f, 0.1f, 0.05f, Paper * 0.9f, 0.3f);
        }

        void LeanPipes()
        {
            float back = -m_Q.Hz + 0.04f;
            for (int i = 0; i < 5; i++) { float x = -0.3f + i * 0.14f; Beam(x, 0.02f, 0.09f - i % 2 * 0.05f, x + F(-0.07f, 0.07f), F(0.8f, 1.35f), back, 0.02f, i % 3 == 0 ? T(0.5f, 0.33f, 0.22f) : i % 3 == 1 ? Tin * 0.8f : T(0.34f, 0.44f, 0.42f)); }
            foreach (float s in s_Two) Lying(0.25f + s * 0.055f, 0.06f, 0.045f, 0.07f, Tin * 0.72f, Ink, 7);
        }
    }
}
