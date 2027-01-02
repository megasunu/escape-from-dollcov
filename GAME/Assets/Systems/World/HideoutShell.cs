using System.Collections.Generic;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처의 벽과 바닥과 바깥 풍경을 그물로 만든다. 무엇을 그릴지는 <see cref="HideoutDecor"/> 가 정한다.
    /// 벽 묶음마다 몸(그림자를 드리움)과 꾸밈 그물이 하나씩이고, 나머지는 겉면마다 하나씩이라 층 하나에 그리기가 몇십 번이다.
    /// </summary>
    public partial class HideoutWalk
    {
        /// <summary>개발용: 그 층의 room 번째 방 문 안쪽(음수면 복도 가운데)에 선다.</summary>
        public void TestFloor(Floor floor, int room)
        {
            GoTo(floor, null);
            var at = new Vector3((m_Plan.CorridorX0 + m_Plan.CorridorX1) * 0.5f, 0.05f, 0f);
            float yaw = 0f;
            if (room >= 0 && m_Plan.Rooms.Count > 0)
            {
                var r = m_Plan.Rooms[room % m_Plan.Rooms.Count];
                at = new Vector3(r.DoorX, 0.05f, r.DoorZ + r.Inward * 1.2f);
                yaw = r.North ? 0f : 180f;
            }
            m_Walker.Teleport(at, yaw);
            m_Cam.SnapTo(yaw);
        }

        void BuildShell()
        {
            var decor = new HideoutDecor(m_Plan, DwellingLogic.Grade(P), r => DwellingLogic.IsRestored(P, r), FloorOpen)
                { Sky = m_Sky, Keep = HideoutKeep.Of(P), Stir = RaidWorld.StirMat != null ? NewStir() : null, LevelOf = t => HideoutLogic.LevelOf(P, t) };
            m_ShellStir = decor.Stir ?? NewStir();
            var root = new GameObject("벽과 바닥").transform;
            root.SetParent(m_FloorRoot.transform, false);
            var walls = new List<Occluder>();
            foreach (var g in decor.Walls)
            {
                var b = new MeshBatch();
                foreach (var q in g.Solids) b.Solid(At(q.At), At(q.Size));
                walls.Add(b.Bake(root, g.Name).AddComponent<Occluder>());
            }
            var pen = new ShellPen();
            decor.Draw(pen);
            bool bare = m_Floor == Floor.Basement || m_Floor == Floor.Roof;
            var drapes = root.gameObject.AddComponent<HideoutDrapes>();
            foreach (var kv in pen.Parts)
            {
                var (layer, group) = kv.Key;
                if (kv.Value.VertexCount == 0) continue;
                var surf = layer == HideLayer.Boards ? Surf.Wood : layer == HideLayer.Yard ? Surf.Dirt
                    : layer == HideLayer.Bare || bare && (layer == HideLayer.Shell || layer == HideLayer.Lining) ? Surf.Concrete : Surf.Plaster;
                bool shadow = layer == HideLayer.Shell || layer == HideLayer.Things;
                // 벽의 몸은 벽 묶음 아래에 두어 함께 숨고, 꾸밈은 따로 두어 그림자 없이 따라 숨는다
                var r = PropKit.Hang(kv.Value.Bake("은신처 " + layer), layer == HideLayer.Shell ? walls[group].transform : root, surf, shadow);
                if (layer == HideLayer.Lining) walls[group].Follow(r);
            }
            pen.HangGlow(root, drapes);

            var life = new GameObject("살아 있는 것");
            life.transform.SetParent(root, false);
            m_Life = life.AddComponent<HideoutLife>();
            m_Life.Sky = m_Sky;
            m_Life.Me = m_Walker.transform;
            m_Life.Walls.AddRange(walls);
            if (m_Floor != Floor.Basement && (m_Sky.Weather == Weather.Rain || m_Sky.Snowy)) m_Life.Pour(m_Plan, decor.Footprint(), m_Floor == Floor.Roof);
        }

        static Vector3 At(HidePoint p) => new Vector3(p.X, p.Y, p.Z);

        sealed class ShellPen : IHidePen
        {
            public readonly Dictionary<(HideLayer, int), SurfMesh> Parts = new Dictionary<(HideLayer, int), SurfMesh>();
            readonly List<Vector3> m_V = new List<Vector3>();
            readonly List<Color32> m_C = new List<Color32>();
            readonly List<Vector2> m_UV = new List<Vector2>(), m_Fault = new List<Vector2>();
            readonly List<int> m_T = new List<int>();

            public void Quad(HideLayer layer, int group, HidePoint a, HidePoint b, HidePoint c, HidePoint d, HidePoint f, Tint ca, Tint cb, Tint cc, Tint cd, float tex)
            {
                if (layer != HideLayer.Shell && layer != HideLayer.Lining) group = -1;
                if (!Parts.TryGetValue((layer, group), out var m)) Parts[(layer, group)] = m = new SurfMesh();
                m.Blend(At(a), At(b), At(c), At(d), At(f), Paint(ca), Paint(cb), Paint(cc), Paint(cd), tex);
            }

            public void Leaf(HideLayer layer, HidePoint a, HidePoint b, HidePoint c, HidePoint na, HidePoint nb, HidePoint nc, Tint ca, Tint cb, Tint cc, float tex)
            {
                if (!Parts.TryGetValue((layer, -1), out var m)) Parts[(layer, -1)] = m = new SurfMesh();
                m.Leaf(At(a), At(b), At(c), At(na), At(nb), At(nc), Paint(ca), Paint(cb), Paint(cc), tex);
            }

            public void Glow(HidePoint at, HidePoint a, HidePoint b, Tint tint, float power, float fault)
            {
                var col = Paint(tint);
                if (QualitySettings.activeColorSpace == ColorSpace.Linear) col = col.linear;
                col.a = Mathf.Clamp01(power);
                int i = m_V.Count;
                foreach (var (u, v) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) }) { m_V.Add(At(at) + At(a) * u + At(b) * v); m_UV.Add(new Vector2(u, v)); m_Fault.Add(new Vector2(fault, 0f)); m_C.Add(col); }
                m_T.Add(i); m_T.Add(i + 1); m_T.Add(i + 2); m_T.Add(i); m_T.Add(i + 2); m_T.Add(i + 3);
            }

            /// <summary>창과 등이 바닥에 드리우는 빛을 그물 하나로.</summary>
            public void HangGlow(Transform under, HideoutDrapes owner)
            {
                var shader = Shader.Find("Dollcov/Glow");
                if (shader == null || m_V.Count == 0) return;
                var mesh = new Mesh { name = "은신처 빛" };
                mesh.SetVertices(m_V); mesh.SetColors(m_C); mesh.SetUVs(0, m_UV); mesh.SetUVs(1, m_Fault); mesh.SetTriangles(m_T, 0);
                mesh.RecalculateBounds();
                var go = new GameObject(mesh.name);
                go.transform.SetParent(under, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                owner.Light = new Material(shader);
                owner.Light.SetFloat("_Mul", 1.5f);
                owner.Light.SetFloat("_Add", 0.05f);
                r.sharedMaterial = owner.Light;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }
    }

    public sealed partial class SurfMesh
    {
        /// <summary>꼭짓점마다 법선과 빛깔이 다른 세모 (시계 방향이 앞면).</summary>
        public void Leaf(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Color ca, Color cb, Color cc, float tex)
        {
            Room(3, 3);
            int i = m_Vn;
            Vert(a, na, Lin(ca, tex)); Vert(b, nb, Lin(cb, tex)); Vert(c, nc, Lin(cc, tex));
            Face(i, i + 1, i + 2);
        }
    }

    /// <summary>층을 떠날 때 바닥에 드는 빛의 재질을 지운다.</summary>
    public sealed class HideoutDrapes : MonoBehaviour
    {
        public Material Light;

        void OnDestroy() { if (Light != null) Destroy(Light); }
    }
}
