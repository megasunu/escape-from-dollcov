using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 진지와 은거지(<see cref="CampRules"/>)의 살림 모양. 길과 바닥의 그물에 함께 담겨 그리는 횟수가 늘지 않는다.
    /// 바닥에서 <see cref="Low"/> 넘게 솟는 것은 벽이나 키 큰 물건에 등을 붙인 것뿐이다. 모음과 그 지도의 물건은 CampPaint.Hoard.cs 에 있다.
    /// </summary>
    public sealed partial class CampPaint
    {
        /// <summary>트인 바닥에서 솟는 가장 큰 높이와, 벽에 붙은 것의 가장 큰 높이 (m).</summary>
        public const float Low = 0.25f, High = 1.75f;
        /// <summary>깔리는 것의 바탕 높이: 맨땅, 포장, 건물 안. 앞서 깔린 꾸밈과 흔적의 위다.</summary>
        public const float BareY = 0.068f, PavedY = 0.08f, IndoorY = 0.112f;
        /// <summary>눈에 보이는 바닥의 윗면: 맨땅, 포장, 건물 안. 살림의 키는 여기서 잰다.</summary>
        public const float BareTop = 0.045f, PavedTop = 0.056f, FloorTop = 0.1f;

        static Tint T(float r, float g, float b) => new Tint(r, g, b);
        static Tint Rgb(int c) => T(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
        static readonly Tint Paper = T(0.84f, 0.79f, 0.66f), Ink = T(0.17f, 0.16f, 0.17f), Wood = T(0.5f, 0.37f, 0.24f), Plank = T(0.6f, 0.47f, 0.32f), Bark = T(0.34f, 0.25f, 0.18f), Steel = T(0.24f, 0.25f, 0.27f), Tin = T(0.62f, 0.63f, 0.62f), Brass = T(0.78f, 0.6f, 0.26f),
            Red = T(0.68f, 0.24f, 0.21f), Cream = T(0.88f, 0.84f, 0.74f), Silver = T(0.76f, 0.77f, 0.78f), Water = T(0.38f, 0.56f, 0.66f), Glass = T(0.66f, 0.78f, 0.78f), Amber = T(0.94f, 0.68f, 0.28f), Reed = T(0.7f, 0.61f, 0.36f), Leaf = T(0.33f, 0.42f, 0.22f),
            Net = T(0.26f, 0.42f, 0.4f), Skin = T(0.9f, 0.78f, 0.68f), Snow = T(0.88f, 0.9f, 0.93f), Card = T(0.64f, 0.5f, 0.34f), Gold = T(0.82f, 0.66f, 0.32f), Rubber = T(0.13f, 0.13f, 0.14f);
        static readonly Tint[] s_Gay = { T(0.72f, 0.3f, 0.28f), T(0.3f, 0.48f, 0.6f), T(0.82f, 0.64f, 0.3f), T(0.42f, 0.56f, 0.38f), T(0.6f, 0.42f, 0.62f), T(0.86f, 0.62f, 0.6f) };
        static readonly Tint[] s_Hair = { T(0.38f, 0.25f, 0.17f), T(0.78f, 0.6f, 0.34f), T(0.22f, 0.2f, 0.22f), T(0.72f, 0.44f, 0.5f), T(0.6f, 0.62f, 0.7f) };

        readonly MapPlan m_Plan;
        readonly CampRules m_Rules;
        readonly GroundPaint m_Ground;
        readonly bool m_Snow;
        IGroundPen m_Pen;
        GroundSurf m_Into;
        CampSite m;
        CampPiece p;
        float m_Base, m_Floor, m_Sin, m_Cos;
        uint m_R;
        // 편의 빛깔: 옷, 바지, 깃, 완장(없으면 깃)
        Tint m_Coat, m_Dark, m_Trim, m_Arm;

        /// <summary>그리지 않고 건너뛸 자리 (x, z, 반지름): 판마다 다르게 놓인 길가 소품과 겹치는 것.</summary>
        public Func<float, float, float, bool> Blocked;

        public CampPaint(MapPlan plan, CampRules rules, GroundPaint ground, bool snow) { m_Plan = plan; m_Rules = rules; m_Ground = ground; m_Snow = snow; }

        /// <summary>가운데가 이 칸에 드는 진지를 그린다. into 는 담을 그물의 갈래다.</summary>
        public IEnumerable<int> Draw(IGroundPen pen, GroundSurf into, float x0, float z0, float x1, float z1)
        {
            foreach (var s in m_Rules.Sites)
            {
                if (s.X < x0 || s.X >= x1 || s.Z < z0 || s.Z >= z1) continue;
                CampPiece? radio = null, table = null;
                foreach (var q in s.Pieces)
                {
                    if (Blocked != null && Blocked(q.X, q.Z, q.Radius)) continue;
                    m_Pen = pen; m_Into = into;
                    Begin(s, q);
                    Thing();
                    if (q.Kind == CampThing.Radio) radio = q;
                    if (q.Kind == CampThing.Table) table = q;
                    yield return 1;
                }
                if (radio == null || table == null) continue;
                m_Pen = pen; m_Into = into;
                Begin(s, radio.Value);
                Wire(radio.Value, table.Value);
                yield return 1;
            }
        }

        void Begin(CampSite s, CampPiece q)
        {
            m = s; p = q;
            m_R = q.Seed | 1u;
            for (int i = 0; i < 4; i++) Next();
            m_Sin = Sin(q.Yaw); m_Cos = Cos(q.Yaw);
            m_Floor = s.Indoors ? FloorTop : 0f;
            var top = m_Ground.TopAt(q.X, q.Z);
            m_Base = s.Indoors ? IndoorY : top == GroundPaint.Top.Slab || top == GroundPaint.Top.Paved ? PavedY : BareY;
            Colors(s);
        }

        void Colors(CampSite s)
        {
            m_Coat = Rgb(s.Band.Coats[0]); m_Dark = Rgb(s.Band.Pants[0]); m_Trim = Rgb(s.Band.Trim); m_Arm = s.Band.Armband >= 0 ? Rgb(s.Band.Armband) : m_Trim;
        }

        bool Port => m.Place == MapLayout.Port || m.Place == MapLayout.Factory;
        bool Town => m.Place == MapLayout.Downtown;
        bool Woods => m.Place == MapLayout.Woods;
        bool Resort => m.Place == MapLayout.Resort;
        bool Field => m.Place == MapLayout.Snow;
        bool Marsh => m.Place == MapLayout.Marsh;

        void Thing()
        {
            switch (p.Kind)
            {
                case CampThing.Carpet: Carpet(); break;
                case CampThing.Bed: Bed(); break;
                case CampThing.Table: Table(); break;
                case CampThing.Radio: Radio(); break;
                case CampThing.Flag: if (p.Hug) Flag(); else FlatFlag(); break;
                case CampThing.Board: Board(); break;
                case CampThing.Line: Hangings(); break;
                case CampThing.Cans: Cans(); break;
                case CampThing.Guns: Guns(); break;
                case CampThing.Lookout: Lookout(); break;
                case CampThing.LocalA: LocalA(); break;
                case CampThing.LocalB: LocalB(); break;
                case CampThing.Lantern: Lantern(0f, 0f); break;
                case CampThing.Dolls: Dolls(); break;
                case CampThing.Springs: Springs(); break;
                case CampThing.Buttons: Buttons(); break;
                default: Oddities(); break;
            }
        }

        // ── 함께 쓰는 살림 ───────────────────────────

        void Carpet()
        {
            var body = Resort ? T(0.5f, 0.2f, 0.22f) : Marsh ? Reed * 0.85f : Tint.Mix(m_Coat, Wood, 0.35f);
            float x = p.Hx, z = p.Hz;
            Flat(0f, 0.004f, 0f, x, z, m_Trim * 0.8f);
            Flat(0f, 0.007f, 0f, x - 0.07f, z - 0.07f, body);
            Flat(0f, 0.010f, 0f, x - 0.2f, z - 0.2f, body * 1.25f);
            Flat(0f, 0.013f, 0f, x - 0.24f, z - 0.24f, body * 0.9f);
            for (int i = -2; i <= 2; i++) Flat(i * x * 0.36f, 0.016f, 0f, 0.1f, 0.1f, i % 2 == 0 ? m_Trim : m_Arm, 0.785f);
            for (int i = 0; i < 12; i++) foreach (float s in s_Two) Flat(s * (x + 0.02f) * 0.985f, 0.003f, -z + z * 2f * (i + 0.5f) / 12f, 0.02f, 0.012f, Cream * 0.9f);
        }

        void Bed()
        {
            bool e = m.Elite;
            float w = p.Hx, l = p.Hz;
            var mat = Port ? T(0.3f, 0.42f, 0.5f) : Town ? Card : Woods ? Leaf * 0.9f : Resort ? T(0.52f, 0.34f, 0.3f) : Field ? Plank * 0.85f : Marsh ? Reed : T(0.5f, 0.46f, 0.38f);
            var bag = Resort ? Cream : Field ? Tint.Mix(m_Dark, T(0.4f, 0.44f, 0.5f), 0.4f) : Tint.Mix(m_Coat, m_Dark, N(0, 3) * 0.3f);
            // 밑에 까는 것
            if (Woods)
            {
                Flat(0f, 0.004f, 0f, w, l, Bark * 0.8f);
                for (int i = 0; i < 26; i++) Flat(F(-w, w) * 0.82f, 0.008f + i * 0.0011f, F(-l, l) * 0.9f, F(0.06f, 0.1f), F(0.03f, 0.05f), Tint.Mix(Leaf, T(0.55f, 0.4f, 0.2f), Next()) * F(0.8f, 1.2f), F(0f, 3f));
            }
            else if (Marsh) for (int i = 0; i < 14; i++) Slab(0f, 0f, -l + l * 2f * (i + 0.5f) / 14f, w, 0.02f + i % 2 * 0.008f, l / 14f, Reed * F(0.78f, 1.1f));
            else if (Field) for (int i = 0; i < 7; i++) Slab(0f, 0f, -l + l * 2f * (i + 0.5f) / 7f, w, 0.045f, l / 7f - 0.025f, Plank * F(0.75f, 1.05f));
            else if (Town)
            {
                // 가게에서 가져온 방석 셋
                Slab(0f, 0f, 0f, w, 0.012f, l, Card);
                for (int i = 0; i < 3; i++) Puff(0f, 0.012f, l * (i - 1) * 0.63f, w * 0.9f, 0.045f, l * 0.3f, s_Gay[(i + N(0, 6)) % 6] * 0.85f);
            }
            else { Slab(0f, 0f, 0f, w, 0.025f, l, mat); if (Port) foreach (float s in s_Two) Flat(s * (w - 0.06f), 0.029f, 0f, 0.012f, l, mat * 1.4f); }
            float y = Town ? 0.05f : Field ? 0.045f : 0.032f;
            // 침낭이나 이불, 접어 젖힌 깃, 베개
            Puff(0f, y, -l * 0.2f, w * 0.84f, 0.085f, l * 0.74f, bag);
            for (int i = 0; i < 4; i++) Slab(0f, y, -l * 0.78f + i * l * 0.33f, w * 0.72f, 0.091f, 0.011f, Resort ? Gold : bag * 0.72f);
            Puff(0f, y + 0.045f, l * 0.4f, w * 0.8f, 0.06f, 0.13f, Resort ? Gold * 0.95f : Field ? T(0.72f, 0.64f, 0.52f) : m_Trim * 0.92f);
            foreach (float s in e ? s_Two : s_One) Puff(s * w * 0.42f, y, l * 0.77f, e ? w * 0.38f : w * 0.58f, 0.095f, 0.15f, Resort ? Cream * 1.05f : Tint.Mix(Cream, m_Coat, 0.25f) * F(0.85f, 1f));
            if (e)
            {
                // 정예의 것에는 조각보 덮개와 수놓은 표식
                for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) Flat((i - 1.5f) * w * 0.34f, y + 0.0935f, -l * 0.62f + k * 0.3f, w * 0.15f, 0.125f, i + k == 3 ? m_Arm : s_Gay[(i * 2 + k * 3 + (int)(m.Seed % 6)) % 6]);
            }
            if (Woods) Boughs(w, l);
            if (Port && C(0.6f)) NetPatch(0f, y + 0.096f, -l * 0.5f, w * 0.7f, 0.36f);
        }

        /// <summary>머리맡에 얹은 낮은 나뭇가지 지붕: 짧은 말뚝 위에 가지와 잎을 걸쳤다.</summary>
        void Boughs(float w, float l)
        {
            foreach (float s in s_Two) foreach (float z in new[] { l * 0.32f, l * 0.93f }) Beam(s * w * 0.95f, 0f, z, s * w * 0.95f, 0.165f, z, 0.022f, Bark);
            foreach (float s in s_Two) Beam(s * w * 0.95f, 0.158f, l * 0.25f, s * w * 0.95f, 0.158f, l, 0.018f, Bark * 1.1f);
            for (int i = 0; i < 6; i++) { float z = l * (0.3f + 0.13f * i); Beam(-w, 0.166f, z + F(-0.05f, 0.05f), w, 0.166f, z + F(-0.05f, 0.05f), 0.012f, Bark * F(0.9f, 1.3f)); }
            for (int i = 0; i < 16; i++) Leafy(F(-w, w) * 0.85f, F(0.166f, 0.176f), l * F(0.55f, 0.92f), F(0.09f, 0.14f));
        }
        void Leafy(float x, float y, float z, float r)
        {
            float a = F(0f, 6.28f), ca = Cos(a) * r, sa = Sin(a) * r;
            var c = Tint.Mix(Leaf, T(0.5f, 0.44f, 0.22f), F(0f, 0.5f)) * F(0.8f, 1.25f);
            Tri2(x - ca, y, z - sa, x + sa * 0.4f, y + 0.006f, z - ca * 0.4f, x + ca, y - 0.01f, z + sa, c);
            Tri2(x - ca, y, z - sa, x + ca, y - 0.01f, z + sa, x - sa * 0.4f, y + 0.006f, z + ca * 0.4f, c * 0.85f);
        }

        void Table()
        {
            float w = p.Hx, d = p.Hz, h = 0.15f;
            var top = Resort ? T(0.42f, 0.25f, 0.18f) : Field ? T(0.42f, 0.46f, 0.36f) : Plank;
            // 받침 둘 위에 널을 얹은 것이라 뒤질 상자로 보이지 않는다
            foreach (float s in s_Two) Slab(s * w * 0.68f, 0f, 0f, 0.06f, h - 0.02f, d * 0.8f, Port ? T(0.45f, 0.44f, 0.42f) : Wood * 0.8f);
            for (int i = 0; i < 4; i++) Block(0f, h - 0.02f, -d + d * 2f * (i + 0.5f) / 4f, w, 0.02f, d / 4f - 0.006f, top * F(0.85f, 1.1f));
            // 펼친 지도: 접은 금, 길, 물, 표시한 곳과 그은 줄
            float mw = w * 0.74f, md = d * 0.76f, y = h + 0.003f, turn = F(-0.14f, 0.14f);
            Flat(0f, y, 0f, mw, md, Paper, turn);
            for (int i = -1; i <= 1; i++) Flat(i * mw * 0.5f, y + 0.0012f, 0f, 0.004f, md, Paper * 0.74f, turn);
            Flat(0f, y + 0.0015f, 0f, mw, 0.004f, Paper * 0.74f, turn);
            Flat(-mw * 0.35f, y + 0.002f, md * 0.35f, mw * 0.35f, md * 0.3f, T(0.56f, 0.68f, 0.62f), turn + 0.3f);
            Flat(mw * 0.3f, y + 0.002f, -md * 0.3f, mw * 0.3f, md * 0.22f, T(0.62f, 0.66f, 0.46f), turn - 0.2f);
            float ax = -mw * 0.7f, az = -md * 0.6f;
            for (int i = 0; i < 4; i++)
            {
                float bx = ax + mw * 0.36f, bz = F(-md, md) * 0.6f;
                Band(ax, az, bx, bz, 0.008f, y + 0.003f, Ink);
                Disc(bx, y + 0.0035f, bz, 0.02f, i == 3 ? Red : m_Arm);
                ax = bx; az = bz;
            }
            foreach (float s in s_Two) Flat(ax, y + 0.0045f, az, 0.045f, 0.007f, Red, s * 0.785f);
            Beam(mw * 0.2f, y + 0.008f, -md * 0.9f, mw * 0.55f, y + 0.008f, -md * 0.6f, 0.007f, Gold);
            Mug(w * 0.84f, h, d * 0.6f);
            Cyl(-w * 0.85f, h, -d * 0.6f, 0.035f, 0.035f, 0.014f, 8, Brass, Cream);
            if (m.Elite) { Cyl(-w * 0.82f, h, d * 0.55f, 0.03f, 0.022f, 0.045f, 7, Cream, Amber); Slab(w * 0.84f, h, -d * 0.5f, 0.06f, 0.03f, 0.085f, m_Coat); Slab(w * 0.84f, h + 0.03f, -d * 0.5f, 0.055f, 0.02f, 0.08f, Red); }
        }

        void Mug(float x, float y, float z) { var c = s_Gay[N(0, 6)]; Cyl(x, y, z, 0.033f, 0.037f, 0.065f, 7, c, Bark * 0.6f); Block(x + 0.046f, y + 0.015f, z, 0.012f, 0.035f, 0.006f, c * 0.9f); }

        void Radio()
        {
            bool e = m.Elite;
            float w = e ? 0.2f : 0.15f, h = e ? 0.16f : 0.13f;
            var c = Resort ? T(0.4f, 0.26f, 0.18f) : Field ? T(0.4f, 0.44f, 0.36f) : Tint.Mix(Steel, m_Dark, 0.4f) * 1.25f;
            Flat(0f, 0.004f, 0f, p.Hx * 0.95f, p.Hz * 0.9f, m_Dark * 0.9f);
            Slab(-0.06f, 0f, -0.04f, w, h, 0.085f, c);
            // 앞판: 눈금 창, 소리 구멍, 손잡이 셋
            float f = 0.048f;
            Face(-0.06f - w * 0.45f, h * 0.68f, f, w * 0.4f, h * 0.18f, Amber);
            for (int i = 0; i < 3; i++) Face(-0.06f - w * 0.45f, h * (0.16f + i * 0.12f), f, w * 0.4f, 0.005f, Ink);
            for (int i = 0; i < 3; i++) Face(-0.06f + w * (0.2f + i * 0.28f), h * 0.66f, f, 0.014f, 0.014f, Cream);
            Face(-0.06f + w * 0.48f, h * 0.28f, f, w * 0.34f, h * 0.13f, m_Arm);
            Beam(-0.06f - w * 0.7f, h + 0.02f, -0.04f, -0.06f + w * 0.7f, h + 0.02f, -0.04f, 0.009f, Rubber);
            foreach (float s in s_Two) Beam(-0.06f + s * w * 0.7f, h, -0.04f, -0.06f + s * w * 0.7f, h + 0.02f, -0.04f, 0.009f, Rubber);
            // 벽에 기댔으면 높은 안테나, 트인 곳이면 눕혀 둔 안테나
            float ax = -0.06f + w * 0.85f;
            if (p.Hug) { Beam(ax, h, -0.1f, ax + 0.06f, e ? 1.3f : 0.95f, -0.12f, 0.007f, Tin); Ball(ax + 0.06f, e ? 1.3f : 0.95f, -0.12f, 0.014f, Red); }
            else Beam(ax, h, -0.08f, -p.Hx * 0.9f, h + 0.05f, -0.1f, 0.007f, Tin);
            // 수화기와 꼬인 줄
            Beam(0.16f, 0.022f, 0.1f, 0.3f, 0.022f, 0.06f, 0.018f, Rubber);
            Cyl(0.16f, 0.004f, 0.1f, 0.03f, 0.026f, 0.03f, 7, Rubber * 1.3f, Steel); Cyl(0.3f, 0.004f, 0.06f, 0.03f, 0.026f, 0.03f, 7, Rubber * 1.3f, Steel);
            for (int i = 0; i < 6; i++) Band(0.08f + i * 0.014f, 0.05f + (i % 2) * 0.03f, 0.094f + i * 0.014f, 0.05f + (i + 1) % 2 * 0.03f, 0.007f, 0.007f, Rubber);
        }

        /// <summary>무전기에서 탁자로 늘어진 전선. 벽과 물건에 닿으면 그만둔다.</summary>
        void Wire(CampPiece a, CampPiece b)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z, l = (float)Math.Sqrt(dx * dx + dz * dz), bow = F(-0.35f, 0.35f);
            int n = 2 + (int)(l / 0.22f);
            float px = a.X, pz = a.Z;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, k = Sin(t * 3.1416f) * bow + Sin(t * 9f) * 0.05f, x = a.X + dx * t - dz / l * k, z = a.Z + dz * t + dx / l * k;
                if (m_Plan.Hits(x, z, 0.05f) || m_Plan.Indoors(x, z, -0.1f) != m.Indoors) return;
                // 자리 기준으로 되돌려 그린다
                float ux = px - p.X, uz = pz - p.Z, vx = x - p.X, vz = z - p.Z;
                Band(ux * m_Cos - uz * m_Sin, ux * m_Sin + uz * m_Cos, vx * m_Cos - vz * m_Sin, vx * m_Sin + vz * m_Cos, 0.014f, 0.018f, Rubber);
                px = x; pz = z;
            }
        }

        void Flag()
        {
            bool e = m.Elite;
            float top = e ? 1.68f : 1.36f, w = e ? 0.72f : 0.56f, h = e ? 0.5f : 0.36f, x = -p.Hx + 0.06f, z = -0.06f;
            Beam(x, 0f, z, x, top, z, 0.016f, Field ? Tin : Wood);
            Ball(x, top, z, e ? 0.034f : 0.022f, e ? Gold : m_Trim);
            // 밑을 괸 돌이나 모래주머니
            for (int i = 0; i < 3; i++) Puff(x + (i - 1) * 0.07f + (i == 0 ? 0.03f : 0f), 0f, z + (i == 1 ? 0.07f : 0f), 0.06f, 0.06f, 0.05f, Port || Town ? T(0.5f, 0.48f, 0.44f) : T(0.56f, 0.49f, 0.36f));
            // 천은 가볍게 물결친다
            float Wave(float t) => z + Sin(t * 5f + 0.6f) * 0.022f * t;
            const int Parts = 4;
            for (int i = 0; i < Parts; i++)
            {
                float a = i / (float)Parts, b = (i + 1) / (float)Parts, xa = x + 0.016f + w * a, xb = x + 0.016f + w * b, lo = top - 0.06f - h, hi = top - 0.06f, mid = lo + h * 0.16f;
                Sheet(xa, mid, Wave(a), xb, mid, Wave(b), xb, hi - b * 0.02f, Wave(b), xa, hi - a * 0.02f, Wave(a), m_Coat * (i % 2 == 0 ? 1.15f : 1.02f));
                Sheet(xa, lo, Wave(a), xb, lo + b * 0.01f, Wave(b), xb, mid, Wave(b), xa, mid, Wave(a), m_Arm);
            }
            // 천의 앞뒤에 모두 수놓는다
            foreach (float s in s_Two) Mark(m.Mark, e, m_Trim, m_Arm, (u, v) => new P(x + 0.016f + w * 0.5f + u * h * 0.34f, top - 0.06f - h * 0.43f + v * h * 0.34f, z + s * 0.03f), s < 0f);
            if (e) foreach (float s in s_Two) Sheet(x - 0.01f, top - 0.05f, z + 0.02f, x + 0.03f, top - 0.05f, z + 0.02f, x + s * 0.03f + 0.04f, top - 0.8f, z + 0.03f, x + s * 0.03f, top - 0.8f, z + 0.03f, s > 0f ? Gold : Red);
        }

        void FlatFlag()
        {
            float w = p.Hx, d = p.Hz;
            Slab(0f, 0f, 0f, w, 0.01f, d, m_Coat);
            Flat(0f, 0.013f, -d * 0.8f, w, d * 0.2f, m_Arm);
            Mark(m.Mark, m.Elite, m_Trim, m_Arm, (u, v) => new P(u * d * 0.6f, 0.016f, d * 0.15f + v * d * 0.6f));
            foreach (float s in s_Two) Puff(s * (w - 0.05f), 0.01f, d - 0.05f, 0.045f, 0.045f, 0.04f, T(0.52f, 0.5f, 0.46f));
        }

        void Board()
        {
            // 벽에 기대 세운 널에 칠한 표식
            float w = p.Hx, h = m.Elite ? 0.95f : 0.72f, z0 = p.Hz - 0.02f, z1 = -p.Hz + 0.035f;
            for (int i = 0; i < 3; i++)
            {
                float a = -w + w * 2f * i / 3f + 0.006f, b = -w + w * 2f * (i + 1) / 3f - 0.006f, up = h * F(0.93f, 1f);
                float back = z0 + (z1 - z0) * up / h;
                var c = Plank * F(0.75f, 1.02f);
                Sheet(a, 0f, z0, b, 0f, z0, b, up, back, a, up, back, c);
                Quad(new P(a, up, back), new P(b, up, back), new P(b, up, back - 0.02f), new P(a, up, back - 0.02f), new P(0f, 1f, 0f), c * 1.15f);
            }
            P On(float u, float v, float lift) { float y = h * 0.52f + v * w * 0.8f; return new P(u * w * 0.8f, y, z0 + (z1 - z0) * y / h + lift); }
            Mark(m.Mark, m.Elite, m_Arm, m_Coat, (u, v) => On(u, v, 0.012f));
        }

        static readonly float[] s_Two = { -1f, 1f }, s_One = { 0f };

        /// <summary>
        /// 무리의 표식: 단추, 실 꿴 바늘, 태엽 열쇠. 인형의 물건을 단순하게 그린 것으로 실제 단체의 표식과는 상관없다.
        /// (-1~1) 네모 안의 넓은 면만 쓴다. 겹친 것은 lift 만큼 앞으로 나온다.
        /// </summary>
        public static IEnumerable<(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, int level, bool second)> Emblem(int mark, bool elite)
        {
            float k = elite ? 0.74f : 1f, up = elite ? 0.24f : 0f;
            (float, float, float, float, float, float, float, float, int, bool) Q(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, int level, bool second)
                => (ax * k, ay * k + up, bx * k, by * k + up, cx * k, cy * k + up, dx * k, dy * k + up, level, second);
            (float, float, float, float, float, float, float, float, int, bool) R(float x, float y, float w, float h, float turn, int level, bool second)
            {
                float c = Cos(turn), s = Sin(turn);
                return Q(x - w * c + h * s, y - w * s - h * c, x + w * c + h * s, y + w * s - h * c, x + w * c - h * s, y + w * s + h * c, x - w * c - h * s, y - w * s + h * c, level, second);
            }
            switch (mark % 3)
            {
                case 0:
                    // 단추: 여덟모 둘과 실구멍 넷
                    for (int i = 0; i < 2; i++)
                    {
                        float r = i == 0 ? 0.95f : 0.7f, q = r * 0.414f;
                        yield return Q(-q, r, q, r, r, q, -r, q, i, i == 1); yield return Q(-r, q, r, q, r, -q, -r, -q, i, i == 1); yield return Q(-r, -q, r, -q, q, -r, -q, -r, i, i == 1);
                    }
                    for (int i = 0; i < 4; i++) yield return R((i % 2 * 2 - 1) * 0.24f, (i / 2 * 2 - 1) * 0.24f, 0.11f, 0.11f, 0f, 2, false);
                    break;
                case 1:
                    // 바늘과 물결치는 실
                    yield return Q(-0.75f, -0.9f, -0.5f, -0.58f, 0.66f, 0.7f, 0.5f, 0.86f, 1, false);
                    yield return R(0.64f, 0.84f, 0.16f, 0.12f, 0.8f, 1, false); yield return R(0.64f, 0.84f, 0.08f, 0.045f, 0.8f, 2, true);
                    float px = 0.62f, py = 0.8f;
                    foreach (var (x, y) in new[] { (0.05f, 0.9f), (-0.55f, 0.55f), (-0.1f, 0.1f), (0.5f, -0.2f), (0.15f, -0.75f), (0.75f, -0.85f) })
                    {
                        float l = (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                        yield return R((x + px) * 0.5f, (y + py) * 0.5f, l * 0.5f + 0.03f, 0.055f, (float)Math.Atan2(y - py, x - px), 0, true);
                        px = x; py = y;
                    }
                    break;
                default:
                    // 태엽 열쇠: 날개 둘, 대, 이
                    yield return Q(0f, 0.34f, -0.3f, 0.88f, -0.88f, 0.72f, -0.72f, 0.2f, 0, false); yield return Q(0f, 0.34f, 0.3f, 0.88f, 0.88f, 0.72f, 0.72f, 0.2f, 0, false);
                    yield return R(-0.5f, 0.54f, 0.15f, 0.15f, 0.3f, 1, true); yield return R(0.5f, 0.54f, 0.15f, 0.15f, -0.3f, 1, true);
                    yield return R(0f, -0.25f, 0.12f, 0.66f, 0f, 1, false); yield return R(0.26f, -0.74f, 0.16f, 0.1f, 0f, 1, false); yield return R(0.22f, -0.46f, 0.12f, 0.07f, 0f, 1, false);
                    break;
            }
            if (!elite) yield break;
            // 정예의 표식 밑에는 리본
            yield return (0f, -0.72f, -0.62f, -0.5f, -0.62f, -0.96f, 0f, -0.76f, 1, true); yield return (0f, -0.72f, 0.62f, -0.5f, 0.62f, -0.96f, 0f, -0.76f, 1, true);
            yield return (-0.11f, -0.62f, 0.11f, -0.62f, 0.11f, -0.84f, -0.11f, -0.84f, 2, false);
        }

        void Mark(int mark, bool elite, Tint a, Tint b, Func<float, float, P> on, bool back = false)
        {
            P o = on(0f, 0f), q = on(1f, 0f), r = on(0f, 1f);
            // 그린 쪽의 법선 (오른쪽 × 위는 보는 쪽의 반대일 수 있어 앞이나 위를 향하게 고른다)
            float ux = q.X - o.X, uy = q.Y - o.Y, uz = q.Z - o.Z, vx = r.X - o.X, vy = r.Y - o.Y, vz = r.Z - o.Z;
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (ny + nz < 0f != back) l = -l;
            nx /= l; ny /= l; nz /= l;
            foreach (var k in Emblem(mark, elite))
            {
                float up = k.level * 0.003f;
                P At(float u, float v) { var c = on(u, v); return new P(c.X + nx * up, c.Y + ny * up, c.Z + nz * up); }
                Quad(At(k.ax, k.ay), At(k.bx, k.by), At(k.cx, k.cy), At(k.dx, k.dy), new P(nx, ny, nz), k.second ? b : a);
            }
        }

        /// <summary>두 말뚝 사이에 걸어 둔 천. 눈밭에서는 눈을 막는 흰 천, 항만에서는 어망이다.</summary>
        void Hangings()
        {
            float w = p.Hx - 0.04f, top = 1.3f, z = -0.05f;
            var pole = Field ? Tin * 0.8f : Port ? T(0.5f, 0.42f, 0.3f) : Bark * 1.3f;
            foreach (float s in s_Two) Beam(s * w, 0f, z, s * w, top + 0.05f, z, 0.018f, pole);
            Beam(-w, top, z, w, top, z, 0.01f, Cream * 0.8f);
            if (Field)
            {
                const int Parts = 6;
                float Bulge(int i, float k) => z + 0.03f + Sin(i * 1.9f) * 0.025f + k * 0.05f;
                for (int i = 0; i < Parts; i++)
                {
                    float a = -w + w * 2f * i / Parts, b = -w + w * 2f * (i + 1) / Parts;
                    var c = Snow * (i % 2 == 0 ? 0.9f : 0.98f);
                    Sheet(a, 0.55f, Bulge(i, 0.5f), b, 0.55f, Bulge(i + 1, 0.5f), b, top, Bulge(i + 1, 0f), a, top, Bulge(i, 0f), c);
                    Sheet(a, 0.02f, Bulge(i, 1f), b, 0.02f, Bulge(i + 1, 1f), b, 0.55f, Bulge(i + 1, 0.5f), a, 0.55f, Bulge(i, 0.5f), c * 0.93f);
                }
                Sheet(-w * 0.5f, 0.3f, z + 0.12f, -w * 0.15f, 0.3f, z + 0.12f, -w * 0.15f, 0.62f, z + 0.11f, -w * 0.5f, 0.62f, z + 0.11f, m_Coat);
                return;
            }
            int n = w > 0.7f ? 4 : 3;
            float step = w * 2f / n;
            for (int i = 0; i < n; i++)
            {
                float x = -w + step * (i + 0.5f), hw = step * F(0.34f, 0.43f), drop = F(0.42f, 0.8f), sway = F(-0.03f, 0.03f);
                if ((Port || Marsh) && i == N(0, n) || Port && i == 1)
                {
                    for (int k = 0; k <= 5; k++) Beam(x - hw + hw * 2f * k / 5f, top, z + 0.015f, x - hw * 0.8f + hw * 1.6f * k / 5f, top - 0.8f, z + 0.03f, 0.005f, Net);
                    for (int k = 1; k <= 6; k++) Beam(x - hw, top - k * 0.13f, z + 0.02f, x + hw, top - k * 0.13f, z + 0.02f, 0.005f, Net * 1.1f);
                    Ball(x, top - 0.8f, z + 0.03f, 0.045f, T(0.82f, 0.44f, 0.2f));
                    continue;
                }
                var c = i % 3 == 0 ? m_Coat * 1.05f : Resort ? (i % 3 == 1 ? Cream : Gold) : Marsh ? T(0.7f, 0.62f, 0.26f) : Town ? s_Gay[N(0, 6)] : i % 3 == 1 ? m_Trim * 0.95f : m_Dark * 1.15f;
                float y1 = top - drop;
                Sheet(x - hw, y1, z + 0.03f + sway, x, y1 - 0.02f, z + 0.045f + sway, x, top + 0.006f, z + 0.014f, x - hw, top + 0.006f, z + 0.014f, c);
                Sheet(x, y1 - 0.02f, z + 0.045f + sway, x + hw, y1, z + 0.025f + sway, x + hw, top + 0.006f, z + 0.014f, x, top + 0.006f, z + 0.014f, c * 0.86f);
                // 가게에서 가져온 옷에는 값표, 나머지는 띠와 집게
                if (Town) Sheet(x + hw * 0.5f, top - 0.2f, z + 0.05f, x + hw * 0.8f, top - 0.2f, z + 0.05f, x + hw * 0.8f, top - 0.1f, z + 0.045f, x + hw * 0.5f, top - 0.1f, z + 0.045f, Paper);
                else Sheet(x - hw, y1 + 0.05f, z + 0.05f + sway, x + hw, y1 + 0.05f, z + 0.05f + sway, x + hw, y1 + 0.09f, z + 0.048f + sway, x - hw, y1 + 0.09f, z + 0.048f + sway, m_Arm);
                foreach (float s in s_Two) Block(x + s * hw * 0.8f, top - 0.03f, z + 0.018f, 0.007f, 0.05f, 0.012f, Plank);
            }
        }

        void Cans()
        {
            // 통조림은 두 겹까지 쌓고, 물통은 옆에
            float w = p.Hx, d = p.Hz;
            int n = m.Elite ? 9 : 7;
            for (int i = 0; i < n; i++)
            {
                bool second = i >= n - 2;
                float x = second ? -w + 0.15f + (i - n + 2) * 0.1f : -w + 0.07f + i % 4 * 0.1f, z = second ? -d + 0.08f : -d + 0.08f + i / 4 * 0.11f, y = second ? 0.082f : 0f;
                var c = Tint.Mix(s_Gay[N(0, 6)], Tin, 0.2f);
                Cyl(x, y, z, 0.042f, 0.042f, 0.08f, 6, c, Tin);
                if (i % 2 == 0) Ring(x, y + 0.03f, z, 0.0428f, 0.022f, 6, Cream);
            }
            // 따서 먹은 것: 뚜껑이 들렸고 숟가락이 꽂혔다
            float ox = w * 0.1f, oz = d * 0.62f;
            Cyl(ox, 0f, oz, 0.042f, 0.042f, 0.07f, 8, Tin, T(0.5f, 0.28f, 0.16f));
            Sheet(ox - 0.03f, 0.07f, oz - 0.042f, ox + 0.03f, 0.07f, oz - 0.042f, ox + 0.03f, 0.125f, oz - 0.06f, ox - 0.03f, 0.125f, oz - 0.06f, Silver);
            Beam(ox, 0.05f, oz, ox + 0.05f, 0.13f, oz + 0.02f, 0.007f, Silver);
            foreach (float s in s_Two)
            {
                float x = w * 0.62f + s * 0.1f, z = -d * 0.3f + s * 0.05f;
                var c = Marsh ? T(0.42f, 0.34f, 0.22f) : Field ? T(0.34f, 0.42f, 0.3f) : Water;
                Side(x, 0f, z, 0.078f, 0.078f, 0.13f, 8, c);
                Side(x, 0.13f, z, 0.078f, 0.028f, 0.035f, 8, c * 1.1f);
                Cyl(x, 0.165f, z, 0.026f, 0.026f, 0.02f, 6, Cream, Cream);
            }
            Flat(-w * 0.35f, 0.004f, d * 0.7f, 0.07f, 0.045f, Paper, F(0f, 3f));
        }

        void Guns()
        {
            float w = p.Hx, d = p.Hz;
            Slab(0f, 0f, 0f, w, 0.008f, d, Tint.Mix(T(0.56f, 0.52f, 0.44f), m_Dark, 0.35f));
            foreach (float s in s_Two) Flat(0f, 0.011f, s * (d - 0.03f), w, 0.012f, m_Arm);
            for (int i = 0; i < 3; i++) Disc(F(-w, w) * 0.7f, 0.0125f + i * 0.0008f, F(-d, d) * 0.6f, F(0.03f, 0.06f), T(0.22f, 0.2f, 0.18f));
            // 나란히 늘어놓은 부품: 총열, 개머리판, 몸통, 탄창, 용수철
            Beam(-w * 0.85f, 0.03f, d * 0.55f, w * 0.35f, 0.03f, d * 0.55f, 0.013f, Steel);
            Slab(-w * 0.55f, 0.008f, d * 0.12f, 0.12f, 0.035f, 0.035f, Steel * 1.25f); Slab(-w * 0.5f, 0.008f, d * 0.12f - 0.05f, 0.02f, 0.03f, 0.04f, Steel);
            Slab(w * 0.12f, 0.008f, d * 0.1f, 0.1f, 0.032f, 0.045f, Wood); Slab(w * 0.12f + 0.12f, 0.008f, d * 0.1f, 0.03f, 0.03f, 0.06f, Wood * 0.85f);
            Slab(-w * 0.75f, 0.008f, -d * 0.45f, 0.03f, 0.028f, 0.065f, Steel); Slab(-w * 0.53f, 0.008f, -d * 0.45f, 0.03f, 0.028f, 0.065f, Steel * 1.15f);
            for (int i = 0; i < 8; i++) Band(-w * 0.28f + i * 0.02f, -d * 0.5f + i % 2 * 0.03f, -w * 0.28f + (i + 1) * 0.02f, -d * 0.5f + (i + 1) % 2 * 0.03f, 0.006f, 0.018f, Tin);
            // 솔, 기름병, 걸레, 세워 둔 탄알
            Beam(w * 0.2f, 0.018f, -d * 0.3f, w * 0.75f, 0.018f, -d * 0.15f, 0.007f, Brass); Beam(w * 0.62f, 0.02f, -d * 0.19f, w * 0.75f, 0.02f, -d * 0.15f, 0.014f, Cream);
            Cyl(w * 0.82f, 0.008f, d * 0.5f, 0.03f, 0.03f, 0.07f, 8, Red, Red); Cyl(w * 0.82f, 0.078f, d * 0.5f, 0.014f, 0.004f, 0.04f, 6, Tin, Tin);
            Puff(w * 0.55f, 0.008f, d * 0.62f, 0.075f, 0.025f, 0.055f, Cream * 0.8f);
            for (int i = 0; i < 6; i++) Cyl(w * 0.1f + i * 0.024f, 0.008f, -d * 0.72f, 0.008f, 0.005f, 0.04f, 4, Brass, Brass);
        }

        void Lookout()
        {
            // 방석, 쌍안경, 적바림과 잔. 앞(+z)이 망보는 쪽이다
            var c = Resort ? T(0.56f, 0.22f, 0.24f) : Marsh ? Reed : m_Coat;
            if (Marsh) for (int i = 0; i < 3; i++) Cyl(-0.18f, i * 0.016f, -0.03f, 0.23f - i * 0.05f, 0.21f - i * 0.05f, 0.016f, 10, Reed * (0.85f + i * 0.12f), Reed * (0.95f + i * 0.08f));
            else
            {
                Puff(-0.18f, 0f, -0.03f, 0.23f, 0.075f, 0.23f, c);
                Flat(-0.18f, 0.0765f, -0.03f, 0.07f, 0.07f, m_Trim, 0.785f);
            }
            foreach (float s in s_Two) { float x = 0.2f + s * 0.034f; Beam(x, 0.03f, 0.0f, x, 0.03f, 0.075f, 0.021f, Rubber * 1.5f); Beam(x, 0.032f, 0.075f, x + s * 0.008f, 0.032f, 0.15f, 0.028f, Rubber * 1.2f); Face(x + s * 0.008f, 0.032f, 0.1795f, 0.02f, 0.02f, Glass); }
            Slab(0.2f, 0.02f, 0.05f, 0.03f, 0.028f, 0.014f, Steel);
            Band(0.14f, 0.04f, 0.1f, -0.1f, 0.01f, 0.006f, m_Dark); Band(0.1f, -0.1f, 0.24f, -0.14f, 0.01f, 0.006f, m_Dark); Band(0.24f, -0.14f, 0.26f, 0.03f, 0.01f, 0.006f, m_Dark);
            Slab(0.36f, 0f, -0.1f, 0.055f, 0.01f, 0.075f, m_Arm); Flat(0.36f, 0.013f, -0.1f, 0.05f, 0.07f, Paper);
            for (int i = 0; i < 4; i++) Flat(0.36f, 0.0145f, -0.15f + i * 0.03f, 0.036f, 0.003f, Ink);
            Mug(0.34f, 0f, 0.1f);
            // 지나간 이를 세어 그은 금
            for (int i = 0; i < 5; i++) Flat(-0.3f + i * 0.03f, 0.003f, p.Hz - 0.05f, 0.004f, 0.035f, Cream * 0.85f);
        }

        /// <summary>그린 등불의 자리 (유리의 가운데). 밤의 불빛(<see cref="NightGlow"/>)이 쓴다.</summary>
        public readonly List<(float X, float Y, float Z)> Lamps = new List<(float, float, float)>();

        void Lantern(float x, float z)
        {
            Lamps.Add((p.X + x * m_Cos + z * m_Sin, m_Base + 0.075f, p.Z - x * m_Sin + z * m_Cos));
            Cyl(x, 0f, z, 0.06f, 0.055f, 0.03f, 8, Marsh ? Brass * 0.8f : Steel * 1.3f, Steel);
            Cyl(x, 0.03f, z, 0.042f, 0.042f, 0.09f, 8, Amber, Amber);
            for (int i = 0; i < 4; i++) { float a = i * 1.5708f + 0.4f; Beam(x + Cos(a) * 0.05f, 0.03f, z + Sin(a) * 0.05f, x + Cos(a) * 0.05f, 0.12f, z + Sin(a) * 0.05f, 0.005f, Steel); }
            Cyl(x, 0.12f, z, 0.058f, 0.02f, 0.035f, 8, Marsh ? Brass * 0.8f : Steel * 1.3f, Steel);
            foreach (float s in s_Two) Beam(x + s * 0.05f, 0.12f, z, x, 0.185f, z, 0.004f, Tin);
        }

        // ── 벽 ───────────────────────────────

        /// <summary>바깥벽의 표식과 늘어뜨린 천. body 는 벽의 칠.</summary>
        public static void Wall(IFacadePen pen, List<CampMark> marks, Tint body)
        {
            var face = new WallPoint(0f, 0f, 1f);
            foreach (var k in marks)
            {
                var b = k.Of.Band;
                Tint coat = Rgb(b.Coats[0]), trim = Rgb(b.Trim), arm = b.Armband >= 0 ? Rgb(b.Armband) : trim;
                float u = (k.Rect.U0 + k.Rect.U1) * 0.5f, y = (k.Rect.Y0 + k.Rect.Y1) * 0.5f, w = (k.Rect.U1 - k.Rect.U0) * 0.5f, h = (k.Rect.Y1 - k.Rect.Y0) * 0.5f, o = ScarPaint.WallSkin;
                void Rect(float x, float z, float rw, float rh, float lift, Tint c) => pen.Quad(new WallPoint(x - rw, z - rh, lift), new WallPoint(x - rw, z + rh, lift), new WallPoint(x + rw, z + rh, lift), new WallPoint(x + rw, z - rh, lift), face, c, 0.4f);
                Tint one = arm, two = coat;
                float size = w, mid = y;
                if (k.Banner)
                {
                    // 막대에 늘어뜨린 천. 아래는 두 갈래
                    pen.Box(new WallPoint(u, y + h - 0.02f, o + 0.011f), w * 2f, 0.03f, 0.02f, Wood, 0.3f);
                    Rect(u, y + h * 0.12f, w * 0.9f, h * 0.84f, o + 0.004f, coat);
                    foreach (float s in s_Two) pen.Quad(new WallPoint(u, y - h * 0.72f, o + 0.004f), new WallPoint(u + s * w * 0.9f, y - h * 0.72f, o + 0.004f), new WallPoint(u + s * w * 0.9f, y - h, o + 0.004f), new WallPoint(u + s * w * 0.45f, y - h * 0.86f, o + 0.004f), face, coat * 0.9f, 0.4f);
                    Rect(u, y + h * 0.78f, w * 0.9f, h * 0.05f, o + 0.006f, arm); Rect(u, y - h * 0.6f, w * 0.9f, h * 0.05f, o + 0.006f, arm);
                    one = trim; two = arm; size = w * 0.72f; mid = y + h * 0.1f; o += 0.006f;
                }
                else { one = Tint.Mix(arm, body, 0.22f); two = Tint.Mix(coat, body, 0.22f); size *= 0.97f; }
                foreach (var q in Emblem(k.Of.Mark, k.Of.Elite))
                {
                    WallPoint At(float a, float c) => new WallPoint(u + a * size, mid + c * size, o + q.level * 0.0025f);
                    pen.Quad(At(q.ax, q.ay), At(q.bx, q.by), At(q.cx, q.cy), At(q.dx, q.dy), face, q.second ? two : one, 0.5f);
                }
            }
        }

        // ── 바탕: 살림 기준의 자리 (x 오른쪽, y 바닥에서의 높이, z 앞) ─────────────

        readonly struct P { public readonly float X, Y, Z; public P(float x, float y, float z) { X = x; Y = y; Z = z; } }

        void Tri(P a, P b, P c, P n, Tint col)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            if ((uy * vz - uz * vy) * n.X + (uz * vx - ux * vz) * n.Y + (ux * vy - uy * vx) * n.Z < 0f) (b, c) = (c, b);
            float l = (float)Math.Sqrt(n.X * n.X + n.Y * n.Y + n.Z * n.Z), lx = n.X / l, ny = n.Y / l, lz = n.Z / l;
            float nx = lx * m_Cos + lz * m_Sin, nz = -lx * m_Sin + lz * m_Cos;
            // 눈 지도에서는 위를 보는 면이 눈에 덮이므로, 쓰고 있는 살림의 빛깔이 보이게 법선을 눕힌다 (ScarPaint 와 같다)
            if (m_Snow && ny > 0.263f) { nx = 0.473f; ny = 0.263f; nz = 0.841f; }
            int i = V(a, nx, ny, nz, col);
            V(b, nx, ny, nz, col); V(c, nx, ny, nz, col);
            m_Pen.Face(m_Into, i, i + 1, i + 2);
        }
        int V(P a, float nx, float ny, float nz, Tint c) => m_Pen.Vert(m_Into, p.X + a.X * m_Cos + a.Z * m_Sin, m_Base + a.Y, p.Z - a.X * m_Sin + a.Z * m_Cos, nx, ny, nz, c, 0.2f);
        void Quad(P a, P b, P c, P d, P n, Tint col) { Tri(a, b, c, n, col); Tri(a, c, d, n, col); }

        /// <summary>누운 네모. hx·hz 는 반쪽 크기.</summary>
        void Flat(float x, float y, float z, float hx, float hz, Tint c, float turn = 0f)
        {
            float ca = Cos(turn), sa = Sin(turn);
            P On(float a, float b) => new P(x + a * ca - b * sa, y, z + a * sa + b * ca);
            Quad(On(-hx, -hz), On(hx, -hz), On(hx, hz), On(-hx, hz), new P(0f, 1f, 0f), c);
        }
        /// <summary>바닥에 누운 띠.</summary>
        void Band(float ax, float az, float bx, float bz, float wide, float y, Tint c)
        {
            float dx = bx - ax, dz = bz - az;
            Flat((ax + bx) * 0.5f, y, (az + bz) * 0.5f, (float)Math.Sqrt(dx * dx + dz * dz) * 0.5f, wide * 0.5f, c, (float)Math.Atan2(dz, dx));
        }
        /// <summary>앞(+z)을 보는 작은 네모. h 는 반쪽 높이.</summary>
        void Face(float x, float y, float z, float w, float h, Tint c) => Quad(new P(x - w, y - h, z), new P(x + w, y - h, z), new P(x + w, y + h, z), new P(x - w, y + h, z), new P(0f, 0f, 1f), c);

        /// <summary>바닥에 놓인 상자 (밑면 없음). 바닥에 놓인 것은 옆면을 조금 묻어 뜨지 않게 한다.</summary>
        void Slab(float x, float y, float z, float hx, float h, float hz, Tint c) => Tub(x, y, z, hx, hz, hx, hz, h, c);
        /// <summary>떠 있는 작은 상자.</summary>
        void Block(float x, float y, float z, float hx, float h, float hz, Tint c)
        {
            Tub(x, y, z, hx, hz, hx, hz, h, c, false);
        }
        /// <summary>폭신한 것: 위가 좁아지는 낮은 덩이 두 겹.</summary>
        void Puff(float x, float y, float z, float hx, float h, float hz, Tint c)
        {
            float r = Math.Min(Math.Min(hx, hz) * 0.5f, h);
            Tub(x, y, z, hx, hz, hx * 0.97f, hz * 0.97f, h * 0.55f, c, true, false);
            Tub(x, y + h * 0.55f, z, hx * 0.97f, hz * 0.97f, hx - r, hz - r, h * 0.45f, c * 1.06f, false);
        }
        void Tub(float x, float y, float z, float ax, float az, float bx, float bz, float h, Tint c, bool sink = true, bool lid = true)
        {
            float lo = sink && y <= 0f ? m_Floor - m_Base + 0.004f : y, hi = y + h, lean = (ax - bx + az - bz) * 0.5f / Math.Max(h, 0.001f);
            if (lid) Quad(new P(x - bx, hi, z - bz), new P(x + bx, hi, z - bz), new P(x + bx, hi, z + bz), new P(x - bx, hi, z + bz), new P(0f, 1f, 0f), c * 1.08f);
            foreach (float s in s_Two)
            {
                Quad(new P(x + s * ax, lo, z - az), new P(x + s * ax, lo, z + az), new P(x + s * bx, hi, z + bz), new P(x + s * bx, hi, z - bz), new P(s, lean, 0f), c * 0.8f);
                Quad(new P(x - ax, lo, z + s * az), new P(x + ax, lo, z + s * az), new P(x + bx, hi, z + s * bz), new P(x - bx, hi, z + s * bz), new P(0f, lean, s), c * 0.9f);
            }
        }

        void Disc(float x, float y, float z, float r, Tint c, int sides = 7)
        {
            for (int i = 1; i < sides - 1; i++) Tri(Round(x, y, z, r, 0, sides), Round(x, y, z, r, i, sides), Round(x, y, z, r, i + 1, sides), new P(0f, 1f, 0f), c);
        }
        static P Round(float x, float y, float z, float r, int i, int sides) { float t = i % sides * 6.2832f / sides; return new P(x + Cos(t) * r, y, z + Sin(t) * r); }
        void Side(float x, float y, float z, float r0, float r1, float h, int sides, Tint c)
        {
            for (int i = 0; i < sides; i++) { float t = (i + 0.5f) * 6.2832f / sides; Quad(Round(x, y, z, r0, i, sides), Round(x, y, z, r0, i + 1, sides), Round(x, y + h, z, r1, i + 1, sides), Round(x, y + h, z, r1, i, sides), new P(Cos(t), (r0 - r1) / h, Sin(t)), c * (0.82f + 0.12f * (i % 3))); }
        }
        void Ring(float x, float y, float z, float r, float h, int sides, Tint c) => Side(x, y, z, r, r, h, sides, c);
        void Cyl(float x, float y, float z, float r0, float r1, float h, int sides, Tint c, Tint top)
        {
            if (y <= 0f) Side(x, m_Floor - m_Base + 0.004f, z, r0, r1, h + y - (m_Floor - m_Base + 0.004f), sides, c); else Side(x, y, z, r0, r1, h, sides, c);
            if (r1 > 0.006f) Disc(x, y + h, z, r1, top, sides);
        }
        void Ball(float x, float y, float z, float r, Tint c, int sides = 7)
        {
            if (r < 0.02f) sides = 5;
            Side(x, y - r * 0.8f, z, r * 0.6f, r, r * 0.8f, sides, c * 0.85f); Side(x, y, z, r, r * 0.66f, r * 0.68f, sides, c);
            for (int i = 0; i < sides; i++) { float t = (i + 0.5f) * 6.2832f / sides; Tri(Round(x, y + r * 0.68f, z, r * 0.66f, i, sides), Round(x, y + r * 0.68f, z, r * 0.66f, i + 1, sides), new P(x, y + r * 0.95f, z), new P(Cos(t) * 0.4f, 1f, Sin(t) * 0.4f), c * 1.12f); }
        }

        /// <summary>두 점을 잇는 네모 막대. thick 은 반쪽 굵기.</summary>
        void Beam(float ax, float ay, float az, float bx, float by, float bz, float thick, Tint c)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (l < 0.001f) return;
            dx /= l; dy /= l; dz /= l;
            // 옆과 위의 두 축
            float ux = dz, uy = 0f, uz = -dx, k = (float)Math.Sqrt(ux * ux + uz * uz);
            if (k < 0.01f) { ux = 1f; uz = 0f; } else { ux /= k; uz /= k; }
            float vx = dy * uz - dz * uy, vy = dz * ux - dx * uz, vz = dx * uy - dy * ux;
            P At(bool far, float s, float t) => new P((far ? bx : ax) + (ux * s + vx * t) * thick, (far ? by : ay) + (uy * s + vy * t) * thick, (far ? bz : az) + (uz * s + vz * t) * thick);
            foreach (float s in s_Two)
            {
                Quad(At(false, s, -1f), At(false, s, 1f), At(true, s, 1f), At(true, s, -1f), new P(ux * s, uy * s, uz * s), c * 0.88f);
                // 바닥 가까이 누운 것의 밑면과 가는 것의 끝은 보이지 않는다
                if (vy * s > -0.7f || ay > 0.3f) Quad(At(false, -1f, s), At(false, 1f, s), At(true, 1f, s), At(true, -1f, s), new P(vx * s, vy * s, vz * s), c * (vy * s > 0.3f ? 1.1f : 0.8f));
                if (thick >= 0.018f) Quad(At(s > 0f, -1f, -1f), At(s > 0f, 1f, -1f), At(s > 0f, 1f, 1f), At(s > 0f, -1f, 1f), new P(dx * s, dy * s, dz * s), c);
            }
        }

        /// <summary>양쪽에서 보이는 천.</summary>
        void Sheet(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, float dx, float dy, float dz, Tint c)
        {
            P a = new P(ax, ay, az), b = new P(bx, by, bz), d = new P(cx, cy, cz), e = new P(dx, dy, dz), n = Normal(a, b, d);
            Quad(a, b, d, e, n, c); Quad(a, b, d, e, new P(-n.X, -n.Y, -n.Z), c * 0.8f);
        }
        void Tri2(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, Tint c)
        {
            P a = new P(ax, ay, az), b = new P(bx, by, bz), d = new P(cx, cy, cz);
            Tri(a, b, d, new P(0f, 1f, 0f), c);
        }
        static P Normal(P a, P b, P c)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            return new P(uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx);
        }

        float Next() { m_R ^= m_R << 13; m_R ^= m_R >> 17; m_R ^= m_R << 5; return (m_R & 0xffffff) / 16777216f; }
        float F(float a, float b) => a + (b - a) * Next();
        bool C(float k) => Next() < k;
        int N(int a, int b) => a + (int)(Next() * (b - a));
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
    }
}
