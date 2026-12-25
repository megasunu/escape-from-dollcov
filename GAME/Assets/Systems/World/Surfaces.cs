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

        /// <summary>바닥에 깔린 울퉁불퉁한 얼룩 (윗면만). 흙·풀 가장자리, 웅덩이, 기름 자국.</summary>
        public void Patch(Vector3 center, float rx, float rz, float yaw, int sides, float jitter, Color color, float tex, int seed)
        {
            var col = Lin(color, tex);
            var rot = Quaternion.Euler(0, yaw, 0);
            int b = m_V.Count;
            m_V.Add(center); m_N.Add(Vector3.up); m_C.Add(col);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, k = 1f + Jit(i, seed) * jitter * 2f;
                m_V.Add(center + rot * new Vector3(Mathf.Cos(a) * rx * k, 0, Mathf.Sin(a) * rz * k)); m_N.Add(Vector3.up); m_C.Add(col);
            }
            for (int i = 0; i < sides; i++) { m_T.Add(b); m_T.Add(b + 1 + (i + 1) % sides); m_T.Add(b + 1 + i); }
        }

        public int VertexCount => m_V.Count;

        static Color Lin(Color c, float tex)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;
            c.a = tex;
            return c;
        }

        /// <summary>돌린 상자 (세계 좌표).</summary>
        public void Box(Vector3 center, Vector3 size, Quaternion rot, Color color, float tex = 1f)
        {
            var col = Lin(color, tex);
            foreach (var d in s_Dirs)
            {
                var a = d.y != 0 ? Vector3.forward : Vector3.up;
                var b = Vector3.Cross(d, a);
                int i = m_V.Count;
                var n = rot * d;
                m_V.Add(center + rot * Vector3.Scale((d - a - b) * 0.5f, size));
                m_V.Add(center + rot * Vector3.Scale((d + a - b) * 0.5f, size));
                m_V.Add(center + rot * Vector3.Scale((d + a + b) * 0.5f, size));
                m_V.Add(center + rot * Vector3.Scale((d - a + b) * 0.5f, size));
                for (int k = 0; k < 4; k++) { m_N.Add(n); m_C.Add(col); }
                m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2); m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 3);
            }
        }

        /// <summary>
        /// 원뿔대 (r1 이 0 이면 원뿔). center 는 몸 가운데, rot 의 위쪽이 기둥 방향.
        /// top 을 주면 윗면(나이테 등) 색, bottom 이 참이면 아랫면도 만든다.
        /// </summary>
        public void Cyl(Vector3 center, Quaternion rot, float h, float r0, float r1, int sides, Color color, float tex = 1f, Color? top = null, bool bottom = false)
        {
            var col = Lin(color, tex);
            var up = rot * Vector3.up;
            Vector3 c0 = center - up * h * 0.5f, c1 = center + up * h * 0.5f;
            float slope = (r0 - r1) / Mathf.Max(0.001f, h);
            int b = m_V.Count;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                var d = rot * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var n = (d + up * slope).normalized;
                m_V.Add(c0 + d * r0); m_N.Add(n); m_C.Add(col);
                m_V.Add(c1 + d * r1); m_N.Add(n); m_C.Add(col);
            }
            for (int i = 0; i < sides; i++)
            {
                int a = b + i * 2;
                m_T.Add(a); m_T.Add(a + 1); m_T.Add(a + 2);
                m_T.Add(a + 1); m_T.Add(a + 3); m_T.Add(a + 2);
            }
            if (r1 > 0.01f) Disc(c1, up, rot, r1, sides, top ?? color, tex);
            if (bottom) Disc(c0, -up, rot, r0, sides, color, tex);
        }

        void Disc(Vector3 c, Vector3 n, Quaternion rot, float r, int sides, Color color, float tex)
        {
            var col = Lin(color, tex);
            int b = m_V.Count;
            m_V.Add(c); m_N.Add(n); m_C.Add(col);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                m_V.Add(c + rot * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r); m_N.Add(n); m_C.Add(col);
            }
            bool flip = Vector3.Dot(n, rot * Vector3.up) > 0f;
            for (int i = 0; i < sides; i++)
            {
                if (flip) { m_T.Add(b); m_T.Add(b + 2 + i); m_T.Add(b + 1 + i); }
                else { m_T.Add(b); m_T.Add(b + 1 + i); m_T.Add(b + 2 + i); }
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

        /// <summary>
        /// 울퉁불퉁한 공 (잎 덩어리·바위). jitter 만큼 반지름을 흔든다. flat 이면 면마다 꺾인 그늘 (바위),
        /// 아니면 부드러운 그늘 (잎). under 를 주면 아래쪽으로 갈수록 그 색에 가까워진다 (그늘진 밑면).
        /// </summary>
        public void Blob(Vector3 center, Vector3 size, Quaternion rot, Color color, float tex, int seed, float jitter, bool flat, Color? under = null, int lat = 4, int lon = 7)
        {
            var top = Lin(color, tex);
            var bot = Lin(under ?? color, tex);
            var pts = new Vector3[(lat + 1) * (lon + 1)];
            var nrm = new Vector3[pts.Length];
            var cols = new Color[pts.Length];
            for (int y = 0; y <= lat; y++)
            {
                float th = y * Mathf.PI / lat;
                for (int x = 0; x <= lon; x++)
                {
                    int xi = x % lon;
                    float ph = xi * Mathf.PI * 2f / lon + (y % 2) * 0.4f;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    int key = (y == 0 || y == lat) ? y * 1000 : y * 1000 + xi;
                    float k = 1f + Jit(key, seed) * jitter * 2f;
                    int i = y * (lon + 1) + x;
                    pts[i] = center + rot * Vector3.Scale(d * 0.5f * k, size);
                    nrm[i] = (rot * Vector3.Scale(d, new Vector3(1f / size.x, 1f / size.y, 1f / size.z))).normalized;
                    cols[i] = Color.Lerp(bot, top, Mathf.Clamp01(d.y * 0.6f + 0.6f));
                }
            }
            if (!flat)
            {
                // 부드러운 그늘: 정점을 나눠 쓴다 (정점 수를 줄인다)
                int b0 = m_V.Count;
                for (int i = 0; i < pts.Length; i++) { m_V.Add(pts[i]); m_N.Add(nrm[i]); m_C.Add(cols[i]); }
                for (int y = 0; y < lat; y++)
                    for (int x = 0; x < lon; x++)
                    {
                        int a = b0 + y * (lon + 1) + x, b = a + lon + 1;
                        if (y > 0) { m_T.Add(a); m_T.Add(a + 1); m_T.Add(b); }
                        if (y < lat - 1) { m_T.Add(a + 1); m_T.Add(b + 1); m_T.Add(b); }
                    }
                return;
            }
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int a = y * (lon + 1) + x, b = a + lon + 1;
                    if (y > 0) Tri(pts, nrm, cols, a, a + 1, b, true);
                    if (y < lat - 1) Tri(pts, nrm, cols, a + 1, b + 1, b, true);
                }
        }

        void Tri(Vector3[] p, Vector3[] n, Color[] c, int a, int b, int d, bool flat)
        {
            int i = m_V.Count;
            m_V.Add(p[a]); m_V.Add(p[b]); m_V.Add(p[d]);
            if (flat)
            {
                var fn = Vector3.Cross(p[b] - p[a], p[d] - p[a]).normalized;
                m_N.Add(fn); m_N.Add(fn); m_N.Add(fn);
            }
            else { m_N.Add(n[a]); m_N.Add(n[b]); m_N.Add(n[d]); }
            m_C.Add(c[a]); m_C.Add(c[b]); m_C.Add(c[d]);
            m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2);
        }

        /// <summary>풀잎 하나 (양면 세모). 뿌리 색에서 끝 색으로. 땅과 같은 빛을 받도록 법선은 위를 본다.</summary>
        public void Blade(Vector3 root, Vector3 tip, Vector3 side, Color rootCol, Color tipCol, float tex)
        {
            var c0 = Lin(rootCol, tex); var c1 = Lin(tipCol, tex);
            int i = m_V.Count;
            for (int k = 0; k < 2; k++)
            {
                m_V.Add(root - side); m_V.Add(root + side); m_V.Add(tip);
                m_N.Add(Vector3.up); m_N.Add(Vector3.up); m_N.Add(Vector3.up);
                m_C.Add(c0); m_C.Add(c0); m_C.Add(c1);
            }
            m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 1);
            m_T.Add(i + 3); m_T.Add(i + 4); m_T.Add(i + 5);
        }

        public Mesh Bake(string name)
        {
            var m = new Mesh { name = name };
            if (m_V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(m_V);
            m.SetNormals(m_N);
            m.SetColors(m_C);
            m.SetTriangles(m_T, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
