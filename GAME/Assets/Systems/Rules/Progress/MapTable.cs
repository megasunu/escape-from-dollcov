using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Dollcov.Core.Progress
{
    /// <summary>펼친 지도에 적을 이름 하나. 자리와 크기를 넣으면 <see cref="MapNames.Place"/> 가 적을 곳을 정한다.</summary>
    public sealed class MapName
    {
        public string Text;
        /// <summary>가리키는 곳 (m).</summary>
        public float X, Z;
        /// <summary>글 상자의 크기와 기호의 반지름 (화면 단위). 반지름이 0 이면 기호 없는 땅 이름이라 그 자리 위에 적는다.</summary>
        public float W, H, Icon;
        /// <summary>작을수록 먼저 자리를 잡는다.</summary>
        public int Rank;
        /// <summary>자리가 없으면 조금 떨어진 곳에라도 적는다 (탈출구).</summary>
        public bool Must;

        /// <summary>적을 곳의 왼쪽 위 (온 지도의 북서쪽 끝에서 잰 화면 단위). 자리가 없었으면 Shown 이 거짓이다.</summary>
        public bool Shown;
        public float Left, Top;
    }

    /// <summary>지도 이름 놓기: 중요한 이름부터 기호 둘레의 빈자리에 적고, 겹칠 이름은 적지 않는다 (키우면 나온다).</summary>
    public static class MapNames
    {
        /// <summary>이 배율부터 건물과 작은 장소의 이름까지 적는다. 그보다 작게 볼 때는 구역 이름만.</summary>
        public const float MinorZoom = 2f;
        const float Pad = 2f;

        struct Box
        {
            public float X0, Y0, X1, Y1;
            public bool Meets(in Box o) => X0 < o.X1 + Pad && X1 > o.X0 - Pad && Y0 < o.Y1 + Pad && Y1 > o.Y0 - Pad;
        }

        /// <summary>한 변이 side 인 지도(반쪽 half m)에 이름들을 놓는다. 보이는 창이 아니라 온 지도를 기준으로 놓으므로 지도를 옮겨도 이름이 튀지 않는다.</summary>
        public static void Place(List<MapName> names, float side, float half)
        {
            var taken = new List<Box>(names.Count * 2);
            var order = new List<int>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                var n = names[i];
                n.Shown = false;
                order.Add(i);
                if (n.Icon <= 0f) continue;
                float px = (n.X + half) / (half * 2f) * side, py = (half - n.Z) / (half * 2f) * side;
                taken.Add(new Box { X0 = px - n.Icon, X1 = px + n.Icon, Y0 = py - n.Icon, Y1 = py + n.Icon });
            }
            order.Sort((a, b) => names[a].Rank != names[b].Rank ? names[a].Rank.CompareTo(names[b].Rank) : a.CompareTo(b));
            foreach (int i in order)
            {
                var n = names[i];
                if (string.IsNullOrEmpty(n.Text)) continue;
                float px = (n.X + half) / (half * 2f) * side, py = (half - n.Z) / (half * 2f) * side;
                float dx = n.W * 0.5f + n.Icon + Pad + 1f, dy = n.H * 0.5f + n.Icon + Pad + 1f;
                bool ok;
                if (n.Icon > 0f)
                    ok = Try(n, px, py + dy, side, taken) || Try(n, px, py - dy, side, taken) || Try(n, px + dx, py, side, taken) || Try(n, px - dx, py, side, taken)
                        || Try(n, px + dx * 0.6f, py + dy, side, taken) || Try(n, px - dx * 0.6f, py + dy, side, taken) || Try(n, px + dx * 0.6f, py - dy, side, taken) || Try(n, px - dx * 0.6f, py - dy, side, taken);
                else
                    ok = Try(n, px, py, side, taken) || Try(n, px, py + n.H * 0.7f, side, taken) || Try(n, px, py - n.H * 0.7f, side, taken)
                        || Try(n, px + n.W * 0.4f, py, side, taken) || Try(n, px - n.W * 0.4f, py, side, taken) || Try(n, px, py + n.H * 1.3f, side, taken) || Try(n, px, py - n.H * 1.3f, side, taken);
                for (int ring = 1; !ok && n.Must && ring <= 10; ring++)
                    for (int k = 0; !ok && k < 12; k++)
                    {
                        double a = k * Math.PI / 6.0;
                        ok = Try(n, px + (float)Math.Cos(a) * (dx + ring * n.H * 0.6f), py + (float)Math.Sin(a) * (dy + ring * n.H * 0.6f), side, taken);
                    }
            }
        }

        static bool Try(MapName n, float cx, float cy, float side, List<Box> taken)
        {
            // 지도 옆 가장자리에서는 안으로 민다. 위아래로 넘치면 다른 자리를 찾는다
            float left = Math.Max(Pad, Math.Min(side - n.W - Pad, cx - n.W * 0.5f)), top = cy - n.H * 0.5f;
            if (top < Pad || top + n.H > side - Pad || n.W > side - Pad * 2f) return false;
            var b = new Box { X0 = left, X1 = left + n.W, Y0 = top, Y1 = top + n.H };
            foreach (var t in taken) if (b.Meets(t)) return false;
            taken.Add(b);
            n.Left = left; n.Top = top; n.Shown = true;
            return true;
        }
    }

    /// <summary>지도에서 지금 보이는 부분: 가운데 자리(m)와 배율. 지도 밖은 비추지 않는다.</summary>
    public struct MapWindow
    {
        public const float MaxZoom = 8f;
        public float Half, Side, X, Z, Zoom;

        /// <summary>창 가운데에서 가장자리까지의 거리 (m).</summary>
        public float View => Half / Zoom;
        /// <summary>1m 가 화면에서 얼마인지.</summary>
        public float Unit => Side * Zoom / (Half * 2f);

        public void Look(float x, float z)
        {
            float room = Half - View;
            X = Math.Max(-room, Math.Min(room, x));
            Z = Math.Max(-room, Math.Min(room, z));
        }

        /// <summary>자리(m) → 창 왼쪽 위에서 잰 화면 단위.</summary>
        public void ToScreen(float x, float z, out float sx, out float sy) { sx = (x - X + View) * Unit; sy = (Z + View - z) * Unit; }
        public void ToMap(float sx, float sy, out float x, out float z) { x = sx / Unit + X - View; z = Z + View - sy / Unit; }

        /// <summary>창의 (sx, sy) 밑에 있는 땅을 그대로 둔 채 배율을 바꾼다.</summary>
        public void ZoomAt(float sx, float sy, float zoom)
        {
            ToMap(sx, sy, out float x, out float z);
            Zoom = Math.Max(1f, Math.Min(MaxZoom, zoom));
            Look(x - sx / Unit + View, z + sy / Unit - View);
        }

        /// <summary>거리 자: room 안에 들어가는 가장 긴 딱 떨어지는 거리 (m).</summary>
        public static int Ruler(float unit, float room)
        {
            int best = 5;
            foreach (int m in new[] { 10, 20, 50, 100, 200, 500 }) if (m * unit <= room) best = m;
            return best;
        }
    }

    /// <summary>
    /// 지도 화면의 자리 (기준 화면 1920×1080 에 맞춘 단위. 창이 길쭉하면 한쪽이 더 길다).
    /// 왼쪽 위 시간 칸, 오른쪽 위 탈출 지점 목록, 아래쪽 상태와 무기 칸을 가리지 않는다.
    /// </summary>
    public struct MapSpread
    {
        /// <summary>지도 둘레의 칸 이름 띠와 머리띠, 반대쪽 테두리, 왼쪽 풀이 판의 크기와 틈.</summary>
        public const float Band = 24f, Head = 44f, Rim = 10f, PanelW = 300f, PanelH = 548f, Gap = 12f;
        public float X, Y, Side, PanelX, PanelY;

        public static MapSpread Fit(float w, float h, int exits)
        {
            // 좌우 칸 사이에 놓을 때와, 세로로 긴 화면에서 위아래 칸 사이에 놓을 때 가운데 큰 쪽
            float top = 56f + exits * 30f + Gap;
            float between = Math.Min(h - 200f, w - 1030f), below = Math.Min(w - PanelW - Gap - Band - Rim - 40f, h - top - Head - Band - Rim - 350f);
            var p = new MapSpread();
            if (below > between * 1.05f)
            {
                p.Side = below;
                p.X = (w - (PanelW + Gap + Band + below + Rim)) * 0.5f + PanelW + Gap + Band;
                p.Y = top + Head + Band;
                p.PanelY = top;
            }
            else
            {
                p.Side = between;
                p.X = (w - between) * 0.5f;
                p.Y = (h - between) * 0.5f + 10f;
                p.PanelY = Math.Max(102f, Math.Min(p.Y - Band - Head, h - 346f - PanelH));
            }
            p.PanelX = p.X - Band - Gap - PanelW;
            return p;
        }
    }

    /// <summary>이번 출격에서 가 본 곳. 걸어 다닌 자리 둘레를 칸으로 나눠 밝기로 담는다.</summary>
    public sealed class MapSeen
    {
        /// <summary>한 변의 칸 수와, 걸은 자리에서 둘러본 것으로 치는 거리 (m).</summary>
        public const int N = 100;
        public const float Reach = 30f;
        const float Soft = 7f;

        readonly float m_Half;
        readonly byte[] m_Lit = new byte[N * N];
        float m_X, m_Z;
        bool m_Begun;

        public MapSeen(float half) { m_Half = half; }

        /// <summary>칸마다 밝기 0~255. 첫 줄이 남쪽 끝이다.</summary>
        public byte[] Lit => m_Lit;
        /// <summary>둘러본 칸 수.</summary>
        public int Count { get; private set; }
        public float Share => Count / (float)(N * N);
        /// <summary>둘러본 비율. 첫걸음부터 0 이 아니고, 모두 보기 전에는 100 이 되지 않는다.</summary>
        public int Percent => Count == 0 ? 0 : Count == N * N ? 100 : Math.Max(1, Math.Min(99, (int)(Share * 100f)));

        public bool Has(float x, float z)
        {
            int cx = (int)Math.Floor((x + m_Half) / (m_Half * 2f) * N), cz = (int)Math.Floor((z + m_Half) / (m_Half * 2f) * N);
            return cx >= 0 && cz >= 0 && cx < N && cz < N && m_Lit[cz * N + cx] >= 128;
        }

        /// <summary>여기에 서 있다. 밝아진 칸이 있으면 참. 조금 움직였으면 아무 일도 하지 않는다.</summary>
        public bool Walk(float x, float z)
        {
            if (m_Begun && (x - m_X) * (x - m_X) + (z - m_Z) * (z - m_Z) < 9f) return false;
            m_Begun = true; m_X = x; m_Z = z;
            float cell = m_Half * 2f / N, far = Reach + Soft;
            int x0 = Math.Max(0, (int)((x - far + m_Half) / cell)), x1 = Math.Min(N - 1, (int)((x + far + m_Half) / cell));
            int z0 = Math.Max(0, (int)((z - far + m_Half) / cell)), z1 = Math.Min(N - 1, (int)((z + far + m_Half) / cell));
            bool changed = false;
            for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = (cx + 0.5f) * cell - m_Half - x, dz = (cz + 0.5f) * cell - m_Half - z;
                    float k = (far - (float)Math.Sqrt(dx * dx + dz * dz)) / (Soft * 2f);
                    int v = k <= 0f ? 0 : k >= 1f ? 255 : (int)(k * 255f), i = cz * N + cx;
                    if (v <= m_Lit[i]) continue;
                    if (v >= 128 && m_Lit[i] < 128) Count++;
                    m_Lit[i] = (byte)v;
                    changed = true;
                }
            return changed;
        }
    }

    /// <summary>사용자가 지도에 남긴 표시들. 같은 지도에는 다음 출격에도 남는다.</summary>
    public sealed class MapMarks
    {
        public const int Max = 12, Kinds = 4;
        static readonly string[] s_Names = { "갈 곳", "조심", "물건", "끝남" };
        public static string NameOf(int kind) => s_Names[kind];

        public struct Mark { public int Kind; public float X, Z; }

        public readonly List<Mark> All = new List<Mark>();

        /// <summary>reach 안에서 가장 가까운 표시 (없으면 -1).</summary>
        public int Near(float x, float z, float reach)
        {
            int best = -1;
            float d = reach * reach;
            for (int i = 0; i < All.Count; i++)
            {
                float q = (All[i].X - x) * (All[i].X - x) + (All[i].Z - z) * (All[i].Z - z);
                if (q <= d) { d = q; best = i; }
            }
            return best;
        }

        /// <summary>누른 자리에 표시가 있으면 지우고, 없으면 남긴다. 표시가 꽉 차 남기지 못하면 거짓.</summary>
        public bool Press(float x, float z, int kind, float reach)
        {
            int at = Near(x, z, reach);
            if (at >= 0) { All.RemoveAt(at); return true; }
            if (All.Count >= Max || kind < 0 || kind >= Kinds) return false;
            All.Add(new Mark { Kind = kind, X = x, Z = z });
            return true;
        }

        public string Save()
        {
            var b = new StringBuilder();
            foreach (var m in All)
            {
                if (b.Length > 0) b.Append(';');
                b.Append(m.Kind).Append(',').Append(m.X.ToString("0.0", CultureInfo.InvariantCulture)).Append(',').Append(m.Z.ToString("0.0", CultureInfo.InvariantCulture));
            }
            return b.ToString();
        }

        /// <summary>적어 둔 글에서 되읽는다. 망가진 것과 지도 밖의 것은 버린다.</summary>
        public static MapMarks Load(string text, float half)
        {
            var l = new MapMarks();
            foreach (var part in (text ?? "").Split(';'))
            {
                var f = part.Split(',');
                if (f.Length != 3 || l.All.Count >= Max || !int.TryParse(f[0], out int k) || k < 0 || k >= Kinds) continue;
                if (!float.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) || !float.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) continue;
                if (!(Math.Abs(x) <= half && Math.Abs(z) <= half)) continue;
                l.All.Add(new Mark { Kind = k, X = x, Z = z });
            }
            return l;
        }
    }
}
