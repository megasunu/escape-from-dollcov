using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 방 안 가구의 생김새. 자리와 크기(<see cref="PlanItem.SizeOf"/>), 살림과 쪽지가 얹히고 적이 앉는 윗면의 높이는 바꾸지 않는다 (FurnitureTests 가 본다).
    /// 몸(<see cref="Body"/>)은 늘 그리고, 손잡이나 단추 같은 잔손질(<see cref="Trim"/>)은 낮은 가구라면 주인공 둘레에서만 그린다.
    /// </summary>
    public sealed partial class FurnitureForms
    {
        static readonly Tint Linen = new Tint(0.82f, 0.84f, 0.82f), Steel = new Tint(0.56f, 0.6f, 0.62f), Iron = new Tint(0.25f, 0.26f, 0.28f), China = new Tint(0.86f, 0.87f, 0.85f), Brass = new Tint(0.7f, 0.56f, 0.28f),
            Dark = new Tint(0.1f, 0.09f, 0.09f), Glass = new Tint(0.3f, 0.43f, 0.47f), Card = new Tint(0.66f, 0.52f, 0.36f), Paper = new Tint(0.85f, 0.82f, 0.73f), Skin = new Tint(0.92f, 0.82f, 0.76f),
            Fluff = new Tint(0.88f, 0.87f, 0.83f), Rust = new Tint(0.45f, 0.29f, 0.19f), Soil = new Tint(0.22f, 0.17f, 0.13f), Red = new Tint(0.68f, 0.2f, 0.16f);
        /// <summary>나무: 호두, 떡갈, 붉은 나무, 물 빠진 소나무.</summary>
        static readonly Tint[] s_Woods = { new Tint(0.42f, 0.3f, 0.21f), new Tint(0.55f, 0.41f, 0.26f), new Tint(0.45f, 0.26f, 0.18f), new Tint(0.6f, 0.5f, 0.37f) };
        /// <summary>책상과 탁자의 윗판: 바닥에 묻히지 않게 밝은 칠.</summary>
        static readonly Tint[] s_Tops = { new Tint(0.72f, 0.72f, 0.62f), new Tint(0.7f, 0.57f, 0.38f), new Tint(0.62f, 0.7f, 0.66f), new Tint(0.76f, 0.7f, 0.58f) };
        static readonly Tint[] s_Cloths = { new Tint(0.36f, 0.5f, 0.48f), new Tint(0.55f, 0.36f, 0.34f), new Tint(0.56f, 0.5f, 0.36f), new Tint(0.4f, 0.43f, 0.57f) };
        static readonly Tint[] s_Paints = { new Tint(0.76f, 0.73f, 0.64f), new Tint(0.45f, 0.58f, 0.55f), new Tint(0.66f, 0.45f, 0.4f), new Tint(0.5f, 0.55f, 0.48f) };
        static readonly Tint[] s_Books = { new Tint(0.6f, 0.26f, 0.22f), new Tint(0.26f, 0.4f, 0.5f), new Tint(0.7f, 0.58f, 0.32f), new Tint(0.32f, 0.46f, 0.32f), new Tint(0.74f, 0.7f, 0.62f), new Tint(0.42f, 0.3f, 0.44f) };
        static readonly Tint[] s_Hair = { new Tint(0.32f, 0.22f, 0.18f), new Tint(0.75f, 0.62f, 0.38f), new Tint(0.6f, 0.34f, 0.36f), new Tint(0.28f, 0.3f, 0.4f) };

        readonly IFurniturePen m_Pen;
        FurnitureLook m_Look;
        Random m_R;

        public FurnitureForms(IFurniturePen pen) { m_Pen = pen; }

        int Form => m_Look.Form;
        int Tone => m_Look.Tone;
        bool Worn => m_Look.Worn;

        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Luck(float p) => m_R.NextDouble() < p;
        Tint Any(Tint[] l) => l[m_R.Next(l.Length)];
        Tint Shade(Tint c, float k) => c * (1f + Rnd(-k, k));

        void B(float x, float y, float z, float w, float h, float d, Tint c, Stuff s = Stuff.Wood, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.5f) => m_Pen.Box(x, y, z, w, h, d, c, s, rx, ry, rz, tex);
        void C(float x, float y, float z, float h, float r0, float r1, Tint c, Stuff s = Stuff.Metal, float rx = 0f, float ry = 0f, float rz = 0f, int sides = 8, Tint? top = null, bool bottom = false) => m_Pen.Cyl(x, y, z, h, r0, r1, sides, c, s, rx, ry, rz, top, bottom);
        void S(float x, float y, float z, float w, float h, float d, Tint c, Stuff s = Stuff.Plaster) => m_Pen.Ball(x, y, z, w, h, d, c, s);
        /// <summary>윗면이 평평하고 모서리만 둥근 판.</summary>
        void Slab(float x, float y, float z, float w, float h, float d, Tint c, Stuff s = Stuff.Plaster, float bevel = 0.02f, float tex = 0.4f) => m_Pen.Soft(x, y, z, w, h, d, bevel, false, c, s, 0f, 0f, 0f, tex);
        /// <summary>방석, 베개, 등받이.</summary>
        void Pad(float x, float y, float z, float w, float h, float d, Tint c, float rx = 0f, float ry = 0f, float rz = 0f, float bevel = 0.06f) => m_Pen.Soft(x, y, z, w, h, d, bevel, true, c, Stuff.Plaster, rx, ry, rz, 0.3f);
        void Legs(float x, float z, float y0, float y1, float thick, Tint c, Stuff s = Stuff.Wood)
        {
            for (int k = 0; k < 4; k++) B(k % 2 == 0 ? -x : x, (y0 + y1) * 0.5f, k < 2 ? -z : z, thick, y1 - y0, thick, c, s);
        }

        /// <summary>문짝 한 장의 잔손질: 도드라진 판과 손잡이. face 는 문 겉면의 z, side 는 손잡이가 붙는 쪽.</summary>
        void Door(float x, float y, float face, float w, float h, int side, Tint c, Tint knob)
        {
            float o = face < 0f ? -1f : 1f;
            B(x, y, face + o * 0.006f, w - 0.1f, h - 0.1f, 0.012f, c * 1.12f);
            B(x + side * (w * 0.5f - 0.045f), y, face + o * 0.018f, 0.022f, 0.11f, 0.03f, knob, Stuff.Metal);
        }

        /// <summary>서랍 앞판과 손잡이. pull 만큼 빠져나와 있다.</summary>
        void Drawer(float x, float y, float face, float w, float h, Tint c, Tint knob, float pull = 0f)
        {
            B(x, y, face - pull * 0.5f - 0.007f, w, h, 0.014f + pull, c * 1.13f);
            B(x, y, face - pull - 0.024f, Math.Min(0.14f, w * 0.4f), 0.022f, 0.024f, knob, Stuff.Metal);
            if (pull > 0f) B(x, y + h * 0.5f - 0.006f, face - pull * 0.5f - 0.003f, w - 0.04f, 0.014f, pull - 0.02f, Dark);
        }

        static float Wave(float a) => (float)Math.Sin(a);

        static readonly float[] s_Folds = { 0f, 1f, 0.5f, 0f, 0.5f, 1f, 0f };

        /// <summary>이불: 주름지고 양옆으로 흘러내린다. 윗면은 top 을 넘지 않는다.</summary>
        void Blanket(float top, float z0, float z1, float half, float drop, Tint c, float ruck)
        {
            const int nx = 6, nz = 6;
            var p = new float[(nx + 1) * (nz + 1) * 3];
            float a = Rnd(0f, 6.28f), b = Rnd(0f, 6.28f);
            for (int k = 0; k <= nz; k++)
                for (int i = 0; i <= nx; i++)
                {
                    int at = (k * (nx + 1) + i) * 3;
                    float z = z0 + (z1 - z0) * k / nz, edge = Wave(k * 1.9f + a) * 0.5f + 0.5f;
                    bool side = i == 0 || i == nx;
                    float x = side ? half + 0.012f : half * s_Folds[i];
                    p[at] = i < 3 ? -x : x;
                    p[at + 1] = side ? top - drop * (0.75f + edge * 0.25f) : top - ruck * (0.5f + 0.5f * Wave(k * 2.4f + i * 1.7f + b)) - (i == 1 || i == 5 ? 0.012f : 0f);
                    // 머리맡 쪽 끝은 비뚤게 걷혀 있다
                    p[at + 2] = z + (k == nz ? (i - 3) * 0.02f * (Worn ? 3f : 1f) : 0f);
                }
            m_Pen.Sheet(p, nx, nz, c, Stuff.Plaster, false);
            // 접어 젖힌 깃
            if (!Worn) Pad(0, top - 0.02f, z1 - 0.07f, half * 2f, 0.045f, 0.16f, Linen, bevel: 0.018f);
        }

        /// <summary>요, 이불, 베개 한 벌. top 은 이불 윗면. 머리맡이 +z.</summary>
        void Bedding(float top, float half, Tint cover)
        {
            Pad(0, top - 0.125f, 0, half * 2f, 0.17f, 1.94f, Shade(Worn ? Linen * 0.86f : Linen, 0.05f), bevel: 0.04f);
            Blanket(top, -0.95f, Worn ? 0.42f : 0.5f, half, 0.15f, Shade(cover, 0.08f), Worn ? 0.018f : 0.012f);
            Pad(Worn ? 0.08f : 0f, top + 0.02f, 0.74f, 0.62f, 0.11f, 0.36f, Linen * 1.06f, 0f, Worn ? 14f : Rnd(-4f, 4f), 0f, 0.045f);
        }

        void Spines(float y, float h, float x0, float x1, float front, Tint c)
        {
            for (float x = x0 + 0.045f; x < x1 - 0.02f; x += 0.07f)
                for (int s = -1; s < 2; s += 2) B(x, y + h * 0.5f, s * front, 0.008f, h * 0.94f, 0.004f, c * 0.55f, Stuff.Plaster, tex: 0f);
        }

        /// <summary>인형 머리: 얼굴은 -z 를 본다.</summary>
        void Head(float x, float y, float z, float s, Tint hair, bool bald)
        {
            S(x, y, z, 0.24f * s, 0.26f * s, 0.24f * s, Skin);
            if (!bald) S(x, y + 0.04f * s, z + 0.03f * s, 0.27f * s, 0.24f * s, 0.25f * s, hair);
            for (int k = -1; k < 2; k += 2) B(x + k * 0.05f * s, y, z - 0.113f * s, 0.032f * s, 0.045f * s, 0.016f * s, Dark, Stuff.Plaster, tex: 0f);
        }

        /// <summary>늘 그리는 몸. 이 파일에 모양이 없는 물건이면 거짓.</summary>
        public bool Body(PlanProp kind, FurnitureLook look)
        {
            m_Look = look;
            m_R = new Random(look.Seed * 31 + (int)kind);
            switch (kind)
            {
                case PlanProp.Bed: Bed(); return true;
                case PlanProp.BunkBed: BunkBed(); return true;
                case PlanProp.Bench: Bench(); return true;
                case PlanProp.Sofa: Sofa(); return true;
                case PlanProp.Table: Table(); return true;
                case PlanProp.Desk: Desk(); return true;
                case PlanProp.SchoolDesk: SchoolDesk(); return true;
                case PlanProp.Kitchen: Kitchen(); return true;
                case PlanProp.Fridge: Fridge(); return true;
                case PlanProp.Wardrobe: Wardrobe(); return true;
                case PlanProp.Bookshelf: Bookshelf(); return true;
                case PlanProp.Television: Television(); return true;
                case PlanProp.Rug: Rug(); return true;
                case PlanProp.Boxes: Boxes(); return true;
                case PlanProp.Planter: Planter(); return true;
                case PlanProp.Toilet: Toilet(); return true;
                case PlanProp.Sink: Sink(); return true;
                case PlanProp.Bathtub: Bathtub(); return true;
                case PlanProp.Washer: Washer(); return true;
                default: return Works(kind);
            }
        }

        /// <summary>가까이에서만 보이는 잔손질.</summary>
        public void Trim(PlanProp kind, FurnitureLook look)
        {
            m_Look = look;
            m_R = new Random(look.Seed * 17 + (int)kind);
            switch (kind)
            {
                case PlanProp.Bed: BedTrim(); break;
                case PlanProp.Sofa: SofaTrim(); break;
                case PlanProp.Table: TableTrim(); break;
                case PlanProp.Desk: DeskTrim(); break;
                case PlanProp.Kitchen: KitchenTrim(); break;
                case PlanProp.Boxes: BoxesTrim(); break;
                case PlanProp.Television: TelevisionTrim(); break;
                case PlanProp.Sink: SinkTrim(); break;
                default: WorksTrim(kind); break;
            }
        }

        // ── 침대와 의자 ──

        void Bed()
        {
            var cover = s_Cloths[Tone] * 1.1f;
            if (Form == 0)
            {
                // 병원 쇠 침대: 둥근 기둥과 살, 접힌 등판 틀
                var c = Worn ? Tint.Mix(China, Rust, 0.35f) : China * 0.95f;
                B(0, 0.34f, 0, 0.94f, 0.07f, 2.04f, Steel * 0.75f, Stuff.Metal);
                foreach (float z in new[] { -1.02f, 1.02f })
                {
                    float h = z > 0 ? 0.9f : 0.8f;
                    foreach (float x in new[] { -0.46f, 0.46f }) C(x, h * 0.5f, z, h, 0.026f, 0.026f, c, sides: 6);
                    B(0, h - 0.02f, z, 0.92f, 0.045f, 0.045f, c, Stuff.Metal);
                    B(0, 0.5f, z, 0.92f, 0.035f, 0.035f, c, Stuff.Metal);
                    for (int k = -1; k < 2; k++) B(k * 0.23f, (h + 0.5f) * 0.5f, z, 0.022f, h - 0.5f, 0.022f, c, Stuff.Metal);
                }
            }
            else if (Form == 1)
            {
                // 나무 침대: 높은 머리판과 낮은 발치
                var c = s_Woods[Tone];
                foreach (float x in new[] { -0.47f, 0.47f }) { B(x, 0.33f, 0, 0.05f, 0.17f, 2f, c); B(x, 0.45f, 1.02f, 0.075f, 0.9f, 0.075f, c * 0.85f); B(x, 0.3f, -1.02f, 0.075f, 0.6f, 0.075f, c * 0.85f); }
                B(0, 0.3f, 0, 0.9f, 0.05f, 2f, c * 0.6f);
                B(0, 0.62f, 1.02f, 0.88f, 0.44f, 0.045f, c); Slab(0, 0.87f, 1.02f, 0.98f, 0.06f, 0.08f, c * 1.15f, Stuff.Wood);
                B(0, 0.4f, -1.02f, 0.88f, 0.3f, 0.045f, c);
            }
            else
            {
                // 접는 야전 침대: 엇갈린 다리와 천
                var c = Steel * 0.6f;
                foreach (float x in new[] { -0.47f, 0.47f }) B(x, 0.39f, 0, 0.045f, 0.045f, 2.06f, c, Stuff.Metal);
                foreach (float z in new[] { -0.85f, 0f, 0.85f }) foreach (float s in new[] { -1f, 1f }) B(0, 0.2f, z + s * 0.02f, 0.99f, 0.035f, 0.035f, c * 0.9f, Stuff.Metal, rz: s * 22f);
                foreach (float z in new[] { -1.02f, 1.02f }) B(0, 0.42f, z, 0.95f, 0.05f, 0.045f, c, Stuff.Metal);
                B(0, 0.39f, 0, 0.9f, 0.03f, 2f, new Tint(0.35f, 0.39f, 0.28f), Stuff.Plaster);
                cover = Tint.Mix(cover, new Tint(0.4f, 0.43f, 0.32f), 0.6f);
            }
            Bedding(0.61f, 0.455f, cover);
        }

        void BedTrim()
        {
            var cover = s_Cloths[Tone] * 1.1f;
            // 이불의 줄무늬는 흘러내린 옆자락에만 (윗면은 살림이 얹히므로 비운다)
            if (Form == 0) { B(0.3f, 0.62f, -1.05f, 0.24f, 0.3f, 0.012f, Paper, Stuff.Plaster, tex: 0f); B(0.3f, 0.77f, -1.055f, 0.1f, 0.03f, 0.02f, Iron, Stuff.Metal); for (int k = 0; k < 3; k++) B(0.3f, 0.7f - k * 0.06f, -1.058f, 0.16f, 0.012f, 0.004f, Iron, Stuff.Plaster, tex: 0f); }
            if (Form == 1) foreach (float x in new[] { -0.47f, 0.47f }) { S(x, 0.93f, 1.02f, 0.09f, 0.08f, 0.09f, s_Woods[Tone] * 1.2f); S(x, 0.63f, -1.02f, 0.085f, 0.075f, 0.085f, s_Woods[Tone] * 1.2f); }
            if (Worn) { S(-0.3f, 0.56f, 0.6f, 0.2f, 0.09f, 0.16f, Fluff); S(-0.36f, 0.55f, 0.72f, 0.12f, 0.08f, 0.12f, Fluff); }
            else Pad(0.0f, 0.655f, 0.72f, 0.34f, 0.045f, 0.2f, cover * 1.15f, 0, 8f, 0, 0.02f);
        }

        void BunkBed()
        {
            bool iron = Form != 1;
            var c = iron ? (Form == 0 ? Steel * 0.8f : new Tint(0.36f, 0.42f, 0.36f)) : s_Woods[Tone];
            var s = iron ? Stuff.Metal : Stuff.Wood;
            float t = iron ? 0.055f : 0.09f;
            Legs(0.46f, 1f, 0, 1.8f, t, c, s);
            foreach (float y in new[] { 0.42f, 1.32f })
            {
                foreach (float x in new[] { -0.46f, 0.46f }) B(x, y - 0.1f, 0, 0.045f, iron ? 0.07f : 0.13f, 2f, c * 0.9f, s);
                B(0, y - 0.12f, 0, 0.88f, 0.03f, 2f, c * 0.6f, s);
                Pad(0, y - 0.01f, 0, 0.88f, 0.15f, 1.94f, Linen * (y < 1f ? 0.88f : 0.94f), bevel: 0.035f);
                // 위층 하나는 걷어 가고 맨 요만 남았다
                if (!Worn || y < 1f) Blanket(y + 0.11f, -0.92f, 0.45f, 0.45f, 0.14f, Shade(y < 1f ? s_Cloths[Tone] : s_Cloths[(Tone + 1) % 4], 0.08f), 0.014f);
                Pad(0, y + 0.12f, 0.75f, 0.58f, 0.1f, 0.34f, Linen, 0, Rnd(-6f, 6f), 0, 0.04f);
                foreach (float z in new[] { -1f, 1f }) B(0, y + 0.22f, z, 0.9f, 0.05f, 0.04f, c, s);
            }
            foreach (float x in new[] { -0.46f, 0.46f }) { B(x, 1.62f, 0.3f, 0.035f, 0.05f, 1.4f, c, s); B(x, 1.52f, -0.38f, 0.035f, 0.24f, 0.035f, c, s); }
            // 아래층 밑에 밀어 넣은 궤짝
            if (Form == 2) foreach (float z in new[] { -0.4f, 0.45f }) { B(0, 0.15f, z, 0.8f, 0.24f, 0.6f, s_Woods[(Tone + 1) % 4]); B(-0.41f, 0.17f, z, 0.02f, 0.06f, 0.1f, Brass, Stuff.Metal); }
            foreach (float z in new[] { -0.96f, -0.6f }) B(-0.5f, 0.85f, z, 0.03f, 1.5f, 0.035f, c, s);
            for (int k = 0; k < 5; k++) B(-0.5f, 0.28f + k * 0.28f, -0.78f, 0.035f, 0.035f, 0.36f, c * 1.15f, s);
        }

        void Bench()
        {
            if (Form == 2)
            {
                // 대기실 의자: 쇠 틀에 방석 셋
                var c = s_Cloths[Tone];
                B(0, 0.37f, 0, 2.3f, 0.05f, 0.08f, Steel * 0.6f, Stuff.Metal);
                foreach (float x in new[] { -1.02f, 1.02f }) { B(x, 0.19f, 0, 0.06f, 0.38f, 0.06f, Steel * 0.7f, Stuff.Metal); B(x, 0.03f, 0, 0.07f, 0.05f, 0.56f, Steel * 0.6f, Stuff.Metal); }
                for (int k = -1; k < 2; k++)
                {
                    Pad(k * 0.79f, 0.435f, -0.02f, 0.76f, 0.11f, 0.52f, Shade(c, 0.05f) * 1.08f, bevel: 0.03f);
                    Pad(k * 0.79f, 0.69f, 0.24f, 0.74f, 0.32f, 0.08f, Shade(c, 0.05f), bevel: 0.03f);
                }
                B(0, 0.53f, 0.265f, 2.2f, 0.05f, 0.04f, Steel * 0.6f, Stuff.Metal);
                return;
            }
            var w = Shade(s_Woods[Tone], 0.08f);
            bool cast = Form == 1;
            for (int k = 0; k < 3; k++) B(0, 0.46f, -0.2f + k * 0.19f, 2.4f, 0.06f, 0.175f, w * (k == 1 ? 1.08f : 1f));
            for (int k = 0; k < 2; k++)
            {
                // 낡은 것은 등받이 널 하나가 빠져 기울었다
                bool loose = Worn && k == 1;
                B(0, 0.62f + k * 0.17f - (loose ? 0.05f : 0f), 0.26f, 2.4f, 0.13f, 0.045f, w * (0.9f + k * 0.1f), rz: loose ? 4f : 0f);
            }
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                if (cast) { B(x, 0.42f, 0, 0.06f, 0.05f, 0.56f, Iron, Stuff.Metal); foreach (float z in new[] { -0.2f, 0.2f }) B(x, 0.2f, z, 0.06f, 0.42f, 0.06f, Iron, Stuff.Metal, rx: z * 60f); B(x, 0.63f, 0.285f, 0.06f, 0.42f, 0.03f, Iron, Stuff.Metal); }
                else { foreach (float z in new[] { -0.2f, 0.2f }) B(x, 0.215f, z, 0.1f, 0.43f, 0.1f, w * 0.75f); B(x, 0.63f, 0.285f, 0.1f, 0.42f, 0.03f, w * 0.75f); }
            }
        }

        void Sofa()
        {
            var c = s_Cloths[Tone];
            bool wood = Form == 2;
            int seats = Form == 1 ? 3 : 2;
            var frame = s_Woods[(Tone + 2) % 4];
            if (wood)
            {
                // 나무 틀 소파
                foreach (float x in new[] { -1.04f, 1.04f })
                {
                    foreach (float z in new[] { -0.36f, 0.36f }) B(x, 0.32f, z, 0.08f, 0.64f, 0.08f, frame);
                    Slab(x, 0.665f, 0, 0.12f, 0.06f, 0.88f, frame * 1.15f, Stuff.Wood);
                }
                B(0, 0.32f, -0.36f, 2.02f, 0.12f, 0.06f, frame); B(0, 0.36f, 0, 2.02f, 0.05f, 0.76f, frame * 0.7f); B(0, 0.6f, 0.4f, 2.02f, 0.42f, 0.05f, frame);
            }
            else
            {
                B(0, 0.255f, 0, 2f, 0.29f, 0.84f, c * 0.72f, Stuff.Plaster);
                Legs(0.95f, 0.34f, 0, 0.12f, 0.08f, frame * 0.8f);
                foreach (float x in new[] { -1f, 1f }) Pad(x, 0.41f, -0.01f, 0.2f, 0.6f, 0.88f, c * 0.9f, bevel: 0.07f);
            }
            float span = wood ? 1.96f : 1.8f, one = span / seats;
            for (int k = 0; k < seats; k++)
            {
                float x = (k - (seats - 1) * 0.5f) * one;
                Pad(x, 0.47f, -0.1f, one + 0.045f, 0.14f, 0.7f, Shade(c, 0.04f) * 1.1f, bevel: 0.02f);
                // 낡은 것은 등 방석 하나가 주저앉았다
                bool slump = Worn && k == 0;
                Pad(x, slump ? 0.66f : 0.68f, 0.3f, one - 0.02f, slump ? 0.3f : 0.36f, 0.2f, Shade(c, 0.05f), slump ? 24f : 8f, 0, slump ? 7f : 0f);
            }
            if (!wood) B(0, 0.45f, 0.41f, 2f, 0.66f, 0.08f, c * 0.8f, Stuff.Plaster);
        }

        void SofaTrim()
        {
            var c = s_Cloths[Tone];
            // 앞단의 박음질과 단추, 곁 방석
            if (Form != 2) B(0, 0.39f, -0.425f, 1.8f, 0.012f, 0.012f, c * 0.5f, Stuff.Plaster, tex: 0f);
            for (int k = -2; k < 3; k++) S(k * 0.4f + 0.05f, 0.72f, 0.19f, 0.035f, 0.035f, 0.03f, c * 0.55f);
            Pad(0.82f, 0.64f, 0.08f, 0.34f, 0.12f, 0.34f, s_Cloths[(Tone + 1) % 4] * 1.15f, 62f, -20f, 0, 0.05f);
            if (Worn) { S(-0.86f, 0.535f, -0.36f, 0.2f, 0.1f, 0.14f, Fluff); S(-0.76f, 0.5f, -0.44f, 0.12f, 0.1f, 0.08f, Fluff); C(-0.95f, 0.56f, -0.3f, 0.1f, 0.03f, 0.03f, Steel, sides: 5); }
        }

        // ── 탁자와 책상 ──

        void Table()
        {
            var w = s_Woods[(Tone + 1) % 4] * 0.9f;
            var top = s_Tops[Tone];
            if (Form == 2)
            {
                // 네모 식탁
                Slab(0, 0.745f, 0, 1f, 0.06f, 1f, top);
                B(0, 0.68f, 0, 0.84f, 0.08f, 0.84f, w);
                Legs(0.42f, 0.42f, 0, 0.72f, 0.07f, w);
            }
            else
            {
                C(0, 0.745f, 0, 0.06f, 0.55f, 0.55f, top, Stuff.Plaster, sides: 18, bottom: true);
                if (Form == 0)
                {
                    C(0, 0.38f, 0, 0.68f, 0.08f, 0.055f, w, Stuff.Wood);
                    for (int k = 0; k < 3; k++) { float a = k * 2.094f; B((float)Math.Sin(a) * 0.17f, 0.1f, (float)Math.Cos(a) * 0.17f, 0.07f, 0.07f, 0.38f, w, rx: 24f, ry: k * 120f); }
                }
                else { C(0, 0.69f, 0, 0.06f, 0.44f, 0.44f, w, Stuff.Wood, sides: 12); foreach (float x in new[] { -0.33f, 0.33f }) foreach (float z in new[] { -0.33f, 0.33f }) B(x, 0.35f, z, 0.055f, 0.72f, 0.055f, w, rx: z * 18f, rz: -x * 18f); }
            }
            float turn = Rnd(-15f, 15f);
            var seat = Form == 1 ? s_Cloths[(Tone + 1) % 4] : w * 1.25f;
            for (int k = 0; k < 3; k++)
            {
                float yaw = k * 120f + turn + Rnd(-12f, 12f), a = yaw * 0.0174533f, r = Form == 2 ? 0.58f : 0.56f, x = (float)Math.Sin(a) * r, z = (float)Math.Cos(a) * r;
                if (Form == 2) { x = k == 0 ? -0.55f : k == 1 ? 0.55f : 0.1f; z = k == 2 ? 0.55f : Rnd(-0.15f, 0.15f); }
                if (Worn && k == 1)
                {
                    // 넘어진 걸상
                    C(x, 0.19f, z, 0.05f, 0.17f, 0.17f, seat, Stuff.Plaster, 90f, yaw, 0, 10, null, true);
                    B(x * 0.72f, 0.2f, z * 0.72f, 0.24f, 0.045f, 0.3f, w, ry: yaw); B(x * 0.72f, 0.2f, z * 0.72f, 0.045f, 0.24f, 0.3f, w * 0.85f, ry: yaw);
                    continue;
                }
                C(x, 0.42f, z, 0.05f, 0.17f, 0.17f, seat, Stuff.Plaster, sides: 10, bottom: false);
                B(x, 0.2f, z, 0.28f, 0.4f, 0.045f, w, ry: yaw + 45f); B(x, 0.2f, z, 0.28f, 0.4f, 0.045f, w * 0.85f, ry: yaw - 45f);
            }
        }

        void TableTrim()
        {
            var w = s_Woods[(Tone + 1) % 4] * 0.7f;
            if (Form != 2) { C(0, 0.745f, 0, 0.022f, 0.556f, 0.556f, w, Stuff.Plaster, sides: 18); return; }
            foreach (float s in new[] { -1f, 1f }) { B(0, 0.745f, s * 0.5f, 0.94f, 0.02f, 0.01f, w); B(s * 0.5f, 0.745f, 0, 0.01f, 0.02f, 0.94f, w); }
        }

        void Desk()
        {
            var top = s_Tops[Tone];
            bool metal = Form == 2;
            var c = metal ? s_Paints[(Tone + 1) % 4] * 0.85f : s_Woods[Tone];
            var s = metal ? Stuff.Metal : Stuff.Wood;
            Slab(0, 0.76f, 0, 1.6f, 0.07f, 0.8f, top, Stuff.Plaster, 0.018f);
            if (Form == 0)
            {
                // 양쪽 서랍장과 뒤판
                foreach (float x in new[] { -0.54f, 0.54f }) { B(x, 0.4f, 0.01f, 0.44f, 0.65f, 0.7f, c); B(x, 0.05f, 0.01f, 0.4f, 0.09f, 0.64f, c * 0.6f); }
                B(0, 0.5f, 0.32f, 0.66f, 0.44f, 0.03f, c * 0.9f);
            }
            else
            {
                // 한쪽 서랍장과 두 다리
                B(0.54f, metal ? 0.47f : 0.4f, 0.01f, 0.44f, metal ? 0.5f : 0.65f, 0.7f, c, s);
                foreach (float z in new[] { -0.34f, 0.34f }) { B(-0.74f, 0.365f, z, 0.06f, 0.73f, 0.06f, c * 0.85f, s); if (metal) B(0.74f, 0.365f, z, 0.05f, 0.73f, 0.05f, c * 0.85f, s); }
                B(-0.74f, 0.1f, 0, 0.05f, 0.05f, 0.66f, c * 0.85f, s);
                B(-0.2f, 0.56f, 0.34f, 1.05f, 0.32f, 0.025f, c * 0.9f, s);
                B(-0.2f, 0.69f, 0, 1.05f, 0.08f, 0.66f, c * 0.95f, s);
            }
            // 깔개 종이
            B(0, 0.811f, -0.1f, 0.52f, 0.028f, 0.4f, Shade(Worn ? Paper * 0.85f : Linen, 0.06f), Stuff.Plaster, ry: Rnd(-5f, 5f), tex: 0f);
        }

        void DeskTrim()
        {
            var c = Form == 2 ? s_Paints[(Tone + 1) % 4] * 0.85f : s_Woods[Tone];
            var knob = Form == 2 ? Steel : Brass;
            int open = m_R.Next(Worn ? 4 : 7), gone = Worn ? m_R.Next(3) : -1;
            for (int side = Form == 0 ? -1 : 1; side < 2; side += 2)
                for (int k = 0; k < 3; k++)
                {
                    float y = (Form == 2 ? 0.63f : 0.62f) - k * (Form == 2 ? 0.16f : 0.2f), h = Form == 2 ? 0.14f : 0.175f;
                    if (k == gone && side == 1) { B(0.54f, y, -0.345f, 0.38f, h, 0.01f, Dark, Stuff.Plaster, tex: 0f); continue; }
                    Drawer(side * 0.54f, y, -0.34f, 0.39f, h, c, knob, side == 1 && k == open ? 0.07f : 0f);
                }
            if (Form != 0) Drawer(-0.2f, 0.69f, -0.33f, 0.6f, 0.065f, c, knob);
            B(0, 0.826f, -0.1f, 0.44f, 0.003f, 0.33f, Paper * 0.9f, Stuff.Plaster, tex: 0f);
        }

        void SchoolDesk()
        {
            var c = s_Woods[Tone] * 1.4f;
            var frame = Form == 1 ? s_Paints[Tone] * 0.7f : Iron;
            Slab(0, 0.72f, -0.22f, 0.74f, 0.05f, 0.5f, c, Stuff.Wood, 0.015f);
            B(0, 0.62f, -0.2f, 0.62f, 0.1f, 0.38f, frame * 1.1f, Stuff.Metal); B(0, 0.625f, -0.395f, 0.54f, 0.06f, 0.012f, Dark, Stuff.Plaster, tex: 0f);
            if (Form == 2) foreach (float x in new[] { -0.3f, 0.3f }) { B(x, 0.34f, -0.2f, 0.045f, 0.6f, 0.06f, frame, Stuff.Metal); B(x, 0.03f, -0.2f, 0.05f, 0.05f, 0.46f, frame, Stuff.Metal); }
            else foreach (float x in new[] { -0.32f, 0.32f }) foreach (float z in new[] { -0.4f, -0.04f }) B(x, 0.35f, z, 0.035f, 0.7f, 0.035f, frame, Stuff.Metal);
            if (Worn)
            {
                // 넘어진 걸상
                B(0, 0.2f, 0.28f, 0.4f, 0.35f, 0.035f, c, rx: 6f); B(0, 0.04f, 0.43f, 0.4f, 0.035f, 0.2f, c * 0.9f);
                foreach (float x in new[] { -0.17f, 0.17f }) foreach (float y in new[] { 0.06f, 0.34f }) B(x, y, 0.1f, 0.028f, 0.028f, 0.36f, frame, Stuff.Metal);
                return;
            }
            Slab(0, 0.44f, 0.32f, 0.42f, 0.04f, 0.38f, c * 0.95f, Stuff.Wood, 0.012f); B(0, 0.7f, 0.505f, 0.42f, 0.2f, 0.03f, c * 0.95f, rx: -6f);
            foreach (float x in new[] { -0.18f, 0.18f }) { B(x, 0.4f, 0.5f, 0.028f, 0.8f, 0.028f, frame, Stuff.Metal); B(x, 0.21f, 0.16f, 0.028f, 0.42f, 0.028f, frame, Stuff.Metal); }
        }

        // ── 부엌과 장 ──

        void Kitchen()
        {
            bool steel = Form == 2;
            var c = steel ? Steel * 0.95f : s_Paints[Tone];
            var s = steel ? Stuff.Metal : Stuff.Plaster;
            var top = steel ? Steel * 1.15f : s_Tops[(Tone + 3) % 4] * 0.92f;
            // 몸통: 낡은 것은 가운데 문짝이 떨어져 속이 보인다
            B(0, 0.05f, 0.04f, 2.34f, 0.1f, 0.56f, Dark * 2f, Stuff.Plaster);
            if (Worn)
            {
                B(-0.8f, 0.48f, 0.02f, 0.8f, 0.77f, 0.64f, c, s); B(0.8f, 0.48f, 0.02f, 0.8f, 0.77f, 0.64f, c, s);
                B(0, 0.48f, 0.32f, 0.8f, 0.77f, 0.03f, c * 0.4f, s); B(0, 0.12f, 0.02f, 0.8f, 0.04f, 0.62f, c * 0.6f, s); B(0, 0.48f, 0.04f, 0.8f, 0.03f, 0.56f, c * 0.7f, s);
                for (int k = 0; k < 4; k++) C(-0.28f + k * 0.18f, k % 2 == 0 ? 0.23f : 0.57f, -0.05f + k % 3 * 0.08f, 0.17f, 0.06f, 0.055f, Any(s_Books), Stuff.Plaster, sides: 7);
                // 경첩 하나로 매달린 문
                B(0.02f, 0.42f, -0.335f, 0.37f, 0.66f, 0.022f, c * 1.08f, s, rz: 13f);
            }
            else B(0, 0.48f, 0.02f, 2.4f, 0.77f, 0.64f, c, s);
            // 윗판에는 개수대 구멍이 나 있다
            B(-1.11f, 0.9f, 0, 0.18f, 0.07f, 0.7f, top, Stuff.Plaster); B(0.475f, 0.9f, 0, 1.45f, 0.07f, 0.7f, top, Stuff.Plaster);
            B(-0.635f, 0.9f, -0.285f, 0.77f, 0.07f, 0.13f, top, Stuff.Plaster); B(-0.635f, 0.9f, 0.285f, 0.77f, 0.07f, 0.13f, top, Stuff.Plaster);
            B(-0.635f, 0.868f, 0, 0.77f, 0.01f, 0.44f, Steel * 0.72f, Stuff.Metal, tex: 0.1f);
            B(0, 0.945f, 0.335f, 2.4f, 0.05f, 0.03f, top * 0.9f, Stuff.Plaster);
            C(-0.635f, 1.05f, 0.27f, 0.24f, 0.02f, 0.02f, Steel * 1.2f, sides: 6); B(-0.635f, 1.165f, 0.18f, 0.035f, 0.03f, 0.2f, Steel * 1.2f, Stuff.Metal);
            // 화덕과 냄비
            B(0.65f, 0.942f, 0, 0.8f, 0.02f, 0.55f, Dark * 1.4f, Stuff.Metal, tex: 0.2f);
            var pot = Any(s_Books);
            C(0.82f, 1.035f, 0.1f, 0.16f, 0.135f, 0.145f, pot, sides: 12, top: pot * 0.55f);
        }

        void KitchenTrim()
        {
            bool steel = Form == 2;
            var c = steel ? Steel * 0.95f : s_Paints[Tone];
            var knob = steel ? Iron : Brass;
            const float face = -0.3f;
            for (int k = 0; k < 6; k++)
            {
                float x = -1f + k * 0.4f;
                if (Worn && (k == 2 || k == 3)) continue;
                if (Form == 1 && k < 2)
                {
                    // 문 대신 드리운 천
                    for (int q = 0; q < 4; q++) B(x - 0.15f + q * 0.1f, 0.44f, face - 0.012f - q % 2 * 0.012f, 0.1f, 0.68f, 0.018f, s_Cloths[(Tone + 1) % 4] * (q % 2 == 0 ? 1.2f : 1.05f), Stuff.Plaster, tex: 0f);
                    continue;
                }
                if (steel && k > 3)
                {
                    if (k == 5) continue;
                    // 화덕 밑의 오븐
                    B(0.8f, 0.42f, face - 0.01f, 0.74f, 0.56f, 0.02f, Iron, Stuff.Metal); B(0.8f, 0.4f, face - 0.022f, 0.54f, 0.3f, 0.01f, Dark, Stuff.Metal); B(0.8f, 0.65f, face - 0.035f, 0.6f, 0.025f, 0.03f, Steel * 1.3f, Stuff.Metal);
                    continue;
                }
                if (k == 3 || Form == 1 && k > 3) { for (int q = 0; q < 3; q++) Drawer(x, 0.72f - q * 0.24f, face, 0.37f, 0.215f, c, knob, q == 0 && m_Look.Seed % 3 == 0 ? 0.06f : 0f); continue; }
                Door(x, 0.47f, face, 0.38f, 0.72f, k % 2 == 0 ? 1 : -1, c, knob);
            }
            for (int k = 0; k < 4; k++) C(0.44f + k * 0.14f, 0.9f, -0.358f, 0.022f, 0.024f, 0.024f, k == 1 ? Red : Iron, rx: 90f, sides: 7, bottom: true);
            foreach (float x in new[] { 0.46f, 0.84f }) foreach (float z in new[] { -0.13f, 0.1f }) C(x, 0.956f, z, 0.008f, 0.085f, 0.085f, Iron * 1.4f, sides: 9);
            B(0.97f, 1.07f, 0.1f, 0.06f, 0.02f, 0.03f, Iron); B(0.67f, 1.07f, 0.1f, 0.06f, 0.02f, 0.03f, Iron);
            C(-0.635f, 0.876f, 0, 0.006f, 0.035f, 0.035f, Iron, sides: 7); foreach (float x in new[] { -0.1f, 0.1f }) C(-0.635f + x, 0.96f, 0.27f, 0.05f, 0.025f, 0.025f, Steel, sides: 6);
        }

        void Fridge()
        {
            var c = new[] { new Tint(0.82f, 0.82f, 0.78f), new Tint(0.6f, 0.72f, 0.7f), new Tint(0.8f, 0.68f, 0.52f), new Tint(0.72f, 0.45f, 0.42f) }[Tone];
            B(0, 0.04f, 0.02f, 0.72f, 0.08f, 0.56f, Dark * 1.6f, Stuff.Metal);
            if (Form == 1)
            {
                // 가게의 유리문 냉장고: 선반에 병이 남아 있다
                foreach (float x in new[] { -0.37f, 0.37f }) B(x, 0.965f, 0.02f, 0.06f, 1.77f, 0.64f, c, Stuff.Plaster);
                B(0, 0.965f, 0.32f, 0.7f, 1.77f, 0.04f, Linen * 0.8f, Stuff.Plaster); B(0, 0.16f, 0.02f, 0.7f, 0.16f, 0.64f, c * 0.8f, Stuff.Plaster); Slab(0, 1.74f, 0.01f, 0.8f, 0.22f, 0.66f, Red * 1.1f);
                for (int r = 0; r < 4; r++)
                {
                    float y = 0.27f + r * 0.35f;
                    B(0, y, 0.03f, 0.68f, 0.02f, 0.5f, Steel * 1.2f, Stuff.Metal);
                    for (int k = 0; k < 5; k++) if (!Luck(Worn ? 0.7f : 0.35f)) { var b = Any(s_Books); C(-0.26f + k * 0.13f, y + 0.11f, -0.12f + Rnd(-0.03f, 0.03f), 0.2f, 0.045f, 0.045f, b, Stuff.Plaster, sides: 7); }
                }
                foreach (float x in new[] { -0.36f, 0.36f }) B(x, 0.93f, -0.31f, 0.05f, 1.4f, 0.03f, Steel, Stuff.Metal);
                // 유리의 비친 빛 두 줄
                if (!Worn) foreach (float x in new[] { -0.12f, 0.02f }) B(x, 0.95f, -0.31f, 0.03f, 1.3f, 0.006f, Glass * 1.7f, Stuff.Metal, rz: -12f, tex: 0f);
                B(0.29f, 0.95f, -0.335f, 0.03f, 0.4f, 0.03f, Steel * 1.3f, Stuff.Metal); B(0, 1.74f, -0.325f, 0.56f, 0.1f, 0.01f, Linen, Stuff.Plaster, tex: 0f);
                return;
            }
            // 둥근 어깨의 몸과 두 문
            float face = -0.3f, cut = Form == 2 ? 0.62f : 1.25f;
            Slab(0, 0.965f, 0.04f, 0.8f, 1.77f, 0.6f, c, Stuff.Plaster, 0.05f);
            float ajar = Worn ? -7f : 0f;
            B(0, (0.1f + cut) * 0.5f, face - 0.015f - (ajar < 0f ? 0.03f : 0f), 0.78f, cut - 0.13f, 0.055f, c * 1.07f, Stuff.Plaster, ry: ajar); B(0, (cut + 1.8f) * 0.5f, face - 0.015f, 0.78f, 1.8f - cut - 0.04f, 0.055f, c * 1.07f, Stuff.Plaster);
            if (ajar < 0f) B(0, (0.1f + cut) * 0.5f, face + 0.005f, 0.74f, cut - 0.16f, 0.01f, Dark, Stuff.Plaster, tex: 0f);
            B(0.3f, cut - 0.22f, face - 0.065f, 0.035f, 0.26f, 0.04f, Steel * 1.2f, Stuff.Metal); B(0.3f, cut + 0.17f, face - 0.065f, 0.035f, 0.2f, 0.04f, Steel * 1.2f, Stuff.Metal);
            B(-0.24f, 1.66f, face - 0.046f, 0.16f, 0.035f, 0.008f, Steel * 1.3f, Stuff.Metal);
            // 자석으로 붙인 쪽지, 위에 얹은 상자
            if (Luck(0.7f)) { B(-0.1f, cut + 0.25f, face - 0.046f, 0.13f, 0.17f, 0.004f, Paper, Stuff.Plaster, rz: 7f, tex: 0f); B(-0.1f, cut + 0.32f, face - 0.05f, 0.03f, 0.03f, 0.01f, Red, Stuff.Plaster); }
            if (Luck(0.45f)) B(-0.12f, 1.93f, 0.08f, 0.36f, 0.16f, 0.28f, Card, Stuff.Plaster, ry: 11f);
            if (Worn) foreach (float x in new[] { -0.397f, 0.397f }) B(x, 0.36f, 0.1f, 0.012f, 0.46f, 0.38f, Rust, Stuff.Metal, tex: 0.3f);
        }

        void Wardrobe()
        {
            var c = s_Woods[Tone];
            B(0, 0.06f, 0, 1.5f, 0.12f, 0.48f, c * 0.65f); Slab(0, 1.965f, 0, 1.6f, 0.07f, 0.6f, c * 0.85f, Stuff.Wood);
            // 벽을 어느 쪽에 두어도 문이 보이게 앞뒤를 똑같이 그린다
            if (Form == 1)
            {
                // 문 한 짝이 떨어져 걸린 옷이 보인다
                foreach (float x in new[] { -0.76f, 0.76f }) B(x, 1.02f, 0, 0.05f, 1.84f, 0.54f, c);
                B(0, 1.02f, 0, 0.04f, 1.84f, 0.5f, c * 0.9f); B(0.38f, 1.02f, 0, 0.72f, 1.84f, 0.5f, c); B(-0.38f, 1.02f, 0, 0.7f, 1.84f, 0.02f, c * 0.45f); B(-0.38f, 0.15f, 0, 0.7f, 0.04f, 0.52f, c * 0.8f);
                foreach (float z in new[] { -0.15f, 0.15f })
                {
                    B(-0.38f, 1.76f, z, 0.7f, 0.025f, 0.025f, Steel, Stuff.Metal);
                    for (int k = 0; k < 4; k++) { if (Luck(0.2f)) continue; float h = Rnd(0.7f, 1.15f); Pad(-0.62f + k * 0.16f, 1.72f - h * 0.5f, z, 0.11f, h, 0.2f, Any(s_Books) * 1.1f, 0, Rnd(-10f, 10f), 0, 0.03f); }
                    B(-0.4f, 0.24f, z, 0.4f, 0.14f, 0.18f, Card, Stuff.Plaster, ry: 8f);
                }
            }
            else B(0, 1.02f, 0, 1.56f, 1.84f, 0.53f, c);
            foreach (float o in new[] { -1f, 1f })
            {
                float face = o * 0.265f;
                for (int k = 0; k < 2; k++)
                {
                    if (Form == 1 && k == 0) continue;
                    float x = k == 0 ? -0.38f : 0.38f;
                    int knob = k == 0 ? 1 : -1;
                    if (Form == 2)
                    {
                        // 거울 달린 문과 아래 서랍
                        B(x, 1.28f, face + o * 0.007f, 0.7f, 1.2f, 0.014f, c * 1.12f);
                        if (k == 1) { B(x, 1.28f, face + o * 0.016f, 0.5f, 1.04f, 0.008f, Worn ? Glass * 0.7f : Glass * 1.35f, Stuff.Metal, tex: 0f); if (Worn) foreach (float r in new[] { 20f, 65f, 130f }) B(x, 1.3f, face + o * 0.022f, 0.012f, 0.55f, 0.003f, Dark, Stuff.Plaster, rz: r, tex: 0f); }
                        B(x + knob * 0.3f, 1.2f, face + o * 0.03f, 0.03f, 0.16f, 0.03f, Brass, Stuff.Metal);
                        B(x, 0.38f, face + o * 0.008f, 0.7f, 0.42f, 0.016f, c * 1.05f); foreach (float q in new[] { -0.18f, 0.18f }) B(x + q, 0.4f, face + o * 0.026f, 0.06f, 0.04f, 0.03f, Brass, Stuff.Metal);
                        continue;
                    }
                    foreach (float y in new[] { 0.58f, 1.44f }) B(x, y, face + o * 0.008f, 0.56f, 0.72f, 0.018f, c * 1.18f);
                    B(x, 1.02f, face + o * 0.004f, 0.7f, 1.78f, 0.01f, c * 1.06f);
                    B(x + knob * 0.31f, 1.02f, face + o * 0.03f, 0.03f, 0.17f, 0.03f, Brass, Stuff.Metal);
                }
                B(0, 1.02f, face + o * 0.002f, 0.018f, 1.8f, 0.008f, Dark, Stuff.Plaster, tex: 0f);
            }
            // 장 위에 얹어 둔 가방과 상자
            if (Luck(0.6f)) B(Rnd(-0.4f, 0f), 2.09f, 0, 0.56f, 0.18f, 0.36f, Any(s_Books) * 0.85f, Stuff.Plaster, ry: Rnd(-12f, 12f));
            if (Luck(0.5f)) B(0.45f, 2.12f, 0, 0.36f, 0.24f, 0.32f, Card, Stuff.Plaster, ry: Rnd(-15f, 15f));
        }

        void Bookshelf()
        {
            var c = s_Woods[Tone];
            bool doors = Form == 1;
            foreach (float x in new[] { -0.87f, 0.87f }) B(x, 0.95f, 0, 0.06f, 1.9f, 0.4f, c);
            Slab(0, 1.875f, 0, 1.8f, 0.05f, 0.4f, c * 1.1f, Stuff.Wood, 0.012f);
            B(0, 0.08f, 0, 1.68f, 0.06f, 0.38f, c * 0.9f);
            if (Form == 2) B(0, 1f, 0, 0.045f, 1.72f, 0.38f, c * 0.95f);
            if (doors)
            {
                // 아래는 여닫이 찬장
                B(0, 0.39f, 0, 1.68f, 0.56f, 0.36f, c);
                foreach (float o in new[] { -1f, 1f }) foreach (float x in new[] { -0.42f, 0.42f }) { B(x, 0.39f, o * 0.188f, 0.72f, 0.46f, 0.016f, c * 1.15f); B(x < 0 ? -0.1f : 0.1f, 0.42f, o * 0.205f, 0.025f, 0.1f, 0.025f, Brass, Stuff.Metal); }
            }
            for (int r = doors ? 1 : 0; r < 3; r++)
            {
                float y = 0.11f + r * 0.58f;
                // 낡은 것은 가운데 널의 한쪽이 내려앉아 책이 쏟아졌다
                bool fallen = Worn && r == 1;
                if (r > 0) B(0, y - 0.03f, 0, 1.68f, 0.05f, 0.38f, c, rz: fallen ? -7f : 0f);
                for (float x = -0.8f; x < 0.72f;)
                {
                    float w = Rnd(0.14f, 0.34f), h = Rnd(0.27f, 0.44f);
                    if (x + w > 0.82f) break;
                    if (Form == 2 && x < 0.03f && x + w > -0.03f) { x = 0.035f; continue; }
                    float at = x + w * 0.5f, sink = fallen ? -at * 0.123f : 0f;
                    int roll = m_R.Next(100);
                    if (fallen && at > 0.3f) { x += w; continue; }
                    if (roll < 62) { var b = Any(s_Books); B(at, y + h * 0.5f + sink, 0, w, h, 0.29f, b, Stuff.Plaster, rz: fallen ? -7f : 0f, tex: 0.1f); if (!fallen) Spines(y, h, x, x + w, 0.147f, b); }
                    else if (roll < 74) { for (int k = 0; k < 3; k++) B(at, y + 0.03f + k * 0.055f + sink, 0, 0.26f, 0.05f, 0.27f, Any(s_Books), Stuff.Plaster, ry: Rnd(-9f, 9f), tex: 0f); x += 0.06f; }
                    else if (roll < 82 && w > 0.2f) Head(at, y + 0.13f + sink, 0, 0.95f, Any(s_Hair), false);
                    else if (roll < 88) C(at, y + 0.1f + sink, 0, 0.2f, 0.06f, 0.045f, Any(s_Paints), Stuff.Plaster);
                    x += w + 0.02f;
                }
            }
            if (Luck(0.5f)) B(-0.45f, 1.96f, 0, 0.42f, 0.12f, 0.28f, Card, Stuff.Plaster, ry: 9f);
            if (Luck(0.4f)) for (int k = 0; k < 2; k++) B(0.4f, 1.92f + k * 0.05f, 0, 0.3f, 0.045f, 0.22f, Any(s_Books), Stuff.Plaster, ry: k * 14f, tex: 0f);
        }

        void Television()
        {
            var w = s_Woods[Tone];
            var shell = Form == 1 ? w * 1.15f : Form == 0 ? new Tint(0.16f, 0.15f, 0.15f) : s_Paints[(Tone + 1) % 4] * 0.9f;
            if (Form == 1)
            {
                // 다리 달린 낮은 장
                Legs(0.68f, 0.17f, 0, 0.2f, 0.05f, w * 0.7f); Slab(0, 0.35f, 0, 1.6f, 0.3f, 0.48f, w, Stuff.Wood, 0.02f);
            }
            else { B(0, 0.05f, 0, 1.52f, 0.1f, 0.42f, w * 0.6f); B(0, 0.28f, 0, 1.56f, 0.38f, 0.46f, w); Slab(0, 0.485f, 0, 1.6f, 0.03f, 0.48f, w * 1.12f, Stuff.Wood, 0.01f); }
            Slab(0, 0.84f, 0.01f, 0.95f, 0.64f, 0.34f, shell, Form == 1 ? Stuff.Wood : Stuff.Plaster, 0.04f); B(0, 0.82f, 0.2f, 0.6f, 0.4f, 0.08f, Dark * 1.5f, Stuff.Plaster);
            B(-0.1f, 0.85f, -0.165f, 0.68f, 0.5f, 0.02f, Dark * 1.3f, Stuff.Plaster, tex: 0f); m_Pen.Soft(-0.1f, 0.85f, -0.17f, 0.6f, 0.03f, 0.43f, 0.025f, true, Worn ? Dark * 1.8f : new Tint(0.24f, 0.33f, 0.34f), Stuff.Metal, -90f, 0f, 0f, 0f);
            foreach (float s in new[] { -1f, 1f }) B(s * 0.12f, 1.31f, 0.05f, 0.016f, 0.36f, 0.016f, Steel, Stuff.Metal, rz: s * -(Worn && s > 0 ? 62f : 28f));
        }

        void TelevisionTrim()
        {
            var w = s_Woods[Tone];
            for (int k = 0; k < 2; k++) C(0.35f, 1.01f - k * 0.13f, -0.175f, 0.03f, 0.042f, 0.042f, Steel, rx: 90f, sides: 9, bottom: true);
            for (int k = 0; k < 4; k++) B(0.35f, 0.76f - k * 0.035f, -0.163f, 0.12f, 0.014f, 0.01f, Iron * 1.5f, Stuff.Plaster, tex: 0f);
            C(0, 1.16f, 0.05f, 0.05f, 0.06f, 0.05f, Iron);
            if (Form == 1) { foreach (float x in new[] { -0.52f, 0f, 0.52f }) Drawer(x, 0.35f, -0.24f, 0.48f, 0.2f, w, Brass); }
            else foreach (float x in new[] { -0.52f, 0.52f }) Door(x, 0.28f, -0.23f, 0.48f, 0.34f, x < 0 ? 1 : -1, w, Brass);
            if (Form != 1) { B(0, 0.28f, -0.236f, 0.48f, 0.3f, 0.01f, Dark, Stuff.Plaster, tex: 0f); B(0, 0.21f, -0.245f, 0.36f, 0.07f, 0.012f, Steel * 0.6f, Stuff.Metal); }
            if (Worn) foreach (float r in new[] { 15f, 70f, 118f, 160f }) B(-0.06f, 0.88f, -0.189f, 0.01f, 0.34f, 0.003f, Glass * 1.8f, Stuff.Plaster, rz: r, tex: 0f);
        }

        void Rug()
        {
            var c = new[] { new Tint(0.46f, 0.2f, 0.2f), new Tint(0.22f, 0.32f, 0.38f), new Tint(0.34f, 0.37f, 0.25f), new Tint(0.45f, 0.33f, 0.24f) }[Tone];
            var line = new Tint(0.7f, 0.6f, 0.42f);
            B(0, 0.108f, 0, 5f, 0.016f, 3f, line, Stuff.Plaster);
            B(0, 0.116f, 0, 4.7f, 0.016f, 2.7f, c, Stuff.Plaster, tex: 0.6f);
            if (Form == 0) { B(0, 0.122f, 0, 2.5f, 0.016f, 1.35f, c * 1.35f, Stuff.Plaster, tex: 0.6f); foreach (float x in new[] { -1.75f, 1.75f }) B(x, 0.121f, 0, 0.6f, 0.014f, 0.6f, line * 0.85f, Stuff.Plaster, ry: 45f, tex: 0.6f); }
            else if (Form == 1) for (int k = -2; k < 3; k++) B(k * 0.9f, 0.121f, 0, 0.28f, 0.014f, 2.7f, k % 2 == 0 ? line * 0.8f : c * 1.5f, Stuff.Plaster, tex: 0.6f);
            else { C(0, 0.122f, 0, 0.014f, 1.1f, 1.1f, line * 0.82f, Stuff.Plaster, sides: 20); C(0, 0.124f, 0, 0.014f, 0.8f, 0.8f, c * 1.3f, Stuff.Plaster, sides: 20); B(0, 0.1245f, 0, 0.7f, 0.015f, 0.7f, line * 0.9f, Stuff.Plaster, ry: 45f, tex: 0.6f); }
            // 양 끝의 술
            foreach (float x in new[] { -2.54f, 2.54f }) for (int k = 0; k < 10; k++) B(x, 0.106f, -1.35f + k * 0.3f, 0.09f, 0.01f, 0.12f, line * 1.15f, Stuff.Plaster, tex: 0f);
        }

        // ── 상자와 화분 ──

        void Boxes()
        {
            Tint A() => Shade(Card, 0.1f);
            if (Form == 2)
            {
                // 나무 궤짝과 마분지 상자
                var w = s_Woods[(Tone + 1) % 4] * 1.1f;
                B(-0.2f, 0.34f, 0.02f, 0.72f, 0.62f, 1f, w * 0.72f);
                foreach (float s in new[] { -1f, 1f }) foreach (float y in new[] { 0.12f, 0.56f }) { B(-0.2f, y, 0.02f + s * 0.51f, 0.76f, 0.13f, 0.03f, w); B(-0.2f + s * 0.37f, y, 0.02f, 0.03f, 0.13f, 1.04f, w); }
                B(-0.2f, 0.66f, 0.02f, 0.78f, 0.035f, 1.06f, w * 1.1f);
                B(0.4f, 0.24f, -0.25f, 0.38f, 0.48f, 0.62f, A(), Stuff.Plaster); B(-0.18f, 0.88f, Rnd(-0.05f, 0.15f), 0.56f, 0.4f, 0.58f, A(), Stuff.Plaster, ry: Rnd(-18f, 18f));
                B(0.4f, 0.17f, 0.34f, 0.34f, 0.34f, 0.4f, A(), Stuff.Plaster, ry: 9f);
                return;
            }
            if (Form == 1)
            {
                // 크기가 제각각인 상자 더미. 낡은 것은 하나가 찌그러졌다
                B(-0.24f, 0.25f, -0.12f, 0.66f, 0.5f, 0.86f, A(), Stuff.Plaster); B(0.36f, 0.33f, -0.2f, 0.46f, 0.66f, 0.56f, A(), Stuff.Plaster);
                B(-0.22f, 0.69f, -0.12f, 0.6f, 0.38f, 0.6f, A(), Stuff.Plaster, rx: Worn ? 7f : 0f, ry: Rnd(-14f, 14f)); B(0.3f, 0.79f, -0.18f, 0.36f, 0.26f, 0.4f, A(), Stuff.Plaster, ry: Rnd(-20f, 20f));
                B(0.22f, 0.16f, 0.36f, 0.62f, 0.32f, 0.4f, A(), Stuff.Plaster, ry: Rnd(-8f, 8f)); B(-0.24f, 0.98f, -0.1f, 0.34f, 0.2f, 0.4f, A(), Stuff.Plaster, ry: Rnd(-25f, 25f));
                return;
            }
            B(-0.26f, 0.3f, 0, 0.62f, 0.6f, 1.1f, A(), Stuff.Plaster); B(0.33f, 0.26f, -0.22f, 0.5f, 0.52f, 0.66f, A(), Stuff.Plaster);
            // 위 상자는 뚜껑이 열려 속이 보인다
            var c = A();
            float yaw = Rnd(-16f, 16f), cos = (float)Math.Cos(yaw * 0.0174533f), sin = (float)Math.Sin(yaw * 0.0174533f);
            B(-0.2f, 0.8f, 0.12f, 0.6f, 0.4f, 0.6f, c, Stuff.Plaster, ry: yaw); B(-0.2f, 1.001f, 0.12f, 0.54f, 0.006f, 0.54f, Dark * 1.7f, Stuff.Plaster, ry: yaw, tex: 0f);
            for (int s = -1; s < 2; s += 2) B(-0.2f + s * 0.35f * cos, Worn ? 0.94f : 1.02f, 0.12f - s * 0.35f * sin, 0.15f, 0.012f, 0.58f, c * 1.12f, Stuff.Plaster, ry: yaw, rz: s * (Worn ? -48f : 22f));
            if (Luck(0.5f)) S(-0.26f, 0.99f, 0.05f, 0.22f, 0.2f, 0.22f, Skin); else B(-0.14f, 1f, 0.16f, 0.3f, 0.1f, 0.22f, Any(s_Books), Stuff.Plaster, ry: 30f);
            B(0.34f, 0.17f, 0.36f, 0.44f, 0.34f, 0.36f, A(), Stuff.Plaster, ry: 6f);
        }

        void BoxesTrim()
        {
            var tape = Linen * 0.88f;
            if (Form == 2) { foreach (float z in new[] { -0.3f, 0.34f }) B(-0.2f, 0.68f, z, 0.78f, 0.006f, 0.05f, Iron, Stuff.Metal); foreach (float x in new[] { -0.5f, 0.1f }) foreach (float y in new[] { 0.12f, 0.56f }) B(x, y, -0.508f, 0.025f, 0.025f, 0.01f, Iron); B(0.4f, 0.484f, -0.25f, 0.07f, 0.006f, 0.63f, tape, Stuff.Plaster, tex: 0f); return; }
            if (Form == 1) { B(-0.24f, 0.28f, -0.555f, 0.26f, 0.17f, 0.006f, Paper, Stuff.Plaster, tex: 0f); B(0.36f, 0.663f, -0.33f, 0.07f, 0.006f, 0.26f, tape, Stuff.Plaster, tex: 0f); B(0.36f, 0.45f, -0.484f, 0.16f, 0.16f, 0.006f, Red, Stuff.Plaster, rz: 45f, tex: 0f); return; }
            B(-0.26f, 0.604f, -0.36f, 0.08f, 0.008f, 0.37f, tape, Stuff.Plaster, tex: 0f); B(0.33f, 0.524f, -0.22f, 0.08f, 0.008f, 0.67f, tape, Stuff.Plaster, tex: 0f);
            B(0.33f, 0.44f, -0.553f, 0.08f, 0.16f, 0.006f, tape, Stuff.Plaster, tex: 0f); B(-0.3f, 0.34f, -0.553f, 0.24f, 0.16f, 0.006f, Paper, Stuff.Plaster, tex: 0f); for (int k = 0; k < 2; k++) B(-0.3f, 0.37f - k * 0.05f, -0.557f, 0.16f, 0.014f, 0.004f, Iron, Stuff.Plaster, tex: 0f);
        }

        void Planter()
        {
            var clay = new[] { new Tint(0.62f, 0.42f, 0.33f), new Tint(0.55f, 0.57f, 0.55f), new Tint(0.34f, 0.46f, 0.5f), new Tint(0.7f, 0.66f, 0.56f) }[Tone];
            float y = 0.46f;
            if (Form == 0) { C(0, 0.22f, 0, 0.44f, 0.22f, 0.3f, clay, Stuff.Concrete, sides: 10, top: Soil); C(0, 0.44f, 0, 0.07f, 0.34f, 0.34f, clay * 1.1f, Stuff.Concrete, sides: 10, top: Soil, bottom: true); }
            else if (Form == 1) { B(0, 0.25f, 0, 0.56f, 0.44f, 0.56f, clay, Stuff.Concrete); B(0, 0.02f, 0, 0.48f, 0.05f, 0.48f, clay * 0.7f, Stuff.Concrete); B(0, 0.45f, 0, 0.64f, 0.06f, 0.64f, clay * 1.1f, Stuff.Concrete); B(0, 0.482f, 0, 0.5f, 0.01f, 0.5f, Soil, Stuff.Plaster); y = 0.48f; }
            else { C(0, 0.04f, 0, 0.08f, 0.2f, 0.18f, clay * 0.8f, Stuff.Concrete, sides: 10); C(0, 0.22f, 0, 0.3f, 0.14f, 0.33f, clay, Stuff.Concrete, sides: 10); C(0, 0.43f, 0, 0.14f, 0.33f, 0.26f, clay, Stuff.Concrete, sides: 10, top: Soil); y = 0.5f; }
            var green = Worn ? new Tint(0.42f, 0.36f, 0.2f) : new Tint(0.28f, 0.36f, 0.18f);
            var tip = Worn ? new Tint(0.55f, 0.46f, 0.26f) : new Tint(0.5f, 0.5f, 0.24f);
            int plant = m_Look.Seed % 3;
            if (plant == 1)
            {
                // 둥근 떨기나무
                C(0, y + 0.1f, 0, 0.24f, 0.03f, 0.025f, s_Woods[0], Stuff.Wood, sides: 5);
                S(0.02f, y + 0.34f, 0, 0.5f, 0.42f, 0.5f, green, Stuff.Leaf); S(-0.1f, y + 0.5f, 0.06f, 0.32f, 0.26f, 0.32f, green * 1.15f, Stuff.Leaf);
                return;
            }
            // 넓은 잎 아홉, 또는 꼿꼿한 칼잎 여덟
            for (int k = 0; k < (plant == 0 ? 9 : 8); k++)
            {
                float a = (k * 40f + Rnd(-10f, 10f)) * 0.0174533f, r = plant == 0 ? Rnd(0.24f, 0.42f) : Rnd(0.06f, 0.16f), h = plant == 0 ? Rnd(0.8f, 1.08f) : Rnd(0.92f, 1.15f), sx = (float)Math.Cos(a), sz = (float)Math.Sin(a), w = plant == 0 ? 0.09f : 0.05f;
                m_Pen.Blade(sx * 0.06f, y, sz * 0.06f, sx * r, Worn ? h * 0.85f : h, sz * r, -sz * w, sx * w, green, tip);
            }
        }

        // ── 욕실과 빨래 ──

        void Toilet()
        {
            var c = Tone == 3 ? new Tint(0.62f, 0.74f, 0.72f) : China;
            C(0, 0.12f, -0.02f, 0.24f, 0.19f, 0.12f, c, Stuff.Plaster, sides: 10); C(0, 0.32f, -0.1f, 0.18f, 0.14f, 0.25f, c, Stuff.Plaster, sides: 14);
            C(0, 0.425f, -0.12f, 0.035f, 0.26f, 0.26f, Form == 1 ? s_Woods[1] * 1.1f : c * 1.05f, Stuff.Plaster, sides: 14, bottom: true); C(0, 0.444f, -0.12f, 0.006f, 0.17f, 0.17f, Worn ? new Tint(0.36f, 0.33f, 0.24f) : new Tint(0.4f, 0.52f, 0.53f), Stuff.Plaster, sides: 12);
            Slab(0, 0.62f, 0.27f, 0.48f, 0.42f, 0.22f, c, Stuff.Plaster, 0.03f, 0.1f);
            // 물통 뚜껑: 낡은 것은 비뚤어져 있다
            B(Worn ? 0.05f : 0f, 0.85f, 0.27f, 0.52f, 0.04f, 0.25f, c * 1.03f, Stuff.Plaster, ry: Worn ? 12f : 0f, rz: Worn ? 3f : 0f);
            if (Form != 2) m_Pen.Soft(0, 0.67f, 0.13f, 0.42f, 0.04f, 0.44f, 0.02f, false, c * 0.97f, Stuff.Plaster, -82f, 0f, 0f, 0.1f);
            else m_Pen.Soft(0, 0.46f, -0.11f, 0.46f, 0.03f, 0.5f, 0.02f, false, c * 1.02f, Stuff.Plaster, 0f, 0f, 0f, 0.1f);
            B(-0.17f, 0.74f, 0.15f, 0.08f, 0.02f, 0.03f, Steel, Stuff.Metal);
        }

        void Sink()
        {
            var w = s_Paints[Tone] * 0.9f;
            if (Form == 1)
            {
                // 벽에 붙은 사기 세면대와 물관
                C(0, 0.38f, 0.1f, 0.76f, 0.12f, 0.09f, China * 0.96f, Stuff.Plaster, sides: 10); C(0, 0.74f, 0, 0.16f, 0.12f, 0.26f, China, Stuff.Plaster, sides: 12);
                foreach (float x in new[] { -0.5f, 0.5f }) { B(x, 0.42f, 0.05f, 0.04f, 0.84f, 0.04f, Steel * 0.7f, Stuff.Metal); B(x, 0.5f, -0.22f, 0.3f, 0.5f, 0.02f, s_Cloths[(Tone + (x > 0 ? 1 : 0)) % 4] * 1.2f, Stuff.Plaster, tex: 0.2f); }
            }
            else B(0, 0.42f, 0.03f, 1.36f, 0.78f, 0.48f, w, Stuff.Plaster);
            // 움푹한 대야
            B(-0.47f, 0.84f, 0, 0.46f, 0.08f, 0.54f, China, Stuff.Plaster); B(0.47f, 0.84f, 0, 0.46f, 0.08f, 0.54f, China, Stuff.Plaster); B(0, 0.84f, -0.235f, 0.5f, 0.08f, 0.07f, China, Stuff.Plaster); B(0, 0.84f, 0.2f, 0.5f, 0.08f, 0.14f, China, Stuff.Plaster);
            B(0, 0.806f, -0.03f, 0.5f, 0.01f, 0.36f, Worn ? new Tint(0.6f, 0.52f, 0.4f) : new Tint(0.62f, 0.68f, 0.68f), Stuff.Plaster, tex: 0.1f);
            C(0, 0.96f, 0.2f, 0.17f, 0.022f, 0.022f, Steel, sides: 6); B(0, 1.04f, 0.12f, 0.035f, 0.03f, 0.18f, Steel, Stuff.Metal);
            // 거울
            if (Form == 2) { C(0, 1.13f, 0.26f, 0.03f, 0.24f, 0.24f, Brass, rx: 90f, sides: 16, bottom: true); C(0, 1.13f, 0.245f, 0.02f, 0.2f, 0.2f, Glass * 1.5f, rx: 90f, sides: 16, bottom: true); }
            else { B(0, 1.1f, 0.255f, 1f, 0.42f, 0.03f, w * 0.7f); B(0, 1.1f, 0.238f, 0.92f, 0.35f, 0.01f, Glass * (Worn ? 1f : 1.5f), Stuff.Metal, tex: 0f); if (Worn) foreach (float r in new[] { 25f, 80f, 140f }) B(0.2f, 1.1f, 0.231f, 0.01f, 0.3f, 0.003f, Dark, Stuff.Plaster, rz: r, tex: 0f); }
        }

        void SinkTrim()
        {
            if (Form != 1) { var w = s_Paints[Tone] * 0.9f; for (int k = 0; k < 2; k++) { if (Worn && k == 1) { B(0.33f, 0.42f, -0.213f, 0.6f, 0.68f, 0.006f, Dark, Stuff.Plaster, tex: 0f); continue; } Door(k == 0 ? -0.33f : 0.33f, 0.42f, -0.21f, 0.62f, 0.72f, k == 0 ? 1 : -1, w, Steel); } }
            foreach (float x in new[] { -0.1f, 0.1f }) C(x, 0.9f, 0.2f, 0.05f, 0.028f, 0.028f, x < 0 ? Red : new Tint(0.25f, 0.4f, 0.6f), Stuff.Plaster, sides: 7);
            C(0.5f, 0.93f, 0.08f, 0.1f, 0.04f, 0.045f, s_Books[Tone], Stuff.Plaster); foreach (float a in new[] { -12f, 9f }) B(0.5f, 1f, 0.08f, 0.012f, 0.16f, 0.012f, a < 0 ? Red : Linen, Stuff.Plaster, rz: a, tex: 0f);
            Slab(-0.5f, 0.9f, -0.05f, 0.1f, 0.03f, 0.07f, new Tint(0.84f, 0.72f, 0.66f), Stuff.Plaster, 0.01f, 0f);
        }

        void Bathtub()
        {
            var c = Tone == 3 ? new Tint(0.62f, 0.74f, 0.72f) : China;
            float y0 = Form == 0 ? 0.1f : 0f;
            // 속이 파인 통: 벽 넷과 바닥, 둥근 테
            foreach (float s in new[] { -1f, 1f })
            {
                B(s * 0.44f, (y0 + 0.6f) * 0.5f, 0, 0.1f, 0.6f - y0, 1.94f, c, Stuff.Plaster, tex: 0.15f); B(0, (y0 + 0.6f) * 0.5f, s * 0.93f, 0.8f, 0.6f - y0, 0.1f, c, Stuff.Plaster, tex: 0.15f);
                B(s * 0.45f, 0.61f, 0, 0.14f, 0.045f, 2.02f, c * 1.05f, Stuff.Plaster, tex: 0.1f); B(0, 0.61f, s * 0.94f, 0.78f, 0.045f, 0.14f, c * 1.05f, Stuff.Plaster, tex: 0.1f);
            }
            B(0, y0 + 0.05f, 0, 0.8f, 0.08f, 1.8f, c * 0.9f, Stuff.Plaster);
            if (Form == 0) foreach (float x in new[] { -0.38f, 0.38f }) foreach (float z in new[] { -0.82f, 0.82f }) C(x, 0.06f, z, 0.13f, 0.03f, 0.07f, Brass, sides: 7);
            else foreach (float s in new[] { -1f, 1f }) for (int k = -1; k < 2; k++) B(s * 0.494f, 0.3f, k * 0.6f, 0.01f, 0.42f, 0.5f, c * 0.92f, Stuff.Plaster, tex: 0.1f);
            B(0, Worn ? 0.16f : 0.48f, 0, 0.78f, 0.01f, 1.78f, Worn ? new Tint(0.45f, 0.33f, 0.22f) : new Tint(0.42f, 0.57f, 0.58f), Stuff.Plaster, tex: 0.2f);
            C(0, 0.74f, 0.94f, 0.22f, 0.025f, 0.025f, Steel, sides: 6); B(0, 0.84f, 0.85f, 0.04f, 0.035f, 0.2f, Steel, Stuff.Metal); foreach (float x in new[] { -0.14f, 0.14f }) C(x, 0.67f, 0.94f, 0.08f, 0.035f, 0.03f, Steel, sides: 7);
            if (Form == 1) B(0.05f, 0.645f, -0.45f, 0.98f, 0.022f, 0.24f, s_Woods[1]);
            if (Form == 2) Pad(0.45f, 0.52f, -0.35f, 0.17f, 0.26f, 0.42f, s_Cloths[Tone] * 1.25f, bevel: 0.03f);
            if (!Worn) S(-0.1f, 0.52f, 0.3f, 0.16f, 0.13f, 0.2f, new Tint(0.82f, 0.68f, 0.24f));
        }

        void Washer()
        {
            var c = Tone % 2 == 0 ? China : s_Paints[Tone] * 1.1f;
            Slab(0, 0.48f, 0, 0.74f, 0.9f, 0.66f, c, Stuff.Plaster, 0.03f, 0.15f); B(0, 0.03f, 0, 0.66f, 0.06f, 0.58f, Dark * 1.6f, Stuff.Plaster);
            B(0, 0.83f, -0.335f, 0.7f, 0.13f, 0.02f, c * 0.8f, Stuff.Metal, tex: 0.1f); B(-0.2f, 0.83f, -0.35f, 0.24f, 0.09f, 0.02f, c * 0.95f, Stuff.Plaster, tex: 0f);
            C(0.24f, 0.83f, -0.355f, 0.04f, 0.045f, 0.045f, Iron, rx: 90f, sides: 9, bottom: true); for (int k = 0; k < 2; k++) B(0.03f + k * 0.07f, 0.83f, -0.35f, 0.035f, 0.035f, 0.015f, k == 0 ? Red : Steel, Stuff.Plaster, tex: 0f);
            C(0, 0.43f, -0.335f, 0.05f, 0.27f, 0.25f, Steel, rx: 90f, sides: 16, bottom: true); C(0, 0.43f, -0.35f, 0.045f, 0.19f, 0.19f, Worn ? Dark : Glass * 0.6f, rx: 90f, sides: 16, bottom: true);
            B(0.23f, 0.43f, -0.375f, 0.03f, 0.1f, 0.03f, Iron, Stuff.Metal);
            if (Form == 0) Pad(-0.1f, 1f, 0, 0.45f, 0.13f, 0.4f, s_Cloths[Tone] * 1.3f, 0, 12f, 0, 0.05f);
            else if (Form == 1) { B(0.18f, 1.02f, 0.1f, 0.16f, 0.22f, 0.1f, s_Books[Tone], Stuff.Plaster, ry: 15f, tex: 0f); }
        }
    }
}
