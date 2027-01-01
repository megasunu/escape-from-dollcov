using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Nature
{
    /// <summary>
    /// 나무·덤불·바위의 그물을 엔진 없이 모으는 그릇. 색은 눈에 보이는 색(감마) 그대로이고 <see cref="Tex"/> 는 무늬 세기다.
    /// <see cref="Sway"/> 는 바람에 흔들리는 정도(0 줄기 … 1 잎 끝)이며 겉면 셰이더가 읽는다.
    /// </summary>
    public sealed class PlantMesh
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), C = new List<Vector3>();
        public readonly List<float> Sway = new List<float>(), Tex = new List<float>();
        public readonly List<int> T = new List<int>();

        public int Faces => T.Count / 3;

        public int Vert(Vector3 v, Vector3 n, Vector3 c, float sway, float tex)
        {
            V.Add(v); N.Add(n); C.Add(c); Sway.Add(sway); Tex.Add(tex);
            return V.Count - 1;
        }

        public void Face(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>바깥(out)을 바라보도록 감는 방향을 맞춰 세모를 넣는다 (시계 방향이 앞면).</summary>
        public void Face(int a, int b, int c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), outward) < 0f) Face(a, c, b);
            else Face(a, b, c);
        }

        /// <summary>작은 해시 (0~1). 같은 수는 늘 같은 값.</summary>
        public static float Hash(int i, int seed)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffff) / 65535f;
            }
        }

        public static Vector3 Turn(float deg, float y = 0f) => new Vector3(MathF.Cos(deg * Rad), y, MathF.Sin(deg * Rad));
        public const float Rad = MathF.PI / 180f;
        static Vector3 Unit(Vector3 v) { float l = v.Length(); return l < 1e-6f ? Vector3.UnitY : v / l; }

        /// <summary>가지 하나 (끝으로 갈수록 가는 대롱). 밑과 끝의 마개는 없다.</summary>
        public void Limb(Vector3 a, Vector3 b, float r0, float r1, int sides, Vector3 col, float sway0, float sway1, float tex = 0.35f)
        {
            var d = Unit(b - a);
            var x = Unit(Vector3.Cross(d, MathF.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            var z = Vector3.Cross(d, x);
            bool tip = r1 < 0.004f;
            int at = V.Count;
            for (int i = 0; i < sides; i++)
            {
                float t = i * MathF.PI * 2f / sides;
                var n = x * MathF.Cos(t) + z * MathF.Sin(t);
                // 아래를 보는 쪽은 그늘지게
                var c = col * (0.82f + 0.18f * n.Y);
                Vert(a + n * r0, n, c, sway0, tex);
                if (!tip) Vert(b + n * r1, n, c, sway1, tex);
            }
            if (tip) Vert(b, d, col, sway1, tex);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (tip) { Face(at + i, at + j, at + sides, N[at + i] + N[at + j]); continue; }
                int p = at + i * 2, q = at + j * 2;
                var o = N[p] + N[q];
                Face(p, p + 1, q, o); Face(p + 1, q + 1, q, o);
            }
        }

        /// <summary>잎 뭉치의 속: 울퉁불퉁한 공. 아래쪽은 under 빛깔로 어두워진다.</summary>
        public void Puff(Vector3 c, Vector3 r, Vector3 col, Vector3 under, int seed, int lat, int lon, float jitter, float sway, float tex = 0.7f)
        {
            int at = V.Count;
            for (int y = 0; y <= lat; y++)
            {
                bool pole = y == 0 || y == lat;
                float th = y * MathF.PI / lat;
                for (int x = 0; x < (pole ? 1 : lon); x++)
                {
                    float ph = (x + (y % 2) * 0.5f) * MathF.PI * 2f / lon;
                    var d = new Vector3(MathF.Sin(th) * MathF.Cos(ph), MathF.Cos(th), MathF.Sin(th) * MathF.Sin(ph));
                    float k = 1f + (Hash(y * 100 + x, seed) - 0.5f) * jitter * 2f;
                    var n = Unit(d / r);
                    float up = Math.Clamp(d.Y * 0.6f + 0.55f, 0f, 1f);
                    Vert(c + d * r * k, n, Vector3.Lerp(under, col, up) * (0.93f + 0.14f * Hash(y * 100 + x, seed + 5)), sway, tex);
                }
            }
            int Id(int y, int x) => y == 0 ? at : y == lat ? at + 1 + (lat - 1) * lon : at + 1 + (y - 1) * lon + (x % lon + lon) % lon;
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    // 줄마다 반 칸씩 어긋나므로 홀짝에 따라 가르는 방향이 다르다
                    int s = y % 2;
                    int a = Id(y, x), b = Id(y, x + 1), e = Id(y + 1, x + s), f = Id(y + 1, x + 1 + s), g = Id(y + 1, x + (s == 0 ? 0 : 1));
                    if (y == 0) { Out(a, Id(1, x), Id(1, x + 1), c); continue; }
                    if (y == lat - 1) { Out(a, b, Id(lat, 0), c); continue; }
                    if (s == 0) { Out(a, b, g, c); Out(b, g, f, c); }
                    else { Out(a, b, e, c); Out(a, e, Id(y + 1, x), c); }
                }
        }

        void Out(int a, int b, int c, Vector3 center) => Face(a, b, c, V[a] + V[b] + V[c] - center * 3f);

        /// <summary>마름모꼴 잎 조각 하나 (한 면): 뿌리는 뭉치에 묻히고 끝이 바깥으로 들린다.</summary>
        public void Spray(Vector3 root, Vector3 along, Vector3 side, float len, Vector3 n, Vector3 col, Vector3 tipCol, float sway, float tex = 0.6f)
        {
            var wide = root + along * len * 0.52f;
            int a = Vert(root, n, col * 0.8f, sway * 0.6f, tex), b = Vert(wide - side, n, col, sway * 0.85f, tex), c = Vert(wide + side, n, col, sway * 0.85f, tex), d = Vert(root + along * len, n, tipCol, sway, tex);
            Face(a, b, c, n); Face(b, d, c, n);
        }

        /// <summary>
        /// 잎 뭉치: 어두운 속 둘레에 잎 조각이 기와처럼 겹쳐 가장자리가 들쭉날쭉하다. leaves 가 0 이면 먼 모양 (속만 조금 크게).
        /// </summary>
        public void Clump(Vector3 c, Vector3 r, Vector3 col, int seed, int leaves, float leaf, float sway, float shade = 0.5f)
        {
            var under = col * shade;
            if (leaves <= 0) { Puff(c, r * 1.1f, col * 0.97f, under, seed, 3, 6, 0.2f, sway); return; }
            Puff(c, r * 0.86f, col * 0.7f, under * 0.75f, seed, 4, 6, 0.16f, sway * 0.7f);
            for (int i = 0; i < leaves; i++)
            {
                // 공 위에 고르게 퍼뜨리고 밑바닥은 비운다
                float h = Hash(i, seed + 11), h2 = Hash(i, seed + 23), h3 = Hash(i, seed + 37);
                float y = Math.Clamp(1f - (i + 0.5f) / leaves * 1.5f + (h3 - 0.5f) * 0.12f, -1f, 1f), q = MathF.Sqrt(MathF.Max(0f, 1f - y * y));
                float ph = i * 2.39996f + seed + h * 0.5f;
                var d = new Vector3(MathF.Cos(ph) * q, y, MathF.Sin(ph) * q);
                var round = Unit(new Vector3(-d.Z, 0.001f, d.X));
                // 면을 따라 아래로 누웠다가 끝만 들린다
                var fall = Unit(Vector3.Cross(round, d)); if (fall.Y > 0f) fall = -fall;
                var along = Unit(fall * 0.9f + round * (h - 0.5f) * 1.7f + d * (0.25f + 0.4f * h2));
                float len = leaf * (1.25f + 0.75f * h);
                var side = Unit(Vector3.Cross(along, d)) * leaf * (0.42f + 0.22f * h2);
                var tone = Vector3.Lerp(under, col, Math.Clamp(y * 0.6f + 0.66f, 0f, 1f)) * (0.84f + 0.34f * h3);
                Spray(c + d * r * 0.9f - along * len * 0.3f, along, side, len, Unit(d / r + d * 0.2f), tone, tone * 1.18f, sway);
            }
        }

        /// <summary>
        /// 바늘잎나무의 가지 층: 가운데에서 뻗은 가지들이 끝에서 뾰족하게 처진다. 위는 밝고 밑은 어둡다. tip 은 가지 끝의 빛깔.
        /// </summary>
        public void Skirt(Vector3 top, float r, float drop, int spokes, float yaw, Vector3 col, Vector3 tip, int seed, float sway, bool under)
        {
            int at = V.Count, n = spokes * 2;
            Vert(top, Vector3.UnitY, col * 0.8f, sway * 0.4f, 0.8f);
            for (int i = 0; i < n; i++)
            {
                bool valley = i % 2 == 1;
                float h = Hash(i, seed);
                float k = valley ? 0.6f + 0.12f * h : 0.88f + 0.24f * h;
                float a = (yaw + i * 360f / n + (h - 0.5f) * 10f) * Rad;
                var d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a));
                var p = top + d * r * k - Vector3.UnitY * drop * (valley ? 0.55f : 0.95f + 0.2f * h);
                Vert(p, Unit(d * drop + Vector3.UnitY * r * 0.9f), valley ? col * 0.72f : tip * (0.92f + 0.16f * h), sway * (valley ? 0.7f : 1f), 0.8f);
            }
            for (int i = 0; i < n; i++) Face(at, at + 1 + i, at + 1 + (i + 1) % n, Vector3.UnitY);
            if (!under) return;
            // 밑면: 줄기 쪽으로 오목하게 들어간 어두운 그늘
            int lo = V.Count;
            var dark = col * 0.42f;
            Vert(top - Vector3.UnitY * drop * 0.45f, -Vector3.UnitY, dark * 0.7f, sway * 0.4f, 0.5f);
            for (int i = 0; i < n; i++) Vert(V[at + 1 + i], Unit(new Vector3(N[at + 1 + i].X, -1f, N[at + 1 + i].Z)), dark, Sway[at + 1 + i], 0.5f);
            for (int i = 0; i < n; i += 1) Face(lo, lo + 1 + i, lo + 1 + (i + 1) % n, -Vector3.UnitY);
        }

        /// <summary>늘어진 가지 하나 (버들잎·이끼): 위가 넓고 아래로 갈수록 가늘다. 두 면.</summary>
        public void Strand(Vector3 a, Vector3 mid, Vector3 b, Vector3 side, Vector3 n, Vector3 col, Vector3 tipCol, float sway)
        {
            int at = V.Count;
            Vert(a - side * 0.7f, n, col, sway * 0.3f, 0.5f); Vert(a + side * 0.7f, n, col, sway * 0.3f, 0.5f);
            Vert(mid - side, n, Vector3.Lerp(col, tipCol, 0.5f), sway * 0.7f, 0.5f); Vert(mid + side, n, Vector3.Lerp(col, tipCol, 0.5f), sway * 0.7f, 0.5f);
            Vert(b, n, tipCol, sway, 0.5f);
            void Two(int p, int q, int r) { Face(at + p, at + q, at + r); Face(at + p, at + r, at + q); }
            Two(0, 1, 2); Two(1, 3, 2); Two(2, 3, 4);
        }
    }
}
