using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>벽에 달거나 건 것.</summary>
    public enum WallFitting
    {
        Outlet, Switch, Conduit, Pipes, Vent, Poster, Chalkboard, Whiteboard, Shelf, Hooks, Mirror, Towels, Cupboard, Fuses, Calendar, Blueprint, Chart, Drape, Sconce, Rail, Pegs, Garland, Faces, Pattern, Notice, Phone, Plates,
    }

    /// <summary>문틀과 문짝, 창 둘레, 낡은 자리, 벽에 달린 것.</summary>
    public sealed partial class InnerWallPaint
    {
        static readonly Tint s_Iron = new Tint(0.2f, 0.21f, 0.22f), s_Steel = new Tint(0.58f, 0.6f, 0.6f), s_White = new Tint(0.84f, 0.82f, 0.75f), s_Plaster = new Tint(0.74f, 0.7f, 0.62f), s_Brass = new Tint(0.66f, 0.52f, 0.26f),
            s_Pipe = new Tint(0.52f, 0.5f, 0.46f), s_Rust = new Tint(0.48f, 0.28f, 0.16f), s_Skin = new Tint(0.86f, 0.7f, 0.58f), s_Red = new Tint(0.64f, 0.22f, 0.19f), s_Slate = new Tint(0.17f, 0.28f, 0.24f), s_Paper = new Tint(0.82f, 0.77f, 0.64f);
        static readonly Tint[] s_Cloths = { new Tint(0.62f, 0.26f, 0.24f), new Tint(0.28f, 0.4f, 0.48f), new Tint(0.7f, 0.56f, 0.28f), new Tint(0.36f, 0.46f, 0.32f), new Tint(0.52f, 0.36f, 0.48f), new Tint(0.76f, 0.7f, 0.6f) };

        readonly List<FacadeRect> m_Busy = new List<FacadeRect>();
        readonly Dictionary<WallFitting, int> m_Used = new Dictionary<WallFitting, int>();
        /// <summary>검사가 읽는다: 지금까지 단 것과 낡은 자리의 수.</summary>
        public readonly Dictionary<string, int> Count = new Dictionary<string, int>();
        void Tell(string k) { Count.TryGetValue(k, out int n); Count[k] = n + 1; }

        // ── 문 ─────────────────────────────

        /// <summary>문 위쪽의 문틀 (문 위의 벽과 함께 숨는다).</summary>
        void Header()
        {
            float w = m_S.U1 - m_S.U0, mid = (m_S.U0 + m_S.U1) * 0.5f, y = InnerWalls.DoorTop;
            Box(mid, y + 0.07f, w, 0.14f, 0f, 0.05f, m_Trim, 0.4f);
            if (m_Top - y > 0.3f) Box(mid, y + 0.155f, w, 0.03f, 0f, 0.07f, m_Trim * 0.88f, 0.4f, false);
            if (w > 3f && m_H > 3.1f)
            {
                // 넓은 문: 말아 올린 덧문의 통과 손잡이 사슬
                float r = Math.Min(0.42f, m_Top - y - 0.16f);
                Box(mid, y + 0.17f + r * 0.5f, w, r, 0f, 0.3f, new Tint(0.46f, 0.49f, 0.49f), 0.7f);
                for (float k = 0.1f; k < r - 0.03f; k += 0.1f) Put(m_S.U0, y + 0.17f + k, m_S.U1, y + 0.18f + k, 0.302f, new Tint(0.3f, 0.32f, 0.32f), 0.2f);
            }
            else if (m_Top - y > 0.62f && m_S.Use != RoomUse.Home && m_S.Use != RoomUse.Bed && m_S.Use != RoomUse.Cabin)
            {
                // 문패
                string t = m_S.Use == RoomUse.Ward || m_S.Use == RoomUse.Lab ? Any("진료", "처치", "약제") : m_S.Use == RoomUse.Works ? Any("기계", "작업", "전기") : m_S.Use == RoomUse.School ? Any("1반", "2반", "음악") : m_S.Use == RoomUse.Bath ? "세면" : m_S.Use == RoomUse.Kitchen ? "주방" : m_S.Use == RoomUse.Hotel ? (100 + m_R.Next(1, 30)).ToString() : Any("안내", "관리", "대기");
                Box(mid, y + 0.33f, 0.24f + t.Length * 0.2f, 0.26f, 0f, 0.03f, m_B * 0.8f, 0.2f);
                Write(t, mid, y + 0.33f, 0.17f, 0.2f, 0.022f, 0.033f, s_White);
            }
        }

        void Jambs()
        {
            m_Busy.Clear(); m_Busy.AddRange(m_S.Taken);
            float top = Math.Min(InnerWalls.DoorTop + 0.14f, m_Top - 0.02f);
            void Side(float edge, float dir, InnerLeaf leaf)
            {
                Box(edge + dir * InnerWalls.Casing * 0.5f, (Floor + top) * 0.5f, InnerWalls.Casing, top - Floor, 0f, 0.052f, m_Trim, 0.4f);
                Box(edge + dir * InnerWalls.Casing * 0.5f, Floor + 0.11f, InnerWalls.Casing + 0.01f, 0.22f, 0f, 0.056f, m_Trim * 0.85f, 0.4f, false);
                m_Busy.Add(new FacadeRect(Math.Min(edge, edge + dir * 0.17f), 0f, Math.Max(edge, edge + dir * 0.17f), top + 0.05f));
                if (leaf.Wide > 0f) Leaf(edge + dir * 0.03f, dir, leaf);
            }
            if (m_S.Door0 && m_S.U1 - m_S.U0 > InnerWalls.Casing) Side(m_S.U0, 1f, m_S.Leaf0);
            if (m_S.Door1 && m_S.U1 - m_S.U0 > InnerWalls.Casing * 2f) Side(m_S.U1, -1f, m_S.Leaf1);
        }

        /// <summary>벽에 붙게 젖혀 둔 문짝. 돌쩌귀는 문 쪽, 손잡이는 반대쪽 끝에 있다.</summary>
        void Leaf(float hinge, float dir, InnerLeaf leaf)
        {
            const float O0 = 0.058f, O1 = 0.1f, Y0 = 0.12f, Y1 = 2.44f;
            float w = leaf.Wide, u = hinge + dir * w * 0.5f, a = u - w * 0.5f, b = u + w * 0.5f;
            Tell("문짝");
            var look = m_In.Of.Look;
            var c = m_Door;
            void Inset(float u0, float y0, float u1, float y1, Tint t, float tex = 0.4f) => Put(a + u0 * w, y0, a + u1 * w, y1, O1 + 0.002f, t, tex);
            if (look == PlanLook.Hospital || look == PlanLook.Lab)
            {
                Box(u, (Y0 + Y1) * 0.5f, w, Y1 - Y0, O0, O1, c, 0.3f);
                Inset(0.3f, 1.45f, 0.7f, 2.05f, s_Steel); Inset(0.35f, 1.49f, 0.65f, 2.01f, new Tint(0.3f, 0.4f, 0.44f), 0f);
                Inset(0.02f, Y0, 0.98f, 0.5f, s_Steel * 0.95f, 0.6f); Inset(0.04f, 1f, 0.96f, 1.09f, c * 0.72f);
            }
            else if (look == PlanLook.Factory || look == PlanLook.Metal || look == PlanLook.Stone && m_S.Use == RoomUse.Guard)
            {
                Box(u, (Y0 + Y1) * 0.5f, w, Y1 - Y0, O0, O1, c, 0.8f);
                foreach (float y in new[] { 0.35f, 1.28f, 2.2f }) Inset(0.04f, y, 0.96f, y + 0.07f, c * 0.74f);
                int n = Math.Max(3, (int)(w / 0.16f));
                for (int k = 0; k < n; k += 2) Inset(k / (float)n, 0.55f, (k + 1f) / n, 0.72f, new Tint(0.76f, 0.6f, 0.18f), 0.5f);
                if (leaf.Seed % 3 == 0) { string t = Any("위험", "금연", "잠금"); Write(t, u, 1.72f, 0.24f, 0.3f, 0.034f, O1 + 0.003f, s_White); }
                Blob(u + w * 0.3f * (leaf.Seed % 2 == 0 ? 1f : -1f), 0.95f, 0.1f, 0.14f, O1 + 0.002f, s_Rust, s_Rust * 1.15f, 0.9f, 8);
            }
            else if (look == PlanLook.Cabin || m_S.Use == RoomUse.Store)
            {
                int n = Math.Max(3, (int)Math.Round(w / 0.2f));
                for (int k = 0; k < n; k++) Box(a + w * (k + 0.5f) / n, (Y0 + Y1) * 0.5f, w / n - 0.008f, Y1 - Y0 - (k * 7 + leaf.Seed) % 3 * 0.02f, O0, O1, c * (0.86f + (k * 5 + leaf.Seed) % 4 * 0.09f), 0.8f, false);
                Inset(0.02f, 0.4f, 0.98f, 0.54f, c * 0.62f); Inset(0.02f, 1.95f, 0.98f, 2.09f, c * 0.62f);
                Line(a + w * 0.1f, 0.54f, a + w * 0.9f, 1.95f, 0.12f, 0.12f, O1 + 0.003f, c * 0.66f);
            }
            else if (look == PlanLook.Glass || look == PlanLook.Shop || look == PlanLook.Office && leaf.Seed % 2 == 0)
            {
                Box(u, (Y0 + Y1) * 0.5f, w, Y1 - Y0, O0, O1, c, 0.3f);
                Inset(0.12f, 0.95f, 0.88f, 2.3f, new Tint(0.34f, 0.44f, 0.47f), 0f); Inset(0.49f, 0.95f, 0.51f, 2.3f, c); Inset(0.12f, 1.6f, 0.88f, 1.64f, c);
                Inset(0.14f, 0.28f, 0.86f, 0.82f, c * 0.78f);
                if (leaf.Seed % 3 == 0) { Box(u, 1.86f, 0.34f, 0.2f, O1, O1 + 0.012f, s_White, 0.1f); Write(Any("닫힘", "외출"), u, 1.86f, 0.12f, 0.15f, 0.018f, O1 + 0.014f, s_Red); }
            }
            else
            {
                // 널을 끼운 나무 문
                Box(u, (Y0 + Y1) * 0.5f, w, Y1 - Y0, O0, O1, c, 0.6f);
                foreach (var (l, h) in new[] { (0.3f, 1f), (1.16f, 1.56f), (1.7f, 2.3f) })
                {
                    if (w > 0.8f) { Inset(0.1f, l, 0.47f, h, c * 0.66f); Inset(0.13f, l + 0.04f, 0.44f, h - 0.04f, c * 1.12f); Inset(0.53f, l, 0.9f, h, c * 0.66f); Inset(0.56f, l + 0.04f, 0.87f, h - 0.04f, c * 1.12f); }
                    else { Inset(0.16f, l, 0.84f, h, c * 0.66f); Inset(0.21f, l + 0.04f, 0.79f, h - 0.04f, c * 1.12f); }
                }
                if (leaf.Seed % 4 == 0) Scratch(u, 0.75f, 0.3f, 0.5f, O1 + 0.006f, c * 1.45f);
            }
            float knob = hinge + dir * (w - 0.1f);
            Box(knob, 1.1f, 0.07f, 0.2f, O1, O1 + 0.012f, s_Brass * 0.8f, 0.2f, false); Box(knob - dir * 0.03f, 1.12f, 0.13f, 0.035f, O1 + 0.012f, O1 + 0.05f, s_Brass, 0.1f);
            foreach (float y in new[] { 0.45f, 1.3f, 2.1f }) Box(hinge + dir * 0.02f, y, 0.05f, 0.12f, 0.05f, O1 + 0.006f, s_Iron * 1.6f, 0.2f, false);
        }

        // ── 창 ─────────────────────────────

        void Window(FacadeRect q)
        {
            float w = q.U1 - q.U0, h = q.Y1 - q.Y0, mid = (q.U0 + q.U1) * 0.5f;
            float l = Math.Max(m_S.U0, q.U0 - 0.17f), r = Math.Min(m_S.U1, q.U1 + 0.17f);
            m_Busy.Add(new FacadeRect(q.U0 - 0.34f, q.Y0 - 0.34f, q.U1 + 0.34f, Math.Min(m_Top, q.Y1 + 0.34f)));
            bool strip = m_In.Look.Windows == 2;
            // 창 앞의 가구가 창턱보다 높으면 그 위로만 단다. 옷장처럼 창을 다 막아서면 달지 않는다
            float tall = 0f;
            foreach (var t in m_S.Taken) if (t.U0 < q.U1 + 0.3f && t.U1 > q.U0 - 0.3f && t.Y1 > 0.4f) tall = Math.Max(tall, t.Y1);
            bool behind = tall > q.Y1 - 0.45f, near = tall > q.Y0 - 0.1f;
            // 안쪽 창틀
            Box((l + q.U0 - 0.085f) * 0.5f, (q.Y0 + q.Y1) * 0.5f, q.U0 - 0.085f - l, h + 0.24f, 0f, 0.042f, m_Trim, 0.4f); Box((r + q.U1 + 0.085f) * 0.5f, (q.Y0 + q.Y1) * 0.5f, r - q.U1 - 0.085f, h + 0.24f, 0f, 0.042f, m_Trim, 0.4f);
            if (q.Y1 + 0.18f < m_Top) Box((l + r) * 0.5f, q.Y1 + 0.135f, r - l + 0.02f, 0.09f, 0f, 0.055f, m_Trim, 0.4f);
            if (strip)
            {
                Open(q, q.U0, q.Y0, q.U1, q.Y1, tall);
                // 높은 창: 여닫는 쇠줄과 벽으로 흘러내린 물때
                Streaks(mid, q.Y0 - 0.1f, w * 0.8f, Math.Min(1.1f, q.Y0 - Math.Max(m_Band, 0.1f) - 0.2f), m_S.Use == RoomUse.Works || m_S.Use == RoomUse.Store ? s_Rust : m_A * 0.55f, 4);
                if (q.Y0 > 1.7f && !Hits(new FacadeRect(q.U1 - 0.16f, 0f, q.U1 - 0.02f, q.Y0 - 0.4f))) Line(q.U1 - 0.1f, q.Y0 - 0.02f, q.U1 - 0.08f, Math.Max(1.3f, m_Band + 0.1f), 0.016f, 0.016f, 0.095f, s_Iron * 1.5f);
                return;
            }
            int sum = m_Mood.Curtains + m_Mood.Blinds + m_Mood.Boards + m_Mood.Sheets, roll = m_R.Next(Math.Max(sum, 88));
            bool cloth = roll < m_Mood.Curtains && !behind && m_S.Use != RoomUse.Works && m_S.Use != RoomUse.Store;
            // 창턱과 그 밑의 받침널, 창턱에 놓인 것
            Box((l + r) * 0.5f, q.Y0 - 0.055f, r - l + 0.06f, 0.04f, 0f, near ? 0.056f : cloth ? 0.115f : 0.15f, m_Trim * 1.05f, 0.4f);
            Box((l + r) * 0.5f, q.Y0 - 0.13f, r - l - 0.04f, 0.1f, 0f, 0.056f, m_Trim * 0.9f, 0.4f);
            if (!cloth && !near && Odds(45)) Trinket(Rnd(q.U0 + 0.1f, q.U1 - 0.1f), q.Y0 - 0.035f, 0.1f, 0.05f);
            if (behind) { Open(q, q.U0, q.Y0, q.U1, q.Y1, tall); return; }
            if (cloth) { Curtain(q, tall); Open(q, q.U0 + w * 0.2f, q.Y0, q.U1 - w * 0.2f, q.Y1, tall); }
            else if ((roll -= m_Mood.Curtains) < m_Mood.Blinds)
            {
                Tell("가림살");
                Box(mid, q.Y1 + 0.03f, w + 0.06f, 0.07f, 0.04f, 0.1f, s_White * 0.9f, 0.2f);
                int n = Any(3, 4, 5, 6), broken = m_R.Next(9);
                var c = Any(s_White, new Tint(0.6f, 0.62f, 0.58f), new Tint(0.66f, 0.56f, 0.42f));
                for (int k = 0; k < n; k++) Panel(mid, q.Y1 - 0.045f - k * 0.075f, w - 0.02f, 0.052f, 0.06f + k % 2 * 0.004f, c * (k % 2 == 0 ? 1f : 0.88f), k == broken ? 0.09f : 0f);
                Panel(mid, q.Y1 - 0.045f - n * 0.075f, w - 0.02f, 0.03f, 0.066f, c * 0.7f);
                Line(q.U1 - 0.08f, q.Y1, q.U1 - 0.08f, Math.Max(tall, q.Y0 + 0.3f), 0.01f, 0.01f, 0.075f, s_White);
                Open(q, q.U0, q.Y0, q.U1, q.Y1 - 0.06f - n * 0.075f, tall);
            }
            else if ((roll -= m_Mood.Blinds) < m_Mood.Boards)
            {
                Tell("판자");
                int n = Any(2, 2, 3);
                for (int k = 0; k <= n; k++) Open(q, q.U0, k == 0 ? q.Y0 : q.Y0 + h * (k - 0.5f) / n + 0.09f, q.U1, k == n ? q.Y1 : q.Y0 + h * (k + 0.5f) / n - 0.09f, tall);
                for (int k = 0; k < n; k++)
                {
                    float y = q.Y0 + h * (k + 0.5f) / n + Rnd(-0.05f, 0.05f), lean = Rnd(-0.12f, 0.12f), wide = Math.Min(w + 0.28f, 2f * Math.Min(mid - m_S.U0, m_S.U1 - mid) - 0.02f);
                    if (y - 0.2f < tall) continue;
                    var c = m_Mood.Woods[m_R.Next(m_Mood.Woods.Length)] * Rnd(0.85f, 1.2f);
                    Panel(mid, y - 0.012f, wide, 0.15f, 0.058f, c * 0.45f, lean); Panel(mid, y, wide, 0.14f, 0.066f, c, lean, 0.8f);
                    foreach (float s in new[] { -1f, 1f }) { float du = s * (wide * 0.5f - 0.06f); Panel(mid + du * (float)Math.Cos(lean), y + du * (float)Math.Sin(lean), 0.025f, 0.025f, 0.069f, s_Iron, 0.785f); }
                }
            }
            else if ((roll -= m_Mood.Boards) < m_Mood.Sheets)
            {
                // 테이프로 붙인 신문지
                Tell("신문지");
                bool high = near || Odds(50);
                Open(q, q.U0, high ? q.Y0 : q.Y0 + 0.48f, q.U1, high ? q.Y1 - 0.45f : q.Y1, tall);
                for (int k = 0; k < 2; k++)
                {
                    float u = q.U0 + w * (k == 0 ? 0.27f : 0.72f), y = high ? q.Y1 - 0.24f : q.Y0 + 0.24f + k * 0.05f, lean = Rnd(-0.08f, 0.08f);
                    Panel(u, y, w * 0.42f, 0.42f, 0.044f + k * 0.003f, s_Paper * (1f - k * 0.08f), lean);
                    for (int i = 0; i < 4; i++) Panel(u, y + 0.13f - i * 0.085f, w * 0.32f, i == 0 ? 0.045f : 0.02f, 0.046f + k * 0.003f, s_Iron * 1.8f, lean);
                }
            }
            else Open(q, q.U0, q.Y0, q.U1, q.Y1, tall);
        }

        void Curtain(FacadeRect q, float tall)
        {
            Tell("커튼");
            float w = q.U1 - q.U0, rod = Math.Min(q.Y1 + 0.27f, m_Top - 0.06f);
            float l = Math.Max(m_S.U0 + 0.01f, q.U0 - 0.28f), r = Math.Min(m_S.U1 - 0.01f, q.U1 + 0.28f);
            var c = s_Cloths[InnerWalls.SeedOf(m_In.Of, m_S.Room, 41) % s_Cloths.Length];
            Box((l + r) * 0.5f, rod, r - l, 0.03f, 0.125f, 0.155f, s_Brass * 0.8f, 0.2f);
            foreach (float e in new[] { l, r }) Box(e + (e == l ? 0.02f : -0.02f), rod, 0.04f, 0.07f, 0f, 0.165f, s_Brass * 0.7f, 0.2f);
            int torn = m_R.Next(6);
            float foot = Math.Max(tall + 0.03f, Odds(35) ? q.Y0 - 0.2f : Math.Max(0.3f, q.Y0 - 0.62f));
            for (int side = 0; side < 2; side++)
            {
                if (torn == side) continue;   // 한쪽이 떨어진 창도 있다
                float a = side == 0 ? l + 0.03f : q.U1 - w * 0.2f, b = side == 0 ? q.U0 + w * 0.2f : r - 0.03f;
                // 걷는 은신처에서는 흔들리는 천으로 따로 단다
                if (Loose != null) { Loose.Add(new LooseCurtain(a, b, foot, rod, side * 1.9f + l, c)); continue; }
                const int N = 5;
                for (int k = 0; k < N; k++)
                {
                    float u0 = a + (b - a) * k / N, u1 = a + (b - a) * (k + 1) / N, o0 = k % 2 == 0 ? 0.122f : 0.168f, o1 = k % 2 == 0 ? 0.168f : 0.122f, low = foot + (torn == 3 ? Rnd(0f, 0.3f) : Rnd(0f, 0.03f));
                    var t = c * (k % 2 == 0 ? 1.08f : 0.76f);
                    m_Pen.Quad(new WallPoint(u0, low, o0), new WallPoint(u0, rod, o0), new WallPoint(u1, rod, o1), new WallPoint(u1, low, o1), s_Front, t * 0.82f, t, t, t * 0.82f, 0.4f);
                    // 아랫단
                    m_Pen.Quad(new WallPoint(u0, low + 0.05f, o0 + 0.003f), new WallPoint(u0, low + 0.1f, o0 + 0.003f), new WallPoint(u1, low + 0.1f, o1 + 0.003f), new WallPoint(u1, low + 0.05f, o1 + 0.003f), s_Front, s_Paper * 0.9f, s_Paper * 0.9f, s_Paper * 0.8f, s_Paper * 0.8f, 0.2f);
                }
            }
            if (m_Style % 2 == 0)
                // 위쪽의 짧은 주름 천
                for (int k = 0; k < 8; k++) { float u0 = l + (r - l) * k / 8f, u1 = l + (r - l) * (k + 1) / 8f; var t = c * (k % 2 == 0 ? 0.95f : 0.7f); m_Pen.Quad(new WallPoint(u0, rod - 0.2f, 0.172f), new WallPoint(u0, rod + 0.02f, 0.172f), new WallPoint(u1, rod + 0.02f, 0.172f), new WallPoint(u1, rod - 0.2f, 0.172f), s_Front, t, t, t, t, 0.4f); }
        }

        /// <summary>창턱과 선반에 놓는 작은 것: 화분, 인형 머리, 깡통, 병.</summary>
        void Trinket(float u, float y, float o, float half)
        {
            switch (m_R.Next(4))
            {
                case 0: Box(u, y + 0.05f, 0.1f, 0.1f, o - half, o + half * 0.8f, new Tint(0.6f, 0.34f, 0.22f)); for (int k = 0; k < 3; k++) Line(u + (k - 1) * 0.02f, y + 0.1f, u + (k - 1) * 0.07f, y + 0.22f - k % 2 * 0.04f, 0.03f, 0.05f, o, new Tint(0.3f, 0.43f, 0.24f) * (0.85f + k * 0.15f)); break;
                case 1: Box(u, y + 0.07f, 0.11f, 0.12f, o - half, o + half * 0.7f, s_Skin); Box(u, y + 0.125f, 0.135f, 0.06f, o - half, o + half * 0.95f, Any(new Tint(0.4f, 0.26f, 0.18f), new Tint(0.7f, 0.52f, 0.26f), s_Red)); foreach (float s in new[] { -0.025f, 0.025f }) Panel(u + s, y + 0.065f, 0.018f, 0.022f, o + half * 0.7f + 0.003f, s_Iron); break;
                case 2: Box(u, y + 0.055f, 0.08f, 0.11f, o - half * 0.8f, o + half * 0.8f, s_Steel); Put(u - 0.04f, y + 0.03f, u + 0.04f, y + 0.08f, o + half * 0.8f + 0.002f, Any(s_Cloths), 0.2f); break;
                default: Box(u, y + 0.07f, 0.06f, 0.14f, o - half * 0.6f, o + half * 0.6f, new Tint(0.26f, 0.42f, 0.34f), 0.1f); Box(u, y + 0.165f, 0.025f, 0.05f, o - half * 0.25f, o + half * 0.25f, new Tint(0.26f, 0.42f, 0.34f), 0.1f); break;
            }
        }

        // ── 낡은 자리 ─────────────────────────

        /// <summary>가운데와 가장자리의 빛깔이 다른 들쭉날쭉한 얼룩 (면은 sides).</summary>
        void Blob(float u, float y, float rx, float ry, float o, Tint core, Tint rim, float tex, int sides = 12, float jitter = 0.28f)
        {
            sides &= ~1;
            var q = new WallPoint[sides];
            for (int i = 0; i < sides; i++) { double a = i * Math.PI * 2.0 / sides; float k = 1f - (float)m_R.NextDouble() * jitter; q[i] = new WallPoint(u + (float)Math.Cos(a) * rx * k, y + (float)Math.Sin(a) * ry * k, o); }
            var c = Dim(core, y); rim = Dim(rim, y);
            for (int i = 0; i < sides; i += 2) m_Pen.Quad(new WallPoint(u, y, o), q[i], q[i + 1], q[(i + 2) % sides], s_Front, c, rim, rim, rim, tex);
        }

        /// <summary>아래로 흘러내리며 옅어지는 자국.</summary>
        void Streaks(float u, float top, float wide, float drop, Tint c, int n)
        {
            if (drop < 0.15f) return;
            bool even = m_S.Finish != WallFinish.Paper || m_Style == 3;
            for (int k = 0; k < n; k++)
            {
                float a = u + Rnd(-0.5f, 0.5f) * wide, w = Rnd(0.03f, 0.09f), l = drop * Rnd(0.45f, 1f);
                if (a - w < m_S.U0 || a + w > m_S.U1) continue;
                Tint hi = Tint.Mix(m_A, c, 0.55f), lo = even ? m_A : Tint.Mix(m_A, c, 0.18f);
                m_Pen.Quad(new WallPoint(a - w, top, WearO), new WallPoint(a + w, top, WearO), new WallPoint(a + w * 0.35f, top - l, WearO), new WallPoint(a - w * 0.35f, top - l, WearO), s_Front, hi, hi, lo, lo, 0.5f);
            }
        }

        void Scratch(float u, float y, float wide, float high, float o, Tint c) { for (int k = 0; k < 4; k++) { float a = u - wide * 0.5f + wide * k / 3f; Line(a, y + high * 0.5f, a + 0.05f, y - high * 0.5f + Rnd(0f, 0.15f), 0.016f, 0.005f, o, c); } }

        readonly List<FacadeRect> m_Worn = new List<FacadeRect>();

        bool Spot(float wide, float high, float lo, float hi, out float u, out float y)
        {
            u = y = 0f;
            lo = Math.Max(lo, Math.Max(m_Band, Floor + 0.15f) + 0.04f); hi = Math.Min(hi, m_Top - 0.28f);
            if (m_S.U1 - m_S.U0 < wide + 0.1f || hi - lo < high) return false;
            for (int t = 0; t < 6; t++)
            {
                u = Rnd(m_S.U0 + wide * 0.5f + 0.02f, m_S.U1 - wide * 0.5f - 0.02f); y = Rnd(lo + high * 0.5f, hi - high * 0.5f);
                var q = FacadeRect.At(u, y, wide, high);
                if (!Clear(q.U0, q.Y0, q.U1, q.Y1) || m_Worn.Exists(o => o.Hits(q))) continue;
                m_Worn.Add(q);
                return true;
            }
            return false;
        }

        void Scars()
        {
            m_Worn.Clear();
            float w = m_S.U1 - m_S.U0;
            if (w < 0.5f) return;
            bool wood = m_S.Finish == WallFinish.Planks, metal = m_S.Finish == WallFinish.Sheet, tile = m_S.Finish == WallFinish.Tile;
            if (m_In.Place == MapLayout.Marsh) Tide();
            if (m_In.Place == MapLayout.Snow) Rime();
            float want = w * 0.42f * m_Mood.Wear;
            int n = Math.Min(14, (int)want + (m_R.NextDouble() < want - (int)want ? 1 : 0)), sum = 0;
            foreach (var e in m_Mood.Scars) sum += e.weight;
            for (; n > 0; n--)
            {
                int roll = m_R.Next(sum);
                WallWear k = 0;
                foreach (var e in m_Mood.Scars) { k = e.kind; if ((roll -= e.weight) < 0) break; }
                if ((wood || metal) && (k == WallWear.Peel || k == WallWear.Brick || k == WallWear.Crack)) k = metal ? WallWear.Rust : WallWear.Stain;
                if (tile && (k == WallWear.Peel || k == WallWear.Ghost)) k = WallWear.Mold;
                if (m_S.Finish == WallFinish.Block && k == WallWear.Brick || m_S.Finish == WallFinish.Stone && (k == WallWear.Brick || k == WallWear.Peel)) k = WallWear.Crack;
                Scar(k);
                Tell("낡음" + k);
            }
        }

        void Scar(WallWear kind)
        {
            float u, y;
            switch (kind)
            {
                case WallWear.Peel:
                {
                    // 벗겨진 자리: 밝은 회벽이 드러나고 가장자리가 말려 있다
                    float w = Rnd(0.4f, 1.1f), h = Rnd(0.35f, 0.95f);
                    if (!Spot(w, h, 0.3f, 9f, out u, out y)) return;
                    Blob(u, y, w * 0.5f, h * 0.5f, WearO, s_Plaster, Tint.Mix(s_Plaster, m_A, 0.25f) * 0.9f, 0.9f, 14, 0.42f);
                    Blob(u + w * 0.05f, y - h * 0.05f, w * 0.26f, h * 0.24f, FineO, s_Plaster * 0.84f, s_Plaster * 0.92f, 1f, 10, 0.4f);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = u + Rnd(-0.3f, 0.3f) * w, t = y + Rnd(0.05f, 0.36f) * h, s = Rnd(0.06f, 0.13f);
                        m_Pen.Quad(new WallPoint(a - s, t, FineO), new WallPoint(a + s, t, FineO), new WallPoint(a + s * 0.7f, t - s * 1.3f, 0.045f), new WallPoint(a - s * 0.5f, t - s * 1.1f, 0.055f), new WallPoint(0f, 0.3f, 1f), m_A * 0.95f, m_A * 0.95f, m_A * 1.12f, m_A * 1.12f, 0.3f);
                    }
                    return;
                }
                case WallWear.Brick:
                {
                    float w = Rnd(0.7f, 1.3f), h = Rnd(0.5f, 0.9f);
                    if (!Spot(w, h, 0.3f, 9f, out u, out y)) return;
                    Blob(u, y, w * 0.5f, h * 0.5f, WearO, new Tint(0.52f, 0.48f, 0.42f), s_Plaster * 0.95f, 1f, 14, 0.25f);
                    const float L = 0.22f, H = 0.085f;
                    var c = new Tint(0.57f, 0.32f, 0.24f);
                    int row = 0;
                    for (float v = y - h * 0.36f; v < y + h * 0.36f; v += H, row++)
                        for (float a = u - w * 0.42f + (row & 1) * L * 0.5f; a < u + w * 0.42f - L; a += L)
                        {
                            float dx = Math.Max(Math.Abs(a - u), Math.Abs(a + L - u)) / (w * 0.4f), dy = Math.Max(Math.Abs(v - y), Math.Abs(v + H - y)) / (h * 0.4f);
                            if (dx * dx + dy * dy < 1f) Put(a + 0.007f, v + 0.007f, a + L - 0.007f, v + H - 0.007f, FineO, c * Rnd(0.75f, 1.2f), 1f);
                        }
                    return;
                }
                case WallWear.Crack:
                {
                    // 천장이나 창 모서리에서 내려오는 금
                    if (!Spot(0.8f, 1f, 0.3f, 9f, out u, out y)) return;
                    var c = m_A * 0.36f;
                    float x = u + Rnd(-0.2f, 0.2f), v = y + 0.48f, lean = Rnd(-0.1f, 0.1f), t = Rnd(0.02f, 0.034f);
                    for (int k = 0; k < 7; k++)
                    {
                        float nx = Math.Max(u - 0.38f, Math.Min(u + 0.38f, x + lean + Rnd(-0.11f, 0.11f))), nv = v - Rnd(0.09f, 0.15f);
                        if (nv < y - 0.5f) break;
                        Line(x, v, nx, nv, t, t * 0.8f, FineO, c);
                        if (k % 2 == 1) { float s = Any(-1f, 1f) * Rnd(0.1f, 0.24f); Line(nx, nv, Math.Max(u - 0.4f, Math.Min(u + 0.4f, nx + s)), Math.Max(y - 0.5f, nv - Rnd(0.03f, 0.14f)), t * 0.6f, 0.003f, FineO, c); }
                        x = nx; v = nv; t *= 0.86f;
                    }
                    return;
                }
                case WallWear.Stain: case WallWear.Rust:
                {
                    float w = Rnd(0.4f, 1f), h = Rnd(0.6f, 1.2f);
                    if (!Spot(w, h, 0.5f, 9f, out u, out y)) return;
                    var c = kind == WallWear.Rust ? s_Rust : new Tint(0.42f, 0.35f, 0.24f);
                    if (kind == WallWear.Rust) { Box(u, y + h * 0.5f - 0.04f, w * 0.7f, 0.05f, 0f, 0.035f, s_Rust * 1.15f, 1f); Streaks(u, y + h * 0.5f - 0.06f, w * 0.66f, h * 0.8f, c, 6); }
                    else { Blob(u, y + h * 0.3f, w * 0.48f, h * 0.18f, WearO, Tint.Mix(m_A, c, 0.35f), Tint.Mix(m_A, c, 0.5f), 0.6f, 14, 0.3f); Blob(u, y + h * 0.3f, w * 0.38f, h * 0.13f, FineO, Tint.Mix(m_A, c, 0.16f), Tint.Mix(m_A, c, 0.28f), 0.6f, 12, 0.3f); if (m_S.Finish != WallFinish.Paper) Streaks(u, y + h * 0.26f, w * 0.6f, h * 0.7f, c, 4); }
                    return;
                }
                case WallWear.Soot:
                {
                    float w = Rnd(0.6f, 1.5f), h = Rnd(0.4f, 0.9f);
                    if (!Spot(w, h, 0.4f, 9f, out u, out y)) return;
                    bool even = m_S.Finish == WallFinish.Paint;
                    Blob(u, y, w * 0.5f, h * 0.5f, WearO, Tint.Mix(m_A, s_Iron, 0.62f), even ? m_A : Tint.Mix(m_A, s_Iron, 0.18f), 0.8f, 14, 0.3f);
                    return;
                }
                case WallWear.Mold: case WallWear.Moss:
                {
                    // 구석과 바닥에서 번져 오르는 점들
                    bool moss = kind == WallWear.Moss;
                    float w = Rnd(0.6f, 1.3f), h = Rnd(0.4f, 1f);
                    if (!Spot(w, h, 0f, moss ? 1.9f : 9f, out u, out y)) return;
                    var c = moss ? new Tint(0.32f, 0.42f, 0.2f) : new Tint(0.2f, 0.25f, 0.19f);
                    Blob(u, y - h * 0.16f, w * 0.44f, h * 0.3f, WearO, Tint.Mix(m_A, c, 0.55f), Tint.Mix(m_A, c, 0.22f), 1f, 14, 0.4f);
                    for (int k = moss ? 12 : 16; k > 0; k--)
                    {
                        float f = (float)m_R.NextDouble(), a = u + Rnd(-0.44f, 0.44f) * w * (1f - f * 0.5f), s = Rnd(0.03f, moss ? 0.12f : 0.08f) * (1.1f - f * 0.5f);
                        Panel(a, y - h * 0.42f + f * h * 0.82f, s, s * 0.9f, FineO + (moss ? k % 3 * 0.006f : 0f), c * Rnd(0.75f, 1.35f), Rnd(0f, 1.5f), 1f);
                    }
                    return;
                }
                case WallWear.Frost:
                {
                    float w = Rnd(0.6f, 1.4f), h = Rnd(0.45f, 0.9f);
                    if (!Spot(w, h, 0f, 9f, out u, out y)) return;
                    var c = new Tint(0.84f, 0.9f, 0.96f);
                    Blob(u, y, w * 0.34f, h * 0.34f, WearO, Tint.Mix(m_A, c, 0.75f), Tint.Mix(m_A, c, 0.35f), 0.2f, 12, 0.45f);
                    for (int k = 0; k < 11; k++) { double a = k * 0.571 + Rnd(-0.2f, 0.2f); float r0 = Rnd(0.1f, 0.3f), r1 = Rnd(0.34f, 0.49f); Line(u + (float)Math.Cos(a) * w * r0, y + (float)Math.Sin(a) * h * r0, u + (float)Math.Cos(a) * w * r1, y + (float)Math.Sin(a) * h * r1, 0.045f, 0.004f, FineO, c); }
                    return;
                }
                case WallWear.Ghost:
                {
                    // 액자가 걸려 있던 자리만 덜 바랬다
                    float w = Rnd(0.4f, 0.9f), h = Rnd(0.4f, 0.8f);
                    if (!Spot(w + 0.05f, h + 0.1f, 1.1f, 2.4f, out u, out y)) return;
                    Panel(u, y, w, h, WearO, m_A * 0.84f, 0f, 0.4f); Panel(u, y, w - 0.05f, h - 0.05f, FineO, m_A * 1.13f, 0f, 0.4f);
                    Box(u, y + h * 0.5f - 0.03f, 0.02f, 0.02f, 0f, 0.03f, s_Iron, 0f, false);
                    return;
                }
                default:
                {
                    string t = FacadeRules.Scrawls[m_R.Next(FacadeRules.Scrawls.Length)];
                    float s = Rnd(0.16f, 0.24f), w = t.Length * s * 1.02f + 0.1f;
                    if (!Spot(w, s + 0.16f, 0.9f, 2.2f, out u, out y)) return;
                    Write(t, u, y, s, s, 0.024f, FineO, Any(s_Red, s_Iron, new Tint(0.24f, 0.36f, 0.56f), s_White));
                    return;
                }
            }
        }

        /// <summary>늪지: 물이 차올랐던 높이까지 누렇게 뜬 벽. 한 건물 안에서는 같은 높이다.</summary>
        void Tide()
        {
            float y = Math.Max(m_Band, 0.3f) + 0.25f + InnerWalls.Seed((int)m_In.Of.X0, (int)m_In.Of.Z0, 51) % 30 * 0.01f;
            var c = Tint.Mix(m_A, new Tint(0.3f, 0.29f, 0.18f), 0.5f);
            for (float u = m_S.U0; u < m_S.U1 - 0.01f;)
            {
                float e = Math.Min(m_S.U1, u + Rnd(0.5f, 1f)), v = y + Rnd(-0.04f, 0.04f);
                Fill(u, v - 0.12f, e, v, WearO, c, 0.7f); Fill(u, v - 0.02f, e, v + 0.012f, FineO, c * 0.6f, 0.5f);
                u = e;
            }
            if (Odds(70)) Fill(m_S.U0, y - 0.3f, m_S.U1, y - 0.28f, FineO, c * 0.75f, 0.5f);
        }

        /// <summary>고원: 바깥벽의 안쪽 위 구석에 하얗게 앉은 서리.</summary>
        void Rime()
        {
            if (!m_P.Wall.Outer) return;
            var c = new Tint(0.86f, 0.92f, 0.97f);
            for (float u = m_S.U0; u < m_S.U1 - 0.05f; u += 0.3f)
            {
                float e = Math.Min(m_S.U1, u + 0.3f), d = Rnd(0.05f, 0.2f);
                float top = m_Top - 0.26f;
                if (!Clear(u, top - d, e, top - 0.01f)) continue;
                m_Pen.Quad(new WallPoint(u, top, FineO), new WallPoint(e, top, FineO), new WallPoint((u + e) * 0.5f, top - d, FineO), new WallPoint((u + e) * 0.5f, top - d, FineO), s_Front, c, c, Tint.Mix(m_A, c, 0.6f), Tint.Mix(m_A, c, 0.6f), 0.1f);
            }
        }

        // ── 벽에 단 것 ─────────────────────────

        bool Hits(FacadeRect q) { foreach (var t in m_Busy) if (t.Hits(q)) return true; return false; }

        bool Place(float wide, float high, float lo, float hi, out float u, out float y)
        {
            u = y = 0f;
            hi = Math.Min(hi, m_Top - 0.28f - high * 0.5f);
            if (hi < lo || m_S.U1 - m_S.U0 < wide + 0.1f) return false;
            for (int t = 0; t < 9; t++)
            {
                u = Rnd(m_S.U0 + wide * 0.5f + 0.04f, m_S.U1 - wide * 0.5f - 0.04f); y = Rnd(lo, hi);
                var q = FacadeRect.At(u, y, wide, high);
                if (Hits(q)) continue;
                m_Busy.Add(new FacadeRect(q.U0 - 0.1f, q.Y0 - 0.08f, q.U1 + 0.1f, q.Y1 + 0.08f));
                return true;
            }
            return false;
        }
        bool Blocked(float u0, float y0, float u1, float y1)
        {
            var q = new FacadeRect(u0 + 0.01f, y0, u1 - 0.01f, y1);
            foreach (var t in m_S.Taken) if (t.Hits(q)) return true;
            return false;
        }

        void Write(string t, float u, float y, float high, float step, float thick, float o, Tint c)
        {
            // 방에서 벽을 볼 때의 오른쪽
            float right = m_P.Wall.AlongX ? -m_S.Side : m_S.Side, w = high * 0.88f, x = -step * (t.Length - 1) * 0.5f - w * 0.5f;
            foreach (char k in t)
            {
                foreach (var s in FacadeText.Of(k)) Line(u + right * (x + s.X0 * w), y + (s.Y0 - 0.5f) * high, u + right * (x + s.X1 * w), y + (s.Y1 - 0.5f) * high, thick * s.Weight, thick * s.Weight, o, c);
                x += step;
            }
        }

        static readonly Dictionary<RoomUse, (WallFitting k, int w)[]> s_Kit = new Dictionary<RoomUse, (WallFitting, int)[]>
        {
            [RoomUse.Home] = new[] { (WallFitting.Outlet, 14), (WallFitting.Shelf, 16), (WallFitting.Calendar, 10), (WallFitting.Hooks, 10), (WallFitting.Sconce, 10), (WallFitting.Plates, 9), (WallFitting.Garland, 10), (WallFitting.Faces, 6), (WallFitting.Mirror, 7), (WallFitting.Phone, 6), (WallFitting.Drape, 6) },
            [RoomUse.Bed] = new[] { (WallFitting.Outlet, 12), (WallFitting.Shelf, 16), (WallFitting.Poster, 14), (WallFitting.Garland, 14), (WallFitting.Hooks, 11), (WallFitting.Mirror, 10), (WallFitting.Calendar, 8), (WallFitting.Sconce, 9), (WallFitting.Faces, 6) },
            [RoomUse.Kitchen] = new[] { (WallFitting.Cupboard, 26), (WallFitting.Plates, 16), (WallFitting.Hooks, 14), (WallFitting.Outlet, 12), (WallFitting.Shelf, 14), (WallFitting.Towels, 8), (WallFitting.Calendar, 8), (WallFitting.Vent, 8) },
            [RoomUse.Bath] = new[] { (WallFitting.Mirror, 24), (WallFitting.Towels, 24), (WallFitting.Pipes, 14), (WallFitting.Shelf, 10), (WallFitting.Hooks, 10), (WallFitting.Vent, 10), (WallFitting.Notice, 5) },
            [RoomUse.School] = new[] { (WallFitting.Chalkboard, 30), (WallFitting.Chart, 14), (WallFitting.Garland, 14), (WallFitting.Poster, 12), (WallFitting.Hooks, 10), (WallFitting.Shelf, 8), (WallFitting.Outlet, 6), (WallFitting.Calendar, 6) },
            [RoomUse.Ward] = new[] { (WallFitting.Rail, 22), (WallFitting.Outlet, 14), (WallFitting.Chart, 14), (WallFitting.Notice, 12), (WallFitting.Cupboard, 12), (WallFitting.Whiteboard, 8), (WallFitting.Vent, 10), (WallFitting.Faces, 8), (WallFitting.Phone, 6) },
            [RoomUse.Lab] = new[] { (WallFitting.Whiteboard, 18), (WallFitting.Cupboard, 16), (WallFitting.Pipes, 14), (WallFitting.Fuses, 10), (WallFitting.Faces, 12), (WallFitting.Blueprint, 12), (WallFitting.Notice, 10), (WallFitting.Vent, 10), (WallFitting.Outlet, 8) },
            [RoomUse.Office] = new[] { (WallFitting.Whiteboard, 18), (WallFitting.Outlet, 14), (WallFitting.Calendar, 12), (WallFitting.Shelf, 14), (WallFitting.Chart, 12), (WallFitting.Vent, 10), (WallFitting.Phone, 8), (WallFitting.Notice, 8), (WallFitting.Hooks, 6) },
            [RoomUse.Shop] = new[] { (WallFitting.Shelf, 26), (WallFitting.Poster, 20), (WallFitting.Hooks, 12), (WallFitting.Calendar, 8), (WallFitting.Garland, 10), (WallFitting.Sconce, 8), (WallFitting.Outlet, 8), (WallFitting.Pattern, 8) },
            [RoomUse.Works] = new[] { (WallFitting.Pipes, 24), (WallFitting.Fuses, 16), (WallFitting.Conduit, 14), (WallFitting.Pegs, 14), (WallFitting.Vent, 12), (WallFitting.Notice, 12), (WallFitting.Blueprint, 10), (WallFitting.Hooks, 6) },
            [RoomUse.Store] = new[] { (WallFitting.Shelf, 18), (WallFitting.Conduit, 14), (WallFitting.Hooks, 14), (WallFitting.Notice, 12), (WallFitting.Vent, 12), (WallFitting.Fuses, 10), (WallFitting.Pipes, 12), (WallFitting.Pegs, 10) },
            [RoomUse.Hotel] = new[] { (WallFitting.Sconce, 30), (WallFitting.Drape, 14), (WallFitting.Mirror, 16), (WallFitting.Plates, 8), (WallFitting.Outlet, 10), (WallFitting.Phone, 8), (WallFitting.Shelf, 6) },
            [RoomUse.Hall] = new[] { (WallFitting.Drape, 26), (WallFitting.Sconce, 26), (WallFitting.Chart, 10), (WallFitting.Notice, 10), (WallFitting.Faces, 8), (WallFitting.Poster, 8) },
            [RoomUse.Chapel] = new[] { (WallFitting.Sconce, 30), (WallFitting.Drape, 30), (WallFitting.Faces, 12), (WallFitting.Plates, 6) },
            [RoomUse.Cabin] = new[] { (WallFitting.Shelf, 20), (WallFitting.Hooks, 20), (WallFitting.Pegs, 14), (WallFitting.Plates, 10), (WallFitting.Faces, 10), (WallFitting.Drape, 10), (WallFitting.Sconce, 10), (WallFitting.Calendar, 6) },
            [RoomUse.Guard] = new[] { (WallFitting.Chart, 20), (WallFitting.Notice, 16), (WallFitting.Fuses, 10), (WallFitting.Hooks, 14), (WallFitting.Phone, 12), (WallFitting.Whiteboard, 10), (WallFitting.Conduit, 10), (WallFitting.Shelf, 8) },
        };

        void Fittings()
        {
            float w = m_S.U1 - m_S.U0;
            m_Used.Clear();
            // 문 옆의 전등 스위치: 문짝이 벽을 덮으면 그 너머에 단다
            if ((m_S.Door0 || m_S.Door1) && Odds(45))
            {
                float u = m_S.Door0 ? m_S.U0 + 0.3f + (m_S.Leaf0.Wide > 0f ? m_S.Leaf0.Wide - 0.05f : 0f) : m_S.U1 - 0.3f - (m_S.Leaf1.Wide > 0f ? m_S.Leaf1.Wide - 0.05f : 0f);
                var q = FacadeRect.At(u, 1.24f, 0.13f, 0.17f);
                if (q.U0 > m_S.U0 + 0.02f && q.U1 < m_S.U1 - 0.02f && !Hits(q)) { m_Busy.Add(new FacadeRect(q.U0 - 0.05f, q.Y0 - 0.05f, q.U1 + 0.05f, q.Y1 + 0.05f)); Box(u, 1.24f, 0.11f, 0.15f, 0f, 0.056f, s_White, 0.1f); Box(u, 1.25f, 0.035f, 0.055f, 0.056f, 0.068f, s_White * 0.72f, 0f); Tell("" + WallFitting.Switch); }
            }
            if (w < 0.7f || !s_Kit.TryGetValue(m_S.Use, out var kit)) return;
            float want = w / 2.1f;
            int n = Math.Min(16, (int)want + (m_R.NextDouble() < want - (int)want ? 1 : 0));
            for (int tries = n * 2; n > 0 && tries > 0; tries--)
            {
                int sum = 0;
                int Of((WallFitting k, int w) e) => e.w * 12 / (1 + 2 * (m_Used.TryGetValue(e.k, out int c) ? c : 0));
                foreach (var e in kit) sum += Of(e);
                int roll = m_R.Next(sum);
                var pick = kit[0].k;
                foreach (var e in kit) { pick = e.k; if ((roll -= Of(e)) < 0) break; }
                m_Used.TryGetValue(pick, out int had); m_Used[pick] = had + 1;
                if (!Fit(pick)) continue;
                Tell("" + pick);
                n--;
            }
        }

        bool Fit(WallFitting k)
        {
            float u, y;
            switch (k)
            {
                case WallFitting.Outlet:
                    if (!Place(0.2f, 0.13f, 0.42f, 0.46f, out u, out y)) return false;
                    Box(u, y, 0.18f, 0.11f, 0f, 0.056f, s_White, 0.1f); foreach (float s in new[] { -0.042f, 0.042f }) { Panel(u + s, y, 0.06f, 0.06f, 0.058f, s_White * 0.8f, 0.785f); Panel(u + s, y, 0.018f, 0.03f, 0.06f, s_Iron); }
                    return true;
                case WallFitting.Conduit:
                {
                    if (!Place(0.3f, 0.4f, 1.4f, 1.5f, out u, out y)) return false;
                    float top = m_Top - 0.1f;
                    if (Hits(new FacadeRect(u - 0.04f, y + 0.3f, u + 0.04f, top))) return false;
                    Box(u, y, 0.24f, 0.34f, 0f, 0.1f, s_Steel * 0.9f, 0.5f); Box(u, y + 0.02f, 0.06f, 0.1f, 0.1f, 0.125f, Any(s_Red, s_Iron), 0.1f); Box(u, (y + 0.17f + top) * 0.5f, 0.045f, top - y - 0.17f, 0f, 0.05f, s_Steel * 0.8f, 0.3f);
                    for (float v = y + 0.5f; v < top - 0.1f; v += 0.55f) Box(u, v, 0.1f, 0.035f, 0f, 0.056f, s_Steel * 0.6f, 0.2f);
                    return true;
                }
                case WallFitting.Pipes:
                {
                    // 벽을 따라 도는 관 두 줄과 내려오는 가지
                    float wide = Math.Min(m_S.U1 - m_S.U0 - 0.2f, Rnd(1.8f, 6f));
                    if (wide < 1f || !Place(wide, 0.34f, Math.Max(2.3f, m_H - 1.1f), m_H - 0.6f, out u, out y)) return false;
                    var a = Any(s_Pipe, new Tint(0.5f, 0.36f, 0.24f), new Tint(0.32f, 0.44f, 0.42f)); var b = Any(s_Steel * 0.85f, s_Red * 0.9f);
                    Box(u, y + 0.07f, wide, 0.11f, 0.05f, 0.16f, a, 0.5f); Box(u, y - 0.1f, wide, 0.07f, 0.06f, 0.13f, b, 0.5f);
                    for (float v = u - wide * 0.5f + 0.2f; v < u + wide * 0.5f - 0.1f; v += 1.1f) { Box(v, y, 0.05f, 0.32f, 0f, 0.17f, s_Iron * 1.4f, 0.3f); if (v + 0.5f < u + wide * 0.5f) Box(v + 0.45f, y + 0.07f, 0.07f, 0.14f, 0.045f, 0.172f, a * 0.8f, 0.3f); }
                    float d = u + Any(-1f, 1f) * (wide * 0.5f - 0.06f);
                    if (!Hits(new FacadeRect(d - 0.06f, 0.1f, d + 0.06f, y - 0.3f)) && Clear(d - 0.06f, 0.2f, d + 0.06f, y - 0.2f)) { Box(d, (y - 0.13f + Floor) * 0.5f, 0.07f, y - 0.13f - Floor, 0.056f, 0.126f, b, 0.5f); Box(d, 1.1f, 0.16f, 0.16f, 0.126f, 0.15f, s_Red, 0.2f); m_Busy.Add(new FacadeRect(d - 0.12f, 0f, d + 0.12f, y)); }
                    return true;
                }
                case WallFitting.Vent:
                    if (!Place(0.62f, 0.4f, 2f, m_H - 0.7f, out u, out y)) return false;
                    Box(u, y, 0.58f, 0.36f, 0f, 0.035f, s_Steel * 0.9f, 0.3f); Put(u - 0.25f, y - 0.14f, u + 0.25f, y + 0.14f, 0.037f, s_Iron * 0.6f, 0f);
                    for (int i = 0; i < 5; i++) Put(u - 0.25f, y - 0.125f + i * 0.056f, u + 0.25f, y - 0.1f + i * 0.056f, 0.04f, s_Steel * 0.8f, 0.2f);
                    return true;
                case WallFitting.Poster: Poster(); return true;
                case WallFitting.Chalkboard: case WallFitting.Whiteboard:
                {
                    bool chalk = k == WallFitting.Chalkboard;
                    float w = Math.Min(chalk ? 3.2f : 1.7f, m_S.U1 - m_S.U0 - 0.3f);
                    if (w < 1f || !Place(w + 0.1f, 1.16f, 1.62f, 1.68f, out u, out y)) { if (w < 1.9f || !Place(w = 1.5f, 1.16f, 1.62f, 1.68f, out u, out y)) return false; }
                    Box(u, y, w, 1.06f, 0f, 0.03f, chalk ? m_Wood * 0.8f : s_Steel, 0.5f); Put(u - w * 0.5f + 0.05f, y - 0.47f, u + w * 0.5f - 0.05f, y + 0.47f, 0.033f, chalk ? s_Slate : new Tint(0.8f, 0.82f, 0.8f), 0.3f);
                    Box(u, y - 0.54f, w * 0.9f, 0.03f, 0f, 0.1f, chalk ? m_Wood : s_Steel, 0.4f);
                    var ink = chalk ? new Tint(0.78f, 0.79f, 0.72f) : new Tint(0.22f, 0.32f, 0.52f);
                    Write(chalk ? Any("바느질", "숨바꼭질", "솜과실", "오늘당번") : Any("점검표", "솜 3포", "실종 7"), u - 0.0f, y + 0.27f, 0.2f, 0.22f, 0.022f, 0.036f, ink);
                    for (int i = 0; i < 3; i++) Line(u - w * 0.38f, y + 0.02f - i * 0.15f, u - w * 0.38f + w * Rnd(0.2f, 0.4f), y + 0.02f - i * 0.15f + Rnd(-0.02f, 0.02f), 0.02f, 0.02f, 0.036f, ink);
                    Doll(u + w * 0.28f, y - 0.18f, 0.17f, 0.036f, ink);
                    // 지우다 만 자국
                    Blob(u - w * 0.05f, y - 0.2f, w * 0.16f, 0.12f, 0.0345f, chalk ? Tint.Mix(s_Slate, ink, 0.25f) : new Tint(0.7f, 0.74f, 0.78f), chalk ? s_Slate : new Tint(0.8f, 0.82f, 0.8f), 0.2f, 10);
                    if (chalk) for (int i = 0; i < 3; i++) Box(u - 0.2f + i * 0.16f, y - 0.512f, 0.07f, 0.025f, 0.05f, 0.075f, Any(s_White, s_Red, s_Brass), 0f, false);
                    return true;
                }
                case WallFitting.Shelf:
                {
                    float w = Rnd(0.7f, 1.3f);
                    if (!Place(w + 0.05f, 0.55f, 1.6f, 1.8f, out u, out y)) return false;
                    float l = y - 0.2f;
                    Box(u, l, w, 0.04f, 0f, 0.19f, m_Wood * 1.1f, 0.7f); foreach (float s in new[] { -0.36f, 0.36f }) Box(u + s * w, l - 0.06f, 0.035f, 0.1f, 0f, 0.14f, m_Wood * 0.7f, 0.4f);
                    for (float v = u - w * 0.5f + 0.09f; v < u + w * 0.5f - 0.08f; v += 0.16f)
                    {
                        if (Odds(28)) continue;
                        if (Odds(45)) for (int i = 0; i < 3; i++) { float h = Rnd(0.17f, 0.25f); Box(v - 0.045f + i * 0.042f, l + 0.02f + h * 0.5f, 0.036f, h, 0.03f, 0.15f, Any(s_Cloths) * 0.9f, 0.3f); }
                        else Trinket(v, l + 0.02f, 0.1f, 0.055f);
                    }
                    return true;
                }
                case WallFitting.Hooks:
                {
                    // 옷걸이 못: 외투, 모자, 가방, 국자
                    if (!Place(1.05f, 0.95f, 1.45f, 1.5f, out u, out y)) return false;
                    float l = y + 0.38f;
                    Box(u, l, 1f, 0.09f, 0f, 0.03f, m_Wood * 0.9f, 0.6f);
                    bool pans = m_S.Use == RoomUse.Kitchen;
                    for (int i = 0; i < 4; i++)
                    {
                        float v = u - 0.375f + i * 0.25f;
                        Box(v, l - 0.01f, 0.025f, 0.05f, 0.03f, 0.085f, s_Brass, 0.1f);
                        int r = m_R.Next(4);
                        if (r == 0) continue;
                        if (pans) { var c = Any(s_Iron * 1.3f, s_Steel, new Tint(0.62f, 0.36f, 0.22f)); Box(v, l - 0.2f, 0.03f, 0.3f, 0.05f, 0.065f, c * 0.8f, 0.2f); Blob(v, l - 0.44f, 0.115f, 0.115f, 0.075f, c * 0.75f, c * 1.15f, 0.2f, 12, 0.02f); }
                        else if (r == 1) { var c = Any(s_Cloths); Blob(v, l - 0.1f, 0.13f, 0.07f, 0.09f, c, c * 0.8f, 0.5f, 10, 0.05f); Panel(v, l - 0.14f, 0.24f, 0.035f, 0.094f, c * 0.6f); }
                        else
                        {
                            var c = Any(s_Cloths) * 0.85f; float h = r == 2 ? 0.72f : 0.34f, w = r == 2 ? 0.11f : 0.1f;
                            for (int q = 0; q < 2; q++) { float s = q * 2 - 1f; var t = c * (q == 0 ? 1.08f : 0.78f); m_Pen.Quad(new WallPoint(v, l - 0.03f, 0.085f), new WallPoint(v + s * w * 0.7f, l - 0.09f, 0.05f), new WallPoint(v + s * w * 1.05f, l - h, 0.045f), new WallPoint(v, l - h - 0.04f, 0.1f), s_Front, t, t, t * 0.85f, t * 0.85f, 0.5f); }
                            if (r == 2) for (int q = 0; q < 3; q++) Panel(v + 0.02f, l - 0.2f - q * 0.15f, 0.025f, 0.025f, 0.104f, s_Brass, 0.785f);
                        }
                    }
                    return true;
                }
                case WallFitting.Mirror:
                {
                    float w = Rnd(0.45f, 0.7f);
                    if (!Place(w + 0.06f, 0.92f, 1.6f, 1.7f, out u, out y)) return false;
                    var c = m_S.Use == RoomUse.Bath ? s_Steel : s_Brass * 0.9f; var g = new Tint(0.6f, 0.68f, 0.7f);
                    Box(u, y, w, 0.86f, 0f, 0.035f, c, 0.3f);
                    m_Pen.Quad(new WallPoint(u - w * 0.5f + 0.05f, y - 0.38f, 0.038f), new WallPoint(u - w * 0.5f + 0.05f, y + 0.38f, 0.038f), new WallPoint(u + w * 0.5f - 0.05f, y + 0.38f, 0.038f), new WallPoint(u + w * 0.5f - 0.05f, y - 0.38f, 0.038f), s_Front, g * 0.72f, g * 1.15f, g * 1.3f, g * 0.9f, 0f);
                    Line(u - w * 0.3f, y - 0.1f, u + w * 0.1f, y + 0.34f, 0.05f, 0.05f, 0.04f, g * 1.4f); Line(u - w * 0.14f, y - 0.14f, u + w * 0.26f, y + 0.3f, 0.02f, 0.02f, 0.04f, g * 1.4f);
                    if (Odds(50)) for (int i = 0; i < 5; i++) { double a = i * 1.257 + 0.3; Line(u + w * 0.15f, y - 0.16f, u + w * 0.15f + (float)Math.Cos(a) * 0.14f, y - 0.16f + (float)Math.Sin(a) * 0.17f, 0.012f, 0.003f, 0.042f, s_Iron * 1.5f); }
                    return true;
                }
                case WallFitting.Towels:
                    if (!Place(0.84f, 0.72f, 1.2f, 1.35f, out u, out y)) return false;
                    Box(u, y + 0.3f, 0.78f, 0.03f, 0.07f, 0.1f, s_Steel, 0.1f); foreach (float s in new[] { -0.37f, 0.37f }) Box(u + s, y + 0.3f, 0.04f, 0.06f, 0f, 0.105f, s_Steel * 0.8f, 0.1f);
                    for (int i = 0; i < 2; i++) { var c = Any(s_Cloths); float h = Rnd(0.35f, 0.58f); Put(u - 0.33f + i * 0.35f, y + 0.32f - h, u - 0.04f + i * 0.35f, y + 0.32f, 0.106f, c, 0.6f); Put(u - 0.33f + i * 0.35f, y + 0.39f - h, u - 0.04f + i * 0.35f, y + 0.43f - h, 0.108f, s_White, 0.4f); }
                    return true;
                case WallFitting.Cupboard:
                {
                    float w = Rnd(0.8f, 1.5f); int n = w > 1.15f ? 3 : 2;
                    if (!Place(w + 0.04f, 0.72f, 1.92f, 2.1f, out u, out y)) return false;
                    bool white = m_S.Use == RoomUse.Ward || m_S.Use == RoomUse.Lab; var c = white ? s_White : Any(m_Wood, m_Door, s_White * 0.9f);
                    Box(u, y, w, 0.68f, 0f, 0.18f, c * 0.8f, 0.4f);
                    int open = m_R.Next(6);
                    for (int i = 0; i < n; i++)
                    {
                        float a = u - w * 0.5f + w * i / n + 0.015f, b = u - w * 0.5f + w * (i + 1) / n - 0.015f;
                        if (i == open)
                        {
                            Put(a, y - 0.31f, b, y + 0.31f, 0.1815f, s_Iron * 0.7f, 0f); Put(a, y - 0.02f, b, y + 0.01f, 0.183f, c, 0.3f);
                            for (int q = 0; q < 3; q++) { float v = a + (b - a) * (q + 0.5f) / 3f; Put(v - 0.035f, y + 0.01f, v + 0.035f, y + Rnd(0.12f, 0.2f), 0.184f, Any(s_Cloths), 0.2f); Put(v - 0.04f, y - 0.31f, v + 0.04f, y - Rnd(0.12f, 0.2f), 0.184f, Any(s_Cloths), 0.2f); }
                            continue;
                        }
                        Put(a, y - 0.31f, b, y + 0.31f, 0.183f, c, 0.5f); Put(a + 0.05f, y - 0.25f, b - 0.05f, y + 0.25f, 0.185f, white ? new Tint(0.46f, 0.56f, 0.57f) : c * 1.12f, 0.2f);
                        Box(i % 2 == 0 ? b - 0.03f : a + 0.03f, y - 0.16f, 0.02f, 0.09f, 0.183f, 0.198f, s_Brass, 0.1f, false);
                    }
                    if (white) { Put(u - 0.1f, y - 0.03f, u + 0.1f, y + 0.03f, 0.187f, s_Red, 0.1f); Put(u - 0.03f, y - 0.1f, u + 0.03f, y + 0.1f, 0.188f, s_Red, 0.1f); }
                    return true;
                }
                case WallFitting.Fuses:
                {
                    if (!Place(0.95f, 0.84f, 1.5f, 1.6f, out u, out y)) return false;
                    var c = Any(new Tint(0.5f, 0.54f, 0.5f), new Tint(0.42f, 0.48f, 0.52f));
                    Box(u - 0.14f, y, 0.6f, 0.8f, 0f, 0.15f, c, 0.5f); Put(u - 0.4f, y - 0.35f, u + 0.12f, y + 0.35f, 0.152f, c * 0.55f, 0.3f);
                    for (int r = 0; r < 3; r++) for (int i = 0; i < 4; i++) { float v = u - 0.335f + i * 0.125f, t = y + 0.2f - r * 0.2f; Put(v - 0.045f, t - 0.065f, v + 0.045f, t + 0.065f, 0.154f, s_Iron, 0.1f); Put(v - 0.02f, t - (Odds(50) ? 0.045f : 0f), v + 0.02f, t + 0.03f, 0.157f, Any(s_White, s_Red, s_White), 0f); }
                    // 열린 뚜껑과 번개 표시
                    Box(u + 0.32f, y, 0.28f, 0.76f, 0f, 0.05f, c * 1.1f, 0.5f); Panel(u + 0.32f, y + 0.12f, 0.17f, 0.17f, 0.053f, new Tint(0.78f, 0.62f, 0.18f), 0.785f);
                    Line(u + 0.345f, y + 0.19f, u + 0.3f, y + 0.115f, 0.02f, 0.025f, 0.056f, s_Iron); Line(u + 0.335f, y + 0.125f, u + 0.3f, y + 0.045f, 0.025f, 0.006f, 0.056f, s_Iron);
                    return true;
                }
                case WallFitting.Calendar:
                {
                    if (!Place(0.46f, 0.64f, 1.55f, 1.75f, out u, out y)) return false;
                    var c = Any(s_Cloths);
                    Panel(u, y, 0.42f, 0.6f, 0.014f, s_White); Put(u - 0.19f, y + 0.02f, u + 0.19f, y + 0.27f, 0.0165f, c, 0.2f); Doll(u, y + 0.14f, 0.09f, 0.019f, s_White);
                    for (int r = 0; r < 4; r++) for (int i = 0; i < 6; i++) Panel(u - 0.15f + i * 0.06f, y - 0.05f - r * 0.06f, 0.028f, 0.024f, 0.0165f, i == 5 ? s_Red : s_Iron * 1.8f);
                    Line(u - 0.17f + m_R.Next(5) * 0.06f, y - 0.1f, u - 0.12f + m_R.Next(5) * 0.06f, y - 0.18f, 0.012f, 0.012f, 0.019f, s_Red);
                    return true;
                }
                case WallFitting.Blueprint:
                {
                    if (!Place(1.1f, 0.8f, 1.5f, 1.7f, out u, out y)) return false;
                    var c = new Tint(0.22f, 0.36f, 0.54f); var ink = new Tint(0.74f, 0.82f, 0.88f); float lean = Rnd(-0.04f, 0.04f);
                    Panel(u, y, 1.04f, 0.74f, 0.014f, c, lean); Panel(u, y, 0.96f, 0.66f, 0.0165f, c * 1.16f, lean);
                    Doll(u - 0.22f, y, 0.22f, 0.019f, ink); foreach (float v in new[] { 0.16f, 0.02f, -0.12f }) { Line(u + 0.06f, y + v, u + 0.4f, y + v, 0.014f, 0.014f, 0.019f, ink); Line(u - 0.1f, y + v * 0.9f, u + 0.04f, y + v, 0.007f, 0.007f, 0.019f, ink); }
                    return true;
                }
                case WallFitting.Chart:
                {
                    // 걸개 그림: 지역 지도나 표
                    if (!Place(1.05f, 1.06f, 1.55f, 1.65f, out u, out y)) return false;
                    var c = s_Paper;
                    Box(u, y + 0.48f, 1.02f, 0.04f, 0f, 0.05f, m_Wood * 0.8f, 0.4f); Put(u - 0.46f, y - 0.45f, u + 0.46f, y + 0.47f, 0.016f, c, 0.4f); Box(u, y - 0.47f, 1f, 0.035f, 0f, 0.045f, m_Wood * 0.8f, 0.4f);
                    if (Odds(55))
                    {
                        Blob(u - 0.14f, y + 0.1f, 0.26f, 0.24f, 0.0185f, new Tint(0.56f, 0.6f, 0.38f), new Tint(0.5f, 0.54f, 0.36f), 0.3f, 12, 0.35f); Blob(u + 0.2f, y - 0.16f, 0.2f, 0.2f, 0.0185f, new Tint(0.42f, 0.58f, 0.64f), new Tint(0.36f, 0.5f, 0.58f), 0.3f, 12, 0.35f);
                        Line(u - 0.42f, y - 0.2f, u - 0.05f, y + 0.02f, 0.022f, 0.022f, 0.021f, s_Red); Line(u - 0.05f, y + 0.02f, u + 0.4f, y + 0.3f, 0.022f, 0.022f, 0.021f, s_Red);
                        foreach (var (a, b) in new[] { (-0.05f, 0.02f), (0.24f, 0.2f), (-0.3f, -0.13f) }) Panel(u + a, y + b, 0.05f, 0.05f, 0.0235f, s_Iron, 0.785f);
                    }
                    else for (int i = 0; i < 6; i++) { float h = Rnd(0.15f, 0.6f); Put(u - 0.37f + i * 0.13f, y - 0.36f, u - 0.28f + i * 0.13f, y - 0.36f + h, 0.0185f, s_Cloths[i % s_Cloths.Length], 0.2f); }
                    return true;
                }
                case WallFitting.Drape:
                {
                    // 걸개 천: 단추와 바늘 무늬
                    float h = Math.Min(1.7f, m_Top - 1.1f);
                    if (!Place(0.84f, h, m_Top - 0.3f - h * 0.5f, m_Top - 0.29f - h * 0.5f, out u, out y)) return false;
                    var c = m_In.Place == MapLayout.Resort ? Any(s_Cloths[0], s_Cloths[4]) : Any(s_Cloths); float t = y + h * 0.5f;
                    Box(u, t - 0.02f, 0.84f, 0.04f, 0.02f, 0.07f, s_Brass, 0.1f);
                    for (int i = 0; i < 4; i++) { float a = u - 0.36f + i * 0.18f, low = y - h * 0.5f + Math.Abs(i - 1.5f) * 0.1f; var q = c * (i % 2 == 0 ? 1.05f : 0.85f); m_Pen.Quad(new WallPoint(a, low, i % 2 == 0 ? 0.03f : 0.055f), new WallPoint(a, t - 0.03f, i % 2 == 0 ? 0.03f : 0.055f), new WallPoint(a + 0.18f, t - 0.03f, i % 2 == 0 ? 0.055f : 0.03f), new WallPoint(a + 0.18f, low, i % 2 == 0 ? 0.055f : 0.03f), s_Front, q * 0.85f, q, q, q * 0.85f, 0.5f); }
                    Blob(u, y + h * 0.14f, 0.2f, 0.2f, 0.06f, s_Brass * 1.1f, s_Brass * 0.9f, 0.2f, 14, 0.02f); foreach (var (a, b) in new[] { (-0.05f, 0.05f), (0.05f, 0.05f), (-0.05f, -0.05f), (0.05f, -0.05f) }) Panel(u + a, y + h * 0.14f + b, 0.045f, 0.045f, 0.063f, c * 0.5f, 0.785f);
                    Put(u - 0.34f, t - 0.16f, u + 0.34f, t - 0.12f, 0.06f, s_Brass, 0.2f);
                    return true;
                }
                case WallFitting.Sconce:
                {
                    if (!Place(0.26f, 0.52f, 1.85f, 1.95f, out u, out y)) return false;
                    Box(u, y - 0.08f, 0.1f, 0.26f, 0f, 0.03f, s_Brass * 0.8f, 0.2f); Box(u, y - 0.12f, 0.035f, 0.035f, 0.03f, 0.13f, s_Brass, 0.1f);
                    var c = Any(new Tint(0.92f, 0.84f, 0.64f), new Tint(0.84f, 0.62f, 0.5f));
                    for (int i = 0; i < 3; i++) { float a = -0.11f + i * 0.0733f, b = a + 0.0733f, oa = i == 0 ? 0.07f : 0.17f, ob = i == 2 ? 0.07f : 0.17f; var t = c * (i == 1 ? 1f : 0.82f); m_Pen.Quad(new WallPoint(u + a, y - 0.07f, oa), new WallPoint(u + a * 0.6f, y + 0.14f, oa * 0.9f), new WallPoint(u + b * 0.6f, y + 0.14f, ob * 0.9f), new WallPoint(u + b, y - 0.07f, ob), s_Front, t, t * 0.9f, t * 0.9f, t, 0.1f); }
                    return true;
                }
                case WallFitting.Rail:
                {
                    // 병동의 손잡이 난간
                    float w = Math.Min(m_S.U1 - m_S.U0 - 0.2f, Rnd(1.6f, 4.5f));
                    while (w > 0.9f) { if (Place(w, 0.16f, 1.04f, 1.06f, out u, out y)) { Box(u, y, w, 0.07f, 0.07f, 0.115f, m_Wood * 1.15f, 0.5f); for (float v = u - w * 0.5f + 0.12f; v < u + w * 0.5f; v += 0.8f) Box(v, y - 0.02f, 0.05f, 0.09f, 0f, 0.07f, s_Steel, 0.1f); return true; } w *= 0.6f; }
                    return false;
                }
                case WallFitting.Pegs:
                {
                    // 연장 자리를 그려 둔 판
                    if (!Place(1.35f, 0.9f, 1.6f, 1.7f, out u, out y)) return false;
                    var c = Any(new Tint(0.56f, 0.46f, 0.32f), new Tint(0.36f, 0.44f, 0.42f));
                    Box(u, y, 1.3f, 0.84f, 0f, 0.025f, c, 0.6f);
                    for (int i = 0; i < 6; i++)
                    {
                        float v = u - 0.52f + i * 0.21f, t = y + 0.06f - i % 2 * 0.05f;
                        if (Odds(28)) { Line(v, t + 0.22f, v, t - 0.2f, 0.07f, 0.05f, 0.028f, c * 0.6f); continue; }
                        switch (i % 4)
                        {
                            case 0: Line(v, t + 0.2f, v, t - 0.22f, 0.035f, 0.045f, 0.045f, new Tint(0.62f, 0.4f, 0.22f)); Box(v, t + 0.22f, 0.17f, 0.07f, 0.03f, 0.075f, s_Iron * 1.5f, 0.2f); break;
                            case 1: Line(v, t + 0.22f, v, t - 0.2f, 0.035f, 0.035f, 0.04f, s_Steel); Panel(v, t + 0.22f, 0.09f, 0.09f, 0.044f, s_Steel, 0.785f); Panel(v, t - 0.2f, 0.07f, 0.07f, 0.044f, s_Steel, 0.785f); break;
                            case 2: Line(v, t + 0.24f, v, t, 0.02f, 0.02f, 0.04f, s_Steel); Line(v, t, v, t - 0.2f, 0.06f, 0.05f, 0.046f, s_Red); break;
                            default: Line(v - 0.05f, t + 0.25f, v + 0.03f, t - 0.16f, 0.035f, 0.1f, 0.04f, s_Steel * 1.1f); Line(v + 0.03f, t - 0.14f, v + 0.045f, t - 0.25f, 0.1f, 0.08f, 0.044f, new Tint(0.5f, 0.32f, 0.2f)); break;
                        }
                    }
                    return true;
                }
                case WallFitting.Garland:
                {
                    // 실에 꿴 깃발과 단추
                    float w = Math.Min(m_S.U1 - m_S.U0 - 0.25f, Rnd(1.3f, 2.8f));
                    if (w < 0.9f || !Place(w, 0.44f, 2.2f, 2.5f, out u, out y)) return false;
                    int n = (int)(w / 0.24f);
                    float Sag(float t) => y + 0.18f - 0.6f * t * (1f - t);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n, b = (i + 1f) / n, ua = u - w * 0.5f + w * a, ub = u - w * 0.5f + w * b;
                        Line(ua, Sag(a), ub, Sag(b), 0.012f, 0.012f, 0.03f, s_White * 0.8f);
                        if (Odds(12)) continue;
                        var c = s_Cloths[(i * 2 + m_Style) % s_Cloths.Length];
                        m_Pen.Quad(new WallPoint(ua + 0.02f, Sag(a), 0.028f), new WallPoint(ub - 0.02f, Sag(b), 0.028f), new WallPoint((ua + ub) * 0.5f, Sag((a + b) * 0.5f) - 0.17f, 0.04f), new WallPoint((ua + ub) * 0.5f, Sag((a + b) * 0.5f) - 0.17f, 0.04f), s_Front, c, c, c * 1.1f, c * 1.1f, 0.4f);
                    }
                    return true;
                }
                case WallFitting.Faces:
                {
                    // 벽에 걸어 둔 인형 얼굴들
                    if (!Place(1.05f, 0.5f, 1.75f, 1.95f, out u, out y)) return false;
                    for (int i = 0; i < 3; i++)
                    {
                        float v = u - 0.35f + i * 0.35f, t = y + (i == 1 ? 0.05f : -0.04f); var c = s_Skin * Rnd(0.85f, 1.1f);
                        Blob(v, t + 0.03f, 0.15f, 0.17f, 0.03f, Any(new Tint(0.34f, 0.22f, 0.16f), new Tint(0.72f, 0.54f, 0.28f), s_Red, s_Iron), new Tint(0.3f, 0.2f, 0.16f), 0.4f, 12, 0.05f); Blob(v, t - 0.02f, 0.11f, 0.13f, 0.05f, c * 1.08f, c * 0.9f, 0.1f, 12, 0.02f);
                        foreach (float s in new[] { -0.045f, 0.045f }) { if (Odds(20)) { Line(v + s - 0.02f, t + 0.02f, v + s + 0.02f, t - 0.02f, 0.009f, 0.009f, 0.053f, s_Iron); Line(v + s + 0.02f, t + 0.02f, v + s - 0.02f, t - 0.02f, 0.009f, 0.009f, 0.053f, s_Iron); } else Panel(v + s, t, 0.032f, 0.04f, 0.053f, s_Iron * 0.8f); }
                        Line(v - 0.035f, t - 0.085f, v + 0.035f, t - 0.085f, 0.012f, 0.012f, 0.053f, s_Red);
                    }
                    return true;
                }
                case WallFitting.Pattern:
                {
                    // 옷본과 줄자
                    if (!Place(1.1f, 0.9f, 1.55f, 1.65f, out u, out y)) return false;
                    Panel(u - 0.22f, y, 0.5f, 0.78f, 0.014f, s_Paper, 0.03f); Panel(u + 0.27f, y - 0.05f, 0.44f, 0.62f, 0.016f, s_Paper * 0.9f, -0.05f);
                    Doll(u - 0.22f, y, 0.25f, 0.019f, s_Iron * 1.8f); Line(u + 0.12f, y + 0.18f, u + 0.42f, y + 0.12f, 0.012f, 0.012f, 0.02f, s_Red); Line(u + 0.42f, y + 0.12f, u + 0.3f, y - 0.3f, 0.012f, 0.012f, 0.02f, s_Red); Line(u + 0.3f, y - 0.3f, u + 0.12f, y + 0.18f, 0.012f, 0.012f, 0.02f, s_Red);
                    Line(u + 0.49f, y + 0.4f, u + 0.5f, y - 0.4f, 0.035f, 0.035f, 0.03f, new Tint(0.78f, 0.66f, 0.26f));
                    return true;
                }
                case WallFitting.Notice:
                {
                    string t = m_In.Place == MapLayout.Snow ? Any(FacadeRules.SnowNotices) : m_In.Place == MapLayout.Marsh ? Any(FacadeRules.WetNotices) : Any(FacadeRules.Notices);
                    float w = t.Length * 0.2f + 0.24f;
                    if (!Place(w + 0.04f, 0.46f, 1.75f, 1.95f, out u, out y)) return false;
                    bool warn = m_S.Use == RoomUse.Works || m_S.Use == RoomUse.Store || Odds(40); var c = warn ? new Tint(0.78f, 0.61f, 0.18f) : s_White;
                    Box(u, y, w, 0.4f, 0f, 0.025f, c, 0.4f); Put(u - w * 0.5f + 0.03f, y + 0.12f, u + w * 0.5f - 0.03f, y + 0.17f, 0.028f, warn ? s_Iron : s_Red, 0.1f);
                    Write(t, u, y - 0.04f, 0.18f, 0.2f, 0.024f, 0.028f, s_Iron);
                    return true;
                }
                case WallFitting.Phone:
                    if (!Place(0.3f, 0.66f, 1.35f, 1.42f, out u, out y)) return false;
                    var p = Any(s_Iron * 1.2f, s_Red, s_White * 0.9f);
                    Box(u, y + 0.1f, 0.2f, 0.28f, 0f, 0.1f, p, 0.1f); Box(u - 0.02f, y + 0.19f, 0.27f, 0.05f, 0.1f, 0.14f, p * 0.8f, 0.1f);
                    for (int i = 0; i < 9; i++) Panel(u - 0.045f + i % 3 * 0.045f, y + 0.11f - i / 3 * 0.045f, 0.028f, 0.028f, 0.103f, s_White);
                    for (int i = 0; i < 6; i++) Line(u + (i % 2 == 0 ? -0.11f : -0.07f), y + 0.04f - i * 0.045f, u + (i % 2 == 0 ? -0.07f : -0.11f), y - 0.005f - i * 0.045f, 0.012f, 0.012f, 0.06f, p * 0.7f);
                    return true;
                case WallFitting.Plates:
                    // 벽에 건 접시들
                    if (!Place(0.95f, 0.62f, 1.7f, 1.95f, out u, out y)) return false;
                    foreach (var (a, b, s) in new[] { (-0.3f, 0.1f, 0.15f), (0.02f, -0.08f, 0.19f), (0.32f, 0.12f, 0.13f) })
                    { var c = Any(s_Cloths); Blob(u + a, y + b, s, s, 0.025f, s_White, s_White * 0.9f, 0.1f, 16, 0f); Blob(u + a, y + b, s * 0.72f, s * 0.72f, 0.028f, s_White, c, 0.1f, 14, 0.02f); Panel(u + a, y + b, s * 0.4f, s * 0.4f, 0.031f, c, 0.785f); }
                    return true;
                default: return false;
            }
        }

        void Poster()
        {
            string t = FacadeRules.Posters[m_R.Next(FacadeRules.Posters.Length)];
            if (!Place(0.84f, 1.1f, 1.55f, 1.7f, out float u, out float y)) return;
            var c = Any(s_Cloths); float s = Math.Min(0.17f, 0.64f / t.Length);
            Panel(u, y, 0.78f, 1.04f, 0.014f, s_Paper); Put(u - 0.34f, y - 0.16f, u + 0.34f, y + 0.47f, 0.0165f, c, 0.3f);
            Doll(u, y + 0.15f, 0.22f, 0.019f, s_Paper * 1.1f);
            Write(t, u, y - 0.29f, s, s * 1.04f, s * 0.13f, 0.0165f, s_Iron); Line(u - 0.28f, y - 0.43f, u + 0.28f, y - 0.43f, 0.025f, 0.025f, 0.0165f, c * 0.7f);
            if (Odds(40)) m_Pen.Quad(new WallPoint(u + 0.39f, y + 0.3f, 0.02f), new WallPoint(u + 0.17f, y + 0.52f, 0.02f), new WallPoint(u + 0.2f, y + 0.28f, 0.07f), new WallPoint(u + 0.2f, y + 0.28f, 0.07f), new WallPoint(0f, 0.3f, 1f), s_White, s_White, s_White * 0.8f, s_White * 0.8f, 0.1f);
        }

        /// <summary>줄로 그린 인형 (s 는 키의 절반).</summary>
        void Doll(float u, float y, float s, float o, Tint c)
        {
            float t = s * 0.1f;
            for (int i = 0; i < 6; i++) { double a = i * Math.PI / 3.0, b = (i + 1) * Math.PI / 3.0; Line(u + (float)Math.Cos(a) * s * 0.34f, y + s * 0.6f + (float)Math.Sin(a) * s * 0.34f, u + (float)Math.Cos(b) * s * 0.34f, y + s * 0.6f + (float)Math.Sin(b) * s * 0.34f, t, t, o, c); }
            m_Pen.Quad(new WallPoint(u, y + s * 0.26f, o), new WallPoint(u - s * 0.36f, y - s * 0.4f, o), new WallPoint(u + s * 0.36f, y - s * 0.4f, o), new WallPoint(u + s * 0.36f, y - s * 0.4f, o), s_Front, c, c, c, c, 0.1f);
            Line(u - s * 0.55f, y + s * 0.06f, u + s * 0.55f, y + s * 0.06f, t, t, o, c);
            foreach (float d in new[] { -0.16f, 0.16f }) Line(u + d * s, y - s * 0.4f, u + d * s, y - s, t, t, o, c);
        }
    }
}
