using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 조각을 크기로 가르는 붓. 큰 조각은 벽 그물의 앞쪽에 담아 멀리서도 그리고, 작은 조각은 뒤쪽에 담아 가까이에서만 그린다.
    /// 모양을 같은 씨앗으로 두 번 흘려 보내면 앞뒤로 나뉜다.
    /// </summary>
    public sealed class HouseSieve : IFacadePen
    {
        readonly IFacadePen m_To;
        readonly bool m_Small;
        public HouseSieve(IFacadePen to, bool small) { m_To = to; m_Small = small; }

        /// <summary>서른 걸음 밖에서 두 화소가 안 되거나 점으로만 보이는 것.</summary>
        static bool Tiny(float most, float mid) => most < 0.2f || mid < 0.045f;
        static float Gap(WallPoint a, WallPoint b) => (float)Math.Sqrt((a.U - b.U) * (a.U - b.U) + (a.Y - b.Y) * (a.Y - b.Y) + (a.O - b.O) * (a.O - b.O));

        public void Box(WallPoint at, float w, float h, float d, Tint c, float tex)
        {
            float most = Math.Max(w, Math.Max(h, d)), least = Math.Min(w, Math.Min(h, d));
            if (Tiny(most, w + h + d - most - least) == m_Small) m_To.Box(at, w, h, d, c, tex);
        }
        public void Quad(WallPoint a, WallPoint b, WallPoint c, WallPoint d, WallPoint facing, Tint col, float tex)
        {
            float x = Math.Max(Gap(a, b), Gap(c, d)), y = Math.Max(Gap(b, c), Gap(d, a));
            if (Tiny(Math.Max(x, y), Math.Min(x, y)) == m_Small) m_To.Quad(a, b, c, d, facing, col, tex);
        }
        public void Beam(WallPoint a, WallPoint b, float thick, Tint c) { if (Tiny(Gap(a, b), thick) == m_Small) m_To.Beam(a, b, thick, c); }
        public void Spike(WallPoint root, float length, float radius, Tint c) { if (Tiny(length, radius * 2f) == m_Small) m_To.Spike(root, length, radius, c); }
    }
}
