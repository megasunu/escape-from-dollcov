using System.Collections.Generic;
using Dollcov.Core.Appearance;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 애니메이션풍 얼굴 그림을 코드로 그린다 (눈, 눈썹, 입, 홍조).
    /// 그림은 바깥쪽(눈꼬리)이 오른쪽(+u)인 방향으로 그리며, 반대쪽 눈은 붙일 때 좌우를 뒤집는다.
    /// 같은 그림은 한 번만 그려 재사용한다.
    /// </summary>
    public static class FacePaint
    {
        static readonly Dictionary<string, Texture2D> s_Tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Texture2D, Material> s_Mat = new Dictionary<Texture2D, Material>();
        static Shader s_Shader;

        public static Material Material(Texture2D tex)
        {
            if (s_Mat.TryGetValue(tex, out var m) && m != null) return m;
            if (s_Shader == null) s_Shader = Shader.Find("Dollcov/Face");
            if (s_Shader == null) s_Shader = Shader.Find("Sprites/Default");
            m = new Material(s_Shader) { mainTexture = tex };
            s_Mat[tex] = m;
            return m;
        }

        static Texture2D Paint(string key, int w, int h, System.Func<float, float, Color> px)
        {
            if (s_Tex.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            var c = new Color[w * h];
            // 4배 표본으로 경계를 부드럽게
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color acc = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = (x + 0.25f + sx * 0.5f) / w * 2f - 1f;
                            float v = (y + 0.25f + sy * 0.5f) / h * 2f - 1f;
                            var p = px(u, v);
                            acc.r += p.r * p.a; acc.g += p.g * p.a; acc.b += p.b * p.a; acc.a += p.a;
                        }
                    if (acc.a > 0.0001f) { acc.r /= acc.a; acc.g /= acc.a; acc.b /= acc.a; }
                    acc.a *= 0.25f;
                    c[y * w + x] = acc;
                }
            t.SetPixels(c);
            t.Apply(true, true);
            s_Tex[key] = t;
            return t;
        }

        static float Cover(float d, float aa = 0.012f) => Mathf.Clamp01(0.5f - d / aa); // d<0 안쪽
        static Color Over(Color dst, Color src, float a)
        {
            a = Mathf.Clamp01(a * src.a);
            var r = Color.Lerp(dst, new Color(src.r, src.g, src.b, 1f), a);
            r.a = dst.a + (1f - dst.a) * a;
            return r;
        }

        // ── 눈 ─────────────────────────────

        public struct EyeSpec
        {
            public string Shape;      // eyes_round, eyes_droop, eyes_sharp, eyes_half, eyes_glass
            public string Pattern;    // basic, star, heart, ring, glow, mech
            public Color Iris, Iris2, Sclera, Lash;
            public string Lashes;     // lash_short, lash_none, lash_long, lash_lower
            public bool Sleepy;
            /// <summary>뜬 눈, 감은 눈, 질끈 감은 눈, 눈웃음.</summary>
            public EyeArt Art;

            /// <summary>뜨지 않은 눈은 눈동자가 보이지 않으므로 눈매와 속눈썹 색만 같으면 그림을 나눠 쓴다.</summary>
            public string Key => Art != EyeArt.Open ? Art + Shape + ColorUtility.ToHtmlStringRGB(Lash) : Shape + Pattern + ColorUtility.ToHtmlStringRGB(Iris) + ColorUtility.ToHtmlStringRGB(Iris2)
                + ColorUtility.ToHtmlStringRGB(Sclera) + ColorUtility.ToHtmlStringRGB(Lash) + Lashes + Sleepy;
        }

        public static Texture2D Eye(EyeSpec s)
        {
            return Paint("E" + s.Key, 128, 128, (u, v) => EyePixel(s, u, v));
        }

        static Color EyePixel(EyeSpec s, float u, float v)
        {
            // 눈매: 위 눈꺼풀은 둥근 호, 아래는 납작한 호. 눈꼬리(+u)를 올리거나 내린다.
            float ax = 0.8f, top = 0.62f, bot = 0.5f, tilt = 0f;
            switch (s.Shape)
            {
                case "eyes_droop": tilt = -0.16f; top = 0.6f; break;
                case "eyes_sharp": tilt = 0.2f; top = 0.44f; bot = 0.36f; ax = 0.86f; break;
                case "eyes_glass": top = 0.7f; bot = 0.58f; ax = 0.82f; break;
                case "eyes_half": top = 0.62f; break;
            }
            float x = u / ax;
            if (Mathf.Abs(x) > 1.25f) return Color.clear;
            if (s.Art == EyeArt.Wince)
            {
                // 질끈 감은 눈: 눈꼬리 쪽에서 벌어져 안쪽으로 모이는 두 선
                float k = (0.62f - u) / 1.24f; // 눈꼬리 0, 안쪽 1
                if (k < -0.06f || k > 1.06f) return Color.clear;
                float mid = -0.06f + tilt * u * 0.4f;
                float half = 0.34f * (1f - k), line = 0.075f * Mathf.Lerp(0.7f, 1.1f, Mathf.Clamp01(k));
                float near = Mathf.Min(Mathf.Abs(v - (mid + half)), Mathf.Abs(v - (mid - half * 0.8f)));
                return Over(Color.clear, s.Lash, Cover(near - line * 0.75f, 0.04f) * Cover(Mathf.Abs(k - 0.5f) - 0.53f, 0.05f));
            }
            if (s.Art == EyeArt.Happy)
            {
                // 눈웃음: 위로 둥근 선, 양 끝으로 갈수록 가늘다
                if (Mathf.Abs(x) >= 1f) return Color.clear;
                float hy = -0.2f + tilt * u * 0.5f + 0.34f * Mathf.Sqrt(1f - x * x);
                float ht = Mathf.Lerp(0.055f, 0.03f, x * x);
                return Over(Color.clear, s.Lash, Cover(Mathf.Abs(v - hy) - ht, 0.03f));
            }
            if (s.Art == EyeArt.Closed)
            {
                // 감은 눈: 아래로 둥근 속눈썹 선 하나 + 눈꼬리
                float cy = -0.05f + tilt * u * 0.6f - 0.2f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                float cth = 0.05f + 0.06f * Mathf.Clamp01(u + 0.3f);
                var cc = Color.clear;
                if (Mathf.Abs(x) < 1f) cc = Over(cc, s.Lash, Cover(Mathf.Abs(v - cy) - cth * 0.5f, 0.03f));
                float cwx = (u - ax * 0.9f) / 0.18f;
                if (cwx > 0f && cwx < 1f) cc = Over(cc, s.Lash, Cover(Mathf.Abs(v - (-0.05f + cwx * 0.1f)) - 0.04f * (1f - cwx), 0.03f));
                return cc;
            }
            if (Mathf.Abs(x) > 1.08f) return Color.clear;
            float arc = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
            float yTop = top * Mathf.Pow(arc, 0.75f) + tilt * u + 0.05f;
            float yBot = -bot * Mathf.Pow(arc, 1.2f) + tilt * u * 0.6f;
            bool lidded = s.Shape == "eyes_half" || s.Sleepy;
            if (lidded) yTop = Mathf.Lerp(yTop, yBot, 0.45f) + 0.05f * arc;

            var col = Color.clear;
            float inside = Mathf.Min(Cover(v - yTop), Cover(yBot - v));
            if (inside > 0f && Mathf.Abs(x) <= 1f)
            {
                // 흰자 (위쪽은 눈꺼풀 그늘)
                var sc = Color.Lerp(s.Sclera, s.Sclera * new Color(0.78f, 0.78f, 0.88f, 1f), Mathf.SmoothStep(0f, 1f, (v - (yTop - 0.25f)) / 0.25f));
                col = Over(col, sc, inside);

                // 눈동자 (세로로 긴 타원, 조금 아래)
                float cy = -0.04f + tilt * 0.1f, rx = 0.43f, ry = 0.6f;
                if (s.Shape == "eyes_sharp") { rx = 0.38f; ry = 0.48f; }
                float ix = u / rx, iy = (v - cy) / ry;
                float ir = Mathf.Sqrt(ix * ix + iy * iy);
                float irisA = Cover(ir - 1f, 0.04f) * inside;
                if (irisA > 0f) col = Over(col, IrisColor(s, ix, iy, ir, v, yTop), irisA);
            }

            // 위 속눈썹 선: 눈꼬리 쪽이 더 두껍다
            if (s.Lashes != "lash_none")
            {
                float th = 0.07f + 0.09f * Mathf.Clamp01(u * 0.8f + 0.4f);
                if (s.Lashes == "lash_long") th *= 1.35f;
                float d = Mathf.Abs(v - (yTop + th * 0.45f)) - th * 0.5f;
                float lashA = Cover(d, 0.03f) * Cover(Mathf.Abs(x) - 1.02f, 0.05f);
                col = Over(col, s.Lash, lashA);
                // 눈꼬리 끝 날개
                if (s.Lashes == "lash_long" || s.Lashes == "lash_short")
                {
                    float wingLen = s.Lashes == "lash_long" ? 0.3f : 0.16f;
                    float wx = (u - ax * 0.92f) / wingLen;
                    if (wx > 0f && wx < 1f)
                    {
                        float wy = yTop + 0.02f + wx * 0.22f;
                        float wd = Mathf.Abs(v - wy) - 0.06f * (1f - wx);
                        col = Over(col, s.Lash, Cover(wd, 0.03f));
                    }
                }
                // 쌍꺼풀 선 (눈꼬리 쪽이 진함)
                float lid = yTop + 0.2f + 0.04f * (1f - x * x);
                float dl = Mathf.Abs(v - lid) - 0.016f;
                if (Mathf.Abs(x) < 0.9f)
                    col = Over(col, s.Lash * new Color(1, 1, 1, 0.55f), Cover(dl, 0.02f) * Mathf.Clamp01((u + 0.5f) * 1.3f));
                // 아래 속눈썹 (눈꼬리 쪽 절반)
                float lowTh = s.Lashes == "lash_lower" ? 0.045f : 0.022f;
                float ld = Mathf.Abs(v - (yBot - lowTh * 0.5f)) - lowTh * 0.5f;
                float lowA = Cover(ld, 0.025f) * Mathf.Clamp01((u + 0.1f) * 2.2f) * Cover(Mathf.Abs(x) - 0.98f, 0.05f);
                col = Over(col, s.Lash * new Color(1, 1, 1, 0.85f), lowA);
                if (s.Lashes == "lash_lower")
                    for (int k = 0; k < 3; k++)
                    {
                        float lx = 0.15f + k * 0.2f;
                        float yy = yBot - 0.03f;
                        if (u > lx - 0.03f && u < lx + 0.03f && v < yy && v > yy - 0.1f) col = Over(col, s.Lash, 0.9f);
                    }
            }
            return col;
        }

        static Color IrisColor(EyeSpec s, float ix, float iy, float ir, float v, float yTop)
        {
            var ic = s.Iris;
            // 위는 짙고 아래는 밝은 세로 단계
            float g = Mathf.Clamp01((iy + 1f) * 0.5f);
            var c = Color.Lerp(Color.Lerp(ic, Color.white, 0.45f), ic * 0.78f, Mathf.SmoothStep(0f, 1f, g));
            c.a = 1f;
            // 테두리
            c = Color.Lerp(c, ic * 0.45f, Mathf.SmoothStep(0.8f, 0.98f, ir));
            switch (s.Pattern)
            {
                case "ring":
                    if (ir > 0.48f && ir < 0.74f) c = Color.Lerp(c, s.Iris2, 0.85f * Mathf.Min(Mathf.SmoothStep(0.48f, 0.53f, ir), 1f - Mathf.SmoothStep(0.69f, 0.74f, ir)));
                    break;
                case "glow":
                    c = Color.Lerp(Color.Lerp(ic, Color.white, 0.55f), ic, Mathf.SmoothStep(0f, 0.95f, ir));
                    break;
                case "mech":
                    c = Color.Lerp(new Color(0.55f, 0.58f, 0.62f), new Color(0.25f, 0.27f, 0.3f), Mathf.SmoothStep(0.3f, 1f, ir));
                    if (Mathf.Abs(ir - 0.62f) < 0.04f) c = new Color(0.15f, 0.16f, 0.18f);
                    if (ir < 0.28f) c = Color.Lerp(Color.white, ic, Mathf.SmoothStep(0f, 0.28f, ir));
                    break;
            }
            // 홍채 결 (가는 빛줄기)과 아래쪽 밝은 반달
            if (s.Pattern != "mech" && s.Pattern != "glow")
            {
                float ang = Mathf.Atan2(iy, ix);
                float streak = Mathf.Clamp01((Mathf.Sin(ang * 15f) - 0.55f) * 3f) * Mathf.SmoothStep(0.4f, 0.6f, ir) * (1f - Mathf.SmoothStep(0.82f, 0.95f, ir));
                c = Color.Lerp(c, Color.Lerp(ic, Color.white, 0.55f), streak * 0.35f * Mathf.Clamp01(-iy + 0.4f));
                float moon = Mathf.SmoothStep(0.5f, 0.7f, ir) * (1f - Mathf.SmoothStep(0.86f, 0.96f, ir)) * Mathf.Clamp01(-iy * 2f - 0.6f);
                c = Color.Lerp(c, Color.Lerp(ic, Color.white, 0.6f), moon * 0.6f);
            }
            // 눈꺼풀 그림자
            c = Color.Lerp(c, c * 0.62f, Mathf.SmoothStep(yTop - 0.28f, yTop - 0.04f, v));
            c.a = 1f;
            // 동공 / 무늬
            var dark = Color.Lerp(ic * 0.25f, Color.black, 0.35f);
            dark.a = 1f;
            switch (s.Pattern)
            {
                case "star":
                    {
                        float sx = Mathf.Abs(ix) / 0.55f, sy = Mathf.Abs(iy - 0.05f) / 0.55f;
                        float star = Mathf.Sqrt(sx) + Mathf.Sqrt(sy);
                        if (star < 1f) c = Color.Lerp(c, s.Iris2, Cover(star - 1f, 0.12f));
                        if (ir < 0.12f) c = dark;
                        break;
                    }
                case "heart":
                    {
                        float hx = ix / 0.5f, hy = (iy - 0.02f) / 0.5f + 0.25f;
                        float f = Mathf.Pow(hx * hx + hy * hy - 1f, 3f) - hx * hx * hy * hy * hy;
                        if (f < 0f) c = s.Iris2;
                        break;
                    }
                case "glow":
                    if (Mathf.Abs(ix) < 0.07f && Mathf.Abs(iy) < 0.55f) c = Color.Lerp(c, dark, 0.85f);
                    break;
                case "mech":
                    break;
                default:
                    {
                        float px = ix / 0.42f, py = (iy - 0.03f) / 0.5f;
                        float pr = Mathf.Sqrt(px * px + py * py);
                        c = Color.Lerp(c, dark, Cover(pr - 1f, 0.15f));
                        break;
                    }
            }
            // 반짝임: 큰 것(위 안쪽), 작은 것(아래 바깥)
            float h1 = Mathf.Sqrt(Mathf.Pow((ix + 0.32f) / 0.3f, 2f) + Mathf.Pow((iy - 0.38f) / 0.24f, 2f));
            float h2 = Mathf.Sqrt(Mathf.Pow((ix - 0.4f) / 0.12f, 2f) + Mathf.Pow((iy + 0.42f) / 0.12f, 2f));
            c = Color.Lerp(c, Color.white, Cover(h1 - 1f, 0.2f));
            c = Color.Lerp(c, Color.white, Cover(h2 - 1f, 0.25f) * 0.9f);
            c.a = 1f;
            return c;
        }

        // ── 눈썹 ─────────────────────────────

        public static Texture2D Brow(string shape, Color color)
        {
            return Paint("B" + shape + ColorUtility.ToHtmlStringRGB(color), 96, 48, (u, v) =>
            {
                // 안쪽(-u)에서 눈꼬리(+u)로 가는 붓 선
                float curve = shape == "brow_arch" ? 0.45f : shape == "brow_up" ? 0.1f : 0.18f;
                float lift = shape == "brow_up" ? 0.35f : 0f;
                float len = shape == "brow_short" ? 0.55f : 0.92f;
                float x = u / len;
                if (Mathf.Abs(x) > 1.05f) return Color.clear;
                float y = curve * (1f - x * x) + lift * x - 0.1f;
                float th = (shape == "brow_thick" ? 0.34f : 0.2f) * Mathf.Lerp(1.1f, 0.35f, Mathf.Clamp01((x + 1f) * 0.5f));
                float d = Mathf.Abs(v - y) - th * 0.5f;
                float a = Cover(d, 0.08f) * Cover(Mathf.Abs(x) - 1f, 0.08f);
                return new Color(color.r, color.g, color.b, a);
            });
        }

        // ── 입 ─────────────────────────────

        public static Texture2D Mouth(string shape, string expr, Color lips)
        {
            return Paint("M" + shape + expr + ColorUtility.ToHtmlStringRGB(lips), 96, 64, (u, v) =>
            {
                var line = Color.Lerp(lips, new Color(0.35f, 0.12f, 0.15f), 0.45f);
                float w = shape == "mouth_wide" ? 0.75f : 0.45f;
                if (expr == "expr_pout") w *= 0.6f;
                var col = Color.clear;
                float x = u / w;
                if (expr == "expr_smile")
                {
                    // 웃는 입: 아래로 둥근 곡선 + 열린 입 안
                    if (Mathf.Abs(x) < 1f)
                    {
                        float yTop = 0.12f - 0.05f * x * x;
                        float yBot = yTop - 0.38f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x));
                        float inside = Mathf.Min(Cover(v - yTop, 0.05f), Cover(yBot - v, 0.05f));
                        var inner = Color.Lerp(lips, new Color(0.55f, 0.15f, 0.2f), 0.4f);
                        col = Over(col, inner, inside);
                        // 혀
                        float tg = Mathf.Sqrt(Mathf.Pow(u / (w * 0.5f), 2f) + Mathf.Pow((v - yBot - 0.05f) / 0.12f, 2f));
                        col = Over(col, Color.Lerp(lips, Color.white, 0.25f), Cover(tg - 1f, 0.2f) * inside);
                        col = Over(col, line, Cover(Mathf.Abs(v - yTop) - 0.04f, 0.04f));
                    }
                }
                else if (expr == "face_grit")
                {
                    // 악문 이: 둥근 네모 안의 흰 이와 가운데 맞물린 선
                    float gx = Mathf.Abs(u) / (w * 1.05f), gy = Mathf.Abs(v + 0.05f) / 0.3f;
                    float gr = Mathf.Pow(gx * gx * gx * gx + gy * gy * gy * gy, 0.25f);
                    col = Over(col, line, Cover(gr - 1f, 0.08f));
                    float teeth = Cover(gr - 0.78f, 0.08f);
                    col = Over(col, new Color(0.97f, 0.95f, 0.93f, 1f), teeth);
                    float cell = Mathf.Abs(Mathf.Repeat(u / (w * 0.42f) + 0.5f, 1f) - 0.5f) * w * 0.42f;
                    col = Over(col, line * new Color(1, 1, 1, 0.75f), Mathf.Max(Cover(Mathf.Abs(v + 0.05f) - 0.02f, 0.04f), Cover(cell - 0.008f, 0.03f)) * teeth);
                }
                else if (expr == "face_pant" || expr == "face_slack")
                {
                    // 가쁜 숨: 작게 벌린 입. 힘 빠진 입: 살짝만 벌어진 입
                    bool pant = expr == "face_pant";
                    float ow = w * (pant ? 0.62f : 0.5f), oh = pant ? 0.24f : 0.1f;
                    float or = Mathf.Sqrt(Mathf.Pow(u / ow, 2f) + Mathf.Pow((v + 0.06f) / oh, 2f));
                    col = Over(col, line, Cover(or - 1f, 0.12f));
                    col = Over(col, Color.Lerp(lips, new Color(0.45f, 0.12f, 0.17f), 0.6f), Cover(or - 0.72f, 0.12f));
                }
                else
                {
                    float y = expr == "expr_sleepy" ? -0.05f * x * x : 0.04f * x * x - 0.02f;
                    float th = expr == "expr_pout" ? 0.09f : 0.065f;
                    if (Mathf.Abs(x) < 1f) col = Over(col, line, Cover(Mathf.Abs(v - y) - th * 0.5f, 0.05f) * Cover(Mathf.Abs(x) - 0.98f, 0.06f));
                    // 아랫입술 빛
                    float lx = u / (w * 0.45f), ly = (v + 0.13f) / 0.06f;
                    col = Over(col, lips * new Color(1, 1, 1, 0.6f), Cover(Mathf.Sqrt(lx * lx + ly * ly) - 1f, 0.3f));
                }
                if (shape == "mouth_fang" && expr != "face_grit")
                {
                    float fx = Mathf.Abs(u - w * 0.45f) / 0.08f;
                    float fy = expr == "expr_smile" ? 0.1f : -0.02f;
                    if (v < fy && v > fy - 0.22f * (1f - fx) && fx < 1f) col = Over(col, Color.white, 1f);
                    if (v < fy && v > fy - 0.24f * (1f - fx) && fx < 1.15f && col.a < 0.5f) col = Over(col, line, 0.8f);
                }
                if (shape == "mouth_seam")
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float sx = u - s * (w + 0.06f);
                        if (Mathf.Abs(sx) < 0.025f && v < 0f && v > -0.9f) col = Over(col, new Color(0.3f, 0.22f, 0.25f), 0.85f);
                    }
                return col;
            });
        }

        // ── 홍조 (빗금) ─────────────────────────────

        public static Texture2D Blush(Color c)
        {
            return Paint("R" + ColorUtility.ToHtmlStringRGB(c), 64, 48, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v * 1.6f);
                float a = Mathf.Clamp01(1f - r) * 0.55f;
                // 빗금 세 줄
                for (int k = -1; k <= 1; k++)
                {
                    float lx = u - k * 0.32f - v * 0.35f;
                    if (Mathf.Abs(lx) < 0.045f && Mathf.Abs(v) < 0.45f) a = Mathf.Max(a, 0.85f);
                }
                return new Color(c.r, c.g, c.b, a);
            });
        }
    }
}
