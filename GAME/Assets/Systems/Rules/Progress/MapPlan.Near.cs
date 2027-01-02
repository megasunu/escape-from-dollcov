using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    public sealed partial class MapPlan
    {
        /// <summary>
        /// 한 자리 둘레의 막는 것만 추려 둔 것. 좁은 곳을 수천 번 묻는 셈(진지 고르기)이 쓴다.
        /// 답은 <see cref="MapPlan.Hits"/>, <see cref="MapPlan.HitsWall"/> 과 똑같고, 추린 둘레를 벗어난 자리는 설계도에 그대로 묻는다.
        /// </summary>
        public sealed class Nearby
        {
            /// <summary>물을 수 있는 가장 큰 반지름 (이보다 크면 설계도에 묻는다).</summary>
            public const float MostR = 0.5f;
            readonly MapPlan m_Plan;
            readonly float m_X0, m_Z0, m_X1, m_Z1;
            readonly List<(bool alongX, float line, float from, float to)> m_Walls = new List<(bool, float, float, float)>();
            readonly List<Solid> m_Solids = new List<Solid>();
            readonly List<PlanRoad> m_Water = new List<PlanRoad>();

            // 작은 타일마다 온통 비었거나 온통 막혔는지 처음 물을 때 적어 둔다. 섞인 타일에서만 하나하나 잰다
            const float Tile = 0.25f, Slack = Tile * 0.7072f + 0.01f, TileR = 0.08f;
            const byte Empty = 1, Full = 2, Mixed = 3;
            readonly int m_Span;
            readonly byte[] m_Tiles;

            byte TileAt(float x, float z)
            {
                int i = (int)((x - m_X0) / Tile), k = (int)((z - m_Z0) / Tile), at = k * m_Span + i;
                if (m_Tiles[at] != 0) return m_Tiles[at];
                float cx = m_X0 + (i + 0.5f) * Tile, cz = m_Z0 + (k + 0.5f) * Tile;
                return m_Tiles[at] = !Any(cx, cz, TileR + Slack) ? Empty : Any(cx, cz, -Slack) ? Full : Mixed;
            }

            public Nearby(MapPlan plan, float x, float z, float far)
            {
                m_Plan = plan;
                m_X0 = x - far; m_Z0 = z - far; m_X1 = x + far; m_Z1 = z + far;
                m_Span = (int)(far * 2f / Tile) + 2;
                m_Tiles = new byte[m_Span * m_Span];
                const float More = PlanBuilding.WallThickness * 0.5f + MostR + 0.01f;
                foreach (var b in plan.Buildings)
                {
                    if (b.X0 > m_X1 + More || b.X1 < m_X0 - More || b.Z0 > m_Z1 + More || b.Z1 < m_Z0 - More) continue;
                    foreach (var w in b.Walls)
                        foreach (var (from, to) in w.Solids())
                            if (w.AlongX ? w.Line < m_Z1 + More && w.Line > m_Z0 - More && from < m_X1 + More && to > m_X0 - More : w.Line < m_X1 + More && w.Line > m_X0 - More && from < m_Z1 + More && to > m_Z0 - More)
                                m_Walls.Add((w.AlongX, w.Line, from, to));
                }
                foreach (var w in plan.Waters) if (w.X0 < m_X1 + More && w.X1 > m_X0 - More && w.Z0 < m_Z1 + More && w.Z1 > m_Z0 - More) m_Water.Add(w);
                // 물건은 이미 나눠 둔 칸에서 줍는다
                plan.CellAt(x, z);
                var seen = new HashSet<(float, float, float, float, double)>();
                for (int cx = CellOf(m_X0); cx <= CellOf(m_X1); cx++)
                    for (int cz = CellOf(m_Z0); cz <= CellOf(m_Z1); cz++)
                        if (plan.m_Cells.TryGetValue(KeyOf(cx, cz), out var c))
                            foreach (var s in c.Items) if (s.Within(m_X0, m_Z0, m_X1, m_Z1, MostR) && seen.Add(s.Same)) m_Solids.Add(s);
            }

            bool Out(float x, float z, float r) => r > MostR || x < m_X0 || x > m_X1 || z < m_Z0 || z > m_Z1;

            public bool HitsWall(float x, float z, float r)
            {
                if (Out(x, z, r)) return m_Plan.HitsWall(x, z, r);
                return !(r <= TileR && TileAt(x, z) == Empty) && Wall(x, z, r);
            }

            bool Wall(float x, float z, float r)
            {
                const float t = PlanBuilding.WallThickness * 0.5f;
                foreach (var (alongX, line, from, to) in m_Walls)
                {
                    float across = alongX ? z : x, along = alongX ? x : z;
                    if (Math.Abs(across - line) < t + r && along > from - r && along < to + r) return true;
                }
                return false;
            }

            public bool Hits(float x, float z, float r)
            {
                if (Out(x, z, r)) return m_Plan.Hits(x, z, r);
                if (r >= 0f && r <= TileR) { byte t = TileAt(x, z); if (t != Mixed) return t == Full; }
                return Any(x, z, r);
            }

            bool Any(float x, float z, float r)
            {
                if (Wall(x, z, r)) return true;
                foreach (var s in m_Solids) if (s.Hits(x, z, r)) return true;
                foreach (var w in m_Water) if (w.Contains(x, z, r)) return true;
                return false;
            }
        }
    }
}
