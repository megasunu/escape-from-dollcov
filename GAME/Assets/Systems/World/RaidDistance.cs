using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 멀리 있는 탈것과 가구를 가볍게 그리는 곳. 두 가지 길이 있다.
    /// 승용차와 낮은 가구는 칸마다 합친 그물이라, 온 지도에는 간단한 모습만 깔아 두고 온전한 모습은 작은 살림(RaidClutter)처럼
    /// 주인공이 다가가는 칸부터 만들어 바꿔 보인다 (<see cref="BodySwap"/>). 물건마다 따로인 큰 탈것과 키 큰 가구는
    /// 카메라에서 멀면 간단한 그물로 바꿔 건다 (<see cref="LookSwap"/>). 충돌체와 난수는 건드리지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        /// <summary>온전한 모습을 나중에 만들 차.</summary>
        struct CarSpot
        {
            public Vector3 P;
            public Quaternion R;
            public CarLook Look;
            public Dice Dice;
        }

        /// <summary>온전한 모습을 나중에 만들 낮은 가구.</summary>
        struct FurnitureSpot
        {
            public Fr F;
            public PlanProp Kind;
            public FurnitureLook Look;
        }

        /// <summary>멀리서 보는 차와 낮은 가구.</summary>
        PropKit m_FarKit;
        List<CarSpot>[] m_CarSpots;
        List<FurnitureSpot>[] m_FurnitureSpots;
        LookSwap m_Looks;
        readonly Dictionary<int, List<(Surf surf, Mesh mesh)>> m_FarMolds = new Dictionary<int, List<(Surf, Mesh)>>();

        /// <summary>온전한 모습은 가까운 칸에서만 만드는지. 살림을 칸마다 만드는 판(고정 지도, 질감 셰이더, 놀이 중)에서만 된다.</summary>
        bool FarBodies
        {
            get
            {
                if (m_FarKit != null) return true;
                if (Map.Plan == null || !Surfaces.Available || !Application.isPlaying) return false;
                m_FarKit = new PropKit(transform) { SmallCaster = 0.4f, DepthFirst = true, Baked = new List<MeshRenderer>[PropKit.CellCount] };
                m_CarSpots = new List<CarSpot>[PropKit.CellCount];
                m_FurnitureSpots = new List<FurnitureSpot>[PropKit.CellCount];
                return true;
            }
        }

        void PlaceCar(Vector3 p, Quaternion r, in CarLook look, Dice dice)
        {
            if (!FarBodies) { DrawCar(new Veh(m_Kit, p, r), look, ref dice); return; }
            (m_CarSpots[PropKit.CellAt(p)] ??= new List<CarSpot>()).Add(new CarSpot { P = p, R = r, Look = look, Dice = dice });
            m_FarKit.At(p);
            DrawCar(new Veh(m_FarKit, p, r) { Far = true }, look, ref dice);
        }

        bool PlaceFurniture(Fr f, PlanProp kind, FurnitureLook look)
        {
            if (!FarBodies) return KitForms(m_Kit, f, false).Body(kind, look);
            m_FarKit.At(f.P);
            m_FarKit.Shadow = kind != PlanProp.Rug;
            bool drawn = KitForms(m_FarKit, f, false, true).Body(kind, look);
            if (drawn) (m_FurnitureSpots[PropKit.CellAt(f.P)] ??= new List<FurnitureSpot>()).Add(new FurnitureSpot { F = f, Kind = kind, Look = look });
            return drawn;
        }

        /// <summary>한 칸의 차와 낮은 가구를 온전한 모습으로 만든다 (진행 정도 0~1). 다 만들 때까지는 root 를 꺼 둔다.</summary>
        IEnumerable<float> BuildBodies(int cell, Transform root)
        {
            root.gameObject.SetActive(false);
            m_Bits.Shadow = true;
            m_Bits.SmallCaster = 0.4f;
            if (m_CarSpots[cell] != null)
                foreach (var c in m_CarSpots[cell])
                {
                    var dice = c.Dice;
                    m_Bits.At(c.P);
                    DrawCar(new Veh(m_Bits, c.P, c.R), c.Look, ref dice);
                    yield return 0.2f;
                }
            int done = 0;
            if (m_FurnitureSpots[cell] != null)
                foreach (var q in m_FurnitureSpots[cell])
                {
                    m_Bits.At(q.F.P);
                    m_Bits.Shadow = q.Kind != PlanProp.Rug;
                    KitForms(m_Bits, q.F, false).Body(q.Kind, q.Look);
                    if (++done % 8 == 0) yield return 0.5f;
                }
            m_Bits.Shadow = false;
            foreach (float k in m_Bits.BakeLater(m_Meshes, root, true)) yield return 0.6f + 0.4f * k;
        }

        // ── 물건마다 따로인 것 ──

        static bool IsVehicle(PlanProp k)
        {
            switch (k)
            {
                case PlanProp.Bus: case PlanProp.Truck: case PlanProp.FireTruck: case PlanProp.SnowPlow: case PlanProp.Snowmobile: case PlanProp.Excavator: case PlanProp.Tractor: case PlanProp.Locomotive:
                case PlanProp.Airliner: case PlanProp.PlaneWreck: case PlanProp.PlaneTail: case PlanProp.SmallPlane: case PlanProp.Helicopter: case PlanProp.Airboat: return true;
                default: return false;
            }
        }

        /// <summary>탈것 거푸집의 간단한 그물들. 탈것이 아니면 null.</summary>
        List<(Surf surf, Mesh mesh)> FarMold(PlanProp kind, int v)
        {
            if (!IsVehicle(kind)) return null;
            int key = (int)kind * 8 + v;
            if (m_FarMolds.TryGetValue(key, out var list)) return list;
            var mold = new Mold { V = v, Far = true };
            Shape(mold, kind);
            return m_FarMolds[key] = BakeParts(mold.Parts, "먼 탈것 " + kind);
        }

        List<(Surf surf, Mesh mesh)> BakeParts(Dictionary<Surf, SurfMesh> parts, string name)
        {
            var list = new List<(Surf, Mesh)>();
            foreach (var kv in parts)
            {
                if (kv.Value.VertexCount == 0) continue;
                var mesh = kv.Value.Bake(name);
                mesh.UploadMeshData(true);
                m_Meshes.Add(mesh);
                list.Add((kv.Key, mesh));
            }
            return list;
        }

        /// <summary>멀면 간단한 그물로 바꿔 걸 물체로 적는다. far 가 null 이면 늘 온전히 그린다. reach 는 물건의 반지름.</summary>
        void SwapFar(GameObject go, Surf surf, List<(Surf surf, Mesh mesh)> far, Vector3 at, float reach)
        {
            if (far == null) return;
            Mesh simple = null;
            foreach (var (s, mesh) in far) if (s == surf) simple = mesh;
            if (m_Looks == null) { m_Looks = gameObject.AddComponent<LookSwap>(); m_Looks.World = this; }
            m_Looks.Add(go.GetComponent<MeshFilter>(), at, reach, simple);
        }
    }

    public sealed partial class PropKit
    {
        /// <summary>칸마다 구운 그물을 적어 둘 곳 (<see cref="BakeSteps"/>). 칸을 통째로 켜고 끌 때만 둔다.</summary>
        public List<MeshRenderer>[] Baked;
    }

    /// <summary>카메라에서 먼 탈것과 키 큰 가구를 간단한 그물로 바꿔 건다.</summary>
    public sealed class LookSwap : MonoBehaviour
    {
        struct Item { public MeshFilter Filter; public Vector3 At; public float Reach; public Mesh Near, Far; public bool Close; }

        public RaidWorld World;
        readonly List<Item> m_Items = new List<Item>();
        float m_Next;

        public void Add(MeshFilter filter, Vector3 at, float reach, Mesh far)
        {
            m_Items.Add(new Item { Filter = filter, At = at, Reach = reach, Near = filter.sharedMesh, Far = far });
            filter.sharedMesh = far;
        }

        void LateUpdate()
        {
            var cam = TopDownCamera.Active;
            if (World == null || !World.Ready || cam == null || Time.unscaledTime < m_Next) return;
            m_Next = Time.unscaledTime + 0.15f;
            // 조준경으로 당겨 보면 먼 것도 크게 보이므로 그만큼 멀리까지 온전히 그린다 (나무와 같다)
            float near = FarDetail.Range * Mathf.Clamp(50f / Mathf.Max(5f, cam.Camera.fieldOfView), 1f, 2.5f);
            var at = cam.transform.position;
            for (int i = 0; i < m_Items.Count; i++)
            {
                var t = m_Items[i];
                float reach = near + t.Reach + (t.Close ? 4f : 0f);
                bool close = (t.At - at).sqrMagnitude < reach * reach;
                if (close == t.Close || t.Filter == null) continue;
                t.Close = close;
                t.Filter.sharedMesh = close ? t.Near : t.Far;
                m_Items[i] = t;
            }
        }
    }

    /// <summary>칸마다 차와 낮은 가구의 온전한 모습과 간단한 모습 가운데 하나만 보인다.</summary>
    public sealed class BodySwap : MonoBehaviour
    {
        public RaidWorld World;
        /// <summary>칸마다의 간단한 그물들과 온전한 모습의 뿌리, 그 뿌리가 다 만들어졌는지.</summary>
        public List<MeshRenderer>[] Far;
        public Transform[] Near;
        public bool[] Whole;
        float m_Next;

        /// <summary>칸이 새로 만들어졌거나 버려졌을 때 부른다.</summary>
        public void Renew() => m_Next = 0f;

        void LateUpdate()
        {
            if (World == null || World.Player == null || Time.unscaledTime < m_Next) return;
            m_Next = Time.unscaledTime + 0.2f;
            var at = World.Player.transform.position;
            for (int i = 0; i < Near.Length; i++)
            {
                if (Far[i] == null && Near[i] == null) continue;
                bool whole = Whole[i] && Near[i] != null && RaidWorld.BodiesNear(i, at);
                if (Near[i] != null && Near[i].gameObject.activeSelf != whole) Near[i].gameObject.SetActive(whole);
                if (Far[i] != null) foreach (var r in Far[i]) if (r.enabled == whole) r.enabled = !whole;
            }
        }
    }
}
