using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>고정 지도: 설계도(<see cref="MapPlan"/>)대로 전장을 짓는다. 판마다 달라지는 것은 전리품·보급고·적·출발 자리뿐이다.</summary>
    public partial class RaidWorld
    {
        static Vector3 V(PlanPoint p) => new Vector3(p.X, 0, p.Z);

        /// <summary>설계도대로 짓고 출발 자리(m_Spawn)를 정한다. 진행 정도(0~1)를 돌려주며 나눠 짓는다.</summary>
        IEnumerable<float> BuildPlan(MapPlan plan, PlayerProfile profile)
        {
            var t = transform;
            // 나무 크기·차 색처럼 짓는 함수가 뽑는 난수도 늘 같게, 짓는 동안만 고정 난수로 바꾼다
            var raidRng = m_Rng;
            m_Rng = new System.Random(plan.LookSeed);
            Step("길을 까는 중");
            BuildPlanRoads(plan);
            yield return 0.05f;
            BuildSea(plan);
            BuildIce(plan);
            yield return 0.1f;
            Step("건물을 세우는 중");
            int done = 0;
            foreach (var b in plan.Buildings)
            {
                BuildPlanBuilding(b);
                yield return Mathf.Lerp(0.1f, 0.45f, ++done / (float)plan.Buildings.Count);
            }
            Step("물건을 들이는 중");
            done = 0;
            var items = new GameObject("고정 물건").transform;
            items.SetParent(t, false);
            foreach (var i in plan.Items)
            {
                BuildPlanItem(items, i);
                yield return Mathf.Lerp(0.45f, 0.7f, ++done / (float)plan.Items.Count);
            }
            Step("나무를 심는 중");
            done = 0;
            foreach (var p in plan.Trees())
            {
                BuildTree(V(p));
                if (++done % 8 == 0) yield return Mathf.Lerp(0.7f, 0.95f, done / 3000f);
            }
            Step("상자를 채우는 중");
            foreach (var p in plan.NightLamps) AddRoomLamp(V(p) + Vector3.up * 2.9f, 10f);
            // 설계도에 전등을 적지 않은 건물은 셋 가운데 둘쯤에 불이 들어온다 (어느 건물인지는 늘 같다)
            var lit = new System.Random(plan.LookSeed + 77);
            foreach (var b in plan.Buildings)
            {
                bool on = lit.NextDouble() < 0.65;
                if (!on || plan.NightLamps.Exists(q => q.X > b.X0 && q.X < b.X1 && q.Z > b.Z0 && q.Z < b.Z1)) continue;
                float w = b.X1 - b.X0, d = b.Z1 - b.Z0, y = Mathf.Min(b.Height - 0.4f, 3.4f);
                var c = new Vector3((b.X0 + b.X1) * 0.5f, y, (b.Z0 + b.Z1) * 0.5f);
                // 긴 건물은 양쪽에 하나씩
                if (Mathf.Max(w, d) < 24f) { AddRoomLamp(c, Mathf.Clamp(Mathf.Max(w, d) * 0.7f, 8f, 14f)); continue; }
                var off = w > d ? new Vector3(w * 0.25f, 0, 0) : new Vector3(0, 0, d * 0.25f);
                AddRoomLamp(c - off, 13f);
                AddRoomLamp(c + off, 13f);
            }
            m_Rng = raidRng;

            foreach (var c in plan.Crates)
            {
                if (!Chance(c.Chance)) continue;
                LootContainer.CreateCrate(t, new Vector3(c.X, CrateFloor(c), c.Z), c.Yaw, c.Kind, m_Rng, c.Richness * Map.LootRichness);
                yield return 0.97f;
            }
            if (plan.CacheSpots.Count > 0)
                Cache = LootContainer.CreateCache(t, V(plan.CacheSpots[RI(0, plan.CacheSpots.Count)]), R(0, 360), m_Rng, 2.2f * Map.LootRichness);

            var spots = new List<PlanPoint>(plan.RescueSpots);
            Shuffle(spots);
            int used = 0;
            foreach (var comp in CompanionLogic.RescuesFor(profile, Map.Id))
            {
                if (used >= spots.Count) break;
                Rescues.Add(LootContainer.CreateRescue(t, V(spots[used++]), R(0, 360), comp.Name, ItemDatabase.Create(comp.RescueItem)));
            }

            foreach (var p in plan.EnemySpots) m_EnemySpots.Add(V(p));
            foreach (var p in plan.EliteSpots) m_EliteSpots.Add(V(p));

            var spawn = plan.Spawns[RI(0, plan.Spawns.Count)];
            foreach (var x in plan.Exits)
            {
                var e = ExtractionPoint.Create(t, V(x.At), x.Name);
                if (x.Toll) e.Cost = Core.Progress.Extraction.TollFor(Map.Danger);
                e.NoBackpack = x.NoBackpack;
                e.SetActive(System.Array.IndexOf(spawn.OpenExits, x.Id) >= 0);
                Extractions.Add(e);
            }
            m_Spawn = V(spawn.At);
        }

        void BuildPlanRoads(MapPlan plan)
        {
            foreach (var q in plan.Paved)
                Flat(Surfaces.Paint(Prim.Box(transform, new Vector3((q.X0 + q.X1) * 0.5f, 0.002f, (q.Z0 + q.Z1) * 0.5f), new Vector3(q.X1 - q.X0, 0.02f, q.Z1 - q.Z0), m_Look.Pier, false, "부두 바닥"), Surf.Concrete, m_Look.Pier));
            for (int i = 0; i < plan.Roads.Count; i++)
            {
                var r = plan.Roads[i];
                float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
                var c = new Vector3((r.X0 + r.X1) * 0.5f, 0, (r.Z0 + r.Z1) * 0.5f);
                var col = r.Dirt ? m_Look.Dirt : r.Asphalt ? m_Look.Asphalt : m_Look.Pier;
                // 겹치는 길이 깜빡이지 않도록 조금씩 높이를 달리한다
                Flat(Surfaces.Paint(Prim.Box(transform, c + Vector3.up * RoadLift(plan, i), new Vector3(w, 0.02f, d), col, false, "길"), r.Dirt ? Surf.Dirt : r.Asphalt ? Surf.Asphalt : Surf.Concrete, col));
                MapRoads.Add(new Rect(r.X0, r.Z0, w, d));
            }
            for (int i = 0; i < plan.Rails.Count; i++) BuildRails(plan.Rails[i], 0.006f - i * 0.001f);
            DressStreets(plan);
        }

        /// <summary>
        /// 겹치는 길끼리 깜빡이지 않게 두는 높이. 길이 많은 지도에서 끝없이 높아지지 않도록, 앞서 깐 길 가운데 겹치는 것보다만 높인다.
        /// </summary>
        float RoadLift(MapPlan plan, int index)
        {
            var r = plan.Roads[index];
            int level = 0;
            for (int i = 0; i < index; i++)
            {
                var o = plan.Roads[i];
                if (o.X0 < r.X1 && o.X1 > r.X0 && o.Z0 < r.Z1 && o.Z1 > r.Z0) level = Mathf.Max(level, m_RoadLevels[i] + 1);
            }
            m_RoadLevels.Add(level);
            return 0.008f + Mathf.Min(level, 12) * 0.002f;
        }

        readonly List<int> m_RoadLevels = new List<int>();
        Transform m_Sea;

        /// <summary>바다: 물결 무늬를 얹은 수면, 부두 가장자리의 턱, 걸어 들어가지 못하게 막는 낮은 상자.</summary>
        void BuildSea(MapPlan plan)
        {
            if (plan.Waters.Count == 0) return;
            m_Sea = new GameObject("바다").transform;
            m_Sea.SetParent(transform, false);
            var deep = Map.Layout == MapLayout.Marsh ? new Color(0.15f, 0.19f, 0.13f) : new Color(0.12f, 0.23f, 0.28f);
            var pool = new Color(0.25f, 0.6f, 0.68f);
            void Surface(float x0, float z0, float x1, float z1)
            {
                // 휴양지의 포장된 바닥 위 물은 맑은 수영장·온천이다
                float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
                bool clear = IsPool(plan, mx, mz);
                var col = clear ? pool : deep;
                Flat(Surfaces.Paint(Prim.Box(m_Sea, new Vector3(mx, 0.035f, mz), new Vector3(x1 - x0, 0.02f, z1 - z0), col, false, "수면"), Surf.Plaster, col));
            }
            foreach (var b in plan.Bridges) DrawBridge(b);
            float shore = -HalfSize;
            foreach (var w in plan.Waters)
            {
                Surface(w.X0, w.Z0, w.X1, w.Z1);
                if (plan.OpenSea) shore = Mathf.Max(shore, w.Z1);
                var stop = new GameObject("바다 막음");
                stop.transform.SetParent(m_Sea, false);
                stop.transform.position = new Vector3((w.X0 + w.X1) * 0.5f, 0.25f, (w.Z0 + w.Z1) * 0.5f);
                stop.AddComponent<BoxCollider>().size = new Vector3(w.X1 - w.X0, 0.5f, w.Z1 - w.Z0);
                if (IsNatural(plan, w)) { DressShore(plan, w); continue; }
                // 부두와 맞닿은 가장자리에만 턱을 두른다
                Quay(plan, w.X0, w.X1, true, w.Z0, -1f); Quay(plan, w.X0, w.X1, true, w.Z1, 1f);
                Quay(plan, w.Z0, w.Z1, false, w.X0, -1f); Quay(plan, w.Z0, w.Z1, false, w.X1, 1f);
            }
            if (!plan.OpenSea)
            {
                foreach (var w in plan.Waters)
                    for (int i = (int)((w.X1 - w.X0) * (w.Z1 - w.Z0) / 24f); i > 0; i--)
                        Ripple(new Vector3(D(w.X0 + 1.6f, w.X1 - 1.6f), 0.05f, D(w.Z0 + 1f, w.Z1 - 1f)));
                return;
            }
            // 지도 밖으로 이어지는 바다
            float Far = HalfSize + 275f;
            Surface(-Far, -Far, Far, -HalfSize);
            Surface(-Far, -HalfSize, -HalfSize, shore);
            Surface(HalfSize, -HalfSize, Far, shore);

            for (int i = 0; i < (int)(HalfSize * 5.6f); i++)
            {
                var p = new Vector3(D(-HalfSize - 25, HalfSize + 25), 0.05f, D(-HalfSize - 35, shore));
                if (Mathf.Abs(p.x) < HalfSize && p.z > -HalfSize && !plan.InWater(p.x, p.z, -1.6f)) continue;
                Ripple(p);
            }
        }

        void Ripple(Vector3 p)
        {
            m_Kit.Shadow = false;
            m_Kit.At(p);
            m_Kit.Box(p, new Vector3(D(0.8f, 2.8f), 0.006f, D(0.04f, 0.1f)), Quaternion.Euler(0, D(-14, 14), 0), Vary(Map.Layout == MapLayout.Marsh ? new Color(0.23f, 0.28f, 0.2f) : new Color(0.21f, 0.35f, 0.4f), 0.15f), Surf.Plaster, 0f);
            m_Kit.Shadow = true;
        }

        void Quay(MapPlan plan, float from, float to, bool alongX, float line, float outward)
        {
            for (float s = from; s < to - 0.01f; s += 2f)
            {
                float len = Mathf.Min(2f, to - s), mid = s + len * 0.5f;
                float ox = alongX ? mid : line + outward * 0.4f, oz = alongX ? line + outward * 0.4f : mid;
                if (Mathf.Abs(ox) > HalfSize || Mathf.Abs(oz) > HalfSize || plan.InWater(ox, oz, 0f)) continue;
                float inside = line - outward * 0.22f;
                var c = alongX ? new Vector3(mid, 0.22f, inside) : new Vector3(inside, 0.22f, mid);
                m_Kit.At(c);
                m_Kit.Box(c, alongX ? new Vector3(len, 0.46f, 0.44f) : new Vector3(0.44f, 0.46f, len), Quaternion.identity,
                    plan.OpenSea && Mathf.RoundToInt(mid / 2f) % 2 == 0 ? new Color(0.72f, 0.58f, 0.24f) : m_Look.Concrete, Surf.Concrete);
            }
        }

        /// <summary>철로: 자갈 띠 위에 침목과 레일 두 줄 (밟고 지나갈 수 있다).</summary>
        void BuildRails(PlanRoad r, float y)
        {
            float w = r.X1 - r.X0, d = r.Z1 - r.Z0;
            bool alongX = w > d;
            var c = new Vector3((r.X0 + r.X1) * 0.5f, 0, (r.Z0 + r.Z1) * 0.5f);
            var gravel = new Color(0.42f, 0.4f, 0.37f);
            Flat(Surfaces.Paint(Prim.Box(transform, c + Vector3.up * y, new Vector3(w, 0.02f, d), gravel, false, "자갈"), Surf.Dirt, gravel));
            MapRoads.Add(new Rect(r.X0, r.Z0, w, d));
            float half = Mathf.Max(w, d) * 0.5f;
            var rot = Quaternion.Euler(0, alongX ? 90f : 0f, 0);
            Vector3 P(float across, float h, float s) => c + rot * new Vector3(across, h, s);
            m_Kit.Shadow = false;
            for (float s = -half + 0.5f; s < half; s += 1.3f)
            {
                m_Kit.At(P(0, 0, s));
                m_Kit.Box(P(0, 0.06f, s), new Vector3(2.5f, 0.08f, 0.3f), rot, Vary(new Color(0.32f, 0.25f, 0.2f), 0.12f), Surf.Wood);
            }
            // 레일은 칸마다 나눠 그려야 그물이 그 칸 안에 머문다
            for (float s = -half; s < half; s += 10f)
            {
                float len = Mathf.Min(10f, half - s);
                m_Kit.At(P(0, 0, s + len * 0.5f));
                foreach (float x in new[] { -0.75f, 0.75f })
                    m_Kit.Box(P(x, 0.14f, s + len * 0.5f), new Vector3(0.09f, 0.1f, len), rot, new Color(0.45f, 0.36f, 0.3f), Surf.Metal, 0.4f);
            }
            m_Kit.Shadow = true;
        }

        /// <summary>밤 지도의 실내 전등.</summary>
        void AddRoomLamp(Vector3 p, float range) => m_RoomLamps.Add(new Vector4(p.x, p.y, p.z, range));

        void BuildPlanBuilding(PlanBuilding b)
        {
            float w = b.X1 - b.X0, d = b.Z1 - b.Z0, h = b.Height;
            var center = new Vector3((b.X0 + b.X1) * 0.5f, 0, (b.Z0 + b.Z1) * 0.5f);
            var root = new GameObject(b.Name).transform;
            root.SetParent(transform, false);
            root.position = center;
            var look = PlanLookOf(b.Look);
            // 벽돌로 지은 소방서 차고: 불자동차가 서는 바닥은 마룻널이 아니다
            if (b.Look == PlanLook.Brick && b.Name.StartsWith("소방") && !b.Name.EndsWith("숙직실")) { look.FloorSurf = Surf.Concrete; look.Floor = new Color(0.52f, 0.52f, 0.5f); }
            OccupyRect(center, w + 4, d + 4);
            MapRects.Add(new Rect(b.X0, b.Z0, w, d));
            m_Buildings.Add(new Vector4(center.x, center.z, w, d));
            Surfaces.Paint(Prim.Box(root, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), look.Floor, true, "바닥"), look.FloorSurf, look.Floor);

            // 칸막이가 바깥벽과 만나는 곳에는 창을 내지 않는다
            m_NoWindow.Clear();
            foreach (var wall in b.Walls)
                if (!wall.Outer)
                {
                    m_NoWindow.Add(wall.AlongX ? new Vector3(wall.From, 0, wall.Line) : new Vector3(wall.Line, 0, wall.From));
                    m_NoWindow.Add(wall.AlongX ? new Vector3(wall.To, 0, wall.Line) : new Vector3(wall.Line, 0, wall.To));
                }
            var inner = look.Wall.Darker(0.96f);
            var face = new System.Random(Mathf.RoundToInt(b.X0 * 31 + b.Z0 * 17));
            var inside = new System.Random(Mathf.RoundToInt(b.X0 * 13 + b.Z0 * 29));
            var hung = new System.Random(Mathf.RoundToInt(b.X0 * 19 + b.Z0 * 37));
            foreach (var wall in b.Walls)
            {
                Vector3 P(float along, float y = 0f) => wall.AlongX ? new Vector3(along, y, wall.Line) : new Vector3(wall.Line, y, along);
                var st = wall.Outer ? look.Wall : inner;
                // 벽 기준 바깥쪽 (벽의 오른쪽이 밖이면 +1)
                float side = wall.AlongX ? (wall.Line < center.z ? 1f : -1f) : (wall.Line > center.x ? 1f : -1f);
                foreach (var (from, to) in wall.Solids())
                {
                    var solid = Wall(root, P(from), P(to), h, PlanBuilding.WallThickness, st, 0f, wall.Outer);
                    if (!wall.Outer) HangInside(solid, b, to - from, inside);
                    if (wall.Outer) DressWall(solid, b, st, to - from, side, from <= Mathf.Min(wall.From, wall.To) + 0.01f, to >= Mathf.Max(wall.From, wall.To) - 0.01f, face);
                    if (wall.Outer) FaceWall(solid, b, wall, from, to, st, side);
                    if (wall.Outer) HangInside(solid, b, to - from, hung, side, st.Windows > 0);
                }
                foreach (var door in wall.Doors)
                {
                    m_Doors.Add(P(door.At));
                    var lintel = Wall(root, P(door.At - door.Width * 0.5f), P(door.At + door.Width * 0.5f), h - 2.5f, PlanBuilding.WallThickness, st, 2.5f);
                    if (wall.Outer) DressDoor(lintel, b, look, door.Width, side);
                }
            }
            m_NoWindow.Clear();

            var roof = MakeRoof(root, center + Vector3.up * (h + 0.15f), new Vector3(w + 0.6f, 0.3f, d + 0.6f), look.Roof, new Color(0.34f, 0.36f, 0.38f));
            DressRoof(roof, b, look, w + 0.6f, d + 0.6f, face);
            WeatherRoof(roof, b, look, w + 0.6f, d + 0.6f);
            roof.AddComponent<Occluder>();
            roof.AddComponent<Roof>().Area = new Bounds(center + Vector3.up * h * 0.5f, new Vector3(w, h + 1f, d));
            SealShell();
        }

        HouseLook PlanLookOf(PlanLook look)
        {
            var band = Color.Lerp(m_Look.Concrete, Color.black, 0.2f);
            var steel = new Color(0.3f, 0.33f, 0.36f);
            var flat = new RoofStyle { Metal = true, Color = new Color(0.47f, 0.51f, 0.52f), Eave = new Color(0.32f, 0.35f, 0.36f), Edge = Color.Lerp(m_Look.Concrete, Color.white, 0.08f) };
            RoofStyle Tile(Color c) => new RoofStyle { Color = c, Eave = Color.Lerp(c, Color.black, 0.45f), Edge = Color.Lerp(c, Color.black, 0.3f) };
            // 살림집: 칠한 회벽에 기와
            HouseLook Home(Color wall, Color roof) => new HouseLook
            {
                Wall = new WallStyle { Surf = Surf.Plaster, Body = wall, Band = band, BandH = 0.4f, Trim = new Color(0.86f, 0.84f, 0.79f), Frame = new Color(0.86f, 0.84f, 0.79f), Windows = 1 },
                Roof = Tile(roof), FloorSurf = Surf.Wood, Floor = new Color(0.55f, 0.43f, 0.33f),
            };
            switch (look)
            {
                case PlanLook.Hospital:
                    return new HouseLook
                    {
                        // 흰 회벽에 옥색 띠
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.82f, 0.85f, 0.82f), Band = new Color(0.38f, 0.56f, 0.53f), BandH = 0.9f, Trim = new Color(0.62f, 0.66f, 0.64f), Frame = steel, Windows = 1 },
                        Roof = flat, FloorSurf = Surf.Concrete, Floor = new Color(0.66f, 0.7f, 0.67f),
                    };
                case PlanLook.Factory:
                    return new HouseLook
                    {
                        // 본 공장: 높은 골함석 벽에 콘크리트 밑단
                        Wall = new WallStyle { Surf = Surf.Metal, Body = new Color(0.55f, 0.52f, 0.46f), Band = m_Look.Concrete * 0.9f, BandH = 1.1f, Trim = new Color(0.38f, 0.36f, 0.33f), Frame = new Color(0.26f, 0.27f, 0.28f), Windows = 2 },
                        Roof = flat, FloorSurf = Surf.Concrete, Floor = new Color(0.52f, 0.52f, 0.5f),
                    };
                case PlanLook.Office:
                    return new HouseLook
                    {
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.74f, 0.72f, 0.65f), Band = band, Trim = new Color(0.55f, 0.54f, 0.5f), Frame = steel, Windows = 1 },
                        Roof = flat, FloorSurf = Surf.Concrete, Floor = new Color(0.58f, 0.57f, 0.53f),
                    };
                case PlanLook.CreamHouse: return Home(new Color(0.86f, 0.78f, 0.6f), new Color(0.55f, 0.27f, 0.2f));
                case PlanLook.BlueHouse: return Home(new Color(0.6f, 0.7f, 0.78f), new Color(0.27f, 0.31f, 0.38f));
                case PlanLook.GreenHouse: return Home(new Color(0.66f, 0.74f, 0.6f), new Color(0.4f, 0.3f, 0.24f));
                case PlanLook.Manor:
                {
                    var manor = Home(new Color(0.55f, 0.32f, 0.27f), new Color(0.22f, 0.25f, 0.3f));
                    manor.Wall.Surf = Surf.Brick;
                    manor.Floor = new Color(0.42f, 0.29f, 0.21f);
                    return manor;
                }
                case PlanLook.Shop:
                {
                    var shop = Home(new Color(0.8f, 0.76f, 0.68f), Color.white);
                    shop.Wall.Band = new Color(0.7f, 0.33f, 0.25f);
                    shop.Wall.BandH = 1f;
                    shop.Roof = flat;
                    shop.FloorSurf = Surf.Concrete;
                    shop.Floor = new Color(0.64f, 0.62f, 0.57f);
                    return shop;
                }
                case PlanLook.Cabin:
                {
                    // 오두막: 판자벽에 돌 받침, 어두운 지붕
                    var cabin = Home(Vary(new Color(0.5f, 0.37f, 0.27f), 0.1f), PickD(new[] { new Color(0.3f, 0.27f, 0.23f), new Color(0.25f, 0.32f, 0.26f), new Color(0.4f, 0.27f, 0.2f) }));
                    cabin.Wall.Surf = Surf.Wood;
                    cabin.Wall.Band = new Color(0.42f, 0.41f, 0.38f);
                    cabin.Wall.BandH = 0.5f;
                    cabin.Wall.Trim = new Color(0.36f, 0.27f, 0.2f);
                    return cabin;
                }
                case PlanLook.Lab:
                    return new HouseLook
                    {
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.8f, 0.82f, 0.8f), Band = new Color(0.42f, 0.5f, 0.56f), BandH = 0.6f, Trim = new Color(0.6f, 0.62f, 0.62f), Frame = steel, Windows = 2 },
                        Roof = flat, FloorSurf = Surf.Concrete, Floor = new Color(0.62f, 0.63f, 0.62f),
                    };
                case PlanLook.Glasshouse:
                    return new HouseLook
                    {
                        // 온실: 뿌연 유리벽과 흙바닥
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.62f, 0.76f, 0.72f), Band = new Color(0.45f, 0.44f, 0.4f), BandH = 0.7f, Trim = new Color(0.84f, 0.86f, 0.82f), Frame = new Color(0.84f, 0.86f, 0.82f), Windows = 1 },
                        Roof = new RoofStyle { Metal = true, Color = new Color(0.6f, 0.72f, 0.69f), Eave = new Color(0.45f, 0.52f, 0.5f), Edge = new Color(0.84f, 0.86f, 0.82f) },
                        FloorSurf = Surf.Dirt, Floor = new Color(0.46f, 0.4f, 0.32f),
                    };
                case PlanLook.Hotel:
                    return new HouseLook
                    {
                        // 고급 숙박 건물: 상앗빛 벽에 짙은 밤색 띠, 나무 바닥
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.9f, 0.86f, 0.76f), Band = new Color(0.42f, 0.27f, 0.2f), BandH = 1f, Trim = new Color(0.78f, 0.66f, 0.42f), Frame = new Color(0.36f, 0.26f, 0.2f), Windows = 1 },
                        Roof = flat, FloorSurf = Surf.Wood, Floor = new Color(0.5f, 0.34f, 0.25f),
                    };
                case PlanLook.Villa:
                {
                    var villa = Home(new Color(0.88f, 0.87f, 0.83f), new Color(0.34f, 0.3f, 0.28f));
                    villa.Wall.Band = new Color(0.55f, 0.42f, 0.3f);
                    villa.Wall.BandH = 0.9f;
                    return villa;
                }
                case PlanLook.Stone:
                    return new HouseLook
                    {
                        // 석조 공공건물: 잿빛 돌벽
                        Wall = new WallStyle { Surf = Surf.Concrete, Body = new Color(0.72f, 0.69f, 0.62f), Band = new Color(0.5f, 0.48f, 0.44f), BandH = 1.1f, Trim = new Color(0.82f, 0.79f, 0.72f), Frame = new Color(0.3f, 0.29f, 0.27f), Windows = 2 },
                        Roof = new RoofStyle { Metal = true, Surf = Surf.Concrete, Color = new Color(0.6f, 0.58f, 0.53f), Eave = new Color(0.4f, 0.38f, 0.35f), Edge = new Color(0.78f, 0.75f, 0.68f) }, FloorSurf = Surf.Concrete, Floor = new Color(0.72f, 0.69f, 0.64f),
                    };
                case PlanLook.Glass:
                    return new HouseLook
                    {
                        // 도심 사무 건물: 푸른 잿빛 벽에 띠 창
                        Wall = new WallStyle { Surf = Surf.Metal, Body = new Color(0.42f, 0.5f, 0.57f), Band = new Color(0.24f, 0.27f, 0.31f), BandH = 0.8f, Trim = new Color(0.7f, 0.73f, 0.75f), Frame = new Color(0.2f, 0.22f, 0.25f), Windows = 1 },
                        Roof = new RoofStyle { Metal = true, Surf = Surf.Concrete, Color = new Color(0.44f, 0.46f, 0.48f), Eave = new Color(0.24f, 0.27f, 0.31f), Edge = new Color(0.62f, 0.65f, 0.68f) }, FloorSurf = Surf.Concrete, Floor = new Color(0.56f, 0.57f, 0.58f),
                    };
                case PlanLook.Metal:
                    return new HouseLook
                    {
                        Wall = new WallStyle { Surf = Surf.Metal, Body = new Color(0.5f, 0.57f, 0.58f), Band = band, BandH = 0.8f, Trim = new Color(0.34f, 0.38f, 0.39f), Frame = steel, Windows = 2 },
                        Roof = flat, FloorSurf = Surf.Concrete, Floor = new Color(0.48f, 0.48f, 0.47f),
                    };
                case PlanLook.Chapel:
                    return new HouseLook
                    {
                        Wall = new WallStyle { Surf = Surf.Plaster, Body = new Color(0.84f, 0.79f, 0.7f), Band = new Color(0.5f, 0.47f, 0.42f), BandH = 0.7f, Trim = new Color(0.58f, 0.52f, 0.44f), Frame = new Color(0.34f, 0.26f, 0.2f), Windows = 2 },
                        Roof = Tile(new Color(0.27f, 0.31f, 0.4f)), FloorSurf = Surf.Concrete, Floor = new Color(0.68f, 0.66f, 0.6f),
                    };
                default:
                    return new HouseLook
                    {
                        Wall = new WallStyle { Surf = Surf.Brick, Body = new Color(0.62f, 0.4f, 0.32f), Band = band, Trim = new Color(0.82f, 0.8f, 0.75f), Frame = new Color(0.82f, 0.8f, 0.75f), Windows = 1 },
                        Roof = Tile(new Color(0.34f, 0.3f, 0.29f)), FloorSurf = Surf.Wood, Floor = new Color(0.55f, 0.43f, 0.33f),
                    };
            }
        }

        static readonly Color s_Linen = new Color(0.82f, 0.84f, 0.82f), s_Steel = new Color(0.56f, 0.6f, 0.62f), s_Timber = new Color(0.45f, 0.33f, 0.23f);
        /// <summary>탁자·책상 윗판: 나무 바닥에 묻히지 않게 밝은 칠.</summary>
        static readonly Color s_PaleTop = new Color(0.72f, 0.72f, 0.62f);

        static readonly Color[] s_Cargo = { new Color(0.6f, 0.62f, 0.6f), new Color(0.3f, 0.48f, 0.46f), new Color(0.62f, 0.5f, 0.24f) };
        static readonly Color[] s_PortCargo =
        {
            new Color(0.62f, 0.24f, 0.18f), new Color(0.18f, 0.34f, 0.55f), new Color(0.28f, 0.45f, 0.3f),
            new Color(0.75f, 0.56f, 0.18f), new Color(0.55f, 0.55f, 0.58f), new Color(0.4f, 0.22f, 0.4f),
        };

        void BuildPlanItem(Transform root, PlanItem i)
        {
            ShapePlanItem(root, i);
            SealGroup();
        }

        void ShapePlanItem(Transform root, PlanItem i)
        {
            var p = new Vector3(i.X, 0, i.Z);
            var (w, h, d) = PlanItem.SizeOf(i.Kind);
            var f = new Fr(p, i.Yaw);
            if (BuildMolded(root, i, f)) return;
            switch (i.Kind)
            {
                case PlanProp.Car: BuildCar(p, i.Yaw); Placed(p, 2.2f); return;
                case PlanProp.Barrier: BuildBarrier(p, i.Yaw); Placed(p, 1.2f); return;
                case PlanProp.Container:
                case PlanProp.ContainerStack:
                {
                    int levels = i.Kind == PlanProp.ContainerStack ? 2 : 1;
                    for (int lv = 0; lv < levels; lv++)
                        BuildCargoBox(root, new Fr(p + Vector3.up * (lv * 2.6f), i.Yaw), PickD(LayoutAt(p) == MapLayout.Port ? s_PortCargo : s_Cargo));
                    m_Containers.Add(new Vector4(p.x, 0, p.z, i.Yaw));
                    // 창고 안의 것은 지도에서 창고 그림과 겹치므로 뺀다
                    if (LayoutAt(p) == MapLayout.Port && !Map.Plan.Indoors(p.x, p.z, 0f))
                    {
                        bool turned = Mathf.Abs(i.Yaw % 180f - 90f) < 1f;
                        float mw = turned ? d : w, md = turned ? w : d;
                        MapRects.Add(new Rect(p.x - mw * 0.5f, p.z - md * 0.5f, mw, md));
                    }
                    return;
                }
                // 키 큰 물건은 사람을 가리면 숨도록 따로 만든다
                case PlanProp.Shelf: BuildShelf(f); return;
                case PlanProp.Pillar: Tall(root, f, w, h, d, new Color(0.78f, 0.81f, 0.78f), Surf.Plaster, "기둥"); return;
                case PlanProp.Ambulance: BuildAmbulance(root, f); Placed(p, 2.7f); return;
                case PlanProp.Locker: Tall(root, f, w, h, d, PickD(new[] { new Color(0.42f, 0.52f, 0.52f), new Color(0.5f, 0.52f, 0.48f) }), Surf.Metal, "사물함"); LockerDoors(f, w, d); return;
                case PlanProp.Screen: BuildScreen(root, f); return;
                case PlanProp.DollRack: BuildDollRack(root, f); return;
                case PlanProp.Rock: BuildRock(p, 2.2f); Placed(p, 1.7f); return;
                case PlanProp.WatchTower: BuildWatchTower(root, f); Placed(p, 1.8f); return;
                case PlanProp.Capsule: BuildCapsule(root, f); return;
                case PlanProp.Ship:
                    BuildShip(root, f);
                    if (Mathf.Abs(i.Yaw % 180f - 90f) < 1f) (w, d) = (d, w);
                    MapRects.Add(new Rect(p.x - w * 0.5f, p.z - d * 0.5f, w, d));
                    return;
                case PlanProp.Crane: BuildCrane(root, f); return;
                case PlanProp.CraneLeg: Placed(p, 0.6f); return; // 모양과 충돌은 크레인이 만든다
                case PlanProp.Fridge: BuildFridge(root, f); return;
                case PlanProp.Wardrobe: BuildWardrobe(root, f); return;
                case PlanProp.Bookshelf: BuildBookshelf(root, f); return;
                case PlanProp.Swing: BuildSwing(root, f); Placed(p, 2f); return;
                case PlanProp.Slide: BuildSlide(root, f); Placed(p, 2f); return;
                case PlanProp.BusStop: BuildBusStop(root, f); Placed(p, 2f); return;
                case PlanProp.Press: BuildPress(root, f); return;
                case PlanProp.Kiln: BuildKiln(root, f); return;
                case PlanProp.Chimney: BuildChimney(root, f, h); return;
                case PlanProp.Boxcar: BuildBoxcar(root, f); return;
                case PlanProp.Forklift: BuildForklift(root, f); Placed(p, 1.5f); return;
                case PlanProp.Rug: BuildRug(f, w, d); return;
                case PlanProp.Statue: BuildStatue(root, f); Placed(p, 1.4f); return;
            }

            // 낮은 물건: 소품 그물에 합친다
            var surf = i.Kind == PlanProp.Grave ? Surf.Rock : i.Kind == PlanProp.Bench || i.Kind == PlanProp.Desk || i.Kind == PlanProp.Counter || i.Kind == PlanProp.Table || i.Kind == PlanProp.Sofa || i.Kind == PlanProp.Boxes ? Surf.Wood
                : i.Kind == PlanProp.Kitchen ? Surf.Wood : i.Kind == PlanProp.LogPile || i.Kind == PlanProp.FallenTree ? Surf.Bark : i.Kind == PlanProp.Tent ? Surf.Plaster : i.Kind == PlanProp.Campfire ? Surf.Rock : i.Kind == PlanProp.GardenWall ? Surf.Brick : i.Kind == PlanProp.Hedge ? Surf.Leaf
                : i.Kind == PlanProp.Planter || i.Kind == PlanProp.Fountain ? Surf.Concrete : Surf.Metal;
            m_Kit.Solid(f.W(0, h * 0.5f, 0), new Vector3(w, h, d), f.R, surf);
            m_Kit.At(p);
            switch (i.Kind)
            {
                case PlanProp.Bed:
                    m_Kit.Box(f.W(0, 0.34f, 0), new Vector3(0.96f, 0.1f, 2.06f), f.R, s_Steel * 0.8f, Surf.Metal, 0.4f);
                    m_Kit.Box(f.W(0, 0.48f, 0), new Vector3(0.9f, 0.18f, 1.96f), f.R, Vary(s_Linen, 0.06f), Surf.Plaster, 0.3f);
                    m_Kit.Box(f.W(0, 0.6f, 0.74f), new Vector3(0.62f, 0.1f, 0.36f), f.R, s_Linen * 1.08f, Surf.Plaster, 0.2f);
                    m_Kit.Box(f.W(0, 0.585f, -0.35f), new Vector3(0.94f, 0.05f, 1.1f), f.R * Quaternion.Euler(0, D(-4, 4), 0), PickD(new[] { new Color(0.4f, 0.58f, 0.56f), new Color(0.62f, 0.45f, 0.45f), new Color(0.5f, 0.55f, 0.66f) }), Surf.Plaster, 0.4f);
                    foreach (float z in new[] { -1.02f, 1.02f }) m_Kit.Box(f.W(0, 0.45f, z), new Vector3(0.96f, 0.9f, 0.05f), f.R, s_Steel, Surf.Metal, 0.4f);
                    break;
                case PlanProp.Bench:
                    m_Kit.Box(f.W(0, 0.45f, 0), new Vector3(w, 0.08f, d), f.R, s_Timber, Surf.Wood);
                    m_Kit.Box(f.W(0, 0.72f, d * 0.5f - 0.04f), new Vector3(w, 0.4f, 0.07f), f.R, s_Timber * 0.9f, Surf.Wood);
                    foreach (float x in new[] { -0.95f, 0.95f }) m_Kit.Box(f.W(x, 0.21f, 0), new Vector3(0.1f, 0.42f, d * 0.8f), f.R, s_Timber * 0.75f, Surf.Wood);
                    break;
                case PlanProp.Desk:
                    m_Kit.Box(f.W(0, 0.76f, 0), new Vector3(w, 0.07f, d), f.R, s_PaleTop, Surf.Plaster, 0.4f);
                    foreach (float x in new[] { -0.55f, 0.55f }) m_Kit.Box(f.W(x, 0.36f, 0), new Vector3(0.42f, 0.72f, d * 0.9f), f.R, s_Timber, Surf.Wood);
                    m_Kit.Box(f.W(D(-0.3f, 0.3f), 0.81f, 0), new Vector3(0.3f, 0.03f, 0.4f), f.R * Quaternion.Euler(0, D(-30, 30), 0), s_Linen, Surf.Plaster, 0f);
                    break;
                case PlanProp.Counter:
                    m_Kit.Box(f.W(0, 0.5f, 0), new Vector3(w, 1f, d * 0.85f), f.R, new Color(0.38f, 0.54f, 0.51f), Surf.Plaster, 0.6f);
                    m_Kit.Box(f.W(0, 1.05f, 0), new Vector3(w + 0.1f, 0.09f, d), f.R, s_Timber * 1.2f, Surf.Wood);
                    break;
                case PlanProp.OpTable:
                    m_Kit.Box(f.W(0, 0.4f, 0), new Vector3(0.45f, 0.8f, 0.7f), f.R, s_Steel * 0.75f, Surf.Metal, 0.4f);
                    m_Kit.Box(f.W(0, 0.87f, 0), new Vector3(w, 0.14f, d), f.R, s_Steel * 1.15f, Surf.Metal, 0.3f);
                    // 고치다 만 인형
                    m_Kit.Box(f.W(0, 1f, 0), new Vector3(0.36f, 0.16f, 0.7f), f.R, new Color(0.88f, 0.78f, 0.72f), Surf.Plaster, 0f);
                    m_Kit.Blob(f.W(0, 1.06f, 0.56f), new Vector3(0.27f, 0.27f, 0.27f), f.R, new Color(0.92f, 0.83f, 0.77f), Surf.Plaster, 0f, 5, 0f, false);
                    break;
                case PlanProp.Grave:
                    m_Kit.Box(f.W(0, 0.43f, 0), new Vector3(0.8f, 0.86f, 0.2f), f.R * Quaternion.Euler(D(-5, 5), 0, D(-5, 5)), Vary(new Color(0.55f, 0.56f, 0.54f), 0.1f), Surf.Rock);
                    m_Kit.Box(f.W(0, 0.06f, 0), new Vector3(0.95f, 0.12f, 0.34f), f.R, new Color(0.45f, 0.46f, 0.44f), Surf.Rock);
                    break;
                case PlanProp.LogPile:
                    for (int row = 0; row < 3; row++)
                        for (int k = 0; k < 4 - row; k++)
                            m_Kit.Cyl(f.W(D(-0.08f, 0.08f), 0.22f + row * 0.38f, -0.63f + row * 0.21f + k * 0.42f), f.R * Quaternion.Euler(0, 0, 90), 3.9f, 0.22f, 0.2f, 8, Vary(Bark, 0.12f), Surf.Bark, 1f, EndGrain, true);
                    foreach (float x in new[] { -1.3f, 1.3f })
                        foreach (float z in new[] { -0.88f, 0.88f }) m_Kit.Box(f.W(x, 0.6f, z), new Vector3(0.1f, 1.2f, 0.1f), f.R, s_Timber, Surf.Wood);
                    break;
                case PlanProp.FallenTree:
                {
                    var bark = Vary(Bark, 0.12f);
                    m_Kit.Cyl(f.W(0, 0.42f, 0), f.R * Quaternion.Euler(0, 0, 90), 6f, 0.44f, 0.34f, 9, bark, Surf.Bark, 1f, EndGrain, true);
                    m_Kit.Box(f.W(0.4f, 0.82f, 0), new Vector3(2.6f, 0.06f, 0.4f), f.R, new Color(0.3f, 0.4f, 0.2f), Surf.Leaf);
                    foreach (float x in new[] { -1.7f, 1.2f, 2.3f })
                        m_Kit.Cyl(f.W(x, 0.95f, 0), f.R * Quaternion.Euler(D(-35, 35), 0, D(-30, 30)), 0.7f, 0.08f, 0.04f, 6, bark, Surf.Bark);
                    break;
                }
                case PlanProp.Tent:
                {
                    var cloth = PickD(new[] { new Color(0.42f, 0.45f, 0.3f), new Color(0.6f, 0.42f, 0.24f), new Color(0.33f, 0.43f, 0.48f) });
                    float lean = Mathf.Atan2(1.25f, 1.6f) * Mathf.Rad2Deg, len = Mathf.Sqrt(1.25f * 1.25f + 1.6f * 1.6f);
                    foreach (float x in new[] { -1f, 1f }) m_Kit.Box(f.W(x * 0.63f, 0.82f, 0), new Vector3(0.05f, len, 3.4f), f.R * Quaternion.Euler(0, 0, x * lean), cloth * (x < 0 ? 0.9f : 1f), Surf.Plaster, 0.5f);
                    m_Kit.Box(f.W(0, 0.04f, 0), new Vector3(2.4f, 0.05f, 3.3f), f.R, cloth * 0.6f, Surf.Plaster, 0.4f);
                    m_Kit.Box(f.W(0.1f, 0.14f, 0), new Vector3(0.8f, 0.16f, 2f), f.R, new Color(0.5f, 0.3f, 0.27f), Surf.Plaster, 0.4f);
                    foreach (float z in new[] { -1.68f, 1.68f }) m_Kit.Box(f.W(0, 0.84f, z), new Vector3(0.07f, 1.68f, 0.07f), f.R, s_Timber, Surf.Wood);
                    break;
                }
                case PlanProp.Campfire:
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        m_Kit.Blob(f.W(Mathf.Cos(a) * 0.55f, 0.1f, Mathf.Sin(a) * 0.55f), new Vector3(0.34f, 0.26f, 0.3f), Quaternion.Euler(0, k * 45f, 0), Vary(new Color(0.46f, 0.46f, 0.44f), 0.1f), Surf.Rock, 1f, DI(1, 99999), 0.25f, true, new Color(0.3f, 0.3f, 0.29f));
                    }
                    m_Kit.Box(f.W(0, 0.03f, 0), new Vector3(0.8f, 0.04f, 0.8f), f.R, new Color(0.12f, 0.11f, 0.1f), Surf.Dirt);
                    for (int k = 0; k < 3; k++) m_Kit.Cyl(f.W(0, 0.16f, 0), f.R * Quaternion.Euler(80, k * 60f, 0), 0.8f, 0.06f, 0.05f, 6, new Color(0.2f, 0.15f, 0.12f), Surf.Bark);
                    break;
                case PlanProp.Boat:
                {
                    var hull = PickD(new[] { new Color(0.35f, 0.48f, 0.52f), new Color(0.6f, 0.36f, 0.26f), new Color(0.7f, 0.68f, 0.6f) });
                    foreach (float x in new[] { -1f, 1f }) m_Kit.Box(f.W(x, 0.4f, -0.5f), new Vector3(0.16f, 0.75f, 4.6f), f.R, hull, Surf.Wood, 0.6f);
                    foreach (float x in new[] { -1f, 1f }) m_Kit.Box(f.W(x * 0.5f, 0.42f, 2.3f), new Vector3(0.16f, 0.75f, 1.6f), f.R * Quaternion.Euler(0, -x * 40f, 0), hull, Surf.Wood, 0.6f);
                    m_Kit.Box(f.W(0, 0.4f, -2.75f), new Vector3(2.1f, 0.75f, 0.16f), f.R, hull * 0.85f, Surf.Wood, 0.6f);
                    m_Kit.Box(f.W(0, 0.16f, -0.4f), new Vector3(1.9f, 0.1f, 4.6f), f.R, s_Timber, Surf.Wood);
                    foreach (float z in new[] { -1.6f, 0.4f }) m_Kit.Box(f.W(0, 0.5f, z), new Vector3(1.9f, 0.08f, 0.4f), f.R, s_Timber * 1.25f, Surf.Wood);
                    m_Kit.Box(f.W(0, 0.75f, -3f), new Vector3(0.36f, 0.6f, 0.34f), f.R, new Color(0.2f, 0.21f, 0.22f), Surf.Metal, 0.3f);
                    break;
                }
                case PlanProp.Bollard:
                    m_Kit.Cyl(f.W(0, 0.28f, 0), f.R, 0.56f, 0.2f, 0.16f, 10, new Color(0.22f, 0.22f, 0.24f), Surf.Metal, 0.5f);
                    m_Kit.Cyl(f.W(0, 0.6f, 0), f.R, 0.16f, 0.25f, 0.25f, 10, new Color(0.55f, 0.36f, 0.22f), Surf.Metal, 0.5f);
                    break;
                case PlanProp.Kitchen:
                    // 앞은 -z: 개수대와 화덕
                    m_Kit.Box(f.W(0, 0.43f, 0.02f), new Vector3(w, 0.86f, d - 0.06f), f.R, new Color(0.78f, 0.74f, 0.64f), Surf.Wood, 0.5f);
                    m_Kit.Box(f.W(0, 0.9f, 0), new Vector3(w, 0.07f, d), f.R, s_PaleTop * 0.9f, Surf.Plaster, 0.3f);
                    m_Kit.Box(f.W(-0.65f, 0.94f, 0), new Vector3(0.7f, 0.02f, 0.45f), f.R, s_Steel * 0.7f, Surf.Metal, 0.2f);
                    m_Kit.Cyl(f.W(-0.65f, 1.08f, 0.26f), f.R, 0.28f, 0.03f, 0.03f, 8, s_Steel * 1.2f, Surf.Metal, 0f);
                    m_Kit.Box(f.W(0.65f, 0.945f, 0), new Vector3(0.8f, 0.03f, 0.55f), f.R, new Color(0.14f, 0.14f, 0.15f), Surf.Metal, 0.2f);
                    m_Kit.Cyl(f.W(0.82f, 1.04f, 0.03f), f.R, 0.17f, 0.15f, 0.16f, 12, new Color(0.6f, 0.28f, 0.22f), Surf.Metal, 0.2f);
                    foreach (float x in new[] { -0.8f, 0f, 0.8f }) m_Kit.Box(f.W(x, 0.62f, -d * 0.5f + 0.02f), new Vector3(0.3f, 0.04f, 0.04f), f.R, s_Steel, Surf.Metal, 0f);
                    break;
                case PlanProp.GardenWall:
                    m_Kit.Box(f.W(0, 0.62f, 0), new Vector3(w, 1.24f, 0.22f), f.R, new Color(0.62f, 0.42f, 0.34f), Surf.Brick);
                    m_Kit.Box(f.W(0, 0.12f, 0), new Vector3(w, 0.24f, 0.28f), f.R, new Color(0.5f, 0.48f, 0.45f), Surf.Concrete);
                    m_Kit.Box(f.W(0, 1.3f, 0), new Vector3(w, 0.12f, d), f.R, new Color(0.74f, 0.71f, 0.66f), Surf.Concrete);
                    break;
                case PlanProp.Hedge:
                {
                    var leaf = new Color(0.27f, 0.4f, 0.2f);
                    m_Kit.Box(f.W(0, 0.5f, 0), new Vector3(w - 0.3f, 1f, d - 0.3f), f.R, leaf * 0.75f, Surf.Leaf, 0.6f);
                    for (int s = 0; s < 6; s++)
                        m_Kit.Blob(f.W(-w * 0.5f + (s + 0.5f) * w / 6f, D(0.62f, 0.72f), D(-0.05f, 0.05f)), new Vector3(0.95f, D(1f, 1.2f), d), f.R, Vary(leaf, 0.12f), Surf.Leaf, 0.7f, s * 7 + 3, 0.12f, true, leaf * 0.6f);
                    break;
                }
                case PlanProp.Fountain:
                    m_Kit.Cyl(f.W(0, 0.28f, 0), f.R, 0.56f, 1.5f, 1.45f, 16, m_Look.Concrete, Surf.Concrete, 0.6f, m_Look.Concrete * 0.8f);
                    m_Kit.Cyl(f.W(0, 0.57f, 0), f.R, 0.03f, 1.22f, 1.22f, 16, new Color(0.2f, 0.3f, 0.3f), Surf.Plaster, 0f);
                    m_Kit.Cyl(f.W(0, 0.85f, 0), f.R, 0.7f, 0.25f, 0.18f, 10, m_Look.Concrete * 1.05f, Surf.Concrete, 0.5f);
                    m_Kit.Cyl(f.W(0, 1.25f, 0), f.R, 0.18f, 0.3f, 0.65f, 14, m_Look.Concrete * 1.05f, Surf.Concrete, 0.5f, new Color(0.2f, 0.3f, 0.3f));
                    m_Kit.Cyl(f.W(0, 1.45f, 0), f.R, 0.3f, 0.12f, 0.05f, 8, m_Look.Concrete, Surf.Concrete, 0.4f);
                    break;
                case PlanProp.Conveyor:
                    m_Kit.Box(f.W(0, 0.78f, 0), new Vector3(w, 0.14f, d * 0.8f), f.R, new Color(0.16f, 0.17f, 0.18f), Surf.Metal, 0.2f);
                    foreach (float z in new[] { -d * 0.45f, d * 0.45f }) m_Kit.Box(f.W(0, 0.82f, z), new Vector3(w, 0.2f, 0.09f), f.R, new Color(0.72f, 0.56f, 0.2f), Surf.Metal, 0.5f);
                    for (float x = -w * 0.5f + 0.3f; x < w * 0.5f; x += 1.8f) m_Kit.Box(f.W(x, 0.36f, 0), new Vector3(0.12f, 0.72f, d * 0.8f), f.R, s_Steel * 0.6f, Surf.Metal, 0.4f);
                    // 만들다 만 인형 몸통과 머리
                    for (float x = -w * 0.5f + 0.7f; x < w * 0.5f - 0.3f; x += 1.1f)
                    {
                        if (DC(0.35f)) continue;
                        var skin = new Color(0.9f, 0.8f, 0.74f);
                        if (DC(0.5f)) m_Kit.Blob(f.W(x, 0.98f, D(-0.1f, 0.1f)), new Vector3(0.27f, 0.28f, 0.27f), f.R, skin, Surf.Plaster, 0f, 5, 0f, false);
                        else m_Kit.Box(f.W(x, 0.93f, D(-0.1f, 0.1f)), new Vector3(0.45f, 0.16f, 0.28f), f.R * Quaternion.Euler(0, D(-30, 30), 0), skin, Surf.Plaster, 0f);
                    }
                    break;
                case PlanProp.Table:
                    m_Kit.Cyl(f.W(0, 0.74f, 0), f.R, 0.07f, 0.55f, 0.55f, 14, s_PaleTop, Surf.Plaster, 0.4f);
                    m_Kit.Cyl(f.W(0, 0.36f, 0), f.R, 0.7f, 0.09f, 0.07f, 8, s_Timber * 0.7f, Surf.Wood);
                    for (int s = 0; s < 3; s++)
                    {
                        var r = f.R * Quaternion.Euler(0, s * 120f + D(-15, 15), 0);
                        m_Kit.Cyl(p + r * new Vector3(0, 0.22f, 0.56f), r, 0.44f, 0.15f, 0.17f, 10, new Color(0.4f, 0.55f, 0.53f), Surf.Plaster, 0.3f);
                    }
                    m_Kit.Cyl(f.W(D(-0.2f, 0.2f), 0.82f, D(-0.2f, 0.2f)), f.R, 0.1f, 0.05f, 0.05f, 8, s_Linen, Surf.Plaster, 0f);
                    break;
                case PlanProp.Sofa:
                {
                    var cloth = PickD(new[] { new Color(0.36f, 0.5f, 0.48f), new Color(0.55f, 0.36f, 0.34f), new Color(0.56f, 0.5f, 0.36f) });
                    m_Kit.Box(f.W(0, 0.22f, 0), new Vector3(w, 0.4f, d), f.R, cloth * 0.75f, Surf.Plaster, 0.4f);
                    foreach (float x in new[] { -0.46f, 0.46f }) m_Kit.Box(f.W(x, 0.47f, -0.1f), new Vector3(0.88f, 0.14f, 0.66f), f.R, cloth * 1.1f, Surf.Plaster, 0.3f);
                    m_Kit.Box(f.W(0, 0.6f, d * 0.5f - 0.11f), new Vector3(w, 0.5f, 0.22f), f.R, cloth, Surf.Plaster, 0.4f);
                    foreach (float x in new[] { -1f, 1f }) m_Kit.Box(f.W(x, 0.45f, 0), new Vector3(0.2f, 0.5f, d), f.R, cloth * 0.9f, Surf.Plaster, 0.4f);
                    break;
                }
                case PlanProp.Wheelchair:
                    m_Kit.Box(f.W(0, 0.48f, 0.05f), new Vector3(0.48f, 0.07f, 0.48f), f.R, new Color(0.2f, 0.32f, 0.34f), Surf.Plaster, 0f);
                    m_Kit.Box(f.W(0, 0.74f, -0.2f), new Vector3(0.48f, 0.46f, 0.05f), f.R * Quaternion.Euler(-8, 0, 0), new Color(0.2f, 0.32f, 0.34f), Surf.Plaster, 0f);
                    m_Kit.Box(f.W(0, 0.12f, 0.45f), new Vector3(0.4f, 0.04f, 0.18f), f.R, s_Steel * 0.7f, Surf.Metal, 0.2f);
                    foreach (float x in new[] { -0.3f, 0.3f })
                    {
                        m_Kit.Cyl(f.W(x, 0.3f, -0.1f), f.R * Quaternion.Euler(0, 0, 90), 0.05f, 0.3f, 0.3f, 14, Rubber, Surf.Metal, 0f, s_Steel, true);
                        m_Kit.Box(f.W(x, 0.7f, 0.05f), new Vector3(0.05f, 0.05f, 0.46f), f.R, s_Steel, Surf.Metal, 0.2f);
                        m_Kit.Box(f.W(x, 0.3f, 0.32f), new Vector3(0.04f, 0.5f, 0.04f), f.R, s_Steel, Surf.Metal, 0.2f);
                    }
                    break;
                case PlanProp.Planter:
                    m_Kit.Cyl(f.W(0, 0.24f, 0), f.R, 0.48f, 0.24f, 0.32f, 10, new Color(0.62f, 0.42f, 0.33f), Surf.Concrete, 0.5f, new Color(0.22f, 0.17f, 0.13f));
                    // 시든 잎
                    for (int s = 0; s < 9; s++)
                    {
                        float a = s * 40f * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        m_Kit.Blade(f.W(0, 0.46f, 0) + dir * 0.06f, f.W(0, D(0.8f, 1.15f), 0) + dir * D(0.2f, 0.42f), new Vector3(-dir.z, 0, dir.x) * 0.09f, new Color(0.28f, 0.34f, 0.18f), new Color(0.5f, 0.46f, 0.24f), Surf.Leaf, 0.5f);
                    }
                    break;
                case PlanProp.Boxes:
                {
                    var card = new Color(0.66f, 0.52f, 0.36f);
                    m_Kit.Box(f.W(-0.26f, 0.3f, 0), new Vector3(0.62f, 0.6f, 1.1f), f.R, Vary(card, 0.08f), Surf.Plaster, 0.4f);
                    m_Kit.Box(f.W(0.33f, 0.26f, -0.22f), new Vector3(0.5f, 0.52f, 0.66f), f.R, Vary(card, 0.08f), Surf.Plaster, 0.4f);
                    m_Kit.Box(f.W(-0.2f, 0.84f, 0.12f), new Vector3(0.62f, 0.48f, 0.62f), f.R * Quaternion.Euler(0, D(-18, 18), 0), Vary(card, 0.08f), Surf.Plaster, 0.4f);
                    m_Kit.Box(f.W(-0.26f, 0.605f, 0), new Vector3(0.08f, 0.02f, 1.12f), f.R, s_Linen * 0.9f, Surf.Plaster, 0f);
                    break;
                }
                case PlanProp.Sign:
                    // 병원 표지판: 흰 판에 붉은 십자
                    foreach (float x in new[] { -0.75f, 0.75f }) m_Kit.Box(f.W(x, 1.1f, 0), new Vector3(0.12f, 2.2f, 0.12f), f.R, s_Steel * 0.7f, Surf.Metal, 0.4f);
                    m_Kit.Box(f.W(0, 2.2f, 0), new Vector3(w, 1.6f, 0.14f), f.R, new Color(0.9f, 0.91f, 0.88f), Surf.Plaster, 0.3f);
                    m_Kit.Box(f.W(0, 2.2f, 0), new Vector3(1f, 0.3f, 0.2f), f.R, new Color(0.75f, 0.16f, 0.14f), Surf.Plaster, 0f);
                    m_Kit.Box(f.W(0, 2.2f, 0), new Vector3(0.3f, 1f, 0.2f), f.R, new Color(0.75f, 0.16f, 0.14f), Surf.Plaster, 0f);
                    break;
            }
            Placed(p, Mathf.Max(w, d) * 0.5f);
        }

        /// <summary>키 큰 상자 모양 물건 (충돌, 사람을 가리면 숨음).</summary>
        GameObject Tall(Transform root, Fr f, float w, float h, float d, Color col, Surf surf, string name)
        {
            var go = Prim.Box(root, Vector3.zero, new Vector3(w, h, d), col, true, name);
            Surfaces.Paint(go, surf, col);
            go.transform.SetPositionAndRotation(f.W(0, h * 0.5f, 0), f.R);
            go.AddComponent<Occluder>();
            return go;
        }

        /// <summary>
        /// 여러 상자로 된 물건의 상자 하나. 상자마다 물체를 만들면 책장 하나가 스무 개를 넘으므로, 모양은 모아 두었다가
        /// <see cref="SealGroup"/> 에서 겉면마다 그물 하나로 굽는다. 막는 상자의 충돌체는 예전과 같은 자리·크기·차례로 따로 둔다.
        /// </summary>
        void Part(Transform parent, Vector3 c, Vector3 size, Color col, Surf surf, bool solid, Quaternion? turn = null)
        {
            var rot = turn ?? Quaternion.identity;
            if (!Surfaces.Available)
            {
                Surfaces.Paint(Prim.Box(parent, c, size, col, solid), surf, col).transform.localRotation = rot;
                return;
            }
            m_Group = parent;
            m_Pieces.Add(new Piece { C = c, Size = size, R = rot, Col = col, Surf = surf });
            if (!solid) return;
            var go = new GameObject("막음");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = c;
            go.transform.localRotation = rot;
            go.transform.localScale = size;
            go.AddComponent<BoxCollider>();
            var tag = go.AddComponent<SurfaceTag>();
            tag.Surf = surf;
            tag.Tint = col;
        }

        struct Piece
        {
            public Vector3 C, Size;
            public Quaternion R;
            public Color Col;
            public Surf Surf;
        }

        Transform m_Group;
        readonly List<Piece> m_Pieces = new List<Piece>();
        /// <summary>모양이 같은 물건끼리 함께 쓰는 그물 (상자들의 값으로 만든 열쇠).</summary>
        readonly Dictionary<ulong, Mesh> m_GroupMeshes = new Dictionary<ulong, Mesh>();

        /// <summary>모아 둔 상자들을 겉면마다 그물 하나로 구워 물건에 붙인다.</summary>
        void SealGroup()
        {
            if (m_Pieces.Count == 0) return;
            int left = 0;
            foreach (var q in m_Pieces) left |= 1 << (int)q.Surf;
            for (int s = 0; left != 0; s++, left >>= 1)
            {
                if ((left & 1) == 0) continue;
                var surf = (Surf)s;
                ulong key = 14695981039346656037UL;
                foreach (var q in m_Pieces)
                {
                    if (q.Surf != surf) continue;
                    Mix(ref key, q.C.x); Mix(ref key, q.C.y); Mix(ref key, q.C.z);
                    Mix(ref key, q.Size.x); Mix(ref key, q.Size.y); Mix(ref key, q.Size.z);
                    Mix(ref key, q.R.x); Mix(ref key, q.R.y); Mix(ref key, q.R.z); Mix(ref key, q.R.w);
                    Mix(ref key, q.Col.r); Mix(ref key, q.Col.g); Mix(ref key, q.Col.b);
                }
                if (!m_GroupMeshes.TryGetValue(key, out var mesh))
                {
                    var sm = new SurfMesh();
                    foreach (var q in m_Pieces) if (q.Surf == surf) sm.Box(q.C, q.Size, q.R, q.Col);
                    mesh = sm.Bake("물건 " + surf);
                    mesh.UploadMeshData(true);
                    m_Meshes.Add(mesh);
                    m_GroupMeshes[key] = mesh;
                }
                var go = new GameObject(surf.ToString());
                go.transform.SetParent(m_Group, false);
                Skin(go, mesh, surf);
            }
            m_Pieces.Clear();
            m_Group = null;
        }

        static void Mix(ref ulong key, float f) { unchecked { key = (key ^ (uint)System.BitConverter.SingleToInt32Bits(f)) * 1099511628211UL; } }

        /// <summary>정점 색으로 칠한 그물을 물체에 입힌다.</summary>
        static void Skin(GameObject go, Mesh mesh, Surf surf)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Surfaces.Painted(surf);
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// <summary>여러 상자로 된 키 큰 물건의 뿌리. 사람을 가리면 통째로 숨는다.</summary>
        Transform Group(Transform root, Fr f, string name)
        {
            SealGroup();
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            g.SetPositionAndRotation(f.P, f.R);
            g.gameObject.AddComponent<Occluder>();
            return g;
        }

        /// <summary>사물함 앞면의 문 틈과 손잡이 (앞은 물건 기준 -z, 양쪽 모두 그려 어느 쪽 벽에 붙여도 보인다).</summary>
        void LockerDoors(Fr f, float w, float d)
        {
            m_Kit.At(f.P);
            foreach (float z in new[] { -d * 0.5f - 0.005f, d * 0.5f + 0.005f })
                for (int k = 0; k < 3; k++)
                {
                    float x = (k - 1) * w / 3f;
                    m_Kit.Box(f.W(x + w / 6f, 0.95f, z), new Vector3(0.025f, 1.75f, 0.01f), f.R, new Color(0.18f, 0.22f, 0.22f), Surf.Metal, 0f);
                    m_Kit.Box(f.W(x + 0.18f, 1f, z), new Vector3(0.05f, 0.16f, 0.04f), f.R, s_Steel * 1.2f, Surf.Metal, 0f);
                }
        }

        /// <summary>병상 사이 천 칸막이. 시야만 가리는 얇은 가림막이지만 충돌은 있다.</summary>
        void BuildScreen(Transform root, Fr f)
        {
            var g = Group(root, f, "칸막이");
            for (int k = 0; k < 3; k++)
                Part(g, new Vector3((k - 1) * 0.65f, 0.98f, 0), new Vector3(0.62f, 1.4f, 0.04f), k == 1 ? new Color(0.62f, 0.74f, 0.71f) : new Color(0.7f, 0.79f, 0.76f), Surf.Plaster, false);
            for (int k = 0; k < 4; k++)
                Part(g, new Vector3(-0.98f + k * 0.653f, 0.88f, 0), new Vector3(0.05f, 1.75f, 0.12f), s_Steel, Surf.Metal, false);
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.875f, 0);
            box.size = new Vector3(2f, 1.75f, 0.12f);
        }

        /// <summary>쇠 진열대: 뒤판과 널 네 장 사이에 상자·깡통·꾸러미가 듬성듬성 남아 있다.</summary>
        void BuildShelf(Fr f)
        {
            m_Kit.Solid(f.W(0, 0.95f, 0), new Vector3(2.4f, 1.9f, 0.6f), f.R, Surf.Metal);
            m_Kit.At(f.W(0, 0, 0));
            var steel = Vary(new Color(0.5f, 0.56f, 0.55f), 0.06f);
            m_Kit.Box(f.W(0, 0.95f, 0), new Vector3(2.32f, 1.86f, 0.03f), f.R, steel * 0.75f, Surf.Metal);
            foreach (float x in new[] { -1.18f, 1.18f }) m_Kit.Box(f.W(x, 0.95f, 0), new Vector3(0.05f, 1.9f, 0.6f), f.R, steel, Surf.Metal);
            var ys = new[] { 0.12f, 0.66f, 1.2f, 1.74f };
            foreach (float y in ys) m_Kit.Box(f.W(0, y, 0), new Vector3(2.34f, 0.05f, 0.58f), f.R, steel * 1.08f, Surf.Metal);
            Color[] goods = { new Color(0.62f, 0.5f, 0.35f), new Color(0.66f, 0.27f, 0.22f), new Color(0.27f, 0.42f, 0.55f), new Color(0.78f, 0.68f, 0.38f), new Color(0.35f, 0.5f, 0.36f), new Color(0.76f, 0.74f, 0.68f) };
            for (int l = 0; l < ys.Length; l++)
                for (float x = -1.05f; x < 0.95f;)
                {
                    float w = D(0.22f, 0.5f);
                    if (x + w > 1.12f) break;
                    if (DC(l == ys.Length - 1 ? 0.5f : 0.36f)) { x += w + 0.1f; continue; }   // 털린 자리
                    float h = l == ys.Length - 1 ? D(0.14f, 0.34f) : D(0.2f, 0.42f);
                    var c = Vary(PickD(goods), 0.1f);
                    var p = f.W(x + w * 0.5f, ys[l] + 0.025f + h * 0.5f, D(-0.05f, 0.05f));
                    if (w < 0.3f) m_Kit.Cyl(p, f.R, h, w * 0.46f, w * 0.46f, 8, c, Surf.Metal);
                    else m_Kit.Box(p, new Vector3(w - 0.04f, h, D(0.3f, 0.5f)), f.R * Quaternion.Euler(0, D(-8f, 8f), 0), c, Surf.Plaster);
                    x += w + D(0.02f, 0.12f);
                }
            // 바닥에 떨어진 것
            if (DC(0.4f)) m_Kit.Box(f.W(D(-1f, 1f), 0.16f, DC(0.5f) ? 0.55f : -0.55f), new Vector3(0.3f, 0.2f, 0.24f), Quaternion.Euler(0, D(0, 360), 0), Vary(PickD(goods), 0.1f), Surf.Plaster);
        }

        /// <summary>인형 머리와 팔이 놓인 선반.</summary>
        void BuildDollRack(Transform root, Fr f)
        {
            var g = Group(root, f, "인형 부품 선반");
            foreach (float x in new[] { -1.17f, 1.17f }) Part(g, new Vector3(x, 0.95f, 0), new Vector3(0.06f, 1.9f, 0.6f), s_Timber * 0.8f, Surf.Wood, false);
            foreach (float y in new[] { 0.12f, 0.72f, 1.32f, 1.87f }) Part(g, new Vector3(0, y, 0), new Vector3(2.3f, 0.06f, 0.58f), s_Timber, Surf.Wood, false);
            Color[] hair = { new Color(0.32f, 0.22f, 0.18f), new Color(0.75f, 0.62f, 0.38f), new Color(0.6f, 0.34f, 0.36f), new Color(0.28f, 0.3f, 0.4f) };
            var skin = new Color(0.92f, 0.82f, 0.76f);
            foreach (float y in new[] { 0.75f, 1.35f, 1.9f })
                for (int k = 0; k < 5; k++)
                {
                    if (DC(0.3f)) continue;
                    float x = -0.9f + k * 0.45f, z = D(-0.1f, 0.1f);
                    if (DC(0.65f))
                    {
                        Prim.Make(PrimitiveType.Sphere, g, new Vector3(x, y + 0.13f, z), new Vector3(0.24f, 0.26f, 0.24f), skin, false, "인형 머리");
                        Prim.Make(PrimitiveType.Sphere, g, new Vector3(x, y + 0.18f, z), new Vector3(0.27f, 0.22f, 0.27f), PickD(hair), false, "인형 머리카락");
                    }
                    else Part(g, new Vector3(x, y + 0.05f, z), new Vector3(0.09f, 0.09f, 0.42f), skin, Surf.Plaster, false);
                }
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.95f, 0);
            box.size = new Vector3(2.4f, 1.9f, 0.6f);
        }

        void BuildPress(Transform root, Fr f)
        {
            var g = Group(root, f, "찍는 기계");
            var green = new Color(0.32f, 0.44f, 0.38f);
            Part(g, new Vector3(0, 0.45f, 0), new Vector3(2.2f, 0.9f, 1.8f), green, Surf.Metal, true);
            foreach (float x in new[] { -0.9f, 0.9f }) Part(g, new Vector3(x, 1.35f, 0), new Vector3(0.35f, 0.9f, 1.2f), green * 0.85f, Surf.Metal, true);
            Part(g, new Vector3(0, 2.05f, 0), new Vector3(2.2f, 0.5f, 1.4f), green, Surf.Metal, true);
            Part(g, new Vector3(0, 1.55f, 0), new Vector3(0.6f, 0.5f, 0.6f), s_Steel, Surf.Metal, false);
            Part(g, new Vector3(0, 0.95f, 0), new Vector3(1.1f, 0.1f, 1f), s_Steel * 0.8f, Surf.Metal, false);
            Part(g, new Vector3(0, 2.05f, -0.72f), new Vector3(1.2f, 0.2f, 0.04f), new Color(0.78f, 0.62f, 0.2f), Surf.Metal, false);
        }

        void BuildKiln(Transform root, Fr f)
        {
            var g = Group(root, f, "가마");
            var brick = new Color(0.62f, 0.36f, 0.27f);
            Part(g, new Vector3(0, 1f, 0), new Vector3(3.2f, 2f, 3.2f), brick, Surf.Brick, true);
            Part(g, new Vector3(0, 2.25f, 0), new Vector3(2.4f, 0.5f, 2.4f), brick * 0.85f, Surf.Brick, true);
            // 아궁이는 서쪽(-x)을 본다
            Part(g, new Vector3(-1.6f, 0.75f, 0), new Vector3(0.08f, 1.1f, 1.1f), new Color(0.08f, 0.06f, 0.06f), Surf.Rock, false);
            Part(g, new Vector3(-1.62f, 0.3f, 0), new Vector3(0.08f, 0.2f, 0.9f), new Color(0.75f, 0.32f, 0.12f), Surf.Rock, false);
            Part(g, new Vector3(-1.62f, 1.38f, 0), new Vector3(0.14f, 0.16f, 1.4f), s_Steel * 0.6f, Surf.Metal, false);
        }

        void BuildChimney(Transform root, Fr f, float h)
        {
            var g = Group(root, f, "굴뚝");
            var brick = new Color(0.58f, 0.34f, 0.27f);
            Part(g, new Vector3(0, 0.8f, 0), new Vector3(2.6f, 1.6f, 2.6f), brick * 0.85f, Surf.Brick, true);
            Part(g, new Vector3(0, h * 0.5f, 0), new Vector3(1.8f, h, 1.8f), brick, Surf.Brick, true);
            Part(g, new Vector3(0, h - 1.2f, 0), new Vector3(1.86f, 0.9f, 1.86f), new Color(0.78f, 0.76f, 0.7f), Surf.Brick, false);
            Part(g, new Vector3(0, h, 0), new Vector3(2.1f, 0.35f, 2.1f), brick * 0.7f, Surf.Brick, false);
        }

        void BuildBoxcar(Transform root, Fr f)
        {
            var g = Group(root, f, "화물 열차");
            var c = PickD(new[] { new Color(0.5f, 0.28f, 0.22f), new Color(0.3f, 0.4f, 0.36f) });
            Part(g, new Vector3(0, 2.2f, 0), new Vector3(2.8f, 2.5f, 9.6f), c, Surf.Metal, true);
            Part(g, new Vector3(0, 3.5f, 0), new Vector3(2.9f, 0.16f, 9.8f), c * 0.7f, Surf.Metal, false);
            Part(g, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 0.4f, 10f), new Color(0.2f, 0.2f, 0.21f), Surf.Metal, true);
            foreach (float z in new[] { -3.4f, 3.4f }) Part(g, new Vector3(0, 0.42f, z), new Vector3(1.8f, 0.7f, 2f), new Color(0.15f, 0.15f, 0.16f), Surf.Metal, true);
            foreach (float x in new[] { -1.42f, 1.42f }) Part(g, new Vector3(x, 2.15f, 0.2f), new Vector3(0.06f, 2.2f, 2.4f), c * 1.2f, Surf.Metal, false);
        }

        void BuildForklift(Transform root, Fr f)
        {
            var g = Group(root, f, "지게차");
            var yellow = new Color(0.78f, 0.6f, 0.18f);
            var dark = new Color(0.17f, 0.18f, 0.19f);
            Part(g, new Vector3(0, 0.65f, -0.45f), new Vector3(1.2f, 0.8f, 1.6f), yellow, Surf.Metal, true);
            Part(g, new Vector3(0, 1.15f, -0.3f), new Vector3(0.55f, 0.25f, 0.5f), dark, Surf.Metal, false);
            foreach (float x in new[] { -0.52f, 0.52f })
                foreach (float z in new[] { -1f, 0.25f }) Part(g, new Vector3(x, 1.55f, z), new Vector3(0.07f, 1f, 0.07f), dark, Surf.Metal, false);
            Part(g, new Vector3(0, 2.05f, -0.4f), new Vector3(1.2f, 0.08f, 1.5f), yellow * 0.9f, Surf.Metal, false);
            Part(g, new Vector3(0, 1.05f, 0.45f), new Vector3(0.9f, 1.9f, 0.12f), dark, Surf.Metal, true);
            foreach (float x in new[] { -0.28f, 0.28f }) Part(g, new Vector3(x, 0.14f, 0.9f), new Vector3(0.14f, 0.06f, 0.9f), s_Steel, Surf.Metal, false);
            foreach (float x in new[] { -0.55f, 0.55f })
                foreach (float z in new[] { -0.95f, 0.15f }) Part(g, new Vector3(x, 0.27f, z), new Vector3(0.2f, 0.54f, 0.54f), Rubber, Surf.Metal, false);
        }

        /// <summary>사냥꾼 망루: 판자로 막은 밑동은 엄폐물이 되고, 위에 지붕 얹은 발판이 있다.</summary>
        void BuildWatchTower(Transform root, Fr f)
        {
            var g = Group(root, f, "망루");
            var wood = new Color(0.44f, 0.33f, 0.23f);
            foreach (float x in new[] { -1.15f, 1.15f })
                foreach (float z in new[] { -1.15f, 1.15f }) Part(g, new Vector3(x, 2.6f, z), new Vector3(0.2f, 5.2f, 0.2f), wood * 0.85f, Surf.Wood, true);
            Part(g, new Vector3(0, 0.6f, 0), new Vector3(2.5f, 1.2f, 2.5f), wood, Surf.Wood, true);
            Part(g, new Vector3(0, 3.2f, 0), new Vector3(2.8f, 0.14f, 2.8f), wood * 1.1f, Surf.Wood, false);
            foreach (float s in new[] { -1.3f, 1.3f })
            {
                Part(g, new Vector3(s, 3.7f, 0), new Vector3(0.08f, 0.8f, 2.6f), wood * 0.95f, Surf.Wood, false);
                Part(g, new Vector3(0, 3.7f, s), new Vector3(2.6f, 0.8f, 0.08f), wood * 0.95f, Surf.Wood, false);
            }
            Part(g, new Vector3(0, 5.25f, 0), new Vector3(3f, 0.14f, 3f), new Color(0.27f, 0.32f, 0.26f), Surf.Wood, false);
            // 사다리
            foreach (float x in new[] { -0.3f, 0.3f }) Part(g, new Vector3(x, 1.7f, -1.36f), new Vector3(0.07f, 3.4f, 0.07f), wood * 1.2f, Surf.Wood, false);
            for (int k = 0; k < 8; k++) Part(g, new Vector3(0, 0.3f + k * 0.4f, -1.36f), new Vector3(0.6f, 0.06f, 0.06f), wood * 1.2f, Surf.Wood, false);
        }

        /// <summary>격리 장치: 푸른 유리통 안에 인형 그림자가 서 있다.</summary>
        void BuildCapsule(Transform root, Fr f)
        {
            var g = Group(root, f, "격리 장치");
            Part(g, new Vector3(0, 0.2f, 0), new Vector3(1.3f, 0.4f, 1.2f), s_Steel * 0.8f, Surf.Metal, true);
            Part(g, new Vector3(0, 1.2f, 0.05f), new Vector3(1f, 1.6f, 0.9f), new Color(0.36f, 0.62f, 0.64f), Surf.Plaster, true);
            // 유리 너머 인형 그림자
            Part(g, new Vector3(0, 1.62f, -0.41f), new Vector3(0.3f, 0.3f, 0.02f), new Color(0.2f, 0.34f, 0.38f), Surf.Plaster, false);
            Part(g, new Vector3(0, 0.98f, -0.41f), new Vector3(0.4f, 0.9f, 0.02f), new Color(0.2f, 0.34f, 0.38f), Surf.Plaster, false);
            foreach (float x in new[] { -0.55f, 0.55f }) Part(g, new Vector3(x, 1.2f, -0.35f), new Vector3(0.1f, 1.6f, 0.1f), s_Steel, Surf.Metal, false);
            Part(g, new Vector3(0, 2.15f, 0), new Vector3(1.3f, 0.3f, 1.2f), s_Steel * 0.8f, Surf.Metal, true);
            Part(g, new Vector3(0.4f, 2.15f, -0.61f), new Vector3(0.16f, 0.1f, 0.03f), new Color(0.85f, 0.25f, 0.2f), Surf.Plaster, false);
        }

        /// <summary>멈춰 선 화물선. 뱃머리는 동쪽(+x), 선교는 서쪽.</summary>
        void BuildShip(Transform root, Fr f)
        {
            var g = Group(root, f, "화물선");
            var hull = new Color(0.24f, 0.28f, 0.33f);
            var rust = new Color(0.5f, 0.26f, 0.18f);
            var white = new Color(0.78f, 0.77f, 0.71f);
            Part(g, new Vector3(-2.5f, 0.5f, 0), new Vector3(39f, 1f, 9.8f), rust, Surf.Metal, true);
            Part(g, new Vector3(-2.5f, 2.2f, 0), new Vector3(39f, 2.5f, 10f), hull, Surf.Metal, true);
            // 뱃머리: 모로 돌린 상자의 앞 모서리
            foreach (var (y, h, s, c) in new[] { (0.5f, 1f, 6.7f, rust), (2.35f, 2.8f, 7f, hull) })
            {
                Part(g, new Vector3(17f, y, 0), new Vector3(s, h, s), c, Surf.Metal, true, Quaternion.Euler(0, 45, 0));
            }
            Part(g, new Vector3(-2.5f, 3.47f, 0), new Vector3(38.6f, 0.06f, 9.6f), new Color(0.42f, 0.33f, 0.28f), Surf.Metal, false);
            foreach (float z in new[] { -4.9f, 4.9f }) Part(g, new Vector3(-2.5f, 3.75f, z), new Vector3(39f, 0.55f, 0.14f), white * 0.85f, Surf.Metal, false);
            // 선교와 굴뚝
            Part(g, new Vector3(-17f, 5f, 0), new Vector3(7f, 3f, 8f), white, Surf.Metal, true);
            Part(g, new Vector3(-16.6f, 7.4f, 0), new Vector3(5f, 1.9f, 9.4f), white, Surf.Metal, true);
            Part(g, new Vector3(-14.05f, 7.6f, 0), new Vector3(0.1f, 0.8f, 8.8f), new Color(0.12f, 0.17f, 0.2f), Surf.Metal, false);
            foreach (float z in new[] { -4.02f, 4.02f })
                for (int k = 0; k < 3; k++) Part(g, new Vector3(-19f + k * 2f, 5.4f, z), new Vector3(0.8f, 0.8f, 0.08f), new Color(0.12f, 0.17f, 0.2f), Surf.Metal, false);
            Part(g, new Vector3(-19.6f, 8.2f, 0), new Vector3(1.6f, 2.6f, 2f), rust, Surf.Metal, false);
            Part(g, new Vector3(-19.6f, 9f, 0), new Vector3(1.66f, 0.5f, 2.06f), white, Surf.Metal, false);
            // 갑판의 짐과 돛대
            for (int k = 0; k < 6; k++)
                foreach (float z in new[] { -2.4f })
                {
                    if (k == 3) continue;
                    Part(g, new Vector3(-10.5f + k * 3.6f, 4.8f, z), new Vector3(2.45f, 2.6f, 4.6f), PickD(s_PortCargo), Surf.Metal, true);
                    if (DC(0.6f)) Part(g, new Vector3(-10.5f + k * 3.6f, 4.8f, 2.4f), new Vector3(2.45f, 2.6f, 4.6f), PickD(s_PortCargo), Surf.Metal, true);
                }
            Part(g, new Vector3(12.6f, 6f, 0), new Vector3(0.3f, 5f, 0.3f), rust, Surf.Metal, false);
            Part(g, new Vector3(12.6f, 7.4f, 0), new Vector3(0.18f, 0.18f, 5f), rust, Surf.Metal, false);
        }

        /// <summary>부두 크레인. 팔은 바다(-z) 쪽으로 뻗는다.</summary>
        void BuildCrane(Transform root, Fr f)
        {
            var g = Group(root, f, "크레인");
            var yellow = new Color(0.8f, 0.6f, 0.17f);
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                foreach (float z in new[] { -2.5f, 2.5f })
                {
                    Part(g, new Vector3(x, 6f, z), new Vector3(0.6f, 12f, 0.6f), yellow, Surf.Metal, true);
                    Part(g, new Vector3(x, 0.3f, z), new Vector3(0.8f, 0.6f, 0.8f), new Color(0.22f, 0.22f, 0.24f), Surf.Metal, true);
                }
                Part(g, new Vector3(x, 5f, 0), new Vector3(0.35f, 0.35f, 5f), yellow * 0.9f, Surf.Metal, false);
            }
            Part(g, new Vector3(0, 12.4f, 0), new Vector3(9f, 0.9f, 6f), yellow * 0.9f, Surf.Metal, false);
            Part(g, new Vector3(0, 13.2f, -7f), new Vector3(1.2f, 0.8f, 26f), yellow, Surf.Metal, false);
            Part(g, new Vector3(2.6f, 13.7f, 1f), new Vector3(2.4f, 1.8f, 2.6f), new Color(0.6f, 0.62f, 0.6f), Surf.Metal, false);
            // 늘어뜨린 갈고리
            Part(g, new Vector3(0, 10.4f, -13f), new Vector3(0.08f, 5f, 0.08f), s_Steel * 0.6f, Surf.Metal, false);
            Part(g, new Vector3(0, 7.7f, -13f), new Vector3(0.8f, 0.6f, 0.8f), s_Rust, Surf.Metal, false);
        }

        static readonly Color s_Rust = new Color(0.5f, 0.26f, 0.18f);

        void BuildFridge(Transform root, Fr f)
        {
            var g = Group(root, f, "냉장고");
            var c = PickD(new[] { new Color(0.82f, 0.82f, 0.78f), new Color(0.6f, 0.72f, 0.7f), new Color(0.8f, 0.68f, 0.52f) });
            Part(g, new Vector3(0, 0.925f, 0.02f), new Vector3(0.8f, 1.85f, 0.64f), c, Surf.Metal, true);
            Part(g, new Vector3(0, 1.25f, -0.31f), new Vector3(0.8f, 0.02f, 0.03f), c * 0.5f, Surf.Metal, false);
            foreach (float y in new[] { 0.95f, 1.5f }) Part(g, new Vector3(0.3f, y, -0.33f), new Vector3(0.05f, 0.3f, 0.05f), s_Steel, Surf.Metal, false);
        }

        void BuildWardrobe(Transform root, Fr f)
        {
            var g = Group(root, f, "옷장");
            var wood = Vary(new Color(0.5f, 0.35f, 0.24f), 0.1f);
            Part(g, new Vector3(0, 1f, 0), new Vector3(1.56f, 2f, 0.54f), wood, Surf.Wood, true);
            Part(g, new Vector3(0, 1.97f, 0), new Vector3(1.6f, 0.08f, 0.6f), wood * 0.75f, Surf.Wood, false);
            // 어느 쪽을 벽에 붙여도 문이 보이게 양쪽에 그린다
            foreach (float z in new[] { -0.275f, 0.275f })
            {
                Part(g, new Vector3(0, 1f, z), new Vector3(0.03f, 1.8f, 0.01f), wood * 0.4f, Surf.Wood, false);
                foreach (float x in new[] { -0.1f, 0.1f }) Part(g, new Vector3(x, 1f, z), new Vector3(0.04f, 0.2f, 0.04f), s_Steel, Surf.Metal, false);
            }
        }

        void BuildBookshelf(Transform root, Fr f)
        {
            var g = Group(root, f, "책장");
            var wood = new Color(0.44f, 0.31f, 0.21f);
            foreach (float x in new[] { -0.87f, 0.87f }) Part(g, new Vector3(x, 0.95f, 0), new Vector3(0.06f, 1.9f, 0.4f), wood, Surf.Wood, false);
            foreach (float y in new[] { 0.08f, 0.66f, 1.24f, 1.87f }) Part(g, new Vector3(0, y, 0), new Vector3(1.7f, 0.06f, 0.4f), wood, Surf.Wood, false);
            Color[] cover = { new Color(0.6f, 0.26f, 0.22f), new Color(0.26f, 0.4f, 0.5f), new Color(0.7f, 0.58f, 0.32f), new Color(0.32f, 0.46f, 0.32f), new Color(0.74f, 0.7f, 0.62f) };
            // 책은 몇 권씩 묶어 한 덩이로 그린다
            foreach (float y in new[] { 0.11f, 0.69f, 1.27f })
                for (float x = -0.8f; x < 0.7f;)
                {
                    float bw = D(0.12f, 0.34f), bh = D(0.3f, 0.45f);
                    if (!DC(0.2f)) Part(g, new Vector3(x + bw * 0.5f, y + bh * 0.5f, 0), new Vector3(bw, bh, 0.3f), Vary(PickD(cover), 0.1f), Surf.Plaster, false);
                    x += bw + 0.02f;
                }
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.95f, 0);
            box.size = new Vector3(1.8f, 1.9f, 0.4f);
        }

        void BuildSwing(Transform root, Fr f)
        {
            var g = Group(root, f, "그네");
            var red = new Color(0.68f, 0.27f, 0.22f);
            Part(g, new Vector3(0, 2.25f, 0), new Vector3(3.4f, 0.1f, 0.1f), red, Surf.Metal, true);
            foreach (float x in new[] { -1.6f, 1.6f })
                foreach (float s in new[] { -1f, 1f })
                {
                    Part(g, new Vector3(x, 1.12f, s * 0.33f), new Vector3(0.09f, 2.3f, 0.09f), red, Surf.Metal, true, Quaternion.Euler(-s * 16f, 0, 0));
                }
            foreach (float x in new[] { -0.75f, 0.75f })
            {
                Part(g, new Vector3(x, 0.55f, 0), new Vector3(0.55f, 0.06f, 0.26f), s_Timber, Surf.Wood, true);
                foreach (float e in new[] { -0.24f, 0.24f }) Part(g, new Vector3(x + e, 1.4f, 0), new Vector3(0.025f, 1.7f, 0.025f), s_Steel, Surf.Metal, false);
            }
            // 걸어서 지나가지 못하게 통째로 막되, 총알은 뼈대에만 맞는다
            FootBlock(g, new Vector3(3.4f, 0.5f, 1.4f));
        }

        void BuildSlide(Transform root, Fr f)
        {
            var g = Group(root, f, "미끄럼틀");
            var blue = new Color(0.3f, 0.48f, 0.6f);
            var yellow = new Color(0.8f, 0.64f, 0.26f);
            Part(g, new Vector3(0, 1.35f, 1.3f), new Vector3(0.95f, 0.1f, 1f), blue, Surf.Metal, true);
            foreach (float x in new[] { -0.44f, 0.44f })
            {
                foreach (float z in new[] { 0.85f, 1.75f }) Part(g, new Vector3(x, 1.1f, z), new Vector3(0.08f, 2.2f, 0.08f), blue, Surf.Metal, false);
                Part(g, new Vector3(x, 1.85f, 1.3f), new Vector3(0.05f, 0.08f, 0.9f), yellow, Surf.Metal, false);
            }
            for (float y = 0.3f; y < 1.3f; y += 0.3f) Part(g, new Vector3(0, y, 1.9f), new Vector3(0.8f, 0.06f, 0.1f), yellow, Surf.Metal, false);
            Part(g, new Vector3(0, 0.76f, -0.55f), new Vector3(0.8f, 0.07f, 2.9f), yellow, Surf.Metal, true, Quaternion.Euler(-24f, 0, 0));
            FootBlock(g, new Vector3(1f, 0.5f, 4f));
        }

        void BuildBusStop(Transform root, Fr f)
        {
            var g = Group(root, f, "버스 정류장");
            var frame = new Color(0.27f, 0.36f, 0.36f);
            Part(g, new Vector3(0, 2.42f, 0), new Vector3(3.6f, 0.12f, 1.4f), frame, Surf.Metal, true);
            Part(g, new Vector3(0, 1.25f, 0.62f), new Vector3(3.5f, 1.8f, 0.06f), new Color(0.6f, 0.7f, 0.68f), Surf.Metal, true);
            foreach (float x in new[] { -1.72f, 1.72f })
                foreach (float z in new[] { -0.6f, 0.62f }) Part(g, new Vector3(x, 1.2f, z), new Vector3(0.1f, 2.4f, 0.1f), frame, Surf.Metal, true);
            Part(g, new Vector3(-0.3f, 0.47f, 0.3f), new Vector3(2.3f, 0.09f, 0.45f), s_Timber, Surf.Wood, true);
            foreach (float x in new[] { -1.2f, 0.6f }) Part(g, new Vector3(x, 0.22f, 0.3f), new Vector3(0.08f, 0.44f, 0.38f), frame, Surf.Metal, false);
            Part(g, new Vector3(1.3f, 1.35f, 0.57f), new Vector3(0.65f, 0.95f, 0.04f), new Color(0.84f, 0.8f, 0.66f), Surf.Plaster, false);
            FootBlock(g, new Vector3(3.6f, 0.5f, 1.4f));
        }

        /// <summary>발치만 막는 보이지 않는 충돌 상자 (뼈대뿐인 물건 속으로 들어가지 않게).</summary>
        static void FootBlock(Transform g, Vector3 size)
        {
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, size.y * 0.5f, 0);
            box.size = size;
        }

        void BuildRug(Fr f, float w, float d)
        {
            m_Kit.At(f.P);
            m_Kit.Shadow = false;
            var red = new Color(0.46f, 0.2f, 0.2f);
            m_Kit.Box(f.W(0, 0.108f, 0), new Vector3(w, 0.016f, d), f.R, new Color(0.7f, 0.6f, 0.42f), Surf.Plaster, 0.5f);
            m_Kit.Box(f.W(0, 0.116f, 0), new Vector3(w - 0.3f, 0.016f, d - 0.3f), f.R, red, Surf.Plaster, 0.6f);
            m_Kit.Box(f.W(0, 0.122f, 0), new Vector3(w * 0.5f, 0.016f, d * 0.45f), f.R, red * 1.35f, Surf.Plaster, 0.6f);
            m_Kit.Shadow = true;
        }

        void BuildAmbulance(Transform root, Fr f)
        {
            var g = Group(root, f, "구급차");
            var white = new Color(0.84f, 0.85f, 0.82f);
            var red = new Color(0.68f, 0.17f, 0.14f);
            Part(g, new Vector3(0, 1.4f, -0.8f), new Vector3(2.2f, 2.1f, 3.6f), white, Surf.Metal, true);          // 짐칸
            Part(g, new Vector3(0, 0.8f, 1.8f), new Vector3(2.1f, 0.9f, 1.6f), white, Surf.Metal, true);           // 앞머리
            Part(g, new Vector3(0, 1.55f, 1.35f), new Vector3(1.95f, 0.7f, 0.8f), new Color(0.12f, 0.16f, 0.19f), Surf.Metal, true); // 앞유리
            Part(g, new Vector3(0, 1.1f, -0.8f), new Vector3(2.24f, 0.28f, 3.62f), red, Surf.Metal, false);
            Part(g, new Vector3(0, 2.46f, -0.8f), new Vector3(1.3f, 0.03f, 0.4f), red, Surf.Metal, false);
            Part(g, new Vector3(0, 2.46f, -0.8f), new Vector3(0.4f, 0.03f, 1.3f), red, Surf.Metal, false);
            Part(g, new Vector3(0, 2.52f, 0.8f), new Vector3(1.4f, 0.14f, 0.25f), new Color(0.3f, 0.42f, 0.62f), Surf.Metal, false);
            foreach (float x in new[] { -0.98f, 0.98f })
                foreach (float z in new[] { -1.7f, 1.7f })
                    Part(g, new Vector3(x, 0.36f, z), new Vector3(0.28f, 0.72f, 0.72f), Rubber, Surf.Metal, false);
        }

        void BuildStatue(Transform root, Fr f)
        {
            var g = Group(root, f, "인형 추모상");
            var stone = new Color(0.62f, 0.64f, 0.61f);
            Part(g, new Vector3(0, 0.2f, 0), new Vector3(2f, 0.4f, 2f), stone * 0.8f, Surf.Rock, true);
            Part(g, new Vector3(0, 0.8f, 0), new Vector3(1.2f, 0.8f, 1.2f), stone * 0.9f, Surf.Rock, true);
            Part(g, new Vector3(0, 1.6f, 0), new Vector3(0.8f, 0.8f, 0.6f), stone, Surf.Rock, true);   // 치마
            Part(g, new Vector3(0, 2.2f, 0), new Vector3(0.45f, 0.5f, 0.32f), stone, Surf.Rock, false); // 몸
            Prim.Make(PrimitiveType.Sphere, g, new Vector3(0, 2.66f, 0), new Vector3(0.44f, 0.46f, 0.44f), stone, false, "머리");
        }

        /// <summary>상자를 놓을 바닥 높이 (건물 안은 바닥판만큼 높다).</summary>
        float CrateFloor(PlanCrate c) => Map.Plan.Indoors(c.X, c.Z, 0f) ? 0.1f : 0f;

        /// <summary>소품을 놓지 않을 자리: 나올 수 있는 모든 상자·보급고·구조 자리와 출발점.</summary>
        void KeepPlanSpots(MapPlan plan)
        {
            foreach (var c in plan.Crates) m_Keep.Add(new Vector3(c.X, c.Z, 1.4f));
            foreach (var p in plan.CacheSpots) m_Keep.Add(new Vector3(p.X, p.Z, 1.6f));
            foreach (var p in plan.RescueSpots) m_Keep.Add(new Vector3(p.X, p.Z, 1.6f));
            foreach (var s in plan.Spawns) m_Keep.Add(new Vector3(s.At.X, s.At.Z, 4f));
        }

        /// <summary>가로등은 가까운 큰길 쪽으로 고개를 숙인다.</summary>
        void PlacePlanLamps(MapPlan plan)
        {
            foreach (var (from, to) in plan.PoleLines) PoleLine(V(from), (V(to) - V(from)).normalized, from.To(to), 16f);
            foreach (var l in plan.Lamps)
            {
                var p = V(l);
                if (!Clear(p, 0.4f, Spot.Line)) continue;
                float yaw = 0f, best = float.MaxValue;
                foreach (var r in plan.Roads)
                {
                    var to = new Vector3(Mathf.Clamp(p.x, r.X0, r.X1), 0, Mathf.Clamp(p.z, r.Z0, r.Z1)) - p;
                    if (to.magnitude >= best || to.magnitude < 0.01f) continue;
                    best = to.magnitude;
                    yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                }
                // 항구는 높은 투광등
                if (LayoutAt(p) == MapLayout.Port) BuildMastLight(p, yaw);
                else BuildLamp(p, yaw);
            }
        }
    }
}
