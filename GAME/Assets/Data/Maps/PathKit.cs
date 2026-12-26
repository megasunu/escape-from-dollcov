using System;
using System.Collections.Generic;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>
    /// 사람이 밟아 난 오솔길. 건물 문과 작은 장소에서 가장 가까운 길이나 먼저 난 오솔길까지, 물건과 물을 돌아 굽이치며 잇는다.
    /// 개울은 다리가 있는 자리로만 건넌다. 보기만 하는 것이라 충돌은 없고, 뒤에 뿌리는 물건과 나무가 길을 비켜 선다.
    /// </summary>
    static class PathKit
    {
        const float Cell = 1.5f;

        /// <summary>
        /// 장소를 다 놓은 뒤, 바위·나무토막 따위를 뿌리기 전에 부른다. reach 는 한 줄기의 가장 먼 길이(m),
        /// links 는 이웃한 장소끼리 더 잇는 비율(%). 네모를 주면 그 안에서 떠나는 길만 낸다.
        /// </summary>
        internal static void Footpaths(MapPlan m, int seed, float reach = 95f, int links = 60, bool signs = false, float x0 = -350f, float z0 = -350f, float x1 = 350f, float z1 = 350f)
        {
            var g = new Finder(m, seed);
            var from = new List<PlanPoint>();
            foreach (var b in m.Buildings)
            {
                if (b.X0 < x0 || b.X1 > x1 || b.Z0 < z0 || b.Z1 > z1) continue;
                var door = default(PlanPoint);
                bool found = false, served = false;
                foreach (var w in b.Walls)
                {
                    if (!w.Outer) continue;
                    float side = w.AlongX ? (w.Line > (b.Z0 + b.Z1) * 0.5f ? 1f : -1f) : (w.Line > (b.X0 + b.X1) * 0.5f ? 1f : -1f), at = w.Line + side * 1.6f;
                    foreach (var d in w.Doors)
                    {
                        var p = w.AlongX ? new PlanPoint(d.At, at) : new PlanPoint(at, d.At);
                        if (m.Hits(p.X, p.Z, 0.6f)) continue;
                        served |= g.OnNet(p);
                        if (!found) door = p;
                        found = true;
                    }
                }
                if (found && !served) from.Add(door);
            }
            // 장소 이름표는 묶음의 한가운데에 있다 (건물 안과 큰 구역 이름은 뺀다)
            foreach (var l in m.Labels)
                if (!l.Major && l.At.X > x0 && l.At.X < x1 && l.At.Z > z0 && l.At.Z < z1 && !m.Indoors(l.At.X, l.At.Z, 1f) && !g.OnNet(l.At) && g.Near(l.At, out var p)) from.Add(p);

            // 길에 가까운 곳부터 내면, 먼 곳은 먼저 난 길로 합쳐진다
            var order = new List<(float d, PlanPoint p)>();
            foreach (var p in from) if (g.Near(p, out var at)) order.Add((g.ToRoad(at), at));
            order.Sort((a, b) => a.d != b.d ? a.d.CompareTo(b.d) : a.p.X != b.p.X ? a.p.X.CompareTo(b.p.X) : a.p.Z.CompareTo(b.p.Z));
            foreach (var o in order) g.Join(o.p, null, reach);
            var rng = new Random(seed);
            foreach (var o in order)
            {
                if (rng.Next(100) >= links) continue;
                var near = order.FindAll(q => q.p.To(o.p) > 24f && q.p.To(o.p) < reach * 0.9f);
                if (near.Count > 0) g.Join(o.p, near[rng.Next(near.Count)].p, reach * 1.4f);
            }
            if (signs) foreach (var l in m.Paths) Signpost(m, g, l);
        }

        /// <summary>큰길에서 갈라지는 긴 오솔길의 들머리에 이정표를 세운다. 오솔길 쪽을 가리킨다.</summary>
        static void Signpost(MapPlan m, Finder g, List<PlanPoint> l)
        {
            if (l.Count < 18 || !g.OnMain(l[l.Count - 1])) return;
            int i = l.Count - 1;
            while (i > 0 && g.OnMain(l[i])) i--;
            if (i < 6) return;
            PlanPoint at = l[i - 1], deep = l[i - 6];
            float len = at.To(deep);
            if (len < 1f) return;
            float dx = (deep.X - at.X) / len, dz = (deep.Z - at.Z) / len;
            foreach (float side in new[] { 1f, -1f })
            {
                float x = (float)Math.Round(at.X + dz * side * 1.5f, 2), z = (float)Math.Round(at.Z - dx * side * 1.5f, 2);
                if (!PlanKit.Free(m, x, z, 0.2f)) continue;
                m.Items.Add(new PlanItem(PlanProp.TrailSign, x, z, (float)Math.Round(Math.Atan2(dx, dz) * 180 / Math.PI + 360) % 360f));
                return;
            }
        }

        /// <summary>칸을 훑어 길을 찾는 도구. 칸마다 지나기 어려운 정도를 처음 물을 때 한 번만 잰다.</summary>
        sealed class Finder
        {
            readonly MapPlan m_Plan;
            readonly int m_Seed, m_Size;
            readonly float[] m_Cost;   // 0 아직 안 잼, 음수 막힘
            readonly List<PlanRoad> m_Main;
            readonly bool[] m_Net;     // 이미 난 길과 오솔길
            readonly float[] m_Best;
            readonly int[] m_From, m_Round;
            int m_Turn;

            public Finder(MapPlan m, int seed)
            {
                m_Plan = m; m_Seed = seed;
                m_Size = (int)(m.Half * 2f / Cell);
                int n = m_Size * m_Size;
                m_Cost = new float[n]; m_Net = new bool[n]; m_Best = new float[n]; m_From = new int[n]; m_Round = new int[n];
                // 큰길과 거기에 닿은 길·마당만 목적지다. 숲속에 외따로 깔린 터는 지나가는 곳일 뿐이다
                var rest = new List<PlanRoad>(m.Roads);
                rest.AddRange(m.Paved);
                m_Main = rest.FindAll(r => Math.Max(r.X1 - r.X0, r.Z1 - r.Z0) >= 100f);
                rest.RemoveAll(m_Main.Contains);
                for (int i = 0; i < m_Main.Count; i++)
                {
                    var a = m_Main[i];
                    bool Touch(PlanRoad r) => r.X0 < a.X1 + 0.6f && r.X1 > a.X0 - 0.6f && r.Z0 < a.Z1 + 0.6f && r.Z1 > a.Z0 - 0.6f;
                    m_Main.AddRange(rest.FindAll(Touch));
                    rest.RemoveAll(Touch);
                }
                foreach (var r in m_Main)
                    for (int z = Math.Max(0, I(r.Z0)); z <= Math.Min(m_Size - 1, I(r.Z1)); z++)
                        for (int x = Math.Max(0, I(r.X0)); x <= Math.Min(m_Size - 1, I(r.X1)); x++)
                            if (r.Contains(C(x), C(z), 0f)) m_Net[z * m_Size + x] = true;
            }

            int I(float v) => (int)Math.Floor((v + m_Plan.Half) / Cell);
            float C(int i) => (i + 0.5f) * Cell - m_Plan.Half;
            int At(PlanPoint p) => Math.Min(m_Size - 1, Math.Max(0, I(p.Z))) * m_Size + Math.Min(m_Size - 1, Math.Max(0, I(p.X)));
            PlanPoint Mid(int i) => new PlanPoint(C(i % m_Size), C(i / m_Size));

            public bool OnMain(PlanPoint p) => m_Main.Exists(r => r.Contains(p.X, p.Z, 0f));
            public bool OnNet(PlanPoint p) => m_Net[At(p)];

            public float ToRoad(PlanPoint p)
            {
                float best = 999f;
                foreach (var r in m_Main)
                {
                    float dx = Math.Max(0f, Math.Max(r.X0 - p.X, p.X - r.X1)), dz = Math.Max(0f, Math.Max(r.Z0 - p.Z, p.Z - r.Z1));
                    best = Math.Min(best, dx + dz);
                }
                return best;
            }

            /// <summary>p 에서 가장 가까운, 걸어 설 수 있는 칸.</summary>
            public bool Near(PlanPoint p, out PlanPoint at)
            {
                for (int k = 0; k <= 5; k++)
                    for (int dz = -k; dz <= k; dz++)
                        for (int dx = -k; dx <= k; dx++)
                        {
                            if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != k) continue;
                            int x = I(p.X) + dx, z = I(p.Z) + dz;
                            if (x < 2 || z < 2 || x >= m_Size - 2 || z >= m_Size - 2 || Cost(z * m_Size + x) < 0f) continue;
                            at = Mid(z * m_Size + x);
                            return true;
                        }
                at = p;
                return false;
            }

            float Cost(int i)
            {
                if (m_Cost[i] != 0f) return m_Cost[i];
                var p = Mid(i);
                float c;
                if (m_Plan.HitsWall(p.X, p.Z, 0.95f) || m_Plan.HitsItem(p.X, p.Z, 0.95f) || m_Plan.InWater(p.X, p.Z, 0.72f) || m_Plan.Indoors(p.X, p.Z, 0.9f) || m_Plan.Rails.Exists(r => r.Contains(p.X, p.Z, 0f))
                    || m_Plan.Ice.Exists(r => r.Contains(p.X, p.Z, 0.72f))) c = -1f;
                else if (m_Net[i]) c = 0.45f;
                else
                {
                    // 부드러운 얼룩을 비용에 섞어 곧은 길을 피한다
                    c = 0.75f + 2.6f * Noise(p.X / 11f, p.Z / 11f);
                    bool bridge = m_Plan.Bridges.Exists(b => p.X > b.X0 - 4f && p.X < b.X1 + 4f && p.Z > b.Z0 - 4f && p.Z < b.Z1 + 4f);
                    if (!bridge && m_Plan.InWater(p.X, p.Z, 2.6f)) c += 3f;
                    if (!bridge && m_Plan.Keep.Exists(r => r.Contains(p.X, p.Z, 0f))) c += 9f;
                    if (m_Plan.Hits(p.X, p.Z, 1.8f)) c += 1f;
                }
                return m_Cost[i] = c;
            }

            float Noise(float x, float z)
            {
                int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
                float u = x - ix, v = z - iz;
                u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
                float H(int a, int b) { unchecked { int h = a * 374761393 + b * 668265263 + m_Seed * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 1023) / 1023f; } }
                float s = H(ix, iz) + (H(ix + 1, iz) - H(ix, iz)) * u, t = H(ix, iz + 1) + (H(ix + 1, iz + 1) - H(ix, iz + 1)) * u;
                return s + (t - s) * v;
            }

            /// <summary>from 에서 to 까지, to 가 없으면 이미 난 길 가운데 가장 가기 쉬운 곳까지 잇는다.</summary>
            public void Join(PlanPoint from, PlanPoint? to, float reach)
            {
                int start = At(from), goal = to.HasValue ? At(to.Value) : -1;
                if (to == null && m_Net[start]) return;
                m_Turn++;
                var open = new Heap();
                m_Best[start] = 0f; m_From[start] = -1; m_Round[start] = m_Turn;
                open.Push(0f, start);
                int end = -1;
                while (open.Count > 0)
                {
                    var (best, i) = open.Pop();
                    if (best > m_Best[i]) continue;
                    if (goal >= 0 ? i == goal : m_Net[i]) { end = i; break; }
                    if (best > reach * 2.2f) return;
                    int cx = i % m_Size, cz = i / m_Size;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dz == 0) continue;
                            int x = cx + dx, z = cz + dz;
                            if (x < 2 || z < 2 || x >= m_Size - 2 || z >= m_Size - 2) continue;
                            int n = z * m_Size + x;
                            float c = Cost(n);
                            if (c < 0f) continue;
                            // 비스듬히 지날 때 모서리를 스치지 않게
                            if (dx != 0 && dz != 0 && (Cost(cz * m_Size + x) < 0f || Cost(z * m_Size + cx) < 0f)) continue;
                            float d = best + c * Cell * (dx != 0 && dz != 0 ? 1.414f : 1f);
                            if (m_Round[n] == m_Turn && m_Best[n] <= d) continue;
                            m_Round[n] = m_Turn; m_Best[n] = d; m_From[n] = i;
                            open.Push(d, n);
                        }
                }
                if (end < 0) return;
                var cells = new List<int>();
                for (int i = end; i >= 0; i = m_From[i]) cells.Add(i);
                cells.Reverse();
                // 이미 난 길을 따라간 토막은 빼고 새로 밟은 토막만 남긴다
                var run = new List<int>();
                foreach (int i in cells)
                {
                    run.Add(i);
                    if (!m_Net[i]) continue;
                    if (run.Count > 2) Lay(run);
                    run.Clear();
                    run.Add(i);
                }
                if (run.Count > 2) Lay(run);
            }

            void Lay(List<int> run)
            {
                foreach (int i in run) { if (!m_Net[i]) { m_Net[i] = true; m_Cost[i] = 0.45f; } }
                var line = new List<PlanPoint>();
                for (int i = 0; i < run.Count; i += 3) line.Add(Mid(run[i]));
                if ((run.Count - 1) % 3 != 0) line.Add(Mid(run[run.Count - 1]));
                for (int pass = 0; pass < 2; pass++)
                {
                    var soft = new List<PlanPoint> { line[0] };
                    for (int i = 1; i < line.Count; i++)
                    {
                        PlanPoint a = line[i - 1], b = line[i];
                        soft.Add(new PlanPoint(a.X * 0.75f + b.X * 0.25f, a.Z * 0.75f + b.Z * 0.25f));
                        soft.Add(new PlanPoint(a.X * 0.25f + b.X * 0.75f, a.Z * 0.25f + b.Z * 0.75f));
                    }
                    soft.Add(line[line.Count - 1]);
                    line = soft;
                }
                var steps = Walk(line);
                // 매만지다 물건에 닿았으면 찾은 칸을 그대로 따른다
                if (steps.Exists(p => m_Plan.Hits(p.X, p.Z, 0.45f))) steps = Walk(run.ConvertAll(Mid));
                if (steps.Count > 2) m_Plan.Paths.Add(steps);
            }

            /// <summary>꺾은줄을 고른 간격의 점으로 바꾼다.</summary>
            static List<PlanPoint> Walk(List<PlanPoint> line)
            {
                var steps = new List<PlanPoint> { line[0] };
                float left = MapPlan.PathStep;
                for (int i = 1; i < line.Count; i++)
                {
                    PlanPoint a = line[i - 1], b = line[i];
                    float len = a.To(b), s = left;
                    for (; s <= len; s += MapPlan.PathStep) steps.Add(new PlanPoint((float)Math.Round(a.X + (b.X - a.X) * s / len, 2), (float)Math.Round(a.Z + (b.Z - a.Z) * s / len, 2)));
                    left = s - len;
                }
                return steps;
            }
        }

        /// <summary>가장 작은 값부터 꺼내는 더미. 값이 같으면 칸 번호가 작은 것부터라 늘 같은 길이 나온다.</summary>
        sealed class Heap
        {
            readonly List<(float k, int i)> m_List = new List<(float, int)>();
            public int Count => m_List.Count;
            static bool Less((float k, int i) a, (float k, int i) b) => a.k < b.k || (a.k == b.k && a.i < b.i);

            public void Push(float k, int i)
            {
                m_List.Add((k, i));
                for (int c = m_List.Count - 1; c > 0;)
                {
                    int p = (c - 1) / 2;
                    if (!Less(m_List[c], m_List[p])) break;
                    (m_List[c], m_List[p]) = (m_List[p], m_List[c]);
                    c = p;
                }
            }

            public (float, int) Pop()
            {
                var top = m_List[0];
                int last = m_List.Count - 1;
                m_List[0] = m_List[last];
                m_List.RemoveAt(last);
                for (int p = 0; ;)
                {
                    int c = p * 2 + 1;
                    if (c >= last) break;
                    if (c + 1 < last && Less(m_List[c + 1], m_List[c])) c++;
                    if (!Less(m_List[c], m_List[p])) break;
                    (m_List[c], m_List[p]) = (m_List[p], m_List[c]);
                    p = c;
                }
                return top;
            }
        }
    }
}
