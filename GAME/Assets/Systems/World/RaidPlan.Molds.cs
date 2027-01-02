using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 고정 지도 물건 가운데 거푸집으로 찍어 내는 것들. 같은 종류·같은 갈래는 그물을 한 번만 만들어 돌려 쓰므로
    /// 지도 전체에 수백 개를 놓아도 메모리가 거의 늘지 않는다. 낮은 물건은 소품 그물에 바로 합친다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>물건 모양을 모으는 곳: 키 큰 것은 물건 기준 좌표의 자기 그물, 낮은 것은 소품 그물.</summary>
        sealed class Mold
        {
            public PropKit Kit;
            public Fr F;
            public int V;
            /// <summary>낮은 물건이 놓인 구역 (StreetShape 가 지도에 맞는 빛깔을 고른다).</summary>
            public MapLayout Zone;
            /// <summary>참이면 멀리서 볼 간단한 모습 (탈것만 가린다).</summary>
            public bool Far;
            public readonly Dictionary<Surf, SurfMesh> Parts = new Dictionary<Surf, SurfMesh>();

            /// <summary>재질이 무엇이든 (잎은 빼고) 이 그물에 담는다. 무늬는 그 그물의 것이 옅게 비치므로 세기를 줄인다.</summary>
            public SurfMesh All;
            float Grain(float tex) => All != null ? tex * 0.3f : tex;

            SurfMesh Of(Surf s) { if (All != null && s != Surf.Leaf) return All; if (!Parts.TryGetValue(s, out var m)) Parts[s] = m = new SurfMesh(); return m; }

            /// <summary>상자: 가운데 (x, y, z), 크기 (w, h, d).</summary>
            public void B(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Metal, float rx = 0f, float ry = 0f, float rz = 0f, float tex = 0.5f)
            {
                var r = Quaternion.Euler(rx, ry, rz);
                if (Kit != null) Kit.Box(F.W(x, y, z), new Vector3(w, h, d), F.R * r, c, s, tex);
                else Of(s).Box(new Vector3(x, y, z), new Vector3(w, h, d), r, c, Grain(tex));
            }

            /// <summary>원기둥: 길이 h, 반지름 r0(아래)·r1(위).</summary>
            public void C(float x, float y, float z, float h, float r0, float r1, Color c, Surf s = Surf.Metal, float rx = 0f, float rz = 0f, int sides = 10, Color? top = null, bool bottom = true)
            {
                var r = Quaternion.Euler(rx, 0, rz);
                if (Kit != null) Kit.Cyl(F.W(x, y, z), F.R * r, h, r0, r1, sides, c, s, 0.5f, top, bottom);
                else Of(s).Cyl(new Vector3(x, y, z), r, h, r0, r1, sides, c, Grain(0.5f), top, bottom);
            }

            /// <summary>공·덩어리.</summary>
            public void S(float x, float y, float z, float w, float h, float d, Color c, Surf s = Surf.Plaster, float jitter = 0f, bool flat = false, int seed = 3)
            {
                if (Kit != null) Kit.Blob(F.W(x, y, z), new Vector3(w, h, d), F.R, c, s, 0.5f, seed, jitter, flat, c * 0.75f);
                else Of(s).Blob(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.identity, c, 0.5f, seed, jitter, flat, c * 0.75f);
            }

            /// <summary>네 귀퉁이 기둥 (반 너비 x, 반 깊이 z).</summary>
            public void Legs(float x, float z, float h, float thick, Color c, Surf s = Surf.Metal, float y = 0f)
            {
                foreach (float a in new[] { -x, x }) foreach (float b in new[] { -z, z }) B(a, y + h * 0.5f, b, thick, h, thick, c, s);
            }

            public void Wheels(float x, float r, float wide, params float[] zs)
            {
                foreach (float z in zs)
                    foreach (float a in new[] { -x, x })
                    {
                        C(a, r, z, wide, r, r, Rubber, Surf.Metal, 0, 90, 12);
                        C(a, r, z, wide + 0.03f, r * 0.5f, r * 0.5f, new Color(0.42f, 0.42f, 0.42f), Surf.Metal, 0, 90, 8);
                    }
            }
        }

        readonly Dictionary<int, List<(Surf surf, Mesh mesh)>> m_Molds = new Dictionary<int, List<(Surf, Mesh)>>();

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        /// <summary>뼈대뿐이라 발치만 막는 것 (총알은 지나간다).</summary>
        static bool Skeletal(PlanProp k) => k == PlanProp.PicketFence || k == PlanProp.WireFence || k == PlanProp.WaterTower || k == PlanProp.RadioTower || k == PlanProp.ClothesLine || k == PlanProp.JungleGym
            || k == PlanProp.Goalpost || k == PlanProp.Seesaw || k == PlanProp.BikeRack || k == PlanProp.BarbedWire || k == PlanProp.Billboard
            || k == PlanProp.Carousel || k == PlanProp.FerrisWheel || k == PlanProp.TennisNet || k == PlanProp.LiftPylon || k == PlanProp.FishRack;

        /// <summary>거푸집이 있는 물건이면 짓고 참을 돌려준다.</summary>
        bool BuildMolded(Transform root, PlanItem i, Fr f)
        {
            bool old = i.Kind == PlanProp.Machine || i.Kind == PlanProp.Tank;
            if (!old && i.Kind < PlanProp.TrafficLight) return false;
            var (w, h, d) = PlanItem.SizeOf(i.Kind);
            // 갈래는 자리로 정한다: 같은 자리는 늘 같은 모습이고 다른 난수를 건드리지 않는다
            int v = Mathf.Abs(Mathf.RoundToInt(i.X * 7f) * 31 + Mathf.RoundToInt(i.Z * 7f) * 17) % 4;
            // 이어 세운 울타리와 모래주머니, 허물어진 벽은 한 장소 안에서 빛깔이 섞이지 않게, 가장 가까운 장소로 갈래를 정한다
            if (i.Kind == PlanProp.PicketFence || i.Kind == PlanProp.Hedge || i.Kind == PlanProp.Sandbags) v = PlaceHash(i) % 4;
            if (i.Kind == PlanProp.PicketFence && (Wild(LayoutAt(f.P)) || LayoutAt(f.P) == MapLayout.Snow)) v = 2 + v % 2;   // 마을의 흰 울짱은 숲과 늪과 눈밭에 어울리지 않는다
            if (i.Kind == PlanProp.BrokenWall) v += PlaceHash(i) / 4 % 2 * 4;   // 무너진 모양(0~3)은 토막마다, 벽돌인지 돌인지(+4)는 장소마다
            var surf = i.Kind == PlanProp.BrokenWall ? s_LandSurfs[(int)YardWallForms.RuinSurf(LayoutAt(f.P))] : MoldSurf(i.Kind);
            bool cover = i.Kind == PlanProp.FuelCanopy || i.Kind == PlanProp.Gazebo || i.Kind == PlanProp.BigTop, tall = (h > 1.7f || cover) && Surfaces.Available;
            if (cover && !tall) return true;
            if (!tall)
            {
                var mold = new Mold { Kit = m_Kit, F = f, V = v, Zone = LayoutAt(f.P) };
                m_Kit.At(f.P);
                if (!PourExhibit(f, i) && !Furnish(f, i)) Shape(mold, i.Kind);
                if (Skeletal(i.Kind)) m_Kit.Solid(f.W(0, 0.25f, 0), new Vector3(w, 0.5f, d), f.R, surf);
                else m_Kit.Solid(f.W(0, h * 0.5f, 0), new Vector3(w, h, d), f.R, surf);
            }
            else
            {
                var g = Group(root, f, i.Kind.ToString());
                var hub = Hub(i.Kind);
                Transform wheel = null;
                if (hub.HasValue)
                {
                    // 도는 부분은 축에 매단 자식으로 따로 둔다 (가릴 때는 뿌리와 함께 숨는다)
                    wheel = new GameObject("도는 부분").transform;
                    wheel.SetParent(g, false);
                    wheel.localPosition = hub.Value;
                    var spin = wheel.gameObject.AddComponent<Spinner>();
                    spin.Axis = i.Kind == PlanProp.Carousel ? Vector3.up : Vector3.forward;
                    spin.Speed = i.Kind == PlanProp.Windmill ? 26f : i.Kind == PlanProp.Carousel ? 9f : 4f;
                    spin.Seed = v * 3.7f + i.X * 0.1f;
                }
                if (i.Kind == PlanProp.BrokenWall) HangRuin(g, f, v);
                else if (!Dress(g, f, i) && !Raise(g, wheel, f, i.Kind, v)) foreach (var (s, mesh) in MeshesOf(i.Kind, v))
                {
                    var go = new GameObject(s.ToString());
                    go.transform.SetParent(g, false);
                    if (LiveCloth(go, i, f, v, s)) continue;   // 깃발과 빨래는 바람에 나부낀다
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterials = DepthFirst.With(Surfaces.Painted(s));
                    mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    SwapFar(go, s, FarMold(i.Kind, v), f.P, Mathf.Max(w, d) * 0.5f);
                }
                RaidImpacts.Hang(g, i.Kind);
                LiveTrim(g, i, f, v);
                if (cover)
                {
                    // 밑으로 지나다니는 지붕: 충돌은 없고, 밑에 들어서면 주인공 둘레만 비친다
                    var turned = f.R * new Vector3(w, 0, d);
                    var over = g.gameObject.AddComponent<Roof>();
                    over.Open = true;
                    over.Area = new Bounds(f.P + Vector3.up * 1.7f, new Vector3(Mathf.Abs(turned.x), 4f, Mathf.Abs(turned.z)));
                    return true;
                }
                if (h > 4f) g.GetComponent<Occluder>().Tower();
                if (Skeletal(i.Kind)) FootBlock(g, new Vector3(w, 0.5f, d));
                else if (i.Kind == PlanProp.GiantDoll)
                {
                    // 몸의 굴곡대로 나눈다: 한 덩어리로 두르면 곁에 서기만 해도 가린 것으로 여겨 통째로 숨는다
                    foreach (var (at, size) in new[]
                    {
                        (new Vector3(-4.6f, 1.6f, 0), new Vector3(3.6f, 3.2f, 3.7f)), (new Vector3(-2f, 1.1f, 0), new Vector3(2f, 2.2f, 2.4f)), (new Vector3(-1.6f, 0.4f, 0), new Vector3(2.9f, 0.8f, 4.9f)),
                        (new Vector3(0.2f, 1.25f, 0), new Vector3(2.4f, 2.5f, 3.1f)), (new Vector3(2f, 1.6f, 0), new Vector3(1.6f, 3.2f, 4.1f)), (new Vector3(4.6f, 0.75f, 0), new Vector3(3.6f, 1.5f, 2.7f)),
                    })
                    {
                        var part = g.gameObject.AddComponent<BoxCollider>();
                        part.center = at; part.size = size;
                    }
                }
                else
                {
                    var box = g.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0, h * 0.5f, 0);
                    box.size = new Vector3(w, h, d);
                }
                if (i.Kind == PlanProp.BrokenWall)
                {
                    // 무너진 자리를 막은 널과 골판은 벽과 다른 소리가 난다
                    var zone = LayoutAt(f.P);
                    var tag = g.gameObject.AddComponent<SurfaceTag>();
                    tag.Surf = surf;
                    tag.At = p => s_LandSurfs[(int)YardWallForms.RuinAt(zone, v, p.x, p.y)];
                }
                else if (surf != Surf.Concrete) g.gameObject.AddComponent<SurfaceTag>().Surf = surf;
            }
            Placed(f.P, Mathf.Max(w, d) * 0.5f);
            return true;
        }

        /// <summary>물건에서 가장 가까운 장소 이름표의 자리로 만든 수. 같은 장소에 딸린 물건은 같은 값이 나온다.</summary>
        int PlaceHash(PlanItem i)
        {
            float best = float.MaxValue;
            int h = 0;
            foreach (var l in Map.Plan.Labels)
            {
                float dx = l.At.X - i.X, dz = l.At.Z - i.Z, d = dx * dx + dz * dz;
                if (d >= best) continue;
                best = d;
                h = Mathf.Abs(Mathf.RoundToInt(l.At.X) * 31 + Mathf.RoundToInt(l.At.Z) * 17);
            }
            return h;
        }

        /// <summary>도는 물건의 축 자리 (물건 기준). 돌지 않는 것은 없다.</summary>
        static Vector3? Hub(PlanProp k) => k == PlanProp.Windmill ? new Vector3(0, 7.6f, -2.7f) : k == PlanProp.Carousel ? Vector3.zero : k == PlanProp.FerrisWheel ? new Vector3(0, 8.2f, 0) : (Vector3?)null;

        List<(Surf surf, Mesh mesh)> MeshesOf(PlanProp kind, int v)
        {
            int key = (int)kind * 8 + v;
            if (m_Molds.TryGetValue(key, out var list)) return list;
            var mold = new Mold { V = v };
            Shape(mold, kind);
            list = new List<(Surf, Mesh)>();
            foreach (var kv in mold.Parts)
            {
                var mesh = kv.Value.Bake("거푸집 " + kind);
                mesh.UploadMeshData(true);
                m_Meshes.Add(mesh);
                list.Add((kv.Key, mesh));
            }
            return m_Molds[key] = list;
        }

        static Surf MoldSurf(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Sandbags: case PlanProp.GardenBed: case PlanProp.Sandbox: return Surf.Dirt;
                case PlanProp.HayBale: return Surf.Leaf;
                case PlanProp.StoneLantern: case PlanProp.Well: case PlanProp.Cliff: case PlanProp.GravelHeap: case PlanProp.StoneBlocks: case PlanProp.MineMouth: return Surf.Rock;
                case PlanProp.BrokenWall: return Surf.Brick;
                case PlanProp.StiltHut: case PlanProp.DeadTree: case PlanProp.GreatTree: case PlanProp.FishRack: case PlanProp.TrailSign: case PlanProp.Beehive: return Surf.Wood;
                case PlanProp.SnowPile: case PlanProp.Snowman: return Surf.Dirt;
                case PlanProp.ControlTower: case PlanProp.RadarDish: case PlanProp.Lighthouse: case PlanProp.Obelisk: return Surf.Concrete;
                case PlanProp.Windmill: case PlanProp.Carousel: return Surf.Wood;
                case PlanProp.Stall: case PlanProp.PalletStack: case PlanProp.Shed: case PlanProp.PicnicTable: case PlanProp.Scarecrow: case PlanProp.CableReel:
                case PlanProp.Piano: case PlanProp.Television: case PlanProp.SchoolDesk: case PlanProp.Billiard: case PlanProp.CashDesk: case PlanProp.SewingTable:
                case PlanProp.Crib: case PlanProp.GrandClock: case PlanProp.Workbench: case PlanProp.BunkBed: return Surf.Wood;
                case PlanProp.Toilet: case PlanProp.Sink: case PlanProp.Bathtub: case PlanProp.Mannequin: case PlanProp.GiantDoll: case PlanProp.DollPile: case PlanProp.FallenBalloon: return Surf.Plaster;
                default: return Surf.Metal;
            }
        }

        static readonly Color s_Iron = new Color(0.34f, 0.35f, 0.36f), s_Glass = new Color(0.12f, 0.17f, 0.2f), s_China = new Color(0.86f, 0.87f, 0.85f),
            s_Rusty = new Color(0.45f, 0.29f, 0.19f), s_Skin = new Color(0.92f, 0.82f, 0.76f);

        static void Shape(Mold m, PlanProp kind)
        {
            if (StreetShape(m, kind)) return;   // 길가 물건의 새 모습 (RaidStreetProps.cs)
            if (LandmarkForms.Has(kind)) { var (w, h, d) = PlanItem.SizeOf(kind); m.B(0, h * 0.5f, 0, w, h, d, s_Steel); return; }   // 질감을 못 쓸 때만 온다. 제 모습은 RaidLandmarks.cs
            Color wood = s_Timber, steel = s_Steel, iron = s_Iron;
            Color Pick(params Color[] c) => c[m.V % c.Length];
            var paint = Pick(Rgb(0.62f, 0.24f, 0.2f), Rgb(0.24f, 0.42f, 0.52f), Rgb(0.7f, 0.58f, 0.26f), Rgb(0.32f, 0.46f, 0.34f));
            switch (kind)
            {
                case PlanProp.Vending:
                    m.B(0, 0.97f, 0, 1.1f, 1.94f, 0.85f, paint);
                    m.B(-0.12f, 1.2f, -0.43f, 0.74f, 1.2f, 0.03f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    for (int r = 0; r < 4; r++) for (int k = 0; k < 4; k++)
                        if ((r * 5 + k * 3 + m.V) % 4 != 0) m.C(-0.4f + k * 0.18f, 0.76f + r * 0.29f, -0.455f, 0.18f, 0.045f, 0.045f, (r + k) % 3 == 0 ? Rgb(0.72f, 0.3f, 0.2f) : (r + k) % 3 == 1 ? Rgb(0.3f, 0.55f, 0.62f) : Rgb(0.78f, 0.68f, 0.35f), Surf.Plaster, 0, 0, 6);
                    m.B(0.39f, 1.25f, -0.44f, 0.18f, 0.5f, 0.03f, s_China);
                    m.B(-0.1f, 0.32f, -0.43f, 0.7f, 0.26f, 0.03f, Rgb(0.08f, 0.08f, 0.09f));
                    m.B(0, 1.88f, -0.435f, 1f, 0.12f, 0.03f, s_China);
                    break;
                case PlanProp.PhoneBooth:
                    m.B(0, 0.06f, 0, 1.1f, 0.12f, 1.1f, iron);
                    m.Legs(0.5f, 0.5f, 2.2f, 0.09f, paint);
                    m.B(0, 2.3f, 0, 1.16f, 0.2f, 1.16f, paint);
                    foreach (float s in new[] { -0.5f, 0.5f }) m.B(s, 1.2f, 0, 0.03f, 1.9f, 0.9f, Rgb(0.45f, 0.55f, 0.56f), Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 1.2f, 0.5f, 0.9f, 1.9f, 0.03f, Rgb(0.45f, 0.55f, 0.56f), Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 1.3f, 0.36f, 0.4f, 0.55f, 0.2f, Rgb(0.18f, 0.19f, 0.2f));
                    m.B(-0.13f, 1.35f, 0.23f, 0.08f, 0.32f, 0.08f, Rgb(0.08f, 0.08f, 0.08f));
                    break;
                case PlanProp.Bus: ShapeBus(m); break;
                case PlanProp.Truck: ShapeTruck(m); break;
                case PlanProp.Stall:
                {
                    var cloth = Pick(Rgb(0.66f, 0.26f, 0.22f), Rgb(0.28f, 0.46f, 0.5f), Rgb(0.42f, 0.5f, 0.28f), Rgb(0.72f, 0.56f, 0.26f));
                    m.Legs(1.4f, 0.8f, 2.2f, 0.08f, wood, Surf.Wood);
                    m.B(0, 0.85f, -0.2f, 2.9f, 0.08f, 1.2f, wood * 1.15f, Surf.Wood);
                    m.B(0, 0.45f, -0.75f, 2.8f, 0.75f, 0.05f, wood * 0.85f, Surf.Wood);
                    for (int k = 0; k < 6; k++) m.B(-1.3f + k * 0.52f, 2.35f, -0.1f, 0.52f, 0.05f, 2.1f, k % 2 == 0 ? cloth : s_Linen, Surf.Plaster, 12);
                    for (int k = 0; k < 3; k++)
                    {
                        m.B(-0.95f + k * 0.95f, 0.98f, -0.25f, 0.75f, 0.2f, 0.7f, wood * 0.75f, Surf.Wood);
                        for (int q = 0; q < 5; q++) m.S(-1.2f + k * 0.95f + q % 3 * 0.24f, 1.1f, -0.4f + q / 3 * 0.3f, 0.2f, 0.17f, 0.2f, k == 0 ? Rgb(0.7f, 0.28f, 0.18f) : k == 1 ? Rgb(0.45f, 0.52f, 0.24f) : Rgb(0.76f, 0.56f, 0.24f));
                    }
                    break;
                }
                case PlanProp.PipeStack:
                    for (int r = 0; r < 3; r++) for (int k = 0; k < 4 - r; k++)
                        m.C(-1.17f + k * 0.78f + r * 0.39f, 0.39f + r * 0.34f * 1.0f, 0, 6f, 0.36f, 0.36f, Pick(Rgb(0.55f, 0.55f, 0.52f), s_Rusty, Rgb(0.4f, 0.48f, 0.5f)) * (0.9f + (k + r) % 3 * 0.07f), Surf.Metal, 90, 0, 12, Rgb(0.09f, 0.09f, 0.09f));
                    foreach (float z in new[] { -2f, 2f }) foreach (float x in new[] { -1.56f, 1.56f }) m.B(x, 0.45f, z, 0.1f, 0.9f, 0.12f, wood, Surf.Wood);
                    break;
                case PlanProp.Excavator: ShapeExcavator(m); break;
                case PlanProp.Tractor: ShapeTractor(m); break;
                case PlanProp.HayBale:
                    m.C(0, 0.68f, 0, 1.5f, 0.68f, 0.68f, Rgb(0.7f, 0.58f, 0.3f), Surf.Leaf, 0, 90, 16, Rgb(0.6f, 0.48f, 0.24f));
                    foreach (float x in new[] { -0.45f, 0f, 0.45f }) m.C(x, 0.68f, 0, 0.04f, 0.695f, 0.695f, Rgb(0.5f, 0.4f, 0.2f), Surf.Plaster, 0, 90, 16);
                    break;
                case PlanProp.Shed:
                {
                    var wall = Pick(Rgb(0.5f, 0.38f, 0.27f), Rgb(0.42f, 0.5f, 0.46f), Rgb(0.58f, 0.52f, 0.42f), Rgb(0.45f, 0.28f, 0.22f));
                    m.B(0, 1.05f, 0, 2.4f, 2f, 2f, wall, Surf.Wood, tex: 1f);
                    m.B(0, 2.2f, -0.56f, 2.6f, 0.08f, 1.25f, Rgb(0.32f, 0.3f, 0.3f), Surf.Metal, -18); m.B(0, 2.2f, 0.56f, 2.6f, 0.08f, 1.25f, Rgb(0.32f, 0.3f, 0.3f), Surf.Metal, 18);
                    m.B(-0.4f, 0.98f, -1.02f, 0.85f, 1.8f, 0.05f, wall * 0.75f, Surf.Wood); m.B(-0.1f, 1f, -1.06f, 0.05f, 0.16f, 0.05f, steel);
                    m.B(0.65f, 1.35f, -1.02f, 0.6f, 0.5f, 0.05f, s_Glass); m.B(0.65f, 1.35f, -1.04f, 0.05f, 0.5f, 0.05f, s_China);
                    break;
                }
                case PlanProp.ClothesLine:
                    foreach (float x in new[] { -1.9f, 1.9f }) { m.C(x, 0.95f, 0, 1.9f, 0.05f, 0.05f, wood, Surf.Wood, 0, 0, 7); m.B(x, 1.82f, 0, 0.06f, 0.06f, 0.5f, wood, Surf.Wood); }
                    m.B(0, 1.82f, 0, 3.8f, 0.015f, 0.015f, s_China);
                    m.B(-1.1f, 1.3f, 0, 1.1f, 1f, 0.03f, s_Linen, Surf.Plaster, 3);
                    m.B(0.05f, 1.5f, 0, 0.6f, 0.6f, 0.03f, Pick(Rgb(0.62f, 0.36f, 0.38f), Rgb(0.36f, 0.48f, 0.6f), Rgb(0.66f, 0.58f, 0.36f)), Surf.Plaster, -4);
                    m.B(0.8f, 1.42f, 0, 0.5f, 0.78f, 0.03f, Rgb(0.42f, 0.5f, 0.42f), Surf.Plaster, 2);
                    m.B(1.4f, 1.62f, 0, 0.3f, 0.38f, 0.03f, s_Linen, Surf.Plaster);
                    break;
                case PlanProp.GardenBed:
                {
                    foreach (float z in new[] { -0.66f, 0.66f }) m.B(0, 0.14f, z, 3f, 0.28f, 0.08f, wood, Surf.Wood);
                    foreach (float x in new[] { -1.46f, 1.46f }) m.B(x, 0.14f, 0, 0.08f, 0.28f, 1.4f, wood, Surf.Wood);
                    m.B(0, 0.12f, 0, 2.85f, 0.22f, 1.26f, Rgb(0.26f, 0.19f, 0.13f), Surf.Dirt, tex: 1f);
                    var leaf = Pick(Rgb(0.3f, 0.46f, 0.2f), Rgb(0.38f, 0.44f, 0.22f), Rgb(0.24f, 0.4f, 0.24f), Rgb(0.5f, 0.44f, 0.22f));
                    for (int k = 0; k < 6; k++)
                        foreach (float z in new[] { -0.35f, 0.32f })
                        {
                            if ((k * 3 + m.V + (z > 0 ? 1 : 0)) % 5 == 0) continue;
                            m.S(-1.2f + k * 0.48f, 0.34f, z, 0.36f, 0.28f, 0.34f, leaf * (0.9f + k % 3 * 0.1f), Surf.Leaf, 0.25f, true, k);
                            if (m.V == 0) m.S(-1.12f + k * 0.48f, 0.42f, z - 0.08f, 0.1f, 0.1f, 0.1f, Rgb(0.74f, 0.22f, 0.16f));
                        }
                    break;
                }
                case PlanProp.Sandbox:
                    foreach (float s in new[] { -1.42f, 1.42f }) { m.B(0, 0.16f, s, 3f, 0.32f, 0.16f, paint, Surf.Wood); m.B(s, 0.16f, 0, 0.16f, 0.32f, 2.7f, paint, Surf.Wood); }
                    m.B(0, 0.1f, 0, 2.7f, 0.18f, 2.7f, Rgb(0.72f, 0.62f, 0.44f), Surf.Dirt, tex: 1f);
                    m.S(0.5f, 0.2f, 0.4f, 1f, 0.34f, 0.8f, Rgb(0.74f, 0.64f, 0.46f), Surf.Dirt); m.C(-0.6f, 0.3f, -0.4f, 0.24f, 0.12f, 0.16f, Rgb(0.65f, 0.25f, 0.2f), Surf.Plaster);
                    m.B(-0.2f, 0.22f, -0.7f, 0.1f, 0.03f, 0.4f, Rgb(0.3f, 0.5f, 0.6f), Surf.Plaster, 0, 30);
                    break;
                case PlanProp.Seesaw:
                    m.C(0, 0.25f, 0, 0.44f, 0.12f, 0.12f, iron, Surf.Metal, 90); foreach (float z in new[] { -0.2f, 0.2f }) m.B(0, 0.22f, z, 0.4f, 0.44f, 0.06f, iron);
                    m.B(0, 0.5f, 0, 3.2f, 0.07f, 0.32f, paint, Surf.Wood, 0, 0, 13);
                    foreach (float x in new[] { -1f, 1f }) m.B(x, 0.68f + x * 0.23f, 0, 0.05f, 0.3f, 0.34f, steel, Surf.Metal);
                    break;
                case PlanProp.Goalpost:
                    foreach (float x in new[] { -2.4f, 2.4f }) { m.C(x, 1.1f, -0.65f, 2.2f, 0.06f, 0.06f, s_China, Surf.Metal, 0, 0, 8); m.B(x, 1.1f, 0.05f, 0.05f, 2.5f, 0.05f, s_China, Surf.Metal, -33); m.B(x, 0.03f, 0.05f, 0.05f, 0.05f, 1.4f, s_China); }
                    m.B(0, 2.17f, -0.65f, 4.9f, 0.11f, 0.11f, s_China);
                    for (int k = 0; k < 13; k++) m.B(-2.4f + k * 0.4f, 1.1f, 0.05f, 0.015f, 2.5f, 0.015f, Rgb(0.72f, 0.72f, 0.7f), Surf.Plaster, -33);
                    for (int k = 1; k < 6; k++) m.B(0, k * 0.37f, 0.75f - k * 0.24f, 4.8f, 0.015f, 0.015f, Rgb(0.72f, 0.72f, 0.7f), Surf.Plaster);
                    break;
                case PlanProp.Hoop:
                    m.C(0, 1.6f, 0, 3.2f, 0.08f, 0.07f, iron); m.B(0, 3.15f, -0.4f, 0.09f, 0.09f, 0.9f, iron, Surf.Metal, -8);
                    m.B(0, 3.35f, -0.85f, 1.7f, 1.05f, 0.06f, s_China, Surf.Plaster); m.B(0, 3.2f, -0.89f, 0.55f, 0.42f, 0.02f, Rgb(0.66f, 0.24f, 0.18f), Surf.Plaster); m.B(0, 3.2f, -0.9f, 0.45f, 0.32f, 0.02f, s_China, Surf.Plaster);
                    for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; m.B(Mathf.Cos(a) * 0.24f, 2.98f, -1.15f + Mathf.Sin(a) * 0.24f, 0.2f, 0.035f, 0.035f, Rgb(0.72f, 0.32f, 0.16f), Surf.Metal, 0, 90 - k * 45); }
                    break;
                case PlanProp.PicnicTable:
                    for (int k = 0; k < 4; k++) m.B(0, 0.76f, -0.33f + k * 0.22f, 2f, 0.06f, 0.2f, wood * (1f + k % 2 * 0.12f), Surf.Wood);
                    foreach (float z in new[] { -0.75f, 0.75f }) m.B(0, 0.45f, z, 2f, 0.06f, 0.28f, wood * 1.05f, Surf.Wood);
                    foreach (float x in new[] { -0.7f, 0.7f }) { m.B(x, 0.42f, 0, 0.09f, 0.09f, 1.7f, wood * 0.8f, Surf.Wood); foreach (float s in new[] { -1f, 1f }) m.B(x, 0.38f, s * 0.42f, 0.09f, 0.86f, 0.09f, wood * 0.8f, Surf.Wood, s * -28); }
                    if (m.V % 2 == 0) { m.C(0.3f, 0.87f, 0.1f, 0.16f, 0.05f, 0.05f, Rgb(0.4f, 0.55f, 0.45f), Surf.Plaster); m.B(-0.4f, 0.8f, -0.1f, 0.34f, 0.02f, 0.26f, s_Linen, Surf.Plaster, 0, 25); }
                    break;
                case PlanProp.Well:
                    m.C(0, 0.4f, 0, 0.8f, 0.88f, 0.84f, Rgb(0.5f, 0.5f, 0.47f), Surf.Rock, 0, 0, 14, Rgb(0.42f, 0.42f, 0.4f)); m.C(0, 0.79f, 0, 0.06f, 0.62f, 0.62f, Rgb(0.05f, 0.08f, 0.1f), Surf.Plaster, 0, 0, 14);
                    foreach (float x in new[] { -0.8f, 0.8f }) m.B(x, 1.2f, 0, 0.13f, 1.7f, 0.13f, wood, Surf.Wood);
                    m.C(0, 1.65f, 0, 1.6f, 0.08f, 0.08f, wood * 0.8f, Surf.Wood, 0, 90, 8); m.C(0.1f, 1.3f, 0, 0.6f, 0.015f, 0.015f, Rgb(0.6f, 0.52f, 0.36f), Surf.Plaster, 0, 0, 5); m.C(0.1f, 0.96f, 0, 0.3f, 0.13f, 0.16f, wood * 1.1f, Surf.Wood);
                    m.B(0, 2.17f, -0.42f, 2.1f, 0.07f, 1f, Rgb(0.4f, 0.26f, 0.2f), Surf.Wood, -30); m.B(0, 2.17f, 0.42f, 2.1f, 0.07f, 1f, Rgb(0.4f, 0.26f, 0.2f), Surf.Wood, 30);
                    break;
                case PlanProp.Scarecrow:
                    m.C(0, 0.9f, 0, 1.8f, 0.04f, 0.04f, wood, Surf.Wood, 0, 0, 6); m.B(0, 1.35f, 0, 1.6f, 0.07f, 0.07f, wood, Surf.Wood, 0, 0, 4);
                    m.B(0, 1.15f, 0, 0.55f, 0.7f, 0.3f, paint, Surf.Plaster); foreach (float x in new[] { -0.5f, 0.5f }) m.B(x, 1.35f, 0, 0.6f, 0.2f, 0.2f, paint * 0.9f, Surf.Plaster, 0, 0, 4);
                    m.S(0, 1.72f, 0, 0.36f, 0.4f, 0.36f, Rgb(0.76f, 0.66f, 0.44f)); m.C(0, 1.88f, 0, 0.03f, 0.36f, 0.36f, Rgb(0.6f, 0.48f, 0.24f), Surf.Leaf, 6); m.C(0, 2f, 0, 0.24f, 0.18f, 0.13f, Rgb(0.6f, 0.48f, 0.24f), Surf.Leaf, 6);
                    break;
                case PlanProp.BikeRack:
                    for (int k = 0; k < 3; k++)
                    {
                        float x = -0.75f + k * 0.75f;
                        m.B(x, 0.35f, 0.75f, 0.05f, 0.7f, 0.05f, steel); m.B(x + 0.12f, 0.35f, 0.75f, 0.05f, 0.7f, 0.05f, steel);
                        if (k == (m.V + 1) % 4) continue;
                        var c = k == 0 ? paint : k == 1 ? Rgb(0.25f, 0.3f, 0.36f) : Rgb(0.7f, 0.68f, 0.62f);
                        float bx = x - 0.12f;
                        foreach (float z in new[] { -0.52f, 0.52f }) { m.C(bx, 0.33f, z, 0.05f, 0.33f, 0.33f, Rubber, Surf.Metal, 0, 90, 14); m.C(bx, 0.33f, z, 0.056f, 0.27f, 0.27f, Rgb(0.4f, 0.4f, 0.4f), Surf.Metal, 0, 90, 14); }
                        m.B(bx, 0.68f, 0, 0.05f, 0.05f, 0.7f, c); m.B(bx, 0.5f, 0.17f, 0.05f, 0.05f, 0.6f, c, Surf.Metal, 40); m.B(bx, 0.5f, -0.35f, 0.05f, 0.5f, 0.05f, c, Surf.Metal, 25); m.B(bx, 0.56f, 0.2f, 0.05f, 0.55f, 0.05f, c, Surf.Metal, -20);
                        m.B(bx, 0.86f, -0.34f, 0.14f, 0.06f, 0.26f, Rgb(0.12f, 0.1f, 0.1f)); m.B(bx, 0.92f, 0.4f, 0.5f, 0.04f, 0.04f, iron);
                    }
                    m.B(0, 0.04f, 0.75f, 2.2f, 0.06f, 0.1f, steel);
                    break;
                case PlanProp.StoneLantern:
                {
                    var st = Rgb(0.56f, 0.57f, 0.53f);
                    m.C(0, 0.1f, 0, 0.2f, 0.4f, 0.34f, st, Surf.Rock, 0, 0, 6); m.C(0, 0.55f, 0, 0.75f, 0.14f, 0.12f, st, Surf.Rock); m.C(0, 0.98f, 0, 0.14f, 0.2f, 0.34f, st, Surf.Rock, 0, 0, 6);
                    m.B(0, 1.2f, 0, 0.3f, 0.32f, 0.3f, Rgb(0.7f, 0.56f, 0.32f), Surf.Plaster); m.Legs(0.17f, 0.17f, 0.32f, 0.07f, st, Surf.Rock, 1.04f);
                    m.C(0, 1.45f, 0, 0.24f, 0.46f, 0.1f, st, Surf.Rock, 0, 0, 6); m.S(0, 1.62f, 0, 0.14f, 0.18f, 0.14f, st, Surf.Rock);
                    break;
                }
                case PlanProp.Flagpole:
                    m.C(0, 0.12f, 0, 0.24f, 0.4f, 0.34f, Rgb(0.55f, 0.55f, 0.52f), Surf.Concrete); m.C(0, 4f, 0, 7.8f, 0.06f, 0.035f, steel, Surf.Metal, 0, 0, 8); m.S(0, 7.95f, 0, 0.18f, 0.18f, 0.18f, Rgb(0.75f, 0.62f, 0.3f), Surf.Metal);
                    m.B(0.62f, 7.2f, 0, 1.2f, 0.8f, 0.03f, paint, Surf.Plaster, 0, 12, -7); m.B(0.55f, 7.22f, -0.02f, 0.4f, 0.3f, 0.05f, s_China, Surf.Plaster, 0, 12, -7);
                    break;


                // ── 집 안 ──
                case PlanProp.Piano:
                {
                    var c = Pick(Rgb(0.13f, 0.11f, 0.11f), Rgb(0.34f, 0.2f, 0.13f));
                    m.B(0, 0.65f, 0.16f, 1.6f, 1.24f, 0.36f, c, Surf.Wood); m.B(0, 1.28f, 0.14f, 1.64f, 0.05f, 0.44f, c * 1.2f, Surf.Wood); m.B(0, 0.68f, -0.16f, 1.56f, 0.12f, 0.34f, c, Surf.Wood);
                    m.B(0, 0.75f, -0.18f, 1.36f, 0.02f, 0.2f, s_China, Surf.Plaster, tex: 0f); for (int k = 0; k < 14; k++) if (k % 7 != 2 && k % 7 != 6) m.B(-0.6f + k * 0.092f, 0.765f, -0.13f, 0.035f, 0.02f, 0.11f, Rgb(0.05f, 0.05f, 0.05f), Surf.Plaster, tex: 0f);
                    foreach (float x in new[] { -0.72f, 0.72f }) m.B(x, 0.32f, -0.24f, 0.09f, 0.64f, 0.09f, c, Surf.Wood); m.B(0, 1f, -0.04f, 0.5f, 0.3f, 0.02f, s_Linen, Surf.Plaster, -12);
                    break;
                }
                case PlanProp.Billiard:
                    m.B(0, 0.62f, 0, 1.4f, 0.3f, 2.7f, wood * 0.8f, Surf.Wood); m.Legs(0.6f, 1.2f, 0.6f, 0.16f, wood * 0.7f, Surf.Wood); m.B(0, 0.8f, 0, 1.36f, 0.05f, 2.62f, Rgb(0.16f, 0.4f, 0.28f), Surf.Plaster);
                    foreach (float x in new[] { -0.74f, 0.74f }) m.B(x, 0.83f, 0, 0.13f, 0.12f, 2.9f, wood, Surf.Wood); foreach (float z in new[] { -1.39f, 1.39f }) m.B(0, 0.83f, z, 1.4f, 0.12f, 0.13f, wood, Surf.Wood);
                    for (int k = 0; k < 6; k++) m.S((k * 37 % 100 - 50) * 0.011f, 0.86f, (k * 53 % 100 - 50) * 0.022f, 0.07f, 0.07f, 0.07f, k == 0 ? s_China : k % 3 == 0 ? Rgb(0.7f, 0.2f, 0.15f) : k % 3 == 1 ? Rgb(0.78f, 0.62f, 0.2f) : Rgb(0.2f, 0.3f, 0.6f));
                    m.C(0.2f, 0.87f, 0.2f, 1.4f, 0.012f, 0.018f, wood * 1.6f, Surf.Wood, 86, 0, 5);
                    break;
                case PlanProp.Arcade:
                    m.B(0, 0.5f, 0.05f, 0.76f, 1f, 0.75f, paint, Surf.Wood); m.B(0, 1.35f, 0.18f, 0.76f, 0.9f, 0.5f, paint, Surf.Wood); m.B(0, 1.02f, -0.2f, 0.74f, 0.08f, 0.46f, Rgb(0.12f, 0.12f, 0.14f), Surf.Metal, -10);
                    m.B(0, 1.34f, -0.09f, 0.6f, 0.5f, 0.03f, Rgb(0.18f, 0.32f, 0.4f), Surf.Metal, -10, 0, 0, 0f); m.B(0, 1.7f, -0.1f, 0.74f, 0.18f, 0.06f, Rgb(0.85f, 0.74f, 0.4f), Surf.Plaster, tex: 0f);
                    m.C(-0.2f, 1.13f, -0.24f, 0.14f, 0.015f, 0.015f, iron, Surf.Metal, 0, 0, 5); m.S(-0.2f, 1.21f, -0.24f, 0.07f, 0.07f, 0.07f, Rgb(0.7f, 0.15f, 0.12f)); foreach (float x in new[] { 0.08f, 0.2f }) m.C(x, 1.08f, -0.26f, 0.03f, 0.035f, 0.035f, Rgb(0.8f, 0.7f, 0.2f), Surf.Plaster, 0, 0, 7);
                    break;
                case PlanProp.Mannequin:
                    m.C(0, 0.04f, 0, 0.08f, 0.27f, 0.25f, iron, Surf.Metal, 0, 0, 12); m.C(0, 0.5f, 0, 0.9f, 0.03f, 0.03f, steel, Surf.Metal, 0, 0, 6);
                    m.C(0, 0.8f, 0, 0.5f, 0.27f, 0.14f, paint, Surf.Plaster, 0, 0, 12); m.C(0, 1.17f, 0, 0.36f, 0.13f, 0.17f, m.V % 2 == 0 ? paint : s_Skin, Surf.Plaster, 0, 0, 10);
                    m.C(0, 1.42f, 0, 0.14f, 0.05f, 0.05f, s_Skin, Surf.Plaster, 0, 0, 8); m.S(0, 1.6f, 0, 0.24f, 0.28f, 0.25f, s_Skin); foreach (float x in new[] { -0.21f, 0.21f }) m.C(x, 1.12f, 0, 0.45f, 0.04f, 0.045f, s_Skin, Surf.Plaster, 0, x > 0 ? 12 : -12, 7);
                    break;
                case PlanProp.SewingTable:
                    m.B(0, 0.74f, 0, 1.4f, 0.06f, 0.7f, wood * 1.15f, Surf.Wood); foreach (float x in new[] { -0.6f, 0.6f }) { m.B(x, 0.36f, 0, 0.05f, 0.72f, 0.6f, iron); } m.C(0, 0.3f, 0.1f, 0.05f, 0.24f, 0.24f, iron, Surf.Metal, 0, 90, 14);
                    m.B(0.1f, 0.8f, 0, 0.5f, 0.06f, 0.22f, Rgb(0.1f, 0.1f, 0.11f)); m.B(0.3f, 0.94f, 0, 0.12f, 0.26f, 0.16f, Rgb(0.1f, 0.1f, 0.11f)); m.B(0.1f, 1.04f, 0, 0.5f, 0.1f, 0.14f, Rgb(0.1f, 0.1f, 0.11f)); m.C(-0.1f, 0.92f, 0, 0.2f, 0.025f, 0.02f, steel, Surf.Metal, 0, 0, 6);
                    m.B(-0.35f, 0.79f, -0.05f, 0.5f, 0.04f, 0.45f, paint, Surf.Plaster, 0, 12);
                    break;
                case PlanProp.Crib:
                    m.B(0, 0.45f, 0, 1.2f, 0.16f, 0.7f, s_Linen, Surf.Plaster); m.Legs(0.62f, 0.37f, 1.05f, 0.06f, s_China, Surf.Wood);
                    foreach (float z in new[] { -0.37f, 0.37f }) { m.B(0, 0.95f, z, 1.24f, 0.05f, 0.05f, s_China, Surf.Wood); m.B(0, 0.36f, z, 1.24f, 0.05f, 0.05f, s_China, Surf.Wood); for (int k = 0; k < 7; k++) m.B(-0.48f + k * 0.16f, 0.65f, z, 0.03f, 0.58f, 0.03f, s_China, Surf.Wood); }
                    foreach (float x in new[] { -0.62f, 0.62f }) m.B(x, 0.65f, 0, 0.04f, 0.62f, 0.7f, s_China * 0.95f, Surf.Wood); m.B(0.1f, 0.55f, 0, 0.8f, 0.05f, 0.64f, paint, Surf.Plaster); m.S(-0.42f, 0.6f, 0, 0.2f, 0.18f, 0.2f, s_Skin);
                    break;
                case PlanProp.Aquarium:
                    m.B(0, 0.4f, 0, 1.6f, 0.8f, 0.5f, wood * 0.8f, Surf.Wood); m.B(0, 1.12f, 0, 1.5f, 0.62f, 0.44f, Rgb(0.2f, 0.46f, 0.5f), Surf.Plaster, tex: 0f); m.B(0, 1.45f, 0, 1.56f, 0.07f, 0.5f, iron); m.B(0, 0.83f, 0, 1.56f, 0.06f, 0.5f, iron);
                    for (int k = 0; k < 4; k++) foreach (float z in new[] { -0.226f, 0.226f }) m.B(-0.5f + k * 0.32f, 1f + k * 11 % 4 * 0.09f, z, 0.12f, 0.06f, 0.01f, k % 2 == 0 ? Rgb(0.85f, 0.5f, 0.2f) : Rgb(0.8f, 0.8f, 0.7f), Surf.Plaster, tex: 0f);
                    break;
                case PlanProp.GrandClock:
                    m.B(0, 0.2f, 0, 0.6f, 0.4f, 0.38f, wood * 0.75f, Surf.Wood); m.B(0, 0.95f, 0, 0.44f, 1.1f, 0.3f, wood * 0.8f, Surf.Wood); m.B(0, 1.75f, 0, 0.58f, 0.6f, 0.36f, wood * 0.75f, Surf.Wood); m.B(0, 2.08f, 0, 0.62f, 0.06f, 0.4f, wood, Surf.Wood);
                    m.C(0, 1.76f, -0.19f, 0.02f, 0.2f, 0.2f, s_China, Surf.Plaster, 90, 0, 16); m.B(0, 1.82f, -0.21f, 0.02f, 0.14f, 0.01f, Rgb(0.05f, 0.05f, 0.05f)); m.B(0.04f, 1.76f, -0.21f, 0.1f, 0.02f, 0.01f, Rgb(0.05f, 0.05f, 0.05f));
                    m.B(0, 0.95f, -0.155f, 0.28f, 0.9f, 0.01f, s_Glass); m.C(0, 0.75f, -0.165f, 0.01f, 0.08f, 0.08f, Rgb(0.78f, 0.62f, 0.28f), Surf.Metal, 90, 0, 10);
                    break;
                // ── 비행장과 눈밭 ──
                case PlanProp.Airliner: ShapeAirliner(m); break;
                case PlanProp.PlaneWreck: ShapePlaneWreck(m); break;
                case PlanProp.PlaneTail: ShapePlaneTail(m); break;
                case PlanProp.SmallPlane: ShapeSmallPlane(m); break;
                case PlanProp.Helicopter: ShapeHelicopter(m); break;
                case PlanProp.LuggageCart:
                {
                    m.Wheels(0.6f, 0.2f, 0.12f, -1f, 1f); m.B(0, 0.42f, 0, 1.4f, 0.1f, 2.8f, steel); foreach (float z in new[] { -1.36f, 1.36f }) m.B(0, 0.85f, z, 1.4f, 0.8f, 0.05f, steel * 0.85f);
                    var bags = new[] { Rgb(0.45f, 0.2f, 0.17f), Rgb(0.2f, 0.3f, 0.4f), Rgb(0.36f, 0.27f, 0.18f), Rgb(0.24f, 0.24f, 0.25f), Rgb(0.55f, 0.5f, 0.36f) };
                    for (int k = 0; k < 7; k++) m.B((k % 2 * 2 - 1) * 0.3f, 0.66f + k / 4 * 0.36f, -0.95f + k % 4 * 0.62f, 0.52f, 0.34f, 0.5f, bags[(k + m.V) % 5], Surf.Plaster, 0, k * 13 % 20 - 10);
                    break;
                }
                case PlanProp.SnowPlow: ShapeSnowPlow(m); break;
                case PlanProp.Snowmobile: ShapeSnowmobile(m); break;
                case PlanProp.SnowPile:
                    m.S(0, 0.05f, 0, 2.7f, 1.7f, 1.9f, s_Snow * 0.96f, Surf.Plaster, 0.16f, false, 5 + m.V); m.S(-0.7f, 0.05f, 0.25f, 1.6f, 1.2f, 1.4f, s_Snow, Surf.Plaster, 0.18f, false, 11 + m.V); m.S(0.8f, 0.02f, -0.2f, 1.5f, 0.9f, 1.3f, s_Snow * 0.93f, Surf.Plaster, 0.18f, false, 23 + m.V);
                    break;
                case PlanProp.Snowman:
                {
                    m.S(0, 0.36f, 0, 0.9f, 0.8f, 0.9f, s_Snow, Surf.Plaster, 0.04f, false, 3); m.S(0, 0.95f, 0, 0.64f, 0.6f, 0.64f, s_Snow, Surf.Plaster, 0.03f, false, 4); m.S(0, 1.38f, 0, 0.44f, 0.42f, 0.44f, s_Snow, Surf.Plaster, 0.02f, false, 5);
                    foreach (float x in new[] { -0.08f, 0.08f }) m.S(x, 1.43f, -0.2f, 0.05f, 0.05f, 0.04f, Rgb(0.06f, 0.06f, 0.06f)); m.C(0, 1.37f, -0.3f, 0.22f, 0.035f, 0.005f, Rgb(0.85f, 0.45f, 0.14f), Surf.Plaster, -90, 0, 6);
                    m.C(0, 1.18f, 0, 0.1f, 0.25f, 0.23f, paint, Surf.Plaster, 0, 0, 12); m.B(0.14f, 1.02f, -0.27f, 0.1f, 0.34f, 0.05f, paint, Surf.Plaster, 8); foreach (float x in new[] { -1f, 1f }) m.B(x * 0.5f, 1.08f, 0, 0.55f, 0.035f, 0.035f, wood * 0.7f, Surf.Bark, 0, 0, x * 24f);
                    if (m.V % 2 == 0) { m.C(0, 1.57f, 0, 0.04f, 0.26f, 0.26f, Rgb(0.12f, 0.12f, 0.13f), Surf.Plaster, 0, 0, 12); m.C(0, 1.7f, 0, 0.24f, 0.17f, 0.17f, Rgb(0.12f, 0.12f, 0.13f), Surf.Plaster, 0, 0, 12); }
                    break;
                }

                // ── 큰 지형지물 ──
                case PlanProp.TennisNet:
                    foreach (float x in new[] { -5.45f, 5.45f }) m.C(x, 0.54f, 0, 1.08f, 0.05f, 0.05f, iron);
                    m.B(0, 1f, 0, 10.9f, 0.07f, 0.03f, s_China, Surf.Plaster); for (int k = 0; k < 7; k++) m.B(0, 0.15f + k * 0.12f, 0, 10.9f, 0.012f, 0.012f, iron); for (int k = 0; k < 55; k++) m.B(-5.4f + k * 0.2f, 0.52f, 0, 0.012f, 0.9f, 0.012f, iron);
                    break;
                case PlanProp.Locomotive: ShapeLocomotive(m); break;
                case PlanProp.Cliff: Crag(m); break;
                case PlanProp.CanopyPost:
                {
                    m.C(0, 1.75f, 0, 3.5f, 0.15f, 0.13f, Rgb(0.72f, 0.7f, 0.64f), Surf.Metal, 0, 0, 10); m.C(0, 0.18f, 0, 0.36f, 0.26f, 0.22f, Rgb(0.55f, 0.54f, 0.5f), Surf.Concrete, 0, 0, 10); m.B(0, 3.42f, 0, 0.5f, 0.12f, 0.5f, Rgb(0.6f, 0.58f, 0.53f));
                    break;
                }
                case PlanProp.FuelPump:
                {
                    var body = Pick(Rgb(0.72f, 0.24f, 0.2f), Rgb(0.2f, 0.42f, 0.62f), Rgb(0.24f, 0.5f, 0.34f), Rgb(0.8f, 0.55f, 0.18f));
                    m.B(0, 0.08f, 0, 1.3f, 0.16f, 0.7f, Rgb(0.6f, 0.59f, 0.54f), Surf.Concrete); m.B(0, 0.8f, 0, 0.8f, 1.3f, 0.46f, Rgb(0.74f, 0.73f, 0.68f)); m.B(0, 0.5f, 0, 0.83f, 0.6f, 0.48f, body); m.B(0, 1.54f, 0, 0.86f, 0.2f, 0.5f, body);
                    foreach (float z in new[] { -0.24f, 0.24f }) { m.B(0, 1.18f, z, 0.56f, 0.34f, 0.03f, Rgb(0.1f, 0.13f, 0.13f)); m.B(0, 1.24f, z * 1.06f, 0.4f, 0.08f, 0.02f, Rgb(0.5f, 0.62f, 0.45f)); }
                    foreach (float x in new[] { -0.48f, 0.48f }) { m.B(x, 1f, 0, 0.12f, 0.3f, 0.16f, Rgb(0.13f, 0.13f, 0.14f)); m.C(x * 1.08f, 0.62f, 0.05f, 0.7f, 0.03f, 0.03f, Rgb(0.1f, 0.1f, 0.1f), Surf.Plaster, 8, 0, 6); }
                    break;
                }
                case PlanProp.Bleachers:
                {
                    var seat = Pick(Rgb(0.6f, 0.45f, 0.28f), Rgb(0.3f, 0.45f, 0.58f), Rgb(0.58f, 0.32f, 0.26f)); var beam = Rgb(0.42f, 0.43f, 0.43f);
                    for (int k = 0; k < 4; k++)
                    {
                        float y = 0.36f + k * 0.34f, z = -1.05f + k * 0.68f;
                        if ((k + m.V) % 5 != 4) m.B(0, y, z, 7.9f, 0.07f, 0.36f, seat * (0.9f + k * 0.04f), Surf.Wood); m.B(0, y - 0.22f, z + 0.32f, 7.9f, 0.05f, 0.28f, seat * 0.72f, Surf.Wood);
                        foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) m.B(x, y * 0.5f, z, 0.08f, y, 0.08f, beam);
                    }
                    foreach (float x in new[] { -3.6f, -1.2f, 1.2f, 3.6f }) m.B(x, 0.75f, 0f, 0.07f, 0.09f, 2.75f, beam, Surf.Metal, -26.5f);
                    break;
                }
                case PlanProp.FireTruck: ShapeFireTruck(m); break;
                case PlanProp.TrailSign:
                {
                    // 돌무더기에 박은 기둥과 화살 모양 널 둘: 위의 것은 오솔길 쪽, 아래 것은 큰길 쪽을 가리킨다
                    var log = Pick(Rgb(0.42f, 0.33f, 0.24f), Rgb(0.38f, 0.33f, 0.28f), Rgb(0.46f, 0.36f, 0.25f)); var board = log * 1.3f;
                    m.C(0, 1.1f, 0, 2.2f, 0.08f, 0.07f, log, Surf.Wood, m.V % 3 - 1, 0, 7);
                    for (int k = 0; k < 5; k++) { float a = k * 1.26f; m.S(Mathf.Cos(a) * 0.2f, 0.06f, Mathf.Sin(a) * 0.2f, 0.24f, 0.2f, 0.22f, Rgb(0.48f, 0.47f, 0.44f), Surf.Rock, 0.2f, true, m.V + k); }
                    m.B(0.07f, 1.82f, 0.3f, 0.05f, 0.24f, 0.9f, board, Surf.Wood, 0, 4); m.B(0.09f, 1.82f, 0.82f, 0.05f, 0.17f, 0.17f, board, Surf.Wood, 45, 4);
                    m.B(-0.07f, 1.5f, m.V % 2 == 0 ? 0.12f : -0.2f, 0.05f, 0.2f, 0.75f, board * 0.9f, Surf.Wood, 0, m.V % 2 == 0 ? 68 : -76);
                    foreach (float z in new[] { 0.08f, 0.26f, 0.44f }) m.B(0.1f, 1.82f, z, 0.015f, 0.09f, 0.11f, log * 0.45f, Surf.Wood, 0, 4);
                    if (m.V == 1)
                    {
                        // 밤길을 비추는 매단 등 (불빛은 SmallFires)
                        m.B(0.14f, 1.52f, -0.05f, 0.26f, 0.04f, 0.04f, iron, Surf.Metal); m.B(0.25f, 1.3f, -0.05f, 0.15f, 0.2f, 0.15f, Rgb(0.95f, 0.78f, 0.45f), Surf.Plaster);
                        m.C(0.25f, 1.43f, -0.05f, 0.08f, 0.13f, 0.03f, iron, Surf.Metal, 0, 0, 6); m.B(0.25f, 1.19f, -0.05f, 0.18f, 0.03f, 0.18f, iron, Surf.Metal);
                    }
                    break;
                }
                case PlanProp.StiltHut:
                {
                    // 기둥 위에 올린 낚시 오두막 (들어가지 못한다)
                    var log = Pick(Rgb(0.44f, 0.36f, 0.27f), Rgb(0.38f, 0.38f, 0.34f), Rgb(0.36f, 0.42f, 0.4f)); var dark = log * 0.65f; var tin = Pick(Rgb(0.46f, 0.36f, 0.3f), Rgb(0.42f, 0.45f, 0.45f));
                    foreach (float x in new[] { -2.3f, 0f, 2.3f }) foreach (float z in new[] { -2f, 2f }) m.C(x, 0.5f, z, 1f, 0.13f, 0.11f, dark, Surf.Wood, 0, 0, 7);
                    m.B(0, 1.02f, 0, 5.1f, 0.12f, 4.5f, log * 0.85f, Surf.Wood); m.B(0, 2.1f, 0.5f, 4.4f, 2.1f, 3.2f, log, Surf.Wood);
                    m.B(0, 3.35f, -0.35f, 5.1f, 0.08f, 2.7f, tin, Surf.Metal, -20); m.B(0, 3.35f, 1.4f, 5.1f, 0.08f, 2.3f, tin * 0.94f, Surf.Metal, 24);
                    m.B(0.9f, 1.95f, -1.12f, 0.9f, 1.75f, 0.06f, dark, Surf.Wood); m.B(-1.1f, 2.3f, -1.12f, 0.9f, 0.7f, 0.06f, Rgb(0.12f, 0.15f, 0.16f)); m.B(-1.1f, 2.3f, -1.16f, 0.07f, 0.7f, 0.05f, dark, Surf.Wood);
                    foreach (float x in new[] { -2.45f, -0.6f, 2.45f }) m.B(x, 1.5f, -2.15f, 0.08f, 0.9f, 0.08f, dark, Surf.Wood); m.B(-1.5f, 1.92f, -2.15f, 1.9f, 0.07f, 0.07f, dark, Surf.Wood);
                    for (int k = 0; k < 3; k++) m.B(1.4f, 0.25f + k * 0.27f, -2.25f - (2 - k) * 0.02f, 1f, 0.06f, 0.24f, log, Surf.Wood);
                    m.C(-1.9f, 1.33f, -1.6f, 0.5f, 0.24f, 0.24f, Rgb(0.3f, 0.42f, 0.44f)); m.S(2f, 1.25f, -1.5f, 0.5f, 0.3f, 0.45f, Rgb(0.55f, 0.52f, 0.38f), Surf.Plaster, 0.12f, true, m.V + 2);
                    break;
                }
                case PlanProp.Airboat: ShapeAirboat(m); break;
                case PlanProp.DeadTree: Withered(m); break;
                case PlanProp.FishRack:
                {
                    // 생선 말리는 덕장
                    var log = Rgb(0.42f, 0.34f, 0.25f); foreach (float x in new[] { -1.7f, 1.7f }) foreach (float z in new[] { -1f, 1f }) m.C(x, 0.92f, z * 0.28f, 1.9f, 0.05f, 0.04f, log, Surf.Wood, z * 14f, 0, 6);
                    foreach (float y in new[] { 1.15f, 1.75f }) m.B(0, y, 0, 3.6f, 0.06f, 0.06f, log, Surf.Wood);
                    // 위에서 내려다봐도 보이게 생선을 양옆으로 벌려 걸고, 셋에 하나는 발을 얹어 새우를 널었다
                    var fish = Pick(Rgb(0.66f, 0.62f, 0.5f), Rgb(0.58f, 0.6f, 0.6f), Rgb(0.7f, 0.56f, 0.4f));
                    for (int k = 0; k < 26; k++) { if ((k * 3 + m.V) % 7 == 0) continue; float side = k % 2 == 0 ? 1f : -1f; m.S(-1.56f + k / 2 * 0.26f, k % 4 < 2 ? 1.5f : 0.94f, side * 0.17f, 0.13f, 0.46f, 0.12f, fish * (0.9f + k % 3 * 0.07f), Surf.Metal, 0.05f, false, k); }
                    if (m.V % 3 == 0)
                    {
                        m.B(0, 1.82f, 0, 3.3f, 0.04f, 0.92f, Rgb(0.66f, 0.55f, 0.36f), Surf.Wood);
                        for (int k = 0; k < 22; k++) m.B(-1.5f + k * 0.143f, 1.86f, (k * 5 % 7 - 3) * 0.12f, 0.2f, 0.05f, 0.07f, Rgb(0.84f, 0.46f, 0.32f), Surf.Plaster, 0, k * 47, 0, 0.2f);
                    }
                    break;
                }
                case PlanProp.FallenBalloon:
                {
                    // 빛깔이 번갈아 도는 풍선이 길게 주저앉고, 동쪽 끝에 아가리와 넘어진 바구니가 있다
                    var a = Pick(Rgb(0.7f, 0.28f, 0.24f), Rgb(0.26f, 0.42f, 0.6f)); var b = Pick(Rgb(0.86f, 0.78f, 0.58f), Rgb(0.84f, 0.62f, 0.28f)); int n = m.V * 11 + 3; var wicker = Rgb(0.56f, 0.42f, 0.26f);
                    // 천 조각은 꼭대기(서쪽)에서 아가리(동쪽)까지 길게 이어진다: 긴 자락 일곱을 나란히 겹쳐 놓는다
                    for (int k = 0; k < 7; k++)
                    {
                        float z = (k - 3) * 0.86f, mid = 1f - Mathf.Abs(k - 3) / 4.2f; float len = 5.4f + 3.2f * mid;
                        m.S(-0.9f - (1f - mid) * 0.35f, 0.05f, z, len, 1.7f + 2.3f * mid - (k * 5 % 3) * 0.3f, 1.62f, k % 2 == 0 ? a : b, Surf.Plaster, 0.08f, false, n + k);
                    }
                    m.S(2.9f, 0.3f, 0, 2.4f, 1.3f, 1.7f, a * 0.92f, Surf.Plaster, 0.08f, false, n + 9);   // 아가리로 오므라드는 목
                    m.S(-4.4f, 0.05f, 1.5f, 2f, 0.7f, 1.7f, b * 0.94f, Surf.Plaster, 0.16f, false, n + 21); m.S(0.8f, 0.05f, -2.9f, 2.6f, 0.6f, 1.2f, b * 0.9f, Surf.Plaster, 0.16f, false, n + 22);
                    m.C(3.75f, 0.6f, 0, 0.2f, 0.72f, 0.72f, s_Iron, Surf.Metal, 0, 78, 12); m.C(3.86f, 0.6f, 0, 0.12f, 0.6f, 0.6f, Rgb(0.08f, 0.07f, 0.06f), Surf.Plaster, 0, 78, 12);
                    foreach (float s in new[] { -1f, 1f }) { m.B(4.25f, 0.75f, s * 0.5f, 1f, 0.04f, 0.04f, Rgb(0.7f, 0.62f, 0.44f), Surf.Wood, 0, 0, 12); m.B(4.25f, 0.25f, s * 0.5f, 1f, 0.04f, 0.04f, Rgb(0.7f, 0.62f, 0.44f), Surf.Wood, 0, 0, -6); }
                    m.B(4.95f, 0.55f, 0, 1f, 1.06f, 1.1f, wicker, Surf.Wood, 0, 5, 9); m.B(4.52f, 0.55f, 0, 0.12f, 0.8f, 0.84f, Rgb(0.12f, 0.09f, 0.07f), Surf.Wood, 0, 5, 9); foreach (float y in new[] { 0.1f, 1.02f }) m.B(4.9f, y, 0, 1.08f, 0.1f, 1.18f, wicker * 0.8f, Surf.Wood, 0, 5, 9);
                    break;
                }
                case PlanProp.GreatTree:
                {
                    // 아래로 퍼진 뿌리, 앞이 갈라져 속이 들여다보이는 줄기, 위에서도 줄기가 보이도록 성기게 난 잎 뭉치
                    var bark = Rgb(0.4f, 0.33f, 0.26f); var leaf = Rgb(0.3f, 0.42f, 0.22f); int n = m.V * 17 + 5; var rope = Rgb(0.74f, 0.66f, 0.46f);
                    m.C(0, 0.7f, 0, 1.4f, 2.2f, 1.62f, bark * 0.92f, Surf.Bark, 0, 0, 11); m.C(0, 3.6f, 0, 4.6f, 1.62f, 1.25f, bark, Surf.Bark, 0, 0, 11); m.C(0.2f, 7f, 0, 2.6f, 1.25f, 0.6f, bark * 1.05f, Surf.Bark, 0, -6, 10);
                    for (int k = 0; k < 9; k++)
                    {
                        float a = k * 40f * Mathf.Deg2Rad, l = 1.7f + k * 5 % 4 * 0.24f; float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                        m.C(cx * (1.5f + l * 0.3f), 0.42f, cz * (1.5f + l * 0.3f), l, 0.4f, 0.12f, bark * (0.86f + k % 3 * 0.07f), Surf.Bark, cz * 66f, -cx * 66f, 6);
                    }
                    m.S(0, 1.5f, -1.42f, 1.3f, 2.7f, 0.9f, Rgb(0.05f, 0.045f, 0.04f), Surf.Plaster, 0.05f, false, n); foreach (float s in new[] { -1f, 1f }) m.C(s * 0.72f, 1.6f, -1.5f, 2.9f, 0.2f, 0.12f, bark * 1.12f, Surf.Bark, 4, s * 7f, 6);
                    m.C(0, 3.5f, 0, 0.26f, 1.78f, 1.78f, rope, Surf.Wood, 0, 0, 12); for (int k = 0; k < 8; k++) { float a = (k * 45f + 20f) * Mathf.Deg2Rad; m.B(Mathf.Cos(a) * 1.84f, 3.05f, Mathf.Sin(a) * 1.84f, 0.26f, 0.62f, 0.04f, Rgb(0.88f, 0.87f, 0.82f), Surf.Plaster, 0, 90f - k * 45f - 20f, k % 2 * 12 - 6); }
                    for (int k = 0; k < 7; k++)
                    {
                        float a = (k * 51.4f + 14f) * Mathf.Deg2Rad, l = 3.4f + k * 3 % 4 * 0.35f, y = 5.6f + k * 4 % 7 * 0.36f; float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                        m.C(cx * l * 0.5f, y + 0.5f, cz * l * 0.5f, l, 0.36f, 0.12f, bark, Surf.Bark, cz * 68f, -cx * 68f, 6);
                        m.S(cx * l, y + 1.5f, cz * l, 2.7f, 1.6f, 2.5f, leaf * (0.88f + k % 3 * 0.1f), Surf.Leaf, 0.16f, true, n + k + 1);
                        // 가지 끝에 매단 작은 인형: 머리, 옷, 줄
                        var dress = k % 3 == 0 ? Rgb(0.62f, 0.3f, 0.3f) : k % 3 == 1 ? Rgb(0.34f, 0.42f, 0.56f) : Rgb(0.7f, 0.62f, 0.42f); float hx = cx * l * 0.78f, hz = cz * l * 0.78f, hy = 3.5f + k % 3 * 0.4f;
                        m.B(hx, (hy + y) * 0.5f + 0.4f, hz, 0.03f, y - hy + 0.4f, 0.03f, rope, Surf.Wood); m.S(hx, hy + 0.12f, hz, 0.3f, 0.32f, 0.3f, s_Skin); m.C(hx, hy - 0.26f, hz, 0.5f, 0.24f, 0.08f, dress, Surf.Plaster, 0, 0, 7);
                    }
                    m.S(0.3f, 8.9f, 0, 3.2f, 2f, 3f, leaf * 1.08f, Surf.Leaf, 0.15f, true, n + 9);
                    break;
                }
                case PlanProp.MineMouth:
                {
                    // 바위 언덕에 버팀목을 짜 세운 굴 입구. 안은 무너진 돌과 어둠뿐이다
                    var stone = m.V % 2 == 0 ? Rgb(0.49f, 0.47f, 0.42f) : Rgb(0.45f, 0.44f, 0.41f); int n = m.V * 13 + 7; var log = Rgb(0.36f, 0.27f, 0.19f); var moss = Rgb(0.3f, 0.4f, 0.2f);
                    m.S(-2.9f, 1.1f, 0.4f, 4.2f, 5.4f, 5.4f, stone, Surf.Rock, 0.12f, true, n); m.S(2.9f, 1f, 0.5f, 4.2f, 5f, 5.2f, stone * 0.95f, Surf.Rock, 0.12f, true, n + 1); m.S(0, 2.6f, 1.2f, 5.4f, 4f, 4.6f, stone * 1.05f, Surf.Rock, 0.12f, true, n + 2);
                    m.S(-3.9f, 0.2f, -1.9f, 1.7f, 1.4f, 1.6f, stone * 0.9f, Surf.Rock, 0.16f, true, n + 3); m.S(3.8f, 0.2f, -1.8f, 1.5f, 1.2f, 1.7f, stone * 1.04f, Surf.Rock, 0.16f, true, n + 4);
                    m.B(0, 1.25f, -1.6f, 2.5f, 2.5f, 1.4f, Rgb(0.03f, 0.03f, 0.035f), Surf.Plaster, 0, 0, 0, 0f);
                    foreach (float z in new[] { -2.7f, -2f }) { foreach (float x in new[] { -1.35f, 1.35f }) m.B(x, 1.3f, z, 0.3f, 2.6f, 0.3f, log, Surf.Wood, 0, 0, x * -2f); m.B(0, 2.7f, z, 3.5f, 0.34f, 0.34f, log * 1.1f, Surf.Wood, 0, 0, z < -2.5f ? 2f : -1f); }
                    for (int k = 0; k < 5; k++) m.B(-1.3f + k * 0.65f, 2.92f, -2.35f, 0.5f, 0.07f, 1.3f, log * (0.9f + k % 2 * 0.2f), Surf.Wood, 0, k * 2 - 4);
                    m.B(-0.2f, 1.5f, -2.88f, 3f, 0.2f, 0.06f, log * 1.5f, Surf.Wood, 0, 0, 24); m.B(0.2f, 1.2f, -2.92f, 3f, 0.2f, 0.06f, log * 1.4f, Surf.Wood, 0, 0, -19);
                    m.B(0, 3.25f, -2.75f, 1.5f, 0.5f, 0.07f, Rgb(0.74f, 0.6f, 0.24f), Surf.Wood, 0, 0, -4); m.B(0, 3.25f, -2.8f, 1.1f, 0.1f, 0.03f, Rgb(0.15f, 0.13f, 0.1f), Surf.Wood, 0, 0, -4);
                    m.S(-1.9f, 3.6f, 0.6f, 2.6f, 0.6f, 2.8f, moss, Surf.Leaf, 0.14f, false, n + 5); m.S(1.6f, 4.3f, 1.2f, 2.8f, 0.5f, 2.6f, moss * 0.92f, Surf.Leaf, 0.14f, false, n + 6);
                    break;
                }
                case PlanProp.SubwayStairs:
                {
                    // 위에서 보면 어둠으로 내려가는 계단: 디딤판이 안쪽일수록 낮고 어둡다. 난간과 초록 등
                    var stone = Rgb(0.55f, 0.55f, 0.52f); var green = Pick(Rgb(0.16f, 0.36f, 0.26f), Rgb(0.2f, 0.3f, 0.42f));
                    foreach (float s in new[] { -1f, 1f }) { m.B(s * 1.55f, 0.2f, 0, 0.3f, 0.4f, 6.4f, stone, Surf.Concrete); m.B(s * 1.55f, 1.1f, 0, 0.09f, 0.08f, 6.3f, green); for (int k = 0; k < 13; k++) m.B(s * 1.55f, 0.74f, -3f + k * 0.5f, 0.05f, 0.7f, 0.05f, green * 0.9f); }
                    m.B(0, 0.2f, 3.05f, 3.4f, 0.4f, 0.3f, stone, Surf.Concrete); m.B(0, 1.1f, 3.08f, 3.2f, 0.08f, 0.09f, green); for (int k = 0; k < 6; k++) m.B(-1.25f + k * 0.5f, 0.74f, 3.08f, 0.05f, 0.7f, 0.05f, green * 0.9f);
                    for (int k = 0; k < 9; k++) m.B(0, 0.36f - k * 0.034f, -2.85f + k * 0.62f, 2.8f, 0.05f, 0.62f, Rgb(0.5f, 0.5f, 0.47f) * Mathf.Max(0.05f, 1f - k * 0.13f), Surf.Concrete, 0, 0, 0, 0.5f);
                    m.B(0, 0.75f, -3.1f, 2.8f, 0.1f, 0.08f, Rgb(0.78f, 0.6f, 0.2f)); m.B(0, 0.45f, -3.1f, 2.8f, 0.1f, 0.08f, Rgb(0.78f, 0.6f, 0.2f));
                    foreach (float s in new[] { -1f, 1f }) { m.C(s * 1.55f, 1.4f, -3.05f, 2.2f, 0.07f, 0.06f, green); m.S(s * 1.55f, 2.65f, -3.05f, 0.42f, 0.42f, 0.42f, m.V % 2 == 0 ? Rgb(0.42f, 0.7f, 0.5f) : Rgb(0.75f, 0.74f, 0.66f)); }
                    m.B(0, 2.1f, -3.05f, 3f, 0.42f, 0.08f, green * 0.8f); m.B(0, 2.1f, -3.1f, 2.4f, 0.12f, 0.02f, Rgb(0.88f, 0.87f, 0.8f), Surf.Plaster);
                    break;
                }
                case PlanProp.BigTop:
                {
                    // 열여섯모 고깔에 붉은 줄 여덟, 처마에 물결 자락, 꼭대기에 깃발. 천은 빛이 바래고 군데군데 찢어졌다
                    var red = Pick(Rgb(0.66f, 0.24f, 0.21f), Rgb(0.26f, 0.38f, 0.56f)); var cream = Rgb(0.84f, 0.79f, 0.67f);
                    m.C(0, 3.05f, 0, 0.42f, 9.1f, 9.1f, red, Surf.Plaster, 0, 0, 16); m.C(0, 5.05f, 0, 3.6f, 9.2f, 0.45f, cream, Surf.Plaster, 0, 0, 16);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = 11.25f + k * 45f; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                        // 면 한가운데의 높이는 7.035 - 0.419r. 꼭대기로 갈수록 좁은 천 조각을 이어 붙인다
                        for (int j = 0; j < 20; j++) { float at = 1.1f + j * 0.42f; var q = dir * at; m.B(q.x, 7.06f - at * 0.419f, q.z, at * 0.4f, 0.06f, 0.48f, red, Surf.Plaster, 22.7f, a); }
                    }
                    for (int k = 0; k < 16; k++) { var q = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward * 9.12f; m.S(q.x, 2.84f, q.z, 0.7f, 0.5f, 0.7f, k % 2 == 0 ? cream : red * 0.9f, Surf.Plaster, 0, false, k); }
                    foreach (var (x, z, w) in new[] { (3.4f, 3.9f, 1.1f), (-4.9f, 1.6f, 0.8f), (0.8f, -6.2f, 1.3f) }) { float r = Mathf.Sqrt(x * x + z * z), a = Mathf.Atan2(x, z) * Mathf.Rad2Deg; m.B(x, 7.09f - r * 0.415f, z, w, 0.05f, 0.34f, Rgb(0.1f, 0.09f, 0.1f), Surf.Plaster, 22.7f, a, 0); }
                    m.C(0, 7.6f, 0, 1.8f, 0.06f, 0.05f, wood, Surf.Wood, 0, 0, 6); m.B(0.55f, 8.2f, 0, 1f, 0.5f, 0.04f, red, Surf.Plaster); m.S(0, 8.55f, 0, 0.2f, 0.2f, 0.2f, Rgb(0.76f, 0.6f, 0.26f));
                    break;
                }
                case PlanProp.DollPile:
                {
                    // 옷 무더기 위에 머리와 팔다리가 어지럽게 얹혔다. 자리는 갈래마다 다른 고른 나선으로 정한다
                    var cloth = new[] { Rgb(0.5f, 0.32f, 0.36f), Rgb(0.34f, 0.4f, 0.5f), Rgb(0.56f, 0.5f, 0.4f), Rgb(0.4f, 0.44f, 0.34f) }; var hairs = new[] { Rgb(0.44f, 0.3f, 0.19f), Rgb(0.62f, 0.52f, 0.34f), Rgb(0.2f, 0.18f, 0.2f), Rgb(0.58f, 0.34f, 0.3f) };
                    m.S(0, 0.15f, 0, 3.6f, 1.5f, 3f, cloth[m.V] * 0.75f, Surf.Plaster, 0.1f, true, m.V + 2);
                    float High(float x, float z) => Mathf.Max(0.08f, 0.15f + 0.75f * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 3.24f - z * z / 2.25f)));
                    for (int k = 0; k < 24; k++)
                    {
                        float a = k * 137.5f * Mathf.Deg2Rad + m.V, r = Mathf.Sqrt((k + 0.5f) / 24f), x = Mathf.Cos(a) * r * 1.62f, z = Mathf.Sin(a) * r * 1.3f, y = High(x, z); int q = (k * 5 + m.V * 3) % 9;
                        if (q < 3)
                        {
                            // 머리: 절반은 눈이 보인다
                            m.S(x, y + 0.1f, z, 0.36f, 0.38f, 0.36f, s_Skin * (0.86f + k % 3 * 0.05f)); m.S(x - 0.03f, y + 0.18f, z + 0.05f, 0.4f, 0.32f, 0.38f, hairs[(k + m.V) % 4], Surf.Plaster, 0.06f, false, k);
                            if (q < 2) foreach (float s in new[] { -0.07f, 0.07f }) m.S(x + s, y + 0.13f, z - 0.165f, 0.06f, 0.08f, 0.05f, Rgb(0.1f, 0.09f, 0.1f));
                        }
                        else if (q < 7) { m.C(x, y + 0.04f, z, 0.52f, 0.07f, 0.055f, s_Skin * (0.84f + k % 4 * 0.04f), Surf.Plaster, 70f + k * 23f % 40f, k * 47f, 7); m.S(x + 0.06f, y + 0.05f, z + 0.05f, 0.15f, 0.15f, 0.15f, s_Skin * 0.76f); }
                        else m.S(x, y, z, 0.8f, 0.3f, 0.6f, cloth[(k + 1) % 4], Surf.Plaster, 0.16f, true, k + 40);
                    }
                    break;
                }
                case PlanProp.MineCart:
                {
                    var rust = Pick(s_Rusty, Rgb(0.36f, 0.33f, 0.31f), Rgb(0.4f, 0.27f, 0.2f)); bool ore = m.V % 3 != 1;
                    foreach (float x in new[] { -0.5f, 0.5f }) foreach (float z in new[] { -0.6f, 0.6f }) m.C(x, 0.2f, z, 0.1f, 0.2f, 0.2f, iron, Surf.Metal, 0, 90, 10);
                    m.B(0, 0.36f, 0, 0.9f, 0.12f, 1.9f, iron); m.B(0, 0.5f, 0, 0.95f, 0.1f, 1.7f, rust * 0.8f);
                    foreach (float s in new[] { -1f, 1f }) { m.B(s * 0.6f, 0.86f, 0, 0.06f, 0.72f, 1.95f, rust, Surf.Metal, 0, 0, s * -14f); m.B(0, 0.86f, s * 0.95f, 1.24f, 0.72f, 0.06f, rust * 0.93f, Surf.Metal, s * 9f); m.B(s * 0.68f, 1.2f, 0, 0.09f, 0.07f, 2.06f, rust * 0.7f); }
                    if (ore) { m.S(0, 1f, 0, 1.15f, 0.5f, 1.75f, Rgb(0.33f, 0.31f, 0.3f), Surf.Rock, 0.2f, true, m.V + 4); for (int k = 0; k < 4; k++) m.S(-0.3f + k * 0.2f, 1.22f, -0.5f + k * 0.34f, 0.2f, 0.16f, 0.2f, Rgb(0.42f, 0.5f, 0.6f), Surf.Rock, 0.2f, true, k + m.V); }
                    else m.B(0, 0.6f, 0, 1f, 0.05f, 1.75f, Rgb(0.12f, 0.1f, 0.09f), Surf.Dirt);
                    break;
                }
                case PlanProp.Beehive:
                {
                    var box = Pick(Rgb(0.8f, 0.72f, 0.5f), Rgb(0.55f, 0.66f, 0.68f), Rgb(0.78f, 0.62f, 0.34f), Rgb(0.72f, 0.72f, 0.66f));
                    m.Legs(0.26f, 0.26f, 0.26f, 0.07f, wood * 0.8f, Surf.Wood); m.B(0, 0.29f, -0.04f, 0.68f, 0.06f, 0.78f, wood, Surf.Wood);
                    m.B(0, 0.5f, 0, 0.6f, 0.36f, 0.6f, box, Surf.Wood); m.B(0, 0.83f, 0, 0.6f, 0.28f, 0.6f, box * 0.92f, Surf.Wood, 0, m.V % 3 - 1); m.B(0, 1.02f, 0, 0.72f, 0.09f, 0.72f, Rgb(0.56f, 0.57f, 0.56f), Surf.Metal);
                    m.B(0, 0.36f, -0.31f, 0.36f, 0.05f, 0.03f, Rgb(0.08f, 0.06f, 0.05f), Surf.Wood); m.S(0.1f, 1.1f, 0.05f, 0.26f, 0.16f, 0.2f, Rgb(0.5f, 0.49f, 0.46f), Surf.Rock, 0.2f, true, m.V);
                    break;
                }
                case PlanProp.GiantDoll:
                {
                    // 금 간 도자기 얼굴이 하늘을 본다. 옷은 바래고 이끼가 올랐다
                    var skin = s_Skin * 0.94f; var dress = Pick(Rgb(0.5f, 0.32f, 0.38f), Rgb(0.32f, 0.4f, 0.5f), Rgb(0.42f, 0.44f, 0.34f)); var hair = Pick(Rgb(0.46f, 0.32f, 0.2f), Rgb(0.62f, 0.52f, 0.34f), Rgb(0.3f, 0.24f, 0.24f)); var lace = Rgb(0.8f, 0.77f, 0.7f); var moss = Rgb(0.32f, 0.42f, 0.22f); var dark = Rgb(0.1f, 0.08f, 0.09f);
                    // 머리카락은 땅에 부채처럼 퍼지고, 머리는 그 위에 얹혔다
                    m.S(-4.7f, 1.2f, 0, 3.7f, 2.9f, 3.9f, hair, Surf.Plaster, 0.04f, false, 5);
                    for (int k = 0; k < 7; k++) { float a = (90f + 30f * (k - 3) + 90f) * Mathf.Deg2Rad; m.S(-4.8f + Mathf.Cos(a) * 1.25f, 0.2f, Mathf.Sin(a) * 1.6f, 1.5f, 0.5f, 1.1f, hair * (0.86f + k % 3 * 0.08f), Surf.Plaster, 0.12f, false, k + 9); }
                    m.S(-4.5f, 1.65f, 0, 3.1f, 3.1f, 3.1f, skin);
                    // 얼굴은 하늘을 본다: 정수리가 -x, 턱이 +x. 얼굴 겉면의 높이는 공의 식으로 구한다
                    float Face(float x, float z) => 1.65f + Mathf.Sqrt(Mathf.Max(0f, 1.55f * 1.55f - (x + 4.5f) * (x + 4.5f) - z * z));
                    m.S(-5.35f, 2.2f, 0, 1.9f, 1.9f, 3f, hair, Surf.Plaster, 0.03f, false, 6);
                    for (int k = 0; k < 5; k++) m.S(-4.92f + k % 2 * 0.08f, 2.86f - Mathf.Abs(k - 2) * 0.2f, -1f + k * 0.5f, 0.62f, 0.36f, 0.56f, hair * (k % 2 == 0 ? 1.08f : 0.95f), Surf.Plaster, 0.04f, false, k + 30);
                    foreach (float s in new[] { -1f, 1f })
                    {
                        // 한쪽 눈은 빠져 검은 구멍만 남았다
                        m.S(-4.3f, Face(-4.3f, 0.58f) - 0.02f, s * 0.58f, 0.74f, 0.16f, 0.52f, dark);
                        if (s > 0) { m.S(-4.24f, Face(-4.24f, 0.58f) + 0.02f, 0.58f, 0.56f, 0.14f, 0.4f, Rgb(0.26f, 0.42f, 0.6f)); m.S(-4.4f, Face(-4.4f, 0.5f) + 0.08f, 0.5f, 0.18f, 0.06f, 0.14f, lace); }
                        m.S(-3.72f, Face(-3.72f, 0.82f) - 0.06f, s * 0.82f, 0.36f, 0.14f, 0.44f, Rgb(0.88f, 0.64f, 0.6f));
                    }
                    m.S(-3.5f, Face(-3.5f, 0) - 0.03f, 0, 0.12f, 0.1f, 0.34f, Rgb(0.66f, 0.3f, 0.3f));
                    // 빠진 눈에서 뺨을 지나 턱까지 갈라진 금
                    for (int k = 0; k < 5; k++) { float cx = -3.95f + k * 0.2f, cz = -0.86f - k % 2 * 0.13f - k * 0.03f; m.B(cx, Face(cx, cz) + 0.005f, cz, 0.27f, 0.03f, 0.05f, dark, Surf.Plaster, 0, k % 2 == 0 ? 32 : -28, -14 - k * 9); }
                    m.S(-5.9f, 1.9f, 1f, 0.9f, 0.9f, 1.3f, dress * 1.2f); m.S(-5.9f, 1.9f, -1f, 0.9f, 0.9f, 1.3f, dress * 1.2f);
                    // 몸통과 치마, 레이스
                    m.C(-2.2f, 1.25f, 0, 2.2f, 1.1f, 0.62f, dress, Surf.Plaster, 0, 90, 14); m.C(0.7f, 1.35f, 0, 3.8f, 2.2f, 1.05f, dress * 0.95f, Surf.Plaster, 0, 90, 16); m.C(2.62f, 1.35f, 0, 0.3f, 2.3f, 2.24f, lace, Surf.Plaster, 0, 90, 16);
                    m.C(-1.12f, 1.28f, 0, 0.3f, 1.14f, 1.14f, lace * 0.92f, Surf.Plaster, 0, 90, 14); for (int k = 0; k < 3; k++) m.S(-2.9f + k * 0.62f, 2.02f + k * 0.12f, 0, 0.24f, 0.14f, 0.24f, Rgb(0.72f, 0.58f, 0.28f), Surf.Metal);
                    // 팔: 하나는 몸 옆으로, 하나는 어깨에서 빠져 뒹군다
                    m.S(-2.9f, 1.2f, 1.2f, 0.9f, 0.9f, 0.9f, dress * 1.1f); m.C(-1.7f, 0.5f, 1.95f, 2.2f, 0.34f, 0.3f, skin, Surf.Plaster, 0, 90, 10); m.S(-0.5f, 0.5f, 1.98f, 0.72f, 0.6f, 0.66f, skin * 0.93f);
                    m.S(-2.9f, 1.2f, -1.1f, 0.7f, 0.7f, 0.7f, dark); m.C(-1.5f, 0.4f, -2.05f, 2.1f, 0.32f, 0.28f, skin, Surf.Plaster, 0, 90, 10); m.S(-2.7f, 0.42f, -2.05f, 0.6f, 0.6f, 0.6f, skin * 0.86f); m.S(-0.3f, 0.4f, -2.02f, 0.66f, 0.5f, 0.62f, skin * 0.93f);
                    // 다리와 구두
                    foreach (float s in new[] { -1f, 1f }) { m.C(3.6f, 0.9f, s * 0.8f, 1.9f, 0.46f, 0.5f, skin, Surf.Plaster, 0, 90, 10); m.S(4.5f, 0.88f, s * 0.82f, 0.95f, 0.95f, 0.95f, skin * 0.86f); m.C(5.2f, 0.8f, s * 0.86f, 1.1f, 0.42f, 0.42f, lace, Surf.Plaster, 0, 90, 10); m.S(5.95f, 0.95f, s * 0.9f, 1f, 1.8f, 0.95f, dark * 1.8f); }
                    m.S(0.9f, 3.05f, 0.5f, 2.2f, 0.4f, 1.5f, moss, Surf.Leaf, 0.16f, false, 21); m.S(-2f, 1.9f, -0.6f, 1.1f, 0.4f, 0.8f, moss * 0.9f, Surf.Leaf, 0.16f, false, 22); m.S(-5.2f, 2.5f, 1.05f, 0.9f, 0.4f, 0.7f, moss * 1.05f, Surf.Leaf, 0.16f, false, 23);
                    break;
                }
                case PlanProp.GravelHeap:
                {
                    var g = Pick(Rgb(0.52f, 0.49f, 0.43f), Rgb(0.46f, 0.45f, 0.42f), Rgb(0.56f, 0.5f, 0.4f)); int n = m.V * 11 + 5;
                    m.S(-0.4f, 0.2f, 0, 5f, 4.4f, 4.6f, g, Surf.Dirt, 0.05f, true, n); m.S(1.7f, 0, 0.5f, 2.8f, 2.2f, 3f, g * 1.06f, Surf.Dirt, 0.06f, true, n + 1); m.S(-1.9f, 0, -0.8f, 2.4f, 1.8f, 2.6f, g * 0.94f, Surf.Dirt, 0.06f, true, n + 2);
                    for (int k = 0; k < 9; k++) { float a = k * 0.7f + m.V; m.S(Mathf.Cos(a) * 2.8f, 0.1f, Mathf.Sin(a) * 2.4f, 0.4f, 0.3f, 0.36f, g * (0.85f + k % 3 * 0.08f), Surf.Rock, 0.2f, true, n + 3 + k); }
                    break;
                }
                case PlanProp.StoneBlocks:
                {
                    // 잘라 낸 돌덩이: 아래 둘, 위 하나
                    var st = Pick(Rgb(0.62f, 0.6f, 0.55f), Rgb(0.56f, 0.55f, 0.53f), Rgb(0.64f, 0.58f, 0.5f));
                    m.B(-0.85f, 0.5f, 0, 1.55f, 1f, 1.9f, st, Surf.Rock, 2); m.B(0.86f, 0.48f, 0.08f, 1.5f, 0.96f, 1.8f, st * 0.94f, Surf.Rock, -3); m.B(-0.2f, 1.48f, -0.05f, 1.6f, 0.95f, 1.7f, st * 1.05f, Surf.Rock, 9);
                    for (int k = 0; k < 4; k++) m.B(-1.2f + k * 0.26f, 0.9f, 0.96f, 0.05f, 0.22f, 0.04f, st * 0.6f, Surf.Rock);
                    break;
                }
                case PlanProp.BrokenWall:
                {
                    var brick = m.V < 4 ? Rgb(0.56f, 0.35f, 0.285f) : Rgb(0.55f, 0.51f, 0.44f); var tops = new[] { 2.4f, 2.2f, 1.5f, 1.8f, 0.9f, 0.6f, 1.2f, 0.4f };
                    for (int k = 0; k < 8; k++) { float t = tops[(k + m.V) % 8]; m.B(-2.18f + k * 0.62f, t * 0.5f, 0, 0.63f, t, 0.34f, brick * (0.94f + k % 3 * 0.04f), Surf.Brick); }
                    for (int k = 0; k < 9; k++) m.B(-2.2f + k * 0.55f, 0.1f, (k % 2 * 2 - 1) * (0.32f + k % 3 * 0.08f), 0.3f, 0.2f, 0.22f, brick * 0.85f, Surf.Brick, k * 13, k * 47); m.B(0, 0.04f, 0, 4.8f, 0.08f, 0.5f, Rgb(0.5f, 0.49f, 0.46f), Surf.Concrete);
                    break;
                }
            }
        }
    }
}
