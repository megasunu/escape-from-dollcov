using System.Collections.Generic;
using Dollcov.Core.Nature;
using Dollcov.Core.Progress;
using UnityEngine;
using UnityEngine.Rendering;
using NVec = System.Numerics.Vector3;

namespace Dollcov.Game
{
    /// <summary>불이나 연기가 나는 곳 하나.</summary>
    struct Plume
    {
        public PlumeKind Kind;
        public Vector3 At, Dir;
        /// <summary>그것이 달린 건물. 주인공이 그 안에 들어 지붕이 걷히면 굴뚝 연기도 그리지 않는다.</summary>
        public PlanBuilding On;
        /// <summary>지붕 밑의 불: 불꽃만 그리고 연기는 내지 않는다.</summary>
        public bool Covered;
    }

    /// <summary>
    /// 지도를 지으면서 불과 연기가 날 자리를 적고, 깃발·빨래·벽의 천과 환풍기를 움직이는 그물(Dollcov/Stir)로 바꿔 단다.
    /// 모두 겉모습뿐이다: 충돌체를 두지 않고, 지도의 난수를 쓰지 않는다.
    /// </summary>
    public partial class RaidWorld
    {
        static Material s_StirMat;
        static bool s_StirTried;

        /// <summary>움직이는 것의 재질 (셰이더가 없으면 null 이고, 그때는 예전의 멈춘 모습을 그대로 쓴다).</summary>
        internal static Material StirMat
        {
            get
            {
                if (s_StirMat != null || s_StirTried) return s_StirMat;
                s_StirTried = true;
                var sh = Shader.Find("Dollcov/Stir");
                if (sh != null && Surfaces.Available) s_StirMat = new Material(sh) { name = "움직이는 것" };
                return s_StirMat;
            }
        }

        internal readonly List<Plume> Plumes = new List<Plume>();
        /// <summary>연기를 갈아 끼울 때마다 오른다: 하나가 꺼지고 하나가 켜지면 수가 그대로라 수만 봐서는 모른다.</summary>
        internal int PlumeTurn;
        /// <summary>칸을 새로 만들 때마다 적는 자리(맨홀)가 겹치지 않게.</summary>
        readonly HashSet<long> m_Lids = new HashSet<long>();
        /// <summary>가까이에서만 그리는 작은 천들.</summary>
        internal readonly List<MeshRenderer> SmallCloths = new List<MeshRenderer>();
        /// <summary>불을 피운 드럼통 (소리와 불빛이 함께 읽는다).</summary>
        public readonly List<PlanPoint> DrumFires = new List<PlanPoint>();
        readonly Dictionary<int, Mesh> m_Cloths = new Dictionary<int, Mesh>();
        /// <summary>지금 짓는 지붕의 환풍기 (지붕 기준 자리, w 는 반지름. 둥근 환기통은 음수).</summary>
        readonly List<Vector4> m_RoofFans = new List<Vector4>();

        static readonly NVec s_BladeTone = new NVec(0.5f, 0.52f, 0.53f);
        static NVec N(Vector3 v) => new NVec(v.x, v.y, v.z);

        /// <summary>규칙이 만든 그물을 유니티 그물로 굽는다.</summary>
        internal static Mesh StirBake(StirMesh m, string name, bool keep = false)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int n = m.V.Count;
            var v = new Vector3[n]; var nn = new Vector3[n]; var c = new Color[n];
            var move = new List<Vector4>(n); var pivot = new List<Vector4>(n); var axis = new List<Vector3>(n);
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3(m.V[i].X, m.V[i].Y, m.V[i].Z); nn[i] = new Vector3(m.N[i].X, m.N[i].Y, m.N[i].Z);
                var k = new Color(m.C[i].X, m.C[i].Y, m.C[i].Z);
                c[i] = linear ? k.linear : k;
                var q = m.Move[i]; var p = m.Pivot[i]; var a = m.Axis[i];
                move.Add(new Vector4(q.X, q.Y, q.Z, q.W)); pivot.Add(new Vector4(p.X, p.Y, p.Z, p.W)); axis.Add(new Vector3(a.X, a.Y, a.Z));
            }
            var mesh = new Mesh { name = name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v; mesh.normals = nn; mesh.colors = c;
            mesh.SetUVs(0, move); mesh.SetUVs(1, pivot); mesh.SetUVs(2, axis);
            mesh.SetTriangles(m.T, 0);
            mesh.RecalculateBounds();
            // 나부껴 나간 자락이 화면 가장자리에서 사라지지 않게
            var box = mesh.bounds; box.Expand(1.2f); mesh.bounds = box;
            // keep: 세모를 나중에 골라 뺄 그물은 원본을 남긴다 (은신처의 커튼)
            mesh.UploadMeshData(!keep);
            return mesh;
        }

        internal static MeshRenderer StirRenderer(GameObject go, Mesh mesh, bool shadow)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = StirMat;
            mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return mr;
        }

        MeshRenderer StirChild(Transform under, StirMesh m, string name)
        {
            var mesh = StirBake(m, name);
            m_Meshes.Add(mesh);
            return StirChild(under, mesh, name);
        }

        static MeshRenderer StirChild(Transform under, Mesh mesh, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(under, false);
            return StirRenderer(go, mesh, true);
        }

        void AddPlume(PlumeKind kind, Vector3 at, Vector3 dir, PlanBuilding on = null) => Plumes.Add(new Plume { Kind = kind, At = at, Dir = dir, On = on });

        // ── 물건에 달린 천 ───────────────────────────

        /// <summary>바람이 부는 쪽을 물건 기준으로.</summary>
        static NVec WindOn(Quaternion r) => N(Quaternion.Inverse(r) * new Vector3(SkyRules.WindX, 0f, SkyRules.WindZ));

        /// <summary>깃발과 빨래의 천이면 나부끼는 그물로 달고 참을 돌려준다. 이름(Plaster)은 RaidImpacts 가 총에 맞은 흔들림을 걸 때 찾으므로 그대로 둔다.</summary>
        bool LiveCloth(GameObject go, PlanItem i, Fr f, int v, Surf s)
        {
            if (s != Surf.Plaster || i.Kind != PlanProp.Flagpole && i.Kind != PlanProp.ClothesLine || StirMat == null) return false;
            var zone = LayoutAt(f.P);
            bool flag = i.Kind == PlanProp.Flagpole;
            // 깃발은 바람을 따라 뻗으므로 깃대의 방향마다, 지도의 분위기마다 그물이 다르다
            int key = flag ? 1000 + (Mathf.RoundToInt(Mathf.Repeat(i.Yaw, 360f)) * 32 + (int)zone) * 4 + v : v;
            if (!m_Cloths.TryGetValue(key, out var mesh))
            {
                var m = !flag ? ClothShapes.Laundry(v) : zone == MapLayout.Snow && v % 2 == 0 ? ClothShapes.Windsock(new NVec(0f, 7.7f, 0f), WindOn(f.R), 1f, v) : ClothShapes.Flag(v, WindOn(f.R), zone);
                m_Cloths[key] = mesh = StirBake(m, flag ? "깃발" : "빨래");
                m_Meshes.Add(mesh);
            }
            StirRenderer(go, mesh, true);
            return true;
        }

        /// <summary>노점의 술, 곡마단 천막의 처마 자락, 관제탑의 풍향 자루. 물건이 숨을 때 함께 숨게 물건에 단다.</summary>
        void LiveTrim(Transform g, PlanItem i, Fr f, int v)
        {
            if (StirMat == null || i.Kind != PlanProp.Stall && i.Kind != PlanProp.BigTop && i.Kind != PlanProp.ControlTower) return;
            int key = 200000 + (int)i.Kind * 8 + v;
            bool tower = i.Kind == PlanProp.ControlTower;
            if (tower || !m_Cloths.TryGetValue(key, out var mesh))
            {
                StirMesh m;
                if (tower)
                {
                    m = ClothShapes.Windsock(new NVec(1.6f, 14.4f, 1.6f), WindOn(f.R), 1.25f, v);
                    m.Rod(new NVec(1.6f, 11.4f, 1.6f), new NVec(1.6f, 14.5f, 1.6f), 0.045f, new NVec(0.34f, 0.35f, 0.36f));
                }
                else m = i.Kind == PlanProp.Stall ? ClothShapes.Valance(v, LayoutAt(f.P)) : ClothShapes.Hem(v);
                m_Cloths[key] = mesh = StirBake(m, "나부끼는 자락");
                m_Meshes.Add(mesh);
            }
            var mr = StirChild(g, mesh, "나부끼는 자락");
            if (i.Kind == PlanProp.Stall) { mr.shadowCastingMode = ShadowCastingMode.Off; SmallCloths.Add(mr); }
        }

        /// <summary>천막들의 자락을 칸마다 그물 하나로 모아 단다 (천막은 낮아서 숨지 않는다).</summary>
        void LiveTents()
        {
            if (StirMat == null || Map.Plan == null) return;
            var cells = new SortedDictionary<int, StirMesh>();
            foreach (var i in Map.Plan.Items)
            {
                if (i.Kind != PlanProp.Tent) continue;
                int cell = PropKit.CellAt(new Vector3(i.X, 0f, i.Z));
                if (!cells.TryGetValue(cell, out var m)) cells[cell] = m = new StirMesh();
                ClothShapes.Tent(m, new NVec(i.X, 0f, i.Z), i.Yaw, LivingRules.Pick(i.X, i.Z, 3, 4));
            }
            foreach (var m in cells.Values)
            {
                var mr = StirChild(transform, m, "천막 자락");
                mr.shadowCastingMode = ShadowCastingMode.Off;
                SmallCloths.Add(mr);
            }
        }

        // ── 벽과 지붕 ─────────────────────────────

        /// <summary>바깥벽의 환풍기 날개와 늘어뜨린 천을 달고, 김이 새는 배관을 적는다. 벽이 숨으면 함께 숨는다.</summary>
        void LiveWall(Transform wall, FacadePen pen, List<FacadeMark> marks, PlanBuilding b)
        {
            StirMesh m = null;
            var face = (pen.At(new WallPoint(0f, 0f, 1f)) - pen.At(new WallPoint(0f, 0f, 0f))).normalized;
            NVec At(WallPoint p) => N(pen.At(p));
            foreach (var k in marks)
            {
                if (k.Kind == FacadeKind.Vent && k.Variant >= 3 && LivingRules.FanTurns(k.Seed))
                {
                    // 자리와 크기는 FacadeShapes.Vent 와 같다
                    float s = Mathf.Min(k.W - 0.06f, 0.5f);
                    (m ??= new StirMesh()).Fan(At(new WallPoint(k.U, k.Rect.Y0 + 0.27f, 0.128f)), N(face), s * 0.38f, 0.13f, 3, s_BladeTone, 7f + k.Seed % 5, k.Seed % 7, k.Seed % 2 == 0, 0.2f);
                }
                else if (k.Kind == FacadeKind.Banner) ClothShapes.Banner(m ??= new StirMesh(), k, At, N(face));
                else if (k.Kind == FacadeKind.Pipes)
                {
                    var p = wall.TransformPoint(pen.At(new WallPoint(k.U, k.Y, 0.2f)));
                    if (!LivingRules.PipeLeaks(LayoutAt(p), p.x, p.z)) continue;
                    AddPlume(PlumeKind.Pipe, p, (wall.TransformDirection(face) + Vector3.up * 0.25f).normalized, b);
                }
            }
            if (m != null && StirMat != null) StirChild(wall, m, "벽의 움직이는 것");
        }

        /// <summary>방금 꾸민 지붕의 환풍기를 단다.</summary>
        void LiveRoof(GameObject roof)
        {
            if (m_RoofFans.Count == 0) return;
            if (StirMat != null)
            {
                var m = new StirMesh();
                foreach (var q in m_RoofFans)
                {
                    var at = new NVec(q.x, q.y, q.z);
                    float id = LivingRules.Pick(roof.transform.position.x + q.x, roof.transform.position.z + q.z, 61, 100) * 0.01f;
                    if (q.w < 0f) m.Turbine(at, -q.w, -q.w * 1.7f, 14, new NVec(0.58f, 0.6f, 0.61f), 2.2f + id * 2f, id * 6f);
                    else if (id < 0.7f) m.Fan(at, NVec.UnitY, q.w, 0.17f, 5, s_BladeTone * 0.85f, 8f + id * 6f, id * 6f, false, 0.3f);
                }
                if (m.T.Count > 0) StirChild(roof.transform, m, "지붕의 환풍기");
            }
            m_RoofFans.Clear();
        }

        /// <summary>집의 굴뚝이나 연통에 불을 땐 연기를 낸다. flue 는 지붕 기준 자리.</summary>
        void LiveFlue(GameObject roof, PlanBuilding b, Vector3? flue)
        {
            if (flue.HasValue && LivingRules.HearthLit(LayoutAt(roof.transform.position), b.X0, b.Z0)) AddPlume(PlumeKind.House, roof.transform.position + flue.Value, Vector3.up, b);
        }

        /// <summary>세워 둔 드럼통에 불을 피울지 정하고 적는다. 한 무더기에 하나만 피운다.</summary>
        bool LightDrum(Vector3 p)
        {
            if (Map.Plan == null || !LivingRules.DrumLit(LayoutAt(p), p.x, p.z) || Map.Plan.Indoors(p.x, p.z, 0.6f)) return false;
            foreach (var q in DrumFires) if (q.To(new PlanPoint(p.x, p.z)) < 9f) return false;
            DrumFires.Add(new PlanPoint(p.x, p.z));
            AddPlume(PlumeKind.Drum, p, Vector3.up);
            return true;
        }

        /// <summary>맨홀에서 오르는 김 (도심과 공장의 몇 곳).</summary>
        void LiveLid(float x, float z)
        {
            var zone = LayoutAt(new Vector3(x, 0f, z));
            if (zone != MapLayout.Downtown && zone != MapLayout.Factory || LivingRules.Pick(x, z, 59, 100) >= 30) return;
            if (m_Lids.Add(((long)Mathf.RoundToInt(x * 4f) << 32) ^ (uint)Mathf.RoundToInt(z * 4f))) AddPlume(PlumeKind.Manhole, new Vector3(x, 0.05f, z), Vector3.up);
        }

        /// <summary>설계도에 놓인 물건에서 나는 불과 연기를 적는다 (지도를 다 지은 뒤 한 번).</summary>
        internal void LivePlan()
        {
            LiveTents();
            if (Map.Plan == null) return;
            foreach (var i in Map.Plan.Items)
            {
                var p = new Vector3(i.X, 0f, i.Z);
                if (i.Kind == PlanProp.Campfire)
                {
                    // 켜진 불은 소리·불빛·적의 쉴 자리와 같은 셈을 따른다
                    if (SoundSpots.FireLit(i.X, i.Z)) Plumes.Add(new Plume { Kind = PlumeKind.Campfire, At = p, Dir = Vector3.up, Covered = Map.Plan.Indoors(i.X, i.Z, 0f) });
                }
                else if (i.Kind == PlanProp.Chimney) { if (LivingRules.Pick(i.X, i.Z, 67, 4) != 0) AddPlume(PlumeKind.Stack, p + Vector3.up * 14.2f, Vector3.up); }
                else if (i.Kind == PlanProp.SubwayStairs) AddPlume(PlumeKind.Manhole, p + Vector3.up * 0.1f, Vector3.up);
                else if (i.Kind == PlanProp.Tank && LivingRules.PipeLeaks(LayoutAt(p), i.X, i.Z) && !Map.Plan.Indoors(i.X, i.Z, 0f))
                    AddPlume(PlumeKind.Pipe, p + Vector3.up * 2.85f, new Vector3(0.3f, 1f, 0f));
            }
        }
    }

    /// <summary>
    /// 살아 있는 지도: 바람과 불의 세기를 셰이더에 걸고, 가까운 불과 연기만 그물 하나에 모아 그린다.
    /// 조각의 움직임은 셰이더가 시각(멈추면 함께 멈춘다)으로 셈하므로 몇 걸음 옮길 때만 그물을 다시 모은다.
    /// </summary>
    public sealed class LivingMap : MonoBehaviour
    {
        /// <summary>불과 연기를 그리는 거리, 다시 모으는 걸음, 작은 천을 그리는 거리(m).</summary>
        const float Reach = 62f, Step = 6f, ClothReach = 48f;
        const int MostPuffs = 420, FewPuffs = 150;

        static readonly int s_Wind = Shader.PropertyToID("_LiveWind"), s_Eye = Shader.PropertyToID("_LiveEye"), s_Fire = Shader.PropertyToID("_LiveFire");
        /// <summary>지금 셰이더에 값을 건 전장 (다음 전장이 시작된 뒤 앞 전장이 치워져도 끄지 않게).</summary>
        static LivingMap s_Owner;

        public RaidWorld World;

        Mesh m_Mesh;
        Material m_Mat;
        Vector3 m_At;
        PlanBuilding m_In;
        int m_Known = -1, m_Turn, m_Count, m_Level;
        bool m_Dark;
        float m_Blow, m_Range = Reach, m_NextCloth;
        readonly List<Vector3> m_V = new List<Vector3>(), m_Dir = new List<Vector3>();
        readonly List<Vector4> m_Uv = new List<Vector4>(), m_Set = new List<Vector4>();
        readonly List<Color> m_C = new List<Color>();
        readonly List<int> m_T = new List<int>();

        void Start()
        {
            s_Owner = this;
            World.LivePlan();
            var sh = Shader.Find("Dollcov/Plume");
            if (sh == null || !Surfaces.Available) return;
            m_Mat = new Material(sh) { name = "불과 연기" };
            m_Mat.mainTexture = Surfaces.Noise;
            m_Mesh = new Mesh { name = "불과 연기" };
            m_Mesh.MarkDynamic();
        }

        void OnDestroy()
        {
            if (s_Owner == this)
            {
                s_Owner = null;
                Shader.SetGlobalVector(s_Wind, new Vector4(SkyRules.WindX, SkyRules.WindZ, 0f, 0f));
            }
            if (m_Mesh != null) Destroy(m_Mesh);
            if (m_Mat != null) Destroy(m_Mat);
        }

        void LateUpdate()
        {
            if (World == null || World.Player == null || s_Owner != this) return;
            var w = World.Weather;
            var p = World.Player.transform.position;
            // 바람은 몰아쳤다 잦아든다
            float gust = LivingRules.Gust(w) * (0.7f + 0.6f * Mathf.PerlinNoise(Time.time * 0.13f, 8.3f));
            m_Blow += Time.deltaTime * gust * 1.6f;
            Shader.SetGlobalVector(s_Wind, new Vector4(SkyRules.WindX, SkyRules.WindZ, gust, m_Blow));
            Shader.SetGlobalVector(s_Eye, new Vector4(p.x, p.y + 1.1f, p.z, m_Range));
            Shader.SetGlobalVector(s_Fire, new Vector4(LivingRules.Burn(World.Darkness, w), LivingRules.Smoke(w), 0f, 0f));
            if (Time.unscaledTime >= m_NextCloth) { m_NextCloth = Time.unscaledTime + 0.3f; ShowCloths(p); }
            if (m_Mat == null) return;
            bool dark = World.Darkness > 0.6f;
            if ((p - m_At).sqrMagnitude > Step * Step || m_Known != World.Plumes.Count || m_Turn != World.PlumeTurn || dark != m_Dark || m_Level != GameSettings.Graphics || Left(p)) Gather(p, dark);
            if (m_Count > 0) Graphics.DrawMesh(m_Mesh, Matrix4x4.identity, m_Mat, 0, null, 0, null, ShadowCastingMode.Off, false);
        }

        void ShowCloths(Vector3 p)
        {
            foreach (var r in World.SmallCloths)
            {
                if (r == null) continue;
                bool near = r.bounds.SqrDistance(p) < ClothReach * ClothReach;
                if (r.enabled != near) r.enabled = near;
            }
        }

        static bool Inside(PlanBuilding b, Vector3 p) => b != null && p.x > b.X0 && p.x < b.X1 && p.z > b.Z0 && p.z < b.Z1;

        /// <summary>지난번에 모은 뒤로 건물에 들거나 나왔는지.</summary>
        bool Left(Vector3 p)
        {
            if (m_In != null) return !Inside(m_In, p);
            return World.Map.Plan != null && World.Map.Plan.Indoors(p.x, p.z, 0f);
        }

        // ── 모으기 ──────────────────────────────

        void Gather(Vector3 p, bool dark)
        {
            m_At = p; m_Dark = dark; m_Known = World.Plumes.Count; m_Turn = World.PlumeTurn; m_Level = GameSettings.Graphics;
            m_In = null;
            var plan = World.Map.Plan;
            if (plan != null && plan.Indoors(p.x, p.z, 0f)) foreach (var b in plan.Buildings) if (Inside(b, p)) { m_In = b; break; }
            int most = m_Level <= 0 ? FewPuffs : MostPuffs;
            // 많이 모인 곳에서는 먼 것부터 뺀다
            for (m_Range = Reach; ; m_Range *= 0.8f)
            {
                m_V.Clear(); m_Dir.Clear(); m_Uv.Clear(); m_Set.Clear(); m_C.Clear(); m_T.Clear();
                float far = (m_Range + Step) * (m_Range + Step);
                foreach (var q in World.Plumes)
                {
                    float dx = q.At.x - p.x, dz = q.At.z - p.z;
                    if (dx * dx + dz * dz < far && (q.On == null || q.On != m_In || q.Kind == PlumeKind.Pipe)) Puff(q);
                }
                if (dark) Glowworms(p);
                if (m_V.Count <= most * 4 || m_Range < 18f) break;
            }
            m_Count = m_V.Count / 4;
            m_Mesh.Clear();
            if (m_Count == 0) return;
            m_Mesh.SetVertices(m_V); m_Mesh.SetColors(m_C);
            m_Mesh.SetUVs(0, m_Uv); m_Mesh.SetUVs(1, m_Set); m_Mesh.SetUVs(2, m_Dir);
            m_Mesh.SetTriangles(m_T, 0, false);
            m_Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);   // 셰이더가 옮기므로 늘 보이는 것으로 친다
        }

        void Puff(in Plume q)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int n = 0;
            foreach (var s in LivingRules.Puffs(q.Kind))
            {
                if (q.Covered && s.Kind == PuffKind.Smoke) { n += s.Count; continue; }
                var tint = new Color(s.R, s.G, s.B);
                if (linear) tint = tint.linear;
                tint.a = s.A;
                for (int i = 0; i < s.Count; i++, n++)
                {
                    // 조각마다 다른 수는 자리와 차례로 정한다: 그물을 다시 모아도 연기가 튀지 않는다
                    float id = LivingRules.Pick(q.At.x, q.At.z, 100 + n, 1000) * 0.001f, turn = id * 44f, off = s.Spread * Mathf.Sqrt(Mathf.Repeat(id * 7.7f, 1f));
                    var at = q.At + new Vector3(Mathf.Cos(turn) * off, s.Lift, Mathf.Sin(turn) * off);
                    int b = m_V.Count;
                    for (int k = 0; k < 4; k++)
                    {
                        m_V.Add(at); m_C.Add(tint); m_Dir.Add(q.Dir);
                        m_Uv.Add(new Vector4(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f, (i + 0.35f * id) / s.Count, id));
                        m_Set.Add(new Vector4((int)s.Kind, s.Size, s.Rise, s.Life));
                    }
                    m_T.Add(b); m_T.Add(b + 1); m_T.Add(b + 2); m_T.Add(b); m_T.Add(b + 2); m_T.Add(b + 3);
                }
            }
        }

        /// <summary>맑은 밤의 물가와 풀숲에는 반딧불이 떠돈다.</summary>
        void Glowworms(Vector3 p)
        {
            var plan = World.Map.Plan;
            var w = World.Weather;
            if (plan == null || w == Weather.Rain || w == Weather.Blizzard) return;
            const float Cell = 13f;
            int cx = Mathf.RoundToInt(p.x / Cell), cz = Mathf.RoundToInt(p.z / Cell);
            for (int i = cx - 3; i <= cx + 3; i++)
                for (int j = cz - 3; j <= cz + 3; j++)
                {
                    float x = (i + LivingRules.Pick(i, j, 71, 100) * 0.006f) * Cell, z = (j + LivingRules.Pick(i, j, 73, 100) * 0.006f) * Cell;
                    var zone = World.ZoneAt(new Vector3(x, 0f, z));
                    int odds = zone == MapLayout.Marsh ? 55 : zone == MapLayout.Woods ? 40 : zone == MapLayout.Resort ? 30 : 0;
                    if (LivingRules.Pick(i, j, 79, 100) >= odds || plan.Indoors(x, z, 2f) || plan.OnPaved(x, z, 0f) || plan.OnRoad(x, z, 0f)) continue;
                    Puff(new Plume { Kind = PlumeKind.Fireflies, At = new Vector3(x, 0f, z), Dir = Vector3.up });
                }
        }
    }
}
