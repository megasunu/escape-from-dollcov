using System;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 마당 담 한 토막(길이 4m)과 허물어진 벽(길이 5m)의 생김새. 충돌체는 높이 1.4m, 두께 0.3m 그대로이므로 담의 몸은 어디서나 1.32m 보다 높고
    /// 1.4m 를 거의 넘지 않는다 (이 빠진 곳도 윗면 8cm 안쪽이다, YardWallTests 가 본다).
    /// 몸(<see cref="Body"/>)은 늘 그리고, 잔손질(<see cref="Trim"/>)은 작은 살림과 함께 주인공 둘레에서만 그린다.
    /// </summary>
    public sealed class YardWallForms
    {
        const LandSurf M = LandSurf.Metal, W = LandSurf.Wood, C = LandSurf.Concrete, P = LandSurf.Plaster, B = LandSurf.Brick, R = LandSurf.Rock;
        /// <summary>담 겉면의 z, 갓돌 밑의 높이, 윗면.</summary>
        const float Face = 0.13f, Under = 1.33f, Top = 1.4f;

        static readonly Tint Grey = new Tint(0.61f, 0.6f, 0.56f), Pale = new Tint(0.74f, 0.71f, 0.66f), Iron = new Tint(0.19f, 0.21f, 0.2f), Rust = new Tint(0.43f, 0.27f, 0.18f), Snow = new Tint(0.88f, 0.91f, 0.95f),
            Ink = new Tint(0.12f, 0.12f, 0.12f), Hazard = new Tint(0.8f, 0.62f, 0.15f), Moss = new Tint(0.32f, 0.38f, 0.2f), Grass = new Tint(0.34f, 0.42f, 0.2f), Terra = new Tint(0.64f, 0.36f, 0.25f), Lime = new Tint(0.87f, 0.85f, 0.79f);
        static readonly Tint[] s_Brick = { new Tint(0.6f, 0.4f, 0.33f), new Tint(0.52f, 0.38f, 0.33f), new Tint(0.66f, 0.52f, 0.4f) }, s_Tile = { new Tint(0.42f, 0.56f, 0.55f), new Tint(0.72f, 0.68f, 0.56f), new Tint(0.62f, 0.42f, 0.35f), new Tint(0.45f, 0.5f, 0.6f) },
            s_Paint = { new Tint(0.3f, 0.45f, 0.5f), new Tint(0.62f, 0.62f, 0.58f), new Tint(0.58f, 0.34f, 0.24f), new Tint(0.4f, 0.48f, 0.36f) }, s_Paper = { new Tint(0.84f, 0.8f, 0.68f), new Tint(0.7f, 0.3f, 0.24f), new Tint(0.3f, 0.46f, 0.52f), new Tint(0.8f, 0.64f, 0.3f) },
            s_Spray = { new Tint(0.78f, 0.34f, 0.42f), new Tint(0.3f, 0.6f, 0.62f), new Tint(0.85f, 0.72f, 0.28f) }, s_Flower = { new Tint(0.82f, 0.36f, 0.42f), new Tint(0.88f, 0.72f, 0.32f), new Tint(0.86f, 0.82f, 0.84f), new Tint(0.62f, 0.42f, 0.68f) },
            s_Fence = { new Tint(0.55f, 0.42f, 0.3f), new Tint(0.72f, 0.7f, 0.63f), new Tint(0.38f, 0.47f, 0.43f) };

        readonly LandBrush m;
        readonly YardWall w;
        readonly Random m_R;

        YardWallForms(LandBrush brush, YardWall wall, int salt) { m = brush; w = wall; m_R = new Random(wall.Seed * 7 + salt); }

        float Rnd(float a, float b) => a + (float)m_R.NextDouble() * (b - a);
        bool Luck(float p) => m_R.NextDouble() < p;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Out(int s) => new Vector3(0, 0, s);

        /// <summary>몸을 겉면마다 나눠 담는다.</summary>
        public static void Body(YardWall w, LandMesh to)
        {
            var b = new LandBrush(to, LandmarkForms.WearOf(w.Zone), w.Seed % 9973, false);
            // 한두 겉면에 모아 그리는 횟수를 늘리지 않는다
            if (w.Look == YardLook.BrickFence) b.Merge = s => s == C ? B : s;
            else if (w.Look == YardLook.Wired) b.Merge = _ => C;
            new YardWallForms(b, w, 1).Draw();
        }

        /// <summary>가까이에서만 보이는 잔손질. 작은 살림의 그물 하나(회벽)에 모두 모인다.</summary>
        public static void Trim(YardWall w, LandMesh to)
        {
            var body = new LandMesh();
            Body(w, body);
            Trim(w, to, body.Faces);
        }

        /// <summary>몸의 면 수(body)를 이미 알 때. 몸을 다시 그려 세지 않는다.</summary>
        public static void Trim(YardWall w, LandMesh to, int body)
        {
            new YardWallForms(new LandBrush(to, LandmarkForms.WearOf(w.Zone), w.Seed % 9973, false) { Merge = _ => P }, w, 2) { m_Trim = to, m_Left = Most - body }.Dress();
        }

        /// <summary>담 하나의 면은 몸과 잔손질을 더해 이만큼까지.</summary>
        public const int Most = 250;
        LandMesh m_Trim;
        int m_Left;
        /// <summary>면이 cost 만큼 더 남았는지.</summary>
        bool Room(int cost) => m_Trim.Faces + cost <= m_Left;

        /// <summary>모래 자루로 쌓아 총알이 묻히는 담인지 (겉면의 갈래에는 흙이 없어 따로 묻는다).</summary>
        public static bool Soft(YardLook k) => k == YardLook.Bags;

        /// <summary>총알에 맞을 때의 겉면.</summary>
        public static LandSurf SurfOf(YardLook k)
        {
            switch (k)
            {
                case YardLook.Brick: case YardLook.BrickFence: case YardLook.HedgeWall: return B;
                case YardLook.Sheet: return M;
                case YardLook.Logs: case YardLook.Planks: case YardLook.Reed: return W;
                case YardLook.DryStone: case YardLook.FieldStone: return R;
                case YardLook.Stucco: case YardLook.Tiled: case YardLook.Bags: return P;
                default: return C;
            }
        }

        void Draw()
        {
            switch (w.Look)
            {
                case YardLook.Planter: Planter(); break;
                case YardLook.Tiled: Tiled(); break;
                case YardLook.Poster: Poster(); break;
                case YardLook.BrickFence: BrickFence(); break;
                case YardLook.HedgeWall: HedgeWall(); break;
                case YardLook.Sheet: Sheet(); break;
                case YardLook.Blast: Blast(); break;
                case YardLook.Logs: Logs(); break;
                case YardLook.DryStone: Stones(new Tint(0.5f, 0.5f, 0.46f), false); break;
                case YardLook.FieldStone: Stones(new Tint(0.66f, 0.6f, 0.5f), true); break;
                case YardLook.Stucco: Stucco(); break;
                case YardLook.Bags: Bags(); break;
                case YardLook.Wired: Wired(); break;
                case YardLook.Planks: Planks(); break;
                case YardLook.Reed: Reed(); break;
                default: Bricks(); break;
            }
        }

        // ── 함께 쓰는 것 ─────────────────────────────

        /// <summary>곧은 몸. 얼룩이 번지도록 앞뒤를 1m 쯤으로 나눈다.</summary>
        void Slab(float y0, float y1, float half, Tint c, LandSurf s, float tex = 0.8f, float cut = 1f)
        {
            for (int q = -1; q < 2; q += 2)
            {
                m.Quad(V(-2, y0, q * half), V(-2, y1, q * half), V(2, y1, q * half), V(2, y0, q * half), Out(q), c, s, cut, tex);
                m.Quad(V(q * 2, y0, -half), V(q * 2, y1, -half), V(q * 2, y1, half), V(q * 2, y0, half), V(q, 0, 0), c * 0.95f, s, 0f, tex);
            }
            m.Quad(V(-2, y1, -half), V(-2, y1, half), V(2, y1, half), V(2, y1, -half), Vector3.UnitY, c, s, 0f, tex);
        }

        bool Stands(YardEnd e) => e == YardEnd.Free || e == YardEnd.Corner;

        /// <summary>홀로 끝나는 곳과 모서리의 기둥.</summary>
        void Posts(Tint c, LandSurf s, Tint cap, LandSurf capSurf)
        {
            for (int q = -1; q < 2; q += 2)
            {
                var e = q < 0 ? w.Left : w.Right;
                if (!Stands(e)) continue;
                float wide = e == YardEnd.Corner ? 0.34f : 0.3f;
                m.Box(q * (2f - wide * 0.5f), 0.67f, 0, wide, 1.34f, 0.33f, c * 0.95f, s, tex: 0.8f);
                m.Box(q * (2f - wide * 0.5f), 1.38f, 0, wide + 0.06f, 0.08f, 0.39f, cap, capSurf, under: false, top: 0.86f);
            }
        }

        /// <summary>이어 얹은 갓돌. 하나는 이가 빠져 짧고, 허물어진 끝에는 얹히지 않았다.</summary>
        void Coping(Tint c, LandSurf s, int n = 5, float half = 0.165f)
        {
            float a = Stands(w.Left) ? -1.68f : w.Left == YardEnd.Fallen ? -1.05f : -2f, b = Stands(w.Right) ? 1.68f : w.Right == YardEnd.Fallen ? 1.05f : 2f, step = (b - a) / n;
            int chip = Luck(0.4f) ? m_R.Next(n) : -1;
            for (int k = 0; k < n; k++)
            {
                float x = a + (k + 0.5f) * step, t = Rnd(0.9f, 1.07f);
                if (k == chip) m.Box(x - step * 0.14f, 1.36f, 0.008f, step * 0.66f, 0.07f, half * 1.9f, c * t, s, 0f, Rnd(-5f, 5f), under: false);
                else m.Box(x, 1.365f, 0, step - 0.015f, 0.07f, half * 2f, c * t, s, under: false);
            }
        }

        /// <summary>허물어진 끝에 이 빠진 채 남은 벽돌.</summary>
        void Jagged(Tint c, LandSurf s)
        {
            for (int q = -1; q < 2; q += 2)
                if ((q < 0 ? w.Left : w.Right) == YardEnd.Fallen)
                    for (int k = 0; k < 3; k++) m.Box(q * (1.2f + k * 0.28f), 1.345f - k * 0.004f, Rnd(-0.03f, 0.03f), Rnd(0.16f, 0.24f), 0.045f, 0.2f, c * Rnd(0.8f, 1.1f), s, 0f, Rnd(-9f, 9f), under: false);
        }

        /// <summary>위가 울퉁불퉁한 나무 덩이 (속이 찬 생울타리).</summary>
        void Shrub(float x0, float x1, float y0, float half, Tint c, int n)
        {
            var y = new float[n + 1]; var h = new float[n + 1];
            for (int i = 0; i <= n; i++) { y[i] = Rnd(1.345f, 1.41f); h[i] = half * Rnd(0.82f, 1.06f); }
            for (int i = 0; i < n; i++)
            {
                float a = x0 + (x1 - x0) * i / n, b = x0 + (x1 - x0) * (i + 1) / n;
                var t = c * Rnd(0.82f, 1.16f);
                float mid = y0 + (1.35f - y0) * 0.5f;
                for (int q = -1; q < 2; q += 2)
                {
                    // 아래는 그늘지고 가운데가 불룩하다
                    m.Quad(V(a, y0, q * half * 0.85f), V(a, mid + (i % 2) * 0.07f, q * h[i] * 1.05f), V(b, mid + (i + 1) % 2 * 0.07f, q * h[i + 1] * 1.05f), V(b, y0, q * half * 0.85f), V(0, -0.1f, q), c * Rnd(0.62f, 0.86f), P, 0f, 0.9f, false);
                    m.Quad(V(a, mid + (i % 2) * 0.07f, q * h[i] * 1.05f), V(a, y[i], q * h[i] * 0.8f), V(b, y[i + 1], q * h[i + 1] * 0.8f), V(b, mid + (i + 1) % 2 * 0.07f, q * h[i + 1] * 1.05f), V(0, 0.2f, q), t, P, 0f, 0.9f, false);
                }
                m.Quad(V(a, y[i], -h[i] * 0.8f), V(a, y[i], h[i] * 0.8f), V(b, y[i + 1], h[i + 1] * 0.8f), V(b, y[i + 1], -h[i + 1] * 0.8f), Vector3.UnitY, t * 1.15f, P, 0f, 0.9f, false);
            }
            for (int q = -1; q < 2; q += 2) m.Quad(V(q < 0 ? x0 : x1, y0, -half * 0.9f), V(q < 0 ? x0 : x1, 1.35f, -half * 0.7f), V(q < 0 ? x0 : x1, 1.35f, half * 0.7f), V(q < 0 ? x0 : x1, y0, half * 0.9f), V(q, 0, 0), c * 0.85f, P, 0f, 0.9f, false);
        }

        // ── 도심지 ─────────────────────────────

        /// <summary>콘크리트 화단 담: 흙 위로 자란 사철나무와 쇠 난간.</summary>
        void Planter()
        {
            var c = Grey * Rnd(0.92f, 1.1f);
            Slab(0f, 0.86f, 0.145f, c, C);
            m.Box(0, 0.9f, 0, 4f, 0.09f, 0.35f, c * 1.12f, C, under: false);
            Shrub(-1.97f, 1.97f, 0.9f, 0.13f, Luck(0.25f) ? new Tint(0.45f, 0.4f, 0.24f) : new Tint(0.27f, 0.38f, 0.2f), 8);
            var iron = Luck(0.3f) ? Rust : Iron;
            for (int q = -1; q < 2; q += 2)
            {
                m.Beam(V(-2f, 1.37f, q * 0.145f), V(2f, 1.37f, q * 0.145f), 0.035f, 0.035f, iron, M);
                for (int k = 0; k < 4; k++) m.Rod(V(-1.94f + k * 1.293f, 0.94f, q * 0.145f), V(-1.94f + k * 1.293f, 1.36f, q * 0.145f), 0.014f, iron, M, 3);
            }
        }

        /// <summary>타일 붙인 담: 떨어져 나간 자리에 콘크리트가 드러났다.</summary>
        void Tiled()
        {
            var c = s_Tile[m_R.Next(4)];
            Slab(0f, Under, Face, c, P, 0.3f);
            var band = Tint.Mix(c, Lime, 0.6f);
            for (int q = -1; q < 2; q += 2)
            {
                m.Mark(0, 1.06f, q * (Face + 0.004f), 4f, 0.2f, Out(q), band);
                m.Mark(0, 0.1f, q * (Face + 0.004f), 4f, 0.2f, Out(q), c * 0.6f);
                for (int k = 0; k < 4; k++) m.Mark(-1.75f + m_R.Next(15) * 0.25f, 0.325f + m_R.Next(6) * 0.15f, q * (Face + 0.007f), m_R.Next(1, 3) * 0.25f, m_R.Next(1, 3) * 0.15f, Out(q), Grey * Rnd(0.7f, 0.95f));
            }
            Posts(c * 0.9f, P, Pale, C); Coping(Pale, C);
        }

        /// <summary>벽보와 낙서가 겹친 콘크리트 담.</summary>
        void Poster()
        {
            var c = Grey * Rnd(0.95f, 1.12f);
            Slab(0f, Under, Face, c, C);
            for (int q = -1; q < 2; q += 2)
            {
                float x = Rnd(-1.6f, -1.1f);
                int n = m_R.Next(2, 5);
                for (int k = 0; k < n; k++)
                {
                    float wide = Rnd(0.42f, 0.62f), high = wide * 1.35f;
                    float y = Rnd(0.68f, 0.84f), turn = Rnd(-4f, 4f), z = q * (Face + 0.004f + k * 0.002f);
                    int paper = m_R.Next(4);
                    m.Mark(x, y, z, wide, high, Out(q), s_Paper[paper] * Rnd(0.8f, 1f), P, turn);
                    // 제목 줄과 그림
                    m.Mark(x, y + high * 0.34f, z + q * 0.001f, wide * 0.8f, high * 0.1f, Out(q), paper == 0 ? Ink * 1.5f : Lime * 0.9f, P, turn);
                    m.Mark(x, y - high * 0.06f, z + q * 0.001f, wide * 0.6f, high * 0.42f, Out(q), s_Paper[(paper + 1 + k) % 4] * 0.72f, P, turn);
                    x += Rnd(0.5f, 0.85f);
                }
                if (Luck(0.55f)) Spray(Rnd(-0.6f, 0.9f), q);
            }
            Posts(c * 0.93f, C, Grey * 1.15f, C); Coping(Grey * 1.15f, C, 2); Jagged(c * 0.8f, C);
        }

        static readonly string[] s_Words = { "돌려줘", "여기요", "가지마", "우리집" };

        /// <summary>뿌리개로 쓴 낙서: 짧은 말, 인형 얼굴, 휘갈긴 획.</summary>
        void Spray(float x, int q)
        {
            var c = s_Spray[m_R.Next(3)];
            float z = q * (Face + 0.016f);
            int kind = m_R.Next(4);
            if (kind < 2 && q > 0) { m.Text(s_Words[m_R.Next(4)], x, Rnd(0.55f, 0.8f), z, Rnd(0.3f, 0.38f), Out(q), c, P); return; }
            if (kind < 3)
            {
                for (int k = 0; k < 9; k++)
                {
                    float g = k * 0.698f, h = g + 0.698f;
                    Vector3 O(float t, float r) => V(x + (float)Math.Sin(t) * r, 0.72f + (float)Math.Cos(t) * r, z);
                    m.Quad(O(g, 0.27f), O(g, 0.32f), O(h, 0.32f), O(h, 0.27f), Out(q), c, P, 0f, 0.1f, false);
                }
                // 한쪽 눈은 단추, 한쪽은 꿰맨 가위표
                m.Mark(x - 0.1f, 0.78f, z, 0.07f, 0.07f, Out(q), c, P, 45f); m.Mark(x + 0.1f, 0.78f, z, 0.13f, 0.03f, Out(q), c, P, 45f); m.Mark(x + 0.1f, 0.78f, z, 0.13f, 0.03f, Out(q), c, P, -45f); m.Mark(x, 0.6f, z, 0.2f, 0.035f, Out(q), c, P, 6f);
                return;
            }
            var a = V(x - 0.6f, 0.55f, z);
            for (int k = 0; k < 6; k++)
            {
                var b = V(x - 0.6f + (k + 1) * 0.2f, k % 2 == 0 ? Rnd(0.85f, 1.15f) : Rnd(0.35f, 0.6f), z);
                var u = Vector3.Normalize(Vector3.Cross(b - a, Vector3.UnitZ)) * 0.035f;
                m.Quad(a - u, a + u, b + u, b - u, Out(q), c, P, 0f, 0.1f, false);
                a = b;
            }
        }

        // ── 주거 ─────────────────────────────

        void Bricks()
        {
            var c = s_Brick[w.Zone == MapLayout.Downtown ? 1 : m_R.Next(3)];
            Slab(0f, Under, Face, c, B, 1f);
            for (int q = -1; q < 2; q += 2)
            {
                m.Mark(0, 0.09f, q * (Face + 0.012f), 4f, 0.18f, Out(q), Grey * 0.85f, C);
                // 벽돌이 빠진 자리와 덧바른 회
                for (int k = 0; k < 4; k++) m.Mark(Rnd(-1.6f, 1.6f), 0.3f + 0.15f * m_R.Next(6), q * (Face + 0.004f), 0.28f, 0.07f, Out(q), c * (k < 2 ? 0.5f : 1.25f), B);
                if (Luck(0.4f)) m.Blot(Rnd(-1.1f, 1.1f), 0.66f, q * (Face + 0.003f), Rnd(0.7f, 1.3f), 0.6f, Out(q), new Tint(0.72f, 0.67f, 0.58f), C, 3);
            }
            Posts(c, B, Pale, C); Coping(Pale, C); Jagged(c, B);
        }

        /// <summary>낮은 벽돌담 위에 세운 나무 울타리.</summary>
        void BrickFence()
        {
            var c = s_Brick[m_R.Next(3)]; var f = s_Fence[m_R.Next(3)];
            Slab(0f, 0.62f, 0.145f, c, B, 1f);
            m.Box(0, 0.65f, 0, 4f, 0.07f, 0.34f, Pale, C, under: false);
            Boards(0.68f, f, 15, 0.262f, 0.05f);
            for (int q = -1; q < 2; q += 2) m.Beam(V(-2f, 1.14f, q * 0.075f), V(2f, 1.14f, q * 0.075f), 0.04f, 0.08f, f * 0.85f, W);
            Posts(c, B, Pale, C);
        }

        /// <summary>촘촘히 세운 널: 사이가 거의 비치지 않는다.</summary>
        void Boards(float y0, Tint c, int n, float wide, float half)
        {
            float step = 4f / n;
            for (int k = 0; k < n; k++)
            {
                float x = -2f + (k + 0.5f) * step, h = Rnd(1.335f, Top), a = x - wide * 0.5f, b = x + wide * 0.5f, lean = Rnd(-0.012f, 0.012f), z = half * (k % 2 == 0 ? 1f : 0.8f);
                var t = c * Rnd(0.8f, 1.12f);
                for (int q = -1; q < 2; q += 2) m.Quad(V(a, y0, q * z), V(a + lean, h, q * z), V(b + lean, h - 0.01f, q * z), V(b, y0, q * z), Out(q), t, W, 0f, 0.8f);
                m.Quad(V(a + lean, h, -z), V(a + lean, h, z), V(b + lean, h - 0.01f, z), V(b + lean, h - 0.01f, -z), Vector3.UnitY, t * 1.15f, W, 0f, 0.6f);
            }
        }

        /// <summary>벽돌 기둥과 낮은 단 사이를 채운 생울타리.</summary>
        void HedgeWall()
        {
            var c = s_Brick[m_R.Next(3)];
            Slab(0f, 0.42f, 0.145f, c, B, 1f);
            Shrub(-1.98f, 1.98f, 0.4f, 0.152f, new Tint(0.29f, 0.42f, 0.2f), 11);
            Posts(c, B, Pale, C);
            m.Box(0, 0.68f, 0, 0.26f, 1.36f, 0.33f, c * 0.95f, B, tex: 0.9f);
        }

        // ── 공장과 항만 ─────────────────────────────

        /// <summary>골판 가림막: 장마다 칠이 다르고 아래는 콘크리트 받침.</summary>
        void Sheet()
        {
            const int Waves = 24;
            int shift = m_R.Next(4);
            for (int q = -1; q < 2; q += 2)
                for (int k = 0; k < Waves; k++)
                {
                    float a = -2f + 4f * k / Waves, b = -2f + 4f * (k + 1) / Waves, za = q * (k % 2 == 0 ? 0.095f : 0.135f), zb = q * (k % 2 == 0 ? 0.135f : 0.095f);
                    int sheet = k / 6;
                    m.Quad(V(a, 0.05f, za), V(a, 1.345f, za), V(b, 1.345f, zb), V(b, 0.05f, zb), Out(q), s_Paint[(shift + (sheet == 2 ? 1 : 0)) % 4] * (0.92f + sheet % 2 * 0.1f), M, 0f, 0.6f);
                }
            m.Beam(V(-2f, 1.365f, 0), V(2f, 1.365f, 0), 0.3f, 0.06f, Rust * 1.1f, M);
            for (int q = -1; q < 2; q += 2)
            {
                m.Quad(V(q * 1.99f, 0f, -0.13f), V(q * 1.99f, 1.34f, -0.13f), V(q * 1.99f, 1.34f, 0.13f), V(q * 1.99f, 0f, 0.13f), V(q, 0, 0), Rust, M);
                if (w.Seed % 3 == 0) Stripes(q, 0.72f, 0.24f, 0.139f, M, 8);
            }
            foreach (float x in new[] { -1.4f, 1.4f }) m.Box(x, 0.1f, 0, 0.5f, 0.2f, 0.38f, Grey * 0.9f, C);
        }

        /// <summary>노랑과 검정 빗금 띠.</summary>
        void Stripes(int q, float y, float high, float z, LandSurf s, int n)
        {
            float step = 3.9f / n;
            for (int k = 0; k < n; k++)
            {
                float a = -1.95f + k * step;
                m.Quad(V(a, y - high * 0.5f, q * z), V(a + step * 0.5f, y + high * 0.5f, q * z), V(a + step, y + high * 0.5f, q * z), V(a + step * 0.5f, y - high * 0.5f, q * z), Out(q), Hazard * Rnd(0.8f, 1f), s, 0f, 0.5f);
            }
            m.Mark(0, y, q * (z - 0.003f), 3.94f, high, Out(q), Ink * 1.3f, s);
        }

        /// <summary>콘크리트 방호벽 두 장.</summary>
        void Blast()
        {
            var c = Grey * Rnd(0.9f, 1.1f);
            for (int k = -1; k < 2; k += 2)
            {
                var t = c * Rnd(0.94f, 1.05f);
                m.Box(k * 1f, 0.15f, 0, 1.98f, 0.3f, 0.36f, t * 0.9f, C, top: 0.9f);
                m.Box(k * 1f, 0.83f, 0, 1.97f, 1.1f, 0.28f, t, C, cut: 1f, under: false);
                m.Box(k * 1f, 1.385f, 0, 1.9f, 0.03f, 0.24f, t * 1.08f, C, under: false);
            }
            for (int q = -1; q < 2; q += 2)
            {
                Stripes(q, 1.16f, 0.26f, 0.147f, C, 9);
                m.Mark(-1f, 0.66f, q * 0.144f, 0.5f, 0.36f, Out(q), Lime * 0.9f, C);
                m.Mark(1f, 0.55f, q * 0.144f, 0.9f, 0.06f, Out(q), c * 0.6f, C);
            }
        }

        // ── 숲과 늪 ─────────────────────────────

        /// <summary>말뚝 사이에 뉘어 쌓은 통나무.</summary>
        void Logs()
        {
            var bark = new Tint(0.4f, 0.31f, 0.23f); var cut = new Tint(0.7f, 0.56f, 0.38f);
            for (int k = 0; k < 5; k++)
            {
                float y = 0.14f + k * 0.272f, r = k == 4 ? 0.145f : 0.15f, a = -1.99f + Rnd(0f, 0.06f), b = 1.99f - Rnd(0f, 0.06f);
                var t = bark * Rnd(0.82f, 1.15f);
                m.Rod(V(a, y, 0), V(b, y, 0), r, t, W, 7);
                for (int q = -1; q < 2; q += 2)
                {
                    var l = new Vector3[7];
                    for (int i = 0; i < 7; i++) { float g = i * 6.2832f / 7f; l[i] = V(q < 0 ? a : b, y + (float)Math.Cos(g) * r, (float)Math.Sin(g) * r); }
                    m.Plate(l, V(q, 0, 0), cut * Rnd(0.85f, 1.05f), W);
                }
            }
            foreach (float x in new[] { -1.5f, 1.5f })
                for (int q = -1; q < 2; q += 2) m.Box(x, 0.68f, q * 0.17f, 0.11f, Rnd(1.34f, 1.4f), 0.08f, bark * 0.8f, W);
        }

        /// <summary>돌을 맞물려 쌓은 담. fine 이면 다듬어 쌓고 갓돌을 얹었다.</summary>
        void Stones(Tint c, bool fine)
        {
            Slab(0f, Under, Face - 0.012f, c * (fine ? 0.82f : 0.5f), R, 0.9f, 0f);
            for (int q = -1; q < 2; q += 2)
            {
                float y = 0f;
                for (int row = 0; row < 4; row++)
                {
                    float high = row == 3 ? Under - y : Rnd(0.27f, 0.39f), x = -2f;
                    while (x < 1.95f)
                    {
                        float wide = Math.Min(2f - x, Rnd(0.68f, 1.15f));
                        if (2f - x - wide < 0.4f) wide = 2f - x;
                        float G() => Rnd(0.012f, fine ? 0.025f : 0.05f);
                        float z0 = q * Rnd(Face, Face + 0.03f), z1 = q * Rnd(Face - 0.008f, Face + 0.02f);
                        m.Quad(V(x + G(), y + G(), z0), V(x + G(), y + high - G(), z1), V(x + wide - G(), y + high - G(), z1), V(x + wide - G(), y + G(), z0), Out(q), c * Rnd(0.76f, 1.18f), R, 0f, 0.9f);
                        x += wide;
                    }
                    y += high;
                }
            }
            if (fine) { Posts(c, R, c * 1.15f, R); Coping(c * 1.18f, R, 4); return; }
            for (int k = 0; k < 7; k++) m.Box(-1.72f + k * 0.573f, 1.355f, Rnd(-0.02f, 0.02f), Rnd(0.5f, 0.57f), Rnd(0.05f, 0.09f), Rnd(0.24f, 0.31f), c * Rnd(0.85f, 1.15f), R, 0f, Rnd(-7f, 7f), under: false, top: 0.86f);
        }

        /// <summary>눈 덮인 비행장의 모래 자루 담.</summary>
        void Bags()
        {
            var c = new Tint(0.57f, 0.55f, 0.46f);
            Slab(0f, 1.3f, 0.1f, c * 0.5f, P, 0.5f, 0f);
            for (int row = 0; row < 4; row++)
            {
                float y = row * 0.33f, x = row % 2 == 0 ? -2f : -2.4f;
                for (; x < 1.99f; x += 0.8f)
                {
                    float a = Math.Max(-2f, x + 0.008f), b = Math.Min(2f, x + 0.792f), sag = Rnd(0f, 0.02f);
                    if (b - a < 0.1f) continue;
                    for (int q = -1; q < 2; q += 2)
                    {
                        var t = c * Rnd(0.85f, 1.12f);
                        float z = q * Rnd(0.148f, 0.165f);
                        m.Quad(V(a, y + 0.01f, q * 0.11f), V(a + 0.05f, y + 0.17f - sag, z), V(b - 0.05f, y + 0.17f, z), V(b, y + 0.01f, q * 0.11f), V(0, -0.3f, q), t * 0.94f, P, 0f, 0.6f);
                        m.Quad(V(a + 0.05f, y + 0.17f - sag, z), V(a + 0.02f, y + 0.325f, q * 0.105f), V(b - 0.02f, y + 0.325f, q * 0.105f), V(b - 0.05f, y + 0.17f, z), V(0, 0.3f, q), t, P, 0f, 0.6f);
                    }
                }
            }
            SnowCap(1.3f, 0.125f, 6);
        }

        /// <summary>윗면에 두툼하게 쌓인 눈.</summary>
        void SnowCap(float y0, float half, int n)
        {
            var y = new float[n + 1];
            for (int i = 0; i <= n; i++) y[i] = Rnd(1.35f, 1.415f);
            for (int i = 0; i < n; i++)
            {
                float a = -2f + 4f * i / n, b = -2f + 4f * (i + 1) / n;
                for (int q = -1; q < 2; q += 2) m.Quad(V(a, y0, q * half), V(a, y[i], q * half * 0.55f), V(b, y[i + 1], q * half * 0.55f), V(b, y0, q * half), V(0, 0.6f, q), Snow * 0.94f, P, 0f, 0.2f, false);
                m.Quad(V(a, y[i], -half * 0.55f), V(a, y[i], half * 0.55f), V(b, y[i + 1], half * 0.55f), V(b, y[i + 1], -half * 0.55f), Vector3.UnitY, Snow, P, 0f, 0.2f, false);
            }
        }

        /// <summary>철조망을 얹은 콘크리트 방호벽.</summary>
        void Wired()
        {
            var c = Grey * Rnd(0.92f, 1.06f);
            Slab(0f, 1.3f, 0.145f, c, C);
            m.Box(0, 0.11f, 0, 4f, 0.22f, 0.38f, c * 0.88f, C, top: 0.92f);
            SnowCap(1.29f, 0.165f, 6);
            for (int k = 0; k < 4; k++) m.Rod(V(-1.86f + k * 1.24f, 1.3f, 0), V(-1.86f + k * 1.24f, 1.55f, 0), 0.016f, Rust, M, 3);
            foreach (float y in new[] { 1.45f, 1.53f }) m.Rod(V(-2f, y, 0), V(2f, y, 0), 0.008f, Rust * 1.2f, M, 3);
            for (int q = -1; q < 2; q += 2) m.Mark(0, 0.76f, q * 0.148f, 0.03f, 1.06f, Out(q), c * 0.55f, C);
        }

        /// <summary>삭은 널빤지 담: 띠장에 못 박은 널이 들쭉날쭉하고 덧댄 판이 있다.</summary>
        void Planks()
        {
            var c = new Tint(0.44f, 0.4f, 0.31f);
            Boards(0.01f, c, 17, 0.228f, 0.105f);
            for (int q = -1; q < 2; q += 2)
            {
                foreach (float y in new[] { 0.34f, 1.08f }) m.Beam(V(-2f, y + Rnd(-0.03f, 0.03f), q * 0.125f), V(2f, y + Rnd(-0.03f, 0.03f), q * 0.125f), 0.04f, 0.09f, c * 0.75f, W);
                m.Box(Rnd(-1.2f, 1.2f), Rnd(0.6f, 0.8f), q * 0.15f, Rnd(0.8f, 1.2f), 0.17f, 0.025f, c * 1.25f, W, 0f, 0f, Rnd(-16f, 16f), under: false);
            }
            foreach (float x in new[] { -1.93f, 1.93f }) m.Box(x, 0.69f, 0, 0.13f, 1.38f, 0.3f, c * 0.7f, W);
        }

        /// <summary>말뚝에 갈대를 엮은 담.</summary>
        void Reed()
        {
            var c = new Tint(0.6f, 0.52f, 0.33f);
            Slab(0f, 1.34f, 0.085f, c * 0.78f, W, 0.9f, 0f);
            const int Cols = 8, Rows = 5;
            for (int q = -1; q < 2; q += 2)
                for (int r = 0; r < Rows; r++)
                    for (int k = 0; k < Cols; k++)
                    {
                        if ((r + k + (q > 0 ? 0 : 1)) % 2 == 0) continue;
                        float a = -2f + k * 0.5f, y = 0.02f + r * 0.266f;
                        m.Quad(V(a, y, q * 0.095f), V(a, y + 0.25f, q * 0.095f), V(a + 0.5f, y + 0.25f, q * 0.13f), V(a + 0.5f, y, q * 0.13f), Out(q), c * Rnd(0.85f, 1.2f), W, 0f, 0.9f);
                    }
            for (int k = 0; k < 5; k++) m.Box(-1.94f + k * 0.97f, 0.69f, 0, 0.09f, Rnd(1.36f, 1.4f), 0.28f, new Tint(0.36f, 0.3f, 0.22f), W);
            // 위로 삐져나온 이삭
            for (int k = 0; k < 9; k++) { float x = Rnd(-1.9f, 1.9f), l = Rnd(-0.06f, 0.06f); m.Plate(new[] { V(x - 0.03f, 1.33f, 0.08f), V(x + l, 1.45f, 0.09f), V(x + 0.03f, 1.33f, 0.08f) }, Vector3.UnitZ, c * 1.1f, W); m.Plate(new[] { V(x - 0.03f, 1.33f, -0.08f), V(x + l, 1.45f, -0.09f), V(x + 0.03f, 1.33f, -0.08f) }, -Vector3.UnitZ, c * 1.1f, W); }
        }

        /// <summary>흰 회벽에 붉은 기와 갓.</summary>
        void Stucco()
        {
            Slab(0f, Under, Face, Lime, P, 0.4f);
            for (int q = -1; q < 2; q += 2)
            {
                m.Mark(0, 0.14f, q * (Face + 0.006f), 4f, 0.28f, Out(q), new Tint(0.62f, 0.56f, 0.48f), P);
                if (Luck(0.45f)) { float x = Rnd(-1.2f, 1.2f); m.Blot(x, 0.62f, q * (Face + 0.004f), Rnd(0.5f, 0.9f), 0.44f, Out(q), new Tint(0.6f, 0.52f, 0.43f), P, 5); }
            }
            Posts(Lime * 0.97f, P, Terra, P); Coping(Terra, P, 6, 0.17f); Jagged(new Tint(0.6f, 0.44f, 0.36f), P);
        }

        // ── 잔손질 ─────────────────────────────

        bool Masonry => w.Look != YardLook.Logs && w.Look != YardLook.Planks && w.Look != YardLook.Reed && w.Look != YardLook.Sheet && w.Look != YardLook.Bags;
        float Skin => w.Look == YardLook.Planter || w.Look == YardLook.Wired || w.Look == YardLook.Blast || w.Look == YardLook.BrickFence || w.Look == YardLook.HedgeWall ? 0.149f : w.Look == YardLook.DryStone || w.Look == YardLook.FieldStone || w.Look == YardLook.Bags || w.Look == YardLook.Logs ? 0.168f : 0.143f;

        /// <summary>물때와 이끼를 섞을 몸의 빛깔.</summary>
        Tint Tone => w.Look == YardLook.Stucco ? Lime : w.Look == YardLook.DryStone || w.Look == YardLook.FieldStone ? new Tint(0.54f, 0.52f, 0.46f) : w.Look == YardLook.Brick || w.Look == YardLook.BrickFence || w.Look == YardLook.HedgeWall ? new Tint(0.55f, 0.4f, 0.33f) : Grey;

        void Dress()
        {
            bool snow = w.Zone == MapLayout.Snow, damp = w.Zone == MapLayout.Woods || w.Zone == MapLayout.Marsh;
            if (w.Hit != 0) { if (Room(35)) Shots(w.Hit); }
            else if (w.Lean != 0 && w.Zone != MapLayout.Resort)
            {
                bool town = w.Look == YardLook.Planter || w.Look == YardLook.Brick || w.Look == YardLook.Poster;
                if (town && Room(108) && Luck(0.12f)) Bike(w.Lean);
                else if (Room(24) && Luck(0.16f)) Plank(w.Lean);
            }
            // 담 밑의 풀 (눈밭에서는 밀려 쌓인 눈)
            for (int q = -1; q < 2; q += 2)
                for (int k = 0; k < (snow ? 2 : damp ? 4 : 3) && Room(6); k++)
                {
                    float x = Rnd(-1.8f, 1.8f);
                    if (snow) { float a = Rnd(0.5f, 0.9f); x *= 0.7f; m.Plate(new[] { V(x - a, 0.01f, q * 0.16f), V(x - a * 0.3f, 0.16f, q * 0.16f), V(x + a * 0.5f, 0.12f, q * 0.16f), V(x + a, 0.01f, q * 0.16f), V(x, 0.01f, q * 0.36f) }, V(0, 0.8f, q), Snow, P, 0.1f, false); continue; }
                    var c = (damp ? Moss : Grass) * Rnd(0.85f, 1.25f);
                    for (int t = -1; t < 2; t++)
                    {
                        float h = Rnd(0.12f, 0.26f), e = x + t * 0.05f;
                        Vector3 a = V(e - 0.03f, 0, q * 0.19f), b = V(e + t * 0.07f, h, q * Rnd(0.17f, 0.25f)), d = V(e + 0.03f, 0, q * 0.19f);
                        m.Plate(new[] { a, b, d }, Out(q), c, P, 0.1f, false); m.Plate(new[] { a, b, d }, Out(-q), c * 0.85f, P, 0.1f, false);
                    }
                }
            if (Masonry)
                for (int q = -1; q < 2; q += 2)
                {
                    if (!Room(8)) break;
                    // 갓 밑으로 흘러내린 물때와 밑동의 이끼
                    if (w.Look != YardLook.Planter && w.Look != YardLook.HedgeWall && w.Look != YardLook.BrickFence) m.Streak(Rnd(-1.5f, 1.5f), 1.3f, q * (Skin + 0.003f), Rnd(0.04f, 0.09f), Rnd(0.5f, 1f), Out(q), Tone * 0.78f, P);
                    if (!snow) m.Blot(Rnd(-1.4f, 1.4f), 0.13f, q * (Skin + 0.003f), Rnd(0.7f, 1.3f), 0.22f, Out(q), Tint.Mix(Tone, Moss, 0.65f), P, 2);
                }
            switch (w.Look)
            {
                case YardLook.Tiled:
                    if (!Room(42)) break;
                    for (int q = -1; q < 2; q += 2)
                    {
                        for (int k = 1; k < 8; k++) m.Mark(-2f + k * 0.5f, 0.62f, q * (Face + 0.009f), 0.012f, 1.2f, Out(q), Grey * 0.7f);
                        foreach (float y in new[] { 0.475f, 0.775f, 0.95f }) m.Mark(0, y, q * (Face + 0.009f), 4f, 0.012f, Out(q), Grey * 0.7f);
                    }
                    break;
                case YardLook.Blast:
                    foreach (float x in new[] { -1.5f, -0.5f, 0.5f, 1.5f }) m.Box(x, 1.415f, 0, 0.12f, 0.03f, 0.04f, Rust, M, under: false);
                    break;
                case YardLook.BrickFence:
                case YardLook.Brick:
                case YardLook.HedgeWall:
                    if (Room(16) && w.Zone != MapLayout.Downtown && (Stands(w.Left) || Stands(w.Right)) && Luck(0.5f)) Mailbox(Stands(w.Left) ? -1 : 1, w.Seed % 2 == 0 ? 1 : -1);
                    break;
                case YardLook.Stucco:
                case YardLook.FieldStone:
                    if (w.Lean != 0 && Room(44)) Pots(w.Lean);
                    break;
            }
            for (int q = -1; q < 2; q += 2) if ((q < 0 ? w.Left : w.Right) == YardEnd.Fallen && Masonry && Room(40)) Rubble(q);
        }

        /// <summary>담 기둥에 단 우편함: 도로 쪽으로 조금 나온다.</summary>
        void Mailbox(int end, int q)
        {
            float x = end * 1.84f;
            m.Box(x, 1.05f, q * 0.23f, 0.24f, 0.3f, 0.13f, new Tint(0.64f, 0.22f, 0.17f), M);
            m.Mark(x, 1.13f, q * 0.298f, 0.17f, 0.025f, Out(q), Ink); m.Mark(x, 1.0f, q * 0.298f, 0.15f, 0.09f, Out(q), Lime);
        }

        void Pots(int q)
        {
            int n = m_R.Next(1, 3);
            for (int k = 0; k < n && Room(22); k++)
            {
                float x = (w.Seed % 2 == 0 ? -1f : 1f) * (1.45f - k * 0.42f), h = Rnd(0.2f, 0.3f);
                m.Box(x, h * 0.5f, q * 0.33f, 0.26f, h, 0.26f, Terra * Rnd(0.85f, 1.1f), P, top: 1.18f);
                for (int t = 0; t < 4; t++)
                {
                    float a = x + Rnd(-0.12f, 0.12f), z = q * (0.33f + Rnd(-0.1f, 0.1f)), y = h + Rnd(0.1f, 0.26f);
                    m.Plate(new[] { V(a - 0.05f, h, z), V(a, y, z), V(a + 0.05f, h, z) }, Out(q), Grass, P, 0.1f, false);
                    m.Plate(new[] { V(a - 0.045f, y, z), V(a, y + 0.045f, z), V(a + 0.045f, y, z), V(a, y - 0.045f, z + q * 0.01f) }, V(0, 0.5f, q), s_Flower[(w.Seed / 7 + t / 3) % 4], P, 0.1f, false);
                }
            }
        }

        /// <summary>허물어진 끝의 발치에 흩어진 조각.</summary>
        void Rubble(int end)
        {
            var c = w.Look == YardLook.Brick || w.Look == YardLook.BrickFence || w.Look == YardLook.HedgeWall || w.Look == YardLook.Stucco ? s_Brick[0] : w.Look == YardLook.DryStone || w.Look == YardLook.FieldStone ? new Tint(0.52f, 0.5f, 0.45f) : Grey;
            for (int k = 0; k < 4; k++) m.Box(end * Rnd(1.2f, 2.05f), 0.04f, (k % 2 == 0 ? 1 : -1) * Rnd(0.25f, 0.5f), Rnd(0.14f, 0.24f), Rnd(0.07f, 0.11f), Rnd(0.09f, 0.14f), c * Rnd(0.75f, 1.1f), P, 0f, Rnd(0f, 180f), under: false);
        }

        /// <summary>맞은 자국: 둘레가 밝게 부서지고 속이 어둡다. 싸움의 흔적이 가까이 있는 쪽에만.</summary>
        void Shots(int q)
        {
            float z = q * (Skin + 0.006f), x = Rnd(-0.9f, 0.9f);
            for (int k = 0; k < 5; k++)
            {
                float u = x + Rnd(-0.6f, 0.6f), y = Rnd(0.5f, 1.2f), r = Rnd(0.05f, 0.1f);
                m.Blot(u, y, z, r * 2f, r * 2f, Out(q), Masonry ? Pale : new Tint(0.6f, 0.52f, 0.42f), P, k);
                m.Mark(u, y, z + q * 0.002f, r * 0.55f, r * 0.55f, Out(q), Ink * 1.6f, P, 45f);
            }
        }

        /// <summary>기대 세운 널과 각목.</summary>
        void Plank(int q)
        {
            float x = Rnd(-1f, 1f);
            for (int k = 0; k < 2; k++) m.Box(x + k * 0.26f, 0.62f, q * 0.28f, k == 0 ? 0.2f : 0.09f, 1.25f, 0.03f, new Tint(0.56f, 0.45f, 0.32f) * Rnd(0.8f, 1.1f), W, -q * 11f, 0f, Rnd(-6f, 6f));
        }

        /// <summary>기대 세운 자전거.</summary>
        void Bike(int q)
        {
            var c = s_Paint[m_R.Next(4)];
            float x = Rnd(-0.7f, 0.7f);
            m.Place(x, 0f, q * 0.33f, -q * 8f);
            // 바퀴와 뼈대는 앞뒤로 보이는 납작한 띠다
            foreach (float a in new[] { -0.52f, 0.52f })
                for (int k = 0; k < 8; k++)
                {
                    float g = k * 0.7854f, h = g + 0.7854f;
                    Vector3 P0(float t, float r) => V(a + (float)Math.Cos(t) * r, 0.33f + (float)Math.Sin(t) * r, 0);
                    m.Leaf(P0(g, 0.285f), P0(g, 0.33f), P0(h, 0.33f), P0(h, 0.285f), Vector3.UnitZ, Ink * 1.4f, M);
                }
            void Tube(Vector3 a, Vector3 b) { var u = Vector3.Normalize(Vector3.Cross(b - a, Vector3.UnitZ)) * 0.019f; m.Leaf(a - u, a + u, b + u, b - u, Vector3.UnitZ, c, M); }
            Vector3 crank = V(-0.06f, 0.3f, 0), seat = V(-0.2f, 0.78f, 0), head = V(0.36f, 0.76f, 0);
            Tube(crank, seat); Tube(crank, head); Tube(seat, head); Tube(V(-0.52f, 0.33f, 0), crank); Tube(V(-0.52f, 0.33f, 0), seat); Tube(V(0.52f, 0.33f, 0), V(0.33f, 0.9f, 0));
            m.Box(-0.22f, 0.83f, 0, 0.22f, 0.05f, 0.11f, Ink, P); m.Rod(V(0.33f, 0.9f, -0.22f), V(0.33f, 0.9f, 0.22f), 0.014f, Iron, M, 3);
            m.Place();
        }

        // ── 허물어진 벽 ─────────────────────────────

        static readonly float[] s_Tops = { 2.4f, 2.2f, 1.5f, 1.8f, 0.9f, 0.6f, 1.2f, 0.4f };

        /// <summary>허물어진 벽의 겉면 (총알 소리와 파편).</summary>
        public static LandSurf RuinSurf(MapLayout zone)
            => zone == MapLayout.Residential || zone == MapLayout.Marsh ? B : zone == MapLayout.Woods ? R : zone == MapLayout.Resort || zone == MapLayout.Hospital ? P : C;

        /// <summary>
        /// 허물어진 벽 (길이 5m, 높이 2.4m). form 0~3 은 무너진 모양, 4~7 은 같은 모양의 다른 빛깔.
        /// 무너진 자리도 2.4m 까지 막히므로 널이나 골판으로 막아 두어, 보이는 것과 막는 것이 맞는다.
        /// </summary>
        public static void Ruin(MapLayout zone, int form, LandMesh to, bool far)
        {
            var s = RuinSurf(zone);
            var fill = RuinFill(zone);
            var b = new LandBrush(to, LandmarkForms.WearOf(zone), 300 + form, far) { Whole = s, Merge = k => k == M || k == W ? fill : s };
            new YardWallForms(b, new YardWall { Zone = zone, Seed = 91 + form }, 3).Broken(s, fill, form);
        }

        /// <summary>허물어진 벽의 한 자리(벽 기준 x 와 높이)의 겉면: 무너진 자리를 막은 널과 골판이면 나무나 쇠, 아니면 벽.</summary>
        public static LandSurf RuinAt(MapLayout zone, int form, float x, float y)
        {
            int k = Math.Max(0, Math.Min(7, (int)Math.Floor((x + 2.49f) / 0.623f)));
            float top = s_Tops[(k + form) % 8];
            return top <= 2f && y > top ? RuinFill(zone) : RuinSurf(zone);
        }

        static LandSurf RuinFill(MapLayout zone) => zone == MapLayout.Downtown || zone == MapLayout.Port || zone == MapLayout.Factory || zone == MapLayout.Snow ? M : W;

        void Broken(LandSurf s, LandSurf fill, int form)
        {
            bool other = form >= 4;
            Tint c = s == B ? w.Zone == MapLayout.Marsh ? new Tint(0.46f, 0.4f, 0.33f) : other ? new Tint(0.64f, 0.52f, 0.42f) : new Tint(0.56f, 0.36f, 0.3f)
                : s == R ? other ? new Tint(0.55f, 0.51f, 0.43f) : new Tint(0.47f, 0.48f, 0.45f) : s == P ? other ? new Tint(0.8f, 0.72f, 0.58f) : Lime : w.Zone == MapLayout.Port && other ? new Tint(0.52f, 0.57f, 0.57f) : Grey;
            var core = s == P ? new Tint(0.58f, 0.44f, 0.36f) : c * 0.8f;
            float T(int k) => s_Tops[(k + form) % 8];
            for (int k = 0; k < 8; k++)
            {
                float t = T(k), x = -2.18f + k * 0.623f;
                m.Box(x, t * 0.5f, 0, 0.625f, t, 0.4f, c * (0.94f + k % 3 * 0.04f), s, tex: 0.9f);
                // 드러난 속: 윗면과 그 아래 한 뼘
                if (t < 2.3f && !m.Far) m.Quad(V(x - 0.27f, t + 0.01f, -0.17f), V(x - 0.24f, t + 0.03f, 0.16f), V(x + 0.27f, t + 0.02f, 0.17f), V(x + 0.25f, t + 0.01f, -0.15f), Vector3.UnitY, w.Zone == MapLayout.Snow ? Snow : core, s, 0f, 0.6f, false);
            }
            // 무너진 자리를 막은 널과 골판
            var tone = fill == M ? s_Paint[(form + (int)w.Zone) % 4] : w.Zone == MapLayout.Marsh ? new Tint(0.44f, 0.4f, 0.31f) : new Tint(0.55f, 0.43f, 0.3f);
            for (int k = 0; k < 8; k++)
            {
                float t = T(k), x0 = -2.49f + k * 0.623f;
                if (t > 2f) continue;
                int n = m.Far ? 1 : 2;
                for (int i = 0; i < n; i++)
                {
                    float a = x0 + i * 0.623f / n, b = x0 + (i + 1) * 0.623f / n - (fill == W ? 0.012f : 0f), h = 2.29f + ((k * 3 + i * 5 + form) % 4) * 0.03f, z = fill == M ? i * 0.05f : 0.01f * i, z1 = fill == M ? 0.05f - i * 0.05f : z;
                    m.Leaf(V(a, t - 0.06f, z), V(a, h, z), V(b, h - (fill == W ? 0.015f : 0f), z1), V(b, t - 0.06f, z1), Vector3.UnitZ, tone * (0.84f + ((k * 5 + i * 3) % 4) * 0.08f), fill, 0f, 0.7f);
                }
            }
            // 널을 잡아 주는 띠장: 높은 기둥에서 높은 기둥까지
            for (int q = -1; q < 2; q += 2) m.Beam(V(-2.48f, 2.08f, q * 0.06f), V(2.48f, 2.08f, q * 0.06f), 0.05f, 0.09f, tone * 0.72f, fill);
            if (w.Zone == MapLayout.Port || w.Zone == MapLayout.Factory)
                for (int q = -1; q < 2; q += 2) for (int k = 0; k < 8; k++) if (T(k) > 1.1f) { float x = -2.18f + k * 0.623f; m.Quad(V(x - 0.3f, 0.75f, q * 0.204f), V(x - 0.1f, 1f, q * 0.204f), V(x + 0.2f, 1f, q * 0.204f), V(x, 0.75f, q * 0.204f), Out(q), Hazard * 0.9f, s, 0f, 0.5f); }
            if (!m.Far) for (int k = 0; k < 5; k++) m.Box(-2.1f + k * 1.02f, 0.08f, (k % 2 * 2 - 1) * (0.34f + k % 3 * 0.07f), 0.3f, 0.17f, 0.22f, core * (0.85f + k % 3 * 0.1f), s, 0f, k * 47f, under: false);
        }
    }
}
