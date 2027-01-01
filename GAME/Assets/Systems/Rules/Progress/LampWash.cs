using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>
    /// 밤 등불이 벽과 물건을 밝히는 빛 지도. 지도를 위에서 본 칸마다 등불이 오는 쪽과 세기, 등의 높이를 적어 두면
    /// 겉면 셰이더(Dollcov/Surface)가 세계 좌표로 읽어 옆면을 밝힌다. 건물은 빛을 막으므로 벽 뒤와 실내에는 빛이 없다.
    /// 칸 하나는 네 바이트: 등 쪽 x·z (128 이 0), 세기, 등 높이(<see cref="TopHeight"/> 를 255 로).
    /// 겉모습에만 쓴다 (적의 눈과 은신에는 쓰지 않는다).
    /// </summary>
    public sealed class LampWash
    {
        public const float TopHeight = 8f;
        /// <summary>바깥벽의 겉면은 건물 선에서 벽 두께의 절반만큼 나와 있다.</summary>
        const float Skin = PlanBuilding.WallThickness * 0.5f;

        public readonly int Size;
        public readonly float Area;
        public byte[] Pixels { get; private set; }
        readonly IList<PlanBuilding> m_Buildings;
        readonly List<PlanBuilding> m_Near = new List<PlanBuilding>();
        readonly float m_Cell;

        /// <param name="area">지도를 덮는 네모의 한 변 (m, 가운데가 0).</param>
        public LampWash(int size, float area, IList<PlanBuilding> buildings)
        {
            Size = size; Area = area; m_Cell = area / size;
            m_Buildings = buildings;
            Pixels = new byte[size * size * 4];
            for (int i = 0; i < Pixels.Length; i += 4) { Pixels[i] = Pixels[i + 1] = 128; }
        }

        /// <summary>그림으로 옮긴 뒤 메모리(4MB)를 놓는다.</summary>
        public void Release() => Pixels = null;

        /// <summary>벽 속에 걸친 칸은 이 깊이까지 겉면의 빛을 이어받는다 (칸 사이를 섞어 읽을 때 벽 앞이 어두워지지 않게).</summary>
        float Bleed => m_Cell * 0.5f;

        /// <summary>등 하나를 더한다. h 는 불 높이, radius 는 빛이 닿는 거리, power 는 세기(0~1).</summary>
        public void Add(float x, float z, float h, float radius, float power)
        {
            h = Math.Max(0f, Math.Min(h, TopHeight));
            m_Near.Clear();
            PlanBuilding home = null;
            if (m_Buildings != null)
                foreach (var b in m_Buildings)
                {
                    if (b.X0 - Skin > x + radius || b.X1 + Skin < x - radius || b.Z0 - Skin > z + radius || b.Z1 + Skin < z - radius) continue;
                    if (x > b.X0 && x < b.X1 && z > b.Z0 && z < b.Z1) home = b;
                    else m_Near.Add(b);
                }
            // 옆면이 받는 빛은 등이 머리 위에 있을수록 비스듬하다. 가슴 높이를 기준으로 셈한다
            float rise = Math.Max(0.5f, h - 1.5f);
            int ax = Cell(x - radius), bx = Cell(x + radius), az = Cell(z - radius), bz = Cell(z + radius);
            for (int iz = az; iz <= bz; iz++)
                for (int ix = ax; ix <= bx; ix++)
                {
                    float px = Mid(ix), pz = Mid(iz);
                    float d2 = (px - x) * (px - x) + (pz - z) * (pz - z);
                    if (d2 >= radius * radius) continue;
                    bool lit = home != null ? px > home.X0 && px < home.X1 && pz > home.Z0 && pz < home.Z1 : Surface(ref px, ref pz);
                    float dx = x - px, dz = z - pz;
                    d2 = dx * dx + dz * dz;
                    float fall = Math.Max(0f, 1f - d2 / (radius * radius));
                    fall *= fall * power;
                    if (lit)
                        foreach (var b in m_Near)
                            if (Crosses(b, x, z, px, pz)) { lit = false; break; }
                    Put((iz * Size + ix) * 4, dx, dz, lit ? fall : 0f, (float)Math.Sqrt(d2 + rise * rise), h);
                }
        }

        void Put(int i, float dx, float dz, float fall, float dist, float h)
        {
            float was = Pixels[i + 2] / 255f, sum = was + fall;
            // 빛이 없는 칸에도 높이는 적는다: 옆 칸과 섞어 읽을 때 높이가 엉뚱해지지 않게
            if (sum <= 0f) { if (Pixels[i + 3] == 0) Pixels[i + 3] = Byte(h / TopHeight); return; }
            if (fall <= 0f) return;
            Pixels[i + 3] = Byte((Pixels[i + 3] / 255f * was + h / TopHeight * fall) / sum);
            Pixels[i] = Signed(Pixels[i], dx / dist * fall);
            Pixels[i + 1] = Signed(Pixels[i + 1], dz / dist * fall);
            Pixels[i + 2] = Byte(sum);
        }

        static byte Byte(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v * 255f + 0.5f)));
        static byte Signed(byte was, float add) => (byte)Math.Max(1, Math.Min(255, was + (int)Math.Round(add * 127f)));

        int Cell(float v) => Math.Max(0, Math.Min(Size - 1, (int)Math.Floor((v + Area * 0.5f) / m_Cell)));
        float Mid(int i) => (i + 0.5f) * m_Cell - Area * 0.5f;

        /// <summary>벽에 걸친 자리는 가장 가까운 겉면으로 옮긴다. 더 깊은 실내면 거짓.</summary>
        bool Surface(ref float x, ref float z)
        {
            foreach (var b in m_Near)
            {
                float w = x - (b.X0 - Skin), e = b.X1 + Skin - x, s = z - (b.Z0 - Skin), n = b.Z1 + Skin - z;
                float deep = Math.Min(Math.Min(w, e), Math.Min(s, n));
                if (deep <= 0f) continue;
                if (deep > Bleed) return false;
                if (deep == w) x = b.X0 - Skin;
                else if (deep == e) x = b.X1 + Skin;
                else if (deep == s) z = b.Z0 - Skin;
                else z = b.Z1 + Skin;
                return true;
            }
            return true;
        }

        /// <summary>등에서 그 자리까지 그은 줄이 건물을 지나는지. 겉면에 닿기만 한 것은 지나지 않은 것으로 친다.</summary>
        static bool Crosses(PlanBuilding b, float x0, float z0, float x1, float z1)
        {
            const float inset = Skin - 0.04f;
            float from = 0f, to = 1f;
            return Clip(b.X0 - inset, b.X1 + inset, x0, x1 - x0, ref from, ref to)
                && Clip(b.Z0 - inset, b.Z1 + inset, z0, z1 - z0, ref from, ref to) && to > from;
        }

        static bool Clip(float lo, float hi, float p, float d, ref float from, ref float to)
        {
            if (Math.Abs(d) < 1e-6f) return p > lo && p < hi;
            float a = (lo - p) / d, b = (hi - p) / d;
            if (a > b) { float t = a; a = b; b = t; }
            if (a > from) from = a;
            if (b < to) to = b;
            return to > from;
        }

        /// <summary>셰이더와 같은 셈: 그 자리의 옆면(바깥을 보는 방향 nx, nz)이 받는 빛. 규칙 검사용 (높이에 따른 옅어짐은 뺀다).</summary>
        public float Side(float x, float z, float nx, float nz)
        {
            x += nx * Reach; z += nz * Reach;
            float u = (x + Area * 0.5f) / m_Cell - 0.5f, v = (z + Area * 0.5f) / m_Cell - 0.5f;
            int iu = (int)Math.Floor(u), iv = (int)Math.Floor(v);
            float r = 0, g = 0, b = 0;
            for (int k = 0; k < 4; k++)
            {
                int cu = Math.Max(0, Math.Min(Size - 1, iu + (k & 1))), cv = Math.Max(0, Math.Min(Size - 1, iv + (k >> 1)));
                float w = ((k & 1) == 1 ? u - iu : 1 - u + iu) * (k >> 1 == 1 ? v - iv : 1 - v + iv);
                int i = (cv * Size + cu) * 4;
                r += w * (Pixels[i] - 128) / 127f; g += w * (Pixels[i + 1] - 128) / 127f; b += w * Pixels[i + 2] / 255f;
            }
            return Math.Max(0f, r * nx + g * nz + Wrap * b);
        }

        /// <summary>셰이더가 빛 지도를 읽을 때 면에서 바깥으로 물러서는 거리 (m). 벽의 안쪽 면은 실내 칸을 읽게 된다.</summary>
        public const float Reach = 0.5f;
        /// <summary>등을 비스듬히 비낀 면이 받는 몫.</summary>
        public const float Wrap = 0.2f;
    }
}
