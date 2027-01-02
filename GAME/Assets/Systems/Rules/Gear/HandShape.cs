using System;
using System.Numerics;
using Dollcov.Core.Items;

namespace Dollcov.Core.Gear
{
    /// <summary>손에 드는 근접 무기와 투척물의 생김새.</summary>
    public static class HandShape
    {
        static readonly Finish Steel = new Finish(0xB4B6BB, 1f, 1f);
        static readonly Finish Groove = new Finish(0x7A7C82, 0.6f, 1f);
        static readonly Finish Dull = new Finish(0x55565A, 0.6f, 0.8f);
        static readonly Finish Dark = new Finish(0x101012);

        /// <summary>근접 무기의 길이 (정하지 않았으면 성격마다의 기본값).</summary>
        public static float LengthOf(MeleeStats m)
        {
            if (m.Length > 0f) return m.Length;
            switch (m.Kind)
            {
                case MeleeKind.Fist: return 0.1f;
                case MeleeKind.Blunt: return 0.85f;
                case MeleeKind.Greatsword: return 1.3f;
                default: return 0.32f;
            }
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>근접 무기. 오른 손목 기준이고 날은 손목 아래(-y)로 뻗는다. 끝은 늘 -길이 둘레다.</summary>
        public static GearMesh Melee(ItemDefinition def, bool fine = true)
        {
            var g = new GearMesh(fine) { Wear = def.Tier == ItemTier.T1 ? 0.7f : 0.35f };
            var m = def.Melee;
            var col = Finish.Hex(def.Color);
            float len = LengthOf(m);
            switch (m.Kind)
            {
                case MeleeKind.Fist: Knuckle(g, col); break;
                case MeleeKind.Blunt: Bat(g, col, len); break;
                case MeleeKind.Greatsword: Great(g, col, len); break;
                default:
                    if (len > 0.7f) Katana(g, col, len); else Knife(g, def, col, len);
                    break;
            }
            g.Seal();
            return g;
        }

        /// <summary>날: (폭 방향 x, 길이 방향 y) 윤곽을 z 로 얇게. 등과 날 쪽 모서리를 깎아 빛이 갈린다.</summary>
        static void Flat(GearMesh g, float thick, float bevel, in Finish f, float line, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            g.Extrude(p, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, thick, bevel, f, line);
        }

        static void Stripe(GearMesh g, float x0, float x1, float y0, float y1, float z, in Finish f)
        {
            if (!g.Fine) return;
            for (int s = -1; s <= 1; s += 2)
                g.Quad(P(x0, y0, (z + 0.0004f) * s), P(x1, y0, (z + 0.0004f) * s), P(x1, y1, (z + 0.0004f) * s), P(x0, y1, (z + 0.0004f) * s), Vector3.UnitZ * s, f);
        }

        static void Knuckle(GearMesh g, Vector3 col)
        {
            var f = new Finish(Vector3.Lerp(col, Finish.Hex(0x9A8458), 0.45f), 0.9f, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.036f + i * 0.024f;
                g.Ring(P(x, 0.022f, 0.022f), 0.009f, 0.0145f, 0.014f, f, 0.5f, g.Fine ? 14 : 8);
                g.Tube(P(x, 0.032f, 0.022f), P(x, 0.047f, 0.022f), 0.014f, 0.006f, Steel, 0.4f, g.Fine ? 8 : 5);
            }
            g.Box(0, 0.0045f, 0.022f, 0.088f, 0.011f, 0.016f, f, 0.6f, 0.003f);
        }

        static void Bat(GearMesh g, Vector3 col, float len)
        {
            var wood = new Finish(Vector3.Lerp(col, Finish.Hex(0xB08850), 0.4f), 0.35f, 0f, 1f);
            var wrap = new Finish(0x2A2622, 0f, 0f, 0f, 1f);
            float y = 0.04f;
            g.Tube(P(0, y + 0.012f, 0), P(0, y, 0), 0.042f, 0.046f, wood, 0.8f);
            g.Tube(P(0, y, 0), P(0, -len * 0.3f, 0), 0.031f, 0.032f, wrap, 1f);
            for (int i = 0; i < 7 && g.Fine; i++) g.Tube(P(0, y - 0.02f - i * 0.036f, 0), P(0, y - 0.027f - i * 0.036f, 0), 0.0335f, 0.0335f, wrap.Shade(1.5f), 0f);
            g.Tube(P(0, -len * 0.3f, 0), P(0, -len * 0.62f, 0), 0.032f, 0.056f, wood, 1f, 0, false);
            g.Tube(P(0, -len * 0.62f, 0), P(0, -len * 0.95f, 0), 0.056f, 0.064f, wood, 1f, 0, false);
            g.Tube(P(0, -len * 0.95f, 0), P(0, -len * 1.02f, 0), 0.064f, 0.04f, wood, 1f);
            // 태운 띠와 박힌 못 자국
            g.Tube(P(0, -len * 0.66f, 0), P(0, -len * 0.675f, 0), 0.0585f, 0.0588f, wood.Shade(0.5f), 0f);
            g.Tube(P(0, -len * 0.69f, 0), P(0, -len * 0.695f, 0), 0.0592f, 0.0594f, wood.Shade(0.5f), 0f);
        }

        static void Knife(GearMesh g, ItemDefinition def, Vector3 col, float len)
        {
            bool rose = def.Id == "mel_rose", kitchen = def.Id == "mel_kitchen" || def.Tier == ItemTier.T1, heavy = !kitchen && !rose && len >= 0.3f;
            float h = 0.1f, tip = -len; // 손잡이 길이와 날끝
            var blade = rose ? new Finish(Vector3.Lerp(Steel.Color, col, 0.25f), 1f, 1f) : heavy ? new Finish(0x6A6C70, 0.5f, 0.8f) : Steel;
            var grip = kitchen ? new Finish(0x6B4526, 0.2f, 0f, 1f) : rose ? new Finish(Vector3.Lerp(col, Vector3.Zero, 0.45f), 0.3f, 0f, 0f, 0.3f) : new Finish(Vector3.Lerp(col, Finish.Hex(0x1E1E1E), 0.6f), 0f, 0f, 0f, 0.9f);
            float top = h * 0.8f;
            // 손잡이: 손가락이 걸리는 굴곡
            g.Extrude(new[] { new Vector2(-0.014f, top), new Vector2(0.013f, top), new Vector2(0.0165f, top - 0.012f), new Vector2(0.0125f, top * 0.55f), new Vector2(0.0155f, top * 0.25f), new Vector2(0.0125f, -0.008f), new Vector2(-0.0125f, -0.008f), new Vector2(-0.0145f, top * 0.4f) },
                Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 0.023f, 0.005f, grip);
            for (int i = 0; i < (kitchen ? 3 : 0); i++) g.Tube(P(0, 0.008f + i * 0.026f, -0.0122f), P(0, 0.008f + i * 0.026f, 0.0122f), 0.006f, 0.006f, new Finish(0xC0A060, 0.9f, 1f), 0f, 8);
            if (!kitchen) for (int i = 0; i < 5; i++) Stripe(g, -0.0075f, 0.0062f, 0.004f + i * 0.0125f, 0.008f + i * 0.0125f, 0.0115f, grip.Shade(0.5f));
            if (!kitchen)
            {
                g.Box(0, -0.011f, 0, heavy ? 0.06f : 0.052f, 0.008f, 0.02f, Dull, 0.5f, 0.002f);
                g.Tube(P(0, top - 0.002f, 0), P(0, top + 0.009f, 0), 0.019f, 0.016f, rose ? new Finish(0xC89A48, 0.9f, 1f) : Dull, 0.5f);
            }
            else g.Box(0, -0.0115f, 0, 0.026f, 0.009f, 0.0165f, new Finish(0xC0A060, 0.9f, 1f), 0.3f, 0.002f); // 놋쇠 물림쇠
            float y0 = -0.014f;
            if (kitchen)
            {
                // 식칼: 곧은 등, 넓은 배
                Flat(g, 0.0042f, 0.0014f, blade, 0.5f, 0.012f, y0, 0.0125f, tip + 0.02f, 0.008f, tip, -0.006f, tip + 0.035f, -0.024f, tip + 0.1f, -0.03f, y0 - 0.02f, -0.028f, y0 - 0.008f, -0.012f, y0);
                Stripe(g, -0.0255f, -0.0235f, tip + 0.11f, y0 - 0.022f, 0.0021f, Groove);
            }
            else if (rose)
            {
                // 장미칼: 양쪽에 날이 선 잎 모양과 줄기 무늬
                float mid = (y0 + tip) * 0.5f;
                Flat(g, 0.006f, 0.0025f, blade, 0.5f, 0.0125f, y0, 0.0195f, mid + 0.02f, 0.014f, tip + 0.06f, 0f, tip, -0.014f, tip + 0.06f, -0.0195f, mid + 0.02f, -0.0125f, y0);
                Stripe(g, -0.0011f, 0.0011f, tip + 0.03f, y0 - 0.004f, 0.003f, new Finish(Vector3.Lerp(col, Vector3.Zero, 0.15f), 0.6f, 0.5f));
                for (int i = 0; i < 4 && g.Fine; i++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float y = y0 - 0.03f - i * (len - 0.1f) / 4.5f, x = (i % 2 == 0 ? 1 : -1) * 0.0065f;
                        g.Hole(P(x, y, 0.003f * s), Vector3.UnitZ * s, 0.0085f, new Finish(Vector3.Lerp(col, Vector3.Zero, 0.1f), 0.5f, 0.3f));
                    }
            }
            else
            {
                // 단검은 양날, 군용대검은 톱니 난 등
                float w = heavy ? 0.019f : 0.0155f;
                if (heavy)
                    Flat(g, 0.0065f, 0.002f, blade, 0.5f, w, y0, w, tip + 0.085f, w * 0.35f, tip + 0.05f, 0f, tip, -w * 0.75f, tip + 0.035f, -w, tip + 0.07f, -w, y0);
                else
                    Flat(g, 0.006f, 0.0024f, blade, 0.5f, w * 0.85f, y0, w, (y0 + tip) * 0.45f, w * 0.7f, tip + 0.045f, 0f, tip, -w * 0.7f, tip + 0.045f, -w, (y0 + tip) * 0.45f, -w * 0.85f, y0);
                Stripe(g, heavy ? 0.003f : -0.0022f, heavy ? 0.009f : 0.0022f, tip + 0.095f, y0 - 0.012f, heavy ? 0.00325f : 0.003f, Groove.Shade(heavy ? 0.6f : 1f));
                Stripe(g, -w + 0.001f, -w + 0.0036f, tip + 0.075f, y0 - 0.01f, 0.0026f, Steel);
                for (int i = 0; i < 6 && heavy && g.Fine; i++) g.Box(w - 0.0005f, y0 - 0.018f - i * 0.01f, 0, 0.005f, 0.005f, 0.0055f, blade.Shade(0.8f), 0f);
            }
        }

        static void Katana(GearMesh g, Vector3 col, float len)
        {
            const int N = 10;
            float handle = 0.2f, top = handle * 0.8f, w = 0.032f;
            var wrap = new Finish(Vector3.Lerp(col, Finish.Hex(0x1C1A22), 0.4f), 0f, 0f, 0f, 0.8f);
            g.Box(0, (top - 0.012f) * 0.5f, 0, 0.03f, top + 0.012f, 0.023f, new Finish(0xCFC8B4, 0f, 0f, 0f, 1f), 1f, 0.005f);
            // 마름모로 엇갈려 감은 끈
            int turns = g.Fine ? 7 : 3;
            for (int i = 0; i < turns; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    g.Push(P(0, 0.004f + i * (top - 0.018f) / (turns - 1), 0), 0, 0, 24f * s);
                    g.Box(0, 0, 0, 0.0325f, 0.0085f, 0.0252f - 0.0004f * s, wrap, 0.2f);
                    g.Pop();
                }
            g.Box(0, top + 0.003f, 0, 0.033f, 0.012f, 0.0255f, Dull, 0.5f, 0.003f);
            // 둥근 코등이와 놋쇠 물림쇠
            g.Tube(P(0, -0.007f, 0), P(0, -0.0125f, 0), 0.072f, 0.072f, new Finish(0x3A3638, 0.6f, 0.8f), 0.6f, g.Fine ? 20 : 8);
            g.Box(0, -0.022f, 0, w + 0.002f, 0.02f, 0.0105f, new Finish(0xC09545, 0.9f, 1f), 0.3f, 0.0015f);
            // 뒤로 살짝 휜 날: 물결 모양의 날 쪽이 더 밝다
            float y0 = -0.03f, y1 = -len;
            float Bend(float t) => 0.055f * t * t;
            int n = g.Fine ? N : 4;
            var p = new Vector2[n * 2 + 1];
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 0.5f), y = y0 + (y1 - y0) * t, x = Bend(t);
                p[i] = new Vector2(x + w * 0.5f, y);
                p[p.Length - 1 - i] = new Vector2(x - w * 0.5f, y + (i == n - 1 ? 0.03f : 0f));
            }
            p[n] = new Vector2(Bend(1f) + w * 0.5f, y1);
            g.Extrude(p, Vector3.Zero, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, 0.0078f, 0.003f, Steel, 0.5f);
            if (!g.Fine) return;
            for (int i = 0; i < n - 1; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = i / (n - 0.5f), b = (i + 1) / (n - 0.5f), ya = y0 + (y1 - y0) * a, yb = y0 + (y1 - y0) * b;
                    float xa = Bend(a) - w * 0.5f + 0.0028f, xb = Bend(b) - w * 0.5f + 0.0028f, wa = i % 2 == 0 ? 0.006f : 0.009f, wb = i % 2 == 0 ? 0.009f : 0.006f, z = 0.0043f * s;
                    g.Quad(P(xa, ya, z), P(xa + wa, ya, z), P(xb + wb, yb, z), P(xb, yb, z), Vector3.UnitZ * s, new Finish(0xE2E4E8, 1f, 0.6f));
                    g.Quad(P(Bend(a) + 0.008f, ya, z), P(Bend(a) + 0.0105f, ya, z), P(Bend(b) + 0.0105f, yb, z), P(Bend(b) + 0.008f, yb, z), Vector3.UnitZ * s, Groove);
                }
        }

        static void Great(GearMesh g, Vector3 col, float len)
        {
            float handle = 0.26f, top = handle * 0.8f;
            var leather = new Finish(0x4A3020, 0.15f, 0f, 0f, 0.7f);
            var fit = new Finish(Vector3.Lerp(col, Finish.Hex(0x8A8478), 0.4f), 0.8f, 0.9f);
            g.Tube(P(0, top, 0), P(0, -0.01f, 0), 0.027f, 0.032f, leather, 1f);
            for (int i = 0; i < 9 && g.Fine; i++) g.Tube(P(0, top - 0.014f - i * 0.022f, 0), P(0, top - 0.019f - i * 0.022f, 0), 0.031f + i * 0.0004f, 0.031f + i * 0.0004f, leather.Shade(0.6f), 0f);
            g.Tube(P(0, top, 0), P(0, top + 0.016f, 0), 0.03f, 0.05f, fit, 0.8f);
            g.Tube(P(0, top + 0.015f, 0), P(0, top + 0.034f, 0), 0.05f, 0.026f, fit, 0.8f);
            // 아래로 살짝 굽은 코등이
            for (int s = -1; s <= 1; s += 2)
            {
                g.Tube(P(0.008f * s, -0.012f, 0), P(0.1f * s, -0.024f, 0), 0.027f, 0.019f, fit, 0.8f);
                g.Tube(P(0.097f * s, -0.0235f, 0), P(0.117f * s, -0.027f, 0), 0.026f, 0.022f, fit, 0.6f);
            }
            g.Box(0, -0.014f, 0, 0.05f, 0.032f, 0.03f, fit, 0.6f, 0.004f);
            float y0 = -0.028f, w = 0.035f;
            Flat(g, 0.0105f, 0.004f, Steel, 0.7f, w * 0.8f, y0, w * 0.8f, y0 - 0.1f, w, y0 - 0.14f, w * 0.72f, -len + 0.11f, 0f, -len, -w * 0.72f, -len + 0.11f, -w, y0 - 0.14f, -w * 0.8f, y0 - 0.1f, -w * 0.8f, y0);
            Stripe(g, -0.0065f, 0.0065f, -len * 0.62f, y0 - 0.02f, 0.00525f, Groove);
            Stripe(g, -0.001f, 0.001f, -len * 0.62f, y0 - 0.02f, 0.0057f, Steel);
            // 밑동의 가죽 감은 자리와 작은 돌기
            g.Box(0, y0 - 0.045f, 0, w * 1.6f + 0.004f, 0.075f, 0.0145f, leather, 0.3f, 0.003f);
            for (int s = -1; s <= 1; s += 2) Flat(g, 0.009f, 0.002f, Steel, 0.4f, w * 0.78f * s, y0 - 0.088f, (w + 0.021f) * s, y0 - 0.108f, w * 0.85f * s, y0 - 0.118f);
        }

        /// <summary>가위 인형의 큰 가위. 오른 손목에 달고 날은 아래로 뻗는다.</summary>
        public static GearMesh Scissors(bool fine = true)
        {
            var g = new GearMesh(fine) { Wear = 0.5f };
            var red = new Finish(0x8E1F28, 0.5f, 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 날: 살짝 벌어진 두 장
                g.Push(P(0, -0.03f, 0.004f * s), 0, 0, 5f * s);
                Flat(g, 0.0075f, 0.0025f, s > 0 ? Steel : Steel.Shade(0.88f), 0.7f, 0.016f * s, 0.02f, 0.021f * s, -0.06f, 0.0185f * s, -0.33f, 0.004f * s, -0.43f, -0.005f * s, -0.4f, -0.007f * s, 0.02f);
                Stripe(g, 0.0115f * s, 0.0135f * s, -0.34f, -0.04f, 0.0038f, Groove);
                g.Pop();
                // 손가락을 거는 고리
                g.Push(P(0.03f * s, 0.035f, 0), 0, 0, -18f * s);
                g.Ring(Vector3.Zero, 0.02f, 0.03f, 0.016f, red, 0.8f, g.Fine ? 18 : 8);
                g.Pop();
                g.Box(0.014f * s, 0.0f, 0, 0.014f, 0.045f, 0.012f, Dull, 0.5f, 0.002f);
            }
            g.Tube(P(0, -0.035f, -0.0115f), P(0, -0.035f, 0.0115f), 0.021f, 0.021f, new Finish(0xC09545, 0.9f, 1f), 0.4f);
            g.Seal();
            return g;
        }

        /// <summary>투척물의 갈래: 0 파편 수류탄, 1 연막탄, 2 섬광탄.</summary>
        public static int ThrowKind(ThrowableStats s) => s == null ? 0 : s.Smoke ? 1 : s.Flash ? 2 : 0;

        /// <summary>투척물. 가운데가 원점이고 위가 +y. live 면 던져서 고리와 누름쇠가 떨어져 나간 모습이다.</summary>
        public static GearMesh Throwable(int kind, bool live, bool fine = true)
        {
            var g = new GearMesh(fine) { Wear = 0.5f };
            var steel = new Finish(0x6A6B66, 0.6f, 0.8f);
            int n = fine ? 16 : 8;
            float neck; // 몸통 윗면
            if (kind == 0)
            {
                // 파편 수류탄: 눈금처럼 갈라진 둥근 쇠몸
                var body = new Finish(0x4A5734, 0.2f, 0.25f);
                float[] y = { -0.052f, -0.041f, -0.022f, 0f, 0.022f, 0.038f }, r = { 0.021f, 0.035f, 0.0435f, 0.046f, 0.0415f, 0.027f };
                for (int i = 0; i + 1 < y.Length; i++) g.Tube(P(0, y[i], 0), P(0, y[i + 1], 0), r[i] * 2f, r[i + 1] * 2f, body, 1f, n, i == 0 || i == y.Length - 2);
                if (fine)
                {
                    for (int i = 1; i < y.Length - 1; i++) g.Tube(P(0, y[i] - 0.0013f, 0), P(0, y[i] + 0.0013f, 0), r[i] * 2f + 0.0012f, r[i] * 2f + 0.0012f, body.Shade(0.5f), 0f, n, false);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * MathF.PI / 4f; var d = P(MathF.Cos(a), 0, MathF.Sin(a)); var t = P(-d.Z, 0, d.X) * 0.0013f;
                        for (int i = 0; i + 1 < y.Length; i++)
                        {
                            Vector3 p0 = d * (r[i] + 0.0007f) + P(0, y[i], 0), p1 = d * (r[i + 1] + 0.0007f) + P(0, y[i + 1], 0);
                            g.Quad(p0 - t, p0 + t, p1 + t, p1 - t, d, body.Shade(0.5f));
                        }
                    }
                }
                neck = 0.037f;
            }
            else
            {
                // 연막탄은 띠를 두른 민 통, 섬광탄은 구멍 뚫린 육모 통
                bool flash = kind == 2;
                var body = flash ? new Finish(0x4C4D50, 0.5f, 0.6f) : new Finish(0x8A9090, 0.25f, 0.3f);
                float r = flash ? 0.029f : 0.033f, h = flash ? 0.05f : 0.055f;
                g.Tube(P(0, -h, 0), P(0, h * 0.72f, 0), r * 2f, r * 2f, body, 1f, flash ? 12 : n);
                g.Tube(P(0, -h - 0.004f, 0), P(0, -h + 0.006f, 0), r * 2.1f, r * 2.1f, body.Shade(0.7f), 0.5f, n);
                g.Tube(P(0, h * 0.66f, 0), P(0, h * 0.78f, 0), r * 2.1f, r * 2.1f, body.Shade(0.7f), 0.5f, n);
                if (flash)
                    for (int k = 0; k < 8 && fine; k++)
                        for (int i = 0; i < 3; i++)
                        {
                            float a = (k + 0.5f * (i % 2)) * MathF.PI / 4f; var d = P(MathF.Cos(a), 0, MathF.Sin(a));
                            g.Hole(d * (r * 0.985f) + P(0, -0.026f + i * 0.022f, 0), d, 0.0125f, Dark, 10);
                        }
                else
                {
                    g.Tube(P(0, 0.004f, 0), P(0, 0.016f, 0), r * 2.02f, r * 2.02f, new Finish(0xD8D8D0), 0f, n);
                    g.Tube(P(0, -0.006f, 0), P(0, 0f, 0), r * 2.02f, r * 2.02f, new Finish(0xD08A30), 0f, n);
                }
                neck = h * 0.76f;
            }
            // 뇌관 머리, 누름쇠, 안전핀
            g.Tube(P(0, neck - 0.003f, 0), P(0, neck + 0.011f, 0), 0.021f, 0.019f, steel, 0.5f, fine ? 12 : 6);
            g.Box(0, neck + 0.0165f, 0, 0.0155f, 0.013f, 0.021f, steel, 0.5f, 0.0015f);
            if (!live)
            {
                g.Side(0.0115f, 0.001f, steel.Shade(1.2f), 0.4f, 0f, -0.011f, neck + 0.022f, 0.012f, neck + 0.0255f, 0.047f, neck - 0.006f, 0.0535f, neck - 0.055f, 0.0505f, neck - 0.055f, 0.0435f, neck - 0.008f, 0.01f, neck + 0.0215f);
                g.Ring(P(-0.0195f, neck + 0.012f, 0), 0.0095f, 0.0118f, 0.0022f, new Finish(0xC6C2B4, 0.9f, 1f), 0.3f, fine ? 16 : 8);
                g.Pin(-0.0095f, 0.0105f, neck + 0.0165f, 0f, 0.0035f, new Finish(0xC6C2B4, 0.9f, 1f));
            }
            g.Seal();
            return g;
        }
    }
}
