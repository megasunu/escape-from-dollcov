using System;
using System.Collections.Generic;
using System.Numerics;

namespace Dollcov.Core.Nature
{
    /// <summary>움직임의 갈래. 번호를 셰이더(Dollcov/Stir)와 맞춘다: 가만히, 줄에 매달림, 한쪽이 매여 나부낌, 돎, 날갯짓, 꿈틀거림.</summary>
    public enum Stir { Still = 0, Hang = 1, Stream = 2, Spin = 3, Flap = 4, Wriggle = 5 }

    /// <summary>
    /// 정점마다 움직이는 법을 함께 담는 그물. 움직임은 셰이더가 시각과 바람으로 셈하므로 한 번 만들면 다시 고치지 않는다.
    /// 색은 눈에 보이는 색(감마) 그대로다.
    /// </summary>
    public sealed class StirMesh
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), C = new List<Vector3>(), Axis = new List<Vector3>();
        /// <summary>Move: 갈래, 정도, 때의 어긋남, 덧값. Pivot: 매인 점.</summary>
        public readonly List<Vector4> Move = new List<Vector4>(), Pivot = new List<Vector4>();
        public readonly List<int> T = new List<int>();

        public int Faces => T.Count / 3;

        public int Vert(Vector3 v, Vector3 n, Vector3 c, Stir kind = Stir.Still, float much = 0f, float phase = 0f, float more = 0f, Vector3 pivot = default, Vector3 axis = default)
        {
            V.Add(v); N.Add(n); C.Add(c); Move.Add(new Vector4((int)kind, much, phase, more)); Pivot.Add(new Vector4(pivot, 0f)); Axis.Add(axis);
            return V.Count - 1;
        }

        /// <summary>바깥(out)을 바라보도록 감아 세모를 넣는다 (시계 방향이 앞면).</summary>
        public void Face(int a, int b, int c, Vector3 outward)
        {
            T.Add(a);
            if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), outward) < 0f) { T.Add(c); T.Add(b); } else { T.Add(b); T.Add(c); }
        }

        void Cell(int a, int b, int c, int d, Vector3 outward) { Face(a, b, c, outward); Face(a, c, d, outward); }

        public static Vector3 Unit(Vector3 v) { float l = v.Length(); return l < 1e-6f ? Vector3.UnitY : v / l; }

        /// <summary>
        /// 줄에 매달린 천. from 에서 to 까지 줄을 따라 high 만큼 늘어진다. face 는 천이 바라보는 쪽, tone 은 (가로, 세로 0~1)의 빛깔, foot 은 가로 자리마다 길이에 곱하는 값.
        /// </summary>
        public void Hang(Vector3 from, Vector3 to, Vector3 face, float high, int nx, int ny, Func<float, float, Vector3> tone, float phase, float loose = 1f, Func<float, float> foot = null, Vector3 down = default)
        {
            if (down == default) down = -Vector3.UnitY;
            var n = Unit(face - down * Vector3.Dot(face, down));
            int at = V.Count;
            for (int i = 0; i <= nx; i++)
            {
                float u = i / (float)nx, len = high * (foot == null ? 1f : foot(u));
                var top = Vector3.Lerp(from, to, u);
                for (int j = 0; j <= ny; j++)
                {
                    float v = j / (float)ny;
                    Vert(top + down * (len * v), n, tone(u, v), Stir.Hang, len * v, phase, loose, top, face);
                }
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    int k = at + i * (ny + 1) + j;
                    Cell(k, k + 1, k + ny + 2, k + ny + 1, face);
                }
        }

        /// <summary>깃대에 매인 깃발. along 쪽으로 wide 만큼 뻗는다. 깃대에 붙은 쪽은 높이마다 제자리에 매인다.</summary>
        public void Flag(Vector3 hoist, Vector3 along, float wide, float high, int nx, int ny, Func<float, float, Vector3> tone, float phase, Func<float, float> taper = null)
        {
            var n = Unit(Vector3.Cross(Vector3.UnitY, along));
            int at = V.Count;
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= ny; j++)
                {
                    float u = i / (float)nx, v = j / (float)ny, k = taper == null ? 1f : taper(u);
                    var pin = hoist - Vector3.UnitY * (high * (0.5f + (v - 0.5f) * k));
                    Vert(pin + along * (wide * u), n, tone(u, v), Stir.Stream, wide * u, phase, 1f, pin, along);
                }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    int k = at + i * (ny + 1) + j;
                    Cell(k, k + 1, k + ny + 2, k + ny + 1, n);
                }
        }

        /// <summary>풍향 자루: 둥근 테에서 along 쪽으로 가늘어지는 자루. 주황과 흰 띠가 번갈아 난다.</summary>
        public void Sock(Vector3 mouth, Vector3 along, float length, float r0, float r1, float phase)
        {
            const int Sides = 9, Rings = 10;
            Vector3 up = Vector3.UnitY, side = Unit(Vector3.Cross(up, along)), orange = new Vector3(0.86f, 0.4f, 0.13f), white = new Vector3(0.88f, 0.86f, 0.8f);
            for (int k = 0; k < Rings; k++)
            {
                // 띠마다 빛깔이 딱 갈리도록 고리를 따로 둔다
                var c = k / 2 % 2 == 0 ? orange : white;
                int at = V.Count;
                for (int e = 0; e < 2; e++)
                {
                    float u = (k + e) / (float)Rings, r = r0 + (r1 - r0) * u;
                    for (int i = 0; i <= Sides; i++)
                    {
                        float a = i * MathF.PI * 2f / Sides;
                        var d = side * MathF.Cos(a) + up * MathF.Sin(a);
                        Vert(mouth + along * (length * u) + d * r, d, c * (0.92f + 0.08f * d.Y), Stir.Stream, length * u, phase, 1f, mouth, along);
                    }
                }
                for (int i = 0; i < Sides; i++) Cell(at + i, at + i + 1, at + i + Sides + 2, at + i + Sides + 1, N[at + i]);
            }
        }

        /// <summary>도는 날개 여럿. axis 를 축으로 돌고, 날개는 살짝 비틀렸다. wind 면 바람이 돌린다.</summary>
        public void Fan(Vector3 hub, Vector3 axis, float radius, float wide, int blades, Vector3 tone, float speed, float phase, bool wind, float twist = 0.45f)
        {
            axis = Unit(axis);
            var x = Unit(Vector3.Cross(axis, MathF.Abs(axis.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            var y = Vector3.Cross(axis, x);
            for (int b = 0; b < blades; b++)
            {
                float a = b * MathF.PI * 2f / blades;
                Vector3 d = x * MathF.Cos(a) + y * MathF.Sin(a), s = y * MathF.Cos(a) - x * MathF.Sin(a);
                var lean = Unit(s + axis * twist);
                var n = Unit(Vector3.Cross(d, lean));
                int At(float r, float w, float k) => Vert(hub + d * r + lean * w, n, tone * k, Stir.Spin, speed, phase, wind ? 1f : 0f, hub, axis);
                int p = At(radius * 0.16f, -wide * 0.28f, 0.8f), q = At(radius * 0.16f, wide * 0.28f, 0.8f), r1 = At(radius, wide * 0.5f, 1.05f), r0 = At(radius * 0.96f, -wide * 0.5f, 1.05f);
                Cell(p, q, r1, r0, n);
            }
        }

        /// <summary>바람으로 도는 둥근 환기통의 겉날개: 공 겉에 세로로 선 비늘들.</summary>
        public void Turbine(Vector3 center, float r, float high, int vanes, Vector3 tone, float speed, float phase)
        {
            for (int k = 0; k < vanes; k++)
            {
                float a = k * MathF.PI * 2f / vanes;
                int last = -1;
                for (int j = 0; j <= 4; j++)
                {
                    float e = (j / 4f - 0.5f) * 2.5f, y = MathF.Sin(e) * high * 0.5f, w = MathF.Cos(e) * r;
                    Vector3 d = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a)), d2 = new Vector3(MathF.Cos(a + 0.26f), 0f, MathF.Sin(a + 0.26f));
                    int p = Vert(center + d * w + Vector3.UnitY * y, d, tone * (k % 2 == 0 ? 1.1f : 0.72f), Stir.Spin, speed, phase, 1f, center, Vector3.UnitY);
                    Vert(center + d2 * (w + 0.035f) + Vector3.UnitY * y, Unit(d2 + d * 0.5f), tone * (k % 2 == 0 ? 1.2f : 0.8f), Stir.Spin, speed, phase, 1f, center, Vector3.UnitY);
                    if (last >= 0) Cell(last, last + 1, p + 1, p, d);
                    last = p;
                }
            }
        }

        /// <summary>움직이지 않는 가는 막대.</summary>
        public void Rod(Vector3 a, Vector3 b, float r, Vector3 tone, int sides = 5)
        {
            var d = Unit(b - a);
            var x = Unit(Vector3.Cross(d, MathF.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            var z = Vector3.Cross(d, x);
            int at = V.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * MathF.PI * 2f / sides;
                var n = x * MathF.Cos(t) + z * MathF.Sin(t);
                Vert(a + n * r, n, tone); Vert(b + n * r, n, tone * 1.05f);
            }
            for (int i = 0; i < sides; i++) Cell(at + i * 2, at + i * 2 + 1, at + i * 2 + 3, at + i * 2 + 2, N[at + i * 2]);
        }

        /// <summary>몸통: 앞(+z)에서 뒤로 이어지는 타원 고리들. 고리마다 (z, 가운데 높이, 반너비, 반높이). tone 은 (앞에서 뒤로 0~1, 등 1 … 배 -1)의 빛깔.</summary>
        public void Body(Vector4[] rings, int sides, Func<float, float, Vector3> tone, Func<float, (float much, float phase, float rate)> wriggle = null)
        {
            int at = V.Count;
            for (int k = 0; k < rings.Length; k++)
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * MathF.PI * 2f / sides, s = MathF.Sin(a), c = MathF.Cos(a);
                    var q = rings[k];
                    var n = Unit(new Vector3(c * q.W, s * q.Z, 0f) + Vector3.UnitZ * (k == 0 ? 0.03f : k == rings.Length - 1 ? -0.03f : 0f));
                    var v = new Vector3(c * q.Z, q.Y + s * q.W, q.X);
                    var col = tone(k / (float)(rings.Length - 1), s);
                    if (wriggle == null) Vert(v, n, col);
                    else { var (much, phase, rate) = wriggle(q.X); Vert(v, n, col, Stir.Wriggle, much, phase, rate, default, Vector3.UnitX); }
                }
            for (int k = 0; k + 1 < rings.Length; k++)
                for (int i = 0; i < sides; i++)
                {
                    int p = at + k * (sides + 1) + i;
                    Cell(p, p + 1, p + sides + 2, p + sides + 1, N[p] + N[p + sides + 1]);
                }
        }

        /// <summary>작은 공 (눈, 꼬리 끝, 머리).</summary>
        public void Ball(Vector3 c, Vector3 r, Vector3 tone, int sides = 6, int rows = 4)
        {
            int at = V.Count;
            for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    float b = (j / (float)rows - 0.5f) * MathF.PI, a = i * MathF.PI * 2f / sides;
                    var n = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a));
                    Vert(c + n * r, n, tone * (0.86f + 0.14f * n.Y));
                }
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < sides; i++)
                {
                    int p = at + j * (sides + 1) + i;
                    Cell(p, p + 1, p + sides + 2, p + sides + 1, N[p] + N[p + sides + 2]);
                }
        }

        /// <summary>납작한 조각 (앞뒤가 다 보인다). 귀퉁이를 차례로 준다. hinge 가 있으면 그 점의 앞뒤 축으로 날갯짓한다.</summary>
        public void Leaf(Vector3[] p, Vector3 n, Vector3 inner, Vector3 outer, float flap = 0f, float phase = 0f, float rate = 0f, Vector3 hinge = default)
        {
            int at = V.Count;
            for (int i = 0; i < p.Length; i++)
            {
                var c = i == 0 || i == p.Length - 1 ? inner : outer;
                if (flap == 0f) Vert(p[i], n, c); else Vert(p[i], n, c, Stir.Flap, flap, phase, rate, hinge, Vector3.UnitZ);
            }
            for (int i = 2; i < p.Length; i++) Face(at, at + i - 1, at + i, n);
        }
    }
}
