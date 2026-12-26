using Dollcov.Core.Progress;
using System.Collections.Generic;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using UnityEngine;

namespace Dollcov.Game
{
    /// <summary>
    /// 전투 중 화면: 체력, 탄약, 시간, 탈출 지점, 조준점, 가방·전리품 창, 일시 정지.
    /// </summary>
    public partial class RaidHud : MonoBehaviour
    {
        public RaidWorld World;
        public PlayerProfile Profile;

        readonly InventoryUI m_Inv = new InventoryUI();
        LootContainer m_Looting;
        bool m_InventoryOpen;
        bool m_Paused;
        bool m_MapOpen;
        bool m_SettingsOpen;
        bool m_ShowHelp = true;
        float m_HelpUntil;
        float m_HitMarkerUntil, m_HitMarkerBorn;
        bool m_HitMarkerKill, m_HitMarkerHead, m_HitMarkerArmor;
        /// <summary>조준점 벌어짐 (화면 기준 화소, 부드럽게 따라간다).</summary>
        float m_CrossGap = 10f;
        float m_HurtFlash;
        /// <summary>맞은 방향 표시: 쏜 쪽 위치와 시각.</summary>
        readonly List<KeyValuePair<Vector3, float>> m_HitFrom = new List<KeyValuePair<Vector3, float>>();

        /// <summary>
        /// 떠오르는 피해 숫자. 같은 적을 짧은 사이(MergeWindow)에 연달아 맞히면 한 숫자에 합치고,
        /// 그 뒤에 또 맞히면 아직 떠 있는 숫자 위로 한 칸씩 쌓아 겹치지 않게 한다.
        /// </summary>
        class DamageNumber
        {
            public Actor Victim;
            public Vector3 World;
            public string Text;
            public Color Color;
            public float Born, Last, Total;
            public int Hits, Lane;
        }

        const float MergeWindow = 0.45f, NumberLife = 0.9f;
        readonly Dictionary<Actor, float> m_NumberTop = new Dictionary<Actor, float>();

        readonly List<DamageNumber> m_Numbers = new List<DamageNumber>();

        PlayerController Player => World != null ? World.Player : null;

        void Start()
        {
            m_HelpUntil = Time.unscaledTime + 12f;
            m_Inv.Loadout = Profile.Loadout;
            m_Inv.QuickMove = QuickMove;
            m_Inv.ContextMenu = BuildMenu;
            m_Inv.HiddenState = it => m_Looting != null && it.Owner == m_Looting.Grid ? m_Looting.HiddenState(it) : -1f;
            m_Inv.PlaceAnywhere = it => Profile.Loadout.TryAddCarried(it) || (m_Looting != null && m_Looting.Grid.TryAdd(it)) || DropToGround(it);
            if (Player != null)
            {
                Player.InteractRequested += OpenLoot;
                Player.ShotLanded += h =>
                {
                    // 한 번 쏜 산탄이 여러 발 맞아도 가장 센 표시(처치 > 머리 > 보통)를 남긴다
                    bool fresh = Time.time - m_HitMarkerBorn > 0.05f;
                    m_HitMarkerKill = h.Killed || (!fresh && m_HitMarkerKill);
                    m_HitMarkerHead = h.Headshot || (!fresh && m_HitMarkerHead);
                    m_HitMarkerArmor = h.Armored && (fresh || m_HitMarkerArmor);
                    m_HitMarkerBorn = Time.time;
                    m_HitMarkerUntil = Time.time + (m_HitMarkerKill ? 0.5f : m_HitMarkerHead ? 0.3f : 0.18f);
                    if (h.Killed) Notice.Show(h.Headshot ? "머리 명중! 처치" : "처치", UiStyle.Accent, 1.5f);
                    if (GameSettings.ShowDamageNumbers)
                    {
                        AddDamageNumber(h);
                    }
                };
                Player.OnHurt += (a, r) =>
                {
                    m_HurtFlash = Mathf.Min(0.6f, m_HurtFlash + 0.25f + r.Dealt / 80f);
                    var from = Player.LastAttacker;
                    if (from != null && from != Player) m_HitFrom.Add(new KeyValuePair<Vector3, float>(from.transform.position, Time.time));
                };
            }
            Cursor.visible = false;
        }

        void OnDestroy()
        {
            Cursor.visible = true;
            GameInput.MapShown = false;
            Time.timeScale = 1f;
        }

        // 첫 출격 안내
        int m_TutStep;
        float m_TutStart = -1f;
        static readonly float[] TutTimes = { 3f, 13f, 25f, 38f, 52f, 68f };
        static readonly string[] TutTexts =
        {
            "첫 출격입니다! 오른쪽 위 목록의 녹색 탈출 지점으로 가면 살아서 돌아갑니다",
            "상자 가까이에서 상호작용 키를 누르면 뒤질 수 있습니다. 좋은 물건을 챙기세요",
            "가방 키로 소지품을 엽니다. 물건을 끌어서 옮기고, 우클릭하면 메뉴가 나옵니다",
            "총소리는 적을 부릅니다. 앉거나 천천히 걸으면 덜 들킵니다",
            "다치면 피가 납니다. 숫자 키로 지혈하고 치료하세요",
            "노란 깃발은 조건부 탈출구입니다. 지도(M)에서 위치를 확인하세요",
        };

        void Update()
        {
            if (Profile != null && Profile.Stats.Raids == 0 && Player != null && !Player.IsDead && m_TutStep < TutTimes.Length)
            {
                if (m_TutStart < 0f) m_TutStart = Time.time;
                if (Time.time - m_TutStart >= TutTimes[m_TutStep])
                {
                    Notice.Show(TutTexts[m_TutStep], new Color(0.7f, 0.9f, 1f), 6f);
                    m_TutStep++;
                }
            }
            if (Player == null || World.HasEnded) return;

            // 열어 둔 상자 뒤지기: 물건이 하나씩 드러난다
            if (m_InventoryOpen && m_Looting != null && m_Looting.Unrevealed.Count > 0)
            {
                var found = m_Looting.TickSearch(Time.deltaTime);
                if (found != null)
                {
                    bool rare = found.Def.Tier >= ItemTiers.Highest;
                    Sfx.Play2D(rare ? Sfx.Pickup : Sfx.UiClick, rare ? 0.8f : 0.35f);
                    if (rare) Notice.Show(ItemTiers.Name(found.Def.Tier) + " 물건 발견! " + found.Def.Name, UiStyle.TierColor(found.Def.Tier), 2f);
                }
            }

            if (GameInput.Pause)
            {
                // 설정 창이 떠 있으면 그 창부터 한 겹씩 닫는다
                if (m_SettingsOpen) m_SettingsOpen = SettingsWindow.Back();
                else if (m_InventoryOpen) CloseInventory();
                else SetPaused(!m_Paused);
            }
            if (m_Paused) return;

            if (GameInput.Help) { m_ShowHelp = !m_ShowHelp; m_HelpUntil = Time.unscaledTime + 30f; }
            if (GameInput.Map) m_MapOpen = !m_MapOpen;
            GameInput.MapShown = m_MapOpen && !m_InventoryOpen;
            if (GameInput.MapShown && !GameInput.ThrowHeld && Mathf.Abs(GameInput.Scroll) > 0.01f)
                m_MapZoom = Mathf.Clamp(m_MapZoom * (GameInput.Scroll > 0f ? 1.25f : 0.8f), 1f, 6f);
            if (!Player.IsDead && GameInput.ToggleInventory)
            {
                if (m_InventoryOpen) CloseInventory();
                else OpenInventory(null);
            }
            if (m_InventoryOpen && m_Looting != null)
            {
                // 멀어지면 전리품 창을 닫는다
                if (m_Looting == null || Vector3.Distance(Player.transform.position, m_Looting.transform.position) > 3.2f)
                    m_Looting = null;
            }
            if (Player.IsDead && m_InventoryOpen) CloseInventory();

            Player.InputBlocked = m_InventoryOpen || m_Paused;
            if (World.Player.Cam != null) World.Player.Cam.InputEnabled = !m_InventoryOpen && !m_Paused;
            Cursor.visible = m_InventoryOpen || m_Paused;
            m_HurtFlash = Mathf.MoveTowards(m_HurtFlash, 0f, Time.deltaTime * 0.8f);
        }

        void SetPaused(bool p)
        {
            m_Paused = p;
            Time.timeScale = p ? 0f : 1f;
            Player.InputBlocked = p;
            Cursor.visible = p;
        }

        void OpenLoot(LootContainer c)
        {
            if (c.Locked)
            {
                if (Profile.Loadout.ConsumeCarried(c.RequiredKey, 1) > 0)
                {
                    c.RequiredKey = null;
                    Notice.Show("열쇠로 보급고를 열었습니다 (열쇠가 부러졌습니다)", UiStyle.Good);
                    Sfx.Play2D(Sfx.Equip);
                }
                else
                {
                    Notice.Show("잠겨 있습니다 — " + (ItemDatabase.Get(c.RequiredKey)?.Name ?? "열쇠") + "가 필요합니다", UiStyle.Warn);
                    Sfx.Play2D(Sfx.Empty);
                    return;
                }
            }
            OpenInventory(c);
            c.BeginSearch();
        }

        void OpenInventory(LootContainer c)
        {
            m_InventoryOpen = true;
            m_Looting = c;
            m_Inv.Cancel();
            Sfx.Play2D(Sfx.PickUp, 0.8f);
        }

        void CloseInventory()
        {
            m_InventoryOpen = false;
            m_Looting = null;
            m_Inv.Cancel();
        }

        bool QuickMove(ItemInstance it, GridInventory from)
        {
            var lo = Profile.Loadout;
            if (m_Looting != null && from == m_Looting.Grid)
            {
                // 전리품 → 맞는 장비 칸이 비어 있으면 장착 (근접 무기는 3번 칸 먼저, 그 밖의 무기는 1·2번 칸), 아니면 주머니/배낭
                var free = lo.FreeSlotFor(it.Def);
                if (free.HasValue) { lo.Equip(free.Value, it); return true; }
                return lo.TryAddCarried(it);
            }
            if (m_Looting != null)
            {
                var slot = lo.SlotOf(it);
                if (!m_Looting.Grid.TryAdd(it)) return false;
                if (slot.HasValue) lo.Unequip(slot.Value);
                return true;
            }
            // 전리품 창이 없으면 주머니 ↔ 배낭 사이로
            if (from == lo.Pockets && lo.BackpackGrid != null) return lo.BackpackGrid.TryAdd(it);
            if (from == lo.BackpackGrid) return lo.Pockets.TryAdd(it);
            if (from == lo.Secure) return lo.TryAddCarried(it);
            return false;
        }

        List<MenuEntry> BuildMenu(ItemInstance it)
        {
            var list = new List<MenuEntry>();
            var lo = Profile.Loadout;
            if (it.Def.Medical != null && Player != null)
                list.Add(new MenuEntry(it.Def.Category == ItemCategory.Food ? (it.Def.Medical.Hydration > 0 ? "마시기" : "먹기") : "사용", () => { if (Player.StartUsing(it)) CloseInventory(); }));
            var slot = lo.SlotOf(it);
            if (!slot.HasValue)
            {
                var pref = lo.PreferredSlotFor(it.Def);
                if (pref.HasValue)
                {
                    var target = pref.Value;
                    list.Add(new MenuEntry(SlotName(target) + "에 장착", () => EquipFromMenu(it, target)));
                }
            }
            if (it.Def.Weapon != null && it.LoadedAmmo > 0)
                list.Add(new MenuEntry("탄 빼기", () => UnloadWeapon(it)));
            InventoryUI.AddDetachEntries(list, it, x => Profile.Loadout.TryAddCarried(x) || DropToGround(x));
            list.Add(new MenuEntry("버리기", () => Discard(it)));
            return list;
        }

        void EquipFromMenu(ItemInstance it, EquipSlot s)
        {
            var lo = Profile.Loadout;
            var from = it.Owner;
            int fx = it.X, fy = it.Y;
            bool frot = it.Rotated;
            var old = lo.Equip(s, it);
            if (old == null) return;
            if ((from != null && (from.TryPlace(old, fx, fy, frot) || from.TryAdd(old))) || lo.TryAddCarried(old)) return;
            DropToGround(old);
        }

        void UnloadWeapon(ItemInstance gun)
        {
            int before = gun.LoadedAmmo;
            if (before <= 0) return;
            if (Player != null && Player.CurrentGun != null && Player.CurrentGun.Item == gun) Player.CancelReloads();
            AmmoLogic.UnloadInto(gun, ammo => Profile.Loadout.TryAddCarried(ammo) || (m_Looting != null && m_Looting.Grid.TryAdd(ammo)) || DropToGround(ammo));
            Notice.Show("탄 " + (before - gun.LoadedAmmo) + "발을 뺐습니다");
        }

        void Discard(ItemInstance it)
        {
            var lo = Profile.Loadout;
            var slot = lo.SlotOf(it);
            if (slot.HasValue) lo.Unequip(slot.Value);
            it.Owner?.Remove(it);
            DropToGround(it);
        }

        bool DropToGround(ItemInstance it)
        {
            if (Player == null) return false;
            var pos = Player.transform.position + Player.transform.forward * 0.8f;
            // 근처에 떨어진 꾸러미가 있으면 합친다
            foreach (var c in LootContainer.All)
            {
                if (c != null && c.RemoveWhenEmpty && Vector3.Distance(c.transform.position, pos) < 1.5f && c.Grid.TryAdd(it))
                    return true;
            }
            LootContainer.CreateDropped(pos, it);
            return true;
        }

        static string SlotName(EquipSlot s) => LoadoutPanel.SlotName(s);

        // ── 그리기 ──────────────────────────────

        void OnGUI()
        {
            if (Player == null) return;
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;
            GUI.depth = 0;

            DrawScope(W, H);
            if (m_HurtFlash > 0.01f)
            {
                UiStyle.Fill(new Rect(0, 0, W, H), new Color(0.8f, 0f, 0f, m_HurtFlash * 0.35f));
            }
            var lowHp = Player.Health.Total / Player.Health.TotalMax;
            if (lowHp < 0.35f && !Player.IsDead)
                UiStyle.Fill(new Rect(0, 0, W, H), new Color(0.6f, 0f, 0f, (0.35f - lowHp) * 0.5f * (0.6f + 0.4f * Mathf.Sin(Time.time * 5f))));

            DrawHitDirections(W, H);
            DrawSpotted();
            if (Player.Blind)
                UiStyle.Fill(new Rect(0, 0, W, H), new Color(1f, 1f, 0.97f, Mathf.Clamp01((Player.BlindUntil - Time.time) / 1.2f) * 0.97f));

            DrawDamageNumbers();
            // 가방을 열면 위쪽 정보 상자들이 가방 창과 겹치므로 감춘다
            if (!m_InventoryOpen)
            {
                DrawTopBar(W);
                DrawHealth(H);
                DrawWeapon(W, H);
                DrawThrowSelect(W, H);
                DrawCenter(W, H);
            }
            Notice.Draw(W, H * 0.7f);

            if (m_MapOpen && !m_InventoryOpen) DrawMap(W, H);
            if (m_InventoryOpen) DrawInventory(W, H);
            else if (!m_Paused && !Player.IsDead) DrawCrosshair();

            if (m_ShowHelp && Time.unscaledTime < m_HelpUntil && !m_InventoryOpen) DrawHelp(W);
            if (m_Paused && !m_SettingsOpen) DrawPause(W, H);
            if (m_SettingsOpen) m_SettingsOpen = SettingsWindow.Draw(W, H);
            if (Player.IsDead)
                UiStyle.ShadowLabel(new Rect(0, H * 0.4f, W, 60), "사망했습니다", UiStyle.TitleCenter, UiStyle.Bad);
        }

        void DrawTopBar(float W)
        {
            var r = new Rect(20, 16, 380, 74);
            UiStyle.HudBox(r);
            float t = Mathf.Max(0, World.TimeLeft);
            int m = (int)(t / 60), s = (int)(t % 60);
            var col = t < 120 ? UiStyle.Bad : Color.white;
            UiStyle.ShadowLabel(new Rect(r.x + 14, r.y + 6, 200, 32), m_TimeText.Same(m * 60 + s) ? m_TimeText.Text : m_TimeText.Set($"{m:00}:{s:00}"), UiStyle.Large, col);
            GUI.Label(new Rect(r.x + 120, r.y + 10, 260, 26), World.Title, UiStyle.Small);
            int now = DayClock.Minutes(World.Hour) * 2 + (World.IsNight ? 1 : 0);
            GUI.Label(new Rect(r.x + 236, r.y + 42, 136, 24), m_ClockText.Same(now) ? m_ClockText.Text
                : m_ClockText.Set($"<color={(World.IsNight ? "#9bf" : "#fd8")}>{DayClock.Text(World.Hour)}</color>"), UiStyle.Small);
            GUI.Label(new Rect(r.x + 14, r.y + 42, 360, 24), m_KillText.Same(Player.Kills) ? m_KillText.Text : m_KillText.Set($"처치 {Player.Kills}   ·   F1 조작법"), UiStyle.Small);

            // 탈출 지점 목록
            var er = new Rect(W - 500, 16, 480, 40 + World.Extractions.Count * 30);
            UiStyle.HudBox(er, "탈출 지점");
            while (m_ExitText.Count < World.Extractions.Count) m_ExitText.Add(new TextCache());
            for (int i = 0; i < World.Extractions.Count; i++)
            {
                var e = World.Extractions[i];
                float d = Vector3.Distance(Player.transform.position, e.transform.position);
                int dir = DirectionTo(e.transform.position);
                // 거리(1m 단위)·방향·열림이 바뀔 때만 글을 새로 만든다
                long key = (long)System.Math.Round(d, System.MidpointRounding.AwayFromZero) * 32 + dir * 2 + (e.Active ? 1 : 0);
                var tc = m_ExitText[i];
                string line = tc.Same(key, e) ? tc.Text : tc.Set(e.Active
                    ? $"<color=#7f7>●</color> {e.DisplayName}{(e.Conditional ? $" <color=#fc6>[{e.ConditionText}]</color>" : "")}   <color=#ccc>{d:0}m {s_Dirs[dir]}</color>"
                    : $"<color=#f66>●</color> <color=#888>{e.DisplayName} (폐쇄)</color>");
                GUI.Label(new Rect(er.x + 14, er.y + 36 + i * 30, er.width - 20, 28), line, UiStyle.Label);
            }
        }

        static readonly string[] s_Dirs = { "북", "북동", "동", "남동", "남", "남서", "서", "북서" };

        // 글 기억 (OnGUI 마다 글을 새로 합치지 않게)
        readonly TextCache m_ClockText = new TextCache(), m_TimeText = new TextCache(), m_KillText = new TextCache(), m_PainText = new TextCache(), m_TotalText = new TextCache(),
            m_UseText = new TextCache(), m_ReserveText = new TextCache(), m_AmmoName = new TextCache(), m_JamText = new TextCache(),
            m_StanceText = new TextCache(), m_LeftText = new TextCache(), m_PromptText = new TextCache(),
            m_MeleeText = new TextCache(), m_QuickText = new TextCache();
        readonly List<TextCache> m_ExitText = new List<TextCache>();
        readonly TextCache[] m_PartText = { new TextCache(), new TextCache(), new TextCache(), new TextCache(), new TextCache(), new TextCache(), new TextCache() };

        /// <summary>여덟 방위 번호 (0 북, 시계 방향).</summary>
        int DirectionTo(Vector3 p)
        {
            Vector3 d = p - Player.transform.position;
            float ang = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return Mathf.RoundToInt(((ang + 360f) % 360f) / 45f) % 8;
        }

        static readonly Rect[] s_DollRects = new Rect[7];
        static readonly float[] s_DollRadius = { 16, 8, 7, 7, 7, 7, 7 };
        static GUIStyle s_AmmoBig;
        static readonly GUIContent s_Tmp = new GUIContent();
        static readonly string[] s_ShortPart = { "머리", "가슴", "배", "왼팔", "오른팔", "왼다리", "오른다리" };
        static readonly string[] s_ShortPartDead = System.Array.ConvertAll(s_ShortPart, n => "<color=#777>" + n + "</color>");
        /// <summary>부위 상태 글: (출혈 없음·출혈·심한출혈) × (골절 없음·골절).</summary>
        static readonly string[] s_PartState =
        {
            "", "<color=#fc6>골절</color>",
            "<color=#f88>출혈</color> ", "<color=#f88>출혈</color> <color=#fc6>골절</color>",
            "<color=#f44>심한출혈</color> ", "<color=#f44>심한출혈</color> <color=#fc6>골절</color>",
        };
        /// <summary>무기 칸 번호 글 (1·2번 주무기 칸, 3번 근접 무기 칸).</summary>
        static readonly string[] s_SlotText = { "", "<color=#99a>1 주무기 칸</color>", "<color=#99a>2 주무기 칸</color>", "<color=#99a>3 근접 무기 칸</color>" };
        static string SlotText(EquipSlot s) => s_SlotText[EquipSlots.Number(s)];
        const string FireAutoText = "<color=#99a>방식</color>  자동", FireSemiText = "<color=#99a>방식</color>  반자동";

        void DrawHealth(float H)
        {
            var h = Player.Health;
            var r = new Rect(20, H - 334, 420, 318);
            string pain = null;
            if (h.HasPainkiller)
            {
                long pk = (long)System.Math.Round(h.PainkillerTime, System.MidpointRounding.AwayFromZero);
                pain = m_PainText.Same(pk) ? m_PainText.Text : m_PainText.Set($"<color=#7f7>진통 {h.PainkillerTime:0}초</color>");
            }
            UiStyle.HudBox(r, "상태", pain);

            // 왼쪽: 부위별 인형 그림 (뒤에서 본 모습이라 왼팔이 왼쪽)
            DrawBodyDoll(h, new Rect(r.x + 14, r.y + 40, 120, 212));

            // 오른쪽: 부위 목록 (이름 · 막대 · 숫자 · 상태)
            float x0 = r.x + 148, y = r.y + 42;
            for (int i = 0; i < h.Parts.Length; i++)
            {
                var p = h.Parts[i];
                float ratio = p.Current / p.Max;
                Color c = PartColor(p);
                GUI.Label(new Rect(x0, y, 60, 22), p.Destroyed ? s_ShortPartDead[i] : s_ShortPart[i], UiStyle.Tiny);
                UiStyle.Bar(new Rect(x0 + 56, y + 8, 84, 7), ratio, c, new Color(0, 0, 0, 0.6f));
                int cur = Mathf.CeilToInt(p.Current);
                var pt = m_PartText[i];
                GUI.Label(new Rect(x0 + 144, y, 50, 22), pt.Same(cur, p) ? pt.Text : pt.Set("<color=#ccd>" + cur + "</color><color=#778>/" + p.Max + "</color>"), UiStyle.Tiny);
                string st = s_PartState[(p.Bleeding == BleedLevel.Heavy ? 2 : p.Bleeding == BleedLevel.Light ? 1 : 0) * 2 + (p.Fractured ? 1 : 0)];
                if (st.Length > 0) GUI.Label(new Rect(x0 + 196, y, 80, 22), st, UiStyle.Tiny);
                y += 26;
            }
            // 전체 체력
            float tot = h.Total / h.TotalMax;
            GUI.Label(new Rect(x0, y + 4, 60, 22), "<b>전체</b>", UiStyle.Tiny);
            UiStyle.Bar(new Rect(x0 + 56, y + 11, 140, 9), tot, Color.Lerp(UiStyle.Bad, UiStyle.Good, tot), new Color(0, 0, 0, 0.6f));
            int totNow = Mathf.CeilToInt(h.Total);
            GUI.Label(new Rect(x0 + 200, y + 4, 70, 22), m_TotalText.Same(totNow, h) ? m_TotalText.Text : m_TotalText.Set($"{totNow}/{h.TotalMax}"), UiStyle.Tiny);

            // 아래 띠: 기력·수분
            float by = r.yMax - 30;
            UiStyle.Fill(new Rect(r.x + 3, by - 6, r.width - 3, 1), new Color(1f, 1f, 1f, 0.08f));
            GUI.Label(new Rect(r.x + 16, by, 40, 22), "기력", UiStyle.Tiny);
            UiStyle.Bar(new Rect(r.x + 52, by + 7, 140, 8), h.Energy / HealthModel.MaxEnergy,
                h.Energy < 15f ? UiStyle.Bad : new Color(0.9f, 0.7f, 0.3f), new Color(0, 0, 0, 0.6f));
            GUI.Label(new Rect(r.x + 216, by, 40, 22), "수분", UiStyle.Tiny);
            UiStyle.Bar(new Rect(r.x + 252, by + 7, 140, 8), h.Hydration / HealthModel.MaxHydration,
                h.Hydration < 15f ? UiStyle.Bad : new Color(0.4f, 0.7f, 1f), new Color(0, 0, 0, 0.6f));

            if (Player.UsingItem != null)
            {
                var ur = new Rect(r.xMax + 12, H - 60, 260, 44);
                UiStyle.HudBox(ur);
                GUI.Label(new Rect(ur.x + 12, ur.y + 2, 240, 22), m_UseText.Same(0, Player.UsingItem.Def) ? m_UseText.Text : m_UseText.Set(Player.UsingItem.Def.Name + " 사용 중"), UiStyle.Small);
                UiStyle.Bar(new Rect(ur.x + 12, ur.y + 28, 236, 8), Player.UseProgress, UiStyle.Good, new Color(0, 0, 0, 0.6f));
            }
        }

        static Color PartColor(BodyPartState p)
        {
            if (p.Destroyed) return new Color(0.22f, 0.22f, 0.24f);
            float t = p.Current / p.Max;
            // 초록 → 노랑 → 빨강
            return t > 0.5f ? Color.Lerp(new Color(1f, 0.82f, 0.3f), UiStyle.Good, (t - 0.5f) * 2f)
                            : Color.Lerp(UiStyle.Bad, new Color(1f, 0.82f, 0.3f), t * 2f);
        }

        /// <summary>부위별 체력을 작은 인형 모양으로 그린다. 출혈은 붉게 깜빡이는 테와 핏방울, 골절은 노란 부목 띠.</summary>
        void DrawBodyDoll(HealthModel h, Rect area)
        {
            float cx = area.center.x, y0 = area.y;
            // 부위 순서: 머리, 가슴, 배, 왼팔, 오른팔, 왼다리, 오른다리
            var rects = s_DollRects;
            rects[0] = new Rect(cx - 18, y0, 36, 36);
            rects[1] = new Rect(cx - 24, y0 + 41, 48, 46);
            rects[2] = new Rect(cx - 21, y0 + 90, 42, 32);
            rects[3] = new Rect(cx - 42, y0 + 43, 15, 80);
            rects[4] = new Rect(cx + 27, y0 + 43, 15, 80);
            rects[5] = new Rect(cx - 21, y0 + 125, 20, 86);
            rects[6] = new Rect(cx + 1, y0 + 125, 20, 86);
            var radius = s_DollRadius;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            // 그림자 테
            for (int i = 0; i < 7; i++)
                UiStyle.Round(new Rect(rects[i].x - 2, rects[i].y - 2, rects[i].width + 4, rects[i].height + 4), new Color(0, 0, 0, 0.55f), radius[i] + 2);
            for (int i = 0; i < 7; i++)
            {
                var p = h.Parts[i];
                var rr = rects[i];
                var c = PartColor(p);
                c.a = 0.9f;
                // 잃은 만큼 위에서부터 어둡게 (남은 체력이 아래에서 차오르는 모양)
                UiStyle.Round(rr, new Color(0.13f, 0.13f, 0.15f, 0.95f), radius[i]);
                float ratio = p.Destroyed ? 1f : Mathf.Clamp01(p.Current / p.Max);
                if (ratio > 0.01f)
                {
                    var fr = new Rect(rr.x, rr.yMax - rr.height * ratio, rr.width, rr.height * ratio);
                    UiStyle.Round(fr, c, Mathf.Min(radius[i], fr.height * 0.5f));
                }
                if (p.Destroyed)
                {
                    UiStyle.RoundFrame(rr, new Color(0.75f, 0.2f, 0.2f, 0.9f), 2f, radius[i]);
                    GUI.Label(new Rect(rr.center.x - 12, rr.center.y - 12, 24, 24), "<color=#f55><b>×</b></color>", UiStyle.Center);
                }
                if (p.Bleeding != BleedLevel.None)
                {
                    bool heavy = p.Bleeding == BleedLevel.Heavy;
                    float a = heavy ? 0.55f + 0.45f * pulse : 0.35f + 0.35f * pulse;
                    UiStyle.RoundFrame(new Rect(rr.x - 1, rr.y - 1, rr.width + 2, rr.height + 2), new Color(1f, 0.12f, 0.1f, a), heavy ? 3f : 2f, radius[i] + 1);
                    // 핏방울: 부위 바깥쪽 아래에 작은 붉은 점 (심하면 두 개)
                    float dx = i == 3 || i == 5 ? -9 : rr.width + 1;
                    UiStyle.Round(new Rect(rr.x + dx, rr.yMax - 14, 8, 10), new Color(0.95f, 0.1f, 0.1f, 0.95f), 4);
                    if (heavy) UiStyle.Round(new Rect(rr.x + dx, rr.yMax - 28, 8, 10), new Color(0.95f, 0.1f, 0.1f, 0.6f + 0.4f * pulse), 4);
                }
                if (p.Fractured)
                {
                    // 노란 부목 띠 두 줄
                    var band = new Color(1f, 0.8f, 0.25f, 0.95f);
                    float my = rr.center.y;
                    UiStyle.Fill(new Rect(rr.x - 2, my - 9, rr.width + 4, 4), band);
                    UiStyle.Fill(new Rect(rr.x - 2, my + 5, rr.width + 4, 4), band);
                }
            }
            // 아래에 작은 범례 (글꼴에 없는 기호 대신 직접 그린다)
            float ly = area.yMax + 8;
            UiStyle.Round(new Rect(area.x + 4, ly + 4, 8, 10), new Color(0.95f, 0.1f, 0.1f, 0.95f), 4);
            GUI.Label(new Rect(area.x + 16, ly, 40, 18), "<color=#99a>출혈</color>", UiStyle.Tiny);
            UiStyle.Fill(new Rect(area.x + 58, ly + 7, 14, 4), new Color(1f, 0.8f, 0.25f, 0.95f));
            GUI.Label(new Rect(area.x + 76, ly, 40, 18), "<color=#99a>골절</color>", UiStyle.Tiny);
        }

        void DrawWeapon(float W, float H)
        {
            var r = new Rect(W - 380, H - 136, 360, 120);
            var gun = Player.CurrentGun;
            DrawQuickMelee(r);
            if (gun == null)
            {
                var mel = Player.CurrentMelee;
                if (mel != null)
                {
                    // 손에 든 근접 무기
                    var m = mel.Def.Melee;
                    UiStyle.HudBox(r, mel.Def.Name, SlotText(Player.ActiveSlot));
                    GUI.Label(new Rect(r.x + 16, r.y + 40, 330, 24),
                        m_MeleeText.Same(0, mel.Def) ? m_MeleeText.Text : m_MeleeText.Set($"<color=#99a>{MeleeKinds.Name(m.Kind)} · {WeaponRoles.Name(m.Role)}</color>  위력 {Mathf.RoundToInt(m.Damage)} · 사거리 {m.Range:0.0#}m"), UiStyle.Small);
                    GUI.Label(new Rect(r.x + 16, r.y + 66, 330, 40), $"<color=#aab>좌클릭 또는 {K(GameInput.Action.Melee)} 키로 휘두르기</color>", UiStyle.Small);
                    DrawStance(W, H);
                    return;
                }
                UiStyle.HudBox(r);
                GUI.Label(new Rect(r.x + 16, r.y + 14, 300, 30), "맨손", UiStyle.Large);
                GUI.Label(new Rect(r.x + 16, r.y + 52, 330, 50), "가방(Tab)에서 무기를 장착하세요", UiStyle.Small);
                DrawStance(W, H);
                return;
            }
            if (Player.UnderActive && Player.UnderGun != null) { DrawUnder(r, Player.UnderGun); DrawStance(W, H); return; }
            var def = gun.Item.Def;
            UiStyle.HudBox(r, def.Name, SlotText(Player.ActiveSlot));
            string loadedId = AmmoLogic.LoadedId(gun.Item);
            int reserve = Profile.Loadout.CountCarried(loadedId);
            int loaded = gun.Item.LoadedAmmo, mag = gun.Item.Weapon.MagazineSize;
            var ammoCol = loaded == 0 ? UiStyle.Bad : loaded <= mag / 4 ? UiStyle.Warn : Color.white;
            if (s_AmmoBig == null || s_AmmoBig.font != UiStyle.Title.font) s_AmmoBig = new GUIStyle(UiStyle.Title) { fontSize = 40, alignment = TextAnchor.MiddleLeft };
            var big = s_AmmoBig;
            string loadedText = UiText.Num(loaded);
            UiStyle.ShadowLabel(new Rect(r.x + 16, r.y + 36, 150, 48), loadedText, big, ammoCol);
            s_Tmp.text = loadedText;
            float numW = big.CalcSize(s_Tmp).x;
            GUI.Label(new Rect(r.x + 20 + numW, r.y + 52, 90, 26), m_ReserveText.Same(reserve) ? m_ReserveText.Text : m_ReserveText.Set($"<color=#99a>/ {reserve}</color>"), UiStyle.Label);

            // 탄창 눈금: 남은 탄 수를 작은 칸으로 (많으면 막대)
            var mr = new Rect(r.x + 16, r.y + 88, 170, 8);
            if (mag <= 40)
            {
                float cw = mr.width / mag;
                for (int i = 0; i < mag; i++)
                    UiStyle.Fill(new Rect(mr.x + i * cw, mr.y, Mathf.Max(1f, cw - 1.5f), mr.height),
                        i < loaded ? new Color(ammoCol.r, ammoCol.g, ammoCol.b, 0.9f) : new Color(1f, 1f, 1f, 0.12f));
            }
            else UiStyle.Bar(mr, loaded / (float)mag, new Color(ammoCol.r, ammoCol.g, ammoCol.b, 0.9f), new Color(1f, 1f, 1f, 0.12f));

            // 오른쪽: 쏘는 방식, 탄 종류, 내구도
            float rx = r.x + 200;
            UiStyle.Fill(new Rect(rx - 8, r.y + 40, 1, 64), new Color(1f, 1f, 1f, 0.1f));
            GUI.Label(new Rect(rx, r.y + 38, 150, 22), def.Weapon.Automatic ? FireAutoText : FireSemiText, UiStyle.Tiny);
            GUI.Label(new Rect(rx, r.y + 58, 150, 22), m_AmmoName.Same(0, loadedId) ? m_AmmoName.Text : m_AmmoName.Set("<color=#99a>탄</color>  " + (ItemDatabase.Get(loadedId)?.ShortName ?? "")), UiStyle.Tiny);
            float dur = Repair.Ratio(gun.Item);
            GUI.Label(new Rect(rx, r.y + 78, 60, 22), "<color=#99a>내구도</color>", UiStyle.Tiny);
            UiStyle.Bar(new Rect(rx + 46, r.y + 86, 70, 6), dur, dur < 0.7f ? new Color(1f, 0.65f, 0.35f) : new Color(0.75f, 0.78f, 0.82f), new Color(0, 0, 0, 0.6f));
            GUI.Label(new Rect(rx + 120, r.y + 78, 40, 22), UiText.Num(Mathf.CeilToInt(gun.Item.Durability)), UiStyle.Tiny);
            // 과열: 쏠수록 차오르고 쉬면 식는다. 40을 넘으면 명중률이 깎이고, 높을수록 내구도가 빨리 닳는다
            float heat = gun.Heat / GunHeat.Max;
            var heatCol = gun.Heat >= GunHeat.Warn ? new Color(1f, 0.35f, 0.2f) : gun.Heat > GunHeat.AccuracyFrom ? new Color(1f, 0.7f, 0.3f) : new Color(0.75f, 0.6f, 0.5f);
            GUI.Label(new Rect(rx, r.y + 91, 60, 22), gun.Heat >= GunHeat.Warn ? "<color=#f64>과열</color>" : "<color=#99a>열</color>", UiStyle.Tiny);
            UiStyle.Bar(new Rect(rx + 46, r.y + 99, 70, 6), heat, heatCol, new Color(0, 0, 0, 0.6f));
            if (Player.UnderGun != null)
                GUI.Label(new Rect(r.x + 16, r.y + 98, 175, 20), m_UnderHint.Same((long)GameInput.Key(GameInput.Action.Underbarrel) * 64 + Player.UnderGun.Item.LoadedAmmo, Player.UnderGun.Item.Def)
                    ? m_UnderHint.Text : m_UnderHint.Set($"<color=#aab>{K(GameInput.Action.Underbarrel)} {Player.UnderGun.Item.Def.ShortName} {Player.UnderGun.Item.LoadedAmmo}/{Player.UnderGun.Stats.MagazineSize}</color>"), UiStyle.Tiny);
            if (gun.Jammed)
                UiStyle.ShadowLabel(new Rect(r.x, r.y - 64, r.width, 28),
                    m_JamText.Same((long)GameInput.Key(GameInput.Action.Reload)) ? m_JamText.Text : m_JamText.Set($"고장! {K(GameInput.Action.Reload)} 키로 손보기"), UiStyle.Center, UiStyle.Bad);
            DrawStance(W, H);
            if (gun.IsReloading)
                UiStyle.Bar(new Rect(r.x + 16, r.yMax - 12, r.width - 32, 6), gun.ReloadProgress, UiStyle.Accent, new Color(0, 0, 0, 0.5f));
        }

        readonly TextCache m_UnderHint = new TextCache(), m_UnderText = new TextCache();

        /// <summary>하부 무기(유탄발사기·산탄총)로 바꿨을 때의 무기 칸: 넣은 탄과 가진 탄.</summary>
        void DrawUnder(Rect r, Gun ug)
        {
            var att = ug.Item;
            UiStyle.HudBox(r, att.Def.Name, "부착 무기");
            int loaded = att.LoadedAmmo, mag = ug.Stats.MagazineSize;
            int reserve = Profile.Loadout.CountCarried(ug.Stats.AmmoId);
            if (s_AmmoBig == null || s_AmmoBig.font != UiStyle.Title.font) s_AmmoBig = new GUIStyle(UiStyle.Title) { fontSize = 40, alignment = TextAnchor.MiddleLeft };
            UiStyle.ShadowLabel(new Rect(r.x + 16, r.y + 36, 150, 48), UiText.Num(loaded), s_AmmoBig, loaded == 0 ? UiStyle.Bad : Color.white);
            long key = ((long)reserve * 64 + loaded) * 512 + (long)GameInput.Key(GameInput.Action.Underbarrel);
            GUI.Label(new Rect(r.x + 70, r.y + 52, 280, 26), m_UnderText.Same(key, att.Def) ? m_UnderText.Text
                : m_UnderText.Set($"<color=#99a>/ {reserve}  {ItemDatabase.Get(ug.Stats.AmmoId)?.ShortName} · {mag}발들이</color>"), UiStyle.Label);
            GUI.Label(new Rect(r.x + 16, r.y + 88, 330, 22), $"<color=#aab>{K(GameInput.Action.Underbarrel)} 키로 {Player.CurrentGun.Item.Def.ShortName} 되돌리기</color>", UiStyle.Tiny);
            if (ug.IsReloading)
                UiStyle.Bar(new Rect(r.x + 16, r.yMax - 12, r.width - 32, 6), ug.ReloadProgress, UiStyle.Accent, new Color(0, 0, 0, 0.5f));
        }

        /// <summary>
        /// 근접 공격 키로 지금 할 수 있는 공격을 무기 칸 왼쪽에 작게 적는다
        /// (총검을 단 총이면 총검, 아니면 근접 무기 칸의 보조무기 근접 무기). 근접 무기를 손에 들었으면 적지 않는다.
        /// </summary>
        void DrawQuickMelee(Rect weaponBox)
        {
            if (Player.CurrentMelee != null) return;
            var atk = Player.MeleeReady;
            if (atk == null) return;
            long key = (long)GameInput.Key(GameInput.Action.Melee) * 4 + (atk.Bayonet ? 1 : 0);
            string text = m_QuickText.Same(key, atk.Weapon.Def) ? m_QuickText.Text
                : m_QuickText.Set($"<color=#aab><b>{K(GameInput.Action.Melee)}</b> {(atk.Bayonet ? "총검" : "근접")}: {atk.Weapon.Def.Name}</color>");
            GUI.Label(new Rect(weaponBox.x - 250, weaponBox.yMax - 26, 240, 22), text, UiStyle.TinyRight);
        }

        /// <summary>
        /// 맞은 방향을 내 캐릭터 둘레에 붉은 갈매기표(꺾쇠)로 보여 준다. 꺾쇠 끝이 쏜 쪽을 가리킨다.
        /// (예전에는 네모 두 개였는데, 위에서 내려다보는 화면이라 땅에 떨어진 붉은 조각처럼 보였다.)
        /// </summary>
        void DrawHitDirections(float W, float H)
        {
            for (int i = m_HitFrom.Count - 1; i >= 0; i--)
                if (Time.time - m_HitFrom[i].Value > 1.6f) m_HitFrom.RemoveAt(i);
            var cam = Player.Cam != null ? Player.Cam.Camera : null;
            if (cam == null || m_HitFrom.Count == 0) return;
            Vector3 ps = cam.WorldToScreenPoint(Player.ChestPosition);
            var center = new Vector2(ps.x * W / Screen.width, (Screen.height - ps.y) * H / Screen.height);
            var saved = GUI.matrix;
            var savedColor = GUI.color;
            var tex = HitArrowTex;
            foreach (var h in m_HitFrom)
            {
                Vector3 a = cam.WorldToScreenPoint(h.Key + Vector3.up);
                var ag = new Vector2(a.x * W / Screen.width, (Screen.height - a.y) * H / Screen.height);
                if (a.z < 0f) ag = center - (ag - center);
                Vector2 dir = ag - center;
                if (Player.InFirstPerson)
                {
                    // 1인칭: 화면 가운데 둘레에, 앞은 위 · 뒤는 아래로
                    center = new Vector2(W * 0.5f, H * 0.5f);
                    Vector3 to = h.Key - Player.transform.position;
                    dir = new Vector2(Vector3.Dot(to, Player.Cam.FlatRight), -Vector3.Dot(to, Player.Cam.FlatForward));
                }
                if (dir.sqrMagnitude < 1f) continue;
                dir.Normalize();
                float alpha = 1f - (Time.time - h.Value) / 1.6f;
                var p = center + dir * 90f;
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
                GUIUtility.RotateAroundPivot(ang, p);
                GUI.color = new Color(1f, 0.2f, 0.14f, 0.95f * alpha);
                GUI.DrawTexture(new Rect(p.x - 30, p.y - 15, 60, 30), tex);
                GUI.matrix = saved;
            }
            GUI.color = savedColor;
        }

        static Texture2D s_HitArrow;

        /// <summary>위쪽을 가리키는 꺾쇠 무늬 (흰색, 가장자리가 부드럽고 어두운 테가 있다). 색은 GUI.color 로 입힌다.</summary>
        static Texture2D HitArrowTex
        {
            get
            {
                if (s_HitArrow != null) return s_HitArrow;
                const int Wd = 64, Ht = 32;
                var t = new Texture2D(Wd, Ht, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[Wd * Ht];
                for (int y = 0; y < Ht; y++)
                    for (int x = 0; x < Wd; x++)
                    {
                        // u: -1..1 (좌우), v: 0(아래)..1(위). 꺾쇠 가운데 선은 가운데가 높고 양옆으로 내려간다
                        float u = (x + 0.5f) / Wd * 2f - 1f, v = (y + 0.5f) / Ht;
                        float line = 0.82f - Mathf.Abs(u) * 0.6f;
                        float d = Mathf.Abs(v - line) * Ht;          // 가운데 선까지 거리 (화소)
                        float body = Mathf.Clamp01(5f - d);             // 굵기 약 10화소
                        float rim = Mathf.Clamp01(7.5f - d);            // 바깥 어두운 테
                        float ends = Mathf.Clamp01((1f - Mathf.Abs(u)) * Wd * 0.5f - 1f);
                        float g = Mathf.Lerp(0.15f, 1f, body);
                        byte gb = (byte)(g * 255f);
                        px[y * Wd + x] = new Color32(gb, gb, gb, (byte)(Mathf.Max(body, rim * 0.6f) * ends * 255f));
                    }
                t.SetPixels32(px);
                t.Apply(false, true);
                s_HitArrow = t;
                return t;
            }
        }

        /// <summary>방금 나를 발견한 적 머리 위에 느낌표.</summary>
        void DrawSpotted()
        {
            var cam = Player.Cam != null ? Player.Cam.Camera : null;
            if (cam == null) return;
            foreach (var e in World.Enemies)
            {
                if (e == null || e.IsDead) continue;
                if (EnemyAI.ShowTacticLabels)
                {
                    // 개발용: 적 머리 위에 지금 행동
                    var lp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 2.0f);
                    if (lp.z > 0)
                    {
                        var q = new Vector2(lp.x, Screen.height - lp.y) / UiStyle.Scale;
                        UiStyle.ShadowLabel(new Rect(q.x - 80, q.y - 34, 160, 22), e.TacticLabel, UiStyle.Center, new Color(1f, 0.95f, 0.6f));
                    }
                }
                float age = Time.time - e.SpottedAt;
                if (age > 1.4f) continue;
                if (!Ballistics.ClearLine(Player.EyePosition, e.ChestPosition)) continue;
                var sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 2.15f);
                if (sp.z < 0) continue;
                var p = new Vector2(sp.x, Screen.height - sp.y) / UiStyle.Scale;
                float pop = age < 0.15f ? 1f + (0.15f - age) * 4f : 1f;
                var c = new Color(1f, 0.25f, 0.15f, Mathf.Clamp01((1.4f - age) / 0.4f));
                UiStyle.ShadowLabel(new Rect(p.x - 30 * pop, p.y - 26 * pop, 60 * pop, 52 * pop), "<b>!</b>", UiStyle.CenterLarge, c);
            }
        }

        static string K(GameInput.Action a) => GameInput.KeyName(GameInput.Key(a));

        /// <summary>고른 투척물은 밝게 표시.</summary>
        string ThrowText(int kind, int count)
        {
            string name = PlayerController.ThrowKindNames[kind] + " " + count;
            return Player.ThrowKind == kind ? "<color=#fd6><b>▶" + name + "</b></color>" : "<color=#bbb>" + name + "</color>";
        }

        /// <summary>투척 키를 누르고 있는 동안 고르기 창.</summary>
        void DrawThrowSelect(float W, float H)
        {
            if (Player.GrenadeInHand && !Player.ThrowSelecting)
            {
                var hr = new Rect(W / 2 - 260, H - 250, 520, 60);
                UiStyle.PanelBox(hr);
                GUI.Label(new Rect(hr.x, hr.y + 6, hr.width, 26), $"<b>{PlayerController.ThrowKindNames[Player.ThrowKind]}</b>을(를) 들고 있습니다", UiStyle.Center);
                GUI.Label(new Rect(hr.x, hr.y + 30, hr.width, 24),
                    Player.GrenadeAiming ? "<color=#fd6>조준 중 — 좌클릭으로 정확히 던지기</color>" : $"<color=#aaa>좌클릭 던지기 · 우클릭 누른 채 조준 · {K(GameInput.Action.Throw)} 내려놓기</color>", UiStyle.Center);
            }
            if (!Player.ThrowSelecting) return;
            string[] ids = { "thr_frag", "thr_smoke", "thr_flash" };
            var r = new Rect(W / 2 - 300, H - 300, 600, 110);
            UiStyle.PanelBox(r, "투척물 고르기 — 휠 또는 1 · 2 · 3");
            for (int i = 0; i < 3; i++)
            {
                var c = new Rect(r.x + 20 + i * 190, r.y + 44, 180, 52);
                bool on = Player.ThrowKind == i;
                int n = Profile.Loadout.CountCarried(ids[i]);
                UiStyle.Fill(c, on ? new Color(1f, 0.85f, 0.3f, 0.25f) : new Color(1, 1, 1, 0.05f));
                if (on) UiStyle.Frame(c, UiStyle.Accent, 2);
                GUI.Label(c, $"<b>{i + 1}</b>  {PlayerController.ThrowKindNames[i]}  " + (n > 0 ? $"×{n}" : "<color=#f77>없음</color>"), UiStyle.Center);
            }
        }

        static readonly Color HeadNumber = new Color(1f, 0.85f, 0.3f), ArmorNumber = new Color(0.6f, 0.75f, 1f);

        void AddDamageNumber(ShotHit h)
        {
            float now = Time.time;
            var col = h.Headshot ? HeadNumber : h.Armored ? ArmorNumber : Color.white;
            DamageNumber merge = null;
            int lane = 0;
            if (h.Victim != null)
            {
                foreach (var n in m_Numbers)
                {
                    if (n.Victim != h.Victim || now - n.Last > NumberLife) continue;
                    if (now - n.Last <= MergeWindow) merge = n;
                    lane = Mathf.Max(lane, n.Lane + 1);
                }
            }
            if (merge != null)
            {
                // 연사·산탄은 합친 값 하나로: 머리 명중이 한 번이라도 있으면 노란색
                merge.Total += h.Damage;
                merge.Hits++;
                merge.Last = now;
                if (h.Headshot) merge.Color = HeadNumber;
                else if (merge.Color != HeadNumber && h.Armored) merge.Color = ArmorNumber;
                merge.Text = Mathf.CeilToInt(merge.Total).ToString();
                return;
            }
            m_Numbers.Add(new DamageNumber
            {
                Victim = h.Victim, World = h.Point, Text = Mathf.CeilToInt(h.Damage).ToString(), Color = col,
                Born = now, Last = now, Total = h.Damage, Hits = 1, Lane = lane,
            });
            if (m_Numbers.Count > 40) m_Numbers.RemoveAt(0);
        }

        void DrawDamageNumbers()
        {
            var cam = Player.Cam != null ? Player.Cam.Camera : null;
            if (cam == null) return;
            float now = Time.time;
            for (int i = m_Numbers.Count - 1; i >= 0; i--)
                if (now - m_Numbers[i].Last > NumberLife) m_Numbers.RemoveAt(i);
            // 새 숫자부터 그리며 같은 적의 더 오래된 숫자는 바로 위 숫자보다 한 줄 위에 두어 겹치지 않게 쌓는다
            m_NumberTop.Clear();
            for (int i = m_Numbers.Count - 1; i >= 0; i--)
            {
                var n = m_Numbers[i];
                // 떠오르기는 처음 맞은 때부터(최대 0.6초분), 사라지기는 마지막으로 더해진 때부터
                float rise = Mathf.Min(now - n.Born, 0.6f);
                float fade = now - n.Last;
                var sp = cam.WorldToScreenPoint(n.World + Vector3.up * (0.3f + rise * 0.8f));
                if (sp.z < 0) continue;
                var p = new Vector2(sp.x, Screen.height - sp.y) / UiStyle.Scale;
                if (n.Victim != null)
                {
                    if (m_NumberTop.TryGetValue(n.Victim, out float top)) p.y = Mathf.Min(p.y, top - 26f);
                    m_NumberTop[n.Victim] = p.y;
                }
                p.x += (n.Lane & 1) == 1 ? 14f : 0f;
                var c = n.Color;
                c.a = Mathf.Clamp01(1f - (fade - 0.3f) / (NumberLife - 0.3f));
                UiStyle.ShadowLabel(new Rect(p.x - 45, p.y - 15, 90, 30), n.Text, UiStyle.CenterLarge, c);
            }
        }

        void DrawStance(float W, float H)
        {
            int nades = Profile.Loadout.CountCarried("thr_frag");
            int smokes = Profile.Loadout.CountCarried("thr_smoke");
            int flashes = Profile.Loadout.CountCarried("thr_flash");
            int load = Player.Overloaded ? 2 : Player.CarriedWeight > Player.LightLimit ? 1 : 0;
            long sk = (((((((long)load * 2 + (Player.IsCrouching ? 1 : 0)) * 2 + (Player.FlashlightOn ? 1 : 0)) * 2 + (Player.BipodDeployed ? 1 : 0)) * 4 + Player.ThrowKind) * 1024 + nades) * 1024 + smokes) * 1024 + flashes;
            string text = m_StanceText.Same(sk) ? m_StanceText.Text : m_StanceText.Set(
                (load == 2 ? "<color=#f66>과적</color>   " : load == 1 ? "<color=#fc6>무거움</color>   " : "") +
                (Player.IsCrouching ? "<color=#9cf>웅크림</color>   " : "") +
                (Player.BipodDeployed ? "<color=#9fc>양각대</color>   " : "") +
                (Player.FlashlightOn ? "<color=#ff9>손전등</color>   " : "") +
                ThrowText(0, nades) + " · " + ThrowText(1, smokes) + " · " + ThrowText(2, flashes));
            // 밝은 바닥 위에서도 읽히도록 반투명 띠를 깐다
            var tr = new Rect(W - 380, H - 170, 360, 28);
            UiStyle.Fill(tr, new Color(0.05f, 0.05f, 0.07f, 0.72f));
            UiStyle.Fill(new Rect(tr.x, tr.y, 3, tr.height), new Color(UiStyle.Accent.r, UiStyle.Accent.g, UiStyle.Accent.b, 0.5f));
            GUI.Label(new Rect(tr.x, tr.y + 1, tr.width - 10, 26), text, UiStyle.RightLabel);

            // 달리기 체력
            if (Player.Stamina < PlayerController.MaxStamina - 0.5f)
            {
                var sr = new Rect(W / 2 - 110, H - 46, 220, 8);
                UiStyle.Bar(sr, Player.Stamina / PlayerController.MaxStamina,
                    Player.Exhausted ? UiStyle.Bad : new Color(0.85f, 0.85f, 0.6f), new Color(0, 0, 0, 0.55f));
            }
        }

        /// <summary>지도 배율. 1 은 전체, 휠을 올리면 주인공 둘레를 크게 본다.</summary>
        float m_MapZoom = 1f;

        void DrawMap(float W, float H)
        {
            float size = Mathf.Min(W, H) - 200;
            var r = new Rect(W / 2 - size / 2, H / 2 - size / 2, size, size);
            UiStyle.Fill(new Rect(r.x - 10, r.y - 44, r.width + 20, r.height + 54), new Color(0.05f, 0.06f, 0.07f, 0.92f));
            GUI.Label(new Rect(r.x, r.y - 40, r.width, 30), World.MapName + " 지도  <color=#aaa>(M 닫기 · 휠로 확대)</color>", UiStyle.Label);
            UiStyle.Fill(r, World.Map.Layout == Core.Progress.MapLayout.Snow ? (World.IsNight ? new Color(0.2f, 0.23f, 0.29f) : new Color(0.46f, 0.5f, 0.56f)) : World.IsNight ? new Color(0.1f, 0.12f, 0.16f) : new Color(0.25f, 0.3f, 0.22f));
            // 주인공을 가운데 두되 지도 밖은 비추지 않는다
            float half = RaidWorld.HalfSize, view = half / m_MapZoom;
            var me = Player.transform.position;
            float cx = Mathf.Clamp(me.x, view - half, half - view), cz = Mathf.Clamp(me.z, view - half, half - view);
            var frame = r;
            GUI.BeginGroup(frame);
            r = new Rect(0, 0, frame.width, frame.height);
            Vector2 ToMap(Vector3 p) => new Vector2((p.x - cx + view) / (view * 2) * r.width, (view - p.z + cz) / (view * 2) * r.height);
            bool detail = half < 100f || m_MapZoom > 1.9f;
            void Box(Vector2 a, Vector2 c, Color col, bool edge = false)
            {
                var q = Rect.MinMaxRect(Mathf.Max(a.x, 0f), Mathf.Max(a.y, 0f), Mathf.Min(c.x, r.width), Mathf.Min(c.y, r.height));
                if (q.width <= 0f || q.height <= 0f) return;
                UiStyle.Fill(q, col);
                if (edge) UiStyle.Frame(q, new Color(0, 0, 0, 0.5f));
            }
            // 이름표: 표시 아래에 적되, 지도 가장자리에서 잘리지 않게 안으로 민다
            void Tag(Vector2 at, float below, string text)
            {
                if (at.x < 0f || at.y < 0f || at.x > r.width || at.y > r.height) return;
                float w = UiStyle.Center.CalcSize(new GUIContent(text)).x + 8f;
                float y = at.y + below + 24f > r.height ? at.y - below - 24f : at.y + below;
                GUI.Label(new Rect(Mathf.Clamp(at.x - w / 2, 2f, Mathf.Max(2f, r.width - w - 2f)), y, w, 24), text, UiStyle.Center);
            }
            if (Event.current.type == EventType.Repaint) DrawMapMarks();
            GUI.EndGroup();
            GUI.Label(new Rect(frame.x + 8, frame.y + 4, 40, 24), "북", UiStyle.Label);
            return;

            void DrawMapMarks()
            {
            if (World.Map.Plan != null)
            {
                void Area(Core.Progress.PlanRoad q, Color col)
                {
                    var a = ToMap(new Vector3(q.X0, 0, q.Z1));
                    var c = ToMap(new Vector3(q.X1, 0, q.Z0));
                    Box(a, c, col);
                }
                foreach (var q in World.Map.Plan.Ice) Area(q, new Color(0.3f, 0.45f, 0.56f));
                foreach (var q in World.Map.Plan.Paved) Area(q, new Color(0.3f, 0.31f, 0.31f));
            }
            foreach (var b in World.MapRoads)
            {
                var a = ToMap(new Vector3(b.xMin, 0, b.yMax));
                var c = ToMap(new Vector3(b.xMax, 0, b.yMin));
                Box(a, c, new Color(0.19f, 0.2f, 0.2f));
            }
            if (World.Map.Plan != null)
                foreach (var q in World.Map.Plan.Waters)
                {
                    // 강과 웅덩이는 좁은 띠를 이어 붙인 것이라, 띠 사이에 틈이 보이지 않게 바깥쪽으로 맞춘다
                    var a = ToMap(new Vector3(q.X0, 0, q.Z1));
                    var c = ToMap(new Vector3(q.X1, 0, q.Z0));
                    Box(new Vector2(Mathf.Floor(a.x), Mathf.Floor(a.y)), new Vector2(Mathf.Ceil(c.x), Mathf.Ceil(c.y)), new Color(0.12f, 0.22f, 0.29f));
                }
            if (World.Map.Plan != null)
                foreach (var q in World.Map.Plan.Bridges)
                    Box(ToMap(new Vector3(q.X0, 0, q.Z1)), ToMap(new Vector3(q.X1, 0, q.Z0)), new Color(0.46f, 0.38f, 0.28f));
            // 오솔길은 가까이 볼 때만 점선으로
            if (World.Map.Plan != null && detail)
                foreach (var l in World.Map.Plan.Paths)
                    for (int i = 0; i < l.Count; i += 2)
                    {
                        var p = ToMap(new Vector3(l[i].X, 0, l[i].Z));
                        Box(p - Vector2.one * 1.5f, p + Vector2.one * 1.5f, new Color(0.4f, 0.35f, 0.26f));
                    }
            foreach (var b in World.MapRects)
            {
                var a = ToMap(new Vector3(b.xMin, 0, b.yMax));
                var c = ToMap(new Vector3(b.xMax, 0, b.yMin));
                Box(a, c, new Color(0.5f, 0.48f, 0.44f), true);
            }
            if (World.Map.Plan != null)
                foreach (var l in World.Map.Plan.Labels)
                {
                    if (!detail && !l.Major) continue;   // 전체로 볼 때는 구역 이름만
                    var p = ToMap(new Vector3(l.At.X, 0, l.At.Z));
                    UiStyle.ShadowLabel(new Rect(p.x - 80, p.y - 12, 160, 24), l.Text, UiStyle.Center, Color.white);
                }
            foreach (var e in World.Extractions)
            {
                var p = ToMap(e.transform.position);
                UiStyle.Fill(new Rect(p.x - 8, p.y - 8, 16, 16), !e.Active ? UiStyle.Bad : e.Conditional ? new Color(1f, 0.8f, 0.35f) : UiStyle.Good);
                Tag(p, 8f, e.DisplayName + (!e.Active ? " (폐쇄)" : e.Conditional ? $" ({e.ConditionText})" : ""));
            }
            if (World.Drop != null)
            {
                var dp = ToMap(World.Drop.transform.position);
                UiStyle.Fill(new Rect(dp.x - 7, dp.y - 7, 14, 14), new Color(1f, 0.45f, 0.25f));
                Tag(dp, 7f, World.Drop.Landed ? "보급품" : "보급품 (낙하 중)");
            }
            foreach (var rc in World.Rescues)
            {
                if (rc == null) continue;
                var rp = ToMap(rc.transform.position);
                bool done = rc.Grid.Items.Count == 0;
                UiStyle.Fill(new Rect(rp.x - 6, rp.y - 6, 12, 12), done ? new Color(0.5f, 0.6f, 0.7f) : new Color(0.4f, 0.9f, 1f));
                Tag(rp, 6f, done ? "구조 신호 (회수함)" : "구조 신호: " + rc.DisplayName);
            }
            if (World.Cache != null)
            {
                var cp = ToMap(World.Cache.transform.position);
                UiStyle.Fill(new Rect(cp.x - 6, cp.y - 6, 12, 12), new Color(1f, 0.85f, 0.3f));
                Tag(cp, 6f, World.Cache.Locked ? "보급고 (잠김)" : "보급고");
            }
            var pp = ToMap(Player.transform.position);
            UiStyle.Fill(new Rect(pp.x - 6, pp.y - 6, 12, 12), UiStyle.Accent);
            var f = Player.transform.forward;
            for (int i = 1; i <= 4; i++)
                UiStyle.Fill(new Rect(pp.x + f.x * i * 5 - 2, pp.y - f.z * i * 5 - 2, 4, 4), UiStyle.Accent);
            }
        }

        void DrawCenter(float W, float H)
        {
            if (World.ExtractingAt == null && !string.IsNullOrEmpty(World.BlockedExtract))
            {
                var br = new Rect(W / 2 - 240, H * 0.22f, 480, 46);
                UiStyle.PanelBox(br);
                UiStyle.ShadowLabel(new Rect(br.x, br.y + 8, br.width, 30), World.BlockedExtract, UiStyle.Center, UiStyle.Bad);
            }
            if (World.ExtractingAt != null)
            {
                var r = new Rect(W / 2 - 220, H * 0.22f, 440, 70);
                UiStyle.PanelBox(r);
                float left = RaidWorld.ExtractSeconds * (1f - World.ExtractProgress);
                long lk = (long)System.Math.Round(left * 10f, System.MidpointRounding.AwayFromZero);
                UiStyle.ShadowLabel(new Rect(r.x, r.y + 6, r.width, 30), m_LeftText.Same(lk) ? m_LeftText.Text : m_LeftText.Set($"탈출 중… {left:0.0}초"), UiStyle.CenterLarge, UiStyle.Good);
                UiStyle.Bar(new Rect(r.x + 20, r.y + 46, r.width - 40, 10), World.ExtractProgress, UiStyle.Good, new Color(0, 0, 0, 0.6f));
            }
            if (!m_InventoryOpen && Player.FocusContainer != null && !Player.IsDead)
            {
                var c = Player.FocusContainer;
                bool hasKey = c.Locked && Profile.Loadout.CountCarried(c.RequiredKey) > 0;
                long pk = (long)GameInput.Key(GameInput.Action.Interact) * 8 + (c.Locked ? 4 : 0) + (hasKey ? 2 : 0) + (c.Searched ? 1 : 0);
                string text = m_PromptText.Same(pk, c) ? m_PromptText.Text : m_PromptText.Set(c.Locked
                    ? $"<b>{K(GameInput.Action.Interact)}</b>  {c.DisplayName} " + (hasKey ? "<color=#fd6>열쇠로 열기</color>" : "<color=#f88>(열쇠 필요)</color>")
                    : $"<b>{K(GameInput.Action.Interact)}</b>  {c.DisplayName} {(c.Searched ? "열기" : "뒤지기")}");
                UiStyle.ShadowLabel(new Rect(0, H * 0.62f, W, 30), text, UiStyle.CenterLarge, Color.white);
            }
        }

        /// <summary>
        /// 조준점: 네 개의 짧은 막대가 지금 탄이 퍼지는 넓이(움직임·자세·정조준·부상·연사)만큼 벌어진다.
        /// 맞히면 사선 표시가 뜬다 (보통 흰색, 방어구 하늘색, 머리 금색, 처치 붉은색으로 더 크게).
        /// </summary>
        void DrawCrosshair()
        {
            var eyeCam = Player.Cam;
            bool eye = Player.InFirstPerson;
            if (!eye && eyeCam != null && eyeCam.AimMoving) return; // 시점이 바뀌는 중
            var m = eye ? new Vector2(UiStyle.Width * 0.5f, UiStyle.Height * 0.5f) : UiStyle.MouseRef;
            var gun = Player.ActiveGun;
            float want = 8f;
            var cam = Player.Cam != null ? Player.Cam.Camera : null;
            if (gun != null && cam != null)
            {
                float deg = gun.Stats.Spread * gun.Stats.PelletSpreadH * Player.CurrentSpreadMul;
                Vector3 origin = Player.transform.position + Vector3.up * PlayerController.GunHeight;
                float dist = Mathf.Clamp(Vector3.Distance(origin, Player.AimPoint), 2f, 80f);
                float r = Mathf.Tan(Mathf.Min(deg, 30f) * Mathf.Deg2Rad) * dist;
                var p0 = cam.WorldToScreenPoint(Player.AimPoint);
                var p1 = cam.WorldToScreenPoint(Player.AimPoint + cam.transform.right * r);
                if (p0.z > 0f && p1.z > 0f) want = Mathf.Abs(p1.x - p0.x) / UiStyle.Scale;
            }
            want = Mathf.Clamp(want, 4f, 140f);
            m_CrossGap = Mathf.Lerp(m_CrossGap, want, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 20f));
            float since = Time.time - m_HitMarkerBorn;
            float pulse = since < 0.12f ? (1f - since / 0.12f) : 0f;
            float gap = m_CrossGap + pulse * 5f;

            var c = Player.IsAiming ? new Color(1f, 0.9f, 0.6f, 0.95f) : new Color(1f, 1f, 1f, 0.9f);
            var sh = new Color(0f, 0f, 0f, 0.45f);
            const float L = 8f;
            if (eye) DrawReticle(m, gap);
            else {
            Tick(new Rect(m.x - 1, m.y - gap - L, 2, L), c, sh);
            Tick(new Rect(m.x - 1, m.y + gap, 2, L), c, sh);
            Tick(new Rect(m.x - gap - L, m.y - 1, L, 2), c, sh);
            Tick(new Rect(m.x + gap, m.y - 1, L, 2), c, sh);
            UiStyle.Fill(new Rect(m.x - 1.5f, m.y - 1.5f, 3, 3), UiStyle.Accent);
            }

            if (Time.time < m_HitMarkerUntil)
            {
                var hc = m_HitMarkerKill ? UiStyle.Bad : m_HitMarkerHead ? new Color(1f, 0.82f, 0.3f) : m_HitMarkerArmor ? new Color(0.6f, 0.8f, 1f) : Color.white;
                float fade = Mathf.Clamp01((m_HitMarkerUntil - Time.time) / 0.12f);
                hc.a *= fade;
                float inner = 6f + pulse * 3f;
                float len = m_HitMarkerKill ? 12f : m_HitMarkerHead ? 9f : 6f;
                float th = m_HitMarkerKill ? 3f : 2f;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i % 2 == 0) ? -1 : 1, sy = i < 2 ? -1 : 1;
                    for (float d = 0f; d <= len; d += 1.25f)
                    {
                        float x = m.x + sx * (inner + d) * 0.7071f, y = m.y + sy * (inner + d) * 0.7071f;
                        UiStyle.Fill(new Rect(x - th * 0.5f + 1f, y - th * 0.5f + 1f, th, th), new Color(0f, 0f, 0f, 0.4f * fade));
                        UiStyle.Fill(new Rect(x - th * 0.5f, y - th * 0.5f, th, th), hc);
                    }
                }
                if (m_HitMarkerKill && since < 0.3f)
                {
                    // 처치: 바깥으로 퍼지는 네모 테
                    float rr = 14f + since * 90f;
                    var rc = new Color(1f, 0.45f, 0.45f, 0.6f * (1f - since / 0.3f));
                    UiStyle.Fill(new Rect(m.x - rr, m.y - rr, rr * 2f, 1.5f), rc);
                    UiStyle.Fill(new Rect(m.x - rr, m.y + rr, rr * 2f, 1.5f), rc);
                    UiStyle.Fill(new Rect(m.x - rr, m.y - rr, 1.5f, rr * 2f), rc);
                    UiStyle.Fill(new Rect(m.x + rr, m.y - rr, 1.5f, rr * 2f + 1.5f), rc);
                }
            }
            if (gun != null && gun.IsReloading)
                GUI.Label(new Rect(m.x + 16, m.y + 10, 120, 22), "재장전", UiStyle.Tiny);
        }

        static void Tick(Rect r, Color c, Color shadow)
        {
            UiStyle.Fill(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), shadow);
            UiStyle.Fill(r, c);
        }

        void DrawHelp(float W)
        {
            var r = new Rect(W / 2 - 380, 16, 760, 196);
            UiStyle.PanelBox(r);
            GUI.Label(new Rect(r.x + 16, r.y + 8, r.width - 32, r.height - 12),
                $"<b>WASD</b> 이동 · <b>{K(GameInput.Action.Sprint)}</b> 달리기 · <b>{K(GameInput.Action.Walk)}</b> 조용히 걷기 · <b>마우스</b> 조준 · <b>좌클릭</b> 사격 · <b>우클릭</b> 정조준 · <b>{K(GameInput.Action.Reload)}</b> 재장전\n" +
                $"<b>{K(GameInput.Action.RotateLeft)}/{K(GameInput.Action.RotateRight)}</b> 카메라 회전 · <b>휠</b> 확대(끝까지 당기면 근접) · <b>가운데 버튼 끌기</b> 자유 회전 · <b>{K(GameInput.Action.CenterCamera)}</b> 되돌리기\n" +
                $"<b>{K(GameInput.Action.Interact)}</b> 상자 뒤지기 · <b>{K(GameInput.Action.Inventory)}</b> 가방 · <b>{K(GameInput.Action.Slot1)}~{K(GameInput.Action.Slot3)}</b> 무기 교체 · <b>{K(GameInput.Action.Melee)}</b> 근접 공격 · <b>{K(GameInput.Action.UseBleed)}</b> 지혈 <b>{K(GameInput.Action.UseSplint)}</b> 부목 <b>{K(GameInput.Action.UseMedkit)}</b> 구급상자 <b>{K(GameInput.Action.UsePainkiller)}</b> 진통제 <b>{K(GameInput.Action.UseSurgery)}</b> 수술 <b>{K(GameInput.Action.UseFood)}</b> 먹고 마시기 · <b>{K(GameInput.Action.CycleAmmo)}</b> 탄 종류\n" +
                $"<b>{K(GameInput.Action.Crouch)}</b> 웅크리기 · <b>{K(GameInput.Action.Throw)}</b> 투척물 들기 → <b>좌클릭</b> 던지기, <b>우클릭</b> 누른 채 조준 (누른 채 휠/1·2·3으로 종류 고르기) · <b>{K(GameInput.Action.Flashlight)}</b> 손전등 · <b>{K(GameInput.Action.Underbarrel)}</b> 부착 무기 · <b>{K(GameInput.Action.Map)}</b> 지도 · <b>Esc</b> 일시 정지(설정에서 키 변경)\n" +
                "녹색 깃발의 탈출 지점에 7초 머물면 탈출합니다. 죽으면 가져온 장비를 모두 잃습니다.",
                UiStyle.Small);
        }

        void DrawInventory(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.45f));
            m_Inv.BeginFrame();
            var lo = Profile.Loadout;
            float C = InventoryUI.Cell;

            var left = new Rect(40, 60, 560, H - 120);
            UiStyle.PanelBox(left, "내 장비");
            GUI.Label(new Rect(left.x + 100, left.y + 4, left.width - 112, 28),
                "<color=#aab>Tab 닫기 · Ctrl+클릭 빠른 이동 · 끄는 중 R 회전 · 우클릭 메뉴</color>", UiStyle.TinyRight);
            float x = left.x + 20, y = left.y + 50;
            LoadoutPanel.Draw(m_Inv, lo, x, y, true, Skills.ExtraCarry(Profile));

            if (m_Looting != null && m_Looting.Grid != null)
            {
                var g = m_Looting.Grid;
                var right = new Rect(W - 40 - Mathf.Max(420, g.Width * C + 60), 60, Mathf.Max(420, g.Width * C + 60), g.Height * C + 130);
                UiStyle.PanelBox(right, m_Looting.DisplayName);
                m_Inv.DrawGrid(g, new Vector2(right.x + 30, right.y + 70), "");
                if (Sfx.Button(new Rect(right.x + 30, right.yMax - 46, 180, 34), "모두 가져가기", UiStyle.Button)) TakeAll();
                if (m_Looting.Unrevealed.Count > 0)
                    GUI.Label(new Rect(right.x + 220, right.yMax - 44, right.width - 240, 30), $"<color=#aab>뒤지는 중… 남은 물건 {m_Looting.Unrevealed.Count}개</color>", UiStyle.Small);
            }
            else
            {
                var hint = new Rect(W - 460, 60, 420, 64);
                UiStyle.PanelBox(hint);
                GUI.Label(new Rect(hint.x + 16, hint.y + 10, hint.width - 32, hint.height - 16),
                    $"<color=#aab>상자나 쓰러진 적 앞에서 <b>{K(GameInput.Action.Interact)}</b>를 누르면 이곳에 내용물이 보입니다.</color>", UiStyle.Small);
            }
            m_Inv.EndFrame();
        }

        void TakeAll()
        {
            if (m_Looting == null) return;
            var items = new List<ItemInstance>(m_Looting.Grid.Items);
            int moved = 0;
            int hidden = 0;
            foreach (var it in items)
            {
                if (m_Looting.HiddenState(it) >= 0f) { hidden++; continue; }
                if (QuickMove(it, m_Looting.Grid)) moved++;
            }
            if (moved + hidden < items.Count) Notice.Show("가방이 가득 찼습니다", UiStyle.Warn);
            Sfx.Play2D(Sfx.Pickup, 0.6f);
        }

        void DrawPause(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 220, H / 2 - 170, 440, 340);
            UiStyle.PanelBox(r, "일시 정지");
            if (Sfx.Button(new Rect(r.x + 40, r.y + 70, r.width - 80, 56), "계속하기", UiStyle.BigButton)) SetPaused(false);
            if (Sfx.Button(new Rect(r.x + 40, r.y + 140, r.width - 80, 48), "조작법 보기", UiStyle.Button))
            {
                m_ShowHelp = true;
                m_HelpUntil = Time.unscaledTime + 20f;
                SetPaused(false);
            }
            if (Sfx.Button(new Rect(r.xMax - 40 - 100, r.y + 8, 100, 26), "설정", UiStyle.Button)) m_SettingsOpen = true;
            if (Sfx.Button(new Rect(r.x + 40, r.y + 200, r.width - 80, 48), "작전 포기 (장비를 잃습니다)", UiStyle.Button))
            {
                SetPaused(false);
                World.Abandon();
            }
            GUI.Label(new Rect(r.x + 40, r.y + 262, r.width - 80, 60), "혼자 할 때만 시간이 멈춥니다.", UiStyle.Small);
        }
    }
}
