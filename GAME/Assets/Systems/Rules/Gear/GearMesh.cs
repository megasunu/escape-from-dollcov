using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Gear
{
    /// <summary>겉면의 성질: 눈에 보이는 색, 광택, 쇠 느낌(둘레가 비침), 나뭇결, 오톨도톨함(고무·미끄럼막이). 모두 0~1.</summary>
    public readonly struct Finish
    {
        public readonly Vector3 Color;
        public readonly float Gloss, Metal, Wood, Rough;

        public Finish(Vector3 color, float gloss = 0f, float metal = 0f, float wood = 0f, float rough = 0f)
        {
            Color = color; Gloss = gloss; Metal = metal; Wood = wood; Rough = rough;
        }

        public Finish(int hex, float gloss = 0f, float metal = 0f, float wood = 0f, float rough = 0f) : this(Hex(hex), gloss, metal, wood, rough) { }

        public static Vector3 Hex(int c) => new Vector3((c >> 16) & 255, (c >> 8) & 255, c & 255) / 255f;
        public Finish Tint(Vector3 c) => new Finish(c, Gloss, Metal, Wood, Rough);
        public Finish Shade(float k) => Tint(Vector3.Clamp(Color * k, Vector3.Zero, Vector3.One));
        public Finish Mix(Vector3 c, float t) => Tint(Vector3.Lerp(Color, c, t));
    }

    /// <summary>따로 움직이는 부분. 모두 그물 하나 안에 있고, 움직일 때만 그 부분의 꼭짓점을 옮긴다 (그리는 횟수가 늘지 않게).</summary>
    // Sight 는 권총의 본디 가늠자: 조준선이 높아서, 인형이 들었을 때는 낮게 눌러 그린다.
    public enum GearPart { Body, Bolt, Action, Mag, Sight }

    /// <summary>
    /// 총·칼·수류탄의 그물을 엔진 없이 모으는 그릇. +x 오른쪽, +y 위, +z 총구 쪽이고 시계 방향이 앞면이다.
    /// 색의 넷째 값은 외곽선 굵기 비율이고 <see cref="S"/> 는 (광택, 쇠, 나뭇결, 오톨도톨) 이다 (Dollcov/Toon 의 _Gear).
    /// </summary>
    public sealed partial class GearMesh
    {
        public const int Parts = 5;

        sealed class Bin
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Vector4> C = new List<Vector4>(), S = new List<Vector4>();
            public readonly List<int> T = new List<int>();
        }

        readonly Bin[] m_Bins = { new Bin(), new Bin(), new Bin(), new Bin(), new Bin() };
        Bin m_At;

        // Seal 뒤에 쓰는 것: 부분마다 이어 붙인 배열
        public Vector3[] V, N;
        public Vector4[] C, S;
        public int[] T;
        /// <summary>부분 p 의 꼭짓점은 Start[p] 부터 Start[p+1] 앞까지.</summary>
        public readonly int[] Start = new int[Parts + 1];

        /// <summary>가까이서 볼 총인가. 아니면 나사·홈·모서리 깎기 같은 작은 것을 빼고 대롱도 각을 줄인다.</summary>
        public readonly bool Fine;
        /// <summary>모서리가 닳아 바탕이 드러난 정도 (0~1).</summary>
        public float Wear = 0.4f;
        /// <summary>다음에 넣는 것에 걸리는 자리와 방향.</summary>
        public Matrix4x4 At = Matrix4x4.Identity;

        public int Faces => T.Length / 3;

        public GearMesh(bool fine) { Fine = fine; m_At = m_Bins[0]; }

        public void To(GearPart p) => m_At = m_Bins[(int)p];

        /// <summary>x 축으로 pitch 도 기울이고(양수면 앞이 내려간다) 자리를 옮겨 그린다.</summary>
        public void Push(Vector3 pos, float pitch = 0f, float yaw = 0f, float roll = 0f)
        {
            const float R = MathF.PI / 180f;
            At = Matrix4x4.CreateRotationZ(roll * R) * Matrix4x4.CreateRotationX(pitch * R) * Matrix4x4.CreateRotationY(yaw * R) * Matrix4x4.CreateTranslation(pos);
        }
        public void Pop() => At = Matrix4x4.Identity;

        /// <summary>부분들을 한 그물로 잇는다.</summary>
        public void Seal()
        {
            int nv = 0, nt = 0;
            foreach (var b in m_Bins) { nv += b.V.Count; nt += b.T.Count; }
            V = new Vector3[nv]; N = new Vector3[nv]; C = new Vector4[nv]; S = new Vector4[nv]; T = new int[nt];
            int v = 0, t = 0;
            for (int p = 0; p < Parts; p++)
            {
                var b = m_Bins[p];
                Start[p] = v;
                foreach (int i in b.T) T[t++] = i + v;
                b.V.CopyTo(V, v); b.N.CopyTo(N, v); b.C.CopyTo(C, v); b.S.CopyTo(S, v);
                v += b.V.Count;
            }
            Start[Parts] = v;
        }

        public bool Has(GearPart p) => Start[(int)p + 1] > Start[(int)p];

        int Vert(Vector3 v, Vector3 n, in Finish f, float line)
        {
            m_At.V.Add(Vector3.Transform(v, At));
            m_At.N.Add(Vector3.Normalize(Vector3.TransformNormal(n, At)));
            m_At.C.Add(new Vector4(f.Color, line));
            m_At.S.Add(new Vector4(f.Gloss, f.Metal, f.Wood, f.Rough));
            return m_At.V.Count - 1;
        }

        void Face(int a, int b, int c)
        {
            var V = m_At.V;
            var cross = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
            if (cross.LengthSquared() < 1e-16f) return; // 넓이가 없는 세모
            if (Vector3.Dot(cross, m_At.N[a] + m_At.N[b] + m_At.N[c]) < 0f) { int k = b; b = c; c = k; }
            m_At.T.Add(a); m_At.T.Add(b); m_At.T.Add(c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, in Finish f, float line = 0f)
        {
            int i = Vert(a, n, f, line);
            Vert(b, n, f, line); Vert(c, n, f, line); Vert(d, n, f, line);
            Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
        }

        /// <summary>닳은 모서리의 색: 쇠는 밝은 바탕이 드러나고, 나무와 수지는 조금 밝아진다.</summary>
        Finish Edge(in Finish f)
        {
            if (f.Metal > 0.2f) return new Finish(Vector3.Lerp(f.Color, new Vector3(0.66f, 0.65f, 0.63f), 0.1f + 0.5f * Wear), MathF.Max(f.Gloss, 0.5f), MathF.Max(0.6f, f.Metal));
            float k = f.Wood > 0f ? 1.18f + 0.25f * Wear : 1.22f + 0.3f * Wear;
            return new Finish(Vector3.Min(f.Color * k + new Vector3(0.015f), Vector3.One), f.Gloss, 0f, f.Wood * 0.5f, 0f);
        }

        // ── 밀어낸 윤곽 ─────────────────────────────

        /// <summary>윤곽 p 를 u·v 평면에 그려 w 쪽으로 depth 만큼 밀어낸 덩어리. 양쪽 모서리를 bevel 만큼 깎는다.</summary>
        public void Extrude(IReadOnlyList<Vector2> p, Vector3 o, Vector3 u, Vector3 v, Vector3 w, float depth, float bevel, in Finish f, float line = 1f)
        {
            int n = p.Count;
            float area = 0f;
            for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.X * b.Y - b.X * a.Y; }
            float turn = area > 0f ? 1f : -1f;
            var en = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var d = p[(i + 1) % n] - p[i];
                float l = d.Length();
                en[i] = l < 1e-7f ? Vector2.Zero : new Vector2(d.Y, -d.X) / l * turn;
            }
            if (!Fine) bevel = 0f;
            var q = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var n0 = en[(i + n - 1) % n]; var n1 = en[i];
                q[i] = p[i] - (n0 + n1) / MathF.Max(0.5f, 1f + Vector2.Dot(n0, n1)) * bevel;
            }
            float h = depth * 0.5f, hb = h - bevel;
            Vector3 P(Vector2 a, float d) => o + u * a.X + v * a.Y + w * d;
            var edge = Edge(f);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (en[i] == Vector2.Zero) continue;
                var nn = u * en[i].X + v * en[i].Y;
                Quad(P(p[i], -hb), P(p[j], -hb), P(p[j], hb), P(p[i], hb), nn, f, line);
                if (bevel <= 0f) continue;
                Quad(P(p[i], hb), P(p[j], hb), P(q[j], h), P(q[i], h), Vector3.Normalize(nn + w), edge, line);
                Quad(P(p[i], -hb), P(p[j], -hb), P(q[j], -h), P(q[i], -h), Vector3.Normalize(nn - w), edge, line);
            }
            var tris = Ears(q, turn);
            for (int s = -1; s <= 1; s += 2)
            {
                int at = m_At.V.Count;
                for (int i = 0; i < n; i++) Vert(P(q[i], h * s), w * s, f, line);
                for (int i = 0; i < tris.Count; i += 3) Face(at + tris[i], at + tris[i + 1], at + tris[i + 2]);
            }
        }

        /// <summary>오목한 윤곽도 세모로 나눈다 (귀 자르기).</summary>
        static List<int> Ears(Vector2[] p, float turn)
        {
            var left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            var t = new List<int>();
            float X(Vector2 a, Vector2 b, Vector2 c) => ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) * turn;
            while (left.Count > 3)
            {
                int cut = -1;
                for (int i = 0; i < left.Count && cut < 0; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (X(p[a], p[b], p[c]) <= 1e-10f) continue;
                    cut = i;
                    foreach (int k in left)
                        if (k != a && k != b && k != c && X(p[a], p[b], p[k]) >= 0f && X(p[b], p[c], p[k]) >= 0f && X(p[c], p[a], p[k]) >= 0f) { cut = -1; break; }
                }
                if (cut < 0) cut = 0; // 거의 한 줄에 놓인 점
                t.Add(left[(cut + left.Count - 1) % left.Count]); t.Add(left[cut]); t.Add(left[(cut + 1) % left.Count]);
                left.RemoveAt(cut);
            }
            t.AddRange(left);
            return t;
        }

        /// <summary>옆모습 (z, y) 를 좌우로 width 만큼 두껍게 한 덩어리. 총몸, 개머리판, 손잡이에 쓴다.</summary>
        public void Side(float width, float bevel, in Finish f, float line, float x, params float[] zy)
            => Extrude(Points(zy), new Vector3(x, 0, 0), Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, width, bevel, f, line);

        /// <summary>앞에서 본 모습 (x, y) 를 z0 부터 z1 까지 늘인 덩어리. 총열 덮개와 미끄럼쇠에 쓴다.</summary>
        public void Long(float z0, float z1, float bevel, in Finish f, float line, params float[] xy)
            => Extrude(Points(xy), new Vector3(0, 0, (z0 + z1) * 0.5f), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, z1 - z0, bevel, f, line);

        static Vector2[] Points(float[] a)
        {
            var p = new Vector2[a.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(a[i * 2], a[i * 2 + 1]);
            return p;
        }

        /// <summary>모서리를 깎은 상자.</summary>
        public void Box(float x, float y, float z, float sx, float sy, float sz, in Finish f, float line = 1f, float bevel = 0f)
        {
            float hy = sy * 0.5f, hz = sz * 0.5f;
            if (bevel > 0f && Fine)
            {
                float k = bevel;
                Side(sx, bevel, f, line, x, z - hz + k, y - hy, z + hz - k, y - hy, z + hz, y - hy + k, z + hz, y + hy - k, z + hz - k, y + hy, z - hz + k, y + hy, z - hz, y + hy - k, z - hz, y - hy + k);
            }
            else Side(sx, 0f, f, line, x, z - hz, y - hy, z + hz, y - hy, z + hz, y + hy, z - hz, y + hy);
        }

        // ── 둥근 것 ─────────────────────────────

        /// <summary>a 에서 b 로 가는 대롱. 양 끝 지름이 다를 수 있고, 끝 모서리를 조금 깎는다.</summary>
        public void Tube(Vector3 a, Vector3 b, float d0, float d1, in Finish f, float line = 1f, int sides = 0, bool caps = true)
        {
            if (sides == 0) sides = Fine ? MathF.Max(d0, d1) > 0.02f ? 14 : 10 : 6;
            var w = Vector3.Normalize(b - a);
            var u = Vector3.Normalize(Vector3.Cross(w, MathF.Abs(w.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            var v = Vector3.Cross(w, u);
            float cut = caps && Fine ? MathF.Min(0.0016f, MathF.Min(MathF.Min(d0, d1) * 0.18f, (b - a).Length() * 0.2f)) : 0f;
            Ring2(a + w * cut, b - w * cut, d0 * 0.5f, d1 * 0.5f, Vector3.Zero, f);
            if (!caps) return;
            if (cut > 0f)
            {
                var e = Edge(f);
                Ring2(a, a + w * cut, d0 * 0.5f - cut, d0 * 0.5f, -w, e);
                Ring2(b - w * cut, b, d1 * 0.5f, d1 * 0.5f - cut, w, e);
            }
            Disc(a, -w, u, v, d0 * 0.5f - cut, sides, f, line);
            Disc(b, w, u, v, d1 * 0.5f - cut, sides, f, line);

            void Ring2(Vector3 p0, Vector3 p1, float r0, float r1, Vector3 lean, in Finish g)
            {
                int at = m_At.V.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float t = (i + 0.5f) * MathF.PI * 2f / sides;
                    var d = u * MathF.Cos(t) + v * MathF.Sin(t);
                    Vert(p0 + d * r0, d + lean, g, line);
                    Vert(p1 + d * r1, d + lean, g, line);
                }
                for (int i = 0; i < sides; i++)
                {
                    int k = at + i * 2;
                    Face(k, k + 1, k + 3); Face(k, k + 3, k + 2);
                }
            }
        }

        void Disc(Vector3 c, Vector3 n, Vector3 u, Vector3 v, float r, int sides, in Finish f, float line)
        {
            int at = m_At.V.Count;
            for (int i = 0; i < sides; i++)
            {
                float t = (i + 0.5f) * MathF.PI * 2f / sides;
                Vert(c + (u * MathF.Cos(t) + v * MathF.Sin(t)) * r, n, f, line);
            }
            for (int i = 2; i < sides; i++) Face(at, at + i - 1, at + i);
        }

        /// <summary>총구 쪽으로 누운 대롱.</summary>
        public void Pipe(float x, float y, float z0, float z1, float dia, in Finish f, float line = 1f, int sides = 0)
            => Tube(new Vector3(x, y, z0), new Vector3(x, y, z1), dia, dia, f, line, sides);

        /// <summary>좌우로 누운 짧은 대롱 (핀, 손잡이 마디).</summary>
        public void Pin(float x0, float x1, float y, float z, float dia, in Finish f, float line = 0f, int sides = 8)
            => Tube(new Vector3(x0, y, z), new Vector3(x1, y, z), dia, dia, f, line, Fine ? sides : 5);

        /// <summary>뚫린 구멍처럼 보이는 어두운 동그라미. n 쪽을 본다.</summary>
        public void Hole(Vector3 c, Vector3 n, float dia, in Finish f, int sides = 8)
        {
            var u = Vector3.Normalize(Vector3.Cross(n, MathF.Abs(n.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            Disc(c + n * 0.0004f, n, u, Vector3.Cross(n, u), dia * 0.5f, sides, f, 0f);
        }

        /// <summary>앞뒤로 뚫린 고리.</summary>
        public void Ring(Vector3 c, float ri, float ro, float depth, in Finish f, float line = 1f, int sides = 16)
        {
            float h = depth * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                int at = m_At.V.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float t = i * MathF.PI * 2f / sides;
                    var d = new Vector3(MathF.Cos(t), MathF.Sin(t), 0f);
                    Vector3 z = Vector3.UnitZ * h, p0, p1, n;
                    if (k == 0) { p0 = d * ro - z; p1 = d * ro + z; n = d; }
                    else if (k == 1) { p0 = d * ri - z; p1 = d * ri + z; n = -d; }
                    else { var e = k == 2 ? z : -z; p0 = d * ri + e; p1 = d * ro + e; n = k == 2 ? Vector3.UnitZ : -Vector3.UnitZ; }
                    Vert(c + p0, n, f, line); Vert(c + p1, n, f, line);
                }
                for (int i = 0; i < sides; i++)
                {
                    int b = at + i * 2;
                    Face(b, b + 1, b + 3); Face(b, b + 3, b + 2);
                }
            }
        }

        // ── 겉에 새긴 것 (가까이서 볼 총만) ─────────────────────────────

        /// <summary>옆면에 붙인 무늬 (홈·구멍·글자판). side 는 1 오른쪽, -1 왼쪽. x 는 옆면까지의 거리. cut 은 귀퉁이를 깎는 길이, slant 는 위쪽이 앞으로 밀리는 길이.</summary>
        public void Mark(int side, float x, float z0, float z1, float y0, float y1, in Finish f, float cut = 0f, float slant = 0f)
        {
            if (!Fine) return;
            var n = Vector3.UnitX * side;
            float X = (x + 0.0004f) * side;
            Vector3 P(float z, float y) => new Vector3(X, y, z + slant * (y - y0) / (y1 - y0));
            if (cut <= 0f) { Quad(P(z0, y0), P(z1, y0), P(z1, y1), P(z0, y1), n, f); return; }
            int at = m_At.V.Count;
            Vert(P(z0 + cut, y0), n, f, 0f); Vert(P(z1 - cut, y0), n, f, 0f); Vert(P(z1, y0 + cut), n, f, 0f); Vert(P(z1, y1 - cut), n, f, 0f);
            Vert(P(z1 - cut, y1), n, f, 0f); Vert(P(z0 + cut, y1), n, f, 0f); Vert(P(z0, y1 - cut), n, f, 0f); Vert(P(z0, y0 + cut), n, f, 0f);
            for (int i = 2; i < 8; i++) Face(at, at + i - 1, at + i);
        }

        /// <summary>윗면에 붙인 무늬.</summary>
        public void Top(float x0, float x1, float z0, float z1, float y, in Finish f)
        {
            if (Fine) Quad(new Vector3(x0, y + 0.0004f, z0), new Vector3(x1, y + 0.0004f, z0), new Vector3(x1, y + 0.0004f, z1), new Vector3(x0, y + 0.0004f, z1), Vector3.UnitY, f);
        }

        /// <summary>뒷면에 붙인 무늬 (눈에서 가장 가까운 면).</summary>
        public void Back(float x0, float x1, float y0, float y1, float z, in Finish f)
        {
            if (Fine) Quad(new Vector3(x0, y0, z - 0.0004f), new Vector3(x1, y0, z - 0.0004f), new Vector3(x1, y1, z - 0.0004f), new Vector3(x0, y1, z - 0.0004f), -Vector3.UnitZ, f);
        }

        /// <summary>홈 파인 나사 머리. side 쪽 옆면에서 조금 나온다.</summary>
        public void Screw(int side, float x, float y, float z, float dia, in Finish f)
        {
            if (!Fine) return;
            Pin((x - 0.001f) * side, (x + 0.0012f) * side, y, z, dia, f);
            Mark(side, x + 0.0012f, z - dia * 0.36f, z + dia * 0.36f, y - dia * 0.08f, y + dia * 0.08f, new Finish(0x121214));
        }

        /// <summary>부착물을 무는 톱니 받침. y 는 이의 윗면.</summary>
        public void Rail(float z0, float z1, float y, float width, in Finish f, float line = 0.4f)
        {
            if (!Fine) { Box(0, y - 0.005f, (z0 + z1) * 0.5f, width, 0.01f, z1 - z0, f, line); return; }
            Box(0, y - 0.0068f, (z0 + z1) * 0.5f, width * 0.82f, 0.0064f, z1 - z0, f, line);
            const float Pitch = 0.0125f;
            int n = Math.Max(1, (int)((z1 - z0) / Pitch));
            float step = (z1 - z0) / n, hw = width * 0.5f;
            var top = Edge(f);
            for (int i = 0; i < n; i++)
            {
                float a = z0 + step * i + step * 0.2f, b = a + step * 0.58f;
                float yb = y - 0.0042f, yt = y, c = hw - 0.0022f;
                // 이 하나: 윗면, 앞뒤 면, 비스듬한 양옆
                Quad(new Vector3(-c, yt, a), new Vector3(c, yt, a), new Vector3(c, yt, b), new Vector3(-c, yt, b), Vector3.UnitY, top);
                Quad(new Vector3(-hw, yb, a), new Vector3(hw, yb, a), new Vector3(c, yt, a), new Vector3(-c, yt, a), -Vector3.UnitZ, f);
                Quad(new Vector3(-hw, yb, b), new Vector3(hw, yb, b), new Vector3(c, yt, b), new Vector3(-c, yt, b), Vector3.UnitZ, f);
                for (int s = -1; s <= 1; s += 2)
                    Quad(new Vector3(hw * s, yb, a), new Vector3(hw * s, yb, b), new Vector3(c * s, yt, b), new Vector3(c * s, yt, a), Vector3.Normalize(new Vector3(s, 0.5f, 0)), f);
            }
        }
    }
}
