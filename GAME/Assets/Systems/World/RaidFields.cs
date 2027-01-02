using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 넓은 들판과 길가: 땅 빛깔의 얼룩과 눈밭의 결, 풀 무더기, 마른 대, 덤불, 그루터기, 쓰러진 가지, 흙더미, 길섶의 자갈과 도랑,
    /// 길 가장자리 금에 난 풀, 버려진 물건. 겉모습뿐이라 충돌도 길찾기도 바뀌지 않고, 자리마다 제 난수(<see cref="SeedBits"/>)를 쓴다.
    /// 엄폐물로 보이지 않게 속이 찬 것은 무릎 아래 높이로만 둔다.
    /// 50m 칸마다 그물 한 장으로 합쳐, 작은 살림(RaidClutter)과 함께 주인공이 다가가는 칸부터 만들고 가까운 칸만 그린다.
    /// 칸에 걸친 것은 이웃한 두 칸이 같은 셈으로 같은 꼭짓점을 얻으므로 이음매가 벌어지지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>땅 빛깔 겹과 얼룩의 높이. 오솔길(0.039)보다 낮아야 길을 덮지 않는다.</summary>
        const float ToneY = 0.016f, StainY = 0.022f;

        FieldMesh m_F;
        /// <summary>그리지 않고 난수만 뽑을 때 쓰는 빈 그물.</summary>
        static readonly FieldMesh s_NoField = new FieldMesh { Off = true };
        /// <summary>땅 빛깔을 정하는 그물의 눈 크기 (m). 눈밭의 결은 넓어 성기게 짠다.</summary>
        float ToneStep => Snowy ? 2.5f : 1.25f;

        // ── 그물 ───────────────────────────────

        /// <summary>한 칸의 그물. 꼭짓점을 나눠 쓰고 꼭짓점마다 빛깔과 법선을 따로 주어, 얼룩의 가장자리가 땅빛으로 스며든다.</summary>
        sealed class FieldMesh
        {
            static readonly bool s_Linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            public bool Off;
            readonly List<Vector3> m_V = new List<Vector3>(), m_N = new List<Vector3>();
            readonly List<Color> m_C = new List<Color>();
            readonly List<int> m_T = new List<int>();

            public int Vert(Vector3 p, Vector3 n, Color c, float tex)
            {
                if (Off) return 0;
                if (s_Linear) c = c.linear;
                c.a = tex;
                m_V.Add(p); m_N.Add(n); m_C.Add(c);
                return m_V.Count - 1;
            }

            public bool Any => m_T.Count > 0;
            public void Face(int a, int b, int c) { if (Off) return; m_T.Add(a); m_T.Add(b); m_T.Add(c); }

            /// <summary>
            /// 스며드는 얼룩이나 낮은 둔덕: 가운데에서 반까지는 inner, 가장자리는 outer 가 주는 땅빛. h 는 가운데 높이.
            /// lean 은 가운데 법선의 기울기 (눈밭에서는 기운 면만 제 빛깔이 보인다). rim 은 가장자리의 무늬 세기 (물과 얼음 위에서는 0).
            /// </summary>
            public void Soft(Vector3 p, float rx, float rz, float yaw, int sides, float h, Color inner, System.Func<Vector3, Color> outer, float tex, System.Random rng, Vector3 lean = default, float rim = 1f)
            {
                var r = Quaternion.Euler(0, yaw, 0);
                int c = Vert(p + Vector3.up * h, (Vector3.up + lean).normalized, inner, tex);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides, k = 0.78f + (float)rng.NextDouble() * 0.44f;
                    var d = r * new Vector3(Mathf.Cos(a) * rx * k, 0, Mathf.Sin(a) * rz * k);
                    float run = Mathf.Max(0.05f, d.magnitude);
                    Vert(p + d * 0.55f + Vector3.up * h * 0.66f, (Vector3.up + lean + d / run * (h * 1.3f / run)).normalized, inner, tex);
                    Vert(p + d, (Vector3.up + d / run * (h * 0.25f / run)).normalized, outer(p + d), rim);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = c + 1 + i * 2, b = c + 1 + (i + 1) % sides * 2;
                    Face(c, b, a);
                    Face(a, b, b + 1); Face(a, b + 1, a + 1);
                }
            }

            /// <summary>양면 풀잎 (꼭짓점 셋). 법선은 땅과 같은 빛을 받도록 위를 보고, 눈밭에서 제 빛깔을 보이려면 따로 준다.</summary>
            public void Blade(Vector3 root, Vector3 tip, Vector3 side, Color c0, Color c1, Vector3? normal = null)
            {
                var n = normal ?? Vector3.up;
                int i = Vert(root - side, n, c0, 0.3f);
                Vert(root + side, n, c0, 0.3f); Vert(tip, n, c1, 0.3f);
                Face(i, i + 2, i + 1); Face(i, i + 1, i + 2);
            }

            /// <summary>세모 기둥 (가지와 마른 대). 옆면 법선이라 눈밭에서도 제 빛깔이 보인다.</summary>
            public void Twig(Vector3 a, Vector3 b, float r0, float r1, Color c0, Color c1)
            {
                var along = (b - a).normalized;
                var u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var w = Vector3.Cross(along, u);
                int i = m_V.Count;
                for (int k = 0; k < 3; k++)
                {
                    float t = k * 2.0944f + 0.5f;
                    var n = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                    Vert(a + n * r0, n, c0, 0.3f); Vert(b + n * r1, n, c1, 0.3f);
                }
                for (int k = 0; k < 3; k++)
                {
                    int p = i + k * 2, q = i + (k + 1) % 3 * 2;
                    Face(p, q, p + 1); Face(p + 1, q, q + 1);
                }
            }

            /// <summary>자갈 한 알: 다섯 모 난 낮은 뿔.</summary>
            public void Pebble(Vector3 p, float s, float yaw, Color c)
            {
                int top = Vert(p + Vector3.up * s * 0.5f, Vector3.up, c * 1.1f, 0.3f);
                for (int k = 0; k < 5; k++)
                {
                    float a = yaw + k * 1.2566f;
                    var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * 0.75f);
                    Vert(p + d * s * 0.62f, (d + Vector3.up * 0.35f).normalized, c * (0.68f + k % 2 * 0.12f), 0.3f);
                }
                for (int k = 0; k < 5; k++) Face(top, top + 1 + (k + 1) % 5, top + 1 + k);
            }

            /// <summary>바닥에 붙은 가는 네모 (금).</summary>
            public void Line(Vector3 a, Vector3 b, float wide, Color c)
            {
                var d = (b - a).normalized;
                var s = new Vector3(d.z, 0, -d.x) * wide * 0.5f;
                int i = Vert(a - s, Vector3.up, c, 0.2f);
                Vert(b - s, Vector3.up, c, 0.2f); Vert(b + s, Vector3.up, c, 0.2f); Vert(a + s, Vector3.up, c, 0.2f);
                Face(i, i + 1, i + 2); Face(i, i + 2, i + 3);
            }

            /// <summary>
            /// 모은 것을 굽고 비운다 (자리는 다음 칸이 다시 쓴다). topFirst: 나중에 담은(위에 얹힌) 세모부터 그려 밑에 깔린 자리를 두 번 칠하지 않는다.
            /// 겹치는 것끼리 높이가 다를 때만 쓴다 (같은 높이면 위아래가 바뀐다).
            /// </summary>
            public Mesh Bake(string name, bool topFirst = false)
            {
                if (m_T.Count == 0) { m_V.Clear(); m_N.Clear(); m_C.Clear(); return null; }
                var m = new Mesh { name = name };
                if (m_V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(m_V); m.SetNormals(m_N); m.SetColors(m_C);
                if (topFirst)
                    for (int i = 0, j = m_T.Count - 3; i < j; i += 3, j -= 3)
                        for (int k = 0; k < 3; k++) (m_T[i + k], m_T[j + k]) = (m_T[j + k], m_T[i + k]);
                m.SetTriangles(m_T, 0);
                m_V.Clear(); m_N.Clear(); m_C.Clear(); m_T.Clear();
                return m;
            }
        }

        /// <summary>이제부터 그릴 것이 놓일 자리 (<see cref="BitsAt"/> 과 같고 들판의 그물도 함께 고른다).</summary>
        void FieldTo(Vector3 p) { BitsAt(p); m_F = m_Mute ? s_NoField : m_Clutter.Field; }

        // ── 짓기 ───────────────────────────────

        /// <summary>길섶의 것이 길 가장자리에서 떨어지는 가장 먼 거리 (m). 이 안의 칸에서만 그 길을 살핀다.</summary>
        const float VergeReach = 8f;

        /// <summary>출격할 때 한 번: 칸마다 나눠 만들 때 물을 것들을 적어 둔다.</summary>
        void SurveyFields(MapPlan plan, ClutterStore c)
        {
            foreach (var q in m_Worn) Busy(q.x, q.z, q.y * 0.9f, c.Worn);
            c.Shut = ShutGround(plan);
            void Reach(PlanRoad q, int n)
            {
                int lo = PropKit.CellAt(new Vector3(q.X0 - VergeReach, 0f, q.Z0 - VergeReach)), hi = PropKit.CellAt(new Vector3(q.X1 + VergeReach, 0f, q.Z1 + VergeReach));
                for (int cx = lo / PropKit.Cells; cx <= hi / PropKit.Cells; cx++)
                    for (int cz = lo % PropKit.Cells; cz <= hi % PropKit.Cells; cz++) Enlist(c.Roads, cx * PropKit.Cells + cz, n);
            }
            for (int n = 0; n < plan.Roads.Count; n++) Reach(plan.Roads[n], n);
            for (int n = 0; n < plan.Paved.Count; n++) Reach(plan.Paved[n], ~n);
        }

        /// <summary>한 칸의 들판과 길섶 (작은 살림의 그물과 빈자리 표를 함께 쓴다).</summary>
        IEnumerable<float> DressFields(ClutterStore c, int cell)
        {
            var box = PropKit.CellBounds(cell);
            for (float x = -HalfSize + 4f; x < HalfSize - 4f; x += 7f)
            {
                if (x < box.min.x - 3f || x > box.max.x + 3f) continue;
                for (float z = -HalfSize + 4f; z < HalfSize - 4f; z += 7f) if (z > box.min.z - 3f && z < box.max.z + 3f) FieldSpot(c.Plan, x, z);
                yield return 0.3f;
            }
            if (c.Roads[cell] == null) yield break;
            foreach (int n in c.Roads[cell])
            {
                Roadside(c.Plan, n >= 0 ? c.Plan.Roads[n] : c.Plan.Paved[~n], n, box);
                yield return 0.8f;
            }
        }

        /// <summary>later 는 그리는 차례 (넓게 깔린 땅 빛깔만 뒤로 미룬다).</summary>
        void BakeField(FieldMesh f, Transform under, string name, int later = 0)
        {
            var mesh = f.Bake(name);
            if (mesh == null) return;
            m_Meshes.Add(mesh);
            PropKit.Hang(mesh, under, Surf.Grass, false, false, later);
        }

        // ── 땅 빛깔 ─────────────────────────────

        static float Ease(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }

        /// <summary>풀이 우거진 정도 0~1. 풀잎(<see cref="SowMeadow"/>)과 같은 잡음이라 짙은 땅과 긴 풀이 한자리에 온다.</summary>
        float Lush(float x, float z)
        {
            float u = x + HalfSize, v = z + HalfSize, seed = Map.Plan.LookSeed % 89 * 2.7f;
            return Ease(0.36f, 0.7f, Mathf.PerlinNoise(u * 0.045f + seed, v * 0.045f) * 0.65f + Mathf.PerlinNoise(u * 0.19f, v * 0.19f + seed) * 0.35f);
        }

        /// <summary>그 자리의 땅빛. 돌려주는 값은 바탕과 다른 정도 (0 이면 그리지 않아도 된다).</summary>
        float GroundTone(float x, float z, out Color c)
        {
            float u = x + HalfSize, v = z + HalfSize, seed = Map.Plan.LookSeed % 71 * 1.9f;
            float lush = Lush(x, z), fine = Mathf.PerlinNoise(u * 0.46f + seed, v * 0.46f);
            float deep = Ease(0.5f, 0.95f, lush);
            float dry = Ease(0.5f, 0.68f, Mathf.PerlinNoise(u * 0.07f + 31f, v * 0.07f + seed) * 0.6f + fine * 0.4f) * (1f - deep);
            float bare = Ease(0.6f, 0.72f, Mathf.PerlinNoise(u * 0.13f + seed, v * 0.13f + 57f) * 0.68f + fine * 0.32f) * (1f - deep);
            var g = m_Look.Grass;
            c = Color.Lerp(g, new Color(g.r * 0.68f, g.g * 0.84f, g.b * 0.68f), deep * (0.55f + 0.45f * fine));
            c = Color.Lerp(c, Color.Lerp(g, new Color(0.62f, 0.53f, 0.3f), 0.55f), dry * 0.8f);
            c = Color.Lerp(c, m_Look.Dirt, bare * 0.75f);
            return Mathf.Max(deep, Mathf.Max(dry, bare));
        }

        /// <summary>얼룩의 가장자리가 스며들 땅빛.</summary>
        Color GroundAt(Vector3 p)
        {
            if (Snowy) return m_Look.Grass;
            GroundTone(p.x, p.z, out var c);
            return c;
        }

        /// <summary>바람이 눈밭에 새긴 결의 높이. 바람 부는 쪽으로 길게 눕는다.</summary>
        float SnowWave(float x, float z)
        {
            float a = (x * 0.94f + z * 0.34f + 900f), b = (z * 0.94f - x * 0.34f + 900f);
            return Mathf.PerlinNoise(a * 0.055f, b * 0.17f) * 1.1f + Mathf.PerlinNoise(a * 0.13f + 40f, b * 0.33f) * 0.5f;
        }

        int ToneCount => Mathf.CeilToInt(HalfSize * 2f / ToneStep);

        /// <summary>땅 빛깔을 칠하지 않는 눈: 길, 포장, 물, 건물이 덮은 곳.</summary>
        bool[] ShutGround(MapPlan plan)
        {
            float step = ToneStep;
            int n = ToneCount;
            var shut = new bool[n * n];
            void Shut(float x0, float z0, float x1, float z1)
            {
                int ax = Mathf.Max(0, Mathf.FloorToInt((x0 + HalfSize) / step)), bx = Mathf.Min(n - 1, Mathf.FloorToInt((x1 + HalfSize) / step));
                int az = Mathf.Max(0, Mathf.FloorToInt((z0 + HalfSize) / step)), bz = Mathf.Min(n - 1, Mathf.FloorToInt((z1 + HalfSize) / step));
                for (int x = ax; x <= bx; x++) for (int z = az; z <= bz; z++) shut[x * n + z] = true;
            }
            foreach (var l in new[] { plan.Paved, plan.Roads, plan.Rails, plan.Waters, plan.Ice }) foreach (var q in l) Shut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in plan.Bridges) Shut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var q in plan.Marks) if (q.Look == MarkLook.Turf || q.Look == MarkLook.Sand) Shut(q.X0, q.Z0, q.X1, q.Z1);
            foreach (var b in plan.Buildings) Shut(b.X0, b.Z0, b.X1, b.Z1);
            return shut;
        }

        /// <summary>한 칸의 땅 위에 얇은 그물을 덮어 빛깔(눈밭은 법선)을 달리한다. 바탕과 거의 같은 눈은 비워 겹쳐 그리는 넓이를 줄인다.</summary>
        IEnumerable<float> PaintGround(ClutterStore store, int cell)
        {
            float step = ToneStep;
            int n = ToneCount, per = Mathf.RoundToInt(PropKit.Cell / step);
            var shut = store.Shut;
            var f = store.Field;
            bool Closed(int x, int z) => x < 0 || z < 0 || x >= n || z >= n || shut[x * n + z];
            var low = PropKit.CellBounds(cell).min;
            int x0 = Mathf.RoundToInt((low.x + HalfSize) / step), z0 = Mathf.RoundToInt((low.z + HalfSize) / step);
            int ax = Mathf.Max(0, x0), bx = Mathf.Min(n, x0 + per), az = Mathf.Max(0, z0), bz = Mathf.Min(n, z0 + per);
            if (ax >= bx || az >= bz) yield break;
            int w = bz - az + 1, all = (bx - ax + 1) * w;
            var tone = new Color[all];
            var lean = new Vector3[all];
            var far = new bool[all];
            var at = new int[all];
            for (int x = ax; x <= bx; x++)
            {
                if (x % 4 == 0) yield return 0.7f * (x - ax) / per;
                for (int z = az; z <= bz; z++)
                {
                    int i = (x - ax) * w + z - az;
                    tone[i] = m_Look.Grass; lean[i] = Vector3.up; at[i] = -1;
                    // 길과 물에 닿은 꼭짓점은 바탕 그대로 두어 가장자리가 스며들게 한다
                    if (Closed(x, z) || Closed(x - 1, z) || Closed(x, z - 1) || Closed(x - 1, z - 1)) continue;
                    float px = x * step - HalfSize, pz = z * step - HalfSize;
                    if (Snowy)
                    {
                        float h = SnowWave(px, pz), sx = (h - SnowWave(px + 0.7f, pz)) * 2.2f, sz = (h - SnowWave(px, pz + 0.7f)) * 2.2f;
                        lean[i] = new Vector3(sx, 1f, sz).normalized;
                        far[i] = sx * sx + sz * sz > 0.004f;
                    }
                    else far[i] = GroundTone(px, pz, out tone[i]) > 0.06f;
                }
            }
            yield return 0.8f;
            for (int x = ax; x < bx; x++)
                for (int z = az; z < bz; z++)
                {
                    int a = (x - ax) * w + z - az, b = a + 1, c = a + w + 1, d = a + w;
                    if (shut[x * n + z] || !(far[a] || far[b] || far[c] || far[d])) continue;
                    int V(int i, int vx, int vz) => at[i] >= 0 ? at[i] : at[i] = f.Vert(new Vector3(vx * step - HalfSize, ToneY, vz * step - HalfSize), lean[i], tone[i], 1f);
                    int va = V(a, x, z), vb = V(b, x, z + 1), vc = V(c, x + 1, z + 1), vd = V(d, x + 1, z);
                    // 대각선 방향을 번갈아 두어 얼룩이 한쪽으로 쏠려 보이지 않게 한다
                    if ((x + z) % 2 == 0) { f.Face(va, vb, vc); f.Face(va, vc, vd); }
                    else { f.Face(va, vb, vd); f.Face(vb, vc, vd); }
                }
            yield return 0.9f;
        }

        // ── 조각 ───────────────────────────────

        static readonly Color s_Hay = new Color(0.7f, 0.62f, 0.38f), s_Gravel = new Color(0.5f, 0.48f, 0.44f), s_RustTone = new Color(0.43f, 0.26f, 0.17f), s_PitTone = new Color(0.58f, 0.65f, 0.76f);
        /// <summary>눈을 걷어 낸 것처럼 보이게 하는 기울기 (겉면 셰이더는 위를 보는 면에만 눈을 덮는다).</summary>
        static readonly Vector3 s_Pit = new Vector3(1.8f, 0f, 3.2f);

        /// <summary>한 포기에서 벌어진 긴 풀.</summary>
        void Tussock(Vector3 p, int blades, float h, Color root, Color tip)
        {
            for (int k = 0; k < blades; k++)
            {
                float a = (k + Bd(-0.4f, 0.4f)) * 6.283f / blades, s = h * Bd(0.6f, 1.1f), lean = Bd(0.25f, 0.6f);
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                m_F.Blade(p + d * 0.05f, p + d * s * lean + Vector3.up * s, new Vector3(-d.z, 0, d.x) * Mathf.Lerp(0.04f, 0.085f, h), root, BdV(tip, 0.12f));
            }
        }

        /// <summary>선 채로 마른 대. 끝에 이삭이 달린 것도 있다.</summary>
        void Stalks(Fr f, int n, float spread, float h)
        {
            for (; n > 0; n--)
            {
                var p = f.W(Bd(-spread, spread), 0, Bd(-spread, spread));
                float s = h * Bd(0.6f, 1.15f);
                var tip = p + new Vector3(Bd(-0.22f, 0.22f) * s, s, Bd(-0.22f, 0.22f) * s);
                m_F.Twig(p, tip, 0.012f, 0.008f, s_Hay * 0.6f, s_Hay);
                if (BdC(0.55f)) m_F.Twig(tip, tip + (tip - p).normalized * 0.13f, 0.028f, 0.006f, s_RustTone, s_Hay * 0.8f);
            }
        }

        void Gravel(Fr f, int n, float rx, float rz, float size, Color c)
        {
            for (; n > 0; n--) m_F.Pebble(f.W(Bd(-rx, rx), 0.005f, Bd(-rz, rz)), size * Bd(0.5f, 1.5f), Bd(0f, 6.28f), BdV(c, 0.18f));
        }

        /// <summary>떨어진 가지: 굽은 줄기와 갈라진 잔가지.</summary>
        void FallenBranch(Fr f, bool leaves)
        {
            var bark = BdV(Bark, 0.15f);
            float len = Bd(0.5f, 0.85f), bend = Bd(-0.25f, 0.25f);
            Vector3 a = f.W(-len, 0.04f, 0), b = f.W(0, 0.09f, bend), c = f.W(len, 0.05f, bend * 0.4f);
            m_F.Twig(a, b, 0.05f, 0.038f, bark * 0.9f, bark); m_F.Twig(b, c, 0.038f, 0.014f, bark, bark * 1.1f);
            for (int k = m_Bit.Next(3, 6); k > 0; k--)
            {
                float t = Bd(-0.3f, 0.85f), side = k % 2 == 0 ? 1f : -1f, s = Bd(0.25f, 0.55f);
                var q = f.W(t * len, 0.07f, bend * (1f - Mathf.Abs(t)));
                var e = f.W(t * len + s * 0.7f, Bd(0.03f, 0.2f), bend * (1f - Mathf.Abs(t)) + side * s);
                m_F.Twig(q, e, 0.018f, 0.006f, bark, bark * 1.1f);
                if (!leaves) continue;
                var leaf = BdP(LeafColors(LayoutAt(f.P)));
                for (int i = 0; i < 3; i++)
                {
                    var o = new Vector3(Bd(-1f, 1f), 0, Bd(-1f, 1f)).normalized;
                    m_F.Blade(Vector3.Lerp(q, e, Bd(0.4f, 1f)), e + o * 0.16f, new Vector3(-o.z, 0, o.x) * 0.05f, leaf * 0.7f, BdV(leaf, 0.15f));
                }
            }
        }

        void Stump(Fr f)
        {
            float r = Bd(0.17f, 0.27f), h = Bd(0.16f, 0.3f);
            var bark = BdV(Bark, 0.12f);
            Bc(f, 0, h * 0.5f, 0, h, r * 1.18f, r, bark, EndGrain, 9, Bd(-4f, 4f));
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.57f + Bd(-0.4f, 0.4f);
                m_F.Twig(f.W(Mathf.Cos(a) * r, h * 0.35f, Mathf.Sin(a) * r), f.W(Mathf.Cos(a) * r * 2.3f, 0f, Mathf.Sin(a) * r * 2.3f), 0.065f, 0.02f, bark * 0.9f, bark * 0.8f);
            }
            // 도끼밥
            for (int k = m_Bit.Next(4, 9); k > 0; k--) m_F.Pebble(f.W(Bd(-0.8f, 0.8f), 0.005f, Bd(-0.8f, 0.8f)), 0.07f, Bd(0f, 6.28f), EndGrain);
        }

        /// <summary>무릎 높이의 낮은 덤불.</summary>
        void LowShrub(Fr f)
        {
            var leaves = LeafColors(LayoutAt(f.P));
            var green = BdP(leaves);
            for (int k = m_Bit.Next(2, 4); k > 0; k--)
            {
                float s = Bd(0.38f, 0.62f);
                var c = BdV(Color.Lerp(green, BdP(leaves), 0.25f), 0.1f);
                m_Bits.Blob(f.W(Bd(-0.4f, 0.4f), s * 0.24f, Bd(-0.35f, 0.35f)), new Vector3(s, s * 0.7f, s), Quaternion.Euler(0, Bd(0f, 360f), 0), c, Surf.Plaster, 0f, m_Bit.Next(9999), 0.25f, false, c * 0.45f);
            }
            for (int k = 0; k < 3; k++) Tussock(f.W(Bd(-0.6f, 0.6f), 0, Bd(-0.6f, 0.6f)), 6, Bd(0.3f, 0.55f), green * 0.6f, green * 1.25f);
        }

        /// <summary>두더지가 밀어 올린 흙더미 한 줄.</summary>
        void Molehills(Fr f)
        {
            var soil = m_Look.Dirt * 0.85f;
            for (int k = m_Bit.Next(2, 5); k > 0; k--)
            {
                float s = Bd(0.24f, 0.42f);
                var p = f.W(k * 0.95f - 2.4f, StainY, Bd(-0.3f, 0.3f));
                m_F.Soft(p, s * 1.5f, s * 1.4f, Bd(0f, 360f), 9, s * 0.45f, BdV(soil, 0.1f), GroundAt, 0.8f, m_Bit);
                for (int i = 0; i < 4; i++) m_F.Pebble(p + new Vector3(Bd(-s, s) * 1.5f, 0, Bd(-s, s) * 1.5f), Bd(0.04f, 0.09f), Bd(0f, 6.28f), soil * 0.9f);
            }
        }

        /// <summary>풀이 벗겨져 말라 갈라진 땅.</summary>
        void BareEarth(Fr f)
        {
            var soil = BdV(Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.12f), 0.08f);
            float r = Bd(0.9f, 1.7f);
            m_F.Soft(new Vector3(f.P.x, StainY, f.P.z), r, r * Bd(0.55f, 0.9f), Bd(0f, 360f), 12, 0f, soil, GroundAt, 1f, m_Bit);
            for (int k = m_Bit.Next(2, 4); k > 0; k--) CrackLine(f.W(Bd(-0.4f, 0.4f) * r, StainY + 0.005f - f.P.y, Bd(-0.3f, 0.3f) * r), soil * 0.62f, 3, 0.28f);
            Gravel(f, m_Bit.Next(4, 9), r * 0.8f, r * 0.6f, 0.08f, s_Gravel);
            for (int k = m_Bit.Next(2, 5); k > 0; k--)
            {
                float a = Bd(0f, 6.28f);
                Tussock(f.W(Mathf.Cos(a) * r * 0.9f, 0, Mathf.Sin(a) * r * 0.7f), 7, Bd(0.2f, 0.4f), m_Look.Grass * 0.6f, s_Hay);
            }
        }

        void CrackLine(Vector3 p, Color c, int parts, float step)
        {
            float a = Bd(0f, 6.28f);
            for (; parts > 0; parts--)
            {
                var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * step * Bd(0.6f, 1.3f);
                m_F.Line(p, q, Bd(0.018f, 0.04f), c);
                p = q; a += Bd(-0.9f, 0.9f);
            }
        }

        /// <summary>토끼풀이 번진 자리: 옅은 얼룩과 납작한 잎, 흰 꽃.</summary>
        void Clover(Fr f)
        {
            var g = m_Look.Grass;
            var leaf = new Color(g.r * 0.86f, g.g * 1.2f, g.b * 0.95f);
            float r = Bd(0.8f, 1.5f);
            m_F.Soft(new Vector3(f.P.x, StainY, f.P.z), r, r * 0.8f, Bd(0f, 360f), 11, 0f, leaf * 0.82f, GroundAt, 1f, m_Bit);
            for (int k = m_Bit.Next(12, 20); k > 0; k--)
            {
                float a = Bd(0f, 6.28f), d = Mathf.Sqrt(Bd(0f, 1f)) * r * 0.85f;
                var p = f.W(Mathf.Cos(a) * d, Bd(0.04f, 0.09f), Mathf.Sin(a) * d * 0.8f);
                float turn = Bd(0f, 2f);
                var c = BdV(leaf * 1.1f, 0.15f);
                for (int i = 0; i < 3; i++)
                {
                    var o = new Vector3(Mathf.Cos(turn + i * 2.09f), 0.15f, Mathf.Sin(turn + i * 2.09f));
                    m_F.Blade(p + o * 0.085f, p, new Vector3(-o.z, 0, o.x) * 0.045f, c, c * 0.7f);
                }
                if (BdC(0.3f)) m_F.Pebble(p + Vector3.up * 0.05f, 0.05f, turn, s_Stuffing);
            }
        }

        /// <summary>사람이 버리고 간 것 하나.</summary>
        void Castoff(Fr f)
        {
            switch (m_Bit.Next(10))
            {
                case 0: case 1:
                    // 반쯤 묻힌 헌 바퀴
                    Bc(f, 0, 0.05f, 0, 0.14f, 0.33f, 0.31f, Rubber * 1.5f, Rubber * 1.2f, 12, Bd(-9f, 9f), 0, Bd(-9f, 9f));
                    Bc(f, 0, 0.125f, 0, 0.012f, 0.18f, 0.18f, Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.3f) * 0.8f, null, 9);
                    for (int k = 0; k < 2; k++) Tussock(f.W(Bd(-0.15f, 0.15f), 0.08f, Bd(-0.15f, 0.15f)), 6, 0.4f, m_Look.Grass * 0.6f, m_Look.Grass * 1.4f);
                    break;
                case 2: case 3:
                    // 흩어진 널조각
                    for (int k = m_Bit.Next(2, 5); k > 0; k--) Bb(f, Bd(-0.4f, 0.4f), 0.02f + k * 0.012f, Bd(-0.4f, 0.4f), Bd(0.5f, 1.1f), 0.025f, 0.12f, BdV(s_Oak * 1.15f, 0.2f), Bd(-50f, 50f), 0, Bd(-2f, 2f));
                    break;
                case 4:
                    // 쓰러진 팻말
                    Bb(f, 0, 0.045f, 0, 0.62f, 0.025f, 0.4f, BdP(s_Cloths), 0, 3f); Bb(f, 0, 0.06f, 0, 0.5f, 0.006f, 0.06f, s_Paper, 0, 3f);
                    Bb(f, 0, 0.025f, -0.62f, 0.05f, 0.04f, 0.9f, s_Oak);
                    break;
                case 5: Bucket(f, s_RustTone); break;
                case 6:
                    // 바람 빠진 공
                    Bs(f, 0, 0.08f, 0, 0.24f, 0.17f, 0.24f, BdP(s_Petals)); Bb(f, 0, 0.1f, 0, 0.246f, 0.03f, 0.1f, s_Stuffing);
                    break;
                case 7: Shoes(f); break;
                case 8: DollLimb(f); if (BdC(0.5f)) DollHead(new Fr(f.W(0.45f, 0, 0.2f), Bd(0f, 360f))); break;
                default:
                    for (int k = m_Bit.Next(2, 4); k > 0; k--) Bottle(new Fr(f.W(Bd(-0.35f, 0.35f), 0, Bd(-0.35f, 0.35f)), Bd(0f, 360f)), true);
                    break;
            }
        }

        // ── 들판 ───────────────────────────────

        bool FieldFree(MapPlan plan, float x, float z, float r) => OpenGrass(plan, new Vector3(x, 0, z), r) && YardFree(plan, x, z, r) && !IsBusy(x, z, r, m_Clutter.Worn) && !plan.OnPath(x, z, r * 0.5f);

        void FieldSpot(MapPlan plan, float x, float z)
        {
            SeedBits(x, z, 11);
            x += Bd(-2.9f, 2.9f); z += Bd(-2.9f, 2.9f);
            var p = new Vector3(x, 0.005f, z);
            FieldTo(p);
            if (m_Mute || !FieldFree(plan, x, z, 0.8f)) return;
            var f = new Fr(p, Bd(0f, 360f));
            int roll = m_Bit.Next(100);
            if (Snowy) { SnowSpot(plan, f, roll); return; }
            var layout = LayoutAt(p);
            bool wild = layout == MapLayout.Woods || layout == MapLayout.Marsh;
            float lush = Lush(x, z);
            var root = m_Look.Grass * 0.58f;
            var tip = Color.Lerp(m_Look.Grass * 1.65f, s_Hay, Bd(0.1f, 0.6f) * (1.2f - lush * 0.6f));
            if (roll < 30 + 25 * lush)
            {
                // 한 무더기 안에서도 키가 다르다
                float h = Mathf.Lerp(0.3f, 0.75f, lush) * Bd(0.8f, 1.15f);
                for (int k = m_Bit.Next(3, 7); k > 0; k--) Tussock(f.W(Bd(-1f, 1f), 0, Bd(-0.9f, 0.9f)), m_Bit.Next(7, 12), h * Bd(0.5f, 1.15f), root, tip);
                if (BdC(0.3f)) Stalks(f, m_Bit.Next(3, 7), 0.8f, h * 1.3f);
            }
            else if (roll < 62)
            {
                if (lush < 0.45f) { if (BdC(0.65f)) BareEarth(f); else Stalks(f, m_Bit.Next(8, 15), 0.9f, 0.55f); }
                else Clover(f);
            }
            else if (roll < 70) LowShrub(f);
            else if (roll < 77) FallenBranch(f, BdC(0.5f));
            else if (roll < 83) Molehills(f);
            else if (roll < 89)
            {
                Gravel(f, m_Bit.Next(5, 10), 0.8f, 0.6f, 0.17f, wild ? Color.Lerp(s_Gravel, m_Look.Grass, 0.35f) : s_Gravel);
                for (int k = 0; k < 2; k++) Tussock(f.W(Bd(-0.6f, 0.6f), 0, Bd(-0.5f, 0.5f)), 7, 0.35f, root, tip);
            }
            else if (roll < (wild ? 95 : 91)) Stump(f);
            else if (roll < 96) Castoff(f);
        }

        void SnowSpot(MapPlan plan, Fr f, int roll)
        {
            if (roll < 30)
            {
                // 바람이 몰아 놓은 눈 둔덕: 끝이 땅으로 스며든다
                float yaw = 20f + Bd(-16f, 16f);
                for (int k = m_Bit.Next(1, 4); k > 0; k--)
                {
                    var q = f.W(Bd(-1.3f, 1.3f), 0, Bd(-1.3f, 1.3f));
                    if (FieldFree(plan, q.x, q.z, 0.9f)) m_F.Soft(new Vector3(q.x, StainY, q.z), Bd(1.3f, 2.4f), Bd(0.65f, 1.1f), yaw, 12, Bd(0.07f, 0.17f), s_Snow, GroundAt, 1f, m_Bit);
                }
                if (BdC(0.5f)) Stalks(f, m_Bit.Next(4, 9), 0.7f, 0.6f);
            }
            else if (roll < 50) Stalks(f, m_Bit.Next(7, 15), 0.9f, Bd(0.35f, 0.7f));
            else if (roll < 68) Tracks(plan, f, roll < 60);
            else if (roll < 77) FallenBranch(f, false);
            else if (roll < 84)
            {
                // 눈이 녹아 드러난 언 땅
                float r = Bd(0.5f, 1f);
                m_F.Soft(new Vector3(f.P.x, StainY, f.P.z), r, r * 0.7f, Bd(0f, 360f), 11, 0f, m_Look.Dirt * 1.15f, GroundAt, 1f, m_Bit, s_Pit);
                Gravel(f, m_Bit.Next(4, 8), r * 0.7f, r * 0.5f, 0.12f, new Color(0.42f, 0.44f, 0.48f));
                Stalks(f, 5, r * 0.8f, 0.35f);
            }
            else if (roll < 90) Gravel(f, m_Bit.Next(4, 8), 0.8f, 0.6f, 0.24f, new Color(0.42f, 0.44f, 0.48f));
            else if (roll < 93) Stump(f);
            else if (roll < 97) Castoff(f);
        }

        /// <summary>눈 위를 지나간 자국. 사람은 두 줄로 번갈아, 짐승은 작은 자국이 셋씩.</summary>
        void Tracks(MapPlan plan, Fr f, bool person)
        {
            float a = Bd(0f, 6.28f), turn = Bd(-0.09f, 0.09f);
            var p = f.P;
            for (int k = m_Bit.Next(9, 17); k > 0; k--)
            {
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var s = new Vector3(-d.z, 0, d.x);
                if (!FieldFree(plan, p.x, p.z, 0.3f)) return;
                float yaw = -a * Mathf.Rad2Deg;
                void Pit(Vector3 q, float rx, float rz) => m_F.Soft(new Vector3(q.x, StainY, q.z), rx, rz, yaw, 5, 0f, s_PitTone, GroundAt, 0.2f, m_Bit, s_Pit);
                if (person) Pit(p + s * (k % 2 == 0 ? 0.13f : -0.13f), 0.21f, 0.11f);
                else { Pit(p, 0.1f, 0.08f); Pit(p + d * 0.2f + s * 0.1f, 0.09f, 0.07f); Pit(p + d * 0.2f - s * 0.1f, 0.09f, 0.07f); }
                p += d * (person ? 0.42f : 0.62f);
                a += turn + Bd(-0.06f, 0.06f);
            }
        }

        // ── 길가 ───────────────────────────────

        /// <summary>길이나 포장(번호가 0보다 작은 것) 한 칸의 네 변(길은 긴 두 변)을 따라, box 안에 드는 자갈과 잡초, 도랑, 가장자리 금을 놓는다.</summary>
        void Roadside(MapPlan plan, PlanRoad r, int number, Bounds box)
        {
            bool road = number >= 0;
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            for (int e = 0; e < 4; e++)
            {
                bool alongX = e < 2;
                if (road && alongX != w > d) continue;
                float side = e % 2 == 0 ? -1f : 1f, edge = e == 0 ? r.Z0 : e == 1 ? r.Z1 : e == 2 ? r.X0 : r.X1;
                float s0 = alongX ? r.X0 : r.Z0, s1 = alongX ? r.X1 : r.Z1;
                float e0 = alongX ? box.min.z : box.min.x, e1 = alongX ? box.max.z : box.max.x, b0 = alongX ? box.min.x : box.min.z, b1 = alongX ? box.max.x : box.max.z;
                if (edge < e0 - VergeReach || edge > e1 + VergeReach) continue;
                bool main = road && MainRoad(r);
                for (float s = s0 + 1f; s < s1 - 0.5f; s += 3.2f)
                {
                    if (s < b0 - 2f || s > b1 + 2f) continue;
                    SeedBits(alongX ? s : edge, alongX ? edge : s, 12 + e);
                    Verge(plan, alongX, s + Bd(-0.9f, 0.9f), edge, side, main);
                    if (!(road && r.Dirt) && BdC(0.3f)) EdgeCrack(plan, alongX, s + Bd(-1f, 1f), edge, side);
                }
                if (road && s1 - s0 > 24f && Mathf.Min(w, d) >= 3f) Ditch(plan, number * 4 + e, alongX, s0, s1, edge, side, main);
            }
        }

        /// <summary>인도가 깔린 길은 그만큼 바깥에서 길섶이 시작한다.</summary>
        float VergeFrom(Vector3 p, bool main) => main && Town(LayoutAt(p)) ? WalkWidth + 0.35f : 0.35f;

        void Verge(MapPlan plan, bool alongX, float s, float edge, float side, bool main)
        {
            var p = On(alongX, s, edge + side * (VergeFrom(On(alongX, s, edge, 0), main) + Bd(0f, 1.1f)), 0.005f);
            if (!FieldFree(plan, p.x, p.z, 0.25f)) return;
            FieldTo(p);
            var f = new Fr(p, (alongX ? 0f : 90f) + Bd(-15f, 15f));
            int roll = m_Bit.Next(100);
            var stone = Snowy ? new Color(0.42f, 0.44f, 0.48f) : s_Gravel;
            if (roll < 34) Gravel(f, m_Bit.Next(6, 13), 1.1f, 0.35f, 0.1f, stone);
            else if (roll < 66)
            {
                if (Snowy) Stalks(f, m_Bit.Next(4, 9), 0.6f, 0.5f);
                else for (int k = m_Bit.Next(2, 5); k > 0; k--) Tussock(f.W(Bd(-1f, 1f), 0, Bd(-0.3f, 0.3f)), m_Bit.Next(6, 10), Bd(0.22f, 0.6f), m_Look.Grass * 0.58f, Color.Lerp(m_Look.Grass * 1.4f, s_Hay, Bd(0f, 0.6f)));
            }
            else if (roll < 76) Stalks(f, m_Bit.Next(5, 10), 0.6f, 0.6f);
            else if (roll < 80) FallenBranch(f, false);
            else if (roll < 83) Castoff(f);
            else if (roll < 87) Papers(f, m_Bit.Next(1, 4), 0.5f);
        }

        /// <summary>길 가장자리에서 안으로 뻗은 금과 그 틈의 풀.</summary>
        void EdgeCrack(MapPlan plan, bool alongX, float s, float edge, float side)
        {
            var p = On(alongX, s, edge - side * 0.12f, 0.0455f);
            // 다리와 겹친 길목에는 내지 않는다
            if (plan.InWater(p.x, p.z, 1f) || plan.Indoors(p.x, p.z, 0.3f) || plan.HitsItem(p.x, p.z, 0.2f) || Mathf.Abs(p.x) > HalfSize - 1f || Mathf.Abs(p.z) > HalfSize - 1f) return;
            foreach (var b in plan.Bridges) if (p.x > b.X0 - 1f && p.x < b.X1 + 1f && p.z > b.Z0 - 1f && p.z < b.Z1 + 1f) return;
            FieldTo(p);
            var dark = (OnPaving(p) ? m_Look.Concrete : m_Look.Asphalt) * 0.55f;
            var inward = On(alongX, 0, -side, 0);
            float a = Mathf.Atan2(inward.z, inward.x) + Bd(-0.8f, 0.8f);
            for (int k = m_Bit.Next(2, 6); k > 0; k--)
            {
                var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Bd(0.18f, 0.42f);
                m_F.Line(p, q, Bd(0.02f, 0.05f), dark);
                if (BdC(0.6f))
                {
                    var g = new Vector3((p.x + q.x) * 0.5f, 0.03f, (p.z + q.z) * 0.5f);
                    if (Snowy) Stalks(new Fr(g, 0), 2, 0.06f, 0.25f);
                    else Tussock(g, m_Bit.Next(4, 7), Bd(0.12f, 0.3f), m_Look.Grass * 0.55f, Color.Lerp(m_Look.Grass * 1.4f, s_Hay, Bd(0f, 0.5f)));
                }
                p = q; a += Bd(-0.8f, 0.8f);
            }
        }

        /// <summary>도랑이 지나는 토막들의 자리와 깊이 (0 이면 끊긴 곳).</summary>
        (Vector3[] line, float[] depth) DitchRun(MapPlan plan, bool alongX, float s0, float s1, float edge, float side, bool main)
        {
            float salt = Mathf.Repeat(edge * 0.37f + side * 3f + 500f, 211f);
            // 먼저 어디까지 이어지는지 본 뒤, 끊기는 자리로 갈수록 얕아지게 한다
            const float Step = 1.1f;
            int n = Mathf.Max(0, Mathf.FloorToInt((s1 - s0 - 4f) / Step));
            var depth = new float[n];
            var line = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float s = s0 + 2f + i * Step, run = Ease(0.5f, 0.58f, Mathf.PerlinNoise((s + 700f) * 0.028f, salt));
                if (run <= 0f) continue;
                float u = edge + side * (VergeFrom(On(alongX, s, edge, 0), main) + 1.75f + Mathf.PerlinNoise(s * 0.16f + 300f, salt + 9f) * 1.5f);
                line[i] = On(alongX, s, u, StainY + 0.002f);
                if (FieldFree(plan, line[i].x, line[i].z, 0.55f)) depth[i] = Mathf.Min(run, ((i > 0 ? depth[i - 1] : 0f) + 0.2f));
            }
            for (int i = n - 1; i >= 0; i--) depth[i] = Mathf.Min(depth[i], (i < n - 1 ? depth[i + 1] : 0f) + 0.2f);
            return (line, depth);
        }

        /// <summary>길을 따라 끊어졌다 이어지는 얕은 도랑. 바닥을 파지 않고 빛깔과 법선만으로 움푹해 보이게 한다.</summary>
        void Ditch(MapPlan plan, int key, bool alongX, float s0, float s1, float edge, float side, bool main)
        {
            // 어디까지 이어지고 얼마나 깊은지는 길 전체를 보아야 알므로 한 번 셈해 두고 칸마다 나눠 그린다
            if (!m_Clutter.Ditches.TryGetValue(key, out var run)) m_Clutter.Ditches[key] = run = DitchRun(plan, alongX, s0, s1, edge, side, main);
            var (line, depth) = run;
            bool Here(int i) => i >= 0 && i < line.Length && depth[i] > 0f && PropKit.CellAt(line[i]) == m_BitCell;
            var bank = Snowy ? s_Snow : Color.Lerp(m_Look.Dirt, m_Look.Grass, 0.3f) * 0.9f;
            var bed = Snowy ? s_PitTone : m_Look.Dirt * 0.66f;
            var m = m_Clutter.Field;
            int prev = -1;
            for (int i = 0; i < line.Length; i++)
            {
                // 앞 토막과 잇는 면은 뒤쪽 토막의 칸이 그린다. 그래서 다음 토막이 이 칸이면 이웃 칸의 토막도 꼭짓점만 담는다
                bool here = Here(i);
                if (!here && !Here(i + 1)) { prev = -1; continue; }
                float deep = depth[i];
                if (deep <= 0f) { prev = -1; continue; }
                var c = line[i];
                SeedBits(c.x, c.z, 17);
                float wide = Bd(0.2f, 0.46f);
                var tilt = On(alongX, 0, 1f, 0);
                int at = -1;
                for (int k = -2; k <= 2; k++)
                {
                    float off = k == 0 ? 0f : Mathf.Sign(k) * (Mathf.Abs(k) == 1 ? wide : wide * 2.6f);
                    var up = Mathf.Abs(k) == 1 ? (Vector3.up - tilt * Mathf.Sign(k) * 0.75f * deep).normalized : k == 0 && Snowy ? (Vector3.up + s_Pit * 0.35f * deep).normalized : Vector3.up;
                    var lawn = GroundAt(c + On(alongX, 0, off, 0));
                    var col = Mathf.Abs(k) == 2 ? lawn : Color.Lerp(lawn, k == 0 ? bed : bank, deep);
                    int v = m.Vert(c + On(alongX, 0, off, 0), up, col, 1f);
                    if (at < 0) at = v;
                }
                if (prev >= 0 && here)
                    for (int k = 0; k < 4; k++)
                    {
                        int a = prev + k, b = a + 1, a1 = at + k, b1 = a1 + 1;
                        if (alongX) { m.Face(a, b, b1); m.Face(a, b1, a1); }
                        else { m.Face(a, b1, b); m.Face(a, a1, b1); }
                    }
                prev = at;
                // 도랑 둑의 풀과 바닥의 돌
                if (!here || deep < 0.5f || !BdC(0.5f)) continue;
                FieldTo(c);
                var g = c + On(alongX, 0, (BdC(0.5f) ? 1f : -1f) * Bd(0.4f, 0.75f), -0.019f);
                if (Snowy) { if (BdC(0.5f)) Stalks(new Fr(g, 0), 4, 0.25f, 0.55f); }
                else Tussock(g, m_Bit.Next(7, 11), Bd(0.35f, 0.7f), m_Look.Grass * 0.55f, Color.Lerp(m_Look.Grass * 1.4f, s_Hay, Bd(0f, 0.4f)));
                if (BdC(0.5f)) Gravel(new Fr(c, 0), 3, 0.25f, 0.25f, 0.1f, s_Gravel * 0.8f);
            }
        }
    }
}
