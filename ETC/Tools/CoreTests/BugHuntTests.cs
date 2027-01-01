using System;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>숨은 버그 찾기에서 나온 것들이 되살아나지 않는지 본다 (물건 복사·사라짐, 저장, 모드로 없어진 물건, 시계).</summary>
static class BugHuntTests
{
    static Action<bool, string> s_Check;

    static void Check(bool ok, string name) => s_Check(ok, "버그 찾기: " + name);

    public static void Run(Action<bool, string> check)
    {
        s_Check = check;
        foreach (var t in new Action[]
                 {
                     QuickMoveCopies, AttachCopies, SellGone, RewardOverStack, LoadFullStash, LoadSameSlot, LoadOldUses, ModItemComesBack, ModQuestComesBack,
                     QuestCountLowered, QuestEmptyText, ClockTurnedBack, MissingContent, NoMapForLevel, MissingHardcodedItems, ReliefGunInBag, ReliefAfterQuit,
                     LevelUpOpensQuests, GhostRoomAndPick, RebuyStalePlan, RebuyBadSlot, BleedingChoice, RoundTrip,
                 })
        {
            try { t(); }
            catch (Exception ex) { Check(false, t.Method.Name + " 도중 오류 " + ex.GetType().Name + ": " + ex.Message); }
            BaseContent.Register(); // 모드 흉내로 바꾼 자료를 되돌린다
        }
    }

    static void Patch(string op, string table, string id, string field = null, string value = null, string from = null)
    {
        string err = DataPatcher.Apply(new ModPatch { Op = op, Table = table, Id = id, Field = field, Value = value, From = from });
        Check(err == null, "모드 줄 적용 " + err);
    }

    static void Fill(GridInventory g, string id = "med_bandage") { while (g.TryAdd(ItemDatabase.Create(id))) { } }

    static PlayerProfile Reload(PlayerProfile p) => ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));

    static int CountAll(PlayerProfile p, string id)
    {
        int n = p.Stash.CountOf(id) + p.Loadout.CountCarried(id);
        foreach (var s in p.Loadout.Slots) if (s?.Def.Id == id) n++;
        return n;
    }

    // ── 가방 화면 ──

    static void QuickMoveCopies()
    {
        // 배낭 없이 나가 장비 칸의 권총을 Ctrl+클릭하면 칸에도 주머니에도 남았다
        var lo = new Loadout();
        var gun = ItemDatabase.Create("wpn_hg_t1");
        lo.Equip(EquipSlot.Primary1, gun);
        ItemMoves.QuickCarried(lo, gun, null);
        int places = (lo.SlotOf(gun).HasValue ? 1 : 0) + lo.Pockets.Items.Count(x => x == gun);
        Check(places == 1, "배낭 없이 장비 칸을 빠른 이동해도 한 곳에만 있음 " + places);
        var bag = ItemDatabase.Create("bag_small");
        lo.Equip(EquipSlot.Backpack, bag);
        var med = ItemDatabase.Create("med_bandage");
        lo.Secure.TryAdd(med);
        Check(ItemMoves.QuickCarried(lo, med, lo.Secure) && lo.Secure.Items.Count == 0, "보안 상자에서 빠른 이동");
        Check(ItemMoves.QuickCarried(lo, med, med.Owner) && med.Owner == bag.Contents, "주머니에서 배낭으로");
        Check(ItemMoves.QuickCarried(lo, med, med.Owner) && med.Owner == lo.Pockets, "배낭에서 주머니로");
    }

    static void AttachCopies()
    {
        // 아래 자리의 손전등을 식칼(총검)로 바꾸려는데 둘 곳이 없으면, 되돌리면서 식칼이 총과 3번 칸 두 곳에 남았다
        var lo = new Loadout();
        var gun = ItemDatabase.Create("wpn_ar_t2");
        var light = ItemDatabase.Create("att_light");
        gun.AttachAt(light, AttachmentSlot.Rail1);
        if (WeaponRules.RailCount(gun) < 2) gun.Attach(ItemDatabase.Create("att_hg_std"));
        Check(WeaponRules.RailCount(gun) >= 2, "옆 자리가 열린 총");
        var knife = ItemDatabase.Create("mel_kitchen");
        lo.Equip(EquipSlot.Melee, knife);
        var res = ItemMoves.Attach(lo, gun, knife, _ => false);
        Check(res == ItemMoves.AttachResult.NoRoom, "둘 곳이 없으면 바꾸지 않음");
        int places = (lo.SlotOf(knife).HasValue ? 1 : 0) + (gun.SlotOfAttachment(knife).HasValue ? 1 : 0);
        Check(places == 1 && gun.GetAttachment(AttachmentSlot.Rail1) == light, "되돌리면 식칼은 한 곳에만 있고 손전등은 제자리 " + places);
        // 둘 곳이 있으면 바뀐다
        var bag = new GridInventory(3, 3);
        Check(ItemMoves.Attach(lo, gun, knife, bag.TryAdd) == ItemMoves.AttachResult.Done && !lo.SlotOf(knife).HasValue
              && gun.GetAttachment(AttachmentSlot.Rail1) == knife && bag.Items.Contains(light), "둘 곳이 있으면 바꿔 끼움");
    }

    static void SellGone()
    {
        // 메뉴를 열어 둔 채 선물로 준 물건을 다시 팔 수 있었다
        var p = PlayerProfile.CreateNew();
        var t = Trader.CreateAll()[0];
        var it = ItemDatabase.Create("val_dollhead");
        p.Stash.TryAdd(it);
        Check(ItemMoves.Exists(p.Loadout, it), "창고의 물건은 있음");
        p.Stash.Remove(it);
        Check(!ItemMoves.Exists(p.Loadout, it), "건네준 물건은 없음");
        long m = p.Money;
        Check(t.Sell(p, it) == 0 && p.Money == m, "이미 없는 물건은 팔리지 않음");
        var worn = p.Loadout.Get(EquipSlot.Primary2);
        Check(ItemMoves.Exists(p.Loadout, worn) && t.Sell(p, worn) > 0, "장비 칸의 물건은 팔림");
    }

    // ── 보상 ──

    static void RewardOverStack()
    {
        // 섬광탄 4개 보상(한 묶음 3개)이 3개만 들어왔다
        foreach (var q in QuestDatabase.All)
        {
            if (q.RewardItems.Count == 0) continue;
            var p = PlayerProfile.CreateNew();
            p.Stash.Clear();
            QuestLogic.StateOf(p, q.Id).Status = QuestStatus.ReadyToClaim;
            Check(QuestLogic.Claim(p, q), "보상 받기 " + q.Id);
            foreach (var kv in q.RewardItems)
                Check(p.Stash.CountOf(kv.Key) == kv.Value, "보상 수 " + q.Id + " " + kv.Key + " " + p.Stash.CountOf(kv.Key) + "/" + kv.Value);
        }
    }

    // ── 저장 ──

    static void LoadFullStash()
    {
        // 창고가 가득 찬 채 배낭이 없어지면(모드) 그 안의 물건이 말없이 사라졌다
        Patch("copy", "items", "bag_mod", from: "bag_tactical");
        var p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        var bag = ItemDatabase.Create("bag_mod");
        bag.Contents.TryAdd(ItemDatabase.Create("val_core"));
        p.Loadout.Equip(EquipSlot.Backpack, bag);
        p.Loadout.Pockets.Clear();
        Fill(p.Stash);
        Fill(p.Loadout.Pockets);
        var save = ProfileSerializer.ToSave(p);
        Patch("remove", "items", "bag_mod");
        var r = ProfileSerializer.FromSave(save);
        Check(CountAll(r, "val_core") == 1, "창고가 차도 물건이 사라지지 않음 (빈 보안 상자로)");
        Check(CountAll(r, "med_bandage") == CountAll(p, "med_bandage"), "다른 물건도 그대로");
        // 어디에도 자리가 없으면 값으로 받는다
        Patch("copy", "items", "bag_mod", from: "bag_tactical");
        Fill(p.Loadout.Secure);
        save = ProfileSerializer.ToSave(p);
        Patch("remove", "items", "bag_mod");
        r = ProfileSerializer.FromSave(save);
        Check(CountAll(r, "val_core") == 1 || r.Money > p.Money, "둘 곳이 전혀 없으면 돈으로 받음");

        // 자리를 잃은 물건이 뒤에 읽는 물건의 자리를 차지하지 않는다
        p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        var rifle = ItemDatabase.Create("wpn_ar_t2");
        p.Stash.TryPlace(rifle, 0, 0, false);
        save = ProfileSerializer.ToSave(p);
        save.items.Insert(0, new ItemSave { uid = 900001, id = "val_core", count = 1, where = "room:없는 방" });
        r = ProfileSerializer.FromSave(save);
        var back = r.Stash.Find(x => x.Def.Id == "wpn_ar_t2");
        Check(back != null && back.X == 0 && back.Y == 0 && r.Stash.CountOf("val_core") == 1, "제자리가 있는 물건은 제자리에");
        BaseContent.Register();
    }

    static void LoadSameSlot()
    {
        var p = PlayerProfile.CreateNew();
        var s = ProfileSerializer.ToSave(p);
        s.items.Add(new ItemSave { uid = 900002, id = "wpn_ar_t2", count = 1, durability = 80, where = "slot:1" });
        var r = ProfileSerializer.FromSave(s);
        Check(CountAll(r, "wpn_ar_t2") == 1 && CountAll(r, "wpn_hg_t1") == 1, "한 칸에 둘이 적힌 저장도 둘 다 살림");
    }

    static void LoadOldUses()
    {
        // 사용 횟수를 적지 않던 예전 저장: 진통제(4번)가 한 번 쓰면 없어졌다
        var s = ProfileSerializer.ToSave(PlayerProfile.CreateNew());
        foreach (var e in s.items) e.uses = 0;
        var r = ProfileSerializer.FromSave(s);
        var pk = r.Stash.Find(x => x.Def.Id == "med_painkiller");
        Check(pk != null && pk.UsesLeft == pk.Def.Medical.Uses, "사용 횟수가 없는 예전 저장은 새것으로 " + pk?.UsesLeft);
    }

    static void ModItemComesBack()
    {
        // 모드를 잠깐 끄고 켜면 모드 물건이 영영 사라졌다
        Patch("copy", "items", "wpn_mod", from: "wpn_ar_t2");
        Patch("copy", "items", "att_mod", from: "att_comp");
        var p = PlayerProfile.CreateNew();
        var gun = ItemDatabase.Create("wpn_mod");
        gun.Durability = 55f;
        gun.Attach(ItemDatabase.Create("att_dot"));
        p.Stash.TryAdd(gun);
        p.Loadout.Get(EquipSlot.Primary2).Attach(ItemDatabase.Create("att_mod"));
        var save = ProfileSerializer.ToSave(p);
        BaseContent.Register(); // 모드를 끈 채 켬
        var off = ProfileSerializer.FromSave(save);
        Check(CountAll(off, "wpn_mod") == 0 && off.Stash.CountOf("att_dot") == 1, "모드를 끄면 모드 총은 없고 부착물은 창고로");
        // 없는 물건을 실은 채 죽거나 저장을 되풀이해도 그대로 맡아 둔다
        off.Loadout.LoseOnDeath();
        off = Reload(Reload(off));
        Patch("copy", "items", "wpn_mod", from: "wpn_ar_t2");
        Patch("copy", "items", "att_mod", from: "att_comp");
        var on = Reload(off);
        var back = on.Stash.Find(x => x.Def.Id == "wpn_mod");
        Check(back != null && back.Durability == 55f && CountAll(on, "wpn_mod") == 1, "모드를 다시 켜면 모드 총이 창고로 돌아옴");
        Check(CountAll(on, "att_mod") == 1 && CountAll(on, "att_dot") == 1, "모드 부착물도 하나씩만 돌아옴");
        Check(CountAll(Reload(on), "wpn_mod") == 1, "돌아온 뒤 다시 저장해도 늘지 않음");
        var uids = new HashSet<int>();
        bool unique = true;
        foreach (var e in ProfileSerializer.ToSave(on).items) unique &= uids.Add(e.uid);
        Check(unique, "돌아온 물건의 고유 번호가 겹치지 않음");
        BaseContent.Register();
    }

    static void ModQuestComesBack()
    {
        // 모드를 끄고 켜면 이미 받은 모드 임무 보상을 다시 받을 수 있었다
        Patch("copy", "quests", "q_mod", from: "q_first_steps");
        var p = PlayerProfile.CreateNew();
        QuestLogic.StateOf(p, "q_mod").Status = QuestStatus.Done;
        var save = ProfileSerializer.ToSave(p);
        BaseContent.Register();
        var off = ProfileSerializer.FromSave(save);
        Check(!off.Quests.Exists(x => x.Id == "q_mod"), "모드를 끄면 모드 임무가 보이지 않음");
        save = ProfileSerializer.ToSave(off);
        Patch("copy", "quests", "q_mod", from: "q_first_steps");
        Check(QuestLogic.StateOf(ProfileSerializer.FromSave(save), "q_mod").Status == QuestStatus.Done, "모드를 다시 켜도 마친 임무는 마친 채로");
        BaseContent.Register();
    }

    static void QuestCountLowered()
    {
        // 필요한 수가 줄면(판 올림·모드) 이미 다 낸 납품 임무가 끝나지 않고 멈췄다
        var p = PlayerProfile.CreateNew();
        var st = QuestLogic.StateOf(p, "q_wires");
        st.Status = QuestStatus.Active;
        st.Progress = 3;
        var save = ProfileSerializer.ToSave(p);
        Patch("set", "quests", "q_wires", "Count", "2");
        var r = ProfileSerializer.FromSave(save);
        var q = QuestDatabase.Get("q_wires");
        Check(QuestLogic.StateOf(r, "q_wires").Status == QuestStatus.ReadyToClaim && QuestLogic.Claim(r, q), "필요한 수가 줄면 보상 받기로 " + QuestLogic.StateOf(r, "q_wires").Status);
        BaseContent.Register();
    }

    static void RoundTrip()
    {
        // 저장하고 다시 불러온 뒤 아무것도 달라지지 않는다
        var p = PlayerProfile.CreateNew();
        var gun = ItemDatabase.Create("wpn_ar_t2");
        gun.Attach(ItemDatabase.Create("att_hg_long"));
        gun.Attach(ItemDatabase.Create("att_mag"));
        gun.Attach(ItemDatabase.Create("att_ugl"));
        gun.LoadedAmmo = gun.Weapon.MagazineSize;
        gun.LoadedAmmoId = "ammo_556_ap";
        gun.Insured = true;
        p.Stash.TryAdd(gun);
        var bag = ItemDatabase.Create("bag_tactical");
        bag.Contents.TryAdd(ItemDatabase.Create("crop_veg", 3));
        p.Stash.TryAdd(bag);
        p.Loadout.Secure.TryAdd(ItemDatabase.Create("val_core"));
        string a = Text(p), b = Text(Reload(p));
        Check(a == b, "저장하고 다시 불러와도 그대로");
    }

    static string Text(PlayerProfile p)
        => string.Join("\n", ProfileSerializer.ToSave(p).items.Select(e =>
            string.Join(",", e.uid, e.id, e.count, e.durability, e.ammo, e.ammoId, e.ins, e.uses, e.x, e.y, e.rot, e.where, e.aslot)).OrderBy(x => x));

    // ── 모드로 없어진 것 ──

    static void QuestEmptyText()
    {
        // 모드가 앞 임무·지역을 빈 글자로 비우면 임무가 영영 열리지 않거나 세지지 않았다
        Patch("set", "quests", "q_cull", "RequiresQuest", "");
        Patch("set", "quests", "q_cull", "MapId", "");
        var p = PlayerProfile.CreateNew();
        QuestLogic.Refresh(p);
        Check(QuestLogic.StateOf(p, "q_cull").Status == QuestStatus.Active, "앞 임무를 비우면 바로 열림");
        QuestLogic.OnRaidEnded(p, "woods", true, 99, 0);
        Check(QuestLogic.StateOf(p, "q_cull").Status == QuestStatus.ReadyToClaim, "지역을 비우면 아무 지역에서나");
        BaseContent.Register();
        // 앞 임무가 지워졌으면 뒤 임무가 막히지 않는다
        Patch("remove", "quests", "q_first_steps");
        p = PlayerProfile.CreateNew();
        QuestLogic.Refresh(p);
        Check(QuestLogic.StateOf(p, "q_cull").Status == QuestStatus.Active, "앞 임무가 지워지면 뒤 임무가 열림");
        BaseContent.Register();
    }

    static void MissingContent()
    {
        // 모드가 물건을 지우면 그 물건을 파는 상인 탭이 오류로 그려지지 않았고, 그 물건이 드는 시설·임무가 막혔다
        foreach (var id in new[] { "med_kit", "mat_bolts", "mat_wire", "val_dollhead" }) Patch("remove", "items", id);
        Patch("remove", "maps", "woods");
        var notes = ContentRegistry.Tidy();
        Check(notes.Count > 0, "무엇을 정리했는지 알림");
        bool Has(string id) => ItemDatabase.Get(id) != null;
        Check(TraderDatabase.All.All(t => t.Offers.Count > 0 && t.Offers.All(o => Has(o.ItemId))), "없어진 물건은 팔지 않음");
        Check(HideoutDatabase.Recipes.All(r => Has(r.OutputId) && r.Inputs.All(kv => Has(kv.Key))), "없어진 물건의 제작법은 없음");
        Check(HideoutDatabase.Stations.All(s => s.Levels.All(l => l.Items.All(kv => Has(kv.Key)))), "시설이 없어진 물건을 달라고 하지 않음");
        Check(QuestDatabase.All.All(q => q.RewardItems.All(kv => Has(kv.Key)) && (q.Goal != QuestGoal.Deliver || Has(q.ItemId))), "임무가 없어진 물건을 달라거나 주지 않음");
        Check(QuestDatabase.All.All(q => string.IsNullOrEmpty(q.MapId) || MapDatabase.Find(q.MapId) != null), "없어진 지역의 임무는 없음");
        Check(CompanionDatabase.All.All(c => c.JoinItems.Concat(c.StoryItems).All(kv => Has(kv.Key)) && (string.IsNullOrEmpty(c.RequiredMap) || MapDatabase.Find(c.RequiredMap) != null)), "동료도 없어진 것을 조건으로 걸지 않음");
        Check(DwellingDatabase.Rooms.All(r => r.Items.All(kv => Has(kv.Key))), "방도 없어진 물건을 달라고 하지 않음");
        var p = PlayerProfile.CreateNew();
        QuestLogic.StateOf(p, "q_first_steps").Status = QuestStatus.ReadyToClaim;
        Check(QuestLogic.Claim(p, QuestDatabase.Get("q_first_steps")), "보상 물건이 없어져도 보상 받기가 됨");
        BaseContent.Register();
        Check(ContentRegistry.Tidy().Count == 0, "모드가 없으면 정리할 것이 없음");
    }

    static void NoMapForLevel()
    {
        // 첫 지역을 모드가 지우면 일일 의뢰를 만들다 오류가 나 출격에서 돌아오지 못했다
        Patch("remove", "maps", "factory");
        for (int day = 20000; day < 20030; day++) Check(Dailies.Generate(day, 1).Count == Dailies.PerDay, "갈 수 있는 지역이 없어도 일일 의뢰");
        BaseContent.Register();
    }

    static void MissingHardcodedItems()
    {
        // 코드가 이름으로 부르는 물건을 모드가 지웠을 때: 출격 단추에서 오류가 나며 원래 장비를 잃었다
        foreach (var id in new[] { "med_bandage", "med_painkiller", "crop_veg", "arm_body_t1", "arm_head_t1", "wpn_smg_t2", "wpn_sg_t2", "wpn_ar_t2", "ammo_9" }) Patch("remove", "items", id);
        ContentRegistry.Tidy();
        var p = PlayerProfile.CreateNew();
        p.StationLevels[(int)StationType.Infirmary] = 5;
        HideoutLogic.GiveRaidSupplies(p);
        Check(true, "없어진 지원품은 건너뜀");
        p.StationLevels[(int)StationType.Garden] = 5;
        HideoutLogic.StartGarden(p);
        p.Stats.Raids++;
        Check(HideoutLogic.CollectGarden(p) == 1 && p.Stash.CountOf("crop_rare") == 1, "없어진 작물만 빼고 거둠");
        var mine = p.Loadout.Get(EquipSlot.Melee);
        for (int i = 0; i < 40; i++)
        {
            var held = OperatorRun.Begin(p, new Random(i), 0);
            Check(p.Loadout.HasAnyGun, "임시 대원은 남은 총을 듦");
            OperatorRun.Finish(p, held, false, TraderDatabase.All[0]);
        }
        Check(p.Loadout.Get(EquipSlot.Melee) == mine, "내 장비는 그대로");
        Patch("remove", "items", "wpn_hg_t1");
        p.Loadout.Clear(); p.Stash.Clear(); p.Money = 0;
        p.GrantReliefIfBroke();
        BaseContent.Register();
    }

    static void GhostRoomAndPick()
    {
        // 동료에게 내준 방을 모드가 지우면, 새 방을 내줘도 방이 없는 것으로 셈했다
        var p = PlayerProfile.CreateNew();
        var c = CompanionDatabase.All[0];
        CompanionLogic.StateOf(p, c.Id).Joined = true;
        p.RoomOwner["없어진 방"] = c.Id;
        var room = DwellingDatabase.Rooms.First(r => r.Kind == RoomKind.Living);
        p.RestoredRooms.Add(room.Id);
        Check(DwellingLogic.AssignRoom(p, room, c.Id) == DwellingLogic.Result.Ok && DwellingLogic.RoomOfCompanion(p, c.Id) == room, "없어진 방 대신 새 방을 씀");

        // 없어진 동료가 출격 지원 자리를 차지해, 고른 동료가 대신 빠졌다
        p = PlayerProfile.CreateNew();
        var able = CompanionDatabase.All.Where(x => !string.IsNullOrEmpty(x.SupportItem)).Take(3).ToList();
        foreach (var x in able) { var s = CompanionLogic.StateOf(p, x.Id); s.Joined = true; s.Trust = 1500; }
        CompanionLogic.TogglePick(p, able[0]);
        CompanionLogic.TogglePick(p, able[1]);
        p.SupportPicks.Add("없어진 동료");
        CompanionLogic.TogglePick(p, able[2]);
        Check(able.All(x => p.SupportPicks.Contains(x.Id)), "없어진 동료는 지원 자리를 차지하지 않음");
    }

    // ── 시계 ──

    static void ClockTurnedBack()
    {
        // 컴퓨터 시계가 앞서 있다가 바로잡히면 재입고·임시 대원·발전기가 그 시각까지 멈췄다
        long ahead = 2_000_000_000, now = ahead - 400 * 86400;
        var p = PlayerProfile.CreateNew();
        Trader.Restock(p, ahead);
        p.StockBought["x"] = 1;
        Trader.Restock(p, now);
        Check(p.StockBought.Count == 0 && p.RestockAt == now + Trader.RestockSeconds, "시계가 뒤로 가도 재입고");
        p.StockBought["x"] = 1;
        Trader.Restock(p, now + 10);
        Check(p.StockBought.Count == 1, "재입고 간격은 그대로 지킴");
        p.OperatorReadyAt = ahead + OperatorRun.CooldownSeconds;
        Check(OperatorRun.IsReady(p, now), "시계가 뒤로 가도 임시 대원 출격");
        p.OperatorReadyAt = now + OperatorRun.CooldownSeconds;
        Check(OperatorRun.SecondsLeft(p, now) == OperatorRun.CooldownSeconds && !OperatorRun.IsReady(p, now + 1), "대기 시간은 그대로 지킴");
        p.StationLevels[(int)StationType.Generator] = 1;
        p.GeneratorSince = ahead;
        Check(HideoutLogic.StartGenerator(p, now) && HideoutLogic.GeneratorPending(p, now + 3600) == 1500, "시계가 뒤로 가도 발전기가 다시 돔");
        Check(!HideoutLogic.StartGenerator(p, now + 3600) && p.GeneratorSince == now, "돌고 있는 발전기는 그대로");
    }

    // ── 출격과 은신처 ──

    static void ReliefGunInBag()
    {
        // 배낭에 총을 넣어 온 대원에게도 구호 물자를 주었다
        var p = PlayerProfile.CreateNew();
        p.Money = 0;
        p.Stash.Clear();
        p.Loadout.Unequip(EquipSlot.Primary2);
        p.Loadout.BackpackGrid.TryAdd(ItemDatabase.Create("wpn_hg_t2"));
        Check(!p.GrantReliefIfBroke(), "배낭에 총이 있으면 구호 물자 없음");
        p.Loadout.BackpackGrid.Clear();
        Check(p.GrantReliefIfBroke() && !p.GrantReliefIfBroke(), "총이 없으면 한 번 받음");
    }

    static void ReliefAfterQuit()
    {
        // 출격 중에 게임을 끄면 장비를 잃고도 구호 물자를 받지 못해 빈손으로 남았다
        var p = PlayerProfile.CreateNew();
        p.Money = 0;
        p.Stash.Clear();
        RaidLoss.Quit(p, null, new Random(1), Trader.CreateAll());
        Check(p.Stats.Deaths == 1 && p.Stats.Raids == 1 && p.Stash.CountOf("wpn_hg_t1") == 1, "출격 중에 꺼도 빈털터리면 구호 물자");
        // 임시 대원으로 나갔으면 원래 장비는 그대로
        p = PlayerProfile.CreateNew();
        var gun = p.Loadout.Get(EquipSlot.Primary2);
        var held = OperatorRun.Begin(p, new Random(2), 0);
        RaidLoss.Quit(p, held, new Random(3), Trader.CreateAll());
        Check(p.Loadout.Get(EquipSlot.Primary2) == gun && p.Stats.Deaths == 1, "임시 대원 출격 중에 꺼도 내 장비는 그대로");
    }

    static void LevelUpOpensQuests()
    {
        // 일일 의뢰나 유물 해독으로 등급이 오르면 새 임무가 다음 출격까지 열리지 않았다
        PlayerProfile Ready()
        {
            var p = PlayerProfile.CreateNew();
            QuestLogic.StateOf(p, "q_cull").Status = QuestStatus.Done;
            p.Experience = PlayerProfile.XpForLevel(2) - 1;
            QuestLogic.Refresh(p);
            Check(QuestLogic.StateOf(p, "q_foreman").Status == QuestStatus.Locked, "등급이 모자라 잠긴 임무");
            return p;
        }
        var a = Ready();
        Dailies.Refresh(a, 20000L * 86400);
        a.DailyProgress[0] = Dailies.TasksOf(a)[0].Count;
        Check(Dailies.Claim(a, 0) && QuestLogic.StateOf(a, "q_foreman").Status == QuestStatus.Active, "일일 의뢰로 등급이 오르면 임무가 바로 열림");
        var b = Ready();
        var rel = RelicLogic.AllRelics().First();
        b.StationLevels[(int)StationType.Study] = 5;
        b.Stash.TryAdd(new ItemInstance(rel));
        Check(RelicLogic.Decode(b, rel) == RelicLogic.Result.Ok && QuestLogic.StateOf(b, "q_foreman").Status == QuestStatus.Active, "유물 해독으로 등급이 오르면 임무가 바로 열림");
    }

    static void RebuyStalePlan()
    {
        // 계획을 세운 뒤 상인에게서 먼저 사 버리면 재고보다 많이 샀다
        var p = PlayerProfile.CreateNew();
        p.Money = 1_000_000;
        var shop = new Trader { Id = "test_shop" };
        shop.Offers.Add(new TraderOffer { ItemId = "med_kit", Price = 100, Stock = 2 });
        var shops = new List<Trader> { shop };
        p.LastKit.Clear();
        p.LastKit.Add(new KitEntry { Id = "med_kit", Count = 2 });
        var plan = Rebuy.Plan(p, shops);
        int had = CountAll(p, "med_kit");
        Check(shop.Buy(p, shop.Offers[0]) == Trader.BuyResult.Ok && Rebuy.Execute(p, plan), "계획 뒤에 하나를 먼저 삼");
        Check(CountAll(p, "med_kit") == had + 2, "재고 2개보다 많이 사지 못함 " + (CountAll(p, "med_kit") - had));
    }

    static void RebuyBadSlot()
    {
        var p = PlayerProfile.CreateNew();
        p.Money = 1_000_000;
        p.Experience = PlayerProfile.XpForLevel(10);
        p.LastKit.Clear();
        p.LastKit.Add(new KitEntry { AttachTo = 42, Id = "att_comp" });
        Check(Rebuy.Execute(p, Rebuy.Plan(p, Trader.CreateAll())) && p.Stash.CountOf("att_comp") == 1, "칸 번호가 이상한 장비 목록은 창고로");
    }

    static void BleedingChoice()
    {
        // 심한 출혈과 가벼운 출혈이 함께 있고 붕대뿐이면 지혈 키가 듣지 않았다
        var h = new HealthModel();
        h[BodyPartType.LeftArm].Bleeding = BleedLevel.Heavy;
        h[BodyPartType.RightArm].Bleeding = BleedLevel.Light;
        var g = new GridInventory(4, 4);
        var band = ItemDatabase.Create("med_bandage");
        g.TryAdd(band);
        Check(MedicalLogic.PickForBleeding(h, g.Find) == band, "지혈대가 없으면 붕대로 가벼운 출혈이라도");
        var tq = ItemDatabase.Create("med_tourniquet");
        g.TryAdd(tq);
        Check(MedicalLogic.PickForBleeding(h, g.Find) == tq, "심한 출혈 먼저");
        h[BodyPartType.RightArm].Bleeding = BleedLevel.None;
        g.Remove(tq);
        Check(MedicalLogic.PickForBleeding(h, g.Find) == null, "심한 출혈뿐이면 붕대는 소용없음");
    }
}
