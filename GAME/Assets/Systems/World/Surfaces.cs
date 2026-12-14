using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>출격 지역 겉면 종류.</summary>
    public enum Surf { Grass, Asphalt, Dirt, Concrete, Plaster, Brick, Wood, Metal, RoofTile }

    /// <summary>
    /// 출격 지역 바닥·벽·지붕의 질감. 작은 무늬(256)를 코드로 한 번만 그려 재사용하고,
    /// Dollcov/Surface 셰이더가 세계 좌표로 입힌다 (상자 크기와 상관없이 무늬 크기가 같다).
    /// 무늬는 밝기 약 0.8 의 무채색에 가깝고, 색은 재질 색이나 정점 색으로 정한다.
    /// 셰이더가 빌드에 없으면 예전처럼 단색 재질을 쓴다.
    /// </summary>
    public static class Surfaces
    {
        const int N = 256;

        sealed class Spec
        {
            public float Scale, Macro, Grime;
            public Color A, B;
            public Spec(float scale, float macro, Color a, Color b, float grime = 0f) { Scale = scale; Macro = macro; A = a; B = b; Grime = grime; }
        }

        static readonly Dictionary<Surf, Spec> s_Spec = new Dictionary<Surf, Spec>
        {
            { Surf.Grass, new Spec(7f, 26f, new Color(0.86f, 0.94f, 0.88f), new Color(1.12f, 1.06f, 0.88f)) },
            { Surf.Asphalt, new Spec(6f, 20f, new Color(0.84f, 0.84f, 0.86f), new Color(1.1f, 1.08f, 1.05f)) },
            { Surf.Dirt, new Spec(5f, 18f, new Color(0.82f, 0.8f, 0.78f), new Color(1.14f, 1.08f, 0.98f)) },
            { Surf.Concrete, new Spec(6f, 22f, new Color(0.88f, 0.88f, 0.87f), new Color(1.08f, 1.07f, 1.03f), 0.22f) },
            { Surf.Plaster, new Spec(3f, 9f, new Color(0.92f, 0.91f, 0.89f), new Color(1.04f, 1.04f, 1.03f), 0.22f) },
            { Surf.Brick, new Spec(2.4f, 9f, new Color(0.9f, 0.9f, 0.9f), new Color(1.06f, 1.04f, 1.02f), 0.2f) },
            { Surf.Wood, new Spec(2.6f, 8f, new Color(0.88f, 0.88f, 0.88f), new Color(1.08f, 1.06f, 1.02f), 0.2f) },
            { Surf.Metal, new Spec(2.4f, 10f, new Color(0.88f, 0.86f, 0.85f), new Color(1.06f, 1.06f, 1.06f), 0.15f) },
            { Surf.RoofTile, new Spec(2.2f, 10f, new Color(0.86f, 0.88f, 0.84f), new Color(1.08f, 1.05f, 1.02f)) },
        };

        static Shader s_Shader;
        static bool s_Tried;
        static Texture2D s_Noise;
        static readonly Dictionary<Surf, Texture2D> s_Tex = new Dictionary<Surf, Texture2D>();
        static readonly Dictionary<string, Material> s_Mats = new Dictionary<string, Material>();

        public static bool Available
        {
            get
            {
                if (!s_Tried) { s_Tried = true; s_Shader = Shader.Find("Dollcov/Surface"); }
                return s_Shader != null;
            }
        }

        /// <summary>단색 면 재질 (바닥 상자 등). 셰이더가 없으면 단색 재질.</summary>
        public static Material Get(Surf s, Color color) => Make(s, color, false);

        /// <summary>정점 색으로 칠하는 재질 (벽·지붕 그물). 알파는 무늬 세기.</summary>
        public static Material Painted(Surf s) => Make(s, Color.white, true);

        /// <summary>기본 도형의 재질을 질감 재질로 바꾼다.</summary>
        public static void Paint(GameObject go, Surf s, Color color)
        {
            if (go != null && Available) go.GetComponent<Renderer>().sharedMaterial = Get(s, color);
        }

        static Material Make(Surf s, Color color, bool vcolor)
        {
            if (!Available) return Mats.Get(color);
            Color32 k = color;
            string key = (int)s + ":" + k.r + "," + k.g + "," + k.b + (vcolor ? "v" : "");
            if (s_Mats.TryGetValue(key, out var m) && m != null) return m;
            var sp = s_Spec[s];
            m = new Material(s_Shader) { name = "겉면 " + s };
            m.SetColor("_Color", color);
            m.SetTexture("_MainTex", Tex(s));
            m.SetTexture("_Noise", Noise);
            m.SetFloat("_Scale", sp.Scale);
            // 무늬 평균 밝기(약 0.8)를 1로 맞춘다 (선형 색 공간에서는 읽을 때 더 어두워진다)
            m.SetFloat("_Gain", QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f / Mathf.GammaToLinearSpace(0.8f) : 1.25f);
            m.SetFloat("_MacroScale", sp.Macro);
            m.SetFloat("_MacroAmt", 1f);
            m.SetColor("_MacroA", sp.A);
            m.SetColor("_MacroB", sp.B);
            m.SetFloat("_UseVColor", vcolor ? 1f : 0f);
            m.SetFloat("_Grime", sp.Grime);
            s_Mats[key] = m;
            return m;
        }

        // ── 잡음 ─────────────────────────────

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        /// <summary>주기 px×py 로 이어지는 값 잡음 (u, v 는 0~1).</summary>
        static float VNoise(float u, float v, int px, int py, int s)
        {
            float x = u * px, y = v * py;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = ((ix % px) + px) % px, x1 = (x0 + 1) % px;
            int y0 = ((iy % py) + py) % py, y1 = (y0 + 1) % py;
            float a = Hash(x0, y0, s), b = Hash(x1, y0, s), c = Hash(x0, y1, s), d = Hash(x1, y1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int px, int py, int oct, int s)
        {
            float sum = 0, amp = 0.5f, tot = 0;
            for (int o = 0; o < oct; o++)
            {
                sum += VNoise(u, v, px, py, s + o * 31) * amp;
                tot += amp; amp *= 0.5f; px *= 2; py *= 2;
            }
            return sum / tot;
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        static Texture2D NewTex(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4,
            };
        }

        static Texture2D Noise
        {
            get
            {
                if (s_Noise != null) return s_Noise;
                const int S = 128;
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float f = Fbm(x / (float)S, y / (float)S, 4, 4, 4, 77);
                        byte b = (byte)(Mathf.Clamp01((f - 0.5f) * 1.8f + 0.5f) * 255f);
                        px[y * S + x] = new Color32(b, b, b, 255);
                    }
                s_Noise = NewTex("큰 얼룩", S);
                s_Noise.filterMode = FilterMode.Bilinear;
                s_Noise.SetPixels32(px);
                s_Noise.Apply(true, true);
                return s_Noise;
            }
        }

        // ── 무늬 ─────────────────────────────

        static Texture2D Tex(Surf s)
        {
            if (s_Tex.TryGetValue(s, out var t) && t != null) return t;
            var c = new Color[N * N];
            switch (s)
            {
                case Surf.Grass: Grass(c); break;
                case Surf.Asphalt: Asphalt(c); break;
                case Surf.Dirt: Dirt(c); break;
                case Surf.Concrete: Concrete(c); break;
                case Surf.Plaster: Plaster(c); break;
                case Surf.Brick: Brick(c); break;
                case Surf.Wood: Wood(c); break;
                case Surf.Metal: Metal(c); break;
                default: RoofTile(c); break;
            }
            t = NewTex("무늬 " + s, N);
            t.SetPixels(c);
            t.Apply(true, true);
            s_Tex[s] = t;
            return t;
        }

        static void Fill(Color[] c, System.Func<int, int, float, float, Color> f)
        {
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    c[y * N + x] = f(x, y, x / (float)N, y / (float)N);
        }

        static Color Gray(float l) => new Color(l, l, l, 1f);

        static void Mul(Color[] c, int x, int y, float k)
        {
            x = ((x % N) + N) % N; y = ((y % N) + N) % N;
            var p = c[y * N + x];
            c[y * N + x] = new Color(p.r * k, p.g * k, p.b * k, 1f);
        }

        /// <summary>둥근 점 (이어지는 무늬이므로 가장자리를 넘으면 반대편에 그린다).</summary>
        static void Dot(Color[] c, float cx, float cy, float r, float k)
        {
            int r0 = Mathf.CeilToInt(r);
            for (int dy = -r0; dy <= r0; dy++)
                for (int dx = -r0; dx <= r0; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    Mul(c, Mathf.RoundToInt(cx) + dx, Mathf.RoundToInt(cy) + dy, Mathf.Lerp(k, 1f, Smooth(r * 0.5f, r, d)));
                }
        }

        /// <summary>구불구불한 균열 (곁가지 포함).</summary>
        static void Crack(Color[] c, System.Random rng, float x, float y, int steps, float k, int depth = 0)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            for (int i = 0; i < steps; i++)
            {
                a += ((float)rng.NextDouble() - 0.5f) * 0.9f;
                x += Mathf.Cos(a); y += Mathf.Sin(a);
                Mul(c, Mathf.RoundToInt(x), Mathf.RoundToInt(y), k);
                if (depth == 0 && i > 0 && i % 5 == 0) Mul(c, Mathf.RoundToInt(x) + 1, Mathf.RoundToInt(y), Mathf.Lerp(k, 1f, 0.5f));
                if (depth < 1 && rng.NextDouble() < 0.03) Crack(c, rng, x, y, steps / 3, Mathf.Lerp(k, 1f, 0.3f), depth + 1);
            }
        }

        static void Grass(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 4, 4, 4, 1), g = Fbm(u, v, 16, 16, 3, 2);
                float blade = Hash(x, y, 3);
                float l = 0.66f + (f - 0.5f) * 0.32f + (g - 0.5f) * 0.22f + (blade - 0.5f) * 0.2f;
                float dry = Smooth(0.52f, 0.72f, Fbm(u, v, 6, 6, 3, 4));
                var tint = Color.Lerp(new Color(0.96f, 1.02f, 0.96f), new Color(1.08f, 1.03f, 0.86f), dry);
                if (blade > 0.985f) tint = new Color(1.15f, 1.12f, 0.9f);
                return new Color(l * tint.r, l * tint.g, l * tint.b, 1f);
            });
            var rng = new System.Random(5);
            for (int i = 0; i < 160; i++) Dot(c, rng.Next(N), rng.Next(N), 1.5f + (float)rng.NextDouble() * 2f, 0.78f);
            for (int i = 0; i < 40; i++) Dot(c, rng.Next(N), rng.Next(N), 1f, 1.25f);
        }

        static void Asphalt(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 8, 8, 4, 11);
                float grain = Hash(x, y, 12);
                float l = 0.8f + (f - 0.5f) * 0.22f + (grain - 0.5f) * 0.22f;
                if (grain > 0.975f) l += 0.2f;
                float oil = Smooth(0.68f, 0.8f, Fbm(u, v, 5, 5, 3, 13));
                l *= 1f - oil * 0.18f;
                return Gray(l);
            });
            var rng = new System.Random(14);
            for (int i = 0; i < 2; i++) Crack(c, rng, rng.Next(N), rng.Next(N), 90, 0.72f);
            // 땜질한 자리
            for (int i = 0; i < 2; i++)
            {
                int x0 = rng.Next(N), y0 = rng.Next(N), w = rng.Next(24, 56), h = rng.Next(18, 40);
                for (int yy = 0; yy < h; yy++)
                    for (int xx = 0; xx < w; xx++)
                        Mul(c, x0 + xx, y0 + yy, (xx == 0 || yy == 0 || xx == w - 1 || yy == h - 1) ? 0.75f : 0.9f);
            }
        }

        static void Dirt(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 4, 4, 4, 21), g = Fbm(u, v, 16, 16, 3, 22);
                float l = 0.78f + (f - 0.5f) * 0.36f + (g - 0.5f) * 0.18f + (Hash(x, y, 23) - 0.5f) * 0.12f;
                float wet = Smooth(0.6f, 0.75f, Fbm(u, v, 3, 3, 3, 24));
                return new Color(l * (1f - wet * 0.14f), l * (1f - wet * 0.16f), l * (1f - wet * 0.12f), 1f);
            });
            var rng = new System.Random(25);
            for (int i = 0; i < 260; i++) Dot(c, rng.Next(N), rng.Next(N), 0.8f + (float)rng.NextDouble() * 1.6f, rng.NextDouble() < 0.5 ? 1.25f : 0.72f);
            // 바퀴 자국 두 줄
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Min(Mathf.Abs(x - 70), Mathf.Abs(x - 186));
                    if (d < 10) Mul(c, x, y, 0.9f + d * 0.01f);
                }
        }

        static void Concrete(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 6, 6, 4, 31);
                float slab = Hash(x / 128, y / 128, 32);
                float l = 0.8f + (f - 0.5f) * 0.16f + (Hash(x, y, 33) - 0.5f) * 0.09f + (slab - 0.5f) * 0.08f;
                int jx = x % 128, jy = y % 128;
                if (jx < 2 || jy < 2) l *= 0.68f;
                else if (jx < 3 || jy < 3) l *= 0.88f;
                float stain = Smooth(0.66f, 0.8f, Fbm(u, v, 4, 4, 3, 34));
                l *= 1f - stain * 0.12f;
                return Gray(l);
            });
            var rng = new System.Random(35);
            for (int i = 0; i < 3; i++) Crack(c, rng, rng.Next(N), rng.Next(N), 60, 0.7f);
        }

        static void Plaster(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 8, 8, 4, 41);
                float streak = Fbm(u, v, 32, 2, 3, 42);
                float l = 0.81f + (f - 0.5f) * 0.1f + (Hash(x, y, 43) - 0.5f) * 0.07f - Smooth(0.55f, 0.8f, streak) * 0.07f;
                return Gray(l);
            });
        }

        static void Brick(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                int row = y / 16;
                int bx = (x + (row % 2) * 32) % 256;
                int col = bx / 64;
                int lx = bx % 64, ly = y % 16;
                if (lx < 2 || ly < 2) return Gray(0.95f + (Hash(x, y, 51) - 0.5f) * 0.06f);
                float h = Hash(col + row * 7, row, 52);
                float l = 0.66f + h * 0.18f + (Fbm(u, v, 32, 32, 2, 53) - 0.5f) * 0.12f + (Hash(x, y, 54) - 0.5f) * 0.08f;
                if (lx < 4 || ly < 4) l *= 0.9f;
                float hue = (Hash(col, row, 55) - 0.5f) * 0.12f;
                return new Color(l * (1f + hue), l, l * (1f - hue), 1f);
            });
        }

        static void Wood(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                int board = y / 32;
                int ly = y % 32;
                int joint = (int)(Hash(board, 0, 61) * 256);
                float l = 0.7f + Hash(board, 1, 62) * 0.16f;
                l += (Fbm(u, v, 2, 64, 3, 63) - 0.5f) * 0.22f;
                l += (Hash(x, y, 64) - 0.5f) * 0.05f;
                if (ly < 2) l *= 0.5f;
                else if (ly < 4 || ly > 29) l *= 0.85f;
                int dx = Mathf.Abs(x - joint);
                if (dx < 2 || dx > 254) l *= 0.6f;
                return new Color(l * 1.04f, l, l * 0.94f, 1f);
            });
            var rng = new System.Random(65);
            for (int i = 0; i < 10; i++) Dot(c, rng.Next(N), rng.Next(N), 2f, 0.7f); // 옹이
        }

        static void Metal(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float rib = Mathf.Cos(x / 16f * Mathf.PI * 2f);
                float l = 0.78f + rib * 0.1f + (Hash(x, y, 71) - 0.5f) * 0.04f;
                if (y % 128 < 2) l *= 0.7f;
                float rust = Smooth(0.58f, 0.78f, Fbm(u, v, 16, 2, 3, 72));
                float dirt = Smooth(0.5f, 0.8f, Fbm(u, v, 4, 4, 3, 73));
                l *= 1f - dirt * 0.1f;
                return new Color(l * (1f + rust * 0.12f), l * (1f - rust * 0.05f), l * (1f - rust * 0.18f), 1f);
            });
        }

        static void RoofTile(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                int row = y / 16;
                int ly = y % 16;
                int bx = (x + (row % 2) * 16) % 256;
                int col = bx / 32;
                float l = 0.62f + (ly / 15f) * 0.26f + (Hash(col, row, 81) - 0.5f) * 0.14f + (Hash(x, y, 82) - 0.5f) * 0.05f;
                if (bx % 32 < 1) l *= 0.75f;
                if (ly < 1) l *= 0.6f;
                float moss = Smooth(0.62f, 0.8f, Fbm(u, v, 4, 4, 3, 83));
                return new Color(l * (1f - moss * 0.12f), l * (1f + moss * 0.02f), l * (1f - moss * 0.15f), 1f);
            });
        }
    }

    /// <summary>
    /// 정점 색으로 칠한 상자들을 그물 하나로 모은다 (벽·창문·지붕 테두리를 한 번에 그리기 위해).
    /// 정점 색 알파는 무늬 세기 (유리·창틀은 낮게).
    /// </summary>
    public sealed class SurfMesh
    {
        readonly List<Vector3> m_V = new List<Vector3>();
        readonly List<Vector3> m_N = new List<Vector3>();
        readonly List<Color> m_C = new List<Color>();
        readonly List<int> m_T = new List<int>();

        static readonly Vector3[] s_Dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>상자 하나. top 을 주면 위쪽 정점은 그 색 (유리의 하늘빛 등).</summary>
        public void Box(Vector3 center, Vector3 size, Color color, float tex = 1f, Color? top = null)
        {
            var tc = top ?? color;
            // 정점 색은 재질 색과 달리 자동으로 바뀌지 않으므로 선형 색 공간이면 직접 바꾼다
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) { color = color.linear; tc = tc.linear; }
            color.a = tex;
            tc.a = tex;
            foreach (var d in s_Dirs)
            {
                var a = d.y != 0 ? Vector3.forward : Vector3.up;
                var b = Vector3.Cross(d, a);
                int i = m_V.Count;
                var q = new[] { (d - a - b) * 0.5f, (d + a - b) * 0.5f, (d + a + b) * 0.5f, (d - a + b) * 0.5f };
                foreach (var p in q)
                {
                    m_V.Add(center + Vector3.Scale(p, size));
                    m_N.Add(d);
                    m_C.Add(p.y > 0 ? tc : color);
                }
                m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2); m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 3);
            }
        }

        /// <summary>평평한 사각형 하나 (d 를 c 와 같게 주면 삼각형). out 쪽을 바라보도록 감는 방향을 맞춘다.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color, float tex = 1f)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            color.a = tex;
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, outward) < 0f) { var t = b; b = d; d = t; n = -n; }
            int i = m_V.Count;
            m_V.Add(a); m_V.Add(b); m_V.Add(c); m_V.Add(d);
            for (int k = 0; k < 4; k++) { m_N.Add(n); m_C.Add(color); }
            m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2); m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 3);
        }

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(m_V);
            m.SetNormals(m_N);
            m.SetColors(m_C);
            m.SetTriangles(m_T, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
