using System;
using System.Numerics;
using Dollcov.Core.Gear;

namespace Dollcov.Core.Icons
{
    /// <summary>
    /// 총·칼·수류탄의 그물(<see cref="GearMesh"/>)을 옆에서 본 그림으로 굽는다. 원근 없이 깊이를 재어 가리고,
    /// 가로세로 두 배로 찍어 줄인다. 깊이가 크게 꺾이는 곳에는 가는 줄을 넣어 작게 줄여도 부분이 갈라져 보인다.
    /// </summary>
    public static class GearPicture
    {
        const int Over = 2;

        /// <summary>그물을 maxW × maxH 안에 꽉 차게 굽는다. right 와 up 은 그림의 오른쪽과 위가 되는 그물의 방향이다.</summary>
        public static IconCanvas Bake(GearMesh m, Vector3[] v, Vector3[] n, Vector3 right, Vector3 up, float maxW, float maxH, float k, float lift = 1f)
        {
            // 눈을 향하는 방향: 그물은 왼손 좌표라 (오른쪽, 위, 화면 안쪽)이 (x, y, z) 와 같은 짝이 된다
            var toEye = -Vector3.Cross(right, up);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            int count = v.Length;
            var sx = new float[count]; var sy = new float[count]; var sz = new float[count];
            for (int i = 0; i < count; i++) { sx[i] = Vector3.Dot(v[i], right); sy[i] = -Vector3.Dot(v[i], up); sz[i] = Vector3.Dot(v[i], toEye); }
            foreach (int i in m.T) // 숨긴 부분은 세모가 한 점이지만 자리를 넓히지 않게 넓이 있는 것만 잰다
            {
                if (float.IsNaN(sx[i])) continue;
                x0 = MathF.Min(x0, sx[i]); x1 = MathF.Max(x1, sx[i]); y0 = MathF.Min(y0, sy[i]); y1 = MathF.Max(y1, sy[i]);
            }
            float s = MathF.Min(maxW / (x1 - x0), maxH / (y1 - y0));
            var c = new IconCanvas((x1 - x0) * s + 2f, (y1 - y0) * s + 2f, k);
            int W = c.W * Over, H = c.H * Over;
            float f = s * k * Over, off = k * Over;
            for (int i = 0; i < count; i++) { sx[i] = (sx[i] - x0) * f + off; sy[i] = (sy[i] - y0) * f + off; }

            var depth = new float[W * H];
            var face = new int[W * H];
            for (int i = 0; i < depth.Length; i++) { depth[i] = float.NegativeInfinity; face[i] = -1; }
            var T = m.T;
            for (int t = 0; t < T.Length; t += 3)
            {
                int a = T[t], b = T[t + 1], d = T[t + 2];
                float area = (sx[b] - sx[a]) * (sy[d] - sy[a]) - (sy[b] - sy[a]) * (sx[d] - sx[a]);
                if (MathF.Abs(area) < 1e-4f) continue;
                int px0 = Math.Max(0, (int)MathF.Min(sx[a], MathF.Min(sx[b], sx[d]))), px1 = Math.Min(W - 1, (int)MathF.Max(sx[a], MathF.Max(sx[b], sx[d])) + 1);
                int py0 = Math.Max(0, (int)MathF.Min(sy[a], MathF.Min(sy[b], sy[d]))), py1 = Math.Min(H - 1, (int)MathF.Max(sy[a], MathF.Max(sy[b], sy[d])) + 1);
                float inv = 1f / area;
                float dux = (sy[d] - sy[a]) * inv, duy = -(sx[d] - sx[a]) * inv, dvx = -(sy[b] - sy[a]) * inv, dvy = (sx[b] - sx[a]) * inv;
                for (int py = py0; py <= py1; py++)
                {
                    float ry = py + 0.5f - sy[a], rx = px0 + 0.5f - sx[a];
                    float u = rx * dux + ry * duy, w = rx * dvx + ry * dvy;
                    for (int px = px0; px <= px1; px++, u += dux, w += dvx)
                    {
                        if (u < 0f || w < 0f || u + w > 1f) continue;
                        float z = sz[a] + (sz[b] - sz[a]) * u + (sz[d] - sz[a]) * w;
                        int i = py * W + px;
                        if (z > depth[i]) { depth[i] = z; face[i] = t; }
                    }
                }
            }

            const float Share = 1f / (Over * Over), Step = 0.0045f;
            for (int py = 0; py < c.H; py++)
            for (int px = 0; px < c.W; px++)
            {
                float r = 0f, g = 0f, b = 0f, al = 0f;
                for (int q = 0; q < Over * Over; q++)
                {
                    int x = px * Over + q % Over, y = py * Over + q / Over, i = y * W + x, t = face[i];
                    if (t < 0) continue;
                    int va = T[t], vb = T[t + 1], vc = T[t + 2];
                    float area = (sx[vb] - sx[va]) * (sy[vc] - sy[va]) - (sy[vb] - sy[va]) * (sx[vc] - sx[va]);
                    float rx = x + 0.5f - sx[va], ry = y + 0.5f - sy[va];
                    float u = (rx * (sy[vc] - sy[va]) - ry * (sx[vc] - sx[va])) / area, w = (ry * (sx[vb] - sx[va]) - rx * (sy[vb] - sy[va])) / area;
                    var nn = n[va] * (1f - u - w) + n[vb] * u + n[vc] * w;
                    var col = m.C[va];
                    var sur = m.S[va];
                    float cr = col.X, cg = col.Y, cb = col.Z;
                    if (sur.Z > 0f)
                    {
                        // 나뭇결: 길이를 따라 흐르는 어두운 줄
                        float gy = Vector3.Dot(v[va], up) * (1f - u - w) + Vector3.Dot(v[vb], up) * u + Vector3.Dot(v[vc], up) * w;
                        float gx = Vector3.Dot(v[va], right) * (1f - u - w) + Vector3.Dot(v[vb], right) * u + Vector3.Dot(v[vc], right) * w;
                        float grain = 1f - 0.16f * sur.Z * (0.5f + 0.5f * MathF.Sin(gy * 900f + MathF.Sin(gx * 40f) * 2.2f));
                        cr *= grain; cg *= grain; cb *= grain;
                    }
                    // 게임 속 총은 어두워서 작은 칸에서는 뭉개진다: 그림에서는 어두운 쪽을 끌어올린다
                    cr = Raise(cr, lift); cg = Raise(cg, lift); cb = Raise(cb, lift);
                    IconCanvas.Light(Vector3.Dot(nn, right) * 0.95f, -Vector3.Dot(nn, up) * 0.95f, 0.25f + sur.X * 0.75f, ref cr, ref cg, ref cb);
                    // 뒤로 물러난 면의 가장자리: 앞의 것이 드리운 그늘 줄
                    float near = depth[i];
                    if (x > 0) near = MathF.Max(near, depth[i - 1]);
                    if (y > 0) near = MathF.Max(near, depth[i - W]);
                    if (x + 1 < W) near = MathF.Max(near, depth[i + 1]);
                    if (y + 1 < H) near = MathF.Max(near, depth[i + W]);
                    float dark = 1f - 0.5f * MathF.Min(1f, MathF.Max(0f, near - depth[i] - Step * 0.4f) / Step);
                    r += cr * dark; g += cg * dark; b += cb * dark; al += 1f;
                }
                if (al > 0f) c.Put(px, py, r * Share, g * Share, b * Share, al * Share);
            }
            return c;
        }

        static float Raise(float v, float lift) => lift <= 0f ? v : v + (MathF.Pow(v, 0.62f) * 0.96f + 0.03f - v) * lift;

        /// <summary>오른쪽 옆에서 본 총 (총구가 오른쪽).</summary>
        public static IconCanvas Gun(GunShape g, float fireInterval, float maxW, float maxH, float k)
        {
            var m = g.Mesh;
            var v = (Vector3[])m.V.Clone(); var n = (Vector3[])m.N.Clone();
            var p = new PartPose[GearMesh.Parts];
            g.Motion.Pose(99f, fireInterval, false, -1f, 5, false, p);
            for (int i = 0; i < p.Length; i++) GunMotion.Apply(m, i, p[i], v, n);
            return Bake(m, v, n, Vector3.UnitZ, Vector3.UnitY, maxW, maxH, k);
        }
    }
}
