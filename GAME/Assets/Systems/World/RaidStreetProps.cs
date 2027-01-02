using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 길가 물건의 모습: 벤치, 울타리와 담, 방호벽, 모래주머니, 철조망, 드럼통, 나무 상자, 깔판, 쓰레기통, 표지판, 가로등, 발전기, 전기함, 천막.
    /// 겉모습뿐이다: 자리·충돌체·윗면의 높이는 부르는 쪽(RaidProps·RaidPlan)이 예전 그대로 놓고, 모양과 빛깔은 놓인 자리로 정해 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Color s_Ink = new Color(0.11f, 0.11f, 0.12f), s_Rot = new Color(0.4f, 0.23f, 0.13f), s_Ash = new Color(0.55f, 0.52f, 0.47f);

        static Vector2[] Pro(params float[] v)
        {
            var l = new Vector2[v.Length / 2];
            for (int i = 0; i < l.Length; i++) l[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return l;
        }

        static bool Wild(MapLayout z) => z == MapLayout.Woods || z == MapLayout.Marsh;
        static bool Yard(MapLayout z) => z == MapLayout.Factory || z == MapLayout.Port || z == MapLayout.Snow;

        StreetPen Pen(Fr f) => new StreetPen(m_Kit, f.P, f.R);

        // ── 거푸집 물건 (RaidPlan.Molds.cs 의 Shape 가 먼저 묻는다) ─────────────────────────────

        /// <summary>새 모습이 있는 물건이면 그리고 참을 돌려준다.</summary>
        static bool StreetShape(Mold m, PlanProp kind)
        {
            switch (kind)
            {
                case PlanProp.PalletStack: case PlanProp.Sandbags: case PlanProp.BarbedWire: case PlanProp.PicketFence: case PlanProp.WireFence: case PlanProp.Dumpster:
                case PlanProp.RoadSign: case PlanProp.Mailbox: case PlanProp.Hydrant: case PlanProp.PowerBox: case PlanProp.Generator: case PlanProp.CableReel: case PlanProp.TrafficLight: break;
                default: return false;
            }
            var p = m.Kit != null ? new StreetPen(m.Kit, m.F.P, m.F.R) : new StreetPen(m.Parts, (int)kind * 8 + m.V);
            switch (kind)
            {
                case PlanProp.PalletStack: PalletPile(p); break;
                case PlanProp.Sandbags: BagWall(p, m.Zone, m.V); break;
                case PlanProp.BarbedWire: WireCoil(p, m.Zone); break;
                case PlanProp.PicketFence: Pickets(p, 3.95f, m.V, m.V < 2 ? Rgb(0.78f, 0.76f, 0.7f) : m.V == 2 ? Rgb(0.5f, 0.4f, 0.3f) : Rgb(0.46f, 0.43f, 0.39f), 0f, 0f); break;
                case PlanProp.WireFence: Mesh(p, 3.9f, m.Zone); break;
                case PlanProp.Dumpster: Dumpster(p); break;
                case PlanProp.RoadSign: RoadSign(p, m.V); break;
                case PlanProp.Mailbox: Mailbox(p); break;
                case PlanProp.Hydrant: Hydrant(p); break;
                case PlanProp.PowerBox: PowerBox(p, m.V); break;
                case PlanProp.Generator: Generator(p); break;
                case PlanProp.CableReel: CableReel(p); break;
                case PlanProp.TrafficLight: TrafficLight(p); break;
            }
            return true;
        }

        static readonly Color[] s_Planks = { new Color(0.62f, 0.49f, 0.34f), new Color(0.54f, 0.47f, 0.38f), new Color(0.5f, 0.47f, 0.42f), new Color(0.66f, 0.54f, 0.38f) };

        /// <summary>깔판 한 장: 높이 0.135m. full 이 아니면 위의 깔판에 가려 보이지 않는 안쪽 널은 만들지 않는다.</summary>
        static void PalletShape(StreetPen p, Vector3 at, float yaw, Color wood, bool full, float w = 1.1f, float d = 1.2f)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            void B(float x, float y, float z, float a, float h, float c, Color col) { var q = at + r * new Vector3(x, y, z); p.Box(q.x, q.y, q.z, a, h, c, col, Surf.Wood, 0, yaw); }
            for (int i = 0; i < 3; i++) B((i - 1) * (w * 0.5f - 0.06f), 0.055f, 0, 0.1f, 0.11f, d, wood * 0.72f);
            if (!full) { foreach (float z in new[] { -1f, 1f }) B(0, 0.12f, z * (d * 0.5f - 0.05f), w, 0.03f, 0.11f, wood); return; }
            int gone = p.Roll(0.35f) ? (int)p.Next(1, 6) : -1;
            for (int i = 0; i < 7; i++)
            {
                float z = (i - 3) * (d - 0.13f) / 6f, tone = p.Next(0.86f, 1.12f);
                if (i != gone) { B(0, 0.12f, z, w, 0.03f, 0.13f, wood * tone); continue; }
                // 부러진 널: 한쪽 토막만 남았다
                B(-w * 0.3f, 0.12f, z, w * 0.4f, 0.03f, 0.13f, wood * tone);
            }
        }

        static void PalletPile(StreetPen p)
        {
            var wood = p.Pick(s_Planks);
            bool messy = p.Roll(0.4f);
            for (int lv = 0; lv < 6; lv++)
            {
                var col = wood * p.Next(0.88f, 1.1f);
                // 빌려 쓰는 푸른 깔판이 드문드문 섞인다
                if (p.Roll(0.1f)) col = Rgb(0.28f, 0.42f, 0.56f);
                PalletShape(p, new Vector3(messy ? p.Next(-0.05f, 0.05f) : 0f, 0.155f * lv, messy ? p.Next(-0.05f, 0.05f) : 0f), p.Next(-1f, 1f) * (messy ? 7f : 2f), col, lv == 5);
            }
        }

        static readonly Color[] s_BagsSnow = { new Color(0.62f, 0.62f, 0.58f), new Color(0.55f, 0.56f, 0.52f) }, s_BagsWild = { new Color(0.45f, 0.45f, 0.31f), new Color(0.52f, 0.47f, 0.33f) },
            s_BagsTown = { new Color(0.62f, 0.54f, 0.39f), new Color(0.56f, 0.5f, 0.38f), new Color(0.6f, 0.58f, 0.5f) };

        static void BagWall(StreetPen p, MapLayout zone, int v)
        {
            var bags = zone == MapLayout.Snow ? s_BagsSnow : Wild(zone) ? s_BagsWild : s_BagsTown;
            var c = bags[v % bags.Length];
            Color Tone() => c * p.Next(0.84f, 1.12f);
            void Bag(float x, float y, float z, float len, float deep, float yaw) => p.Sack(new Vector3(x, y, z), new Vector3(len, 0.29f, deep), Quaternion.Euler(p.Next(-4f, 4f), yaw + p.Next(-5f, 5f), p.Next(-3f, 3f)), Tone());
            // 아래 두 켜는 두껍게, 위로 갈수록 얇게: 가로로 누인 줄과 세로로 박은 줄이 번갈아 물린다
            for (int k = 0; k < 6; k++) Bag(-1.08f + k * 0.432f, 0.14f, 0, 0.82f, 0.47f, 90f);
            for (int k = 0; k < 4; k++) foreach (float z in new[] { -0.19f, 0.19f }) Bag(-0.95f + k * 0.635f, 0.38f, z, 0.68f, 0.42f, 0f);
            for (int k = 0; k < 5; k++) Bag(-0.98f + k * 0.49f, 0.62f, 0, 0.66f, 0.5f, 90f);
            int slid = p.Roll(0.4f) ? (int)p.Next(0, 4) : -1;
            for (int k = 0; k < 4; k++)
                if (k != slid) Bag(-0.93f + k * 0.62f, 0.855f, p.Next(-0.03f, 0.03f), 0.66f, 0.42f, 0f);
                else Bag(-0.93f + k * 0.62f, 0.83f, 0.2f, 0.64f, 0.4f, 24f);
        }

        static void WireCoil(StreetPen p, MapLayout zone)
        {
            bool steel = Yard(zone) || zone == MapLayout.Downtown;
            Color post = steel ? s_Rusty * 1.05f : s_Timber * 0.85f, wire = Color.Lerp(Rgb(0.5f, 0.5f, 0.5f), s_Rot, p.Next(0.1f, 0.55f));
            foreach (float x in new[] { -1.4f, 0f, 1.4f })
            {
                float a = p.Next(-4f, 4f);
                foreach (float s in new[] { -1f, 1f }) p.Box(x, 0.45f, 0, 0.07f, 1.1f, 0.07f, post * (s < 0 ? 0.92f : 1f), steel ? Surf.Metal : Surf.Wood, s * 38f + a);
            }
            p.Rod(new Vector3(-1.48f, 0.46f, 0), new Vector3(1.48f, 0.46f, 0), 0.03f, post, steel ? Surf.Metal : Surf.Wood);
            // 둥글게 감긴 철사: 끊기지 않고 나아가는 나선. 감긴 굵기가 들쭉날쭉하다
            const int Turns = 11, Steps = 10;
            var prev = Vector3.zero;
            for (int i = 0; i <= Turns * Steps; i++)
            {
                float a = i * Mathf.PI * 2f / Steps, r = 0.39f + 0.04f * Mathf.Sin(i * 0.37f);
                var q = new Vector3(-1.45f + 2.9f * i / (Turns * Steps) + 0.05f * Mathf.Sin(a), 0.46f + Mathf.Sin(a) * r, Mathf.Cos(a) * r);
                if (i > 0)
                {
                    var n = new Vector3(0, Mathf.Sin(a - 0.4f), Mathf.Cos(a - 0.4f));
                    p.Band(prev, q, 0.022f, n, wire);
                    // 가시
                    if (i % 3 == 0) p.Band(q - new Vector3(0.07f, 0.02f, 0), q + new Vector3(0.07f, 0.02f, 0), 0.02f, n, wire * 1.25f);
                }
                prev = q;
            }
        }

        /// <summary>
        /// 울짱 한 토막 (가운데 원점, x 쪽으로 len). look: 0 흰 뾰족 널, 1 흰 평평 널, 2 갈색 뾰족 널, 3 빛바랜 널빤지 담.
        /// gap 이 0 보다 크면 broken 둘레의 널이 떨어져 나갔다.
        /// </summary>
        static void Pickets(StreetPen p, float len, int look, Color c, float broken, float gap)
        {
            int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.95f) + 1);
            for (int i = 0; i < posts; i++)
            {
                float x = -len * 0.5f + len * i / (posts - 1), lean = gap > 0f && p.Roll(0.3f) ? p.Next(-10f, 10f) : 0f;
                p.Ease(x * (1f - 0.03f / len), 0.58f, 0, 0.12f, 1.16f, 0.12f, 0.035f, c * 0.84f, Surf.Wood, 0, 0, lean);
            }
            foreach (float y in new[] { 0.32f, 0.84f })
            {
                if (gap <= 0f) { p.Box(0, y, 0.05f, len, 0.08f, 0.04f, c * 0.9f, Surf.Wood); continue; }
                float a = broken - gap + len * 0.5f, b = len * 0.5f - broken - gap;
                if (a > 0.1f) p.Box(-len * 0.5f + a * 0.5f, y, 0.05f, a, 0.08f, 0.04f, c * 0.9f, Surf.Wood);
                if (b > 0.1f) p.Box(len * 0.5f - b * 0.5f, y - (y > 0.5f ? 0.06f : 0f), 0.05f, b, 0.08f, 0.04f, c * 0.9f, Surf.Wood, 0, 0, y > 0.5f ? -p.Next(0f, 7f) : 0f);
            }
            bool board = look == 3;
            float step = board ? 0.2f : 0.232f, wide = board ? 0.18f : 0.135f;
            int n = Mathf.FloorToInt((len - 0.2f) / step) + 1;
            for (int k = 0; k < n; k++)
            {
                float x = (k - (n - 1) * 0.5f) * step, tone = p.Next(0.88f, 1.08f), roll = p.Next();
                if (gap > 0f && Mathf.Abs(x - broken) < gap || roll < 0.045f) continue;
                float h = (board ? p.Next(0.98f, 1.1f) : 1.08f) * (roll > 0.96f ? 0.55f : 1f), lean = roll < 0.11f ? p.Next(-9f, 9f) : 0f;
                p.Picket(x, 0.035f, 0.085f, wide, h, 0.025f, look % 2 == 0 && roll <= 0.96f ? 0.1f : 0f, lean, c * tone);
            }
        }

        /// <summary>마름모꼴로 엮은 철망 한 토막.</summary>
        static void Mesh(StreetPen p, float len, MapLayout zone)
        {
            var steel = zone == MapLayout.Residential || Wild(zone) ? Rgb(0.36f, 0.45f, 0.38f) : Rgb(0.5f, 0.52f, 0.52f);
            float rust = p.Next(0f, 0.35f);
            Color c = Color.Lerp(steel, s_Rot, rust * 0.5f), net = Color.Lerp(steel * 1.05f, s_Rot, rust);
            float half = len * 0.5f, roll = p.Next(), hole = roll < 0.3f ? p.Next(-half * 0.6f, half * 0.6f) : 99f;
            const float Low = 0.06f, Top = 1.6f;
            foreach (float x in new[] { -half, 0f, half }) p.Post(x, 0, 0, 1.68f, 0.042f, 0.036f, c * 0.92f, Surf.Metal, 6);
            p.Rod(new Vector3(-half, Top, 0), new Vector3(half, Top, 0), 0.026f, c);
            p.Rod(new Vector3(-half, Low, 0), new Vector3(half, Low, 0), 0.014f, c, Surf.Metal, 4);
            // 철사는 위아래 끝이 정해진 빗금: 토막의 끝에서 잘린다
            const float Step = 0.21f, Rise = Top - Low;
            var n = Vector3.back;
            for (float s = -half - Rise; s < half; s += Step)
                foreach (float e in new[] { 1f, -1f })
                {
                    float a = Mathf.Max(-half, s), b = Mathf.Min(half, s + Rise);
                    if (b - a < 0.05f) continue;
                    float ya = a - s, yb = b - s;
                    // 뚫린 구멍: 지나는 철사는 구멍 앞에서 끊긴다
                    float there = e * hole, mid = Mathf.Clamp((there - s + 0.5f) * 0.5f, ya, yb), dx = s + mid - there, dy = mid - 0.5f;
                    bool cut = hole < 50f && dx * dx + dy * dy < 0.2f;
                    Vector3 At(float y) => new Vector3(e > 0f ? s + y : -(s + y), Low + y, 0);
                    if (!cut) p.Band(At(ya), At(yb), 0.016f, n, net);
                    else
                    {
                        float r = Mathf.Sqrt(Mathf.Max(0f, 0.2f - dx * dx - dy * dy)) * 0.7f;
                        if (mid - r > ya) p.Band(At(ya), At(mid - r), 0.016f, n, net);
                        if (mid + r < yb) p.Band(At(mid + r), At(yb), 0.016f, n, net);
                    }
                }
            if (roll > 0.86f)
            {
                // 출입 금지 딱지
                var board = roll > 0.93f ? Rgb(0.78f, 0.63f, 0.2f) : Rgb(0.84f, 0.83f, 0.78f);
                foreach (float z in new[] { -1f, 1f })
                {
                    var f = new Vector3(0, 0, z);
                    p.Mark(half * 0.5f, 1.08f, z * 0.02f, 0.68f, 0.46f, f, board, Surf.Plaster, 2f);
                    p.Mark(half * 0.5f, 1.2f, z * 0.026f, 0.56f, 0.1f, f, Rgb(0.66f, 0.17f, 0.14f), Surf.Plaster, 2f);
                    p.Mark(half * 0.5f, 1.02f, z * 0.026f, 0.46f, 0.05f, f, s_Ink, Surf.Plaster, 2f); p.Mark(half * 0.47f, 0.94f, z * 0.026f, 0.38f, 0.04f, f, s_Ink, Surf.Plaster, 2f);
                }
            }
        }

        static void Dumpster(StreetPen p)
        {
            var c = p.Pick(new[] { Rgb(0.2f, 0.37f, 0.28f), Rgb(0.23f, 0.34f, 0.46f), Rgb(0.44f, 0.36f, 0.25f), Rgb(0.4f, 0.22f, 0.19f) });
            p.Taper(0, 0.6f, 0, 1.92f, 0.94f, 0.98f, 1.1f, 1.18f, c);
            foreach (float z in new[] { -1f, 1f })
                foreach (float x in new[] { -0.68f, 0f, 0.68f }) p.Box(x, 0.58f, z * 0.55f, 0.09f, 0.84f, 0.07f, c * 0.82f, Surf.Metal, z * 5.5f);
            // 지게발 주머니와 테두리
            foreach (float x in new[] { -1f, 1f }) p.Box(x * 1.06f, 0.72f, 0, 0.14f, 0.16f, 0.9f, c * 0.7f);
            foreach (float z in new[] { -1f, 1f }) p.Ease(0, 1.08f, z * 0.58f, 2.2f, 0.09f, 0.1f, 0.03f, c * 0.86f);
            foreach (float x in new[] { -1f, 1f }) p.Ease(x * 1.06f, 1.08f, 0, 0.1f, 0.09f, 1.06f, 0.03f, c * 0.86f);
            p.Mark(0, 1.065f, 0, 2.05f, 1.08f, Vector3.up, Rgb(0.07f, 0.07f, 0.07f), Surf.Metal);
            var lid = Rgb(0.19f, 0.2f, 0.2f);
            bool open = p.Roll(0.55f);
            p.Rod(new Vector3(-1.05f, 1.17f, 0.6f), new Vector3(1.05f, 1.17f, 0.6f), 0.025f, s_Iron);
            void Lid(float x, float tip)
            {
                p.Ease(x, 1.17f + Mathf.Sin(tip * Mathf.Deg2Rad) * 0.57f, 0.6f - Mathf.Cos(tip * Mathf.Deg2Rad) * 0.57f, 1.02f, 0.05f, 1.15f, 0.02f, lid, Surf.Plaster, tip);
                if (tip < 20f) foreach (float s in new[] { -0.25f, 0.25f }) p.Box(x + s, 1.2f + Mathf.Sin(tip * Mathf.Deg2Rad) * 0.57f, 0.03f, 0.08f, 0.03f, 0.95f, lid * 1.3f, Surf.Plaster, tip);
            }
            Lid(-0.53f, p.Next(0f, 4f));
            if (!open) Lid(0.53f, 0f);
            else
            {
                Lid(0.53f, 104f);
                var bag = Rgb(0.13f, 0.13f, 0.15f);
                p.Sack(new Vector3(0.38f, 1.1f, -0.12f), new Vector3(0.66f, 0.42f, 0.55f), Quaternion.Euler(0, p.Next(0, 90), 0), bag, Surf.Plaster, 0.2f);
                p.Sack(new Vector3(0.72f, 1.1f, 0.18f), new Vector3(0.5f, 0.36f, 0.45f), Quaternion.Euler(0, p.Next(0, 90), 0), p.Roll(0.5f) ? Rgb(0.72f, 0.72f, 0.68f) : bag * 1.6f, Surf.Plaster, 0.2f);
            }
            foreach (float x in new[] { -0.8f, 0.8f }) foreach (float z in new[] { -0.4f, 0.4f }) p.Turned(x - 0.04f, 0.09f, z, Pro(0.09f, 0f, 0.09f, 0.08f), 7, Rubber, Surf.Metal, s_Iron, Quaternion.Euler(0, 0, -90));
            // 흘러내린 녹, 벗겨진 칠, 표시
            foreach (float z in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, z);
                p.Blot(p.Next(-0.8f, 0.8f), 0.3f, z * 0.545f, p.Next(0.25f, 0.5f), 0.3f, n, Color.Lerp(c, s_Rot, 0.8f));
                p.Mark(-0.34f, 0.72f, z * 0.585f, 0.34f, 0.26f, n, Rgb(0.8f, 0.79f, 0.72f)); p.Mark(-0.34f, 0.72f, z * 0.59f, 0.22f, 0.05f, n, c * 0.7f);
            }
        }

        static readonly Color s_Pane = new Color(0.9f, 0.9f, 0.87f);

        static void RoadSign(StreetPen p, int v)
        {
            var steel = s_Steel;
            p.Turned(0, 0, 0, Pro(0.13f, 0f, 0.13f, 0.03f, 0.05f, 0.05f, 0.045f, 2.42f), 7, steel, Surf.Metal, steel);
            foreach (float y in new[] { 2.02f, 2.36f }) p.Box(0, y, -0.03f, 0.14f, 0.035f, 0.06f, s_Iron);
            Vector3 f = Vector3.back, b = Vector3.forward;
            var back = Rgb(0.58f, 0.6f, 0.6f);
            const float Y = 2.2f, Z = -0.065f;
            switch (v)
            {
                case 0: // 멈춤
                    p.Disc(0, Y, Z, 0.4f, 8, f, s_Pane); p.Disc(0, Y, Z - 0.006f, 0.365f, 8, f, Rgb(0.68f, 0.15f, 0.13f)); p.Disc(0, Y, Z + 0.004f, 0.4f, 8, b, back, Surf.Metal);
                    p.Mark(-0.1f, Y, Z - 0.012f, 0.06f, 0.26f, f, s_Pane); p.Mark(0.1f, Y, Z - 0.012f, 0.06f, 0.26f, f, s_Pane); p.Mark(0, Y, Z - 0.012f, 0.2f, 0.06f, f, s_Pane);
                    break;
                case 2: // 위험
                    p.Mark(0, Y, Z, 0.62f, 0.62f, f, s_Ink, Surf.Plaster, 45f); p.Mark(0, Y, Z - 0.006f, 0.55f, 0.55f, f, Rgb(0.82f, 0.64f, 0.16f), Surf.Plaster, 45f); p.Mark(0, Y, Z + 0.004f, 0.62f, 0.62f, b, back, Surf.Metal, 45f);
                    p.Mark(0, Y + 0.06f, Z - 0.012f, 0.08f, 0.26f, f, s_Ink); p.Disc(0, Y - 0.15f, Z - 0.012f, 0.045f, 6, f, s_Ink);
                    break;
                case 1: // 속도
                    p.Disc(0, Y, Z, 0.38f, 14, f, Rgb(0.7f, 0.16f, 0.14f)); p.Disc(0, Y, Z - 0.006f, 0.3f, 14, f, s_Pane); p.Disc(0, Y, Z + 0.004f, 0.38f, 14, b, back, Surf.Metal);
                    foreach (float y in new[] { 0.1f, 0f, -0.1f }) p.Mark(-0.1f, Y + y, Z - 0.012f, 0.13f, 0.035f, f, s_Ink);
                    foreach (float x in new[] { -0.05f, 0.055f, 0.155f }) p.Mark(x, Y, Z - 0.012f, 0.035f, 0.23f, f, s_Ink);
                    foreach (float y in new[] { 0.1f, -0.1f }) p.Mark(0.105f, Y + y, Z - 0.012f, 0.1f, 0.035f, f, s_Ink);
                    p.Mark(0, 1.68f, Z, 0.5f, 0.2f, f, s_Pane); p.Mark(0, 1.68f, Z - 0.006f, 0.36f, 0.05f, f, s_Ink); p.Mark(0, 1.68f, Z + 0.004f, 0.5f, 0.2f, b, back, Surf.Metal);
                    break;
                default: // 길 안내: 위아래 두 장
                    for (int k = 0; k < 2; k++)
                    {
                        float y = 2.3f - k * 0.34f, w = 1.05f - k * 0.2f, x = k == 0 ? 0.08f : -0.06f, turn = k == 1 ? -4f : 0f;
                        p.Mark(x, y, Z, w, 0.3f, f, s_Pane, Surf.Plaster, turn); p.Mark(x, y, Z - 0.006f, w - 0.05f, 0.25f, f, k == 0 ? Rgb(0.2f, 0.42f, 0.3f) : Rgb(0.2f, 0.35f, 0.56f), Surf.Plaster, turn);
                        p.Mark(x, y, Z + 0.004f, w, 0.3f, b, back, Surf.Metal, -turn);
                        float s = k == 0 ? 1f : -1f;
                        p.Mark(x - s * 0.1f, y + 0.04f, Z - 0.012f, w * 0.5f, 0.06f, f, s_Pane, Surf.Plaster, turn); p.Mark(x - s * 0.16f, y - 0.06f, Z - 0.012f, w * 0.36f, 0.04f, f, s_Pane, Surf.Plaster, turn);
                        p.Disc(x + s * w * 0.38f, y, Z - 0.012f, 0.085f, 3, f, s_Pane, Surf.Plaster, s * 90f);
                    }
                    break;
            }
            // 긁힌 자리와 녹
            p.Blot(p.Next(-0.18f, 0.18f), Y - 0.2f, Z - 0.014f, 0.16f, 0.1f, f, Color.Lerp(back, s_Rot, 0.6f));
            p.Blot(0, 1.2f, -0.05f, 0.06f, 0.3f, f, s_Rot);
        }

        static void Mailbox(StreetPen p)
        {
            var c = p.Roll(0.7f) ? Rgb(0.64f, 0.17f, 0.14f) : Rgb(0.2f, 0.34f, 0.5f);
            foreach (float x in new[] { -0.22f, 0.22f }) foreach (float z in new[] { -0.17f, 0.17f }) p.Box(x, 0.15f, z, 0.06f, 0.3f, 0.06f, s_Iron);
            p.Ease(0, 0.66f, 0, 0.58f, 0.8f, 0.48f, 0.02f, c);
            // 둥근 지붕: 세 번 꺾은 반통
            foreach (float s in new[] { -1f, 1f }) { p.Box(0, 1.1f, s * 0.165f, 0.58f, 0.03f, 0.2f, c * 1.08f, Surf.Metal, s * 48f); p.Disc(s * 0.29f, 1.04f, 0, 0.235f, 10, new Vector3(s, 0, 0), c * 0.95f, Surf.Metal); }
            p.Box(0, 1.165f, 0, 0.58f, 0.03f, 0.22f, c * 1.12f);
            var n = Vector3.back;
            p.Box(0, 0.97f, -0.26f, 0.44f, 0.04f, 0.07f, c * 0.75f); p.Mark(0, 0.925f, -0.247f, 0.38f, 0.05f, n, s_Ink);
            p.Mark(0, 0.68f, -0.247f, 0.32f, 0.22f, n, s_Pane); foreach (float y in new[] { 0.73f, 0.67f, 0.62f }) p.Mark(0, y, -0.252f, 0.24f, 0.02f, n, s_Ink);
            p.Mark(0, 0.42f, -0.247f, 0.44f, 0.2f, n, c * 0.82f, Surf.Metal); p.Blot(0.18f, 0.34f, -0.252f, 0.16f, 0.12f, n, s_Rot);
        }

        static void Hydrant(StreetPen p)
        {
            var c = p.Pick(new[] { Rgb(0.66f, 0.19f, 0.14f), Rgb(0.74f, 0.57f, 0.17f), Rgb(0.62f, 0.25f, 0.17f) });
            p.Turned(0, 0, 0, Pro(0.19f, 0f, 0.19f, 0.05f, 0.13f, 0.07f, 0.12f, 0.5f, 0.17f, 0.53f, 0.17f, 0.57f, 0.15f, 0.66f, 0.06f, 0.74f), 9, c, Surf.Metal, c * 0.8f);
            p.Post(0, 0.74f, 0, 0.05f, 0.035f, 0.035f, Rgb(0.72f, 0.68f, 0.56f), Surf.Metal, 5);
            var cap = Rgb(0.74f, 0.69f, 0.56f);
            foreach (float s in new[] { -1f, 1f }) p.Turned(s * 0.1f, 0.42f, 0, Pro(0.07f, 0f, 0.07f, 0.1f, 0.05f, 0.12f), 7, cap, Surf.Metal, cap * 0.85f, Quaternion.Euler(0, 0, -s * 90f));
            p.Turned(0, 0.36f, -0.1f, Pro(0.085f, 0f, 0.085f, 0.09f, 0.06f, 0.11f), 7, cap, Surf.Metal, cap * 0.85f, Quaternion.Euler(-90, 0, 0));
            p.Blot(0.04f, 0.2f, -0.13f, 0.1f, 0.16f, Vector3.back, s_Rot);
        }

        static void PowerBox(StreetPen p, int v)
        {
            var c = v == 0 ? Rgb(0.45f, 0.52f, 0.46f) : v == 1 ? Rgb(0.55f, 0.56f, 0.53f) : v == 2 ? Rgb(0.38f, 0.45f, 0.5f) : Rgb(0.56f, 0.53f, 0.42f);
            var dark = c * 0.45f;
            p.Ease(0, 0.08f, 0, 1.6f, 0.16f, 1.1f, 0.03f, Rgb(0.52f, 0.52f, 0.49f), Surf.Concrete);
            p.Box(0, 0.92f, 0, 1.45f, 1.54f, 0.9f, c, Surf.Metal, tex: 0.35f);
            // 비를 흘리는 지붕
            p.Taper(0, 1.745f, 0, 1.58f, 0.11f, 1.06f, 0.9f, 0.84f, c * 0.84f, Surf.Metal, 0.02f);
            foreach (float z in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, z);
                foreach (float x in new[] { -0.355f, 0.355f })
                {
                    // 문짝, 경첩, 미늘창
                    p.Box(x, 0.93f, z * 0.455f, 0.66f, 1.36f, 0.03f, c * 1.06f, Surf.Metal, tex: 0.25f);
                    foreach (float y in new[] { 0.45f, 1.4f }) p.Box(Mathf.Sign(x) * 0.69f, y, z * 0.475f, 0.05f, 0.14f, 0.04f, dark);
                    for (int k = 0; k < 4; k++) p.Mark(x, 0.36f + k * 0.075f, z * 0.474f, 0.44f, 0.035f, n, dark, Surf.Metal, 0f, 0f);
                }
                p.Box(0.09f, 0.95f, z * 0.49f, 0.05f, 0.24f, 0.05f, s_Steel * 1.15f);
                p.Disc(0.37f, 1.27f, z * 0.476f, 0.2f, 3, n, s_Ink); p.Disc(0.37f, 1.265f, z * 0.48f, 0.155f, 3, n, Rgb(0.84f, 0.67f, 0.17f));
                p.Mark(0.37f, 1.27f, z * 0.484f, 0.03f, 0.12f, n, s_Ink, Surf.Plaster, 18f);
                p.Mark(-0.37f, 1.3f, z * 0.476f, 0.3f, 0.2f, n, v % 2 == 0 ? s_Pane : Rgb(0.7f, 0.2f, 0.16f)); p.Mark(-0.37f, 1.3f, z * 0.48f, 0.2f, 0.04f, n, v % 2 == 0 ? s_Ink : s_Pane);
                p.Blot(p.Next(-0.5f, 0.5f), 0.27f, z * 0.478f, 0.34f, 0.2f, n, Color.Lerp(c, s_Rot, 0.75f));
                if (v == 3) p.Blot(-0.2f, 0.85f, z * 0.478f, 0.5f, 0.28f, n, Rgb(0.62f, 0.3f, 0.34f), Surf.Plaster);
            }
            // 땅에서 올라온 전선관
            foreach (float z in new[] { -0.2f, 0.05f }) { p.Rod(new Vector3(0.79f, 0.1f, z), new Vector3(0.79f, 1.1f + z, z), 0.04f, s_Iron, Surf.Metal, 6); p.Box(0.76f, 1.12f + z, z, 0.12f, 0.1f, 0.12f, s_Iron); }
        }

        static void Generator(StreetPen p)
        {
            var c = p.Pick(new[] { Rgb(0.72f, 0.56f, 0.18f), Rgb(0.36f, 0.45f, 0.35f), Rgb(0.6f, 0.27f, 0.2f), Rgb(0.34f, 0.44f, 0.52f) });
            var dark = Rgb(0.14f, 0.14f, 0.14f);
            foreach (float z in new[] { -0.42f, 0.42f }) p.Ease(0, 0.12f, z, 2f, 0.14f, 0.12f, 0.03f, s_Iron);
            p.Box(0, 0.19f, 0, 1.9f, 0.05f, 0.8f, s_Iron * 0.85f);
            p.Ease(-0.35f, 0.7f, 0, 1.15f, 0.98f, 0.88f, 0.07f, c, tex: 0.3f);
            foreach (float z in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, z);
                p.Mark(-0.5f, 0.66f, z * 0.445f, 0.62f, 0.6f, n, c * 0.8f, Surf.Metal);
                for (int k = 0; k < 6; k++) p.Mark(-0.5f, 0.45f + k * 0.085f, z * 0.45f, 0.54f, 0.045f, n, dark, Surf.Metal, 0f, 0f);
                // 계기판
                p.Mark(0.05f, 0.78f, z * 0.445f, 0.27f, 0.46f, n, Rgb(0.2f, 0.21f, 0.22f)); p.Disc(0.0f, 0.9f, z * 0.45f, 0.055f, 8, n, s_Pane); p.Disc(0.12f, 0.9f, z * 0.45f, 0.055f, 8, n, s_Pane);
                p.Disc(0.0f, 0.68f, z * 0.45f, 0.03f, 6, n, Rgb(0.74f, 0.2f, 0.16f)); p.Disc(0.08f, 0.68f, z * 0.45f, 0.03f, 6, n, Rgb(0.25f, 0.55f, 0.3f)); p.Mark(0.12f, 0.6f, z * 0.45f, 0.1f, 0.05f, n, dark);
                // 뼈대
                float y = 1.14f, e = z * 0.5f;
                p.Rod(new Vector3(-0.97f, y, e), new Vector3(0.97f, y, e), 0.026f, s_Iron);
                foreach (float x in new[] { -0.97f, 0.97f }) { p.Rod(new Vector3(x, 0.12f, e), new Vector3(x, y, e), 0.026f, s_Iron); if (z > 0f) p.Rod(new Vector3(x, y, -e), new Vector3(x, y, e), 0.026f, s_Iron); }
            }
            p.Box(-0.15f, 1.2f, -0.05f, 0.34f, 0.03f, 0.3f, c * 0.75f); p.Post(-0.15f, 1.21f, -0.05f, 0.05f, 0.07f, 0.06f, dark, Surf.Metal, 8);
            // 발전통: 식힘 홈이 난 둥근 몸
            p.Turned(0.25f, 0.62f, 0, Pro(0.3f, 0f, 0.33f, 0.05f, 0.33f, 0.16f, 0.29f, 0.19f, 0.33f, 0.22f, 0.33f, 0.42f, 0.29f, 0.45f, 0.33f, 0.48f, 0.3f, 0.62f, 0.14f, 0.68f), 12, s_Steel * 0.85f, Surf.Metal, dark, Quaternion.Euler(0, 0, -90));
            p.Box(0.58f, 0.98f, 0, 0.3f, 0.12f, 0.24f, s_Iron);
            p.Rod(new Vector3(-0.72f, 1.16f, 0.22f), new Vector3(-0.72f, 1.3f, 0.22f), 0.05f, s_Rusty, Surf.Metal, 7); p.Rod(new Vector3(-0.74f, 1.28f, 0.22f), new Vector3(-0.9f, 1.28f, 0.22f), 0.05f, s_Rusty * 1.1f, Surf.Metal, 7);
            p.Blot(-0.7f, 0.34f, -0.448f, 0.3f, 0.16f, Vector3.back, Color.Lerp(c, s_Rot, 0.75f));
        }

        static void CableReel(StreetPen p)
        {
            var wood = p.Pick(s_Planks);
            float fill = p.Next();
            var cable = p.Pick(new[] { Rgb(0.13f, 0.13f, 0.14f), Rgb(0.13f, 0.13f, 0.14f), Rgb(0.6f, 0.34f, 0.14f), Rgb(0.2f, 0.3f, 0.42f) });
            foreach (float s in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, s);
                p.Turned(0, 0.7f, s * 0.38f, Pro(0.18f, 0f, 0.7f, 0f, 0.7f, 0.09f), 16, wood * (s < 0 ? 1f : 0.94f), Surf.Wood, wood * (s < 0 ? 1.05f : 0.98f), Quaternion.Euler(s * 90f, 0, 0));
                // 널 이음매와 둘레의 볼트, 가운데 쇠 원반
                foreach (float x in new[] { -0.36f, -0.12f, 0.12f, 0.36f }) p.Mark(x, 0.7f, s * 0.474f, 0.022f, 1.34f - Mathf.Abs(x) * 0.75f, n, wood * 0.45f, Surf.Wood);
                p.Disc(0, 0.7f, s * 0.477f, 0.17f, 10, n, s_Iron, Surf.Metal); p.Disc(0, 0.7f, s * 0.481f, 0.07f, 8, n, Rgb(0.05f, 0.05f, 0.05f));
                for (int k = 0; k < 4; k++) { float a = (k * 90f + 45f) * Mathf.Deg2Rad; p.Disc(Mathf.Cos(a) * 0.42f, 0.7f + Mathf.Sin(a) * 0.42f, s * 0.479f, 0.035f, 6, n, s_Steel, Surf.Metal); }
            }
            float r = fill < 0.6f ? 0.52f : fill < 0.85f ? 0.38f : 0.24f;
            if (fill < 0.85f)
            {
                var l = new List<float>();
                for (int k = 0; k <= 5; k++) { l.Add(r); l.Add(k * 0.152f); if (k < 5) { l.Add(r - 0.028f); l.Add(k * 0.152f + 0.076f); } }
                p.Turned(0, 0.7f, -0.38f, Pro(l.ToArray()), 12, cable, Surf.Metal, null, Quaternion.Euler(90, 0, 0), 0.1f);
                // 풀려 늘어진 끝
                p.Rod(new Vector3(r * 0.97f, 0.62f, -0.12f), new Vector3(r + 0.06f, 0.16f, -0.1f), 0.03f, cable, Surf.Metal, 5, 0f); p.Rod(new Vector3(r + 0.06f, 0.17f, -0.1f), new Vector3(0.68f, 0.03f, 0.2f), 0.03f, cable, Surf.Metal, 5, 0f);
            }
            else p.Turned(0, 0.7f, -0.38f, Pro(r, 0f, r, 0.76f), 10, wood * 0.8f, Surf.Wood, null, Quaternion.Euler(90, 0, 0));
        }

        static void TrafficLight(StreetPen p)
        {
            Color pole = Rgb(0.44f, 0.46f, 0.43f), box = Rgb(0.13f, 0.14f, 0.14f);
            p.Turned(0, 0, 0, Pro(0.22f, 0f, 0.22f, 0.05f, 0.12f, 0.08f, 0.11f, 0.5f, 0.08f, 0.54f, 0.06f, 4.75f), 8, pole, Surf.Metal, pole);
            p.Rod(new Vector3(0, 4.55f, 0), new Vector3(0, 4.62f, -2.6f), 0.045f, pole, Surf.Metal, 6); p.Rod(new Vector3(0, 3.9f, 0), new Vector3(0, 4.57f, -0.9f), 0.025f, pole);
            p.Ease(0, 4.35f, -2.3f, 0.34f, 1.02f, 0.3f, 0.03f, box, tex: 0f); p.Box(0, 4.35f, -2.3f, 0.04f, 1.16f, 0.52f, box * 1.3f, tex: 0f);
            p.Ease(0, 2.4f, -0.2f, 0.3f, 0.62f, 0.24f, 0.02f, box, tex: 0f); p.Box(0.1f, 1.15f, -0.08f, 0.12f, 0.2f, 0.1f, Rgb(0.76f, 0.6f, 0.18f));
            for (int k = 0; k < 3; k++)
                foreach (float s in new[] { -1f, 1f })
                {
                    float y = 4.67f - k * 0.32f;
                    var n = new Vector3(s, 0, 0);
                    p.Disc(s * 0.174f, y, -2.3f, 0.11f, 10, n, k == 0 ? Rgb(0.5f, 0.1f, 0.08f) : k == 1 ? Rgb(0.56f, 0.42f, 0.1f) : Rgb(0.12f, 0.4f, 0.25f));
                    // 차양
                    p.Box(s * 0.24f, y + 0.12f, -2.3f, 0.16f, 0.02f, 0.2f, box * 1.4f, Surf.Metal, 0, 0, -s * 10f, 0f);
                }
            foreach (float y in new[] { 2.53f, 2.27f }) p.Mark(0, y, -0.325f, 0.2f, 0.2f, Vector3.back, y > 2.4f ? Rgb(0.45f, 0.12f, 0.1f) : Rgb(0.13f, 0.36f, 0.24f));
        }

        // ── 낮은 고정 물건 (RaidPlan.cs 의 ShapePlanItem 이 충돌체를 놓은 뒤 부른다) ─────────────────────────────

        /// <summary>새 모습이 있는 물건이면 그리고 참을 돌려준다.</summary>
        bool StreetItem(PlanItem i, Fr f)
        {
            switch (i.Kind)
            {
                case PlanProp.Bench:
                    if (Map.Plan.Indoors(i.X, i.Z, 0f)) return false;   // 방 안의 것은 가구다 (RaidFurniture.cs)
                    Bench(Pen(f), LayoutAt(f.P));
                    return true;
                case PlanProp.GardenWall: GardenWall(Pen(f), LayoutAt(f.P)); return true;
                case PlanProp.Tent: Tent(Pen(f), PickD(s_TentCloth)); return true;
                default: return false;
            }
        }

        static readonly Color[] s_TentCloth = { new Color(0.42f, 0.45f, 0.3f), new Color(0.62f, 0.42f, 0.23f), new Color(0.32f, 0.43f, 0.49f) };

        /// <summary>바깥 벤치: 앉는 면 0.49m, 등받이는 +z 쪽 (적과 쪽지가 그 높이를 쓴다).</summary>
        static void Bench(StreetPen p, MapLayout zone)
        {
            if (Wild(zone))
            {
                // 반으로 켠 통나무와 그루터기 다리
                Color bark = Bark * p.Next(0.9f, 1.15f), cut = EndGrain * p.Next(0.82f, 1f);
                p.Ease(0, 0.43f, -0.02f, 2.4f, 0.12f, 0.54f, 0.02f, cut, Surf.Wood, tex: 0.8f); p.Taper(0, 0.3f, -0.02f, 2.3f, 0.16f, 0.3f, 1.03f, 1.7f, bark, Surf.Bark);
                foreach (float x in new[] { -0.85f, 0.85f }) { p.Post(x, 0, 0, 0.26f, 0.2f, 0.17f, bark * 0.9f, Surf.Bark, 7); p.Box(x, 0.62f, 0.26f, 0.1f, 0.5f, 0.07f, bark, Surf.Wood, 6f); }
                p.Ease(0, 0.79f, 0.27f, 2.34f, 0.24f, 0.07f, 0.02f, cut * 0.92f, Surf.Wood, 6f, tex: 0.7f);
                return;
            }
            bool yard = Yard(zone);
            var slat = yard ? p.Pick(new[] { Rgb(0.5f, 0.42f, 0.33f), Rgb(0.44f, 0.5f, 0.47f) }) : p.Pick(new[] { Rgb(0.56f, 0.38f, 0.24f), Rgb(0.5f, 0.4f, 0.3f), Rgb(0.34f, 0.46f, 0.36f) });
            var iron = yard ? Rgb(0.42f, 0.44f, 0.45f) : Rgb(0.17f, 0.19f, 0.18f);
            int gone = p.Roll(0.22f) ? (int)p.Next(0, 6) : -1;
            for (int k = 0; k < 4; k++) if (k != gone) p.Ease(0, 0.465f, -0.225f + k * 0.14f, 2.4f, 0.05f, 0.12f, 0.012f, slat * p.Next(0.9f, 1.08f), Surf.Wood);
            for (int k = 0; k < 2; k++)
                if (k + 4 != gone) p.Ease(0, 0.66f + k * 0.18f, 0.25f + k * 0.03f, 2.4f, 0.14f, 0.04f, 0.012f, slat * p.Next(0.9f, 1.08f), Surf.Wood, 9f);
                else p.Ease(0.3f, 0.66f + k * 0.14f, 0.27f, 1.9f, 0.14f, 0.04f, 0.012f, slat * 0.95f, Surf.Wood, 9f, 0, -7f); // 한쪽이 빠져 처진 널
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                foreach (float z in new[] { -0.2f, 0.22f }) p.Box(x, 0.215f, z, 0.06f, 0.43f, 0.06f, iron, Surf.Metal, z > 0 ? 8f : -4f);
                p.Box(x, 0.42f, 0, 0.06f, 0.05f, 0.54f, iron); p.Box(x, 0.66f, 0.28f, 0.06f, 0.44f, 0.04f, iron, Surf.Metal, 9f);
                if (!yard) { p.Box(x, 0.66f, -0.01f, 0.07f, 0.04f, 0.52f, iron * 1.2f); p.Box(x, 0.55f, -0.22f, 0.05f, 0.2f, 0.05f, iron); }
            }
        }

        /// <summary>마당 담 한 토막 (길이 4m, 높이 1.36m): 양 끝의 기둥과 이어 얹은 갓돌.</summary>
        static void GardenWall(StreetPen p, MapLayout zone)
        {
            bool stone = Wild(zone) || zone == MapLayout.Resort, block = Yard(zone);
            var surf = stone ? Surf.Rock : block ? Surf.Concrete : Surf.Brick;
            var c = stone ? Rgb(0.56f, 0.55f, 0.5f) : block ? Rgb(0.62f, 0.61f, 0.57f) : Rgb(0.62f, 0.42f, 0.34f);
            Color cap = stone ? Rgb(0.64f, 0.62f, 0.56f) : Rgb(0.74f, 0.71f, 0.66f), foot = Rgb(0.5f, 0.48f, 0.45f);
            p.Box(0, 0.62f, 0, 4f, 1.24f, 0.21f, c, surf, tex: 1f);
            p.Ease(0, 0.12f, 0, 4f, 0.24f, 0.29f, 0.03f, foot, Surf.Concrete);
            foreach (float s in new[] { -1f, 1f }) p.Box(s * 1.86f, 0.64f, 0, 0.28f, 1.28f, 0.28f, c * 0.95f, surf, tex: 1f);
            int chip = p.Roll(0.3f) ? (int)p.Next(0, 5) : -1;
            for (int k = 0; k < 5; k++)
            {
                float t = p.Next(0.92f, 1.06f);
                // 이가 빠진 갓돌은 짧고 비뚤다
                if (k == chip) p.Ease(-1.6f + k * 0.8f - 0.12f, 1.3f, 0.01f, 0.5f, 0.12f, 0.27f, 0.03f, cap * t * 0.94f, Surf.Concrete, 0, 5f);
                else p.Ease(-1.6f + k * 0.8f, 1.3f, 0, 0.785f, 0.12f, 0.3f, 0.03f, cap * t, Surf.Concrete);
            }
            foreach (float z in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, z);
                if (stone)
                    for (int k = 0; k < 7; k++) p.Blot(p.Next(-1.6f, 1.6f), p.Next(0.36f, 1.1f), z * 0.109f, p.Next(0.3f, 0.5f), p.Next(0.16f, 0.26f), n, c * p.Next(0.78f, 1.2f), Surf.Rock, 0.9f);
                else if (!block)
                {
                    for (int k = 0; k < 5; k++) p.Mark(p.Next(-1.6f, 1.6f), 0.3f + 0.15f * (int)p.Next(0, 6), z * 0.109f, 0.3f, 0.075f, n, c * (k < 2 ? 0.55f : p.Next(0.75f, 1.25f)), Surf.Brick, 0f, 0.2f);
                    if (p.Roll(0.4f)) p.Blot(p.Next(-1.2f, 1.2f), 0.62f, z * 0.1085f, 1.1f, 0.6f, n, Rgb(0.74f, 0.69f, 0.6f), Surf.Plaster, 0.9f);
                }
                else { p.Mark(0, 0.78f, z * 0.1085f, 0.03f, 0.95f, n, c * 0.55f, Surf.Concrete); p.Blot(p.Next(-1.4f, 1.4f), 0.95f, z * 0.1085f, 0.3f, 0.5f, n, c * 0.74f, Surf.Concrete); }
                // 밑동의 이끼와 때
                if (!Yard(zone)) p.Blot(p.Next(-1.3f, 1.3f), 0.34f, z * 0.1095f, p.Next(0.7f, 1.3f), 0.28f, n, Rgb(0.33f, 0.38f, 0.24f), Surf.Rock, 0.8f);
            }
        }

        static void Tent(StreetPen p, Color cloth)
        {
            bool open = p.Roll(0.6f);
            const float L = 1.7f, Top = 1.62f, Foot = 1.25f;
            float lean = Mathf.Atan2(Foot, Top) * Mathf.Rad2Deg, len = Mathf.Sqrt(Foot * Foot + Top * Top);
            foreach (float s in new[] { -1f, 1f })
            {
                // 처진 천: 두 폭이 조금 다른 기울기로 만난다
                p.Box(s * Foot * 0.27f, Top * 0.735f + 0.02f, 0, 0.035f, len * 0.53f, L * 2f, cloth * (s < 0 ? 0.92f : 1.02f), Surf.Plaster, 0, 0, s * (lean + 3f), 0.4f);
                p.Box(s * Foot * 0.78f, Top * 0.245f, 0, 0.035f, len * 0.52f, L * 2f, cloth * (s < 0 ? 0.88f : 0.97f), Surf.Plaster, 0, 0, s * (lean - 2.5f), 0.4f);
                // 덧댄 천과 이음매
                foreach (float z in new[] { -0.57f, 0.57f }) p.Box(s * Foot * 0.535f, Top * 0.5f + 0.01f, z, 0.045f, len * 0.9f, 0.05f, cloth * 0.72f, Surf.Plaster, 0, 0, s * lean);
                if (p.Roll(0.5f)) p.Box(s * Foot * 0.4f, Top * 0.63f, p.Next(-1.2f, 1.2f), 0.055f, 0.34f, 0.4f, cloth * 1.3f, Surf.Plaster, 0, 0, s * (lean + 2f));
                // 당김줄과 말뚝
                foreach (float z in new[] { -1.55f, 1.55f }) p.Rod(new Vector3(s * Foot * 0.6f, Top * 0.45f, z), new Vector3(s * 1.5f, 0.03f, z * 1.12f), 0.011f, Rgb(0.76f, 0.72f, 0.6f), Surf.Plaster, 3, 0f);
            }
            p.Rod(new Vector3(0, 1.66f, -L - 0.08f), new Vector3(0, 1.66f, L + 0.08f), 0.035f, cloth * 0.7f, Surf.Plaster, 6);
            foreach (float z in new[] { -1.68f, 1.68f }) p.Rod(new Vector3(0, 0, z), new Vector3(0, 1.7f, z), 0.035f, s_Timber, Surf.Wood, 6);
            p.Box(0, 0.035f, 0, 2.4f, 0.05f, 3.3f, cloth * 0.55f, Surf.Plaster);
            // 뒤는 막히고 앞자락은 열렸거나 여며졌다
            foreach (float s in new[] { -1f, 1f })
            {
                void Flap(float z, Color c) => p.Sheet(new[] { new Vector3(0, 1.58f, z), new Vector3(s * 1.2f, 0.04f, z), new Vector3(s * 0.02f, 0.04f, z) }, Vector3.back, c);
                Flap(L - 0.03f, cloth * 0.85f);
                if (!open) Flap(-L + 0.03f, cloth * 0.95f);
                else p.Box(s * 0.78f, 0.62f, -L + 0.02f, 0.13f, 1.25f, 0.09f, cloth * 0.9f, Surf.Plaster, 0, 0, s * 36f);
            }
            p.Ease(0.3f, 0.12f, 0.1f, 0.72f, 0.13f, 1.9f, 0.05f, Rgb(0.5f, 0.3f, 0.27f), Surf.Plaster); p.Sack(new Vector3(0.3f, 0.22f, 0.9f), new Vector3(0.5f, 0.16f, 0.3f), Quaternion.identity, s_Linen * 0.85f);
        }

        // ── 길가의 기둥과 방호벽, 흩어진 물건 (RaidProps.cs 가 충돌체를 놓고 부른다) ─────────────────────────────

        /// <summary>뉴저지 방호벽: 한 덩이로 빚은 옆모습. 윗면은 1.04m.</summary>
        static void Barrier(StreetPen p, MapLayout zone, float turn, bool striped)
        {
            var con = Rgb(0.63f, 0.62f, 0.58f) * p.Next(0.9f, 1.08f);
            const float L = 2.4f;
            // 발, 비탈, 몸
            p.Box(0, 0.04f, 0, L, 0.08f, 0.6f, con * 0.84f, Surf.Concrete, 0, turn);
            p.Taper(0, 0.2f, 0, L, 0.25f, 0.6f, 1f, 0.56f, con * 0.93f, Surf.Concrete);
            p.Taper(0, 0.68f, 0, L - 0.02f, 0.72f, 0.34f, 1f, 0.7f, con, Surf.Concrete, 0.03f);
            bool black = zone == MapLayout.Factory || zone == MapLayout.Port;
            float tone = p.Next(0.82f, 1f);
            foreach (float z in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0.07f, z).normalized;
                if (striped)
                    for (int i = 0; i < 6; i++)
                        p.Mark(-1f + i * 0.4f, 0.79f, z * 0.147f, 0.39f, 0.3f, n, (i % 2 == 0 ? black ? Rgb(0.78f, 0.6f, 0.16f) : Rgb(0.68f, 0.18f, 0.14f) : black ? Rgb(0.16f, 0.16f, 0.16f) : Rgb(0.84f, 0.82f, 0.78f)) * tone, Surf.Concrete, 0f, 0.9f);
                // 지게발 구멍, 흘러내린 때, 떨어져 나간 자리
                foreach (float x in new[] { -0.6f, 0.6f }) p.Mark(x, 0.045f, z * 0.305f, 0.34f, 0.075f, n, Rgb(0.1f, 0.1f, 0.1f), Surf.Concrete);
                p.Blot(p.Next(-0.9f, 0.9f), 0.62f, z * 0.166f, p.Next(0.12f, 0.24f), 0.5f, n, con * 0.72f, Surf.Concrete);
                if (p.Roll(0.5f)) p.Blot((p.Roll(0.5f) ? 1f : -1f) * p.Next(0.8f, 1.05f), 0.88f, z * 0.15f, 0.28f, 0.24f, n, con * 1.22f, Surf.Rock, 1f);
                if (p.Roll(0.3f)) p.Blot(p.Next(-0.7f, 0.7f), 0.5f, z * 0.176f, 0.22f, 0.34f, n, Color.Lerp(con, s_Rot, 0.55f), Surf.Concrete);
            }
            // 이어 거는 쇠고리
            foreach (float s in new[] { -1f, 1f }) { p.Rod(new Vector3(s * 1.19f, 0.3f, 0), new Vector3(s * 1.25f, 0.3f, 0), 0.05f, s_Rusty, Surf.Metal, 6); p.Box(s * 1.215f, 0.72f, 0, 0.05f, 0.05f, 0.1f, s_Rusty); }
        }

        /// <summary>가로등: 전구 자리(0, 6.5, 1.45)는 불빛과 이어져 있어 옮기지 않는다.</summary>
        static void StreetLamp(StreetPen p, MapLayout zone, Color foot)
        {
            bool old = zone == MapLayout.Residential || zone == MapLayout.Resort, city = zone == MapLayout.Downtown;
            var pole = old ? Rgb(0.2f, 0.27f, 0.24f) : city ? Rgb(0.4f, 0.42f, 0.44f) : Wild(zone) ? Rgb(0.42f, 0.38f, 0.32f) : Rgb(0.48f, 0.47f, 0.4f);
            p.Ease(0, 0.1f, 0, 0.5f, 0.2f, 0.5f, 0.04f, foot, Surf.Concrete);
            foreach (float x in new[] { -0.16f, 0.16f }) foreach (float z in new[] { -0.16f, 0.16f }) p.Post(x, 0.2f, z, 0.05f, 0.03f, 0.03f, s_Rusty, Surf.Metal, 5);
            if (old) p.Turned(0, 0.2f, 0, Pro(0.17f, 0f, 0.17f, 0.12f, 0.12f, 0.2f, 0.1f, 0.8f, 0.14f, 0.86f, 0.08f, 0.95f, 0.06f, 6.2f, 0.09f, 6.25f, 0.03f, 6.45f), 8, pole, Surf.Metal, pole);
            else
            {
                p.Turned(0, 0.2f, 0, Pro(0.16f, 0f, 0.16f, 0.03f, 0.11f, 0.05f, 0.1f, 1.05f, 0.08f, 1.1f, 0.06f, 6.3f), 8, pole, Surf.Metal, pole);
                p.Mark(0, 0.72f, -0.104f, 0.1f, 0.3f, Vector3.back, pole * 0.7f, Surf.Metal);
            }
            // 휘어 나간 팔: 세 토막
            Vector3 a = new Vector3(0, 6.1f, 0), b = new Vector3(0, 6.48f, 0.22f), c = new Vector3(0, 6.64f, 0.66f), d = new Vector3(0, 6.66f, 1.2f);
            p.Rod(a, b, 0.045f, pole, Surf.Metal, 6); p.Rod(b, c, 0.045f, pole, Surf.Metal, 6); p.Rod(c, d, 0.042f, pole, Surf.Metal, 6);
            if (old) p.Rod(new Vector3(0, 5.7f, 0), new Vector3(0, 6.6f, 0.62f), 0.018f, pole, Surf.Metal, 4);
            // 등갓과 유리: 아래에서도 보이므로 밑면을 따로 붙인다
            p.Taper(0, 6.64f, 1.45f, 0.36f, 0.17f, 0.74f, 0.62f, 0.8f, pole * 0.85f, Surf.Metal, 0.03f);
            p.Mark(0, 6.553f, 1.45f, 0.36f, 0.74f, Vector3.down, pole * 0.6f, Surf.Metal); p.Taper(0, 6.535f, 1.45f, 0.18f, 0.05f, 0.4f, 1.4f, 1.35f, Rgb(0.88f, 0.86f, 0.78f), tex: 0f); p.Mark(0, 6.51f, 1.45f, 0.18f, 0.4f, Vector3.down, Rgb(0.95f, 0.92f, 0.82f), Surf.Metal, 0f, 0f);
            float roll = p.Next();
            if (city && roll < 0.35f)
            {
                // 빛바랜 걸개
                var cloth = p.Pick(new[] { Rgb(0.55f, 0.24f, 0.22f), Rgb(0.25f, 0.38f, 0.5f), Rgb(0.6f, 0.5f, 0.28f) });
                foreach (float y in new[] { 4.55f, 3.35f }) p.Rod(new Vector3(0, y, 0), new Vector3(0.62f, y, 0), 0.016f, pole, Surf.Metal, 4);
                p.Band(new Vector3(0.36f, 4.54f, 0), new Vector3(0.34f, 3.36f, 0), 0.46f, Vector3.back, cloth, Surf.Plaster, 0.4f); foreach (float z in new[] { -1f, 1f }) p.Disc(0.35f, 4.05f, z * 0.006f, 0.14f, 9, new Vector3(0, 0, z), s_Pane);
            }
            else if (roll < 0.6f) { foreach (float y in new[] { 1.35f, 1.62f }) p.Turned(0, y, 0, Pro(0.094f, 0f, 0.094f, 0.13f), 8, Rgb(0.78f, 0.6f, 0.17f)); }
            else if (roll < 0.8f) { p.Mark(0, 1.75f, -0.096f, 0.16f, 0.24f, Vector3.back, s_Pane, Surf.Plaster, 6f); p.Mark(0.01f, 1.78f, -0.1f, 0.11f, 0.09f, Vector3.back, Rgb(0.5f, 0.45f, 0.42f), Surf.Plaster, 6f); }
            p.Blot(0, 0.42f, -0.112f, 0.1f, 0.16f, Vector3.back, s_Rot);
        }

        /// <summary>항구의 높은 투광등: 사다리와 난간 두른 발판. 등의 자리는 예전 그대로다.</summary>
        static void MastLight(StreetPen p, Color foot)
        {
            Color steel = Rgb(0.56f, 0.57f, 0.55f), lamp = Rgb(0.3f, 0.31f, 0.32f);
            p.Ease(0, 0.2f, 0, 0.9f, 0.4f, 0.9f, 0.05f, foot, Surf.Concrete);
            foreach (float x in new[] { -0.28f, 0.28f }) foreach (float z in new[] { -0.28f, 0.28f }) p.Post(x, 0.4f, z, 0.08f, 0.045f, 0.045f, s_Rusty, Surf.Metal, 6);
            p.Turned(0, 0.4f, 0, Pro(0.34f, 0f, 0.34f, 0.04f, 0.21f, 0.06f, 0.19f, 3.2f, 0.16f, 3.25f, 0.15f, 6.4f, 0.13f, 6.45f, 0.12f, 9.7f), 8, steel, Surf.Metal, steel);
            p.Box(0.24f, 1.3f, 0, 0.16f, 0.5f, 0.3f, lamp);
            foreach (float x in new[] { -0.17f, 0.17f }) p.Rod(new Vector3(x, 0.5f, -0.33f), new Vector3(x, 10.1f, -0.27f), 0.018f, steel * 0.8f, Surf.Metal, 4);
            for (int k = 0; k < 16; k++) p.Box(0, 0.9f + k * 0.58f, -0.325f + k * 0.0035f, 0.34f, 0.025f, 0.025f, steel * 0.8f);
            p.Box(0, 10.1f, 0, 2.2f, 0.1f, 0.62f, steel * 0.8f);
            foreach (float z in new[] { -0.3f, 0.3f }) { p.Rod(new Vector3(-1.08f, 10.9f, z), new Vector3(1.08f, 10.9f, z), 0.02f, steel, Surf.Metal, 4); foreach (float x in new[] { -1.08f, 0f, 1.08f }) if (z < 0f || x != 0f) p.Rod(new Vector3(x, 10.1f, z), new Vector3(x, 10.9f, z), 0.02f, steel, Surf.Metal, 4); }
            for (int i = 0; i < 3; i++)
            {
                float x = -0.75f + i * 0.75f;
                p.Taper(x, 10.4f, 0.12f, 0.56f, 0.44f, 0.2f, 0.92f, 1.5f, lamp, Surf.Metal, 0.03f);
                p.Mark(x, 10.39f, 0.262f, 0.46f, 0.34f, new Vector3(0, -0.2f, 1f).normalized, Rgb(0.92f, 0.9f, 0.8f), Surf.Metal, 0f, 0f);
            }
        }

        /// <summary>전봇대의 몸과 가로대. 전선이 걸리는 자리는 부르는 쪽이 정한다 (높이 7.95m).</summary>
        static void PoleShape(StreetPen p, bool wooden, bool transformer)
        {
            var body = wooden ? Rgb(0.37f, 0.28f, 0.2f) : Rgb(0.64f, 0.63f, 0.6f);
            Color steel = Rgb(0.33f, 0.34f, 0.35f), china = Rgb(0.84f, 0.83f, 0.78f);
            p.Turned(0, 0, 0, Pro(0.18f, 0f, 0.115f, 8.5f), 8, body, wooden ? Surf.Bark : Surf.Concrete, body * 0.8f);
            if (wooden) p.Box(0, 7.7f, -0.13f, 2f, 0.14f, 0.1f, body * 1.2f, Surf.Wood);
            else foreach (float z in new[] { -0.13f, 0.13f }) p.Box(0, 7.7f, z, 2f, 0.1f, 0.06f, steel);
            foreach (float s in new[] { -1f, 1f }) p.Box(s * 0.36f, 7.45f, -0.1f, 0.05f, 0.72f, 0.04f, steel, Surf.Metal, 0, 0, -s * 52f);
            for (int i = 0; i < 3; i++) p.Turned(-0.85f + i * 0.85f, 7.74f, 0, Pro(0.03f, 0f, 0.07f, 0.06f, 0.04f, 0.1f, 0.06f, 0.13f, 0.03f, 0.2f), 7, china, Surf.Plaster, china);
            for (int i = 0; i < 10; i++) p.Box((i % 2 * 2 - 1) * 0.2f, 2.4f + i * 0.45f, 0, 0.16f, 0.03f, 0.03f, steel);
            p.Box(0, 5.4f, 0.16f, 0.34f, 0.44f, 0.12f, steel); p.Rod(new Vector3(0.1f, 0.2f, 0.17f), new Vector3(0.07f, 5.3f, 0.13f), 0.022f, steel, Surf.Metal, 5);
            p.Mark(0, 1.9f, -0.17f, 0.16f, 0.26f, Vector3.back, s_Pane); p.Mark(0, 1.94f, -0.174f, 0.1f, 0.05f, Vector3.back, s_Ink);
            if (!wooden) for (int k = 0; k < 4; k++) p.Turned(0, 0.5f + k * 0.18f, 0, Pro(0.181f, 0f, 0.18f, 0.18f), 8, k % 2 == 0 ? Rgb(0.78f, 0.6f, 0.16f) : s_Ink, Surf.Plaster);
            if (!transformer) return;
            var can = Rgb(0.52f, 0.54f, 0.53f);
            p.Turned(0, 5.9f, -0.44f, Pro(0.25f, 0f, 0.27f, 0.04f, 0.27f, 0.74f, 0.29f, 0.76f, 0.29f, 0.8f, 0.14f, 0.88f), 10, can, Surf.Metal, can * 0.8f);
            for (int k = 0; k < 5; k++) p.Box(Mathf.Sin(k * 0.7f - 1.4f) * 0.31f, 6.26f, -0.44f - Mathf.Cos(k * 0.7f - 1.4f) * 0.31f, 0.03f, 0.5f, 0.1f, can * 0.85f, Surf.Metal, 0, -(k * 0.7f - 1.4f) * Mathf.Rad2Deg);
            foreach (float x in new[] { -0.1f, 0.1f }) p.Turned(x, 6.74f, -0.44f, Pro(0.045f, 0f, 0.03f, 0.05f, 0.045f, 0.1f, 0.02f, 0.18f), 6, china, Surf.Plaster, china);
            p.Box(0, 6.5f, -0.2f, 0.12f, 0.08f, 0.3f, steel); p.Box(0, 6.1f, -0.2f, 0.12f, 0.08f, 0.3f, steel);
        }

        /// <summary>드럼통 하나: 몸에 두른 마디와 안으로 들어간 뚜껑. turn 으로 눕힌다. 선 것의 높이는 0.9m.</summary>
        static void DrumShape(StreetPen p, Color c, bool lying, bool fire = false)
        {
            var turn = lying ? Quaternion.Euler(0, 0, 90) : Quaternion.identity;
            float x = lying ? 0.45f : 0f, y = lying ? 0.29f : 0f, roll = p.Next(), yaw = p.Next(0f, 360f);
            bool open = !lying && (roll < 0.14f || fire);
            var body = Color.Lerp(c, s_Rot, fire ? 0.7f : roll > 0.7f ? 0.35f : 0.06f);   // 불을 피운 통은 칠이 탔다
            var full = turn * Quaternion.Euler(0, yaw, 0);
            p.Turned(x, y, 0, Pro(0.285f, 0f, 0.285f, 0.27f, 0.302f, 0.295f, 0.285f, 0.32f, 0.285f, 0.57f, 0.302f, 0.595f, 0.285f, 0.62f, 0.285f, 0.86f, 0.3f, 0.9f, 0.262f, 0.9f, 0.262f, open ? 0.7f : 0.865f), 11, body, Surf.Metal, open ? Rgb(0.12f, 0.15f, 0.15f) : body * 0.82f, full, 0.45f);
            if (lying) p.Disc(0.452f, 0.29f, 0, 0.28f, 11, Vector3.right, body * 0.75f, Surf.Metal);
            else if (!open)
            {
                // 마개 둘과 고인 녹
                float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a);
                p.Post(s * 0.18f, 0.865f, k * 0.18f, 0.03f, 0.04f, 0.035f, s_Iron, Surf.Metal, 6); p.Post(-s * 0.17f, 0.865f, -k * 0.17f, 0.025f, 0.025f, 0.02f, s_Iron, Surf.Metal, 5);
                if (roll > 0.45f) p.Blot(-k * 0.08f, 0.869f, s * 0.08f, 0.26f, 0.2f, Vector3.up, s_Rot);
            }
            // 딱지나 띠: 둥근 몸에 두른다
            if (roll > 0.25f && roll < 0.6f)
            {
                var band = roll < 0.42f ? Rgb(0.82f, 0.8f, 0.72f) : Rgb(0.8f, 0.62f, 0.17f);
                p.Turned(x + (lying ? -0.37f : 0f), y + (lying ? 0f : 0.37f), 0, Pro(0.288f, 0f, 0.288f, 0.15f), 11, band, Surf.Metal, null, full, 0.3f);
            }
        }

        /// <summary>나무 상자 (한 변 s, 윗면은 가운데에서 s/2 위): 널 뚜껑과 각목 테. 넷에 하나는 국방색 쇠모서리 상자다.</summary>
        static void CrateShape(StreetPen p, float s, Color wood)
        {
            float h = s * 0.5f, roll = p.Next();
            bool army = roll < 0.24f;
            if (army) wood = Rgb(0.36f, 0.39f, 0.27f) * p.Next(0.9f, 1.1f);
            var dark = wood * 0.72f;
            p.Box(0, -0.02f, 0, s - 0.05f, s - 0.04f, s - 0.05f, wood * 0.92f, Surf.Wood, tex: 0.9f);
            foreach (float y in new[] { -h + 0.06f, h - 0.11f })
            {
                foreach (float e in new[] { -1f, 1f }) { p.Box(0, y, e * (h - 0.005f), s + 0.03f, 0.11f, 0.05f, dark, Surf.Wood); p.Box(e * (h - 0.005f), y, 0, 0.05f, 0.11f, s - 0.04f, dark, Surf.Wood); }
            }
            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f }) p.Box(x * (h - 0.03f), -0.03f, z * (h - 0.03f), 0.1f, s - 0.1f, 0.1f, army ? s_Iron : dark * 1.06f, army ? Surf.Metal : Surf.Wood);
            // 뚜껑의 널: 하나는 가끔 들렸거나 없다
            int odd = roll > 0.72f ? (int)p.Next(0, 4) : -1;
            float step = (s + 0.02f) / 4f;
            for (int k = 0; k < 4; k++)
            {
                float z = (k - 1.5f) * step;
                if (k == odd && roll > 0.88f) { p.Mark(0, h - 0.055f, z, s - 0.08f, step, Vector3.up, Rgb(0.09f, 0.07f, 0.06f), Surf.Wood); continue; }
                p.Ease(0, h - 0.02f, z, s + 0.02f, 0.045f, step - 0.018f, 0.01f, wood * p.Next(0.92f, 1.12f), Surf.Wood, 0, k == odd ? 7f : 0f);
            }
            foreach (float e in new[] { -1f, 1f })
            {
                var n = new Vector3(0, 0, e);
                // 빗댄 각목 또는 찍힌 글자
                if (!army && roll < 0.6f) p.Box(0, -0.03f, e * (h - 0.02f), 0.09f, (s - 0.2f) * 1.28f, 0.03f, dark, Surf.Wood, 0, 0, e * 47f);
                else { var ink = army ? Rgb(0.78f, 0.74f, 0.55f) : wood * 0.38f; p.Mark(-0.08f, 0.05f, e * (h - 0.022f), s * 0.46f, 0.07f, n, ink, Surf.Wood); p.Mark(-0.14f, -0.07f, e * (h - 0.022f), s * 0.3f, 0.05f, n, ink, Surf.Wood); p.Disc(s * 0.28f, -0.01f, e * (h - 0.022f), 0.07f, 3, n, ink, Surf.Wood); }
            }
        }

        /// <summary>바퀴 달린 쓰레기통 (높이 0.96m). 앞은 -z.</summary>
        static void WheelBin(StreetPen p, Color c)
        {
            float roll = p.Next();
            p.Taper(0, 0.47f, 0.02f, 0.5f, 0.82f, 0.52f, 1.2f, 1.22f, c, Surf.Plaster, 0f, 0.3f);
            p.Ease(0, 0.89f, 0, 0.64f, 0.05f, 0.68f, 0.015f, c * 0.85f, Surf.Plaster);
            foreach (float s in new[] { -1f, 1f }) { p.Turned(s * 0.27f - 0.03f, 0.1f, 0.25f, Pro(0.1f, 0f, 0.1f, 0.06f), 8, Rubber, Surf.Metal, s_Iron, Quaternion.Euler(0, 0, -90)); p.Box(s * 0.2f, 0.86f, 0.38f, 0.04f, 0.05f, 0.12f, c * 0.7f, Surf.Plaster); }
            p.Rod(new Vector3(-0.22f, 0.87f, 0.43f), new Vector3(0.22f, 0.87f, 0.43f), 0.022f, c * 0.7f, Surf.Plaster, 5);
            if (roll < 0.25f)
            {
                // 열려 뒤로 젖혀진 뚜껑과 넘치는 봉지
                p.Ease(0, 0.72f, 0.47f, 0.62f, 0.045f, 0.66f, 0.015f, c * 0.8f, Surf.Plaster, 104f);
                p.Mark(0, 0.917f, 0, 0.56f, 0.6f, Vector3.up, Rgb(0.07f, 0.07f, 0.07f)); p.Sack(new Vector3(0, 0.9f, 0), new Vector3(0.55f, 0.24f, 0.48f), Quaternion.Euler(0, p.Next(0f, 90f), 0), Rgb(0.14f, 0.14f, 0.16f), Surf.Plaster, 0.2f);
            }
            else
            {
                float tip = roll < 0.45f ? 7f : 0f, up = Mathf.Sin(tip * Mathf.Deg2Rad) * 0.35f;
                p.Ease(0, 0.935f + up, 0, 0.66f, 0.05f, 0.73f, 0.02f, c * 0.82f, Surf.Plaster, tip);
                if (tip > 0f) p.Sack(new Vector3(0.05f, 0.91f, -0.18f), new Vector3(0.44f, 0.12f, 0.3f), Quaternion.identity, Rgb(0.7f, 0.69f, 0.64f), Surf.Plaster, 0.2f);
                else p.Box(0, 0.965f, -0.1f, 0.3f, 0.02f, 0.4f, c * 0.92f, Surf.Plaster);
            }
            p.Mark(0, 0.64f, -0.292f, 0.24f, 0.2f, new Vector3(0, -0.07f, -1f).normalized, s_Pane); p.Disc(0, 0.64f, -0.298f, 0.07f, 3, new Vector3(0, -0.07f, -1f).normalized, c * 0.7f);
            p.Blot(p.Next(-0.15f, 0.15f), 0.3f, -0.262f, 0.2f, 0.16f, Vector3.back, c * 0.62f, Surf.Plaster);
        }

        /// <summary>비닐로 감싼 짐이나 쌓은 종이 상자 (밑면 0.14m, 높이 h).</summary>
        static void WrappedLoad(StreetPen p, float h, Color wrap)
        {
            if (p.Roll(0.45f))
            {
                // 종이 상자를 켜켜이
                int rows = Mathf.Max(1, Mathf.RoundToInt(h / 0.38f));
                float one = h / rows;
                var card = Rgb(0.66f, 0.52f, 0.36f);
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < 4; k++)
                    {
                        if (r == rows - 1 && rows > 1 && p.Roll(0.2f)) continue;
                        float x = (k % 2 * 2 - 1) * 0.262f, z = (k / 2 * 2 - 1) * 0.288f;
                        var c = card * p.Next(0.88f, 1.12f);
                        p.Ease(x, 0.14f + one * (r + 0.5f), z, 0.515f, one - 0.012f, 0.565f, 0.012f, c, Surf.Plaster, 0, p.Next(-2f, 2f));
                        if (r == rows - 1) p.Mark(x, 0.141f + h - 0.005f, z, 0.06f, 0.5f, Vector3.up, Rgb(0.8f, 0.72f, 0.55f));
                    }
                foreach (float z in new[] { -0.3f, 0.3f }) foreach (float e in new[] { -1f, 1f }) p.Mark(e * 0.525f, 0.14f + h * 0.5f, z, 0.04f, h, new Vector3(e, 0, 0), s_Ink);
                return;
            }
            p.Ease(0, 0.14f + h * 0.5f, 0, 1.05f, h, 1.15f, 0.07f, wrap, Surf.Plaster, tex: 0.35f, worn: 0.4f);
            // 감긴 비닐의 주름과 조임끈
            for (int k = 0; k < 3; k++) foreach (float e in new[] { -1f, 1f }) { float y = 0.14f + h * (0.22f + k * 0.26f); p.Mark(0, y, e * 0.58f, 1.04f, 0.05f, new Vector3(0, 0, e), wrap * 1.18f, Surf.Plaster, e * (4f - k * 3f)); p.Mark(e * 0.53f, y, 0, 1.14f, 0.05f, new Vector3(e, 0, 0), wrap * 1.18f, Surf.Plaster, e * (k * 3f - 3f)); }
            foreach (float z in new[] { -0.28f, 0.28f })
            {
                p.Box(0, 0.147f + h * 0.5f, z, 1.07f, h + 0.014f, 0.05f, s_Ink, Surf.Plaster, tex: 0.1f);
            }
            p.Mark(0.2f, 0.14f + h * 0.6f, -0.585f, 0.26f, 0.2f, Vector3.back, s_Pane); p.Mark(0.2f, 0.14f + h * 0.62f, -0.589f, 0.18f, 0.06f, Vector3.back, s_Ink);
        }

        /// <summary>헌 바퀴 하나 (반지름 0.37, 두께 0.24). 맨 위의 것만 안쪽 구멍까지 만든다.</summary>
        void TireShape(Vector3 c, Quaternion r, bool top, Color rubber, Color tread)
        {
            var p = new StreetPen(m_Kit, c, r);
            p.Turned(0, -0.12f, 0, Pro(0.33f, 0f, 0.37f, 0.045f, 0.37f, 0.195f, 0.33f, 0.24f), 12, rubber, Surf.Metal, null, null, 0.25f);
            if (!top) return;
            p.Turned(0, 0.12f, 0, Pro(0.33f, 0f, 0.215f, -0.012f, 0.2f, -0.2f), 12, tread, Surf.Metal, Rgb(0.06f, 0.06f, 0.065f), null, 0.15f);
        }
    }
}
