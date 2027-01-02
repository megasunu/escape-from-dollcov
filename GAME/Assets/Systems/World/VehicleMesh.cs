using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    public sealed partial class SurfMesh
    {
        /// <summary>그물에 그대로 넣을 색 (선형 색 공간이면 바꾼 색). 알파는 무늬 세기.</summary>
        public static Color Tone(Color c, float tex) => Lin(c, tex);

        // 판 하나를 만드는 동안만 쓰는 자리
        static Vector3[] s_FaceN = new Vector3[0];
        static int[] s_Made = new int[0];

        /// <summary>
        /// 바둑판으로 놓인 점(rows × cols)을 잇는 둥근 판. 많이 꺾인 모서리(crease 보다 벌어진 곳)만 각지게 두고 나머지는 부드럽게 잇는다.
        /// wrap 이면 첫 칸과 끝 칸이 같은 자리라 이음매도 부드럽다. 색은 <see cref="Tone"/> 으로 바꾼 것을 받는다.
        /// </summary>
        public void Sheet(Vector3[] p, Color[] c, int rows, int cols, Vector3 at, Quaternion rot, bool wrap = false, bool flip = false, float crease = 0.72f)
        {
            int fr = rows - 1, fc = cols - 1, n = rows * cols;
            if (s_FaceN.Length < fr * fc) s_FaceN = new Vector3[fr * fc];
            if (s_Made.Length < n * 4) s_Made = new int[n * 4];
            var fn = s_FaceN;
            var made = s_Made;
            for (int i = 0; i < n * 4; i++) made[i] = -1;
            var turn = new Turn(rot);
            for (int r = 0; r < fr; r++)
                for (int k = 0; k < fc; k++)
                {
                    int a = r * cols + k;
                    var u = Vector3.Cross(p[a + cols + 1] - p[a], p[a + cols] - p[a + 1]).normalized;
                    fn[r * fc + k] = flip ? -u : u;
                }
            Room(fr * fc * 4, fr * fc * 6);
            for (int r = 0; r < fr; r++)
                for (int k = 0; k < fc; k++)
                {
                    var own = fn[r * fc + k];
                    if (own.sqrMagnitude < 0.5f) continue;   // 접혀서 넓이가 없는 칸
                    int a = Corner(r, k, own), b = Corner(r, k + 1, own), d = Corner(r + 1, k + 1, own), e = Corner(r + 1, k, own);
                    // 가운데로 모이는 바퀴의 안쪽처럼 두 점이 겹친 칸은 세모 하나뿐이다
                    int o = r * cols + k;
                    bool first = p[o] != p[o + 1] && p[o + 1] != p[o + cols + 1], second = p[o + cols + 1] != p[o + cols] && p[o + cols] != p[o];
                    if (flip) { if (first) Face(a, d, b); if (second) Face(a, e, d); }
                    else { if (first) Face(a, b, d); if (second) Face(a, d, e); }
                }

            int Corner(int r, int k, Vector3 own)
            {
                var sum = Vector3.zero;
                for (int dr = -1; dr < 1; dr++)
                    for (int dk = -1; dk < 1; dk++)
                    {
                        int y = r + dr, x = k + dk;
                        if (y < 0 || y >= fr) continue;
                        if (x < 0 || x >= fc) { if (!wrap) continue; x = (x + fc) % fc; }
                        var f = fn[y * fc + x];
                        if (Vector3.Dot(f, own) > crease) sum += f;
                    }
                var nrm = turn.Of(sum.normalized);
                int i = r * cols + k;
                for (int q = 0; q < 4; q++)
                {
                    int old = made[i * 4 + q];
                    if (old < 0) { made[i * 4 + q] = m_Vn; break; }
                    if (Vector3.Dot(m_N[old], nrm) > 0.998f) return old;
                }
                Vert(at + turn.Of(p[i]), nrm, c[i]);
                return m_Vn - 1;
            }
        }

        /// <summary>평평한 네모 (d 를 c 와 같게 주면 세모). 아래(a·b)와 위(c·d)의 색이 달라 유리에 비친 하늘빛을 낸다. 색은 <see cref="Tone"/> 으로 바꾼 것.</summary>
        public void Plate(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color low, Color high)
        {
            var n = Vector3.Cross(c - a, d - b).normalized;
            bool turned = Vector3.Dot(n, outward) < 0f;
            if (turned) n = -n;
            Room(4, 6);
            int i = m_Vn;
            // 세모로 쓸 때(두 꼭짓점이 겹칠 때) 넓이 없는 면은 넣지 않는다
            bool first = a != b && b != c, second = c != d && d != a;
            Vert(a, n, low); Vert(b, n, low); Vert(c, n, high); Vert(d, n, high);
            if (turned) { if (first) Face(i, i + 2, i + 1); if (second) Face(i, i + 3, i + 2); }
            else { if (first) Face(i, i + 1, i + 2); if (second) Face(i, i + 2, i + 3); }
        }

        /// <summary>납작한 원판 하나 (앞면만).</summary>
        public void Round(Vector3 c, Vector3 right, Vector3 up, Vector3 outward, float r, int sides, Color mid, Color rim)
        {
            var ring = Circle(sides);
            Room(sides + 1, sides * 3);
            int b = m_Vn;
            bool turned = Vector3.Dot(Vector3.Cross(right, up), outward) < 0f;
            Vert(c, outward, mid);
            for (int i = 0; i < sides; i++) Vert(c + right * (ring[i].x * r) + up * (ring[i].z * r), outward, rim);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                if (turned) Face(b, b + 1 + j, b + 1 + i); else Face(b, b + 1 + i, b + 1 + j);
            }
        }
    }

    public sealed partial class PropKit
    {
        /// <summary>직접 그려 넣을 그물 (질감 셰이더가 없으면 null).</summary>
        public SurfMesh Raw(Surf s, float extent) => m_Fallback != null ? null : Part(s, extent);
    }

    public partial class RaidWorld
    {
        /// <summary>자리마다 늘 같은 눈이 나오는 주사위. 전장의 난수를 건드리지 않으므로 다른 물건의 자리가 바뀌지 않는다.</summary>
        struct Dice
        {
            uint m_S;
            public Dice(Vector3 p) { unchecked { m_S = (uint)(Mathf.RoundToInt(p.x * 5f) * 73856093 ^ Mathf.RoundToInt(p.z * 5f) * 19349663) | 1u; } Next(); Next(); }
            public Dice(int seed) { unchecked { m_S = (uint)seed * 2654435761u | 1u; } Next(); Next(); }
            uint Next() { unchecked { m_S ^= m_S << 13; m_S ^= m_S >> 17; m_S ^= m_S << 5; return m_S; } }
            public float F => (Next() & 0xffffff) / 16777216f;
            public bool C(float p) => F < p;
            public float R(float a, float b) => a + F * (b - a);
            public int I(int n) => (int)(F * n);
            public Color P(Color[] l) => l[I(l.Length)];
        }

        /// <summary>낡은 칠: 바탕색 위에 녹 얼룩이 번지고 아래쪽에 흙먼지가 앉는다. 점마다 색을 내준다.</summary>
        struct Coat
        {
            public Color Base, Rusty, Dust;
            public float Rust, Dirt;
            public int Seed;

            public Coat(Color c, float rust, int seed, float tex = 0.07f, float dirt = 0.5f)
            {
                Base = SurfMesh.Tone(c, tex);
                Rusty = SurfMesh.Tone(new Color(0.4f, 0.235f, 0.14f), 0.25f);
                Dust = SurfMesh.Tone(new Color(0.37f, 0.33f, 0.27f), 0.2f);
                Rust = rust; Dirt = dirt; Seed = seed;
            }

            static float Hash(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; } }

            static float Noise(float u, float v, int s)
            {
                int x = Mathf.FloorToInt(u), y = Mathf.FloorToInt(v);
                float a = u - x, b = v - y;
                a = a * a * (3f - 2f * a); b = b * b * (3f - 2f * b);
                float p = Hash(x, y, s), q = Hash(x, y + 1, s);
                p += (Hash(x + 1, y, s) - p) * a; q += (Hash(x + 1, y + 1, s) - q) * a;
                return p + (q - p) * b;
            }

            public Color At(float x, float y, float z)
            {
                var c = Base;
                if (Rust > 0f)
                {
                    float n = Noise(z * 2.3f + x * 1.1f, y * 2.9f + x * 1.7f, Seed);
                    c = Color.Lerp(c, Rusty, Mathf.Clamp01((n - 1f + Rust) * 3.2f) * 0.92f);
                }
                if (Dirt > 0f && y < 0.75f) c = Color.Lerp(c, Dust, (0.75f - y) * Dirt);
                return c;
            }
        }

        /// <summary>몸통의 한 단면: 앞뒤 자리, 반 너비, 어깨 높이, 가운데 높이, 모서리를 깎은 크기.</summary>
        readonly struct Rib
        {
            public readonly float Z, W, Top, Crown, Edge;
            public Rib(float z, float w, float top, float crown, float edge) { Z = z; W = w; Top = top; Crown = crown; Edge = edge; }
        }

        /// <summary>바퀴집: 바퀴 가운데의 앞뒤 자리와 높이, 도려낸 반지름.</summary>
        readonly struct Arch
        {
            public readonly float Z, Y, R;
            public Arch(float z, float y, float r) { Z = z; Y = y; R = r; }
        }

        /// <summary>층층이 쌓는 둥근 네모: 높이, 반 너비, 뒤끝과 앞끝, 모서리 둥글기.</summary>
        readonly struct Tier
        {
            public readonly float Y, X, Z0, Z1, R;
            public Tier(float y, float x, float z0, float z1, float r) { Y = y; X = x; Z0 = z0; Z1 = z1; R = r; }
        }

        /// <summary>둥근 통의 한 마디: 앞뒤 자리, 가운데 높이, 반 너비와 반 높이.</summary>
        readonly struct Hoop
        {
            public readonly float Z, Y, X, H;
            public Hoop(float z, float y, float r) { Z = z; Y = y; X = r; H = r; }
            public Hoop(float z, float y, float x, float h) { Z = z; Y = y; X = x; H = h; }
        }

        /// <summary>창이 달리는 기울어진 상자 (운전칸): 밑과 위의 반 너비와 앞뒤 자리.</summary>
        readonly struct Cabin
        {
            public readonly float Y0, X0, B0, F0, Y1, X1, B1, F1;
            public Cabin(float y0, float x0, float b0, float f0, float y1, float x1, float b1, float f1) { Y0 = y0; X0 = x0; B0 = b0; F0 = f0; Y1 = y1; X1 = x1; B1 = b1; F1 = f1; }

            /// <summary>면 위의 점. side: 0 앞, 1 뒤, 2 왼쪽(-x), 3 오른쪽. u 는 0~1 (앞뒤 면은 왼쪽에서, 옆면은 뒤에서), v 는 아래에서 위.</summary>
            public Vector3 On(int side, float u, float v, float off)
            {
                float x = Mathf.Lerp(X0, X1, v), b = Mathf.Lerp(B0, B1, v), f = Mathf.Lerp(F0, F1, v), y = Mathf.Lerp(Y0, Y1, v);
                switch (side)
                {
                    case 0: return new Vector3(Mathf.Lerp(-x, x, u), y + off * 0.4f, f + off);
                    case 1: return new Vector3(Mathf.Lerp(-x, x, u), y + off * 0.4f, b - off);
                    case 2: return new Vector3(-x - off, y, Mathf.Lerp(b, f, u));
                    default: return new Vector3(x + off, y, Mathf.Lerp(b, f, u));
                }
            }
        }

        /// <summary>탈것을 그리는 붓. 소품 그물(자리와 기울기를 준다)이나 거푸집(물건 기준 좌표)에 담는다.</summary>
        sealed class Veh
        {
            readonly Mold m_M;
            readonly PropKit m_Kit;
            readonly Vector3 m_At;
            readonly Quaternion m_R;

            public static readonly Color Dark = new Color(0.11f, 0.11f, 0.12f), Chrome = new Color(0.62f, 0.62f, 0.6f), Lamp = new Color(0.9f, 0.88f, 0.76f), Tail = new Color(0.55f, 0.09f, 0.07f), Amber = new Color(0.82f, 0.45f, 0.12f),
                GlassLow = new Color(0.07f, 0.09f, 0.11f), GlassHigh = new Color(0.27f, 0.35f, 0.39f), Gloom = new Color(0.035f, 0.035f, 0.04f), Shard = new Color(0.42f, 0.5f, 0.52f), Rim = new Color(0.45f, 0.45f, 0.45f);

            /// <summary>멀리서 볼 간단한 모습으로 그린다 (<see cref="FarDetail"/>).</summary>
            public bool Far;

            public Veh(Mold m) { Far = m.Far; m_M = m; m_R = Quaternion.identity; if (m.Kit != null) { m_Kit = m.Kit; m_At = m.F.P; m_R = m.F.R; } }
            /// <summary>거푸집에 돌려서 그린다 (배처럼 머리가 +x 인 것).</summary>
            public Veh(Mold m, Quaternion turn) { Far = m.Far; m_M = m; m_R = turn; }
            public Veh(PropKit kit, Vector3 at, Quaternion r) { m_Kit = kit; m_At = at; m_R = r; }

            SurfMesh Of(Surf s, float extent = 9f)
            {
                if (m_Kit != null) return m_Kit.Raw(s, extent);
                if (!m_M.Parts.TryGetValue(s, out var m)) m_M.Parts[s] = m = new SurfMesh();
                return m;
            }

            Vector3 W(Vector3 p) => m_At + m_R * p;

            // ── 기본 도형 ──

            public void B(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.1f)
            {
                if (Far && FarDetail.Lost(w, h, d)) return;
                var r = rx == 0f && ry == 0f && rz == 0f ? m_R : m_R * Quaternion.Euler(rx, ry, rz);
                var at = W(new Vector3(x, y, z));
                if (m_Kit != null) m_Kit.Box(at, new Vector3(w, h, d), r, c, s, tex);
                else Of(s).Box(at, new Vector3(w, h, d), r, c, tex);
            }

            /// <summary>좌우 한 쌍의 상자.</summary>
            public void B2(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.1f)
            {
                B(x, y, z, w, h, d, c, s, rx, ry, rz, tex);
                B(-x, y, z, w, h, d, c, s, rx, -ry, -rz, tex);
            }

            public void C(float x, float y, float z, float h, float r0, float r1, Color c, Surf s = Surf.Metal, float rx = 0f, float rz = 0f, int sides = 8, Color? top = null, bool bottom = false)
            {
                if (Far)
                {
                    float wide = Mathf.Max(r0, r1);
                    if (FarDetail.Lost(wide * 2f, h, wide * 2f)) return;
                    sides = FarDetail.Sides(sides, wide);
                }
                var r = m_R * Quaternion.Euler(rx, 0, rz);
                var at = W(new Vector3(x, y, z));
                if (m_Kit != null) m_Kit.Cyl(at, r, h, r0, r1, sides, c, s, s == Surf.Metal ? 0.1f : 0.4f, top, bottom);
                else Of(s).Cyl(at, r, h, r0, r1, sides, c, s == Surf.Metal ? 0.1f : 0.4f, top, bottom);
            }

            public void S(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Metal, float jitter = 0f, bool flat = false, int seed = 3)
            {
                if (Far && FarDetail.Lost(w, h, d)) return;
                var at = W(new Vector3(x, y, z));
                if (m_Kit != null) m_Kit.Blob(at, new Vector3(w, h, d), m_R, c, s, s == Surf.Metal ? 0.1f : 0.5f, seed, jitter, flat, c * 0.75f);
                else Of(s).Blob(at, new Vector3(w, h, d), m_R, c, s == Surf.Metal ? 0.1f : 0.5f, seed, jitter, flat, c * 0.75f);
            }

            /// <summary>두 점을 잇는 네모난 막대.</summary>
            public void Bar(Vector3 a, Vector3 b, float thick, Color c, Surf s = Surf.Metal, float wide = 0f)
            {
                var d = b - a;
                float len = d.magnitude, flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                var m = (a + b) * 0.5f;
                B(m.x, m.y, m.z, wide > 0f ? wide : thick, thick, len, c, s, -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            }

            // 겉에 붙인 판(유리, 이음매, 등)은 그림자를 드리우지 않는 그물에 담아 그림자 지도에 두 번 그리지 않는다

            /// <summary>평평한 네모 하나 (물건 기준 네 점, 아래 둘과 위 둘).</summary>
            public void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Color low, Color? high = null, float tex = 0f, Surf s = Surf.Metal)
            {
                if (Far && FarDetail.Hairline(Mathf.Max((b - a).magnitude, (c - d).magnitude), Mathf.Max((d - a).magnitude, (c - b).magnitude))) return;
                Of(s, 0f).Plate(W(a), W(b), W(c), W(d), m_R * outward, SurfMesh.Tone(low, tex), SurfMesh.Tone(high ?? low, tex));
            }

            /// <summary>앞(dir 1)이나 뒤(-1)를 보는 네모.</summary>
            public void Fz(float x, float y, float z, float w, float h, float dir, Color c, Color? high = null, float tex = 0f)
                => Q(new Vector3(x - w * 0.5f, y - h * 0.5f, z), new Vector3(x + w * 0.5f, y - h * 0.5f, z), new Vector3(x + w * 0.5f, y + h * 0.5f, z), new Vector3(x - w * 0.5f, y + h * 0.5f, z), Vector3.forward * dir, c, high, tex);

            /// <summary>옆을 보는 네모. x 의 부호가 바라보는 쪽이다.</summary>
            public void Fx(float x, float y, float z, float h, float d, Color c, Color? high = null, float tex = 0f)
                => Q(new Vector3(x, y - h * 0.5f, z - d * 0.5f), new Vector3(x, y - h * 0.5f, z + d * 0.5f), new Vector3(x, y + h * 0.5f, z + d * 0.5f), new Vector3(x, y + h * 0.5f, z - d * 0.5f), Vector3.right * x, c, high, tex);

            /// <summary>위를 보는 네모.</summary>
            public void Fy(float x, float y, float z, float w, float d, Color c, float tex = 0f, Surf s = Surf.Metal)
                => Q(new Vector3(x - w * 0.5f, y, z - d * 0.5f), new Vector3(x + w * 0.5f, y, z - d * 0.5f), new Vector3(x + w * 0.5f, y, z + d * 0.5f), new Vector3(x - w * 0.5f, y, z + d * 0.5f), Vector3.up, c, null, tex, s);

            /// <summary>앞이나 뒤를 보는 둥근 등.</summary>
            public void Eye(float x, float y, float z, float r, float dir, Color mid, Color rim, int sides = 8)
            {
                if (Far) { if (r < 0.045f) return; sides = FarDetail.Sides(sides, r); }
                Of(Surf.Metal, 0f).Round(W(new Vector3(x, y, z)), m_R * Vector3.right, m_R * Vector3.up, m_R * Vector3.forward * dir, r, sides, SurfMesh.Tone(mid, 0f), SurfMesh.Tone(rim, 0f));
            }

            /// <summary>옆을 보는 둥근 판.</summary>
            public void Dial(float x, float y, float z, float r, Color mid, Color rim, int sides = 10)
            {
                if (Far) { if (r < 0.045f) return; sides = FarDetail.Sides(sides, r); }
                Of(Surf.Metal, 0f).Round(W(new Vector3(x, y, z)), m_R * Vector3.forward, m_R * Vector3.up, m_R * Vector3.right * (x < 0f ? -1f : 1f), r, sides, SurfMesh.Tone(mid, 0f), SurfMesh.Tone(rim, 0f));
            }

            // ── 둥근 몸통 ──

            // 몸통 하나를 만드는 동안만 쓰는 자리
            static Vector3[] s_P = new Vector3[512];
            static Color[] s_C = new Color[512];
            static void Need(int n) { if (s_P.Length < n) { s_P = new Vector3[n]; s_C = new Color[n]; } }

            public void Sheet(Vector3[] p, Color[] c, int rows, int cols, bool wrap = false, bool flip = false, float crease = 0.72f, Surf s = Surf.Metal) => Of(s).Sheet(p, c, rows, cols, m_At, m_R, wrap, flip, crease);

            /// <summary>
            /// 단면을 앞뒤로 이은 차체. 바퀴집은 아래 선을 둥글게 도려낸다. 단면은 앞(+z)에서 뒤로 준다.
            /// dent 는 찌그러진 자리 (x, y, z), w 는 깊이. plain 이면 둘레의 점을 줄인다 (창이 차체 면에 바로 붙은 차에는 쓰지 않는다).
            /// </summary>
            public void Hull(Rib[] ribs, Arch[] arches, float sill, float flare, in Coat coat, Vector4 dent = default, bool plain = false)
            {
                const int Cols = 11;
                int rows = ribs.Length;
                Need(rows * Cols);
                for (int r = 0; r < rows; r++)
                {
                    var q = ribs[r];
                    float bot = sill, lip = -0.035f;
                    if (arches != null)
                        foreach (var a in arches)
                        {
                            float d = Mathf.Abs(q.Z - a.Z);
                            if (d > a.R + 0.001f) continue;
                            bot = Mathf.Max(sill, a.Y + Mathf.Sqrt(Mathf.Max(0f, a.R * a.R - d * d)));
                            lip = 0.02f;
                        }
                    float shoulder = q.Top - q.Edge, mid = bot > sill + 0.3f ? bot + 0.03f : sill + (shoulder - sill) * 0.5f;
                    if (mid > shoulder - 0.01f) mid = shoulder - 0.01f;
                    Put(r, 0, q.W + lip, bot, q.Z); Put(r, 1, q.W + flare, mid, q.Z); Put(r, 2, q.W, shoulder, q.Z);
                    Put(r, 3, q.W - q.Edge * 0.7f, q.Top - q.Edge * 0.12f, q.Z); Put(r, 4, q.W * 0.5f, Mathf.Lerp(q.Top, q.Crown, 0.72f), q.Z); Put(r, 5, 0f, q.Crown, q.Z);
                }
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < Cols; k++)
                    {
                        int i = r * Cols + k;
                        var p = s_P[i];
                        if (dent.w != 0f)
                        {
                            var d = p - new Vector3(dent.x, dent.y, dent.z);
                            float near = 1f - d.magnitude / 0.62f;
                            if (near > 0f) { near *= dent.w; p.x -= Mathf.Sign(p.x) * near * 0.8f; p.y -= near * 0.45f; p.z -= Mathf.Sign(p.z) * near; s_P[i] = p; }
                        }
                        s_C[i] = coat.At(p.x, p.y, p.z);
                    }
                var m = Of(Surf.Metal);
                int cols = Cols;
                if (plain)
                {
                    // 멀리서는 옆구리의 배와 어깨의 둥근 모서리를 건너뛴다
                    cols = s_FarHull.Length;
                    for (int r = 0; r < rows; r++) for (int k = 0; k < cols; k++) { s_P[r * cols + k] = s_P[r * Cols + s_FarHull[k]]; s_C[r * cols + k] = s_C[r * Cols + s_FarHull[k]]; }
                }
                m.Sheet(s_P, s_C, rows, cols, m_At, m_R, false, true);
                Cap(m, 0, cols, Vector3.forward); Cap(m, rows - 1, cols, Vector3.back);

                void Put(int r, int k, float x, float y, float z)
                {
                    s_P[r * Cols + k] = new Vector3(x, y, z);
                    s_P[r * Cols + Cols - 1 - k] = new Vector3(-x, y, z);
                }
            }

            static readonly int[] s_FarHull = { 0, 2, 4, 5, 6, 8, 10 };

            /// <summary>몸통 끝을 막는 판: 좌우로 마주 보는 점끼리 잇는다.</summary>
            void Cap(SurfMesh m, int row, int cols, Vector3 outward)
            {
                int a = row * cols, half = cols / 2;
                for (int k = 0; k < half; k++)
                {
                    int l = a + k, r = a + cols - 1 - k;
                    m.Plate(W(s_P[l]), W(s_P[r]), W(s_P[r - 1]), W(s_P[l + 1]), m_R * outward, s_C[l], s_C[l + 1]);
                }
            }

            static readonly float[] s_Near = { 1f, 0.29f, 0f };

            /// <summary>모서리가 둥근 네모를 층층이 쌓은 덩어리 (운전칸, 지붕, 엔진 덮개). 층은 아래에서 위로 준다.</summary>
            public void Stack(in Coat coat, bool top, params Tier[] tiers)
            {
                const int Cols = 13;
                int rows = tiers.Length;
                Need(rows * Cols);
                for (int r = 0; r < rows; r++)
                {
                    var t = tiers[r];
                    for (int k = 0; k < 12; k++)
                    {
                        int q = k / 3, j = k % 3;
                        // 모서리 넷을 차례로 돈다: 오른쪽 앞 → 오른쪽 뒤 → 왼쪽 뒤 → 왼쪽 앞. near 는 모서리 안에서 옆면까지 남은 몫
                        int g = q % 2 == 0 ? j : 2 - j;
                        float x = (q < 2 ? 1f : -1f) * (t.X - t.R * s_Near[g]), z = q == 0 || q == 3 ? t.Z1 - t.R * s_Near[2 - g] : t.Z0 + t.R * s_Near[2 - g];
                        Put(r * Cols + k, x, t.Y, z, coat);
                    }
                    s_P[r * Cols + 12] = s_P[r * Cols]; s_C[r * Cols + 12] = s_C[r * Cols];
                }
                var m = Of(Surf.Metal);
                m.Sheet(s_P, s_C, rows, Cols, m_At, m_R, true);
                if (!top) return;
                int o = (rows - 1) * Cols;
                // 윗면: 네 모서리를 잇는 띠 셋
                for (int k = 0; k < 5; k++)
                {
                    int a = o + k, b = o + 11 - k;
                    m.Plate(W(s_P[a]), W(s_P[b]), W(s_P[b - 1]), W(s_P[a + 1]), m_R * Vector3.up, s_C[a], s_C[a + 1]);
                }
            }

            static void Put(int i, Vector3 p, in Coat coat) { s_P[i] = p; s_C[i] = coat.At(p.x, p.y, p.z); }
            static void Put(int i, float x, float y, float z, in Coat coat) { s_P[i] = new Vector3(x, y, z); s_C[i] = coat.At(x, y, z); }

            /// <summary>통의 겉면 위 한 점: 앞뒤 자리 z, 오른쪽에서 위로 잰 각도(도). off 만큼 밖으로 뜬다.</summary>
            public static Vector3 On(Hoop[] l, float z, float deg, float off)
            {
                int i = 1;
                while (i < l.Length - 1 && l[i].Z > z) i++;
                float t = Mathf.Clamp01((l[i - 1].Z - z) / Mathf.Max(0.001f, l[i - 1].Z - l[i].Z)), a = deg * Mathf.Deg2Rad;
                return new Vector3(Mathf.Cos(a) * (Mathf.Lerp(l[i - 1].X, l[i].X, t) + off), Mathf.Lerp(l[i - 1].Y, l[i].Y, t) + Mathf.Sin(a) * (Mathf.Lerp(l[i - 1].H, l[i].H, t) + off), z);
            }

            /// <summary>마디를 앞(+z)에서 뒤로 이은 둥근 통 (비행기 몸통, 기름통). 양 끝을 막을지 고른다.</summary>
            public void Tube(in Coat coat, int sides, bool front, bool back, float x, params Hoop[] l)
            {
                int cols = sides + 1, rows = l.Length;
                Need(rows * cols);
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = k % sides * Mathf.PI * 2f / sides;
                        Put(r * cols + k, x + Mathf.Cos(a) * l[r].X, l[r].Y + Mathf.Sin(a) * l[r].H, l[r].Z, coat);
                    }
                var m = Of(Surf.Metal);
                m.Sheet(s_P, s_C, rows, cols, m_At, m_R, true, true);
                if (front) End(0, Vector3.forward);
                if (back) End(rows - 1, Vector3.back);

                void End(int r, Vector3 outward)
                {
                    int o = r * cols;
                    for (int k = 0; k < sides / 2 - 1; k++) m.Plate(W(s_P[o + k]), W(s_P[o + sides - 1 - k]), W(s_P[o + sides - 2 - k]), W(s_P[o + k + 1]), m_R * outward, s_C[o + k], s_C[o + k + 1]);
                }
            }

            /// <summary>날개: 뿌리와 끝의 앞뒤 선(앞 z, 뒤 z)을 잇는 납작한 마름모꼴. a·b 는 뿌리와 끝의 가운데, c0·c1 은 앞뒤 길이, t0·t1 은 두께. 두께 쪽은 thick 이다.</summary>
            public void Foil(Vector3 a, Vector3 b, float c0, float c1, float t0, float t1, Vector3 thick, in Coat coat)
            {
                Need(28);
                for (int r = 0; r < 2; r++)
                {
                    var o = r == 0 ? a : b;
                    float c = r == 0 ? c0 : c1, t = (r == 0 ? t0 : t1) * 0.5f;
                    var z = Vector3.forward * c;
                    Put(r * 7, o + z * 0.5f, coat); Put(r * 7 + 1, o + z * 0.32f + thick * t, coat); Put(r * 7 + 2, o - z * 0.1f + thick * t, coat); Put(r * 7 + 3, o - z * 0.5f, coat); Put(r * 7 + 4, o - z * 0.1f - thick * t, coat); Put(r * 7 + 5, o + z * 0.32f - thick * t, coat);
                    s_P[r * 7 + 6] = s_P[r * 7]; s_C[r * 7 + 6] = s_C[r * 7];
                }
                var m = Of(Surf.Metal);
                // 감는 쪽은 날개가 뻗은 쪽에 달렸다
                bool flip = Vector3.Dot(Vector3.Cross(-Vector3.forward, b - a), thick) < 0f;
                m.Sheet(s_P, s_C, 2, 7, m_At, m_R, true, flip, 0.9f);
                var end = m_R * (b - a);
                m.Plate(W(s_P[7]), W(s_P[8]), W(s_P[12]), W(s_P[7]), end, s_C[7], s_C[8]); m.Plate(W(s_P[8]), W(s_P[9]), W(s_P[11]), W(s_P[12]), end, s_C[8], s_C[9]); m.Plate(W(s_P[9]), W(s_P[10]), W(s_P[11]), W(s_P[9]), end, s_C[9], s_C[10]);
            }

            // ── 바퀴 ──

            /// <summary>바퀴의 옆모습: 바깥 면에서 들어간 깊이(너비의 몫)와 반지름(바퀴의 몫).</summary>
            static readonly (float o, float r)[] s_Light = { (1f, 0.94f), (0.1f, 1f), (0f, 0.9f), (0.02f, 0.62f), (0.22f, 0.54f), (0.1f, 0f) },
                s_FarLight = { (1f, 0.92f), (0.06f, 1f), (0.02f, 0.58f), (0.1f, 0f) }, s_FarHeavy = { (1f, 0.5f), (1f, 0.94f), (0.06f, 1f), (0f, 0.64f), (0.06f, 0.56f), (0.16f, 0f) },
                s_Heavy = { (1f, 0.6f), (1f, 0.92f), (0.86f, 1f), (0.56f, 1f), (0.5f, 0.965f), (0.44f, 1f), (0.14f, 1f), (0f, 0.92f), (0f, 0.62f), (0.05f, 0.58f), (0.34f, 0.5f), (0.34f, 0.24f), (0.08f, 0.2f), (0.06f, 0f) };

            /// <summary>
            /// 바퀴 하나. x 는 바깥 면의 자리이고 부호가 바라보는 쪽이다. heavy 면 홈과 휠 나사까지 그린다.
            /// flat 이면 바람이 빠져 주저앉는다. bare 면 타이어 없이 쇠만 남은 것.
            /// </summary>
            public void Wheel(float x, float y, float z, float r, float wide, bool heavy = false, bool flat = false, Color? rim = null, int sides = 10, bool bare = false)
            {
                if (Far) sides = Mathf.Min(sides, 8);
                var prof = Far ? heavy ? s_FarHeavy : s_FarLight : heavy ? s_Heavy : s_Light;
                int rows = prof.Length, cols = sides + 1, steel = Far ? heavy ? 4 : 2 : heavy ? 9 : 4;
                bool shade = heavy;
                if (Far) heavy = false;
                float side = x < 0f ? -1f : 1f, hub = flat ? y - r * 0.17f : y, floor = y - r + 0.005f;
                if (bare) { r *= 0.66f; }
                Need(rows * cols);
                Color rubber = SurfMesh.Tone(Rubber * 1.15f, 0.2f), wall = SurfMesh.Tone(Rubber * 1.7f, 0.3f), metal = SurfMesh.Tone(rim ?? Rim, 0.3f), deep = SurfMesh.Tone((rim ?? Rim) * 0.5f, 0.3f), burnt = SurfMesh.Tone(new Color(0.3f, 0.2f, 0.14f), 0.7f);
                for (int i = 0; i < rows; i++)
                {
                    float px = x - side * prof[i].o * wide, pr = prof[i].r * r;
                    var c = bare ? burnt : i >= steel ? (i == steel || heavy && i == 10 ? deep : metal) : i == 0 || heavy && i == 4 ? rubber : prof[i].o <= 0.02f ? wall : rubber;
                    bool groove = !bare && prof[i].o > 0.05f && i < steel;
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = (k % sides + 0.5f) * Mathf.PI * 2f / sides, gy = hub + Mathf.Sin(a) * pr, out_ = 0f;
                        if (flat && gy < floor) { gy = floor; out_ = i > 0 && i < steel ? side * 0.03f : 0f; }
                        s_P[i * cols + k] = new Vector3(px + out_, gy, z + Mathf.Cos(a) * pr);
                        s_C[i * cols + k] = groove && k % 2 == 1 ? c * 1.9f : c;
                        if (groove && k % 2 == 1) s_C[i * cols + k].a = c.a;
                    }
                }
                // 승용차 바퀴의 그림자는 차체 그림자에 묻히므로 드리우지 않는다
                Of(Surf.Metal, shade ? 9f : 0f).Sheet(s_P, s_C, rows, cols, m_At, m_R, true, side > 0f);
            }

            /// <summary>앞뒤 바퀴 한 쌍 (좌우).</summary>
            public void Axle(float x, float z, float r, float wide, bool heavy = true, Color? rim = null, int sides = 12, int flat = 0)
            {
                Wheel(-x, r, z, r, wide, heavy, (flat & 1) != 0, rim, sides); Wheel(x, r, z, r, wide, heavy, (flat & 2) != 0, rim, sides);
                C(0, r, z, x * 1.7f, 0.06f, 0.06f, Dark, Surf.Metal, 0, 90, 6);
            }

            /// <summary>트랙터처럼 큰 바퀴의 비스듬한 돌기.</summary>
            public void Lugs(float x, float y, float z, float r, float wide, int n)
            {
                if (Far) return;
                float side = x < 0f ? -1f : 1f;
                for (int k = 0; k < n; k++)
                {
                    float a = k * 360f / n, t = a * Mathf.Deg2Rad;
                    B(x - side * wide * (k % 2 == 0 ? 0.28f : 0.72f), y + Mathf.Cos(t) * r * 1.01f, z + Mathf.Sin(t) * r * 1.01f, wide * 0.55f, 0.05f, 0.09f, Rubber * 1.5f, Surf.Metal, a, 0, 0, 0.2f);
                }
            }

            /// <summary>바퀴를 덮는 둥근 흙받기: 앞(0도)에서 위를 지나 뒤(180도)로 a0~a1 만큼.</summary>
            public void Guard(float x, float y, float z, float r, float wide, float a0, float a1, in Coat coat, int n = 6)
            {
                if (Far) n = Mathf.Max(3, n / 2);
                Need((n + 1) * 4);
                float side = x < 0f ? -1f : 1f;
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    Put(i * 4, x, y + s * (r - 0.05f), z + c * (r - 0.05f), coat); Put(i * 4 + 1, x, y + s * r, z + c * r, coat);
                    Put(i * 4 + 2, x - side * wide, y + s * r, z + c * r, coat); Put(i * 4 + 3, x - side * wide, y + s * (r - 0.05f), z + c * (r - 0.05f), coat);
                }
                Of(Surf.Metal).Sheet(s_P, s_C, n + 1, 4, m_At, m_R, false, side > 0f);
            }

            /// <summary>둥근 골판이나 삽날처럼 옆모습(z, y)을 좌우로 늘인 판. 양면을 모두 그린다.</summary>
            public void Band(float x0, float x1, in Coat coat, bool both, params Vector2[] l)
            {
                int n = l.Length;
                Need(n * 2);
                for (int i = 0; i < n; i++) { Put(i * 2, x0, l[i].y, l[i].x, coat); Put(i * 2 + 1, x1, l[i].y, l[i].x, coat); }
                Of(Surf.Metal).Sheet(s_P, s_C, n, 2, m_At, m_R);
                if (both) Of(Surf.Metal).Sheet(s_P, s_C, n, 2, m_At, m_R, false, true);
            }

            // ── 유리 ──

            /// <summary>운전칸 면에 낸 창 하나. broken 이면 가장자리에 조각만 남고 속이 비친다.</summary>
            public void Pane(in Cabin k, int side, float u0, float u1, float v0, float v1, bool broken = false, int seed = 0, float off = 0.012f)
            {
                var o = side == 0 ? Vector3.forward : side == 1 ? Vector3.back : side == 2 ? Vector3.left : Vector3.right;
                Pane(k.On(side, u0, v0, off), k.On(side, u1, v0, off), k.On(side, u1, v1, off), k.On(side, u0, v1, off), o, broken, seed);
            }

            public void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, bool broken = false, int seed = 0)
            {
                var m = Of(Surf.Metal, 0f);
                var n = m_R * outward;
                if (!broken)
                {
                    m.Plate(W(a), W(b), W(c), W(d), n, SurfMesh.Tone(GlassLow, 0f), SurfMesh.Tone(GlassHigh, 0f));
                    return;
                }
                var gloom = SurfMesh.Tone(Gloom, 0f); Color s0 = SurfMesh.Tone(Shard, 0f), s1 = SurfMesh.Tone(Shard * 0.6f, 0f);
                m.Plate(W(a), W(b), W(c), W(d), n, gloom, gloom);
                var mid = (a + b + c + d) * 0.25f;
                var push = outward * 0.006f;
                var at = new[] { a, b, c, d };
                for (int i = 0; i < 4; i++)
                {
                    // 모서리마다 길이가 다른 조각
                    Vector3 p = at[i], q = at[(i + 1) % 4];
                    float k0 = 0.25f + (seed * 7 + i * 5) % 6 * 0.09f, k1 = 0.2f + (seed * 3 + i * 7) % 5 * 0.09f;
                    var e = p + (q - p) * k0;
                    var t = p + (mid - p) * (0.35f + k1) + push;
                    m.Plate(W(p + push), W(e + push), W(t), W(t), n, i % 2 == 0 ? s0 : s1, s1);
                }
            }
        }
    }
}
