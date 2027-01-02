using System;
using System.Numerics;
using Dollcov.Core.Progress;

namespace Dollcov.Core.Nature
{
    /// <summary>
    /// 머리 위의 줄과 거기 걸린 것의 모양 (세계 좌표). 자리는 <see cref="OverheadRules"/> 가 정한다.
    /// 먼저 멈춘 모습으로 만든 뒤, 두 끝을 이은 곧은 줄에서 처진 깊이만큼 함께 흔들리게 한다: 줄과 걸린 것이 떨어지지 않는다.
    /// </summary>
    public static class OverheadShapes
    {
        /// <summary>줄의 반지름과 천 한 장의 가장 넓은 너비 (m).</summary>
        public const float Rope = 0.016f, Widest = 0.85f;

        static Vector3 C(float r, float g, float b) => new Vector3(r, g, b);
        static readonly Vector3 s_Black = C(0.1f, 0.1f, 0.11f), s_Hemp = C(0.56f, 0.48f, 0.35f), s_Linen = C(0.82f, 0.79f, 0.72f), s_Steel = C(0.4f, 0.41f, 0.42f), s_Rust = C(0.48f, 0.27f, 0.17f), s_Ice = C(0.8f, 0.89f, 0.94f);
        static readonly Vector3[] s_Dye = { C(0.62f, 0.36f, 0.38f), C(0.36f, 0.48f, 0.6f), C(0.66f, 0.58f, 0.36f), C(0.42f, 0.5f, 0.42f), C(0.82f, 0.79f, 0.72f), C(0.7f, 0.68f, 0.66f) };
        static readonly Vector3[] s_Paint = { C(0.66f, 0.26f, 0.22f), C(0.26f, 0.43f, 0.54f), C(0.74f, 0.6f, 0.26f), C(0.32f, 0.48f, 0.35f), C(0.84f, 0.79f, 0.68f) };
        static readonly Vector3[] s_Faded = { C(0.78f, 0.68f, 0.6f), C(0.62f, 0.7f, 0.68f), C(0.82f, 0.78f, 0.66f) };

        /// <summary>줄 하나를 그물에 더한다. lit 을 주면 켜질 수 있는 전구와 등잔의 가운데를 담는다 (깨지거나 꺼진 것은 뺀다).</summary>
        public static void Draw(StirMesh m, OverheadLine l, System.Collections.Generic.List<Vector3> lit = null) => new Pen(m, l, lit).Draw();

        sealed class Pen
        {
            readonly StirMesh m;
            readonly OverheadLine l;
            readonly Random r;
            readonly float len;
            readonly Vector3 along, face;
            readonly System.Collections.Generic.List<Vector3> lit;

            public Pen(StirMesh mesh, OverheadLine line, System.Collections.Generic.List<Vector3> lamps)
            {
                lit = lamps;
                m = mesh; l = line; r = new Random(line.Seed); len = line.Length;
                along = StirMesh.Unit(new Vector3(line.B.X - line.A.X, 0f, line.B.Z - line.A.Z));
                face = new Vector3(-along.Z, 0f, along.X);
            }

            float R(float a, float b) => a + (b - a) * (float)r.NextDouble();
            Vector3 Of(Vector3[] s) => s[r.Next(s.Length)] * R(0.9f, 1.05f);

            public void Draw()
            {
                Ends();
                int from = m.V.Count;
                switch (l.Kind)
                {
                    case OverheadKind.Wire: Line(Rope, s_Black, 1f); Line(Rope * 0.9f, s_Black * 1.3f, R(0.35f, 0.7f), 0.07f); if (l.Seed % 3 == 0) Coil(); break;
                    case OverheadKind.Laundry: Line(Rope, s_Linen * 0.85f, 1f); Laundry(); break;
                    case OverheadKind.Banner: Line(Rope, s_Black, 1f); Banners(); break;
                    case OverheadKind.Bunting: Line(Rope, s_Linen * 0.8f, 1f); Row(0.34f, 0.02f, Pennant); break;
                    case OverheadKind.Lamps: Line(Rope, s_Black, 1f); Row(1.05f, 0.12f, Bulb); break;
                    case OverheadKind.Cables: Cables(); break;
                    case OverheadKind.Pipe: Pipe(); return;   // 관은 흔들리지 않는다
                    case OverheadKind.Sign: Line(Rope, s_Steel, 1f); Line(Rope, s_Black, 0.55f, -0.06f); Row(R(2f, 2.8f), 0.34f, Plate); break;
                    case OverheadKind.Herbs: Line(Rope, s_Hemp, 1f); Row(0.46f, 0.14f, Herbs); break;
                    case OverheadKind.Tools: Line(Rope, s_Hemp * 0.9f, 1f); Row(0.95f, 0.22f, Tool); break;
                    case OverheadKind.Drape: Line(Rope, s_Linen * 0.75f, 1f); Row(R(1f, 1.35f), Widest * 0.5f, Drape); break;
                    case OverheadKind.IceWire: Line(Rope, s_Black, 1f); Ice(); break;
                    case OverheadKind.FlagRow: Line(Rope, s_Linen * 0.9f, 1f); Row(0.68f, 0.15f, Flag); break;
                    case OverheadKind.Net: Line(Rope, s_Hemp * 0.75f, 1f); Row(1.15f, 0.42f, Net); break;
                    case OverheadKind.Lantern: Line(Rope, s_Hemp * 0.6f, 1f); Row(1.7f, 0.12f, Lantern); break;
                    case OverheadKind.Moss: Line(Rope * 1.2f, C(0.3f, 0.32f, 0.2f), 1f); Row(0.3f, 0.09f, Moss); break;
                }
                Swing(from);
            }

            /// <summary>곧은 줄에서 처진 깊이만큼 줄을 축으로 흔들리게 한다.</summary>
            void Swing(int from)
            {
                float flat = Vector3.Dot(l.B - l.A, along), phase = l.Seed % 628 * 0.01f;
                for (int i = from; i < m.V.Count; i++)
                {
                    var v = m.V[i];
                    float t = Math.Clamp(Vector3.Dot(v - l.A, along) / flat, 0f, 1f), deep = MathF.Max(0f, l.Chord(t).Y - v.Y);
                    m.Move[i] = new Vector4((int)Stir.Hang, deep, phase, 0.6f);
                    m.Axis[i] = face;
                }
            }

            // ── 줄과 끝 ───────────────────────────

            void Line(float thick, Vector3 tone, float sag, float off = 0f)
            {
                int n = Math.Clamp((int)(len / 0.9f), 6, 14), at = m.V.Count;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    var c = l.Chord(t) - Vector3.UnitY * (l.Drop(t) * sag) + face * (off * MathF.Min(1f, MathF.Min(t, 1f - t) * 8f));
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * MathF.PI * 2f / 3f + MathF.PI * 0.5f;
                        var d = face * MathF.Cos(a) + Vector3.UnitY * MathF.Sin(a);
                        m.Vert(c + d * thick, d, tone);
                    }
                }
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = at + i * 3 + k, b = at + i * 3 + (k + 1) % 3;
                        m.Face(a, b, b + 3, m.N[a] + m.N[b]); m.Face(a, b + 3, a + 3, m.N[a] + m.N[b]);
                    }
            }

            void Ends()
            {
                End(l.A, l.EndA, along); End(l.B, l.EndB, -along);
            }

            void End(Vector3 p, OverheadEnd end, Vector3 inward)
            {
                if (end == OverheadEnd.Wall)
                {
                    // 벽에 박은 고리와 받침쇠. 벽은 지도의 축에 나란하다
                    var into = MathF.Abs(inward.X) > MathF.Abs(inward.Z) ? new Vector3(MathF.Sign(inward.X), 0f, 0f) : new Vector3(0f, 0f, MathF.Sign(inward.Z));
                    m.Rod(p - into * 0.05f, p + into * 0.03f, 0.02f, s_Steel * 0.8f, 4);
                    m.Rod(p - into * 0.035f - Vector3.UnitY * 0.07f, p - into * 0.035f + Vector3.UnitY * 0.07f, 0.03f, s_Steel, 4);
                }
                else
                {
                    var tone = l.Kind == OverheadKind.Wire || l.Kind == OverheadKind.Cables || l.Kind == OverheadKind.IceWire ? s_Steel : s_Hemp * 0.85f;
                    m.Rod(p - Vector3.UnitY * 0.05f, p + Vector3.UnitY * 0.05f, end == OverheadEnd.Tree ? 0.26f : 0.17f, tone, 7);
                }
            }

            /// <summary>빈칸을 건너뛰며 줄을 따라 하나씩 건다. half 는 걸린 것의 반너비.</summary>
            void Row(float step, float half, Action<float, int> hang)
            {
                int n = Math.Max(1, (int)((len - 0.9f) / step));
                for (int i = 0; i < n; i++)
                {
                    float t = (0.45f + (len - 0.9f) * (i + 0.5f) / n) / len;
                    if (l.Free(t - half / len, t + half / len)) hang(t, i);
                }
            }

            /// <summary>t 에서 밑단이 머리에 닿지 않는 길이.</summary>
            float Fit(float t, float want) => MathF.Min(want, l.At(t).Y - OverheadRules.HemLow);

            void Cloth(float t, float wide, float high, int nx, int ny, Func<float, float, Vector3> tone, Func<float, float> foot = null)
            {
                float h = MathF.Min(wide, Widest) * 0.5f / len;
                high = MathF.Min(Fit(t - h, high), Fit(t + h, high));   // 기울어진 줄에서는 낮은 쪽에 맞춘다
                if (high < 0.08f) return;
                m.Hang(l.At(t - h), l.At(t + h), face, high, nx, ny, tone, 0f, 1f, foot);
            }

            // ── 걸린 것 ───────────────────────────

            void Laundry()
            {
                for (float s = R(0.5f, 1f); s < len - 0.6f;)
                {
                    int kind = r.Next(5);
                    float wide = kind == 0 ? R(0.7f, Widest) : kind == 1 ? 0.56f : kind == 4 ? 0.22f : R(0.36f, 0.5f);
                    float t = (s + wide * 0.5f) / len;
                    var dye = Of(s_Dye);
                    if (s + wide < len - 0.5f && l.Free(s / len, (s + wide) / len))
                    {
                        if (kind == 0) Cloth(t, wide, 0.66f, 4, 3, (u, w) => dye * (w > 0.7f ? 0.88f : 1f));
                        else if (kind == 1) Cloth(t, wide, 0.56f, 5, 2, (u, w) => dye * (u < 0.15f || u > 0.85f ? 0.84f : 1f), u => u < 0.1f || u > 0.9f ? 0.45f : 1f);
                        // 바지는 가랑이에서 갈라진다
                        else if (kind == 2) Cloth(t, wide, 0.62f, 4, 2, (u, w) => dye * 0.85f, u => MathF.Abs(u - 0.5f) < 0.1f ? 0.5f : 1f);
                        else if (kind == 3) Cloth(t, wide, 0.4f, 2, 2, (u, w) => w > 0.4f && w < 0.6f ? dye * 1.15f : dye);
                        else Cloth(t, wide, 0.26f, 1, 2, (u, w) => s_Linen);
                        // 빨래집게
                        foreach (float e in new[] { -0.36f, 0.36f }) { var p = l.At(t + e * wide / len); m.Rod(p - Vector3.UnitY * 0.05f, p + Vector3.UnitY * 0.035f, 0.014f, s_Hemp * 1.25f, 3); }
                    }
                    s += wide + (r.Next(4) == 0 ? R(0.7f, 1.5f) : R(0.1f, 0.35f));
                }
            }

            void Banners()
            {
                // 벽에서 한 걸음 안쪽에만 늘어뜨린다: 가운데는 줄뿐이다
                for (int k = 0; k < 2; k++)
                {
                    if ((k == 0 ? l.EndA : l.EndB) != OverheadEnd.Wall || k == 1 && l.Seed % 3 == 0) continue;
                    float t = (k == 0 ? 0.75f : len - 0.75f) / len;
                    if (!l.Free(t - 0.3f / len, t + 0.3f / len)) continue;
                    var dye = Of(s_Paint); int torn = r.Next(6);
                    Cloth(t, 0.56f, 1.7f, 6, 7, (u, w) => w > 0.1f && w < 0.17f || w > 0.42f && w < 0.58f && u > 0.15f && u < 0.85f ? s_Linen * 0.9f : dye * (1f - 0.18f * w), u => 0.72f + 0.28f * MathF.Sin(u * 11f + torn));
                }
            }

            void Pennant(float t, int i)
            {
                if (r.Next(9) == 0) return;   // 떨어져 나간 자리
                var c = s_Paint[(i + l.Seed) % s_Paint.Length];
                Cloth(t, 0.26f, 0.3f, 2, 1, (u, w) => c * (1f - 0.12f * w), u => MathF.Abs(u - 0.5f) < 0.1f ? 1f : 0.04f);
            }

            void Flag(float t, int i)
            {
                var c = i % 2 == 0 ? C(0.86f, 0.42f, 0.14f) : C(0.86f, 0.85f, 0.8f);
                bool frayed = r.Next(4) == 0;
                Cloth(t, 0.3f, 0.26f, 2, 2, (u, w) => c * (1f - 0.1f * w), u => frayed && u > 0.7f ? 0.5f : 1f);
            }

            void Drape(float t, int i)
            {
                // 가운데가 늘어진 천 차양. 한쪽이 풀린 것도 있다
                var c = s_Faded[(i + l.Seed) % s_Faded.Length]; bool loose = r.Next(4) == 0;
                Cloth(t, Widest, loose ? 0.62f : 0.44f, 6, 2, (u, w) => c * (1f - 0.14f * w) * (((int)(u * 5.9f) & 1) == 0 ? 1f : 0.93f), u => loose ? 0.3f + 0.7f * u : 0.45f + 0.55f * MathF.Sin(u * MathF.PI));
            }

            void Bulb(float t, int i)
            {
                var p = l.At(t);
                m.Rod(p, p - Vector3.UnitY * 0.09f, 0.024f, s_Black, 4);
                if (r.Next(7) == 0) return;   // 깨진 등
                bool dead = r.Next(3) == 0;
                if (!dead) lit?.Add(p - Vector3.UnitY * 0.14f);
                m.Ball(p - Vector3.UnitY * 0.14f, Vector3.One * 0.06f, dead ? C(0.52f, 0.5f, 0.46f) : C(0.98f, 0.84f, 0.52f), 5, 3);
            }

            void Lantern(float t, int i)
            {
                var p = l.At(t); var iron = C(0.24f, 0.22f, 0.19f);
                if (i % 3 != 2) lit?.Add(p - Vector3.UnitY * 0.245f);
                m.Rod(p, p - Vector3.UnitY * 0.12f, 0.008f, iron, 3);
                m.Rod(p - Vector3.UnitY * 0.12f, p - Vector3.UnitY * 0.16f, 0.085f, iron, 6);
                m.Rod(p - Vector3.UnitY * 0.16f, p - Vector3.UnitY * 0.33f, 0.06f, i % 3 == 2 ? C(0.4f, 0.42f, 0.36f) : C(0.95f, 0.74f, 0.38f), 6);
                m.Rod(p - Vector3.UnitY * 0.33f, p - Vector3.UnitY * 0.37f, 0.08f, iron, 6);
            }

            void Cables()
            {
                for (int k = 0; k < 3; k++) Line(k == 0 ? 0.036f : 0.025f, k == 1 ? C(0.24f, 0.2f, 0.17f) : s_Black, 1f - k * 0.08f, (k - 1) * 0.05f);
                // 다발을 묶은 띠
                Row(1.7f, 0.05f, (t, i) => { var p = l.At(t); m.Rod(p - along * 0.04f, p + along * 0.04f, 0.085f, i % 3 == 0 ? s_Rust : s_Steel, 6); });
            }

            void Pipe()
            {
                var tone = l.Seed % 2 == 0 ? C(0.5f, 0.5f, 0.47f) : C(0.52f, 0.36f, 0.26f);
                m.Rod(l.A - along * 0.06f, l.B + along * 0.06f, 0.07f, tone, 8);
                for (float s = 0.1f; s < len; s += 2.1f) { var p = l.At(s / len); m.Rod(p - along * 0.045f, p + along * 0.045f, 0.1f, s_Rust * R(0.85f, 1.15f), 8); }
                // 관에 묶어 함께 건넨 전선
                int n = Math.Max(3, (int)(len / 1.6f));
                for (int i = 0; i < n; i++)
                {
                    Vector3 a = l.At(i / (float)n) - Vector3.UnitY * 0.09f, b = l.At((i + 1f) / n) - Vector3.UnitY * 0.09f, c = (a + b) * 0.5f - Vector3.UnitY * 0.07f;
                    m.Rod(a, c, Rope, s_Black, 3); m.Rod(c, b, Rope, s_Black, 3);
                }
            }

            void Plate(float t, int i)
            {
                var p = l.At(t); int look = (l.Seed / 7 + i) % 3;
                foreach (float e in new[] { -0.2f, 0.2f }) m.Rod(l.At(t + e / len), p + along * e - Vector3.UnitY * 0.12f, 0.009f, s_Steel * 0.7f, 3);
                float high = MathF.Min(0.42f, p.Y - 0.1f - OverheadRules.HemLow);
                // 글 없는 경고판: 빗금, 붉은 테, 가운데 띠. 아래로 갈수록 녹이 번진다
                Vector3 Tone(float u, float w)
                {
                    bool rim = u < 0.01f || u > 0.99f || w < 0.01f || w > 0.99f;
                    var c = look == 0 ? ((int)MathF.Floor(u * 4f + w * 2f) % 2 == 0 ? C(0.78f, 0.6f, 0.16f) : C(0.14f, 0.13f, 0.12f)) : look == 1 ? (rim ? C(0.62f, 0.2f, 0.16f) : s_Linen) : w > 0.35f && w < 0.65f ? s_Linen : C(0.62f, 0.2f, 0.16f);
                    return Vector3.Lerp(c, s_Rust, MathF.Min(0.75f, 0.15f + w * 0.35f + (rim ? 0.25f : 0f)));
                }
                float lean = R(-0.05f, 0.05f);
                m.Hang(p - along * 0.3f - Vector3.UnitY * (0.1f - lean), p + along * 0.3f - Vector3.UnitY * (0.1f + lean), face, high - 0.05f, 8, 4, Tone, 0f);
            }

            void Herbs(float t, int i)
            {
                var p = l.At(t);
                var c = i % 4 == 3 ? C(0.56f, 0.4f, 0.24f) : i % 3 == 0 ? C(0.46f, 0.46f, 0.26f) : C(0.37f, 0.42f, 0.23f);
                float deep = Fit(t, R(0.3f, 0.46f)), turn = R(0f, 3f);
                m.Rod(p + Vector3.UnitY * 0.02f, p - Vector3.UnitY * 0.08f, 0.026f, s_Hemp, 4);
                for (int k = 0; k < 5; k++)
                {
                    float a = turn + k * 1.257f;
                    Vector3 d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)), s = new Vector3(-d.Z, 0f, d.X), low = p + d * 0.1f - Vector3.UnitY * deep * R(0.8f, 1f);
                    m.Leaf(new[] { p - Vector3.UnitY * 0.05f, p + d * 0.08f - Vector3.UnitY * deep * 0.5f + s * 0.045f, low, p + d * 0.08f - Vector3.UnitY * deep * 0.5f - s * 0.045f }, d, c * 0.8f, c * R(0.95f, 1.15f));
                }
            }

            void Tool(float t, int i)
            {
                var p = l.At(t); var wood = C(0.48f, 0.34f, 0.22f); var iron = C(0.44f, 0.45f, 0.46f);
                float deep = Fit(t, 0.62f);
                var foot = p - Vector3.UnitY * deep;
                m.Rod(p + Vector3.UnitY * 0.02f, p - Vector3.UnitY * 0.1f, 0.009f, s_Hemp, 3);
                switch ((i + l.Seed) % 4)
                {
                    case 0:   // 손도끼
                        m.Rod(p - Vector3.UnitY * 0.08f, foot, 0.019f, wood, 5);
                        m.Leaf(new[] { foot + Vector3.UnitY * 0.15f, foot + along * 0.17f + Vector3.UnitY * 0.19f, foot + along * 0.17f - Vector3.UnitY * 0.0f, foot + Vector3.UnitY * 0.05f }, face, iron * 0.8f, iron * 1.3f);
                        break;
                    case 1:   // 톱
                        m.Rod(p - Vector3.UnitY * 0.08f, p - Vector3.UnitY * 0.2f, 0.03f, wood, 5);
                        m.Leaf(new[] { p - along * 0.07f - Vector3.UnitY * 0.2f, p + along * 0.07f - Vector3.UnitY * 0.2f, foot + along * 0.03f, foot - along * 0.05f }, face, iron, iron * 1.25f);
                        break;
                    case 2:   // 낫
                    {
                        m.Rod(p - Vector3.UnitY * 0.08f, p - Vector3.UnitY * deep * 0.6f, 0.017f, wood, 5);
                        var c = p - Vector3.UnitY * deep * 0.6f;
                        for (int k = 0; k < 4; k++)
                        {
                            Vector3 P(float a, float q) => c + along * (0.14f - MathF.Cos(a) * q) - Vector3.UnitY * (MathF.Sin(a) * q);
                            float a0 = k * 0.55f, a1 = a0 + 0.55f;
                            m.Leaf(new[] { P(a0, 0.14f), P(a0, 0.14f - 0.04f + k * 0.006f), P(a1, 0.106f + k * 0.006f), P(a1, 0.14f) }, face, iron, iron * 1.2f);
                        }
                        break;
                    }
                    default:  // 감아 건 밧줄
                        for (int k = 0; k < 9; k++)
                        {
                            Vector3 P(int q) { float a = q * MathF.PI * 2f / 9f; return p + along * (MathF.Sin(a) * 0.11f) - Vector3.UnitY * (0.25f + MathF.Cos(a) * 0.15f); }
                            m.Rod(P(k), P(k + 1), 0.026f, s_Hemp * (k % 2 == 0 ? 1f : 0.88f), 4);
                        }
                        break;
                }
            }

            void Ice()
            {
                var deep = Vector3.UnitY;
                // 줄을 감싼 얼음과 거기서 자란 고드름
                Row(0.85f, 0.3f, (t, i) => { if (r.Next(3) > 0) m.Rod(l.At(t - 0.3f / len), l.At(t + 0.3f / len), 0.032f, s_Ice * 0.97f, 4); });
                Row(0.2f, 0.03f, (t, i) =>
                {
                    if (r.Next(5) == 0) return;
                    var p = l.At(t) - deep * 0.01f;
                    Spike(p, Fit(t, R(0.08f, 0.36f) * (i % 4 == 0 ? 1f : 0.6f)), R(0.018f, 0.032f), s_Ice);
                });
            }

            void Spike(Vector3 p, float deep, float thick, Vector3 tone)
            {
                int at = m.V.Count;
                for (int k = 0; k < 3; k++) { float a = k * 2.094f; var d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)); m.Vert(p + d * thick, d, tone); }
                int tip = m.Vert(p - Vector3.UnitY * deep, -Vector3.UnitY, tone * 1.06f);
                for (int k = 0; k < 3; k++) m.Face(at + k, at + (k + 1) % 3, tip, m.N[at + k] + m.N[at + (k + 1) % 3]);
            }

            void Net(float t, int i)
            {
                const float Half = 0.4f, Thin = 0.011f;
                float high = Fit(t, R(0.42f, 0.58f)); var c = i % 2 == 0 ? C(0.36f, 0.42f, 0.36f) : C(0.48f, 0.42f, 0.32f);
                float Deep(float u) => high * (0.55f + 0.45f * MathF.Sin((u * 0.8f + 0.1f) * MathF.PI));
                Vector3 P(float u, float w) => l.At(t + (u - 0.5f) * 2f * Half / len) - Vector3.UnitY * (Deep(u) * w);
                void Strand(Vector3 a, Vector3 b) { var s = StirMesh.Unit(Vector3.Cross(b - a, face)) * Thin; m.Leaf(new[] { a - s, a + s, b + s, b - s }, face, c, c); }
                // 마름모 그물코
                const int N = 5;
                for (int a = 0; a < N; a++)
                    for (int b = 0; b < 3; b++)
                    {
                        Strand(P(a / (float)N, b / 3f), P((a + 1f) / N, (b + 1f) / 3f));
                        Strand(P((a + 1f) / N, b / 3f), P(a / (float)N, (b + 1f) / 3f));
                    }
                for (int k = 0; k < 2; k++) m.Ball(P(0.25f + k * 0.5f, 0.94f), Vector3.One * 0.045f, k == 0 ? C(0.74f, 0.4f, 0.2f) : C(0.72f, 0.66f, 0.5f), 5, 3);
            }

            void Coil()
            {
                // 전선 기사가 감아 둔 여분
                float t = 0.9f / len;
                var c = l.At(t) - Vector3.UnitY * 0.17f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 P(int q) { float a = q * MathF.PI * 0.25f; return c + along * (MathF.Sin(a) * 0.14f) + Vector3.UnitY * (MathF.Cos(a) * 0.17f); }
                    m.Rod(P(k), P(k + 1), 0.022f, s_Black * 1.1f, 4);
                }
            }

            void Moss(float t, int i)
            {
                if (r.Next(6) == 0) return;
                var c = Vector3.Lerp(C(0.34f, 0.4f, 0.2f), C(0.5f, 0.5f, 0.34f), R(0f, 1f)); int k = r.Next(5);
                Cloth(t, R(0.1f, 0.24f), R(0.2f, 0.7f), 2, 3, (u, w) => c * (0.85f + 0.3f * w), u => u < 0.1f ? 0.5f + k * 0.08f : u > 0.9f ? 0.35f + k * 0.1f : 1f);
            }
        }
    }
}
