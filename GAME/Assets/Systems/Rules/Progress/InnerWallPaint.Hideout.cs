using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 걸어 다니는 은신처의 안벽: 출격 지도의 안벽과 같은 마감·낡은 자리·창 둘레·벽에 단 것을 낮은 벽(2.4m)에 맞춰 그린다.
    /// 은신처의 벽에는 아래 띠와 창 구멍이 없으므로 유리는 여기서 바로 그린다. 문틀과 윗면은 <see cref="HideoutDecor"/> 가 맡는다.
    /// </summary>
    public sealed partial class InnerWallPaint
    {
        /// <summary>커튼의 천을 그리는 대신 자리를 적어 둘 곳 (없으면 접힌 천을 바로 그린다).</summary>
        public List<LooseCurtain> Loose;

        /// <summary>지도의 성격 대신 은신처가 정한 빛깔과 낡음으로.</summary>
        public InnerWallPaint(InnerWalls inner, WallMood mood) : this(inner) { m_Mood = mood; }

        /// <summary>
        /// 벽 한 토막. from 은 마감이 시작하는 높이(문 위의 벽이면 문 높이), bare 면 몰딩과 벽에 단 것 없이 낡은 자리만 (무너진 방),
        /// pictures 는 먼저 걸 액자의 수, fit 은 벽에 단 것을 채울지.
        /// </summary>
        public void DrawHideout(InnerPiece p, ILiningPen pen, float from, bool bare, int pictures, bool fit, Tint skyLow, Tint skyHigh)
        {
            m_Pen = pen; m_P = p;
            m_R = new Random(InnerWalls.Seed((int)Math.Round(p.Mid * 10f), (int)Math.Round(p.Wall.Line * 10f), (p.Wall.AlongX ? 5 : 6) + (p.Lintel ? 4 : 0)));
            foreach (var s in p.Spans)
            {
                m_S = s;
                pen.Turn(s.Side);
                Tone(s);
                Finish(from);
                if (p.Lintel)
                {
                    // 문 위의 벽은 낮아서 몰딩을 따로 그린다 (옆 벽과 이어지게)
                    float w = s.U1 - s.U0, mid = (s.U0 + s.U1) * 0.5f;
                    Put(s.U0, m_Top, s.U1, m_H - 0.004f, 0.043f, m_Trim, 0.4f); Box(mid, m_Top - 0.045f, w, 0.09f, 0f, 0.032f, m_Trim * 0.9f, 0.4f, false);
                    continue;
                }
                Scars();
                Base();
                if (bare) continue;
                Molding(from);
                m_Busy.Clear(); m_Busy.AddRange(s.Taken);
                foreach (var q in s.Panes) { Glass(q, skyLow, skyHigh); Window(q); }
                for (int i = 0; i < pictures; i++) Picture();
                if (fit) Fittings();
            }
        }

        /// <summary>유리와 나무 창틀: 위로 갈수록 밝은 하늘, 비스듬한 비침, 십자 창살.</summary>
        void Glass(FacadeRect q, Tint low, Tint high)
        {
            float mid = (q.U0 + q.U1) * 0.5f, w = q.U1 - q.U0, h = q.Y1 - q.Y0, y = (q.Y0 + q.Y1) * 0.5f;
            m_Pen.Quad(new WallPoint(q.U0 - 0.02f, q.Y0 - 0.02f, 0.004f), new WallPoint(q.U0 - 0.02f, q.Y1 + 0.02f, 0.004f), new WallPoint(q.U1 + 0.02f, q.Y1 + 0.02f, 0.004f), new WallPoint(q.U1 + 0.02f, q.Y0 - 0.02f, 0.004f), s_Front, low, high, high, low, 0f);
            // 창밖 먼 지붕의 윤곽
            float r = Rnd(0.16f, 0.3f) * h;
            Put(q.U0, q.Y0, q.U0 + w * 0.38f, q.Y0 + r, 0.007f, low * 0.62f, 0f); Put(q.U0 + w * 0.46f, q.Y0, q.U1, q.Y0 + r * 0.7f, 0.007f, low * 0.7f, 0f);
            foreach (float s in new[] { 0.16f, 0.27f }) Line(q.U0 + w * (s + 0.08f), q.Y0 + h * 0.08f, q.U0 + w * (s + 0.3f), q.Y1 - h * 0.08f, s < 0.2f ? 0.06f : 0.025f, s < 0.2f ? 0.06f : 0.025f, 0.01f, Tint.Mix(high, new Tint(1f, 1f, 1f), 0.35f));
            foreach (float s in new[] { -1f, 1f })
            {
                Box(mid + s * (w * 0.5f + 0.045f), y, 0.09f, h + 0.18f, 0f, 0.036f, m_Trim * 0.94f, 0.4f);
                Box(mid, y + s * (h * 0.5f + 0.045f), w, 0.09f, 0f, 0.036f, m_Trim * 0.94f, 0.4f);
            }
            Box(mid, y, 0.045f, h, 0f, 0.028f, m_Trim * 0.9f, 0.3f); Box(mid, y + h * 0.1f, w, 0.035f, 0f, 0.024f, m_Trim * 0.9f, 0.3f);
        }

        /// <summary>액자: 언덕과 해, 바다와 배, 인형의 초상, 단추 꽃.</summary>
        void Picture()
        {
            bool tall = Odds(45);
            float w = tall ? Rnd(0.36f, 0.46f) : Rnd(0.56f, 0.8f), h = tall ? Rnd(0.5f, 0.62f) : Rnd(0.38f, 0.48f);
            if (!Place(w + 0.04f, h + 0.04f, 1.6f, 1.78f, out float u, out float y)) return;
            Tell("액자");
            var wood = Any(m_Wood * 0.7f, s_Brass, m_Wood * 1.1f, s_Iron * 1.4f);
            Box(u, y, w, h, 0f, 0.035f, wood, 0.4f);
            Put(u - w * 0.5f + 0.035f, y - h * 0.5f + 0.035f, u + w * 0.5f - 0.035f, y + h * 0.5f - 0.035f, 0.037f, s_White, 0.2f);
            float l = u - w * 0.5f + 0.07f, r = u + w * 0.5f - 0.07f, b = y - h * 0.5f + 0.07f, t = y + h * 0.5f - 0.07f;
            var ink = Any(s_Cloths);
            if (tall) { Put(l, b, r, t, 0.039f, ink * 0.8f, 0.2f); Doll(u, y, h * 0.3f, 0.041f, s_Paper); return; }
            bool sea = Odds(50);
            Put(l, b, r, t, 0.039f, sea ? new Tint(0.62f, 0.72f, 0.76f) : new Tint(0.78f, 0.62f, 0.44f), 0.2f);
            Panel(u + w * 0.16f, y + h * 0.1f, h * 0.16f, h * 0.16f, 0.041f, new Tint(0.88f, 0.76f, 0.46f), 0.785f);
            Put(l, b, r, b + h * (sea ? 0.26f : 0.16f), 0.042f, sea ? new Tint(0.24f, 0.4f, 0.48f) : new Tint(0.3f, 0.38f, 0.22f), 0.2f);
            if (sea) { Line(u - w * 0.2f, b + h * 0.26f, u + w * 0.02f, b + h * 0.26f, 0.05f, 0.05f, 0.044f, s_Iron); Line(u - w * 0.09f, b + h * 0.28f, u - w * 0.09f, b + h * 0.56f, 0.12f, 0.006f, 0.044f, s_White); }
            else { Line(u - w * 0.24f, b + h * 0.1f, u - w * 0.12f, b + h * 0.4f, 0.24f, 0.01f, 0.043f, new Tint(0.4f, 0.44f, 0.26f)); Line(u + w * 0.1f, b + h * 0.1f, u + w * 0.2f, b + h * 0.3f, 0.2f, 0.01f, 0.043f, new Tint(0.34f, 0.4f, 0.24f)); }
        }
    }
}
