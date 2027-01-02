using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Progress
{
    /// <summary>큰 건축물의 겉면 종류 (게임의 Surf 와 짝을 이룬다).</summary>
    public enum LandSurf { Metal, Wood, Concrete, Plaster, Brick, Rock, RoofTile }

    /// <summary>겉면 종류마다 모은 점과 면. 게임은 그대로 그물로 굽고, 검사는 면 수와 차지한 자리를 잰다.</summary>
    public sealed class LandMesh
    {
        public const int Surfs = 7;
        public sealed class Part
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Tint> C = new List<Tint>();
            /// <summary>무늬 세기.</summary>
            public readonly List<float> Tex = new List<float>();
            public readonly List<int> T = new List<int>();
        }

        readonly Part[] m_Parts = new Part[Surfs];
        public Part this[LandSurf s] => m_Parts[(int)s];
        internal Part Of(LandSurf s)
        {
            if (m_Parts[(int)s] != null) return m_Parts[(int)s];
            var p = m_Spare[(int)s] ?? new Part();
            m_Spare[(int)s] = null;
            return m_Parts[(int)s] = p;
        }

        readonly Part[] m_Spare = new Part[Surfs];
        /// <summary>비우고 다시 쓴다. 담던 목록은 그대로 두어 새로 만들지 않는다. 넘겨준 겉면을 아직 들고 있는 곳이 없을 때만 부른다.</summary>
        public LandMesh Clear()
        {
            for (int s = 0; s < Surfs; s++)
            {
                var p = m_Parts[s];
                if (p == null) continue;
                p.V.Clear(); p.N.Clear(); p.C.Clear(); p.Tex.Clear(); p.T.Clear();
                m_Spare[s] = p; m_Parts[s] = null;
            }
            return this;
        }
        /// <summary>세모의 수.</summary>
        public int Faces { get { int n = 0; foreach (var p in m_Parts) if (p != null) n += p.T.Count / 3; return n; } }
        /// <summary>겉면의 수: 이만큼 따로 그린다.</summary>
        public int Draws { get { int n = 0; foreach (var p in m_Parts) if (p != null && p.T.Count > 0) n++; return n; } }
    }

    /// <summary>낡은 정도와 빛깔: 겉면마다 얼룩의 색과 번진 정도 (0~1).</summary>
    public sealed class LandWear
    {
        public readonly Tint[] Stain = new Tint[LandMesh.Surfs];
        public readonly float[] Age = new float[LandMesh.Surfs];
        /// <summary>발치에 튄 흙의 빛깔.</summary>
        public Tint Soil = new Tint(0.3f, 0.26f, 0.2f);
    }

    /// <summary>
    /// 큰 건축물을 그리는 붓. 기준은 유니티와 같다: y 가 위, 돌림은 z·x·y 차례의 도, 세모는 바깥에서 볼 때 시계 방향.
    /// 점마다 낡은 얼룩을 섞으므로 잘게 나눈 판에는 녹과 벗겨진 칠이 번진다. Far 면 멀리서 보이지 않는 조각을 빼고, 겉면을 하나로 모은다.
    /// </summary>
    public sealed partial class LandBrush
    {
        const float Rad = (float)Math.PI / 180f;
        readonly LandMesh m_Mesh;
        readonly LandWear m_Wear;
        readonly int m_Seed;
        int m_Roll;
        /// <summary>멀리서 볼 간단한 모습인지.</summary>
        public readonly bool Far;
        /// <summary>멀리서 모든 조각을 모을 겉면.</summary>
        public LandSurf Whole;
        /// <summary>움직이는 부분: 질감이 세계 좌표라 무늬를 넣으면 미끄러져 보인다.</summary>
        public bool Moving;
        Vector3 m_At;
        Quaternion m_Turn = Quaternion.Identity;

        public LandBrush(LandMesh mesh, LandWear wear, int seed, bool far) { m_Mesh = mesh; m_Wear = wear; m_Seed = seed; Far = far; }

        /// <summary>뒤따르는 조각의 기준 자리와 방향을 바꾼다.</summary>
        public void Place(float x = 0f, float y = 0f, float z = 0f, float rx = 0f, float ry = 0f, float rz = 0f) { m_At = new Vector3(x, y, z); m_Turn = Euler(rx, ry, rz); }

        public static Quaternion Euler(float x, float y, float z)
            => Quaternion.CreateFromAxisAngle(Vector3.UnitY, y * Rad) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, x * Rad) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, z * Rad);

        /// <summary>차례로 뽑는 값. 가까운 모습과 먼 모습이 같은 값을 쓰도록, 먼 모습에서 빼는 조각 안에서는 부르지 않는다.</summary>
        public float Next(float a, float b) => a + Hash(++m_Roll, 7, 3) * (b - a);

        float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177 + m_Seed * 982451653);
                h = (h ^ (h >> 15)) * 2246822519u; h = (h ^ (h >> 13)) * 3266489917u;
                return ((h ^ (h >> 16)) & 0xffffff) / 16777216f;
            }
        }

        float Noise(Vector3 p)
        {
            int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y), z = (int)Math.Floor(p.Z);
            float fx = p.X - x, fy = p.Y - y, fz = p.Z - z;
            fx *= fx * (3f - 2f * fx); fy *= fy * (3f - 2f * fy); fz *= fz * (3f - 2f * fz);
            float L(float a, float b, float t) => a + (b - a) * t;
            return L(L(L(Hash(x, y, z), Hash(x + 1, y, z), fx), L(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy),
                     L(L(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), L(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy), fz);
        }

        /// <summary>그 자리의 낡은 빛깔.</summary>
        Tint Old(Tint c, LandSurf s, Vector3 p)
        {
            float age = m_Wear.Age[(int)s];
            float a = Noise(p * 0.8f), b = Noise(p * 2.7f + new Vector3(9f, 5f, 2f));
            float k = Math.Max(0f, Math.Min(0.85f, (a * 0.65f + b * 0.35f - (0.86f - age * 0.55f)) * 3.4f));
            c = Tint.Mix(c * (0.93f + b * 0.14f), m_Wear.Stain[(int)s], k);
            return !Moving && p.Y < 0.7f ? Tint.Mix(c, m_Wear.Soil, (0.7f - Math.Max(0f, p.Y)) * 0.5f * (0.4f + a)) : c;
        }

        /// <summary>가까이에서도 이 겉면의 조각을 다른 겉면의 그물에 담는다 (그리는 횟수를 줄인다). 낡은 빛깔은 제 겉면의 것을 쓴다.</summary>
        public Func<LandSurf, LandSurf> Merge;

        LandMesh.Part Of(LandSurf s) => m_Mesh.Of(Far ? Whole : Merge != null ? Merge(s) : s);

        int Vert(LandMesh.Part m, LandSurf s, Vector3 p, Vector3 n, Tint c, float tex, bool worn = true)
        {
            p = m_At + Vector3.Transform(p, m_Turn);
            m.V.Add(p); m.N.Add(Vector3.Transform(n, m_Turn)); m.C.Add(worn ? Old(c, s, p) : c); m.Tex.Add(Moving ? 0f : tex);
            return m.V.Count - 1;
        }

        // ── 판 ─────────────────────────────

        /// <summary>네모 판 (out 쪽만 보인다). cut 이 0 보다 크면 그보다 작은 칸으로 나눠 얼룩이 번지게 한다.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 face, Tint col, LandSurf s, float cut = 0f, float tex = 0.5f, bool worn = true)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-10f) n = Vector3.Cross(c - a, d - a);
            if (n.LengthSquared() < 1e-12f) return;
            n = Vector3.Normalize(n);
            if (Vector3.Dot(n, face) < 0f) { var t = b; b = d; d = t; n = -n; }
            int nu = 1, nv = 1;
            if (cut > 0f && !Far)
            {
                nu = Math.Max(1, (int)Math.Round(Math.Max((d - a).Length(), (c - b).Length()) / cut));
                nv = Math.Max(1, (int)Math.Round(Math.Max((b - a).Length(), (c - d).Length()) / cut));
            }
            var m = Of(s);
            int i0 = m.V.Count;
            for (int v = 0; v <= nv; v++)
                for (int u = 0; u <= nu; u++)
                    Vert(m, s, Vector3.Lerp(Vector3.Lerp(a, d, u / (float)nu), Vector3.Lerp(b, c, u / (float)nu), v / (float)nv), n, col, tex, worn);
            for (int v = 0; v < nv; v++)
                for (int u = 0; u < nu; u++)
                {
                    int p = i0 + v * (nu + 1) + u, q = p + nu + 1;
                    m.T.Add(p); m.T.Add(q); m.T.Add(q + 1); m.T.Add(p); m.T.Add(q + 1); m.T.Add(p + 1);
                }
        }

        /// <summary>양쪽에서 보이는 판 (천, 얇은 철판).</summary>
        public void Leaf(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 face, Tint col, LandSurf s, float cut = 0f, float tex = 0.4f)
        {
            Quad(a, b, c, d, face, col, s, cut, tex);
            Quad(a, b, c, d, -face, col * 0.86f, s, cut, tex);
        }

        /// <summary>볼록한 여러모꼴 판.</summary>
        public void Plate(Vector3[] l, Vector3 face, Tint col, LandSurf s, float tex = 0.4f, bool worn = true)
        {
            var m = Of(s);
            bool back = Vector3.Dot(Vector3.Cross(l[1] - l[0], l[2] - l[0]), face) < 0f;
            face = Vector3.Normalize(face);
            int i0 = m.V.Count;
            foreach (var p in l) Vert(m, s, p, face, col, tex, worn);
            for (int i = 2; i < l.Length; i++) { m.T.Add(i0); m.T.Add(i0 + (back ? i : i - 1)); m.T.Add(i0 + (back ? i - 1 : i)); }
        }

        static (Vector3 u, Vector3 v) Axes(Vector3 n)
        {
            var u = Math.Abs(n.Y) > 0.9f ? Vector3.UnitX : Vector3.Normalize(Vector3.Cross(Vector3.UnitY, n));
            return (u, Vector3.Cross(n, u));
        }

        /// <summary>벗겨진 칠과 구멍: 면에 붙은 제멋대로인 얼룩 (가까이에서만).</summary>
        public void Blot(float x, float y, float z, float w, float h, Vector3 n, Tint c, LandSurf s, int seed = 0)
        {
            if (Far) return;
            var (u, v) = Axes(Vector3.Normalize(n));
            var l = new Vector3[7];
            for (int i = 0; i < 7; i++) { float a = i * (float)Math.PI * 2f / 7f, k = 0.5f * (0.62f + 0.38f * Hash(i, seed, (int)(x * 31f + y * 17f + z * 7f))); l[i] = new Vector3(x, y, z) + u * ((float)Math.Sin(a) * w * k) + v * ((float)Math.Cos(a) * h * k); }
            Plate(l, n, c, s, 0.6f, false);
        }

        /// <summary>흘러내린 녹물: 위가 넓고 아래로 갈수록 가늘다 (가까이에서만).</summary>
        public void Streak(float x, float y, float z, float w, float len, Vector3 n, Tint c, LandSurf s)
        {
            if (Far) return;
            var (u, v) = Axes(Vector3.Normalize(n));
            var p = new Vector3(x, y, z);
            Plate(new[] { p - u * w * 0.5f, p + u * w * 0.5f, p + u * w * 0.3f - v * len * 0.6f, p - v * len, p - u * w * 0.34f - v * len * 0.5f }, n, c, s, 0.4f, false);
        }

        /// <summary>겉면에 그은 네모 (한쪽만).</summary>
        public void Mark(float x, float y, float z, float w, float h, Vector3 n, Tint c, LandSurf s = LandSurf.Plaster, float turn = 0f)
        {
            if (Far && FarDetail.Hairline(w, h)) return;
            n = Vector3.Normalize(n);
            var (u, v) = Axes(n);
            if (turn != 0f) { float k = (float)Math.Cos(turn * Rad), q = (float)Math.Sin(turn * Rad); var t = u * k + v * q; v = v * k - u * q; u = t; }
            u *= w * 0.5f; v *= h * 0.5f;
            var p = new Vector3(x, y, z);
            Quad(p - u - v, p - u + v, p + u + v, p + u - v, n, c, s, 0f, 0.25f);
        }

        /// <summary>판에 쓴 글자. (x, y, z) 는 글줄 한가운데, size 는 글자 높이. 멀리서는 글줄 하나의 띠로 줄인다.</summary>
        public void Text(string text, float x, float y, float z, float size, Vector3 n, Tint c, LandSurf s = LandSurf.Plaster)
        {
            // 글을 읽는 사람의 오른쪽은 바라보는 쪽에서 왼쪽이다
            var (u, v) = Axes(Vector3.Normalize(n));
            u = -u;
            var mid = new Vector3(x, y, z);
            float step = size * 1.12f, from = -step * (text.Length - 1) * 0.5f;
            if (Far) { if (size > 0.3f) Mark(x, y, z, step * text.Length * 0.9f, size * 0.34f, n, c, s); return; }
            for (int i = 0; i < text.Length; i++)
                foreach (var t in FacadeText.Of(text[i]))
                {
                    Vector3 a = mid + u * (from + i * step + (t.X0 - 0.5f) * size) + v * ((t.Y0 - 0.5f) * size), b = mid + u * (from + i * step + (t.X1 - 0.5f) * size) + v * ((t.Y1 - 0.5f) * size);
                    var d = b - a;
                    if (d.LengthSquared() < 1e-8f) continue;
                    d = Vector3.Normalize(d);
                    float half = size * 0.055f * t.Weight;
                    var side = Vector3.Cross(d, n) * half;
                    a -= d * half; b += d * half;
                    Quad(a - side, a + side, b + side, b - side, n, c, s, 0f, 0.1f, false);
                }
        }

        // ── 상자와 막대 ─────────────────────────────

        /// <summary>상자. 땅에 닿은 곧은 상자는 밑면을 만들지 않는다. cut 은 <see cref="Quad"/> 와 같다.</summary>
        public void Box(float x, float y, float z, float w, float h, float d, Tint c, LandSurf s = LandSurf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float cut = 0f, float tex = 0.5f, bool under = true, float top = 1f)
        {
            if (Far && FarDetail.Lost(w, h, d)) return;
            var at = new Vector3(x, y, z); var r = Euler(rx, ry, rz);
            float a = w * 0.5f, b = h * 0.5f, e = d * 0.5f;
            Vector3 P(float i, float j, float k) => at + Vector3.Transform(new Vector3(i * a * (j > 0f ? top : 1f), j * b, k * e * (j > 0f ? top : 1f)), r);
            Vector3 N(float i, float j, float k) => Vector3.Transform(new Vector3(i, j, k), r);
            for (int q = -1; q < 2; q += 2)
            {
                Quad(P(q, -1, -1), P(q, 1, -1), P(q, 1, 1), P(q, -1, 1), N(q, 0, 0), c, s, cut, tex);
                Quad(P(-1, -1, q), P(-1, 1, q), P(1, 1, q), P(1, -1, q), N(0, 0, q), c, s, cut, tex);
            }
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), N(0, 1, 0), c, s, cut, tex);
            bool ground = rx == 0f && rz == 0f && m_At.Y + y - b < 0.03f;
            if (under && !ground) Quad(P(-1, -1, -1), P(-1, -1, 1), P(1, -1, 1), P(1, -1, -1), N(0, -1, 0), c * 0.9f, s, 0f, tex);
        }

        /// <summary>두 점을 잇는 각재 (양 끝은 이음매 속이라 뚫려 있다. cap 이면 막는다). w 는 옆 너비, h 는 세운 높이.</summary>
        public void Beam(Vector3 a, Vector3 b, float w, float h, Tint c, LandSurf s = LandSurf.Metal, bool cap = false, float cut = 0f)
        {
            if (Far && Math.Max(w, h) < 0.06f) return;
            var d = b - a;
            if (d.LengthSquared() < 1e-8f) return;
            d = Vector3.Normalize(d);
            var u = Vector3.Normalize(Math.Abs(d.Y) > 0.98f ? Vector3.Cross(Vector3.UnitZ, d) : Vector3.Cross(Vector3.UnitY, d));
            var v = Vector3.Cross(d, u);
            if (Far && Math.Max(w, h) < 0.14f)
            {
                Prism(a, b, Math.Max(w, h) * 0.56f, 3, c, s);
                return;
            }
            Vector3 U = u * (w * 0.5f), V = v * (h * 0.5f);
            for (int q = -1; q < 2; q += 2)
            {
                Quad(a + U * q - V, a + U * q + V, b + U * q + V, b + U * q - V, u * q, c, s, cut, 0.4f);
                Quad(a + V * q - U, a + V * q + U, b + V * q + U, b + V * q - U, v * q, c, s, cut, 0.4f);
            }
            if (!cap) return;
            Quad(a - U - V, a - U + V, a + U + V, a + U - V, -d, c, s); Quad(b - U - V, b - U + V, b + U + V, b + U - V, d, c, s);
        }

        /// <summary>둥근 막대 (양 끝은 뚫렸다).</summary>
        public void Rod(Vector3 a, Vector3 b, float r, Tint c, LandSurf s = LandSurf.Metal, int sides = 5)
        {
            if (Far && r < 0.03f) return;
            Prism(a, b, r, Far ? Math.Min(sides, r < 0.08f ? 3 : 6) : sides, c, s);
        }

        void Prism(Vector3 a, Vector3 b, float r, int sides, Tint c, LandSurf s)
        {
            var d = b - a;
            if (d.LengthSquared() < 1e-8f) return;
            d = Vector3.Normalize(d);
            var u = Vector3.Normalize(Math.Abs(d.Y) < 0.9f ? Vector3.Cross(Vector3.UnitY, d) : Vector3.Cross(Vector3.UnitX, d));
            var w = Vector3.Cross(d, u);
            var m = Of(s);
            int i0 = m.V.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * (float)Math.PI * 2f / sides;
                var n = u * (float)Math.Cos(t) + w * (float)Math.Sin(t);
                Vert(m, s, a + n * r, n, c, 0.3f); Vert(m, s, b + n * r, n, c, 0.3f);
            }
            for (int i = 0; i < sides; i++) { int p = i0 + i * 2; m.T.Add(p); m.T.Add(p + 2); m.T.Add(p + 1); m.T.Add(p + 1); m.T.Add(p + 2); m.T.Add(p + 3); }
        }

        /// <summary>처진 줄. 가는 것은 멀리서 사라지므로 굵기를 지킬 것은 0.03 보다 굵게 준다.</summary>
        public void Cable(Vector3 a, Vector3 b, float sag, float r, Tint c, int parts = 5)
        {
            if (Far) parts = Math.Min(parts, 2);
            var prev = a;
            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts;
                var q = Vector3.Lerp(a, b, t) - Vector3.UnitY * (sag * 4f * t * (1f - t));
                Rod(prev, q, r, c, LandSurf.Metal, 3);
                prev = q;
            }
        }

        /// <summary>점들을 잇는 굵은 대롱 (미끄럼틀, 난간, 배관). 이음 없이 부드럽다.</summary>
        public void Pipe(Vector3[] l, float r, int sides, Tint c, LandSurf s = LandSurf.Metal, Func<int, Tint> band = null)
        {
            if (Far && r < 0.03f) return;
            if (Far) sides = Math.Min(sides, r < 0.08f ? 3 : r < 0.3f ? 5 : 8);
            var m = Of(s);
            int i0 = m.V.Count, row = sides + 1;
            var u = Vector3.Zero;
            for (int k = 0; k < l.Length; k++)
            {
                var d = Vector3.Normalize(l[Math.Min(k + 1, l.Length - 1)] - l[Math.Max(k - 1, 0)]);
                u = k == 0 ? (Math.Abs(d.Y) < 0.9f ? Vector3.Cross(Vector3.UnitY, d) : Vector3.Cross(Vector3.UnitX, d)) : u - d * Vector3.Dot(u, d);
                u = Vector3.Normalize(u);
                var w = Vector3.Cross(d, u);
                for (int i = 0; i <= sides; i++)
                {
                    float t = i * (float)Math.PI * 2f / sides;
                    var n = u * (float)Math.Cos(t) + w * (float)Math.Sin(t);
                    Vert(m, s, l[k] + n * r, n, band != null ? band(k) : c, 0.3f);
                }
            }
            for (int k = 0; k + 1 < l.Length; k++)
                for (int i = 0; i < sides; i++) { int p = i0 + k * row + i; m.T.Add(p); m.T.Add(p + 1); m.T.Add(p + row); m.T.Add(p + row); m.T.Add(p + 1); m.T.Add(p + row + 1); }
        }

        /// <summary>고리 (사다리의 등받이, 통의 테). 축은 axis, 호는 from~to 도.</summary>
        public void Hoop(Vector3 at, Vector3 axis, float radius, float r, int parts, Tint c, LandSurf s = LandSurf.Metal, float from = 0f, float to = 360f, int sides = 4)
        {
            if (Far) parts = Math.Max(3, parts * 2 / 3);
            var (u, v) = Axes(Vector3.Normalize(axis));
            var l = new Vector3[parts + 1];
            for (int i = 0; i <= parts; i++) { float a = (from + (to - from) * i / parts) * Rad; l[i] = at + (u * (float)Math.Cos(a) + v * (float)Math.Sin(a)) * radius; }
            Pipe(l, r, sides, c, s);
        }

        // ── 돌린 통과 공 ─────────────────────────────

        /// <summary>깎아 돌린 통. 윤곽은 밑에서 위로 (반지름, 높이)를 잇달아 적는다. cap 을 주면 맨 위를 덮는다. band 는 마디마다의 빛깔.</summary>
        public void Drum(float x, float y, float z, float[] line, int sides, Tint c, LandSurf s = LandSurf.Metal, Tint? cap = null, float rx = 0f, float ry = 0f, float rz = 0f, Func<int, Tint> band = null, bool flat = false, float tex = 0.5f, float turn = 0f)
        {
            float wide = 0f;
            for (int i = 0; i < line.Length; i += 2) wide = Math.Max(wide, line[i]);
            if (Far) { if (FarDetail.Lost(wide * 2f, line[line.Length - 1] - line[1], wide * 2f)) return; sides = FarDetail.Sides(sides, wide); }
            var at = new Vector3(x, y, z); var q = Euler(rx, ry, rz);
            Vector3 Dir(float i) { float a = i * (float)Math.PI * 2f / sides + turn * Rad; return new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)); }
            var m = Of(s);
            for (int k = 0; k + 3 < line.Length; k += 2)
            {
                float r0 = line[k], y0 = line[k + 1], r1 = line[k + 2], y1 = line[k + 3];
                var lean = Vector2.Normalize(new Vector2(y1 - y0, r0 - r1) + new Vector2(1e-6f, 0f));
                var col = band != null ? band(k / 2) : c;
                for (int i = 0; i < (flat ? sides : 1); i++)
                {
                    int i0 = m.V.Count, n = flat ? 1 : sides;
                    for (int j = 0; j <= n; j++)
                    {
                        var d = Dir(i + j); var nd = flat ? Dir(i + 0.5f) : d;
                        var nn = Vector3.Transform(nd * lean.X + Vector3.UnitY * lean.Y, q);
                        Vert(m, s, at + Vector3.Transform(d * r0 + Vector3.UnitY * y0, q), nn, col, tex);
                        Vert(m, s, at + Vector3.Transform(d * r1 + Vector3.UnitY * y1, q), nn, col, tex);
                    }
                    for (int j = 0; j < n; j++)
                    {
                        int a = i0 + j * 2;
                        if (r0 > 0.001f) { m.T.Add(a); m.T.Add(a + 1); m.T.Add(a + 2); }
                        if (r1 > 0.001f) { m.T.Add(a + 1); m.T.Add(a + 3); m.T.Add(a + 2); }
                    }
                }
            }
            if (!cap.HasValue) return;
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++) top[i] = at + Vector3.Transform(Dir(i) * line[line.Length - 2] + Vector3.UnitY * line[line.Length - 1], q);
            Plate(top, Vector3.Transform(Vector3.UnitY, q), cap.Value, s, tex);
        }

        /// <summary>찌그러진 공. 멀리서는 모가 준다.</summary>
        public void Ball(float x, float y, float z, float w, float h, float d, Tint c, LandSurf s = LandSurf.Plaster, int lat = 4, int lon = 7, float rx = 0f, float ry = 0f, float rz = 0f)
        {
            if (Far) { if (FarDetail.Lost(w, h, d) || Math.Max(w, Math.Max(h, d)) < 0.12f) return; lat = Math.Max(w, d) > 1.5f ? Math.Min(lat, 4) : 3; lon = Math.Min(lon, Math.Max(w, d) > 1.5f ? 7 : 5); }
            var at = new Vector3(x, y, z); var q = Euler(rx, ry, rz); var size = new Vector3(w, h, d) * 0.5f;
            var m = Of(s);
            int i0 = m.V.Count;
            for (int i = 0; i <= lat; i++)
                for (int k = 0; k <= lon; k++)
                {
                    float th = i * (float)Math.PI / lat, ph = k * (float)Math.PI * 2f / lon + i % 2 * 0.4f;
                    var p = new Vector3((float)(Math.Sin(th) * Math.Cos(ph)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Sin(ph)));
                    Vert(m, s, at + Vector3.Transform(p * size, q), Vector3.Transform(Vector3.Normalize(p / size), q), c * (0.84f + 0.16f * Math.Min(1f, p.Y + 1f)), 0.3f);
                }
            for (int i = 0; i < lat; i++)
                for (int k = 0; k < lon; k++)
                {
                    int a = i0 + i * (lon + 1) + k, b = a + lon + 1;
                    if (i > 0) { m.T.Add(a); m.T.Add(a + 1); m.T.Add(b); }
                    if (i < lat - 1) { m.T.Add(a + 1); m.T.Add(b + 1); m.T.Add(b); }
                }
        }

        // ── 여러 곳에 쓰는 조각 ─────────────────────────────

        /// <summary>사다리. foot 에서 top 까지, side 는 가로 방향(너비의 절반까지), 단 사이는 0.34m. cage 면 등받이 고리를 두르며 out 이 등 쪽이다.</summary>
        public void Ladder(Vector3 foot, Vector3 top, Vector3 side, Vector3 back, bool cage, Tint c, LandSurf s = LandSurf.Metal)
        {
            float r = s == LandSurf.Wood ? 0.035f : 0.024f;
            if (Far) { Quad(foot - side, top - side, top + side, foot + side, back, c * 0.8f, s, 0f, 0.3f); return; }
            Beam(foot - side, top - side, r * 2f, r * 2f, c, s); Beam(foot + side, top + side, r * 2f, r * 2f, c, s);
            int n = (int)((top - foot).Length() / 0.34f);
            for (int i = 1; i <= n; i++) { var p = Vector3.Lerp(foot, top, (i - 0.5f) / n); Rod(p - side, p + side, r * 0.7f, c, s, 3); }
            if (!cage) return;
            var bk = Vector3.Normalize(back); var sd = Vector3.Normalize(side); float half = side.Length() + 0.06f;
            int hoops = (int)((top - foot).Length() / 1.1f);
            for (int i = 2; i <= hoops; i++)
            {
                var p = Vector3.Lerp(foot, top, i / (float)hoops);
                Pipe(new[] { p - sd * half, p - sd * half + bk * 0.4f, p + bk * 0.66f, p + sd * half + bk * 0.4f, p + sd * half }, 0.016f, 3, c, s);
            }
            if (hoops >= 3) foreach (float k in new[] { -1f, 0f, 1f })
            {
                var o = k == 0f ? bk * 0.66f : sd * half * k + bk * 0.4f;
                Rod(Vector3.Lerp(foot, top, 2f / hoops) + o, top + o, 0.014f, c, s, 3);
            }
        }

        /// <summary>점들을 따라 세운 난간: 기둥과 가로대 둘. gap 번째 칸은 떨어져 나갔다.</summary>
        public void Rail(Vector3[] l, float h, Tint c, LandSurf s = LandSurf.Metal, int gap = -1, float thick = 0.045f)
        {
            var up = Vector3.UnitY * h;
            for (int i = 0; i + 1 < l.Length; i++)
            {
                float t = Far ? 0.07f : thick;
                Beam(l[i], l[i] + up, t, t, c, s);
                if (i == gap)
                {
                    // 떨어진 가로대 하나가 한쪽 끝만 걸려 있다
                    Beam(l[i] + up, Vector3.Lerp(l[i], l[i + 1], 0.55f) + up * 0.25f, t, t, c, s);
                    continue;
                }
                Beam(l[i] + up, l[i + 1] + up, t, t, c, s);
                if (!Far) Beam(l[i] + up * 0.5f, l[i + 1] + up * 0.5f, thick * 0.8f, thick * 0.8f, c, s);
            }
            if ((l[0] - l[l.Length - 1]).LengthSquared() > 0.01f) Beam(l[l.Length - 1], l[l.Length - 1] + up, thick, thick, c, s);
        }

        /// <summary>
        /// 네 다리로 선 격자 탑. 밑의 반 너비 (ax, az)에서 위의 (bx, bz)까지 좁아지며 levels 칸마다 가로대와 어긋난 가새를 건다.
        /// 사람이 부딪칠 높이에서도 네모 안에 머문다. lost 칸의 앞쪽 가새는 떨어져 나갔다.
        /// </summary>
        public void Lattice(float y0, float y1, float ax, float az, float bx, float bz, int levels, float leg, float brace, Func<int, Tint> col, LandSurf s = LandSurf.Metal, int lost = -1, bool crossed = true)
        {
            Vector3 P(int k, float lv)
            {
                float t = lv / levels, x = ax + (bx - ax) * t, z = az + (bz - az) * t;
                return new Vector3(k == 0 || k == 3 ? -x : x, y0 + (y1 - y0) * t, k < 2 ? -z : z);
            }
            bool plain = true;
            for (int i = 1; i < levels; i++) { var p = col(0); var q = col(i); plain &= p.R == q.R && p.G == q.G; }
            for (int k = 0; k < 4; k++)
            {
                if (plain) Beam(P(k, 0), P(k, levels), leg, leg, col(0), s, false, 2f);
                else for (int i = 0; i < levels; i++) Beam(P(k, i), P(k, i + 1), leg, leg, col(i), s);
                for (int i = 0; i < levels; i++)
                {
                    int j = (k + 1) % 4; var c = col(i) * 0.9f;
                    Beam(P(k, i + 1), P(j, i + 1), brace, brace, c, s);
                    if (i == lost && k == 0) { Beam(P(k, i), Vector3.Lerp(P(k, i), P(j, i + 1), 0.45f) - Vector3.UnitZ * 0.12f, brace * 0.8f, brace * 0.8f, c * 0.8f, s); continue; }
                    Beam((i + k) % 2 == 0 || crossed ? P(k, i) : P(j, i), (i + k) % 2 == 0 || crossed ? P(j, i + 1) : P(k, i + 1), brace * 0.8f, brace * 0.8f, c, s);
                    if (crossed && !Far) Beam(P(j, i), P(k, i + 1), brace * 0.8f, brace * 0.8f, c, s);
                }
            }
        }

        /// <summary>창: 어두운 유리와 창틀, 살. 깨진 창은 유리 조각만 남는다. 벽면에서 조금 튀어나온다.</summary>
        public void Window(float x, float y, float z, float w, float h, Vector3 n, Tint frame, LandSurf s, int panes, bool broken)
        {
            n = Vector3.Normalize(n);
            var (u, v) = Axes(n);
            var at = new Vector3(x, y, z);
            var glass = new Tint(0.13f, 0.18f, 0.21f);
            void Slab(Vector3 p, float a, float b, float o, Tint c, LandSurf t) => Quad(p - u * a - v * b + n * o, p - u * a + v * b + n * o, p + u * a + v * b + n * o, p + u * a - v * b + n * o, n, c, t, 0f, 0f, false);
            Slab(at, w * 0.5f, h * 0.5f, 0.01f, broken ? glass * 0.45f : glass, LandSurf.Metal);
            if (Far) return;
            if (!broken) Plate(new[] { at + n * 0.014f - u * w * 0.3f - v * h * 0.45f, at + n * 0.014f - u * w * 0.1f - v * h * 0.45f, at + n * 0.014f + u * w * 0.35f + v * h * 0.45f, at + n * 0.014f + u * w * 0.2f + v * h * 0.45f }, n, new Tint(0.3f, 0.4f, 0.44f), LandSurf.Metal, 0f, false);
            else
                for (int k = 0; k < 3; k++)
                {
                    float a = (k - 1) * w * 0.33f, b = k == 1 ? 1f : -1f;
                    Plate(new[] { at + n * 0.014f + u * (a - w * 0.15f) + v * (b * h * 0.5f), at + n * 0.014f + u * (a + w * 0.14f) + v * (b * h * 0.5f), at + n * 0.014f + u * (a + w * 0.04f) + v * (b * h * (0.1f + k * 0.08f)) }, n, new Tint(0.34f, 0.44f, 0.47f), LandSurf.Metal, 0f, false);
                }
            const float T = 0.05f;
            void Bar(Vector3 a, Vector3 b) => Beam(a + n * 0.02f, b + n * 0.02f, T, T, frame, s);
            Vector3 A = at - u * w * 0.5f - v * h * 0.5f, B = at - u * w * 0.5f + v * h * 0.5f, C = at + u * w * 0.5f + v * h * 0.5f, D = at + u * w * 0.5f - v * h * 0.5f;
            Bar(A, B); Bar(D, C); Bar(B, C);
            Beam(A + n * 0.04f - u * 0.05f, D + n * 0.04f + u * 0.05f, 0.1f, 0.06f, frame, s);
            for (int k = 1; k < panes; k++) { float t = k / (float)panes; Beam(Vector3.Lerp(A, D, t) + n * 0.02f, Vector3.Lerp(B, C, t) + n * 0.02f, 0.035f, 0.035f, frame, s); }
        }
    }
}
