using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 길가 물건과 뒤질 상자에 쓰는 도형. 모두 땅이나 다른 물건 위에 놓이므로 보이지 않는 밑면은 만들지 않는다
    /// (상자 12면 대신 10면, 모서리를 눕힌 상자가 18면).
    /// </summary>
    public sealed partial class SurfMesh
    {
        /// <summary>네모 하나. a·b 쪽과 c·d 쪽의 법선과 색이 다를 수 있다 (눕힌 모서리가 둥글어 보인다). 바깥을 보게 감는다.</summary>
        void Bent(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nab, Vector3 ncd, Color ab, Color cd)
        {
            Room(4, 6);
            int i = m_Vn;
            bool back = Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), nab + ncd) < 0f;
            Vert(a, nab, ab); Vert(b, nab, ab); Vert(c, ncd, cd); Vert(d, ncd, cd);
            if (back) { Face(i, i + 2, i + 1); Face(i, i + 3, i + 2); }
            else { Face(i, i + 1, i + 2); Face(i, i + 2, i + 3); }
        }

        /// <summary>
        /// 밑면 없는 상자. kx·kz 는 밑면에 견준 윗면의 너비와 깊이 (1 이면 곧다). bevel 이 0 보다 크면 윗모서리를 그만큼 눕히고 edge 색으로 칠한다 (닳은 모서리).
        /// </summary>
        public void Hull(Vector3 center, Vector3 size, float kx, float kz, Quaternion rot, Color color, Color edge, float tex, float bevel)
        {
            var col = Lin(color, tex);
            var rim = Lin(edge, tex);
            var turn = new Turn(rot);
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f, tx = hx * kx, tz = hz * kz;
            var up = turn.Of(Vector3.up);
            Vector3 P(float x, float y, float z) => center + turn.Of(new Vector3(x, y, z));
            for (int k = 0; k < 4; k++)
            {
                bool x = k < 2;
                float s = k % 2 == 0 ? 1f : -1f, rise = Mathf.Max(0.001f, size.y), lean = x ? hx - tx : hz - tz;
                var n = turn.Of((x ? new Vector3(s * rise, lean, 0f) : new Vector3(0f, lean, s * rise)).normalized);
                // 위 모서리에서 bevel 만큼 내려온 높이의 반 너비
                float m = 1f - bevel / rise, mx = Mathf.Lerp(hx, tx, m), mz = Mathf.Lerp(hz, tz, m), y = hy - bevel;
                Vector3 a = x ? P(s * hx, -hy, -hz) : P(-hx, -hy, s * hz), b = x ? P(s * hx, -hy, hz) : P(hx, -hy, s * hz);
                Vector3 c = x ? P(s * mx, y, mz) : P(mx, y, s * mz), d = x ? P(s * mx, y, -mz) : P(-mx, y, s * mz);
                Bent(a, b, c, d, n, n, col, col);
                if (bevel <= 0f) continue;
                Vector3 e = x ? P(s * (tx - bevel), hy, tz - bevel) : P(tx - bevel, hy, s * (tz - bevel)), g = x ? P(s * (tx - bevel), hy, bevel - tz) : P(bevel - tx, hy, s * (tz - bevel));
                Bent(d, c, e, g, n, up, rim, rim);
            }
            float ix = tx - bevel, iz = tz - bevel;
            Bent(P(-ix, hy, -iz), P(-ix, hy, iz), P(ix, hy, iz), P(ix, hy, -iz), up, up, col, col);
        }

        /// <summary>깎아 돌린 통: profile 은 밑에서 위로 (반지름, 높이). cap 을 주면 맨 위를 그 색으로 덮는다.</summary>
        public void Turned(Vector3 foot, Quaternion rot, Vector2[] profile, int sides, Color color, float tex, Color? cap = null)
        {
            var col = Lin(color, tex);
            var turn = new Turn(rot);
            var ring = Circle(sides);
            var up = turn.Of(Vector3.up);
            for (int k = 0; k + 1 < profile.Length; k++)
            {
                Vector2 p = profile[k], q = profile[k + 1];
                var lean = new Vector2(q.y - p.y, p.x - q.x).normalized;
                Room(sides * 2 + 2, sides * 6);
                int b = m_Vn;
                for (int i = 0; i <= sides; i++)
                {
                    var d = turn.Of(ring[i]);
                    var n = d * lean.x + up * lean.y;
                    Vert(foot + d * p.x + up * p.y, n, col);
                    Vert(foot + d * q.x + up * q.y, n, col);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = b + i * 2;
                    Face(a, a + 1, a + 2); Face(a + 1, a + 3, a + 2);
                }
            }
            if (!cap.HasValue) return;
            var last = profile[profile.Length - 1];
            Disc(foot + up * last.y, up, turn, last.x, sides, Lin(cap.Value, tex), true);
        }

        /// <summary>속이 찬 자루: 길이는 x 쪽이고 두 끝이 납작하게 여며졌다 (40면). 밑은 눌려 평평하다.</summary>
        public void Sack(Vector3 center, Vector3 size, Quaternion rot, Color color, Color under, float tex, int seed)
        {
            Color col = Lin(color, tex), low = Lin(under, tex);
            var turn = new Turn(rot);
            const int Around = 6;
            Room(4 * Around, 3 * Around * 6 + 24);
            int b = m_Vn;
            for (int k = 0; k < 4; k++)
            {
                float x = k == 0 ? -0.5f : k == 1 ? -0.3f : k == 2 ? 0.3f : 0.5f, fat = k == 0 || k == 3 ? 0.3f : 1f, wide = k == 0 || k == 3 ? 0.74f : 1f, swell = 1f + Jit(k, seed) * 0.16f;
                for (int i = 0; i < Around; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2f / Around, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    var p = new Vector3(x * size.x, (s > 0f ? s * 0.5f * fat * swell : s * 0.5f * Mathf.Max(fat, 0.5f)) * size.y, c * 0.5f * wide * swell * size.z);
                    var n = new Vector3((k == 0 ? -0.5f : k == 3 ? 0.5f : 0f), s, c).normalized;
                    Vert(center + turn.Of(p), turn.Of(n), s > 0f ? col : low);
                }
            }
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < Around; i++)
                {
                    int p = b + k * Around + i, q = b + k * Around + (i + 1) % Around;
                    Face(p, p + Around, q); Face(q, p + Around, q + Around);
                }
            // 여민 두 끝
            Face(b, b + 1, b + 2); Face(b, b + 2, b + 5); Face(b + 5, b + 2, b + 3); Face(b + 5, b + 3, b + 4);
            int e = b + 3 * Around;
            Face(e, e + 2, e + 1); Face(e, e + 5, e + 2); Face(e + 5, e + 3, e + 2); Face(e + 5, e + 4, e + 3);
        }

        /// <summary>양 끝이 뚫린 막대 (이음매가 보이지 않는 난간·철사·줄).</summary>
        public void Rod(Vector3 a, Vector3 b, float r, int sides, Color color, float tex)
        {
            var d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            d.Normalize();
            var u = (Mathf.Abs(d.y) < 0.9f ? Vector3.Cross(Vector3.up, d) : Vector3.Cross(Vector3.right, d)).normalized;
            var w = Vector3.Cross(d, u);
            var col = Lin(color, tex);
            var ring = Circle(sides);
            Room(sides * 2 + 2, sides * 6);
            int at = m_Vn;
            for (int i = 0; i <= sides; i++)
            {
                var n = u * ring[i].x + w * ring[i].z;
                Vert(a + n * r, n, col); Vert(b + n * r, n, col);
            }
            for (int i = 0; i < sides; i++) { int p = at + i * 2; Face(p, p + 2, p + 1); Face(p + 1, p + 2, p + 3); }
        }

        /// <summary>납작한 띠 (앞뒤로 보인다): 철망의 철사, 끈. n 은 앞쪽.</summary>
        public void Band(Vector3 a, Vector3 b, float wide, Vector3 n, Color color, float tex)
        {
            var s = Vector3.Cross(b - a, n).normalized * (wide * 0.5f);
            var col = Lin(color, tex);
            Bent(a - s, a + s, b + s, b - s, n, n, col, col);
            Bent(a - s, a + s, b + s, b - s, -n, -n, col, col);
        }

        /// <summary>볼록한 판 (한쪽만 보인다): 표지판, 화살 모양 널, 딱지. 점은 둘레를 따라 차례로 준다.</summary>
        public void Plate(Vector3[] p, Vector3 n, Color color, float tex)
        {
            var col = Lin(color, tex);
            Room(p.Length, (p.Length - 2) * 3);
            int b = m_Vn;
            bool back = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0f;
            foreach (var q in p) Vert(q, n, col);
            for (int i = 2; i < p.Length; i++) { if (back) Face(b, b + i, b + i - 1); else Face(b, b + i - 1, b + i); }
        }
    }

    public sealed partial class PropKit
    {
        /// <summary>지금 칸에서 그 겉면을 모으는 그물. extent 가 작으면 그림자 없는 그물이다. 질감 셰이더가 없으면 null.</summary>
        internal SurfMesh Into(Surf s, float extent) => m_Fallback != null ? null : Part(s, extent);
    }

    /// <summary>물건 기준 좌표로 <see cref="SurfMesh"/> 의 도형을 그리는 붓. 소품 그물에 바로 합치거나, 물건마다의 그물에 모은다.</summary>
    public sealed class StreetPen
    {
        readonly PropKit m_Kit;
        readonly Dictionary<Surf, SurfMesh> m_Parts;
        readonly Vector3 m_P;
        readonly Quaternion m_R;
        readonly int m_Seed;
        readonly Surf? m_Only;
        int m_Roll;

        /// <summary>소품 그물에 합친다. 다른 난수를 건드리지 않도록 모양은 놓인 자리로 정한다.</summary>
        public StreetPen(PropKit kit, Vector3 p, Quaternion r)
        {
            m_Kit = kit; m_P = p; m_R = r;
            m_Seed = Mathf.RoundToInt(p.x * 20f) * 7919 + Mathf.RoundToInt(p.z * 20f) * 104729 + Mathf.RoundToInt(p.y * 20f) * 31;
        }

        /// <summary>물건마다의 그물에 모은다. only 를 주면 모든 조각을 그 겉면 하나로 모은다 (수백 개를 따로 그리는 상자의 그리기 횟수를 줄인다).</summary>
        public StreetPen(Dictionary<Surf, SurfMesh> parts, int seed, Surf? only = null) { m_Parts = parts; m_R = Quaternion.identity; m_Seed = seed * 7919 + 17; m_Only = only; }

        /// <summary>차례로 뽑는 값 (0~1). 같은 자리의 물건은 늘 같은 값이 나온다.</summary>
        public float Next()
        {
            unchecked
            {
                uint h = (uint)(m_Seed + ++m_Roll * 374761393);
                h = (h ^ (h >> 15)) * 2246822519u; h = (h ^ (h >> 13)) * 3266489917u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
            }
        }
        public float Next(float a, float b) => a + Next() * (b - a);
        public bool Roll(float p) => Next() < p;
        public Color Pick(Color[] c) => c[Mathf.Min(c.Length - 1, (int)(Next() * c.Length))];

        SurfMesh Of(Surf s, float extent)
        {
            if (m_Kit != null) return m_Kit.Into(s, extent);
            if (m_Only.HasValue) s = m_Only.Value;
            if (!m_Parts.TryGetValue(s, out var m)) m_Parts[s] = m = new SurfMesh();
            return m;
        }

        Vector3 W(float x, float y, float z) => m_P + m_R * new Vector3(x, y, z);
        Vector3 W(Vector3 v) => m_P + m_R * v;

        /// <summary>닳아 밝아진 모서리 색.</summary>
        public static Color Worn(Color c, float k = 0.22f) => Color.Lerp(c, new Color(0.78f, 0.74f, 0.67f), k);

        void Hull(Vector3 c, Vector3 size, float kx, float kz, Quaternion r, Color col, Color edge, Surf s, float tex, float bevel)
        {
            var m = Of(s, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            if (m != null) m.Hull(W(c), size, kx, kz, m_R * r, col, edge, tex, bevel);
            else m_Kit.Box(W(c), size, m_R * r, col, s, tex);
        }

        /// <summary>곧은 상자 (밑면 없음).</summary>
        public void Box(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.5f)
            => Hull(new Vector3(x, y, z), new Vector3(w, h, d), 1f, 1f, Quaternion.Euler(rx, ry, rz), c, c, s, tex, 0f);

        /// <summary>윗모서리를 눕힌 상자. 모서리는 닳은 색이다.</summary>
        public void Ease(float x, float y, float z, float w, float h, float d, float bevel, Color c, Surf s = Surf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.5f, float worn = 0.22f)
            => Hull(new Vector3(x, y, z), new Vector3(w, h, d), 1f, 1f, Quaternion.Euler(rx, ry, rz), c, Worn(c, worn), s, tex, bevel);

        /// <summary>위가 좁거나 넓은 상자 (kx·kz 는 밑면에 견준 윗면).</summary>
        public void Taper(float x, float y, float z, float w, float h, float d, float kx, float kz, Color c, Surf s = Surf.Metal, float bevel = 0f, float tex = 0.5f)
            => Hull(new Vector3(x, y, z), new Vector3(w, h, d), kx, kz, Quaternion.identity, c, Worn(c), s, tex, bevel);

        /// <summary>깎아 돌린 통. (x, y, z) 는 밑바닥 가운데.</summary>
        public void Turned(float x, float y, float z, Vector2[] profile, int sides, Color c, Surf s = Surf.Metal, Color? cap = null, Quaternion? turn = null, float tex = 0.5f)
        {
            float top = 0f, wide = 0f;
            foreach (var p in profile) { top = Mathf.Max(top, p.y); wide = Mathf.Max(wide, p.x); }
            var r = m_R * (turn ?? Quaternion.identity);
            var m = Of(s, Mathf.Max(top, wide * 2f));
            if (m != null) m.Turned(W(x, y, z), r, profile, sides, c, tex, cap);
            else m_Kit.Cyl(W(x, y, z) + r * Vector3.up * (top * 0.5f), r, top, wide, wide, sides, c, s, tex);
        }

        /// <summary>막대 (양 끝은 뚫렸다).</summary>
        public void Rod(Vector3 a, Vector3 b, float r, Color c, Surf s = Surf.Metal, int sides = 5, float tex = 0.4f)
        {
            float l = (b - a).magnitude;
            var m = Of(s, l);
            if (m != null) m.Rod(W(a), W(b), r, sides, c, tex);
            else if (l > 0.01f) m_Kit.Box(W((a + b) * 0.5f), new Vector3(r * 1.7f, r * 1.7f, l), Quaternion.LookRotation(W(b) - W(a)), c, s, tex);
        }

        /// <summary>둥근 기둥 (윗면이 있다).</summary>
        public void Post(float x, float y, float z, float h, float r0, float r1, Color c, Surf s = Surf.Metal, int sides = 7, float tex = 0.4f)
            => Turned(x, y, z, new[] { new Vector2(r0, 0f), new Vector2(r1, h) }, sides, c, s, c, null, tex);

        public void Sack(Vector3 p, Vector3 size, Quaternion r, Color c, Surf s = Surf.Plaster, float tex = 0.7f)
        {
            var m = Of(s, Mathf.Max(size.x, size.z));
            if (m != null) m.Sack(W(p), size, m_R * r, c, c * 0.62f, tex, m_Seed + ++m_Roll);
            else m_Kit.Blob(W(p), size, m_R * r, c, s, tex, 1, 0f, false);
        }

        /// <summary>앞뒤로 보이는 띠. n 은 앞쪽.</summary>
        public void Band(Vector3 a, Vector3 b, float wide, Vector3 n, Color c, Surf s = Surf.Metal, float tex = 0f)
            => Of(s, 0f)?.Band(W(a), W(b), wide, m_R * n, c, tex);

        /// <summary>면에 붙은 네모 딱지 (한쪽만): n 을 바라보고, turn 도만큼 기울었다.</summary>
        public void Mark(float x, float y, float z, float w, float h, Vector3 n, Color c, Surf s = Surf.Plaster, float turn = 0f, float tex = 0.3f)
        {
            var (u, v) = Axes(n, turn);
            var p = new Vector3(x, y, z);
            u *= w * 0.5f; v *= h * 0.5f;
            Of(s, 0f)?.Plate(new[] { W(p - u - v), W(p - u + v), W(p + u + v), W(p + u - v) }, m_R * n, c, tex);
        }

        /// <summary>면에 붙은 고른 여러모꼴 (한쪽만). sides 가 크면 동그라미.</summary>
        public void Disc(float x, float y, float z, float r, int sides, Vector3 n, Color c, Surf s = Surf.Plaster, float turn = 0f, float tex = 0.2f)
        {
            var m = Of(s, 0f);
            if (m == null) return;
            var (u, v) = Axes(n, turn);
            var l = new Vector3[sides];
            for (int i = 0; i < sides; i++) { float a = (i + 0.5f) * Mathf.PI * 2f / sides; l[i] = W(new Vector3(x, y, z) + u * (Mathf.Sin(a) * r) + v * (Mathf.Cos(a) * r)); }
            m.Plate(l, m_R * n, c, tex);
        }

        /// <summary>제멋대로 생긴 얼룩 (녹, 벗겨진 칠, 구멍).</summary>
        public void Blot(float x, float y, float z, float w, float h, Vector3 n, Color c, Surf s = Surf.Metal, float tex = 0.6f)
        {
            var m = Of(s, 0f);
            if (m == null) return;
            var (u, v) = Axes(n, 0f);
            var l = new Vector3[7];
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2f / 7f, k = 0.5f * Next(0.62f, 1f); l[i] = W(new Vector3(x, y, z) + u * (Mathf.Sin(a) * w * k) + v * (Mathf.Cos(a) * h * k)); }
            m.Plate(l, m_R * n, c, tex);
        }

        /// <summary>앞뒤로 보이는 천이나 판. 점은 둘레를 따라 차례로 준다.</summary>
        public void Sheet(Vector3[] l, Vector3 n, Color c, Surf s = Surf.Plaster, float tex = 0.4f)
        {
            var m = Of(s, 1f);
            if (m == null) return;
            var w = System.Array.ConvertAll(l, W);
            m.Plate(w, m_R * n, c, tex); m.Plate(w, m_R * -n, c * 0.9f, tex);
        }

        static (Vector3 u, Vector3 v) Axes(Vector3 n, float turn)
        {
            var u = Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
            var v = Vector3.Cross(n, u);
            if (turn == 0f) return (u, v);
            float c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad);
            return (u * c + v * s, v * c - u * s);
        }

        /// <summary>끝이 뾰족하거나 평평한 울짱 널 하나 (앞뒤와 윗면만, 8~10면). (x, y, z) 는 밑동.</summary>
        public void Picket(float x, float y, float z, float w, float h, float thick, float point, float lean, Color c, Surf s = Surf.Wood, float tex = 0.4f)
        {
            var m = Of(s, h);
            if (m == null) { m_Kit.Box(W(x, y + h * 0.5f, z), new Vector3(w, h, thick), m_R, c, s, tex); return; }
            var r = Quaternion.Euler(0, 0, lean);
            Vector3 P(float a, float b, float d) => W(new Vector3(x, y, z) + r * new Vector3(a, b, d));
            float q = w * 0.5f, t = thick * 0.5f;
            foreach (float e in new[] { -t, t })
            {
                var n = m_R * new Vector3(0, 0, e < 0f ? -1f : 1f);
                if (point > 0f) m.Plate(new[] { P(-q, 0, e), P(-q, h - point, e), P(0, h, e), P(q, h - point, e), P(q, 0, e) }, n, c, tex);
                else m.Plate(new[] { P(-q, 0, e), P(-q, h, e), P(q, h, e), P(q, 0, e) }, n, c, tex);
            }
            var top = Worn(c, 0.15f);
            if (point > 0f)
                foreach (float e in new[] { -1f, 1f })
                    m.Plate(new[] { P(e * q, h - point, -t), P(e * q, h - point, t), P(0, h, t), P(0, h, -t) }, m_R * (r * new Vector3(e * point, q, 0).normalized), top, tex);
            else m.Plate(new[] { P(-q, h, -t), P(-q, h, t), P(q, h, t), P(q, h, -t) }, m_R * (r * Vector3.up), top, tex);
        }
    }
}
