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
    public class HideoutWalk : MonoBehaviour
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

        struct Resident
        {
            public Transform T;
            public float Yaw;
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
        int m_Focus = -1;

        PlayerProfile P => m_Flow.Profile;

        public void Begin(GameFlow flow, TopDownCamera cam)
        {
            m_Flow = flow;
            m_Cam = cam;
            m_Walker = HideoutWalker.Spawn(transform, Vector3.zero, 90f, P);
            m_Walker.Cam = cam;
            cam.Target = m_Walker.transform;
            GoTo(Floor.Ground, null);
            cam.SnapTo(0f);
        }

        void OnDestroy()
        {
            if (m_FloorRoot != null) MeshBatch.DestroyMeshes(m_FloorRoot);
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
            if (m_FloorRoot != null)
            {
                MeshBatch.DestroyMeshes(m_FloorRoot);
                Destroy(m_FloorRoot);
            }
            m_Spots.Clear();
            m_Tags.Clear();
            m_Residents.Clear();
            m_Focus = -1;
            m_Floor = floor;
            m_Plan = HideoutLayout.Plan(floor, DwellingDatabase.Rooms, StationTypes());
            m_FloorRoot = new GameObject(FloorName(floor));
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
                Sfx.Play2D(Sfx.UiClick);
            }
        }

        void ApplyLight()
        {
            var sun = m_Flow.Sun;
            sun.transform.rotation = Quaternion.Euler(58f, -28f, 0f);
            sun.shadows = LightShadows.Hard;
            sun.color = new Color(1f, 0.94f, 0.86f);
            QualitySettings.shadowDistance = 40f;
            RenderSettings.fog = false;
            var cam = m_Cam.Camera;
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

            ground.Bake(root, "바닥");
            props.Bake(root, "가구");
        }

        /// <summary>벽 묶음 하나: 카메라를 가리면 그림자만 남기고 숨는다.</summary>
        void WallBatch(string name, System.Action<MeshBatch> fill)
        {
            var b = new MeshBatch();
            fill(b);
            if (b.Count == 0) return;
            var go = b.Bake(m_FloorRoot.transform, name);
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
                HideoutProps.Station(props, sp.Type, lv, HideoutProps.MakeFrame(new Vector3(sp.X, 0, sp.Z), fwd, 2f, 1.2f));
                string name = def?.Name ?? sp.Type.ToString();
                string lvText = lv > 0 ? $"{lv}단계" : "<color=#aaa>아직 없음</color>";
                m_Tags.Add(new Tag { Pos = new Vector3(sp.X, 2.0f, sp.Z), Text = $"{name}  {lvText}", Range = 7f, Color = Color.white });
                var type = sp.Type;
                m_Spots.Add(new Spot
                {
                    Pos = new Vector3(sp.X, 0, sp.Z + fwd.z * 1.0f), Range = 1.5f,
                    Label = name + " 살펴보기",
                    Act = () => Leave(s => s.OpenStation(type)),
                });
            }

            // 개인 방이 없는 동료는 맡은 시설 앞에 선다
            foreach (var c in CompanionDatabase.All)
            {
                if (!CompanionLogic.IsJoined(P, c.Id) || DwellingLogic.RoomOfCompanion(P, c.Id) != null) continue;
                StationPlot sp = null;
                foreach (var s in p.Stations) if (s.Type == c.Station) { sp = s; break; }
                if (sp == null) continue;
                HideoutLayout.KeeperSpot(sp, out float kx, out float kz);
                AddResident(c, new Vector3(kx, 0, kz), sp.North ? 200f : 20f);
            }
        }

        void BuildRoom(RoomPlot r, MeshBatch ground, MeshBatch props)
        {
            var room = r.Room;
            bool restored = DwellingLogic.IsRestored(P, room);
            var rng = new System.Random(StableHash(room.Id));
            float cx = r.X + r.W * 0.5f, cz = r.Z + r.D * 0.5f;
            float back = r.North ? r.Z + r.D : r.Z;
            var fwd = new Vector3(0, 0, -r.Inward);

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
            string owner = DwellingLogic.OwnerOf(P, room);
            var oc = owner != null ? CompanionDatabase.Get(owner) : null;
            string title = restored
                ? $"<b>{room.Name}</b>" + (oc != null ? $"  <color=#9cf>{oc.Name}의 방</color>" : "") + $"  <color=#9e9>아늑함 {DwellingLogic.RoomComfort(P, room)}</color>"
                : $"<b>{room.Name}</b>  <color=#f99>무너짐</color>";
            m_Tags.Add(new Tag { Pos = new Vector3(r.DoorX, 2.6f, r.DoorZ), Text = title, Range = 9f, Color = Color.white });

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
            if (P.RoomItems.TryGetValue(room.Id, out var grid))
            {
                foreach (var it in grid.Items)
                {
                    if (it.Def == null) continue;
                    HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float fx, out float fz);
                    var frame = HideoutProps.MakeFrame(new Vector3(fx, 0, fz), fwd, it.Width * HideoutLayout.Cell, it.Height * HideoutLayout.Cell);
                    if (it.Def.Decor != null) HideoutProps.Furniture(props, it.Def, frame);
                    else if (it.Def.IsRelic) HideoutProps.Relic(props, it.Def, frame, room.Kind == RoomKind.Display);
                }
            }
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
                AddResident(c, new Vector3(sx, 0, sz), r.North ? 180f : 0f);
            }
        }

        void AddResident(CompanionDefinition c, Vector3 pos, float yaw)
        {
            var go = new GameObject(c.Name);
            go.transform.SetParent(m_FloorRoot.transform, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.85f, 0);
            col.height = 1.7f;
            col.radius = 0.28f;
            var v = DollVisual.Build(go.transform, null, CompanionLogic.LookOf(c), DollVisual.PlayerPalette(c.Outfit, c.Accessory), false);
            foreach (var hb in v.Hitboxes) hb.GetComponent<Collider>().enabled = false;
            v.SetWeapon(null);
            m_Residents.Add(new Resident { T = go.transform, Yaw = yaw });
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
            if (GameInput.Pause) { Leave(null); return; }

            var pos = m_Walker.transform.position;
            float H = HideoutLayout.FloorHeight;
            if (pos.y > H * 0.75f && m_Plan.Up != null && FloorOpen(m_Plan.Up.Value)) { GoTo(m_Plan.Up.Value, m_Floor); return; }
            if (pos.y < -H * 0.75f && m_Plan.Down != null && FloorOpen(m_Plan.Down.Value)) { GoTo(m_Plan.Down.Value, m_Floor); return; }
            if (pos.y < -H - 4f)
            {
                HideoutLayout.Arrival(m_Plan, null, out float ax, out float az);
                m_Walker.Teleport(new Vector3(ax, 0.05f, az), 90f);
            }

            // 가장 가까운 상호작용 자리
            m_Focus = -1;
            float best = float.MaxValue;
            for (int i = 0; i < m_Spots.Count; i++)
            {
                var d = m_Spots[i].Pos - pos;
                d.y = 0;
                float m = d.magnitude;
                if (m < m_Spots[i].Range && m < best) { best = m; m_Focus = i; }
            }
            if (m_Focus >= 0 && GameInput.Interact) { m_Spots[m_Focus].Act?.Invoke(); return; }

            // 동료는 가까이 오면 나를 본다
            foreach (var r in m_Residents)
            {
                if (r.T == null) continue;
                var d = pos - r.T.position;
                d.y = 0;
                float yaw = d.magnitude < 3.5f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : r.Yaw;
                var want = Quaternion.Euler(0, yaw, 0);
                r.T.rotation = Quaternion.Slerp(r.T.rotation, want, 1f - Mathf.Exp(-Time.deltaTime * 4f));
            }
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

            // 위쪽: 층과 거처 등급
            var top = new Rect(20, 16, 520, 74);
            UiStyle.Fill(top, new Color(0.05f, 0.05f, 0.06f, 0.8f));
            int grade = DwellingLogic.Grade(P);
            GUI.Label(new Rect(top.x + 16, top.y + 6, top.width - 32, 34), $"<b>{FloorName(m_Floor)}</b>  <color=#aaa>거처 {grade}등급 {DwellingLogic.GradeNames[grade]} · 아늑함 {DwellingLogic.TotalComfort(P)}</color>", UiStyle.Label);
            string keys = $"이동 W·A·S·D  ·  달리기 {GameInput.KeyName(GameInput.Key(GameInput.Action.Sprint))}  ·  카메라 {GameInput.KeyName(GameInput.Key(GameInput.Action.RotateLeft))}·{GameInput.KeyName(GameInput.Key(GameInput.Action.RotateRight))}·휠  ·  나가기 Esc";
            GUI.Label(new Rect(top.x + 16, top.y + 42, top.width - 32, 26), "<color=#99a>" + keys + "</color>", UiStyle.Tiny);

            if (GUI.Button(new Rect(W - 280, 16, 260, 52), "은신처 화면으로", UiStyle.Button)) Leave(null);
            Notice.Draw(W, Hh - 260);
        }
    }
}
