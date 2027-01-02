using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>탈출 지점의 생김새 갈래.</summary>
    public enum ExitKind { Checkpoint, Gate, Road, Bridge, Trail, Logging, Subway, Tunnel, Mine, Crypt, Drain, Sluice, Vent, Boat, Rail, Smuggler, Plane, Heli, Lift, BusStop, Dock }

    /// <summary>탈출 지점 하나의 모습을 정하는 값. 자리와 범위, 여닫힘의 규칙은 여기에 없다.</summary>
    public sealed class ExitSpot
    {
        public string Name = "";
        public ExitKind Kind;
        public MapLayout Zone;
        public bool Toll, Tight;
        /// <summary>바깥쪽(그림의 +z)이 세계에서 바라보는 방위 (도, 0 이 +z, 90 이 +x).</summary>
        public float Yaw;
        /// <summary>탈출 지점 가운데에서 막힌 면(담장이나 벽, 물가)까지의 거리 (m).</summary>
        public float Wall = 12.5f;
        /// <summary>담장에 내는 틈의 반 너비 (0 이면 담장을 트지 않는다).</summary>
        public float Gap;
        /// <summary>길이 없는 곳(0), 흙길(1), 포장된 길(2).</summary>
        public int Path;
        /// <summary>길의 반 너비 (m).</summary>
        public float Half;
        public int Seed;
        /// <summary>그림 좌표의 자리가 반지름 r 만큼 비어 있는지 (없으면 다 비었다).</summary>
        public Func<float, float, float, bool> Free;
        /// <summary>담장 밖 땅, 찻길의 빛깔.</summary>
        public Tint Ground = new Tint(0.2f, 0.25f, 0.14f), Tar = new Tint(0.24f, 0.25f, 0.27f), Dirt = new Tint(0.36f, 0.28f, 0.19f);
    }

    /// <summary>탈출 지점의 이름과 둘레를 보고 모습을 정한다. 설계도와 난수를 건드리지 않는다.</summary>
    public static class ExitRules
    {
        /// <summary>담장의 안쪽 면은 지도 끝에서 이만큼 밖이다.</summary>
        public const float FenceFace = 0.5f;

        public static ExitKind KindOf(string n)
        {
            bool Has(params string[] w) { foreach (var s in w) if (n.Contains(s)) return true; return false; }
            if (Has("수송기")) return ExitKind.Plane;
            if (Has("이착륙장")) return ExitKind.Heli;
            if (Has("승강장")) return ExitKind.Lift;
            if (Has("정류장")) return ExitKind.BusStop;
            if (Has("지하철")) return ExitKind.Subway;
            if (Has("지하 통로")) return ExitKind.Crypt;
            if (Has("터널")) return ExitKind.Tunnel;
            if (Has("갱도")) return ExitKind.Mine;
            if (Has("배수", "하수")) return ExitKind.Drain;
            if (Has("수문")) return ExitKind.Sluice;
            if (Has("환기구")) return ExitKind.Vent;
            if (Has("뱃길", "선착장", "작은 배", "잔교")) return ExitKind.Boat;
            if (Has("철로")) return ExitKind.Rail;
            if (Has("밀수꾼", "사냥꾼")) return ExitKind.Smuggler;
            if (Has("검문소")) return ExitKind.Checkpoint;
            if (Has("하역장", "화물로")) return ExitKind.Dock;
            if (Has("정문", "서문", "출입문", "뒷문")) return ExitKind.Gate;
            if (Has("벌목")) return ExitKind.Logging;
            if (Has("다리")) return ExitKind.Bridge;
            if (Has("큰길", "도로", "진입로")) return ExitKind.Road;
            return ExitKind.Trail;
        }

        static float GapOf(ExitKind k, string name, float half)
        {
            switch (k)
            {
                case ExitKind.Checkpoint: case ExitKind.Road: case ExitKind.Bridge: case ExitKind.BusStop: return Math.Max(half, 4f) + 0.7f;
                case ExitKind.Gate: return name.Contains("뒷문") ? 2.6f : Math.Max(half, 4f) + 0.6f;
                case ExitKind.Dock: return 5.4f;
                case ExitKind.Tunnel: return 4.6f;
                case ExitKind.Subway: return Math.Max(half, 3.2f) + 0.4f;
                case ExitKind.Rail: return 3f;
                case ExitKind.Heli: return 9f;
                case ExitKind.Lift: return 4.6f;
                case ExitKind.Boat: return 3.4f;
                case ExitKind.Drain: case ExitKind.Vent: return 2.2f;
                case ExitKind.Sluice: case ExitKind.Mine: return 2.6f;
                case ExitKind.Smuggler: return 2.3f;
                default: return Math.Max(half, 2.5f) + 0.5f;
            }
        }

        /// <summary>설계도의 탈출 지점 하나.</summary>
        public static ExitSpot SpotOf(MapPlan plan, PlanExit e, MapLayout def)
        {
            float x = e.At.X, z = e.At.Z, h = plan.Half;
            var s = new ExitSpot { Name = e.Name, Kind = KindOf(e.Name), Zone = plan.LayoutAt(x, z, def), Toll = e.Toll, Tight = e.NoBackpack, Seed = (int)Math.Abs(Math.Round(x) * 31 + Math.Round(z) * 17) % 97 };
            float shore = -h;
            if (plan.OpenSea) foreach (var w in plan.Waters) shore = Math.Max(shore, w.Z1);
            // 가장 가까운 지도 끝으로 나간다
            float west = x + h, east = h - x, south = z + h, north = h - z, least = Math.Min(Math.Min(west, east), Math.Min(south, north));
            s.Yaw = least == west ? 270f : least == east ? 90f : least == north ? 0f : 180f;
            s.Wall = least + FenceFace;
            bool inland = least > 40f, sea = !inland && plan.OpenSea && s.Yaw == 180f;
            if (sea) s.Wall = Math.Max(4f, least);
            if (inland)
            {
                s.Wall = 7.6f; s.Yaw = 0f;
                if (s.Kind == ExitKind.Plane) { s.Yaw = 270f; s.Wall = 20f; }
                else if (s.Kind == ExitKind.Crypt)
                {
                    // 가까운 건물의 벽에 기댄다
                    float best = 14f;
                    foreach (var b in plan.Buildings)
                    {
                        void Side(float d, float yaw, bool along) { if (along && d > 3f && d < best) { best = d; s.Yaw = yaw; s.Wall = d - PlanBuilding.WallThickness * 0.5f; } }
                        bool inZ = z > b.Z0 + 1.5f && z < b.Z1 - 1.5f, inX = x > b.X0 + 1.5f && x < b.X1 - 1.5f;
                        Side(x - b.X1, 270f, inZ); Side(b.X0 - x, 90f, inZ); Side(z - b.Z1, 180f, inX); Side(b.Z0 - z, 0f, inX);
                    }
                }
                else
                {
                    // 앞이 가장 넓게 빈 쪽
                    int most = -1, pick = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        s.Yaw = k * 90f; int n = 0;
                        for (float a = -2f; a <= 2f; a += 1f) for (float d = 4f; d <= 10f; d += 1f) { var q = ToWorld(s, x, z, a, d); if (!plan.Hits(q.X, q.Z, 0.4f)) n += plan.OnRoad(q.X, q.Z, 0f) ? 1 : 2; }
                        if (n > most) { most = n; pick = k; }
                    }
                    s.Yaw = pick * 90f;
                }
            }
            // 밖으로 이어지는 길
            var edge = ToWorld(s, x, z, 0f, Math.Min(s.Wall - 1f, 11f));
            foreach (var r in plan.Roads)
                if (r.Contains(edge.X, edge.Z, 0f) && r.Contains(x, z, 0f))
                {
                    bool alongX = s.Yaw == 90f || s.Yaw == 270f;
                    float half = (alongX ? r.Z1 - r.Z0 : r.X1 - r.X0) * 0.5f;
                    if (half > 7f) continue;
                    s.Half = Math.Max(s.Half, half); s.Path = Math.Max(s.Path, r.Dirt ? 1 : 2);
                }
            if (!inland && !sea) s.Gap = GapOf(s.Kind, s.Name, s.Half);
            var trees = new List<PlanPoint>();
            foreach (var t in plan.Trees()) if (t.To(e.At) < 24f) trees.Add(t);
            s.Free = (a, d, r) =>
            {
                var q = ToWorld(s, x, z, a, d);
                if (plan.Hits(q.X, q.Z, r)) return false;
                foreach (var t in trees) if (t.To(q) < r + 0.5f) return false;
                foreach (var c in plan.Crates) if (new PlanPoint(c.X, c.Z).To(q) < r + 0.8f) return false;
                foreach (var l in plan.Lamps) if (l.To(q) < r + 0.4f) return false;
                return true;
            };
            return s;
        }

        /// <summary>그림 좌표(옆, 바깥쪽)를 세계 좌표로.</summary>
        public static PlanPoint ToWorld(ExitSpot s, float x, float z, float side, float ahead)
        {
            double a = s.Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), n = (float)Math.Sin(a);
            return new PlanPoint(x + side * c + ahead * n, z - side * n + ahead * c);
        }

        /// <summary>담장 한 변에 낼 틈들 (변을 따라 잰 자리의 가운데와 반 너비). yaw 는 그 변의 바깥쪽.</summary>
        public static List<(float at, float half)> Gaps(MapPlan plan, MapLayout def, float yaw)
        {
            var l = new List<(float at, float half)>();
            foreach (var e in plan.Exits)
            {
                var s = SpotOf(plan, e, def);
                if (s.Gap > 0f && s.Yaw == yaw) l.Add((yaw == 90f || yaw == 270f ? e.At.Z : e.At.X, s.Gap));
            }
            l.Sort((a, b) => a.at.CompareTo(b.at));
            return l;
        }
    }
}
