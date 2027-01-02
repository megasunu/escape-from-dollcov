using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 길에 버려진 승용차들. 충돌체는 예전 상자 둘 그대로이고 겉모습만 둥근 차체로 그린다.
    /// 전장의 난수는 예전과 같은 차례로 같은 만큼만 뽑는다 (그래야 뒤에 짓는 물건의 자리와 길찾기 바닥이 바뀌지 않는다).
    /// 새로 늘어난 차이는 자리로 정하는 <see cref="Dice"/> 로 고른다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Color[] s_CarPaints =
        {
            new Color(0.72f, 0.71f, 0.67f), new Color(0.5f, 0.52f, 0.53f), new Color(0.3f, 0.42f, 0.4f), new Color(0.24f, 0.33f, 0.47f), new Color(0.5f, 0.2f, 0.17f), new Color(0.62f, 0.53f, 0.34f),
            new Color(0.36f, 0.42f, 0.29f), new Color(0.27f, 0.27f, 0.3f), new Color(0.56f, 0.66f, 0.66f), new Color(0.64f, 0.38f, 0.22f), new Color(0.44f, 0.28f, 0.34f), new Color(0.74f, 0.66f, 0.5f),
        };

        void BuildCar(Vector3 p, float yaw)
        {
            var c = Color.Lerp(new Color(0.5f, 0.15f, 0.12f), new Color(0.2f, 0.3f, 0.45f), (float)m_Rng.NextDouble());
            // 물에 빠진 차: 수면 밑으로 내려앉고 앞이 처진다
            var spot = p;
            bool sunk = Map.Plan != null && Map.Plan.InWater(p.x, p.z, 0f);
            if (sunk) p.y -= 0.58f;
            var f = new Fr(p, yaw);
            // 차종은 자리로 정한다 (길 찾기 바닥을 미리 굽기 때문에 판마다 충돌체가 달라지면 안 된다)
            // 0~3 승용차(둥근 차, 작은 차, 각진 차, 낮은 차), 4 택시, 5 짐차, 6 승합차, 7 순찰차, 8 짐칸 긴 가족차, 9 불탄 차
            int type = Mathf.Abs(Mathf.RoundToInt(p.x * 5f) * 13 + Mathf.RoundToInt(p.z * 5f) * 29) % 10;
            float cabZ = -0.3f, cabLen = 2.1f, cabTop = 1.55f;
            if (type == 5) { cabZ = 0.55f; cabLen = 1.35f; cabTop = 1.62f; }
            else if (type == 6) { cabZ = -0.45f; cabLen = 3.3f; cabTop = 2.05f; }
            else if (type == 8) { cabZ = -0.65f; cabLen = 2.85f; cabTop = 1.6f; }
            m_Kit.Solid(f.W(0, 0.6f, 0), new Vector3(1.9f, 0.8f, 4.3f), f.R, Surf.Metal);
            m_Kit.Solid(f.W(0, 0.95f + (cabTop - 0.95f) * 0.5f, cabZ), new Vector3(1.7f, cabTop - 0.95f, cabLen + 0.1f), f.R, Surf.Metal);
            m_Kit.At(p);

            var k = new CarLook { Type = type, CabZ = cabZ, CabLen = cabLen, Top = cabTop, Missing = -1 };
            bool rusty = DC(0.3f);
            if (rusty) c = new Color(0.42f, 0.27f, 0.18f); // 녹슨 차
            else c = Color.Lerp(c, new Color(0.45f, 0.45f, 0.45f), D(0.1f, 0.4f)); // 빛바랜 칠
            if (DC(0.25f)) c = PickD(new[] { new Color(0.75f, 0.74f, 0.7f), new Color(0.6f, 0.55f, 0.3f), new Color(0.28f, 0.38f, 0.3f) });
            if (type == 4) c = new Color(0.8f, 0.6f, 0.18f);
            else if (type == 7) c = new Color(0.22f, 0.26f, 0.34f);
            else if (type == 9) c = new Color(0.16f, 0.14f, 0.13f);
            else if (type == 6) c = Color.Lerp(c, PickD(new[] { new Color(0.72f, 0.72f, 0.68f), new Color(0.36f, 0.48f, 0.5f), new Color(0.6f, 0.45f, 0.3f) }), 0.7f);
            var lr = f.R * Quaternion.Euler(D(-2f, 2f), 0, D(-3.5f, 3.5f)); // 바퀴가 빠져 살짝 기운 차체
            if (sunk) lr *= Quaternion.Euler(8f, 0, 4f);
            if (type != 6) k.HoodUp = DC(0.16f);
            if (type == 5) { k.Loaded = DC(0.7f); if (k.Loaded) k.LoadTurn = D(-12f, 12f); }
            else if (type < 4) k.Luggage = DC(0.22f);
            if (DC(0.4f)) k.Missing = DI(0, 4);
            bool glass = DC(0.5f);
            if (glass) m_Kit.Box(f.W(D(-1.5f, 1.5f), 0.02f, D(-2.5f, 2.5f)), new Vector3(0.6f, 0.02f, 0.5f), Quaternion.Euler(0, D(0, 360), 0), new Color(0.32f, 0.36f, 0.38f), Surf.Concrete, 0.3f);

            if (!Surfaces.Available)
            {
                m_Kit.Box(f.W(0, 0.6f, 0), new Vector3(1.9f, 0.7f, 4.3f), lr, c, Surf.Metal);
                m_Kit.Box(f.W(0, 0.95f + (cabTop - 0.95f) * 0.5f, cabZ), new Vector3(1.7f, cabTop - 0.95f, cabLen), lr, Veh.GlassLow, Surf.Metal);
                return;
            }
            var dice = new Dice(spot);
            k.Rust = type == 9 ? 0.55f : rusty ? dice.R(0.45f, 0.7f) : dice.R(0f, 0.34f);
            if (type < 4 || type == 5 || type == 8) { if (dice.C(0.62f)) c = Color.Lerp(dice.P(s_CarPaints), new Color(0.45f, 0.45f, 0.45f), dice.R(0f, 0.25f)); }
            k.Paint = c;
            k.Broken = glass || type == 9 ? dice.I(4) : dice.C(0.2f) ? dice.I(4) : -1;
            k.Flat = dice.C(0.45f) ? dice.I(4) : -1;
            k.Snow = Snowy && !sunk && (Map.Plan == null || !Map.Plan.Indoors(p.x, p.z, 0f));
            PlaceCar(p, lr, k, dice);
        }

        struct CarLook
        {
            public int Type, Missing, Flat, Broken;
            public float CabZ, CabLen, Top, Rust, LoadTurn;
            public Color Paint;
            public bool HoodUp, Loaded, Luggage, Snow;
        }

        static readonly Arch[] s_CarArches = { new Arch(1.35f, 0.34f, 0.43f), new Arch(-1.35f, 0.34f, 0.43f) };
        // 바퀴집 둘레는 촘촘히, 문 쪽은 성기게 끊은 단면 자리
        static readonly float[] s_CarZ = { 2.15f, 2.09f, 1.9f, 1.78f, 1.69f, 1.53f, 1.35f, 1.17f, 1.01f, 0.92f, 0.1f, -0.92f, -1.01f, -1.17f, -1.35f, -1.53f, -1.69f, -1.78f, -1.92f, -2.09f, -2.15f };
        /// <summary>멀리서는 건너뛰는 단면.</summary>
        static bool FarSkips(int rib) => rib == 4 || rib == 8 || rib == 12 || rib == 16;
        readonly Rib[] m_CarRibs = new Rib[21], m_FarRibs = new Rib[17];

        void DrawCar(Veh v, CarLook k, ref Dice dice)
        {
            int type = k.Type;
            bool burnt = type == 9, van = type == 6, pick = type == 5;
            var c = k.Paint;
            Color trim = c * 0.8f, seam = c * 0.32f, metal = burnt ? new Color(0.24f, 0.2f, 0.18f) : Veh.Chrome;
            var coat = new Coat(c, k.Rust, dice.I(9999));
            float back = k.CabZ - k.CabLen * 0.5f, nose = k.CabZ + k.CabLen * 0.5f;

            // ── 차체: 앞뒤가 둥글게 모이고 바퀴집이 파인 통 ──
            // 덮개 높이(앞끝, 운전칸 앞), 꽁무니 높이, 모서리 둥글기, 가운데가 솟은 정도, 앞뒤가 좁아지는 정도
            float h0 = 0.8f, h1 = 0.92f, t0 = 0.94f, t1 = 0.86f, edge = 0.1f, rise = 0.05f, pinch = 0.2f;
            switch (type)
            {
                case 1: h0 = 0.82f; h1 = 0.96f; t0 = 0.97f; t1 = 0.84f; edge = 0.16f; rise = 0.08f; pinch = 0.28f; break;
                case 2: case 4: h0 = 0.87f; h1 = 0.92f; t0 = 0.93f; t1 = 0.89f; edge = 0.055f; rise = 0.03f; pinch = 0.08f; break;
                case 3: h0 = 0.72f; h1 = 0.9f; t0 = 0.96f; t1 = 0.9f; edge = 0.12f; rise = 0.04f; break;
                case 5: h0 = 0.88f; h1 = 0.95f; t0 = 0.92f; t1 = 0.92f; edge = 0.07f; rise = 0.05f; pinch = 0.1f; break;
                case 6: h0 = 0.86f; h1 = 1f; t0 = 1f; t1 = 1f; edge = 0.08f; pinch = 0.14f; break;
                case 8: h0 = 0.84f; h1 = 0.93f; t0 = 0.95f; t1 = 0.93f; edge = 0.08f; pinch = 0.12f; break;
            }
            float Deck(float z) => z > nose ? Mathf.Lerp(h1, h0, (z - nose) / (2.1f - nose)) : z < back ? Mathf.Lerp(t0, t1, (back - z) / (back + 2.1f + 0.001f)) : Mathf.Lerp(t0, h1, (z - back) / (nose - back));
            for (int i = 0; i < s_CarZ.Length; i++)
            {
                float z = s_CarZ[i], a = Mathf.Abs(z), end = a > 2.12f ? 1f : a > 2f ? 0.45f : a > 1.85f ? 0.12f : 0f, top = Deck(z) - end * edge * 0.7f;
                m_CarRibs[i] = new Rib(z, 0.94f - end * pinch, top, top + rise * (pick && z < back ? 0f : 1f) * (1f - end * 0.7f), edge);
            }
            Vector4 dent = default;
            if (dice.C(burnt ? 0.8f : 0.35f)) dent = new Vector4(dice.C(0.5f) ? 0.9f : -0.9f, 0.75f, dice.C(0.6f) ? 2f : dice.C(0.5f) ? -2f : 0.1f, dice.R(0.1f, 0.2f));
            if (v.Far) for (int i = 0, n = 0; i < m_CarRibs.Length; i++) if (!FarSkips(i)) m_FarRibs[n++] = m_CarRibs[i];
            v.Hull(v.Far ? m_FarRibs : m_CarRibs, s_CarArches, 0.24f, 0.012f, coat, dent, v.Far);
            v.B(0, 0.44f, 0, 1.46f, 0.4f, 3.9f, Veh.Dark * 0.6f, Surf.Metal, 0, 0, 0, 0f);

            // ── 운전칸 ──
            float belt = Mathf.Min(h1, t0) - 0.02f, lid = k.Top - 0.02f - (burnt ? 0.05f : 0f);
            // 밑은 충돌체보다 조금 길고 위는 조금 짧게 눕힌다
            float b0 = back - 0.08f, f0 = nose + 0.12f, b1 = back + 0.24f, f1 = nose - 0.34f;
            if (type == 1) { b0 = back - 0.42f; b1 = back + 0.1f; }
            else if (type == 2 || type == 4 || type == 7) { b1 = back + 0.16f; f1 = nose - 0.24f; }
            else if (type == 3) { b0 = back - 0.2f; b1 = back + 0.34f; f1 = nose - 0.42f; }
            else if (pick) { b0 = back; b1 = back + 0.05f; f1 = nose - 0.34f; }
            else if (van) { b0 = back + 0.02f; b1 = back + 0.05f; f0 = nose + 0.3f; f1 = nose - 0.22f; }
            else if (type == 8) { b0 = back; b1 = back + 0.16f; f1 = nose - 0.3f; }
            float wide = van ? 0.92f : 0.87f, slim = van ? 0.82f : 0.72f, round = type == 1 || type == 3 ? 0.16f : 0.1f;
            var cab = new Cabin(belt, wide, b0, f0, lid - 0.05f, slim, b1, f1);
            v.Stack(coat, true, new Tier(belt, wide, b0, f0, round), new Tier(lid - 0.05f, slim, b1, f1, round), new Tier(lid, slim - 0.08f, b1 + 0.09f, f1 - 0.09f, round * 0.8f));

            bool Hit(int side) => burnt || k.Broken == side;
            // 기둥을 남기고 창을 낸다
            v.Pane(cab, 0, 0.07f, 0.93f, 0.1f, 0.93f, Hit(0), type);
            if (!burnt && k.Broken != 0)
            {
                // 와이퍼와 비스듬히 비친 하늘
                v.Q(cab.On(0, 0.3f, 0.16f, 0.018f), cab.On(0, 0.42f, 0.16f, 0.018f), cab.On(0, 0.62f, 0.9f, 0.018f), cab.On(0, 0.5f, 0.9f, 0.018f), Vector3.forward, Veh.GlassLow * 1.9f, Veh.GlassHigh * 1.35f);
                v.Q(cab.On(0, 0.2f, 0.11f, 0.02f), cab.On(0, 0.22f, 0.08f, 0.02f), cab.On(0, 0.47f, 0.24f, 0.02f), cab.On(0, 0.46f, 0.27f, 0.02f), Vector3.forward, Veh.Dark * 0.5f);
                v.Q(cab.On(0, 0.55f, 0.11f, 0.02f), cab.On(0, 0.57f, 0.08f, 0.02f), cab.On(0, 0.82f, 0.24f, 0.02f), cab.On(0, 0.81f, 0.27f, 0.02f), Vector3.forward, Veh.Dark * 0.5f);
            }
            bool panel = van && dice.C(0.45f);   // 짐 싣는 승합차는 뒤 옆창이 없다
            if (!panel) v.Pane(cab, 1, 0.09f, 0.91f, van ? 0.35f : 0.14f, 0.9f, Hit(1), type + 1);
            int rows = k.CabLen > 2.5f ? 3 : pick ? 1 : 2;
            int ajar = !van && !burnt && dice.C(0.12f) ? dice.I(2) : -1;   // 열린 채 버려진 앞문
            for (int s = 2; s < 4; s++)
            {
                float x = s == 2 ? -1f : 1f, lo = van ? 0.3f : 0.12f;
                for (int n = 0; n < rows; n++)
                {
                    // 앞창은 기둥을 따라 비스듬하고, 뒤창은 뒤 기둥을 따라 눕는다
                    float u0 = Mathf.Lerp(0.07f, 0.94f, n / (float)rows) + 0.015f, u1 = Mathf.Lerp(0.07f, 0.94f, (n + 1) / (float)rows) - 0.015f;
                    if (panel && n < rows - 1) { v.Q(cab.On(s, u0, 0.3f, 0.008f), cab.On(s, u1, 0.3f, 0.008f), cab.On(s, u1, 0.86f, 0.008f), cab.On(s, u0, 0.86f, 0.008f), Vector3.right * x, trim * 0.95f, c * 0.95f, 0.06f); continue; }
                    v.Pane(cab, s, u0, u1, lo, 0.9f, Hit(s) && (n == rows - 1 || burnt), type + n);
                }
                // 문 이음매, 손잡이, 옆 띠, 거울
                float side = x * 0.957f;
                for (int n = 0; n <= rows; n++) { if (pick && n == 0 || van && n == 1) continue; v.Fx(side, 0.58f, Mathf.Lerp(back + 0.05f, nose + 0.05f, n / (float)rows), 0.58f, 0.022f, seam); }
                v.Fx(side, 0.3f, (back + nose) * 0.5f, 0.02f, k.CabLen * 0.96f, seam);
                for (int n = pick || van ? rows - 1 : 0; n < rows; n++) v.Fx(side * 1.006f, 0.74f, Mathf.Lerp(back, nose, (n + 0.16f) / rows) + 0.08f, 0.045f, 0.17f, metal);
                if (type == 2 || type == 8 || type == 4) v.Fx(side * 1.004f, 0.55f, 0f, 0.05f, 1.8f, type == 2 ? metal * 0.8f : Veh.Dark);
                if (ajar != s - 2)
                {
                    v.B(x * 0.99f, belt + 0.1f, nose - 0.12f, 0.17f, 0.12f, 0.08f, burnt ? Veh.Dark : trim, Surf.Metal, 0, x * -12f);
                    v.Fz(x * 0.99f, belt + 0.1f, nose - 0.165f, 0.13f, 0.085f, -1f, Veh.GlassHigh);
                }
                else
                {
                    // 열린 문: 문 자리는 어둡게 비고 문짝은 앞 경첩에서 조금 벌어져 있다
                    float door = k.CabLen / rows - 0.04f, turn = x * -21f, a = 21f * Mathf.Deg2Rad;
                    v.Fx(side * 1.003f, 0.6f, nose - door * 0.5f, 0.62f, door, Veh.Gloom, Veh.Gloom);
                    float mx = x * (0.95f + Mathf.Sin(a) * door * 0.5f), mz = nose - Mathf.Cos(a) * door * 0.5f;
                    v.B(mx, 0.62f, mz, 0.07f, 0.64f, door, c, Surf.Metal, 0, turn); v.B(mx, 0.62f, mz, 0.1f, 0.3f, door * 0.7f, Veh.Dark * 1.6f, Surf.Metal, 0, turn);
                }
            }

            // ── 앞뒤 얼굴 ──
            Face(v, k, c, trim, metal, h0 - edge * 0.7f, t1 - edge * 0.7f, pinch, ref dice);

            // ── 덮개 ──
            float mid = (nose + 2.1f) * 0.5f, hood = 2.05f - nose - 0.2f, hy = Deck(mid) + rise;
            if (!van)
            {
                if (k.HoodUp || burnt && dice.C(0.5f))
                {
                    // 열린 덮개와 드러난 엔진
                    v.B(0, hy - 0.02f, mid + 0.06f, 1.46f, 0.1f, hood - 0.08f, Veh.Dark * 0.55f, Surf.Metal, 0, 0, 0, 0f);
                    v.B(-0.05f, hy + 0.05f, mid, 0.56f, 0.12f, hood * 0.55f, new Color(0.33f, 0.32f, 0.31f)); v.B(-0.05f, hy + 0.12f, mid, 0.34f, 0.05f, hood * 0.5f, new Color(0.46f, 0.18f, 0.14f)); v.B(0.52f, hy + 0.06f, mid + 0.2f, 0.24f, 0.13f, 0.3f, new Color(0.16f, 0.17f, 0.2f)); v.C(-0.52f, hy + 0.05f, mid - 0.1f, 0.14f, 0.13f, 0.13f, new Color(0.5f, 0.5f, 0.48f));
                    v.B(0, hy + 0.4f, nose + 0.33f, 1.6f, 0.035f, hood, c, Surf.Metal, -52f); v.B(0, hy + 0.37f, nose + 0.35f, 1.3f, 0.02f, hood * 0.8f, c * 0.45f, Surf.Metal, -52f);
                    v.B(0.66f, hy + 0.3f, nose + 0.62f, 0.02f, 0.72f, 0.02f, metal, Surf.Metal, 14f);
                }
                else
                {
                    // 덮개 이음매와 공기 구멍
                    float ya = Deck(nose + 0.2f) + rise * 0.45f + 0.006f, yb = Deck(1.95f) + rise * 0.4f + 0.004f;
                    foreach (float x in s_Sides) v.Q(new Vector3(x * 0.7f, ya, nose + 0.2f), new Vector3(x * 0.72f, ya, nose + 0.2f), new Vector3(x * 0.66f, yb, 1.95f), new Vector3(x * 0.64f, yb, 1.95f), Vector3.up, seam);
                    v.Fy(0, ya + rise * 0.5f + 0.004f, nose + 0.2f, 0.9f, 0.035f, seam);
                    if (type == 3) foreach (float x in s_Sides) v.Fy(x * 0.3f, hy + 0.008f, mid, 0.16f, 0.4f, Veh.Dark);
                }
            }

            // ── 지붕과 차종마다의 것 ──
            float roofZ = (b1 + f1) * 0.5f, roofLen = f1 - b1;
            if (type == 4)
            {
                v.B(0, lid + 0.1f, roofZ, 0.66f, 0.17f, 0.24f, new Color(0.88f, 0.86f, 0.78f), Surf.Plaster); v.B(0, lid + 0.02f, roofZ, 0.76f, 0.04f, 0.3f, Veh.Dark);
                foreach (float x in s_Sides) for (int n = 0; n < 9; n++) v.Fx(x * 0.963f, n % 2 == 0 ? 0.5f : 0.42f, -0.8f + n * 0.2f, 0.08f, 0.2f, Veh.Dark);
            }
            else if (type == 7)
            {
                foreach (float x in s_Sides) v.Fx(x * 0.9575f, 0.58f, k.CabZ + 0.03f, 0.52f, k.CabLen - 0.1f, new Color(0.74f, 0.74f, 0.7f), new Color(0.8f, 0.8f, 0.76f), 0.05f);
                foreach (float x in s_Sides) { v.Fx(x * 0.961f, 0.58f, k.CabZ + 0.05f, 0.56f, 0.022f, seam); v.Fx(x * 0.965f, 0.74f, k.CabZ + 0.32f, 0.045f, 0.17f, metal); v.Dial(x * 0.966f, 0.58f, k.CabZ + 0.62f, 0.13f, new Color(0.72f, 0.58f, 0.24f), new Color(0.3f, 0.34f, 0.44f), 7); }
                v.B(0, lid + 0.03f, roofZ, 1.24f, 0.05f, 0.34f, Veh.Dark); v.B(0, lid + 0.09f, roofZ, 0.2f, 0.1f, 0.26f, Veh.Chrome);
                v.B(-0.35f, lid + 0.11f, roofZ, 0.48f, 0.13f, 0.27f, new Color(0.7f, 0.16f, 0.14f), Surf.Plaster, 0, 0, 0, 0f); v.B(0.35f, lid + 0.11f, roofZ, 0.48f, 0.13f, 0.27f, new Color(0.2f, 0.34f, 0.66f), Surf.Plaster, 0, 0, 0, 0f);
                v.B(0, 0.5f, 2.27f, 1.1f, 0.36f, 0.04f, Veh.Dark); // 앞을 받치는 들이받이
            }
            else if (pick) Bed(v, k, c, trim, back, ref dice);
            else if (k.Luggage) { Rack(v, lid, roofZ, roofLen, slim); Bags(v, lid + 0.07f, roofZ, ref dice); }
            else if (type == 8) { Rack(v, lid, roofZ, roofLen, slim); if (dice.C(0.35f)) Bags(v, lid + 0.07f, roofZ, ref dice); }
            else if (van)
            {
                for (int n = 0; n < 5; n++) v.B(0, lid + 0.008f, Mathf.Lerp(b1 + 0.3f, f1 - 0.3f, n / 4f), 1.3f, 0.02f, 0.05f, trim);
                foreach (float x in s_Sides) v.Fx(x * 0.958f, 0.8f, -0.4f, 0.12f, 3.1f, Color.Lerp(c, panel ? new Color(0.55f, 0.24f, 0.18f) : new Color(0.3f, 0.36f, 0.4f), 0.75f), null, 0.05f);
                v.Fx(0.964f, 0.72f, -0.95f, 0.03f, 1.5f, seam);   // 미닫이문 길
                if (dice.C(0.4f)) { Rack(v, lid, roofZ, roofLen, slim); v.B(0.25f, lid + 0.14f, roofZ, 0.06f, 0.06f, 2.4f, Veh.Chrome); v.B(0.55f, lid + 0.14f, roofZ, 0.06f, 0.06f, 2.4f, Veh.Chrome); for (int n = 0; n < 6; n++) v.B(0.4f, lid + 0.14f, roofZ - 1f + n * 0.4f, 0.3f, 0.035f, 0.035f, Veh.Chrome * 0.9f); }
            }
            else if (type < 4 && dice.C(0.3f)) v.Fy(0, lid + 0.006f, roofZ + 0.1f, 0.66f, 0.5f, Veh.GlassLow * 1.5f);   // 지붕창
            if (!burnt && !van && dice.C(0.5f)) v.Bar(new Vector3(0.7f, Deck(nose + 0.1f) + 0.02f, nose + 0.16f), new Vector3(0.74f, 1.5f, nose - 0.1f), 0.014f, Veh.Dark);

            // ── 바퀴 (하나쯤 빠져 있고, 하나쯤 바람이 빠져 있다) ──
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -0.95f : 0.95f, z = i % 2 == 0 ? 1.35f : -1.35f;
                if (i == k.Missing)
                {
                    v.Dial(x * 0.82f, 0.36f, z, 0.14f, new Color(0.35f, 0.24f, 0.17f), new Color(0.25f, 0.24f, 0.24f), 8);   // 드러난 굴대
                    if (k.Flat != i) { v.B(x * 0.62f, 0.13f, z, 0.3f, 0.26f, 0.2f, new Color(0.5f, 0.48f, 0.44f), Surf.Concrete); }   // 괴어 놓은 벽돌
                    continue;
                }
                v.Wheel(x, 0.33f, z, 0.335f, 0.24f, false, k.Flat == i, type == 2 || type == 1 ? Veh.Chrome * 0.9f : type == 5 ? c * 0.9f : Veh.Rim, 10, burnt && i != 1);
            }

            if (k.Snow) SnowOn(v, cab, lid, slim, b1, f1, van ? 0f : hy, mid, hood, k.HoodUp, pick || type == 4 || type == 7 || k.Luggage);
        }

        static readonly float[] s_Sides = { -1f, 1f };

        /// <summary>앞뒤 얼굴: 공기 구멍, 등, 범퍼, 번호판 자리.</summary>
        static void Face(Veh v, in CarLook k, Color c, Color trim, Color metal, float front, float rear, float pinch, ref Dice dice)
        {
            bool burnt = k.Type == 9, shiny = k.Type == 1 || k.Type == 2 || k.Type == 8;
            var bump = burnt ? new Color(0.2f, 0.16f, 0.14f) : shiny ? Veh.Chrome * 0.92f : Veh.Dark * 1.5f;
            float w = 0.94f - pinch;
            // 범퍼: 가운데 토막과 둥글게 물러난 양 끝
            for (int e = 0; e < 2; e++)
            {
                float d = e == 0 ? 1f : -1f;
                float sag = burnt && e == 0 || !burnt && dice.C(0.12f) ? dice.R(-7f, 7f) : 0f;   // 한쪽이 떨어져 늘어진 범퍼
                v.B(0, 0.4f, d * 2.19f, w * (v.Far ? 1.95f : 1.7f), 0.17f, 0.1f, bump, Surf.Metal, 0, 0, sag);
                if (!v.Far) v.B2(w - 0.02f, 0.4f, d * 2.12f, 0.26f, 0.165f, 0.1f, bump * 0.95f, Surf.Metal, 0, d * 38f);
                v.Fz(0, e == 0 ? 0.4f : 0.56f, d * (e == 0 ? 2.243f : 2.154f), 0.42f, 0.13f, d, e == 0 ? new Color(0.78f, 0.77f, 0.7f) : new Color(0.72f, 0.66f, 0.4f));
                v.Fz(0, e == 0 ? 0.4f : 0.56f, d * (e == 0 ? 2.246f : 2.157f), 0.3f, 0.05f, d, Veh.Dark);
            }
            float y = Mathf.Max(0.6f, front - 0.14f), yb = Mathf.Max(0.6f, rear - 0.13f);
            if (!burnt)
            {
                // 입: 차종마다 다른 살
                v.Fz(0, y - 0.01f, 2.156f, w * 1.05f, 0.17f, 1f, Veh.Dark * 0.5f);
                int bars = k.Type == 2 || k.Type == 4 ? 0 : 2;
                for (int n = 0; n < bars; n++) v.Fz(0, y - 0.055f + n * 0.085f, 2.16f, w * 1.02f, 0.022f, 1f, metal);
                if (bars == 0) for (int n = 0; n < 6; n++) v.Fz(w * (-0.45f + n * 0.18f), y - 0.01f, 2.16f, 0.022f, 0.16f, 1f, metal);
            }
            bool eyes = k.Type == 1 || k.Type == 2 || k.Type == 5;
            int lost = burnt ? 2 : dice.C(0.3f) ? dice.I(2) : -1;
            for (int e = 0; e < 2; e++)
            {
                float x = (e == 0 ? -1f : 1f) * (w - 0.13f);
                bool dead = lost == 2 || lost == e;
                Color lens = dead ? Veh.Gloom : Veh.Lamp, rim = dead ? Veh.Dark : metal;
                if (eyes) { v.Eye(x, y, 2.158f, 0.125f, 1f, rim, rim * 0.8f); v.Eye(x, y, 2.163f, 0.095f, 1f, lens, lens * 0.8f); }
                else { v.Fz(x, y, 2.157f, 0.26f, 0.16f, 1f, rim * 0.5f); v.Fz(x, y, 2.162f, 0.22f, 0.12f, 1f, lens * 0.82f, lens); }
                v.Fz(x, y - 0.14f, 2.158f, 0.16f, 0.05f, 1f, burnt ? Veh.Gloom : Veh.Amber);
                v.Fz(x, yb, -2.157f, k.Type == 6 ? 0.13f : 0.26f, k.Type == 6 ? 0.24f : 0.13f, -1f, burnt ? Veh.Gloom : Veh.Tail * 0.8f, burnt ? Veh.Gloom : Veh.Tail * 1.15f);
                if (!burnt) v.Fz(x * 0.72f, yb - 0.02f, -2.157f, 0.08f, 0.08f, -1f, Veh.Lamp * 0.85f);
            }
            v.Fz(0, yb + 0.05f, -2.156f, w * 1.15f, 0.018f, -1f, c * 0.32f);
            v.C(0.45f, 0.27f, -2.16f, 0.16f, 0.035f, 0.035f, Veh.Chrome * 0.6f, Surf.Metal, 90, 0, 6);
        }

        /// <summary>지붕 짐받이.</summary>
        static void Rack(Veh v, float lid, float z, float len, float slim)
        {
            foreach (float x in s_Sides) v.B(x * (slim - 0.08f), lid + 0.06f, z, 0.035f, 0.035f, len * 0.86f, Veh.Chrome * 0.8f);
            for (int n = 0; n < 3; n++) v.B(0, lid + 0.055f, z + (n - 1) * len * 0.36f, (slim - 0.08f) * 2f, 0.03f, 0.05f, Veh.Chrome * 0.75f);
        }

        /// <summary>지붕 짐: 피란 가던 차의 여행 가방과 이불 보따리.</summary>
        static void Bags(Veh v, float y, float z, ref Dice dice)
        {
            Color a = dice.P(s_BagCloth), b = dice.P(s_BagCloth), rope = new Color(0.6f, 0.52f, 0.36f);
            v.B(-0.22f, y + 0.12f, z - 0.2f, 0.72f, 0.23f, 0.5f, a, Surf.Plaster, 0, dice.R(-8f, 8f)); v.B(-0.22f, y + 0.125f, z - 0.2f, 0.06f, 0.245f, 0.52f, a * 0.6f, Surf.Plaster);
            if (dice.C(0.6f)) v.S(0.32f, y + 0.16f, z + 0.3f, 0.66f, 0.36f, 0.56f, b, Surf.Plaster, 0.08f, false, 5 + dice.I(20));
            else v.B(0.28f, y + 0.1f, z + 0.3f, 0.62f, 0.2f, 0.44f, b, Surf.Plaster, 0, dice.R(-16f, 16f));
            if (dice.C(0.5f)) v.C(-0.3f, y + 0.12f, z + 0.34f, 0.66f, 0.11f, 0.11f, dice.P(s_BagCloth) * 1.1f, Surf.Plaster, 0, 90, 8, null, true);
            v.B(0, y + 0.25f, z - 0.2f, 1.1f, 0.015f, 0.025f, rope, Surf.Plaster);
        }

        static readonly Color[] s_BagCloth = { new Color(0.45f, 0.25f, 0.18f), new Color(0.3f, 0.36f, 0.32f), new Color(0.56f, 0.47f, 0.32f), new Color(0.27f, 0.32f, 0.44f), new Color(0.5f, 0.42f, 0.44f), new Color(0.33f, 0.24f, 0.2f) };

        /// <summary>짐차의 짐칸: 턱, 골 진 바닥, 실린 것 네 가지.</summary>
        static void Bed(Veh v, in CarLook k, Color c, Color trim, float back, ref Dice dice)
        {
            float len = back + 2.1f, z = (back - 2.1f) * 0.5f;
            foreach (float x in s_Sides) { v.B(x * 0.87f, 1.04f, z, 0.1f, 0.25f, len, c); v.B(x * 0.87f, 1.175f, z, 0.14f, 0.03f, len + 0.02f, trim); }
            v.B(0, 1.04f, back - 0.04f, 1.7f, 0.25f, 0.07f, c * 0.95f);
            bool down = dice.C(0.25f);   // 뒤 문짝이 내려와 있다
            if (down) v.B(0, 0.93f, -2.2f, 1.64f, 0.05f, 0.26f, trim); else { v.B(0, 1.04f, -2.1f, 1.7f, 0.25f, 0.07f, trim); v.Fz(0, 1.1f, -2.14f, 0.24f, 0.05f, -1f, Veh.Dark); }
            v.Fy(0, 0.965f, z, 1.64f, len - 0.06f, Veh.Dark * 1.5f, 0.3f);
            for (int n = 0; n < 5; n++) v.B(-0.6f + n * 0.3f, 0.97f, z, 0.06f, 0.02f, len - 0.08f, Veh.Dark * 2.1f);
            if (!k.Loaded) return;
            Color wood = new Color(0.55f, 0.42f, 0.28f);
            switch (dice.I(4))
            {
                case 0:
                    v.B(-0.35f, 1.19f, -1.5f, 0.7f, 0.44f, 0.6f, wood, Surf.Wood, 0, k.LoadTurn); v.B(-0.35f, 1.19f, -1.5f, 0.73f, 0.07f, 0.63f, wood * 0.75f, Surf.Wood, 0, k.LoadTurn);
                    v.C(0.42f, 1.27f, -1.1f, 0.6f, 0.24f, 0.24f, new Color(0.3f, 0.42f, 0.44f)); v.C(0.42f, 1.27f, -1.1f, 0.05f, 0.255f, 0.255f, new Color(0.24f, 0.34f, 0.36f));
                    break;
                case 1:   // 장작
                    for (int n = 0; n < 9; n++) { int row = n < 5 ? 0 : 1; v.C(row == 0 ? -0.56f + n * 0.28f : -0.42f + (n - 5) * 0.28f, 1.09f + row * 0.22f, -1.15f + n % 3 * 0.06f, 1.5f, 0.125f, 0.115f, new Color(0.42f, 0.32f, 0.23f), Surf.Bark, 90, 0, 6, new Color(0.68f, 0.54f, 0.36f), true); }
                    break;
                case 2:   // 덮개를 씌운 짐
                    v.S(0, 1.06f, -1.15f, 1.6f, 0.74f, 1.65f, new Color(0.34f, 0.4f, 0.34f), Surf.Plaster, 0.1f, false, 7 + dice.I(30));
                    foreach (float s in s_Sides) v.B(0, 1.43f, -1.15f + s * 0.3f, 0.9f, 0.02f, 0.03f, new Color(0.66f, 0.58f, 0.4f), Surf.Plaster);
                    break;
                default:   // 포대와 헌 바퀴
                    for (int n = 0; n < 5; n++) v.S(-0.38f + n % 2 * 0.06f, 1.06f + n / 3 * 0.16f, -1.7f + n % 3 * 0.42f, 0.78f, 0.24f, 0.44f, new Color(0.62f, 0.55f, 0.42f) * (0.9f + n % 3 * 0.06f), Surf.Plaster, 0.06f, false, n + 2);
                    for (int n = 0; n < 2; n++) { v.C(0.45f, 1.07f + n * 0.21f, -1.25f - n * 0.05f, 0.2f, 0.31f, 0.31f, Rubber * 1.4f, Surf.Metal, 0, 0, 10, Rubber * 1.2f); v.C(0.45f, 1.09f + n * 0.21f, -1.25f - n * 0.05f, 0.18f, 0.17f, 0.17f, Veh.Gloom, Surf.Metal, 0, 0, 8); }
                    break;
            }
        }

        /// <summary>눈 덮인 지도의 차: 지붕과 덮개에 도톰하게 쌓인 눈. 창 아래와 바퀴 앞에도 조금 몰려 있다.</summary>
        static void SnowOn(Veh v, in Cabin cab, float lid, float slim, float b1, float f1, float hy, float mid, float hood, bool open, bool busy)
        {
            var snow = new Coat(s_Snow, 0f, 1, 0.3f, 0f);
            if (!busy) v.Stack(snow, true, new Tier(lid - 0.03f, slim - 0.01f, b1 + 0.02f, f1 - 0.03f, 0.16f), new Tier(lid + 0.06f, slim - 0.05f, b1 + 0.07f, f1 - 0.1f, 0.18f), new Tier(lid + 0.1f, slim - 0.2f, b1 + 0.24f, f1 - 0.26f, 0.2f));
            if (hy > 0f && !open) v.Stack(snow, true, new Tier(hy - 0.05f, 0.74f, mid - hood * 0.46f, mid + hood * 0.42f, 0.2f), new Tier(hy + 0.035f, 0.64f, mid - hood * 0.42f, mid + hood * 0.3f, 0.22f), new Tier(hy + 0.055f, 0.45f, mid - hood * 0.34f, mid + hood * 0.15f, 0.2f));
            // 창 아래 턱에 쌓인 눈
            v.Q(cab.On(0, 0.04f, 0.02f, 0.06f), cab.On(0, 0.96f, 0.02f, 0.06f), cab.On(0, 0.8f, 0.3f, 0.02f), cab.On(0, 0.1f, 0.42f, 0.02f), Vector3.forward, s_Snow * 0.94f, s_Snow, 0.3f);
        }
    }
}
