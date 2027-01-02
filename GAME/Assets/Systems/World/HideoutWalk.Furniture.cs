using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Progress;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 걸어 다니는 은신처에서 가구와 유물을 집어 옮기기. 놓을 수 있는지는 <see cref="FurnitureMove"/> 가 정한다.
    /// 가구 그물은 방마다 따로 구워, 옮길 때 그 방의 가구만 새로 굽고 층의 나머지는 그대로 둔다.
    /// </summary>
    public partial class HideoutWalk
    {
        static readonly Color PlateIdle = new Color(1f, 0.85f, 0.4f, 0.22f);
        static readonly Color PlateGood = new Color(0.45f, 1f, 0.55f, 0.45f);
        static readonly Color PlateBad = new Color(1f, 0.25f, 0.2f, 0.45f);

        /// <summary>방 이름표 → 그 방의 가구 그물과 충돌체.</summary>
        readonly Dictionary<string, GameObject> m_RoomFurniture = new Dictionary<string, GameObject>();
        /// <summary>방 이름표 → 문 위 이름표의 번호 (아늑함이 바뀌면 고쳐 쓴다).</summary>
        readonly Dictionary<string, int> m_RoomTags = new Dictionary<string, int>();

        /// <summary>지금 집을 수 있는 물건과 그 방.</summary>
        ItemInstance m_Near;
        RoomPlot m_NearRoom;

        /// <summary>들고 있는 물건 (놓을 때까지 저장 자료에서는 제자리에 있다)과 원래 방, 돌림.</summary>
        ItemInstance m_Carry;
        RoomPlot m_CarryFrom;
        bool m_CarryRot;
        /// <summary>놓일 방과 칸, 놓을 수 있는지.</summary>
        RoomPlot m_DropRoom;
        int m_DropX, m_DropY;
        FurnitureMove.Result m_DropState;
        /// <summary>마지막으로 칸을 따져 본 자리와 그 답 (칸이 바뀔 때만 다시 따진다).</summary>
        (RoomPlot room, int x, int y, bool rot) m_FitKey;
        FurnitureMove.Result m_Fit;

        /// <summary>미리 보기: 들고 있는 가구의 모양.</summary>
        GameObject m_Ghost;
        readonly List<(Renderer r, Material mat)> m_GhostParts = new List<(Renderer, Material)>();
        bool m_GhostRed;
        Material m_RedMat, m_PlateMat;
        /// <summary>집을 가구나 놓일 자리의 바닥에 까는 빛나는 판.</summary>
        Transform m_Plate;

        static KeyCode LiftKey => GameInput.Key(GameInput.Action.Throw);

        // ── 짓기 ──────────────────────────────

        string RoomTitle(RoomDefinition room)
        {
            if (!DwellingLogic.IsRestored(P, room)) return $"<b>{room.Name}</b>  <color=#f99>무너짐</color>";
            string owner = DwellingLogic.OwnerOf(P, room);
            var oc = owner != null ? CompanionDatabase.Get(owner) : null;
            return $"<b>{room.Name}</b>" + (oc != null ? $"  <color=#9cf>{oc.Name}의 방</color>" : "") + $"  <color=#9e9>아늑함 {DwellingLogic.RoomComfort(P, room)}</color>";
        }

        static Vector3 FacingOf(RoomPlot r, float centerX, bool rotated)
        {
            FurnitureMove.Facing(r, centerX, rotated, out float dx, out float dz);
            return new Vector3(dx, 0, dz);
        }

        static void DrawItem(PropKit kit, MeshBatch props, ItemDefinition d, HideoutProps.Frame frame, RoomKind kind, bool live)
        {
            kit.At(frame.Origin);
            // 놓인 가구의 추와 천은 움직이는 그물이 그린다 (들고 있는 동안에는 멈춘 모습)
            HideoutProps.Live = live && RaidWorld.StirMat != null;
            if (d.Decor != null) HideoutProps.Furniture(kit, props, d, frame);
            else if (d.IsRelic) HideoutProps.Relic(kit, props, d, frame, kind == RoomKind.Display);
            HideoutProps.Live = false;
        }

        /// <summary>방 하나의 가구와 유물을 (다시) 짓는다. 들고 있는 물건은 뺀다.</summary>
        void BuildFurniture(RoomPlot r)
        {
            string id = r.Room.Id;
            if (m_RoomFurniture.TryGetValue(id, out var old))
            {
                // 이 물체 아래에는 이 방 가구로 구운 그물만 있다 (동료는 층 바로 아래에 선다)
                m_RoomFurniture.Remove(id);
                MeshBatch.DestroyMeshes(old);
                old.SetActive(false);
                Destroy(old);
            }
            if (!P.RoomItems.TryGetValue(id, out var grid) || grid.Items.Count == 0) return;
            var root = new GameObject(r.Room.Name + " 가구");
            root.transform.SetParent(m_FloorRoot.transform, false);
            m_RoomFurniture[id] = root;
            // 은신처 방 배경과 같은 겉면 질감 그물로 (작은 조각은 그림자를 드리우지 않음)
            var kit = new PropKit(root.transform) { SmallCaster = 0.4f };
            var props = new MeshBatch();
            foreach (var it in grid.Items)
            {
                if (it.Def == null || it == m_Carry) continue;
                HideoutLayout.CellCenter(r, it.X, it.Y, it.Width, it.Height, out float x, out float z);
                DrawItem(kit, props, it.Def, HideoutProps.MakeFrame(new Vector3(x, 0, z), FacingOf(r, x, it.Rotated), it.Width * HideoutLayout.Cell, it.Height * HideoutLayout.Cell), r.Room.Kind, true);
            }
            props.Bake(root.transform, "가구");
            kit.Bake(new List<Mesh>());
        }

        // ── 집기·놓기 ──────────────────────────────

        /// <summary>집을 가구를 찾거나, 들고 있으면 놓일 자리를 정하고 단추를 살핀다. 들고 있는 동안 참.</summary>
        bool UpdateFurniture(Vector3 me)
        {
            var dir = m_Walker.transform.forward;
            if (m_Carry == null)
            {
                m_Near = null;
                m_NearRoom = m_Plan.RoomAt(me.x, me.z);
                if (m_NearRoom != null && DwellingLogic.IsRestored(P, m_NearRoom.Room) && P.RoomItems.TryGetValue(m_NearRoom.Room.Id, out var grid))
                    m_Near = FurnitureMove.Pick(m_NearRoom, grid, me.x, me.z, dir.x, dir.z);
                if (m_Near == null) { ShowPlate(null, default); return false; }
                if (Input.GetKeyDown(LiftKey)) Lift();
                else ShowPlate(FurnitureMove.Footprint(m_NearRoom, m_Near), PlateIdle);
                if (m_Carry == null) return false;
            }
            else if (Input.GetKeyDown(LiftKey))
            {
                if (m_DropState == FurnitureMove.Result.Ok) { Drop(); return false; }
                Notice.Show(FurnitureMove.ResultText[(int)m_DropState], UiStyle.Bad, 1.5f);
            }
            else if (Input.GetMouseButtonDown(1)) { PutBack(); return false; }
            else if (GameInput.Reload)
            {
                m_CarryRot = !m_CarryRot;
                Sfx.Play2D(Sfx.UiClick);
            }
            Aim(me, dir);
            return true;
        }

        void Lift()
        {
            m_Carry = m_Near;
            m_CarryFrom = m_NearRoom;
            m_CarryRot = m_Near.Rotated;
            m_Near = null;
            m_FitKey = default;
            BuildFurniture(m_CarryFrom);
            RefreshLife();
            RouseFrom(m_CarryFrom, m_Carry);

            // 원점에 문 쪽을 보게 지어 두고, 통째로 옮기고 돌린다
            m_Ghost = new GameObject("들고 있는 가구");
            m_Ghost.transform.SetParent(m_FloorRoot.transform, false);
            var kit = new PropKit(m_Ghost.transform) { SmallCaster = 0.4f };
            var props = new MeshBatch();
            var d = m_Carry.Def;
            DrawItem(kit, props, d, HideoutProps.MakeFrame(Vector3.zero, Vector3.back, d.Width * HideoutLayout.Cell, d.Height * HideoutLayout.Cell), m_CarryFrom.Room.Kind, false);
            props.Bake(m_Ghost.transform, "가구");
            kit.Bake(new List<Mesh>());
            foreach (var c in m_Ghost.GetComponentsInChildren<Collider>()) c.enabled = false;
            m_GhostParts.Clear();
            foreach (var r in m_Ghost.GetComponentsInChildren<Renderer>()) m_GhostParts.Add((r, r.sharedMaterial));
            m_GhostRed = false;
            m_Ghost.SetActive(false);
            Sfx.Play2D(Sfx.Pickup);
        }

        /// <summary>집어 든 가구에 앉아 있거나 앉으러 가던 동료를 일으켜 비켜 세운다.</summary>
        void RouseFrom(RoomPlot room, ItemInstance item)
        {
            var own = FurnitureMove.Footprint(room, item);
            var me = m_Walker.transform.position;
            foreach (var r in m_Residents)
            {
                if (r.Room != room || r.Roam == null) continue;
                r.Roam.Home.Lift(own);
                r.Roam.LiftSeat(own, me.x, me.z);
            }
        }

        /// <summary>내 앞의 놓일 자리를 정하고 미리 보여 준다.</summary>
        void Aim(Vector3 me, Vector3 dir)
        {
            var d = m_Carry.Def;
            int w = m_CarryRot ? d.Height : d.Width, h = m_CarryRot ? d.Width : d.Height;
            FurnitureMove.Ahead(w, h, me.x, me.z, dir.x, dir.z, out float x, out float z);
            var room = m_Plan.RoomAt(me.x, me.z) ?? m_Plan.RoomAt(x, z);
            if (room != null && !DwellingLogic.IsRestored(P, room.Room)) room = null;
            m_DropRoom = room;
            var facing = Vector3.back;
            RoamRect foot;
            if (room == null)
            {
                m_DropState = FurnitureMove.Result.OutOfRoom;
                if (m_CarryRot) facing = Vector3.right;
                foot = new RoamRect(x - w * 0.5f, z - h * 0.5f, x + w * 0.5f, z + h * 0.5f);
            }
            else
            {
                FurnitureMove.Target(room, d, m_CarryRot, me.x, me.z, dir.x, dir.z, out m_DropX, out m_DropY);
                var key = (room, m_DropX, m_DropY, m_CarryRot);
                if (!key.Equals(m_FitKey))
                {
                    m_FitKey = key;
                    P.RoomItems.TryGetValue(room.Room.Id, out var grid);
                    m_Fit = FurnitureMove.Check(room, grid, m_Carry, m_DropX, m_DropY, m_CarryRot);
                }
                m_DropState = m_Fit;
                if (m_Fit == FurnitureMove.Result.Ok && SomeoneAt(room, me)) m_DropState = FurnitureMove.Result.Occupied;
                HideoutLayout.CellCenter(room, m_DropX, m_DropY, w, h, out x, out z);
                facing = FacingOf(room, x, m_CarryRot);
                foot = FurnitureMove.Footprint(room, m_DropX, m_DropY, w, h);
            }

            bool ok = m_DropState == FurnitureMove.Result.Ok;
            var at = new Vector3(x, 0.04f, z);
            var rot = Quaternion.LookRotation(-facing, Vector3.up);
            var t = m_Ghost.transform;
            if (!m_Ghost.activeSelf) { m_Ghost.SetActive(true); t.SetPositionAndRotation(at, rot); }
            float k = 1f - Mathf.Exp(-Time.deltaTime * 18f);
            t.SetPositionAndRotation(Vector3.Lerp(t.position, at, k), Quaternion.Slerp(t.rotation, rot, k));
            if (m_GhostRed == ok)
            {
                m_GhostRed = !ok;
                if (m_RedMat == null) m_RedMat = new Material(Mats.Unlit) { color = new Color(1f, 0.3f, 0.25f, 0.55f) };
                foreach (var (r, mat) in m_GhostParts) r.sharedMaterial = ok ? mat : m_RedMat;
            }
            ShowPlate(foot, ok ? PlateGood : PlateBad);
        }

        bool SomeoneAt(RoomPlot room, Vector3 me)
        {
            if (FurnitureMove.Touches(room, m_Carry.Def, m_DropX, m_DropY, m_CarryRot, me.x, me.z)) return true;
            foreach (var r in m_Residents)
            {
                if (r.Roam == null) continue;
                if (FurnitureMove.Touches(room, m_Carry.Def, m_DropX, m_DropY, m_CarryRot, r.Roam.X, r.Roam.Z)) return true;
                // 앉은 동료의 다리가 나온 자리도 비워 둔다
                var feet = m_Spots[r.SpotAt].Pos;
                if (r.Roam.SitWeight > 0f && FurnitureMove.Touches(room, m_Carry.Def, m_DropX, m_DropY, m_CarryRot, feet.x, feet.z)) return true;
            }
            return false;
        }

        void Drop()
        {
            var grid = DwellingLogic.GridOf(P, m_DropRoom.Room);
            var res = FurnitureMove.Place(m_DropRoom, grid, m_Carry, m_DropX, m_DropY, m_CarryRot);
            if (res != FurnitureMove.Result.Ok) { Notice.Show(FurnitureMove.ResultText[(int)res], UiStyle.Bad, 1.5f); return; }
            m_Flow.SaveNow();
            var from = m_CarryFrom;
            var to = m_DropRoom;
            string name = m_Carry.Def.Name;
            ClearCarry();
            Settle(from);
            if (to != from) Settle(to);
            Notice.Show(name + " — 옮겨 놓았습니다", UiStyle.Good, 1.5f);
            Sfx.Play2D(Sfx.Pickup);
        }

        /// <summary>그만두기: 집었던 자리에 그대로 되돌린다.</summary>
        void PutBack()
        {
            var from = m_CarryFrom;
            ClearCarry();
            Settle(from);
            Notice.Show("가구를 제자리에 두었습니다", UiStyle.Muted, 1.5f);
            Sfx.Play2D(Sfx.UiClick);
        }

        /// <summary>방의 가구가 바뀐 뒤: 그 방의 가구만 다시 짓고, 동료의 길과 이름표를 맞추고, 가구에 낀 나를 비켜 세운다.</summary>
        void Settle(RoomPlot room)
        {
            BuildFurniture(room);
            RefreshLife();
            if (m_RoomTags.TryGetValue(room.Room.Id, out int at))
            {
                var tag = m_Tags[at];
                tag.Text = RoomTitle(room.Room);
                m_Tags[at] = tag;
            }
            P.RoomItems.TryGetValue(room.Room.Id, out var grid);
            var me = m_Walker.transform.position;
            float x = me.x, z = me.z;
            if (FurnitureMove.StepOut(room, grid, ref x, ref z))
                m_Walker.Teleport(new Vector3(x, 0.05f, z), m_Walker.transform.eulerAngles.y);
            RerouteResidents(room);
        }

        /// <summary>이 방의 동료가 새 가구 자리를 따라 걷게 한다. 서 있던 곳에서 이어 가고, 앉은 가구가 그대로면 계속 앉아 있는다.</summary>
        void RerouteResidents(RoomPlot room)
        {
            RoamArea area = null;
            RoamDoor door = null;
            var me = m_Walker.transform.position;
            foreach (var r in m_Residents)
            {
                if (r.Room != room || r.Roam == null) continue;
                if (area == null)
                {
                    P.RoomItems.TryGetValue(room.Room.Id, out var grid);
                    area = RoamArea.ForRoom(room, grid, FloorSolids());
                    door = RoamDoor.ForRoom(room, area, m_Corridor);
                }
                var was = r.T.position;
                r.Roam.Refit(area, door, me.x, me.z);
                // 새 구역의 칸에 맞추느라 자리가 바뀌면 걸어서 옮겨 간다
                r.Slip = new Vector3(was.x - r.Roam.X, 0, was.z - r.Roam.Z);
            }
        }

        /// <summary>들고 있던 것과 미리 보기를 치운다 (저장 자료는 그대로).</summary>
        void ClearCarry()
        {
            m_Carry = m_Near = null;
            m_CarryFrom = m_DropRoom = m_NearRoom = null;
            m_GhostParts.Clear();
            if (m_Ghost != null)
            {
                MeshBatch.DestroyMeshes(m_Ghost);
                Destroy(m_Ghost);
                m_Ghost = null;
            }
            ShowPlate(null, default);
        }

        void ShowPlate(RoamRect? foot, Color color)
        {
            if (foot == null)
            {
                if (m_Plate != null && m_Plate.gameObject.activeSelf) m_Plate.gameObject.SetActive(false);
                return;
            }
            if (m_Plate == null)
            {
                m_Plate = Prim.Box(transform, Vector3.zero, Vector3.one, Color.white, false, "가구 자리").transform;
                m_PlateMat = new Material(Mats.Unlit);
                var r = m_Plate.GetComponent<Renderer>();
                r.sharedMaterial = m_PlateMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var f = foot.Value;
            m_Plate.gameObject.SetActive(true);
            m_Plate.position = new Vector3((f.X0 + f.X1) * 0.5f, 0.03f, (f.Z0 + f.Z1) * 0.5f);
            m_Plate.localScale = new Vector3(f.X1 - f.X0 + 0.12f, 0.01f, f.Z1 - f.Z0 + 0.12f);
            m_PlateMat.color = color;
        }

        // ── 안내 글 ──────────────────────────────

        void DrawFurnitureHint(float W, float Hh)
        {
            string key = $"<b>[{GameInput.KeyName(LiftKey)}]</b>";
            if (m_Carry == null)
            {
                if (m_Near == null) return;
                var one = new Rect(W * 0.5f - 260, Hh - 134, 520, 44);
                UiStyle.Fill(one, new Color(0.05f, 0.05f, 0.07f, 0.85f));
                UiStyle.Frame(one, PlateIdle);
                GUI.Label(one, $"{key}  {m_Near.Def.Name} 집어 옮기기", UiStyle.Center);
                return;
            }
            bool ok = m_DropState == FurnitureMove.Result.Ok;
            var box = new Rect(W * 0.5f - 330, Hh - 178, 660, 88);
            UiStyle.Fill(box, new Color(0.05f, 0.05f, 0.07f, 0.88f));
            UiStyle.Frame(box, ok ? UiStyle.Good : UiStyle.Bad);
            string state = ok ? "<color=#8f9>" : "<color=#f77>";
            GUI.Label(new Rect(box.x, box.y + 4, box.width, 40), $"<b>{m_Carry.Def.Name}</b>  {state}{FurnitureMove.ResultText[(int)m_DropState]}</color>", UiStyle.Center);
            string turn = GameInput.KeyName(GameInput.Key(GameInput.Action.Reload));
            GUI.Label(new Rect(box.x, box.y + 44, box.width, 40), $"{key} 놓기   <b>[{turn}]</b> 돌리기   <b>[우클릭·Esc]</b> 그만두기", UiStyle.Center);
        }
    }
}
