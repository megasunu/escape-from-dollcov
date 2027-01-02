using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 지붕의 세월: 추녀마루, 떨어져 나간 기와와 덧댄 판, 이끼와 낙엽, 연통과 환기통, 건물 쓰임에 맞는 살림, 버려진 인형. 비행장은 눈더미와 고드름.
    /// 모두 지붕 그물(<see cref="OpenShell"/>)에 바로 담아 그리는 횟수가 늘지 않고, 지붕이 숨을 때 함께 숨는다.
    /// 자리마다 제 난수를 쓰므로 벽과 설비의 난수는 그대로다. 총을 가로막는 것처럼 보이지 않게 난간 밖으로 내밀지 않고 굵은 것은 낮게만 둔다.
    /// </summary>
    public partial class RaidWorld
    {
        static readonly Color[] s_RoofMoss = { new Color(0.25f, 0.31f, 0.16f), new Color(0.31f, 0.34f, 0.18f), new Color(0.21f, 0.26f, 0.15f) };
        static readonly Color s_Soot = new Color(0.13f, 0.12f, 0.12f), s_Hollow = new Color(0.1f, 0.085f, 0.075f), s_Frost = new Color(0.72f, 0.82f, 0.9f);

        /// <summary>지붕을 만든 바로 뒤, 그물을 굽기 전에 부른다. m_RoofVents 에는 이미 놓인 설비의 자리가 들어 있다 (y 가 1 이면 굴뚝).</summary>
        void WeatherRoof(GameObject roof, PlanBuilding b, HouseLook look, float w, float d)
        {
            if (m_ShellMesh == null || m_Shell != roof || !Surfaces.Available) return;
            var layout = LayoutAt(new Vector3((b.X0 + b.X1) * 0.5f, 0, (b.Z0 + b.Z1) * 0.5f));
            var old = new RoofAge
            {
                M = m_ShellMesh, R = new System.Random(Mathf.RoundToInt(b.X0 * 23 + b.Z0 * 41) ^ 7919), W = w, D = d, Roof = look.Roof.Color, Trim = look.Roof.Edge, Kind = b.Look, Taken = m_RoofVents, Snow = Snowy,
                Damp = layout == MapLayout.Woods || layout == MapLayout.Marsh, Leaves = layout == MapLayout.Woods || layout == MapLayout.Marsh ? s_WoodLeaves : s_TownLeaves,
            };
            if (look.Roof.Metal) { old.Plan = look.Roof.Top; LayTop(old.Plan, b, w, d); old.Flat(); } else old.Tiled();
            LiveFlue(roof, b, old.Flue);
        }

        /// <summary>지붕 하나를 낡게 만드는 붓. 좌표는 지붕 가운데가 원점이고, 지붕판 윗면의 높이가 Top 이다.</summary>
        sealed class RoofAge
        {
            const float Top = 0.15f;
            public SurfMesh M;
            public System.Random R;
            public float W, D;
            public Color Roof, Trim;
            public PlanLook Kind;
            public List<Vector3> Taken;
            public bool Snow, Damp;
            /// <summary>평지붕의 갈래와 이미 놓인 것.</summary>
            public RoofTop Plan;
            public Color[] Leaves;
            /// <summary>굴뚝이나 연통의 끝 (연기가 나는 자리). 없으면 비어 있다.</summary>
            public Vector3? Flue;

            float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a);
            bool Luck(float p) => R.NextDouble() < p;
            Color Any(Color[] c) => c[R.Next(c.Length)];
            Color Var(Color c, float k) { float f = 1f + Rnd(-k, k); return new Color(c.r * f, c.g * f, c.b * f, 1f); }
            /// <summary>겹쳐 놓는 얇은 것끼리 깜빡이지 않게 조금씩 올리는 높이.</summary>
            float m_Lift;
            float Lift(float from) { m_Lift = (m_Lift + 0.0022f) % 0.02f; return from + m_Lift; }

            void Box(Vector3 c, float x, float y, float z, Color col, float yaw = 0f, float pitch = 0f, float roll = 0f) => M.Box(c, new Vector3(x, y, z), Quaternion.Euler(pitch, yaw, roll), col, 0.25f);
            void Pipe(Vector3 foot, float h, float r0, float r1, Color col, int sides = 8, Color? top = null) => M.Cyl(foot + Vector3.up * h * 0.5f, Quaternion.identity, h, r0, r1, sides, col, 0.2f, top);
            /// <summary>두 점을 잇는 가는 막대.</summary>
            void Rod(Vector3 a, Vector3 b, float thick, Color col) => M.Box((a + b) * 0.5f, new Vector3(thick, thick, (b - a).magnitude), Quaternion.LookRotation(b - a), col, 0f);

            // ── 기와지붕 ───────────────────────────

            bool m_AlongX;
            /// <summary>참이면 양 끝의 세모 비탈, 아니면 긴 비탈 둘을 다룬다.</summary>
            bool m_End;
            float m_Half, m_Run, m_Rise;
            Vector3 m_T, m_U, m_N;

            /// <summary>비탈 위의 점. a 는 처마를 따라, f 는 처마(0)에서 용마루(1)까지, up 은 어느 쪽 비탈인지.</summary>
            Vector3 On(float a, float f, float up, float lift)
            {
                float o = -up * (m_Half * (1f - f) + (m_End ? m_Run : 0f)), y = Top + m_Rise * f;
                return (m_AlongX != m_End ? new Vector3(a, y, o) : new Vector3(o, y, a)) + m_N * lift;
            }

            /// <summary>이 비탈에 놓을 것의 방향: 용마루를 따라, 비탈을 올라, 비탈의 법선.</summary>
            void Side(float up)
            {
                bool x = m_AlongX != m_End;
                m_T = x ? Vector3.right : Vector3.forward;
                m_U = (x ? new Vector3(0, m_Rise, up * m_Half) : new Vector3(up * m_Half, m_Rise, 0)).normalized;
                m_N = (x ? new Vector3(0, m_Half, -up * m_Rise) : new Vector3(-up * m_Rise, m_Half, 0)).normalized;
            }

            /// <summary>비탈에 붙은 네모 (wide 는 용마루를 따라, deep 은 비탈을 따라).</summary>
            void Slate(Vector3 c, float wide, float deep, float turn, Color col, float tex)
            {
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                Vector3 x = (m_T * cos + m_U * sin) * wide * 0.5f, y = (m_U * cos - m_T * sin) * deep * 0.5f;
                M.Quad(c - x - y, c + x - y, c + x + y, c - x + y, m_N, col, tex);
            }

            readonly Vector3[] m_Ring = new Vector3[8];
            /// <summary>t, u 로 벌어진 들쭉날쭉한 얼룩 (팔각형).</summary>
            void Stain(Vector3 c, Vector3 t, Vector3 u, Vector3 n, float rt, float ru, Color col, float tex)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 0.7854f, k = Rnd(0.68f, 1.25f);
                    m_Ring[i] = c + t * (Mathf.Cos(a) * rt * k) + u * (Mathf.Sin(a) * ru * k);
                }
                for (int i = 1; i < 7; i += 2) M.Quad(m_Ring[0], m_Ring[i], m_Ring[i + 1], m_Ring[i + 2 > 7 ? 7 : i + 2], n, col, tex);
            }

            bool Clear(Vector3 p, float r)
            {
                foreach (var q in Taken) { float dx = q.x - p.x, dz = q.z - p.z, s = r + 0.9f; if (dx * dx + dz * dz < s * s) return false; }
                return true;
            }

            /// <summary>비탈에서 반지름 r 인 빈자리를 찾는다 (못 찾으면 거짓). 찾은 자리는 채운다.</summary>
            bool Find(float r, float f0, float f1, out float a, out float f, out float up, bool keep = true, float side = 0f)
            {
                a = f = up = 0f;
                for (int i = 0; i < 6; i++)
                {
                    f = Rnd(f0, f1); m_End = side == 0f && Luck(m_Half / (2f * (m_Run + m_Half))); up = side != 0f ? side : Luck(0.5f) ? 1f : -1f;
                    float reach = (m_End ? 0f : m_Run) + m_Half * (1f - f) - r - 0.4f;
                    if (reach <= 0f) continue;
                    a = Rnd(-reach, reach);
                    Side(up);
                    var p = On(a, f, up, 0f);
                    if (!Clear(p, r)) continue;
                    if (keep) Taken.Add(new Vector3(p.x, 0f, p.z));
                    return true;
                }
                return false;
            }

            public void Tiled()
            {
                m_AlongX = W >= D;
                m_Half = Mathf.Min(W, D) * 0.5f; m_Run = Mathf.Abs(W - D) * 0.5f; m_Rise = Mathf.Min(W, D) * 0.16f;
                float size = W * D / 100f;
                int N(float per, int most) => Mathf.Min(most, Mathf.RoundToInt(size * per + Rnd(0f, 0.9f)));
                Hips();
                Stacks();
                for (int k = N(0.5f, 7); k > 0; k--) if (Find(0.8f, 0.25f, 0.75f, out float a, out float f, out float up)) Missing(a, f, up);
                for (int k = N(0.45f, 6); k > 0; k--) if (Find(0.8f, 0.2f, 0.7f, out float a, out float f, out float up)) Mend(a, f, up);
                // 갈아 끼우거나 빛바랜 기와 몇 장
                if (!Snow) for (int k = N(8f, 64); k > 0; k--) if (Find(0.1f, 0.06f, 0.9f, out float a, out float f, out float up, false)) Slate(On(a, f, up, Lift(0.012f)), Rnd(0.35f, 0.95f), 0.3f, 0f, Roof * (Luck(0.5f) ? Rnd(0.68f, 0.86f) : Rnd(1.12f, 1.32f)), 0.8f);
                if (Snow) { for (int k = N(1.1f, 7); k > 0; k--) if (Find(0.9f, 0.3f, 0.8f, out float a, out float f, out float up, false)) Bare(On(a, f, up, Lift(0.016f)), m_T, m_U, m_N, Rnd(0.5f, 1.3f), Rnd(0.35f, 0.8f)); Drifts(N(1.6f, 9)); Icicles(); }
                else
                {
                    // 이끼는 해가 덜 드는 북쪽 비탈과 처마 가까이에
                    for (int k = N(Damp ? 5f : 2.6f, Damp ? 26 : 20); k > 0; k--)
                        if (Find(0.3f, 0.02f, 0.34f, out float a, out float f, out float up, false, m_AlongX && Luck(0.75f) ? -1f : 0f)) Moss(a, f, up);
                    for (int k = N(1.3f, 11); k > 0; k--) if (Find(0.3f, 0.03f, Luck(0.7f) ? 0.1f : 0.5f, out float a, out float f, out float up, false)) Fallen(On(a, f, up, 0.02f), m_T, m_U, m_N, 0.9f, 0.3f, R.Next(6, 12));
                }
                Keepsake();
                // 나중에 새로 인 빛깔 다른 줄
                if (!Snow) for (int k = Mathf.Min(2, N(0.35f, 2)); k > 0; k--) if (Find(1.6f, 0.15f, 0.7f, out float a, out float f, out float up, false)) Slate(On(a, f, up, 0.0105f), 3f, 0.34f, 0f, Roof * (Luck(0.5f) ? 0.82f : 1.16f), 0.9f);
            }

            /// <summary>추녀마루 네 줄과 용마루의 마디, 끝 장식.</summary>
            void Hips()
            {
                Vector3 P(float a, float o, float y) => m_AlongX ? new Vector3(a, y, o) : new Vector3(o, y, a);
                foreach (float s in new[] { -1f, 1f })
                {
                    var end = P(s * m_Run, 0f, Top + m_Rise + 0.03f);
                    foreach (float q in new[] { -1f, 1f })
                    {
                        var foot = P(s * (m_Run + m_Half - 0.1f), q * (m_Half - 0.1f), Top + 0.05f);
                        var dir = end - foot;
                        M.Box((foot + end) * 0.5f, new Vector3(0.24f, 0.1f, dir.magnitude), Quaternion.LookRotation(dir), Trim, 0.4f);
                        for (float t = 0.2f; t < 0.95f; t += 0.26f) M.Box(Vector3.Lerp(foot, end, t) + Vector3.up * 0.015f, new Vector3(0.3f, 0.11f, 0.12f), Quaternion.LookRotation(dir), Trim * 1.18f, 0.2f);
                    }
                    Box(P(s * (m_Run + 0.05f), 0f, Top + m_Rise + 0.09f), 0.36f, 0.2f, 0.36f, Trim * 1.1f);
                }
                int n = Mathf.Clamp(Mathf.RoundToInt(m_Run * 2f / 1.7f), 0, 12);
                for (int i = 1; i < n; i++) Box(P(-m_Run + m_Run * 2f * i / n, 0f, Top + m_Rise + 0.055f), m_AlongX ? 0.13f : 0.33f, 0.14f, m_AlongX ? 0.33f : 0.13f, Trim * 1.18f);
            }

            /// <summary>굴뚝: 이미 있으면 항아리와 그을음을 얹고, 없는 집에는 쓰임에 맞는 연통이나 환기통을 세운다.</summary>
            void Stacks()
            {
                int had = Taken.FindIndex(p => p.y > 0.5f);
                if (had >= 0)
                {
                    var c = Taken[had];
                    float y = Top + m_Rise + 0.66f;
                    foreach (float s in new[] { -0.16f, 0.16f }) Pipe(new Vector3(c.x + (m_AlongX ? s : 0f), y, c.z + (m_AlongX ? 0f : s)), Rnd(0.22f, 0.36f), 0.13f, 0.1f, Var(s_Clay, 0.12f), 8, s_Soot);
                    Box(new Vector3(c.x, Top + m_Rise + 0.44f, c.z), 0.68f, 0.07f, 0.68f, new Color(0.46f, 0.3f, 0.25f));
                    if (!Snow) Soot(c);
                    Flue = new Vector3(c.x, y + 0.3f, c.z);
                }
                else if (Kind != PlanLook.Chapel && Find(0.5f, 0.55f, 0.8f, out float a, out float f, out float up))
                {
                    var p = On(a, f, up, 0f);
                    var iron = Kind == PlanLook.Cabin ? new Color(0.24f, 0.23f, 0.23f) : s_PipeGray;
                    Box(p + Vector3.up * 0.04f, 0.5f, 0.16f, 0.5f, iron * 0.8f);
                    Pipe(p, 1.05f, 0.11f, 0.11f, iron);
                    Pipe(p + Vector3.up * 0.55f, 0.06f, 0.14f, 0.14f, iron * 0.75f);
                    Pipe(p + Vector3.up * 1.12f, 0.16f, 0.24f, 0.03f, iron * 0.85f);
                    Rod(p + Vector3.up * 0.9f, On(a + 0.7f, f + 0.03f, up, 0f), 0.02f, s_DarkIron);
                    if (!Snow) Soot(p);
                    Flue = p + Vector3.up * 1.2f;
                }
                if (Kind == PlanLook.Manor && m_Run > 1.5f)
                {
                    // 저택: 용마루 끝의 높은 벽난로 굴뚝
                    float at = (Luck(0.5f) ? 1f : -1f) * (m_Run - 0.9f);
                    var p = m_AlongX ? new Vector3(at, 0f, 0f) : new Vector3(0f, 0f, at);
                    if (Clear(p, 0.6f))
                    {
                        Taken.Add(p);
                        var brick = new Color(0.5f, 0.31f, 0.26f);
                        float y = Top + m_Rise, x = m_AlongX ? 1.3f : 0.7f, z = m_AlongX ? 0.7f : 1.3f;
                        Box(p + Vector3.up * (y + 0.35f), x, 1.3f, z, brick); Box(p + Vector3.up * (y + 1.02f), x + 0.18f, 0.12f, z + 0.18f, brick * 1.2f); Box(p + Vector3.up * (y + 0.7f), x + 0.08f, 0.07f, z + 0.08f, brick * 0.8f);
                        for (int k = -1; k < 2; k++) Pipe(p + new Vector3(m_AlongX ? k * 0.4f : 0f, y + 1.08f, m_AlongX ? 0f : k * 0.4f), 0.34f, 0.14f, 0.11f, Var(s_Clay, 0.1f), 8, s_Soot);
                    }
                }
                // 부엌 환기통과 배관 숨구멍
                for (int k = R.Next(1, 3); k > 0; k--)
                    if (Find(0.3f, 0.3f, 0.75f, out float a, out float f, out float up))
                    {
                        var p = On(a, f, up, 0f);
                        if (Luck(0.5f)) { Pipe(p, 0.5f, 0.06f, 0.06f, s_PipeGray, 6, s_Soot); Box(p + Vector3.up * 0.03f, 0.3f, 0.1f, 0.3f, s_DarkIron); }
                        else { Pipe(p, 0.34f, 0.15f, 0.15f, s_PipeGray * 0.9f); M.Blob(p + Vector3.up * 0.44f, new Vector3(0.44f, 0.34f, 0.44f), Quaternion.identity, s_PipeGray * 1.15f, 0f, 3, 0f, false, s_PipeGray * 0.6f, 3, 7); }
                    }
            }

            void Soot(Vector3 at)
            {
                // 연기가 흘러내린 자리는 그 비탈을 따라 번진다
                float o = m_AlongX ? at.z : at.x, a = m_AlongX ? at.x : at.z, up = o > 0f ? -1f : 1f, f = 1f - Mathf.Abs(o) / m_Half;
                if (f < 0.3f || f > 0.9f) return;
                m_End = false;
                Side(up);
                Stain(On(a, f - 0.1f, up, Lift(0.012f)), m_T, m_U, m_N, 0.5f, 0.75f, Color.Lerp(Roof, s_Soot, 0.6f), 0.7f);
            }

            /// <summary>기와가 떨어져 나가 속이 드러난 자리. 기와 켜를 따라 계단처럼 끊기고, 아래로 미끄러진 기와가 걸려 있다.</summary>
            void Missing(float a, float f, float up)
            {
                int rows = R.Next(2, 5);
                float wide = Rnd(0.5f, 1.1f), at = Rnd(-0.1f, 0.1f);
                var c = On(a, f, up, 0.014f);
                for (int i = 0; i < rows; i++)
                {
                    float v = (i - (rows - 1) * 0.5f) * 0.3f, w = wide * Rnd(0.55f, 1.15f);
                    Slate(c + m_T * at + m_U * v, w, 0.302f, 0f, s_Hollow, 0f);
                    Slate(c + m_T * at + m_U * (v + 0.06f) + m_N * 0.008f, w, 0.06f, 0f, new Color(0.4f, 0.3f, 0.21f), 0.3f);
                    at += Rnd(-0.16f, 0.16f);
                }
                for (int k = R.Next(2, 6); k > 0; k--)
                    M.Box(c + m_T * Rnd(-0.8f, 0.8f) - m_U * (rows * 0.15f + Rnd(0.15f, 0.9f)) + m_N * 0.03f, new Vector3(0.32f, 0.035f, 0.34f), Quaternion.LookRotation(m_U, m_N) * Quaternion.Euler(Rnd(-6f, 6f), Rnd(-50f, 50f), 0f), Roof * Rnd(0.8f, 1.35f), 0.4f);
            }

            /// <summary>덧댄 자리: 함석판, 널빤지, 벽돌로 눌러 둔 덮개 천.</summary>
            void Mend(float a, float f, float up)
            {
                var c = On(a, f, up, 0.03f);
                var q = Quaternion.LookRotation(m_U, m_N);
                int kind = Kind == PlanLook.Cabin ? R.Next(2, 5) : R.Next(5);
                if (kind < 2)
                {
                    for (int k = R.Next(1, 3); k > 0; k--)
                    {
                        var p = c + m_T * Rnd(-0.35f, 0.35f) + m_U * Rnd(-0.25f, 0.25f) + m_N * k * 0.02f;
                        float turn = Rnd(-0.16f, 0.16f), w = Rnd(0.9f, 1.4f), l = Rnd(0.8f, 1.1f);
                        Slate(p, w, l, turn, Var(s_PipeGray * 1.15f, 0.15f), 0.3f);
                        for (int i = 0; i < 3; i++) Slate(p + m_T * (i - 1) * w * 0.3f - m_U * Rnd(0f, 0.2f) + m_N * 0.006f, 0.09f, l * Rnd(0.4f, 0.75f), turn, new Color(0.46f, 0.3f, 0.2f), 0.5f);
                    }
                }
                else if (kind < 4)
                {
                    for (int k = R.Next(3, 6); k > 0; k--) M.Box(c + m_U * (k * 0.21f - 0.7f) + m_T * Rnd(-0.1f, 0.1f), new Vector3(Rnd(1f, 1.5f), 0.04f, 0.18f), q * Quaternion.Euler(0, Rnd(-4f, 4f), 0), Var(s_Oak * 1.08f, 0.2f), 0.4f);
                    M.Box(c + m_T * 0.4f + m_N * 0.035f, new Vector3(0.12f, 0.04f, 1.2f), q * Quaternion.Euler(0, 9f, 0), s_Oak * 0.9f, 0.4f);
                }
                else
                {
                    var cloth = Luck(0.5f) ? new Color(0.25f, 0.4f, 0.52f) : new Color(0.38f, 0.4f, 0.28f);
                    float turn = Rnd(-0.2f, 0.2f);
                    Slate(c, 1.7f, 1.4f, turn, cloth, 0.2f);
                    for (int i = 0; i < 3; i++) Slate(c + m_T * (i * 0.5f - 0.5f) + m_N * 0.006f, 0.05f, 1.3f, turn + Rnd(-0.12f, 0.12f), cloth * (i % 2 == 0 ? 0.72f : 1.25f), 0f);
                    foreach (float x in new[] { -0.72f, 0.72f }) foreach (float y in new[] { -0.56f, 0.56f }) M.Box(c + m_T * x + m_U * y + m_N * 0.05f, new Vector3(0.24f, 0.1f, 0.12f), q * Quaternion.Euler(0, Rnd(-40f, 40f), 0), new Color(0.56f, 0.34f, 0.27f), 0.3f);
                }
            }

            void Moss(float a, float f, float up)
            {
                var c = Any(s_RoofMoss);
                float s = Rnd(0.22f, 0.62f);
                Stain(On(a, f, up, Lift(0.014f)), m_T, m_U, m_N, s * 1.3f, s * 0.75f, Color.Lerp(Roof, c, 0.72f), 0.9f);
                Stain(On(a + Rnd(-0.1f, 0.1f), f, up, Lift(0.036f)), m_T, m_U, m_N, s * 0.8f, s * 0.42f, Var(c, 0.15f), 0.8f);
            }

            /// <summary>모여 쌓인 낙엽.</summary>
            void Fallen(Vector3 c, Vector3 t, Vector3 u, Vector3 n, float rt, float ru, int count)
            {
                for (; count > 0; count--)
                {
                    float a = Rnd(0f, 6.28f), l = Rnd(0.08f, 0.14f);
                    Vector3 p = c + t * Rnd(-rt, rt) + u * Rnd(-ru, ru) + n * Rnd(0.004f, 0.03f), x = (t * Mathf.Cos(a) + u * Mathf.Sin(a)) * l, y = (u * Mathf.Cos(a) - t * Mathf.Sin(a)) * l * 0.55f;
                    M.Quad(p - x, p + y, p + x + n * 0.02f, p - y, n, Var(Any(Leaves), 0.2f), 0f);
                }
            }

            /// <summary>
            /// 바람에 눈이 쓸려 지붕이 드러난 자리. 셰이더는 위를 보는 면에만 눈을 덮으므로 법선을 눕힌다. 가장자리는 눈빛으로 스며든다.
            /// </summary>
            void Bare(Vector3 c, Vector3 t, Vector3 u, Vector3 n, float rt, float ru)
            {
                var lean = (n * 0.3f - u).normalized; Color mid = Color.Lerp(Roof, s_Snow, 0.16f), rim = Color.Lerp(Roof, s_Snow, 0.86f);
                mid.a = 0.5f; rim.a = 0.1f;
                Vector3 o = default, oi = default, po = default, pi = default;
                for (int i = 0; i <= 9; i++)
                {
                    float a = i * 0.698f, k = Rnd(0.5f, 1.35f);
                    Vector3 d = t * (Mathf.Cos(a) * rt * k) + u * (Mathf.Sin(a) * ru * k), q = i == 9 ? o : c + d, qi = i == 9 ? oi : c + d * 0.62f;
                    if (i == 0) { o = q; oi = qi; }
                    else { Face(c, pi, qi, mid, mid, mid); Face(pi, po, q, mid, rim, rim); Face(pi, q, qi, mid, rim, mid); }
                    po = q; pi = qi;
                }
                void Face(Vector3 x, Vector3 y, Vector3 z, Color cx, Color cy, Color cz) { if (Vector3.Dot(Vector3.Cross(y - x, z - x), n) < 0f) M.Shade(x, z, y, lean, cx, cz, cy); else M.Shade(x, y, z, lean, cx, cy, cz); }
            }

            /// <summary>비탈에 얹힌 눈더미. 위를 보는 면은 셰이더가 희게 덮으므로 모양만 준다.</summary>
            void Drifts(int n)
            {
                for (; n > 0; n--)
                    if (Find(0.6f, 0.06f, 0.5f, out float a, out float f, out float up, false))
                        M.Blob(On(a, f, up, 0f), new Vector3(Rnd(1.6f, 3.4f), Rnd(0.1f, 0.2f), Rnd(0.8f, 1.5f)), Quaternion.LookRotation(m_U, m_N), s_Snow, 0.2f, R.Next(9999), 0.14f, false, null, 4, 8);
            }

            /// <summary>처마에 달린 고드름. 몇 개씩 모여 달린다.</summary>
            void Icicles()
            {
                for (int k = Mathf.Clamp(Mathf.RoundToInt((W + D) * 0.2f), 3, 12); k > 0; k--)
                {
                    bool x = Luck(W / (W + D));
                    float side = Luck(0.5f) ? 1f : -1f, along = Rnd(-0.5f, 0.5f) * ((x ? W : D) - 1.4f), edge = side * ((x ? D : W) * 0.5f + 0.04f);
                    for (int i = R.Next(3, 7); i > 0; i--)
                    {
                        float a = along + i * 0.14f, h = Rnd(0.12f, 0.46f), r = 0.02f + h * 0.045f;
                        M.Cyl(new Vector3(x ? a : edge, -0.08f - h * 0.5f, x ? edge : a), Quaternion.identity, h, 0.004f, r, 4, s_Frost, 0f);
                    }
                }
            }

            /// <summary>지붕에 남은 것 하나 둘: 인형, 풍향계, 접시 안테나, 걸린 공과 연, 새 둥지.</summary>
            void Keepsake()
            {
                var ridge = m_AlongX ? new Vector3(m_Run * Rnd(-0.7f, 0.7f), Top + m_Rise, 0f) : new Vector3(0f, Top + m_Rise, m_Run * Rnd(-0.7f, 0.7f));
                if (Kind == PlanLook.Chapel || ((Kind == PlanLook.Villa || Kind == PlanLook.Manor || Kind == PlanLook.GreenHouse || Kind == PlanLook.Cabin) && Luck(0.35f))) Vane((m_AlongX ? Vector3.right : Vector3.forward) * (m_Run * (Luck(0.5f) ? 1f : -1f)) + Vector3.up * (Top + m_Rise + 0.15f));
                float a, f, up;
                bool seat = Clear(ridge, 0.5f);
                if (Luck(0.34f) && seat)
                {
                    // 용마루에 걸터앉은 인형: 한쪽 비탈로 다리를 늘어뜨린다
                    float yaw = (m_AlongX ? 0f : 90f) + (Luck(0.5f) ? 180f : 0f);
                    Taken.Add(ridge);
                    Doll(ridge + Vector3.up * 0.08f, Quaternion.Euler(0f, yaw + Rnd(-12f, 12f), 0f), Rnd(1.3f, 1.8f), false);
                }
                else if (Luck(0.3f) && Find(0.7f, 0.2f, 0.6f, out a, out f, out up))
                    Doll(On(a, f, up, 0.05f), Quaternion.LookRotation(m_U, m_N) * Quaternion.Euler(0f, Rnd(0f, 360f), 0f), Rnd(1.3f, 1.8f), true);
                if (Homely(Kind) && Kind != PlanLook.Cabin && Luck(0.4f) && Find(0.5f, 0.15f, 0.4f, out a, out f, out up))
                {
                    // 접시 안테나
                    var p = On(a, f, up, 0f);
                    Pipe(p, 0.42f, 0.03f, 0.03f, s_DarkIron, 5);
                    M.Cyl(p + new Vector3(0f, 0.5f, -0.06f), Quaternion.Euler(-52f, 0f, 0f), 0.1f, 0.08f, 0.36f, 12, s_UnitWhite, 0f, s_UnitWhite * 0.9f);
                    Rod(p + new Vector3(0f, 0.5f, -0.1f), p + new Vector3(0f, 0.72f, -0.36f), 0.025f, s_DarkIron);
                }
                int toy = R.Next(7);
                if (toy == 0 && Find(0.3f, 0.02f, 0.06f, out a, out f, out up))
                {
                    var p = On(a, f, up, 0.14f); var c = Any(s_Petals);
                    M.Blob(p, Vector3.one * 0.3f, Quaternion.identity, c, 0f, 1, 0f, false, c * 0.6f); M.Box(p, new Vector3(0.306f, 0.05f, 0.14f), Quaternion.Euler(0, Rnd(0f, 90f), 20f), s_Stuffing, 0f);
                }
                else if (toy == 1 && Find(0.6f, 0.3f, 0.7f, out a, out f, out up))
                {
                    // 걸린 방패연과 꼬리
                    var p = On(a, f, up, 0.05f); float turn = Rnd(0f, 6.28f); var c = Any(s_Petals);
                    Slate(p, 0.62f, 0.62f, turn, s_Paper, 0f); Slate(p + m_N * 0.008f, 0.26f, 0.26f, turn + 0.785f, c, 0f);
                    for (int k = 1; k < 6; k++) Slate(p - m_U * (0.3f + k * 0.17f) + m_T * Mathf.Sin(k * 1.4f) * 0.1f, 0.12f, 0.07f, k, k % 2 == 0 ? c : s_Paper, 0f);
                }
                else if (toy == 2 && Find(0.3f, 0.8f, 0.95f, out a, out f, out up))
                {
                    // 새 둥지
                    var p = On(a, f, up, 0.02f);
                    M.Cyl(p + Vector3.up * 0.07f, Quaternion.identity, 0.16f, 0.16f, 0.26f, 9, s_Straw * 0.62f, 0.4f, s_Straw * 0.4f);
                    for (int k = 0; k < 3; k++) Box(p + new Vector3(k * 0.09f - 0.09f, 0.17f, (k % 2) * 0.08f - 0.04f), 0.08f, 0.07f, 0.1f, s_Stuffing, k * 50f);
                }
            }

            /// <summary>바람개비 닭이나 방향을 가리키는 살.</summary>
            void Vane(Vector3 p)
            {
                var brass = s_Brass * 0.85f;
                Pipe(p, 1.15f, 0.03f, 0.02f, s_DarkIron, 5);
                Box(p + Vector3.up * 0.6f, 0.7f, 0.03f, 0.03f, s_DarkIron); Box(p + Vector3.up * 0.6f, 0.03f, 0.03f, 0.7f, s_DarkIron);
                float yaw = Rnd(0f, 360f);
                var q = Quaternion.Euler(0f, yaw, 0f);
                var h = p + Vector3.up * 1.05f;
                if (Kind == PlanLook.Chapel) { Box(h + Vector3.up * 0.2f, 0.06f, 0.75f, 0.06f, brass); Box(h + Vector3.up * 0.3f, m_AlongX ? 0.06f : 0.44f, 0.06f, m_AlongX ? 0.44f : 0.06f, brass); return; }
                M.Box(h, new Vector3(0.7f, 0.04f, 0.04f), q, brass, 0f); M.Box(h + q * new Vector3(0.36f, 0f, 0f), new Vector3(0.14f, 0.14f, 0.03f), q * Quaternion.Euler(0, 0, 45f), brass, 0f);
                M.Box(h + q * new Vector3(0f, 0.16f, 0f), new Vector3(0.3f, 0.18f, 0.04f), q, brass * 1.1f, 0f); M.Box(h + q * new Vector3(0.14f, 0.3f, 0f), new Vector3(0.11f, 0.14f, 0.04f), q, brass * 1.1f, 0f); M.Box(h + q * new Vector3(-0.2f, 0.27f, 0f), new Vector3(0.14f, 0.26f, 0.04f), q * Quaternion.Euler(0, 0, 24f), new Color(0.6f, 0.24f, 0.18f), 0f);
            }

            /// <summary>버려진 인형 (앞은 -z). lying 이면 팔다리를 벌리고 누웠다. 한쪽 팔이나 머리카락이 빠진 것도 있다.</summary>
            void Doll(Vector3 p, Quaternion q, float s, bool lying)
            {
                Color dress = Any(s_Cloths), hair = Any(s_Hair), skin = s_Skin;
                Vector3 At(float x, float y, float z) => p + q * (new Vector3(x, y, z) * s);
                void Limb(Vector3 a, Vector3 b, float r0, float r1, Color c) => M.Cyl((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, b - a), (b - a).magnitude, r0 * s, r1 * s, 5, c, 0f);
                int lost = R.Next(4);
                if (lying)
                {
                    M.Cyl(At(0f, 0.05f, 0f), q * Quaternion.Euler(90f, 0f, 0f), 0.27f * s, 0.055f * s, 0.14f * s, 7, dress, 0.2f, dress * 0.7f);
                    M.Blob(At(0f, 0.075f, -0.22f), new Vector3(0.18f, 0.16f, 0.18f) * s, q, skin, 0f, 3, 0f, false); M.Blob(At(0f, 0.05f, -0.255f), new Vector3(0.23f, 0.12f, 0.2f) * s, q, hair, 0f, 5, 0.06f, false, null, 3, 7);
                    foreach (float x in new[] { -0.035f, 0.035f }) M.Box(At(x, 0.152f, -0.215f), new Vector3(0.022f, 0.012f, 0.03f) * s, q, s_Bin, 0f);
                    foreach (float x in new[] { -1f, 1f })
                    {
                        if (!(lost == 0 && x > 0f)) Limb(At(x * 0.05f, 0.05f, -0.1f), At(x * Rnd(0.17f, 0.24f), 0.03f, Rnd(-0.24f, 0.04f)), 0.025f, 0.022f, skin);
                        Limb(At(x * 0.05f, 0.04f, 0.12f), At(x * Rnd(0.05f, 0.14f), 0.03f, 0.34f), 0.032f, 0.026f, skin);
                    }
                    return;
                }
                M.Cyl(At(0f, 0.13f, 0f), q, 0.26f * s, 0.13f * s, 0.055f * s, 7, dress, 0.2f);
                M.Blob(At(0f, 0.34f, 0f), new Vector3(0.18f, 0.19f, 0.18f) * s, q, skin, 0f, 3, 0f, false); M.Blob(At(0f, 0.372f, 0.024f), new Vector3(0.21f, 0.18f, 0.19f) * s, q, hair, 0f, 5, 0.05f, false);
                foreach (float x in new[] { -0.037f, 0.037f }) M.Box(At(x, 0.335f, -0.088f), new Vector3(0.024f, 0.034f, 0.012f) * s, q, s_Bin, 0f);
                foreach (float x in new[] { -1f, 1f })
                {
                    if (!(lost == 0 && x > 0f)) Limb(At(x * 0.06f, 0.23f, 0f), At(x * 0.13f, 0.09f, -0.06f), 0.022f, 0.024f, skin);
                    Limb(At(x * 0.05f, 0.04f, -0.06f), At(x * 0.06f, -0.01f, -0.24f), 0.032f, 0.028f, skin); M.Box(At(x * 0.06f, 0f, -0.27f), new Vector3(0.055f, 0.08f, 0.06f) * s, q, s_Bin, 0f);
                }
                if (lost == 1) M.Blob(At(0.16f, 0.03f, -0.1f), new Vector3(0.14f, 0.07f, 0.12f) * s, q, s_Stuffing, 0f, 9, 0.12f, false, null, 3, 6);
            }

            // ── 평지붕 ─────────────────────────────

            /// <summary>채광창과 난간, 이미 놓인 설비, 난간 화단, 나들문을 비켜 반지름 rx, rz 인 것을 놓을 만한지.</summary>
            bool Open(float x, float z, float rx, float rz)
            {
                if (!Plan.Free(x, z, rx, rz)) return false;
                foreach (var q in Taken) if (Mathf.Abs(q.x - x) < rx + 0.95f + q.y && Mathf.Abs(q.z - z) < rz + 0.95f + q.y) return false;
                if (!Works(Kind) && W > 26f && D > 22f && x + rx > W * 0.5f - 5.2f && z + rz > D * 0.5f - 4f) return false;
                return !((Kind == PlanLook.Hotel || Kind == PlanLook.Glass || Kind == PlanLook.Shop) && z - rz < -D * 0.5f + 1.1f);
            }

            bool Spot(float rx, float rz, out Vector3 p)
            {
                p = default;
                for (int i = 0; i < 9; i++)
                {
                    float x = Rnd(-0.5f, 0.5f) * (W - 0.9f - rx * 2f), z = Rnd(-0.5f, 0.5f) * (D - 0.9f - rz * 2f);
                    if (!Open(x, z, rx, rz)) continue;
                    p = new Vector3(x, Top + 0.01f, z);
                    // 길쭉한 것도 제 길이만큼 자리를 차지하게 끝점을 함께 적는다
                    float long0 = Mathf.Max(0f, rx - 0.5f), long1 = Mathf.Max(0f, rz - 0.5f);
                    for (float k = -1f; k <= 1f; k += 1f) { Taken.Add(new Vector3(x + k * long0, 0f, z + k * long1)); if (long0 + long1 < 0.3f) break; }
                    return true;
                }
                return false;
            }

            public void Flat()
            {
                float size = W * D / 100f;
                int N(float per, int most) => Mathf.Min(most, Mathf.RoundToInt(size * per + Rnd(0f, 0.9f)));
                Felt(Plan.Masonry ? N(1.3f, 16) : N(2.2f, 26));
                if (Kind != PlanLook.Glasshouse)
                {
                    Runs();
                    for (int k = Mathf.Clamp(Mathf.RoundToInt(size * (Plan.Masonry ? 1f : 1.5f)), Plan.Masonry ? 1 : 2, Plan.Masonry ? 15 : 20); k > 0; k--) Fixture();
                    // 작은 콘크리트 지붕에는 살림이 이미 놓였으므로 인형까지 얹지 않는다
                    if (Luck(0.5f) && (size > 1.5f || !Plan.Masonry) && Spot(0.9f, 0.9f, out var p)) Forgotten(p);
                }
                else if (!Snow) for (int k = N(1.2f, 9); k > 0; k--) if (Spot(0.3f, 0.3f, out var p)) Fallen(p + Vector3.up * 0.01f, Vector3.right, Vector3.forward, Vector3.up, 0.9f, 0.7f, 9);
                if (!Snow) return;
                for (int k = N(0.5f, 5); k > 0; k--)
                {
                    float x = Rnd(-0.5f, 0.5f) * (W - 3.4f), z = Rnd(-0.5f, 0.5f) * (D - 3f);
                    if (Kind != PlanLook.Glasshouse) Bare(new Vector3(x, Top + Lift(0.018f), z), Vector3.right, Vector3.forward, Vector3.up, Rnd(0.6f, 1.5f), Rnd(0.4f, 1f));
                }
                Banks(N(1.4f, 12)); Icicles();
            }

            /// <summary>지붕 바닥: 이음매, 때운 자국, 고였던 물 자국, 난간 그늘의 이끼와 모퉁이에 몰린 낙엽.</summary>
            void Felt(int n)
            {
                float hx = W * 0.5f - 0.32f, hz = D * 0.5f - 0.32f;
                // 눈에 덮이는 지붕에서는 얇은 자국이 보이지 않는다
                if (Snow) return;
                // 콘크리트 지붕의 이음은 갈래마다 다르게 RoofTop 이 긋는다
                if (!Plan.Masonry) for (float z = -hz + 1.1f; z < hz; z += 2.2f)
                {
                    float y = Top + 0.0135f;
                    M.Quad(new Vector3(-hx, y, z - 0.03f), new Vector3(hx, y, z - 0.03f), new Vector3(hx, y, z + 0.03f), new Vector3(-hx, y, z + 0.03f), Vector3.up, Roof * 0.74f, 0.6f);
                }
                for (; n > 0; n--)
                {
                    float x = Rnd(-hx + 0.7f, hx - 0.7f), z = Rnd(-hz + 0.7f, hz - 0.7f), y = Top + Lift(0.033f), yaw = Rnd(-4f, 4f);
                    int kind = R.Next(10);
                    if (Mathf.Abs(x - Plan.PadX) < Plan.Pad + 0.6f && Mathf.Abs(z) < Plan.Pad + 0.6f) continue;
                    if (kind < 4) M.Patch(new Vector3(x, y, z), Rnd(0.5f, 1.5f), Rnd(0.35f, 0.9f), Rnd(0f, 180f), 10, 0.22f, Roof * (Luck(0.6f) ? Rnd(0.68f, 0.84f) : Rnd(1.05f, 1.1f)), 0.9f, R.Next(9999));
                    else if (kind < 8)
                    {
                        // 네모나게 때운 자리와 검은 테두리
                        float w = Rnd(0.6f, 1.5f), d = Rnd(0.5f, 1.1f); var c = Kind == PlanLook.Glasshouse ? new Color(0.45f, 0.38f, 0.28f) : Works(Kind) && Luck(0.5f) ? new Color(0.5f, 0.35f, 0.26f) : Roof * Rnd(0.8f, 1.25f);
                        void Sheet(float grow, float lift, Color col)
                        {
                            var q = Quaternion.Euler(0f, yaw, 0f); Vector3 o = new Vector3(x, y + lift, z), a = q * new Vector3(w * 0.5f + grow, 0f, 0f), b = q * new Vector3(0f, 0f, d * 0.5f + grow);
                            M.Quad(o - a - b, o + a - b, o + a + b, o - a + b, Vector3.up, col, 0.7f);
                        }
                        Sheet(0.06f, 0f, Roof * 0.42f); Sheet(0f, 0.005f, c);
                    }
                    else { M.Patch(new Vector3(x, y, z), Rnd(0.14f, 0.3f), Rnd(0.14f, 0.3f), 0f, 8, 0.25f, s_Soot * 1.5f, 0.3f, R.Next(9999)); for (int k = 0; k < 3; k++) M.Patch(new Vector3(x + Rnd(-0.6f, 0.6f), y + 0.002f, z + Rnd(-0.6f, 0.6f)), 0.07f, 0.06f, 0f, 6, 0.2f, s_Soot * 1.5f, 0.3f, k); }
                }
                // 북쪽 난간의 그늘과 모퉁이
                int moss = Mathf.Clamp(Mathf.RoundToInt(W * (Damp ? 0.6f : 0.32f)), 2, Damp ? 18 : 11);
                for (int k = 0; k < moss; k++)
                {
                    bool north = Luck(0.6f); float s = Rnd(0.25f, 0.7f), x = north ? Rnd(-hx + 0.4f, hx - 0.4f) : (Luck(0.5f) ? 1f : -1f) * (hx - 0.28f), z = north ? -hz + 0.28f : Rnd(-hz + 0.4f, hz - 0.4f);
                    var c = Any(s_RoofMoss);
                    M.Patch(new Vector3(x, Top + Lift(0.066f), z), north ? s * 1.4f : 0.3f, north ? 0.3f : s * 1.4f, 0f, 9, 0.28f, Color.Lerp(Roof, c, 0.7f), 0.9f, R.Next(9999));
                    M.Patch(new Vector3(x, Top + Lift(0.09f), z), north ? s * 0.8f : 0.18f, north ? 0.18f : s * 0.8f, 0f, 8, 0.28f, Var(c, 0.12f), 0.8f, R.Next(9999));
                }
                foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) if (Luck(0.7f)) Fallen(new Vector3(x * (hx - 0.5f), Top + 0.1f, z * (hz - 0.4f)), Vector3.right, Vector3.forward, Vector3.up, 0.45f, 0.35f, R.Next(8, 15));
                // 물이 빠지는 구멍
                for (int k = R.Next(1, 4); k > 0; k--) { float x = Rnd(-hx + 1f, hx - 1f); var p = new Vector3(x, Top + 0.028f, hz - 0.3f); M.Patch(p + Vector3.up * 0.04f, 0.5f, 0.28f, 0f, 9, 0.2f, Roof * 0.55f, 0.8f, k); Box(p + Vector3.up * 0.05f, 0.24f, 0.02f, 0.24f, s_DarkIron); for (int i = -1; i < 2; i++) Box(p + new Vector3(i * 0.07f, 0.065f, 0f), 0.025f, 0.015f, 0.2f, s_PipeGray); }
            }

            /// <summary>지붕을 가로지르는 관과 전선 받침.</summary>
            void Runs()
            {
                int n = Mathf.Clamp(Mathf.RoundToInt(W / 16f), 1, 3);
                for (; n > 0; n--)
                {
                    float len = Rnd(0.25f, 0.5f) * W;
                    if (!Spot(len * 0.5f, 0.25f, out var p)) { len = Mathf.Min(3.4f, W * 0.3f); if (!Spot(len * 0.5f, 0.25f, out p)) continue; }
                    int kind = R.Next(3); var c = kind == 0 ? s_PipeGray : kind == 1 ? new Color(0.5f, 0.34f, 0.25f) : s_DarkIron * 1.4f;
                    // Spot 이 적은 세 점 사이의 빈틈을 메워 다른 것이 관 위에 얹히지 않게 한다
                    for (float x = -len * 0.5f + 1f; x < len * 0.5f; x += 1.2f) Taken.Add(new Vector3(p.x + x, -0.6f, p.z));
                    if (kind == 2) { Box(p + Vector3.up * 0.16f, len, 0.06f, 0.34f, c); for (int k = -1; k < 2; k++) Box(p + new Vector3(0f, 0.2f, k * 0.09f), len - 0.1f, 0.035f, 0.045f, k == 0 ? new Color(0.6f, 0.3f, 0.18f) : s_Soot); }
                    else { foreach (float z in kind == 0 ? new[] { -0.11f, 0.11f } : new[] { 0f }) M.Cyl(p + new Vector3(0f, 0.22f, z), Quaternion.Euler(0f, 0f, 90f), len, 0.07f, 0.07f, 7, c, 0.3f); foreach (float s in new[] { -1f, 1f }) Pipe(p + new Vector3(s * len * 0.5f, 0f, kind == 0 ? 0.11f : 0f), 0.3f, 0.09f, 0.09f, c * 0.85f, 7); }
                    for (float x = -len * 0.5f + 0.5f; x < len * 0.5f; x += 1.7f) Box(p + new Vector3(x, 0.07f, 0f), 0.12f, 0.15f, 0.44f, s_Oak * 0.8f);
                }
            }

            /// <summary>건물 쓰임에 맞는 것 하나.</summary>
            void Fixture()
            {
                Vector3 p;
                int roll = R.Next(100);
                if (Works(Kind))
                {
                    if (roll < 24) { if (Spot(1.25f, 0.5f, out p)) Flues(p); }
                    else if (roll < 44) { if (Spot(0.55f, 1.7f, out p)) Louvre(p); }
                    else if (roll < 62) { if (Spot(0.5f, 0.5f, out p)) Gooseneck(p); }
                    else if (roll < 78) { if (Spot(1f, 0.7f, out p)) Scrap(p); }
                    else if (roll < 90) { if (Spot(0.5f, 0.5f, out p)) Mast(p, false); }
                    else if (Spot(0.7f, 0.7f, out p)) Hatch(p);
                }
                else if (Kind == PlanLook.Hospital || Kind == PlanLook.Lab)
                {
                    if (roll < 26) { if (Spot(1.25f, 0.5f, out p)) Flues(p); }
                    else if (roll < 48) { if (Spot(0.5f, 0.5f, out p)) Gooseneck(p); }
                    else if (roll < 66) { if (Spot(1.9f, 0.5f, out p)) Washing(p); }
                    else if (roll < 84) { if (Spot(0.5f, 0.5f, out p)) Mast(p, true); }
                    else if (Spot(0.7f, 0.7f, out p)) Hatch(p);
                }
                else if (Kind == PlanLook.Glass || Kind == PlanLook.Office || Kind == PlanLook.Stone)
                {
                    if (roll < 24) { if (Spot(1.7f, 0.9f, out p)) Solar(p); }
                    else if (roll < 46) { if (Spot(0.5f, 0.5f, out p)) Mast(p, true); }
                    else if (roll < 62) { if (Spot(0.5f, 0.5f, out p)) Gooseneck(p); }
                    else if (roll < 78) { if (Spot(0.9f, 0.9f, out p)) Rest(p); }
                    else if (roll < 90) { if (Spot(0.9f, 0.5f, out p)) Garden(p); }
                    else if (Spot(0.7f, 0.7f, out p)) Hatch(p);
                }
                else
                {
                    if (roll < 26) { if (Spot(1.9f, 0.5f, out p)) Washing(p); }
                    else if (roll < 48) { if (Spot(0.9f, 0.9f, out p)) Rest(p); }
                    else if (roll < 68) { if (Spot(0.9f, 0.5f, out p)) Garden(p); }
                    else if (roll < 82) { if (Spot(0.5f, 0.5f, out p)) Gooseneck(p); }
                    else if (roll < 92) { if (Spot(0.5f, 0.5f, out p)) Mast(p, false); }
                    else if (Spot(0.7f, 0.7f, out p)) Hatch(p);
                }
            }

            void Flues(Vector3 p)
            {
                var c = Luck(0.5f) ? s_PipeGray * 1.1f : new Color(0.5f, 0.38f, 0.3f);
                Box(p + Vector3.up * 0.08f, 2.3f, 0.16f, 0.7f, s_DarkIron * 1.3f);
                for (int k = -1; k < 2; k++)
                {
                    float h = 0.7f + (k + 1) * 0.12f; var q = p + new Vector3(k * 0.75f, 0.1f, 0f);
                    Pipe(q, h, 0.19f, 0.17f, c, 9, s_Soot); Pipe(q + Vector3.up * h * 0.6f, 0.05f, 0.21f, 0.21f, c * 0.75f, 9); Pipe(q + Vector3.up * (h + 0.1f), 0.14f, 0.3f, 0.03f, c * 0.85f, 9);
                }
            }

            void Louvre(Vector3 p)
            {
                Box(p + Vector3.up * 0.2f, 0.7f, 0.4f, 3f, s_PipeGray * 0.95f); Box(p + Vector3.up * 0.46f, 0.96f, 0.07f, 3.2f, s_PipeGray * 1.2f);
                for (int k = 0; k < 6; k++) foreach (float s in new[] { -1f, 1f }) Box(p + new Vector3(s * 0.36f, 0.22f, -1.25f + k * 0.5f), 0.03f, 0.24f, 0.36f, s_Soot * 1.6f);
            }

            void Gooseneck(Vector3 p)
            {
                float yaw = Rnd(0f, 360f); var q = Quaternion.Euler(0f, yaw, 0f); var c = Var(s_UnitWhite * 0.85f, 0.12f);
                Box(p + Vector3.up * 0.05f, 0.56f, 0.1f, 0.56f, s_DarkIron, yaw); Pipe(p, 0.66f, 0.15f, 0.15f, c);
                M.Box(p + q * new Vector3(0f, 0.74f, -0.1f), new Vector3(0.32f, 0.28f, 0.5f), q, c, 0.2f); M.Box(p + q * new Vector3(0f, 0.6f, -0.33f), new Vector3(0.26f, 0.06f, 0.2f), q, s_Soot, 0f);
            }

            void Scrap(Vector3 p)
            {
                for (int k = 0; k < 4; k++) Box(p + new Vector3(Rnd(-0.2f, 0.2f), 0.04f + k * 0.045f, Rnd(-0.1f, 0.1f)), 1.5f, 0.03f, 0.8f, Var(k % 2 == 0 ? new Color(0.5f, 0.33f, 0.23f) : s_PipeGray, 0.15f), Rnd(-9f, 9f));
                Pipe(p + new Vector3(0.75f, 0f, 0.5f), 0.42f, 0.17f, 0.17f, Any(s_Cloths), 9, s_Soot);
                M.Cyl(p + new Vector3(-0.2f, 0.28f, -0.1f), Quaternion.Euler(0f, 20f, 90f), 1.3f, 0.05f, 0.05f, 6, s_PipeGray, 0.2f);
            }

            /// <summary>가는 안테나 기둥과 당김줄. 접시가 달린 것도 있다.</summary>
            void Mast(Vector3 p, bool dish)
            {
                float h = Rnd(1.9f, 2.6f);
                Box(p + Vector3.up * 0.06f, 0.46f, 0.12f, 0.46f, s_PipeGray * 0.8f); Pipe(p, h, 0.035f, 0.025f, s_DarkIron, 5);
                for (int k = 0; k < 3; k++) { float a = k * 2.09f + 0.5f; Rod(p + Vector3.up * h * 0.72f, p + new Vector3(Mathf.Cos(a) * 0.8f, 0f, Mathf.Sin(a) * 0.8f), 0.014f, s_PipeGray); Box(p + Vector3.up * (h * (0.74f + k * 0.11f)), 0.9f - k * 0.2f, 0.025f, 0.025f, s_PipeGray); }
                if (!dish) return;
                float yaw = Rnd(0f, 360f); var q = Quaternion.Euler(0f, yaw, 0f);
                M.Cyl(p + q * new Vector3(0f, 0.85f, -0.14f), q * Quaternion.Euler(-60f, 0f, 0f), 0.12f, 0.1f, 0.42f, 12, s_UnitWhite, 0f, s_UnitWhite * 0.88f); Rod(p + q * new Vector3(0f, 0.85f, -0.2f), p + q * new Vector3(0f, 1.02f, -0.52f), 0.025f, s_DarkIron);
            }

            void Hatch(Vector3 p)
            {
                bool open = Luck(0.45f);
                Box(p + Vector3.up * 0.14f, 1f, 0.28f, 1f, Trim * 0.9f); Box(p + Vector3.up * 0.285f, 0.84f, 0.01f, 0.84f, open ? s_Soot : s_PipeGray);
                if (open) Box(p + new Vector3(0f, 0.6f, 0.5f), 0.94f, 0.72f, 0.06f, s_PipeGray, 0f, 14f); else { Box(p + Vector3.up * 0.31f, 1.04f, 0.05f, 1.04f, s_PipeGray * 0.9f); Box(p + new Vector3(0f, 0.36f, -0.36f), 0.24f, 0.05f, 0.05f, s_DarkIron); }
            }

            void Solar(Vector3 p)
            {
                for (int k = -1; k < 2; k++)
                {
                    var q = Quaternion.Euler(-22f, 0f, 0f); var c = p + new Vector3(k * 1.08f, 0.42f, 0f); bool broken = Luck(0.22f);
                    M.Box(c, new Vector3(1f, 0.05f, 1.5f), q, s_PipeGray, 0f); M.Box(c + q * new Vector3(0f, 0.03f, 0f), new Vector3(0.93f, 0.02f, 1.43f), q, broken ? new Color(0.07f, 0.08f, 0.1f) : new Color(0.1f, 0.15f, 0.27f), 0f);
                    foreach (float z in new[] { -0.36f, 0f, 0.36f }) M.Box(c + q * new Vector3(0f, 0.042f, z), new Vector3(0.93f, 0.006f, 0.02f), q, s_PipeGray * (broken ? 0.6f : 1f), 0f);
                    Box(p + new Vector3(k * 1.08f, 0.32f, 0.6f * 0.9f), 0.9f, 0.6f, 0.05f, s_DarkIron);
                }
            }

            /// <summary>빨랫줄에 널린 채 바랜 천.</summary>
            void Washing(Vector3 p)
            {
                foreach (float s in new[] { -1f, 1f }) { Pipe(p + new Vector3(s * 1.7f, 0f, 0f), 1.35f, 0.035f, 0.03f, s_DarkIron, 5); Box(p + new Vector3(s * 1.7f, 0.06f, 0f), 0.34f, 0.12f, 0.34f, s_PipeGray * 0.8f); }
                Rod(p + new Vector3(-1.7f, 1.3f, 0f), p + new Vector3(1.7f, 1.3f, 0f), 0.015f, s_Stuffing);
                for (float x = -1.45f; x < 1.3f;)
                {
                    float w = Rnd(0.35f, 0.85f), h = Rnd(0.45f, 0.85f), sway = Rnd(-0.16f, 0.16f); var c = Luck(0.5f) ? Var(s_Stuffing, 0.06f) : Any(s_Cloths);
                    Vector3 a = p + new Vector3(x, 1.3f, 0f), b = a + Vector3.right * w, e = b + new Vector3(-0.04f, -h, sway), f = a + new Vector3(0.03f, -h * Rnd(0.85f, 1.05f), sway);
                    M.Quad(a, b, e, f, Vector3.back, c, 0f); M.Quad(a + Vector3.forward * 0.01f, b + Vector3.forward * 0.01f, e + Vector3.forward * 0.01f, f + Vector3.forward * 0.01f, Vector3.forward, c * 0.9f, 0f);
                    x += w + Rnd(0.06f, 0.3f);
                }
            }

            /// <summary>쉬던 자리: 눕는 의자와 쓰러진 양산, 재떨이 깡통.</summary>
            void Rest(Vector3 p)
            {
                float yaw = Rnd(0f, 360f); var q = Quaternion.Euler(0f, yaw, 0f); var c = Any(s_Cloths);
                M.Box(p + q * new Vector3(-0.45f, 0.26f, 0f), new Vector3(0.56f, 0.05f, 1.1f), q, c, 0f); M.Box(p + q * new Vector3(-0.45f, 0.45f, 0.72f), new Vector3(0.56f, 0.05f, 0.6f), q * Quaternion.Euler(-42f, 0f, 0f), c * 1.1f, 0f);
                foreach (float z in new[] { -0.45f, 0.45f }) M.Box(p + q * new Vector3(-0.45f, 0.12f, z), new Vector3(0.6f, 0.24f, 0.05f), q, s_Oak * 1.2f, 0.3f);
                var shade = Any(s_Petals);
                M.Cyl(p + q * new Vector3(0.45f, 0.36f, 0.1f), q * Quaternion.Euler(72f, 0f, 0f), 0.36f, 0.72f, 0.05f, 8, shade, 0f, null, true); M.Cyl(p + q * new Vector3(0.45f, 0.2f, -0.35f), q * Quaternion.Euler(72f, 0f, 0f), 1.1f, 0.022f, 0.022f, 5, s_UnitWhite, 0f);
                Pipe(p + q * new Vector3(0f, 0f, -0.6f), 0.14f, 0.06f, 0.06f, s_Tin, 7, s_Soot);
            }

            /// <summary>옥상 텃밭 상자와 화분. 눈 없는 곳에서는 제멋대로 우거졌다.</summary>
            void Garden(Vector3 p)
            {
                Box(p + Vector3.up * 0.14f, 1.5f, 0.28f, 0.6f, s_Oak * 1.25f); Box(p + Vector3.up * 0.285f, 1.4f, 0.01f, 0.5f, s_Oak * 0.45f);
                for (int k = 0; k < 7; k++)
                {
                    var q = p + new Vector3(-0.6f + k * 0.2f, 0.29f, Rnd(-0.16f, 0.16f));
                    if (Snow) { Rod(q, q + new Vector3(Rnd(-0.1f, 0.1f), Rnd(0.15f, 0.35f), Rnd(-0.1f, 0.1f)), 0.018f, s_Straw * 0.8f); continue; }
                    for (int i = 0; i < 4; i++) { float a = Rnd(0f, 6.28f), h = Rnd(0.16f, 0.36f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); M.Blade(q, q + d * 0.17f + Vector3.up * h, new Vector3(-d.z, 0f, d.x) * 0.05f, s_Sprout * 0.7f, Var(s_Sprout * 1.3f, 0.2f), 0f); }
                    if (Luck(0.3f)) Box(q + Vector3.up * 0.26f, 0.09f, 0.08f, 0.09f, Any(s_Petals), Rnd(0f, 90f));
                }
                Pipe(p + new Vector3(0.6f, 0f, 0.46f) * 0.98f, 0.26f, 0.1f, 0.15f, Var(s_Clay, 0.12f), 8, s_Oak * 0.5f);
            }

            /// <summary>지붕에 남겨진 인형들: 소꿉놀이, 난간을 등진 하나, 쓰러진 것.</summary>
            void Forgotten(Vector3 p)
            {
                int kind = R.Next(4);
                if (kind == 0)
                {
                    Box(p + Vector3.up * 0.13f, 0.56f, 0.26f, 0.56f, s_Oak * 1.3f, 12f); Box(p + Vector3.up * 0.265f, 0.5f, 0.012f, 0.5f, s_Stuffing, 12f);
                    foreach (float x in new[] { -0.12f, 0.13f }) Pipe(p + new Vector3(x, 0.27f, x * 0.6f), 0.08f, 0.035f, 0.045f, Any(s_Glazes), 7, s_Oak * 0.5f);
                    for (int k = R.Next(2, 4); k > 0; k--) { float a = k * 2.1f; Doll(p + new Vector3(Mathf.Sin(a) * 0.62f, 0f, Mathf.Cos(a) * 0.62f), Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), Rnd(1.2f, 1.5f), false); }
                }
                else if (kind < 3) { Doll(p, Quaternion.Euler(0f, Rnd(0f, 360f), 0f), Rnd(1.4f, 1.9f), false); if (Luck(0.5f)) { Box(p + new Vector3(0.5f, 0.14f, 0.1f), 0.56f, 0.28f, 0.2f, Any(s_Cloths) * 0.8f, 30f); Box(p + new Vector3(0.5f, 0.3f, 0.1f), 0.16f, 0.04f, 0.04f, s_Bin, 30f); } }
                else Doll(p + Vector3.up * 0.02f, Quaternion.Euler(0f, Rnd(0f, 360f), 0f), Rnd(1.4f, 1.9f), true);
            }

            /// <summary>난간 안쪽에 바람이 몰아 쌓은 눈.</summary>
            void Banks(int n)
            {
                float hx = W * 0.5f - 0.5f, hz = D * 0.5f - 0.5f;
                for (; n > 0; n--)
                {
                    bool x = Luck(W / (W + D)); float side = Luck(0.5f) ? 1f : -1f, along = Rnd(-0.82f, 0.82f), len = Rnd(1.6f, 3.6f);
                    M.Blob(new Vector3(x ? along * (hx - 1.2f) : side * (hx - 0.5f), Top + 0.02f, x ? side * (hz - 0.5f) : along * (hz - 1.2f)), new Vector3(x ? len : Rnd(0.8f, 1.4f), Rnd(0.35f, 0.7f), x ? Rnd(0.8f, 1.4f) : len), Quaternion.identity, s_Snow, 0.2f, R.Next(9999), 0.12f, false, null, 4, 8);
                }
            }
        }
    }
}
