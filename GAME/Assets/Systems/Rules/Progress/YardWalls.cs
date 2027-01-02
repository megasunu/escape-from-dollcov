using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>마당 담의 생김새. 구역마다 어울리는 것만 고른다 (<see cref="YardWalls.LooksOf"/>).</summary>
    public enum YardLook { Planter, Tiled, Poster, Brick, BrickFence, HedgeWall, Sheet, Blast, Logs, DryStone, Stucco, FieldStone, Bags, Wired, Planks, Reed }

    /// <summary>담 토막의 끝: 다른 토막과 곧게 이어짐, 꺾인 모서리, 홀로 끝남, 허물어져 끝남.</summary>
    public enum YardEnd { Joined, Corner, Free, Fallen }

    /// <summary>담 한 토막의 모습을 정하는 값.</summary>
    public struct YardWall
    {
        public YardLook Look;
        public MapLayout Zone;
        public int Seed;
        /// <summary>담 기준 -x 쪽과 +x 쪽의 끝.</summary>
        public YardEnd Left, Right;
        /// <summary>총알을 맞은 쪽 (담 기준 z 의 부호, 0 이면 없음).</summary>
        public int Hit;
        /// <summary>물건을 기대 세울 쪽 (0 이면 자리가 없음).</summary>
        public int Lean;
    }

    /// <summary>
    /// 마당 담(<see cref="PlanProp.GardenWall"/>)마다 어떤 담인지 정한다. 이어진 토막은 한 담이므로 같은 모습이고, 가까운 장소마다 갈래가 다르다.
    /// 자리와 충돌체는 그대로 두고 지도의 난수를 쓰지 않는다.
    /// </summary>
    public sealed class YardWalls
    {
        const float Half = 2f, Near = 0.75f;
        readonly Dictionary<long, YardWall> m_Of = new Dictionary<long, YardWall>();
        static long Key(PlanItem i) => ((long)Math.Round(i.X * 100f) << 32) ^ (uint)(int)Math.Round(i.Z * 100f);

        static readonly YardLook[] s_Down = { YardLook.Planter, YardLook.Tiled, YardLook.Poster, YardLook.Brick, YardLook.Planter, YardLook.Poster, YardLook.Tiled }, s_Hosp = { YardLook.Tiled, YardLook.Stucco },
            s_Home = { YardLook.Brick, YardLook.BrickFence, YardLook.HedgeWall }, s_Yard = { YardLook.Sheet, YardLook.Blast }, s_Wood = { YardLook.Logs, YardLook.DryStone },
            s_Rest = { YardLook.Stucco, YardLook.FieldStone }, s_Snow = { YardLook.Bags, YardLook.Wired }, s_Marsh = { YardLook.Planks, YardLook.Reed };

        public static YardLook[] LooksOf(MapLayout zone)
        {
            switch (zone)
            {
                case MapLayout.Downtown: return s_Down;
                case MapLayout.Hospital: return s_Hosp;
                case MapLayout.Factory: case MapLayout.Port: return s_Yard;
                case MapLayout.Woods: return s_Wood;
                case MapLayout.Resort: return s_Rest;
                case MapLayout.Snow: return s_Snow;
                case MapLayout.Marsh: return s_Marsh;
                default: return s_Home;
            }
        }

        public YardWall this[PlanItem i] => m_Of.TryGetValue(Key(i), out var w) ? w : new YardWall { Look = YardLook.Brick, Left = YardEnd.Free, Right = YardEnd.Free };

        readonly Dictionary<long, int> m_Faces = new Dictionary<long, int>();
        LandMesh m_Count;

        /// <summary>담의 몸을 그리고, 잔손질이 쓸 면 수를 적어 둔다. 빈 그물에만 담는다.</summary>
        public void Body(PlanItem i, LandMesh to)
        {
            YardWallForms.Body(this[i], to);
            m_Faces[Key(i)] = to.Faces;
        }

        /// <summary>담의 잔손질. 몸을 그린 적이 있으면 다시 그려 세지 않는다.</summary>
        public void Trim(PlanItem i, LandMesh to)
        {
            if (!m_Faces.TryGetValue(Key(i), out int body))
            {
                Body(i, (m_Count ??= new LandMesh()).Clear());
                body = m_Faces[Key(i)];
            }
            YardWallForms.Trim(this[i], to, body);
        }

        static int Mix(float x, float z, int k)
        {
            unchecked
            {
                uint h = (uint)((int)Math.Round(x * 20f) * 374761393 + (int)Math.Round(z * 20f) * 668265263 + k * 1274126177);
                h = (h ^ (h >> 15)) * 2246822519u; h = (h ^ (h >> 13)) * 3266489917u;
                return (int)((h ^ (h >> 16)) & 0x7fffffff);
            }
        }

        public YardWalls(MapPlan plan, MapLayout layout, ScarRules scars)
        {
            var l = new List<PlanItem>();
            foreach (var i in plan.Items) if (i.Kind == PlanProp.GardenWall) l.Add(i);
            int n = l.Count;
            var dir = new (float x, float z)[n];
            var root = new int[n];
            for (int i = 0; i < n; i++) { double a = l[i].Yaw * Math.PI / 180.0; dir[i] = ((float)Math.Cos(a), -(float)Math.Sin(a)); root[i] = i; }
            int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            var ends = new YardEnd[n, 2];
            for (int i = 0; i < n; i++)
                for (int e = 0; e < 2; e++)
                {
                    float s = e == 0 ? -Half : Half, x = l[i].X + dir[i].x * s, z = l[i].Z + dir[i].z * s;
                    var end = YardEnd.Free;
                    for (int k = 0; k < n; k++)
                    {
                        if (k == i) continue;
                        float dx = x - l[k].X, dz = z - l[k].Z;
                        if (dx * dx + dz * dz > 9f) continue;
                        float t = Math.Max(-Half, Math.Min(Half, dx * dir[k].x + dz * dir[k].z)), px = dx - dir[k].x * t, pz = dz - dir[k].z * t;
                        if (px * px + pz * pz > Near * Near) continue;
                        int a = Root(i), b = Root(k);
                        root[Math.Max(a, b)] = Math.Min(a, b);
                        bool along = Math.Abs(dir[i].x * dir[k].x + dir[i].z * dir[k].z) > 0.95f;
                        if (!along) end = YardEnd.Corner; else if (end == YardEnd.Free) end = YardEnd.Joined;
                    }
                    if (end == YardEnd.Free && Mix(x, z, 1) % 100 < 30) end = YardEnd.Fallen;
                    ends[i, e] = end;
                }
            for (int i = 0; i < n; i++)
            {
                var q = l[i]; var first = l[Root(i)];
                var zone = plan.LayoutAt(first.X, first.Z, layout);
                var looks = LooksOf(zone);
                float best = float.MaxValue; int place = 0;
                foreach (var b in plan.Labels)
                {
                    float dx = b.At.X - first.X, dz = b.At.Z - first.Z, d = dx * dx + dz * dz;
                    if (d < best) { best = d; place = Mix(b.At.X, b.At.Z, 2); }
                }
                // 장소마다 두 갈래가 섞이되 이어진 담은 하나다
                var w = new YardWall { Zone = zone, Look = looks[(place + Mix(first.X, first.Z, 3) % 2) % looks.Length], Seed = Mix(q.X, q.Z, 4), Left = ends[i, 0], Right = ends[i, 1] };
                // 담 기준의 앞(+z)이 지도에서 보는 쪽
                float nx = -dir[i].z, nz = dir[i].x;
                int Side(float x, float z) => (x - q.X) * nx + (z - q.Z) * nz > 0f ? 1 : -1;
                float closest = 15f * 15f;
                if (scars != null)
                    foreach (var s in scars.Sites)
                    {
                        float dx = q.X - s.X, dz = q.Z - s.Z, d = dx * dx + dz * dz;
                        if (d >= closest) continue;
                        if (s.Kind == ScarKind.Blast) { if (d < 25f) { closest = d; w.Hit = Side(s.X, s.Z); } continue; }
                        if (s.Kind != ScarKind.Stand) continue;
                        // 숨은 담은 그 건너편을 맞고, 쏘던 쪽에 선 담은 쏜 쪽을 맞는다
                        if (d < 3.6f * 3.6f) { closest = d; w.Hit = -Side(s.X, s.Z); }
                        else if (dx * (float)Math.Sin(s.Yaw) + dz * (float)Math.Cos(s.Yaw) > 0.85f * (float)Math.Sqrt(d)) { closest = d; w.Hit = Side(s.X, s.Z); }
                    }
                for (int k = 0; k < 2 && w.Hit == 0 && w.Lean == 0; k++)
                {
                    int side = (Mix(q.X, q.Z, 5) + k) % 2 == 0 ? 1 : -1;
                    bool free = true;
                    for (int t = -1; t < 2 && free; t++)
                    {
                        float x = q.X + dir[i].x * t * 0.9f + nx * side * 0.6f, z = q.Z + dir[i].z * t * 0.9f + nz * side * 0.6f;
                        free = !plan.Hits(x, z, 0.35f) && (scars == null || scars.Clear(x, z, 0.4f));
                    }
                    if (free) w.Lean = side;
                }
                m_Of[Key(q)] = w;
            }
        }
    }
}
