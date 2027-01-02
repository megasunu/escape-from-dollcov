using System;
using System.Collections.Generic;

namespace Dollcov.Core.Progress
{
    /// <summary>방바닥의 갈래.</summary>
    public enum FloorKind
    {
        /// <summary>마루널</summary>
        Boards,
        /// <summary>빗살로 맞춘 고급 마루</summary>
        Parquet,
        /// <summary>네모 타일</summary>
        Tiles,
        /// <summary>두 빛깔 타일</summary>
        Checks,
        /// <summary>물 쓰는 방의 잔 타일</summary>
        Wet,
        /// <summary>넓은 장판</summary>
        Sheet,
        /// <summary>방 전체에 깐 양탄자</summary>
        Carpet,
        /// <summary>갈라진 시멘트</summary>
        Cement,
        /// <summary>큰 대리석 판</summary>
        Marble,
        /// <summary>흙바닥</summary>
        Earth,
    }

    /// <summary>건물 안 바닥: 벽으로 나뉜 방마다 쓰임에 맞는 바닥재를 깔고, 벽 아래의 때와 문턱, 깨진 자리를 얹는다.</summary>
    public sealed partial class GroundPaint
    {
        public sealed class Room
        {
            public readonly List<PlanRoad> Parts = new List<PlanRoad>();
            public readonly Dictionary<PlanProp, int> Things = new Dictionary<PlanProp, int>();
            public float Area;
            public FloorKind Kind;
            public Tint A, B;
            public int Id;
            public bool Has(params PlanProp[] any) { foreach (var k in any) if (Things.ContainsKey(k)) return true; return false; }
            public bool Holds(float x, float z, float pad) { foreach (var q in Parts) if (q.Contains(x, z, -pad)) return true; return false; }
        }

        readonly Dictionary<PlanBuilding, List<Room>> m_Rooms = new Dictionary<PlanBuilding, List<Room>>();

        /// <summary>건물을 벽을 따라 방으로 나눈다 (문은 벽으로 친다).</summary>
        public List<Room> RoomsOf(PlanBuilding b)
        {
            if (m_Rooms.TryGetValue(b, out var rooms)) return rooms;
            var xs = new List<float> { b.X0, b.X1 }; var zs = new List<float> { b.Z0, b.Z1 };
            void Put(List<float> l, float v, float lo, float hi) { if (v > lo + 0.05f && v < hi - 0.05f && !l.Exists(q => Math.Abs(q - v) < 0.05f)) l.Add(v); }
            foreach (var w in b.Walls)
            {
                if (w.Outer) continue;
                float f = Math.Min(w.From, w.To), t = Math.Max(w.From, w.To);
                if (w.AlongX) { Put(zs, w.Line, b.Z0, b.Z1); Put(xs, f, b.X0, b.X1); Put(xs, t, b.X0, b.X1); }
                else { Put(xs, w.Line, b.X0, b.X1); Put(zs, f, b.Z0, b.Z1); Put(zs, t, b.Z0, b.Z1); }
            }
            xs.Sort(); zs.Sort();
            int nx = xs.Count - 1, nz = zs.Count - 1;
            var root = new int[nx * nz];
            for (int i = 0; i < root.Length; i++) root[i] = i;
            int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            bool Wall(bool alongX, float line, float at)
            {
                foreach (var w in b.Walls) if (!w.Outer && w.AlongX == alongX && Math.Abs(w.Line - line) < 0.06f && at > Math.Min(w.From, w.To) && at < Math.Max(w.From, w.To)) return true;
                return false;
            }
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    if (x + 1 < nx && !Wall(false, xs[x + 1], (zs[z] + zs[z + 1]) * 0.5f)) root[Find(x * nz + z)] = Find((x + 1) * nz + z);
                    if (z + 1 < nz && !Wall(true, zs[z + 1], (xs[x] + xs[x + 1]) * 0.5f)) root[Find(x * nz + z)] = Find(x * nz + z + 1);
                }
            rooms = m_Rooms[b] = new List<Room>();
            var of = new Dictionary<int, Room>();
            for (int x = 0; x < nx; x++)
                for (int z = 0; z < nz; z++)
                {
                    int k = Find(x * nz + z);
                    if (!of.TryGetValue(k, out var r)) { of[k] = r = new Room { Id = rooms.Count }; rooms.Add(r); }
                    // 이어진 칸은 한 네모로 모은다
                    int e = z;
                    while (e + 1 < nz && Find(x * nz + e + 1) == k) e++;
                    r.Parts.Add(new PlanRoad(xs[x], zs[z], xs[x + 1], zs[e + 1]));
                    r.Area += (xs[x + 1] - xs[x]) * (zs[e + 1] - zs[z]);
                    z = e;
                }
            foreach (var i in ItemsIn(b))
                foreach (var r in rooms) if (r.Holds(i.X, i.Z, 0f)) { r.Things.TryGetValue(i.Kind, out int n); r.Things[i.Kind] = n + 1; break; }
            foreach (var r in rooms) Choose(b, r);
            HallKind(b, rooms);
            return rooms;
        }

        Dictionary<PlanBuilding, List<PlanItem>> m_Inside;
        static readonly List<PlanItem> s_NoItems = new List<PlanItem>();

        List<PlanItem> ItemsIn(PlanBuilding b)
        {
            if (m_Inside == null)
            {
                m_Inside = new Dictionary<PlanBuilding, List<PlanItem>>();
                var at = new Dictionary<long, List<PlanBuilding>>();
                foreach (var h in m_Plan.Buildings)
                    for (int cx = Floor(h.X0 / Bucket); cx <= Floor(h.X1 / Bucket); cx++)
                        for (int cz = Floor(h.Z0 / Bucket); cz <= Floor(h.Z1 / Bucket); cz++) { if (!at.TryGetValue(Key(cx, cz), out var l)) at[Key(cx, cz)] = l = new List<PlanBuilding>(); l.Add(h); }
                foreach (var i in m_Plan.Items)
                    if (at.TryGetValue(Key(Floor(i.X / Bucket), Floor(i.Z / Bucket)), out var l))
                        foreach (var h in l) if (i.X > h.X0 && i.X < h.X1 && i.Z > h.Z0 && i.Z < h.Z1) { if (!m_Inside.TryGetValue(h, out var q)) m_Inside[h] = q = new List<PlanItem>(); q.Add(i); break; }
            }
            return m_Inside.TryGetValue(b, out var found) ? found : s_NoItems;
        }

        static bool Named(PlanBuilding b, params string[] words) { foreach (var w in words) if (b.Name.Contains(w)) return true; return false; }

        /// <summary>방에 놓인 것, 건물의 이름과 겉모습으로 바닥재를 고른다.</summary>
        void Choose(PlanBuilding b, Room r)
        {
            int key = Floor(b.X0 * 3f) * 31 + Floor(b.Z0 * 3f), pick = (int)(Hash(key, r.Id, 171) % 5);
            bool homely = b.Look == PlanLook.CreamHouse || b.Look == PlanLook.BlueHouse || b.Look == PlanLook.GreenHouse || b.Look == PlanLook.Villa || b.Look == PlanLook.Manor || b.Look == PlanLook.Brick || Named(b, "아파트", "주택", "숙소");
            bool clinic = b.Look == PlanLook.Hospital || b.Look == PlanLook.Lab || Named(b, "약국", "의원", "진료소", "병원");
            bool works = b.Look == PlanLook.Factory || b.Look == PlanLook.Metal || Named(b, "창고", "차고", "정비", "소방", "기름", "발전", "배전", "보일러", "난방", "주차장");
            if (Named(b, "숙직실", "숙소", "막사", "병영", "식당", "강당", "체육관")) works = false;
            FloorKind k;
            if (b.Look == PlanLook.Glasshouse || Named(b, "마구간", "헛간", "동물원")) k = FloorKind.Earth;
            else if (r.Has(PlanProp.Toilet, PlanProp.Bathtub, PlanProp.Washer) || Named(b, "목욕탕", "찜질방", "세면장", "온천탕", "세탁")) k = r.Area < 160f ? FloorKind.Wet : FloorKind.Tiles;
            else if (works || r.Has(PlanProp.Machine, PlanProp.Press, PlanProp.Conveyor, PlanProp.Kiln, PlanProp.Forklift, PlanProp.Generator, PlanProp.Truck)) k = FloorKind.Cement;
            else if (clinic) k = r.Has(PlanProp.OpTable, PlanProp.Capsule) ? FloorKind.Wet : r.Area > 60f && !r.Has(PlanProp.Bed) ? FloorKind.Checks : FloorKind.Sheet;
            else if (b.Look == PlanLook.Hotel) k = r.Has(PlanProp.Kitchen, PlanProp.Fridge) ? FloorKind.Tiles : r.Has(PlanProp.Bed) ? FloorKind.Carpet : r.Area > 90f ? FloorKind.Marble : pick < 3 ? FloorKind.Parquet : FloorKind.Carpet;
            else if (b.Look == PlanLook.Stone || b.Look == PlanLook.Chapel) k = Named(b, "방공호", "요새", "납골당", "무기고", "성채", "훈연실") ? FloorKind.Cement : Named(b, "극장") && r.Area > 60f ? FloorKind.Carpet : Named(b, "도서관") ? FloorKind.Parquet : FloorKind.Marble;
            else if (r.Has(PlanProp.Kitchen, PlanProp.Fridge, PlanProp.Sink) && r.Area < 60f) k = pick < 3 ? FloorKind.Checks : FloorKind.Tiles;
            else if (b.Look == PlanLook.Shop) k = Named(b, "분식", "이발", "세탁", "사진", "오락") ? FloorKind.Checks : pick < 4 ? FloorKind.Tiles : FloorKind.Checks;
            else if (b.Look == PlanLook.Glass || b.Look == PlanLook.Office) k = homely ? (r.Has(PlanProp.Bed) ? FloorKind.Sheet : pick < 3 ? FloorKind.Boards : FloorKind.Sheet) : r.Area > 140f && !r.Has(PlanProp.ServerRack) ? FloorKind.Marble : pick < 3 ? FloorKind.Carpet : FloorKind.Tiles;
            else if (b.Look == PlanLook.Cabin) k = FloorKind.Boards;
            else if (b.Look == PlanLook.Manor || b.Look == PlanLook.Villa) k = r.Area > 30f ? FloorKind.Parquet : pick < 2 ? FloorKind.Carpet : FloorKind.Boards;
            else if (r.Has(PlanProp.SchoolDesk, PlanProp.Piano)) k = FloorKind.Boards;
            else if (r.Has(PlanProp.Bed, PlanProp.BunkBed, PlanProp.Crib)) k = pick < 3 ? FloorKind.Sheet : pick < 4 ? FloorKind.Carpet : FloorKind.Boards;
            else k = pick < 4 ? FloorKind.Boards : FloorKind.Sheet;
            r.Kind = k;
            float h = Hash01(key, r.Id, 172);
            Tint One(params Tint[] c) => c[(int)(h * 0.999f * c.Length)];
            bool damp = m_Layout == MapLayout.Marsh;
            switch (k)
            {
                case FloorKind.Boards: r.A = b.Look == PlanLook.Cabin ? One(new Tint(0.5f, 0.38f, 0.27f), new Tint(0.44f, 0.34f, 0.26f), new Tint(0.55f, 0.43f, 0.3f)) : One(new Tint(0.57f, 0.42f, 0.29f), new Tint(0.48f, 0.34f, 0.24f), new Tint(0.62f, 0.49f, 0.34f)); r.B = r.A * 0.82f; break;
                case FloorKind.Parquet: r.A = One(new Tint(0.5f, 0.33f, 0.21f), new Tint(0.58f, 0.41f, 0.26f), new Tint(0.42f, 0.27f, 0.19f)); r.B = r.A * 0.8f; break;
                case FloorKind.Tiles: r.A = One(new Tint(0.66f, 0.63f, 0.56f), new Tint(0.6f, 0.62f, 0.6f), new Tint(0.64f, 0.56f, 0.46f)); r.B = r.A * 0.87f; break;
                case FloorKind.Checks: r.A = new Tint(0.7f, 0.69f, 0.63f); r.B = clinic ? One(new Tint(0.44f, 0.55f, 0.52f), new Tint(0.48f, 0.54f, 0.6f)) : One(new Tint(0.3f, 0.3f, 0.31f), new Tint(0.52f, 0.27f, 0.22f), new Tint(0.32f, 0.44f, 0.4f)); break;
                case FloorKind.Wet: r.A = One(new Tint(0.64f, 0.72f, 0.7f), new Tint(0.72f, 0.72f, 0.67f), new Tint(0.56f, 0.66f, 0.71f)); r.B = r.A * 0.78f; break;
                case FloorKind.Sheet: r.A = clinic ? One(new Tint(0.5f, 0.6f, 0.54f), new Tint(0.56f, 0.62f, 0.63f)) : One(new Tint(0.68f, 0.55f, 0.33f), new Tint(0.63f, 0.53f, 0.38f), new Tint(0.7f, 0.6f, 0.42f)); r.B = r.A * 0.86f; break;
                case FloorKind.Carpet: r.A = b.Look == PlanLook.Office || b.Look == PlanLook.Glass ? One(new Tint(0.32f, 0.36f, 0.42f), new Tint(0.36f, 0.37f, 0.35f), new Tint(0.3f, 0.38f, 0.36f)) : One(new Tint(0.45f, 0.2f, 0.19f), new Tint(0.27f, 0.34f, 0.43f), new Tint(0.36f, 0.4f, 0.28f), new Tint(0.46f, 0.36f, 0.27f)); r.B = r.A * 0.78f; break;
                case FloorKind.Marble: r.A = One(new Tint(0.74f, 0.71f, 0.65f), new Tint(0.68f, 0.68f, 0.67f)); r.B = One(new Tint(0.46f, 0.42f, 0.38f), new Tint(0.4f, 0.43f, 0.44f)); break;
                case FloorKind.Earth: r.A = new Tint(0.46f, 0.4f, 0.32f); r.B = r.A * 0.7f; break;
                default: r.A = One(new Tint(0.5f, 0.5f, 0.48f), new Tint(0.46f, 0.47f, 0.47f), new Tint(0.53f, 0.51f, 0.47f)); r.B = r.A * 0.84f; break;
            }
            if (damp) { r.A = Tint.Mix(r.A, new Tint(0.34f, 0.36f, 0.26f), 0.18f); r.B = Tint.Mix(r.B, new Tint(0.34f, 0.36f, 0.26f), 0.18f); }
        }

        IEnumerable<int> Floors(PlanBuilding b)
        {
            foreach (var r in RoomsOf(b))
            {
                m_S = r.Kind == FloorKind.Boards || r.Kind == FloorKind.Parquet ? GroundSurf.Wood : r.Kind == FloorKind.Earth ? GroundSurf.Dirt : GroundSurf.Concrete;
                float tex = Grain(r.Kind);
                foreach (var q in r.Parts)
                {
                    float x0 = Math.Max(q.X0, m_X0), z0 = Math.Max(q.Z0, m_Z0), x1 = Math.Min(q.X1, m_X1), z1 = Math.Min(q.Z1, m_Z1);
                    if (x1 - x0 < 0.01f || z1 - z0 < 0.01f) continue;
                    var hall = HallOf(b, r);
                    Rect(x0, z0, x1, z1, FloorY, hall != null && !HallShow.Keeps(hall.Theme) ? r.B * 0.6f : r.A, tex);
                    if (hall != null && HallShow.Keeps(hall.Theme))
                    {
                        foreach (int k in Pattern(b, r, x0, z0, x1, z1, tex)) yield return k;
                        foreach (int k in Wear(b, r, x0, z0, x1, z1, tex)) yield return k;
                        foreach (int k in HallLines(hall, r, x0, z0, x1, z1)) yield return k;
                        foreach (int k in HallWear(hall, x0, z0, x1, z1)) yield return k;
                        continue;
                    }
                    if (hall != null)
                    {
                        foreach (int k in HallStones(hall, x0, z0, x1, z1, tex)) yield return k;
                        foreach (int k in HallWear(hall, x0, z0, x1, z1)) yield return k;
                        continue;
                    }
                    foreach (int k in Pattern(b, r, x0, z0, x1, z1, tex)) yield return k;
                    foreach (int k in Wear(b, r, x0, z0, x1, z1, tex)) yield return k;
                    var lines = LinesIn(b);
                    if (lines != null) foreach (int k in HallLines(lines, r, x0, z0, x1, z1)) yield return k;
                    yield return 5;
                }
            }
            Skirts(b);
            yield return 5;
            Sills(b);
        }

        static float Grain(FloorKind k) => k == FloorKind.Boards ? 1f : k == FloorKind.Parquet ? 0.25f : k == FloorKind.Cement ? 1f : k == FloorKind.Earth ? 1f : k == FloorKind.Carpet ? 0.45f : 0.28f;

        /// <summary>한 빛깔에 가까워 얼룩의 가장자리가 스며들 수 있는 바닥인지.</summary>
        static bool Even(FloorKind k) => k != FloorKind.Checks && k != FloorKind.Marble && k != FloorKind.Parquet;

        /// <summary>네모를 방의 조각에 맞춰 잘라 그린다.</summary>
        void Cut(float ax, float az, float bx, float bz, float x0, float z0, float x1, float z1, float y, Tint c, float tex)
            => Rect(Math.Max(ax, x0), Math.Max(az, z0), Math.Min(bx, x1), Math.Min(bz, z1), y, c, tex);

        /// <summary>바닥재의 무늬. 무늬의 눈금은 세계 좌표에 맞으므로 조각과 칸이 나뉘어도 이어진다.</summary>
        IEnumerable<int> Pattern(PlanBuilding b, Room r, float x0, float z0, float x1, float z1, float tex)
        {
            int salt = Floor(b.X0) * 7 + Floor(b.Z0) * 13 + r.Id;
            void Lines(float step, float gap, Tint c)
            {
                for (int i = Floor(x0 / step) + 1; i * step < x1; i++) Rect(i * step - gap * 0.5f, z0, i * step + gap * 0.5f, z1, SeamY, c, 0.2f);
                for (int i = Floor(z0 / step) + 1; i * step < z1; i++) Rect(x0, i * step - gap * 0.5f, x1, i * step + gap * 0.5f, SeamY + 0.0003f, c, 0.2f);
            }
            switch (r.Kind)
            {
                case FloorKind.Boards:
                {
                    // 널의 너비는 나무 무늬의 널 하나(2.6m 의 여덟째)와 같다
                    const float Wide = 0.325f;
                    for (int iz = Floor(z0 / Wide); iz * Wide < z1; iz++)
                    {
                        float shift = Hash01(salt, iz, 181) * 2.4f, l = 2.4f;
                        for (int ix = Floor((x0 - shift) / l); ix * l + shift < x1; ix++)
                        {
                            float ax = ix * l + shift, h = Hash01(salt + ix, iz, 182);
                            if (h < 0.42f) Cut(ax, iz * Wide + 0.012f, ax + l, (iz + 1) * Wide - 0.012f, x0, z0, x1, z1, BoardY, r.A * (0.74f + h * 1.25f), 1f);
                            if (ax > x0 && ax < x1) Cut(ax - 0.007f, iz * Wide, ax + 0.007f, (iz + 1) * Wide, x0, z0, x1, z1, SeamY, r.A * 0.36f, 0.2f);
                            // 못과 부러진 널
                            if (h > 0.97f && ax > x0 + 0.1f && ax + 0.9f < x1 && iz * Wide > z0 + 0.1f && (iz + 1) * Wide < z1 - 0.1f) Gone(ax + 0.1f, iz * Wide + 0.015f, ax + 0.45f + h * 0.4f, (iz + 1) * Wide - 0.015f, r.A, ix, iz);
                        }
                        if (iz % 12 == 0) yield return 5;
                    }
                    break;
                }
                case FloorKind.Parquet:
                {
                    // 네 쪽씩 방향을 바꿔 맞춘 마루. 넓은 방은 쪽을 크게 한다
                    float cell = r.Area > 260f ? 1.2f : 0.8f; const int Strips = 4;
                    int done = 0;
                    for (int ix = Floor(x0 / cell); ix * cell < x1; ix++)
                        for (int iz = Floor(z0 / cell); iz * cell < z1; iz++)
                        {
                            if (++done % 40 == 0) yield return 5;
                            bool turn = ((ix + iz) & 1) != 0;
                            for (int k = 0; k < Strips; k++)
                            {
                                float h = Hash01(salt + ix * 5 + k, iz, 183), t0 = k * cell / Strips + 0.006f, t1 = (k + 1) * cell / Strips - 0.006f;
                                if (!turn && h < 0.25f) continue;   // 바탕과 같은 쪽은 그리지 않는다
                                var c = r.A * ((turn ? 0.84f : 1f) + (h - 0.5f) * 0.3f);
                                if (turn) Cut(ix * cell + t0, iz * cell + 0.006f, ix * cell + t1, (iz + 1) * cell - 0.006f, x0, z0, x1, z1, BoardY, c, tex);
                                else Cut(ix * cell + 0.006f, iz * cell + t0, (ix + 1) * cell - 0.006f, iz * cell + t1, x0, z0, x1, z1, BoardY, c, tex);
                            }
                        }
                    break;
                }
                case FloorKind.Tiles: case FloorKind.Checks: case FloorKind.Wet: case FloorKind.Marble:
                {
                    float step = r.Kind == FloorKind.Marble ? 1.2f : r.Kind == FloorKind.Wet ? 0.3f : r.Kind == FloorKind.Checks ? (r.Area > 300f ? 1f : 0.5f) : r.Area > 400f ? 0.9f : 0.6f;
                    Lines(step, r.Kind == FloorKind.Wet ? 0.014f : 0.012f, r.Kind == FloorKind.Wet ? r.A * 0.62f : r.A * 0.55f);
                    yield return 5;
                    int done = 0;
                    for (int ix = Floor(x0 / step); ix * step < x1; ix++)
                        for (int iz = Floor(z0 / step); iz * step < z1; iz++)
                        {
                            if (++done % 64 == 0) yield return 5;
                            float h = Hash01(salt + ix, iz, 184), ax = ix * step, az = iz * step;
                            bool inner = ax > x0 && az > z0 && ax + step < x1 && az + step < z1;
                            if (h > 0.988f && inner)
                            {
                                // 떨어져 나간 자리: 시멘트가 드러난다
                                Rect(ax + 0.008f, az + 0.008f, ax + step - 0.008f, az + step - 0.008f, BoardY + 0.0003f, new Tint(0.4f, 0.39f, 0.37f), 0.9f);
                                Seed(salt + ix, iz, 185);
                                for (int n = N(2, 5); n > 0; n--) Spot(ax + F(0.1f, 0.9f) * step, az + F(0.1f, 0.9f) * step, step * F(0.06f, 0.16f), step * F(0.05f, 0.1f), F(0f, 3f), 4, 0.3f, SeamY + 0.0006f, r.A * F(0.8f, 1f), tex);
                                continue;
                            }
                            if (h > 0.965f && inner) { Seed(salt + ix, iz, 186); Bar(ax + F(0f, step), az, ax + F(0f, step), az + step, 0.01f, SeamY + 0.0006f, r.A * 0.5f, 0.1f); }
                            if (r.Kind == FloorKind.Checks) { if (((ix + iz) & 1) != 0) Cut(ax, az, ax + step, az + step, x0, z0, x1, z1, BoardY, r.B * (0.93f + h * 0.14f), tex); }
                            else if (r.Kind == FloorKind.Marble)
                            {
                                if (ix % 4 == 0 && iz % 4 == 0) Plate4(ax, az, 0.26f, x0, z0, x1, z1, SeamY + 0.0006f, r.B, tex);
                                if (h < 0.4f) Cut(ax, az, ax + step, az + step, x0, z0, x1, z1, BoardY, r.A * (0.88f + h * 0.5f), tex);
                            }
                            else if (h < (r.Kind == FloorKind.Wet ? 0.08f : 0.24f)) Cut(ax, az, ax + step, az + step, x0, z0, x1, z1, BoardY, h < 0.04f ? r.B : r.A * (0.88f + h), tex);
                        }
                    break;
                }
                case FloorKind.Sheet:
                {
                    // 폭 1.8m 장판을 이어 붙인 금과 들뜬 이음매
                    for (int i = Floor(x0 / 1.8f) + 1; i * 1.8f < x1; i++)
                    {
                        Rect(i * 1.8f - 0.008f, z0, i * 1.8f + 0.008f, z1, SeamY, r.A * 0.6f, 0.1f);
                        Rect(i * 1.8f + 0.008f, z0, i * 1.8f + 0.03f, z1, SeamY, r.A * 1.12f, 0.1f);
                    }
                    for (int ix = Floor(x0 / 0.9f); ix * 0.9f < x1; ix++)
                        for (int iz = Floor(z0 / 0.9f); iz * 0.9f < z1; iz++)
                            if (ix * 0.9f + 0.45f > x0 && ix * 0.9f + 0.45f < x1 && iz * 0.9f + 0.45f > z0 && iz * 0.9f + 0.45f < z1)
                            {
                                float cx = ix * 0.9f + 0.45f, cz = iz * 0.9f + 0.45f;
                                Quad(cx - 0.07f, cz, cx, cz + 0.07f, cx + 0.07f, cz, cx, cz - 0.07f, BoardY, r.B, r.B, r.B, r.B, tex);
                            }
                    break;
                }
                case FloorKind.Carpet:
                {
                    bool office = b.Look == PlanLook.Office || b.Look == PlanLook.Glass;
                    float step = office ? 0.9f : 1.2f;
                    for (int ix = Floor(x0 / step); ix * step < x1; ix++)
                        for (int iz = Floor(z0 / step); iz * step < z1; iz++)
                        {
                            float ax = ix * step, az = iz * step;
                            if (office) { float h = Hash01(salt + ix, iz, 187); if (((ix + iz) & 1) != 0 || h < 0.1f) Cut(ax, az, ax + step, az + step, x0, z0, x1, z1, BoardY, r.A * (0.86f + h * 0.14f), tex); }
                            else { Plate4(ax, az, 0.17f, x0, z0, x1, z1, BoardY, Tint.Mix(r.A, s_Yellow, 0.28f), 0.5f); Plate4(ax, az, 0.08f, x0, z0, x1, z1, SeamY, r.B, 0.5f); }
                        }
                    break;
                }
                case FloorKind.Cement:
                    // 부어 굳힌 판 사이의 넓은 줄눈
                    Lines(r.Area > 200f ? 6f : 3f, 0.035f, r.A * 0.55f);
                    break;
                case FloorKind.Earth:
                    // 이랑
                    for (int i = Floor(z0 / 0.8f) + 1; i * 0.8f < z1 - 0.1f; i++) { Rect(x0, i * 0.8f - 0.1f, x1, i * 0.8f + 0.1f, BoardY, r.B, 1f); Rect(x0, i * 0.8f + 0.1f, x1, i * 0.8f + 0.2f, BoardY, r.A * 1.16f, 1f); }
                    break;
            }
        }

        /// <summary>귀퉁이가 만나는 자리의 마름모. 조각 안에 다 들 때만 그린다.</summary>
        void Plate4(float x, float z, float r, float x0, float z0, float x1, float z1, float y, Tint c, float tex)
        {
            if (x - r < x0 || x + r > x1 || z - r < z0 || z + r > z1) return;
            Quad(x - r, z, x, z + r, x + r, z, x, z - r, y, c, c, c, c, tex);
        }

        /// <summary>널이 부러져 밑의 어둠이 보이는 자리.</summary>
        void Gone(float x0, float z0, float x1, float z1, Tint wood, int ix, int iz)
        {
            Seed(ix, iz, 188);
            Rect(x0, z0, x1, z1, SeamY + 0.0004f, s_Black, 0.1f);
            for (int k = 0; k < 4; k++)
            {
                float a = Mix(z0, z1, k / 4f), b = Mix(z0, z1, (k + 1) / 4f), l = F(0.04f, 0.16f), m = F(0.04f, 0.16f), y = SeamY + 0.0009f;
                Quad(x0, a, x0, b, x0 + l, (a + b) * 0.5f, x0 + l, (a + b) * 0.5f, y, wood, wood, wood * 1.25f, wood * 1.25f, 1f);
                Quad(x1, a, x1, b, x1 - m, (a + b) * 0.5f, x1 - m, (a + b) * 0.5f, y, wood, wood, wood * 1.25f, wood * 1.25f, 1f);
            }
        }

        /// <summary>바닥의 세월: 금과 기름, 물 얼룩, 닳은 자리, 바깥문에서 들어온 흙 발자국.</summary>
        IEnumerable<int> Wear(PlanBuilding b, Room r, float x0, float z0, float x1, float z1, float tex)
        {
            const float Step = 3.1f;
            bool cement = r.Kind == FloorKind.Cement, wood = r.Kind == FloorKind.Boards, even = Even(r.Kind);
            for (int ix = Floor(x0 / Step); ix * Step < x1; ix++)
            {
                for (int iz = Floor(z0 / Step); iz * Step < z1; iz++)
                {
                    Seed(ix, iz, 191);
                    float x = (ix + F(0.25f, 0.75f)) * Step, z = (iz + F(0.25f, 0.75f)) * Step, roll = Next();
                    if (x < x0 || x >= x1 || z < z0 || z >= z1 || !r.Holds(x, z, 0.9f)) continue;
                    if (cement)
                    {
                        if (roll < 0.24f) { for (int n = N(1, 3); n > 0; n--) Inside(r, x, z, N(4, 9), r.A * 0.45f); }
                        else if (roll < 0.42f) { float s = F(0.3f, 0.75f); Blot(x, z, s, s * 0.75f, F(0f, 3.14f), 11, DustY, r.A * 0.5f, r.A, 0.8f, tex); }
                        else if (roll < 0.55f) Blot(x, z, F(0.4f, 0.8f), F(0.3f, 0.6f), F(0f, 3.14f), 10, DustY, r.A * 1.15f, r.A, 1f, tex);
                        else if (roll < 0.6f) { Spot(x, z, 0.34f, 0.26f, F(0f, 3f), 8, 0.25f, DustY, r.A * 0.6f, 1f); Grit(x, z, DustY, N(3, 7), 0.4f, 0.06f, r.A * 1.2f); }
                    }
                    else if (r.Kind == FloorKind.Earth) { if (roll < 0.5f) Grit(x, z, FloorY, N(3, 8), 0.7f, 0.07f, s_Grit); if (roll > 0.6f) Sprout(x, z, FloorY, N(4, 9), F(0.1f, 0.25f)); }
                    else if (roll < 0.15f && even) Blot(x, z, F(0.35f, 0.8f), F(0.25f, 0.6f), F(0f, 3.14f), 10, DustY, Tint.Mix(r.A, new Tint(0.3f, 0.25f, 0.18f), 0.42f), r.A, tex, tex);
                    else if (roll < 0.27f && wood) Blot(x, z, F(0.5f, 0.85f), F(0.3f, 0.5f), 0f, 10, DustY, r.A * 1.2f, r.A, tex, tex);
                    else if (roll < 0.22f) Inside(r, x, z, N(3, 7), r.A * 0.5f);
                }
                yield return 5;
            }
        }

        /// <summary>방 안에서만 뻗는 금.</summary>
        void Inside(Room r, float x, float z, int parts, Tint c)
        {
            float yaw = F(0f, 6.28f);
            for (; parts > 0; parts--)
            {
                float l = F(0.2f, 0.5f), nx = x + Cos(yaw) * l, nz = z + Sin(yaw) * l;
                if (!r.Holds(nx, nz, 0.2f)) return;
                Bar(x, z, nx, nz, F(0.014f, 0.034f), F(0.01f, 0.026f), DustY + 0.0003f, c, c, 0.2f);
                x = nx; z = nz; yaw += F(-0.8f, 0.8f);
            }
        }

        Room RoomAt(PlanBuilding b, float x, float z) { foreach (var r in RoomsOf(b)) if (r.Holds(x, z, 0f)) return r; return null; }
        void SurfOf(FloorKind k) => m_S = k == FloorKind.Boards || k == FloorKind.Parquet ? GroundSurf.Wood : k == FloorKind.Earth ? GroundSurf.Dirt : GroundSurf.Concrete;

        /// <summary>벽 아래에 앉은 때: 벽에서 방 안으로 옅어지는 띠. 쇠와 기계를 쓰는 건물에는 노란 안전선도 긋는다.</summary>
        void Skirts(PlanBuilding b)
        {
            const float Step = 3.5f;
            foreach (var w in b.Walls)
            {
                float from = Math.Min(w.From, w.To), to = Math.Max(w.From, w.To), mid = w.AlongX ? (b.Z0 + b.Z1) * 0.5f : (b.X0 + b.X1) * 0.5f;
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? 1f : -1f;
                    if (w.Outer && (w.Line < mid) != (side > 0f)) continue;
                    int n = Math.Max(1, (int)((to - from) / Step));
                    for (int k = 0; k < n; k++)
                    {
                        float a = Mix(from, to, k / (float)n), e = Mix(from, to, (k + 1f) / n), c = (a + e) * 0.5f, u0 = w.Line + side * 0.14f;
                        float px = w.AlongX ? c : w.Line + side * 0.6f, pz = w.AlongX ? w.Line + side * 0.6f : c;
                        if (!Mine(px, pz)) continue;
                        var r = RoomAt(b, px, pz);
                        if (r == null) continue;
                        SurfOf(r.Kind);
                        float tex = Grain(r.Kind), d0 = 0.3f + 0.3f * Hash01(Floor(w.Line * 4f), Floor(a * 4f), 195 + s), d1 = 0.3f + 0.3f * Hash01(Floor(w.Line * 4f), Floor(e * 4f), 195 + s);
                        var dirt = Tint.Mix(r.A, m_Snow && w.Outer ? r.A * 0.7f : new Tint(0.2f, 0.17f, 0.13f), 0.42f);
                        // 두 빛깔 바닥은 스며들 바탕이 없으므로 테두리를 두른다
                        bool even = Even(r.Kind);
                        if (!even) d0 = d1 = 0.22f;
                        Tint near = even ? dirt : r.B * 0.8f, rim = even ? r.A : r.B * 0.95f;
                        float v0 = u0 + side * d0, v1 = u0 + side * d1;
                        if (w.AlongX) Quad(a, u0, e, u0, e, v1, a, v0, DustY - 0.0003f, near, near, rim, rim, tex);
                        else Quad(u0, a, u0, e, v1, e, v0, a, DustY - 0.0006f, near, near, rim, rim, tex);
                        if (r.Kind != FloorKind.Cement || r.Area < 90f || !w.Outer || Hash01(Floor(w.Line), k, 197) < 0.25f) continue;
                        float y0 = w.Line + side * 1.25f, y1 = y0 + side * 0.1f, a1 = Math.Max(a, from + 1.25f), e1 = Math.Min(e, to - 1.25f) - 0.1f - 0.5f * Hash01(k, Floor(w.Line), 198);
                        if (e1 - a1 < 0.3f || !r.Holds(w.AlongX ? a1 : y1, w.AlongX ? y1 : a1, 0.1f) || !r.Holds(w.AlongX ? e1 : y1, w.AlongX ? y1 : e1, 0.1f)) continue;
                        var yellow = Tint.Mix(s_Yellow, r.A, 0.25f + 0.4f * Hash01(k, Floor(w.Line), 199));
                        if (w.AlongX) Rect(a1, Math.Min(y0, y1), e1, Math.Max(y0, y1), DustY + 0.0003f, yellow, 0.9f); else Rect(Math.Min(y0, y1), a1, Math.Max(y0, y1), e1, DustY + 0.0003f, yellow, 0.9f);
                    }
                }
            }
        }

        /// <summary>문턱, 그리고 바깥문으로 묻어 들어온 흙(고원에서는 눈) 발자국.</summary>
        void Sills(PlanBuilding b)
        {
            foreach (var w in b.Walls)
                foreach (var d in w.Doors)
                {
                    float x = w.AlongX ? d.At : w.Line, z = w.AlongX ? w.Line : d.At;
                    if (!Mine(x, z)) continue;
                    Seed(Floor(x * 5f), Floor(z * 5f), 201);
                    m_S = GroundSurf.Concrete;
                    float h = d.Width * 0.5f, t = PlanBuilding.WallThickness * 0.5f;
                    bool metal = b.Look == PlanLook.Factory || b.Look == PlanLook.Metal || b.Look == PlanLook.Glass;
                    var c = metal ? new Tint(0.42f, 0.42f, 0.42f) : b.Look == PlanLook.Stone || b.Look == PlanLook.Hotel || b.Look == PlanLook.Hospital ? new Tint(0.6f, 0.58f, 0.53f) : new Tint(0.34f, 0.24f, 0.17f);
                    if (w.AlongX) Rect(x - h, z - t, x + h, z + t, SillY, c, 0.5f); else Rect(x - t, z - h, x + t, z + h, SillY, c, 0.5f);
                    // 닳은 가운데
                    if (w.AlongX) Rect(x - h * 0.5f, z - t * 0.5f, x + h * 0.5f, z + t * 0.5f, SillY + 0.0008f, c * 1.18f, 0.5f); else Rect(x - t * 0.5f, z - h * 0.5f, x + t * 0.5f, z + h * 0.5f, SillY + 0.0008f, c * 1.18f, 0.5f);
                    if (!w.Outer) continue;
                    float side = w.Line < (w.AlongX ? (b.Z0 + b.Z1) * 0.5f : (b.X0 + b.X1) * 0.5f) ? 1f : -1f, ix = w.AlongX ? 0f : side, iz = w.AlongX ? side : 0f;
                    var r = RoomAt(b, x + ix * 0.8f, z + iz * 0.8f);
                    if (r == null) continue;
                    SurfOf(r.Kind);
                    float tex = Grain(r.Kind);
                    var mud = m_Snow ? s_Snow * 0.9f : Tint.Mix(m_C.Dirt * 0.8f, r.A, 0.25f);
                    float bx = x + ix * 0.85f, bz = z + iz * 0.85f;
                    if (r.Holds(bx, bz, 0.5f) && Even(r.Kind)) Blot(bx, bz, w.AlongX ? h * 0.8f : 0.6f, w.AlongX ? 0.6f : h * 0.8f, 0f, 11, DustY + 0.0006f, Tint.Mix(mud, r.A, 0.3f), r.A, 0.7f, tex);
                    float yaw = (float)Math.Atan2(iz, ix) + F(-0.3f, 0.3f), px = x + ix * 0.9f, pz = z + iz * 0.9f;
                    int steps = N(5, 10);
                    for (int k = 0; k < steps; k++)
                    {
                        float dx = Cos(yaw), dz = Sin(yaw), g = k % 2 == 0 ? 0.11f : -0.11f, qx = px - dz * g, qz = pz + dx * g;
                        if (!r.Holds(qx, qz, 0.25f)) break;
                        // 걸을수록 옅어진다
                        var f = Tint.Mix(mud * (m_Snow ? 1f : 0.7f), r.A, k / (float)steps);
                        Spot(qx + dx * 0.05f, qz + dz * 0.05f, 0.08f, 0.048f, yaw, 6, 0.06f, DustY + 0.0009f, f, tex);
                        Plate(qx - dx * 0.09f, qz - dz * 0.09f, 0.038f, 0.038f, yaw, DustY + 0.0009f, f, tex);
                        px += dx * 0.38f; pz += dz * 0.38f; yaw += F(-0.12f, 0.12f);
                    }
                }
        }
    }
}
