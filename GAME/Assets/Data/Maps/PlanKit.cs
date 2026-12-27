using System;
using System.Collections.Generic;
using Dollcov.Core.Loot;
using Dollcov.Core.Progress;

namespace Dollcov.Data
{
    /// <summary>고정 지도 설계도를 짧게 적기 위한 도구.</summary>
    static class PlanKit
    {
        internal static PlanDoor[] At(params PlanDoor[] doors) => doors;

        /// <summary>같은 물건을 여러 자리에 놓는다 (x, z 를 번갈아 적는다).</summary>
        internal static void Put(MapPlan m, PlanProp kind, float yaw, params float[] xz)
        {
            for (int i = 0; i + 1 < xz.Length; i += 2) m.Items.Add(new PlanItem(kind, xz[i], xz[i + 1], yaw));
        }

        internal static void Crate(MapPlan m, ContainerKind kind, float x, float z, float yaw, float chance = 0.85f, float richness = 1f)
            => m.Crates.Add(new PlanCrate(kind, x, z, yaw, chance, richness));

        internal static PlanExit Exit(MapPlan m, string id, string name, float x, float z)
        {
            var e = new PlanExit { Id = id, Name = name, At = new PlanPoint(x, z) };
            m.Exits.Add(e);
            return e;
        }

        internal static void Spawn(MapPlan m, float x, float z, params string[] exits)
            => m.Spawns.Add(new PlanSpawn { At = new PlanPoint(x, z), OpenExits = exits });

        // ── 설계도 조각을 큰 지도에 옮겨 찍기 ──

        /// <summary>
        /// 조각 설계도 src 를 (dx, dz) 로 옮기고 시계 방향으로 90도씩 turns 번 돌려 m 에 더한다.
        /// 출발·탈출구는 옮기지 않는다. roads 가 거짓이면 조각을 끝에서 끝까지 가로지르는 길·철로는 뺀다 (큰 지도가 이어서 다시 깐다).
        /// </summary>
        internal static void Stamp(MapPlan m, MapPlan src, float dx, float dz, int turns = 0, bool roads = true, float rich = 1f)
        {
            turns = (turns % 4 + 4) % 4;
            PlanPoint P(PlanPoint p)
            {
                float x = p.X, z = p.Z;
                for (int i = 0; i < turns; i++) (x, z) = (z, -x);
                return new PlanPoint(x + dx, z + dz);
            }
            (float x0, float z0, float x1, float z1) R(float x0, float z0, float x1, float z1)
            {
                PlanPoint a = P(new PlanPoint(x0, z0)), b = P(new PlanPoint(x1, z1));
                return (Math.Min(a.X, b.X), Math.Min(a.Z, b.Z), Math.Max(a.X, b.X), Math.Max(a.Z, b.Z));
            }
            PlanRoad Road(PlanRoad r)
            {
                var q = R(r.X0, r.Z0, r.X1, r.Z1);
                return new PlanRoad(q.x0, q.z0, q.x1, q.z1, r.Asphalt, r.Dirt);
            }
            bool Through(PlanRoad r) => !roads && (r.X1 - r.X0 >= src.Half * 2f || r.Z1 - r.Z0 >= src.Half * 2f);

            foreach (var r in src.Roads) if (!Through(r)) m.Roads.Add(Road(r));
            foreach (var r in src.Rails) if (!Through(r)) m.Rails.Add(Road(r));
            foreach (var r in src.Paved) m.Paved.Add(Road(r));
            foreach (var r in src.Waters) m.Waters.Add(Road(r));
            foreach (var r in src.Ice) m.Ice.Add(Road(r));
            foreach (var r in src.Keep) m.Keep.Add(Road(r));
            foreach (var k in src.Marks) { var q = R(k.X0, k.Z0, k.X1, k.Z1); m.Marks.Add(new PlanMark(k.Look, q.x0, q.z0, q.x1, q.z1)); }
            foreach (var r in src.NoTrees) m.NoTrees.Add(Road(r));
            foreach (var b in src.Buildings)
            {
                var q = R(b.X0, b.Z0, b.X1, b.Z1);
                var n = new PlanBuilding(b.Name, b.Look, q.x0, q.z0, q.x1, q.z1, b.Height);
                foreach (var w in b.Walls)
                {
                    PlanPoint At2(float along) => P(w.AlongX ? new PlanPoint(along, w.Line) : new PlanPoint(w.Line, along));
                    bool alongX = turns % 2 == 0 ? w.AlongX : !w.AlongX;
                    float Along(float v) => alongX ? At2(v).X : At2(v).Z;
                    var doors = new PlanDoor[w.Doors.Length];
                    for (int i = 0; i < doors.Length; i++) doors[i] = new PlanDoor(Along(w.Doors[i].At), w.Doors[i].Width);
                    n.Walls.Add(new PlanWall
                    {
                        AlongX = alongX, Outer = w.Outer, Line = alongX ? At2(w.From).Z : At2(w.From).X,
                        From = Math.Min(Along(w.From), Along(w.To)), To = Math.Max(Along(w.From), Along(w.To)), Doors = doors,
                    });
                }
                m.Buildings.Add(n);
            }
            foreach (var i in src.Items) { var p = P(new PlanPoint(i.X, i.Z)); m.Items.Add(new PlanItem(i.Kind, p.X, p.Z, (i.Yaw + turns * 90f + 360f) % 360f)); }
            foreach (var g in src.Groves) { var q = R(g.X0, g.Z0, g.X1, g.Z1); m.Groves.Add(new PlanGrove(q.x0, q.z0, q.x1, q.z1, g.Count)); }
            foreach (var c in src.Crates) { var p = P(new PlanPoint(c.X, c.Z)); m.Crates.Add(new PlanCrate(c.Kind, p.X, p.Z, c.Yaw + turns * 90f, c.Chance, c.Richness * rich)); }
            foreach (var p in src.Lamps) m.Lamps.Add(P(p));
            foreach (var p in src.NightLamps) m.NightLamps.Add(P(p));
            foreach (var p in src.EnemySpots) m.EnemySpots.Add(P(p));
            foreach (var p in src.EliteSpots) m.EliteSpots.Add(P(p));
            foreach (var p in src.CacheSpots) m.CacheSpots.Add(P(p));
            foreach (var p in src.RescueSpots) m.RescueSpots.Add(P(p));
            foreach (var (a, b) in src.PoleLines) m.PoleLines.Add((P(a), P(b)));
            foreach (var l in src.Labels) { var p = P(l.At); m.Labels.Add(new PlanLabel(l.Text, p.X, p.Z, l.Major)); }
        }

        // ── 큰 지도의 빈 땅 채우기: 고정 난수로 늘 같은 자리에 뿌린다 ──

        /// <summary>바깥에 새로 놓을 수 있는 자리인지: 벽·물건·물·문앞·이미 정한 자리를 피한다.</summary>
        internal static bool Free(MapPlan m, float x, float z, float r, bool onRoad = false)
        {
            float lim = m.Half - 4f - r;
            if (Math.Abs(x) > lim || Math.Abs(z) > lim) return false;
            if (m.Indoors(x, z, r + 2.2f) || m.Hits(x, z, r + 1f)) return false;
            if (!onRoad && (m.Roads.Exists(q => q.Contains(x, z, r)) || m.Rails.Exists(q => q.Contains(x, z, r)))) return false;
            if (m.Ice.Exists(q => q.Contains(x, z, r)) || m.Keep.Exists(q => q.Contains(x, z, r))) return false;
            if (m.OnPath(x, z, r)) return false;
            var p = new PlanPoint(x, z);
            bool Near(List<PlanPoint> l, float d) => l.Exists(q => q.To(p) < d + r);
            if (Near(m.EnemySpots, 1f) || Near(m.EliteSpots, 1f) || Near(m.CacheSpots, 2f) || Near(m.RescueSpots, 2f) || Near(m.Lamps, 1f)) return false;
            if (m.Crates.Exists(c => new PlanPoint(c.X, c.Z).To(p) < 1.4f + r)) return false;
            return !m.Exits.Exists(e => e.At.To(p) < 5f + r) && !m.Spawns.Exists(s => s.At.To(p) < 5f + r);
        }

        /// <summary>네모 안에 물건을 count 개까지 뿌린다. yaw 가 음수면 아무 방향이나.</summary>
        internal static void Scatter(MapPlan m, Random rng, PlanProp kind, int count, float x0, float z0, float x1, float z1, float yaw = -1f, bool onRoad = false)
        {
            var (w, _, d) = PlanItem.SizeOf(kind);
            float r = (float)Math.Sqrt(w * w + d * d) * 0.5f;
            Tries(rng, count, x0, z0, x1, z1, (x, z) =>
            {
                if (!Free(m, x, z, Math.Min(r, kind == PlanProp.Cliff ? 5.2f : 2.9f), onRoad)) return false;
                float turn = yaw < 0f ? rng.Next(24) * 15f : yaw;
                if (kind == PlanProp.BusStop && !m.Roads.Exists(q => q.Asphalt && q.Contains(x, z, 4f))) return false;
                if (kind == PlanProp.Car)
                {
                    // 차는 찻길이나 그 옆, 포장된 마당에만 선다. 길에서는 길과 나란히 (가끔 비뚤게)
                    int at = m.Roads.FindIndex(q => (q.Asphalt || q.Dirt) && q.Contains(x, z, 5f));
                    if (at < 0 && !m.Paved.Exists(q => q.Contains(x, z, 0f))) return false;
                    if (m.NoTrees.Exists(q => q.Contains(x, z, 1f))) return false;
                    if (at >= 0 && yaw < 0f && rng.Next(100) < 80)
                        turn = (m.Roads[at].X1 - m.Roads[at].X0 > m.Roads[at].Z1 - m.Roads[at].Z0 ? 90f : 0f) + rng.Next(2) * 180f + rng.Next(-8, 9);
                }
                m.Items.Add(new PlanItem(kind, x, z, (turn + 360f) % 360f));
                return true;
            });
        }

        internal static void ScatterEnemies(MapPlan m, Random rng, int count, float x0, float z0, float x1, float z1)
            => Tries(rng, count, x0, z0, x1, z1, (x, z) =>
            {
                if (!Free(m, x, z, 0.6f, true) || m.EnemySpots.Exists(p => p.To(new PlanPoint(x, z)) < 14f)) return false;
                m.EnemySpots.Add(new PlanPoint(x, z));
                return true;
            });

        internal static void ScatterCrates(MapPlan m, Random rng, int count, float x0, float z0, float x1, float z1)
        {
            var kinds = new[] { ContainerKind.Junk, ContainerKind.Junk, ContainerKind.Weapons, ContainerKind.Medical };
            Tries(rng, count, x0, z0, x1, z1, (x, z) =>
            {
                if (!Free(m, x, z, 0.8f)) return false;
                Crate(m, kinds[rng.Next(kinds.Length)], x, z, rng.Next(12) * 30f, 0.6f);
                return true;
            });
        }

        static void Tries(Random rng, int count, float x0, float z0, float x1, float z1, Func<float, float, bool> put)
        {
            for (int tries = count * 25; tries > 0 && count > 0; tries--)
            {
                float x = x0 + (float)rng.NextDouble() * (x1 - x0), z = z0 + (float)rng.NextDouble() * (z1 - z0);
                if (put((float)Math.Round(x, 1), (float)Math.Round(z, 1))) count--;
            }
        }

        /// <summary>테니스장 바닥 줄과 그물 (남북으로 긴 24x11).</summary>
        internal static void Court(MapPlan m, float x, float z)
        {
            m.Keep.Add(new PlanRoad(x - 6, z - 12.5f, x + 6, z + 12.5f));
            Mark(m, MarkLook.Green, x - 7.5f, z - 14, x + 7.5f, z + 14); Outline(m, MarkLook.White, x - 5.4f, z - 11.8f, x + 5.4f, z + 11.8f); Outline(m, MarkLook.White, x - 4.1f, z - 6.4f, x + 4.1f, z + 6.4f); Mark(m, MarkLook.White, x - 0.05f, z - 6.4f, x + 0.05f, z + 6.4f);
            m.Items.Add(new PlanItem(PlanProp.TennisNet, x, z, 0));
            // 양 끝의 철망, 그물 옆 심판 자리와 쉬는 의자, 공을 담던 수레. 그물 앞에는 치다 만 인형 둘
            foreach (float e in new[] { -14.4f, 14.4f }) Put(m, PlanProp.WireFence, 0, x - 5.4f, z + e, x + 5.4f, z + e);
            float f = ((int)Math.Abs(x) / 5) % 2 == 0 ? 1f : -1f;   // 나란한 두 곳이 똑같아 보이지 않게 좌우를 뒤집는다
            Put(m, PlanProp.Bench, 90, x - f * 7.8f, z + 4.6f, x - f * 7.8f, z - 4.6f); Put(m, PlanProp.Bench, 90, x + f * 7.8f, z + 4.6f); Put(m, PlanProp.Desk, 90, x + f * 7.6f, z - 0.6f);
            Put(m, PlanProp.Boxes, 0, x + f * 7.8f, z - 5); Put(m, PlanProp.Vending, f > 0f ? 270 : 90, x + f * 8, z + 9); Put(m, PlanProp.Planter, 0, x - f * 7.8f, z + 11, x - f * 7.8f, z - 11, x + f * 7.8f, z - 11);
            Put(m, PlanProp.Mannequin, 180, x - f * 2.4f, z + 7.4f); Put(m, PlanProp.Mannequin, 0, x + f * 2, z - 8.2f); Put(m, PlanProp.Barrier, 20, x + f * 3, z + 3.4f);
        }

        /// <summary>바닥에 칠한 줄이나 깔개 한 칸.</summary>
        internal static void Mark(MapPlan m, MarkLook look, float x0, float z0, float x1, float z1) => m.Marks.Add(new PlanMark(look, x0, z0, x1, z1));
        /// <summary>네모 테두리로 칠한 줄.</summary>
        internal static void Outline(MapPlan m, MarkLook look, float x0, float z0, float x1, float z1, float wide = 0.1f)
        {
            Mark(m, look, x0, z0, x1, z0 + wide); Mark(m, look, x0, z1 - wide, x1, z1); Mark(m, look, x0, z0 + wide, x0 + wide, z1 - wide); Mark(m, look, x1 - wide, z0 + wide, x1, z1 - wide);
        }

        /// <summary>길을 따라 가로등을 세운다. 건물·물건·다른 길에 걸리는 자리는 건너뛴다.</summary>
        internal static void LampsAlong(MapPlan m, bool alongX, float line, float from, float to, float gap = 34f)
        {
            for (float s = from; s <= to; s += gap)
            {
                float x = alongX ? s : line, z = alongX ? line : s;
                if (Free(m, x, z, 0.5f)) m.Lamps.Add(new PlanPoint(x, z));
            }
        }

        /// <summary>큰 지도의 보급고·구조 자리 후보를 고르게 뿌린다.</summary>
        internal static void ScatterSpots(MapPlan m, Random rng, int caches, int rescues)
        {
            float lim = m.Half - 20f;
            void Add(List<PlanPoint> l, int n) => Tries(rng, n * 4, -lim, -lim, lim, lim, (x, z) =>
            {
                if (n <= 0 || !Free(m, x, z, 1.4f) || l.Exists(p => p.To(new PlanPoint(x, z)) < 110f)) return false;
                l.Add(new PlanPoint(x, z));
                n--;
                return true;
            });
            Add(m.CacheSpots, caches);
            Add(m.RescueSpots, rescues);
        }

        /// <summary>
        /// 구불구불 흐르는 강. path 는 강 가운데가 지나는 점들이며, alongX 면 (x, z) 로 서에서 동으로, 아니면 (z, x) 로 남에서 북으로 적는다.
        /// bridges 는 (건널 자리, 다리 폭, 돌다리인지) 이고 그 자리는 물을 끊는다.
        /// </summary>
        internal static void River(MapPlan m, bool alongX, float width, (float at, float mid)[] path, params (float at, float wide, bool stone)[] bridges)
        {
            float Mid(float s)
            {
                for (int i = 1; i < path.Length; i++)
                    if (s <= path[i].at)
                    {
                        float t = Math.Max(0f, (s - path[i - 1].at) / (path[i].at - path[i - 1].at));
                        t = t * t * (3f - 2f * t);
                        return path[i - 1].mid + (path[i].mid - path[i - 1].mid) * t;
                    }
                return path[path.Length - 1].mid;
            }
            void Water(float a, float b, float mid, float half)
            {
                m.Waters.Add(alongX ? new PlanRoad(a, mid - half, b, mid + half) : new PlanRoad(mid - half, a, mid + half, b));
            }
            float s0 = path[0].at, end = path[path.Length - 1].at;
            Array.Sort(bridges, (p, q) => p.at.CompareTo(q.at));
            for (int k = 0; k <= bridges.Length; k++)
            {
                float to = k < bridges.Length ? bridges[k].at - bridges[k].wide * 0.5f : end;
                int n = Math.Max(1, (int)Math.Round((to - s0) / 5f));
                for (int i = 0; i < n; i++)
                {
                    float a = s0 + (to - s0) * i / n, b = s0 + (to - s0) * (i + 1) / n;
                    // 다리 옆 칸은 다리와 같은 줄에 맞춘다
                    float mid = Mid(i == 0 && k > 0 ? bridges[k - 1].at : i == n - 1 && k < bridges.Length ? bridges[k].at : (a + b) * 0.5f);
                    Water(a, b, mid, width * 0.5f + (float)Math.Sin(a * 0.21f) * width * 0.08f);
                }
                if (k == bridges.Length) break;
                var (at, wide, stone) = bridges[k];
                float c = Mid(at), h = width * 0.5f + 1.6f;
                m.Bridges.Add(alongX ? new PlanBridge(at - wide * 0.5f, c - h, at + wide * 0.5f, c + h, false, stone) : new PlanBridge(c - h, at - wide * 0.5f, c + h, at + wide * 0.5f, true, stone));
                m.Keep.Add(alongX ? new PlanRoad(at - wide * 0.5f - 1f, c - h - 3f, at + wide * 0.5f + 1f, c + h + 3f) : new PlanRoad(c - h - 3f, at - wide * 0.5f - 1f, c + h + 3f, at + wide * 0.5f + 1f));
                s0 = at + wide * 0.5f;
            }
        }

        /// <summary>
        /// 가장자리가 둥글고 들쭉날쭉한 호수. decks 는 물 위에 띄운 널마루(건물도 올릴 수 있다), isles 는 둥근 섬 (가운데 x, z 와 반지름 둘).
        /// 물가에서 시작하는 널마루는 호수 밖으로 몇 m 나가게 적는다. gaps 는 마루 없이 물만 비우는 자리, ice 면 언 호수다.
        /// </summary>
        internal static void Lake(MapPlan m, float cx, float cz, float w, float d, int seed, (float x0, float z0, float x1, float z1)[] decks = null, (float x, float z, float rx, float rz)[] isles = null,
            (float x0, float z0, float x1, float z1)[] gaps = null, bool ice = false)
        {
            decks = decks ?? new (float, float, float, float)[0];
            isles = isles ?? new (float, float, float, float)[0];
            var cut = new List<(float x0, float z0, float x1, float z1)>(decks);
            if (gaps != null) cut.AddRange(gaps);
            var rng = new Random(seed);
            var wave = new float[8];
            for (int i = 0; i < wave.Length; i++) wave[i] = rng.Next(628) * 0.01f;
            float top = cz + d * 0.5f, low = cz - d * 0.5f;
            var cuts = new List<float>();
            int rows = Math.Max(6, (int)(d / 2.2f));
            for (int i = 0; i <= rows; i++) cuts.Add(low + d * i / rows);
            foreach (var k in cut) { if (k.z0 > low && k.z0 < top) cuts.Add(k.z0); if (k.z1 > low && k.z1 < top) cuts.Add(k.z1); }
            cuts.Sort();
            float Edge(float t, int o) => (float)(Math.Pow(1.0 - Math.Pow(Math.Abs(t), 2.4), 1.0 / 2.4) * (0.94 + 0.05 * Math.Sin(t * 5.3 + wave[o]) + 0.035 * Math.Sin(t * 12.1 + wave[o + 1])));
            for (int i = 1; i < cuts.Count; i++)
            {
                float a = cuts[i - 1], b = cuts[i], z = (a + b) * 0.5f, t = (z - cz) / (d * 0.5f);
                if (b - a < 0.02f) continue;
                var spans = new List<(float from, float to)> { (cx - w * 0.5f * Edge(t, 0), cx + w * 0.5f * Edge(t, 2)) };
                void Cut(float from, float to)
                {
                    var next = new List<(float, float)>();
                    foreach (var s in spans)
                    {
                        if (to <= s.from || from >= s.to) { next.Add(s); continue; }
                        if (from > s.from) next.Add((s.from, from));
                        if (to < s.to) next.Add((to, s.to));
                    }
                    spans = next;
                }
                foreach (var k in cut) if (k.z0 < b - 0.01f && k.z1 > a + 0.01f) Cut(k.x0, k.x1);
                for (int k = 0; k < isles.Length; k++)
                {
                    float u = (z - isles[k].z) / isles[k].rz;
                    if (Math.Abs(u) >= 1f) continue;
                    float half = isles[k].rx * (float)Math.Sqrt(1f - u * u);
                    Cut(isles[k].x - half * (0.95f + 0.07f * (float)Math.Sin(u * 6f + wave[4])), isles[k].x + half * (0.95f + 0.07f * (float)Math.Sin(u * 5f + wave[5])));
                }
                foreach (var s in spans) if (s.to - s.from > 0.3f) (ice ? m.Ice : m.Waters).Add(new PlanRoad(s.from, a, s.to, b));
            }
            foreach (var k in decks)
            {
                m.Bridges.Add(new PlanBridge(k.x0, k.z0, k.x1, k.z1, k.x1 - k.x0 > k.z1 - k.z0, false, true));
                m.Keep.Add(new PlanRoad(k.x0 - 0.5f, k.z0 - 0.5f, k.x1 + 0.5f, k.z1 + 0.5f));
            }
        }

        /// <summary>길잡이가 되는 장소의 이름을 지도를 전체로 펼쳤을 때도 보이게 한다. 오솔길을 낸 뒤에 부른다 (큰 이름은 오솔길의 목적지에서 빠지므로).</summary>
        internal static void Landmarks(MapPlan m, params string[] names)
        {
            for (int i = 0; i < m.Labels.Count; i++)
            {
                var l = m.Labels[i];
                if (!l.Major && Array.IndexOf(names, l.Text) >= 0) m.Labels[i] = new PlanLabel(l.Text, l.At.X, l.At.Z, true);
            }
        }

        internal static void Trail(MapPlan m, float x0, float z0, float x1, float z1) => m.Roads.Add(new PlanRoad(x0, z0, x1, z1, false, true));
    }
}
