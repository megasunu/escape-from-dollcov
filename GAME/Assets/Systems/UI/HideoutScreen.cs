using System.Collections.Generic;
using Dollcov.Core.Appearance;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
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
            Quests,
            Stations,
            Companions,
            Dwelling,
            Looks,
            Records,
        }

        public GameFlow Flow;
        public Transform PreviewRoot;
        /// <summary>개발용: 기록 탭의 쪽지 기록장을 편다.</summary>
        public void OpenJournal() { m_Tab = Tab.Records; m_Journal.Open = true; }

        /// <summary>제목 화면이 떠 있는 동안 화면 표시를 숨긴다.</summary>
        public bool HideUi;

        readonly InventoryUI m_Inv = new InventoryUI();
        Tab m_Tab = Tab.Stash;
        int m_StashRow;
        Vector2 m_TraderScroll;
        RaidOutcome? m_Result;
        bool m_ConfirmReset;
        bool m_ConfirmNoWeapon;
        bool m_ChoosingMap;
        Vector2 m_QuestScroll;
        readonly NoteJournal m_Journal = new NoteJournal();
        Vector2 m_StationScroll;
        Vector2 m_CompanionScroll;
        Vector2 m_RoomScroll;
        string m_SelectedRoom = "g_hall";
        /// <summary>방금 들은 동료 대화 사건.</summary>
        string[] m_PairShown;
        /// <summary>동료 탭에서 3차원으로 세워 보는 동료 (없으면 내 인형).</summary>
        string m_ViewCompanion;
        /// <summary>사진 찍기: 화면을 가리는 창을 잠깐 숨기고 찍는다.</summary>
        int m_PhotoStep;
        /// <summary>동료별로 마지막에 들은 말.</summary>
        readonly Dictionary<string, string> m_CompanionLine = new Dictionary<string, string>();
        MapDefinition m_SelectedMap;

        DollVisual m_Preview;
        SkeletonView m_Skeleton;
        Transform m_PreviewHolder;
        PreviewKey m_PreviewKey;

        /// <summary>미리보기 인형을 다시 만들어야 하는지 가리는 값들.</summary>
        struct PreviewKey : System.IEquatable<PreviewKey>
        {
            public long Body;
            public int Outfit, BodyVer, LookVer, WearRev, WearVer;
            public object Wear;
            public bool Bare, NoGloves, Pieces;
            public string Mate;
            public bool Equals(PreviewKey o) => Body == o.Body && Outfit == o.Outfit && ReferenceEquals(Wear, o.Wear) && WearRev == o.WearRev && WearVer == o.WearVer
                && NoGloves == o.NoGloves && Pieces == o.Pieces && Bare == o.Bare && Mate == o.Mate && BodyVer == o.BodyVer && LookVer == o.LookVer;
        }
        int m_ShownLook = -1;
        BodyEditor m_BodyEd;
        Camera m_Cam;
        Vector3 m_CamBasePos;
        Quaternion m_CamBaseRot;
        float m_CamBaseFov;
        bool m_AsOperator;
        int m_TraderIndex;
        Rebuy.PlanResult m_RebuyPlan;
        float m_RebuyPlanAt;
        ItemInstance m_ShownWeapon, m_ShownBag;
        Dollcov.Core.Appearance.Outfit m_MateWear;
        string m_MateWearId;
        float m_PreviewYaw = 0f;
        bool m_DraggingPreview;
        float m_LastPreviewDrag = -10f;

        PlayerProfile P => Flow.Profile;

        void Start()
        {
            m_Inv.QuickMove = QuickMove;
            m_Inv.ContextMenu = BuildMenu;
            m_Inv.PlaceAnywhere = it => P.Stash.TryAdd(it);
            m_Inv.ExtraInfo = it =>
            {
                var b = Flow.BestBuyer(it);
                return "<color=#9c9>판매가 " + UiStyle.Money((int)(b.SellPriceOf(it) * HideoutLogic.SellMultiplier(P))) + " (" + b.Name + ")</color>";
            };
            Cursor.visible = true;
            m_BodyEd = new BodyEditor(() => P, Flow.SaveNow, () => m_ConfirmReset = true);
            m_Cam = Camera.main;
            if (m_Cam != null)
            {
                m_CamBasePos = m_Cam.transform.position;
                m_CamBaseRot = m_Cam.transform.rotation;
                m_CamBaseFov = m_Cam.fieldOfView;
            }
        }

        void OnDestroy()
        {
            if (m_PreviewHolder != null) Destroy(m_PreviewHolder.gameObject);
            m_BodyEd?.SaveIfDirty();
        }

        public void ShowResult(RaidOutcome o) => m_Result = o;

        // ── 걸어 다니는 은신처에서 돌아올 때 ──

        /// <summary>시설 탭에서 이 시설이 보이도록 연다.</summary>
        StationType? m_FocusStation;
        float m_FocusUntil;

        void CloseOverlays()
        {
            m_Result = null;
            m_ChoosingMap = false;
            m_ConfirmNoWeapon = false;
            m_ConfirmReset = false;
        }

        public void OpenCompanion(string id)
        {
            CloseOverlays();
            m_Tab = Tab.Companions;
            m_ViewCompanion = id;
            m_PreviewYaw = 0f;
        }

        public void OpenStation(StationType t)
        {
            CloseOverlays();
            m_Tab = Tab.Stations;
            m_ViewCompanion = null;
            m_FocusStation = t;
            m_FocusUntil = Time.unscaledTime + 4f;
            // 시설 탭과 같은 높이 계산으로 그 시설 줄까지 내린다
            float y = 0;
            foreach (var st in HideoutDatabase.Stations)
            {
                if (st.Type == t) break;
                y += StationRowH;
                foreach (var rc in HideoutDatabase.Recipes) if (rc.Station == st.Type) y += RecipeRowH;
                if (st.Type == StationType.Study) y += 40 + RelicLogic.TotalRelics() * RelicRowH;
            }
            m_StationScroll = new Vector2(0, y);
        }

        public void OpenRoom(string roomId)
        {
            CloseOverlays();
            m_Tab = Tab.Dwelling;
            m_ViewCompanion = null;
            m_SelectedRoom = roomId;
            float y = 0;
            for (int f = 0; f < DwellingLogic.FloorNames.Length; f++)
            {
                bool found = false;
                y += 30;
                foreach (var room in DwellingDatabase.Rooms)
                {
                    if ((int)room.Floor != f) continue;
                    if (room.Id == roomId) { found = true; break; }
                    y += 50;
                }
                if (found) break;
            }
            m_RoomScroll = new Vector2(0, Mathf.Max(0, y - 60));
        }

        void Update()
        {
            m_Inv.Loadout = P.Loadout;
            if (m_Tab != Tab.Companions) m_ViewCompanion = null;
            UpdatePhoto();
            UpdatePreview();
            m_BodyEd.Tick();
            if (m_Tab != Tab.Looks) m_BodyEd.SaveIfDirty();
            UpdateCamera();
        }

        static Vector3 SkelPoint(string a, string b, float t)
        {
            var A = Dollcov.Core.Anatomy.HumanSkeleton.Get(a); var B = Dollcov.Core.Anatomy.HumanSkeleton.Get(b);
            if (A == null || B == null) return new Vector3(0, 0.8f, 0);
            var pa = new Vector3(A.Center.X, A.Center.Y, A.Center.Z); var pb = new Vector3(B.Center.X, B.Center.Y, B.Center.Z);
            return Vector3.Lerp(pa, pb, t);
        }

        /// <summary>외형 탭에서는 보기(전신·얼굴·손)에 맞춰 카메라를 옮긴다.</summary>
        void UpdateCamera()
        {
            if (m_Cam == null || m_Preview == null) return;
            Vector3 pos = m_CamBasePos;
            Quaternion rot = m_CamBaseRot;
            float fov = m_CamBaseFov;
            bool looks = m_Tab == Tab.Looks && !HideUi && !m_Result.HasValue;
            if (looks && m_Skeleton != null && m_BodyEd.SkelFocus != BodyEditor.SkelView.Full && m_BodyEd.SkelFocus != BodyEditor.SkelView.Side)
            {
                // 뼈대 가까이 보기: 오른쪽 몸 기준
                Vector3 local; float dist;
                switch (m_BodyEd.SkelFocus)
                {
                    case BodyEditor.SkelView.Head: local = SkelPoint("frontal", "temporal_r", 0.5f) + new Vector3(0, -0.03f, 0); dist = 0.75f; fov = 28f; break;
                    case BodyEditor.SkelView.Hand: local = SkelPoint("capitate_r", "metacarpal3_r", 1f) + new Vector3(0, -0.03f, 0); dist = 0.4f; fov = 28f; break;
                    case BodyEditor.SkelView.Foot: local = SkelPoint("talus_r", "metatarsal2_r", 0.6f); dist = 0.45f; fov = 28f; break;
                    default: local = SkelPoint("sacrum", "hipbone_r", 0.5f) + new Vector3(0, -0.04f, 0); dist = 0.85f; fov = 28f; break;
                }
                var target = PreviewRoot.TransformPoint(local);
                var dir = m_BodyEd.SkelFocus == BodyEditor.SkelView.Hand ? (PreviewRoot.forward + PreviewRoot.right * 0.9f).normalized
                        : m_BodyEd.SkelFocus == BodyEditor.SkelView.Foot ? (PreviewRoot.forward * 0.8f + PreviewRoot.right * 0.6f + Vector3.up * 0.5f).normalized
                        : PreviewRoot.forward;
                pos = target + dir * dist;
                rot = Quaternion.LookRotation(target - pos);
            }
            else if (looks && m_Skeleton == null && m_BodyEd.Focus != BodyEditor.View.Full)
            {
                Vector3 target;
                float dist;
                if (m_BodyEd.Focus == BodyEditor.View.Face) { target = m_Preview.Head.position + new Vector3(0, -0.01f, 0); dist = 0.95f; fov = 26f; }
                else { target = (m_Preview.HandLeft.position + m_Preview.HandRight.position) * 0.5f + new Vector3(0, 0.05f, 0.02f); dist = 0.9f; fov = 26f; }
                var fwd = PreviewRoot != null ? PreviewRoot.forward : Vector3.forward;
                pos = target + fwd * dist + Vector3.up * 0.02f;
                rot = Quaternion.LookRotation(target - pos);
            }
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f);
            m_Cam.transform.position = Vector3.Lerp(m_Cam.transform.position, pos, k);
            m_Cam.transform.rotation = Quaternion.Slerp(m_Cam.transform.rotation, rot, k);
            m_Cam.fieldOfView = Mathf.Lerp(m_Cam.fieldOfView, fov, k);
        }

        void UpdatePreview()
        {
            if (PreviewRoot == null) return;
            bool looks = m_Tab == Tab.Looks;
            bool bare = looks && m_BodyEd.Bare;
            var mate = m_ViewCompanion != null ? CompanionDatabase.Get(m_ViewCompanion) : null;
            var body = mate != null ? CompanionLogic.LookOf(mate) : P.Body;
            int outfit = mate != null ? mate.Outfit : P.OutfitColorIndex;
            if (mate != null && m_MateWearId != mate.Id) { m_MateWearId = mate.Id; m_MateWear = mate.WearSet(); }
            var wear = mate != null ? m_MateWear : P.Wear;
            // 손톱 꾸미기 중에는 장갑을 벗겨 손톱이 보이게 한다
            bool noGloves = looks && m_BodyEd.ShowHands && wear != null && wear.Has(Dollcov.Core.Appearance.OutfitSlot.Hands);
            // 매 프레임 저장 글을 만들어 비교하지 않고, 같은 글이면 같은 지문으로 본다
            var key = new PreviewKey
            {
                Body = body.Fingerprint(), Outfit = outfit, Bare = bare, Mate = mate?.Id,
                Wear = wear, WearRev = wear?.Revision ?? 0, WearVer = Dollcov.Core.Appearance.OutfitDatabase.Version, NoGloves = noGloves, Pieces = looks && m_BodyEd.Anatomy,
                BodyVer = BodyDatabase.Version, LookVer = LookDatabase.Version,
            };
            if (m_Preview == null || !m_PreviewKey.Equals(key))
            {
                if (m_PreviewHolder != null) Destroy(m_PreviewHolder.gameObject);
                m_PreviewHolder = new GameObject("미리보기").transform;
                m_PreviewHolder.SetParent(PreviewRoot, false);
                m_PreviewHolder.localRotation = Quaternion.Euler(0, m_PreviewYaw, 0);
                var shown = wear;
                if (noGloves) { shown = wear.Clone(); shown.Set(Dollcov.Core.Appearance.OutfitSlot.Hands, null); }
                var costume = DollVisual.PlayerPalette(outfit, shown);
                costume.Bare = bare;
                m_Preview = DollVisual.Build(m_PreviewHolder, null, body, costume, true, key.Pieces);
                foreach (var hb in m_Preview.Hitboxes) hb.GetComponent<Collider>().enabled = false;
                m_PreviewKey = key;
                m_ShownWeapon = m_ShownBag = null;
                m_ShownLook = -1;
                m_Preview.SetWeapon(null);
                m_Preview.SetMelee(null);
                if (mate != null) m_Preview.Smile(3f); // 마주 서면 웃으며 맞는다
            }
            // 외형 탭에서는 장비를 내려놓아 몸이 잘 보이게 한다
            var lo = P.Loadout;
            bool plain = looks || mate != null;
            // 미리 보기 인형이 드는 무기: 1·2번 칸의 총을 먼저, 총이 없으면 처음 차 있는 무기 칸 (근접 무기도)
            ItemInstance weapon = null;
            if (!plain)
            {
                foreach (var ws in EquipSlots.Weapons) if (lo.Get(ws)?.Def.Weapon != null) { weapon = lo.Get(ws); break; }
                if (weapon == null) weapon = lo.Get(lo.FirstWeaponSlot());
            }
            int look = (weapon?.AttachVersion ?? 0) + (looks ? 100000 : 0);
            if (weapon != m_ShownWeapon || look != m_ShownLook)
            {
                m_ShownWeapon = weapon; m_ShownLook = look;
                m_Preview.SetWeapon(weapon?.Def.Weapon != null ? weapon.Def : null, weapon);
                m_Preview.SetMelee(weapon?.Def.Melee != null ? weapon.Def : null);
            }
            // 방어구는 겉모습이 없다 (겉모습은 의상이 정한다)
            var bag = plain ? null : lo.Get(EquipSlot.Backpack);
            if (bag != m_ShownBag || (bag == null && plain)) { m_ShownBag = bag; m_Preview.SetBackpack(bag != null, bag?.Def); }
            m_Preview.ShowHands(looks && m_BodyEd.ShowHands);
            m_Preview.ShowAnatomy(looks && m_BodyEd.Anatomy);
            // 뼈대 보기: 인형을 숨기고 뼈대 206개를 보여 준다
            bool skel = looks && m_BodyEd.Skeleton;
            if (skel && m_Skeleton == null)
            {
                m_Skeleton = SkeletonView.Build(m_PreviewHolder);
                m_BodyEd.SkeletonBones = m_Skeleton.BoneCount;
                m_BodyEd.SkeletonJoints = m_Skeleton.JointCount;
                m_BodyEd.SkeletonTriangles = m_Skeleton.Triangles;
                m_BodyEd.SkeletonLikeness = m_Skeleton.Likeness;
                m_BodyEd.SkeletonReal = m_Skeleton.RealBones;
            }
            if (m_Skeleton != null)
            {
                m_Skeleton.Animate = m_BodyEd.SkelFocus == BodyEditor.SkelView.Full;
                m_Skeleton.SetLayer(m_BodyEd.Layer);
                if (m_BodyEd.Layer == SkeletonView.Layer.Skin) m_Skeleton.SetHair(body);
                m_BodyEd.MuscleCount = m_Skeleton.MuscleCount;
                m_BodyEd.MuscleTriangles = m_Skeleton.MuscleTriangles;
                m_BodyEd.SkinTriangles = m_Skeleton.SkinTriangles;
                m_BodyEd.HairCredit = HairLibrary.Credit(P.Body.Shape(Dollcov.Core.Appearance.BodyRegions.HairBack));
            }
            if (!skel && m_Skeleton != null) { Destroy(m_Skeleton.gameObject); m_Skeleton = null; }
            if (m_Preview.gameObject.activeSelf == skel) m_Preview.gameObject.SetActive(!skel);

            // 평소엔 카메라 쪽을 보며 살짝 몸을 흔들고, 끌어서 돌린 뒤 3초가 지나면 천천히 정면으로 돌아온다
            // 얼굴·손 보기에서는 흔들지 않고 정면을 본다
            if (m_DraggingPreview) m_LastPreviewDrag = Time.unscaledTime;
            else if (Time.unscaledTime - m_LastPreviewDrag > 3f)
            {
                float sway = looks && m_Skeleton != null && m_BodyEd.SkelFocus == BodyEditor.SkelView.Side ? 90f
                    : looks && m_Skeleton != null && m_BodyEd.SkelFocus != BodyEditor.SkelView.Full ? 0f
                    : looks && m_Skeleton == null && m_BodyEd.Focus != BodyEditor.View.Full ? 0f : Mathf.Sin(Time.unscaledTime * 0.5f) * 18f;
                m_PreviewYaw = Mathf.LerpAngle(m_PreviewYaw, sway, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 1.5f));
            }
            m_PreviewHolder.localRotation = Quaternion.Euler(0, m_PreviewYaw, 0);

            // 가운데를 판이 덮는 탭에서는 인형을 감춘다 (판이 조금 비쳐 글 뒤로 인형이 보였다). 화면 표시를 모두 숨겼을 때(제목 화면, 사진)는 보인다
            bool covered = !HideUi && m_Tab != Tab.Stash && !looks && mate == null;
            if (m_PreviewHolder.gameObject.activeSelf == covered) m_PreviewHolder.gameObject.SetActive(!covered);
        }

        // ── 옮기기 규칙 ─────────────────────────

        bool QuickMove(ItemInstance it, GridInventory from)
        {
            var lo = P.Loadout;
            if (from == P.Stash)
            {
                // 빈 칸에 맞춰 장착 (근접 무기는 3번 칸 먼저, 그 밖의 무기는 1·2번 칸)
                var free = lo.FreeSlotFor(it.Def);
                if (free.HasValue) { lo.Equip(free.Value, it); return true; }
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
            // 창고 물건은 동료에게 선물할 수 있다 (출격 한 번에 한 번)
            if (it.Owner == P.Stash && it.Contents == null)
                foreach (var c in CompanionDatabase.All)
                {
                    var cs = CompanionLogic.IsJoined(P, c.Id) ? CompanionLogic.StateOf(P, c.Id) : null;
                    if (cs == null || cs.GiftRaid == P.Stats.Raids) continue;
                    var comp = c;
                    list.Add(new MenuEntry("선물: " + c.Name + (CompanionLogic.Likes(c, it.Def.Id) ? " ♥" : ""), () =>
                    {
                        var res = CompanionLogic.Gift(P, comp, it, out int gained);
                        if (res == CompanionLogic.Result.Ok) { Notice.Show($"{comp.Name}에게 선물 — 신뢰도 +{gained}", UiStyle.Good); Flow.SaveNow(); }
                    }));
                }
            if (!slot.HasValue)
            {
                foreach (var s in EquipSlots.DisplayOrder)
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
            if (it.Def.Weapon != null)
            {
                foreach (var ad in AmmoLogic.FittingAmmo(it.Def))
                {
                    if (P.Stash.CountOf(ad.Id) + P.Loadout.CountCarried(ad.Id) <= 0) continue;
                    bool same = ad.Id == AmmoLogic.LoadedId(it);
                    if (same && it.LoadedAmmo >= it.Weapon.MagazineSize) continue;
                    string id = ad.Id;
                    list.Add(new MenuEntry(ad.ShortName + (same ? " 채우기" : " 바꿔 넣기"), () => Load(it, id)));
                }
            }
            InventoryUI.AddDetachEntries(list, it, x => P.Stash.TryAdd(x) || P.Loadout.TryAddCarried(x));
            if (Insurance.CanInsure(it))
            {
                int cost = Insurance.CostOf(it);
                list.Add(new MenuEntry("보험 들기 " + cost.ToString("N0"), () =>
                {
                    if (Insurance.Insure(P, it)) { Notice.Show(it.Def.Name + " 보험 가입 — 잃어도 60% 확률로 돌아옵니다", UiStyle.Good); Flow.SaveNow(); }
                    else { Notice.Show("돈이 부족합니다", UiStyle.Bad); Sfx.Play2D(Sfx.Error); }
                }));
            }
            if (Repair.CanRepair(it))
            {
                int rc = Repair.CostOf(it);
                list.Add(new MenuEntry("수리 " + rc.ToString("N0"), () =>
                {
                    if (Repair.Fix(P, it)) { Notice.Show(it.Def.Name + " 수리 완료", UiStyle.Good); Flow.SaveNow(); }
                    else { Notice.Show("돈이 부족합니다", UiStyle.Bad); Sfx.Play2D(Sfx.Error); }
                }));
            }
            var buyer = Flow.BestBuyer(it);
            int price = (int)(buyer.SellPriceOf(it) * HideoutLogic.SellMultiplier(P));
            string label = it.Contents != null && it.Contents.Items.Count > 0 ? "판매 (내용물 포함) " : "판매 ";
            list.Add(new MenuEntry(label + price.ToString("N0"), () =>
            {
                int got = buyer.Sell(P, it);
                Notice.Show(it.Def.Name + " 판매 +" + got.ToString("N0") + " — " + buyer.Name, UiStyle.Good);
                Sfx.Play2D(Sfx.Sell);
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
            if (!AmmoLogic.UnloadInto(gun, P.Stash.TryAdd)) Notice.Show("창고 자리가 부족합니다", UiStyle.Warn);
        }

        void Load(ItemInstance gun, string ammoId)
        {
            if (ammoId != AmmoLogic.LoadedId(gun) && gun.LoadedAmmo > 0)
            {
                if (!AmmoLogic.UnloadInto(gun, x => P.Stash.TryAdd(x) || P.Loadout.TryAddCarried(x))) { Notice.Show("창고 자리가 부족합니다", UiStyle.Warn); return; }
            }
            AmmoLogic.SwapOut(gun, ammoId);
            int need = gun.Weapon.MagazineSize - gun.LoadedAmmo;
            int got = P.Stash.Consume(ammoId, need);
            if (got < need) got += P.Loadout.ConsumeCarried(ammoId, need - got);
            gun.LoadedAmmo += got;
            if (got == 0) Notice.Show("맞는 탄이 없습니다", UiStyle.Warn);
        }

        static string SlotName(EquipSlot s) => LoadoutPanel.SlotName(s);

        // ── 그리기 ──────────────────────────────

        void OnGUI()
        {
            if (HideUi) return;
            UiStyle.Begin();
            float W = UiStyle.Width, H = UiStyle.Height;

            if (m_Result.HasValue)
            {
                DrawResult(W, H);
                return;
            }

            // 앞에 창이 떠 있으면 누르기·끌기·휠은 그 창만 받는다
            // (아래 화면을 먼저 그리므로, 그대로 두면 창 뒤에 깔린 물건이나 단추가 먼저 눌린다)
            var ev = Event.current;
            bool overlay = m_ChoosingMap || m_ConfirmNoWeapon || m_ConfirmReset;
            if (overlay && ev.type != EventType.Repaint && ev.type != EventType.Layout)
            {
                DrawOverlays(W, H);
                if (ev.isMouse || ev.type == EventType.ScrollWheel) ev.Use();
                return;
            }

            m_Inv.BeginFrame();
            DrawTopBar(W);
            if (m_Tab != Tab.Looks) DrawLoadout(H);

            switch (m_Tab)
            {
                case Tab.Stash: DrawCharacterInfo(W, H); break;
                case Tab.Trader: DrawTrader(W, H); break;
                case Tab.Quests: DrawQuests(W, H); break;
                case Tab.Stations: DrawStations(W, H); break;
                case Tab.Companions: DrawCompanions(W, H); break;
                case Tab.Dwelling: DrawDwelling(W, H); break;
                case Tab.Looks: DrawLooks(W, H); break;
                case Tab.Records: DrawRecords(W, H); break;
            }
            // 외형 탭에서는 창고 대신 외형 창을 오른쪽에 두어 캐릭터가 가려지지 않게 한다
            if (m_Tab != Tab.Looks) DrawStash(W, H);
            HandlePreviewDrag(W, H);
            if (!overlay) DrawGuide(W, H);
            Notice.Draw(W, H - 140);
            m_Inv.EndFrame();
            DrawOverlays(W, H);
        }

        /// <summary>화면 앞에 뜨는 창들 (지역 고르기, 무기 없이 출격, 처음부터 다시).</summary>
        void DrawOverlays(float W, float H)
        {
            if (m_ChoosingMap) DrawMapChoice(W, H);
            if (m_ConfirmNoWeapon) DrawConfirmNoWeapon(W, H);
            if (m_ConfirmReset) DrawConfirmReset(W, H);
            else if (m_ChoosingMap) DrawGuide(W, H);
        }

        /// <summary>
        /// 길잡이 한 줄. 창고 탭에서는 이름 띠 아래, 지역 고르기에서는 창 위의 빈 곳에 둔다.
        /// 다른 탭은 가운데를 판이 채우므로 글 대신 출격 단추의 테두리만 보인다.
        /// </summary>
        void DrawGuide(float W, float H)
        {
            if (Event.current.type != EventType.Repaint || !GameSettings.ShowGuide) return;
            if (!FirstSteps.Has(P.FirstStepsDone, FirstStep.Gear) && !m_Inv.IsDragging && FirstSteps.GearReady(P))
            {
                FirstSteps.Finish(P, FirstStep.Gear);
                Flow.SaveNow();
            }
            var step = FirstSteps.InHideout(P);
            if (!step.HasValue) return;
            if (m_ChoosingMap)
                FirstStepsLine.Draw(W / 2, H / 2 - 320f - 54f, W - 80f, FirstStepsLine.PickMap(MapDatabase.All[0].Name));
            else
            {
                if (step == FirstStep.Deploy) FirstStepsLine.Ring(new Rect(W - 204, 10, 184, 50));
                if (m_Tab != Tab.Stash) return;
                var area = PreviewArea(W, H);
                FirstStepsLine.Draw(area.center.x, area.y + 90f, area.width - 20f, FirstStepsLine.Text(step.Value));
            }
        }

        static readonly string[] s_TabNames = { "창고", "상인", "임무", "시설", "동료", "거처", "외형", "기록" };
        readonly int[] m_Badges = new int[8];
        readonly TextCache m_MoneyText = new TextCache(), m_LevelText = new TextCache();

        void DrawTopBar(float W)
        {
            UiStyle.Fill(new Rect(0, 0, W, 70), new Color(0.05f, 0.05f, 0.06f, 0.94f));
            UiStyle.Fill(new Rect(0, 68, W, 2), UiStyle.Accent);
            GUI.Label(new Rect(24, 10, 170, 50), "은신처", UiStyle.Title);
            // 돈은 제목 옆 두 줄: 작은 이름 + 금액
            GUI.Label(new Rect(196, 10, 210, 20), "<color=#998f70>가진 돈</color>", UiStyle.Tiny);
            GUI.Label(new Rect(194, 26, 220, 32), m_MoneyText.Same(P.Money) ? m_MoneyText.Text : m_MoneyText.Set("<color=#e8c860>" + UiStyle.Money(P.Money) + "</color>"), UiStyle.Large);

            int ready = 0;
            foreach (var q in P.Quests) if (q.Status == QuestStatus.ReadyToClaim) ready++;
            int canJoin = 0;
            foreach (var c in CompanionDatabase.All)
                if (CompanionLogic.CanJoin(P, c) == CompanionLogic.Result.Ok || CompanionLogic.StoryOpen(P, c)) canJoin++;
            var tabs = s_TabNames;
            var badges = m_Badges;
            badges[(int)Tab.Quests] = ready;
            badges[(int)Tab.Companions] = canJoin;
            // 탭 줄: 한 덩어리 띠 위에 붙여 놓고, 알릴 것이 있으면 오른쪽 위에 작은 숫자 표시
            const float tx = 424, tw = 96, tg = 2;
            UiStyle.Fill(new Rect(tx - 4, 10, tabs.Length * (tw + tg) + 6, 50), new Color(0, 0, 0, 0.35f));
            for (int i = 0; i < tabs.Length; i++)
            {
                var style = (int)m_Tab == i ? UiStyle.TabOn : UiStyle.Tab;
                var br = new Rect(tx + i * (tw + tg), 13, tw, 44);
                if (Sfx.Button(br, tabs[i], style))
                {
                    m_Tab = (Tab)i;
                    Sfx.Play2D(Sfx.UiClick);
                }
                if (badges[i] > 0)
                {
                    var b = new Rect(br.xMax - 22, br.y - 4, 20, 18);
                    UiStyle.Round(b, new Color(0.95f, 0.3f, 0.35f, 1f), 9);
                    GUI.Label(b, UiStyle.Bold(UiText.Num(badges[i])), UiStyle.TinyCenter);
                }
            }

            // 등급과 경험치
            long cur = PlayerProfile.XpForLevel(P.Level), next = PlayerProfile.XpForLevel(P.Level + 1);
            float lx = W - 668;
            GUI.Label(new Rect(lx, 12, 260, 28), m_LevelText.Same(P.Experience) ? m_LevelText.Text
                : m_LevelText.Set($"<b>{P.Level}등급</b>  <color=#aaa><size=14>{P.Experience - cur:N0} / {next - cur:N0}</size></color>"), UiStyle.Label);
            UiStyle.Bar(new Rect(lx, 44, 250, 8), (P.Experience - cur) / (float)System.Math.Max(1, next - cur), UiStyle.Accent, new Color(1, 1, 1, 0.12f));
            UiStyle.Frame(new Rect(lx - 1, 43, 252, 10), new Color(1, 1, 1, 0.1f));

            if (Sfx.Button(new Rect(W - 396, 13, 180, 44), "걸어 다니기", UiStyle.Button))
            {
                Sfx.Play2D(Sfx.UiClick);
                m_BodyEd.SaveIfDirty();
                Flow.EnterWalk();
            }
            if (Sfx.Button(new Rect(W - 204, 10, 184, 50), "출격 ▶", UiStyle.BigButton))
            {
                m_ChoosingMap = true;
                Sfx.Play2D(Sfx.UiClick);
            }
        }

        void Launch()
        {
            FirstSteps.Finish(P, FirstStep.Deploy);
            Flow.SaveNow();
            Flow.StartRaid(m_SelectedMap ?? MapDatabase.All[0], m_AsOperator);
        }

        void DrawMapChoice(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.7f));
            var maps = MapDatabase.All;
            // 다섯 곳이 넘으면 두 줄로 늘어놓는다
            int rows = maps.Count > 5 ? 2 : 1, cols = (maps.Count + rows - 1) / rows;
            float pw = Mathf.Min(W - 60, rows > 1 ? 30f + 420f * cols : 300f * maps.Count + 40f), ph = rows > 1 ? 640f : 540f;
            var r = new Rect(W / 2 - pw / 2, H / 2 - ph / 2, pw, ph);
            UiStyle.PanelBox(r, "출격할 지역을 고르세요");
            float left0 = DayClock.SecondsToChange(P.WorldHour);
            GUI.Label(new Rect(r.xMax - 520, r.y + 4, 500, 26), $"<color=#fd8>현지 시각 {DayClock.Text(P.WorldHour)}</color>  <color=#aaa>출격 약 {Mathf.Max(1, Mathf.RoundToInt(left0 / 60f))}분 뒤 {(DayClock.IsNight(P.WorldHour) ? "해가 뜹니다" : "해가 집니다")}</color>", UiStyle.Small);
            float cw = (r.width - 40 - 20 * (cols - 1)) / cols, ch = (r.height - 130 - 16 * (rows - 1)) / rows;
            for (int i = 0; i < maps.Count; i++)
            {
                var m = maps[i];
                var c = new Rect(r.x + 20 + i % cols * (cw + 20), r.y + 54 + i / cols * (ch + 16), cw, ch);
                bool locked = P.Level < m.RequiredLevel;
                UiStyle.Fill(c, new Color(0.16f, 0.17f, 0.14f, 0.95f));
                UiStyle.Frame(c, locked ? new Color(1, 1, 1, 0.1f) : UiStyle.Accent);
                string stars = new string('★', m.Danger) + new string('☆', 5 - m.Danger);
                string facts = $"제한 시간 {m.DurationMinutes:0}분\n적 약 {m.Enemies + m.Elites}기 · 정예 {m.Elites}\n전리품 {m.LootRichness * 100:0}% · <color=#fd6>인형사 출현 {m.BossChance * 100:0}%</color>";
                Rect go;
                if (rows > 1)
                {
                    GUI.Label(new Rect(c.x + 16, c.y + 10, c.width - 32, 34), m.Name, UiStyle.Large);
                    GUI.Label(new Rect(c.x + 16, c.y + 44, c.width - 32, 26), "위험도 <color=#f88>" + stars + "</color>", UiStyle.Label);
                    GUI.Label(new Rect(c.x + 16, c.y + 74, c.width - 32, 84), m.Description, UiStyle.Small);
                    GUI.Label(new Rect(c.x + 16, c.yMax - 68, c.width - 190, 62), facts, UiStyle.Small);
                    go = new Rect(c.xMax - 166, c.yMax - 54, 150, 40);
                }
                else
                {
                    GUI.Label(new Rect(c.x + 16, c.y + 14, c.width - 32, 34), m.Name, UiStyle.Large);
                    GUI.Label(new Rect(c.x + 16, c.y + 52, c.width - 32, 26), "위험도 <color=#f88>" + stars + "</color>", UiStyle.Label);
                    GUI.Label(new Rect(c.x + 16, c.y + 86, c.width - 32, 120), m.Description, UiStyle.Small);
                    GUI.Label(new Rect(c.x + 16, c.y + 210, c.width - 32, 90), facts, UiStyle.Small);
                    go = new Rect(c.x + 16, c.yMax - 58, c.width - 32, 44);
                }
                if (locked) GUI.Label(go, rows > 1 ? $"<color=#f77>{m.RequiredLevel}등급부터 열림</color>" : $"<color=#f77>{m.RequiredLevel}등급부터 입장 가능</color>", UiStyle.Label);
                else if (Sfx.Button(go, rows > 1 ? (m_AsOperator ? "임시 출격" : "출격") : m_AsOperator ? "임시 대원으로 출격" : "이곳으로 출격", UiStyle.BigButton))
                {
                    m_SelectedMap = m;
                    m_ChoosingMap = false;
                    if (m_AsOperator) { Launch(); return; }
                    var lo = P.Loadout;
                    if (!lo.HasAnyGun) m_ConfirmNoWeapon = true;
                    else Launch();
                }
            }
            // 임시 대원 선택
            long left = OperatorRun.SecondsLeft(P, GameFlow.NowUnix);
            var opR = new Rect(r.x + 20, r.yMax - 60, 760, 44);
            if (left > 0)
            {
                m_AsOperator = false;
                GUI.Label(opR, $"<color=#999>임시 대원 출격 준비 중 — {left / 60}분 {left % 60:00}초 남음</color>", UiStyle.Label);
            }
            else
            {
                bool now = GUI.Toggle(new Rect(opR.x, opR.y + 8, 30, 30), m_AsOperator, GUIContent.none);
                if (now != m_AsOperator) { m_AsOperator = now; Sfx.Play2D(Sfx.UiClick); }
                GUI.Label(new Rect(opR.x + 34, opR.y, opR.width - 34, opR.height),
                    "임시 대원으로 출격 <color=#aaa>(보급 장비로 나감 · 죽어도 내 장비는 안전 · 살아오면 전부 창고로 · 15분마다)</color>", UiStyle.Small);
            }
            if (Sfx.Button(new Rect(r.xMax - 200, r.yMax - 56, 180, 40), "취소", UiStyle.Button)) m_ChoosingMap = false;
        }

        static string RewardText(QuestDefinition q)
        {
            var sb = new System.Text.StringBuilder();
            if (q.RewardMoney > 0) sb.Append(q.RewardMoney.ToString("N0")).Append(" 크레딧");
            if (q.RewardXp > 0) sb.Append(" · 경험치 ").Append(q.RewardXp);
            foreach (var kv in q.RewardItems) sb.Append(" · ").Append(ItemDatabase.Get(kv.Key)?.Name).Append(kv.Value > 1 ? " ×" + kv.Value : "");
            return sb.ToString();
        }

        void DrawQuests(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            UiStyle.PanelBox(r, "임무 — " + Flow.Trader.Name);
            var list = new List<QuestDefinition>();
            int locked = 0;
            foreach (var q in QuestDatabase.All)
            {
                var st = QuestLogic.StateOf(P, q.Id);
                if (st.Status == QuestStatus.Locked) locked++;
                else list.Add(q);
            }
            // 받을 보상 → 진행 중 → 완료 순
            list.Sort((a, b) => Order(QuestLogic.StateOf(P, a.Id).Status).CompareTo(Order(QuestLogic.StateOf(P, b.Id).Status)));
            float rowH = 128;
            Dailies.Refresh(P, GameFlow.NowUnix);
            var dailies = Dailies.TasksOf(P);
            float dailyH = 44 + Dailies.PerDay * 74 + 16;
            var view = new Rect(r.x + 10, r.y + 44, r.width - 20, r.height - 54);
            var content = new Rect(0, 0, view.width - 20, dailyH + list.Count * rowH + 40);
            m_QuestScroll = GUI.BeginScrollView(view, m_QuestScroll, content);
            // 일일 의뢰
            long nextIn = Dailies.SecondsToNext(GameFlow.NowUnix);
            GUI.Label(new Rect(0, 4, content.width, 30), $"<b>오늘의 의뢰</b>  <color=#999>{nextIn / 3600}시간 {nextIn % 3600 / 60}분 뒤 바뀝니다</color>", UiStyle.Label);
            for (int i = 0; i < dailies.Count; i++)
            {
                var t = dailies[i];
                var row = new Rect(0, 40 + i * 74, content.width, 66);
                bool claimed = P.DailyClaimed[i];
                bool done = Dailies.IsComplete(P, i);
                UiStyle.Fill(row, new Color(1, 1, 1, claimed ? 0.02f : 0.06f));
                UiStyle.Fill(new Rect(row.x, row.y, 4, row.height), claimed ? UiStyle.Muted : done ? UiStyle.Good : new Color(0.9f, 0.75f, 0.3f));
                GUI.Label(new Rect(row.x + 14, row.y + 4, row.width - 200, 26), $"<b>{t.Title}</b>  {t.Description}", UiStyle.Small);
                string prog = claimed ? "<color=#888>완료</color>" : $"진행 {P.DailyProgress[i]} / {t.Count}";
                GUI.Label(new Rect(row.x + 14, row.y + 34, row.width - 200, 24), prog + $"   <color=#e8c860>보상: {t.Money:N0} 크레딧 · 경험치 {t.Xp}</color>", UiStyle.Tiny);
                var b = new Rect(row.xMax - 170, row.y + 12, 160, 42);
                if (!claimed && done)
                {
                    if (Sfx.Button(b, "보상 받기", UiStyle.BigButton) && Dailies.Claim(P, i))
                    {
                        Notice.Show("의뢰 완료: " + t.Title + " +" + t.Money.ToString("N0"), UiStyle.Good);
                        Sfx.Play2D(Sfx.Heal);
                        Flow.SaveNow();
                    }
                }
                else if (!claimed && t.Goal == QuestGoal.Deliver)
                {
                    if (Sfx.Button(b, $"납품 (창고 {P.Stash.CountOf(t.ItemId)})", UiStyle.Button))
                    {
                        int got = Dailies.Deliver(P, i);
                        Notice.Show(got > 0 ? $"{got}개 납품" : "창고에 물건이 없습니다", got > 0 ? UiStyle.Good : UiStyle.Warn);
                        if (got > 0) Flow.SaveNow();
                    }
                }
            }
            for (int i = 0; i < list.Count; i++)
            {
                var q = list[i];
                var st = QuestLogic.StateOf(P, q.Id);
                var row = new Rect(0, dailyH + i * rowH, content.width, rowH - 8);
                UiStyle.Fill(row, new Color(1, 1, 1, st.Status == QuestStatus.Done ? 0.02f : 0.06f));
                var col = st.Status == QuestStatus.ReadyToClaim ? UiStyle.Good : st.Status == QuestStatus.Done ? UiStyle.Muted : UiStyle.Accent;
                UiStyle.Fill(new Rect(row.x, row.y, 4, row.height), col);
                string mapText = !string.IsNullOrEmpty(q.MapId) ? " <color=#aaa>[" + MapDatabase.Get(q.MapId).Name + "]</color>" : "";
                GUI.Label(new Rect(row.x + 14, row.y + 6, row.width - 200, 28), "<b>" + q.Title + "</b>" + mapText, UiStyle.Label);
                GUI.Label(new Rect(row.x + 14, row.y + 34, row.width - 200, 24), q.Description, UiStyle.Small);
                string progress = st.Status == QuestStatus.Done ? "<color=#888>완료</color>" : $"진행 {st.Progress} / {q.Count}";
                GUI.Label(new Rect(row.x + 14, row.y + 60, row.width - 200, 24), progress, UiStyle.Small);
                GUI.Label(new Rect(row.x + 14, row.y + 86, row.width - 200, 24), "<color=#e8c860>보상: " + RewardText(q) + "</color>", UiStyle.Tiny);
                var btn = new Rect(row.xMax - 170, row.y + 38, 160, 42);
                if (st.Status == QuestStatus.ReadyToClaim)
                {
                    if (Sfx.Button(btn, "보상 받기", UiStyle.BigButton))
                    {
                        int lvBefore = P.Level;
                        if (QuestLogic.Claim(P, q))
                        {
                            Notice.Show("임무 완료: " + q.Title, UiStyle.Good);
                            if (P.Level > lvBefore) Notice.Show(P.Level + "등급이 되었습니다!", UiStyle.Accent, 4f);
                            Sfx.Play2D(Sfx.Heal);
                            Flow.SaveNow();
                        }
                        else Notice.Show("창고에 보상을 넣을 자리가 없습니다", UiStyle.Warn);
                    }
                }
                else if (st.Status == QuestStatus.Active && q.Goal == QuestGoal.Deliver)
                {
                    int have = P.Stash.CountOf(q.ItemId);
                    GUI.Label(new Rect(row.xMax - 170, row.y + 8, 160, 24), $"창고에 {have}개", UiStyle.Small);
                    if (Sfx.Button(btn, "납품", UiStyle.Button))
                    {
                        int got = QuestLogic.Deliver(P, q);
                        Notice.Show(got > 0 ? $"{got}개 납품" : "창고에 물건이 없습니다", got > 0 ? UiStyle.Good : UiStyle.Warn);
                        if (got > 0) Flow.SaveNow();
                    }
                }
            }
            if (locked > 0)
                GUI.Label(new Rect(10, dailyH + list.Count * rowH + 6, content.width, 30), $"<color=#888>잠긴 임무 {locked}개 — 임무를 끝내고 등급을 올리면 열립니다.</color>", UiStyle.Small);
            GUI.EndScrollView();
        }

        static int Order(QuestStatus s) => s == QuestStatus.ReadyToClaim ? 0 : s == QuestStatus.Active ? 1 : 2;

        string CostText(List<KeyValuePair<string, int>> items)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in items)
            {
                int have = P.Stash.CountOf(kv.Key);
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(have >= kv.Value ? "<color=#9e9>" : "<color=#f88>").Append(ItemDatabase.Get(kv.Key)?.Name)
                  .Append(' ').Append(have).Append('/').Append(kv.Value).Append("</color>");
            }
            return sb.ToString();
        }

        const float StationRowH = 118, RecipeRowH = 56, RelicRowH = 74;

        void DrawStations(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            UiStyle.PanelBox(r, "은신처 시설과 제작  (재료는 창고에서 꺼내 씁니다 · 담당 동료가 있으면 더 많이 나옵니다)");
            var stations = HideoutDatabase.Stations;
            var recipes = HideoutDatabase.Recipes;
            const float sh = StationRowH, rh = RecipeRowH, relicH = RelicRowH;
            float total = 0;
            foreach (var st in stations)
            {
                total += sh;
                foreach (var rc in recipes) if (rc.Station == st.Type) total += rh;
                if (st.Type == StationType.Study) total += 40 + RelicLogic.TotalRelics() * relicH;
            }
            var view = new Rect(r.x + 10, r.y + 44, r.width - 20, r.height - 54);
            var content = new Rect(0, 0, view.width - 20, total + 20);
            m_StationScroll = GUI.BeginScrollView(view, m_StationScroll, content);
            float y = 0;
            foreach (var st in stations)
            {
                DrawStationRow(st, new Rect(0, y, content.width, sh - 8));
                y += sh;
                int lv = HideoutLogic.LevelOf(P, st.Type);
                foreach (var rc in recipes)
                {
                    if (rc.Station != st.Type) continue;
                    DrawRecipeRow(rc, lv, new Rect(24, y, content.width - 24, rh - 6));
                    y += rh;
                }
                if (st.Type == StationType.Study) y = DrawRelics(content.width, y, relicH);
            }
            GUI.EndScrollView();
        }

        void DrawStationRow(StationDefinition st, Rect row)
        {
            int lv = HideoutLogic.LevelOf(P, st.Type);
            UiStyle.Fill(row, new Color(1, 1, 1, 0.06f));
            if (m_FocusStation == st.Type && Time.unscaledTime < m_FocusUntil)
                UiStyle.Frame(row, new Color(1f, 0.85f, 0.4f, Mathf.Clamp01((m_FocusUntil - Time.unscaledTime) / 1.5f)), 2f);
            var keeper = CompanionDatabase.ForStation(st.Type);
            string keeperText = keeper == null ? "" : CompanionLogic.IsJoined(P, keeper.Id)
                ? $"  <color=#9cf>담당 {keeper.Role} {keeper.Name}</color>" : $"  <color=#777>담당 {keeper.Role} 없음</color>";
            GUI.Label(new Rect(row.x + 14, row.y + 6, 600, 28), $"<b>{st.Name}</b>  <color=#aaa>{lv} / {st.MaxLevel}단계</color>" + keeperText, UiStyle.Label);
            GUI.Label(new Rect(row.x + 14, row.y + 34, row.width - 360, 24), st.Description, UiStyle.Small);
            if (lv < st.MaxLevel)
            {
                var next = st.Levels[lv];
                GUI.Label(new Rect(row.x + 14, row.y + 58, row.width - 360, 24), "다음 단계: " + next.Effect, UiStyle.Small);
                string lvText = P.Level >= next.RequiredPlayerLevel ? "" : $"<color=#f88>{next.RequiredPlayerLevel}등급 필요</color> · ";
                lvText = CompanionNeedText(st.Type, next.Companion) + lvText;
                string money = (P.Money >= next.Money ? "<color=#e8c860>" : "<color=#f88>") + next.Money.ToString("N0") + "</color>";
                GUI.Label(new Rect(row.x + 14, row.y + 82, row.width - 360, 24), lvText + money + " · " + CostText(next.Items), UiStyle.Tiny);
                if (Sfx.Button(new Rect(row.xMax - 170, row.y + 34, 160, 42), lv == 0 ? "짓기" : "개선", UiStyle.Button))
                {
                    var res = HideoutLogic.Upgrade(P, st.Type, GameFlow.NowUnix);
                    Notice.Show(ResultText(res, st.Name + " " + (lv + 1) + "단계 완성"), res == HideoutLogic.Result.Ok ? UiStyle.Good : UiStyle.Warn);
                    if (res == HideoutLogic.Result.Ok) { Sfx.Play2D(Sfx.Heal); Flow.SaveNow(); }
                }
            }
            else GUI.Label(new Rect(row.x + 14, row.y + 58, 400, 24), "<color=#9e9>최고 단계</color>", UiStyle.Small);
            var cb = new Rect(row.xMax - (lv < st.MaxLevel ? 340 : 170), row.y + 34, 160, 42);
            if (st.Type == StationType.Generator && lv > 0)
            {
                long now = GameFlow.NowUnix;
                if (HideoutLogic.StartGenerator(P, now)) Flow.SaveNow();
                long pending = HideoutLogic.GeneratorPending(P, now);
                GUI.Label(new Rect(cb.x - 10, row.y + 6, 170, 26), $"<color=#e8c860>쌓인 돈 {pending:N0}</color>", UiStyle.RightLabel);
                if (Sfx.Button(cb, "거두기", UiStyle.Button) && pending > 0)
                {
                    long got = HideoutLogic.CollectGenerator(P, now);
                    Notice.Show($"발전기 수익 +{got:N0}", UiStyle.Good);
                    Sfx.Play2D(Sfx.Pickup);
                    Flow.SaveNow();
                }
            }
            if (st.Type == StationType.Garden && lv > 0)
            {
                if (P.GardenSince < 0) { HideoutLogic.StartGarden(P); Flow.SaveNow(); }
                int pending = HideoutLogic.GardenPending(P);
                GUI.Label(new Rect(cb.x - 10, row.y + 6, 170, 26), $"<color=#9e9>수확 {pending} / {HideoutLogic.GardenCapOf(P)}</color>", UiStyle.RightLabel);
                if (Sfx.Button(cb, "거두기", UiStyle.Button) && pending > 0)
                {
                    int got = HideoutLogic.CollectGarden(P);
                    Notice.Show(got > 0 ? $"작물 {got}번 수확" : "창고에 자리가 없습니다", got > 0 ? UiStyle.Good : UiStyle.Warn);
                    if (got > 0) { Sfx.Play2D(Sfx.Pickup); Flow.SaveNow(); }
                }
            }
            if (st.Type == StationType.Exchange && lv > 0)
                GUI.Label(new Rect(cb.x - 10, row.y + 6, 170, 26), $"<color=#e8c860>판매가 +{Mathf.RoundToInt((HideoutLogic.SellMultiplier(P) - 1f) * 100)}%</color>", UiStyle.RightLabel);
        }

        void DrawRecipeRow(Recipe rc, int stationLevel, Rect row)
        {
            UiStyle.Fill(row, new Color(1, 1, 1, 0.03f));
            var outDef = ItemDatabase.Get(rc.OutputId);
            if (outDef == null) return;
            bool unlocked = stationLevel >= rc.WorkbenchLevel;
            int outCount = HideoutLogic.OutputCount(P, rc);
            GUI.Label(new Rect(row.x + 14, row.y + 4, 560, 26), outDef.Name + (outCount > 1 ? " ×" + outCount : "") +
                (outCount > rc.OutputCount ? " <color=#9cf>(+" + (outCount - rc.OutputCount) + ")</color>" : "") +
                (unlocked ? "" : $"  <color=#f88>{rc.WorkbenchLevel}단계 필요</color>"), UiStyle.Label);
            string coop = "";
            if (!string.IsNullOrEmpty(rc.Partner))
            {
                var keeper = CompanionDatabase.ForStation(rc.Station);
                var partner = CompanionDatabase.Get(rc.Partner);
                string Nm(CompanionDefinition c) => c == null ? "?" : Ok(CompanionLogic.IsJoined(P, c.Id), c.Name);
                coop = "<color=#e8c860>협업</color> " + Nm(keeper) + " + " + Nm(partner)
                       + (HideoutLogic.FriendlyCraft(P, rc) ? rc.OutputCount > 1 ? " <color=#9cf>(친한 사이 +1)</color>" : " <color=#9cf>(친한 사이, 재료 아낌)</color>" : "") + " · ";
            }
            GUI.Label(new Rect(row.x + 14, row.y + 28, row.width - 200, 24), coop + CostText(HideoutLogic.InputsFor(P, rc)), UiStyle.Tiny);
            if (unlocked && Sfx.Button(new Rect(row.xMax - 130, row.y + 6, 120, 36), "제작", UiStyle.Button))
            {
                var res = HideoutLogic.Craft(P, rc);
                Notice.Show(ResultText(res, outDef.Name + " 제작 완료"), res == HideoutLogic.Result.Ok ? UiStyle.Good : UiStyle.Warn);
                if (res == HideoutLogic.Result.Ok) { Sfx.Play2D(Sfx.Pickup); Flow.SaveNow(); }
            }
        }

        /// <summary>연구실 아래: 인간 시대 유물 목록과 해독.</summary>
        float DrawRelics(float width, float y, float relicH)
        {
            int read = 0, total = 0;
            foreach (var d in RelicLogic.AllRelics()) { total++; if (RelicLogic.IsRead(P, d.Id)) read++; }
            GUI.Label(new Rect(24, y + 6, width, 30), $"<b>인간 시대 기록</b>  <color=#aaa>{read} / {total}</color>", UiStyle.Label);
            y += 40;
            foreach (var d in RelicLogic.AllRelics())
            {
                var row = new Rect(24, y, width - 24, relicH - 6);
                UiStyle.Fill(row, new Color(1f, 0.9f, 0.6f, 0.04f));
                if (RelicLogic.IsRead(P, d.Id))
                {
                    GUI.Label(new Rect(row.x + 14, row.y + 4, row.width - 28, 24), "<b>" + d.Name + "</b>", UiStyle.Small);
                    GUI.Label(new Rect(row.x + 14, row.y + 26, row.width - 28, 44), "<color=#f0e0b0>" + d.Lore + "</color>", UiStyle.Tiny);
                }
                else
                {
                    bool owned = P.Stash.CountOf(d.Id) > 0;
                    int need = RelicLogic.RequiredStudyLevel(d);
                    GUI.Label(new Rect(row.x + 14, row.y + 4, row.width - 200, 24), owned ? "<b>" + d.Name + "</b>" : "<color=#777>??? (아직 찾지 못한 유물)</color>", UiStyle.Small);
                    GUI.Label(new Rect(row.x + 14, row.y + 28, row.width - 200, 24),
                        $"<color=#aaa>연구실 {need}단계에서 해독 · 경험치 {RelicLogic.XpFor(P, d)}</color>", UiStyle.Tiny);
                    if (owned && Sfx.Button(new Rect(row.xMax - 130, row.y + 12, 120, 40), "해독", UiStyle.Button))
                    {
                        var res = RelicLogic.Decode(P, d);
                        if (res == RelicLogic.Result.Ok) { Notice.Show(d.Name + " 해독 — 기록을 읽었습니다", UiStyle.Good); Sfx.Play2D(Sfx.Heal); Flow.SaveNow(); }
                        else Notice.Show(res == RelicLogic.Result.LowLevel ? $"연구실 {need}단계가 필요합니다" : "해독할 수 없습니다", UiStyle.Warn);
                    }
                }
                y += relicH;
            }
            return y;
        }

        /// <summary>거처 탭: 은신처 등급, 특화 가지, 방 되찾기, 꾸미기.</summary>
        void DrawDwelling(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            int grade = DwellingLogic.Grade(P);
            int comfort = DwellingLogic.TotalComfort(P), cozy = DwellingLogic.CozyLevel(P);
            UiStyle.PanelBox(r, $"거처  {grade}등급 {DwellingLogic.GradeNames[grade]}  · 아늑함 {comfort} ({cozy}단계)");
            float y = r.y + 44, x = r.x + 14, w = r.width - 28;

            // 다음 등급 조건
            if (grade < DwellingLogic.MaxGrade)
            {
                int g = grade + 1;
                string need = Ok(DwellingLogic.RestoredCount(P) >= DwellingLogic.GradeRooms[g], $"되찾은 방 {DwellingLogic.RestoredCount(P)}/{DwellingLogic.GradeRooms[g]}")
                    + " · " + Ok(DwellingLogic.StationSum(P) >= DwellingLogic.GradeStations[g], $"시설 단계 합 {DwellingLogic.StationSum(P)}/{DwellingLogic.GradeStations[g]}")
                    + " · " + Ok(CompanionLogic.JoinedCount(P) >= DwellingLogic.GradeCompanions[g], $"동료 {CompanionLogic.JoinedCount(P)}/{DwellingLogic.GradeCompanions[g]}명");
                GUI.Label(new Rect(x, y, w, 24), $"다음 {g}등급 {DwellingLogic.GradeNames[g]}: " + need, UiStyle.Tiny);
            }
            else
            {
                GUI.Label(new Rect(x, y, w - 170, 24), "<color=#e8c860>최고 등급 · 출격 지원 동료 +1명 · 사진 찍기 열림</color>", UiStyle.Tiny);
                if (Sfx.Button(new Rect(r.xMax - 180, r.y + 6, 164, 34), "사진 찍기", UiStyle.Button)) TakePhoto();
            }
            y += 24;
            var cozyText = new System.Text.StringBuilder("아늑함 효과: ");
            for (int i = 1; i < DwellingLogic.CozySteps.Length; i++)
                cozyText.Append(i > 1 ? " · " : "").Append(Ok(cozy >= i, DwellingLogic.CozySteps[i] + " " + DwellingLogic.CozyEffects[i]));
            GUI.Label(new Rect(x, y, w, 40), cozyText.ToString(), UiStyle.Tiny);
            y += 42;

            // 특화 가지
            var br = DwellingLogic.BranchOf(P);
            GUI.Label(new Rect(x, y, w, 24), grade >= DwellingLogic.BranchGrade
                ? $"특화 가지: <b>{DwellingLogic.BranchNames[(int)br]}</b> <color=#aaa>{DwellingLogic.BranchEffects[(int)br]}</color>" + (br != Branch.None ? $" <color=#888>(바꾸면 {DwellingLogic.BranchChangeCost:N0})</color>" : "")
                : $"<color=#888>특화 가지는 {DwellingLogic.BranchGrade}등급부터 고를 수 있습니다</color>", UiStyle.Small);
            y += 26;
            if (grade >= DwellingLogic.BranchGrade)
            {
                float bw = (w - 30) / 4f;
                for (int i = 1; i <= 4; i++)
                {
                    var b = (Branch)i;
                    if (Sfx.Button(new Rect(x + (i - 1) * (bw + 10), y, bw, 34), DwellingLogic.BranchNames[i], br == b ? UiStyle.TabOn : UiStyle.Button))
                    {
                        var res = DwellingLogic.ChooseBranch(P, b);
                        if (res == DwellingLogic.Result.Ok) { Notice.Show(DwellingLogic.BranchNames[i] + " 가지 — " + DwellingLogic.BranchEffects[i], UiStyle.Good, 4f); Flow.SaveNow(); }
                        else if (res == DwellingLogic.Result.NoMoney) Notice.Show("돈이 부족합니다", UiStyle.Warn);
                    }
                }
                y += 42;
            }

            // 방 목록 (왼쪽)과 고른 방 (오른쪽)
            float listW = Mathf.Min(380, w * 0.48f);
            var listRect = new Rect(x, y, listW, r.yMax - y - 10);
            var rooms = DwellingDatabase.Rooms;
            float rowH = 50;
            var content = new Rect(0, 0, listW - 20, rooms.Count * rowH + 5 * 30);
            m_RoomScroll = GUI.BeginScrollView(listRect, m_RoomScroll, content);
            float ly = 0;
            for (int f = 0; f < DwellingLogic.FloorNames.Length; f++)
            {
                var floor = (Floor)f;
                bool open = grade >= DwellingLogic.FloorGrade(floor);
                GUI.Label(new Rect(4, ly + 2, content.width, 26), "<b>" + DwellingLogic.FloorNames[f] + "</b>" + (open ? "" : $"  <color=#f88>{DwellingLogic.FloorGrade(floor)}등급에 열림</color>"), UiStyle.Small);
                ly += 30;
                foreach (var room in rooms)
                {
                    if (room.Floor != floor) continue;
                    bool restored = DwellingLogic.IsRestored(P, room);
                    var row = new Rect(0, ly, content.width, rowH - 4);
                    UiStyle.Fill(row, m_SelectedRoom == room.Id ? new Color(0.4f, 0.6f, 1f, 0.15f) : new Color(1, 1, 1, restored ? 0.06f : 0.03f));
                    string owner = DwellingLogic.OwnerOf(P, room);
                    string sub = restored
                        ? $"<color=#9e9>아늑함 {DwellingLogic.RoomComfort(P, room)}/{room.ComfortCap}</color>" + (owner != null ? " · " + CompanionDatabase.Get(owner)?.Name + "의 방" : "")
                        : $"<color=#aaa>{room.Money:N0} · </color>" + CostText(room.Items);
                    GUI.Label(new Rect(10, ly + 2, row.width - 110, 24), room.Name + "  <color=#888>" + KindName(room.Kind) + "</color>", UiStyle.Small);
                    // 아직 열리지 않은 층은 단추가 없으니 재료 글을 줄 끝까지 쓴다
                    GUI.Label(new Rect(10, ly + 24, row.width - (restored || open ? 110 : 16), 22), sub, UiStyle.Tiny);
                    if (restored)
                    {
                        if (Sfx.Button(new Rect(row.xMax - 96, ly + 6, 90, 34), "보기", UiStyle.Button)) m_SelectedRoom = room.Id;
                    }
                    else if (open && Sfx.Button(new Rect(row.xMax - 96, ly + 6, 90, 34), "되찾기", UiStyle.Button))
                    {
                        var res = DwellingLogic.Restore(P, room);
                        if (res == DwellingLogic.Result.Ok) { m_SelectedRoom = room.Id; Notice.Show(room.Name + "을(를) 되찾았습니다", UiStyle.Good); Sfx.Play2D(Sfx.Heal); Flow.SaveNow(); }
                        else Notice.Show(res == DwellingLogic.Result.NoMoney ? "돈이 부족합니다" : "재료가 부족합니다", UiStyle.Warn);
                    }
                    ly += rowH;
                }
            }
            GUI.EndScrollView();

            var sel = DwellingDatabase.GetRoom(m_SelectedRoom);
            if (sel == null || !DwellingLogic.IsRestored(P, sel)) return;
            float rx = x + listW + 16, rw = w - listW - 16;
            GUI.Label(new Rect(rx, y, rw, 26), $"<b>{sel.Name}</b>  <color=#aaa>{DwellingLogic.FloorNames[(int)sel.Floor]} · {KindName(sel.Kind)}</color>", UiStyle.Label);
            GUI.Label(new Rect(rx, y + 26, rw, 40), "<color=#ccc>" + sel.Description + "</color>", UiStyle.Tiny);
            var themesDone = DwellingLogic.CompletedThemes(P, sel);
            GUI.Label(new Rect(rx, y + 48, rw, 24), $"아늑함 <b>{DwellingLogic.RoomComfort(P, sel)}</b> / {sel.ComfortCap}"
                + (themesDone.Count > 0 ? "  <color=#e8c860>묶음 완성: " + string.Join(", ", themesDone) + "</color>" : ""), UiStyle.Small);
            float gy = y + 106;
            m_Inv.DrawGrid(DwellingLogic.GridOf(P, sel), new Vector2(rx, gy), "가구와 유물을 창고에서 끌어다 놓으세요");
            gy += sel.Height * InventoryUI.Cell + 16;
            if (sel.Kind == RoomKind.Living)
            {
                string owner = DwellingLogic.OwnerOf(P, sel);
                var oc = owner != null ? CompanionDatabase.Get(owner) : null;
                string taste = oc != null ? $"  <color=#aaa>좋아하는 주제: {DwellingDatabase.GetTheme(oc.LikedTheme)?.Name} · 귀환마다 신뢰도 +{DwellingLogic.RoomTrust(P, oc)}</color>" : "";
                GUI.Label(new Rect(rx, gy, rw, 24), "방 주인: <b>" + (oc != null ? oc.Name : "없음") + "</b>" + taste, UiStyle.Small);
                if (Sfx.Button(new Rect(rx, gy + 28, 200, 36), "주인 바꾸기 ▶", UiStyle.Button))
                {
                    // 합류한 동료를 차례로 돌며 고른다 (끝나면 비움)
                    var joined = new List<string>();
                    foreach (var c in CompanionDatabase.All) if (CompanionLogic.IsJoined(P, c.Id)) joined.Add(c.Id);
                    int idx = owner == null ? -1 : joined.IndexOf(owner);
                    string next = idx + 1 < joined.Count ? joined[idx + 1] : null;
                    DwellingLogic.AssignRoom(P, sel, next);
                    Flow.SaveNow();
                }
            }
        }

        static string KindName(RoomKind k) => k == RoomKind.Living ? "생활 방" : k == RoomKind.Display ? "전시 방" : "작업 방";

        string CompanionNeedText(StationType t, CompanionNeed need)
        {
            if (need == CompanionNeed.None) return "";
            var c = CompanionDatabase.ForStation(t);
            if (c == null) return "";
            if (need == CompanionNeed.Joined)
                return CompanionLogic.IsJoined(P, c.Id) ? "" : $"<color=#f88>{c.Role} {c.Name} 합류 필요</color> · ";
            return CompanionLogic.IsBonded(P, c.Id) ? "" : $"<color=#f88>{c.Name}의 신뢰도 최대 + 전용 의뢰 필요</color> · ";
        }

        static string Ok(bool ok, string text) => (ok ? "<color=#9e9>" : "<color=#f88>") + text + "</color>";

        string JoinConditionText(CompanionDefinition c)
        {
            var parts = new List<string>();
            if (c.RequiredLevel > 1) parts.Add(Ok(P.Level >= c.RequiredLevel, c.RequiredLevel + "등급"));
            if (c.RequiredSurvived > 0) parts.Add(Ok(P.Stats.Survived >= c.RequiredSurvived, $"생환 {P.Stats.Survived}/{c.RequiredSurvived}회"));
            if (!string.IsNullOrEmpty(c.RequiredMap))
                parts.Add(Ok(P.Stats.EscapedMaps.Contains(c.RequiredMap), (MapDatabase.Find(c.RequiredMap)?.Name ?? c.RequiredMap) + "에서 생환"));
            if (c.RequiredStationLevel > 0)
                parts.Add(Ok(HideoutLogic.LevelOf(P, c.Station) >= c.RequiredStationLevel,
                    (HideoutDatabase.Get(c.Station)?.Name ?? "시설") + " " + c.RequiredStationLevel + "단계"));
            if (c.JoinMoney > 0) parts.Add(Ok(P.Money >= c.JoinMoney, c.JoinMoney.ToString("N0")));
            if (c.JoinItems.Count > 0) parts.Add(CostText(c.JoinItems));
            return string.Join(" · ", parts);
        }

        static string CompanionResultText(CompanionLogic.Result r)
        {
            switch (r)
            {
                case CompanionLogic.Result.NotMet: return "아직 만날 조건이 되지 않았습니다";
                case CompanionLogic.Result.NoMoney: return "돈이 부족합니다";
                case CompanionLogic.Result.NoItems: return "필요한 물건이 창고에 없습니다";
                case CompanionLogic.Result.AlreadyJoined: return "이미 함께 지내고 있습니다";
                case CompanionLogic.Result.AlreadyToday: return "이번 귀환에는 이미 했습니다. 다음 출격 뒤에 다시 하세요";
                case CompanionLogic.Result.NoBond: return "신뢰도가 아직 부족합니다";
                case CompanionLogic.Result.AlreadyDone: return "이미 마친 의뢰입니다";
                default: return "할 수 없습니다";
            }
        }

        static readonly GUIContent s_FlowContent = new GUIContent();

        /// <summary>줄 바꿈 글을 (x, y) 에 너비 w 로 쓰고 다음 줄이 시작할 y 를 돌려준다. bottom 아래로는 쓰지 않는다.</summary>
        static float FlowLabel(float x, float y, float w, float bottom, string text, GUIStyle style)
        {
            s_FlowContent.text = text;
            float h = Mathf.Min(style.CalcHeight(s_FlowContent, w), Mathf.Max(0f, bottom - y));
            if (h > 0f) GUI.Label(new Rect(x, y, w, h), text, style);
            return y + h + 3f;
        }

        /// <summary>동료 인형 탭: 합류, 대화, 선물, 전용 의뢰.</summary>
        void DrawCompanions(float W, float H)
        {
            var area = PreviewArea(W, H);
            var viewing = m_ViewCompanion != null ? CompanionDatabase.Get(m_ViewCompanion) : null;
            if (viewing != null)
            {
                // 동료를 가운데에 세워 두고, 아래에 이름과 한마디만 적는다 (끌어서 돌려 볼 수 있다)
                var bar = new Rect(area.x + 10, area.yMax - 130, area.width - 20, 120);
                UiStyle.PanelBox(bar, $"{viewing.Name}  ·  {viewing.Role}");
                string said = m_CompanionLine.TryGetValue(viewing.Id, out var l) && !string.IsNullOrEmpty(l) ? l : viewing.JoinLine;
                GUI.Label(new Rect(bar.x + 14, bar.y + 44, bar.width - 200, 30), $"<color=#aaa>{viewing.Origin}</color>", UiStyle.Small);
                GUI.Label(new Rect(bar.x + 14, bar.y + 74, bar.width - 540, 30), $"<color=#f0e0b0>“{said}”</color>", UiStyle.Small);
                if (CompanionLogic.IsJoined(P, viewing.Id))
                {
                    var vs = CompanionLogic.StateOf(P, viewing.Id);
                    if (Sfx.Button(new Rect(bar.xMax - 510, bar.y + 50, 156, 50), vs.TalkRaid == P.Stats.Raids ? "대화 (완료)" : "대화", UiStyle.Button)) TalkTo(viewing);
                    var vg = CompanionLogic.FindLikedGift(P, viewing);
                    bool vgifted = vs.GiftRaid == P.Stats.Raids;
                    GUI.enabled = vg != null && !vgifted;
                    if (Sfx.Button(new Rect(bar.xMax - 340, bar.y + 50, 156, 50), vgifted ? "선물 (완료)" : vg != null ? "선물: " + vg.Def.ShortName : "선물할 것 없음", UiStyle.Button)) GiftTo(viewing, vg);
                    GUI.enabled = true;
                }
                if (Sfx.Button(new Rect(bar.xMax - 170, bar.y + 50, 156, 50), "돌아가기", UiStyle.Button))
                {
                    m_ViewCompanion = null;
                    Sfx.Play2D(Sfx.UiClick);
                }
                return;
            }
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            UiStyle.PanelBox(r, $"동료 인형  {CompanionLogic.JoinedCount(P)} / {CompanionDatabase.All.Count}명  (대화·선물은 출격마다 한 번 · 창고에서 우클릭해 선물 · 지원 최대 {CompanionLogic.SupporterLimit(P)}명)");
            var list = CompanionDatabase.All;
            float rh = 224;
            var talks = CompanionLogic.AvailableTalks(P);
            float top = (talks.Count > 0 ? 44 + talks.Count * 46 : 0) + (m_PairShown != null ? 30 + m_PairShown.Length * 26 : 0);
            var view = new Rect(r.x + 10, r.y + 44, r.width - 20, r.height - 54);
            var content = new Rect(0, 0, view.width - 20, top + list.Count * rh);
            m_CompanionScroll = GUI.BeginScrollView(view, m_CompanionScroll, content);
            float y = 0;
            if (m_PairShown != null)
            {
                var box = new Rect(0, y, content.width, 22 + m_PairShown.Length * 26);
                UiStyle.Fill(box, new Color(1f, 0.85f, 0.5f, 0.08f));
                for (int i = 0; i < m_PairShown.Length; i++)
                    GUI.Label(new Rect(14, y + 10 + i * 26, content.width - 28, 26), "<color=#f0e0b0>" + m_PairShown[i] + "</color>", UiStyle.Small);
                y += box.height + 8;
            }
            if (talks.Count > 0)
            {
                GUI.Label(new Rect(4, y + 6, content.width, 30), "<b>은신처 이야기</b>  <color=#aaa>동료끼리 나누는 대화 (출격 한 번에 한 번씩, 두 동료 신뢰도 +" + CompanionLogic.PairTrust + ")</color>", UiStyle.Label);
                y += 44;
                foreach (var x in talks)
                {
                    var a = CompanionDatabase.Get(x.A); var b = CompanionDatabase.Get(x.B);
                    var row = new Rect(0, y, content.width, 40);
                    UiStyle.Fill(row, new Color(1, 1, 1, 0.04f));
                    int heard = CompanionLogic.PairHeard(P, x.Id);
                    string friends = heard >= CompanionLogic.FriendTalks ? "  <color=#9cf>친한 사이</color>" : $"  <color=#888>친해지기까지 {CompanionLogic.FriendTalks - heard}번</color>";
                    GUI.Label(new Rect(14, y + 8, content.width - 150, 26), $"{a?.Name} · {b?.Name}  <color=#aaa>{x.Relation}</color>" + friends, UiStyle.Small);
                    if (Sfx.Button(new Rect(content.width - 130, y + 2, 120, 36), "듣기", UiStyle.Button))
                    {
                        m_PairShown = CompanionLogic.NextTalk(P, x);
                        CompanionLogic.HearPair(P, x);
                        Sfx.Play2D(Sfx.UiClick);
                        Flow.SaveNow();
                    }
                    y += 46;
                }
            }
            foreach (var c in list)
            {
                var row = new Rect(0, y, content.width, rh - 8);
                bool joined = CompanionLogic.IsJoined(P, c.Id);
                UiStyle.Fill(row, joined ? new Color(0.4f, 0.6f, 1f, 0.08f) : new Color(1, 1, 1, 0.04f));
                string station = HideoutDatabase.Get(c.Station)?.Name ?? "";
                string kind = c.Join == CompanionJoin.Rescue ? "구조" : "합류";
                // 합류한 동료는 오른쪽 위에 대화 단추가 있어 제목 줄을 그 앞에서 끊고, 뒷부분은 작은 글씨로
                GUI.Label(new Rect(row.x + 14, row.y + 6, joined ? row.width - 200 : row.width - 28, 28),
                    $"<b>{c.Name}</b>  <color=#9cf>{c.Role}</color>  <size=14><color=#aaa>{c.Origin} · 맡는 시설: {station} · {kind}</color></size>", UiStyle.Label);
                GUI.Label(new Rect(row.x + 14, row.y + 34, row.width - 220, 40), c.Description, UiStyle.Small);
                float bx = row.xMax - 170;
                if (!joined)
                {
                    bool meet = CompanionLogic.CanMeet(P, c);
                    GUI.Label(new Rect(row.x + 14, row.y + 76, row.width - 220, 56), "<color=#ccc>" + c.Hint + "</color>", UiStyle.TinyWrap);
                    GUI.Label(new Rect(row.x + 14, row.y + 134, row.width - 220, 40), "조건: " + JoinConditionText(c), UiStyle.TinyWrap);
                    GUI.enabled = meet;
                    if (Sfx.Button(new Rect(bx, row.y + 40, 160, 46), c.Join == CompanionJoin.Rescue ? "고쳐서 데려오기" : "함께 지내기", UiStyle.Button))
                    {
                        var res = CompanionLogic.Join(P, c);
                        if (res == CompanionLogic.Result.Ok)
                        {
                            m_CompanionLine[c.Id] = c.JoinLine;
                            Notice.Show($"{c.Role} {c.Name}이(가) 은신처에 합류했습니다 — {station} 4단계가 열립니다", UiStyle.Good, 5f);
                            Sfx.Play2D(Sfx.Heal);
                            Flow.SaveNow();
                        }
                        else Notice.Show(CompanionResultText(res), UiStyle.Warn);
                    }
                    GUI.enabled = true;
                    if (!meet) GUI.Label(new Rect(bx, row.y + 92, 160, 24), "<color=#888>아직 만나지 못함</color>", UiStyle.TinyRight);
                }
                else
                {
                    var st = CompanionLogic.StateOf(P, c.Id);
                    int lv = CompanionLogic.TrustLevel(st.Trust);
                    int lo = CompanionLogic.TrustSteps[lv];
                    int hi = lv < CompanionLogic.MaxTrustLevel ? CompanionLogic.TrustSteps[lv + 1] : lo;
                    float frac = hi > lo ? (st.Trust - lo) / (float)(hi - lo) : 1f;
                    string bond = CompanionLogic.IsBonded(P, c.Id) ? "  <color=#e8c860>유대 완성 · " + station + " 5단계 열림</color>" : "";
                    GUI.Label(new Rect(row.x + 14, row.y + 76, row.width - 220, 24),
                        $"신뢰도 <b>{lv}단계 {CompanionLogic.TrustNames[lv]}</b>  <color=#aaa>{st.Trust} / {CompanionLogic.TrustSteps[CompanionLogic.MaxTrustLevel]}</color>" + bond, UiStyle.Small);
                    UiStyle.Bar(new Rect(row.x + 14, row.y + 102, 320, 8), frac, UiStyle.Accent, new Color(1, 1, 1, 0.12f));
                    string support = ItemDatabase.Get(c.SupportItem)?.Name;
                    string supportText = support == null ? "" : lv >= CompanionLogic.SupportLevel
                        ? $"<color=#9e9>출격 지원: {support}</color>" : $"<color=#888>신뢰도 {CompanionLogic.SupportLevel}단계부터 출격 지원: {support}</color>";
                    var liked = new List<string>();
                    foreach (var id in c.LikedGifts) { var d = ItemDatabase.Get(id); if (d != null) liked.Add(d.Name); }
                    // 지원·한마디·전용 의뢰 글은 길면 줄을 바꿔 아래로 이어 쓴다 (줄 높이를 재서 다음 줄 자리를 정함)
                    float tw = row.width - 220, ty = row.y + 112, tEnd = row.yMax - 4;
                    ty = FlowLabel(row.x + 14, ty, tw, tEnd, supportText + "  <color=#aaa>좋아하는 것: " + string.Join(", ", liked) + "</color>", UiStyle.TinyWrap);
                    if (m_CompanionLine.TryGetValue(c.Id, out var said) && !string.IsNullOrEmpty(said))
                        ty = FlowLabel(row.x + 14, ty, tw, tEnd, $"<color=#f0e0b0>{c.Name}: “{said}”</color>", UiStyle.Small);
                    if (CompanionLogic.StoryOpen(P, c))
                        FlowLabel(row.x + 14, ty, tw, tEnd,
                            $"<color=#e8c860>전용 의뢰 「{c.StoryTitle}」</color> <color=#ccc>{c.StoryText}</color> " + CostText(c.StoryItems), UiStyle.TinyWrap);
                    else if (st.StoryDone)
                        FlowLabel(row.x + 14, ty, tw, tEnd, $"<color=#9e9>전용 의뢰 「{c.StoryTitle}」 완료</color>", UiStyle.TinyWrap);

                    if (CompanionLogic.CanSupport(P, c))
                    {
                        bool picked = P.SupportPicks.Contains(c.Id);
                        // 오른쪽 단추 줄 맨 아래에 둔다 (예전엔 이름·소개 글 위를 덮었다)
                        if (Sfx.Button(new Rect(bx, row.y + 186, 160, 28), picked ? "<size=15>지원 동료 ✔</size>" : "<size=15>지원 동료로</size>", picked ? UiStyle.TabOn : UiStyle.Button))
                        {
                            CompanionLogic.TogglePick(P, c);
                            Flow.SaveNow();
                        }
                    }
                    if (Sfx.Button(new Rect(bx, row.y + 146, 160, 36), "모습 보기", UiStyle.Button))
                    {
                        m_ViewCompanion = c.Id;
                        m_PreviewYaw = 0f;
                        Sfx.Play2D(Sfx.UiClick);
                    }
                    bool talked = st.TalkRaid == P.Stats.Raids;
                    if (Sfx.Button(new Rect(bx, row.y + 8, 160, 40), talked ? "대화 (완료)" : "대화", UiStyle.Button)) TalkTo(c);
                    var gift = CompanionLogic.FindLikedGift(P, c);
                    bool gifted = st.GiftRaid == P.Stats.Raids;
                    GUI.enabled = gift != null && !gifted;
                    if (Sfx.Button(new Rect(bx, row.y + 54, 160, 40), gifted ? "선물 (완료)" : gift != null ? "선물: " + gift.Def.ShortName : "선물할 것 없음", UiStyle.Button)) GiftTo(c, gift);
                    GUI.enabled = true;
                    if (CompanionLogic.StoryOpen(P, c) && Sfx.Button(new Rect(bx, row.y + 100, 160, 40), "의뢰 물건 건네기", UiStyle.Button))
                    {
                        var res = CompanionLogic.CompleteStory(P, c);
                        if (res == CompanionLogic.Result.Ok)
                        {
                            m_CompanionLine[c.Id] = c.StoryDoneLine;
                            Notice.Show($"「{c.StoryTitle}」 완료 — {station} 5단계를 올릴 수 있습니다", UiStyle.Good, 5f);
                            Sfx.Play2D(Sfx.Heal);
                            Flow.SaveNow();
                        }
                        else Notice.Show(CompanionResultText(res), UiStyle.Warn);
                    }
                }
                y += rh;
            }
            GUI.EndScrollView();
        }

        void TalkTo(CompanionDefinition c)
        {
            int before = CompanionLogic.StateOf(P, c.Id).Trust;
            var res = CompanionLogic.Talk(P, c, out var line);
            if (line != null)
            {
                m_CompanionLine[c.Id] = line;
                SmileIfShown(c, 4f, false);
            }
            if (res == CompanionLogic.Result.Ok) { Notice.Show($"{c.Name} 신뢰도 +{CompanionLogic.StateOf(P, c.Id).Trust - before}", UiStyle.Good); Flow.SaveNow(); }
            Sfx.Play2D(Sfx.UiClick);
        }

        /// <summary>그 동료가 가운데에 서 있으면 웃는다 (창고에서 건넸을 때처럼 보이지 않으면 아무 일도 없다).</summary>
        void SmileIfShown(CompanionDefinition c, float seconds, bool joy)
        {
            if (m_Preview != null && m_ViewCompanion == c.Id) m_Preview.Smile(seconds, joy);
        }

        void GiftTo(CompanionDefinition c, ItemInstance gift)
        {
            if (gift == null) return;
            var res = CompanionLogic.Gift(P, c, gift, out int gained);
            if (res == CompanionLogic.Result.Ok)
            {
                Notice.Show($"{c.Name}에게 {gift.Def.Name}을(를) 주었습니다 — 신뢰도 +{gained}", UiStyle.Good);
                Sfx.Play2D(Sfx.Pickup);
                SmileIfShown(c, 4f, true);
                Flow.SaveNow();
            }
            else Notice.Show(CompanionResultText(res), UiStyle.Warn);
        }

        static string ResultText(HideoutLogic.Result r, string ok)
        {
            switch (r)
            {
                case HideoutLogic.Result.Ok: return ok;
                case HideoutLogic.Result.NoMoney: return "돈이 부족합니다";
                case HideoutLogic.Result.NoItems: return "재료가 부족합니다";
                case HideoutLogic.Result.LowLevel: return "등급 또는 작업대 단계가 부족합니다";
                case HideoutLogic.Result.NoSpace: return "창고에 자리가 없습니다";
                case HideoutLogic.Result.NoCompanion: return "이 시설을 맡을 동료 인형이 필요합니다";
                case HideoutLogic.Result.NoBond: return "담당 동료와의 신뢰도를 끝까지 올리고 전용 의뢰를 마쳐야 합니다";
                default: return "이미 최고 단계입니다";
            }
        }

        void DrawLoadout(float H)
        {
            var lo = P.Loadout;
            var r = new Rect(24, 90, 560, H - 110);
            UiStyle.PanelBox(r, "출격 장비  (죽으면 잃습니다)");
            float x = r.x + 20, y = r.y + 50;
            LoadoutPanel.Draw(m_Inv, lo, x, y, false, Skills.ExtraCarry(P));

            // 지난 출격 장비 다시 사기 (총이 하나도 없을 때)
            if (P.LastKit.Count > 0 && !lo.HasAnyGun)
            {
                if (m_RebuyPlan == null || Time.unscaledTime > m_RebuyPlanAt + 1f)
                {
                    Trader.Restock(P, GameFlow.NowUnix);
                    m_RebuyPlan = Rebuy.Plan(P, Flow.Traders);
                    m_RebuyPlanAt = Time.unscaledTime;
                }
                var plan = m_RebuyPlan;
                var br = new Rect(r.x + 20, r.yMax - 118, r.width - 40, 44);
                string label = $"지난 장비 다시 사기  {UiStyle.Money(plan.Total)}" + (plan.Missing.Count > 0 ? $"  (못 사는 것 {plan.Missing.Count}개)" : "");
                if (Sfx.Button(br, label, UiStyle.Button))
                {
                    if (plan.Total > P.Money) { Notice.Show("돈이 부족합니다", UiStyle.Bad); Sfx.Play2D(Sfx.Error); }
                    else if (Rebuy.Execute(P, plan))
                    {
                        Notice.Show("지난 장비를 다시 샀습니다" + (plan.Missing.Count > 0 ? " (못 산 것: " + string.Join(", ", plan.Missing) + ")" : ""), UiStyle.Good, 5f);
                        Sfx.Play2D(Sfx.Pickup);
                        Flow.SaveNow();
                    }
                    else Notice.Show(plan.Lines.Count == 0 ? "지금 살 수 있는 것이 없습니다" : "둘 자리가 없습니다", UiStyle.Warn);
                    m_RebuyPlan = null;
                }
            }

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
            if (Sfx.Button(new Rect(r.xMax - 110, r.y + 30, 90, 26), "정리", UiStyle.Button) && !m_Inv.IsDragging)
            {
                if (g.Sort()) { Sfx.Play2D(Sfx.UiClick); Flow.SaveNow(); }
                else Notice.Show("정리할 자리가 부족합니다", UiStyle.Warn);
            }
        }

        Rect PreviewArea(float W, float H) => new Rect(600, 80, W - 600 - (P.Stash.Width * InventoryUI.Cell + 80), H - 100);

        /// <summary>거처 최고 등급: 창을 모두 숨기고 은신처 화면을 사진으로 남긴다.</summary>
        void TakePhoto()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                Notice.Show("브라우저판에서는 사진을 파일로 남길 수 없습니다", UiStyle.Warn);
                return;
            }
            if (m_PhotoStep == 0) m_PhotoStep = 3;
        }

        string m_PhotoPath;

        /// <summary>이 장면이 다 그려진 뒤 화면을 읽어 그림 파일로 남긴다.</summary>
        System.Collections.IEnumerator CapturePhoto(string path)
        {
            yield return new WaitForEndOfFrame();
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            tex.Apply();
            try { System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); }
            catch (System.Exception e) { Debug.LogWarning("사진 저장 실패: " + e.Message); m_PhotoPath = null; }
            Destroy(tex);
        }

        void UpdatePhoto()
        {
            if (m_PhotoStep <= 0) return;
            m_PhotoStep--;
            if (m_PhotoStep == 2) HideUi = true;
            else if (m_PhotoStep == 1)
            {
                var dir = System.IO.Path.Combine(Application.persistentDataPath, "사진");
                System.IO.Directory.CreateDirectory(dir);
                m_PhotoPath = System.IO.Path.Combine(dir, "은신처_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                StartCoroutine(CapturePhoto(m_PhotoPath));
            }
            else
            {
                HideUi = false;
                Sfx.Play2D(Sfx.UiClick);
                if (m_PhotoPath != null) Notice.Show("사진을 남겼습니다: " + m_PhotoPath, UiStyle.Good, 5f);
                else Notice.Show("사진을 남기지 못했습니다", UiStyle.Warn);
            }
        }

        void HandlePreviewDrag(float W, float H)
        {
            var e = Event.current;
            var area = m_Tab == Tab.Looks ? new Rect(680, 80, W - 680 - 620, H - 230) : PreviewArea(W, H);
            if (m_Tab != Tab.Stash && m_Tab != Tab.Looks && m_ViewCompanion == null) return;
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

        /// <summary>창고 탭 가운데: 캐릭터가 잘 보이도록 위쪽에 짧은 요약만 적는다.</summary>
        void DrawCharacterInfo(float W, float H)
        {
            var area = PreviewArea(W, H);
            var s = P.Stats;
            float rate = s.Raids > 0 ? s.Survived * 100f / s.Raids : 0;
            float bw = Mathf.Min(520f, area.width - 40);
            var r = new Rect(area.center.x - bw / 2, area.y + 16, bw, 62);
            // 정보 띠 뒤: 두 판 사이 위쪽을 어둡게 덮고 아래로 흐리게 풀어 방의 게시판·꼬마전구가 띠 뒤로 어지럽게 비치지 않게 한다
            float left = 24 + 560, right = W - P.Stash.Width * InventoryUI.Cell - 70;
            UiStyle.FadeDown(new Rect(left, 70, right - left, 190), new Color(0.05f, 0.05f, 0.065f, 0.9f));
            UiStyle.Fill(new Rect(r.x + 3, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.25f));
            UiStyle.Fill(r, new Color(0.05f, 0.05f, 0.065f, 0.86f));
            UiStyle.Frame(r, new Color(1f, 1f, 1f, 0.09f));
            UiStyle.Fill(new Rect(r.x, r.y, r.width, 2), UiStyle.Accent);
            GUI.Label(new Rect(r.x, r.y + 7, r.width, 28), $"<b>{P.Name}</b>   <color=#aaa>출격 {s.Raids} · 생존 {rate:0}% · 처치 {s.Kills}</color>", UiStyle.Center);
            GUI.Label(new Rect(r.x, r.y + 36, r.width, 20), "<color=#8a8c99><size=14>끌어서 돌려 보기 · 능력치와 업적은 [기록] 탭</size></color>", UiStyle.Center);
        }

        /// <summary>기록 탭: 능력치, 업적, 전적, 쪽지 기록장.</summary>
        void DrawRecords(float W, float H)
        {
            var area = PreviewArea(W, H);
            if (m_Journal.Open) { m_Journal.Draw(area, P); return; }
            var s = P.Stats;
            UiStyle.Fill(new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20), new Color(0.04f, 0.04f, 0.05f, 0.75f));
            // 능력치
            var sr = new Rect(area.x + 20, area.y + 20, area.width - 40, 170);
            UiStyle.PanelBox(sr, "능력치 (쓸수록 오릅니다)");
            for (int i = 0; i < Skills.Count; i++)
            {
                var st = (SkillType)i;
                float y = sr.y + 44 + i * 30;
                int lv = Skills.LevelOf(P, st);
                GUI.Label(new Rect(sr.x + 16, y, 120, 26), Skills.Names[i], UiStyle.Small);
                GUI.Label(new Rect(sr.x + 130, y, 70, 26), lv + "단계", UiStyle.Small);
                UiStyle.Bar(new Rect(sr.x + 200, y + 9, 160, 10), Skills.Progress(P, st), new Color(0.6f, 0.8f, 1f), new Color(0, 0, 0, 0.6f));
                GUI.Label(new Rect(sr.x + 375, y, sr.width - 390, 26), "<color=#aaa>" + Skills.Effects[i] + " ×" + lv + "</color>", UiStyle.Tiny);
            }
            // 업적
            var ar = new Rect(area.x + 20, sr.yMax + 12, area.width - 40, area.yMax - 162 - (sr.yMax + 12));
            var achs = Achievements.All;
            int have = 0;
            foreach (var a in achs) if (P.Achievements.Contains(a.Id)) have++;
            UiStyle.PanelBox(ar, $"업적 {have}/{achs.Count}");
            float colW = (ar.width - 32) / 2f;
            int rows = (achs.Count + 1) / 2;
            float rowH = Mathf.Min(48f, (ar.height - 50) / Mathf.Max(1, rows));
            for (int i = 0; i < achs.Count; i++)
            {
                var a = achs[i];
                bool got = P.Achievements.Contains(a.Id);
                var cell = new Rect(ar.x + 16 + (i % 2) * colW, ar.y + 44 + (i / 2) * rowH, colW - 8, rowH);
                string mark = got ? "<color=#fd6>★</color>" : "<color=#555>☆</color>";
                string name = got ? "<b>" + a.Name + "</b>" : "<color=#bbb>" + a.Name + "</color>";
                GUI.Label(cell, $"{mark} {name}\n<color=#999><size=13>{a.Description}</size></color>", UiStyle.Small);
            }

            var r = new Rect(area.x + 20, area.yMax - 150, area.width - 40, 130);
            UiStyle.PanelBox(r, P.Name + "의 기록");
            float rate = s.Raids > 0 ? s.Survived * 100f / s.Raids : 0;
            GUI.Label(new Rect(r.x + 16, r.y + 44, r.width - 32, 80),
                $"출격 {s.Raids}회 · 생존 {s.Survived}회 ({rate:0}%) · 사망 {s.Deaths}회 · 처치 {s.Kills}\n" +
                $"누적 수익 {UiStyle.Money(s.TotalEarned)}",
                UiStyle.Small);
            if (Sfx.Button(new Rect(r.xMax - 216, r.yMax - 52, 200, 40), NoteJournal.ButtonText(P), UiStyle.Button)) { m_Journal.Open = true; Sfx.Play2D(Sfx.UiClick); }
        }

        void DrawTrader(float W, float H)
        {
            var area = PreviewArea(W, H);
            var r = new Rect(area.x + 10, area.y + 10, area.width - 20, area.height - 20);
            var traders = Flow.Traders;
            m_TraderIndex = Mathf.Clamp(m_TraderIndex, 0, traders.Count - 1);
            var tr = traders[m_TraderIndex];
            UiStyle.PanelBox(r, "상인");
            // 상인 고르기
            for (int i = 0; i < traders.Count; i++)
            {
                var b = new Rect(r.x + 100 + i * 190, r.y + 6, 180, 32);
                bool on = i == m_TraderIndex;
                if (Sfx.Button(b, traders[i].Name, on ? UiStyle.TabOn : UiStyle.Tab)) { m_TraderIndex = i; m_TraderScroll = Vector2.zero; Sfx.Play2D(Sfx.UiClick); }
            }
            Trader.Restock(P, GameFlow.NowUnix);
            long restockIn = System.Math.Max(0, P.RestockAt - GameFlow.NowUnix);
            GUI.Label(new Rect(r.xMax - 300, r.y + 8, 284, 28), $"<color=#aaa>재입고까지 {restockIn / 60}분 {restockIn % 60:00}초</color>", UiStyle.RightLabel);
            int ll = tr.LoyaltyOf(P);
            string next = "";
            if (ll < Trader.MaxLoyalty)
            {
                long need = Trader.LoyaltySpend[ll + 1] - tr.SpentBy(P);
                int needLv = Trader.LoyaltyLevel[ll + 1];
                next = $"  <color=#aaa>다음 단계: 구매 {UiStyle.Money(System.Math.Max(0, need))} 더" + (P.Level < needLv ? $", {needLv}등급" : "") + "</color>";
            }
            GUI.Label(new Rect(r.x + 16, r.y + 44, r.width - 32, 72),
                $"<b>{tr.Name}</b> — {tr.Specialty}   <color=#fd6>신뢰도 {ll}단계</color>{next}\n" +
                "\"" + tr.Greeting + "\"\n<color=#aaa>팔 때는 창고나 장비에서 물건을 우클릭하세요. 가장 비싸게 사 주는 상인에게 자동으로 팝니다.</color>", UiStyle.Small);

            var offers = tr.Offers;
            float rowH = 56;
            var view = new Rect(r.x + 10, r.y + 124, r.width - 20, r.height - 134);
            var content = new Rect(0, 0, view.width - 20, offers.Count * rowH);
            m_TraderScroll = GUI.BeginScrollView(view, m_TraderScroll, content);
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i];
                var def = ItemDatabase.Get(o.ItemId);
                var row = new Rect(0, i * rowH, content.width, rowH - 6);
                UiStyle.Fill(row, new Color(1, 1, 1, i % 2 == 0 ? 0.04f : 0.07f));
                UiStyle.Fill(new Rect(row.x, row.y, 4, row.height), UiStyle.TierColor(def.Tier));
                string name = def.Name + (o.Count > 1 ? " ×" + o.Count : "");
                GUI.Label(new Rect(row.x + 14, row.y + 4, 320, 24), name, UiStyle.Label);
                GUI.Label(new Rect(row.x + 14, row.y + 26, 360, 22), "<color=#aaa>" + def.Description + "</color>", UiStyle.Tiny);
                bool afford = P.Money >= o.Price;
                if (P.Level < o.RequiredLevel)
                {
                    GUI.Label(new Rect(row.xMax - 330, row.y + 12, 320, 26), $"<color=#f77>{o.RequiredLevel}등급부터 구매 가능</color>", UiStyle.RightLabel);
                    continue;
                }
                if (ll < o.RequiredLoyalty)
                {
                    GUI.Label(new Rect(row.xMax - 330, row.y + 12, 320, 26), $"<color=#f97>신뢰도 {o.RequiredLoyalty}단계 필요</color>", UiStyle.RightLabel);
                    continue;
                }
                int left = tr.StockLeft(P, o);
                if (o.Stock > 0)
                    GUI.Label(new Rect(row.xMax - 470, row.y + 12, 130, 26), left > 0 ? $"<color=#aaa>재고 {left}</color>" : "<color=#f77>품절</color>", UiStyle.RightLabel);
                GUI.Label(new Rect(row.xMax - 330, row.y + 12, 180, 26), (afford ? "<color=#e8c860>" : "<color=#a55>") + o.Price.ToString("N0") + "</color>", UiStyle.RightLabel);
                if (left > 0 && Sfx.Button(new Rect(row.xMax - 130, row.y + 8, 120, 36), "구매", UiStyle.Button))
                {
                    var res = tr.Buy(P, o);
                    if (res == Trader.BuyResult.Ok) { Notice.Show(def.Name + " 구매 — 창고로 보냈습니다", UiStyle.Good); Sfx.Play2D(Sfx.Buy); Flow.SaveNow(); }
                    else if (res == Trader.BuyResult.NoMoney) { Notice.Show("돈이 부족합니다", UiStyle.Bad); Sfx.Play2D(Sfx.Error); }
                    else if (res == Trader.BuyResult.LowLevel) Notice.Show("등급이 부족합니다", UiStyle.Bad);
                    else if (res == Trader.BuyResult.LowLoyalty) Notice.Show("신뢰도가 부족합니다", UiStyle.Bad);
                    else if (res == Trader.BuyResult.OutOfStock) Notice.Show("품절입니다. 재입고를 기다리세요", UiStyle.Warn);
                    else Notice.Show("창고에 자리가 없습니다", UiStyle.Warn);
                }
            }
            GUI.EndScrollView();
        }

        void DrawLooks(float W, float H) => m_BodyEd.Draw(W, H);

        void DrawConfirmReset(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 260, H / 2 - 110, 520, 220);
            UiStyle.PanelBox(r, "처음부터 다시 시작할까요?");
            GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 60), "돈, 창고, 기록이 모두 사라집니다.", UiStyle.Label);
            if (Sfx.Button(new Rect(r.x + 20, r.yMax - 60, 230, 44), "초기화", UiStyle.BigButton))
            {
                Flow.ResetProfile();
                m_Inv.Cancel();
                m_ConfirmReset = false;
                m_StashRow = 0;
            }
            if (Sfx.Button(new Rect(r.xMax - 250, r.yMax - 60, 230, 44), "취소", UiStyle.Button)) m_ConfirmReset = false;
        }

        void DrawConfirmNoWeapon(float W, float H)
        {
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.6f));
            var r = new Rect(W / 2 - 260, H / 2 - 110, 520, 220);
            UiStyle.PanelBox(r, "무기 없이 출격할까요?");
            GUI.Label(new Rect(r.x + 20, r.y + 50, r.width - 40, 60), "1·2번 주무기 칸에 총이 없습니다.", UiStyle.Label);
            if (Sfx.Button(new Rect(r.x + 20, r.yMax - 60, 230, 44), "그래도 출격", UiStyle.BigButton)) { m_ConfirmNoWeapon = false; Launch(); }
            if (Sfx.Button(new Rect(r.xMax - 250, r.yMax - 60, 230, 44), "취소", UiStyle.Button)) m_ConfirmNoWeapon = false;
        }

        void DrawResult(float W, float H)
        {
            var o = m_Result.Value;
            UiStyle.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 0.75f));
            var r = new Rect(W / 2 - 360, H / 2 - 240, 720, 480);
            UiStyle.PanelBox(r);
            UiStyle.ShadowLabel(new Rect(r.x, r.y + 30, r.width, 60), (o.Operator ? "임시 대원 · " : "") + (o.Survived ? "생존 귀환" : "작전 실패"), UiStyle.TitleCenter, o.Survived ? UiStyle.Good : UiStyle.Bad);
            var c = UiStyle.CenterLarge;
            GUI.Label(new Rect(r.x, r.y + 100, r.width, 36), o.Reason, c);
            int m = (int)(o.TimeSpent / 60), s = (int)(o.TimeSpent % 60);
            string body =
                $"작전 시간 {m:00}:{s:00}\n" +
                $"처치 {o.Kills}\n" +
                $"가져간 장비 가치 {UiStyle.Money(o.ValueIn)}\n" +
                (o.Survived
                    ? $"가지고 나온 가치 {UiStyle.Money(o.ValueOut)}  (<color=#{(o.ValueOut >= o.ValueIn ? "7f7" : "f77")}>{(o.ValueOut - o.ValueIn >= 0 ? "+" : "")}{(o.ValueOut - o.ValueIn):N0}</color>)"
                    : o.Operator ? "<color=#aaa>보급 장비만 잃었습니다 — 내 장비는 무사합니다</color>" : "<color=#f77>가져간 장비를 모두 잃었습니다 (보안 상자 제외)</color>");
            if (!string.IsNullOrEmpty(o.SkillUps)) body += $"\n<color=#bdf>능력치 상승: {o.SkillUps}</color>";
            if (!string.IsNullOrEmpty(o.NewAchievements)) body += $"\n<color=#fd6>업적 달성: {o.NewAchievements}</color>";
            if (o.InsuranceTotal > 0) body += $"\n<color=#8cf>보험: {o.InsuranceTotal}개 중 {o.InsuranceBack}개를 돌려받아 창고에 넣었습니다</color>";
            if (o.Operator && o.Survived) body += "\n<color=#7f7>가져온 물건을 모두 창고에 넣었습니다</color>" + (o.OperatorSold > 0 ? $" (자리가 없어 {UiStyle.Money(o.OperatorSold)}에 판매)" : "");
            body += $"\n<color=#f9c>경험치 +{o.XpGained:N0}</color>" + (o.LeveledUp ? $"  <color=#ff8><b>{P.Level}등급 달성!</b></color>" : "");
            GUI.Label(new Rect(r.x + 120, r.y + 150, r.width - 240, 230), o.MapName + "\n" + body, UiStyle.Label);
            if (Sfx.Button(new Rect(r.x + r.width / 2 - 150, r.yMax - 90, 300, 60), "은신처로", UiStyle.BigButton))
            {
                m_Result = null;
                Sfx.Play2D(Sfx.UiClick);
            }
        }
    }
}
