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
            /// <summary>참이면 도는 부분만 그린다. 질감은 세계 좌표로 입히므로, 움직이는 그물에는 무늬를 넣지 않아야 미끄러져 보이지 않는다.</summary>
            public bool Moving;
            float Grain(float tex) => Moving ? 0f : tex;
            public readonly Dictionary<Surf, SurfMesh> Parts = new Dictionary<Surf, SurfMesh>();

            SurfMesh Of(Surf s) { if (!Parts.TryGetValue(s, out var m)) Parts[s] = m = new SurfMesh(); return m; }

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
                else Of(s).Blob(new Vector3(x, y, z), new Vector3(w, h, d), Quaternion.identity, c, Grain(0.5f), seed, jitter, flat, c * 0.75f);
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
            // 이어 세운 울타리와 허물어진 벽은 한 장소 안에서 빛깔이 섞이지 않게, 가장 가까운 장소로 갈래를 정한다
            if (i.Kind == PlanProp.PicketFence || i.Kind == PlanProp.Hedge) v = PlaceHash(i) % 4;
            if (i.Kind == PlanProp.BrokenWall) v += PlaceHash(i) / 4 % 2 * 4;   // 무너진 모양(0~3)은 토막마다, 벽돌인지 돌인지(+4)는 장소마다
            var surf = MoldSurf(i.Kind);
            bool cover = i.Kind == PlanProp.FuelCanopy || i.Kind == PlanProp.Gazebo || i.Kind == PlanProp.BigTop, tall = (h > 1.7f || cover) && Surfaces.Available;
            if (cover && !tall) return true;
            if (!tall)
            {
                var mold = new Mold { Kit = m_Kit, F = f, V = v };
                m_Kit.At(f.P);
                Shape(mold, i.Kind);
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
                    if (i.Kind == PlanProp.FerrisWheel) spin.Upright = Cabins(wheel);
                }
                foreach (var (s, mesh, moving) in PartsOf(i.Kind, v, hub.HasValue))
                {
                    var go = new GameObject(s.ToString());
                    go.transform.SetParent(moving ? wheel : g, false);
                    if (moving) go.transform.localPosition = -hub.Value;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = Surfaces.Painted(s);
                    mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                }
                RaidImpacts.Hang(g, i.Kind);
                if (cover)
                {
                    // 밑으로 지나다니는 지붕: 충돌은 없고, 밑에 들어서면 건물 지붕처럼 숨는다
                    var turned = f.R * new Vector3(w, 0, d);
                    g.gameObject.AddComponent<Roof>().Area = new Bounds(f.P + Vector3.up * 1.7f, new Vector3(Mathf.Abs(turned.x), 4f, Mathf.Abs(turned.z)));
                    return true;
                }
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
                if (surf != Surf.Concrete) g.gameObject.AddComponent<SurfaceTag>().Surf = surf;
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

        /// <summary>관람차 객실 여덟: 테에 매달려 바퀴가 돌아도 늘 똑바로 선다.</summary>
        Transform[] Cabins(Transform wheel)
        {
            const float R = 6.2f;
            var l = new Transform[8];
            for (int k = 0; k < l.Length; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                var t = new GameObject("객실").transform;
                t.SetParent(wheel, false);
                t.localPosition = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0);
                var m = new Mold { Moving = true };
                var col = k % 4 == 0 ? Rgb(0.58f, 0.24f, 0.2f) : k % 4 == 1 ? Rgb(0.25f, 0.42f, 0.44f) : k % 4 == 2 ? Rgb(0.72f, 0.56f, 0.26f) : Rgb(0.36f, 0.4f, 0.56f);
                m.B(0, -1.3f, 0, 1.3f, 0.7f, 1.3f, col); m.B(0, -0.2f, 0, 1.5f, 0.12f, 1.5f, col * 0.8f); m.B(0, -0.1f, 0, 0.1f, 0.3f, 2f, s_Iron);
                foreach (float x in new[] { -0.58f, 0.58f }) foreach (float z in new[] { -0.58f, 0.58f }) m.B(x, -0.65f, z, 0.07f, 0.9f, 0.07f, Rgb(0.7f, 0.68f, 0.62f));
                Attach(m, t);
                l[k] = t;
            }
            return l;
        }

        IEnumerable<(Surf surf, Mesh mesh, bool moving)> PartsOf(PlanProp kind, int v, bool spins)
        {
            foreach (var (s, mesh) in MeshesOf(kind, v, false)) yield return (s, mesh, false);
            if (spins) foreach (var (s, mesh) in MeshesOf(kind, v, true)) yield return (s, mesh, true);
        }

        List<(Surf surf, Mesh mesh)> MeshesOf(PlanProp kind, int v, bool moving)
        {
            int key = (int)kind * 8 + v + (moving ? 4 : 0);
            if (m_Molds.TryGetValue(key, out var list)) return list;
            var mold = new Mold { V = v, Moving = moving };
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
            Color wood = s_Timber, steel = s_Steel, iron = s_Iron;
            Color Pick(params Color[] c) => c[m.V % c.Length];
            var paint = Pick(Rgb(0.62f, 0.24f, 0.2f), Rgb(0.24f, 0.42f, 0.52f), Rgb(0.7f, 0.58f, 0.26f), Rgb(0.32f, 0.46f, 0.34f));
            switch (kind)
            {
                case PlanProp.Machine:
                {
                    var body = Pick(Rgb(0.36f, 0.48f, 0.46f), Rgb(0.55f, 0.56f, 0.52f), Rgb(0.33f, 0.4f, 0.5f), Rgb(0.56f, 0.47f, 0.3f));
                    m.B(0, 0.1f, 0, 2f, 0.2f, 1.4f, iron, Surf.Concrete);
                    if (m.V % 2 == 0)
                    {
                        // 선반(깎는 기계): 침대 위에 물림대와 이송대
                        m.B(0, 0.5f, 0.1f, 1.9f, 0.6f, 0.9f, body);
                        m.B(-0.68f, 1.05f, 0.1f, 0.55f, 0.55f, 0.8f, body * 1.1f);
                        m.C(-0.32f, 1.08f, 0.1f, 0.2f, 0.2f, 0.2f, steel, Surf.Metal, 0, 90);
                        m.C(0.15f, 1.08f, 0.1f, 0.9f, 0.06f, 0.06f, steel * 1.2f, Surf.Metal, 0, 90, 8);
                        m.B(0.75f, 1.0f, 0.1f, 0.3f, 0.4f, 0.45f, body * 0.85f);
                        m.B(0.2f, 0.88f, 0.1f, 0.4f, 0.16f, 0.95f, steel * 0.8f);
                        m.C(0.2f, 0.72f, -0.4f, 0.06f, 0.14f, 0.14f, iron, Surf.Metal, 90);
                    }
                    else
                    {
                        // 제어 상자와 펌프
                        m.B(-0.45f, 0.75f, 0.15f, 1f, 1.1f, 0.95f, body);
                        m.B(-0.45f, 1.36f, 0.05f, 0.9f, 0.14f, 0.7f, body * 0.8f, Surf.Metal, -14);
                        for (int k = 0; k < 3; k++) m.C(-0.75f + k * 0.3f, 1f, -0.34f, 0.04f, 0.09f, 0.09f, s_China, Surf.Plaster, 90, 0, 9);
                        m.B(-0.45f, 0.62f, -0.33f, 0.7f, 0.2f, 0.03f, Rgb(0.72f, 0.58f, 0.2f));
                        m.C(0.55f, 0.6f, 0.1f, 0.8f, 0.34f, 0.34f, body * 0.85f, Surf.Metal, 90, 0, 12);
                        m.C(0.55f, 0.6f, 0.1f, 0.12f, 0.4f, 0.4f, iron, Surf.Metal, 90, 0, 12);
                        m.C(0.55f, 1.15f, 0.25f, 0.7f, 0.08f, 0.08f, steel * 0.8f);
                        m.B(0.2f, 1.42f, 0.25f, 0.8f, 0.12f, 0.12f, steel * 0.8f);
                    }
                    break;
                }
                case PlanProp.Tank:
                {
                    var body = Pick(Rgb(0.5f, 0.33f, 0.25f), Rgb(0.62f, 0.63f, 0.58f), Rgb(0.36f, 0.45f, 0.42f), Rgb(0.58f, 0.5f, 0.34f));
                    m.C(0, 0.1f, 0, 0.2f, 1.28f, 1.28f, Rgb(0.45f, 0.45f, 0.43f), Surf.Concrete, 0, 0, 16);
                    m.C(0, 1.3f, 0, 2.2f, 1.18f, 1.18f, body, Surf.Metal, 0, 0, 18);
                    m.C(0, 2.58f, 0, 0.36f, 1.18f, 0.35f, body * 1.08f, Surf.Metal, 0, 0, 18);
                    foreach (float y in new[] { 0.55f, 1.35f, 2.15f }) m.C(0, y, 0, 0.08f, 1.22f, 1.22f, body * 0.78f, Surf.Metal, 0, 0, 18);
                    m.C(0, 2.78f, 0, 0.12f, 0.3f, 0.3f, iron, Surf.Metal, 0, 0, 10);
                    foreach (float x in new[] { -0.2f, 0.2f }) m.B(x, 1.35f, -1.24f, 0.05f, 2.5f, 0.05f, iron);
                    for (int k = 0; k < 7; k++) m.B(0, 0.35f + k * 0.34f, -1.24f, 0.4f, 0.04f, 0.04f, iron);
                    m.C(0.95f, 0.55f, 0.85f, 0.5f, 0.09f, 0.09f, iron, Surf.Metal, 0, 60, 8);
                    break;
                }
                case PlanProp.TrafficLight:
                    m.C(0, 0.12f, 0, 0.24f, 0.2f, 0.17f, iron, Surf.Metal);
                    m.C(0, 2.4f, 0, 4.7f, 0.08f, 0.06f, Rgb(0.42f, 0.44f, 0.42f), Surf.Metal, 0, 0, 8);
                    m.B(0, 4.55f, -1.3f, 0.08f, 0.08f, 2.6f, Rgb(0.42f, 0.44f, 0.42f));
                    m.B(0, 4.35f, -2.3f, 0.34f, 1f, 0.3f, Rgb(0.13f, 0.14f, 0.14f), Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 2.4f, -0.2f, 0.3f, 0.62f, 0.24f, Rgb(0.13f, 0.14f, 0.14f), Surf.Metal, 0, 0, 0, 0f);
                    for (int k = 0; k < 3; k++)
                        foreach (float x in new[] { -0.18f, 0.18f })
                            m.C(x, 4.67f - k * 0.32f, -2.3f, 0.04f, 0.1f, 0.1f, k == 0 ? Rgb(0.45f, 0.1f, 0.08f) : k == 1 ? Rgb(0.5f, 0.38f, 0.1f) : Rgb(0.12f, 0.35f, 0.22f), Surf.Plaster, 0, 90, 9);
                    break;
                case PlanProp.RoadSign:
                {
                    m.C(0, 1.2f, 0, 2.4f, 0.045f, 0.045f, steel, Surf.Metal, 0, 0, 7);
                    var col = Pick(Rgb(0.68f, 0.16f, 0.14f), Rgb(0.2f, 0.36f, 0.58f), Rgb(0.75f, 0.6f, 0.18f), Rgb(0.22f, 0.42f, 0.3f));
                    if (m.V == 0) { m.C(0, 2.2f, -0.05f, 0.03f, 0.36f, 0.36f, col, Surf.Plaster, 90, 0, 14); m.B(0, 2.2f, -0.08f, 0.5f, 0.11f, 0.02f, s_China, Surf.Plaster); }
                    else if (m.V == 2) { m.B(0, 2.15f, -0.05f, 0.55f, 0.55f, 0.03f, col, Surf.Plaster, 0, 0, 45); m.B(0, 2.18f, -0.08f, 0.08f, 0.3f, 0.02f, Rgb(0.1f, 0.1f, 0.1f), Surf.Plaster); }
                    else { m.B(0, 2.2f, -0.05f, 0.95f, 0.5f, 0.03f, col, Surf.Plaster); m.B(0, 2.28f, -0.07f, 0.75f, 0.07f, 0.02f, s_China, Surf.Plaster); m.B(-0.1f, 2.1f, -0.07f, 0.5f, 0.07f, 0.02f, s_China, Surf.Plaster); }
                    break;
                }
                case PlanProp.Dumpster:
                {
                    var green = Pick(Rgb(0.2f, 0.36f, 0.28f), Rgb(0.24f, 0.34f, 0.44f), Rgb(0.42f, 0.34f, 0.24f));
                    m.B(0, 0.6f, 0, 2.1f, 0.9f, 1.15f, green);
                    foreach (float x in new[] { -0.7f, 0f, 0.7f }) foreach (float z in new[] { -0.59f, 0.59f }) m.B(x, 0.6f, z, 0.1f, 0.85f, 0.06f, green * 0.8f);
                    m.B(0, 1.08f, 0, 2.2f, 0.08f, 1.25f, green * 0.75f);
                    m.B(-0.53f, 1.19f, 0.05f, 1.02f, 0.06f, 1.15f, Rgb(0.16f, 0.17f, 0.17f), Surf.Metal, m.V % 2 == 0 ? -8 : 0);
                    if (m.V % 2 == 0) { m.S(0.5f, 1.12f, 0, 0.8f, 0.45f, 0.8f, Rgb(0.12f, 0.12f, 0.14f)); m.S(0.2f, 1.14f, 0.25f, 0.5f, 0.36f, 0.5f, Rgb(0.72f, 0.72f, 0.68f)); }
                    else m.B(0.53f, 1.19f, 0.05f, 1.02f, 0.06f, 1.15f, Rgb(0.16f, 0.17f, 0.17f));
                    foreach (float x in new[] { -0.85f, 0.85f }) foreach (float z in new[] { -0.45f, 0.45f }) m.C(x, 0.09f, z, 0.08f, 0.09f, 0.09f, Rubber, Surf.Metal, 0, 90, 8);
                    break;
                }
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
                case PlanProp.Bus:
                {
                    var body = Pick(Rgb(0.72f, 0.6f, 0.26f), Rgb(0.3f, 0.48f, 0.42f), Rgb(0.66f, 0.66f, 0.62f), Rgb(0.6f, 0.3f, 0.24f));
                    m.B(0, 0.95f, 0, 2.5f, 1.1f, 9.4f, body);
                    m.B(0, 1.95f, 0, 2.42f, 0.95f, 9.2f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 2.62f, 0, 2.5f, 0.42f, 9.4f, body * 1.08f);
                    m.B(0, 2.9f, 1.5f, 1.5f, 0.16f, 2.2f, body * 0.85f);
                    m.B(0, 2.9f, -2.6f, 0.9f, 0.12f, 0.9f, iron);
                    foreach (float x in new[] { -1.23f, 1.23f })
                    {
                        for (int k = 0; k < 7; k++) m.B(x, 1.95f, -4.3f + k * 1.4f, 0.06f, 0.95f, 0.14f, body);
                        m.B(x, 0.85f, 0, 0.04f, 0.18f, 9.42f, s_China);
                    }
                    m.B(-1.24f, 1.4f, 3.7f, 0.05f, 1.9f, 1f, body * 0.6f);
                    foreach (float x in new[] { -0.95f, 0.95f })
                    {
                        m.B(x, 0.75f, 4.72f, 0.36f, 0.22f, 0.05f, s_China);
                        m.B(x, 0.75f, -4.72f, 0.3f, 0.22f, 0.05f, Rgb(0.5f, 0.1f, 0.08f));
                    }
                    m.B(0, 2.6f, 4.72f, 1.5f, 0.26f, 0.05f, Rgb(0.1f, 0.1f, 0.1f));
                    m.B(0, 0.42f, 4.75f, 2.5f, 0.22f, 0.12f, iron); m.B(0, 0.42f, -4.75f, 2.5f, 0.22f, 0.12f, iron);
                    m.Wheels(1.12f, 0.48f, 0.3f, 3f, -2.9f);
                    break;
                }
                case PlanProp.Truck:
                {
                    var cab = paint;
                    m.B(0, 0.62f, -0.2f, 1.1f, 0.24f, 6.8f, iron);
                    m.B(0, 1.3f, 2.6f, 2.2f, 1.2f, 1.7f, cab);
                    m.B(0, 2.2f, 2.45f, 2.1f, 0.7f, 1.35f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 2.6f, 2.4f, 2.15f, 0.14f, 1.45f, cab * 1.1f);
                    foreach (float x in new[] { -1.02f, 1.02f }) foreach (float z in new[] { 1.8f, 3.1f }) m.B(x, 2.2f, z, 0.1f, 0.75f, 0.1f, cab);
                    if (m.V % 2 == 0)
                    {
                        // 천을 씌운 짐칸
                        m.B(0, 1f, -1f, 2.3f, 0.5f, 5f, wood, Surf.Wood);
                        m.B(0, 1.95f, -1f, 2.25f, 1.45f, 4.9f, Rgb(0.4f, 0.44f, 0.33f), Surf.Plaster);
                        for (int k = 0; k < 5; k++) m.B(0, 1.97f, -3.3f + k * 1.15f, 2.32f, 1.5f, 0.08f, Rgb(0.33f, 0.37f, 0.28f), Surf.Plaster);
                    }
                    else
                    {
                        m.B(0, 0.86f, -1f, 2.35f, 0.14f, 5f, wood, Surf.Wood);
                        foreach (float x in new[] { -1.14f, 1.14f }) m.B(x, 1.25f, -1f, 0.07f, 0.65f, 5f, wood * 0.85f, Surf.Wood);
                        m.B(0, 1.25f, -3.47f, 2.35f, 0.65f, 0.07f, wood * 0.85f, Surf.Wood);
                        m.B(-0.5f, 1.35f, 0.4f, 1f, 0.85f, 1.2f, Rgb(0.66f, 0.52f, 0.36f), Surf.Plaster, 0, 8);
                        m.C(0.55f, 1.4f, -0.4f, 0.95f, 0.32f, 0.32f, s_Rusty, Surf.Metal, 0, 0, 12);
                        m.C(0.5f, 1.4f, -1.3f, 0.95f, 0.32f, 0.32f, Rgb(0.25f, 0.4f, 0.48f), Surf.Metal, 0, 0, 12);
                    }
                    foreach (float x in new[] { -0.8f, 0.8f }) m.B(x, 1f, 3.47f, 0.34f, 0.24f, 0.05f, s_China);
                    m.B(0, 1.05f, 3.46f, 1.1f, 0.5f, 0.04f, iron);
                    m.B(0, 0.6f, 3.55f, 2.3f, 0.24f, 0.14f, iron);
                    m.Wheels(1f, 0.48f, 0.32f, 2.6f, -1.6f, -2.7f);
                    break;
                }
                case PlanProp.Mailbox:
                    m.Legs(0.2f, 0.15f, 0.3f, 0.07f, iron);
                    m.B(0, 0.7f, 0, 0.58f, 0.85f, 0.48f, Rgb(0.62f, 0.17f, 0.14f));
                    m.C(0, 1.1f, 0, 0.56f, 0.24f, 0.24f, Rgb(0.62f, 0.17f, 0.14f), Surf.Metal, 0, 90, 12);
                    m.B(0, 0.98f, -0.25f, 0.4f, 0.05f, 0.03f, Rgb(0.08f, 0.08f, 0.08f)); m.B(0, 0.72f, -0.25f, 0.32f, 0.2f, 0.02f, s_China);
                    break;
                case PlanProp.Hydrant:
                    m.C(0, 0.05f, 0, 0.1f, 0.2f, 0.2f, iron);
                    m.C(0, 0.38f, 0, 0.6f, 0.13f, 0.13f, Rgb(0.65f, 0.2f, 0.14f));
                    m.S(0, 0.7f, 0, 0.3f, 0.24f, 0.3f, Rgb(0.65f, 0.2f, 0.14f), Surf.Metal);
                    m.C(0, 0.46f, 0, 0.42f, 0.07f, 0.07f, Rgb(0.72f, 0.66f, 0.5f), Surf.Metal, 0, 90, 8);
                    break;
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
                case PlanProp.Sandbags:
                    for (int r = 0; r < 4; r++)
                        for (int k = 0; k < (r % 2 == 0 ? 5 : 4); k++)
                            foreach (float z in r < 2 ? new[] { -0.2f, 0.2f } : new[] { 0f })
                                m.S(-1.04f + k * 0.52f + (r % 2) * 0.26f, 0.14f + r * 0.24f, z, 0.62f, 0.3f, 0.46f, Rgb(0.56f, 0.5f, 0.37f) * (0.88f + (k * 7 + r * 5) % 4 * 0.06f), Surf.Plaster, 0.08f, false, k + r);
                    break;
                case PlanProp.BarbedWire:
                    foreach (float x in new[] { -1.4f, 0f, 1.4f }) { m.B(x, 0.45f, 0, 0.07f, 1.1f, 0.07f, wood * 0.8f, Surf.Wood, 38); m.B(x, 0.45f, 0, 0.07f, 1.1f, 0.07f, wood * 0.8f, Surf.Wood, -38); }
                    m.B(0, 0.46f, 0, 3f, 0.06f, 0.06f, wood * 0.8f, Surf.Wood);
                    for (int k = 0; k < 15; k++)
                        for (int q = 0; q < 6; q++)
                        {
                            float a = q * 60f * Mathf.Deg2Rad, r = 0.38f;
                            m.B(-1.4f + k * 0.2f, 0.46f + Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0.018f, 0.018f, 0.4f, Rgb(0.44f, 0.42f, 0.4f), Surf.Metal, q * -60f + 90f, 14);
                        }
                    break;
                case PlanProp.Billboard:
                {
                    var bg = Pick(Rgb(0.78f, 0.52f, 0.5f), Rgb(0.36f, 0.52f, 0.62f), Rgb(0.76f, 0.68f, 0.44f), Rgb(0.45f, 0.58f, 0.42f));
                    foreach (float x in new[] { -1.8f, 1.8f }) { m.B(x, 1.5f, 0.1f, 0.2f, 3f, 0.2f, iron); m.B(x, 1.4f, 0.5f, 0.1f, 3f, 0.1f, iron, Surf.Metal, 14); }
                    m.B(0, 3.7f, 0, 5f, 2.6f, 0.14f, iron);
                    m.B(0, 3.7f, -0.08f, 4.8f, 2.4f, 0.03f, bg, Surf.Plaster);
                    // 웃는 인형 광고
                    m.C(-1.35f, 3.75f, -0.11f, 0.03f, 0.75f, 0.75f, Rgb(0.32f, 0.22f, 0.2f), Surf.Plaster, 90, 0, 16);
                    m.C(-1.35f, 3.65f, -0.13f, 0.03f, 0.56f, 0.56f, s_Skin, Surf.Plaster, 90, 0, 16);
                    foreach (float x in new[] { -1.55f, -1.15f }) m.B(x, 3.68f, -0.16f, 0.1f, 0.18f, 0.02f, Rgb(0.15f, 0.14f, 0.2f), Surf.Plaster);
                    foreach (float y in new[] { 4.2f, 3.75f, 3.4f }) m.B(1.05f, y, -0.11f, y > 4 ? 2.1f : 1.6f, y > 4 ? 0.34f : 0.14f, 0.02f, s_China, Surf.Plaster);
                    m.B(0.9f, 2.9f, -0.12f, 1.7f, 0.5f, 0.02f, bg * 0.6f, Surf.Plaster, 0, 0, 9); // 찢겨 늘어진 종이
                    break;
                }
                case PlanProp.PowerBox:
                    m.B(0, 0.08f, 0, 1.6f, 0.16f, 1.1f, Rgb(0.5f, 0.5f, 0.48f), Surf.Concrete);
                    m.B(0, 0.92f, 0, 1.45f, 1.55f, 0.92f, Rgb(0.44f, 0.5f, 0.45f));
                    m.B(0, 1.74f, 0, 1.55f, 0.1f, 1.04f, Rgb(0.36f, 0.42f, 0.38f));
                    foreach (float z in new[] { -0.47f, 0.47f })
                    {
                        m.B(0, 0.92f, z, 0.03f, 1.45f, 0.02f, Rgb(0.2f, 0.24f, 0.22f));
                        m.B(0.38f, 1.25f, z, 0.3f, 0.3f, 0.02f, Rgb(0.78f, 0.64f, 0.18f), Surf.Plaster, 0, 0, 45);
                        for (int k = 0; k < 4; k++) m.B(-0.38f, 0.45f + k * 0.09f, z, 0.45f, 0.04f, 0.03f, Rgb(0.2f, 0.24f, 0.22f));
                    }
                    break;
                case PlanProp.Generator:
                    m.B(0, 0.16f, 0, 2f, 0.14f, 1f, iron);
                    m.B(-0.35f, 0.72f, 0, 1.15f, 0.95f, 0.9f, Pick(Rgb(0.7f, 0.56f, 0.2f), Rgb(0.36f, 0.45f, 0.36f), Rgb(0.6f, 0.28f, 0.2f)));
                    for (int k = 0; k < 5; k++) foreach (float z in new[] { -0.46f, 0.46f }) m.B(-0.35f, 0.5f + k * 0.11f, z, 0.8f, 0.05f, 0.03f, Rgb(0.15f, 0.15f, 0.15f));
                    m.C(0.6f, 0.62f, 0, 0.7f, 0.33f, 0.33f, steel * 0.8f, Surf.Metal, 90, 0, 12);
                    m.C(-0.7f, 1.22f, 0.2f, 0.5f, 0.06f, 0.06f, s_Rusty);
                    foreach (float z in new[] { -0.52f, 0.52f }) { m.B(0, 1.15f, z, 2f, 0.05f, 0.05f, iron); foreach (float x in new[] { -0.97f, 0.97f }) m.B(x, 0.65f, z, 0.05f, 1f, 0.05f, iron); }
                    break;
                case PlanProp.WaterTower:
                    for (int k = 0; k < 4; k++) m.B((k % 2 * 2 - 1) * 1.55f, 3f, (k / 2 * 2 - 1) * 1.55f, 0.22f, 6.1f, 0.22f, s_Rusty, Surf.Metal, (k / 2 * 2 - 1) * 4f, 0, (k % 2 * 2 - 1) * -4f);
                    foreach (float y in new[] { 1.8f, 4f })
                        foreach (float s in new[] { -1f, 1f }) { float q = 1.72f - y * 0.05f; m.B(0, y, s * q, q * 2f, 0.12f, 0.12f, s_Rusty); m.B(s * q, y, 0, 0.12f, 0.12f, q * 2f, s_Rusty); m.B(0, y - 0.9f, s * q, 0.08f, 3.6f, 0.08f, s_Rusty, Surf.Metal, 0, 0, 62); }
                    m.C(0, 6.05f, 0, 0.18f, 2.15f, 2.15f, iron, Surf.Metal, 0, 0, 18);
                    m.C(0, 7.4f, 0, 2.6f, 1.9f, 1.9f, Pick(Rgb(0.55f, 0.6f, 0.6f), Rgb(0.58f, 0.42f, 0.32f)), Surf.Metal, 0, 0, 20);
                    foreach (float y in new[] { 6.6f, 7.5f, 8.3f }) m.C(0, y, 0, 0.09f, 1.94f, 1.94f, iron, Surf.Metal, 0, 0, 20);
                    m.C(0, 9.05f, 0, 0.75f, 2.05f, 0.15f, Rgb(0.42f, 0.34f, 0.3f), Surf.Metal, 0, 0, 20);
                    m.C(0, 3f, 0, 6f, 0.14f, 0.14f, iron);
                    break;
                case PlanProp.RadioTower:
                    for (int lv = 0; lv < 6; lv++)
                    {
                        float a = 1.35f - lv * 0.2f, y = lv * 2.4f;
                        var col = lv % 2 == 0 ? Rgb(0.62f, 0.2f, 0.16f) : Rgb(0.8f, 0.79f, 0.75f);
                        for (int k = 0; k < 4; k++) m.B((k % 2 * 2 - 1) * (a - 0.1f), y + 1.2f, (k / 2 * 2 - 1) * (a - 0.1f), 0.13f, 2.45f, 0.13f, col, Surf.Metal, (k / 2 * 2 - 1) * 4.7f, 0, (k % 2 * 2 - 1) * -4.7f);
                        foreach (float s in new[] { -1f, 1f })
                        {
                            m.B(0, y + 2.3f, s * (a - 0.2f), a * 2f - 0.4f, 0.08f, 0.08f, col); m.B(s * (a - 0.2f), y + 2.3f, 0, 0.08f, 0.08f, a * 2f - 0.4f, col);
                            // 층마다 폭이 달라 살대 길이와 기울기를 폭에 맞춘다
                            float brace = Mathf.Sqrt(4f * (a - 0.15f) * (a - 0.15f) + 2.1f * 2.1f), lean = Mathf.Atan2(2f * (a - 0.15f), 2.1f) * Mathf.Rad2Deg;
                            m.B(0, y + 1.2f, s * (a - 0.1f), 0.05f, brace, 0.05f, col * 0.85f, Surf.Metal, 0, 0, s * lean); m.B(s * (a - 0.1f), y + 1.2f, 0, 0.05f, brace, 0.05f, col * 0.85f, Surf.Metal, s * lean);
                        }
                    }
                    m.C(0, 15.4f, 0, 2f, 0.05f, 0.03f, iron);
                    m.C(0.6f, 11f, -0.3f, 0.2f, 0.7f, 0.25f, s_China, Surf.Metal, 80, 0, 14);
                    m.C(-0.6f, 8.4f, 0.4f, 0.2f, 0.55f, 0.2f, s_China, Surf.Metal, -80, 0, 14);
                    break;
                case PlanProp.PalletStack:
                    for (int lv = 0; lv < 6; lv++)
                    {
                        float y = 0.03f + lv * 0.155f, yaw = (lv * 7 + m.V * 5) % 9 - 4;
                        for (int k = 0; k < 5; k++) m.B(-0.5f + k * 0.25f, y + 0.1f, 0, 0.17f, 0.03f, 1.2f, wood * (1.05f + (k + lv) % 3 * 0.08f), Surf.Wood, 0, yaw);
                        foreach (float z in new[] { -0.5f, 0f, 0.5f }) m.B(0, y + 0.04f, z, 1.18f, 0.09f, 0.1f, wood * 0.9f, Surf.Wood, 0, yaw);
                    }
                    break;
                case PlanProp.PipeStack:
                    for (int r = 0; r < 3; r++) for (int k = 0; k < 4 - r; k++)
                        m.C(-1.17f + k * 0.78f + r * 0.39f, 0.39f + r * 0.34f * 1.0f, 0, 6f, 0.36f, 0.36f, Pick(Rgb(0.55f, 0.55f, 0.52f), s_Rusty, Rgb(0.4f, 0.48f, 0.5f)) * (0.9f + (k + r) % 3 * 0.07f), Surf.Metal, 90, 0, 12, Rgb(0.09f, 0.09f, 0.09f));
                    foreach (float z in new[] { -2f, 2f }) foreach (float x in new[] { -1.56f, 1.56f }) m.B(x, 0.45f, z, 0.1f, 0.9f, 0.12f, wood, Surf.Wood);
                    break;
                case PlanProp.Excavator:
                {
                    var y = Rgb(0.75f, 0.56f, 0.16f);
                    foreach (float x in new[] { -1f, 1f })
                    {
                        m.B(x, 0.42f, -0.4f, 0.5f, 0.6f, 3f, Rgb(0.14f, 0.14f, 0.14f));
                        foreach (float z in new[] { -1.9f, 1.1f }) m.C(x, 0.42f, z, 0.5f, 0.32f, 0.32f, Rgb(0.14f, 0.14f, 0.14f), Surf.Metal, 0, 90, 12);
                        for (int k = 0; k < 4; k++) m.C(x * 1.26f, 0.4f, -1.6f + k * 0.8f, 0.05f, 0.2f, 0.2f, iron, Surf.Metal, 0, 90, 9);
                    }
                    m.B(0, 1.25f, -0.7f, 2.3f, 0.95f, 2.4f, y);
                    m.B(0, 1.45f, -2f, 2.2f, 0.7f, 0.5f, iron);
                    m.B(-0.6f, 2.2f, 0.05f, 1f, 1.25f, 1.2f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.B(-0.6f, 2.84f, 0.05f, 1.08f, 0.1f, 1.3f, y);
                    foreach (float x in new[] { -1.08f, -0.12f }) foreach (float z in new[] { -0.52f, 0.62f }) m.B(x, 2.2f, z, 0.08f, 1.25f, 0.08f, y);
                    m.B(0.45f, 2.15f, 1.2f, 0.36f, 0.4f, 2.4f, y, Surf.Metal, -38);
                    m.B(0.45f, 1.9f, 2.45f, 0.3f, 0.34f, 2f, y, Surf.Metal, 62);
                    m.B(0.45f, 0.62f, 2.5f, 0.9f, 0.7f, 0.5f, iron, Surf.Metal, 20);
                    for (int k = 0; k < 4; k++) m.B(0.12f + k * 0.22f, 0.24f, 2.62f, 0.08f, 0.22f, 0.1f, steel, Surf.Metal, 20);
                    break;
                }
                case PlanProp.Tractor:
                {
                    var c = Pick(Rgb(0.6f, 0.2f, 0.15f), Rgb(0.24f, 0.42f, 0.3f));
                    m.B(0, 0.95f, 0.8f, 0.8f, 0.7f, 1.7f, c);
                    m.B(0, 0.95f, 1.67f, 0.7f, 0.55f, 0.05f, iron);
                    m.B(0, 0.75f, -0.6f, 0.9f, 0.4f, 1.2f, iron);
                    m.B(0, 1.12f, -0.75f, 0.6f, 0.12f, 0.55f, Rgb(0.15f, 0.14f, 0.13f)); m.B(0, 1.4f, -1.02f, 0.6f, 0.5f, 0.1f, Rgb(0.15f, 0.14f, 0.13f), Surf.Metal, 10);
                    foreach (float x in new[] { -0.72f, 0.72f }) m.B(x, 1.42f, -0.75f, 0.42f, 0.08f, 1.3f, c);
                    m.Wheels(0.72f, 0.66f, 0.38f, -0.75f); m.Wheels(0.6f, 0.38f, 0.24f, 1.3f);
                    m.C(0.25f, 1.7f, 0.9f, 0.9f, 0.05f, 0.05f, iron);
                    m.C(0, 1.45f, -0.05f, 0.04f, 0.22f, 0.22f, Rgb(0.1f, 0.1f, 0.1f), Surf.Metal, 35);
                    m.Legs(0.5f, 0.42f, 1f, 0.05f, iron, Surf.Metal, 1.15f); m.B(0, 2.16f, -0.0f, 1.2f, 0.06f, 1.1f, c);
                    break;
                }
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
                case PlanProp.JungleGym:
                    foreach (float x in new[] { -1.2f, 0f, 1.2f }) foreach (float z in new[] { -1.2f, 0f, 1.2f }) m.C(x, x == 0 && z == 0 ? 1.15f : 0.8f, z, x == 0 && z == 0 ? 2.3f : 1.6f, 0.035f, 0.035f, paint, Surf.Metal, 0, 0, 6);
                    foreach (float y in new[] { 0.8f, 1.58f })
                        foreach (float s in new[] { -1.2f, 0f, 1.2f }) { m.B(s, y, 0, 0.06f, 0.06f, 2.4f, y > 1 ? Rgb(0.76f, 0.62f, 0.24f) : paint); m.B(0, y, s, 2.4f, 0.06f, 0.06f, y > 1 ? Rgb(0.76f, 0.62f, 0.24f) : paint); }
                    foreach (float s in new[] { -0.6f, 0.6f }) { m.B(s, 1.94f, 0, 1.4f, 0.05f, 0.05f, paint, Surf.Metal, 0, 0, s > 0 ? -31 : 31); m.B(0, 1.94f, s, 0.05f, 0.05f, 1.4f, paint, Surf.Metal, s > 0 ? 31 : -31); }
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
                case PlanProp.CableReel:
                    foreach (float z in new[] { -0.42f, 0.42f }) { m.C(0, 0.7f, z, 0.09f, 0.7f, 0.7f, wood * 1.1f, Surf.Wood, 90, 0, 16); m.C(0, 0.7f, z * 1.08f, 0.05f, 0.14f, 0.14f, iron, Surf.Metal, 90); }
                    m.C(0, 0.7f, 0, 0.78f, m.V % 2 == 0 ? 0.52f : 0.3f, m.V % 2 == 0 ? 0.52f : 0.3f, m.V % 2 == 0 ? Rgb(0.12f, 0.12f, 0.13f) : wood, Surf.Metal, 90, 0, 14);
                    break;

                case PlanProp.PicketFence:
                {
                    var c = m.V < 2 ? Rgb(0.78f, 0.76f, 0.7f) : Rgb(0.5f, 0.4f, 0.3f);
                    foreach (float x in new[] { -1.95f, 0f, 1.95f }) m.B(x, 0.58f, 0, 0.12f, 1.16f, 0.12f, c * 0.85f, Surf.Wood);
                    foreach (float y in new[] { 0.32f, 0.82f }) m.B(0, y, 0.05f, 3.95f, 0.08f, 0.04f, c * 0.92f, Surf.Wood);
                    for (int k = 0; k < 17; k++)
                    {
                        int q = (k * 7 + m.V * 5) % 17;
                        if (q == 0) continue;           // 빠진 판자
                        float h = 0.98f + q % 3 * 0.04f;
                        m.B(-1.84f + k * 0.23f, h * 0.5f + 0.04f, 0.085f, 0.13f, h, 0.025f, c * (0.94f + q % 4 * 0.03f), Surf.Wood, 0, 0, q == 5 ? 9 : 0);
                    }
                    break;
                }
                case PlanProp.WireFence:
                {
                    var c = Rgb(0.46f, 0.48f, 0.48f);
                    foreach (float x in new[] { -1.95f, 0f, 1.95f }) m.C(x, 0.85f, 0, 1.7f, 0.04f, 0.04f, c, Surf.Metal, 0, 0, 6);
                    foreach (float y in new[] { 0.1f, 1.62f }) m.B(0, y, 0, 3.9f, 0.05f, 0.05f, c);
                    for (int k = 0; k < 19; k++) m.B(-1.85f + k * 0.205f, 0.86f, 0.01f, 0.012f, m.V == 0 && k > 11 && k < 15 ? 0.8f : 1.5f, 0.012f, c * 0.85f, Surf.Metal, 0, 0, 0, 0f);
                    for (int k = 0; k < 6; k++) m.B(0, 0.32f + k * 0.22f, 0.01f, 3.9f, 0.012f, 0.012f, c * 0.85f, Surf.Metal, 0, 0, 0, 0f);
                    if (m.V == 1) { m.B(0.9f, 1.05f, -0.04f, 0.7f, 0.45f, 0.02f, Rgb(0.76f, 0.62f, 0.2f), Surf.Plaster); m.B(0.9f, 1.05f, -0.055f, 0.5f, 0.08f, 0.02f, Rgb(0.12f, 0.12f, 0.12f), Surf.Plaster); }
                    break;
                }

                // ── 집 안 ──
                case PlanProp.Toilet:
                    m.C(0, 0.2f, -0.1f, 0.4f, 0.16f, 0.22f, s_China, Surf.Plaster); m.C(0, 0.42f, -0.12f, 0.06f, 0.26f, 0.26f, s_China * 1.04f, Surf.Plaster, 0, 0, 14); m.C(0, 0.455f, -0.12f, 0.02f, 0.17f, 0.17f, Rgb(0.35f, 0.45f, 0.46f), Surf.Plaster, 0, 0, 12);
                    m.B(0, 0.62f, 0.27f, 0.48f, 0.42f, 0.22f, s_China, Surf.Plaster); m.B(0, 0.85f, 0.27f, 0.52f, 0.05f, 0.25f, s_China * 0.95f, Surf.Plaster); m.B(0, 0.68f, 0.17f, 0.42f, 0.44f, 0.04f, s_China * 0.92f, Surf.Plaster, -8);
                    break;
                case PlanProp.Sink:
                    m.B(0, 0.42f, 0.03f, 1.36f, 0.78f, 0.48f, Rgb(0.56f, 0.5f, 0.42f), Surf.Wood); m.B(0, 0.84f, 0, 1.4f, 0.08f, 0.54f, s_China, Surf.Plaster);
                    m.C(0, 0.885f, -0.03f, 0.02f, 0.2f, 0.2f, Rgb(0.6f, 0.66f, 0.66f), Surf.Plaster, 0, 0, 12); m.C(0, 0.98f, 0.17f, 0.2f, 0.025f, 0.025f, steel, Surf.Metal, 0, 0, 6); m.B(0, 1.07f, 0.1f, 0.04f, 0.03f, 0.18f, steel);
                    m.B(0, 1.1f, 0.25f, 1f, 0.4f, 0.03f, Rgb(0.55f, 0.66f, 0.68f), Surf.Metal, 0, 0, 0, 0f); m.C(0.45f, 0.95f, 0.05f, 0.14f, 0.05f, 0.04f, paint, Surf.Plaster);
                    break;
                case PlanProp.Bathtub:
                    m.B(0, 0.3f, 0, 1f, 0.6f, 2f, s_China, Surf.Plaster); m.B(0, 0.6f, 0, 1.04f, 0.06f, 2.04f, s_China * 1.04f, Surf.Plaster);
                    m.B(0, 0.632f, 0, 0.74f, 0.01f, 1.72f, m.V % 2 == 0 ? Rgb(0.42f, 0.55f, 0.55f) : Rgb(0.66f, 0.66f, 0.62f), Surf.Plaster, tex: 0.2f); m.C(0, 0.74f, 0.9f, 0.24f, 0.03f, 0.03f, steel, Surf.Metal, 0, 0, 6); m.B(0, 0.84f, 0.8f, 0.05f, 0.04f, 0.24f, steel);
                    if (m.V == 1) m.S(0.1f, 0.66f, -0.5f, 0.16f, 0.13f, 0.2f, Rgb(0.82f, 0.68f, 0.24f));
                    break;
                case PlanProp.Washer:
                    m.B(0, 0.47f, 0, 0.74f, 0.92f, 0.66f, s_China, Surf.Metal); m.B(0, 0.85f, -0.34f, 0.7f, 0.12f, 0.02f, Rgb(0.6f, 0.62f, 0.62f));
                    m.C(0, 0.45f, -0.34f, 0.04f, 0.25f, 0.25f, steel, Surf.Metal, 90, 0, 16); m.C(0, 0.45f, -0.35f, 0.04f, 0.19f, 0.19f, s_Glass, Surf.Metal, 90, 0, 16); m.C(0.24f, 0.86f, -0.35f, 0.04f, 0.045f, 0.045f, iron, Surf.Metal, 90, 0, 8);
                    if (m.V % 2 == 0) { m.B(-0.1f, 1f, 0, 0.45f, 0.14f, 0.4f, Rgb(0.62f, 0.7f, 0.72f), Surf.Plaster, 0, 12); }
                    break;
                case PlanProp.Piano:
                {
                    var c = Pick(Rgb(0.13f, 0.11f, 0.11f), Rgb(0.34f, 0.2f, 0.13f));
                    m.B(0, 0.65f, 0.16f, 1.6f, 1.24f, 0.36f, c, Surf.Wood); m.B(0, 1.28f, 0.14f, 1.64f, 0.05f, 0.44f, c * 1.2f, Surf.Wood); m.B(0, 0.68f, -0.16f, 1.56f, 0.12f, 0.34f, c, Surf.Wood);
                    m.B(0, 0.75f, -0.18f, 1.36f, 0.02f, 0.2f, s_China, Surf.Plaster, tex: 0f); for (int k = 0; k < 14; k++) if (k % 7 != 2 && k % 7 != 6) m.B(-0.6f + k * 0.092f, 0.765f, -0.13f, 0.035f, 0.02f, 0.11f, Rgb(0.05f, 0.05f, 0.05f), Surf.Plaster, tex: 0f);
                    foreach (float x in new[] { -0.72f, 0.72f }) m.B(x, 0.32f, -0.24f, 0.09f, 0.64f, 0.09f, c, Surf.Wood); m.B(0, 1f, -0.04f, 0.5f, 0.3f, 0.02f, s_Linen, Surf.Plaster, -12);
                    break;
                }
                case PlanProp.Television:
                    m.B(0, 0.25f, 0, 1.6f, 0.5f, 0.48f, wood, Surf.Wood); m.B(0, 0.25f, -0.245f, 0.02f, 0.42f, 0.01f, wood * 0.6f, Surf.Wood);
                    m.B(0, 0.85f, 0.03f, 0.95f, 0.66f, 0.4f, Rgb(0.16f, 0.15f, 0.15f)); m.B(-0.08f, 0.86f, -0.18f, 0.68f, 0.5f, 0.03f, Rgb(0.2f, 0.27f, 0.28f), Surf.Metal, 0, 0, 0, 0f); m.C(0.37f, 0.95f, -0.18f, 0.03f, 0.05f, 0.05f, steel, Surf.Metal, 90, 0, 8);
                    m.B(-0.1f, 1.3f, 0.05f, 0.02f, 0.4f, 0.02f, steel, Surf.Metal, 0, 0, 28); m.B(0.1f, 1.3f, 0.05f, 0.02f, 0.4f, 0.02f, steel, Surf.Metal, 0, 0, -28);
                    break;
                case PlanProp.SchoolDesk:
                    m.B(0, 0.72f, -0.22f, 0.74f, 0.05f, 0.5f, wood * 1.4f, Surf.Wood); m.Legs(0.32f, 0.18f, 0.7f, 0.04f, iron, Surf.Metal);
                    m.B(0, 0.44f, 0.32f, 0.42f, 0.04f, 0.38f, wood * 1.3f, Surf.Wood); m.B(0, 0.68f, 0.5f, 0.42f, 0.26f, 0.04f, wood * 1.3f, Surf.Wood); foreach (float x in new[] { -0.18f, 0.18f }) { m.B(x, 0.4f, 0.5f, 0.03f, 0.8f, 0.03f, iron); m.B(x, 0.22f, 0.16f, 0.03f, 0.44f, 0.03f, iron); }
                    if (m.V < 2) m.B(0.1f, 0.755f, -0.22f, 0.24f, 0.02f, 0.3f, paint, Surf.Plaster, 0, 14);
                    break;
                case PlanProp.ServerRack:
                    m.B(0, 1.05f, 0, 0.88f, 2.1f, 0.88f, Rgb(0.14f, 0.15f, 0.17f));
                    for (int k = 0; k < 9; k++) { m.B(0, 0.3f + k * 0.2f, -0.445f, 0.74f, 0.15f, 0.02f, Rgb(0.26f, 0.28f, 0.3f)); for (int q = 0; q < 3; q++) m.B(-0.3f + q * 0.07f, 0.3f + k * 0.2f, -0.46f, 0.03f, 0.03f, 0.01f, (k * 2 + q + m.V) % 4 == 0 ? Rgb(0.95f, 0.45f, 0.2f) : Rgb(0.3f, 0.85f, 0.5f), Surf.Plaster, tex: 0f); }
                    m.B(0.25f, 2.14f, 0, 0.2f, 0.1f, 0.6f, iron);
                    break;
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
                case PlanProp.CashDesk:
                    m.B(0, 0.45f, 0, 1.8f, 0.9f, 0.75f, paint * 0.85f, Surf.Wood); m.B(0, 0.93f, 0, 1.86f, 0.06f, 0.8f, wood * 1.2f, Surf.Wood);
                    m.B(-0.45f, 1.04f, 0.02f, 0.46f, 0.16f, 0.44f, Rgb(0.26f, 0.27f, 0.28f)); m.B(-0.45f, 1.17f, 0.1f, 0.4f, 0.16f, 0.12f, Rgb(0.5f, 0.6f, 0.5f), Surf.Metal, 20); m.B(0.5f, 0.98f, 0, 0.3f, 0.05f, 0.22f, s_Linen, Surf.Plaster, 0, 15);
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
                case PlanProp.Workbench:
                    m.B(0, 0.86f, 0, 2.2f, 0.1f, 0.8f, wood * 1.1f, Surf.Wood); m.Legs(1f, 0.32f, 0.82f, 0.12f, wood * 0.8f, Surf.Wood); m.B(0, 0.3f, 0, 2f, 0.05f, 0.66f, wood * 0.9f, Surf.Wood);
                    m.B(0.8f, 1f, -0.25f, 0.24f, 0.18f, 0.3f, iron); m.B(0.8f, 1.05f, -0.42f, 0.16f, 0.12f, 0.06f, steel); m.B(-0.6f, 1.02f, 0.1f, 0.5f, 0.22f, 0.26f, Rgb(0.6f, 0.2f, 0.16f)); m.B(-0.6f, 1.15f, 0.1f, 0.3f, 0.04f, 0.04f, steel);
                    m.B(0.1f, 0.93f, -0.1f, 0.05f, 0.03f, 0.36f, wood * 1.5f, Surf.Wood, 0, 40); m.B(0.22f, 0.94f, 0.04f, 0.16f, 0.06f, 0.06f, steel, Surf.Metal, 0, 40); m.B(-0.4f, 0.44f, 0, 0.6f, 0.26f, 0.45f, Rgb(0.6f, 0.48f, 0.34f), Surf.Plaster); m.C(0.4f, 0.46f, 0, 0.28f, 0.14f, 0.14f, paint);
                    break;
                case PlanProp.BunkBed:
                    m.Legs(0.46f, 1f, 1.8f, 0.07f, steel * 0.8f);
                    foreach (float y in new[] { 0.42f, 1.32f })
                    {
                        m.B(0, y - 0.1f, 0, 0.98f, 0.07f, 2.05f, steel * 0.7f); m.B(0, y, 0, 0.9f, 0.14f, 1.95f, s_Linen * 0.92f, Surf.Plaster); m.B(0, y + 0.09f, -0.3f, 0.93f, 0.05f, 1.2f, y < 1 ? paint * 0.8f : Rgb(0.42f, 0.48f, 0.4f), Surf.Plaster, 0, 2); m.B(0, y + 0.12f, 0.75f, 0.6f, 0.1f, 0.34f, s_Linen, Surf.Plaster);
                    }
                    foreach (float x in new[] { -0.46f, 0.46f }) m.B(x, 1.6f, 0.3f, 0.04f, 0.04f, 1.4f, steel * 0.8f); for (int k = 0; k < 5; k++) m.B(-0.5f, 0.25f + k * 0.28f, -0.8f, 0.04f, 0.04f, 0.36f, steel); break;

                // ── 비행장과 눈밭 ──
                case PlanProp.Airliner:
                {
                    var white = Rgb(0.8f, 0.81f, 0.8f); var line = Pick(Rgb(0.2f, 0.36f, 0.52f), Rgb(0.62f, 0.24f, 0.2f), Rgb(0.26f, 0.44f, 0.36f), Rgb(0.66f, 0.5f, 0.24f)); var wing = Rgb(0.6f, 0.62f, 0.63f);
                    m.C(0, 2.2f, -0.6f, 19f, 1.55f, 1.55f, white, Surf.Metal, 90, 0, 18);
                    m.S(0, 2.15f, 8.9f, 3.08f, 3.05f, 6.4f, white, Surf.Metal);
                    m.C(0, 2.5f, -11.6f, 3.2f, 0.35f, 1.55f, white, Surf.Metal, 90, 0, 18);
                    m.B(0, 2.72f, 11.05f, 1.7f, 0.42f, 0.9f, s_Glass, Surf.Metal, 28, 0, 0, 0f);
                    foreach (float x in new[] { -1f, 1f })
                    {
                        m.B(x * 1.53f, 2.05f, -0.8f, 0.06f, 0.3f, 18.6f, line);
                        for (int k = 0; k < 13; k++) if (k != 4) m.B(x * 1.5f, 2.62f, 6.6f - k * 1.15f, 0.08f, 0.34f, 0.26f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                        m.B(x * 1.52f, 2.2f, 7.7f, 0.08f, 1.6f, 0.85f, white * 0.82f);
                        // 날개: 뒤로 젖혀져 있다
                        m.B(x * 4.4f, 1.72f, -1.2f, 6.4f, 0.24f, 3.2f, wing, Surf.Metal, 0, x * 16f, x * 3f);
                        m.B(x * 9.4f, 2f, -2.7f, 5f, 0.18f, 2f, wing, Surf.Metal, 0, x * 16f, x * 3f);
                        m.B(x * 11.8f, 2.35f, -3.5f, 0.12f, 0.7f, 1.4f, line);
                        // 꼬리 쪽 엔진
                        m.C(x * 2.1f, 2.65f, -7.6f, 3.4f, 0.55f, 0.5f, white * 0.9f, Surf.Metal, 90, 0, 14);
                        m.C(x * 2.1f, 2.65f, -5.86f, 0.1f, 0.4f, 0.4f, Rgb(0.1f, 0.1f, 0.11f), Surf.Metal, 90, 0, 14);
                        m.B(x * 1.6f, 2.65f, -7.6f, 0.7f, 0.16f, 1.6f, wing);
                        m.B(x * 2f, 6.1f, -12.4f, 3.6f, 0.14f, 1.5f, wing, Surf.Metal, 0, x * 14f);
                    }
                    m.B(0, 4.7f, -11.4f, 0.22f, 3.2f, 2.6f, line, Surf.Metal, -24);
                    foreach (var q in new[] { new Vector3(0, 0, 7.4f), new Vector3(-1.5f, 0, -2.4f), new Vector3(1.5f, 0, -2.4f) }) { m.B(q.x, 0.8f, q.z, 0.16f, 0.9f, 0.16f, iron); m.C(q.x - 0.2f, 0.36f, q.z, 0.22f, 0.36f, 0.36f, Rubber, Surf.Metal, 0, 90, 12); m.C(q.x + 0.2f, 0.36f, q.z, 0.22f, 0.36f, 0.36f, Rubber, Surf.Metal, 0, 90, 12); }
                    break;
                }
                case PlanProp.PlaneWreck:
                {
                    var white = Rgb(0.72f, 0.73f, 0.72f); var burnt = Rgb(0.13f, 0.12f, 0.12f); var line = Rgb(0.6f, 0.26f, 0.2f);
                    m.C(0, 1.45f, -0.6f, 8.4f, 1.6f, 1.6f, white, Surf.Metal, 90, 4, 16);
                    if (m.V % 2 == 0) { m.S(0, 1.4f, 3.7f, 3.1f, 3.0f, 3.6f, white * 0.95f, Surf.Metal, 0.05f); m.B(0, 2.1f, 4.9f, 1.7f, 0.4f, 0.7f, s_Glass, Surf.Metal, 30, 0, 0, 0f); }
                    else m.C(0, 1.45f, 3.7f, 0.5f, 1.62f, 1.5f, burnt, Surf.Metal, 90, 0, 16);
                    m.C(0, 1.45f, -4.95f, 0.5f, 1.5f, 1.63f, burnt, Surf.Metal, 90, 0, 16);
                    for (int k = 0; k < 7; k++) { float a = k * 0.9f; m.B(Mathf.Cos(a) * 1.45f, 1.45f + Mathf.Sin(a) * 1.3f, -5.4f, 0.4f, 0.12f, 0.9f + k % 3 * 0.3f, k % 2 == 0 ? burnt : white * 0.7f, Surf.Metal, k * 11 - 30, k * 17, a * 57f); }
                    foreach (float x in new[] { -1.6f, 1.6f }) { for (int k = 0; k < 6; k++) m.B(x, 1.95f, 2.4f - k * 1.1f, 0.06f, 0.34f, 0.26f, s_Glass, Surf.Metal, 0, 0, 0, 0f); m.B(x, 1.4f, -0.6f, 0.05f, 0.26f, 8.2f, line); }
                    m.B(2.4f, 0.4f, -1f, 2.6f, 0.2f, 2.8f, white * 0.8f, Surf.Metal, 6, 20, -14); m.B(-1.9f, 0.3f, 1.5f, 1.2f, 0.12f, 1.8f, burnt, Surf.Metal, 12, -30, 20);
                    break;
                }
                case PlanProp.PlaneTail:
                {
                    var white = Rgb(0.72f, 0.73f, 0.72f); var line = Rgb(0.6f, 0.26f, 0.2f); var burnt = Rgb(0.13f, 0.12f, 0.12f);
                    m.C(0, 1.4f, 0, 5.6f, 0.5f, 1.5f, white, Surf.Metal, 86, 0, 16); m.C(0, 1.25f, 2.9f, 0.5f, 1.52f, 1.42f, burnt, Surf.Metal, 90, 0, 16);
                    m.B(0.1f, 3.6f, -1.8f, 0.24f, 3.4f, 2.4f, line, Surf.Metal, -22, 0, 5); m.B(0.2f, 4.2f, -2.2f, 0.3f, 0.5f, 1.5f, white, Surf.Metal, -22, 0, 5);
                    m.B(1.6f, 2f, -2f, 2.6f, 0.14f, 1.4f, white * 0.85f, Surf.Metal, 0, 14, 8); m.B(-1.3f, 1.5f, -2f, 2f, 0.14f, 1.4f, white * 0.8f, Surf.Metal, 0, -14, 34);
                    break;
                }
                case PlanProp.SmallPlane:
                {
                    var body = Pick(Rgb(0.76f, 0.75f, 0.7f), Rgb(0.7f, 0.3f, 0.24f), Rgb(0.72f, 0.6f, 0.28f), Rgb(0.42f, 0.52f, 0.56f)); var line = Pick(Rgb(0.6f, 0.22f, 0.18f), s_China, Rgb(0.2f, 0.24f, 0.3f), s_China);
                    m.B(0, 1.15f, 1.1f, 1.1f, 1f, 2.6f, body); m.C(0, 1.25f, -1.7f, 3.2f, 0.16f, 0.52f, body, Surf.Metal, 90, 0, 10); m.B(0, 1.78f, 0.75f, 1.06f, 0.5f, 1.7f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.C(0, 1.12f, 2.65f, 0.6f, 0.46f, 0.3f, line, Surf.Metal, 90, 0, 12); m.S(0, 1.12f, 3.02f, 0.26f, 0.26f, 0.4f, iron); m.B(0, 1.12f, 3.05f, 0.14f, 1.9f, 0.05f, Rgb(0.14f, 0.13f, 0.12f), Surf.Wood, 0, 0, m.V * 37 + 12);
                    m.B(0, 2.12f, 0.75f, 9.8f, 0.14f, 1.35f, body * 1.04f); foreach (float x in new[] { -1f, 1f }) { m.B(x * 4.1f, 2.2f, 0.75f, 0.9f, 0.03f, 1.36f, line); m.B(x * 1.4f, 1.5f, 0.8f, 0.06f, 1.75f, 0.12f, iron, Surf.Metal, 0, 0, x * -52f); m.B(x * 0.57f, 1.1f, 0.4f, 0.03f, 0.16f, 3.6f, line); m.B(x * 0.55f, 0.55f, 1.1f, 0.08f, 0.7f, 0.1f, iron, Surf.Metal, 0, 0, x * 24f); m.C(x * 0.7f, 0.26f, 1.1f, 0.16f, 0.26f, 0.26f, Rubber, Surf.Metal, 0, 90, 10); }
                    m.B(0, 1.95f, -3f, 0.08f, 1.2f, 0.8f, line, Surf.Metal, -18); m.B(0, 1.35f, -3f, 2.6f, 0.07f, 0.7f, body); m.C(0, 0.14f, -2.9f, 0.1f, 0.14f, 0.14f, Rubber, Surf.Metal, 0, 90, 8); m.B(0, 0.6f, -2.9f, 0.06f, 0.9f, 0.06f, iron);
                    break;
                }
                case PlanProp.Helicopter:
                {
                    var body = Pick(Rgb(0.34f, 0.4f, 0.32f), Rgb(0.7f, 0.34f, 0.22f), Rgb(0.34f, 0.4f, 0.32f), Rgb(0.4f, 0.44f, 0.48f));
                    m.S(0, 1.4f, 1.6f, 2f, 1.9f, 3.6f, body, Surf.Metal); m.B(0, 1.45f, 0.4f, 1.9f, 1.6f, 2.4f, body); m.S(0, 1.55f, 2.4f, 1.7f, 1.3f, 2f, s_Glass, Surf.Metal);
                    m.C(0, 1.75f, -2.6f, 4.2f, 0.14f, 0.42f, body, Surf.Metal, 90, 0, 10); m.B(0, 2.35f, -4.5f, 0.1f, 1.5f, 0.8f, body * 0.85f, Surf.Metal, -24); m.C(0.14f, 2.2f, -4.5f, 0.05f, 0.62f, 0.62f, iron, Surf.Metal, 0, 90, 14);
                    m.B(0, 2.4f, 0.3f, 1f, 0.4f, 1.7f, body * 0.8f); m.C(0, 2.75f, 0.4f, 0.5f, 0.1f, 0.1f, iron); float turn = m.V * 23f + 15f; m.B(0, 2.98f, 0.4f, 9.6f, 0.05f, 0.3f, Rgb(0.16f, 0.16f, 0.17f), Surf.Metal, 0, turn, 1.2f); m.B(0, 2.96f, 0.4f, 0.3f, 0.05f, 9.6f, Rgb(0.16f, 0.16f, 0.17f), Surf.Metal, -1.2f, turn);
                    foreach (float x in new[] { -0.95f, 0.95f }) { m.B(x, 0.12f, 0.9f, 0.1f, 0.1f, 3.6f, iron); foreach (float z in new[] { 0f, 1.8f }) m.B(x * 0.9f, 0.45f, z, 0.08f, 0.7f, 0.08f, iron, Surf.Metal, 0, 0, x * 14f); m.B(x, 1.5f, 0.4f, 0.06f, 1.1f, 1.2f, body * 0.7f); m.B(x * 1.02f, 1.75f, 0.4f, 0.05f, 0.45f, 0.9f, s_Glass, Surf.Metal, 0, 0, 0, 0f); }
                    break;
                }
                case PlanProp.BoardingStairs:
                    m.Wheels(0.68f, 0.26f, 0.16f, -1.4f, 1.4f); m.B(0, 0.42f, 0, 1.4f, 0.16f, 3.8f, Rgb(0.7f, 0.58f, 0.26f));
                    for (int k = 0; k < 9; k++) m.B(0, 0.6f + k * 0.2f, -1.5f + k * 0.28f, 1.3f, 0.07f, 0.32f, steel);
                    m.B(0, 2.36f, 1.4f, 1.4f, 0.1f, 1.1f, steel); foreach (float x in new[] { -0.7f, 0.7f }) { m.B(x, 1.5f, -0.3f, 0.06f, 0.14f, 3.2f, s_China, Surf.Metal, -35.5f); m.B(x, 2.3f, -0.3f, 0.05f, 0.05f, 3.2f, s_China, Surf.Metal, -35.5f); m.B(x, 3f, 1.4f, 0.05f, 0.05f, 1.1f, s_China); foreach (float z in new[] { 0.9f, 1.9f }) m.B(x, 1.7f, z, 0.07f, 2.6f, 0.07f, steel); }
                    break;
                case PlanProp.LuggageCart:
                {
                    m.Wheels(0.6f, 0.2f, 0.12f, -1f, 1f); m.B(0, 0.42f, 0, 1.4f, 0.1f, 2.8f, steel); foreach (float z in new[] { -1.36f, 1.36f }) m.B(0, 0.85f, z, 1.4f, 0.8f, 0.05f, steel * 0.85f);
                    var bags = new[] { Rgb(0.45f, 0.2f, 0.17f), Rgb(0.2f, 0.3f, 0.4f), Rgb(0.36f, 0.27f, 0.18f), Rgb(0.24f, 0.24f, 0.25f), Rgb(0.55f, 0.5f, 0.36f) };
                    for (int k = 0; k < 7; k++) m.B((k % 2 * 2 - 1) * 0.3f, 0.66f + k / 4 * 0.36f, -0.95f + k % 4 * 0.62f, 0.52f, 0.34f, 0.5f, bags[(k + m.V) % 5], Surf.Plaster, 0, k * 13 % 20 - 10);
                    break;
                }
                case PlanProp.ControlTower:
                {
                    var wall = Rgb(0.7f, 0.7f, 0.66f);
                    m.B(0, 4.4f, 0, 4.4f, 8.8f, 4.4f, wall, Surf.Concrete); m.B(0, 0.4f, 0, 4.6f, 0.8f, 4.6f, wall * 0.75f, Surf.Concrete);
                    for (int k = 0; k < 3; k++) foreach (float s in new[] { -1f, 1f }) { m.B(s * 1.1f, 2.6f + k * 2.2f, -2.21f, 0.7f, 1f, 0.05f, s_Glass, Surf.Metal, 0, 0, 0, 0f); m.B(2.21f, 2.6f + k * 2.2f, s * 1.1f, 0.05f, 1f, 0.7f, s_Glass, Surf.Metal, 0, 0, 0, 0f); }
                    foreach (float y in new[] { 3.7f, 5.9f }) m.B(0, y, 0, 4.5f, 0.14f, 4.5f, Rgb(0.62f, 0.26f, 0.2f), Surf.Concrete);
                    m.B(-1f, 1.1f, -2.22f, 1.1f, 2.2f, 0.06f, iron); m.C(0, 9.1f, 0, 0.7f, 3f, 3.7f, wall * 0.9f, Surf.Concrete, 0, 0, 8); m.C(0, 10.3f, 0, 1.8f, 3.1f, 3.6f, s_Glass, Surf.Metal, 0, 0, 8); m.C(0, 11.35f, 0, 0.35f, 3.9f, 3.8f, wall, Surf.Concrete, 0, 0, 8);
                    for (int k = 0; k < 8; k++) { float a = (k + 0.5f) * Mathf.PI / 4f; m.B(Mathf.Cos(a) * 3.3f, 10.3f, Mathf.Sin(a) * 3.3f, 0.14f, 1.9f, 0.14f, steel); }
                    m.C(0.8f, 12.9f, 0.4f, 2.8f, 0.05f, 0.03f, iron); m.C(-0.9f, 12.2f, -0.4f, 1.4f, 0.04f, 0.04f, iron); m.B(-0.9f, 12.8f, -0.4f, 1.8f, 0.3f, 0.12f, Rgb(0.62f, 0.26f, 0.2f), Surf.Metal, 0, 30);
                    break;
                }
                case PlanProp.RadarDish:
                    m.B(0, 1.2f, 0, 3.1f, 2.4f, 3.1f, Rgb(0.6f, 0.62f, 0.6f), Surf.Concrete); m.B(0, 2.46f, 0, 3.2f, 0.14f, 3.2f, iron); m.B(-0.7f, 1f, -1.57f, 0.9f, 1.9f, 0.06f, iron); m.B(0.8f, 1.5f, -1.57f, 0.7f, 0.5f, 0.05f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.C(0, 3.4f, 0, 1.9f, 0.5f, 0.36f, steel); m.B(0, 4.3f, 0, 1f, 0.7f, 1f, steel * 0.9f);
                    m.C(0, 5.1f, 0.75f, 0.9f, 0.6f, 2.5f, s_China, Surf.Metal, 52, 0, 20, s_China * 0.8f); m.C(0, 5.95f, 1.85f, 2f, 0.05f, 0.05f, iron, Surf.Metal, 52); m.S(0, 6.5f, 2.6f, 0.4f, 0.4f, 0.4f, Rgb(0.62f, 0.26f, 0.2f), Surf.Metal);
                    break;
                case PlanProp.SnowPlow:
                {
                    var body = Pick(Rgb(0.8f, 0.5f, 0.16f), Rgb(0.76f, 0.62f, 0.22f));
                    m.B(0, 0.72f, -0.5f, 1.2f, 0.26f, 6f, iron); m.B(0, 1.3f, 1.5f, 2.1f, 1.1f, 1.9f, body); m.B(0, 2.15f, 1.35f, 2f, 0.75f, 1.5f, s_Glass, Surf.Metal, 0, 0, 0, 0f); m.B(0, 2.58f, 1.3f, 2.1f, 0.14f, 1.6f, body); m.C(0, 2.74f, 1.3f, 0.2f, 0.12f, 0.1f, Rgb(0.9f, 0.55f, 0.1f), Surf.Plaster);
                    m.B(0, 1.45f, -1.6f, 2.2f, 1.1f, 3.6f, body * 0.85f); m.B(0, 2f, -1.6f, 1.9f, 0.1f, 3.3f, s_China, Surf.Plaster); m.C(0, 0.8f, -3.55f, 0.16f, 0.5f, 0.5f, iron, Surf.Metal, 0, 0, 12);
                    m.B(0, 0.75f, 3.15f, 3f, 1.1f, 0.12f, body, Surf.Metal, -14, 14); m.B(0, 0.24f, 3.3f, 3f, 0.14f, 0.2f, steel, Surf.Metal, 0, 14); m.B(0.5f, 0.6f, 2.7f, 0.14f, 0.14f, 1f, iron); m.B(-0.5f, 0.6f, 2.7f, 0.14f, 0.14f, 1f, iron);
                    foreach (float x in new[] { -0.75f, 0.75f }) m.B(x, 1.25f, 2.48f, 0.3f, 0.22f, 0.05f, s_China); m.Wheels(0.98f, 0.5f, 0.34f, 1.6f, -1.2f, -2.5f);
                    break;
                }
                case PlanProp.Snowmobile:
                    m.B(0, 0.22f, -0.55f, 0.5f, 0.32f, 1.5f, Rubber); m.B(0, 0.52f, -0.5f, 0.46f, 0.26f, 1.2f, Rgb(0.12f, 0.12f, 0.13f), Surf.Plaster); m.B(0, 0.52f, 0.5f, 0.74f, 0.4f, 1f, paint, Surf.Metal, 10); m.B(0, 0.86f, 0.42f, 0.56f, 0.36f, 0.05f, s_Glass, Surf.Metal, -32, 0, 0, 0f); m.B(0, 0.84f, 0.12f, 0.74f, 0.05f, 0.05f, iron);
                    foreach (float x in new[] { -0.44f, 0.44f }) { m.B(x, 0.06f, 0.75f, 0.13f, 0.05f, 1.15f, iron); m.B(x, 0.14f, 1.3f, 0.13f, 0.05f, 0.24f, iron, Surf.Metal, -36); m.B(x * 0.75f, 0.26f, 0.7f, 0.06f, 0.42f, 0.06f, steel, Surf.Metal, 0, 0, x * 50f); }
                    break;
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
                case PlanProp.Carousel:
                {
                    var cream = Rgb(0.84f, 0.77f, 0.62f); var red = Rgb(0.62f, 0.24f, 0.2f); var gold = Rgb(0.74f, 0.58f, 0.26f);
                    if (!m.Moving) { m.C(0, 0.2f, 0, 0.4f, 3.8f, 3.7f, Rgb(0.5f, 0.36f, 0.26f), Surf.Wood, 0, 0, 20); break; }   // 받침은 그대로 있고 위만 돈다
                    m.C(0, 0.42f, 0, 0.05f, 3.4f, 3.4f, cream * 0.85f, Surf.Wood, 0, 0, 20);
                    m.C(0, 2f, 0, 3.2f, 0.9f, 0.9f, cream, Surf.Plaster, 0, 0, 12);
                    for (int k = 0; k < 6; k++) { float a = k * 60f; var q = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.92f); m.B(q.x, 2f, q.z, 0.5f, 1.8f, 0.06f, k % 2 == 0 ? red : gold, Surf.Plaster, 0, a); }
                    m.C(0, 3.8f, 0, 0.5f, 3.9f, 3.9f, red, Surf.Wood, 0, 0, 20);
                    for (int k = 0; k < 20; k++) { float a = k * 18f; var q = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 3.88f); m.B(q.x, 3.8f, q.z, 0.6f, 0.34f, 0.08f, k % 2 == 0 ? cream : gold, Surf.Plaster, 0, a); }
                    // 줄무늬 지붕: 부채꼴 판을 돌려 붙인다
                    for (int k = 0; k < 16; k++) { var r = Quaternion.Euler(0, k * 22.5f, 0) * new Vector3(0, 0, 1.95f); m.B(r.x, 4.6f, r.z, 1.5f, 0.08f, 4.05f, k % 2 == 0 ? cream : red, Surf.Plaster, 19f, k * 22.5f); }
                    m.C(0, 5.35f, 0, 0.7f, 0.5f, 0.1f, gold, Surf.Metal, 0, 0, 12); m.S(0, 5.85f, 0, 0.3f, 0.3f, 0.3f, gold, Surf.Metal);
                    for (int k = 0; k < 9; k++)
                    {
                        float a = k * 40f + m.V * 11f, up = 1f + k % 3 * 0.22f; var rot = Quaternion.Euler(0, a, 0); var c = rot * new Vector3(0, 0, 2.6f);
                        var coat = k % 3 == 0 ? cream : k % 3 == 1 ? Rgb(0.4f, 0.28f, 0.22f) : Rgb(0.7f, 0.68f, 0.66f);
                        void H(float x, float y, float z, float w, float h, float d, Color col, float rx = 0f) { var q = c + rot * new Vector3(z, 0, x); m.B(q.x, up + y, q.z, d, h, w, col, Surf.Plaster, 0, a, rx); }
                        m.C(c.x, 2f, c.z, 3.2f, 0.035f, 0.035f, gold);
                        H(0, 0, 0, 0.32f, 0.36f, 0.95f, coat); H(0, 0.34f, 0.5f, 0.2f, 0.55f, 0.24f, coat, -28f); H(0, 0.58f, 0.68f, 0.18f, 0.2f, 0.4f, coat, -20f); H(0, 0.22f, -0.05f, 0.36f, 0.1f, 0.36f, red);
                        foreach (float z in new[] { -0.36f, 0.36f }) foreach (float x in new[] { -0.1f, 0.1f }) H(x, -0.36f, z, 0.08f, 0.5f, 0.1f, coat * 0.85f, z > 0 ? 24f : -24f);
                    }
                    break;
                }
                case PlanProp.FerrisWheel:
                {
                    var frame = Rgb(0.7f, 0.68f, 0.62f); var red = Rgb(0.58f, 0.24f, 0.2f); const float hub = 8.2f, R = 6.2f;
                    if (!m.Moving)
                    {
                        // 받침 다리와 바닥, 표 파는 곳
                        foreach (float z in new[] { -1.5f, 1.5f }) { foreach (float s in new[] { -1f, 1f }) m.B(s * 1.9f, hub * 0.5f, z, 0.26f, 9.1f, 0.26f, frame, Surf.Metal, 0, 0, s * 25f); m.B(0, 3f, z, 5.6f, 0.16f, 0.16f, frame); }
                        m.B(0, 0.25f, 0, 12.6f, 0.5f, 3.8f, Rgb(0.5f, 0.38f, 0.28f), Surf.Wood); m.B(4.8f, 1.3f, -1f, 1.4f, 1.7f, 1.4f, red, Surf.Wood); m.B(4.8f, 2.25f, -1f, 1.7f, 0.14f, 1.7f, frame, Surf.Wood);
                        break;
                    }
                    foreach (float z in new[] { -1.5f, 1.5f })
                        for (int k = 0; k < 16; k++)
                        {
                            float a = k * 22.5f * Mathf.Deg2Rad, b = (k + 0.5f) * 22.5f * Mathf.Deg2Rad;
                            m.B(Mathf.Cos(b) * R, hub + Mathf.Sin(b) * R, z * 0.62f, 2.45f, 0.14f, 0.14f, red, Surf.Metal, 0, 0, (k + 0.5f) * 22.5f + 90f);
                            if (k % 2 == 0) m.B(Mathf.Cos(a) * R * 0.5f, hub + Mathf.Sin(a) * R * 0.5f, z * 0.62f, R, 0.09f, 0.09f, frame, Surf.Metal, 0, 0, k * 22.5f);
                        }
                    m.C(0, hub, 0, 3.4f, 0.45f, 0.45f, iron, Surf.Metal, 90, 0, 14);
                    break;
                }
                case PlanProp.Lighthouse:
                {
                    var white = Rgb(0.82f, 0.81f, 0.76f); var red = Rgb(0.6f, 0.22f, 0.18f);
                    m.C(0, 0.4f, 0, 0.8f, 2.5f, 2.4f, Rgb(0.5f, 0.49f, 0.46f), Surf.Rock, 0, 0, 14);
                    for (int k = 0; k < 5; k++) m.C(0, 1.9f + k * 2.1f, 0, 2.1f, 2.1f - k * 0.15f, 1.95f - k * 0.15f, k % 2 == 0 ? white : red, Surf.Concrete, 0, 0, 16);
                    m.B(0, 1.7f, -2.08f, 1f, 2f, 0.2f, iron); foreach (float y in new[] { 5.2f, 8.6f }) m.B(0.3f, y, -1.62f, 0.5f, 0.8f, 0.5f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.C(0, 11.5f, 0, 0.24f, 2.2f, 2.2f, iron, Surf.Metal, 0, 0, 16); for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; m.B(Mathf.Cos(a) * 2.1f, 12f, Mathf.Sin(a) * 2.1f, 0.05f, 0.9f, 0.05f, iron); }
                    m.C(0, 12.6f, 0, 2f, 1.05f, 1.05f, s_Glass, Surf.Metal, 0, 0, 10); m.C(0, 12.6f, 0, 1.2f, 0.45f, 0.45f, Rgb(1f, 0.86f, 0.55f), Surf.Plaster, 0, 0, 10); m.C(0, 14.1f, 0, 1f, 1.4f, 0.12f, red, Surf.Metal, 0, 0, 12); m.S(0, 14.75f, 0, 0.3f, 0.3f, 0.3f, iron, Surf.Metal);
                    break;
                }
                case PlanProp.Windmill:
                {
                    var plank = Rgb(0.52f, 0.4f, 0.3f); var cap = Rgb(0.36f, 0.28f, 0.24f);
                    if (!m.Moving)
                    {
                    m.C(0, 0.5f, 0, 1f, 2.5f, 2.35f, Rgb(0.52f, 0.5f, 0.45f), Surf.Rock, 0, 0, 8); m.C(0, 4.4f, 0, 6.8f, 2.3f, 1.5f, plank, Surf.Wood, 0, 0, 8); m.C(0, 8.6f, 0, 1.7f, 1.75f, 0.35f, cap, Surf.RoofTile, 0, 0, 8);
                    m.B(0, 1.9f, -2.1f, 1f, 2f, 0.3f, cap, Surf.Wood); foreach (float y in new[] { 4.4f, 6.2f }) m.B(0, y, -1.95f + y * 0.03f, 0.7f, 0.8f, 0.3f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.C(0, 7.6f, -2.1f, 1.4f, 0.16f, 0.16f, iron, Surf.Metal, 90);
                    break;
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 90f + 20f + m.V * 9f; var up = Quaternion.Euler(0, 0, a) * Vector3.up; var side = Quaternion.Euler(0, 0, a) * Vector3.right;
                        m.B(up.x * 2.4f, 7.6f + up.y * 2.4f, -2.7f, 0.14f, 4.8f, 0.12f, cap, Surf.Wood, 0, 0, a);
                        var c = up * 2.9f + side * 0.5f; if ((k + m.V) % 4 != 1) m.B(c.x, 7.6f + c.y, -2.68f, 0.85f, 3.4f, 0.04f, s_China * 0.95f, Surf.Plaster, 0, 0, a);
                        for (int j = 0; j < 5; j++) { var q = up * (1.4f + j * 0.75f) + side * 0.45f; m.B(q.x, 7.6f + q.y, -2.74f, 1f, 0.06f, 0.05f, cap, Surf.Wood, 0, 0, a); }
                    }
                    break;
                }
                case PlanProp.TennisNet:
                    foreach (float x in new[] { -5.45f, 5.45f }) m.C(x, 0.54f, 0, 1.08f, 0.05f, 0.05f, iron);
                    m.B(0, 1f, 0, 10.9f, 0.07f, 0.03f, s_China, Surf.Plaster); for (int k = 0; k < 7; k++) m.B(0, 0.15f + k * 0.12f, 0, 10.9f, 0.012f, 0.012f, iron); for (int k = 0; k < 55; k++) m.B(-5.4f + k * 0.2f, 0.52f, 0, 0.012f, 0.9f, 0.012f, iron);
                    break;
                case PlanProp.Locomotive:
                {
                    var black = Rgb(0.19f, 0.2f, 0.21f); var red = Rgb(0.56f, 0.2f, 0.16f); var brass = Rgb(0.7f, 0.55f, 0.27f);
                    m.B(0, 1f, 0, 2.3f, 0.3f, 9.6f, black); m.C(0, 2.15f, 1.4f, 6.2f, 0.98f, 0.98f, black, Surf.Metal, 90, 0, 16); m.C(0, 2.15f, 4.56f, 0.16f, 0.9f, 0.9f, Rgb(0.3f, 0.3f, 0.31f), Surf.Metal, 90, 0, 16);
                    foreach (float z in new[] { -0.6f, 1.2f, 3f }) m.C(0, 2.15f, z, 0.1f, 1.01f, 1.01f, brass, Surf.Metal, 90, 0, 16);
                    m.C(0, 3.5f, 3.6f, 1.1f, 0.24f, 0.36f, black, Surf.Metal, 0, 0, 12); m.S(0, 3.2f, 1.6f, 0.7f, 0.7f, 0.7f, brass, Surf.Metal); m.S(0, 3.15f, 0.2f, 0.6f, 0.5f, 0.6f, black, Surf.Metal);
                    m.B(0, 2.4f, -2.6f, 2.7f, 2.5f, 2.2f, red); m.B(0, 3.75f, -2.6f, 2.95f, 0.16f, 2.7f, black); foreach (float x in new[] { -1.36f, 1.36f }) m.B(x, 2.9f, -2.6f, 0.05f, 0.8f, 1.2f, s_Glass, Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 1.7f, -4.4f, 2.6f, 1.2f, 1.2f, black); m.S(0, 2.3f, -4.4f, 2.2f, 0.7f, 1.1f, Rgb(0.09f, 0.09f, 0.1f), Surf.Rock, 0.1f);
                    foreach (float x in new[] { -1.12f, 1.12f }) { foreach (float z in new[] { -1f, 0.7f, 2.4f }) { m.C(x, 0.74f, z, 0.14f, 0.72f, 0.72f, red, Surf.Metal, 0, 90, 16); m.C(x * 1.07f, 0.74f, z, 0.06f, 0.2f, 0.2f, iron, Surf.Metal, 0, 90, 10); } foreach (float z in new[] { 3.9f, -3.4f, -4.4f }) m.C(x, 0.42f, z, 0.14f, 0.42f, 0.42f, black, Surf.Metal, 0, 90, 14); m.B(x * 1.13f, 0.62f, 0.8f, 0.08f, 0.14f, 3.7f, steel); }
                    m.B(0, 0.5f, 4.95f, 2.3f, 0.6f, 0.3f, red, Surf.Metal, 28); m.C(0, 2.9f, 4.7f, 0.2f, 0.22f, 0.22f, s_China, Surf.Metal, 90, 0, 12);
                    break;
                }
                case PlanProp.SlideTower:
                {
                    var tube = Pick(Rgb(0.8f, 0.55f, 0.2f), Rgb(0.25f, 0.52f, 0.62f)); var frame = Rgb(0.8f, 0.8f, 0.78f);
                    foreach (float x in new[] { -2f, 0.2f }) foreach (float z in new[] { 1.8f, 4f }) m.B(x, 2.3f, z, 0.16f, 4.6f, 0.16f, frame);
                    m.B(-0.9f, 4.6f, 2.9f, 2.5f, 0.14f, 2.5f, Rgb(0.55f, 0.42f, 0.3f), Surf.Wood); m.C(-0.9f, 6.2f, 2.9f, 1f, 1.9f, 0.1f, tube, Surf.Plaster, 0, 0, 8); foreach (float x in new[] { -2f, 0.2f }) foreach (float z in new[] { 1.8f, 4f }) m.B(x, 5.2f, z, 0.1f, 1.2f, 0.1f, frame);
                    for (int k = 0; k < 11; k++) m.B(-1.5f, 0.3f + k * 0.42f, -1.2f + k * 0.27f, 1f, 0.07f, 0.3f, steel); m.B(-2f, 2.6f, 0.2f, 0.06f, 0.08f, 5.2f, frame, Surf.Metal, -57f); m.B(-1f, 2.6f, 0.2f, 0.06f, 0.08f, 5.2f, frame, Surf.Metal, -57f);
                    // 휘어 내려오는 물미끄럼틀
                    for (int k = 0; k < 12; k++) { float t = k / 11f, a = Mathf.Lerp(-10f, 150f, t) * Mathf.Deg2Rad, x = 0.6f + Mathf.Sin(a) * 1.25f, z = Mathf.Lerp(2.6f, -3.6f, t), y = Mathf.Lerp(4.5f, 0.45f, Mathf.Pow(t, 0.85f)); m.C(x, y, z, 0.86f, 0.52f, 0.52f, k % 2 == 0 ? tube : tube * 0.9f, Surf.Plaster, 58f, 0, 10); }
                    break;
                }
                case PlanProp.LiftPylon:
                    m.B(0, 0.25f, 0, 1.4f, 0.5f, 1.4f, Rgb(0.56f, 0.55f, 0.52f), Surf.Concrete); m.C(0, 4f, 0, 7.4f, 0.24f, 0.16f, Rgb(0.42f, 0.5f, 0.48f), Surf.Metal, 0, 0, 10); m.B(0, 7.5f, 0, 5f, 0.22f, 0.26f, Rgb(0.42f, 0.5f, 0.48f));
                    foreach (float x in new[] { -2.4f, 2.4f }) { for (int k = -2; k < 3; k++) m.C(x, 7.72f, k * 0.35f, 0.08f, 0.15f, 0.15f, iron, Surf.Metal, 0, 90, 10); m.B(x, 7.9f, 0, 0.05f, 0.05f, 14f, iron); }
                    // 매달린 의자
                    m.B(2.4f, 6.3f, 3f, 0.06f, 3.1f, 0.06f, iron); m.B(2.4f, 4.7f, 3.05f, 1.5f, 0.08f, 0.5f, Rgb(0.6f, 0.26f, 0.2f)); m.B(2.4f, 5.05f, 2.8f, 1.5f, 0.6f, 0.06f, Rgb(0.6f, 0.26f, 0.2f)); m.B(-2.4f, 6.3f, -4f, 0.06f, 3.1f, 0.06f, iron); m.B(-2.4f, 4.7f, -4f, 1.5f, 0.08f, 0.5f, Rgb(0.6f, 0.26f, 0.2f)); m.B(-2.4f, 5.05f, -3.75f, 1.5f, 0.6f, 0.06f, Rgb(0.6f, 0.26f, 0.2f));
                    break;
                case PlanProp.Obelisk:
                {
                    var stone = Rgb(0.66f, 0.62f, 0.54f);
                    m.B(0, 0.2f, 0, 3f, 0.4f, 3f, stone * 0.85f, Surf.Concrete); m.B(0, 0.6f, 0, 2.4f, 0.4f, 2.4f, stone * 0.92f, Surf.Concrete); m.B(0, 1.3f, 0, 1.7f, 1f, 1.7f, stone, Surf.Concrete);
                    m.C(0, 4.9f, 0, 6.3f, 0.92f, 0.6f, stone, Surf.Rock, 0, 0, 4); m.C(0, 8.45f, 0, 0.8f, 0.6f, 0.02f, stone * 1.1f, Surf.Rock, 0, 0, 4);
                    m.B(0, 1.35f, -0.87f, 1f, 0.6f, 0.05f, Rgb(0.45f, 0.36f, 0.22f)); for (int k = 0; k < 6; k++) m.B((k * 3 % 5 - 2) * 0.06f, 2.6f + k * 0.75f, -0.62f + k * 0.035f, 0.3f, 0.12f, 0.05f, stone * 0.6f, Surf.Concrete, 0, 0, k * 37);
                    break;
                }
                case PlanProp.CoalBunker:
                {
                    var rust = s_Rusty; foreach (float x in new[] { -2.2f, 2.2f }) foreach (float z in new[] { -3.1f, 0f, 3.1f }) m.B(x, 2f, z, 0.3f, 4f, 0.3f, iron);
                    m.B(0, 5.1f, 0, 5f, 2.4f, 7f, rust); m.B(0, 3.6f, 0, 3.4f, 0.8f, 5.4f, rust * 0.85f); m.S(0, 6.2f, 0, 4.6f, 1.2f, 6.4f, Rgb(0.1f, 0.1f, 0.11f), Surf.Rock, 0.12f); foreach (float z in new[] { -1.6f, 1.6f }) m.C(0, 2.9f, z, 0.8f, 0.35f, 0.6f, iron);
                    foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 5; k++) m.B(s * 2.53f, 5.1f, -2.8f + k * 1.4f, 0.1f, 2.4f, 0.14f, iron); m.S(0, 0.1f, 0, 3.6f, 1.6f, 4.4f, Rgb(0.11f, 0.11f, 0.12f), Surf.Rock, 0.12f);
                    break;
                }
                case PlanProp.Cliff:
                {
                    var stone = m.V % 2 == 0 ? Rgb(0.5f, 0.48f, 0.43f) : Rgb(0.45f, 0.45f, 0.42f); int n = m.V * 17 + 3;
                    m.S(-1.2f, 1.2f, 0.2f, 6f, 6f, 5.2f, stone, Surf.Rock, 0.12f, true, n); m.S(2.3f, 0.7f, -0.2f, 4.2f, 4.4f, 4.6f, stone * 0.93f, Surf.Rock, 0.14f, true, n + 1); m.S(-3f, 0.4f, -0.7f, 2.8f, 2.8f, 3.4f, stone * 1.06f, Surf.Rock, 0.14f, true, n + 2);
                    m.S(0.6f, 0.2f, -2f, 3.2f, 1.7f, 2f, stone * 0.88f, Surf.Rock, 0.16f, true, n + 3); m.S(3.7f, 0.1f, 1.2f, 1.8f, 1.4f, 1.6f, stone, Surf.Rock, 0.16f, true, n + 4); m.S(-1.8f, 0.1f, 2.4f, 2.4f, 1.3f, 1.2f, stone * 0.9f, Surf.Rock, 0.16f, true, n + 5);
                    var moss = Rgb(0.3f, 0.4f, 0.2f); m.S(-1f, 4f, 0.3f, 3.2f, 0.6f, 2.8f, moss, Surf.Leaf, 0.14f, false, n + 6); m.S(2.3f, 2.75f, 0, 2.2f, 0.5f, 2f, moss * 0.9f, Surf.Leaf, 0.14f, false, n + 7);
                    break;
                }
                case PlanProp.FuelCanopy:
                {
                    // 주유소 지붕: 흰 판에 색 띠, 밑면에 등
                    var band = Pick(Rgb(0.72f, 0.24f, 0.2f), Rgb(0.2f, 0.42f, 0.62f), Rgb(0.24f, 0.5f, 0.34f), Rgb(0.8f, 0.55f, 0.18f)); var white = Rgb(0.76f, 0.75f, 0.7f);
                    m.B(0, 3.68f, 0, 11f, 0.36f, 7f, white); m.B(0, 3.72f, 0, 11.12f, 0.2f, 7.12f, band); m.B(0, 3.88f, 0, 10.5f, 0.06f, 6.5f, white * 0.8f);
                    for (int k = 0; k < 5; k++) m.B(-4.2f + k * 2.1f, 3.93f, 0, 0.07f, 0.06f, 6.4f, white * 0.62f);
                    m.B(2.6f, 4.05f, 1.2f, 1.2f, 0.3f, 1f, Rgb(0.5f, 0.51f, 0.5f)); m.S(-2.4f, 3.93f, -1.4f, 1.6f, 0.05f, 1.1f, Rgb(0.46f, 0.34f, 0.24f), Surf.Dirt, 0.2f, true, m.V + 3);
                    foreach (float x in new[] { -3f, 3f }) m.B(x, 3.48f, 0, 1.4f, 0.05f, 0.4f, Rgb(0.95f, 0.93f, 0.8f), Surf.Plaster, 0, 0, 0, 0f);
                    break;
                }
                case PlanProp.Gazebo:
                {
                    // 정자 지붕과 마룻바닥: 여섯모로 솟은 기와, 꼭대기 구슬
                    var tile = Pick(Rgb(0.34f, 0.46f, 0.42f), Rgb(0.5f, 0.3f, 0.25f)); var frame = Rgb(0.74f, 0.71f, 0.63f);
                    m.C(0, 0.06f, 0, 0.1f, 3.6f, 3.6f, Rgb(0.5f, 0.4f, 0.29f), Surf.Wood, 0, 0, 6); m.C(0, 0.03f, 0, 0.06f, 3.95f, 3.95f, Rgb(0.54f, 0.53f, 0.49f), Surf.Rock, 0, 0, 6);
                    m.C(0, 3.55f, 0, 0.18f, 3.7f, 3.7f, frame, Surf.Wood, 0, 0, 6); m.C(0, 4.2f, 0, 1.15f, 3.95f, 0.7f, tile, Surf.RoofTile, 0, 0, 6); m.C(0, 5f, 0, 0.5f, 0.75f, 0.12f, tile * 0.9f, Surf.RoofTile, 0, 0, 6);
                    m.S(0, 5.35f, 0, 0.3f, 0.34f, 0.3f, Rgb(0.7f, 0.56f, 0.26f), Surf.Metal);
                    break;
                }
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
                case PlanProp.MovieScreen:
                {
                    // 자동차 극장의 막: 앞(-z)이 희고 뒤는 버팀대. 판 몇 장이 떨어져 나갔다
                    var beam = Rgb(0.34f, 0.35f, 0.36f);
                    foreach (float x in new[] { -7f, -2.4f, 2.4f, 7f }) { m.B(x, 4.4f, 0.25f, 0.28f, 8.8f, 0.28f, beam); m.B(x, 2f, 0.5f, 0.16f, 4.3f, 0.16f, beam * 0.9f, Surf.Metal, 6); }
                    foreach (float y in new[] { 2.4f, 5.6f, 8.6f }) m.B(0, y, 0.12f, 15.8f, 0.2f, 0.16f, beam);
                    for (int ix = 0; ix < 6; ix++)
                        for (int iy = 0; iy < 3; iy++)
                        {
                            int k = (ix * 5 + iy * 7 + m.V * 3) % 19; if (k == 0) continue;
                            m.B(-6.65f + ix * 2.66f, 3.4f + iy * 2.2f, -0.02f, 2.62f, 2.16f, 0.08f, Rgb(0.8f, 0.8f, 0.76f) * (0.88f + k * 0.007f), Surf.Plaster, 0, 0, k == 7 ? 4f : 0f);
                        }
                    m.B(0, 9f, -0.05f, 16f, 0.16f, 0.5f, beam); m.B(0, 1.2f, 0f, 15.8f, 2.2f, 0.2f, Rgb(0.46f, 0.32f, 0.27f), Surf.Brick);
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
                case PlanProp.FireTruck:
                {
                    // 불자동차: 운전칸, 짐칸 문, 위에 눕힌 사다리, 푸른 경광등
                    var red = Rgb(0.66f, 0.15f, 0.12f) * (0.92f + m.V * 0.04f); var chrome = Rgb(0.6f, 0.61f, 0.6f);
                    m.B(0, 0.62f, 0, 2.2f, 0.3f, 7.6f, Rgb(0.16f, 0.16f, 0.17f)); m.B(0, 1.5f, 2.7f, 2.4f, 1.6f, 2.1f, red); m.B(0, 1.95f, 2.72f, 2.44f, 0.62f, 1.9f, s_Glass, Surf.Metal, 0, 0, 0, 0f); m.B(0, 2.36f, 2.65f, 2.42f, 0.16f, 2.15f, red * 1.06f);
                    foreach (float x in new[] { -1.16f, 1.16f }) foreach (float z in new[] { 1.8f, 2.75f, 3.65f }) m.B(x, 1.95f, z, 0.12f, 0.66f, 0.12f, red);
                    m.B(0, 1.45f, -1.2f, 2.42f, 1.5f, 5.3f, red); m.B(0, 1f, 0, 2.5f, 0.14f, 7.7f, Rgb(0.8f, 0.78f, 0.7f));
                    foreach (float x in new[] { -1.22f, 1.22f }) for (int k = 0; k < 3; k++) { m.B(x, 1.55f, 0.6f - k * 1.6f, 0.04f, 0.95f, 1.4f, chrome); for (int j = 0; j < 4; j++) m.B(x * 1.02f, 1.24f + j * 0.22f, 0.6f - k * 1.6f, 0.02f, 0.03f, 1.36f, chrome * 0.7f); }
                    foreach (float x in new[] { -0.36f, 0.36f }) m.B(x, 2.5f, -0.6f, 0.09f, 0.12f, 6f, chrome); for (int k = 0; k < 13; k++) m.B(0, 2.5f, 2.2f - k * 0.46f, 0.7f, 0.06f, 0.06f, chrome * 0.85f);
                    m.B(0, 2.3f, -3.3f, 0.9f, 0.3f, 0.7f, Rgb(0.35f, 0.36f, 0.36f)); m.B(0, 2.52f, 3.1f, 1.7f, 0.16f, 0.3f, Rgb(0.2f, 0.34f, 0.7f), Surf.Metal, 0, 0, 0, 0f);
                    m.B(0, 0.75f, 3.85f, 2.4f, 0.3f, 0.16f, chrome); foreach (float x in new[] { -0.85f, 0.85f }) m.B(x, 1.12f, 3.77f, 0.36f, 0.24f, 0.05f, Rgb(0.88f, 0.86f, 0.72f));
                    m.Wheels(1.05f, 0.5f, 0.32f, 2.6f, -1.4f, -2.6f);
                    break;
                }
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
                case PlanProp.Airboat:
                {
                    // 뒤에 큰 바람개비를 단 납작배
                    m.B(0, 0.28f, 0, 2.2f, 0.4f, 4f, paint, Surf.Metal); m.B(0, 0.42f, 2.05f, 2.1f, 0.36f, 0.6f, paint * 0.95f, Surf.Metal, -28); m.B(0, 0.5f, 0.1f, 2f, 0.05f, 3.6f, Rgb(0.4f, 0.41f, 0.4f));
                    m.Legs(0.4f, 0.35f, 0.7f, 0.06f, Rgb(0.2f, 0.2f, 0.21f), Surf.Metal, 0.5f); m.B(0, 1.22f, 0, 0.95f, 0.1f, 0.8f, Rgb(0.3f, 0.22f, 0.17f), Surf.Plaster); m.B(0, 1.55f, -0.38f, 0.95f, 0.6f, 0.1f, Rgb(0.3f, 0.22f, 0.17f), Surf.Plaster, -8);
                    m.B(0, 0.9f, -1.25f, 0.7f, 0.6f, 0.7f, Rgb(0.25f, 0.25f, 0.26f));
                    for (int k = 0; k < 12; k++) { float a = k * 30f * Mathf.Deg2Rad; m.B(Mathf.Cos(a) * 0.86f, 1.12f + Mathf.Sin(a) * 0.86f, -1.8f, 0.47f, 0.05f, 0.3f, Rgb(0.6f, 0.58f, 0.5f), Surf.Metal, 0, 0, k * 30f + 90f); }
                    m.B(0, 1.12f, -1.75f, 1.55f, 0.13f, 0.04f, Rgb(0.45f, 0.34f, 0.22f), Surf.Wood, 0, 0, 25 + m.V * 20); foreach (float x in new[] { -0.4f, 0.4f }) m.B(x, 1.1f, -2.05f, 0.05f, 1.1f, 0.4f, paint * 0.9f);
                    break;
                }
                case PlanProp.DeadTree:
                {
                    // 물에 잠겨 말라 죽은 나무: 잎 없이 가지만 뻗고 이끼가 늘어진다
                    var bark = Pick(Rgb(0.46f, 0.43f, 0.38f), Rgb(0.4f, 0.36f, 0.31f), Rgb(0.5f, 0.47f, 0.42f)); float tilt = (m.V % 5 - 2) * 2f;
                    m.C(0, 0.25f, 0, 0.5f, 0.42f, 0.24f, bark * 0.9f, Surf.Bark, 0, 0, 8); m.C(0, 1.9f, 0, 3f, 0.24f, 0.15f, bark, Surf.Bark, 0, tilt, 8); m.C(-tilt * 0.05f, 4f, 0, 1.6f, 0.15f, 0.04f, bark, Surf.Bark, 8, tilt * 2f, 7);
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (k * 137f + m.V * 40f) * Mathf.Deg2Rad, y = 2f + k * 0.42f, l = 1.7f - k * 0.17f; float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                        m.C(cx * l * 0.42f, y + l * 0.26f, cz * l * 0.42f, l, 0.075f, 0.02f, bark, Surf.Bark, cz * 56f, -cx * 56f, 5);
                        if (k % 2 == 0) m.B(cx * l * 0.7f, y + l * 0.2f, cz * l * 0.7f, 0.16f, 0.75f, 0.05f, Rgb(0.42f, 0.47f, 0.33f), Surf.Leaf, 0, k * 50f);
                    }
                    break;
                }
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
