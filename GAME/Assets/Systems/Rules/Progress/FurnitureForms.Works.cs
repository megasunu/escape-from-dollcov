using System;

namespace Dollcov.Core.Progress
{
    /// <summary>가게와 사무실, 병원과 실험실, 공장의 가구와 기계.</summary>
    public sealed partial class FurnitureForms
    {
        static readonly Tint[] s_Machines = { new Tint(0.36f, 0.48f, 0.46f), new Tint(0.55f, 0.56f, 0.52f), new Tint(0.33f, 0.4f, 0.5f), new Tint(0.56f, 0.47f, 0.3f) };
        static readonly Tint Amber = new Tint(0.78f, 0.62f, 0.2f), Lamp = new Tint(0.3f, 0.75f, 0.45f);

        bool Works(PlanProp kind)
        {
            switch (kind)
            {
                case PlanProp.Shelf: Shelf(); return true;
                case PlanProp.Locker: Locker(); return true;
                case PlanProp.DollRack: DollRack(); return true;
                case PlanProp.Screen: Curtain(); return true;
                case PlanProp.ServerRack: ServerRack(); return true;
                case PlanProp.Counter: Counter(); return true;
                case PlanProp.CashDesk: CashDesk(); return true;
                case PlanProp.Workbench: Workbench(); return true;
                case PlanProp.OpTable: OpTable(); return true;
                case PlanProp.Capsule: Capsule(); return true;
                case PlanProp.Machine: Machine(); return true;
                case PlanProp.Press: Press(); return true;
                case PlanProp.Conveyor: Conveyor(); return true;
                default: return false;
            }
        }

        void WorksTrim(PlanProp kind)
        {
            switch (kind)
            {
                case PlanProp.Shelf: ShelfTrim(); break;
                case PlanProp.Counter: CounterTrim(); break;
                case PlanProp.CashDesk: CashDeskTrim(); break;
                case PlanProp.Workbench: WorkbenchTrim(); break;
                case PlanProp.OpTable: OpTableTrim(); break;
                case PlanProp.Machine: MachineTrim(); break;
                case PlanProp.Conveyor: ConveyorTrim(); break;
            }
        }

        /// <summary>둥근 눈금판: 테, 흰 판, 바늘. 앞(-z)을 본다.</summary>
        void Dial(float x, float y, float z, float r)
        {
            C(x, y, z, 0.03f, r, r, Iron, rx: 90f, sides: 10, bottom: true); C(x, y, z - 0.012f, 0.02f, r * 0.82f, r * 0.82f, China, Stuff.Plaster, rx: 90f, sides: 10, bottom: true);
            B(x, y, z - 0.026f, 0.012f, r * 1.1f, 0.006f, Red, Stuff.Plaster, rz: Rnd(-70f, 70f), tex: 0f);
        }

        // ── 선반과 장 ──

        /// <summary>진열대의 뼈대. 널의 높이는 물건이 얹히므로 늘 같다 (물건은 게임 쪽에서 얹는다).</summary>
        public static readonly float[] ShelfBoards = { 0.12f, 0.66f, 1.2f, 1.74f };

        void Shelf()
        {
            var c = Worn ? Tint.Mix(Steel * 0.9f, Rust, 0.45f) : new[] { new Tint(0.5f, 0.56f, 0.55f), new Tint(0.38f, 0.46f, 0.5f), new Tint(0.58f, 0.52f, 0.42f), new Tint(0.48f, 0.5f, 0.52f) }[Tone];
            bool wood = Form == 1, shop = Form == 2;
            var board = wood ? s_Woods[(Tone + 1) % 4] : shop ? Linen * 0.92f : c * 1.08f;
            foreach (float y in ShelfBoards) B(0, y, 0, 2.3f, 0.05f, 0.56f, board, wood ? Stuff.Wood : Stuff.Metal);
            if (shop)
            {
                // 가게 진열대: 옆판과 뒤판, 널 앞의 값 띠
                foreach (float x in new[] { -1.175f, 1.175f }) B(x, 0.95f, 0, 0.045f, 1.9f, 0.6f, c, Stuff.Metal);
                B(0, 0.95f, 0, 2.3f, 1.86f, 0.03f, Linen * 0.72f, Stuff.Metal);
                foreach (float y in ShelfBoards) foreach (float s in new[] { -1f, 1f }) B(0, y, s * 0.29f, 2.3f, 0.07f, 0.012f, s_Cloths[Tone] * 1.15f, Stuff.Plaster, tex: 0f);
                return;
            }
            // 앵글 선반: 네 기둥과 엇갈린 버팀대
            foreach (float x in new[] { -1.175f, 1.175f })
            {
                foreach (float z in new[] { -0.28f, 0.28f }) B(x, 0.95f, z, 0.045f, 1.9f, 0.04f, c, Stuff.Metal);
                foreach (float s in new[] { -1f, 1f }) B(x, 0.95f, s * 0.006f, 0.015f, 1.3f, 0.03f, c * 0.8f, Stuff.Metal, rx: s * 24f);
            }
            if (wood) foreach (float s in new[] { -1f, 1f }) B(0, 0.95f, s * 0.008f, 2.75f, 0.03f, 0.012f, c * 0.85f, Stuff.Metal, rz: s * 33f);
            else B(0, 0.95f, 0, 2.3f, 1.8f, 0.025f, c * 0.75f, Stuff.Metal);
        }

        void ShelfTrim()
        {
            if (Form == 2)
            {
                // 값을 적은 쪽지들
                foreach (float y in ShelfBoards) for (int k = 0; k < 4; k++) if (!Luck(0.3f)) B(-0.85f + k * 0.55f + Rnd(-0.1f, 0.1f), y, -0.299f, 0.11f, 0.055f, 0.005f, k % 3 == 0 ? Amber * 1.15f : Paper, Stuff.Plaster, tex: 0f);
                return;
            }
            foreach (float x in new[] { -1.175f, 1.175f }) foreach (float y in ShelfBoards) foreach (float z in new[] { -0.302f, 0.302f }) B(x, y, z, 0.028f, 0.028f, 0.01f, Iron, Stuff.Metal, tex: 0f);
            B(Rnd(-0.6f, 0.6f), 1.74f, -0.285f, 0.34f, 0.1f, 0.006f, Amber, Stuff.Plaster, rz: Worn ? 9f : 0f, tex: 0f);
        }

        void Locker()
        {
            var c = new[] { new Tint(0.42f, 0.52f, 0.52f), new Tint(0.5f, 0.52f, 0.48f), new Tint(0.36f, 0.42f, 0.5f), new Tint(0.56f, 0.46f, 0.38f) }[Tone];
            int cols = Form == 2 ? 4 : 3, rows = Form == 1 ? 2 : 1, open = Worn ? m_R.Next(cols * rows) : -1;
            float w = 1.76f / cols, h = 1.68f / rows;
            B(0, 0.06f, 0, 1.72f, 0.12f, 0.42f, c * 0.5f, Stuff.Metal); B(0, 1.86f, 0, 1.8f, 0.06f, 0.5f, c * 0.9f, Stuff.Metal);
            B(0, 0.97f, 0, 1.76f, 1.74f, open >= 0 ? 0.24f : 0.44f, open >= 0 ? c * 0.4f : c * 0.8f, Stuff.Metal);
            if (open >= 0) for (int k = 0; k <= cols; k++) B(-0.88f + k * w, 0.97f, 0, 0.03f, 1.74f, 0.45f, c * 0.8f, Stuff.Metal);
            // 어느 쪽을 벽에 붙여도 보이게 앞뒤에 문을 단다
            foreach (float o in new[] { -1f, 1f })
                for (int k = 0; k < cols; k++)
                    for (int r = 0; r < rows; r++)
                    {
                        float x = -0.88f + (k + 0.5f) * w, y = 0.13f + (r + 0.5f) * h, face = o * 0.232f;
                        if (k * rows + r == open)
                        {
                            // 뜯긴 문: 속에 걸린 옷과 신
                            B(x, y - h * 0.5f + 0.06f, o * 0.17f, w - 0.1f, 0.08f, 0.1f, Dark * 2f, Stuff.Plaster); Pad(x - 0.05f, y + h * 0.1f, o * 0.17f, w * 0.45f, h * 0.55f, 0.09f, s_Cloths[(Tone + 1) % 4], 0, 0, 3f, 0.02f);
                            B(x + w * 0.3f, y - 0.05f, o * 0.24f, w * 0.4f, h - 0.06f, 0.014f, c * 1.1f, Stuff.Metal, rz: -5f);
                            continue;
                        }
                        B(x, y, face, w - 0.025f, h - 0.03f, 0.02f, c * (1f + ((k + r) % 2) * 0.06f), Stuff.Metal, tex: 0.25f);
                        for (int q = 0; q < 3; q++) B(x, y + h * 0.5f - 0.12f - q * 0.045f, face + o * 0.011f, w * 0.5f, 0.016f, 0.006f, c * 0.35f, Stuff.Plaster, tex: 0f);
                        B(x + w * 0.34f, y, face + o * 0.022f, 0.035f, 0.13f, 0.025f, Steel * 1.2f, Stuff.Metal); B(x - w * 0.12f, y + h * 0.5f - 0.3f, face + o * 0.012f, 0.1f, 0.05f, 0.005f, Paper, Stuff.Plaster, tex: 0f);
                    }
            if (Luck(0.5f)) B(Rnd(-0.5f, 0.5f), 1.99f, 0, 0.42f, 0.2f, 0.32f, Card, Stuff.Plaster, ry: Rnd(-14f, 14f));
            if (Luck(0.35f)) Pad(Rnd(-0.6f, 0.6f), 1.96f, 0, 0.4f, 0.14f, 0.3f, s_Cloths[Tone], 0, 20f, 0, 0.05f);
        }

        void DollRack()
        {
            bool iron = Form == 1;
            var c = iron ? Steel * 0.7f : s_Woods[Tone];
            var s = iron ? Stuff.Metal : Stuff.Wood;
            if (iron) foreach (float x in new[] { -1.17f, 1.17f }) foreach (float z in new[] { -0.27f, 0.27f }) B(x, 0.95f, z, 0.045f, 1.9f, 0.045f, c, s);
            else foreach (float x in new[] { -1.17f, 1.17f }) B(x, 0.95f, 0, 0.06f, 1.9f, 0.6f, c * 0.8f, s);
            foreach (float y in new[] { 0.12f, 0.72f, 1.32f, 1.87f }) B(0, y, 0, 2.3f, 0.055f, 0.58f, c, s);
            if (Form == 2) { B(0, 0.43f, 0, 2.28f, 0.56f, 0.52f, c * 0.9f, s); foreach (float o in new[] { -1f, 1f }) for (int k = 0; k < 4; k++) { B(-0.855f + k * 0.57f, 0.43f, o * 0.267f, 0.53f, 0.5f, 0.02f, c * 1.15f, s); B(-0.855f + k * 0.57f, 0.52f, o * 0.285f, 0.12f, 0.025f, 0.025f, Brass, Stuff.Metal); } }
            for (int r = 0; r < 3; r++)
            {
                float y = r == 0 ? 0.75f : r == 1 ? 1.35f : 1.9f;
                for (int k = 0; k < 5; k++)
                {
                    float x = -0.9f + k * 0.45f, z = Rnd(-0.1f, 0.1f);
                    int roll = m_R.Next(100);
                    if (roll < (Worn ? 48 : 26)) continue;
                    // 머리(가발을 쓴 것과 맨머리), 팔 묶음, 몸통, 눈알 단지
                    if (roll < 72) { C(x, y + 0.015f, z, 0.03f, 0.07f, 0.06f, iron ? Iron : c * 0.7f, Stuff.Wood); Head(x, y + 0.15f, z, 1f, Any(s_Hair), Luck(0.28f)); }
                    else if (roll < 84) for (int q = 0; q < 3; q++) { C(x + (q - 1) * 0.085f, y + 0.045f, z, 0.34f, 0.04f, 0.03f, Skin, Stuff.Plaster, 90f, Rnd(-8f, 8f), 0, 6, null, true); S(x + (q - 1) * 0.085f, y + 0.045f, z + 0.19f, 0.07f, 0.06f, 0.1f, Skin); }
                    else if (roll < 93 && r < 2) { C(x, y + 0.17f, z, 0.3f, 0.09f, 0.13f, Skin, Stuff.Plaster, sides: 9); foreach (float q in new[] { -0.14f, 0.14f }) S(x + q, y + 0.28f, z, 0.08f, 0.08f, 0.08f, Steel); }
                    else { C(x, y + 0.09f, z, 0.18f, 0.08f, 0.08f, Glass * 1.3f, sides: 9); C(x, y + 0.19f, z, 0.03f, 0.085f, 0.085f, Brass, sides: 9); }
                }
            }
            // 널 밑에 매단 팔다리
            if (iron) for (int k = 0; k < 4; k++) { float x = -0.8f + k * 0.5f; B(x, 1.24f, -0.2f, 0.012f, 0.12f, 0.012f, Iron, Stuff.Metal); C(x, 1.06f, -0.2f, 0.26f, 0.03f, 0.042f, Skin, Stuff.Plaster, sides: 6, bottom: true); S(x, 0.91f, -0.21f, 0.06f, 0.1f, 0.07f, Skin); }
        }

        void Curtain()
        {
            var c = new[] { new Tint(0.66f, 0.76f, 0.73f), new Tint(0.76f, 0.74f, 0.66f), new Tint(0.68f, 0.72f, 0.8f), new Tint(0.74f, 0.66f, 0.66f) }[Tone];
            const int nx = 12;
            for (int k = 0; k < 3; k++)
            {
                float mid = (k - 1) * 0.655f;
                // 낡은 것은 가운데 천이 한쪽 고리만 남고 흘러내렸다
                bool torn = Worn && k == 1;
                var p = new float[(nx + 1) * 3 * 3];
                for (int r = 0; r < 3; r++)
                    for (int i = 0; i <= nx; i++)
                    {
                        int at = (r * (nx + 1) + i) * 3;
                        float u = i / (float)nx, top = 1.66f - (torn ? u * 0.75f : 0f), low = 0.3f + (torn ? 0.06f * Wave(i * 1.7f) - 0.12f : 0f);
                        p[at] = mid - 0.3f + u * 0.6f; p[at + 1] = low + (top - low) * r * 0.5f; p[at + 2] = Form == 1 ? 0.02f * Wave(u * 3.1416f) * r : 0.028f * Wave(i * 1.5708f) * (1.25f - r * 0.25f);
                    }
                // 팽팽히 맨 천에는 가로 띠를 두른다
                if (Form == 1 && !torn) foreach (float y in new[] { 0.42f, 1.5f }) B(mid, y, 0, 0.59f, 0.07f, 0.055f, c * 0.72f, Stuff.Plaster, tex: 0f);
                m_Pen.Sheet(p, nx, 2, Shade(c, 0.05f) * (k == 1 ? 0.94f : 1f), Stuff.Plaster, true);
            }
            for (int k = 0; k < 4; k++)
            {
                float x = -0.98f + k * 0.653f;
                C(x, 0.89f, 0, 1.7f, 0.02f, 0.02f, Steel, sides: 6); B(x, 0.05f, 0, 0.045f, 0.03f, 0.12f, Steel * 0.8f, Stuff.Metal);
                foreach (float z in new[] { -0.05f, 0.05f }) C(x, 0.022f, z, 0.03f, 0.022f, 0.022f, Dark, rz: 90f, sides: 7, bottom: true);
            }
            foreach (float y in new[] { 0.26f, 1.71f }) B(0, y, 0, 1.96f, 0.025f, 0.025f, Steel, Stuff.Metal);
        }

        void ServerRack()
        {
            var body = new Tint(0.14f, 0.15f, 0.17f);
            if (Form == 1)
            {
                // 옆판이 없는 열린 틀
                Legs(0.42f, 0.42f, 0, 2.1f, 0.05f, body * 1.6f, Stuff.Metal); B(0, 0.06f, 0, 0.88f, 0.1f, 0.88f, body, Stuff.Metal); B(0, 2.07f, 0, 0.88f, 0.06f, 0.88f, body, Stuff.Metal); B(0, 1.05f, 0.1f, 0.76f, 1.8f, 0.6f, body * 0.8f, Stuff.Metal);
            }
            else { B(0, 1.05f, 0.02f, 0.88f, 2.1f, 0.84f, body, Stuff.Metal); foreach (float x in new[] { -0.42f, 0.42f }) B(x, 1.05f, -0.415f, 0.05f, 2.06f, 0.05f, body * 1.8f, Stuff.Metal); }
            float face = Form == 1 ? -0.21f : -0.41f;
            for (int k = 0; k < 9; k++)
            {
                float y = 0.28f + k * 0.2f;
                int roll = m_R.Next(100);
                if (roll < (Worn ? 40 : 10)) { B(0, y, face, 0.74f, 0.17f, 0.01f, Dark * 0.6f, Stuff.Plaster, tex: 0f); continue; }
                B(0, y, face - 0.012f, 0.74f, 0.17f, 0.03f, new Tint(0.26f, 0.28f, 0.3f) * (k % 2 == 0 ? 1f : 1.25f), Stuff.Metal, tex: 0.2f);
                if (roll < 45) { for (int q = 0; q < 4; q++) B(0.06f + q * 0.08f, y, face - 0.032f, 0.055f, 0.12f, 0.012f, Iron * 0.7f, Stuff.Metal, tex: 0f); }
                else if (roll < 75) B(0.1f, y, face - 0.03f, 0.42f, 0.07f, 0.008f, Dark, Stuff.Plaster, tex: 0f);
                else { Dial(0.24f, y, face - 0.03f, 0.055f); Dial(0.08f, y, face - 0.03f, 0.055f); }
                if (!Worn || Luck(0.4f)) for (int q = 0; q < 3; q++) B(-0.3f + q * 0.065f, y + 0.03f, face - 0.031f, 0.028f, 0.028f, 0.01f, (k * 2 + q + Tone) % 4 == 0 ? new Tint(0.95f, 0.45f, 0.2f) : new Tint(0.3f, 0.85f, 0.5f), Stuff.Plaster, tex: 0f);
            }
            // 늘어진 전선
            for (int k = 0; k < (Worn ? 4 : 2); k++) { var w = Any(s_Books); float x = Rnd(-0.28f, 0.28f), y = Rnd(0.7f, 1.7f); B(x, y, face - 0.045f, 0.016f, Rnd(0.3f, 0.55f), 0.016f, w, Stuff.Plaster, rz: Rnd(-24f, 24f), tex: 0f); }
            B(0.25f, 2.14f, 0, 0.2f, 0.1f, 0.6f, Iron, Stuff.Metal); B(-0.2f, 2.12f, 0.1f, 0.3f, 0.06f, 0.3f, body * 1.5f, Stuff.Metal);
        }

        // ── 계산대와 작업대 ──

        void Counter()
        {
            var c = Form == 0 ? s_Woods[Tone] : s_Paints[(Tone + 1) % 4] * 0.9f;
            var s = Form == 0 ? Stuff.Wood : Stuff.Plaster;
            B(0, 0.06f, 0, 5.8f, 0.12f, 0.56f, c * 0.5f, s);
            B(0, 1.05f, 0, 6.06f, 0.09f, 0.8f, s_Woods[(Tone + 1) % 4] * 1.2f);
            if (Form == 2)
            {
                // 유리 진열장: 앞뒤가 트여 속의 물건이 보인다
                B(0, 0.3f, 0, 6f, 0.38f, 0.68f, c, s); B(0, 0.75f, 0, 5.9f, 0.5f, 0.02f, c * 0.55f, s); B(0, 0.985f, 0, 6f, 0.05f, 0.7f, c * 0.8f, s);
                for (int k = 0; k < 5; k++) B(-2.97f + k * 1.485f, 0.74f, 0, 0.06f, 0.52f, 0.68f, Brass * 0.9f, Stuff.Metal);
                foreach (float z in new[] { -0.18f, 0.18f })
                    for (float x = -2.75f; x < 2.8f; x += 0.48f)
                    {
                        int roll = m_R.Next(100);
                        if (roll < (Worn ? 60 : 30)) continue;
                        if (roll < 50) B(x, 0.56f, z, 0.22f, 0.13f, 0.18f, Any(s_Books), Stuff.Plaster, ry: Rnd(-12f, 12f), tex: 0f);
                        else if (roll < 75) C(x, 0.59f, z, 0.2f, 0.065f, 0.065f, Any(s_Paints), Stuff.Plaster, sides: 7);
                        else Head(x, 0.6f, z, 0.75f, Any(s_Hair), false);
                    }
                return;
            }
            B(0, 0.56f, 0, 5.94f, 0.9f, 0.66f, c, s);
            // 기둥과 도드라진 판
            foreach (float o in new[] { -1f, 1f })
            {
                for (int k = 0; k < 7; k++) B(-2.94f + k * 0.98f, 0.56f, o * 0.345f, 0.1f, 0.9f, 0.04f, c * 0.82f, s);
                if (Form == 1) B(0, 0.9f, o * 0.34f, 5.94f, 0.07f, 0.03f, Brass, Stuff.Metal);
            }
        }

        void CounterTrim()
        {
            var c = Form == 0 ? s_Woods[Tone] : s_Paints[(Tone + 1) % 4] * 0.9f;
            foreach (float o in new[] { -1f, 1f })
                for (int k = 0; k < 6; k++)
                {
                    float x = -2.45f + k * 0.98f;
                    if (Form == 2) { B(x, 0.3f, o * 0.345f, 0.8f, 0.28f, 0.012f, c * 1.12f, Stuff.Plaster, tex: 0f); if (!Worn || k % 3 != 0) B(x + 0.15f, 0.74f, o * 0.33f, 0.02f, 0.46f, 0.004f, Glass * 1.9f, Stuff.Plaster, rz: -20f, tex: 0f); }
                    else { B(x, 0.5f, o * 0.336f, 0.7f, 0.58f, 0.014f, c * 1.14f, Stuff.Plaster, tex: 0f); B(x, 0.5f, o * 0.345f, 0.56f, 0.44f, 0.01f, c * (Worn && k == 2 ? 0.4f : 0.98f), Stuff.Plaster, tex: 0f); }
                }
        }

        void CashDesk()
        {
            var c = new[] { new Tint(0.53f, 0.2f, 0.17f), new Tint(0.2f, 0.36f, 0.44f), new Tint(0.6f, 0.49f, 0.22f), new Tint(0.27f, 0.39f, 0.29f) }[Tone];
            B(0, 0.05f, 0, 1.68f, 0.1f, 0.62f, c * 0.5f, Stuff.Plaster);
            if (Form == 2)
            {
                // 앞이 유리인 계산대
                B(0, 0.24f, 0, 1.78f, 0.3f, 0.72f, c, Stuff.Plaster); B(0, 0.64f, 0.2f, 1.78f, 0.52f, 0.3f, c, Stuff.Plaster);
                foreach (float x in new[] { -0.87f, 0f, 0.87f }) B(x, 0.64f, -0.34f, 0.04f, 0.52f, 0.04f, Steel, Stuff.Metal);
                for (int k = 0; k < 6; k++) if (!Luck(Worn ? 0.6f : 0.2f)) B(-0.7f + k * 0.28f, 0.46f, -0.12f, 0.16f, 0.14f + k % 3 * 0.05f, 0.16f, s_Books[(k + Tone) % 6], Stuff.Plaster, ry: k * 7f, tex: 0f);
            }
            else
            {
                B(0, 0.5f, 0, 1.78f, 0.8f, 0.72f, c, Form == 0 ? Stuff.Wood : Stuff.Plaster);
                if (Form == 1) B(0.3f, 0.925f, 0, 1.1f, 0.05f, 0.5f, Dark * 2f, Stuff.Plaster);
            }
            Slab(0, 0.93f, 0, 1.86f, 0.06f, 0.8f, s_Woods[(Tone + 1) % 4] * 1.2f, Stuff.Wood, 0.015f);
            // 금전 등록기: 비스듬한 자판, 서랍, 숫자창
            var reg = Form == 0 ? Brass * 0.75f : new Tint(0.26f, 0.27f, 0.28f);
            B(-0.45f, 1.0f, 0.04f, 0.46f, 0.08f, 0.42f, reg * 0.8f, Stuff.Metal); B(-0.45f, 1.06f, 0.02f, 0.42f, 0.1f, 0.34f, reg, Stuff.Metal, rx: -12f); B(-0.45f, 1.17f, 0.15f, 0.4f, 0.17f, 0.1f, reg, Stuff.Metal);
            if (Worn) { B(-0.45f, 0.995f, -0.23f, 0.4f, 0.05f, 0.14f, reg * 0.6f, Stuff.Metal); }
        }

        void CashDeskTrim()
        {
            var c = new[] { new Tint(0.53f, 0.2f, 0.17f), new Tint(0.2f, 0.36f, 0.44f), new Tint(0.6f, 0.49f, 0.22f), new Tint(0.27f, 0.39f, 0.29f) }[Tone];
            for (int k = 0; k < 9; k++) B(-0.57f + k % 3 * 0.075f, 1.1f + k / 3 * 0.012f, -0.1f + k / 3 * 0.065f, 0.045f, 0.03f, 0.04f, k == 8 ? Red : China, Stuff.Plaster, rx: -12f, tex: 0f);
            B(-0.45f, 1.18f, 0.098f, 0.32f, 0.08f, 0.01f, new Tint(0.45f, 0.62f, 0.5f), Stuff.Plaster, tex: 0f); B(-0.3f, 1.14f, 0.0f, 0.09f, 0.07f, 0.01f, Paper, Stuff.Plaster, rx: -30f, tex: 0f);
            if (Form != 2) foreach (float o in new[] { -1f, 1f }) for (int k = 0; k < 3; k++) { B(-0.58f + k * 0.58f, 0.52f, o * 0.365f, 0.5f, 0.6f, 0.014f, c * 1.18f, Stuff.Plaster, tex: 0f); B(-0.58f + k * 0.58f, 0.52f, o * 0.374f, 0.38f, 0.46f, 0.008f, c * 0.92f, Stuff.Plaster, tex: 0f); }
            else B(0.4f, 0.64f, -0.345f, 0.02f, 0.5f, 0.004f, Glass * 1.9f, Stuff.Plaster, rz: -24f, tex: 0f);
        }

        void Workbench()
        {
            bool steel = Form == 1;
            var c = steel ? s_Machines[Tone] : s_Woods[Tone];
            var s = steel ? Stuff.Metal : Stuff.Wood;
            if (steel) B(0, 0.875f, 0, 2.2f, 0.07f, 0.8f, s_Tops[(Tone + 1) % 4] * 0.9f); else for (int k = 0; k < 3; k++) B(0, 0.87f, -0.27f + k * 0.27f, 2.2f, 0.08f, 0.262f, c * (1.05f + k % 2 * 0.1f));
            B(0, 0.79f, 0, 2.06f, 0.1f, 0.68f, c * 0.8f, s); B(0, 0.28f, 0, 1.96f, 0.045f, 0.62f, c * 0.9f, s);
            Legs(1f, 0.32f, 0, 0.8f, steel ? 0.07f : 0.11f, c * 0.8f, s);
            if (Form == 2) { B(0.62f, 0.5f, 0, 0.62f, 0.46f, 0.62f, c * 1.05f, s); }
            else { B(-0.4f, 0.43f, 0, 0.6f, 0.26f, 0.45f, Card, Stuff.Plaster, ry: 6f); C(0.4f, 0.44f, 0.05f, 0.28f, 0.14f, 0.14f, s_Books[Tone], sides: 9, top: Steel); C(0.68f, 0.4f, -0.08f, 0.2f, 0.09f, 0.09f, s_Books[(Tone + 2) % 6], sides: 8, top: Steel); }
            // 뒤쪽 공구 걸이
            B(0, 1.03f, 0.385f, 2.1f, 0.22f, 0.03f, steel ? c * 0.7f : c * 0.75f, s);
            // 바이스
            B(0.8f, 0.95f, -0.24f, 0.2f, 0.08f, 0.24f, Iron, Stuff.Metal); B(0.8f, 1.03f, -0.19f, 0.22f, 0.12f, 0.08f, Iron * 1.25f, Stuff.Metal); B(0.8f, 1.03f, -0.33f, 0.22f, 0.12f, 0.07f, Iron * 1.25f, Stuff.Metal); C(0.8f, 1f, -0.4f, 0.12f, 0.02f, 0.02f, Steel, rx: 90f, sides: 6, bottom: true); B(0.8f, 1f, -0.455f, 0.16f, 0.018f, 0.018f, Steel, Stuff.Metal);
            // 공구함
            var box = Red * 0.95f;
            if (Worn) { B(-0.6f, 0.98f, 0.1f, 0.5f, 0.13f, 0.26f, box, Stuff.Metal); B(-0.6f, 1.05f, 0.1f, 0.46f, 0.006f, 0.22f, Dark, Stuff.Plaster, tex: 0f); B(-0.6f, 1.1f, 0.25f, 0.5f, 0.13f, 0.02f, box * 0.85f, Stuff.Metal, rx: 15f); }
            else { B(-0.6f, 1.0f, 0.1f, 0.5f, 0.17f, 0.26f, box, Stuff.Metal); B(-0.6f, 1.1f, 0.1f, 0.44f, 0.05f, 0.18f, box * 0.85f, Stuff.Metal); B(-0.6f, 1.14f, 0.1f, 0.24f, 0.02f, 0.03f, Steel, Stuff.Metal); }
        }

        void WorkbenchTrim()
        {
            var c = Form == 1 ? s_Machines[Tone] : s_Woods[Tone];
            // 걸어 둔 공구: 톱, 망치, 집게, 펜치
            for (int k = 0; k < 7; k++) { float x = -0.1f + k * 0.15f; B(x, 1.02f, 0.362f, 0.022f, 0.17f, 0.014f, k % 2 == 0 ? Red : s_Woods[1], Stuff.Plaster, rz: Rnd(-6f, 6f), tex: 0f); B(x, 1.11f, 0.358f, k % 3 == 0 ? 0.1f : 0.05f, 0.03f, 0.02f, Steel, Stuff.Plaster, tex: 0f); }
            for (int k = 0; k < 3; k++) B(-0.7f + k * 0.55f, 0.79f, -0.345f, 0.48f, 0.085f, 0.014f, c * 1.1f, Stuff.Plaster, tex: 0f);
            for (int k = 0; k < 3; k++) B(-0.7f + k * 0.55f, 0.79f, -0.36f, 0.12f, 0.02f, 0.02f, Steel, Stuff.Plaster, tex: 0f);
            if (Form == 2) for (int k = 0; k < 3; k++) Drawer(0.62f, 0.66f - k * 0.15f, -0.312f, 0.56f, 0.13f, c, Steel, k == 1 ? 0.06f : 0f);
            B(0.1f, 0.925f, -0.1f, 0.035f, 0.025f, 0.34f, s_Woods[1] * 1.3f, Stuff.Plaster, ry: 40f, tex: 0f); B(0.21f, 0.935f, 0.03f, 0.15f, 0.045f, 0.045f, Steel, Stuff.Plaster, ry: 40f, tex: 0f);
        }

        // ── 병원과 실험실 ──

        void OpTable()
        {
            B(0, 0.05f, 0, 0.62f, 0.1f, 1.1f, Steel * 0.6f, Stuff.Metal); C(0, 0.42f, 0, 0.66f, 0.2f, 0.16f, Steel * 0.8f, sides: 10); B(0, 0.78f, 0, 0.5f, 0.09f, 1.2f, Steel * 0.7f, Stuff.Metal);
            B(0, 0.845f, 0, 1.1f, 0.06f, 2.2f, Steel * 1.15f, Stuff.Metal, tex: 0.3f);
            var pad = new[] { new Tint(0.3f, 0.44f, 0.42f), new Tint(0.5f, 0.3f, 0.28f), new Tint(0.3f, 0.34f, 0.44f), new Tint(0.52f, 0.5f, 0.42f) }[Tone];
            Slab(0, 0.908f, 0, 0.84f, 0.066f, 2.1f, pad, Stuff.Plaster, 0.02f, 0.2f);
            foreach (float x in new[] { -0.53f, 0.53f }) B(x, 0.9f, 0, 0.03f, 0.06f, 1.9f, Steel, Stuff.Metal);
            if (Form == 1)
            {
                // 흰 천을 덮은 인형
                Head(0, 1.03f, 0.62f, 0.95f, s_Hair[Tone], false);
                var p = new float[7 * 6 * 3];
                for (int k = 0; k < 6; k++) for (int i = 0; i < 7; i++) { int at = (k * 7 + i) * 3; float u = (i - 3) / 3f, bulge = 1f - u * u; p[at] = u * 0.44f; p[at + 1] = 0.947f + bulge * (k == 5 ? 0.13f : k == 0 ? 0.16f : 0.14f) + 0.01f * Wave(i * 2f + k * 1.3f); p[at + 2] = -0.85f + k * 0.26f; }
                m_Pen.Sheet(p, 6, 5, Linen, Stuff.Plaster, false);
                return;
            }
            // 고치다 만 인형: 옷을 입은 몸통과 머리, 빠진 팔
            var gown = s_Cloths[(Tone + 2) % 4] * 1.35f;
            C(0, 1.02f, 0.18f, 0.5f, 0.15f, 0.17f, gown, Stuff.Plaster, 90f, sides: 9, bottom: true); C(0, 1.0f, -0.24f, 0.42f, 0.19f, 0.15f, gown * 0.94f, Stuff.Plaster, 90f, sides: 9, bottom: true); S(0, 1.05f, 0.62f, 0.25f, 0.26f, 0.27f, Skin);
            if (Form == 0) S(0, 1.05f, 0.67f, 0.28f, 0.28f, 0.25f, s_Hair[Tone]); else B(0, 1.19f, 0.6f, 0.12f, 0.01f, 0.12f, Dark, Stuff.Plaster, tex: 0f);
            for (int s = -1; s < 2; s += 2)
            {
                bool off = s > 0;
                C(off ? 0.36f : -0.22f, 0.98f, off ? 0.05f : 0.2f, 0.4f, 0.035f, 0.045f, Skin, Stuff.Plaster, 90f, off ? 24f : 0f, sides: 7, bottom: true);
                if (!Worn || s < 0) C(s * 0.1f, 0.99f, -0.52f, 0.66f, 0.045f, 0.065f, Skin, Stuff.Plaster, 90f, sides: 7, bottom: true);
                S(s * 0.19f, 1.02f, 0.4f, 0.1f, 0.1f, 0.1f, Steel);
            }
        }

        void OpTableTrim()
        {
            foreach (float z in new[] { -0.6f, 0.02f }) if (Form != 1) { B(-0.35f, 0.945f, z, 0.2f, 0.012f, 0.06f, s_Woods[2] * 0.8f, Stuff.Plaster, tex: 0f); B(0.36f, 0.945f, z, 0.2f, 0.012f, 0.06f, s_Woods[2] * 0.8f, Stuff.Plaster, tex: 0f); }
            if (Form != 1) { foreach (float x in new[] { -0.045f, 0.045f }) B(x, 1.178f, 0.56f, 0.04f, 0.012f, 0.03f, Dark, Stuff.Plaster, tex: 0f); for (int k = 0; k < 5; k++) B(0, 1.165f, 0.02f + k * 0.07f, 0.07f, 0.008f, 0.014f, Dark, Stuff.Plaster, tex: 0f); }
            C(0.56f, 0.84f, 0.5f, 0.02f, 0.07f, 0.07f, Steel, rz: 90f, sides: 9, bottom: true); B(0.3f, 0.52f, -0.35f, 0.03f, 0.03f, 0.3f, Iron, Stuff.Plaster, rx: 14f, tex: 0f); Dial(0.15f, 0.79f, -0.61f, 0.05f);
        }

        void Capsule()
        {
            var c = new[] { Steel * 0.85f, new Tint(0.42f, 0.5f, 0.5f), new Tint(0.55f, 0.53f, 0.46f), new Tint(0.4f, 0.42f, 0.46f) }[Tone];
            var water = Worn ? new Tint(0.3f, 0.36f, 0.33f) : Form == 1 ? new Tint(0.5f, 0.62f, 0.4f) : new Tint(0.36f, 0.62f, 0.64f);
            Slab(0, 0.2f, 0, 1.3f, 0.4f, 1.2f, c, Stuff.Metal, 0.05f); C(0, 0.44f, 0.05f, 0.1f, 0.54f, 0.5f, c * 0.8f, sides: 18);
            Slab(0, 2.15f, 0, 1.3f, 0.3f, 1.2f, c, Stuff.Metal, 0.05f); C(0, 1.97f, 0.05f, 0.08f, 0.5f, 0.54f, c * 0.8f, sides: 18, bottom: true);
            C(0, 1.2f, 0.05f, 1.5f, 0.46f, 0.46f, water, Stuff.Plaster, sides: 18, top: water);
            // 유리 너머의 인형 그림자: 머리, 몸, 늘어진 팔다리
            var dim = water * 0.5f;
            float z = -0.418f;
            if (!Worn)
            {
                C(0, 1.55f, z, 0.02f, 0.14f, 0.14f, dim, Stuff.Plaster, rx: 90f, sides: 12, bottom: true); B(0, 1.2f, z, 0.24f, 0.4f, 0.03f, dim, Stuff.Plaster, tex: 0f);
                for (int s = -1; s < 2; s += 2) { B(s * 0.15f, 1.17f, z + 0.02f, 0.06f, 0.4f, 0.03f, dim, Stuff.Plaster, rz: s * 11f, tex: 0f); B(s * 0.07f, 0.82f, z, 0.08f, 0.42f, 0.03f, dim, Stuff.Plaster, rz: s * 3f, tex: 0f); B(s * 0.17f, 1.5f, z + 0.03f, 0.07f, 0.28f, 0.03f, dim, Stuff.Plaster, tex: 0f); }
            }
            else
            {
                // 깨진 유리와 빈 속
                B(0.05f, 1.15f, z, 0.42f, 0.7f, 0.03f, Dark, Stuff.Plaster, rz: 9f, tex: 0f); foreach (float r in new[] { 32f, 84f, 138f }) B(0.05f, 1.2f, z - 0.02f, 0.014f, 0.95f, 0.008f, Glass * 1.9f, Stuff.Plaster, rz: r, tex: 0f);
            }
            foreach (float x in new[] { -0.55f, 0.55f }) { C(x, 1.2f, -0.35f, 1.6f, 0.05f, 0.05f, Steel, sides: 7); for (int k = 0; k < 3; k++) B(x, 0.7f + k * 0.5f, -0.35f, 0.14f, 0.05f, 0.14f, Steel * 0.7f, Stuff.Metal); }
            for (int k = 0; k < 2; k++) B(Worn ? 0.05f : -0.14f, 1f + k * 0.62f, -0.415f, 0.03f, 0.3f, 0.01f, water * 1.5f, Stuff.Plaster, tex: 0f);
            // 쇠테를 두른 것
            if (Form == 2) foreach (float y in new[] { 0.72f, 1.78f }) C(0, y, 0.05f, 0.1f, 0.485f, 0.485f, c * 0.9f, sides: 18, top: c, bottom: true);
            // 계기판: 눈금, 단추, 불
            B(0, 0.24f, -0.605f, 0.9f, 0.22f, 0.02f, c * 0.55f, Stuff.Metal); Dial(-0.3f, 0.24f, -0.62f, 0.075f); Dial(-0.1f, 0.24f, -0.62f, 0.06f);
            for (int k = 0; k < 4; k++) B(0.1f + k * 0.09f, 0.24f, -0.622f, 0.05f, 0.05f, 0.02f, k == 0 ? Red : k == 1 ? Amber : Lamp, Stuff.Plaster, tex: 0f);
            B(0.4f, 2.15f, -0.61f, 0.16f, 0.1f, 0.03f, Worn ? Dark * 2f : new Tint(0.85f, 0.25f, 0.2f), Stuff.Plaster, tex: 0f); B(-0.15f, 2.15f, -0.606f, 0.7f, 0.14f, 0.012f, Amber, Stuff.Plaster, tex: 0f);
            foreach (float x in new[] { -0.38f, 0.38f }) C(x, 2.26f, 0.35f, 0.07f, 0.08f, 0.08f, Iron, sides: 8);
        }

        // ── 공장 ──

        void Machine()
        {
            var c = Worn ? Tint.Mix(s_Machines[Tone], Rust, 0.4f) : s_Machines[Tone];
            B(0, 0.1f, 0, 2f, 0.2f, 1.4f, Iron * 1.3f, Stuff.Concrete);
            if (Form == 0)
            {
                // 선반(깎는 기계): 침대 위에 물림대와 이송대
                B(0, 0.42f, 0.1f, 1.9f, 0.44f, 0.84f, c, Stuff.Metal); B(0, 0.71f, 0.1f, 1.8f, 0.14f, 0.6f, c * 0.8f, Stuff.Metal);
                foreach (float z in new[] { -0.08f, 0.28f }) B(0.25f, 0.8f, z, 1.3f, 0.05f, 0.08f, Steel * 1.15f, Stuff.Metal);
                Slab(-0.66f, 1.08f, 0.1f, 0.56f, 0.62f, 0.78f, c * 1.1f, Stuff.Metal, 0.05f);
                C(-0.32f, 1.06f, 0.1f, 0.14f, 0.22f, 0.22f, Steel, rz: 90f, sides: 14, bottom: true); C(-0.22f, 1.06f, 0.1f, 0.1f, 0.13f, 0.13f, Steel * 0.75f, rz: 90f, sides: 10, bottom: true);
                C(0.2f, 1.06f, 0.1f, 0.78f, 0.055f, 0.055f, Worn ? Rust : Steel * 1.25f, rz: 90f);
                B(0.76f, 0.97f, 0.1f, 0.3f, 0.3f, 0.4f, c * 0.85f, Stuff.Metal); C(0.72f, 1.1f, 0.1f, 0.32f, 0.1f, 0.1f, c, rz: 90f, sides: 9, bottom: true);
                B(0.2f, 0.86f, 0.05f, 0.36f, 0.1f, 0.86f, Steel * 0.8f, Stuff.Metal); B(0.2f, 0.97f, -0.12f, 0.16f, 0.14f, 0.16f, Iron, Stuff.Metal);
                return;
            }
            if (Form == 1)
            {
                // 제어 상자와 펌프
                Slab(-0.45f, 0.72f, 0.15f, 1f, 1.04f, 0.95f, c, Stuff.Metal, 0.04f); B(-0.45f, 1.33f, 0.07f, 0.9f, 0.13f, 0.7f, c * 0.8f, Stuff.Metal, rx: -14f);
                B(-0.45f, 0.95f, -0.335f, 0.84f, 0.4f, 0.02f, c * 0.6f, Stuff.Metal);
                C(0.55f, 0.6f, 0.1f, 0.84f, 0.33f, 0.33f, c * 0.85f, rx: 90f, sides: 14, bottom: true); foreach (float z in new[] { -0.2f, 0.1f, 0.4f }) C(0.55f, 0.6f, z, 0.06f, 0.37f, 0.37f, Iron, rx: 90f, sides: 14, bottom: true);
                foreach (float z in new[] { -0.15f, 0.35f }) B(0.55f, 0.28f, z, 0.5f, 0.18f, 0.12f, Iron, Stuff.Metal);
                C(0.55f, 1.14f, 0.25f, 0.56f, 0.08f, 0.08f, Steel * 0.8f); C(0.25f, 1.4f, 0.25f, 0.7f, 0.07f, 0.07f, Steel * 0.8f, rz: 90f, bottom: true); S(0.55f, 1.4f, 0.25f, 0.2f, 0.2f, 0.2f, Steel * 0.75f, Stuff.Metal);
                C(0.55f, 1.16f, 0.1f, 0.03f, 0.14f, 0.14f, Red, rx: 90f, sides: 12, bottom: true);
                return;
            }
            // 구멍 뚫는 기계: 기둥, 머리, 받침
            B(0, 0.36f, 0.1f, 1.8f, 0.34f, 1f, c * 0.9f, Stuff.Metal); B(-0.1f, 0.58f, -0.05f, 1.5f, 0.1f, 0.96f, Steel, Stuff.Metal);
            C(0.1f, 0.98f, 0.42f, 0.8f, 0.14f, 0.14f, Steel * 0.85f, sides: 12); Slab(0.02f, 1.28f, 0.1f, 0.62f, 0.4f, 0.96f, c, Stuff.Metal, 0.06f);
            C(0.02f, 1.02f, -0.16f, 0.2f, 0.07f, 0.1f, Iron, sides: 10, bottom: true); C(0.02f, 0.82f, -0.16f, 0.24f, 0.016f, 0.026f, Steel * 1.3f, sides: 6);
            B(0.02f, 0.67f, -0.16f, 0.34f, 0.08f, 0.26f, Iron * 1.2f, Stuff.Metal); B(-0.62f, 0.95f, 0.3f, 0.42f, 0.66f, 0.34f, c * 0.8f, Stuff.Metal); B(0.66f, 0.76f, 0.2f, 0.4f, 0.26f, 0.5f, Card * 0.8f);
            for (int k = 0; k < 3; k++) B(0.37f, 1.2f, -0.05f, 0.02f, 0.42f, 0.025f, Steel, Stuff.Metal, rx: k * 60f + 15f);
        }

        void MachineTrim()
        {
            if (Form == 0)
            {
                Dial(-0.78f, 1.22f, -0.3f, 0.07f); Dial(-0.56f, 1.22f, -0.3f, 0.07f); for (int k = 0; k < 4; k++) C(-0.84f + k * 0.11f, 1f, -0.3f, 0.03f, 0.03f, 0.03f, k == 0 ? Red : k == 1 ? Lamp : Iron, rx: 90f, sides: 7, bottom: true);
                C(0.2f, 0.72f, -0.345f, 0.04f, 0.12f, 0.12f, Iron, rx: 90f, sides: 12, bottom: true); C(0.29f, 0.72f, -0.39f, 0.06f, 0.015f, 0.015f, Steel, rx: 90f, sides: 5, bottom: true); B(0.25f, 0.42f, -0.325f, 0.9f, 0.16f, 0.01f, Amber, Stuff.Plaster, tex: 0f);
                // 깎인 쇳밥
                for (int k = 0; k < 6; k++) B(Rnd(-0.2f, 0.7f), 0.215f, Rnd(-0.6f, -0.4f), 0.07f, 0.02f, 0.02f, Steel * 1.3f, Stuff.Plaster, ry: Rnd(0f, 180f), tex: 0f);
                return;
            }
            if (Form == 1)
            {
                for (int k = 0; k < 3; k++) Dial(-0.74f + k * 0.29f, 1.03f, -0.355f, 0.095f);
                for (int k = 0; k < 6; k++) B(-0.77f + k * 0.13f, 0.84f, -0.355f, 0.055f, 0.055f, 0.025f, k == 0 ? Red : k == 1 ? Amber : k == 2 ? Lamp : Iron * 1.6f, Stuff.Plaster, tex: 0f);
                B(-0.45f, 0.5f, -0.33f, 0.7f, 0.2f, 0.012f, Amber, Stuff.Plaster, tex: 0f); for (int k = 0; k < 4; k++) B(-0.72f + k * 0.18f, 0.5f, -0.338f, 0.05f, 0.2f, 0.004f, Dark, Stuff.Plaster, rz: 30f, tex: 0f);
                B(-0.2f, 1.43f, -0.06f, 0.03f, 0.12f, 0.03f, Steel, Stuff.Plaster, rx: -30f, tex: 0f); S(-0.2f, 1.48f, -0.09f, 0.05f, 0.05f, 0.05f, Red);
                return;
            }
            Dial(-0.62f, 1.12f, 0.11f, 0.09f); for (int k = 0; k < 3; k++) B(-0.73f + k * 0.11f, 0.92f, 0.118f, 0.055f, 0.055f, 0.03f, k == 0 ? Red : k == 1 ? Lamp : Amber, Stuff.Plaster, tex: 0f);
            B(0.02f, 1.34f, -0.385f, 0.4f, 0.1f, 0.012f, Amber, Stuff.Plaster, tex: 0f); for (int k = 0; k < 5; k++) S(0.55f + k % 3 * 0.1f, 0.9f, 0.08f + k / 3 * 0.2f, 0.1f, 0.08f, 0.1f, k % 2 == 0 ? Skin : Steel);
            for (int k = 0; k < 5; k++) B(-0.6f + k * 0.11f, 0.633f, -0.5f, 0.05f, 0.006f, 0.04f, Steel * 1.3f, Stuff.Plaster, ry: k * 40f, tex: 0f);
        }

        void Press()
        {
            var c = Worn ? Tint.Mix(s_Machines[Tone], Rust, 0.35f) : s_Machines[Tone] * 0.92f;
            Slab(0, 0.45f, 0, 2.2f, 0.9f, 1.8f, c, Stuff.Metal, 0.05f); Slab(0, 2.05f, 0, 2.2f, 0.5f, 1.4f, c, Stuff.Metal, 0.06f);
            foreach (float x in new[] { -0.9f, 0.9f }) { B(x, 1.35f, 0, 0.35f, 0.92f, 1.2f, c * 0.85f, Stuff.Metal); foreach (float z in new[] { -0.45f, 0.45f }) C(x * 0.72f, 1.35f, z, 0.92f, 0.05f, 0.05f, Steel * 1.2f); }
            // 누름쇠와 거푸집, 찍다 만 인형 얼굴
            float ram = Form == 1 ? 1.32f : 1.5f;
            C(0, 1.72f, 0, 0.3f, 0.14f, 0.14f, Steel * 1.2f, sides: 10); B(0, ram, 0, 1f, 0.24f, 0.86f, Steel * 0.85f, Stuff.Metal); B(0, 0.94f, 0, 1.1f, 0.1f, 1f, Steel * 0.75f, Stuff.Metal);
            if (Form == 1) B(0, 1.09f, 0, 0.8f, 0.2f, 0.7f, Iron * 1.3f, Stuff.Metal); else for (int k = 0; k < 4; k++) S(-0.22f + k % 2 * 0.44f, 1f, -0.2f + k / 2 * 0.4f, 0.26f, 0.14f, 0.3f, Skin);
            foreach (float o in new[] { -1f, 1f })
            {
                // 노랑과 검정 경고 띠, 눈금판, 단추
                B(0, 2.02f, o * 0.708f, 1.3f, 0.16f, 0.02f, Amber, Stuff.Plaster, tex: 0f); for (int k = 0; k < 5; k++) B(-0.52f + k * 0.26f, 2.02f, o * 0.72f, 0.07f, 0.16f, 0.006f, Dark, Stuff.Plaster, rz: 28f, tex: 0f);
                B(0, 0.5f, o * 0.905f, 1.6f, 0.5f, 0.02f, c * 0.75f, Stuff.Metal);
            }
            B(0.72f, 0.72f, -0.91f, 0.42f, 0.34f, 0.08f, Iron, Stuff.Metal); Dial(0.62f, 0.79f, -0.945f, 0.07f); for (int k = 0; k < 4; k++) B(0.6f + k % 2 * 0.1f, 0.67f - k / 2 * 0.07f, -0.95f, 0.05f, 0.045f, 0.03f, k == 0 ? Red : k == 1 ? Lamp : Steel, Stuff.Plaster, tex: 0f); B(0.82f, 0.74f, -0.94f, 0.04f, 0.16f, 0.04f, Red, Stuff.Metal, rx: -20f);
            // 옆의 도는 바퀴와 위의 기름통
            C(1.11f, 1.35f, 0.1f, 0.05f, 0.34f, 0.34f, Iron, rz: 90f, sides: 14, bottom: true); C(1.12f, 1.35f, 0.1f, 0.06f, 0.1f, 0.1f, Steel, rz: 90f, sides: 9, bottom: true);
            // 셋째 짜임은 기름통 대신 반죽을 붓는 깔때기
            if (Form == 2) C(-0.5f, 2.42f, 0.1f, 0.3f, 0.14f, 0.34f, Steel * 0.9f, sides: 12, top: Skin * 0.9f); else C(-0.5f, 2.38f, 0.2f, 0.18f, 0.2f, 0.2f, Steel * 0.8f, sides: 12); B(0.4f, 2.35f, 0.1f, 0.5f, 0.1f, 0.7f, c * 0.7f, Stuff.Metal);
            C(-0.5f, 2.3f, -0.35f, 0.5f, 0.035f, 0.035f, new Tint(0.6f, 0.4f, 0.22f), rx: 90f, sides: 6);
        }

        void Conveyor()
        {
            var side = Worn ? Tint.Mix(Amber, Rust, 0.5f) : Tone % 2 == 0 ? Amber * 0.95f : s_Machines[Tone];
            bool roll = Form == 1;
            if (roll) for (int k = 0; k < 20; k++) { if (Worn && k % 7 == 3) continue; C(-2.85f + k * 0.3f, 0.81f, 0, 0.74f, 0.04f, 0.04f, Steel * 1.1f, rx: 90f, sides: 7); }
            else { B(0, 0.78f, 0, 5.8f, 0.14f, 0.72f, Dark * 1.7f, Stuff.Plaster, tex: 0.2f); foreach (float x in new[] { -2.9f, 2.9f }) C(x, 0.78f, 0, 0.72f, 0.075f, 0.075f, Steel, rx: 90f, sides: 9); }
            foreach (float z in new[] { -0.405f, 0.405f }) { B(0, 0.8f, z, 6f, 0.16f, 0.06f, side, Stuff.Metal); B(0, 0.26f, z * 0.9f, 5.5f, 0.05f, 0.05f, Steel * 0.6f, Stuff.Metal); }
            for (int k = 0; k < 4; k++) { float x = -2.7f + k * 1.8f; foreach (float z in new[] { -0.36f, 0.36f }) B(x, 0.36f, z, 0.08f, 0.72f, 0.07f, Steel * 0.6f, Stuff.Metal); B(x, 0.6f, 0, 0.06f, 0.06f, 0.7f, Steel * 0.55f, Stuff.Metal); }
            C(2.2f, 0.52f, 0, 0.5f, 0.15f, 0.15f, s_Machines[(Tone + 1) % 4], rx: 90f, sides: 10, bottom: true);
            // 만들다 만 인형: 몸통, 머리, 팔
            for (float x = -2.3f; x < 2.7f; x += 1.1f)
            {
                int what = m_R.Next(100);
                float z = Rnd(-0.1f, 0.1f);
                if (what < (Worn ? 55 : 30)) continue;
                if (what < 62) { S(x, 0.97f, z, 0.25f, 0.26f, 0.25f, Skin); foreach (float q in new[] { -0.05f, 0.05f }) B(x + q, 0.98f, z - 0.118f, 0.035f, 0.045f, 0.012f, Dark, Stuff.Plaster, tex: 0f); }
                else if (what < 84) { float a = Rnd(-30f, 30f); C(x, 0.96f, z, 0.42f, 0.1f, 0.14f, Skin, Stuff.Plaster, 90f, 90f + a, sides: 9, bottom: true); }
                else for (int q = 0; q < 2; q++) C(x + q * 0.12f, 0.89f, z, 0.36f, 0.035f, 0.045f, Skin, Stuff.Plaster, 90f, Rnd(-20f, 20f), sides: 6, bottom: true);
            }
        }

        void ConveyorTrim()
        {
            for (int k = 0; k < 12; k++) C(-2.75f + k * 0.5f, 0.8f, -0.438f, 0.012f, 0.025f, 0.025f, Iron, rx: 90f, sides: 6, bottom: true);
            if (Form != 1) for (int k = 0; k < 11; k++) B(-2.7f + k * 0.54f, 0.852f, 0, 0.02f, 0.006f, 0.7f, Dark * 3f, Stuff.Plaster, tex: 0f);
            B(1.5f, 0.66f, -0.45f, 0.3f, 0.2f, 0.06f, Iron, Stuff.Plaster, tex: 0f); for (int k = 0; k < 3; k++) B(1.42f + k * 0.08f, 0.68f, -0.485f, 0.045f, 0.045f, 0.02f, k == 0 ? Red : k == 1 ? Lamp : Amber, Stuff.Plaster, tex: 0f);
        }
    }
}
