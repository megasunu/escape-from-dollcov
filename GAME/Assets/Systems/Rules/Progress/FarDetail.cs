using System;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 멀리서 보는 탈것과 가구의 간단한 모습: 화면에서 두 화소가 안 되는 조각은 빼고, 둥근 것은 모를 줄인다.
    /// 윤곽과 큰 면의 빛깔은 그대로라 바뀌는 순간이 눈에 띄지 않는다. 엔진을 쓰지 않아 규칙 검사로 면 수와 윤곽을 잰다.
    /// </summary>
    public static class FarDetail
    {
        /// <summary>카메라에서 이보다 먼 탈것과 키 큰 가구는 간단한 모습으로 그린다 (m). 여기서 5cm 는 세로 1080 화면의 두 화소가 못 된다.</summary>
        public const float Range = 32f;

        /// <summary>멀리서는 보이지 않는 조각인지: 아주 작은 것과, 가늘고 짧은 것.</summary>
        public static bool Lost(float w, float h, float d)
        {
            float most = Math.Max(w, Math.Max(h, d)), least = Math.Min(w, Math.Min(h, d)), mid = w + h + d - most - least;
            return most < 0.09f || mid < 0.035f && most < 0.6f;
        }

        /// <summary>겉에 붙인 판(이음매, 작은 등)이 보이지 않는지. 줄은 길어도 1화소가 안 된다.</summary>
        public static bool Hairline(float a, float b) => Math.Min(a, b) < 0.03f || Math.Max(a, b) < 0.09f;

        /// <summary>둥근 것의 모 수.</summary>
        public static int Sides(int sides, float radius) => Math.Min(sides, radius < 0.06f ? 4 : radius < 0.15f ? 6 : radius < 0.4f ? 8 : 12);
    }

    /// <summary>가구를 간단한 모습으로 줄여 다른 붓에 넘기는 붓.</summary>
    public sealed class FarPen : IFurniturePen
    {
        readonly IFurniturePen m_To;
        public FarPen(IFurniturePen to) { m_To = to; }

        public void Box(float x, float y, float z, float w, float h, float d, Tint c, Stuff s, float rx, float ry, float rz, float tex)
        {
            if (!FarDetail.Lost(w, h, d)) m_To.Box(x, y, z, w, h, d, c, s, rx, ry, rz, tex);
        }

        public void Cyl(float x, float y, float z, float h, float r0, float r1, int sides, Tint c, Stuff s, float rx, float ry, float rz, Tint? top, bool bottom)
        {
            float r = Math.Max(r0, r1);
            if (!FarDetail.Lost(r * 2f, h, r * 2f)) m_To.Cyl(x, y, z, h, r0, r1, FarDetail.Sides(sides, r), c, s, rx, ry, rz, top, bottom && r > 0.1f);
        }

        /// <summary>작은 공은 여섯 모 통으로. 인형 머리는 둥근 윤곽이 보이므로 그대로 둔다.</summary>
        public void Ball(float x, float y, float z, float w, float h, float d, Tint c, Stuff s)
        {
            if (FarDetail.Lost(w, h, d)) return;
            if (Math.Max(w, Math.Max(h, d)) < 0.18f) m_To.Cyl(x, y, z, h * 0.92f, (w + d) * 0.22f, (w + d) * 0.19f, 6, c, s, 0f, 0f, 0f, null, false);
            else m_To.Ball(x, y, z, w, h, d, c, s);
        }

        public void Soft(float x, float y, float z, float w, float h, float d, float bevel, bool puff, Tint c, Stuff s, float rx, float ry, float rz, float tex)
            => Box(x, y, z, w, h, d, c, s, rx, ry, rz, tex);

        /// <summary>천은 한 칸 건너 한 칸씩 잇는다. 너비 쪽은 촘촘한 주름일 때만 (이불은 가로 점이 접힌 자락의 자리라 빼면 좁아진다).</summary>
        public void Sheet(float[] xyz, int nx, int nz, Tint c, Stuff s, bool both)
        {
            int sx = nx >= 8 && nx % 2 == 0 ? 2 : 1, sz = nz >= 4 && nz % 2 == 0 ? 2 : 1, mx = nx / sx, mz = nz / sz;
            if (sx * sz == 1) { m_To.Sheet(xyz, nx, nz, c, s, both); return; }
            var p = new float[(mx + 1) * (mz + 1) * 3];
            for (int k = 0; k <= mz; k++)
                for (int i = 0; i <= mx; i++) Array.Copy(xyz, (k * sz * (nx + 1) + i * sx) * 3, p, (k * (mx + 1) + i) * 3, 3);
            m_To.Sheet(p, mx, mz, c, s, both);
        }

        public void Blade(float x0, float y0, float z0, float x1, float y1, float z1, float sx, float sz, Tint root, Tint tip) => m_To.Blade(x0, y0, z0, x1, y1, z1, sx, sz, root, tip);
    }
}
