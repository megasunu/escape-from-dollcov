using System;

namespace Dollcov.Core.Progress
{
    /// <summary>중간 크기 방(<see cref="RoomDress"/>)의 벽 게시물: 쓰임마다 다른 판에 붙인 종이. 남은 빈 벽에만 달고, 벽 그물에 함께 담긴다.</summary>
    public sealed partial class InnerWallPaint
    {
        void RoomNotice()
        {
            var r = m_S.Room;
            if (r.Area < RoomDress.Least || r.Area > RoomDress.Most || m_S.U1 - m_S.U0 < 1.5f) return;
            int seed = InnerWalls.Seed((int)Math.Round((m_P.Mid + m_S.U0) * 10f), (int)Math.Round(m_P.Wall.Line * 10f), m_S.Side > 0f ? 711 : 712);
            if (seed % 10 >= 7) return;
            // 나란한 방은 번호가 달라 판의 모양도 다르다
            int turn = (InnerWalls.SeedOf(m_In.Of, r, 713) + r.Id) % 5;
            bool rough = m_S.Use == RoomUse.Works || m_S.Use == RoomUse.Store || m_S.Use == RoomUse.Cabin;
            float wide = turn == 1 ? 1.5f : turn == 3 ? 0.75f : 1.15f, high = turn == 3 ? 1f : 0.72f, y = 1.62f, u = 0f;
            bool ok = false;
            for (int i = 0; i < 9 && !ok; i++) ok = Room(u = m_S.U0 + wide * 0.5f + 0.12f + (m_S.U1 - m_S.U0 - wide - 0.24f) * ((seed / 11 + i * 4) % 9) / 8f, y, wide, high);
            if (!ok) return;
            var back = rough ? m_Wood * 0.8f : turn % 2 == 0 ? new Tint(0.56f, 0.43f, 0.29f) : Tint.Mix(m_B, s_Steel, 0.4f);
            float o = 0.037f;
            if (turn == 4)
            {
                // 판을 떼어 간 자리와 남은 종이 몇 장
                Panel(u, y, wide, high, o, Tint.Mix(m_A, s_White, 0.3f));
                foreach (float s in new[] { -1f, 1f }) Panel(u + s * (wide * 0.5f - 0.05f), y + high * 0.5f - 0.05f, 0.025f, 0.025f, o + 0.003f, s_Iron);
            }
            else { Box(u, y, wide, high, 0f, o, turn % 2 == 0 ? m_Wood * 0.75f : s_Steel * 0.8f, 0.4f); Panel(u, y, wide - 0.07f, high - 0.07f, o + 0.002f, back); }
            int cols = turn == 1 ? 6 : turn == 3 ? 2 : 4, rows = turn == 3 ? 3 : 2;
            float cw = (wide - 0.12f) / cols, ch = (high - 0.12f) / rows;
            for (int i = 0; i < cols * rows; i++)
            {
                int k = InnerWalls.Seed(seed % 9973, i, 714);
                if (k % 7 < (turn == 4 ? 5 : 2)) continue;
                float x = u - wide * 0.5f + 0.06f + cw * (i % cols + 0.5f), v = y + high * 0.5f - 0.06f - ch * (i / cols + 0.5f), lean = turn == 1 ? 0f : (k / 7 % 9 - 4) * 0.03f;
                float w = cw * (0.66f + k / 64 % 4 * 0.05f), h = ch * (0.68f + k / 256 % 4 * 0.05f), q = o + 0.005f;
                bool gay = m_S.Use == RoomUse.School || m_S.Use == RoomUse.Shop || m_S.Use == RoomUse.Home || m_S.Use == RoomUse.Kitchen;
                var c = gay && k % 3 == 0 ? Tint.Mix(s_Cloths[k / 16 % s_Cloths.Length], s_Paper, 0.45f) : s_Paper * (0.9f + k / 32 % 5 * 0.04f);
                Panel(x, v, w, h, q, c, lean);
                if (gay && k % 2 == 0) { Panel(x, v, w * 0.36f, w * 0.36f, q + 0.002f, s_Cloths[k / 128 % s_Cloths.Length], 0.785f); }
                else for (int n = 0; n < 3; n++) Panel(x, v + h * (0.24f - n * 0.2f), w * (n == 2 ? 0.45f : 0.7f), 0.012f, q + 0.002f, n == 0 && !gay ? s_Red : s_Iron * 1.6f, lean);
                Panel(x, v + h * 0.42f, 0.02f, 0.02f, q + 0.004f, k % 2 == 0 ? s_Red : s_Brass, 0.4f);
            }
            Tell("방 게시물");
        }
    }
}
