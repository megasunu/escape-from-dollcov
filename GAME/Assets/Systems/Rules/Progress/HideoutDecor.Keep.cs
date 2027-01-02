using System;
using System.Collections.Generic;
using Dollcov.Core.Items;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 모은 것을 거는 벽: 훈장판(업적), 돌아온 지역의 지도, 쪽지판, 유물과 전리품의 선반, 부엌의 찬장, 총걸이, 재료 선반.
    /// 모두 벽의 꾸밈 그물에 들어가므로 그리기가 늘지 않고, 벽이 숨으면 함께 숨는다. 벽에서 0.22m 안에 있어 걷는 자리에 들어오지 않는다.
    /// </summary>
    public sealed partial class HideoutDecor
    {
        /// <summary>벽에서 선반 끝까지.</summary>
        public const float ShelfDeep = 0.22f;
        static readonly Tint s_Cork = C(0.62f, 0.46f, 0.3f), s_Sheet = C(0.9f, 0.86f, 0.74f), s_Ink = C(0.24f, 0.22f, 0.24f), s_Crimson = C(0.66f, 0.18f, 0.17f), s_Silver = C(0.74f, 0.76f, 0.78f), s_Bronze = C(0.68f, 0.44f, 0.26f);

        /// <summary>방의 쓰임에 맞게 옆벽에 걸고, 걸은 자리를 left 와 right 에 적는다 (다른 살림이 겹치지 않게).</summary>
        void Exhibits(RoomPlot r, int g, RoomUse use, float x0, float z0, float x1, float z1, List<FacadeRect> left, List<FacadeRect> right)
        {
            if (m_Roof) return;
            Face a = new Face(false, x0, 1f), b = new Face(false, x1, -1f);
            float mid = (z0 + z1) * 0.5f, half = (z1 - z0) * 0.5f, inw = r.Inward;
            // 벽시계: 문에 가까운 쪽
            if (Stir != null && (use == RoomUse.Home || use == RoomUse.Kitchen || use == RoomUse.School || use == RoomUse.Lab))
            {
                float u = mid - inw * (half - 0.42f), y = 1.98f;
                WallClock(g, a, u, y, 0.17f); left.Add(Box(u, y, 0.24f, 0.24f));
            }
            if (Keep == null) return;
            string id = r.Room.Id ?? "";
            if (id == "g_hall")
            {
                Medals(g, a, mid + inw * 0.95f, left); Chart(g, a, mid - inw * 0.95f, left);
                // 전시실을 되찾기 전에는 유물도 여기 모아 둔다
                var top = Gallery ? new List<string>() : Keep.Relics;
                Shelves(g, b, mid + inw * 0.85f, 1.9f, top, Keep.Loot, right); Board(g, b, mid - inw * 1.1f, 1.3f, 0.72f, right);
            }
            else if (r.Room.Kind == RoomKind.Display) { Shelves(g, a, mid, Math.Min(3.4f, half * 2f - 1.2f), Keep.Relics, Keep.Loot, left); Medals(g, b, mid, right); }
            else if (id == "t_study") Board(g, b, mid, Math.Min(2.4f, half * 2f - 1f), 0.9f, right);
            else if (use == RoomUse.Kitchen) Pantry(g, b, mid, Math.Min(2.4f, half * 2f - 1.2f), Keep.Foods, right);
            else if (use == RoomUse.Store) Pantry(g, b, mid, Math.Min(2.2f, half * 2f - 1.2f), Keep.Stocks, right);
            else if (id == "g_work") GunRack(g, b, mid, right);
        }

        bool Gallery { get { foreach (var r in DwellingDatabase.Rooms) if (r.Kind == RoomKind.Display && m_Restored(r)) return true; return false; } }

        static FacadeRect Box(float u, float y, float hw, float hh) => new FacadeRect(u - hw, y - hh, u + hw, y + hh);

        /// <summary>벽에서 떨어진 상자 (o0 ~ o1).</summary>
        void Bit(int g, Face f, float u0, float y0, float u1, float y1, float o0, float o1, Tint c, float tex = 0.1f)
        {
            var a = f.At(u0, y0, o0); var b = f.At(u1, y1, o1);
            int back = f.AlongX ? (f.Side > 0f ? 16 : 32) : (f.Side > 0f ? 4 : 8);
            Cube(HideLayer.Lining, g, Math.Min(a.X, b.X), y0, Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), y1, Math.Max(a.Z, b.Z), c, tex, 61 & ~back);
        }

        void Framed(int g, Face f, float u, float y, float w, float h, Tint wood, Tint inside)
        {
            Trim(g, f, u - w * 0.5f, y - h * 0.5f, u + w * 0.5f, y + h * 0.5f, 0.03f, wood, 0.6f);
            Put(g, f, u - w * 0.5f + 0.035f, y - h * 0.5f + 0.035f, u + w * 0.5f - 0.035f, y + h * 0.5f - 0.035f, 0.032f, inside * 0.94f, inside, 0.5f);
        }

        // ── 훈장판 ────────────────────────────

        /// <summary>업적마다 훈장 하나. 아직 이루지 못한 자리는 빈 홈으로 남는다.</summary>
        void Medals(int g, Face f, float u, List<FacadeRect> taken)
        {
            int n = Keep.Medals.Count; if (n == 0) return;
            int cols = Math.Max(5, (n + 2) / 3), rows = (n + cols - 1) / cols;
            const float SX = 0.27f, SY = 0.235f;
            float w = cols * SX + 0.14f, h = rows * SY + 0.12f, y = 1.62f;
            Framed(g, f, u, y, w, h, Grade >= 4 ? s_Gold * 0.9f : C(0.36f, 0.24f, 0.16f), C(0.2f, 0.25f, 0.33f));
            taken.Add(Box(u, y, w * 0.5f + 0.06f, h * 0.5f + 0.06f));
            for (int i = 0; i < n; i++)
            {
                float cu = u + (i % cols - (cols - 1) * 0.5f) * SX, cy = y + ((rows - 1) * 0.5f - i / cols) * SY;
                if (!Keep.Medals[i]) { Round(g, f, cu, cy - 0.03f, 0.034f, 0.045f, 8, C(0.14f, 0.18f, 0.25f)); continue; }
                // 리본과 메달. 뒤로 갈수록 어려운 업적이라 빛깔로 나눈다
                var metal = i % 5 < 2 ? s_Bronze : i % 5 < 4 ? s_Silver : C(0.9f, 0.72f, 0.3f);
                var band = new[] { s_Crimson, C(0.22f, 0.4f, 0.62f), C(0.3f, 0.5f, 0.32f), C(0.62f, 0.5f, 0.24f), C(0.46f, 0.3f, 0.54f) }[i % 5];
                Put(g, f, cu - 0.035f, cy + 0.005f, cu + 0.035f, cy + 0.1f, 0.036f, band, 0.3f); Put(g, f, cu - 0.008f, cy + 0.005f, cu + 0.008f, cy + 0.1f, 0.038f, s_Sheet, 0f);
                Round(g, f, cu, cy - 0.035f, 0.04f, 0.055f, 12, metal * 0.72f); Round(g, f, cu, cy - 0.035f, 0.043f, 0.044f, 12, metal * 1.15f);
                // 가운데 무늬: 업적마다 다르다
                float s = 0.016f + i % 3 * 0.004f;
                if (i % 4 == 0) Round(g, f, cu, cy - 0.035f, 0.046f, s, 6, metal * 0.55f);
                else if (i % 4 == 1) { Put(g, f, cu - s, cy - 0.041f, cu + s, cy - 0.029f, 0.046f, metal * 0.55f, 0f); Put(g, f, cu - 0.006f, cy - 0.035f - s, cu + 0.006f, cy - 0.035f + s, 0.046f, metal * 0.55f, 0f); }
                else if (i % 4 == 2) Put(g, f, cu - s * 0.8f, cy - 0.035f - s * 0.8f, cu + s * 0.8f, cy - 0.035f + s * 0.8f, 0.046f, band, 0f);
                else { Put(g, f, cu - s, cy - 0.05f, cu - s + 0.009f, cy - 0.02f, 0.046f, metal * 0.55f, 0f); Put(g, f, cu + s - 0.009f, cy - 0.05f, cu + s, cy - 0.02f, 0.046f, metal * 0.55f, 0f); }
            }
        }

        // ── 지도와 쪽지 ─────────────────────────

        /// <summary>장벽 안의 지도: 살아 돌아온 지역에 깃발 핀이 꽂히고 실로 이어진다.</summary>
        void Chart(int g, Face f, float u, List<FacadeRect> taken)
        {
            int n = Keep.Maps.Count; if (n == 0) return;
            const float W = 1.24f, H = 0.8f, Y = 1.62f;
            Framed(g, f, u, Y, W, H, s_Board * 0.8f, C(0.78f, 0.7f, 0.52f)); taken.Add(Box(u, Y, W * 0.5f + 0.06f, H * 0.5f + 0.06f));
            // 물길과 장벽
            for (int i = 0; i < 6; i++) { float q = u - 0.5f + i * 0.17f, d = (float)Math.Sin(i * 1.1f) * 0.06f; Put(g, f, q, Y - 0.06f + d, q + 0.18f, Y - 0.02f + d, 0.034f, C(0.46f, 0.58f, 0.62f), 0.2f); }
            Put(g, f, u - 0.55f, Y + 0.3f, u + 0.55f, Y + 0.315f, 0.034f, s_Ink, 0f);
            (float u, float y)? last = null;
            for (int i = 0; i < n; i++)
            {
                float a = u + (i % 4 - 1.5f + (i / 4 % 2) * 0.5f) * 0.27f - 0.04f, b = Y + (i / 4 % 2 == 0 ? 0.16f : -0.2f) + i % 3 * 0.035f;
                var land = new[] { C(0.62f, 0.5f, 0.36f), C(0.56f, 0.62f, 0.4f), C(0.66f, 0.56f, 0.44f), C(0.6f, 0.6f, 0.56f) }[i % 4];
                Round(g, f, a, b, 0.035f, 0.1f, 7, land); Put(g, f, a - 0.06f, b - 0.012f, a + 0.03f, b - 0.002f, 0.037f, s_Ink, 0f); Put(g, f, a - 0.06f, b + 0.012f, a + 0.05f, b + 0.02f, 0.037f, s_Ink, 0f);
                if (!Keep.Maps[i]) continue;
                if (last != null) Thread(g, f, last.Value.u, last.Value.y, a, b + 0.03f, 0.052f);
                last = (a, b + 0.03f);
                Bit(g, f, a - 0.006f, b, a + 0.006f, b + 0.075f, 0.036f, 0.06f, s_Ink); Put(g, f, a, b + 0.04f, a + 0.055f, b + 0.08f, 0.061f, s_Crimson * 1.2f, 0f);
            }
        }

        /// <summary>두 핀을 잇는 붉은 실.</summary>
        void Thread(int g, Face f, float u0, float y0, float u1, float y1, float o)
        {
            float du = u1 - u0, dy = y1 - y0, l = (float)Math.Sqrt(du * du + dy * dy); if (l < 0.01f) return;
            float nu = -dy / l * 0.004f, ny = du / l * 0.004f;
            Quad(HideLayer.Lining, g, f.At(u0 - nu, y0 - ny, o), f.At(u0 + nu, y0 + ny, o), f.At(u1 + nu, y1 + ny, o), f.At(u1 - nu, y1 - ny, o), f.Way(0f, 0f, 1f), s_Crimson, 0f);
        }

        /// <summary>읽은 쪽지를 지역마다 모아 핀으로 꽂은 판.</summary>
        void Board(int g, Face f, float u, float w, float h, List<FacadeRect> taken)
        {
            const float Y = 1.62f;
            Framed(g, f, u, Y, w, h, s_Board * 0.9f, s_Cork); taken.Add(Box(u, Y, w * 0.5f + 0.06f, h * 0.5f + 0.06f));
            var old = m_R; m_R = new Random(5501);
            int cols = Math.Max(4, (int)(w / 0.19f)), rows = Math.Max(2, (int)((h - 0.1f) / 0.2f)), n = Math.Min(cols * rows, Keep.Notes.Count);
            var order = new List<int>(); for (int i = 0; i < cols * rows; i++) order.Insert(m_R.Next(order.Count + 1), i);
            var dyes = new[] { s_Sheet, C(0.84f, 0.88f, 0.9f), C(0.92f, 0.84f, 0.6f), C(0.86f, 0.74f, 0.68f), C(0.8f, 0.86f, 0.72f), C(0.86f, 0.82f, 0.88f), C(0.78f, 0.74f, 0.66f) };
            (float u, float y)? last = null;
            for (int i = 0; i < n; i++)
            {
                int k = order[i]; float cu = u + (k % cols - (cols - 1) * 0.5f) * (w - 0.1f) / cols + Rnd(-0.015f, 0.015f), cy = Y + ((rows - 1) * 0.5f - k / cols) * (h - 0.08f) / rows + Rnd(-0.015f, 0.015f), lean = Rnd(-0.14f, 0.14f);
                var c = dyes[Keep.Notes[i] % dyes.Length] * Rnd(0.92f, 1.04f);
                float pw = 0.07f, ph = 0.085f, cs = (float)Math.Cos(lean), sn = (float)Math.Sin(lean), o = 0.036f + i % 3 * 0.002f;
                HidePoint P(float x, float y) => f.At(cu + x * cs - y * sn, cy + x * sn + y * cs, o);
                Quad(HideLayer.Lining, g, P(-pw, -ph), P(-pw, ph), P(pw, ph), P(pw, -ph), f.Way(0f, 0f, 1f), c, 0.1f);
                for (int j = 0; j < 4; j++) Put(g, f, cu - 0.05f, cy + 0.035f - j * 0.028f, cu + (j == 3 ? 0.01f : 0.05f), cy + 0.041f - j * 0.028f, o + 0.0015f, s_Ink * 1.6f, 0f);
                Bit(g, f, cu - 0.008f, cy + 0.062f, cu + 0.008f, cy + 0.078f, o, 0.055f, i % 2 == 0 ? s_Crimson * 1.2f : s_Gold);
                // 이어지는 이야기끼리 붉은 실로 잇는다
                if (i % 3 == 1 && last != null) Thread(g, f, last.Value.u, last.Value.y, cu, cy + 0.07f, 0.054f);
                last = (cu, cy + 0.07f);
            }
            if (n == 0) { Put(g, f, u - 0.08f, Y - 0.08f, u + 0.08f, Y + 0.1f, 0.036f, s_Sheet, 0.1f); Bit(g, f, u - 0.008f, Y + 0.07f, u + 0.008f, Y + 0.086f, 0.036f, 0.055f, s_Gold); }
            m_R = old;
        }

        // ── 선반 ─────────────────────────────

        void Ledge(int g, Face f, float u, float y, float w, float deep)
        {
            var wood = Plan.Level >= 2 ? C(0.44f, 0.29f, 0.19f) : C(0.54f, 0.39f, 0.26f);
            Trim(g, f, u - w * 0.5f, y - 0.03f, u + w * 0.5f, y, deep, wood, 0.7f);
            foreach (float k in new[] { -0.4f, 0.4f }) { Bit(g, f, u + w * k - 0.015f, y - 0.15f, u + w * k + 0.015f, y - 0.03f, 0f, 0.03f, wood * 0.7f); Bit(g, f, u + w * k - 0.012f, y - 0.06f, u + w * k + 0.012f, y - 0.03f, 0.03f, deep * 0.8f, wood * 0.7f); }
        }

        /// <summary>두 단 선반: 위에는 유물, 아래에는 전리품. 자리가 모자라면 앞엣것부터 놓는다.</summary>
        void Shelves(int g, Face f, float u, float w, List<string> relics, List<string> loot, List<FacadeRect> taken)
        {
            taken.Add(Box(u, 1.58f, w * 0.5f + 0.05f, 0.54f));
            int fit = Math.Max(3, (int)(w / 0.34f));
            // 유물이 없으면 전리품이 두 단을 다 쓴다
            if (relics.Count == 0 && loot.Count > fit) { relics = loot.GetRange(0, fit); loot = loot.GetRange(fit, loot.Count - fit); }
            var rest = new List<string>(relics); rest.AddRange(loot);
            for (int row = 0; row < 2; row++)
            {
                float y = row == 0 ? 1.66f : 1.24f;
                Ledge(g, f, u, y, w, ShelfDeep);
                var l = relics.Count > fit ? (row == 0 ? relics.GetRange(0, fit) : rest.GetRange(fit, Math.Min(fit, rest.Count - fit))) : row == 0 ? relics : loot;
                int n = Math.Min(fit, l.Count);
                for (int i = 0; i < n; i++) Curio(g, f, u + (i - (fit - 1) * 0.5f) * w / fit, y, l[i]);
                // 비어 있는 자리의 먼지 자국
                for (int i = n; i < fit; i++) { var p = u + (i - (fit - 1) * 0.5f) * w / fit; Bit(g, f, p - 0.07f, y, p + 0.07f, y + 0.002f, 0.05f, 0.17f, C(0.64f, 0.52f, 0.4f)); }
            }
        }

        static readonly string[] s_Shaped = { "crown", "dollhead", "music", "chain", "core", "gpu", "camera", "dress", "eye" };
        /// <summary>제 모습이 있는 전리품인지 (나머지는 꾸러미로 놓인다).</summary>
        public static bool Shaped(string id) { foreach (var s in s_Shaped) if ((id ?? "").Contains(s)) return true; return false; }

        /// <summary>선반에 놓인 유물이나 전리품 하나 (너비 0.26, 높이 0.3, 깊이 0.2 안). 모르는 것은 끈으로 묶은 꾸러미다.</summary>
        void Curio(int g, Face f, float u, float y, string id)
        {
            const float O = 0.11f;
            void B(float u0, float y0, float u1, float y1, float o0, float o1, Tint c) => Bit(g, f, u + u0, y + y0, u + u1, y + y1, o0, o1, c);
            void Pane(float u0, float y0, float u1, float y1, float o, Tint c) => Put(g, f, u + u0, y + y0, u + u1, y + y1, o, c, 0f);
            void Tube(float du, float y0, float y1, float o, float r0, float r1, Tint c, Tint top) { var p = f.At(u + du, 0f, o); Drum(HideLayer.Lining, g, p.X, y + y0, y + y1, p.Z, r0, r1, 8, c, top, 0f); }
            id ??= "";
            if (id.Contains("photo")) { B(-0.11f, 0f, 0.11f, 0.17f, 0.07f, 0.09f, C(0.4f, 0.27f, 0.17f)); Pane(-0.09f, 0.02f, 0.09f, 0.15f, 0.092f, C(0.76f, 0.66f, 0.5f)); for (int i = 0; i < 4; i++) { Pane(-0.07f + i * 0.035f, 0.025f, -0.045f + i * 0.035f, 0.07f + i % 2 * 0.012f, 0.094f, s_Ink * 1.5f); Pane(-0.065f + i * 0.035f, 0.075f + i % 2 * 0.012f, -0.05f + i * 0.035f, 0.092f + i % 2 * 0.012f, 0.094f, C(0.84f, 0.7f, 0.56f)); } }
            else if (id.Contains("letter")) { B(-0.09f, 0f, 0.09f, 0.125f, 0.08f, 0.09f, C(0.88f, 0.8f, 0.64f)); Pane(-0.085f, 0.06f, 0.085f, 0.064f, 0.092f, s_Ink * 2f); Round(g, f, u, y + 0.062f, 0.094f, 0.016f, 8, s_Crimson); }
            else if (id.Contains("toy")) { B(-0.11f, 0.02f, 0.1f, 0.04f, 0.07f, 0.14f, s_Ink); B(-0.02f, 0.04f, 0.09f, 0.1f, 0.075f, 0.135f, s_Crimson * 1.2f); B(-0.1f, 0.04f, -0.03f, 0.14f, 0.07f, 0.14f, C(0.24f, 0.4f, 0.6f)); Tube(0.06f, 0.1f, 0.14f, O, 0.014f, 0.02f, s_Gold, s_Ink); foreach (float q in new[] { -0.07f, 0f, 0.06f }) Round(g, f, u + q, y + 0.022f, 0.142f, 0.022f, 8, s_Gold); }
            else if (id.Contains("book") || id.Contains("diary")) { var c = id.Contains("diary") ? C(0.24f, 0.34f, 0.46f) : C(0.7f, 0.36f, 0.3f); B(-0.07f, 0f, 0.07f, 0.19f, 0.08f, 0.12f, c); Pane(-0.05f, 0.11f, 0.05f, 0.15f, 0.122f, s_Sheet); Pane(-0.035f, 0.04f, 0.035f, 0.08f, 0.122f, c * 1.5f); }
            else if (id.Contains("ring")) { B(-0.06f, 0f, 0.06f, 0.05f, 0.07f, 0.16f, C(0.42f, 0.2f, 0.18f)); B(-0.06f, 0.05f, 0.06f, 0.13f, 0.065f, 0.08f, C(0.5f, 0.14f, 0.2f)); Round(g, f, u, y + 0.08f, 0.09f, 0.024f, 10, s_Gold); Round(g, f, u, y + 0.08f, 0.092f, 0.015f, 10, C(0.5f, 0.14f, 0.2f)); Round(g, f, u, y + 0.106f, 0.094f, 0.009f, 6, C(0.76f, 0.9f, 0.98f)); }
            else if (id.Contains("tape")) { B(-0.11f, 0f, 0.11f, 0.13f, 0.07f, 0.13f, C(0.34f, 0.35f, 0.38f)); Pane(-0.085f, 0.045f, 0.045f, 0.115f, 0.132f, C(0.7f, 0.6f, 0.44f)); foreach (float q in new[] { -0.05f, 0.01f }) Round(g, f, u + q, y + 0.08f, 0.134f, 0.02f, 8, s_Sheet); Round(g, f, u + 0.08f, y + 0.08f, 0.134f, 0.022f, 8, s_Ink); }
            else if (id.Contains("final")) { Tube(0f, 0f, 0.05f, O, 0.085f, 0.075f, C(0.2f, 0.24f, 0.28f), C(0.3f, 0.35f, 0.4f)); Tube(0f, 0.05f, 0.2f, O, 0.035f, 0.035f, C(0.4f, 0.86f, 0.9f), C(0.7f, 1f, 1f)); Tube(0f, 0.2f, 0.225f, O, 0.07f, 0.06f, C(0.2f, 0.24f, 0.28f), C(0.3f, 0.35f, 0.4f)); }
            else if (id.Contains("crown")) { Tube(0f, 0f, 0.02f, O, 0.09f, 0.09f, s_Crimson * 0.7f, s_Crimson); Tube(0f, 0.02f, 0.09f, O, 0.06f, 0.07f, s_Gold * 1.15f, s_Ink); for (int i = 0; i < 3; i++) B(-0.06f + i * 0.05f, 0.09f, -0.04f + i * 0.05f, 0.14f - i % 2 * 0.02f, O + 0.04f, O + 0.055f, s_Gold * 1.3f); }
            else if (id.Contains("dollhead")) { Tube(0f, 0f, 0.03f, O, 0.05f, 0.04f, s_Dark, s_Dark); Tube(0f, 0.03f, 0.09f, O, 0.035f, 0.07f, C(0.92f, 0.8f, 0.72f), C(0.92f, 0.8f, 0.72f)); Tube(0f, 0.09f, 0.16f, O, 0.072f, 0.06f, C(0.92f, 0.8f, 0.72f), C(0.5f, 0.34f, 0.24f)); Tube(0f, 0.14f, 0.2f, O, 0.077f, 0.045f, C(0.5f, 0.34f, 0.24f), C(0.54f, 0.38f, 0.28f)); foreach (float q in new[] { -0.025f, 0.025f }) Pane(q - 0.008f, 0.095f, q + 0.008f, 0.118f, 0.184f, s_Ink); }
            else if (id.Contains("music")) { B(-0.08f, 0f, 0.08f, 0.08f, 0.06f, 0.17f, C(0.5f, 0.28f, 0.2f)); Pane(-0.07f, 0.02f, 0.07f, 0.06f, 0.172f, s_Gold); B(-0.08f, 0.08f, 0.08f, 0.17f, 0.055f, 0.068f, C(0.46f, 0.25f, 0.18f)); Tube(0f, 0.08f, 0.15f, O, 0.022f, 0.006f, C(0.94f, 0.8f, 0.84f), s_Sheet); }
            else if (id.Contains("chain")) { B(-0.06f, 0f, 0.06f, 0.16f, 0.07f, 0.1f, C(0.22f, 0.2f, 0.3f)); for (int i = 0; i < 7; i++) { double a = Math.PI * i / 6.0; Pane((float)Math.Cos(a) * 0.04f - 0.007f, 0.12f - (float)Math.Sin(a) * 0.065f, (float)Math.Cos(a) * 0.04f + 0.007f, 0.134f - (float)Math.Sin(a) * 0.065f, 0.103f, s_Gold * 1.25f); } Round(g, f, u, y + 0.045f, 0.105f, 0.014f, 8, s_Gold * 1.3f); }
            else if (id.Contains("core")) { Tube(0f, 0f, 0.04f, O, 0.06f, 0.06f, s_Metal, s_Metal); Tube(0f, 0.04f, 0.14f, O, 0.045f, 0.045f, C(1f, 0.6f, 0.24f), C(1f, 0.8f, 0.5f)); Tube(0f, 0.14f, 0.17f, O, 0.06f, 0.05f, s_Metal, s_Metal * 1.3f); }
            else if (id.Contains("gpu")) { B(-0.1f, 0f, 0.1f, 0.12f, 0.08f, 0.1f, C(0.16f, 0.34f, 0.24f)); Pane(-0.03f, 0.03f, 0.03f, 0.09f, 0.103f, s_Ink); for (int i = 0; i < 5; i++) Pane(-0.085f + i * 0.036f, 0.004f, -0.065f + i * 0.036f, 0.018f, 0.103f, s_Gold); }
            else if (id.Contains("camera")) { B(-0.09f, 0f, 0.09f, 0.1f, 0.08f, 0.14f, C(0.2f, 0.19f, 0.19f)); Pane(-0.09f, 0.075f, 0.09f, 0.1f, 0.142f, s_Silver); B(-0.03f, 0.1f, 0.03f, 0.125f, 0.09f, 0.13f, s_Silver); Round(g, f, u, y + 0.045f, 0.16f, 0.036f, 10, s_Ink * 1.6f); Round(g, f, u, y + 0.045f, 0.163f, 0.024f, 10, C(0.3f, 0.42f, 0.56f)); }
            else if (id.Contains("dress")) { Tube(0f, 0f, 0.02f, O, 0.05f, 0.05f, s_Dark, s_Dark); Tube(0f, 0.03f, 0.15f, O, 0.085f, 0.03f, C(0.84f, 0.5f, 0.6f), C(0.9f, 0.6f, 0.68f)); Tube(0f, 0.15f, 0.22f, O, 0.03f, 0.042f, C(0.88f, 0.58f, 0.66f), C(0.94f, 0.86f, 0.84f)); }
            else if (id.Contains("eye")) { B(-0.1f, 0f, 0.1f, 0.05f, 0.05f, 0.17f, s_Dark * 1.4f); for (int i = 0; i < 3; i++) { var c = new[] { C(0.36f, 0.56f, 0.8f), C(0.44f, 0.66f, 0.4f), C(0.7f, 0.46f, 0.26f) }[i]; Round(g, f, u - 0.06f + i * 0.06f, y + 0.078f, 0.1f, 0.026f, 8, C(0.94f, 0.93f, 0.9f)); Round(g, f, u - 0.06f + i * 0.06f, y + 0.078f, 0.103f, 0.014f, 8, c); Round(g, f, u - 0.06f + i * 0.06f, y + 0.078f, 0.105f, 0.006f, 6, s_Ink); } }
            else { var c = Tint.Mix(C(0.66f, 0.5f, 0.32f), C(0.5f, 0.44f, 0.54f), (StableHash(id) & 255) / 255f); B(-0.085f, 0f, 0.085f, 0.13f, 0.06f, 0.17f, c); B(-0.012f, 0f, 0.012f, 0.134f, 0.058f, 0.174f, s_Sheet); Pane(-0.085f, 0.055f, 0.085f, 0.075f, 0.173f, s_Sheet); }
        }

        /// <summary>찬장과 재료 선반: 창고에 있는 갈래마다, 많을수록 여러 개 늘어놓는다.</summary>
        void Pantry(int g, Face f, float u, float w, List<(string id, int count)> goods, List<FacadeRect> taken)
        {
            if (w < 0.8f) return;
            taken.Add(Box(u, 1.58f, w * 0.5f + 0.05f, 0.5f));
            int per = (int)(w / 0.13f), at = 0;
            foreach (float y in new[] { 1.62f, 1.26f }) Ledge(g, f, u, y, w, 0.2f);
            foreach (var (id, count) in goods)
                for (int i = 0; i < Math.Min(5, 1 + count / 2) && at < per * 2; i++, at++)
                {
                    float y = at < per ? 1.62f : 1.26f, v = u + (at % per - (per - 1) * 0.5f) * w / per, h = StableHash(id);
                    var p = f.At(v, 0f, 0.1f);
                    void Jar(float r, float high, Tint c, Tint top, Tint label) { Drum(HideLayer.Lining, g, p.X, y, y + high, p.Z, r, r, 8, c, top, 0f); Put(g, f, v - r * 0.7f, y + high * 0.25f, v + r * 0.7f, y + high * 0.65f, 0.1f + r + 0.002f, label, 0f); }
                    if (id.StartsWith("drink_water")) { Jar(0.034f, 0.17f, C(0.6f, 0.78f, 0.86f), C(0.3f, 0.5f, 0.7f), C(0.9f, 0.94f, 0.96f)); }
                    else if (id.StartsWith("drink")) Jar(0.034f, 0.12f, C(0.76f, 0.24f, 0.2f), s_Silver, s_Sheet);
                    else if (id == "food_can" || id == "food_stew") Jar(0.045f, 0.1f, s_Silver, s_Silver * 1.1f, id == "food_can" ? C(0.7f, 0.3f, 0.22f) : C(0.78f, 0.6f, 0.24f));
                    else if (id == "food_bar" || id == "food_ration" || id.StartsWith("med_")) { bool med = id.StartsWith("med_"); var c = med ? C(0.88f, 0.87f, 0.84f) : C(0.72f, 0.56f, 0.3f); Bit(g, f, v - 0.05f, y, v + 0.05f, y + 0.085f, 0.05f, 0.15f, c); Put(g, f, v - 0.012f, y + 0.02f, v + 0.012f, y + 0.065f, 0.152f, med ? s_Crimson : s_Sheet, 0f); Put(g, f, v - 0.028f, y + 0.034f, v + 0.028f, y + 0.052f, 0.153f, med ? s_Crimson : s_Sheet, 0f); }
                    else if (id == "mat_cloth") Bit(g, f, v - 0.055f, y, v + 0.055f, y + 0.07f + i * 0.01f, 0.04f, 0.17f, Tint.Mix(C(0.72f, 0.68f, 0.6f), C(0.46f, 0.56f, 0.64f), i * 0.25f));
                    else if (id == "mat_fuel" || id == "mat_battery") { Bit(g, f, v - 0.045f, y, v + 0.045f, y + 0.14f, 0.05f, 0.15f, id == "mat_fuel" ? C(0.66f, 0.22f, 0.18f) : C(0.24f, 0.28f, 0.34f)); Put(g, f, v - 0.03f, y + 0.05f, v + 0.03f, y + 0.09f, 0.152f, C(0.86f, 0.7f, 0.26f), 0f); }
                    else Jar(0.04f, 0.11f + (Math.Abs(h) % 3) * 0.02f, Tint.Mix(C(0.64f, 0.5f, 0.34f), C(0.44f, 0.54f, 0.5f), (StableHash(id) & 7) / 7f), s_Dark * 1.5f, s_Sheet);
                }
        }

        /// <summary>작업실의 총걸이: 창고에 있는 총의 갈래마다 윤곽이 다르다 (다섯 자루까지).</summary>
        void GunRack(int g, Face f, float u, List<FacadeRect> taken)
        {
            int n = Math.Min(5, Keep.Guns.Count);
            const float W = 1.5f, Y = 1.58f, H = 0.96f;
            Framed(g, f, u, Y, W, H, s_Board * 0.7f, s_Board * 1.05f); taken.Add(Box(u, Y, W * 0.5f + 0.05f, H * 0.5f + 0.05f));
            for (int i = 0; i < 5; i++)
            {
                float y = Y + 0.36f - i * 0.18f;
                foreach (float s in new[] { -0.32f, 0.3f }) Bit(g, f, u + s - 0.012f, y - 0.04f, u + s + 0.012f, y - 0.015f, 0.03f, 0.1f, s_Dark);
                if (i >= n) continue;
                var c = Keep.Guns[i]; bool small = c == WeaponClass.HG, wood = c == WeaponClass.RF || c == WeaponClass.SG || i % 2 == 1;
                float l = small ? 0.24f : c == WeaponClass.SMG ? 0.52f : c == WeaponClass.AR ? 0.8f : c == WeaponClass.MG ? 0.96f : 1.05f, a = u - l * 0.5f;
                var steel = C(0.2f, 0.21f, 0.23f); var stock = wood ? C(0.5f, 0.32f, 0.2f) : C(0.28f, 0.29f, 0.27f);
                const float O0 = 0.05f, O1 = 0.085f;
                if (small) { Bit(g, f, a, y - 0.012f, a + l, y + 0.035f, O0, O1, steel); Bit(g, f, a + 0.01f, y - 0.1f, a + 0.06f, y - 0.012f, O0, O1, stock); continue; }
                Bit(g, f, a, y - 0.045f, a + l * 0.26f, y + 0.025f, O0, O1, stock); Bit(g, f, a + l * 0.26f, y - 0.02f, a + l * 0.58f, y + 0.035f, O0, O1, steel);
                Bit(g, f, a + l * 0.58f, y - 0.018f, a + l * 0.78f, y + 0.024f, O0, O1, stock * 1.1f); Bit(g, f, a + l * 0.78f, y - 0.002f, a + l, y + 0.014f, O0 + 0.008f, O1 - 0.008f, steel * 1.3f);
                if (c != WeaponClass.SG && c != WeaponClass.RF) Bit(g, f, a + l * 0.44f, y - 0.095f, a + l * 0.44f + (c == WeaponClass.MG ? 0.11f : 0.045f), y - 0.02f, O0, O1, steel * 1.2f);
                if (c == WeaponClass.RF || l > 1f) Bit(g, f, a + l * 0.34f, y + 0.045f, a + l * 0.56f, y + 0.072f, O0 + 0.004f, O1 - 0.004f, steel * 0.8f);
            }
        }
    }
}
