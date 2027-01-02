using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>갈래마다의 총몸. 자리는 <see cref="Layout"/> 에 맞춘다.</summary>
    public sealed partial class GunShape
    {
        // ── 함께 쓰는 것 ─────────────────────────────

        /// <summary>뒤로 기운 손잡이. 고무나 얇은 손잡이를 달았으면 그 모양으로.</summary>
        void PistolGrip(float top, in Finish body, float width = 0.031f)
        {
            bool rubber = m_Grip != null && m_Grip.RecoilMul < 1f, slim = m_Grip != null && !rubber;
            var f = rubber ? Rubber : slim ? new Finish(0x4A4A4E, 0.5f, 0.6f) : body;
            if (rubber) width += 0.005f;
            if (slim) width -= 0.006f;
            g.Side(width, 0.004f, f, 1f, 0f,
                0.008f, top, 0.007f, -0.012f, 0.001f, -0.026f, 0.0015f, -0.036f, -0.004f, -0.05f, -0.0035f, -0.06f, -0.0095f, -0.084f,
                -0.014f, -0.0905f, -0.047f, -0.0875f, -0.051f, -0.081f, -0.041f, -0.04f, -0.037f, -0.016f, -0.044f, -0.004f, -0.04f, top);
            float hw = width * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (slim)
                {
                    // 가볍게 파낸 구멍 셋
                    for (int i = 0; i < 3; i++) g.Mark(s, hw, -0.026f - i * 0.0055f, -0.016f - i * 0.0055f, -0.036f - i * 0.016f, -0.025f - i * 0.016f, Dark, 0.002f);
                    continue;
                }
                // 손바닥이 닿는 오톨도톨한 판과 나사
                g.Mark(s, hw, -0.0385f, -0.0065f, -0.075f, -0.03f, rubber ? Rubber.Shade(1.5f) : Rubber.Shade(1.25f), 0.005f, 0.011f);
                g.Screw(s, hw + 0.0003f, -0.0225f, -0.02f, 0.006f, Steel);
            }
        }

        /// <summary>방아쇠와 둥근 방아쇠울.</summary>
        void Trigger(float y, in Finish f)
        {
            g.Side(0.009f, 0.0012f, f, 0.4f, 0f, 0.006f, y - 0.026f, 0.0115f, y - 0.032f, 0.042f, y - 0.032f, 0.0505f, y - 0.025f, 0.054f, y + 0.002f,
                0.049f, y + 0.002f, 0.0465f, y - 0.0228f, 0.0405f, y - 0.0282f, 0.0135f, y - 0.0282f, 0.01f, y - 0.0235f);
            // 앞으로 휜 방아쇠
            g.Side(0.0065f, 0.001f, m_Tier == 3 ? Accent : Steel, 0.2f, 0f, 0.021f, y + 0.002f, 0.0285f, y + 0.002f, 0.0255f, y - 0.011f, 0.0285f, y - 0.022f, 0.0255f, y - 0.0235f, 0.0205f, y - 0.0115f);
        }

        /// <summary>오른쪽 옆면의 탄피 구멍. 안의 노리쇠는 부르는 쪽이 따로 넣는다.</summary>
        void Port(float x, float z0, float z1, float y0, float y1)
        {
            g.Mark(1, x, z0 - 0.003f, z1 + 0.003f, y0 - 0.0025f, y1 + 0.0025f, Steel.Shade(1.25f), 0.003f);
            g.Mark(1, x + 0.0004f, z0, z1, y0, y1, Dark, 0.002f);
        }

        /// <summary>좌우로 꿰뚫은 핀.</summary>
        void Pins(float half, params float[] zy)
        {
            if (!g.Fine) return;
            for (int i = 0; i < zy.Length; i += 2) g.Pin(-half - 0.0008f, half + 0.0008f, zy[i + 1], zy[i], 0.006f, Steel.Shade(1.2f));
        }

        /// <summary>낡은 총의 긁힌 자국 (1등급). 밑칠이 벗겨져 쇠가 드러난다.</summary>
        void Scratches(float x, float z0, float z1, float y0, float y1, int count)
        {
            if (m_Tier != 1 || !g.Fine) return;
            for (int i = 0; i < count; i++)
            {
                float a = Frac(i * 0.618f + 0.13f), b = Frac(i * 0.381f + 0.37f), c = Frac(i * 0.277f + 0.6f);
                float z = z0 + (z1 - z0) * a, y = y0 + (y1 - y0) * b, l = 0.006f + 0.014f * c;
                g.Mark(i % 2 == 0 ? 1 : -1, x, z, Math.Min(z1, z + l), y, y + 0.0009f, new Finish(0x8C8A84, 0.5f, 0.8f), 0f, 0.003f * (b - 0.5f));
            }
        }
        static float Frac(float v) => v - MathF.Floor(v);

        /// <summary>천 테이프를 감은 자리 (1등급의 나무나 개머리판).</summary>
        void Tape(float z0, float z1, float y0, float y1, float width)
        {
            if (m_Tier != 1) return;
            var t = new Finish(0xA79B82, 0f, 0f, 0f, 0.8f);
            int n = g.Fine ? 3 : 1;
            float step = (z1 - z0) / n;
            for (int i = 0; i < n; i++) g.Box(0, (y0 + y1) * 0.5f, z0 + step * (i + 0.5f), width + 0.002f + 0.0006f * (i % 2), y1 - y0 + 0.002f, step * 1.04f, t.Shade(1f - 0.07f * (i % 2)), 0.3f, 0.001f);
        }

        /// <summary>휘거나 곧은 상자 탄창. (z, y) 는 윗면 가운데이고 curve 도만큼 앞으로 휜다. 움직이는 부분에 넣는다.</summary>
        void BoxMag(float z, float y, float len, float depth, float width, float lean, float curve, in Finish f, int ribs = 3, bool window = false)
        {
            g.To(GearPart.Mag);
            Motion.MagDrop = len + 0.03f;
            const float R = MathF.PI / 180f;
            int n = g.Fine ? MathF.Abs(curve) > 1f ? 5 : 1 : MathF.Abs(curve) > 1f ? 2 : 1;
            var front = new List<Vector2>(); var back = new List<Vector2>();
            float cz = z, cy = y, a = lean * R, da = curve * R / n, sl = len / n;
            Vector2 Ahead(float t) => new Vector2(MathF.Cos(t), MathF.Sin(t));
            for (int i = 0; i <= n; i++)
            {
                var h = Ahead(a) * depth * 0.5f;
                front.Add(new Vector2(cz, cy) + h); back.Add(new Vector2(cz, cy) - h);
                if (i == n) break;
                a += da;
                cz += MathF.Sin(a - da * 0.5f) * sl; cy -= MathF.Cos(a - da * 0.5f) * sl;
            }
            var pts = new List<Vector2>(front);
            for (int i = back.Count - 1; i >= 0; i--) pts.Add(back[i]);
            g.Extrude(pts, Vector3.Zero, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, width, 0.003f, f);
            // 바닥판
            g.Push(new Vector3(0, cy, cz), -a / R);
            g.Box(0, -0.003f, 0, width + 0.004f, 0.009f, depth + 0.005f, Rubber.Shade(1.2f), 0.5f, 0.0015f);
            g.Pop();
            if (!g.Fine) { g.To(GearPart.Body); return; }
            // 옆면의 눌러 새긴 줄: 휜 선을 따라 비스듬한 홈
            for (int k = 0; k < ribs; k++)
            {
                float u = (k + 0.5f) / ribs - 0.5f;
                for (int i = 0; i < n; i++)
                {
                    var p0 = Vector2.Lerp(back[i], front[i], 0.5f + u * 0.8f); var p1 = Vector2.Lerp(back[i + 1], front[i + 1], 0.5f + u * 0.8f);
                    if (i == 0) p0 = Vector2.Lerp(p0, p1, 0.35f);
                    if (i == n - 1) p1 = Vector2.Lerp(p0, p1, 0.85f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float X = (width * 0.5f + 0.0005f) * s;
                        var d = new Vector2(0.0011f, 0);
                        g.Quad(P(X, p0.Y, p0.X - d.X), P(X, p0.Y, p0.X + d.X), P(X, p1.Y, p1.X + d.X), P(X, p1.Y, p1.X - d.X), Vector3.UnitX * s, window && k == ribs - 1 ? Brass.Shade(0.8f) : f.Shade(0.62f));
                    }
                }
            }
            // 빠졌을 때 윗면에 보이는 탄
            g.Push(new Vector3(0, y, z), -lean);
            g.Pipe(0.002f, 0.003f, -depth * 0.36f, depth * 0.2f, 0.0085f, Brass, 0.2f, 8);
            g.Tube(P(0.002f, 0.003f, depth * 0.2f), P(0.002f, 0.003f, depth * 0.42f), 0.0062f, 0.0015f, new Finish(0xB0683C, 0.8f, 0.9f), 0.2f, 8);
            g.Pop();
            g.To(GearPart.Body);
        }

        /// <summary>둥근 원통 탄창.</summary>
        void DrumMag(float z, float y, float depth, float dia, in Finish f)
        {
            g.To(GearPart.Mag);
            Motion.MagDrop = dia + 0.05f;
            float cy = y - 0.028f - dia * 0.5f;
            g.Box(0, y - 0.022f, z, 0.026f, 0.05f, depth, f, 0.8f, 0.003f);
            g.Pipe(0, cy, z - depth * 0.55f, z + depth * 0.55f, dia, f, 1f, g.Fine ? 20 : 10);
            g.Pipe(0, cy, z - depth * 0.55f - 0.004f, z + depth * 0.55f + 0.004f, dia * 0.74f, f.Shade(0.8f), 0.3f, g.Fine ? 20 : 8);
            if (g.Fine)
            {
                for (int i = 0; i < 6; i++)
                {
                    float t = i * MathF.PI / 3f;
                    g.Hole(P(MathF.Cos(t) * dia * 0.28f, cy + MathF.Sin(t) * dia * 0.28f, z - depth * 0.55f - 0.004f), -Vector3.UnitZ, dia * 0.12f, Dark);
                }
                g.Pipe(0, cy, z - depth * 0.55f - 0.008f, z + depth * 0.55f + 0.007f, dia * 0.16f, Steel, 0.2f, 10);
            }
            g.To(GearPart.Body);
        }

        /// <summary>끼운 탄창 부착물까지 살펴 탄창을 넣는다.</summary>
        void Magazine(float z, float y, float len, float depth, float width, float lean, float curve, in Finish f, float drum)
        {
            if (m_Mag != null && m_Mag.MagazineMul >= 1.9f) { DrumMag(z, y, depth + 0.006f, drum, new Finish(0x33332E, 0.35f, 0.45f)); return; }
            bool quick = m_Mag != null && m_Mag.MagazineMul < 1f, big = m_Mag != null && !quick;
            float k = quick ? 0.8f : big ? 1.42f : 1f;
            BoxMag(z, y, len * k, depth, width, lean, curve * k, m_Mag != null ? Poly.Tint(Finish.Hex(0x2E2E30)) : f, 3, m_Tier == 3);
            if (!quick) return;
            // 빠른 탄창: 잡아당기는 고리와 색 띠
            g.To(GearPart.Mag);
            float a = (lean + curve * k) * MathF.PI / 180f, l = len * k;
            g.Push(P(0, y - l * MathF.Cos(a * 0.6f) - 0.006f, z + l * MathF.Sin(a * 0.6f)), -lean - curve * k);
            g.Side(0.012f, 0.001f, new Finish(0xC07A2E, 0.1f, 0f, 0f, 0.6f), 0.4f, 0f, -0.016f, 0f, -0.011f, -0.02f, 0.011f, -0.02f, 0.016f, 0f, 0.011f, 0f, 0.008f, -0.015f, -0.008f, -0.015f, -0.011f, 0f);
            g.Pop();
            g.To(GearPart.Body);
        }

        // ── 개머리판 ─────────────────────────────

        /// <summary>
        /// 긴 총의 개머리판. 어깨에 닿는 끝은 늘 -StockLen 둘레다. top 은 총몸 뒤의 윗선, neck 은 총몸 뒷면의 z.
        /// 부착물을 달았으면 그 개머리판으로 갈아 끼운다.
        /// </summary>
        bool AttachedStock(float top, float neck)
        {
            if (m_Stock == null) return false;
            float end = -Place.StockLen;
            bool cheek = m_Stock.SpreadMul < 1f || m_Stock.AccuracyBonus >= 8, solid = cheek || m_Stock.RecoilMul < 0.8f;
            if (solid)
            {
                var f = Poly.Tint(Finish.Hex(cheek ? 0x4A4438 : 0x333336));
                g.Side(0.034f, 0.004f, f, 1f, 0f, neck, top - 0.004f, end + 0.03f, top - 0.008f, end + 0.008f, top - 0.012f, end + 0.006f, top - 0.118f,
                    end + 0.03f, top - 0.118f, end + 0.07f, top - 0.075f, neck - 0.02f, top - 0.056f, neck, top - 0.05f);
                for (int s = -1; s <= 1; s += 2)
                {
                    g.Mark(s, 0.017f, end + 0.028f, end + 0.075f, top - 0.056f, top - 0.032f, Dark, 0.006f, 0.006f);
                    g.Screw(s, 0.017f, top - 0.1f, end + 0.02f, 0.007f, Steel);
                }
                if (cheek)
                {
                    g.Box(0, top - 0.003f, end + 0.085f, 0.032f, 0.014f, 0.085f, Rubber.Shade(1.5f), 0.6f, 0.005f);
                    g.Pin(0.012f, 0.023f, top - 0.022f, end + 0.1f, 0.016f, Steel, 0.3f, 12);
                }
            }
            else
            {
                // 접이식: 경첩과 가는 쇠막대 둘
                g.Box(0, top - 0.026f, neck - 0.006f, 0.03f, 0.044f, 0.016f, Steel, 0.6f, 0.002f);
                g.Tube(P(0, top - 0.01f, neck - 0.01f), P(0, top - 0.014f, end + 0.012f), 0.0095f, 0.0095f, Steel, 0.5f);
                g.Tube(P(0, top - 0.042f, neck - 0.01f), P(0, top - 0.1f, end + 0.012f), 0.0095f, 0.0095f, Steel, 0.5f);
                g.Pin(-0.017f, 0.017f, top - 0.026f, neck - 0.008f, 0.01f, Bright);
            }
            ButtPad(end, top - (solid ? 0.01f : 0.004f), top - 0.118f);
            return true;
        }

        /// <summary>어깨에 닿는 고무판 (가로 홈이 있다).</summary>
        void ButtPad(float end, float y1, float y0, float width = 0.036f)
        {
            g.Side(width, 0.003f, Rubber, 0.6f, 0f, end + 0.012f, y0 + 0.001f, end + 0.012f, y1 - 0.001f, end + 0.001f, y1 - 0.004f, end - 0.0015f, (y0 + y1) * 0.5f, end + 0.001f, y0 + 0.004f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++) g.Mark(s, width * 0.5f, end + 0.003f, end + 0.01f, y0 + (y1 - y0) * (0.2f + 0.18f * i), y0 + (y1 - y0) * (0.2f + 0.18f * i) + 0.003f, Dark);
        }

        // ── 권총 ─────────────────────────────

        void PistolBody()
        {
            bool mp = Form == GunForm.MachinePistol;
            var frame = m_Tier == 1 ? Steel.Shade(0.85f) : Poly;
            var slide = new Finish(Vector3.Lerp(Finish.Hex(m_Tier == 1 ? 0x6A6862 : m_Tier == 2 ? 0x4A4A4E : 0x36363B), Paint.Color, 0.25f), 0.6f, 0.8f);
            // 몸체: 앞쪽 받침과 손등을 덮는 꼬리
            g.Side(0.0265f, 0.0025f, frame, 1f, 0f, -0.046f, 0.012f, -0.052f, 0.006f, -0.04f, -0.003f, 0.1f, -0.003f, 0.11f, 0.002f, 0.112f, 0.0155f, -0.04f, 0.0155f);
            if (g.Fine && m_Tier > 1)
                for (int i = 0; i < 3; i++) g.Box(0, -0.0035f, 0.07f + i * 0.012f, 0.02f, 0.003f, 0.006f, frame.Shade(0.8f), 0f); // 앞쪽 아래 홈
            // 손잡이
            if (m_Grip != null) PistolGrip(0.002f, frame, 0.029f);
            else
            {
                g.Side(0.0285f, 0.0045f, frame, 1f, 0f, 0.008f, 0.002f, 0.004f, -0.02f, -0.001f, -0.045f, -0.006f, -0.076f, -0.046f, -0.0765f, -0.047f, -0.07f, -0.0385f, -0.03f, -0.037f, -0.012f, -0.046f, 0.002f);
                var panel = m_Tier == 1 ? Wood.Shade(0.8f) : m_Tier == 2 ? Rubber.Shade(1.35f) : new Finish(0x4A3A2C, 0.2f, 0f, 0f, 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (g.Fine) g.Extrude(new[] { new Vector2(-0.002f, -0.013f), new Vector2(-0.0095f, -0.068f), new Vector2(-0.0415f, -0.068f), new Vector2(-0.034f, -0.022f), new Vector2(-0.027f, -0.013f) }, P(0.0148f * s, 0, 0), Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, 0.003f, 0.001f, panel, 0.2f);
                    g.Screw(s, 0.0163f, -0.058f, -0.025f, 0.006f, Steel);
                }
            }
            Trigger(0f, frame);
            for (int s = -1; s <= 1; s += 2) g.Mark(s, 0.01325f, 0.006f, 0.02f, 0.006f, 0.0095f, Seam);
            // 왼쪽의 멈치와 안전 손잡이
            if (g.Fine)
            {
                g.Box(-0.0145f, 0.0105f, 0.022f, 0.003f, 0.005f, 0.03f, Steel, 0f, 0.001f);
                g.Box(-0.0145f, 0.011f, -0.026f, 0.003f, 0.006f, 0.014f, Steel, 0f, 0.001f);
                g.Pin(-0.0165f, -0.0125f, -0.008f, -0.003f, 0.0075f, Accent);
            }
            // 총열과 밀대: 미끄럼쇠가 물러나면 앞으로 드러난다
            g.Pipe(0, 0.03f, 0.03f, 0.1338f, 0.0135f, Bright.Shade(0.8f), 0.3f);
            g.Hole(P(0, 0.03f, 0.1338f), Vector3.UnitZ, 0.008f, Dark);
            g.Pipe(0, 0.0195f, 0.05f, 0.118f, 0.006f, Steel, 0.2f, 8);
            // 공이치기
            if (m_Tier < 3) g.Side(0.0065f, 0.001f, Steel, 0.3f, 0f, -0.037f, 0.014f, -0.046f, 0.033f, -0.052f, 0.037f, -0.052f, 0.03f, -0.044f, 0.014f);

            // 미끄럼쇠: 윗모서리를 비스듬히 깎은 모양
            g.To(GearPart.Bolt);
            Motion.Travel = 0.026f;
            g.Long(-0.0385f, 0.1345f, 0.0016f, slide, 1f, -0.0145f, 0.0165f, 0.0145f, 0.0165f, 0.0145f, 0.041f, 0.0095f, 0.0485f, -0.0095f, 0.0485f, -0.0145f, 0.041f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 6; i++) g.Mark(s, 0.0145f, -0.033f + i * 0.0052f, -0.0306f + i * 0.0052f, 0.0195f, 0.0395f, Seam, 0f, 0.0015f);
                if (m_Tier == 3) for (int i = 0; i < 4; i++) g.Mark(s, 0.0145f, 0.1f + i * 0.0052f, 0.1024f + i * 0.0052f, 0.0195f, 0.0395f, Seam, 0f, 0.0015f);
                g.Mark(s, 0.0145f, -0.036f, 0.132f, 0.0172f, 0.0181f, Dark);
            }
            g.Back(-0.004f, 0.004f, 0.026f, 0.0335f, -0.0385f, Steel.Shade(1.3f));
            g.Back(-0.0105f, 0.0105f, 0.0215f, 0.0225f, -0.0385f, Seam);
            Scratches(0.0145f, 0.0f, 0.12f, 0.022f, 0.038f, 7);
            // 탄피 구멍과 그 안의 총열 뒤끝
            g.Mark(1, 0.0145f, 0.018f, 0.058f, 0.0325f, 0.041f, Bright.Shade(0.72f), 0f);
            g.Top(-0.001f, 0.0095f, 0.018f, 0.058f, 0.0485f, Bright.Shade(0.72f));
            g.Mark(1, 0.0149f, 0.0178f, 0.0192f, 0.031f, 0.041f, Dark);
            g.Box(0.0135f, 0.029f, 0.006f, 0.003f, 0.004f, 0.02f, Steel.Shade(1.2f), 0f, 0.0008f); // 갈퀴
            // 조준기가 얹히는 등줄기
            g.Box(0, 0.0495f, 0.045f, 0.0075f, 0.0025f, 0.15f, slide.Shade(0.85f), 0f);
            if (m_Tier == 3) for (int i = 0; i < 3; i++) g.Top(-0.006f, 0.006f, 0.075f + i * 0.013f, 0.083f + i * 0.013f, 0.0485f, Dark);
            g.To(GearPart.Body);
            if (mp)
            {
                // 기관권총: 총구 앞 반동 제어 덩어리와 앞손잡이
                g.Long(0.136f, 0.165f, 0.002f, slide.Shade(0.8f), 1f, -0.0165f, 0.008f, 0.0165f, 0.008f, 0.0165f, 0.041f, 0.011f, 0.0475f, -0.011f, 0.0475f, -0.0165f, 0.041f);
                for (int i = 0; i < 2; i++) { g.Top(-0.007f, 0.007f, 0.142f + i * 0.01f, 0.147f + i * 0.01f, 0.0475f, Dark); g.Mark(1, 0.0165f, 0.142f + i * 0.01f, 0.147f + i * 0.01f, 0.022f, 0.038f, Dark); g.Mark(-1, 0.0165f, 0.142f + i * 0.01f, 0.147f + i * 0.01f, 0.022f, 0.038f, Dark); }
                g.Side(0.02f, 0.003f, Poly, 0.6f, 0f, 0.078f, 0f, 0.102f, 0f, 0.1f, -0.03f, 0.097f, -0.046f, 0.083f, -0.046f, 0.081f, -0.03f);
            }
            // 탄창: 손잡이 안에 든 몸통과 바닥판
            float len = mp ? 0.155f : 0.076f, k = 1f;
            if (m_Mag != null) k = m_Mag.MagazineMul < 1f ? 0.95f : 1.55f;
            g.To(GearPart.Mag);
            g.Push(P(0, 0.002f, -0.0095f), 14f);
            float end = -(len * k) - 0.002f;
            g.Box(0, end * 0.5f, 0, 0.0205f, -end, 0.029f, new Finish(0x55555A, 0.6f, 0.8f), 0.5f, 0.0015f);
            g.Box(0, end - 0.004f, -0.001f, 0.0275f, 0.009f, 0.041f, m_Mag != null ? new Finish(0x2A2A2C, 0.1f) : frame.Shade(0.85f), 0.5f, 0.002f);
            if (g.Fine)
            {
                for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) g.Hole(P(0.01025f * s, end * (0.35f + 0.16f * i), -0.008f), Vector3.UnitX * s, 0.0035f, Brass);
                g.Pipe(0, 0.003f, -0.011f, 0.008f, 0.009f, Brass, 0.2f, 8);
            }
            g.Pop();
            g.To(GearPart.Body);
            Motion.MagDrop = len * k + 0.05f;
            Motion.MagLean = 14f;
        }

        // ── 기관단총 ─────────────────────────────

        void SmgBody()
        {
            bool tube = m_Tier == 1;
            if (tube)
            {
                // 둥근 쇠통 몸에 눌러 만든 아래 상자
                g.Pipe(0, 0.0385f, -0.06f, 0.2f, 0.0455f, Paint, 1f, 16);
                g.Side(0.036f, 0.003f, PaintDark, 0.8f, 0f, -0.056f, 0.03f, -0.056f, 0.006f, -0.046f, -0.002f, 0.1f, -0.002f, 0.106f, 0.004f, 0.106f, 0.03f);
                g.Pipe(0, 0.0385f, -0.066f, -0.052f, 0.049f, Steel, 0.5f, 16);
                g.Pipe(0, 0.0385f, -0.07f, -0.064f, 0.03f, Steel.Shade(0.8f), 0.3f, 12);
                g.Box(0, 0.0615f, 0.05f, 0.016f, 0.003f, 0.19f, PaintDark, 0.3f, 0.0008f);
            }
            else
            {
                // 각진 몸: 위쪽 덮개와 아래쪽 수지 몸통
                g.Long(-0.062f, 0.165f, 0.003f, Paint, 1f, -0.0225f, 0.029f, 0.0225f, 0.029f, 0.0225f, 0.05f, 0.0145f, 0.0585f, -0.0145f, 0.0585f, -0.0225f, 0.05f);
                g.Side(0.042f, 0.0035f, Poly, 1f, 0f, -0.056f, 0.031f, -0.056f, 0.008f, -0.044f, -0.002f, 0.058f, -0.002f, 0.06f, -0.014f, 0.112f, -0.018f, 0.118f, -0.006f, 0.165f, 0.004f, 0.165f, 0.031f);
                for (int s = -1; s <= 1; s += 2) { g.Mark(s, 0.0225f, -0.06f, 0.163f, 0.0292f, 0.0306f, Dark); g.Mark(s, 0.021f, -0.042f, -0.012f, 0.008f, 0.024f, Poly.Shade(0.75f), 0.004f, 0.006f); }
                g.Rail(-0.045f, 0.16f, 0.062f, 0.021f, Steel);
                g.Back(-0.016f, 0.016f, 0.034f, 0.05f, -0.062f, Steel);
                g.Back(-0.011f, 0.011f, 0.0385f, 0.0455f, -0.0624f, Seam);
            }
            float hw = tube ? 0.0222f : 0.0225f;
            Pins(tube ? 0.018f : 0.021f, -0.036f, 0.016f, 0.048f, 0.01f);
            PistolGrip(0f, tube ? PaintDark : Poly);
            Trigger(0f, tube ? Steel : Poly);
            // 탄피 구멍, 노리쇠, 왼쪽 장전 손잡이
            Port(hw, 0.04f, 0.088f, 0.035f, 0.05f);
            g.Mark(-1, hw, 0.05f, 0.15f, 0.0445f, 0.049f, Dark, 0.001f);
            g.To(GearPart.Bolt);
            Motion.Travel = 0.045f;
            g.Mark(1, hw + 0.0008f, 0.042f, 0.087f, 0.037f, 0.0485f, Bright.Shade(0.72f), 0.002f);
            g.Tube(P(-hw + 0.002f, 0.0467f, 0.14f), P(-hw - 0.018f, 0.0497f, 0.14f), 0.0065f, 0.0085f, tube ? Steel : Accent, 0.4f);
            g.To(GearPart.Body);
            // 조정간과 탄창 멈치
            if (g.Fine)
            {
                g.Pin(-0.0225f, 0.0225f, 0.02f, -0.022f, 0.011f, Steel);
                g.Push(P(-0.0235f, 0.02f, -0.022f), 35f); g.Box(0, 0, 0.008f, 0.003f, 0.005f, 0.018f, Steel, 0f, 0.001f); g.Pop();
                for (int i = 0; i < 3; i++) g.Mark(-1, 0.021f, -0.034f + i * 0.007f, -0.031f + i * 0.007f, 0.028f, 0.031f, i == 0 ? new Finish(0xD8D4C8) : new Finish(0xB03A30), 0.001f);
            }
            Scratches(hw, -0.04f, 0.15f, 0.033f, 0.048f, 8);
            // 탄창 물림 통과 곧은 탄창
            g.Side(0.033f, 0.0025f, tube ? PaintDark : Poly.Shade(0.9f), 0.7f, 0f, 0.062f, 0.006f, 0.108f, 0.006f, 0.111f, -0.022f, 0.062f, -0.019f);
            Magazine(0.085f, 0.002f, 0.125f, 0.034f, 0.024f, 6f, tube ? 0f : 7f, Steel.Shade(0.8f), 0.09f);

            // 총열 덮개와 총열
            if (m_Hand == null)
            {
                if (tube)
                {
                    g.Pipe(0, 0.0355f, 0.2f, 0.262f, 0.041f, PaintDark, 1f, 14);
                    for (int i = 0; i < 3 && g.Fine; i++)
                        for (int k = 0; k < 6; k++)
                        {
                            float t = (k + 0.5f * (i % 2)) * MathF.PI / 3f;
                            var d = P(MathF.Cos(t), MathF.Sin(t), 0);
                            g.Hole(P(0, 0.0355f, 0.213f + i * 0.018f) + d * 0.0202f, d, 0.0095f, Dark);
                        }
                }
                else
                {
                    g.Long(0.165f, 0.262f, 0.003f, Poly, 1f, -0.015f, 0.004f, 0.015f, 0.004f, 0.021f, 0.012f, 0.021f, 0.046f, 0.0145f, 0.0555f, -0.0145f, 0.0555f, -0.021f, 0.046f, -0.021f, 0.012f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 3; i++) g.Mark(s, 0.021f, 0.177f + i * 0.026f, 0.196f + i * 0.026f, 0.0355f, 0.0435f, Dark, 0.0025f, 0.004f);
                        for (int i = 0; i < 6; i++) g.Mark(s, 0.021f, 0.176f + i * 0.0135f, 0.18f + i * 0.0135f, 0.014f, 0.03f, Poly.Shade(0.65f));
                    }
                }
            }
            else Handguard(0.165f, 0.262f, 0.37f);
            g.Pipe(0, 0.035f, 0.2f, 0.39f, 0.0185f, Barrel);
            g.Pipe(0, 0.035f, 0.262f, 0.272f, 0.026f, Steel, 0.5f);
            g.Pipe(0, 0.035f, 0.368f, 0.389f, 0.0225f, Steel, 0.5f);
            if (m_Tier == 3) for (int i = 0; i < 3; i++) g.Ring(P(0, 0.035f, 0.29f + i * 0.018f), 0.009f, 0.0112f, 0.005f, Barrel, 0f, 12);
            g.Hole(P(0, 0.035f, 0.39f), Vector3.UnitZ, 0.011f, Dark);

            // 개머리판: 1등급은 철사, 2등급은 접는 틀, 3등급은 늘리는 받침
            if (AttachedStock(0.058f, -0.062f)) return;
            if (m_Tier < 3)
            {
                float w = tube ? 0.0085f : 0.011f;
                for (int s = -1; s <= 1; s += 2)
                {
                    g.Tube(P(0.0135f * s, 0.052f, -0.05f), P(0.0115f * s, 0.05f, -0.214f), w, w, Steel, 0.5f);
                    if (!tube) g.Tube(P(0.0135f * s, 0.008f, -0.05f), P(0.0115f * s, -0.01f, -0.214f), w * 0.8f, w * 0.8f, Steel, 0.5f);
                }
                if (tube) { g.Tube(P(0, 0.008f, -0.05f), P(0, -0.012f, -0.216f), w, w, Steel, 0.5f); g.Side(0.032f, 0.002f, Steel, 0.6f, 0f, -0.212f, 0.055f, -0.224f, 0.058f, -0.222f, -0.02f, -0.21f, -0.016f); }
                else ButtPad(-0.22f, 0.056f, -0.018f, 0.032f);
            }
            else
            {
                g.Pipe(0, 0.042f, -0.18f, -0.06f, 0.024f, Steel, 0.7f);
                g.Side(0.03f, 0.003f, Poly, 1f, 0f, -0.115f, 0.055f, -0.209f, 0.056f, -0.209f, -0.016f, -0.19f, -0.016f, -0.15f, 0.024f, -0.115f, 0.03f);
                for (int i = 0; i < 4; i++) g.Top(-0.005f, 0.005f, -0.108f + i * 0.011f, -0.103f + i * 0.011f, 0.054f, Dark);
                ButtPad(-0.22f, 0.056f, -0.018f, 0.032f);
            }
        }

        // ── 돌격소총, 소총, 카빈, 지정사수소총 ─────────────────────────────

        void RifleBody()
        {
            bool carbine = Form == GunForm.Carbine, dmr = Form == GunForm.Dmr;
            float hgEnd = carbine ? 0.31f : dmr ? 0.42f : 0.38f, front = Place.MuzzleZ;
            var hand = m_Battle && m_Tier < 3 ? Wood : Poly;
            float uw = m_Battle ? 0.021f : 0.022f;

            // 위 총몸: 비스듬히 깎은 어깨 위에 톱니 받침
            if (m_Battle)
                g.Side(uw * 2f, 0.0035f, Paint, 1f, 0f, -0.055f, 0.03f, -0.055f, 0.05f, -0.044f, 0.0615f, 0.17f, 0.0615f, 0.176f, 0.056f, 0.176f, 0.02f, -0.04f, 0.02f);
            else
                g.Long(-0.054f, 0.176f, 0.003f, Paint, 1f, -uw, 0.029f, uw, 0.029f, uw, 0.0525f, 0.0135f, 0.0655f, -0.0135f, 0.0655f, -uw, 0.0525f);
            g.Rail(m_Battle ? 0.0f : -0.046f, dmr || m_Tier == 3 && !m_Battle ? hgEnd - 0.008f : m_Battle ? 0.15f : 0.172f, 0.075f, 0.0215f, Steel);
            // 뒷면: 눈에서 가장 가까운 마개와 핀
            g.Back(-0.0125f, 0.0125f, 0.034f, 0.056f, m_Battle ? -0.055f : -0.054f, PaintDark);
            g.Back(-0.009f, 0.009f, 0.0372f, 0.0384f, m_Battle ? -0.0554f : -0.0544f, Dark);

            // 아래 총몸과 탄창 물림 통
            g.Side(0.04f, 0.003f, PaintDark, 1f, 0f, -0.054f, 0.0285f, -0.054f, 0.012f, -0.042f, 0f, 0.052f, 0f, 0.058f, -0.021f, 0.063f, -0.024f, 0.117f, -0.027f, 0.121f, -0.022f, 0.124f, -0.002f, 0.15f, 0.008f, 0.158f, 0.0285f);
            for (int s = -1; s <= 1; s += 2)
            {
                if (!m_Battle) g.Mark(s, uw, -0.052f, 0.174f, 0.0284f, 0.0298f, Dark); // 위아래 총몸의 이음새
                g.Mark(s, 0.02f, 0.066f, 0.114f, -0.019f, -0.002f, PaintDark.Shade(0.72f), 0.004f); // 물림 통의 눌린 자리
                for (int i = 0; i < 4; i++) g.Mark(s, 0.0204f, 0.071f + i * 0.0105f, 0.0735f + i * 0.0105f, -0.0165f, -0.0045f, PaintDark.Shade(1.15f));
            }
            Pins(0.02f, -0.045f, 0.021f, 0.146f, 0.019f, 0.016f, 0.009f, 0.04f, 0.011f);
            Scratches(uw, -0.04f, 0.16f, 0.033f, 0.05f, 9);
            PistolGrip(0.002f, m_Battle && m_Tier < 3 ? Wood.Shade(0.85f) : Poly);
            Trigger(0f, Poly);

            // 탄피 구멍과 노리쇠, 열린 먼지 덮개, 장전 손잡이
            Port(uw, 0.042f, 0.104f, 0.038f, 0.0525f);
            if (g.Fine)
            {
                if (!m_Battle) { g.Push(P(uw + 0.0015f, 0.0345f, 0.073f), 0f, 0f, 14f); g.Box(0, -0.0065f, 0, 0.0016f, 0.013f, 0.062f, Steel.Shade(0.85f), 0f); g.Pop(); }
                g.Side(0.005f, 0.001f, Paint, 0f, uw + 0.001f, 0.022f, 0.036f, 0.036f, 0.036f, 0.036f, 0.053f, 0.031f, 0.053f); // 탄피 튕김 턱
                g.Pin(uw - 0.002f, uw + 0.0025f, 0.017f, 0.052f, 0.0095f, Accent);      // 탄창 멈치
                g.Pin(-uw - 0.0015f, uw + 0.0005f, 0.016f, -0.024f, 0.0105f, Steel);    // 조정간
                g.Push(P(-uw - 0.002f, 0.016f, -0.024f), 20f); g.Box(0, 0, 0.007f, 0.003f, 0.005f, 0.02f, Steel, 0f, 0.001f); g.Pop();
                g.Mark(-1, 0.02f, -0.012f, -0.008f, 0.0235f, 0.0265f, new Finish(0xC2362C), 0.001f);
                g.Mark(-1, 0.02f, -0.027f, -0.023f, 0.0235f, 0.0265f, new Finish(0xD8D4C8), 0.001f);
                g.Side(0.003f, 0.0008f, Steel, 0f, -0.0215f, 0.05f, 0.004f, 0.056f, 0.004f, 0.058f, 0.024f, 0.048f, 0.024f); // 노리쇠 멈치
                for (int i = 0; i < 5; i++) g.Mark(-1, uw, -0.004f + i * 0.0075f, 0.0012f + i * 0.0075f, 0.0335f, 0.0375f, PaintDark.Shade(1.5f)); // 새긴 번호
            }
            int hs = m_Battle ? 1 : -1; // 장전 손잡이: 큰 소총은 오른쪽, 나머지는 왼쪽
            g.Mark(hs, uw, m_Battle ? 0.108f : 0.05f, 0.158f, 0.0435f, 0.0485f, Dark, 0.001f);
            g.To(GearPart.Bolt);
            Motion.Travel = 0.055f;
            g.Mark(1, uw + 0.0008f, 0.044f, 0.103f, 0.04f, 0.051f, Bright.Shade(0.72f), 0.002f);
            g.Mark(1, uw + 0.0012f, 0.05f, 0.078f, 0.0447f, 0.0458f, Seam);
            g.Tube(P((uw - 0.002f) * hs, 0.046f, 0.15f), P((uw + 0.013f) * hs, 0.047f, 0.15f), 0.007f, 0.0062f, Steel, 0.4f);
            g.Tube(P((uw + 0.009f) * hs, 0.0468f, 0.15f), P((uw + 0.021f) * hs, 0.0476f, 0.15f), 0.0105f, 0.0095f, m_Tier == 3 ? Accent : Rubber, 0.4f);
            g.To(GearPart.Body);

            // 탄창
            var mag = m_Battle ? Steel.Shade(0.72f) : m_Tier == 2 ? Poly.Shade(0.95f) : Steel.Shade(0.8f);
            if (dmr) Magazine(0.0905f, -0.004f, 0.082f, 0.05f, 0.0275f, 3f, 0f, mag, 0.11f);
            else if (m_Battle) Magazine(0.0905f, -0.004f, m_Tier == 1 ? 0.07f : 0.105f, 0.049f, 0.0275f, 4f, 10f, mag, 0.11f);
            else Magazine(0.0905f, -0.004f, carbine ? 0.115f : 0.13f, 0.046f, 0.0265f, 5f, 27f, mag, 0.11f);

            // 총열 덮개
            if (m_Hand != null) Handguard(0.176f, hgEnd, front - 0.06f);
            else if (m_Battle && m_Tier < 3)
            {
                // 나무 덮개와 그 위의 가스통
                g.Side(0.046f, 0.006f, hand, 1f, 0f, 0.176f, 0.007f, hgEnd - 0.01f, 0.014f, hgEnd, 0.022f, hgEnd, 0.044f, 0.176f, 0.05f);
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) g.Mark(s, 0.023f, 0.215f + i * 0.045f, 0.245f + i * 0.045f, 0.031f, 0.037f, Dark, 0.0028f);
                g.Pipe(0, 0.054f, 0.17f, hgEnd + 0.03f, 0.0165f, Steel, 0.6f);
                g.Box(0, 0.03f, hgEnd + 0.001f, 0.047f, 0.036f, 0.007f, Steel, 0.5f, 0.0015f);
                g.Box(0, 0.03f, 0.179f, 0.048f, 0.046f, 0.007f, Steel, 0.5f, 0.0015f);
                Tape(0.262f, 0.3f, 0.0105f, 0.048f, 0.046f);
            }
            else
            {
                float w = dmr ? 0.0205f : 0.0235f, b = dmr ? 0.0075f : 0.0045f;
                g.Long(0.176f, hgEnd, 0.003f, hand, 1f, -w * 0.6f, b, w * 0.6f, b, w, b + 0.01f, w, 0.049f, 0.0125f, 0.0645f, -0.0125f, 0.0645f, -w, 0.049f, -w, b + 0.01f);
                int n = dmr ? 7 : m_Tier == 1 ? 4 : carbine ? 4 : 5;
                float step = (hgEnd - 0.19f) / n;
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < n; i++)
                    {
                        float a = 0.186f + step * i;
                        float slant = m_Tier == 3 ? 0.006f : 0f;
                        g.Mark(s, w, a, a + step * 0.68f, 0.0365f, 0.0455f, Dark, 0.0035f, slant);
                        g.Mark(s, w, a, a + step * 0.68f, 0.0355f, 0.0365f, hand.Shade(1.7f));
                        if (m_Tier > 1 || dmr) g.Mark(s, w, a, a + step * 0.68f, 0.0205f, 0.0275f, hand.Shade(0.5f), 0.003f, slant);
                        else for (int r = 0; r < 3; r++) g.Mark(s, w, a + step * 0.25f * r, a + step * 0.25f * r + 0.004f, 0.017f, 0.031f, hand.Shade(0.6f)); // 1등급: 세로 골
                    }
                g.Box(0, 0.033f, 0.1775f, w * 2f + 0.002f, 0.05f, 0.006f, Steel, 0.4f, 0.0015f);
                if (m_Tier == 1 && !dmr) Tape(0.305f, 0.335f, b + 0.0005f, 0.06f, w * 2f);
            }

            // 총열, 가스 마디, 총구 마개
            g.Pipe(0, 0.036f, hgEnd - 0.03f, front - 0.03f, dmr ? 0.0215f : m_Battle ? 0.0195f : 0.0175f, Barrel);
            float gb = hgEnd + (m_Battle ? 0.03f : 0.022f);
            g.Side(0.024f, 0.0025f, Steel, 0.6f, 0f, gb - 0.012f, 0.0245f, gb + 0.013f, 0.0245f, gb + 0.013f, 0.046f, gb + 0.006f, 0.062f, gb - 0.012f, 0.062f);
            Pins(0.012f, gb, 0.03f);
            if (dmr && g.Fine)
                for (int i = 0; i < 5; i++) { float t = (i + 0.5f) * MathF.PI / 5f; g.Push(P(0, 0.036f, 0), 0, 0, t * 180f / MathF.PI - 90f); g.Top(-0.0018f, 0.0018f, gb + 0.03f, front - 0.06f, 0.0104f, Dark); g.Pop(); } // 총열의 세로 골
            MuzzleCap(0.036f, front, m_Battle ? 0.05f : 0.04f, 0.0265f);
            if (dmr) FoldedBipod(-0.0015f, 0.355f, 0.11f);

            // 개머리판
            if (AttachedStock(0.06f, -0.054f)) return;
            if (m_Battle && m_Tier < 3)
            {
                g.Side(0.038f, 0.006f, Wood, 1f, 0f, -0.05f, 0.054f, -0.1f, 0.05f, -0.209f, 0.041f, -0.209f, -0.064f, -0.19f, -0.064f, -0.095f, -0.004f, -0.05f, 0.004f);
                ButtPad(-0.22f, 0.041f, -0.064f, 0.038f);
                Tape(-0.15f, -0.12f, -0.026f, 0.0475f, 0.038f);
                Sling(-0.175f, -0.056f);
            }
            else if (carbine || m_Tier < 3 && !dmr)
            {
                // 대롱 위를 앞뒤로 오가는 개머리판
                g.Pipe(0, 0.041f, -0.17f, -0.052f, 0.029f, Steel, 0.8f, 14);
                g.Ring(P(0, 0.041f, -0.0575f), 0.013f, 0.0195f, 0.006f, Steel, 0.3f, 12);
                g.Side(0.034f, 0.004f, Poly, 1f, 0f, -0.1f, 0.059f, -0.208f, 0.0565f, -0.2085f, -0.058f, -0.19f, -0.058f, -0.182f, -0.045f, -0.165f, 0f, -0.12f, 0.016f, -0.1f, 0.022f);
                for (int s = -1; s <= 1; s += 2)
                {
                    g.Mark(s, 0.017f, -0.2f, -0.178f, -0.02f, 0.02f, Dark, 0.005f);
                    g.Mark(s, 0.017f, -0.165f, -0.11f, 0.034f, 0.04f, Poly.Shade(0.6f), 0.002f);
                }
                if (g.Fine) { for (int i = 0; i < 4; i++) g.Top(-0.004f, 0.004f, -0.094f + i * 0.0085f, -0.0905f + i * 0.0085f, 0.0553f, Dark); g.Box(0, 0.015f, -0.135f, 0.012f, 0.008f, 0.03f, Steel, 0f, 0.001f); }
                ButtPad(-0.22f, 0.056f, -0.058f);
                Tape(-0.15f, -0.125f, 0.024f, 0.059f, 0.034f);
            }
            else
            {
                // 잘 다듬은 개머리판: 뼈대만 남긴 몸통과 높이를 맞추는 뺨받침
                g.Box(0, 0.03f, -0.058f, 0.034f, 0.05f, 0.012f, Steel, 0.6f, 0.002f);
                g.Side(0.03f, 0.0035f, Poly, 1f, 0f, -0.06f, 0.05f, -0.208f, 0.044f, -0.208f, 0.024f, -0.06f, 0.024f);
                g.Side(0.024f, 0.003f, Poly, 1f, 0f, -0.06f, 0.014f, -0.06f, -0.002f, -0.1f, -0.012f, -0.185f, -0.058f, -0.208f, -0.058f, -0.208f, -0.036f, -0.19f, -0.036f, -0.105f, 0.004f);
                g.Box(0, -0.004f, -0.2f, 0.028f, 0.08f, 0.018f, Poly, 0.6f, 0.003f);
                g.Box(0, 0.058f, -0.135f, 0.03f, 0.011f, 0.085f, Rubber.Shade(1.4f), 0.6f, 0.0045f);
                g.Box(0, 0.051f, -0.135f, 0.013f, 0.01f, 0.045f, Steel, 0.2f);
                g.Pin(0.013f, 0.0225f, 0.037f, -0.11f, 0.014f, Accent, 0.3f, 12);
                ButtPad(-0.22f, 0.046f, -0.06f);
            }
        }

        /// <summary>총에 본디 달린 총구 마개: 세로로 갈라진 틈이 난 대롱.</summary>
        void MuzzleCap(float y, float z, float len, float dia)
        {
            g.Pipe(0, y, z - len, z, dia, Steel.Shade(0.9f), 0.6f);
            if (!g.Fine) return;
            for (int i = 0; i < 6; i++)
            {
                g.Push(P(0, y, 0), 0, 0, i * 60f);
                g.Top(-0.0022f, 0.0022f, z - len * 0.72f, z - 0.004f, dia * 0.5f * 0.985f, Dark);
                g.Pop();
            }
            g.Hole(P(0, y, z), Vector3.UnitZ, dia * 0.5f, Dark, 12);
        }

        void FoldedBipod(float y, float z, float len)
        {
            g.Box(0, y + 0.001f, z + len * 0.5f - 0.004f, 0.03f, 0.012f, 0.018f, Steel, 0.4f, 0.0015f);
            for (int s = -1; s <= 1; s += 2)
            {
                g.Tube(P(0.0105f * s, y, z + len * 0.5f), P(0.0115f * s, y - 0.003f, z - len * 0.5f), 0.0075f, 0.0075f, Steel, 0.4f);
                g.Tube(P(0.0115f * s, y - 0.003f, z - len * 0.5f), P(0.0115f * s, y - 0.003f, z - len * 0.5f - 0.012f), 0.0105f, 0.009f, Rubber, 0.3f);
            }
        }

        /// <summary>멜빵을 거는 고리.</summary>
        void Sling(float z, float y)
        {
            if (!g.Fine) return;
            g.Push(P(0, y, z), 0, 90f);
            g.Ring(Vector3.Zero, 0.0055f, 0.0078f, 0.003f, Steel, 0f, 10);
            g.Pop();
        }

        /// <summary>부착물 총열 덮개: 사방에 받침이 난 여덟모 대롱. 자리 수가 많을수록 길다.</summary>
        void Handguard(float z0, float z1, float limit)
        {
            float len = (z1 - z0) * (m_Hand.RailSlots <= 2 ? 0.72f : m_Hand.RailSlots == 3 ? 1f : 1.28f);
            float end = MathF.Min(limit, z0 + len), y = Place.MuzzleY, w = 0.0225f;
            float top = Long && Form != GunForm.Shotgun && Form != GunForm.Bolt ? MathF.Min(Place.OpticY - 0.0095f, y + 0.029f) : y + 0.022f, bot = Form == GunForm.Bolt ? y - 0.045f : y - 0.028f;
            var f = new Finish(0x3C3D40, 0.4f, 0.55f);
            g.Long(z0, end, 0.0025f, f, 1f, -w * 0.55f, bot, w * 0.55f, bot, w, bot + 0.01f, w, top - 0.012f, 0.012f, top, -0.012f, top, -w, top - 0.012f, -w, bot + 0.01f);
            int n = Math.Max(2, (int)((end - z0) / 0.032f));
            float step = (end - z0 - 0.012f) / n;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < n; i++) g.Mark(s, w, z0 + 0.008f + step * i, z0 + 0.008f + step * (i + 0.72f), y - 0.0045f, y + 0.0045f, Dark, 0.0035f);
                g.Screw(s, w, y - 0.012f, z0 + 0.008f, 0.006f, Bright);
            }
            g.Rail(z0 + 0.004f, end - 0.004f, top + 0.0085f, 0.02f, f);
        }

        // ── 산탄총 ─────────────────────────────

        void ShotgunBody()
        {
            bool auto = m_Auto; // 펌프질 없이 쏘는 총
            var stock = auto ? Poly : Wood;
            // 기관부: 둥글린 등과 아래의 넣는 구멍
            g.Side(0.043f, 0.006f, Paint, 1f, 0f, -0.026f, 0.002f, -0.026f, 0.05f, -0.01f, 0.0645f, 0.13f, 0.0675f, 0.142f, 0.062f, 0.142f, 0.008f, 0.13f, 0f);
            Port(0.0215f, 0.04f, 0.104f, 0.033f, 0.052f);
            g.Mark(1, 0.0215f, -0.02f, 0.03f, 0.012f, 0.0135f, Seam);
            g.Mark(-1, 0.0215f, -0.02f, 0.13f, 0.012f, 0.0135f, Seam);
            Pins(0.0215f, 0.004f, 0.012f, 0.05f, 0.01f);
            Scratches(0.0215f, -0.01f, 0.13f, 0.02f, 0.06f, 9);
            if (g.Fine) g.Quad(P(-0.013f, -0.0006f, 0.066f), P(0.013f, -0.0006f, 0.066f), P(0.013f, -0.0006f, 0.128f), P(-0.013f, -0.0006f, 0.128f), -Vector3.UnitY, Dark);
            g.To(GearPart.Bolt);
            Motion.Travel = 0.052f;
            g.Mark(1, 0.0223f, 0.042f, 0.103f, 0.035f, 0.05f, Bright.Shade(0.72f), 0.002f);
            if (auto) g.Tube(P(0.02f, 0.043f, 0.092f), P(0.038f, 0.044f, 0.092f), 0.0075f, 0.0095f, Accent, 0.4f);
            g.To(GearPart.Body);
            Trigger(0.002f, Steel);

            // 총열과 그 위의 환기 등줄기, 아래 대롱 탄창
            g.Pipe(0, 0.054f, 0.135f, 0.6f, 0.0275f, Barrel, 1f, g.Fine ? 16 : 0);
            g.Hole(P(0, 0.054f, 0.6f), Vector3.UnitZ, 0.021f, Dark, 14);
            g.Box(0, 0.0715f, 0.365f, 0.0085f, 0.0025f, 0.45f, Steel, 0.2f);
            for (int i = 0; i < 8 && g.Fine; i++) g.Box(0, 0.0685f, 0.16f + i * 0.058f, 0.005f, 0.005f, 0.01f, Steel, 0f);
            float mag = m_Mag != null ? 0.57f : auto ? 0.55f : m_Tier == 2 ? 0.5f : 0.44f;
            g.Pipe(0, 0.022f, 0.13f, mag, 0.0245f, Steel, 0.8f);
            g.Pipe(0, 0.022f, mag - 0.004f, mag + 0.014f, 0.0275f, m_Tier == 3 ? Accent : Steel.Shade(1.15f), 0.5f);
            for (int i = 0; i < 6 && g.Fine; i++) { g.Push(P(0, 0.022f, 0), 0, 0, i * 60f); g.Top(-0.002f, 0.002f, mag, mag + 0.011f, 0.0135f, Dark); g.Pop(); }
            g.Side(0.012f, 0.001f, Steel, 0.4f, 0f, mag - 0.03f, 0.014f, mag - 0.018f, 0.014f, mag - 0.018f, 0.062f, mag - 0.03f, 0.062f);

            // 앞손잡이: 펌프식은 움직이는 부분
            if (!auto) { g.To(GearPart.Action); Motion.ActionTravel = 0.062f; }
            if (m_Hand != null)
            {
                var f = new Finish(0x3C3D40, 0.4f, 0.55f);
                float len = 0.1f + 0.022f * m_Hand.RailSlots, a = 0.29f - len * 0.5f, b = a + len;
                g.Long(a, b, 0.003f, f, 1f, -0.014f, -0.001f, 0.014f, -0.001f, 0.0235f, 0.008f, 0.0235f, 0.034f, 0.018f, 0.041f, -0.018f, 0.041f, -0.0235f, 0.034f, -0.0235f, 0.008f);
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) g.Mark(s, 0.0235f, a + 0.01f + i * (len - 0.02f) / 5f, a + 0.02f + i * (len - 0.02f) / 5f, 0.012f, 0.03f, Dark, 0.002f);
            }
            else
            {
                g.Side(0.047f, 0.007f, stock, 1f, 0f, 0.222f, 0.006f, 0.232f, 0.0005f, 0.345f, 0.0005f, 0.357f, 0.008f, 0.357f, 0.036f, 0.345f, 0.0425f, 0.232f, 0.0425f, 0.222f, 0.036f);
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 8; i++) g.Mark(s, 0.0235f, 0.24f + i * 0.0132f, 0.2445f + i * 0.0132f, 0.009f, 0.034f, stock.Shade(0.5f), 0.0015f);
            }
            if (!auto) for (int s = -1; s <= 1; s += 2) g.Box(0.0135f * s, 0.026f, 0.18f, 0.004f, 0.008f, 0.1f, Bright.Shade(0.75f), 0.2f); // 펌프와 노리쇠를 잇는 막대
            g.To(GearPart.Body);

            // 왼쪽 옆면의 예비 탄 꽂이 (2·3등급)
            if (m_Tier > 1)
            {
                g.Box(-0.0235f, 0.034f, 0.055f, 0.005f, 0.018f, 0.1f, Rubber.Shade(1.3f), 0.3f, 0.001f);
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.019f + i * 0.024f;
                    g.Tube(P(-0.0355f, 0.02f, z), P(-0.0355f, 0.058f, z), 0.0185f, 0.0185f, Shell, 0.3f, g.Fine ? 10 : 5);
                    g.Tube(P(-0.0355f, 0.012f, z), P(-0.0355f, 0.021f, z), 0.0205f, 0.02f, Brass, 0.2f, g.Fine ? 10 : 5);
                }
            }

            // 재장전할 때 아래에서 밀어 넣는 탄
            g.To(GearPart.Mag);
            Motion.Loose = true; Motion.LooseFrom = new Vector3(0.012f, -0.075f, -0.02f);
            g.Pipe(0, 0.006f, 0.078f, 0.118f, 0.019f, Shell, 0.3f, g.Fine ? 12 : 6);
            g.Pipe(0, 0.006f, 0.067f, 0.079f, 0.0205f, Brass, 0.3f, g.Fine ? 12 : 6);
            g.To(GearPart.Body);

            // 개머리판
            if (m_Grip != null || auto) PistolGrip(0.006f, Poly);
            if (AttachedStock(0.048f, -0.024f)) return;
            if (m_Grip != null || auto)
                g.Side(0.038f, 0.006f, stock, 1f, 0f, -0.024f, 0.044f, -0.1f, 0.038f, -0.229f, 0.03f, -0.229f, -0.084f, -0.205f, -0.084f, -0.1f, -0.012f, -0.024f, 0.002f);
            else
                g.Side(0.039f, 0.007f, stock, 1f, 0f, -0.024f, 0.045f, -0.05f, 0.033f, -0.09f, 0.036f, -0.229f, 0.029f, -0.229f, -0.084f, -0.21f, -0.084f, -0.1f, -0.03f, -0.066f, -0.031f, -0.045f, -0.021f, -0.03f, -0.003f, -0.024f, -0.001f);
            for (int s = -1; s <= 1 && m_Tier == 2; s += 2) g.Mark(s, 0.0195f, -0.082f, -0.04f, -0.008f, 0.022f, new Finish(stock.Color * 0.62f, 0f, 0f, 0f, 1f), 0.005f, 0.008f); // 그물 무늬를 새긴 목
            ButtPad(-0.241f, 0.029f, -0.084f, 0.04f);
            Tape(-0.15f, -0.105f, -0.045f, 0.034f, 0.039f);
            Sling(-0.19f, -0.076f);
        }

        // ── 저격소총 (볼트액션) ─────────────────────────────

        void BoltBody()
        {
            bool fine3 = m_Tier == 3;
            // 통나무 하나로 깎은 총몸. 덮개나 개머리판을 갈아 끼우면 그 앞뒤를 잘라 낸다
            bool cutBack = m_Stock != null, cutFront = m_Hand != null;
            var body = new List<float>();
            if (cutFront) body.AddRange(new[] { 0.16f, 0.009f, 0.16f, 0.0475f });
            else body.AddRange(new[] { 0.37f, 0.02f, 0.37f, 0.041f, 0.355f, 0.0475f, 0.155f, 0.0475f });
            body.AddRange(new[] { -0.02f, 0.0475f, -0.05f, 0.036f });
            if (cutBack) body.AddRange(new[] { -0.05f, -0.006f, -0.036f, -0.006f });
            else body.AddRange(new[] { -0.085f, 0.034f, -0.105f, 0.044f, -0.229f, 0.034f, -0.229f, -0.088f, -0.2f, -0.088f, -0.115f, -0.036f, -0.085f, -0.0375f, -0.058f, -0.034f, -0.036f, -0.014f });
            body.AddRange(new[] { -0.028f, 0.002f, 0.06f, 0.002f });
            if (!cutFront) body.AddRange(new[] { 0.18f, 0.009f });
            g.Side(0.04f, 0.006f, Wood, 1f, 0f, body.ToArray());
            var net = new Finish(Wood.Color * 0.6f, 0f, 0f, 0f, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                // 손이 닿는 자리의 그물 무늬와 앞쪽의 멈춤 나사
                if (!cutBack) g.Mark(s, 0.02f, -0.078f, -0.04f, -0.016f, 0.022f, net, 0.006f, 0.008f);
                if (!cutFront) g.Mark(s, 0.02f, 0.195f, 0.3f, 0.018f, 0.036f, net, 0.007f);
                g.Screw(s, 0.02f, 0.028f, 0.125f, 0.0075f, Steel);
                g.Mark(s, 0.02f, -0.014f, 0.14f, 0.0455f, 0.047f, Dark);
                if (m_Tier == 2 && !cutBack) g.Mark(s, 0.02f, -0.19f, -0.13f, -0.006f, -0.003f, Wood.Shade(1.5f));
            }
            if (cutFront) Handguard(0.16f, 0.35f, 0.5f);
            else g.Box(0, 0.031f, 0.3705f, 0.041f, 0.03f, 0.005f, fine3 ? new Finish(0x1F1B19, 0.5f) : Steel, 0.4f, 0.002f);
            Trigger(0.003f, Steel);
            g.Side(0.022f, 0.001f, Steel, 0.3f, 0f, 0.056f, -0.0005f, 0.12f, 0.0025f, 0.12f, 0.006f, 0.056f, 0.006f); // 바닥 뚜껑
            if (m_Grip != null || cutBack) PistolGrip(0.006f, Poly);
            if (!cutFront) Scratches(0.02f, 0.14f, 0.35f, 0.012f, 0.044f, 5);

            // 둥근 기관부. 위가 열려 있어 노리쇠가 보인다
            g.Pipe(0, 0.056f, 0.09f, 0.15f, 0.034f, Steel, 0.8f, g.Fine ? 16 : 0);
            g.Pipe(0, 0.056f, -0.038f, 0.022f, 0.034f, Steel, 0.8f, g.Fine ? 16 : 0);
            g.Box(-0.0125f, 0.052f, 0.056f, 0.009f, 0.022f, 0.07f, Steel, 0.3f, 0.002f);
            g.Box(0.0125f, 0.047f, 0.056f, 0.009f, 0.012f, 0.07f, Steel, 0.3f, 0.002f);
            g.Box(0, 0.046f, 0.056f, 0.02f, 0.004f, 0.07f, Dark, 0f);
            if (m_Tier > 1) { g.Rail(-0.034f, 0.018f, 0.0765f, 0.019f, Steel); g.Rail(0.094f, 0.146f, 0.0765f, 0.019f, Steel); }

            // 노리쇠: 손잡이를 들어 돌리고 뒤로 당긴다
            g.To(GearPart.Bolt);
            Motion.Travel = 0.072f;
            Motion.BoltRoll = 62f; Motion.BoltAxis = new Vector3(0, 0.056f, 0);
            g.Pipe(0, 0.056f, -0.032f, 0.0915f, 0.0195f, Bright, 0.4f, g.Fine ? 14 : 0);
            g.Pipe(0, 0.056f, -0.058f, -0.036f, 0.0265f, Steel, 0.6f, g.Fine ? 14 : 0);
            g.Pipe(0, 0.056f, -0.064f, -0.056f, 0.011f, m_Tier == 3 ? Accent : Bright, 0.2f);
            g.Tube(P(0.008f, 0.053f, -0.03f), P(0.045f, 0.039f, -0.038f), 0.0085f, 0.0075f, Bright, 0.4f);
            g.Tube(P(0.042f, 0.04f, -0.0373f), P(0.0605f, 0.033f, -0.041f), 0.0125f, 0.0165f, m_Tier == 3 ? Accent : Steel, 0.5f);
            for (int i = 0; i < 3 && g.Fine; i++) { g.Push(P(0, 0.056f, 0), 0, 0, -35f + i * 35f); g.Top(-0.0011f, 0.0011f, 0f, 0.085f, 0.0094f, Seam); g.Pop(); }
            g.To(GearPart.Body);

            // 길고 끝으로 갈수록 가는 총열
            g.Tube(P(0, 0.056f, 0.14f), P(0, 0.056f, 0.22f), 0.029f, 0.0225f, Barrel);
            g.Tube(P(0, 0.056f, 0.22f), P(0, 0.056f, 0.668f), 0.0225f, 0.0185f, Barrel);
            g.Pipe(0, 0.056f, 0.655f, 0.68f, 0.0225f, Steel, 0.6f);
            g.Hole(P(0, 0.056f, 0.68f), Vector3.UnitZ, 0.01f, Dark, 10);
            if (fine3 && g.Fine) for (int i = 0; i < 5; i++) { g.Push(P(0, 0.056f, 0), 0, 0, -72f + i * 36f); g.Top(-0.0016f, 0.0016f, 0.25f, 0.6f, 0.0102f, Dark); g.Pop(); }

            // 상자 탄창을 달았으면 아래로 나오고, 아니면 위에서 한 발씩 넣는 탄만 움직인다
            if (m_Mag != null)
            {
                g.Box(0, -0.028f, 0.088f, 0.027f, m_Mag.MagazineMul < 1f ? 0.05f : 0.075f, 0.055f, Steel.Shade(0.75f), 0.8f, 0.003f);
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) g.Mark(s, 0.0135f, 0.069f + i * 0.014f, 0.072f + i * 0.014f, -0.045f, -0.004f, Dark);
            }
            g.To(GearPart.Mag);
            Motion.Loose = true; Motion.LooseFrom = new Vector3(0.02f, 0.07f, -0.03f);
            g.Pipe(0, 0.0525f, 0.03f, 0.068f, 0.0115f, Brass, 0.3f, g.Fine ? 10 : 6);
            g.Tube(P(0, 0.0525f, 0.068f), P(0, 0.0525f, 0.088f), 0.0085f, 0.002f, new Finish(0xB0683C, 0.8f, 0.9f), 0.2f, g.Fine ? 10 : 6);
            g.To(GearPart.Body);

            if (!cutFront) Sling(0.31f, 0.01f);
            if (AttachedStock(0.04f, -0.05f)) return;
            if (fine3) g.Box(0, 0.0435f, -0.15f, 0.032f, 0.014f, 0.075f, new Finish(0x3A2A1E, 0.1f, 0f, 0f, 0.6f), 0.6f, 0.0055f); // 뺨받침
            ButtPad(-0.241f, 0.033f, -0.088f, 0.041f);
            Tape(-0.195f, -0.165f, -0.075f, 0.0395f, 0.04f);
            Sling(-0.19f, -0.088f);
        }

        // ── 경기관총 ─────────────────────────────

        void LmgBody()
        {
            // 상자 몸통
            g.Side(0.052f, 0.003f, Paint, 1f, 0f, -0.06f, 0.006f, -0.06f, 0.062f, -0.052f, 0.073f, 0.18f, 0.073f, 0.18f, 0.008f, 0.17f, -0.004f, -0.05f, -0.004f);
            for (int s = -1; s <= 1; s += 2)
            {
                g.Mark(s, 0.026f, -0.05f, 0.172f, 0.0185f, 0.0205f, PaintDark.Shade(0.6f));
                for (int i = 0; i < 6; i++) g.Pin(0.025f * s, 0.0274f * s, i % 2 == 0 ? 0.01f : 0.064f, -0.045f + i * 0.04f, 0.0065f, Steel.Shade(1.2f), 0f, 6); // 못머리
            }
            Port(0.026f, 0.052f, 0.11f, 0.026f, 0.044f);
            g.Mark(1, 0.026f, -0.03f, 0.165f, 0.0505f, 0.0555f, Dark);
            g.Back(-0.018f, 0.018f, 0.012f, 0.06f, -0.06f, PaintDark);
            g.Back(-0.011f, 0.011f, 0.022f, 0.048f, -0.0604f, Seam);
            Scratches(0.026f, -0.04f, 0.16f, 0.024f, 0.06f, 11);
            g.To(GearPart.Bolt);
            Motion.Travel = 0.06f;
            g.Mark(1, 0.0268f, 0.054f, 0.108f, 0.0285f, 0.042f, Bright.Shade(0.72f), 0.002f);
            g.Tube(P(0.024f, 0.053f, 0.15f), P(0.047f, 0.053f, 0.15f), 0.008f, 0.0095f, m_Tier == 3 ? Accent : Steel, 0.4f);
            g.To(GearPart.Body);
            PistolGrip(0f, Poly);
            Trigger(0f, Steel);

            // 여닫는 윗덮개와 그 아래 먹임 판
            g.Box(0, 0.0735f, 0.075f, 0.046f, 0.004f, 0.11f, Dark, 0f);
            g.To(GearPart.Action);
            Motion.Lid = 68f; Motion.LidAxis = new Vector3(0, 0.076f, 0.155f);
            g.Side(0.048f, 0.003f, PaintDark, 0.8f, 0f, -0.038f, 0.0745f, -0.03f, 0.0825f, -0.015f, 0.084f, 0.15f, 0.084f, 0.16f, 0.0745f);
            g.Rail(-0.018f, 0.13f, 0.089f, 0.021f, Steel, 0.2f);
            for (int s = -1; s <= 1; s += 2) g.Mark(s, 0.024f, 0.0f, 0.12f, 0.0765f, 0.081f, PaintDark.Shade(0.6f), 0.002f);
            g.Box(0, 0.079f, -0.041f, 0.018f, 0.005f, 0.008f, Steel, 0.2f, 0.001f);
            g.To(GearPart.Body);

            // 구멍 뚫린 총열 덮개, 굵은 총열, 가스통
            if (m_Hand != null) Handguard(0.18f, 0.34f, 0.44f);
            else
            {
                var f = m_Tier == 1 ? Wood.Shade(0.8f) : Poly;
                g.Long(0.18f, 0.34f, 0.0035f, f, 1f, -0.014f, 0.007f, 0.014f, 0.007f, 0.0245f, 0.016f, 0.0245f, 0.05f, 0.017f, 0.0605f, -0.017f, 0.0605f, -0.0245f, 0.05f, -0.0245f, 0.016f);
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++) { g.Mark(s, 0.0245f, 0.188f + i * 0.03f, 0.209f + i * 0.03f, 0.038f, 0.0475f, Dark, 0.004f); g.Mark(s, 0.0245f, 0.188f + i * 0.03f, 0.209f + i * 0.03f, 0.021f, 0.0305f, f.Shade(0.6f), 0.004f); }
            }
            g.Pipe(0, 0.038f, 0.33f, 0.62f, 0.0265f, Barrel, 1f, g.Fine ? 16 : 0);
            int rings = g.Fine ? 9 : 0;
            for (int i = 0; i < rings; i++) g.Ring(P(0, 0.038f, 0.36f + i * 0.0125f), 0.013f, 0.0168f, 0.0055f, Barrel.Shade(1.15f), 0f, 14); // 열을 식히는 깃
            g.Tube(P(0, 0.038f, 0.595f), P(0, 0.038f, 0.64f), 0.029f, 0.037f, Steel, 0.7f);
            g.Hole(P(0, 0.038f, 0.64f), Vector3.UnitZ, 0.024f, Dark, 12);
            g.Pipe(0, 0.0125f, 0.33f, 0.5f, 0.0165f, Steel, 0.5f);
            g.Side(0.016f, 0.0015f, Steel, 0.4f, 0f, 0.482f, 0.008f, 0.504f, 0.008f, 0.504f, 0.05f, 0.482f, 0.05f);
            FoldedBipod(0.006f, 0.44f, 0.15f);
            // 운반 손잡이: 왼쪽으로 눕혀 둔다
            g.Tube(P(0, 0.058f, 0.315f), P(-0.034f, 0.0755f, 0.315f), 0.008f, 0.008f, Steel, 0.4f);
            g.Tube(P(-0.034f, 0.0755f, 0.262f), P(-0.034f, 0.0755f, 0.345f), 0.0165f, 0.0165f, m_Tier == 1 ? Wood : Rubber, 0.5f);

            // 탄통과 왼쪽으로 물려 들어가는 탄띠
            g.To(GearPart.Mag);
            float mh = m_Mag == null ? 0.088f : m_Mag.MagazineMul < 1f ? 0.072f : m_Mag.MagazineMul >= 1.9f ? 0.135f : 0.115f;
            Motion.MagDrop = mh + 0.05f;
            var can = new Finish(Vector3.Lerp(Paint.Color, Finish.Hex(0x565A3C), 0.7f), 0.15f, m_Mag == null ? 0.25f : 0f);
            g.Box(-0.012f, -0.007f - mh * 0.5f, 0.09f, 0.066f, mh, 0.085f, can, 1f, 0.004f);
            g.Box(-0.012f, -0.0095f, 0.09f, 0.07f, 0.009f, 0.089f, can.Shade(0.8f), 0.4f, 0.002f);
            for (int s = -1; s <= 1; s += 2) g.Mark(s, s > 0 ? 0.021f : 0.045f, 0.058f, 0.122f, -mh + 0.008f, -0.026f, can.Shade(0.72f), 0.006f);
            g.Mark(-1, 0.0454f, 0.07f, 0.11f, -0.05f, -0.043f, new Finish(0xD0C070));
            int rounds = g.Fine ? 7 : 3;
            for (int i = 0; i < rounds; i++)
            {
                // 탄통 왼쪽 위에서 나와 먹임 판으로 휘어 들어간다
                float t = i / (float)(rounds - 1), a = t * MathF.PI * 0.5f;
                float x = -0.0385f + 0.0195f * MathF.Max(0f, t - 0.45f) / 0.55f - 0.006f * MathF.Sin(t * MathF.PI), y = -0.002f + 0.0755f * MathF.Sin(a);
                g.Pipe(x, y, 0.06f, 0.095f, 0.0108f, Brass, 0.3f, g.Fine ? 8 : 5);
                if (g.Fine) g.Tube(P(x, y, 0.095f), P(x, y, 0.115f), 0.008f, 0.002f, new Finish(0xB0683C, 0.8f, 0.9f), 0.2f, 8);
                g.Box(x, y, 0.072f, 0.0125f, 0.0125f, 0.008f, Steel.Shade(0.8f), 0f);
            }
            g.To(GearPart.Body);

            // 개머리판
            if (AttachedStock(0.062f, -0.058f)) return;
            var st = m_Tier == 1 ? Wood : Poly;
            g.Side(0.038f, 0.005f, st, 1f, 0f, -0.056f, 0.056f, -0.1f, 0.06f, -0.209f, 0.056f, -0.209f, -0.05f, -0.185f, -0.05f, -0.11f, -0.008f, -0.056f, 0.006f);
            for (int s = -1; s <= 1; s += 2) { if (m_Tier > 1) g.Mark(s, 0.019f, -0.195f, -0.13f, 0.008f, 0.034f, Dark, 0.007f, 0.006f); g.Screw(s, 0.019f, 0.03f, -0.075f, 0.008f, Steel); }
            g.Box(0, 0.0605f, -0.19f, 0.03f, 0.004f, 0.035f, Steel, 0.3f, 0.001f);
            ButtPad(-0.22f, 0.055f, -0.05f, 0.04f);
        }
    }
}
