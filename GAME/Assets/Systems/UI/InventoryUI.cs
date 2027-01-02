using System;
using System.Collections.Generic;
using System.Text;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    public struct MenuEntry
    {
        public string Label;
        public Action Act;

        public MenuEntry(string label, Action act)
        {
            Label = label;
            Act = act;
        }
    }

    /// <summary>
    /// 칸 단위 가방 화면. 끌어서 옮기기, R로 돌리기, Ctrl+클릭 빠른 이동, 우클릭 메뉴를 지원한다.
    /// OnGUI 안에서 BeginFrame → DrawGrid/DrawSlot … → EndFrame 순서로 호출한다.
    /// </summary>
    public class InventoryUI
    {
        public const float Cell = 46f;

        public Loadout Loadout;
        /// <summary>Ctrl+클릭: (물건, 지금 들어 있는 격자 또는 null) → 옮겼으면 true</summary>
        public Func<ItemInstance, GridInventory, bool> QuickMove;
        /// <summary>우클릭 메뉴 항목</summary>
        public Func<ItemInstance, List<MenuEntry>> ContextMenu;
        /// <summary>장비 교체로 밀려난 물건을 둘 곳을 찾는다.</summary>
        public Func<ItemInstance, bool> PlaceAnywhere;
        /// <summary>설명창에 덧붙일 줄 (예: 판매가).</summary>
        public Func<ItemInstance, string> ExtraInfo;
        /// <summary>아직 뒤지지 않은 물건이면 0 이상(뒤지는 진행도), 보이면 음수.</summary>
        public Func<ItemInstance, float> HiddenState;

        ItemInstance m_Drag;
        bool m_DragRot;
        Vector2 m_Grab;
        bool m_DropHandled;
        ItemInstance m_Hover;
        List<MenuEntry> m_Menu;
        ItemInstance m_MenuItem;
        Vector2 m_MenuPos;

        public bool IsDragging => m_Drag != null;
        public bool MenuOpen => m_Menu != null;

        public void Cancel()
        {
            m_Drag = null;
            m_Menu = null;
        }

        public void BeginFrame()
        {
            m_Hover = null;
            m_DropHandled = false;
            // 끄는 사이에 다 써서 사라진 물건(재장전에 쓴 탄, 다 쓴 의료품)이면 놓을 수 없게 끌기를 그만둔다
            if (m_Drag != null && !ItemMoves.Exists(Loadout, m_Drag)) m_Drag = null;
            // 메뉴를 열어 둔 사이에 없어진 물건(건네준 선물, 재장전에 쓴 탄)이면 메뉴를 닫는다: 없는 물건을 팔거나 버릴 수 있었다
            if (m_Menu != null && !ItemMoves.Exists(Loadout, m_MenuItem)) m_Menu = null;
        }

        // ── 격자 ────────────────────────────────

        /// <summary>격자를 그린다. 보이는 줄 수를 제한하면 휠로 넘길 수 있고, 새 시작 줄을 돌려준다.</summary>
        public int DrawGrid(GridInventory g, Vector2 pos, string label, int rowOffset = 0, int visibleRows = -1)
        {
            if (g == null) return rowOffset;
            var e = Event.current;
            Vector2 mouse = e.mousePosition;
            int rows = visibleRows < 0 ? g.Height : Mathf.Min(visibleRows, g.Height);
            rowOffset = Mathf.Clamp(rowOffset, 0, Mathf.Max(0, g.Height - rows));
            var area = new Rect(pos.x, pos.y, g.Width * Cell, rows * Cell);

            if (!string.IsNullOrEmpty(label))
                GUI.Label(new Rect(pos.x, pos.y - 26, area.width + 200, 24), label, UiStyle.Small);

            UiStyle.Fill(new Rect(area.x - 2, area.y - 2, area.width + 4, area.height + 4), new Color(0, 0, 0, 0.5f));
            // 칸 바탕은 무늬 한 장을 되풀이해 한 번에 그린다
            UiStyle.CellTiles(area, g.Width, rows, (int)Cell, UiStyle.Cell);

            // 놓을 자리 미리 보기
            if (m_Drag != null && area.Contains(mouse))
            {
                CellUnder(g, pos, rowOffset, mouse, out int cx, out int cy);
                int w = m_DragRot ? m_Drag.Def.Height : m_Drag.Def.Width;
                int h = m_DragRot ? m_Drag.Def.Width : m_Drag.Def.Height;
                bool ok = g.CanPlace(m_Drag, cx, cy, m_DragRot) || CanMergeAt(g, pos, rowOffset, mouse);
                var pr = new Rect(pos.x + cx * Cell, pos.y + (cy - rowOffset) * Cell, w * Cell, h * Cell);
                UiStyle.Fill(Clip(pr, area), ok ? new Color(0.3f, 0.9f, 0.4f, 0.25f) : new Color(1f, 0.3f, 0.3f, 0.25f));
            }

            // 격자를 도는 동안에는 물건을 옮기지 않는다: 빠른 이동(Ctrl+클릭)은 목록을 바꾸므로
            // 누른 물건만 기억해 두고 순회가 끝난 뒤에 처리한다 ("Collection was modified" 방지)
            ItemInstance quick = null;
            var items = g.Items;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it == m_Drag) continue;
                if (it.Y + it.Height <= rowOffset || it.Y >= rowOffset + rows) continue;
                var r = new Rect(pos.x + it.X * Cell, pos.y + (it.Y - rowOffset) * Cell, it.Width * Cell, it.Height * Cell);
                var vis = Clip(r, area);
                float hidden = HiddenState != null ? HiddenState(it) : -1f;
                if (hidden >= 0f)
                {
                    DrawHiddenItem(vis, hidden);
                    continue;
                }
                DrawItem(it, vis);
                if (vis.Contains(mouse))
                {
                    m_Hover = it;
                    if (e.type == EventType.MouseDown && m_Menu == null && m_Drag == null)
                    {
                        if (e.button == 0 && (e.control || e.command))
                        {
                            quick = it;
                            e.Use();
                        }
                        else if (e.button == 0)
                        {
                            m_Drag = it;
                            m_DragRot = it.Rotated;
                            Sfx.Play2D(Sfx.PickUp);
                            m_Grab = new Vector2(Mathf.Floor((mouse.x - r.x) / Cell) + 0.5f, Mathf.Floor((mouse.y - r.y) / Cell) + 0.5f);
                            e.Use();
                        }
                        else if (e.button == 1)
                        {
                            OpenMenu(it, mouse);
                            e.Use();
                        }
                    }
                }
            }

            if (quick != null && QuickMove != null && QuickMove(quick, g)) Sfx.Play2D(Sfx.Drop);

            if (e.type == EventType.MouseUp && e.button == 0 && m_Drag != null && !m_DropHandled && area.Contains(mouse))
            {
                DropOnGrid(g, pos, rowOffset, mouse);
                m_DropHandled = true;
                m_Drag = null;
                e.Use();
            }

            // 휠로 넘기기
            if (rows < g.Height)
            {
                if (e.type == EventType.ScrollWheel && area.Contains(mouse))
                {
                    rowOffset = Mathf.Clamp(rowOffset + (e.delta.y > 0 ? 2 : -2), 0, g.Height - rows);
                    e.Use();
                }
                // 오른쪽 스크롤 표시
                float t = rows / (float)g.Height;
                float barH = area.height * t;
                float barY = area.y + area.height * (rowOffset / (float)g.Height);
                UiStyle.Fill(new Rect(area.xMax + 4, area.y, 5, area.height), new Color(1, 1, 1, 0.08f));
                UiStyle.Fill(new Rect(area.xMax + 4, barY, 5, barH), new Color(1, 1, 1, 0.35f));
            }
            return rowOffset;
        }

        static Rect Clip(Rect r, Rect area)
        {
            float yMin = Mathf.Max(r.yMin, area.yMin), yMax = Mathf.Min(r.yMax, area.yMax);
            return new Rect(r.x, yMin, r.width, Mathf.Max(0, yMax - yMin));
        }

        void CellUnder(GridInventory g, Vector2 pos, int rowOffset, Vector2 mouse, out int cx, out int cy)
        {
            cx = Mathf.FloorToInt((mouse.x - pos.x) / Cell - m_Grab.x + 0.5f);
            cy = Mathf.FloorToInt((mouse.y - pos.y) / Cell - m_Grab.y + 0.5f) + rowOffset;
        }

        ItemInstance ItemUnderMouse(GridInventory g, Vector2 pos, int rowOffset, Vector2 mouse)
        {
            int mx = Mathf.FloorToInt((mouse.x - pos.x) / Cell);
            int my = Mathf.FloorToInt((mouse.y - pos.y) / Cell) + rowOffset;
            var it = g.GetAt(mx, my);
            if (it != null && HiddenState != null && HiddenState(it) >= 0f) return null;
            return it;
        }

        /// <summary>아직 뒤지지 않은 물건: 어두운 칸에 "?", 지금 뒤지는 중이면 진행 표시.</summary>
        static void DrawHiddenItem(Rect r, float progress)
        {
            var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            UiStyle.Fill(inner, new Color(0.1f, 0.1f, 0.12f, 0.95f));
            UiStyle.Frame(inner, new Color(1f, 1f, 1f, 0.12f));
            if (progress > 0f)
            {
                UiStyle.Fill(new Rect(inner.x, inner.yMax - 5, inner.width * progress, 5), UiStyle.Accent);
                // 돋보기가 돌아가는 느낌의 점
                float a = Time.unscaledTime * 6f;
                var c = inner.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(10f, inner.height * 0.25f);
                UiStyle.Fill(new Rect(c.x - 3, c.y - 3, 6, 6), new Color(1f, 1f, 1f, 0.8f));
            }
            else GUI.Label(inner, "<color=#777>?</color>", UiStyle.CenterLarge);
        }

        bool CanMergeAt(GridInventory g, Vector2 pos, int rowOffset, Vector2 mouse)
        {
            var under = ItemUnderMouse(g, pos, rowOffset, mouse);
            if (under != null && under != m_Drag && under.CanAttach(m_Drag)) return true;
            return under != null && under != m_Drag && under.Def == m_Drag.Def && under.Def.IsStackable && under.Count < under.Def.MaxStack;
        }

        /// <summary>
        /// 끌고 있는 부착물(또는 총검이 되는 근접 무기)을 총에 붙인다. 원래 붙어 있던 부착물과 넘친 탄은 둘 곳을 찾는다.
        /// 근접 무기 칸 등 장비 칸에 끼워져 있던 칼이면 그 칸을 비운다.
        /// </summary>
        bool AttachDragged(ItemInstance gun)
        {
            var att = m_Drag;
            var res = ItemMoves.Attach(Loadout, gun, att, PlaceAnywhere);
            if (res == ItemMoves.AttachResult.CannotAttach) return false;
            if (res == ItemMoves.AttachResult.NoRoom)
            {
                Notice.Show("원래 부착물을 둘 자리가 없습니다", UiStyle.Warn);
                return true;
            }
            ReturnOverflowAmmo(gun, PlaceAnywhere);
            var at = gun.SlotOfAttachment(att);
            Notice.Show(gun.Def.ShortName + "에 " + att.Def.Name + (att.Def.Attachment == null ? " 총검" : "") + " 장착"
                + (at.HasValue ? " (" + AttachmentSlots.Name(at.Value) + ")" : ""));
            Sfx.Play2D(Sfx.Equip);
            return true;
        }

        /// <summary>부착물을 총에 끌어다 놓았는데 붙일 수 없으면 까닭을 알린다. 알렸으면 true.</summary>
        static bool ExplainRefusal(ItemInstance gun, ItemInstance att)
        {
            if (gun?.Def.Weapon == null || att == null || gun == att || !att.Def.AttachSlotOf.HasValue) return false;
            string why = gun.AttachProblem(att);
            if (why == null) return false;
            Notice.Show(att.Def.ShortName + ": " + why, UiStyle.Warn);
            return true;
        }

        /// <summary>탄창이 작아져 빠진 탄을 가방이나 창고로 돌려준다.</summary>
        public static void ReturnOverflowAmmo(ItemInstance gun, Func<ItemInstance, bool> place)
        {
            if (gun.OverflowAmmo <= 0) return;
            bool lost = false;
            while (gun.OverflowAmmo > 0)
            {
                // 한 묶음보다 많이 빠졌으면 나눠서 돌려준다
                var ammo = ItemDatabase.Create(AmmoLogic.LoadedId(gun), gun.OverflowAmmo);
                if (ammo == null) { gun.OverflowAmmo = 0; lost = true; break; } // 모드가 지운 탄
                gun.OverflowAmmo -= ammo.Count;
                if (place == null || !place(ammo)) lost = true;
            }
            if (lost) Notice.Show("빠진 탄을 둘 자리가 없어 버렸습니다", UiStyle.Warn);
        }

        /// <summary>우클릭 메뉴에 "부착물 떼기" 항목을 더한다. 자리 이름도 함께 적는다.</summary>
        public static void AddDetachEntries(List<MenuEntry> list, ItemInstance gun, Func<ItemInstance, bool> place)
        {
            if (gun.Attachments == null) return;
            foreach (AttachmentSlot slot in Enum.GetValues(typeof(AttachmentSlot)))
            {
                var a = gun.GetAttachment(slot);
                if (a == null) continue;
                var s = slot;
                list.Add(new MenuEntry(a.Def.ShortName + " 떼기 (" + AttachmentSlots.Name(slot) + ")", () =>
                {
                    string why = WeaponRules.CheckDetach(gun, s);
                    if (why != null) { Notice.Show(why, UiStyle.Warn); return; }
                    var off = gun.Detach(s);
                    if (off == null) return;
                    if (place == null || !place(off))
                    {
                        gun.AttachAt(off, s);
                        gun.RestoreOverflow();
                        Notice.Show("둘 자리가 없습니다", UiStyle.Warn);
                        return;
                    }
                    ReturnOverflowAmmo(gun, place);
                    Sfx.Play2D(Sfx.UiClick);
                }));
            }
        }

        void DropOnGrid(GridInventory g, Vector2 pos, int rowOffset, Vector2 mouse)
        {
            var under = ItemUnderMouse(g, pos, rowOffset, mouse);
            if (under != null && under.CanAttach(m_Drag) && AttachDragged(under)) return;
            if (under != null && ExplainRefusal(under, m_Drag)) return;
            if (under != null && under != m_Drag && under.Def == m_Drag.Def && under.Def.IsStackable && under.Count < under.Def.MaxStack)
            {
                int move = Math.Min(m_Drag.Count, under.Def.MaxStack - under.Count);
                under.Count += move;
                m_Drag.Count -= move;
                if (m_Drag.Count <= 0)
                {
                    var slot = Loadout?.SlotOf(m_Drag);
                    if (slot.HasValue) Loadout.Unequip(slot.Value);
                    m_Drag.Owner?.Remove(m_Drag);
                }
                else m_Drag.Owner?.MarkChanged();
                g.MarkChanged();
                Sfx.Play2D(Sfx.Drop);
                return;
            }
            CellUnder(g, pos, rowOffset, mouse, out int cx, out int cy);
            if (!g.CanPlace(m_Drag, cx, cy, m_DragRot)) return;
            var fromSlot = Loadout?.SlotOf(m_Drag);
            if (fromSlot.HasValue) Loadout.Unequip(fromSlot.Value);
            g.TryPlace(m_Drag, cx, cy, m_DragRot);
            Sfx.Play2D(Sfx.Drop);
        }

        // ── 장비 칸 ─────────────────────────────

        public void DrawSlot(EquipSlot slot, Rect r, string label)
        {
            if (Loadout == null) return;
            var e = Event.current;
            Vector2 mouse = e.mousePosition;
            var it = Loadout.Get(slot);

            UiStyle.Fill(r, new Color(0, 0, 0, 0.5f));
            UiStyle.Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), UiStyle.Cell);
            bool acceptHover = m_Drag != null && r.Contains(mouse);
            if (acceptHover)
                UiStyle.Fill(r, Loadout.Accepts(slot, m_Drag.Def) || (it != null && it.CanAttach(m_Drag)) ? new Color(0.3f, 0.9f, 0.4f, 0.25f) : new Color(1f, 0.3f, 0.3f, 0.25f));

            // 칸 이름은 위쪽 띠에 따로 적고, 물건은 그 아래에 그려 글자가 겹치지 않게 한다
            const float LabelH = 20f;
            UiStyle.Fill(new Rect(r.x + 1, r.y + 1, r.width - 2, LabelH - 1), new Color(0, 0, 0, 0.35f));
            var body = new Rect(r.x, r.y + LabelH, r.width, r.height - LabelH);
            if (it != null && it != m_Drag)
            {
                // 칸 안에 비율을 지켜 맞춘다
                float s = Mathf.Min((body.width - 8) / (it.Def.Width * Cell), (body.height - 8) / (it.Def.Height * Cell), 1.35f);
                var ir = new Rect(0, 0, it.Def.Width * Cell * s, it.Def.Height * Cell * s);
                ir.center = body.center;
                DrawItem(it, ir, false, 1f, false);
                if (r.Contains(mouse))
                {
                    m_Hover = it;
                    if (e.type == EventType.MouseDown && m_Menu == null && m_Drag == null)
                    {
                        if (e.button == 0 && (e.control || e.command))
                        {
                            if (QuickMove != null && QuickMove(it, null)) Sfx.Play2D(Sfx.Drop);
                            e.Use();
                        }
                        else if (e.button == 0)
                        {
                            m_Drag = it;
                            m_DragRot = false;
                            Sfx.Play2D(Sfx.PickUp);
                            m_Grab = new Vector2(0.5f, 0.5f);
                            e.Use();
                        }
                        else if (e.button == 1)
                        {
                            OpenMenu(it, mouse);
                            e.Use();
                        }
                    }
                }
            }
            GUI.Label(new Rect(r.x + 6, r.y + 2, r.width - 8, LabelH - 2), GridLabel(label), UiStyle.Tiny);

            if (e.type == EventType.MouseUp && e.button == 0 && m_Drag != null && !m_DropHandled && r.Contains(mouse))
            {
                m_DropHandled = true;
                if (it != null && it.CanAttach(m_Drag)) AttachDragged(it);
                else if (m_Drag != it && Loadout.Accepts(slot, m_Drag.Def)) EquipDragged(slot);
                else ExplainRefusal(it, m_Drag);
                m_Drag = null;
                e.Use();
            }
        }

        void EquipDragged(EquipSlot slot)
        {
            var item = m_Drag;
            var fromGrid = item.Owner;
            var fromSlot = Loadout.SlotOf(item);
            int fx = item.X, fy = item.Y;
            bool frot = item.Rotated;

            if (fromSlot.HasValue) Loadout.Unequip(fromSlot.Value);
            var old = Loadout.Equip(slot, item);
            if (old == null) { Sfx.Play2D(Sfx.Equip); return; }

            bool placed = false;
            if (fromSlot.HasValue && Loadout.Accepts(fromSlot.Value, old.Def)) { Loadout.Equip(fromSlot.Value, old); placed = true; }
            if (!placed && fromGrid != null) placed = fromGrid.TryPlace(old, fx, fy, frot) || fromGrid.TryAdd(old);
            if (!placed && PlaceAnywhere != null) placed = PlaceAnywhere(old);
            if (!placed)
            {
                // 되돌린다
                Loadout.Equip(slot, old);
                if (fromSlot.HasValue) Loadout.Equip(fromSlot.Value, item);
                else if (fromGrid != null && !fromGrid.TryPlace(item, fx, fy, frot)) fromGrid.TryAdd(item);
                Notice.Show("원래 장비를 둘 자리가 없습니다", UiStyle.Warn);
                return;
            }
            Sfx.Play2D(Sfx.Equip);
        }

        // ── 마무리 (끌기 미리 보기, 설명창, 메뉴) ──

        public void EndFrame()
        {
            var e = Event.current;
            Vector2 mouse = e.mousePosition;

            if (m_Drag != null)
            {
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.R)
                {
                    m_DragRot = !m_DragRot;
                    m_Grab = new Vector2(m_Grab.y, m_Grab.x);
                    e.Use();
                }
                if (e.type == EventType.MouseUp && !m_DropHandled)
                {
                    m_Drag = null; // 놓을 곳이 아니면 취소 (원래 자리 그대로)
                }
                else
                {
                    int w = m_DragRot ? m_Drag.Def.Height : m_Drag.Def.Width;
                    int h = m_DragRot ? m_Drag.Def.Width : m_Drag.Def.Height;
                    var r = new Rect(mouse.x - m_Grab.x * Cell, mouse.y - m_Grab.y * Cell, w * Cell, h * Cell);
                    DrawItem(m_Drag, r, true, 0.75f, m_DragRot);
                }
            }

            if (m_Menu != null)
            {
                float mw = 200, mh = m_Menu.Count * 34 + 8;
                var mr = new Rect(Mathf.Min(m_MenuPos.x, UiStyle.Width - mw - 4), Mathf.Min(m_MenuPos.y, UiStyle.Height - mh - 4), mw, mh);
                UiStyle.Fill(mr, new Color(0.05f, 0.05f, 0.06f, 0.97f));
                UiStyle.Frame(mr, UiStyle.Accent);
                for (int i = 0; i < m_Menu.Count; i++)
                {
                    if (Sfx.Button(new Rect(mr.x + 4, mr.y + 4 + i * 34, mw - 8, 32), m_Menu[i].Label, UiStyle.Button))
                    {
                        var act = m_Menu[i].Act;
                        m_Menu = null;
                        act?.Invoke();
                        Sfx.Play2D(Sfx.UiClick);
                        break;
                    }
                }
                if (m_Menu != null && e.type == EventType.MouseDown && !mr.Contains(mouse))
                {
                    m_Menu = null;
                    e.Use();
                }
            }
            else if (m_Drag == null && m_Hover != null)
            {
                DrawTooltip(m_Hover, mouse);
            }
        }

        void OpenMenu(ItemInstance it, Vector2 mouse)
        {
            var list = ContextMenu?.Invoke(it);
            if (list == null || list.Count == 0) return;
            m_Menu = list;
            m_MenuItem = it;
            m_MenuPos = mouse + new Vector2(4, 4);
        }

        // ── 물건 그리기 ─────────────────────────

        static readonly GUIContent s_Tmp = new GUIContent();

        /// <param name="rotated">돌려 그릴지. 정하지 않으면 물건이 놓인 그대로 (끄는 중이거나 장비 칸이면 다를 수 있다)</param>
        public static void DrawItem(ItemInstance it, Rect r, bool showDetails = true, float alpha = 1f, bool? rotated = null)
        {
            if (r.height < 2 || Event.current.type != EventType.Repaint) return;
            var def = it.Def;
            var baseC = Mats.Hex(def.Color);
            // 그림에 빛깔이 있으므로 바탕은 물건 색을 옅게만 섞어 어둡게 둔다
            var bg = Color.Lerp(baseC, new Color(0.095f, 0.102f, 0.122f), 0.74f);
            bg.a = 0.95f * alpha;
            var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            UiStyle.Fill(inner, bg);
            var rc = UiStyle.TierColor(def.Tier);
            UiStyle.Fill(new Rect(inner.x, inner.y, inner.width, 3), new Color(rc.r, rc.g, rc.b, alpha));
            UiStyle.Frame(inner, new Color(rc.r, rc.g, rc.b, 0.45f * alpha));

            // 이름은 왼쪽 위, 아래 글(개수·내구도)은 오른쪽 아래. 글자의 너비를 먼저 재어 그림이 비켜 앉게 한다
            bool named = inner.height >= 16;
            string bottom = BottomText(it);
            bool showBottom = bottom != null && showDetails && inner.height >= 30;
            bool big = inner.height >= 60 && inner.width >= 60;
            var ns = UiStyle.ItemName;
            int keep = ns.fontSize;
            string nm = null;
            float nameW = 0f, bottomW = 0f;
            if (named)
            {
                UiStyle.FitName(def.ShortName ?? def.Name, inner.width - 5 - (it.Insured ? 8 : 0), out nm, out int size);
                ns.fontSize = size;
                s_Tmp.text = nm;
                nameW = ns.CalcSize(s_Tmp).x;
            }
            if (showBottom)
            {
                s_Tmp.text = bottom;
                bottomW = UiStyle.ItemCount.CalcSize(s_Tmp).x;
            }

            var tex = ItemIcons.Get(it, out bool painted);
            bool rot = rotated ?? it.Rotated;
            // 큰 칸은 이름과 아래 글 사이, 작은 칸은 이름 아래 전부. 작은 칸에 아래 글이 있으면 그림을 왼쪽으로 붙인다
            float nameH = named ? 14f : 0f;
            var under = new Rect(inner.x + 2, inner.y + 3 + nameH, inner.width - 4, inner.height - 4 - nameH - (showBottom && big ? 13f : 0f));
            var at = ItemIcons.Fit(tex, rot, under, showBottom && !big ? 0.12f : 0.5f);
            bool beside = false;
            if (named && inner.height < 60 && inner.width >= 60)
            {
                // 옆으로 긴 한 줄 칸: 이름 오른쪽에 그리면 높이를 다 쓸 수 있다. 더 크게 보이는 쪽을 고르고, 아래 글은 이름 밑으로 옮긴다
                float x = Mathf.Max(nameW, bottomW) + 7f;
                var free = new Rect(inner.x + x, inner.y + 4, inner.width - x - 2 - (it.Insured ? 9 : 0), inner.height - 5);
                if (free.width > 12f)
                {
                    var wide = ItemIcons.Fit(tex, rot, free);
                    if (wide.width > at.width) { at = wide; beside = true; }
                }
            }
            var tint = painted ? Color.white : Color.Lerp(baseC, Color.white, 0.45f);
            tint.a = (painted ? 1f : 0.92f) * alpha;
            ItemIcons.Draw(tex, rot, at, tint);

            if (!named) return;
            var nr = new Rect(inner.x + 3, inner.y + 3, inner.width - 4, 14);
            var oldC = ns.normal.textColor;
            ns.normal.textColor = new Color(0, 0, 0, 0.7f * alpha);
            GUI.Label(new Rect(nr.x + 1, nr.y + 1, nr.width, nr.height), nm, ns);
            ns.normal.textColor = new Color(oldC.r, oldC.g, oldC.b, alpha);
            GUI.Label(nr, nm, ns);
            ns.normal.textColor = oldC;
            ns.fontSize = keep;
            if (it.Insured) UiStyle.Fill(new Rect(inner.xMax - 9, inner.y + 6, 6, 6), new Color(0.5f, 0.8f, 1f, alpha));
            if (showBottom)
            {
                var st = UiStyle.ItemCount;
                var br = new Rect(beside ? inner.x + 2 : inner.xMax - bottomW - 4, inner.yMax - 14, bottomW + 3, 13);
                // 작은 칸에서는 그림 구석에 얹히므로 어두운 바탕을 깐다
                if (!big && !beside) UiStyle.Fill(br, new Color(0, 0, 0, 0.62f * alpha));
                var oc = st.normal.textColor;
                st.normal.textColor = new Color(oc.r, oc.g, oc.b, alpha);
                GUI.Label(new Rect(br.x, br.y, br.width - 1, br.height), bottom, st);
                st.normal.textColor = oc;
            }
        }

        // ── 글 기억 (가방 칸은 프레임마다 여러 번 그려지므로 같은 글을 다시 합치지 않는다) ──

        sealed class CachedLine { public long Key = long.MinValue; public string Text; }
        static readonly Dictionary<ItemInstance, CachedLine> s_Bottom = new Dictionary<ItemInstance, CachedLine>();
        static readonly Dictionary<string, string> s_GridLabels = new Dictionary<string, string>();

        static string GridLabel(string label)
        {
            if (label == null) label = "";
            if (!s_GridLabels.TryGetValue(label, out var t))
            {
                if (s_GridLabels.Count > 128) s_GridLabels.Clear();
                s_GridLabels[label] = t = "<color=#aab>" + label + "</color>";
            }
            return t;
        }

        /// <summary>칸 아래쪽 작은 글 (묶음 수, 탄, 내구도, 남은 사용, 내용물 수). 없으면 null.</summary>
        static string BottomText(ItemInstance it)
        {
            var def = it.Def;
            long kind, val;
            if (def.IsStackable && it.Count > 1) { kind = 1; val = it.Count; }
            else if (def.Weapon != null) { kind = 2; val = (long)it.LoadedAmmo * 65536 + it.Weapon.MagazineSize; }
            else if (def.Armor != null && def.Armor.MaxDurability > 0f) { kind = 3; val = Mathf.CeilToInt(it.Durability); }
            else if (def.Medical != null && def.Medical.HealPool > 0) { kind = 4; val = Mathf.CeilToInt(it.Durability); }
            else if (def.Medical != null && def.Medical.Uses > 1) { kind = 5; val = it.UsesLeft; }
            else if (it.Contents != null && it.Contents.Items.Count > 0) { kind = 6; val = it.Contents.Items.Count; }
            else return null;
            long key = (kind << 48) ^ val;
            if (!s_Bottom.TryGetValue(it, out var c))
            {
                if (s_Bottom.Count > 2048) s_Bottom.Clear();
                s_Bottom[it] = c = new CachedLine();
            }
            if (c.Key != key || c.Text == null)
            {
                c.Key = key;
                switch (kind)
                {
                    case 1: c.Text = "×" + it.Count; break;
                    case 2: c.Text = it.LoadedAmmo + "/" + it.Weapon.MagazineSize; break;
                    case 3: c.Text = Mathf.CeilToInt(it.Durability) + "/" + def.Armor.MaxDurability; break;
                    case 4: c.Text = Mathf.CeilToInt(it.Durability).ToString(); break;
                    case 5: c.Text = it.UsesLeft + "/" + def.Medical.Uses; break;
                    default: c.Text = "내용물 " + it.Contents.Items.Count; break;
                }
            }
            return c.Text;
        }

        void DrawTooltip(ItemInstance it, Vector2 mouse)
        {
            string text = Describe(it);
            string extra = ExtraInfo?.Invoke(it);
            if (!string.IsNullOrEmpty(extra)) text += "\n" + extra;
            var content = new GUIContent(text);
            float w = 320;
            float h = UiStyle.Small.CalcHeight(content, w - 20) + 16;
            var r = new Rect(mouse.x + 18, mouse.y + 18, w, h);
            if (r.xMax > UiStyle.Width) r.x = mouse.x - w - 10;
            if (r.yMax > UiStyle.Height) r.y = UiStyle.Height - h - 4;
            UiStyle.Fill(r, new Color(0.04f, 0.04f, 0.05f, 0.96f));
            UiStyle.Frame(r, UiStyle.TierColor(it.Def.Tier));
            GUI.Label(new Rect(r.x + 10, r.y + 8, w - 20, h - 12), content, UiStyle.Small);
        }

        static string Pct(float mul)
        {
            int p = Mathf.RoundToInt((mul - 1f) * 100f);
            return (p > 0 ? "+" : "") + p + "%";
        }

        public static string Describe(ItemInstance it)
        {
            var d = it.Def;
            var sb = new StringBuilder();
            var rc = UiStyle.TierColor(d.Tier);
            sb.Append("<b><color=#").Append(ColorUtility.ToHtmlStringRGB(rc)).Append(">").Append(d.Name).Append("</color></b>");
            if (d.HasTier) sb.Append("  <color=#").Append(ColorUtility.ToHtmlStringRGB(rc)).Append(">").Append(ItemTiers.Name(d.Tier)).Append("</color>");
            sb.Append("  <color=#9aa>").Append(it.Def.Width).Append("×").Append(it.Def.Height).Append("</color>\n");
            if (!string.IsNullOrEmpty(d.Description)) sb.Append(d.Description).Append('\n');
            if (d.Weapon != null)
            {
                var w = it.Weapon;
                sb.Append("<color=#aaa>").Append(WeaponClasses.Name(w.Class)).Append(" · ").Append(WeaponRoles.Name(w.RoleOf))
                  .Append(w.HasBayonetMount ? " · 총검 자리 있음" : "").Append("</color>\n");
                sb.Append("위력 ").Append(Mathf.RoundToInt(w.Damage)).Append(w.Pellets > 1 ? "×" + w.Pellets : "")
                  .Append(" · 분당 ").Append(Mathf.RoundToInt(60f / w.FireInterval)).Append("발")
                  .Append(w.Automatic ? " · 자동" : " · 반자동").Append('\n');
                float dr = Repair.Ratio(it);
                sb.Append(dr < 0.7f ? "<color=#fa6>" : "<color=#aaa>").Append("내구도 ").Append(Mathf.CeilToInt(it.Durability)).Append("/100")
                  .Append(dr < 0.7f ? " · 고장 날 수 있음" : "").Append("</color>\n");
                sb.Append("탄창 ").Append(it.LoadedAmmo).Append('/').Append(w.MagazineSize)
                  .Append(" · 관통 ").Append(Mathf.RoundToInt(w.Penetration * 100)).Append('%')
                  .Append(" · 탄: ").Append(ItemDatabase.Get(w.AmmoId)?.Name).Append('\n');
                sb.Append("명중률 ").Append(Mathf.RoundToInt(w.FinalAccuracy)).Append(" <color=#9aa>(").Append(Mathf.RoundToInt(w.AccuracyPoints))
                  .Append(w.AccuracyBonus != 0f ? " × 명중보정 " + (w.AccuracyBonus > 0 ? "+" : "") + Mathf.RoundToInt(w.AccuracyBonus) + "%" : "").Append(")</color>")
                  .Append(" · 과열 ").Append(GunHeat.PerShot(w).ToString("0.#")).Append("/발");
                float heat = GunHeat.Current(it, Time.timeAsDouble);
                if (heat > 1f) sb.Append(heat >= GunHeat.Warn ? " <color=#f84>" : " <color=#fc8>").Append("지금 ").Append(Mathf.RoundToInt(heat)).Append("</color>");
                sb.Append('\n');
                sb.Append("퍼짐 ").Append(w.Spread.ToString("0.0#")).Append("° · 사거리 ").Append(Mathf.RoundToInt(w.Range))
                  .Append("m · 소리 ").Append(Mathf.RoundToInt(w.NoiseRadius)).Append("m\n");
                if (w.PelletSpreadH != 1f || w.PelletSpreadV != 1f)
                    sb.Append("산탄 퍼짐 좌우 ").Append(Pct(w.PelletSpreadH)).Append(" · 위아래 ").Append(Pct(w.PelletSpreadV)).Append('\n');
                sb.Append("<color=#aaa>무게 ").Append(w.TotalWeight.ToString("0.0#")).Append("kg · 정조준 ").Append(w.AimTime.ToString("0.00")).Append("초 · 조준 중 이동 ")
                  .Append(Mathf.RoundToInt(w.AimMoveMul * 100)).Append('%');
                if (w.RecoilMul != 1f) sb.Append(" · 반동 ").Append(Pct(w.RecoilMul));
                sb.Append("</color>\n");
                int rails = WeaponRules.RailCount(it);
                sb.Append("<color=#9aa>부착물 자리 ").Append(rails).Append("개 열림");
                if (rails > 0) sb.Append(" (").Append(AttachmentSlots.MountNames((RailMount)((1 << rails) - 1))).Append(')');
                sb.Append("</color>\n");
                if (it.Attachments != null)
                    for (int ai = 0; ai < it.Attachments.Length; ai++)
                    {
                        var a = it.Attachments[ai];
                        if (a == null) continue;
                        sb.Append("<color=#8cf>+ ").Append(AttachmentSlots.Name((AttachmentSlot)ai)).Append(": ").Append(a.Def.Name)
                          .Append(a.Def.Attachment == null ? " (총검)" : "");
                        var un = a.Def.Attachment?.Under;
                        if (un != null) sb.Append(" ").Append(a.LoadedAmmo).Append('/').Append(un.MagazineSize).Append("발");
                        sb.Append("</color>\n");
                    }
                var bay = WeaponRules.BayonetOf(it)?.Def.Melee;
                if (bay != null)
                    sb.Append("<color=#8cf>총검 찌르기 위력 ").Append(Mathf.RoundToInt(bay.Damage)).Append(" · 사거리 ")
                      .Append((bay.Range + MeleeLogic.BayonetReach).ToString("0.0#")).Append("m</color>\n");
            }
            if (d.Melee != null)
            {
                var m = d.Melee;
                sb.Append("<color=#aaa>근접 무기 · ").Append(MeleeKinds.Name(m.Kind)).Append(" · ").Append(WeaponRoles.Name(m.Role)).Append("</color>\n");
                sb.Append("위력 ").Append(Mathf.RoundToInt(m.Damage)).Append(" · 초당 ").Append((1f / Mathf.Max(0.05f, m.AttackInterval)).ToString("0.0")).Append("번")
                  .Append(" · 사거리 ").Append(m.Range.ToString("0.0#")).Append("m · 관통 ").Append(Mathf.RoundToInt(m.Penetration * 100)).Append("%\n");
                if (m.BleedChance > 0f || m.FractureChance > 0f)
                {
                    sb.Append("<color=#f99>");
                    if (m.BleedChance > 0f) sb.Append("출혈 +").Append(Mathf.RoundToInt(m.BleedChance * 100)).Append("%  ");
                    if (m.FractureChance > 0f) sb.Append("골절 +").Append(Mathf.RoundToInt(m.FractureChance * 100)).Append('%');
                    sb.Append("</color>\n");
                }
                sb.Append("<color=#9aa>").Append(m.Role == WeaponRole.Secondary ? "3번 칸에 끼우면 근접 공격 키로 바로 휘두름" : "손에 들어야 휘두름").Append("</color>\n");
                if (m.Bayonet) sb.Append("<color=#8cf>총검 자리가 있는 총의 부착물 1(아래) 자리에 끌어다 놓으면 총검으로 장착 (사거리 +").Append(MeleeLogic.BayonetReach.ToString("0.0#")).Append("m)</color>\n");
            }
            if (d.Ammo != null)
            {
                var am = d.Ammo;
                sb.Append("<color=#cca>").Append(AmmoKinds.Name(am.Kind)).Append("  ");
                if (am.Penetration >= 0) sb.Append("관통 ").Append(Mathf.RoundToInt(am.Penetration * 100)).Append("%  ");
                if (am.DamageMul != 1f) sb.Append("위력 ").Append(Pct(am.DamageMul)).Append("  ");
                if (am.PenetrationAdd != 0f) sb.Append("관통 ").Append(am.PenetrationAdd > 0 ? "+" : "").Append(Mathf.RoundToInt(am.PenetrationAdd * 100)).Append("%  ");
                if (am.AccuracyFlat != 0f) sb.Append("명중률 ").Append(am.AccuracyFlat > 0 ? "+" : "").Append(am.AccuracyFlat.ToString("0.#")).Append("  ");
                if (am.HeatMul != 1f) sb.Append("과열 빠르기 ").Append(Pct(am.HeatMul)).Append("  ");
                if (am.Pellets > 0) sb.Append("한 발짜리  ");
                sb.Append("</color>");
                if (am.Tracer) sb.Append("<color=#f96>빛나는 궤적: 쏘면 ").Append(Mathf.RoundToInt(Noise.TracerExposeRadius)).Append("m 안의 적이 내 자리를 안다</color>  ");
                var guns = new List<string>();
                foreach (var g in ItemDatabase.All) if (AmmoLogic.Fits(g, d)) guns.Add(g.ShortName);
                if (guns.Count > 0) sb.Append("<color=#9aa>맞는 총: ").Append(string.Join(", ", guns)).Append("</color>");
                sb.Append('\n');
            }
            if (d.Attachment != null)
            {
                var at = d.Attachment;
                sb.Append("<color=#8cf>");
                if (at.AccuracyFlat != 0f) sb.Append("명중률 ").Append(at.AccuracyFlat > 0 ? "+" : "").Append(at.AccuracyFlat.ToString("0.#")).Append("  ");
                if (at.AccuracyBonus != 0f) sb.Append("명중보정 ").Append(at.AccuracyBonus > 0 ? "+" : "").Append(at.AccuracyBonus.ToString("0.#")).Append("%  ");
                if (at.HeatMul != 1f) sb.Append("과열 빠르기 ").Append(Pct(at.HeatMul)).Append("  ");
                if (at.SpreadMul != 1f) sb.Append("퍼짐 ").Append(Pct(at.SpreadMul)).Append("  ");
                if (at.NoiseMul != 1f) sb.Append("소리 ").Append(Pct(at.NoiseMul)).Append("  ");
                if (at.DamageMul != 1f) sb.Append("위력 ").Append(Pct(at.DamageMul)).Append("  ");
                if (at.RangeMul != 1f) sb.Append("사거리 ").Append(Pct(at.RangeMul)).Append("  ");
                if (at.MagazineMul != 1f) sb.Append("탄창 ").Append(Pct(at.MagazineMul)).Append("  ");
                if (at.ReloadMul != 1f) sb.Append("재장전 시간 ").Append(Pct(at.ReloadMul)).Append("  ");
                if (at.RecoilMul != 1f) sb.Append("반동 ").Append(Pct(at.RecoilMul)).Append("  ");
                if (at.AimTimeMul != 1f) sb.Append("정조준 시간 ").Append(Pct(at.AimTimeMul)).Append("  ");
                if (at.HipSpreadMul != 1f) sb.Append("허리 사격 퍼짐 ").Append(Pct(at.HipSpreadMul)).Append("  ");
                if (at.VisibilityMul != 1f) sb.Append("눈에 띔 ").Append(Pct(at.VisibilityMul)).Append("  ");
                if (at.FlashMul != 1f) sb.Append("총구 불꽃 ").Append(Pct(at.FlashMul)).Append("  ");
                if (at.PelletSpreadH != 1f) sb.Append("산탄 좌우 퍼짐 ").Append(Pct(at.PelletSpreadH)).Append("  ");
                if (at.PelletSpreadV != 1f) sb.Append("산탄 위아래 퍼짐 ").Append(Pct(at.PelletSpreadV)).Append("  ");
                if (at.RailSlots > 0) sb.Append("부착물 자리 ").Append(at.RailSlots).Append("개  ");
                if (at.Kind == AttachmentKind.Bipod) sb.Append("펼치면 퍼짐 ").Append(Pct(at.BipodSpreadMul)).Append(" 반동 ").Append(Pct(at.BipodRecoilMul));
                sb.Append("</color>\n");
                if (at.Under != null)
                    sb.Append("<color=#cca>").Append(at.Launcher ? "폭발 피해 " : "위력 ").Append(Mathf.RoundToInt(at.Under.Damage)).Append(at.Under.Pellets > 1 ? "×" + at.Under.Pellets : "")
                      .Append(" · ").Append(at.Under.MagazineSize).Append("발 · 탄: ").Append(ItemDatabase.Get(at.Under.AmmoId)?.Name).Append("</color>\n");
                sb.Append("<color=#9aa>자리: ").Append(at.Mounts != RailMount.None ? "부착물 1~4 (" + AttachmentSlots.MountNames(at.Mounts) + ")" : AttachmentSlots.Name(at.Slot));
                if (at.Classes != null && at.Classes.Count > 0)
                {
                    sb.Append(" · 맞는 총: ");
                    for (int ci = 0; ci < at.Classes.Count; ci++) sb.Append(ci > 0 ? ", " : "").Append(WeaponClasses.Name(at.Classes[ci]));
                }
                sb.Append("</color>\n");
            }
            if (d.Armor != null)
            {
                var a = d.Armor;
                sb.Append("<color=#8cf>").Append(ArmorSlots.Name(a.Slot)).Append(" 방어구</color>  ");
                switch (a.Slot)
                {
                    case ArmorSlot.Head:
                        sb.Append("머리 맞음 피해 ").Append(Pct(a.HeadDamageMul));
                        break;
                    case ArmorSlot.Feet:
                        sb.Append("이동 속도 ").Append(Pct(a.MoveSpeedMul)).Append("  발소리 ").Append(Pct(a.StepNoiseMul));
                        break;
                    default:
                        sb.Append("방호 ").Append(a.ArmorClass).Append("등급 · 내구도 ").Append(Mathf.CeilToInt(it.Durability)).Append('/').Append(a.MaxDurability);
                        break;
                }
                sb.Append('\n');
            }
            if (d.Backpack != null)
                sb.Append("가방 칸 ").Append(d.Backpack.GridWidth).Append('×').Append(d.Backpack.GridHeight).Append('\n');
            if (d.Medical != null)
            {
                var m = d.Medical;
                if (m.HealPool > 0) sb.Append("남은 치료량 ").Append(Mathf.CeilToInt(it.Durability)).Append('/').Append(m.HealPool).Append('\n');
                else if (m.Uses > 1) sb.Append("남은 사용 ").Append(it.UsesLeft).Append('/').Append(m.Uses).Append('\n');
                if (m.Energy > 0) sb.Append("<color=#fc8>기력 +").Append(m.Energy).Append("</color>  ");
                if (m.Hydration > 0) sb.Append("<color=#8cf>수분 +").Append(m.Hydration).Append("</color>  ");
                if (m.Energy > 0 || m.Hydration > 0) sb.Append('\n');
                sb.Append("사용 시간 ").Append(m.UseTime.ToString("0.#")).Append("초\n");
            }
            if (d.IsStackable) sb.Append("수량 ").Append(it.Count).Append('/').Append(d.MaxStack).Append('\n');
            if (it.Insured) sb.Append("<color=#8cf>보험 가입됨 (잃어도 60% 확률로 돌아옴)</color>\n");
            sb.Append("<color=#e8c860>가치 ").Append(UiStyle.Money(it.Value)).Append("</color>")
              .Append("  <color=#9aa>").Append(it.Weight.ToString("0.##")).Append("kg</color>");
            return sb.ToString();
        }
    }
}
