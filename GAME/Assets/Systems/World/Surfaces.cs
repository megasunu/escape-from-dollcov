using System.Collections.Generic;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>출격 지역 겉면 종류.</summary>
    public enum Surf { Grass, Asphalt, Dirt, Concrete, Plaster, Brick, Wood, Metal, RoofTile, Bark, Leaf, Rock }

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
            { Surf.Bark, new Spec(1.3f, 6f, new Color(0.9f, 0.9f, 0.9f), new Color(1.06f, 1.04f, 1f)) },
            { Surf.Leaf, new Spec(1.7f, 9f, new Color(0.9f, 0.96f, 0.9f), new Color(1.1f, 1.05f, 0.86f)) },
            { Surf.Rock, new Spec(2.6f, 7f, new Color(0.9f, 0.92f, 0.88f), new Color(1.07f, 1.05f, 1.02f), 0.12f) },
        };

        static Shader s_Shader;
        static bool s_Tried;
        static Texture2D s_Noise;
        static readonly Dictionary<Surf, Texture2D> s_Tex = new Dictionary<Surf, Texture2D>();
        static readonly Dictionary<int, Dictionary<int, Material>> s_Mats = new Dictionary<int, Dictionary<int, Material>>();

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
        public static GameObject Paint(GameObject go, Surf s, Color color)
        {
            Sfx.RegisterGround(go, s);
            if (go != null && Available) go.GetComponent<Renderer>().sharedMaterial = Get(s, color);
            return go;
        }

        static readonly Dictionary<Material, Surf> s_MatSurf = new Dictionary<Material, Surf>();

        static readonly Dictionary<(Material, int), Material> s_Later = new Dictionary<(Material, int), Material>();

        /// <summary>
        /// 생김새는 m 과 같고 차례만 step 만큼 뒤인 재질. 바닥은 겹겹이 깔려(맨땅, 길, 블록, 살림) 밑의 것부터 그리면 화면을 몇 번씩 칠한다.
        /// 위에 놓인 것부터 그리면 가려진 자리는 깊이에서 걸러져 칠하지 않는다. 풀밭(Dollcov/Meadow)은 1 이라 바닥보다 먼저다.
        /// </summary>
        public static Material Later(Material m, int step)
        {
            if (m == null || !Available || step <= 0) return m;
            if (s_Later.TryGetValue((m, step), out var late) && late != null) return late;
            late = new Material(m) { name = m.name + " 뒤" + step, renderQueue = (int)UnityEngine.Rendering.RenderQueue.Geometry + step };
            // 먼 데서는 얇게 얹힌 층들의 깊이가 같아진다. 나중에 그리는 아래층이 위층을 덮지 않게 더 가까울 때만 칠한다
            late.SetFloat("_DepthTest", (float)UnityEngine.Rendering.CompareFunction.Less);
            if (s_MatSurf.TryGetValue(m, out var s)) s_MatSurf[late] = s;
            return s_Later[(m, step)] = late;
        }

        /// <summary>바닥에 깔린 판의 그리는 차례 (<see cref="Later"/>): 윗면이 낮을수록 뒤. 길과 바닥 꾸밈이 2, 땅 빛깔이 3, 건물 바닥이 4 이다.</summary>
        public static int LaterStep(float top) => top <= 0.001f ? 8 : top < 0.015f ? 7 : top < 0.03f ? 6 : 5;

        /// <summary>twin 을 m 과 같은 겉면으로 적는다 (맞은 자리와 발소리가 달라지지 않게).</summary>
        internal static void SameSurf(Material m, Material twin) { if (s_MatSurf.TryGetValue(m, out var s)) s_MatSurf[twin] = s; }

        /// <summary>질감 재질이면 그 겉면 종류 (맞은 자리 소리용).</summary>
        public static bool SurfOf(Material m, out Surf s)
        {
            s = Surf.Concrete;
            return m != null && s_MatSurf.TryGetValue(m, out s);
        }

        static Material Make(Surf s, Color color, bool vcolor)
        {
            if (!Available) return Mats.Get(color);
            Color32 k = color;
            // 벽·상자마다 부르므로 글자 열쇠를 만들지 않는다
            int kind = (int)s * 2 + (vcolor ? 1 : 0), key = k.r << 16 | k.g << 8 | k.b;
            if (!s_Mats.TryGetValue(kind, out var mats)) s_Mats[kind] = mats = new Dictionary<int, Material>();
            if (mats.TryGetValue(key, out var m) && m != null) return m;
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
            mats[key] = m;
            s_MatSurf[m] = s;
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

        /// <summary>되풀이되는 큰 얼룩 잡음 (구름 그림자와 안개의 흐름에도 쓴다).</summary>
        internal static Texture2D Noise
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
                // 겉면의 화소마다 세 번 읽는 무늬라 읽기 싸게 만든다: 쓰는 빛깔은 r 하나뿐이고, 늘 크게 늘여 쓰므로
                // 작은 단계 그림이나 비스듬한 면을 여러 번 읽는 것은 그림을 바꾸지 않는다
                s_Noise = new Texture2D(S, S, TextureFormat.R8, false) { name = "큰 얼룩", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
                s_Noise.SetPixels32(px);
                s_Noise.Apply(false, true);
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
                case Surf.Bark: Bark(c); break;
                case Surf.Leaf: Leaf(c); break;
                case Surf.Rock: Rock(c); break;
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

        /// <summary>나무껍질: 세로로 갈라진 골.</summary>
        static void Bark(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 24, 3, 3, 91);
                float g = Fbm(u, v, 8, 8, 3, 92);
                float ridge = 1f - Mathf.Abs(f - 0.5f) * 2f;
                float l = 0.62f + ridge * 0.3f + (g - 0.5f) * 0.14f + (Hash(x, y, 93) - 0.5f) * 0.06f;
                if (ridge < 0.25f) l *= 0.75f;
                float moss = Smooth(0.6f, 0.78f, Fbm(u, v, 4, 4, 3, 94));
                return new Color(l * (1f - moss * 0.12f), l * (1f + moss * 0.03f), l * (1f - moss * 0.18f), 1f);
            });
        }

        /// <summary>잎 덩어리: 작은 잎 점들과 어두운 틈.</summary>
        static void Leaf(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 8, 8, 3, 101), g = Fbm(u, v, 32, 32, 2, 102);
                float l = 0.74f + (f - 0.5f) * 0.3f + (g - 0.5f) * 0.3f + (Hash(x, y, 103) - 0.5f) * 0.08f;
                float sun = Smooth(0.55f, 0.75f, Fbm(u, v, 5, 5, 3, 104));
                return new Color(l * (1f + sun * 0.06f), l * (1f + sun * 0.03f), l * (1f - sun * 0.1f), 1f);
            });
            var rng = new System.Random(105);
            for (int i = 0; i < 420; i++) Dot(c, rng.Next(N), rng.Next(N), 1.6f + (float)rng.NextDouble() * 2.2f, 0.62f);
            for (int i = 0; i < 360; i++) Dot(c, rng.Next(N), rng.Next(N), 1.2f + (float)rng.NextDouble() * 1.6f, 1.28f);
        }

        /// <summary>바위: 거친 얼룩, 금, 이끼 점.</summary>
        static void Rock(Color[] c)
        {
            Fill(c, (x, y, u, v) =>
            {
                float f = Fbm(u, v, 6, 6, 4, 111), g = Fbm(u, v, 24, 24, 2, 112);
                float l = 0.78f + (f - 0.5f) * 0.3f + (g - 0.5f) * 0.16f + (Hash(x, y, 113) - 0.5f) * 0.1f;
                float lichen = Smooth(0.62f, 0.74f, Fbm(u, v, 10, 10, 3, 114));
                return new Color(l * (1f + lichen * 0.05f), l * (1f + lichen * 0.08f), l * (1f - lichen * 0.12f), 1f);
            });
            var rng = new System.Random(115);
            for (int i = 0; i < 4; i++) Crack(c, rng, rng.Next(N), rng.Next(N), 50, 0.68f);
            for (int i = 0; i < 120; i++) Dot(c, rng.Next(N), rng.Next(N), 1f + (float)rng.NextDouble() * 1.4f, rng.NextDouble() < 0.5 ? 1.2f : 0.8f);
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
    public sealed partial class SurfMesh
    {
        // 지도 하나에 수백만 정점을 담으므로 목록 대신 배열에 바로 적는다
        Vector3[] m_V = new Vector3[96], m_N = new Vector3[96];
        Color[] m_C = new Color[96];
        int[] m_T = new int[144];
        int m_Vn, m_Tn;

        public int VertexCount => m_Vn;

        /// <summary>정점 v 개와 세모 꼭짓점 t 개가 들어갈 자리를 늘린다.</summary>
        void Room(int v, int t)
        {
            if (m_Vn + v > m_V.Length)
            {
                int n = Mathf.Max(m_V.Length * 2, m_Vn + v);
                System.Array.Resize(ref m_V, n); System.Array.Resize(ref m_N, n); System.Array.Resize(ref m_C, n);
            }
            if (m_Tn + t > m_T.Length) System.Array.Resize(ref m_T, Mathf.Max(m_T.Length * 2, m_Tn + t));
        }

        void Vert(Vector3 v, Vector3 n, Color c) { m_V[m_Vn] = v; m_N[m_Vn] = n; m_C[m_Vn++] = c; }
        void Face(int a, int b, int c) { m_T[m_Tn] = a; m_T[m_Tn + 1] = b; m_T[m_Tn + 2] = c; m_Tn += 3; }

        // ── 미리 구해 두는 값: 도형마다 같은 계산을 되풀이하지 않게 한다 ──

        /// <summary>돌림을 풀어 둔 것. 사원수에 벡터를 곱하는 것과 같은 식이라 결과가 끝자리까지 같다.</summary>
        readonly struct Turn
        {
            readonly float m_00, m_01, m_02, m_10, m_11, m_12, m_20, m_21, m_22;

            public Turn(Quaternion q)
            {
                float x = q.x * 2f, y = q.y * 2f, z = q.z * 2f;
                float xx = q.x * x, yy = q.y * y, zz = q.z * z, xy = q.x * y, xz = q.x * z, yz = q.y * z, wx = q.w * x, wy = q.w * y, wz = q.w * z;
                m_00 = 1f - (yy + zz); m_01 = xy - wz; m_02 = xz + wy;
                m_10 = xy + wz; m_11 = 1f - (xx + zz); m_12 = yz - wx;
                m_20 = xz - wy; m_21 = yz + wx; m_22 = 1f - (xx + yy);
            }

            public Vector3 Of(Vector3 p) => new Vector3(m_00 * p.x + m_01 * p.y + m_02 * p.z, m_10 * p.x + m_11 * p.y + m_12 * p.z, m_20 * p.x + m_21 * p.y + m_22 * p.z);
        }

        /// <summary>상자 여섯 면의 방향과 꼭짓점 스물넷 (한 변 1).</summary>
        static readonly Vector3[] s_Dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back }, s_Corners = Corners();

        static Vector3[] Corners()
        {
            var l = new Vector3[24];
            for (int k = 0; k < 6; k++)
            {
                var d = s_Dirs[k];
                var a = d.y != 0 ? Vector3.forward : Vector3.up;
                var b = Vector3.Cross(d, a);
                l[k * 4] = (d - a - b) * 0.5f; l[k * 4 + 1] = (d + a - b) * 0.5f; l[k * 4 + 2] = (d + a + b) * 0.5f; l[k * 4 + 3] = (d - a + b) * 0.5f;
            }
            return l;
        }

        /// <summary>둘레를 sides 로 나눈 방향들 (cos, 0, sin). 처음과 끝을 모두 담는다.</summary>
        static Vector3[] Circle(int sides)
        {
            if (s_Circles.TryGetValue(sides, out var l)) return l;
            s_Circles[sides] = l = new Vector3[sides + 1];
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                l[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            }
            return l;
        }
        static readonly Dictionary<int, Vector3[]> s_Circles = new Dictionary<int, Vector3[]>();

        /// <summary>울퉁불퉁한 공의 방향들 (위도 lat + 1 줄, 경도 lon + 1 칸).</summary>
        static Vector3[] Globe(int lat, int lon)
        {
            int key = lat * 1000 + lon;
            if (s_Globes.TryGetValue(key, out var l)) return l;
            s_Globes[key] = l = new Vector3[(lat + 1) * (lon + 1)];
            for (int y = 0; y <= lat; y++)
            {
                float th = y * Mathf.PI / lat;
                for (int x = 0; x <= lon; x++)
                {
                    float ph = x % lon * Mathf.PI * 2f / lon + (y % 2) * 0.4f;
                    l[y * (lon + 1) + x] = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                }
            }
            return l;
        }
        static readonly Dictionary<int, Vector3[]> s_Globes = new Dictionary<int, Vector3[]>();

        // 색을 선형으로 바꾸는 거듭제곱이 비싼데 같은 색이 잇달아 쓰이므로, 최근에 바꾼 색을 기억해 둔다
        const int Tints = 256;
        static readonly Color[] s_From = new Color[Tints], s_To = new Color[Tints];
        static int s_Linear = -1;

        static Color Lin(Color c, float tex)
        {
            if (s_Linear < 0) s_Linear = QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0;
            if (s_Linear == 1)
            {
                int at = (int)(c.r * 7919f + c.g * 104729f + c.b * 1299709f) & (Tints - 1);
                var from = s_From[at];
                if (from.r == c.r && from.g == c.g && from.b == c.b) c = s_To[at];
                else { s_From[at] = c; c = c.linear; s_To[at] = c; }
            }
            c.a = tex;
            return c;
        }

        // ── 도형 ──

        /// <summary>상자 하나. top 을 주면 위쪽 정점은 그 색 (유리의 하늘빛 등).</summary>
        public void Box(Vector3 center, Vector3 size, Color color, float tex = 1f, Color? top = null)
        {
            // 정점 색은 재질 색과 달리 자동으로 바뀌지 않으므로 선형 색 공간이면 직접 바꾼다
            var col = Lin(color, tex);
            var tc = top.HasValue ? Lin(top.Value, tex) : col;
            Room(24, 36);
            for (int k = 0; k < 6; k++)
            {
                int i = m_Vn;
                var d = s_Dirs[k];
                for (int c = k * 4; c < k * 4 + 4; c++)
                {
                    var p = s_Corners[c];
                    Vert(new Vector3(center.x + p.x * size.x, center.y + p.y * size.y, center.z + p.z * size.z), d, p.y > 0 ? tc : col);
                }
                Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
            }
        }

        /// <summary>평평한 사각형 하나 (d 를 c 와 같게 주면 삼각형). out 쪽을 바라보도록 감는 방향을 맞춘다.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color color, float tex = 1f)
        {
            var col = Lin(color, tex);
            var n = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(n, outward) < 0f) { var t = b; b = d; d = t; n = -n; }
            Room(4, 6);
            int i = m_Vn;
            Vert(a, n, col); Vert(b, n, col); Vert(c, n, col); Vert(d, n, col);
            Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
        }

        /// <summary>법선과 꼭짓점 색을 따로 주는 세모 (색의 알파가 무늬 세기). 스며드는 물빛이나, 법선을 눕혀 눈이 덮지 않게 한 자리에 쓴다.</summary>
        public void Shade(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color ca, Color cb, Color cc)
        {
            Room(3, 3);
            int i = m_Vn;
            Vert(a, n, Lin(ca, ca.a)); Vert(b, n, Lin(cb, cb.a)); Vert(c, n, Lin(cc, cc.a));
            Face(i, i + 1, i + 2);
        }

        /// <summary>바닥에 깔린 울퉁불퉁한 얼룩 (윗면만). 흙·풀 가장자리, 웅덩이, 기름 자국.</summary>
        public void Patch(Vector3 center, float rx, float rz, float yaw, int sides, float jitter, Color color, float tex, int seed)
        {
            var col = Lin(color, tex);
            var turn = new Turn(Quaternion.Euler(0, yaw, 0));
            var ring = Circle(sides);
            var up = Vector3.up;
            Room(sides + 1, sides * 3);
            int b = m_Vn;
            Vert(center, up, col);
            for (int i = 0; i < sides; i++)
            {
                float k = 1f + Jit(i, seed) * jitter * 2f;
                Vert(center + turn.Of(new Vector3(ring[i].x * rx * k, 0, ring[i].z * rz * k)), up, col);
            }
            for (int i = 0; i < sides; i++) Face(b, b + 1 + (i + 1) % sides, b + 1 + i);
        }

        /// <summary>돌린 상자 (세계 좌표).</summary>
        public void Box(Vector3 center, Vector3 size, Quaternion rot, Color color, float tex = 1f)
        {
            var col = Lin(color, tex);
            var turn = new Turn(rot);
            Room(24, 36);
            for (int k = 0; k < 6; k++)
            {
                int i = m_Vn;
                var n = turn.Of(s_Dirs[k]);
                for (int c = k * 4; c < k * 4 + 4; c++)
                {
                    var p = s_Corners[c];
                    Vert(center + turn.Of(new Vector3(p.x * size.x, p.y * size.y, p.z * size.z)), n, col);
                }
                Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
            }
        }

        /// <summary>
        /// 원뿔대 (r1 이 0 이면 원뿔). center 는 몸 가운데, rot 의 위쪽이 기둥 방향.
        /// top 을 주면 윗면(나이테 등) 색, bottom 이 참이면 아랫면도 만든다.
        /// </summary>
        public void Cyl(Vector3 center, Quaternion rot, float h, float r0, float r1, int sides, Color color, float tex = 1f, Color? top = null, bool bottom = false)
        {
            var col = Lin(color, tex);
            var turn = new Turn(rot);
            var ring = Circle(sides);
            var up = turn.Of(Vector3.up);
            Vector3 c0 = center - up * h * 0.5f, c1 = center + up * h * 0.5f;
            float slope = (r0 - r1) / Mathf.Max(0.001f, h);
            Room(sides * 2 + 2, sides * 6);
            int b = m_Vn;
            for (int i = 0; i <= sides; i++)
            {
                var d = turn.Of(ring[i]);
                var n = (d + up * slope).normalized;
                Vert(c0 + d * r0, n, col);
                Vert(c1 + d * r1, n, col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = b + i * 2;
                Face(a, a + 1, a + 2); Face(a + 1, a + 3, a + 2);
            }
            if (r1 > 0.01f) Disc(c1, up, turn, r1, sides, top.HasValue ? Lin(top.Value, tex) : col, true);
            if (bottom) Disc(c0, -up, turn, r0, sides, col, false);
        }

        void Disc(Vector3 c, Vector3 n, Turn turn, float r, int sides, Color col, bool flip)
        {
            var ring = Circle(sides);
            Room(sides + 2, sides * 3);
            int b = m_Vn;
            Vert(c, n, col);
            for (int i = 0; i <= sides; i++) Vert(c + turn.Of(ring[i]) * r, n, col);
            for (int i = 0; i < sides; i++)
            {
                if (flip) Face(b, b + 2 + i, b + 1 + i);
                else Face(b, b + 1 + i, b + 2 + i);
            }
        }

        static float Jit(int i, int seed)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffff) / 65535f - 0.5f;
            }
        }

        // 공 하나를 만드는 동안만 쓰는 자리 (공마다 새로 만들지 않는다)
        static Vector3[] s_Pts = new Vector3[0], s_Nrm = new Vector3[0];
        static Color[] s_Cols = new Color[0];

        /// <summary>
        /// 울퉁불퉁한 공 (잎 덩어리·바위). jitter 만큼 반지름을 흔든다. flat 이면 면마다 꺾인 그늘 (바위),
        /// 아니면 부드러운 그늘 (잎). under 를 주면 아래쪽으로 갈수록 그 색에 가까워진다 (그늘진 밑면).
        /// </summary>
        public void Blob(Vector3 center, Vector3 size, Quaternion rot, Color color, float tex, int seed, float jitter, bool flat, Color? under = null, int lat = 4, int lon = 7)
        {
            var top = Lin(color, tex);
            var bot = under.HasValue ? Lin(under.Value, tex) : top;
            var turn = new Turn(rot);
            var dirs = Globe(lat, lon);
            if (s_Pts.Length < dirs.Length) { s_Pts = new Vector3[dirs.Length]; s_Nrm = new Vector3[dirs.Length]; s_Cols = new Color[dirs.Length]; }
            Vector3[] pts = s_Pts, nrm = s_Nrm;
            var cols = s_Cols;
            var inv = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            for (int y = 0; y <= lat; y++)
                for (int x = 0; x <= lon; x++)
                {
                    int i = y * (lon + 1) + x;
                    var d = dirs[i];
                    int key = (y == 0 || y == lat) ? y * 1000 : y * 1000 + x % lon;
                    float k = 1f + Jit(key, seed) * jitter * 2f;
                    pts[i] = center + turn.Of(Vector3.Scale(d * 0.5f * k, size));
                    if (!flat) nrm[i] = turn.Of(Vector3.Scale(d, inv)).normalized;
                    cols[i] = Color.Lerp(bot, top, Mathf.Clamp01(d.y * 0.6f + 0.6f));
                }
            if (!flat)
            {
                // 부드러운 그늘: 정점을 나눠 쓴다 (정점 수를 줄인다)
                Room(dirs.Length, lat * lon * 6);
                int b0 = m_Vn;
                for (int i = 0; i < dirs.Length; i++) Vert(pts[i], nrm[i], cols[i]);
                for (int y = 0; y < lat; y++)
                    for (int x = 0; x < lon; x++)
                    {
                        int a = b0 + y * (lon + 1) + x, b = a + lon + 1;
                        if (y > 0) Face(a, a + 1, b);
                        if (y < lat - 1) Face(a + 1, b + 1, b);
                    }
                return;
            }
            Room(lat * lon * 6, lat * lon * 6);
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    if (y > 0) Tri(pts, cols, a, a + 1, b);
                    if (y < lat - 1) Tri(pts, cols, a + 1, b + 1, b);
                }
        }

        void Tri(Vector3[] p, Color[] c, int a, int b, int d)
        {
            int i = m_Vn;
            var fn = Vector3.Cross(p[b] - p[a], p[d] - p[a]).normalized;
            Vert(p[a], fn, c[a]); Vert(p[b], fn, c[b]); Vert(p[d], fn, c[d]);
            Face(i, i + 1, i + 2);
        }

        /// <summary>풀잎 하나 (양면 세모). 뿌리 색에서 끝 색으로. 땅과 같은 빛을 받도록 법선은 위를 본다.</summary>
        public void Blade(Vector3 root, Vector3 tip, Vector3 side, Color rootCol, Color tipCol, float tex)
        {
            var c0 = Lin(rootCol, tex); var c1 = Lin(tipCol, tex);
            var up = Vector3.up;
            Room(6, 6);
            int i = m_Vn;
            for (int k = 0; k < 2; k++) { Vert(root - side, up, c0); Vert(root + side, up, c0); Vert(tip, up, c1); }
            Face(i, i + 2, i + 1); Face(i + 3, i + 4, i + 5);
        }

        /// <summary>구운 뒤 더 쓰지 않을 때 모아 둔 정점을 바로 놓아준다 (큰 지도는 이것만 수백 MB 다).</summary>
        public void Drop()
        {
            m_V = m_N = new Vector3[0]; m_C = new Color[0]; m_T = new int[0];
            m_Vn = m_Tn = 0;
        }

        /// <summary>모은 정점만 비우고 자리는 남긴다 (곧 다시 채울 때).</summary>
        public void Empty() => m_Vn = m_Tn = 0;

        public Mesh Bake(string name)
        {
            var m = new Mesh();
            foreach (float _ in BakeInto(m, name)) { }
            return m;
        }

        /// <summary><see cref="Bake"/> 를 몇 번에 나눠 한다 (진행 정도 0~1).</summary>
        public IEnumerable<float> BakeInto(Mesh m, string name)
        {
            m.name = name;
            if (m_Vn > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(m_V, 0, m_Vn);
            m.SetNormals(m_N, 0, m_Vn);
            yield return 0.4f;
            m.SetColors(m_C, 0, m_Vn);
            yield return 0.7f;
            // 둘레 크기는 아래에서 한 번만 잰다
            m.SetTriangles(m_T, 0, m_Tn, 0, false);
            m.RecalculateBounds();
        }
    }
}
