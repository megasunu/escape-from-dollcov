using System.Collections.Generic;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 은신처 화면: 창고와 장비 정리, 상인 거래, 외형 꾸미기, 출격.
    /// 가운데에는 내 캐릭터가 3차원으로 서 있다.
    /// </summary>
    public class HideoutScreen : MonoBehaviour
    {
        enum Tab
        {
            Stash,
            Trader,
            Looks,
        }

        public GameFlow Flow;
        public Transform PreviewRoot;

        readonly InventoryUI m_Inv = new InventoryUI();
        Tab m_Tab = Tab.Stash;
        int m_StashRow;
        Vector2 m_TraderScroll;
        RaidOutcome? m_Result;
        bool m_ConfirmReset;
        bool m_ConfirmNoWeapon;

        DollVisual m_Preview;
        Transform m_PreviewHolder;
        int m_PreviewHair = -1, m_PreviewOutfit = -1;
        ItemInstance m_ShownWeapon, m_ShownArmor, m_ShownBag;
        float m_PreviewYaw = 0f;
        bool m_DraggingPreview;

        PlayerProfile P => Flow.Profile;

        void Start()
        {
            m_Inv.QuickMove = QuickMove;
            m_Inv.ContextMenu = BuildMenu;
            m_Inv.PlaceAnywhere = it => P.Stash.TryAdd(it);
            m_Inv.ExtraInfo = it => "<color=#9c9>판매가 " + UiStyle.Money(Flow.Trader.SellPriceOf(it)) + "</color>";
            Cursor.visible = true;
        }

        void OnDestroy()
        {
            if (m_PreviewHolder != null) Destroy(m_PreviewHolder.gameObject);
        }

        public void ShowResult(RaidOutcome o) => m_Result = o;

        void Update()
        {
            m_Inv.Loadout = P.Loadout;
            UpdatePreview();
        }

        void UpdatePreview()
        {
            if (PreviewRoot == null) return;
            if (m_Preview == null || m_PreviewHair != P.HairColorIndex || m_PreviewOutfit != P.OutfitColorIndex)
            {
                if (m_PreviewHolder != null) Destroy(m_PreviewHolder.gameObject);
                m_PreviewHolder = new GameObject("미리보기").transform;
                m_PreviewHolder.SetParent(PreviewRoot, false);
                m_Preview = DollVisual.Build(m_PreviewHolder, null, DollVisual.PlayerPalette(P.HairColorIndex, P.OutfitColorIndex), true);
                foreach (var hb in m_Preview.Hitboxes) hb.GetComponent<Collider>().enabled = false;
                m_PreviewHair = P.HairColorIndex;
                m_PreviewOutfit = P.OutfitColorIndex;
                m_ShownWeapon = m_ShownArmor = m_ShownBag = null;
                m_Preview.SetWeapon(null);
            }
            var lo = P.Loadout;
            var weapon = lo.Get(EquipSlot.Primary) ?? lo.Get(EquipSlot.Secondary);
            if (weapon != m_ShownWeapon) { m_ShownWeapon = weapon; m_Preview.SetWeapon(weapon?.Def); }
            var armor = lo.Get(EquipSlot.Armor);
            if (armor != m_ShownArmor) { m_ShownArmor = armor; m_Preview.SetArmor(armor != null, armor?.Def); }
            var bag = lo.Get(EquipSlot.Backpack);
            if (bag != m_ShownBag) { m_ShownBag = bag; m_Preview.SetBackpack(bag != null, bag?.Def); }

            if (!m_DraggingPreview) m_PreviewYaw += Time.deltaTime * 12f;
            m_PreviewHolder.localRotation = Quaternion.Euler(0, m_PreviewYaw, 0);
        }

        // ── 옮기기 규칙 ─────────────────────────

        bool QuickMove(ItemInstance it, GridInventory from)
        {
            var lo = P.Loadout;
            if (from == P.Stash)
            {
                foreach (EquipSlot s in System.Enum.GetValues(typeof(EquipSlot)))
                {
                    if (lo.Get(s) == null && Loadout.Accepts(s, it.Def))
                    {
                        lo.Equip(s, it);
                        return true;
                    }
                }
                return lo.TryAddCarried(it);
            }
            var slot = lo.SlotOf(it);
            if (!P.Stash.TryAdd(it)) { Notice.Show("창고가 가득 찼습니다", UiStyle.Warn); return false; }
            if (slot.HasValue) lo.Unequip(slot.Value);
            return true;
        }

        List<MenuEntry> BuildMenu(ItemInstance it)
        {
            var list = new List<MenuEntry>();
            var lo = P.Loadout;
            var slot = lo.SlotOf(it);
            if (!slot.HasValue)
            {
                foreach (EquipSlot s in System.Enum.GetValues(typeof(EquipSlot)))
                {
                    if (!Loadout.Accepts(s, it.Def)) continue;
                    var target = s;
                    list.Add(new MenuEntry(SlotName(s) + "에 장착", () => Equip(it, target)));
                }
            }
            else
            {
                list.Add(new MenuEntry("창고로 보내기", () => QuickMove(it, null)));
            }
            if (it.Contents != null && it.Contents.Items.Count > 0)
                list.Add(new MenuEntry("내용물 창고로 비우기", () => EmptyBag(it)));
            if (it.Def.Weapon != null && it.LoadedAmmo > 0)
                list.Add(new MenuEntry("탄 빼기", () => Unload(it)));
            if (it.Def.Weapon != null && it.LoadedAmmo < it.Def.Weapon.MagazineSize)
                list.Add(new MenuEntry("탄 채우기", () => Load(it)));
            int price = Flow.Trader.SellPriceOf(it);
            string label = it.Contents != null && it.Contents.Items.Count > 0 ? "판매 (내용물 포함) " : "판매 ";
            list.Add(new MenuEntry(label + price.ToString("N0"), () =>
            {
                int got = Flow.Trader.Sell(P, it);
                Notice.Show(it.Def.Name + " 판매 +" + got.ToString("N0"), UiStyle.Good);
                Flow.SaveNow();
            }));
            return list;
        }

        void Equip(ItemInstance it, EquipSlot s)
        {
            var lo = P.Loadout;
            var from = it.Owner;
            int fx = it.X, fy = it.Y;
            bool frot = it.Rotated;
            var old = lo.Equip(s, it);
            if (old == null) return;
            if (from != null && (from.TryPlace(old, fx, fy, frot) || from.TryAdd(old))) return;
            if (P.Stash.TryAdd(old)) return;
            lo.Equip(s, old);
            from?.TryPlace(it, fx, fy, frot);
            Notice.Show("자리가 없습니다", UiStyle.Warn);
        }

        void EmptyBag(ItemInstance bag)
        {
            var items = new List<ItemInstance>(bag.Contents.Items);
            int moved = 0;
            foreach (var x in items) if (P.Stash.TryAdd(x)) moved++;
            if (moved < items.Count) Notice.Show("창고 자리가 부족합니다", UiStyle.Warn);
        }

        void Unload(ItemInstance gun)
        {
            var ammo = ItemDatabase.Create(gun.Def.Weapon.AmmoId, gun.LoadedAmmo);
            if (!P.Stash.TryAdd(ammo)) { Notice.Show("창고 자리가 부족합니다", UiStyle.Warn); return; }
            gun.LoadedAmmo = 0;
        }

        void Load(ItemInstance gun)
        {
            var w = gun.Def.Weapon;
            int need = w.MagazineSize - gun.LoadedAmmo;
            int got = P.Stash.Consume(w.AmmoId, need);
            if (got < need) got += P.Loadout.ConsumeCarried(w.AmmoId, need - got);
            gun.LoadedAmmo += got;
            if (got == 0) Notice.Show("맞는 탄이 없습니다", UiStyle.Warn);
        }

        static string SlotName(EquipSlot s)
        {
            switch (s)
            {
                case EquipSlot.Primary: return "주무기";
                case EquipSlot.Secondary: return "보조무기";
                case EquipSlot.Armor: return "방어구";
                default: return "배낭";
            }
        }

        // ── 그리기 ──────────────────────────────

        void OnGUI()
        {
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;

            if (m_Result.HasValue)
            {
                DrawResult(W, H);
                return;
            }

            m_Inv.BeginFrame();
            DrawTopBar(W);
            DrawLoadout(H);

            switch (m_Tab)
            {
                case Tab.Stash: DrawCharacterInfo(W, H); break;
                case Tab.Trader: DrawTrader(W, H); break;
                case Tab.Looks: DrawLooks(W, H); break;
            }
            DrawStash(W, H);
            HandlePreviewDrag(W, H);
            Notice.Draw(W, H - 140);
            m_Inv.EndFrame();

            if (m_ConfirmNoWeapon) DrawConfirmNoWeapon(W, H);
            if (m_ConfirmReset) DrawConfirmReset(W, H);
        }

        void DrawTopBar(float W)
        {
            UiStyle.Fill(new Rect(0, 0, W, 70), new Color(0.05f, 0.05f, 0.06f, 0.92f));
            UiStyle.Fill(new Rect(0, 69, W, 1), UiStyle.Accent);
            GUI.Label(new Rect(24, 12, 300, 44), "은신처", UiStyle.Title);
            GUI.Label(new Rect(200, 24, 380, 30), "<color=#e8c860>" + UiStyle.Money(P.Money) + "</color>", UiStyle.Large);

            string[] tabs = { "창고", "상인", "외형" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var style = (int)m_Tab == i ? UiStyle.TabOn : UiStyle.Tab;
                if (GUI.Button(new Rect(560 + i * 150, 14, 140, 42), tabs[i], style))
                {
                    m_Tab = (Tab)i;
                    Sfx.Play2D(Sfx.UiClick);
                }
            }

            if (GUI.Button(new Rect(W - 280, 10, 260, 52), "출격 ▶", UiStyle.BigButton))
            {
                var lo = P.Loadout;
                if (lo.Get(EquipSlot.Primary) == null && lo.Get(EquipSlot.Secondary) == null) m_ConfirmNoWeapon = true;
                else Launch();
            }
        }

        void Launch()
        {
            Flow.SaveNow();
            Flow.StartRaid();
        }

        void DrawLoadout(float H)
        {
            var lo = P.Loadout;
            var r = new Rect(24, 90, 560, H - 110);
            UiStyle.PanelBox(r, "출격 장비  (죽으면 잃습니다)");
            float x = r.x + 20, y = r.y + 56;
            m_Inv.DrawSlot(EquipSlot.Primary, new Rect(x, y, 250, 96), "주무기");
            m_Inv.DrawSlot(EquipSlot.Secondary, new Rect(x + 270, y, 250, 96), "보조무기");
            y += 108;
            m_Inv.DrawSlot(EquipSlot.Armor, new Rect(x, y, 160, 130), "방어구");
            m_Inv.DrawSlot(EquipSlot.Backpack, new Rect(x + 170, y, 160, 130), "배낭");
            m_Inv.DrawGrid(lo.Pockets, new Vector2(x + 345, y + 26), "주머니");
            y += 170;
            if (lo.BackpackGrid != null)
                m_Inv.DrawGrid(lo.BackpackGrid, new Vector2(x, y), lo.Get(EquipSlot.Backpack).Def.Name);
            else
                GUI.Label(new Rect(x, y, 400, 30), "배낭을 장착하면 더 많이 챙길 수 있습니다", UiStyle.Small);

            GUI.Label(new Rect(r.x + 20, r.yMax - 64, r.width - 40, 56),
                $"장비 가치 {UiStyle.Money(lo.TotalValue())}\n<color=#aaa>Ctrl+클릭: 창고 ↔ 장비 빠른 이동 · 끄는 중 R: 회전 · 우클릭: 메뉴</color>", UiStyle.Small);
        }

        void DrawStash(float W, float H)
        {
            var g = P.Stash;
            float C = InventoryUI.Cell;
            int visible = Mathf.FloorToInt((H - 200) / C);
            var r = new Rect(W - g.Width * C - 70, 90, g.Width * C + 50, visible * C + 90);
            UiStyle.PanelBox(r, $"창고  ({g.Items.Count}개 · {UiStyle.Money(g.TotalValue())})");
            m_StashRow = m_Inv.DrawGrid(g, new Vector2(r.x + 20, r.y + 60), "휠로 넘기기", m_StashRow, visible);
        }

        Rect PreviewArea(float W, float H) => new Rect(600, 80, W - 600 - (P.Stash.Width * InventoryUI.Cell + 80), H - 100);

        void HandlePreviewDrag(float W, float H)
        {
            var e = Event.current;
            var area = PreviewArea(W, H);
            if (m_Tab != Tab.Stash && m_Tab != Tab.Looks) return;
            if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition) && !m_Inv.IsDragging && !m_Inv.MenuOpen)
            {
                m_DraggingPreview = true;
            }
            if (m_DraggingPreview && e.type == EventType.MouseDrag)
            {
                m_PreviewYaw -= e.delta.x * 0.6f;
                e.Use();
            }
            if (e.type == EventType.MouseUp) m_DraggingPreview = false;
        }

        void DrawCharacterInfo(float W, float H)
        {
            var area = PreviewArea(W, H);
            var s = P.Stats;
            var r = new Rect(area.x + 20, area.yMax - 150, area.width - 40, 130);
            UiStyle.PanelBox(r, P.Name + " 의 기록");
            float rate = s.Raids > 0 ? s.Survived * 100f / s.Raids : 0;
            GUI.Label(new Rect(r.x + 16, r.y + 44, r.width - 32, 80),
                $"출격 {s.Raids}회 · 생존 {s.Survived}회 ({rate:0}%) · 사망 {s.Deaths}회 · 처치 {s.Kills}\n" +
                $"누적 수익 {UiStyle.Money(s.TotalEarned)}\n<color=#aaa>캐릭터를 끌어서 돌려 볼 수 있습니다</color>",
                UiStyle.Small);
        }

        void DrawTrader(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            UiStyle.PanelBox(r, Flow.Trader.Name);
            GUI.Label(new Rect(r.x + 16, r.y + 42, r.width - 32, 50),
                "\"" + Flow.Trader.Greeting + "\"\n<color=#aaa>팔 때는 창고나 장비에서 물건을 우클릭하세요.</color>", UiStyle.Small);

            var offers = Flow.Trader.Offers;
            float rowH = 56;
            var view = new Rect(r.x + 10, r.y + 100, r.width - 20, r.height - 110);
            var content = new Rect(0, 0, view.width - 20, offers.Count * rowH);
            m_TraderScroll = GUI.BeginScrollView(view, m_TraderScroll, content);
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                var def = ItemDatabase.Get(o.ItemId);
                var row = new Rect(0, i * rowH, content.width, rowH - 6);
                UiStyle.Fill(row, new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.07f));
                UiStyle.Fill(new Rect(row.x, row.y, 4, row.height), UiStyle.RarityColor(def.Rarity));
                string name = def.Name + (o.Count > 1 ? " ×" + o.Count : "");
                GUI.Label(new Rect(row.x + 14, row.y + 4, 320, 24), name, UiStyle.Label);
                GUI.Label(new Rect(row.x + 14, row.y + 26, 360, 22), "<color=#aaa>" + def.Description + "</color>", UiStyle.Tiny);
                bool afford = P.Money >= o.Price;
                GUI.Label(new Rect(row.xMax - 330, row.y + 12, 180, 26), (afford ? "<color=#e8c860>" : "<color=#a55>") + o.Price.ToString("N0") + "</color>", UiStyle.RightLabel);
                if (GUI.Button(new Rect(row.xMax - 130, row.y + 8, 120, 36), "구매", UiStyle.Button))
                {
                    var res = Flow.Trader.Buy(P, o);
                    if (res == Trader.BuyResult.Ok) { Notice.Show(def.Name + " 구매 — 창고로 보냈습니다", UiStyle.Good); Sfx.Play2D(Sfx.Pickup); Flow.SaveNow(); }
                    else if (res == Trader.BuyResult.NoMoney) Notice.Show("돈이 부족합니다", UiStyle.Bad);
                    else Notice.Show("창고에 자리가 없습니다", UiStyle.Warn);
                }
            }
            GUI.EndScrollView();
        }

        void DrawLooks(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 20, area.yMax - 290, area.width - 40, 270);
            UiStyle.PanelBox(r, "외형");
            GUI.Label(new Rect(r.x + 16, r.y + 46, 120, 26), "머리색", UiStyle.Label);
            for (int i = 0; i < DollVisual.HairColors.Length; i++)
            {
                var b = new Rect(r.x + 120 + i * 58, r.y + 44, 50, 34);
                UiStyle.Fill(b, DollVisual.HairColors[i]);
                if (P.HairColorIndex == i) UiStyle.Frame(b, Color.white, 3);
                if (GUI.Button(b, GUIContent.none, GUIStyle.none)) { P.HairColorIndex = i; Flow.SaveNow(); }
            }
            GUI.Label(new Rect(r.x + 120, r.y + 82, 400, 24), DollVisual.HairColorNames[P.HairColorIndex % DollVisual.HairColorNames.Length], UiStyle.Small);

            GUI.Label(new Rect(r.x + 16, r.y + 120, 120, 26), "옷", UiStyle.Label);
            for (int i = 0; i < DollVisual.OutfitColors.Length; i++)
            {
                var b = new Rect(r.x + 120 + i * 58, r.y + 118, 50, 34);
                UiStyle.Fill(b, DollVisual.OutfitColors[i]);
                if (P.OutfitColorIndex == i) UiStyle.Frame(b, Color.white, 3);
                if (GUI.Button(b, GUIContent.none, GUIStyle.none)) { P.OutfitColorIndex = i; Flow.SaveNow(); }
            }
            GUI.Label(new Rect(r.x + 120, r.y + 156, 400, 24), DollVisual.OutfitColorNames[P.OutfitColorIndex % DollVisual.OutfitColorNames.Length], UiStyle.Small);

            GUI.Label(new Rect(r.x + 16, r.y + 194, 120, 26), "이름", UiStyle.Label);
            var newName = GUI.TextField(new Rect(r.x + 120, r.y + 192, 240, 32), P.Name, 12, UiStyle.TextField);
            if (newName != P.Name) P.Name = newName;
            if (GUI.Button(new Rect(r.xMax - 200, r.y + 192, 180, 32), "처음부터 다시", UiStyle.Button)) m_ConfirmReset = true;
        }

        void DrawConfirmReset(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 260, H / 2 - 110, 520, 220);
            UiStyle.PanelBox(r, "처음부터 다시 시작할까요?");
            GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 60), "돈, 창고, 기록이 모두 사라집니다.", UiStyle.Label);
            if (GUI.Button(new Rect(r.x + 20, r.yMax - 60, 230, 44), "초기화", UiStyle.BigButton))
            {
                Flow.ResetProfile();
                m_Inv.Cancel();
                m_ConfirmReset = false;
                m_StashRow = 0;
            }
            if (GUI.Button(new Rect(r.xMax - 250, r.yMax - 60, 230, 44), "취소", UiStyle.Button)) m_ConfirmReset = false;
        }

        void DrawConfirmNoWeapon(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 260, H / 2 - 110, 520, 220);
            UiStyle.PanelBox(r, "무기 없이 출격할까요?");
            GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 60), "주무기와 보조무기 칸이 비어 있습니다.", UiStyle.Label);
            if (GUI.Button(new Rect(r.x + 20, r.yMax - 60, 230, 44), "그래도 출격", UiStyle.BigButton)) { m_ConfirmNoWeapon = false; Launch(); }
            if (GUI.Button(new Rect(r.xMax - 250, r.yMax - 60, 230, 44), "취소", UiStyle.Button)) m_ConfirmNoWeapon = false;
        }

        void DrawResult(float W, float H)
        {
            var o = m_Result.Value;
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            var r = new Rect(W / 2 - 360, H / 2 - 240, 720, 480);
            UiStyle.PanelBox(r);
            UiStyle.ShadowLabel(new Rect(r.x, r.y + 30, r.width, 60), o.Survived ? "생존 귀환" : "작전 실패", UiStyle.Title, o.Survived ? UiStyle.Good : UiStyle.Bad);
            var c = UiStyle.CenterLarge;
            GUI.Label(new Rect(r.x, r.y + 100, r.width, 36), o.Reason, c);
            int m = (int)(o.TimeSpent / 60), s = (int)(o.TimeSpent % 60);
            string body =
                $"작전 시간 {m:00}:{s:00}\n" +
                $"처치 {o.Kills}\n" +
                $"가져간 장비 가치 {UiStyle.Money(o.ValueIn)}\n" +
                (o.Survived
                    ? $"가지고 나온 가치 {UiStyle.Money(o.ValueOut)}  (<color=#{(o.ValueOut >= o.ValueIn ? "7f7" : "f77")}>{(o.ValueOut - o.ValueIn >= 0 ? "+" : "")}{(o.ValueOut - o.ValueIn):N0}</color>)"
                    : "<color=#f77>가져간 장비를 모두 잃었습니다</color>");
            GUI.Label(new Rect(r.x + 120, r.y + 160, r.width - 240, 200), body, UiStyle.Label);
            if (GUI.Button(new Rect(r.x + r.width / 2 - 150, r.yMax - 90, 300, 60), "은신처로", UiStyle.BigButton))
            {
                m_Result = null;
                Sfx.Play2D(Sfx.UiClick);
            }
        }
    }
}
