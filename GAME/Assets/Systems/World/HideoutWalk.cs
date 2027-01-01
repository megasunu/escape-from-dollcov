using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처. 한 번에 한 층만 짓고(가볍게), 계단 끝에 닿으면 다른 층을 새로 짓는다.
    /// 방 배치는 <see cref="HideoutLayout"/> 이 방 목록만 보고 정한다.
    /// 동료·시설·방 문에서 상호작용 키를 누르면 은신처 화면의 해당 탭으로 돌아간다.
    /// </summary>
    public partial class HideoutWalk : MonoBehaviour
    {
        const float WallHeight = 2.4f;
        const float WallThick = 0.15f;
        const int StairSteps = 12;

        struct Spot
        {
            public Vector3 Pos;
            public float Range;
            public string Label;
            public System.Action Act;
        }

        struct Tag
        {
            public Vector3 Pos;
            public string Text;
            public float Range;
            public Color Color;
        }

        sealed class Resident
        {
            public Transform T;
            public DollVisual Visual;
            public CompanionDefinition Def;
            /// <summary>돌아다니는 방 (작업 마당이면 null).</summary>
            public RoomPlot Room;
            /// <summary>갈 자리와 걸음을 정하는 규칙.</summary>
            public CompanionRoamer Roam;
            /// <summary>함께 옮겨 다니는 이름표와 말 걸기 자리의 번호.</summary>
            public int TagAt, SpotAt;
            public CapsuleCollider Body;
            public float StepTimer;
            /// <summary>가구가 바뀌어 규칙의 자리가 옮겨졌을 때, 걸어서 메울 남은 거리.</summary>
            public Vector3 Slip;
            /// <summary>가까이 다가왔을 때 건네는 한마디 (멀어지면 비움).</summary>
            public string Line;
            public float LineAt;
        }

        GameFlow m_Flow;
        TopDownCamera m_Cam;
        HideoutWalker m_Walker;
        Floor m_Floor;
        FloorPlan m_Plan;
        GameObject m_FloorRoot;
        bool m_Leaving;
        readonly List<Spot> m_Spots = new List<Spot>();
        readonly List<Tag> m_Tags = new List<Tag>();
        readonly List<Resident> m_Residents = new List<Resident>();
        readonly List<CompanionRoamer> m_Roamers = new List<CompanionRoamer>();
        int m_Focus = -1;
        /// <summary>화면을 덮는 검은 막 (1 = 완전히 검음). 층을 옮기면 덮였다가 걷힌다.</summary>
        float m_Fade = 1f;
        /// <summary>상호작용할 수 있는 대상 발밑의 빛나는 고리.</summary>
        Transform m_Ring;
        Material m_RingMat;
        readonly System.Random m_Rng = new System.Random();
        /// <summary>동료가 거닐러 나가는 이 층의 복도.</summary>
        RoamArea m_Corridor;
        /// <summary>앉으면 머리가 내려오는 만큼 (이름표와 말풍선).</summary>
        const float SitDrop = 0.17f;

        PlayerProfile P => m_Flow.Profile;

        public void Begin(GameFlow flow, TopDownCamera cam)
        {
            m_Flow = flow;
            m_Cam = cam;
            m_Walker = HideoutWalker.Spawn(transform, Vector3.zero, 90f, P);
            m_Walker.Cam = cam;
            cam.Target = m_Walker.transform;
            m_Ring = Prim.Make(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(1.2f, 0.005f, 1.2f), Color.white, false, "고리").transform;
            m_RingMat = new Material(Mats.Unlit) { color = new Color(1f, 0.85f, 0.4f, 0.45f) };
            var ringR = m_Ring.GetComponent<Renderer>();
            ringR.sharedMaterial = m_RingMat;
            ringR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Ring.gameObject.SetActive(false);
            GoTo(Floor.Ground, null);
            cam.SnapTo(0f);
        }

        /// <summary>개발용: 지금 층을 다시 만들고(가구를 바꾼 뒤 확인용) room 번째 방 문 안쪽에 선다 (음수면 그대로).</summary>
        public void TestRebuild(int room)
        {
            GoTo(m_Floor, null);
            if (room < 0 || m_Plan.Rooms.Count == 0) return;
            var r = m_Plan.Rooms[room % m_Plan.Rooms.Count];
            m_Walker.Teleport(new Vector3(r.DoorX, 0.05f, r.DoorZ + r.Inward * 1.2f), r.North ? 0f : 180f);
            var f = m_Cam.FlatForward;
            m_Cam.SnapTo(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
        }

        /// <summary>개발용: 1층 작업 마당의 station 번째 시설 앞이나(음수가 아니면), 전시실(층을 옮겨) 문 안쪽에 선다.</summary>
        public void TestStation(int station)
        {
            GoTo(station < 0 ? Floor.Third : Floor.Ground, null);
            var at = Vector3.zero;
            bool north = true;
            if (station < 0)
            {
                foreach (var r in m_Plan.Rooms)
                    if (r.Room.Kind == RoomKind.Display) { at = new Vector3(r.DoorX, 0.05f, r.DoorZ + r.Inward * 0.8f); north = r.North; }
            }
            else if (m_Plan.Stations.Count > 0)
            {
                var sp = m_Plan.Stations[station % m_Plan.Stations.Count];
                north = sp.North;
                at = new Vector3(sp.X, 0.05f, sp.Z + (north ? -1.9f : 1.9f));
            }
            m_Walker.Teleport(at, north ? 0f : 180f);
            m_Cam.SnapTo(north ? 0f : 180f);
        }

        /// <summary>개발용: 동료에게 몸짓을 시키고 보이는 자리에 선다. what 은 sit·work·out, index 는 몇 번째 자리나 동료.</summary>
        public void TestLife(string what, int index)
        {
            GoTo(Floor.Ground, null);
            var can = new List<Resident>();
            foreach (var r in m_Residents)
                if (r.Roam != null && (what == "sit" ? r.Room != null && r.Roam.Home.Seats.Count > 0 : what != "work" || r.Room == null)) can.Add(r);
            if (can.Count == 0) return;
            var who = can[index % can.Count];
            float yaw;
            Vector3 at;
            if (what == "sit")
            {
                who.Roam.TestAct(RoamAct.Sit, index / can.Count);
                at = new Vector3(who.Room.DoorX, 0.05f, who.Room.DoorZ + who.Room.Inward * 0.8f);
                yaw = who.Room.North ? 0f : 180f;
            }
            else if (what == "work")
            {
                who.Roam.TestAct(RoamAct.Work, 0);
                // 돌아보지 않을 만큼 떨어진 맞은편
                float side = who.Roam.Z > 0f ? 1f : -1f;
                at = new Vector3(Mathf.Min(who.Roam.X + 1.4f, m_Plan.HallX1 - 1f), 0.05f, who.Roam.Z - side * 4.1f);
                yaw = side > 0f ? 0f : 180f;
            }
            else
            {
                who.Roam.TestOut();
                float door = who.Room != null ? who.Room.DoorX : m_Plan.HallX0;
                at = new Vector3(door > m_Plan.CorridorX0 + 6.5f ? door - 4.5f : door + 4.5f, 0.05f, 0f);
                yaw = door > at.x ? 90f : 270f;
            }
            m_Walker.Teleport(at, yaw);
            m_Cam.SnapTo(yaw);
        }

        void OnDestroy()
        {
            if (m_FloorRoot != null) MeshBatch.DestroyMeshes(m_FloorRoot);
            if (m_RingMat != null) Destroy(m_RingMat);
            if (m_PlateMat != null) Destroy(m_PlateMat);
            if (m_RedMat != null) Destroy(m_RedMat);
        }

        static List<StationType> StationTypes()
        {
            var l = new List<StationType>();
            foreach (var s in HideoutDatabase.Stations) l.Add(s.Type);
            return l;
        }

        bool FloorOpen(Floor f) => DwellingLogic.Grade(P) >= DwellingLogic.FloorGrade(f);

        static string FloorName(Floor f) => (int)f < DwellingLogic.FloorNames.Length ? DwellingLogic.FloorNames[(int)f] : f.ToString();

        void GoTo(Floor floor, Floor? from)
        {
            ClearCarry(); // 들고 계단을 오르면 가구는 제자리에 남는다
            m_RoomFurniture.Clear();
            m_RoomTags.Clear();
            if (m_FloorRoot != null)
            {
                MeshBatch.DestroyMeshes(m_FloorRoot);
                Destroy(m_FloorRoot);
            }
            m_Spots.Clear();
            m_Tags.Clear();
            m_Residents.Clear();
            m_Roamers.Clear();
            m_Corridor = null;
            m_Focus = -1;
            m_Fade = 1f;
            m_Floor = floor;
            m_Plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, StationTypes());
            // 발소리 바닥: 지하·옥상은 콘크리트, 나머지 층은 나무 마루
            Sfx.DefaultGround = floor == Floor.Basement || floor == Floor.Roof ? Surf.Concrete : Surf.Wood;
            m_FloorRoot = new GameObject(FloorName(floor));
            SfxAmbience.AttachHideout(m_FloorRoot, floor, P.WorldHour); // 층을 떠나면 물체와 함께 사라진다
            m_FloorRoot.transform.SetParent(transform, false);
            BuildFloor();
            HideoutLayout.Arrival(m_Plan, from, out float x, out float z);
            m_Walker.Teleport(new Vector3(x, 0.05f, z), 90f);
            var f = m_Cam.FlatForward;
            m_Cam.SnapTo(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
            ApplyLight();
            if (from != null)
            {
                Notice.Clear();
                Notice.Show(FloorName(floor), UiStyle.Accent, 2f);
                Sfx.Play2D(Sfx.Tab);
            }
        }

        void ApplyLight()
        {
            var sun = m_Flow.Sun;
            sun.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.color = new Color(1f, 0.92f, 0.82f);
            SceneLighting.SetShadowRange(40f, 0);
            RenderSettings.fog = false;
            var cam = m_Cam.Camera;
            // 위는 밝고 아래는 어두운 세 방향 주변광: 점 조명 없이도 입체감이 난다
            switch (m_Floor)
            {
                case Floor.Basement:
                    sun.intensity = 0.4f;
                    RenderSettings.ambientLight = new Color(0.24f, 0.24f, 0.3f);
                    cam.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
                    break;
                case Floor.Roof:
                    sun.intensity = 1.1f;
                    RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.58f);
                    cam.backgroundColor = new Color(0.55f, 0.66f, 0.8f);
                    break;
                default:
                    sun.intensity = 0.85f;
                    RenderSettings.ambientLight = new Color(0.4f, 0.38f, 0.42f);
                    cam.backgroundColor = new Color(0.07f, 0.065f, 0.08f);
                    break;
            }
            var amb = RenderSettings.ambientLight;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = amb * 1.25f + new Color(0.02f, 0.02f, 0.05f);
            RenderSettings.ambientEquatorColor = amb * new Color(1.05f, 0.95f, 0.85f);
            RenderSettings.ambientGroundColor = amb * 0.45f;
        }

        // ── 짓기 ──────────────────────────────

        Color FloorColor => m_Floor == Floor.Basement ? new Color(0.36f, 0.36f, 0.37f)
            : m_Floor == Floor.Roof ? new Color(0.45f, 0.47f, 0.42f)
            : m_Floor == Floor.Third ? new Color(0.42f, 0.3f, 0.22f)
            : new Color(0.5f, 0.38f, 0.27f);

        Color WallColor => m_Floor == Floor.Basement ? new Color(0.5f, 0.5f, 0.52f) : new Color(0.78f, 0.74f, 0.68f);

        float WallH => m_Floor == Floor.Roof ? 1.1f : WallHeight;

        void BuildFloor()
        {
            var root = m_FloorRoot.transform;
            var ground = new MeshBatch();
            var props = new MeshBatch();
            // 시설은 겉면 질감 그물로 (작은 조각은 그림자를 드리우지 않음). 방 가구는 방마다 따로 굽는다 (BuildFurniture)
            m_Furniture = new PropKit(root) { SmallCaster = 0.4f };
            float half = HideoutLayout.CorridorWidth * 0.5f;
            var p = m_Plan;

            // 복도 바닥
            ground.Box(new Vector3((p.CorridorX0 + p.CorridorX1) * 0.5f, -0.05f, 0), new Vector3(p.CorridorX1 - p.CorridorX0, 0.1f, HideoutLayout.CorridorWidth), FloorColor * 0.9f, true);
            // 복도 가운데 깔개
            ground.Box(new Vector3((p.CorridorX0 + p.CorridorX1) * 0.5f, 0.005f, 0), new Vector3(p.CorridorX1 - p.CorridorX0 - 1f, 0.01f, 1.1f), new Color(0.45f, 0.22f, 0.2f));

            BuildStairs(ground, props, half);
            BuildCorridorWalls(half);
            if (p.HasHall) BuildHall(ground, props, half);
            else WallBatch("복도 끝 벽", b => b.Box(new Vector3(p.CorridorX1 + WallThick * 0.5f, WallH * 0.5f, 0), new Vector3(WallThick, WallH, HideoutLayout.CorridorWidth + 2 * WallThick), WallColor, true));

            foreach (var plot in p.Rooms) BuildRoom(plot, ground, props);

            // 바닥과 벽에 질감: 지하·옥상은 콘크리트, 나머지 층은 나무 마루와 회벽 (색은 그대로, 그리기 호출 수도 그대로)
            bool bare = m_Floor == Floor.Basement || m_Floor == Floor.Roof;
            Retexture(ground.Bake(root, "바닥"), bare ? Surf.Concrete : Surf.Wood);
            props.Bake(root, "가구");
            m_Furniture.Bake(new List<Mesh>());
            m_Furniture = null;
            StartRoaming();
        }

        /// <summary>지금 층에서 걸음을 막는 충돌체의 자리.</summary>
        List<RoamRect> FloorSolids()
        {
            Physics.SyncTransforms();
            var solids = new List<RoamRect>();
            foreach (var c in m_FloorRoot.GetComponentsInChildren<BoxCollider>())
            {
                if (!c.enabled || c.isTrigger) continue;
                var b = c.bounds;
                // 바닥판과 머리 위 상인방은 걸음을 막지 않는다
                if (b.max.y < 0.03f || b.min.y > 1.75f) continue;
                solids.Add(new RoamRect(b.min.x, b.min.z, b.max.x, b.max.z, b.max.y));
            }
            return solids;
        }

        /// <summary>방금 지은 층의 충돌체를 읽어, 동료마다 돌아다닐 구역을 정한다.</summary>
        void StartRoaming()
        {
            if (m_Residents.Count == 0) return;
            var solids = FloorSolids();
            RoamArea hall = null;
            m_Corridor = RoamArea.ForCorridor(m_Plan, solids);
            foreach (var r in m_Residents)
            {
                RoamArea area;
                if (r.Room != null)
                {
                    P.RoomItems.TryGetValue(r.Room.Room.Id, out var grid);
                    area = RoamArea.ForRoom(r.Room, grid, solids);
                }
                else area = hall ?? (hall = RoamArea.ForHall(m_Plan, solids, t => HideoutLogic.LevelOf(P, t) > 0));
                var at = r.T.position;
                r.Roam = new CompanionRoamer(area, at.x, at.z, r.T.eulerAngles.y, r.Room != null ? (StationType?)null : r.Def.Station, m_Rng);
                r.Roam.SetDoor(r.Room != null ? RoamDoor.ForRoom(r.Room, area, m_Corridor) : RoamDoor.ForHall(m_Plan, area, m_Corridor));
                m_Roamers.Add(r.Roam);
                Place(r);
            }
        }

        /// <summary>규칙이 정한 자리로 인형과 이름표, 말 걸기 자리를 함께 옮긴다.</summary>
        void Place(Resident r)
        {
            var at = new Vector3(r.Roam.X, 0f, r.Roam.Z) + r.Slip;
            r.T.SetPositionAndRotation(at, Quaternion.Euler(0f, r.Roam.Yaw, 0f));
            var tag = m_Tags[r.TagAt];
            tag.Pos = at + Vector3.up * (2.05f - SitDrop * r.Roam.SitWeight);
            m_Tags[r.TagAt] = tag;
            var spot = m_Spots[r.SpotAt];
            // 앉아 있으면 가구 앞 바닥에서 말을 건다
            spot.Pos = at + r.T.forward * (r.Roam.SitWeight * (RoamArea.SeatInset + 0.3f));
            m_Spots[r.SpotAt] = spot;
            if (r.Body != null) r.Body.center = new Vector3(0, 0.85f, 0.12f * r.Roam.SitWeight);
        }

        /// <summary>동료의 걸음과 한마디. 가까이 오면 멈춰 나를 보고, 멀어지면 다시 돌아다닌다.</summary>
        void UpdateResidents(Vector3 me)
        {
            float dt = Time.deltaTime;
            foreach (var r in m_Residents)
            {
                if (r.T == null || r.Roam == null) continue;
                float ox = r.Roam.X, oz = r.Roam.Z;
                r.Roam.Tick(dt, me.x, me.z, m_Roamers);
                float speed = r.Roam.Speed;
                if (r.Slip != Vector3.zero)
                {
                    r.Slip = Vector3.MoveTowards(r.Slip, Vector3.zero, dt * CompanionRoamer.WalkSpeed);
                    speed = Mathf.Max(speed, CompanionRoamer.WalkSpeed);
                }
                Place(r);
                // 앉고 일어서거나 시설에서 물러날 때는 뒷걸음·옆걸음이므로 간 쪽을 함께 알려 준다
                if (r.Roam.Act != RoamAct.None && dt > 0f) r.Visual.SetMoveVelocity(new Vector3(r.Roam.X - ox, 0f, r.Roam.Z - oz).normalized * speed);
                else r.Visual.SetMoveSpeed(speed);
                r.Visual.SetSitting(r.Roam.SitWeight, r.Roam.ActHeight, r.Roam.ActReach, r.Roam.LookYaw);
                r.Visual.SetWorking(r.Roam.WorkWeight, r.Roam.ActHeight, r.Roam.ActReach);
                if (speed > 0.3f)
                {
                    r.StepTimer -= dt;
                    if (r.StepTimer <= 0f)
                    {
                        r.StepTimer = 0.62f;
                        Sfx.Footstep(r.T.position, 0.2f, false);
                    }
                }
                var d = me - r.T.position;
                d.y = 0;
                float dist = d.magnitude;
                if (dist < 3f && r.Line == null && r.Def != null)
                {
                    var lines = r.Def.Lines;
                    r.Line = lines.Count > 0 ? lines[m_Rng.Next(lines.Count)] : r.Def.JoinLine;
                    r.LineAt = Time.unscaledTime;
                    r.Visual.Smile(4f);
                }
                else if (dist > 4.5f) r.Line = null;
            }
        }

        PropKit m_Furniture;

        /// <summary>구운 묶음의 단색 재질을 같은 색의 질감 재질로 바꾼다 (질감 셰이더가 없으면 그대로).</summary>
        static void Retexture(GameObject root, Surf s)
        {
            if (root == null || !Surfaces.Available) return;
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
                if (mr.sharedMaterial != null) mr.sharedMaterial = Surfaces.Get(s, mr.sharedMaterial.color);
        }

        /// <summary>벽 묶음 하나: 카메라를 가리면 그림자만 남기고 숨는다.</summary>
        void WallBatch(string name, System.Action<MeshBatch> fill)
        {
            var b = new MeshBatch();
            fill(b);
            if (b.Count == 0) return;
            var go = b.Bake(m_FloorRoot.transform, name);
            Retexture(go, m_Floor == Floor.Basement ? Surf.Concrete : Surf.Plaster);
            go.AddComponent<Occluder>();
        }

        void BuildStairs(MeshBatch ground, MeshBatch props, float half)
        {
            var p = m_Plan;
            float SL = HideoutLayout.StairLength, H = HideoutLayout.FloorHeight;
            float run = (SL - 0.5f) / StairSteps, rise = H / StairSteps;
            var step = new Color(0.55f, 0.42f, 0.3f);
            var stepEdge = new Color(0.7f, 0.58f, 0.4f);
            float bottom = p.Down != null ? -H - 0.2f : 0f;

            // 올라가는 계단: 북쪽 절반
            if (p.Up != null)
            {
                ground.Box(new Vector3(SL * 0.5f, -0.05f, half * 0.5f), new Vector3(SL, 0.1f, half), FloorColor * 0.8f, true);
                for (int i = 0; i < StairSteps; i++)
                {
                    float x1 = SL - i * run, x0 = x1 - run, h = (i + 1) * rise;
                    ground.Box(new Vector3((x0 + x1) * 0.5f, h * 0.5f, half * 0.5f), new Vector3(run, h, half), i % 2 == 0 ? step : step * 0.92f, true);
                    ground.Box(new Vector3(x1 - 0.03f, h - 0.01f, half * 0.5f), new Vector3(0.06f, 0.02f, half), stepEdge);
                }
                ground.Box(new Vector3(0.25f, H * 0.5f, half * 0.5f), new Vector3(0.5f, H, half), step, true);
                StairGate(props, p.Up.Value, half * 0.5f, true, half);
            }
            else
            {
                ground.Box(new Vector3(SL * 0.5f, -0.05f, half * 0.5f), new Vector3(SL, 0.1f, half), FloorColor * 0.9f, true);
                props.Box(new Vector3(0.5f, 0.5f, half * 0.5f), new Vector3(0.8f, 1f, half - 0.2f), new Color(0.4f, 0.32f, 0.22f), true);
                props.Box(new Vector3(0.5f, 1.2f, half * 0.6f), new Vector3(0.5f, 0.4f, 0.5f), new Color(0.45f, 0.48f, 0.3f), true);
            }

            // 내려가는 계단: 남쪽 절반
            if (p.Down != null)
            {
                for (int i = 0; i < StairSteps; i++)
                {
                    float x1 = SL - i * run, x0 = x1 - run, top = -(i + 1) * rise;
                    float hgt = top - bottom;
                    ground.Box(new Vector3((x0 + x1) * 0.5f, bottom + hgt * 0.5f, -half * 0.5f), new Vector3(run, hgt, half), i % 2 == 0 ? step * 0.8f : step * 0.72f, true);
                    ground.Box(new Vector3(x1 - 0.03f, top - 0.01f, -half * 0.5f), new Vector3(0.06f, 0.02f, half), stepEdge * 0.8f);
                }
                ground.Box(new Vector3(0.25f, (bottom - H) * 0.5f, -half * 0.5f), new Vector3(0.5f, -H - bottom, half), step * 0.7f, true);
                StairGate(props, p.Down.Value, -half * 0.5f, false, half);
            }
            else
            {
                ground.Box(new Vector3(SL * 0.5f, -0.05f, -half * 0.5f), new Vector3(SL, 0.1f, half), FloorColor * 0.9f, true);
            }

            float top2 = p.Up != null ? H + 1f : WallH;
            WallBatch("계단 벽", b =>
            {
                var c = WallColor * 0.92f;
                float hh = top2 - bottom, cy = bottom + hh * 0.5f;
                b.Box(new Vector3(SL * 0.5f, cy, half + WallThick * 0.5f), new Vector3(SL, hh, WallThick), c, true);
                b.Box(new Vector3(SL * 0.5f, cy, -half - WallThick * 0.5f), new Vector3(SL, hh, WallThick), c, true);
                b.Box(new Vector3(-WallThick * 0.5f, cy, 0), new Vector3(WallThick, hh, HideoutLayout.CorridorWidth + 2 * WallThick), c, true);
                // 가운데 칸막이: 계단 옆으로 떨어지거나 바닥 밑으로 들어가지 않게
                float dTop = p.Up != null ? H + 1f : 1f;
                float dh = dTop - bottom;
                b.Box(new Vector3((SL - 0.6f) * 0.5f, bottom + dh * 0.5f, 0), new Vector3(SL - 0.6f, dh, 0.1f), c * 0.9f, true);
                if (bottom < 0) b.Box(new Vector3(SL - 0.3f, bottom * 0.5f, 0), new Vector3(0.6f, -bottom, 0.1f), c * 0.9f, true);
            });
        }

        /// <summary>계단 입구 이름표, 그리고 아직 열리지 않은 층이면 막는 널빤지.</summary>
        void StairGate(MeshBatch props, Floor to, float z, bool up, float width)
        {
            float SL = HideoutLayout.StairLength;
            bool open = FloorOpen(to);
            string arrow = up ? "▲" : "▼";
            m_Tags.Add(new Tag
            {
                Pos = new Vector3(SL - 0.4f, 1.9f, z),
                Text = open ? $"계단 {arrow} {FloorName(to)}" : $"계단 {arrow} {FloorName(to)}  <color=#f88>(거처 {DwellingLogic.FloorGrade(to)}등급에 열림)</color>",
                Range = 9f,
                Color = Color.white,
            });
            if (open) return;
            var plank = new Color(0.55f, 0.4f, 0.25f);
            float x = SL + 0.05f;
            props.Box(new Vector3(x, 0.55f, z), new Vector3(0.06f, 0.14f, width + 0.1f), Quaternion.Euler(18f, 0, 0), plank);
            props.Box(new Vector3(x, 0.95f, z), new Vector3(0.06f, 0.14f, width + 0.1f), Quaternion.Euler(-16f, 0, 0), plank);
            props.Box(new Vector3(x, 1.35f, z), new Vector3(0.06f, 0.14f, width + 0.1f), Quaternion.Euler(10f, 0, 0), plank * 0.9f);
            props.Solid(new Vector3(x, 1.2f, z), new Vector3(0.2f, 2.4f, width));
        }

        void BuildCorridorWalls(float half)
        {
            var p = m_Plan;
            foreach (bool north in new[] { true, false })
            {
                var doors = new List<float>();
                foreach (var r in p.Rooms) if (r.North == north) doors.Add(r.DoorX);
                doors.Sort();
                float z = north ? half + WallThick * 0.5f : -half - WallThick * 0.5f;
                float dw = HideoutLayout.DoorWidth * 0.5f;
                WallBatch(north ? "북쪽 복도 벽" : "남쪽 복도 벽", b =>
                {
                    float x = p.CorridorX0;
                    foreach (var d in doors)
                    {
                        if (d - dw > x) b.Box(new Vector3((x + d - dw) * 0.5f, WallH * 0.5f, z), new Vector3(d - dw - x, WallH, WallThick), WallColor, true);
                        // 문 위 상인방과 문틀
                        if (WallH > 2.1f) b.Box(new Vector3(d, (2.1f + WallH) * 0.5f, z), new Vector3(dw * 2, WallH - 2.1f, WallThick), WallColor * 0.95f, true);
                        b.Box(new Vector3(d - dw - 0.04f, 1.05f, z), new Vector3(0.08f, 2.1f, WallThick + 0.04f), new Color(0.42f, 0.3f, 0.2f));
                        b.Box(new Vector3(d + dw + 0.04f, 1.05f, z), new Vector3(0.08f, 2.1f, WallThick + 0.04f), new Color(0.42f, 0.3f, 0.2f));
                        x = d + dw;
                    }
                    if (p.CorridorX1 > x) b.Box(new Vector3((x + p.CorridorX1) * 0.5f, WallH * 0.5f, z), new Vector3(p.CorridorX1 - x, WallH, WallThick), WallColor, true);
                });
            }
        }

        void BuildHall(MeshBatch ground, MeshBatch props, float half)
        {
            var p = m_Plan;
            float hz = HideoutLayout.HallDepth * 0.5f, x0 = p.HallX0, x1 = p.HallX1;
            ground.Box(new Vector3((x0 + x1) * 0.5f, -0.05f, 0), new Vector3(x1 - x0, 0.1f, HideoutLayout.HallDepth), new Color(0.42f, 0.4f, 0.37f), true);
            ground.Box(new Vector3((x0 + x1) * 0.5f, 0.005f, 0), new Vector3(x1 - x0 - 2f, 0.01f, 2.2f), new Color(0.5f, 0.46f, 0.36f));
            WallBatch("작업 마당 벽", b =>
            {
                var c = WallColor * 0.95f;
                b.Box(new Vector3((x0 + x1) * 0.5f, WallH * 0.5f, hz + WallThick * 0.5f), new Vector3(x1 - x0, WallH, WallThick), c, true);
                b.Box(new Vector3((x0 + x1) * 0.5f, WallH * 0.5f, -hz - WallThick * 0.5f), new Vector3(x1 - x0, WallH, WallThick), c, true);
                b.Box(new Vector3(x1 + WallThick * 0.5f, WallH * 0.5f, 0), new Vector3(WallThick, WallH, HideoutLayout.HallDepth + 2 * WallThick), c, true);
                float seg = hz - half;
                b.Box(new Vector3(x0 - WallThick * 0.5f, WallH * 0.5f, half + seg * 0.5f), new Vector3(WallThick, WallH, seg), c, true);
                b.Box(new Vector3(x0 - WallThick * 0.5f, WallH * 0.5f, -half - seg * 0.5f), new Vector3(WallThick, WallH, seg), c, true);
            });
            m_Tags.Add(new Tag { Pos = new Vector3(x0 + 1.2f, 2.3f, 0), Text = "<b>작업 마당</b>", Range = 12f, Color = new Color(1f, 0.9f, 0.6f) });

            foreach (var sp in p.Stations)
            {
                var def = HideoutDatabase.Get(sp.Type);
                int lv = HideoutLogic.LevelOf(P, sp.Type);
                var fwd = sp.North ? Vector3.back : Vector3.forward;
                m_Furniture.At(new Vector3(sp.X, 0, sp.Z));
                HideoutProps.Station(m_Furniture, props, sp.Type, lv, HideoutProps.MakeFrame(new Vector3(sp.X, 0, sp.Z), fwd, 2f, 1.2f));
                string name = def?.Name ?? sp.Type.ToString();
                string lvText = lv > 0 ? $"{lv}단계" : "<color=#aaa>아직 없음</color>";
                m_Tags.Add(new Tag { Pos = new Vector3(sp.X, lv > 0 ? 2.7f : 1.2f, sp.Z), Text = $"{name}  {lvText}", Range = 7f, Color = Color.white });
                var type = sp.Type;
                m_Spots.Add(new Spot
                {
                    Pos = new Vector3(sp.X, 0, sp.Z + fwd.z * 1.0f), Range = 1.5f,
                    Label = name + " 살펴보기",
                    Act = () => Leave(s => s.OpenStation(type)),
                });
            }

            // 개인 방이 없는 동료는 맡은 시설 앞에서 시작해 작업 마당을 돌아다닌다
            foreach (var c in CompanionDatabase.All)
            {
                if (!CompanionLogic.IsJoined(P, c.Id) || DwellingLogic.RoomOfCompanion(P, c.Id) != null) continue;
                StationPlot sp = null;
                foreach (var s in p.Stations) if (s.Type == c.Station) { sp = s; break; }
                if (sp == null) continue;
                HideoutLayout.KeeperSpot(sp, out float kx, out float kz);
                AddResident(c, new Vector3(kx, 0, kz), sp.North ? 200f : 20f, null);
            }
        }

        void BuildRoom(RoomPlot r, MeshBatch ground, MeshBatch props)
        {
            var room = r.Room;
            bool restored = DwellingLogic.IsRestored(P, room);
            var rng = new System.Random(StableHash(room.Id));
            float cx = r.X + r.W * 0.5f, cz = r.Z + r.D * 0.5f;
            float back = r.North ? r.Z + r.D : r.Z;

            Color floor = !restored ? new Color(0.22f, 0.2f, 0.18f)
                : room.Kind == RoomKind.Display ? new Color(0.78f, 0.76f, 0.72f)
                : room.Kind == RoomKind.Work ? new Color(0.46f, 0.44f, 0.4f)
                : FloorColor * 1.1f;
            if (restored && m_Floor == Floor.Roof && room.Kind == RoomKind.Living) floor = new Color(0.36f, 0.52f, 0.3f);
            ground.Box(new Vector3(cx, -0.05f, cz), new Vector3(r.W, 0.1f, r.D), floor, true);

            var wall = restored ? WallColor : new Color(0.42f, 0.38f, 0.35f);
            WallBatch(room.Name + " 벽", b =>
            {
                float bz = back - r.Inward * WallThick * 0.5f;
                if (restored)
                {
                    b.Box(new Vector3(cx, WallH * 0.5f, bz), new Vector3(r.W, WallH, WallThick), wall, true);
                    // 걸레받이
                    b.Box(new Vector3(cx, 0.06f, bz - r.Inward * 0.09f), new Vector3(r.W - 0.3f, 0.12f, 0.03f), wall * 0.7f);
                    float face = bz - r.Inward * (WallThick * 0.5f + 0.015f);
                    if (m_Floor != Floor.Basement && WallH > 2f)
                    {
                        // 창문: 틀과 하늘빛 유리, 가운데 창살
                        int wins = r.W > 6.5f ? 2 : 1;
                        for (int i = 0; i < wins; i++)
                        {
                            float wx = r.X + r.W * (i + 1f) / (wins + 1f);
                            b.Box(new Vector3(wx, 1.55f, face), new Vector3(1.1f, 0.95f, 0.04f), new Color(0.45f, 0.33f, 0.22f));
                            b.Box(new Vector3(wx, 1.55f, face - r.Inward * 0.01f), new Vector3(0.96f, 0.81f, 0.04f), new Color(0.62f, 0.76f, 0.9f));
                            b.Box(new Vector3(wx, 1.55f, face - r.Inward * 0.02f), new Vector3(0.05f, 0.81f, 0.03f), new Color(0.45f, 0.33f, 0.22f));
                            b.Box(new Vector3(wx, 1.06f, face - r.Inward * 0.05f), new Vector3(1.2f, 0.05f, 0.12f), new Color(0.55f, 0.42f, 0.3f));
                        }
                    }
                    else
                    {
                        // 지하는 벽등 두 개
                        foreach (float lx in new[] { r.X + r.W * 0.25f, r.X + r.W * 0.75f })
                        {
                            b.Box(new Vector3(lx, 1.85f, face), new Vector3(0.18f, 0.24f, 0.05f), new Color(0.3f, 0.28f, 0.25f));
                            b.Box(new Vector3(lx, 1.88f, face - r.Inward * 0.05f), new Vector3(0.12f, 0.14f, 0.06f), new Color(1f, 0.88f, 0.55f));
                        }
                    }
                }
                else
                {
                    // 무너진 안쪽 벽: 높이가 들쭉날쭉한 조각
                    int n = Mathf.Max(2, Mathf.RoundToInt(r.W / 1.2f));
                    float seg = r.W / n;
                    for (int i = 0; i < n; i++)
                    {
                        float h = WallH * (0.35f + 0.65f * (float)rng.NextDouble());
                        b.Box(new Vector3(r.X + seg * (i + 0.5f), h * 0.5f, bz), new Vector3(seg + 0.01f, h, WallThick), wall * (0.9f + 0.1f * (i % 2)), true);
                    }
                }
                foreach (float sx in new[] { r.X + WallThick * 0.5f, r.X + r.W - WallThick * 0.5f })
                {
                    float h = restored ? WallH : WallH * (0.55f + 0.45f * (float)rng.NextDouble());
                    b.Box(new Vector3(sx, h * 0.5f, cz), new Vector3(WallThick, h, r.D), wall * 0.96f, true);
                }
            });

            // 이름표
            m_RoomTags[room.Id] = m_Tags.Count;
            m_Tags.Add(new Tag { Pos = new Vector3(r.DoorX, 2.6f, r.DoorZ), Text = RoomTitle(room), Range = 9f, Color = Color.white });

            string roomId = room.Id;
            if (!restored)
            {
                // 막힌 입구: 엇갈린 널빤지와 충돌체
                var plank = new Color(0.5f, 0.37f, 0.24f);
                float dz = r.DoorZ - r.Inward * 0.12f;
                float dwid = HideoutLayout.DoorWidth + 0.2f;
                props.Box(new Vector3(r.DoorX, 0.6f, dz), new Vector3(dwid, 0.14f, 0.05f), Quaternion.Euler(0, 0, 14f), plank, false);
                props.Box(new Vector3(r.DoorX, 1.1f, dz), new Vector3(dwid, 0.14f, 0.05f), Quaternion.Euler(0, 0, -12f), plank * 0.9f, false);
                props.Box(new Vector3(r.DoorX, 1.6f, dz), new Vector3(dwid, 0.14f, 0.05f), Quaternion.Euler(0, 0, 8f), plank, false);
                props.Solid(new Vector3(r.DoorX, 1.05f, r.DoorZ + r.Inward * 0.05f), new Vector3(HideoutLayout.DoorWidth, 2.1f, 0.2f));
                // 잔해
                int pieces = 6 + (int)(r.W * r.D / 6f);
                for (int i = 0; i < pieces; i++)
                {
                    float px = r.X + 0.4f + (float)rng.NextDouble() * (r.W - 0.8f);
                    float pz = r.Z + 0.4f + (float)rng.NextDouble() * (r.D - 0.8f);
                    float s = 0.2f + (float)rng.NextDouble() * 0.6f;
                    var rot = Quaternion.Euler((float)rng.NextDouble() * 40f - 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 40f - 20f);
                    var c = i % 3 == 0 ? new Color(0.45f, 0.35f, 0.25f) : new Color(0.38f, 0.36f, 0.34f) * (0.8f + 0.3f * (float)rng.NextDouble());
                    if (i % 5 == 0) props.Box(new Vector3(px, 0.08f, pz), new Vector3(s * 3f, 0.1f, 0.16f), rot, new Color(0.4f, 0.3f, 0.2f));
                    else props.Box(new Vector3(px, s * 0.3f, pz), new Vector3(s, s * 0.6f, s * 0.8f), rot, c);
                }
                m_Spots.Add(new Spot
                {
                    Pos = new Vector3(r.DoorX, 0, r.DoorZ - r.Inward * 0.7f), Range = 1.4f,
                    Label = room.Name + " 되찾기 (거처)",
                    Act = () => Leave(s => s.OpenRoom(roomId)),
                });
                return;
            }

            // 가구와 유물
            BuildFurniture(r);
            m_Spots.Add(new Spot
            {
                Pos = new Vector3(r.DoorX, 0, r.DoorZ + r.Inward * 0.45f), Range = 1.0f,
                Label = room.Name + " 꾸미기 (거처)",
                Act = () => Leave(s => s.OpenRoom(roomId)),
            });

            // 이 방을 쓰는 동료
            int idx = 0;
            foreach (var kv in P.RoomOwner)
            {
                if (kv.Key != room.Id) continue;
                var c = CompanionDatabase.Get(kv.Value);
                if (c == null || !CompanionLogic.IsJoined(P, c.Id)) continue;
                HideoutLayout.StandSpot(r, idx++, out float sx, out float sz);
                AddResident(c, new Vector3(sx, 0, sz), r.North ? 180f : 0f, r);
            }
        }

        readonly List<Rect> m_BubbleRects = new List<Rect>();

        void AddResident(CompanionDefinition c, Vector3 pos, float yaw, RoomPlot room)
        {
            var go = new GameObject(c.Name);
            go.transform.SetParent(m_FloorRoot.transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.85f, 0);
            col.height = 1.7f;
            col.radius = 0.28f;
            var v = DollVisual.Build(go.transform, null, CompanionLogic.LookOf(c), DollVisual.PlayerPalette(c.Outfit, c.WearSet()), false);
            foreach (var hb in v.Hitboxes) hb.GetComponent<Collider>().enabled = false;
            v.SetWeapon(null);
            m_Residents.Add(new Resident { T = go.transform, Visual = v, Body = col, Def = c, Room = room, TagAt = m_Tags.Count, SpotAt = m_Spots.Count });
            m_Tags.Add(new Tag { Pos = pos + Vector3.up * 2.05f, Text = $"{c.Name}  <color=#9cf>{c.Role}</color>", Range = 7f, Color = Color.white });
            string id = c.Id;
            m_Spots.Add(new Spot
            {
                Pos = pos, Range = 1.6f,
                Label = c.Name + "에게 말 걸기",
                Act = () => Leave(s => s.OpenCompanion(id)),
            });
        }

        static int StableHash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char ch in s ?? "") h = h * 31 + ch;
                return h;
            }
        }

        // ── 움직임과 상호작용 ──────────────────────

        void Leave(System.Action<HideoutScreen> then)
        {
            if (m_Leaving) return;
            m_Leaving = true;
            Sfx.Play2D(Sfx.UiClick);
            m_Flow.ExitWalk(then);
        }

        void Update()
        {
            if (m_Leaving || m_Walker == null) return;
            if (GameInput.Pause)
            {
                if (m_Carry == null) { Leave(null); return; }
                PutBack();
            }

            var pos = m_Walker.transform.position;
            float H = HideoutLayout.FloorHeight;
            if (pos.y > H * 0.75f && m_Plan.Up != null && FloorOpen(m_Plan.Up.Value)) { GoTo(m_Plan.Up.Value, m_Floor); return; }
            if (pos.y < -H * 0.75f && m_Plan.Down != null && FloorOpen(m_Plan.Down.Value)) { GoTo(m_Plan.Down.Value, m_Floor); return; }
            if (pos.y < -H - 4f)
            {
                HideoutLayout.Arrival(m_Plan, null, out float ax, out float az);
                m_Walker.Teleport(new Vector3(ax, 0.05f, az), 90f);
            }

            UpdateResidents(pos);
            bool carrying = UpdateFurniture(pos);
            pos = m_Walker.transform.position;

            // 가장 가까운 상호작용 자리
            m_Focus = -1;
            float best = float.MaxValue;
            for (int i = 0; i < m_Spots.Count && !carrying; i++)
            {
                var d = m_Spots[i].Pos - pos;
                d.y = 0;
                float m = d.magnitude;
                if (m < m_Spots[i].Range && m < best) { best = m; m_Focus = i; }
            }
            if (m_Focus >= 0 && GameInput.Interact) { m_Spots[m_Focus].Act?.Invoke(); return; }

            m_Fade = Mathf.MoveTowards(m_Fade, 0f, Time.unscaledDeltaTime * 2.2f);
            if (m_Focus >= 0)
            {
                if (!m_Ring.gameObject.activeSelf) m_Ring.gameObject.SetActive(true);
                float pulse = 1f + Mathf.Sin(Time.time * 4f) * 0.08f;
                m_Ring.position = m_Spots[m_Focus].Pos + Vector3.up * 0.02f;
                m_Ring.localScale = new Vector3(1.2f * pulse, 0.005f, 1.2f * pulse);
            }
            else if (m_Ring.gameObject.activeSelf) m_Ring.gameObject.SetActive(false);
        }

        void OnGUI()
        {
            if (m_Leaving || m_Cam == null) return;
            UiStyle.Begin();
            float W = UiStyle.Width, Hh = UiStyle.Height, s = UiStyle.Scale;
            var cam = m_Cam.Camera;
            var me = m_Walker.transform.position;

            foreach (var t in m_Tags)
            {
                var d = t.Pos - me;
                d.y = 0;
                if (d.magnitude > t.Range) continue;
                var sp = cam.WorldToScreenPoint(t.Pos);
                if (sp.z <= 0) continue;
                var r = new Rect(sp.x / s - 220, (Screen.height - sp.y) / s - 14, 440, 28);
                UiStyle.ShadowLabel(r, t.Text, UiStyle.Center, t.Color);
            }

            if (m_Focus >= 0 && m_Focus < m_Spots.Count)
            {
                string key = GameInput.KeyName(GameInput.Key(GameInput.Action.Interact));
                var box = new Rect(W * 0.5f - 260, Hh - 190, 520, 48);
                UiStyle.Fill(box, new Color(0.05f, 0.05f, 0.07f, 0.85f));
                UiStyle.Frame(box, UiStyle.Accent);
                GUI.Label(box, $"<b>[{key}]</b>  {m_Spots[m_Focus].Label}", UiStyle.Center);
            }

            DrawFurnitureHint(W, Hh);

            // 위쪽: 층과 거처 등급
            var top = new Rect(20, 16, 520, 74);
            UiStyle.Fill(top, new Color(0.05f, 0.05f, 0.06f, 0.8f));
            int grade = DwellingLogic.Grade(P);
            GUI.Label(new Rect(top.x + 16, top.y + 6, top.width - 32, 34), $"<b>{FloorName(m_Floor)}</b>  <color=#aaa>거처 {grade}등급 {DwellingLogic.GradeNames[grade]} · 아늑함 {DwellingLogic.TotalComfort(P)}</color>", UiStyle.Label);
            string keys = $"이동 W·A·S·D  ·  달리기 {GameInput.KeyName(GameInput.Key(GameInput.Action.Sprint))}  ·  카메라 {GameInput.KeyName(GameInput.Key(GameInput.Action.RotateLeft))}·{GameInput.KeyName(GameInput.Key(GameInput.Action.RotateRight))}·휠  ·  나가기 Esc";
            GUI.Label(new Rect(top.x + 16, top.y + 42, top.width - 32, 26), "<color=#99a>" + keys + "</color>", UiStyle.Tiny);

            if (Sfx.Button(new Rect(W - 280, 16, 260, 52), "은신처 화면으로", UiStyle.Button)) Leave(null);
            // 동료 말풍선 (겹치면 뒤엣것을 위로 올려 모두 읽히게 한다)
            m_BubbleRects.Clear();
            foreach (var r in m_Residents)
            {
                if (r.T == null || string.IsNullOrEmpty(r.Line)) continue;
                var sp = cam.WorldToScreenPoint(r.T.position + Vector3.up * (2.45f - (r.Roam != null ? SitDrop * r.Roam.SitWeight : 0f)));
                if (sp.z <= 0) continue;
                float a = Mathf.Clamp01((Time.unscaledTime - r.LineAt) * 4f);
                var size = UiStyle.Small.CalcSize(new GUIContent(r.Line));
                float bw = Mathf.Min(460, size.x + 28), bh = Mathf.Max(34, UiStyle.Small.CalcHeight(new GUIContent(r.Line), bw - 24) + 12);
                var rb = new Rect(sp.x / s - bw * 0.5f, (Screen.height - sp.y) / s - bh, bw, bh);
                for (int i = 0; i < m_BubbleRects.Count; i++)
                    if (m_BubbleRects[i].Overlaps(rb)) { rb.y = m_BubbleRects[i].y - bh - 12; i = -1; } // 늘 위로만 가므로 끝난다
                m_BubbleRects.Add(rb);
                UiStyle.Fill(rb, new Color(0.98f, 0.96f, 0.9f, 0.92f * a));
                UiStyle.Fill(new Rect(rb.center.x - 6, rb.yMax, 12, 8), new Color(0.98f, 0.96f, 0.9f, 0.92f * a));
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(rb.x + 12, rb.y + 6, rb.width - 24, rb.height - 12), "<color=#3a2c28>" + r.Line + "</color>", UiStyle.Small);
                GUI.color = old;
            }

            DrawMiniMap(new Rect(W - 300, 80, 280, 170));
            Notice.Draw(W, Hh - 260);

            if (m_Fade > 0.001f) UiStyle.Fill(new Rect(0, 0, W, Hh), new Color(0, 0, 0, m_Fade));
        }

        /// <summary>지금 층의 작은 지도: 방(되찾음·무너짐), 시설, 동료, 계단, 내 위치.</summary>
        void DrawMiniMap(Rect box)
        {
            var p = m_Plan;
            UiStyle.Fill(box, new Color(0.05f, 0.05f, 0.06f, 0.78f));
            UiStyle.Frame(box, new Color(1, 1, 1, 0.15f));
            var inner = new Rect(box.x + 10, box.y + 10, box.width - 20, box.height - 20);
            float spanX = Mathf.Max(1f, p.MaxX - p.MinX), spanZ = Mathf.Max(1f, p.MaxZ - p.MinZ);
            float k = Mathf.Min(inner.width / spanX, inner.height / spanZ);
            float ox = inner.x + (inner.width - spanX * k) * 0.5f, oy = inner.y + (inner.height - spanZ * k) * 0.5f;
            System.Func<float, float, Vector2> M = (x, z) => new Vector2(ox + (x - p.MinX) * k, oy + (p.MaxZ - z) * k);
            void R(float x0, float z0, float x1, float z1, Color c)
            {
                var a = M(x0, z1); var b = M(x1, z0);
                UiStyle.Fill(new Rect(a.x, a.y, Mathf.Max(1, b.x - a.x), Mathf.Max(1, b.y - a.y)), c);
            }
            float half = HideoutLayout.CorridorWidth * 0.5f;
            R(0, -half, p.CorridorX1, half, new Color(0.55f, 0.5f, 0.45f, 0.8f));
            R(0, -half, HideoutLayout.StairLength, half, new Color(0.8f, 0.7f, 0.4f, 0.8f));
            if (p.HasHall) R(p.HallX0, -HideoutLayout.HallDepth * 0.5f, p.HallX1, HideoutLayout.HallDepth * 0.5f, new Color(0.5f, 0.55f, 0.45f, 0.8f));
            foreach (var r in p.Rooms)
            {
                bool ok = DwellingLogic.IsRestored(P, r.Room);
                R(r.X + 0.1f, r.Z + 0.1f, r.X + r.W - 0.1f, r.Z + r.D - 0.1f, ok ? new Color(0.45f, 0.62f, 0.85f, 0.85f) : new Color(0.4f, 0.22f, 0.2f, 0.85f));
            }
            foreach (var st in p.Stations) R(st.X - 0.8f, st.Z - 0.5f, st.X + 0.8f, st.Z + 0.5f, HideoutLogic.LevelOf(P, st.Type) > 0 ? new Color(1f, 0.75f, 0.35f) : new Color(0.4f, 0.38f, 0.35f));
            foreach (var r in m_Residents)
            {
                if (r.T == null) continue;
                var c = M(r.T.position.x, r.T.position.z);
                UiStyle.Fill(new Rect(c.x - 2.5f, c.y - 2.5f, 5, 5), new Color(0.6f, 0.85f, 1f));
            }
            var me = m_Walker.transform.position;
            var mc = M(me.x, me.z);
            UiStyle.Fill(new Rect(mc.x - 4, mc.y - 4, 8, 8), Color.white);
            UiStyle.Frame(new Rect(mc.x - 5, mc.y - 5, 10, 10), UiStyle.Accent, 1.5f);
            GUI.Label(new Rect(box.x + 8, box.yMax - 24, box.width - 16, 20), "<color=#aaa>" + FloorName(m_Floor) + "</color>", UiStyle.Tiny);
        }
    }
}
