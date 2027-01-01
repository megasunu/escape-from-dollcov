using System;
using System.Collections.Generic;
using Dollcov.Core.Profile;

namespace Dollcov.Core.Progress
{
    /// <summary>전장에 놓인 쪽지 한 장. 설계도(<see cref="MapPlan"/>)와 따로 두므로 지도의 지문은 바뀌지 않는다.</summary>
    public sealed class RaidNote
    {
        /// <summary>저장 파일에 적히는 이름표. 바꾸지 않는다.</summary>
        public string Id;
        public string Map;
        /// <summary>놓인 장소의 이름과 쪽지의 제목, 본문.</summary>
        public string Place, Title, Text;
        /// <summary>올려 둔 물건. 없으면 바닥에 놓는다.</summary>
        public PlanProp? On;
        /// <summary>바닥이면 쪽지의 자리, 물건 위면 그 물건의 가운데 (가장 가까운 것을 찾는다).</summary>
        public float X, Z;
    }

    /// <summary>쪽지가 실제로 놓이는 자리: 높이(Y)와 방향(Yaw, 도).</summary>
    public readonly struct NoteSpot
    {
        public readonly float X, Y, Z, Yaw;
        public readonly bool OnFloor;
        /// <summary>보이는지 잴 때 겨누는 높이. 받친 물건의 충돌 상자가 쪽지보다 높은 것(의자 등받이)이 있어 그 위를 본다.</summary>
        public readonly float Look;
        public NoteSpot(float x, float y, float z, float yaw, bool onFloor, float look) { X = x; Y = y; Z = z; Yaw = yaw; OnFloor = onFloor; Look = look; }
    }

    /// <summary>쪽지 등록부. 목록은 Data/Notes 에 있다.</summary>
    public static class NoteDatabase
    {
        static readonly List<RaidNote> s_Notes = new List<RaidNote>();

        public static IReadOnlyList<RaidNote> All => s_Notes;
        public static RaidNote Get(string id) => s_Notes.Find(n => n.Id == id);
        public static List<RaidNote> OfMap(string map) => s_Notes.FindAll(n => n.Map == map);
        public static void Register(RaidNote n) => Registry.Put(s_Notes, n, x => x.Id);
        public static void Clear() => s_Notes.Clear();
    }

    /// <summary>쪽지의 자리와 읽은 기록. 읽어도 돈·경험치·물건은 주지 않는다.</summary>
    public static class NoteLogic
    {
        /// <summary>
        /// 쪽지를 읽을 수 있는 거리 (m). 상자를 뒤지는 거리(2.4m)보다 조금 길어, 곁에 상자나 쓰러진 적이 있어도 한 걸음 물러서면 읽힌다.
        /// </summary>
        public const float Reach = 2.9f;
        /// <summary>쪽지를 적어 둔 자리에서 이 안에 있는 물건만 받침으로 삼는다.</summary>
        public const float FindWithin = 1f;

        /// <summary>
        /// 물건 위에서 쪽지가 놓이는 자리 (물건 기준 x, z)와 높이. 살림(RaidClutter 의 s_Tops)과 물건 모양을 피한 빈 곳이다.
        /// </summary>
        public static bool Top(PlanProp kind, out float x, out float y, out float z)
        {
            (x, y, z) = kind switch
            {
                PlanProp.Table => (-0.33f, 0.78f, 0.1f),
                PlanProp.Desk => (0f, 0.83f, -0.18f),
                PlanProp.Counter => (-0.25f, 1.1f, 0f),
                PlanProp.CashDesk => (0.2f, 0.965f, -0.2f),
                PlanProp.Workbench => (0.48f, 0.915f, -0.18f),
                PlanProp.Bench => (0f, 0.495f, -0.05f),
                PlanProp.Bed => (-0.2f, 0.615f, -0.5f),
                PlanProp.Sofa => (0f, 0.545f, -0.05f),
                _ => (0f, 0f, 0f),
            };
            return y > 0f;
        }

        public static NoteSpot SpotOf(MapPlan plan, RaidNote n)
        {
            // 쪽지마다 조금씩 비뚤게 (판마다 같다)
            float tilt = 0f;
            foreach (char c in n.Id) tilt = (tilt * 7f + c) % 41f;
            tilt -= 20f;
            if (n.On.HasValue && Top(n.On.Value, out float tx, out float ty, out float tz))
            {
                PlanItem? best = null;
                float near = FindWithin;
                foreach (var i in plan.Items)
                {
                    if (i.Kind != n.On.Value) continue;
                    float d = new PlanPoint(i.X, i.Z).To(new PlanPoint(n.X, n.Z));
                    if (d < near) { near = d; best = i; }
                }
                if (best.HasValue)
                {
                    var b = best.Value;
                    double a = b.Yaw * Math.PI / 180.0;
                    float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
                    return new NoteSpot(b.X + tx * cos + tz * sin, ty, b.Z - tx * sin + tz * cos, b.Yaw + tilt, false, PlanItem.SizeOf(b.Kind).h + 0.06f);
                }
            }
            float y = plan.Indoors(n.X, n.Z, 0f) ? 0.115f : 0.05f;
            return new NoteSpot(n.X, y, n.Z, tilt, true, y + 0.3f);
        }

        /// <summary>상자를 뒤지는 거리 (PlayerController 가 쓴다).</summary>
        public const float CrateReach = 2.4f;
        /// <summary>읽는 사람의 몸 반지름과 눈높이 (m). 눈높이는 웅크려도 같게 본다.</summary>
        public const float Body = 0.45f, Eye = 1.25f;

        /// <summary>
        /// 쪽지를 읽으려고 설 수 있는 자리: 비어 있고, 쪽지까지 벽이나 높은 물건이 가리지 않고, 나올 수 있는 모든 상자에서 떨어져 키가 겹치지 않는다.
        /// ok 로 걸어서 닿는 곳인지 같은 조건을 더 건다. 없으면 null.
        /// </summary>
        public static PlanPoint? StandFor(MapPlan plan, NoteSpot s, Func<float, float, bool> ok = null)
        {
            var at = new PlanPoint(s.X, s.Z);
            const float clear = CrateReach + 0.05f;
            // 가까운 것만 추려 둔다
            var crates = new List<PlanPoint>();
            foreach (var c in plan.Crates) crates.Add(new PlanPoint(c.X, c.Z));
            crates.AddRange(plan.CacheSpots);
            crates.AddRange(plan.RescueSpots);
            crates.RemoveAll(c => c.To(at) > Reach + clear);
            var tall = plan.Items.FindAll(i => PlanItem.SizeOf(i.Kind).h > s.Look - 0.01f && new PlanPoint(i.X, i.Z).To(at) < 30f);
            for (float r = 0.7f; r < Reach - 0.15f; r += 0.2f)
                for (int k = 0; k < 24; k++)
                {
                    double a = k * Math.PI / 12.0;
                    var p = new PlanPoint(s.X + (float)Math.Sin(a) * r, s.Z + (float)Math.Cos(a) * r);
                    if (plan.Hits(p.X, p.Z, Body) || (ok != null && !ok(p.X, p.Z)) || crates.Exists(c => c.To(p) < clear)) continue;
                    bool hidden = false;
                    for (float t = 0f; t <= 1f && !hidden; t += 0.04f)
                    {
                        float x = p.X + (s.X - p.X) * t, z = p.Z + (s.Z - p.Z) * t, y = Eye + (s.Look - Eye) * t;
                        hidden = plan.HitsWall(x, z, 0.02f) || tall.Exists(i => Covers(i, x, y, z));
                    }
                    if (!hidden) return p;
                }
            return null;
        }

        /// <summary>물건의 충돌 상자가 (x, y, z) 를 품는지.</summary>
        static bool Covers(PlanItem i, float x, float y, float z)
        {
            var (w, h, d) = PlanItem.SizeOf(i.Kind);
            if (y >= h) return false;
            double a = i.Yaw * Math.PI / 180.0;
            float dx = x - i.X, dz = z - i.Z;
            return Math.Abs(dx * Math.Cos(a) - dz * Math.Sin(a)) < w * 0.5f && Math.Abs(dx * Math.Sin(a) + dz * Math.Cos(a)) < d * 0.5f;
        }

        public static bool IsRead(PlayerProfile p, string id) => p.ReadNotes.Contains(id);

        /// <summary>읽은 것으로 적는다. 이번에 처음 읽었으면 true.</summary>
        public static bool Read(PlayerProfile p, string id) => NoteDatabase.Get(id) != null && p.ReadNotes.Add(id);

        /// <summary>한 지도(또는 map 이 null 이면 모두)에서 읽은 수와 전체 수.</summary>
        public static (int read, int all) Count(PlayerProfile p, string map = null)
        {
            int read = 0, all = 0;
            foreach (var n in NoteDatabase.All)
            {
                if (map != null && n.Map != map) continue;
                all++;
                if (IsRead(p, n.Id)) read++;
            }
            return (read, all);
        }
    }
}
