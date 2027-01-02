using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 넓은 공공 건물의 전시품과, 가구 위에 얹는 잔손질. 충돌체는 예전 물건의 것을 그대로 쓰므로 모양은 그 둘레를 벗어나지 않고,
    /// 막는 자리에는 늘 무언가 보이게 한다 (빈 진열장에도 금 간 유리와 뒤판이 남아 있다). 겉면은 한 가지라 그리기가 한 번이다.
    /// </summary>
    public sealed partial class HallForms
    {
        static readonly Tint Bone = new Tint(0.78f, 0.74f, 0.63f), Stone = new Tint(0.6f, 0.6f, 0.56f), Dark = new Tint(0.13f, 0.13f, 0.14f), Brass = new Tint(0.66f, 0.51f, 0.26f), Steel = new Tint(0.5f, 0.54f, 0.56f),
            Oak = new Tint(0.4f, 0.28f, 0.19f), Cloth = new Tint(0.7f, 0.68f, 0.61f), Skin = new Tint(0.86f, 0.76f, 0.69f), Sheen = new Tint(0.72f, 0.79f, 0.79f), Paper = new Tint(0.8f, 0.77f, 0.68f);
        static readonly Tint[] s_Glaze = { new Tint(0.34f, 0.5f, 0.55f), new Tint(0.62f, 0.34f, 0.24f), new Tint(0.72f, 0.7f, 0.62f), new Tint(0.42f, 0.5f, 0.34f), new Tint(0.3f, 0.3f, 0.42f) },
            s_Dyes = { new Tint(0.5f, 0.22f, 0.22f), new Tint(0.24f, 0.36f, 0.48f), new Tint(0.6f, 0.48f, 0.24f), new Tint(0.3f, 0.42f, 0.32f), new Tint(0.44f, 0.34f, 0.46f), new Tint(0.66f, 0.62f, 0.54f) };

        /// <summary>전시품의 가짓수: 받침대, 키 큰 진열장, 낮은 진열대, 옷 입은 인형.</summary>
        public const int Plinths = 10, Cases = 9, Tables = 8, Figures = 8;

        readonly IFurniturePen m_Pen;
        readonly Stuff m_Stuff;
        public HallForms(IFurniturePen pen, Stuff stuff = Stuff.Plaster) { m_Pen = pen; m_Stuff = stuff; }

        void B(float x, float y, float z, float w, float h, float d, Tint c, float rx = 0f, float ry = 0f, float rz = 0f) => m_Pen.Box(x, y, z, w, h, d, c, m_Stuff, rx, ry, rz, 0.35f);
        void C(float x, float y, float z, float h, float r0, float r1, Tint c, int sides = 12, float rx = 0f, float ry = 0f, float rz = 0f) => m_Pen.Cyl(x, y, z, h, r0, r1, sides, c, m_Stuff, rx, ry, rz, null, true);
        void S(float x, float y, float z, float w, float h, float d, Tint c) => m_Pen.Ball(x, y, z, w, h, d, c, m_Stuff);

        /// <summary>전시품으로 바꿀 수 있는 물건이면 가짓수, 아니면 0.</summary>
        public static int Kinds(PlanProp k) => k == PlanProp.Statue ? Plinths : k == PlanProp.Capsule ? Cases : k == PlanProp.Aquarium ? Tables : k == PlanProp.Mannequin ? Figures : 0;

        /// <summary>몇째 물건에 어느 모습을 줄지. 건물마다 시작이 달라 같은 전시품이 겹쳐 보이지 않는다.</summary>
        public static int Pick(PlanProp k, HallTheme t, int turn) => Kinds(k) == 0 ? 0 : (turn * (k == PlanProp.Mannequin || k == PlanProp.Statue ? 3 : 1) + (int)t * 2) % Kinds(k);

        public bool Exhibit(PlanProp kind, int v)
        {
            switch (kind)
            {
                case PlanProp.Statue: Plinth(v); return true;
                case PlanProp.Capsule: Case(v); return true;
                case PlanProp.Aquarium: Table(v); return true;
                case PlanProp.Mannequin: Figure(v); return true;
                default: return false;
            }
        }

        // ── 부품 ──

        void Urn(float x, float y, float z, float s, Tint c)
        {
            C(x, y + 0.06f * s, z, 0.12f * s, 0.13f * s, 0.11f * s, c * 0.8f, 10);
            C(x, y + 0.27f * s, z, 0.3f * s, 0.12f * s, 0.27f * s, c, 10);
            C(x, y + 0.45f * s, z, 0.06f * s, 0.275f * s, 0.27f * s, Tint.Mix(c, Paper, 0.6f), 10);
            C(x, y + 0.58f * s, z, 0.2f * s, 0.26f * s, 0.1f * s, c, 10);
            C(x, y + 0.72f * s, z, 0.1f * s, 0.09f * s, 0.14f * s, c * 1.1f, 10);
        }

        /// <summary>톱니 달린 바퀴. 앞(-z)을 본다.</summary>
        void Gear(float x, float y, float z, float r, float thick, Tint c)
        {
            C(x, y, z, thick, r * 0.84f, r * 0.84f, c, 16, 90f);
            for (int i = 0; i < 8; i++) { float a = i * 45f, q = a * (float)Math.PI / 180f; B(x + (float)Math.Cos(q) * r * 0.88f, y + (float)Math.Sin(q) * r * 0.88f, z, r * 0.24f, r * 0.24f, thick, c * 0.88f, 0f, 0f, a); }
            C(x, y, z - thick * 0.3f, thick, r * 0.24f, r * 0.24f, c * 0.55f, 10, 90f);
        }

        /// <summary>뒤로 늘어지는 뼈대 짐승: 등뼈, 갈비, 머리, 꼬리. 길이는 2 × half.</summary>
        void Bones(float y, float half, float s)
        {
            for (int i = 0; i < 9; i++)
            {
                float k = i / 8f, x = -half * 0.72f + half * 1.5f * k, h = y + (float)Math.Sin(k * 3.1f) * 0.16f * s;
                S(x, h, 0, 0.13f * s, 0.12f * s, 0.12f * s, Bone);
                if (i < 2 || i > 6) continue;
                float w = 0.2f * s * (1f - Math.Abs(i - 4) * 0.12f);
                for (int q = -1; q < 2; q += 2) { B(x, h - 0.1f * s, q * w * 0.8f, 0.035f * s, 0.24f * s, 0.035f * s, Bone * 0.94f, q * -38f); B(x, h - 0.28f * s, q * w, 0.035f * s, 0.2f * s, 0.035f * s, Bone * 0.9f, q * 24f); }
            }
            S(-half * 0.82f, y + 0.12f * s, 0, 0.36f * s, 0.24f * s, 0.24f * s, Bone); B(-half * 0.9f, y - 0.02f * s, 0, 0.24f * s, 0.05f * s, 0.16f * s, Bone * 0.9f, 0f, 0f, -14f);
            for (int q = -1; q < 2; q += 2) S(-half * 0.86f, y + 0.15f * s, q * 0.11f * s, 0.07f * s, 0.08f * s, 0.05f * s, Dark);
            foreach (float x in new[] { -half * 0.34f, half * 0.34f }) for (int q = -1; q < 2; q += 2) { B(x, y - 0.26f * s, q * 0.17f * s, 0.06f * s, 0.34f * s, 0.06f * s, Bone * 0.95f, 0f, 0f, 14f); B(x - 0.02f * s, y - 0.52f * s, q * 0.17f * s, 0.05f * s, 0.26f * s, 0.05f * s, Bone * 0.9f, 0f, 0f, -10f); }
        }

        /// <summary>목제 인형: 발이 y, 키 h. 얼굴은 -z 를 본다.</summary>
        void Doll(float x, float y, float z, float h, Tint dress, Tint hair, bool head = true)
        {
            for (int q = -1; q < 2; q += 2) C(x + q * 0.055f * h, y + 0.13f * h, z, 0.26f * h, 0.03f * h, 0.035f * h, Skin, 8);
            C(x, y + 0.4f * h, z, 0.34f * h, 0.19f * h, 0.1f * h, dress, 12); C(x, y + 0.63f * h, z, 0.18f * h, 0.085f * h, 0.11f * h, dress * 1.12f, 10);
            for (int q = -1; q < 2; q += 2) C(x + q * 0.145f * h, y + 0.58f * h, z, 0.28f * h, 0.024f * h, 0.035f * h, dress * 0.9f, 8, 0f, 0f, q * 14f);
            C(x, y + 0.73f * h, z, 0.05f * h, 0.035f * h, 0.035f * h, Skin, 8);
            if (!head) return;
            S(x, y + 0.86f * h, z, 0.21f * h, 0.24f * h, 0.2f * h, Skin); S(x, y + 0.885f * h, z + 0.025f * h, 0.24f * h, 0.23f * h, 0.21f * h, hair);
            for (int q = -1; q < 2; q += 2) B(x + q * 0.045f * h, y + 0.85f * h, z - 0.097f * h, 0.028f * h, 0.04f * h, 0.014f * h, Dark);
        }

        /// <summary>먼지막이 천을 씌운 무언가: 아래로 갈수록 퍼지고 주름이 진다.</summary>
        void Sheeted(float y, float w, float h, float d, Tint c)
        {
            B(0, y + h * 0.5f, 0, w * 0.86f, h, d * 0.86f, c); B(0, y + h * 0.3f, 0, w, h * 0.6f, d * 0.94f, c * 0.93f); B(0.04f, y + h * 0.16f, 0, w * 1.06f, h * 0.32f, d, c * 0.87f);
            for (int k = -2; k < 3; k++) B(k * w * 0.2f, y + h * 0.36f, -d * 0.48f, w * 0.05f, h * 0.7f, 0.04f, c * 1.06f, -3f, 0f, k * 3f);
            B(0, y + h * 0.62f, 0, w * 0.92f, 0.04f, d * 0.93f, Oak * 1.3f);
        }

        /// <summary>이름판: 비스듬한 놋쇠판에 글줄 둘.</summary>
        void Plate(float x, float y, float z, float w)
        {
            B(x, y, z, w, 0.16f, 0.03f, Brass, 24f); B(x, y + 0.025f, z - 0.022f, w * 0.7f, 0.018f, 0.012f, Dark, 24f); B(x, y - 0.02f, z - 0.004f, w * 0.5f, 0.014f, 0.03f, Dark, 24f);
        }

        /// <summary>유리 상자의 틀과 비치는 빛줄기. broken 이면 깨진 조각이 틀에 남아 있다.</summary>
        void Glass(float y0, float y1, float w, float d, Tint frame, bool broken)
        {
            float h = y1 - y0, m = (y0 + y1) * 0.5f;
            for (int k = 0; k < 4; k++) B(k % 2 == 0 ? -w * 0.5f : w * 0.5f, m, k < 2 ? -d * 0.5f : d * 0.5f, 0.045f, h, 0.045f, frame);
            for (int q = -1; q < 2; q += 2)
            {
                B(0, y0 + 0.02f, q * d * 0.5f, w, 0.04f, 0.04f, frame); B(0, y1 - 0.02f, q * d * 0.5f, w, 0.04f, 0.04f, frame); B(q * w * 0.5f, y0 + 0.02f, 0, 0.04f, 0.04f, d, frame); B(q * w * 0.5f, y1 - 0.02f, 0, 0.04f, 0.04f, d, frame);
                if (!broken) { B(q * w * 0.24f, m + h * 0.08f, -d * 0.5f, 0.018f, h * 0.62f, 0.006f, Sheen, 0f, 0f, -18f); B(q * w * 0.5f, m, q * d * 0.16f, 0.006f, h * 0.55f, 0.018f, Sheen * 0.95f, 18f); continue; }
                for (int k = 0; k < 4; k++) B(q * w * (0.16f + 0.08f * k), y0 + 0.05f + 0.035f * (4 - k) * h, -d * 0.5f, 0.1f, 0.12f * h * (4 - k) * 0.5f, 0.008f, Sheen * (0.82f + k * 0.05f), 0f, 0f, q * (20f - k * 11f));
                B(q * w * 0.34f, y1 - 0.13f * h, -d * 0.5f, 0.2f * w, 0.2f * h, 0.008f, Sheen * 0.9f, 0f, 0f, q * 31f);
            }
        }

        /// <summary>떨어진 유리 조각 (판 위에 납작하게).</summary>
        void Shards(float y, float w, float d, int n) { for (int k = 0; k < n; k++) B(w * (k * 7 % 11 / 11f - 0.45f), y, d * (k * 5 % 7 / 7f - 0.43f), 0.09f + k % 3 * 0.03f, 0.008f, 0.06f, Sheen * (0.85f + k % 3 * 0.08f), 0f, k * 47f); }

        void Shell(float x, float y, float z, float r, Tint c)
        {
            // 안으로 말린 소라 껍데기
            for (int k = 0; k < 11; k++) { double a = k * 0.62; float q = r * (1f - k * 0.075f), s = r * (0.46f - k * 0.033f); S(x + (float)Math.Cos(a) * q * 0.7f, y + (float)Math.Sin(a) * q * 0.7f, z, s, s, s * 0.9f, c * (k % 2 == 0 ? 1f : 0.82f)); }
        }

        void Crystal(float x, float y, float z, float s, Tint c)
        {
            B(x, y + 0.05f * s, z, 0.62f * s, 0.1f * s, 0.5f * s, Stone * 0.6f, 0f, 20f);
            for (int k = 0; k < 5; k++) C(x + (k - 2) * 0.1f * s, y + (0.26f + k * 3 % 5 * 0.05f) * s, z + (k % 2 - 0.5f) * 0.14f * s, (0.4f + k * 3 % 5 * 0.1f) * s, 0.08f * s, 0.015f * s, c * (0.85f + k * 0.07f), 6, (k % 3 - 1) * 12f, 0f, (2 - k) * 13f);
        }

        /// <summary>양쪽에서 보이는 그림 한 점. 그림은 네 가지.</summary>
        void Picture(float y, float w, float h, int v, float lean)
        {
            B(0, y, 0, w, h, 0.09f, v % 2 == 0 ? Brass * 0.9f : Oak, 0f, 0f, lean);
            var sky = new[] { new Tint(0.56f, 0.62f, 0.62f), new Tint(0.34f, 0.38f, 0.46f), new Tint(0.72f, 0.6f, 0.44f), new Tint(0.46f, 0.3f, 0.28f) }[v % 4];
            float cw = w - 0.16f, ch = h - 0.16f;
            for (int q = -1; q < 2; q += 2)
            {
                float z = q * 0.05f;
                B(0, y, z, cw, ch, 0.01f, sky, 0f, 0f, lean);
                if (v % 4 == 3) { S(0, y + ch * 0.12f, z, cw * 0.3f, ch * 0.4f, 0.03f, Skin); B(0, y - ch * 0.3f, z * 1.1f, cw * 0.5f, ch * 0.34f, 0.012f, s_Dyes[1], 0f, 0f, lean); continue; }
                B(0, y - ch * 0.33f, z * 1.08f, cw, ch * 0.34f, 0.01f, s_Dyes[3], 0f, 0f, lean); B(-cw * 0.2f, y - ch * 0.1f, z * 1.12f, cw * 0.3f, ch * 0.22f, 0.01f, s_Dyes[3] * 0.75f, 0f, 0f, lean + 45f);
                S(cw * 0.26f, y + ch * 0.22f, z, ch * 0.18f, ch * 0.18f, 0.03f, new Tint(0.84f, 0.74f, 0.5f));
            }
        }

        // ── 받침대 위의 전시품: 밑단 2 × 2 × 0.4, 몸통 1.2 × 1.2 (1.2m 까지), 그 위 0.8 × 0.6 (2m 까지) 가 막힌 자리다 ──

        void Plinth(int v)
        {
            var c = v % 3 == 0 ? Stone : v % 3 == 1 ? new Tint(0.44f, 0.4f, 0.37f) : new Tint(0.68f, 0.64f, 0.56f);
            if (v % 4 == 1) { C(0, 0.1f, 0, 0.2f, 1.12f, 1.12f, c * 0.8f, 8, 0f, 22.5f); C(0, 0.3f, 0, 0.2f, 1f, 1f, c * 0.9f, 8, 0f, 22.5f); }
            else { B(0, 0.12f, 0, 2f, 0.24f, 2f, c * 0.78f); B(0, 0.32f, 0, 1.84f, 0.16f, 1.84f, c * 0.92f); }
            float top = 1.2f;
            bool low = v == 0 || v == 5;
            if (v % 2 == 0) { B(0, 0.78f, 0, 1.14f, 0.76f, 1.14f, c); B(0, 1.17f, 0, 1.24f, 0.07f, 1.24f, c * 1.12f); }
            else { C(0, 0.78f, 0, 0.76f, 0.7f, 0.62f, c, 8, 0f, 22.5f); C(0, 1.17f, 0, 0.07f, 0.72f, 0.72f, c * 1.12f, 8, 0f, 22.5f); }
            Plate(0, 0.86f, v % 2 == 0 ? -0.6f : -0.64f, 0.5f);
            switch (v)
            {
                case 0: C(0, top + 0.16f, 0, 0.32f, 0.05f, 0.05f, Dark, 6); Bones(top + 0.72f, 0.95f, 1.15f); break;
                case 1: Urn(0, top, 0, 1.5f, s_Glaze[0]); break;
                case 2:
                    // 갑옷: 다리, 가슴판, 어깨, 투구, 방패
                    for (int q = -1; q < 2; q += 2) { C(q * 0.13f, top + 0.24f, 0, 0.48f, 0.09f, 0.11f, Steel, 8); S(q * 0.34f, top + 0.92f, 0, 0.27f, 0.2f, 0.28f, Steel * 1.1f); C(q * 0.36f, top + 0.68f, 0, 0.42f, 0.06f, 0.08f, Steel * 0.9f, 8); }
                    C(0, top + 0.56f, 0, 0.2f, 0.27f, 0.2f, s_Dyes[0], 10); C(0, top + 0.8f, 0, 0.38f, 0.2f, 0.29f, Steel * 1.05f, 10); C(0, top + 1.16f, 0, 0.26f, 0.15f, 0.14f, Steel, 10); S(0, top + 1.3f, 0, 0.29f, 0.2f, 0.29f, Steel * 1.1f);
                    B(0, top + 1.17f, -0.15f, 0.2f, 0.035f, 0.02f, Dark); B(0, top + 1.46f, 0.03f, 0.05f, 0.2f, 0.3f, s_Dyes[0]); C(-0.3f, top + 0.5f, -0.28f, 0.05f, 0.28f, 0.28f, s_Dyes[2], 12, 90f); C(-0.3f, top + 0.5f, -0.31f, 0.04f, 0.09f, 0.09f, Steel, 8, 90f);
                    break;
                case 3: B(0, top + 0.1f, 0, 0.8f, 0.2f, 0.5f, Oak); Gear(0, top + 0.72f, 0.06f, 0.58f, 0.14f, Brass); Gear(0.42f, top + 0.36f, -0.12f, 0.27f, 0.12f, Steel); Gear(-0.36f, top + 1.08f, -0.12f, 0.24f, 0.12f, Steel * 0.8f); break;
                case 4: Glass(top, 2.5f, 1.04f, 1.04f, Oak, false); Doll(0, top, 0.02f, 1.1f, s_Dyes[0], s_Dyes[2]); B(0, 2.53f, 0, 1.16f, 0.08f, 1.16f, Oak * 1.1f); break;
                case 5: Glass(top, 2.1f, 1.04f, 1.04f, Dark * 2f, true); B(0, top + 0.42f, 0.27f, 0.84f, 0.84f, 0.05f, s_Dyes[0] * 0.7f); B(0, top + 0.1f, 0.02f, 0.5f, 0.2f, 0.36f, s_Dyes[0]); Shards(top + 0.012f, 0.9f, 0.9f, 7); Shards(0.41f, 1.8f, 1.8f, 9); break;
                case 6: Sheeted(top, 0.96f, 1.1f, 0.84f, Cloth); S(0, top + 1.1f, 0, 0.5f, 0.34f, 0.44f, Cloth); break;
                case 7: Urn(-0.16f, top, 0, 1.2f, s_Glaze[1]); C(0.3f, top + 0.17f, -0.12f, 0.34f, 0.17f, 0.2f, s_Glaze[1] * 0.85f, 9, 0f, 0f, 78f); B(0.22f, top + 0.05f, 0.3f, 0.2f, 0.05f, 0.16f, s_Glaze[1], 0f, 30f, 18f); Shards(0.41f, 1.7f, 1.7f, 5); break;
                case 8:
                    // 별과 땅을 본뜬 둥근 모형
                    C(0, top + 0.07f, 0, 0.14f, 0.34f, 0.24f, Brass, 12); C(0, top + 0.26f, 0, 0.26f, 0.05f, 0.05f, Brass * 0.8f, 8); S(0, top + 0.76f, 0, 0.84f, 0.84f, 0.84f, s_Glaze[0]); S(0.14f, top + 0.86f, -0.12f, 0.64f, 0.44f, 0.64f, s_Glaze[3]);
                    for (int k = 0; k < 12; k++) { double a = k * Math.PI / 6.0; B((float)Math.Cos(a) * 0.52f, top + 0.76f + (float)Math.Sin(a) * 0.52f, 0, 0.05f, 0.29f, 0.07f, Brass, 0f, 0f, k * 30f); }
                    break;
                default:
                    // 쓰러져 두 동강 난 옛 석상: 다리와 옷자락만 서 있고 머리는 밑단에 구른다
                    C(0, top + 0.3f, 0, 0.6f, 0.34f, 0.27f, Stone * 1.1f, 10); C(0.05f, top + 0.68f, 0, 0.22f, 0.26f, 0.2f, Stone * 1.18f, 7, 0f, 0f, 16f); C(0.5f, 0.56f, -0.72f, 0.5f, 0.16f, 0.13f, Stone * 1.1f, 9, 0f, 24f, 90f);
                    S(-0.66f, 0.55f, -0.66f, 0.32f, 0.34f, 0.31f, Stone * 1.16f); for (int k = 0; k < 5; k++) B(-0.3f + k * 0.17f, 0.43f, -0.74f + k % 2 * 0.1f, 0.1f, 0.07f, 0.09f, Stone, 0f, k * 33f, 10f);
                    break;
            }
            if (v % 3 == 2) return;
            // 줄 친 울타리: 밑단의 네 귀퉁이에 세운다
            const float e = 0.86f;
            var rope = s_Dyes[v % 2 == 0 ? 0 : 1];
            for (int k = 0; k < 4; k++) { float x = k % 2 == 0 ? -e : e, z = k < 2 ? -e : e; if (v % 4 == 1) { x *= 0.78f; z *= 0.78f; } C(x, 0.72f, z, 0.64f, 0.025f, 0.025f, Brass, 6); S(x, 1.05f, z, 0.07f, 0.07f, 0.07f, Brass * 1.1f); }
            float q0 = v % 4 == 1 ? e * 0.78f : e;
            for (int q = -1; q < 2; q += 2)
            {
                // 한 가닥은 풀려 늘어졌다
                if (!(low && q < 0)) { B(-q0 * 0.5f, 0.92f, q * q0, q0 * 1.03f, 0.03f, 0.03f, rope, 0f, 0f, -11f); B(q0 * 0.5f, 0.92f, q * q0, q0 * 1.03f, 0.03f, 0.03f, rope, 0f, 0f, 11f); }
                else B(-q0, 0.7f, -q0, 0.035f, 0.56f, 0.035f, rope, 6f);
                B(q * q0, 0.92f, -q0 * 0.5f, 0.03f, 0.03f, q0 * 1.03f, rope, 11f); B(q * q0, 0.92f, q0 * 0.5f, 0.03f, 0.03f, q0 * 1.03f, rope, -11f);
            }
        }

        // ── 키 큰 진열장: 1.3 × 1.2, 높이 2.3. 유리 안쪽은 1 × 0.9 ──

        void Case(int v)
        {
            var frame = v % 3 == 0 ? Oak : v % 3 == 1 ? new Tint(0.27f, 0.3f, 0.3f) : Brass * 0.72f;
            bool broken = v == 3 || v == 7;
            B(0, 0.2f, 0, 1.28f, 0.4f, 1.18f, frame); B(0, 0.43f, 0, 1.12f, 0.06f, 1.02f, frame * 1.25f); Plate(0, 0.27f, -0.6f, 0.46f);
            if (v % 2 == 0) { B(0, 2.1f, 0, 1.28f, 0.2f, 1.18f, frame); B(0, 2.25f, 0, 1.1f, 0.1f, 1f, frame * 0.85f); } else { B(0, 2.08f, 0, 1.28f, 0.14f, 1.18f, frame); C(0, 2.22f, 0, 0.14f, 0.5f, 0.34f, frame * 1.15f, 8, 0f, 22.5f); }
            Glass(0.46f, 2f, 1f, 0.9f, frame * 1.15f, broken);
            const float y = 0.47f;
            switch (v)
            {
                case 0: B(0, 1.22f, 0.3f, 0.92f, 1.46f, 0.04f, s_Dyes[3] * 0.8f); Crystal(-0.1f, y, 0, 1.5f, new Tint(0.55f, 0.44f, 0.66f)); Crystal(0.28f, y, -0.24f, 0.7f, new Tint(0.66f, 0.6f, 0.4f)); break;
                case 1:
                    // 나뭇가지에 앉은 새 셋
                    C(0, 1f, 0.1f, 1.06f, 0.07f, 0.04f, Oak, 7, 0f, 0f, 6f); B(0.16f, 1.36f, 0.06f, 0.6f, 0.05f, 0.05f, Oak, 0f, 20f, 16f); B(-0.2f, 1.02f, 0.02f, 0.5f, 0.05f, 0.05f, Oak, 0f, -12f, -14f); B(0, y + 0.03f, 0, 0.9f, 0.06f, 0.8f, s_Dyes[3]);
                    for (int k = 0; k < 3; k++) { float x = k == 0 ? 0.3f : k == 1 ? -0.32f : -0.02f, h = k == 0 ? 1.57f : k == 1 ? 1.22f : 1.62f; var c = s_Dyes[k]; S(x, h, 0, 0.2f, 0.24f, 0.28f, c); S(x, h + 0.16f, -0.08f, 0.14f, 0.14f, 0.14f, c * 1.15f); B(x, h + 0.15f, -0.18f, 0.03f, 0.03f, 0.08f, Brass); B(x, h - 0.06f, 0.18f, 0.08f, 0.03f, 0.2f, c * 0.8f, 30f); }
                    break;
                case 2: Doll(0, y, 0, 1.36f, s_Dyes[1], s_Dyes[2]); C(0, y + 1.34f, 0.02f, 0.05f, 0.24f, 0.24f, s_Dyes[1] * 0.8f, 12); break;
                case 3: B(0, 1.22f, 0.32f, 0.94f, 1.48f, 0.05f, s_Dyes[4] * 0.7f); C(-0.1f, y + 0.13f, 0.08f, 0.26f, 0.2f, 0.16f, Paper, 10); Shards(y + 0.01f, 0.84f, 0.74f, 8); B(0.16f, 1f, 0.27f, 0.5f, 0.9f, 0.02f, s_Dyes[4] * 1.1f, 0f, 0f, 21f); break;
                case 4: foreach (float h in new[] { 0.98f, 1.5f }) B(0, h, 0, 0.94f, 0.03f, 0.8f, frame * 1.3f); for (int k = 0; k < 6; k++) Urn(k % 2 == 0 ? -0.23f : 0.23f, k < 2 ? y : k < 4 ? 1f : 1.52f, 0, k % 3 == 1 ? 0.5f : 0.58f, s_Glaze[k * 2 % 5]); break;
                case 5: B(0, 1.22f, 0.12f, 0.8f, 1.5f, 0.14f, Stone * 0.75f, 0f, 0f, 0f); Shell(0, 1.34f, -0.05f, 0.34f, Bone); Shell(0.1f, 0.74f, -0.04f, 0.16f, Bone * 0.85f); break;
                case 6:
                    // 벽시계 여섯
                    B(0, 1.22f, 0, 0.9f, 1.48f, 0.1f, Oak * 1.3f);
                    for (int k = 0; k < 6; k++) for (int q = -1; q < 2; q += 2) { float x = k % 2 == 0 ? -0.22f : 0.22f, h = 0.74f + k / 2 * 0.48f; C(x, h, q * 0.07f, 0.06f, 0.17f, 0.17f, s_Glaze[k % 5], 12, 90f); C(x, h, q * 0.1f, 0.02f, 0.13f, 0.13f, Paper, 12, 90f); B(x + 0.03f, h + 0.02f, q * 0.115f, 0.09f, 0.016f, 0.012f, Dark, 0f, 0f, k * 50f); B(x, h + 0.03f, q * 0.115f, 0.014f, 0.1f, 0.012f, Dark, 0f, 0f, k * 31f); }
                    break;
                case 7: Doll(0.06f, y, 0.1f, 1.2f, s_Dyes[5], s_Dyes[0], false); S(-0.26f, y + 0.13f, -0.16f, 0.25f, 0.27f, 0.25f, Skin); Shards(y + 0.01f, 0.84f, 0.74f, 6); break;
                default: Sheeted(y, 0.8f, 1.4f, 0.72f, Cloth * 0.9f); break;
            }
        }

        // ── 낮은 진열대: 1.6 × 0.55, 높이 1.5 ──

        void Table(int v)
        {
            var wood = v % 3 == 0 ? Oak : v % 3 == 1 ? new Tint(0.3f, 0.34f, 0.35f) : new Tint(0.55f, 0.42f, 0.28f);
            const float y = 0.8f;
            if (v % 2 == 0) { B(0, 0.4f, 0, 1.58f, 0.8f, 0.5f, wood); for (int k = -1; k < 2; k++) B(k * 0.5f, 0.42f, -0.255f, 0.42f, 0.56f, 0.02f, wood * 1.2f); }
            else { B(0, 0.72f, 0, 1.58f, 0.16f, 0.52f, wood); B(0, 0.34f, 0.06f, 1.4f, 0.6f, 0.34f, wood * 0.62f); for (int k = 0; k < 4; k++) B(k % 2 == 0 ? -0.72f : 0.72f, 0.36f, k < 2 ? -0.2f : 0.2f, 0.08f, 0.72f, 0.08f, wood * 1.1f); }
            if (v != 3) Plate(0.5f, 0.84f, -0.25f, 0.26f);
            if (v != 3 && v != 6) Glass(y, 1.47f, 1.5f, 0.46f, wood * 1.25f, v == 5);
            switch (v)
            {
                case 0: B(0, 1.12f, 0, 1.44f, 0.6f, 0.4f, new Tint(0.2f, 0.44f, 0.47f)); for (int k = 0; k < 5; k++) for (int q = -1; q < 2; q += 2) B(-0.56f + k * 0.28f, 1f + k * 7 % 5 * 0.07f, q * 0.208f, 0.14f, 0.07f, 0.02f, s_Glaze[(k + 1) % 5], 0f, 0f, k * 9f - 18f); B(0, 0.86f, 0, 1.46f, 0.1f, 0.42f, Bone * 0.8f); break;
                case 1: B(0, 0.82f, 0, 1.4f, 0.04f, 0.4f, s_Dyes[0]); for (int k = 0; k < 4; k++) Urn(-0.54f + k * 0.36f, 0.84f, 0, 0.5f + k * 5 % 3 * 0.12f, s_Glaze[(k + 2) % 5]); break;
                case 2:
                    // 돛배 모형
                    B(0, 1f, 0, 0.9f, 0.14f, 0.18f, Oak * 1.3f); B(-0.52f, 1.05f, 0, 0.24f, 0.1f, 0.12f, Oak * 1.3f, 0f, 0f, -20f); B(0.5f, 1.08f, 0, 0.2f, 0.18f, 0.18f, Oak * 1.1f);
                    for (int k = -1; k < 2; k++) { B(k * 0.28f, 1.24f, 0, 0.02f, 0.42f, 0.02f, Oak); B(k * 0.28f - 0.02f, 1.26f, 0.02f, 0.2f, 0.28f - Math.Abs(k) * 0.06f, 0.025f, Paper, 0f, 24f); }
                    for (int q = -1; q < 2; q += 2) B(q * 0.3f, 0.87f, 0, 0.06f, 0.14f, 0.2f, Brass);
                    break;
                case 3: Picture(1.15f, 1.5f, 0.68f, 1, 0f); break;
                case 4: B(0, 0.83f, 0, 1.42f, 0.05f, 0.42f, Stone * 0.7f); Bones(1.2f, 0.72f, 0.56f); break;
                case 5: B(0, 1.12f, 0.19f, 1.44f, 0.6f, 0.03f, s_Dyes[1] * 0.7f); B(-0.3f, 0.86f, 0, 0.5f, 0.1f, 0.3f, s_Dyes[1]); Shards(0.81f, 1.4f, 0.4f, 9); break;
                case 6: B(0, 1.12f, 0, 1.44f, 0.62f, 0.42f, Cloth); B(0, 1.02f, -0.02f, 1.56f, 0.5f, 0.52f, Cloth * 0.92f); for (int k = -3; k < 4; k++) B(k * 0.21f, 0.98f, -0.275f, 0.05f, 0.46f, 0.02f, Cloth * 1.05f, 0f, 0f, k * 2f); B(0.2f, 1.45f, 0, 0.5f, 0.06f, 0.3f, Cloth * 1.05f, 0f, 14f); break;
                default: B(0, 0.83f, 0, 1.4f, 0.06f, 0.4f, s_Dyes[3]); for (int k = 0; k < 3; k++) Crystal(-0.46f + k * 0.46f, 0.86f, 0, 0.62f, s_Glaze[k + 1]); break;
            }
        }

        // ── 옷 입은 인형: 0.6 × 0.6, 키 1.8 ──

        void Figure(int v)
        {
            C(0, 0.04f, 0, 0.08f, 0.29f, 0.27f, v % 2 == 0 ? Oak : Dark * 2f, 12);
            var c = s_Dyes[v % 6];
            if (v == 5) { Sheeted(0.08f, 0.5f, 1.44f, 0.5f, Cloth); S(0, 1.56f, 0, 0.32f, 0.36f, 0.32f, Cloth); return; }
            Doll(0, 0.08f, 0, 1.68f, c, s_Dyes[(v + 2) % 6], v != 3);
            switch (v)
            {
                case 0: C(0, 1.66f, 0, 0.04f, 0.27f, 0.27f, c * 0.7f, 12); C(0, 1.74f, 0, 0.14f, 0.15f, 0.13f, c * 0.8f, 10); break;
                case 1: C(0, 0.9f, 0.04f, 0.8f, 0.28f, 0.16f, c * 0.75f, 10); B(0, 1f, -0.24f, 0.06f, 0.5f, 0.04f, Brass); break;
                case 2: for (int k = 0; k < 3; k++) C(0, 0.5f + k * 0.15f, 0, 0.05f, 0.3f - k * 0.04f, 0.28f - k * 0.04f, Paper, 12); break;
                case 3: C(0, 1.46f, 0, 0.28f, 0.05f, 0.04f, Oak, 8); S(0, 1.64f, 0, 0.12f, 0.12f, 0.12f, Brass); B(0, 0.98f, -0.14f, 0.24f, 0.3f, 0.03f, Paper, 8f); break;
                case 4: C(0, 1.16f, 0, 0.3f, 0.21f, 0.18f, Steel, 10); C(0, 1.72f, 0, 0.18f, 0.18f, 0.06f, Steel * 1.1f, 10); break;
                case 6: S(-0.1f, 1.72f, 0, 0.15f, 0.13f, 0.1f, s_Dyes[0]); S(0.1f, 1.72f, 0, 0.15f, 0.13f, 0.1f, s_Dyes[0]); C(0, 0.72f, 0, 0.4f, 0.3f, 0.2f, c * 1.15f, 12); break;
                default: B(0, 0.9f, 0.14f, 0.44f, 0.9f, 0.04f, s_Dyes[0], -6f); C(0, 1.1f, 0, 0.08f, 0.2f, 0.19f, Brass, 10); break;
            }
        }

        // ── 가구 위 ──

        /// <summary>가구 윗면의 높이. 얹을 것이 없으면 0.</summary>
        static float TopOf(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.DollRack: case PlanProp.Bookshelf: case PlanProp.Locker: case PlanProp.Shelf: return 1.9f;
                case PlanProp.Fridge: return 1.85f;
                case PlanProp.Wardrobe: return 2f;
                case PlanProp.Table: return 0.775f;
                case PlanProp.Bench: return 0.49f;
                case PlanProp.CashDesk: return 0.96f;
                case PlanProp.Workbench: return 0.91f;
                case PlanProp.Boxes: return 1.2f;
                case PlanProp.PalletStack: return 0.95f;
                default: return 0f;
            }
        }

        /// <summary>몇째인지에 따라 구역 이름판, 걸친 천, 얹어 둔 것, 작은 깃발을 둔다. 다섯에 하나는 그대로다.</summary>
        public bool Topper(PlanProp kind, HallTheme theme, int turn)
        {
            float y = TopOf(kind);
            int v = turn % 5;
            if (y <= 0f || v == 4) return false;
            var (w, _, d) = PlanItem.SizeOf(kind);
            if (theme > HallTheme.Ballroom && (v != 0 && v != 3 || y < 1.5f)) return Ware(kind, theme, turn, v, y, w, d);
            var flag = HallShow.Colors(theme).Flag; var dye = s_Dyes[(turn + (int)theme) % 6];
            if (kind == PlanProp.Bench || kind == PlanProp.Table || kind == PlanProp.Workbench || kind == PlanProp.PalletStack || kind == PlanProp.Boxes)
            {
                // 천이나 덮개: 너비와 자리가 저마다 다르고 앞뒤로 흘러내린다
                if (v == 3 && kind != PlanProp.Boxes) return false;
                bool tarp = kind == PlanProp.PalletStack || kind == PlanProp.Boxes;
                var c = tarp ? (v == 0 ? new Tint(0.36f, 0.42f, 0.36f) : v == 1 ? flag : Cloth * 0.8f) : v == 0 ? flag : dye;
                float wide = w * (tarp ? 0.96f : v == 0 ? 0.9f : 0.46f), off = tarp || v == 0 ? 0f : (v == 1 ? -1f : 1f) * w * 0.22f, drop = kind == PlanProp.Bench ? 0.12f : 0.22f + v * 0.06f;
                B(off, y + 0.008f, 0, wide, 0.016f, d * 0.98f, c);
                for (int q = -1; q < 2; q += 2) for (int k = 0; k < 4; k++) { float l = drop * (0.8f + (k * 3 + v) % 4 * 0.12f); B(off + (k - 1.5f) * wide * 0.25f, y + 0.008f - l * 0.5f, q * d * 0.495f, wide * 0.25f, l, 0.014f, c * (k % 2 == 0 ? 0.9f : 0.78f)); }
                if (v == 0 && !tarp) B(off, y + 0.018f, 0, wide * 0.16f, 0.006f, d * 0.98f, Brass);
                return true;
            }
            if (kind == PlanProp.CashDesk) { B(-w * 0.28f, y + 0.14f, -d * 0.3f, 0.42f, 0.24f, 0.03f, v % 2 == 0 ? flag : Paper, 12f); for (int k = 0; k < 2; k++) B(-w * 0.28f, y + 0.17f - k * 0.07f, -d * 0.3f - 0.02f, 0.3f - k * 0.1f, 0.025f, 0.02f, v % 2 == 0 ? Paper : Dark, 12f); return true; }
            switch (v)
            {
                case 0: case 3:
                    // 구역 이름판. 셋째 것은 한쪽이 떨어져 기울었다
                    float lean = v == 3 ? 9f : 0f, sw = Math.Min(w * 0.86f, 1.9f);
                    B(0, y + 0.2f, 0, sw, 0.3f, 0.05f, v == 0 ? flag : dye, 0f, 0f, lean); foreach (float q in new[] { -1f, 1f }) { B(q * sw * 0.36f, y + 0.04f, 0, 0.05f, 0.1f, 0.05f, Dark * 2f); for (int k = 0; k < 3; k++) B((k - 1) * sw * 0.24f, y + 0.2f + (k - 1) * sw * 0.24f * (v == 3 ? 0.158f : 0f), q * 0.03f, sw * 0.15f, 0.14f, 0.012f, Paper, 0f, 0f, lean); }
                    return true;
                case 1: B(-w * 0.2f, y + 0.13f, 0, w * 0.34f, 0.26f, d * 0.7f, Oak * 1.6f, 0f, 8f); B(w * 0.2f, y + 0.09f, 0, w * 0.26f, 0.18f, d * 0.6f, dye, 0f, -11f); B(-w * 0.2f, y + 0.265f, 0, 0.06f, 0.012f, d * 0.68f, Paper, 0f, 8f); return true;
                default: B(0.02f, y + 0.012f, 0, w * 0.7f, 0.024f, d, dye); for (int q = -1; q < 2; q += 2) B(0.02f, y - 0.14f, q * (d * 0.5f + 0.012f), w * 0.7f, 0.3f, 0.016f, dye * 0.85f, 0f, 0f, q * 1.5f); return true;
            }
        }
    }
}
