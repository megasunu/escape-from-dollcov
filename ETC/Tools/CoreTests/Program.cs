using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using Dollcov.Core;
using Dollcov.Core.Appearance;
using Dollcov.Core.Enemies;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Dollcov.Data;

// 게임 규칙 자동 검사. 유니티 없이 실행된다.
static class Program
{
    static int s_Fail, s_Pass;

    static void Check(bool cond, string name)
    {
        if (cond) Interlocked.Increment(ref s_Pass);
        else { Interlocked.Increment(ref s_Fail); Console.WriteLine("실패: " + name); }
    }

    static int Main(string[] args)
    {
        BaseContent.Register();
        // 지도만 고칠 때 빨리 돌려 보는 용도
        if (args.Length > 0 && args[0] == "maps")
        {
            PlanTests();
            Console.WriteLine($"지도 검사만: 통과 {s_Pass}, 실패 {s_Fail}");
            return s_Fail > 0 ? 1 : 0;
        }
        SoundSpaceTests.Run(Check);
        ExpressionTests.Run(Check);
        FirstStepsTests.Run(Check);
        NoteTests.Run(Check);
        FurnitureTests.Run(Check);
        GearTests.Run(Check);
        IconTests.Run(Check);
        MapScreenTests.Run(Check);
        AmbienceTests.Run(Check);
        SmallSoundTests.Run(Check);
        SkyTests.Run(Check);
        LivingTests.Run(Check);
        GridTests();
        StackTests();
        HealthTests();
        ProfileTests();
        TraderTests();
        LootTests();
        AttachmentTests();
        OperatorTests();
        FoodTests();
        BossTests();
        WeightTests();
        SecureTests();
        AmmoTests();
        InsuranceTests();
        SkillTests();
        SortTests();
        RebuyTests();
        BugFixTests();
        AchievementTests();
        RepairTests();
        DailyTests();
        StockTests();
        GeneratorTests();
        AuditFixTests();
        MoneyLoopTests();
        CompanionTests();
        DwellingTests();
        LayoutTests();
        CompanionRoamTests.Run(Check);
        FurnitureMoveTests.Run(Check);
        MedicalTests();
        ProgressTests();
        ContentTests();
        ModTests();
        BodyTests();
        SkeletonTests();
        TacticsTests();
        EnemyLaneTests.Run(Check);
        CloseQuartersTests.Run(Check);
        SaveGuardTests();
        WeaponClassTests();
        RuleGapTests();
        ArmorSlotTests();
        OutfitTests();
        MeleeWeaponTests();
        WeaponSlotTests();
        MeleeKeyTests();
        BayonetTests();
        AttachmentSlotTests();
        AccuracyHeatTests();
        AmmoKindTests();
        if (args.Length == 0 || args[0] != "rest") PlanTests();   // rest: 지도 검사는 다른 프로세스가 함께 돌린다 (compile_check.sh)
        PlanLookup.Run(Check);
        DayClockTests();
        WeatherTests();
        HideoutBackdropTests.Run(Check);
        HideoutDecorTests.Run(Check);
        HideoutLifeTests.Run(Check);
        HideoutYardTests.Run(Check);
        BugHuntTests.Run(Check);
        CombatBugTests.Run(Check);
        EnemyLifeTests.Run(Check);
        NewBugTests.Run(Check);
        FarTests.Run(Check);
        LandmarkTests.Run(Check);
        HiddenBugTests.Run(Check);
        VeilShaderTests.Run(Check);
        Console.WriteLine($"통과 {s_Pass}, 실패 {s_Fail}");
        return s_Fail == 0 ? 0 : 1;
    }

    static void GridTests()
    {
        var g = new GridInventory(4, 4);
        var rifle = ItemDatabase.Create("wpn_ar_t2"); // 4x2
        Check(g.TryPlace(rifle, 0, 0, false), "소총 배치");
        var mk = ItemDatabase.Create("wpn_smg_t2"); // 3x2
        Check(!g.CanPlace(mk, 0, 1, false), "겹침 거부");
        Check(g.TryPlace(mk, 0, 2, false), "아래 배치");
        Check(g.GetAt(3, 1) == rifle, "칸 조회");
        var bag = ItemDatabase.Create("bag_small"); // 3x3
        Check(!g.TryAdd(bag), "공간 부족");
        var sg = ItemDatabase.Create("wpn_sg_t2"); // 4x1
        var g2 = new GridInventory(1, 4);
        Check(g2.TryAdd(sg) && sg.Rotated, "회전 자동 배치");
        // 배낭을 자기 안에 넣지 않기
        var b = ItemDatabase.Create("bag_tactical");
        Check(!b.Contents.TryAdd(b), "자기 자신에 넣기 거부");
        g.Remove(rifle);
        Check(rifle.Owner == null && g.GetAt(0, 0) == null, "제거");
    }

    static void StackTests()
    {
        var g = new GridInventory(2, 1);
        Check(g.TryAdd(ItemDatabase.Create("ammo_9", 50)), "탄 넣기");
        Check(g.TryAdd(ItemDatabase.Create("ammo_9", 30)), "탄 합치기");
        Check(g.CountOf("ammo_9") == 80 && g.Items.Count == 2, "묶음 분할 " + g.CountOf("ammo_9") + "/" + g.Items.Count);
        Check(g.Consume("ammo_9", 70) == 70 && g.CountOf("ammo_9") == 10, "소모");
        var bag = ItemDatabase.Create("bag_small");
        bag.Contents.TryAdd(ItemDatabase.Create("ammo_9", 20));
        var outer = new GridInventory(5, 5);
        outer.TryAdd(bag);
        Check(outer.CountOf("ammo_9") == 20, "중첩 세기");
        Check(outer.Consume("ammo_9", 25) == 20, "중첩 소모");
    }

    static void HealthTests()
    {
        var rng = new Random(1);
        Func<float> r = () => (float)rng.NextDouble();
        var h = new HealthModel();
        h.ApplyDamage(BodyPartType.LeftArm, 100, r, false);
        Check(h[BodyPartType.LeftArm].Destroyed && !h.IsDead, "팔 파괴");
        Check(h[BodyPartType.Chest].Current < 85, "피해 전이");
        var h2 = new HealthModel();
        var res = h2.ApplyDamage(BodyPartType.Head, 40, r, false);
        Check(res.Killed && h2.IsDead, "머리 치명상");
        var h3 = new HealthModel();
        h3[BodyPartType.Stomach].Bleeding = BleedLevel.Heavy;
        float before = h3.Total;
        h3.Tick(5);
        Check(h3.Total < before, "출혈 피해");
        Check(h3.StopBleeding(false, true) && !h3.IsBleeding, "지혈");
        h3.Heal(1000);
        Check(Math.Abs(h3.Total - h3.TotalMax) < 0.01f, "회복");
        h3[BodyPartType.LeftLeg].Fractured = true;
        Check(h3.MovementMultiplier < 1 && !h3.CanSprint, "골절 감속");
        h3.PainkillerTime = 10;
        Check(h3.CanSprint, "진통제");
    }

    static void ProfileTests()
    {
        var p = PlayerProfile.CreateNew();
        Check(p.Loadout.Get(EquipSlot.Primary2)?.Def.Id == "wpn_hg_t1", "시작 권총은 2번 주무기 칸");
        Check(p.Loadout.Get(EquipSlot.Melee)?.Def.Id == "mel_kitchen", "시작 식칼은 3번 근접 무기 칸");
        p.Loadout.BackpackGrid.TryAdd(ItemDatabase.Create("val_core"));
        var save = ProfileSerializer.ToSave(p);
        var q = ProfileSerializer.FromSave(save);
        Check(q.Money == p.Money, "돈 보존");
        Check(q.Loadout.BackpackGrid != null && q.Loadout.BackpackGrid.CountOf("val_core") == 1, "배낭 내용 보존");
        Check(q.Stash.Items.Count == p.Stash.Items.Count, "창고 보존");
        Check(q.Loadout.CountCarried("ammo_9") == 45, "탄 보존");
        Check(p.Loadout.ConsumeCarried("ammo_9", 10) == 10, "소지 탄 소모");
    }

    static void TraderTests()
    {
        var p = PlayerProfile.CreateNew();
        var t = TraderDatabase.Get("mira");
        long m = p.Money;
        var offer = t.Offers.Find(o => o.ItemId == "med_bandage");
        Check(t.Buy(p, offer) == Trader.BuyResult.Ok && p.Money == m - offer.Price, "구매");
        var item = p.Stash.Find(i => i.Def.Id == "wpn_smg_t2");
        int price = t.Sell(p, item);
        Check(price > 0 && item.Owner == null, "판매");
        p.Money = 0;
        Check(t.Buy(p, offer) == Trader.BuyResult.NoMoney, "돈 부족");

        // 신뢰도
        var g = TraderDatabase.Get("kasha");
        var q = PlayerProfile.CreateNew();
        Check(g.LoyaltyOf(q) == 1, "신뢰도 1단계 시작");
        var ar = g.Offers.Find(o => o.ItemId == "wpn_ar_t2");
        q.Experience = PlayerProfile.XpForLevel(3);
        q.Money = 10_000_000;
        Check(g.Buy(q, ar) == Trader.BuyResult.LowLoyalty, "신뢰도 부족");
        var mk = g.Offers.Find(o => o.ItemId == "ammo_556");
        while (g.SpentBy(q) < Trader.LoyaltySpend[2]) if (g.Buy(q, mk) != Trader.BuyResult.Ok) break;
        Check(g.LoyaltyOf(q) == 2 && g.Buy(q, ar) == Trader.BuyResult.Ok, "신뢰도 2단계 구매");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(q));
        Check(g.SpentBy(r) == g.SpentBy(q), "구매액 저장");
        // 종류별 매입가: 총은 총포상이 더 비싸게
        var gun = ItemDatabase.Create("wpn_smg_t2");
        var all = Trader.CreateAll();
        var kq = PlayerProfile.CreateNew();
        kq.Experience = PlayerProfile.XpForLevel(6);
        kq.Money = 10_000_000;
        var mira = TraderDatabase.Get("mira");
        var keyOffer = mira.Offers.Find(o => o.ItemId == "key_cache");
        Check(keyOffer != null && mira.Buy(kq, keyOffer) == Trader.BuyResult.LowLoyalty, "열쇠는 신뢰도 2단계");
        Check(Trader.BestBuyer(all, gun).Id == "kasha" && Trader.BestBuyer(all, ItemDatabase.Create("med_kit")).Id == "mira", "가장 비싼 상인");
    }

    static void MedicalTests()
    {
        var h = new HealthModel();
        var bandage = ItemDatabase.Create("med_bandage");
        Check(!MedicalLogic.IsUseful(h, bandage, out _), "건강할 때 붕대 불필요");
        h[BodyPartType.LeftArm].Bleeding = BleedLevel.Light;
        h[BodyPartType.Chest].Bleeding = BleedLevel.Light;
        Check(MedicalLogic.IsUseful(h, bandage, out _), "출혈 시 붕대 필요");
        Check(MedicalLogic.Apply(h, bandage) && !h.IsBleeding, "붕대로 모든 가벼운 출혈 지혈");
        h[BodyPartType.Stomach].Bleeding = BleedLevel.Heavy;
        Check(!MedicalLogic.IsUseful(h, ItemDatabase.Create("med_bandage"), out _), "붕대로 심한 출혈 불가");
        Check(MedicalLogic.IsUseful(h, ItemDatabase.Create("med_tourniquet"), out _), "지혈대로 심한 출혈");
        var kit = ItemDatabase.Create("med_kit");
        var rng = new Random(3);
        h.ApplyDamage(BodyPartType.Chest, 40, () => (float)rng.NextDouble(), false);
        float before = kit.Durability;
        Check(!MedicalLogic.Apply(h, kit) && kit.Durability < before, "구급상자 치료량 소모");
        var surgery = ItemDatabase.Create("med_surgery");
        h.ApplyDamage(BodyPartType.RightLeg, 200, () => 1f, false);
        Check(h[BodyPartType.RightLeg].Destroyed && MedicalLogic.IsUseful(h, surgery, out _), "파괴 부위 수술 가능");
        Check(!MedicalLogic.Apply(h, surgery) && !h[BodyPartType.RightLeg].Destroyed && surgery.UsesLeft == 1, "수술 1회 사용");
        var pk = ItemDatabase.Create("med_painkiller");
        MedicalLogic.Apply(h, pk);
        Check(h.HasPainkiller && pk.UsesLeft == 3, "진통제");
    }

    static void ProgressTests()
    {
        var p = PlayerProfile.CreateNew();
        Check(p.Level == 1, "시작 등급 1");
        Check(QuestLogic.StateOf(p, "q_first_steps").Status == QuestStatus.Active, "첫 임무 열림");
        Check(QuestLogic.StateOf(p, "q_cull").Status == QuestStatus.Locked, "다음 임무 잠김");
        QuestLogic.OnRaidEnded(p, "factory", true, 2, 0);
        Check(QuestLogic.StateOf(p, "q_first_steps").Status == QuestStatus.ReadyToClaim, "귀환 임무 달성");
        long money = p.Money;
        Check(QuestLogic.Claim(p, QuestDatabase.Get("q_first_steps")) && p.Money > money, "보상 수령");
        Check(QuestLogic.StateOf(p, "q_cull").Status == QuestStatus.Active, "후속 임무 열림");
        Check(QuestLogic.StateOf(p, "q_foreman").Status == QuestStatus.Locked, "선행 미완료 잠김");
        p.Stash.TryAdd(ItemDatabase.Create("val_dollhead"));
        p.Stash.TryAdd(ItemDatabase.Create("val_dollhead"));
        Check(QuestLogic.Deliver(p, QuestDatabase.Get("q_heads")) == 2, "납품 2개");
        Check(QuestLogic.StateOf(p, "q_heads").Progress == 2, "납품 진행");
        // 지도 지정 임무는 다른 지도에서 안 셈
        p.Experience = PlayerProfile.XpForLevel(6);
        QuestLogic.Refresh(p);
        QuestLogic.OnRaidEnded(p, "factory", true, 5, 0);
        QuestLogic.Claim(p, QuestDatabase.Get("q_cull"));
        QuestLogic.Refresh(p);
        QuestLogic.OnRaidEnded(p, "residential", false, 0, 1);
        Check(QuestLogic.StateOf(p, "q_foreman").Progress == 0, "다른 지도 정예 처치 무시");
        QuestLogic.OnRaidEnded(p, "factory", false, 0, 1);
        Check(QuestLogic.StateOf(p, "q_foreman").Status == QuestStatus.ReadyToClaim, "정예 처치");

        Check(PlayerProfile.LevelForXp(0) == 1 && PlayerProfile.LevelForXp(PlayerProfile.XpForLevel(3)) == 3, "등급 계산");

        // 시설과 제작
        var q = PlayerProfile.CreateNew();
        q.Money = 1000000;
        Check(HideoutLogic.Upgrade(q, StationType.Workbench) == HideoutLogic.Result.NoItems, "재료 부족");
        q.Stash.TryAdd(ItemDatabase.Create("mat_bolts", 5));
        Check(HideoutLogic.Upgrade(q, StationType.Workbench) == HideoutLogic.Result.Ok, "작업대 1단계");
        var recipe = HideoutDatabase.Recipes[0];
        Check(HideoutLogic.Craft(q, recipe) == HideoutLogic.Result.NoItems, "제작 재료 부족");
        q.Stash.TryAdd(ItemDatabase.Create("mat_powder", 2));
        int before = q.Stash.CountOf(recipe.OutputId);
        Check(HideoutLogic.Craft(q, recipe) == HideoutLogic.Result.Ok && q.Stash.CountOf(recipe.OutputId) == before + recipe.OutputCount, "제작 성공");
        Check(HideoutLogic.Upgrade(q, StationType.Storage) == HideoutLogic.Result.LowLevel, "등급 부족");
        q.Experience = PlayerProfile.XpForLevel(2);
        q.Stash.TryAdd(ItemDatabase.Create("mat_bolts", 5));
        int h = q.Stash.Height;
        Check(HideoutLogic.Upgrade(q, StationType.Storage) == HideoutLogic.Result.Ok && q.Stash.Height == h + 8, "창고 확장");

        var save = ProfileSerializer.ToSave(q);
        var r = ProfileSerializer.FromSave(save);
        Check(r.Stash.Height == q.Stash.Height && r.StationLevels[0] == 1 && r.Experience == q.Experience, "시설·경험치 저장");
        Check(r.Stash.Items.Count == q.Stash.Items.Count, "확장 창고 물건 보존");

        // 방어구 자리 셋: 머리·몸통·신발은 서로의 칸에 들어가지 않는다
        var headA = ItemDatabase.Get("arm_head_t1"); var bodyA = ItemDatabase.Get("arm_body_t1"); var feetA = ItemDatabase.Get("arm_feet_t1");
        Check(Loadout.Accepts(EquipSlot.Helmet, headA) && !Loadout.Accepts(EquipSlot.Armor, headA) && !Loadout.Accepts(EquipSlot.Boots, headA), "머리 방어구 칸");
        Check(Loadout.Accepts(EquipSlot.Armor, bodyA) && !Loadout.Accepts(EquipSlot.Helmet, bodyA) && !Loadout.Accepts(EquipSlot.Boots, bodyA), "몸통 방어구 칸");
        Check(Loadout.Accepts(EquipSlot.Boots, feetA) && !Loadout.Accepts(EquipSlot.Helmet, feetA) && !Loadout.Accepts(EquipSlot.Armor, feetA), "신발 칸");
        foreach (var m in MapDatabase.All) Check(m.Enemies > 0, "지도 " + m.Id);
    }

    static void AttachmentTests()
    {
        var gun = ItemDatabase.Create("wpn_ar_t2");
        var baseW = gun.Weapon;
        gun.LoadedAmmo = baseW.MagazineSize;
        var mag = ItemDatabase.Create("att_mag");
        var g = new GridInventory(6, 6);
        g.TryAdd(gun);
        g.TryAdd(mag);
        Check(gun.Attach(mag) == null && mag.Owner == null, "확장 탄창 장착");
        Check(gun.Weapon.MagazineSize == (int)Math.Round(baseW.MagazineSize * 1.5) && gun.Weapon.ReloadTime > baseW.ReloadTime, "탄창 증가");
        Check(gun.Def.Weapon.MagazineSize == baseW.MagazineSize, "기본 성능 불변");
        var sup = ItemDatabase.Create("att_suppressor");
        gun.Attach(sup);
        Check(gun.Weapon.NoiseRadius < baseW.NoiseRadius * 0.5f, "소음기 효과");
        var sup2 = ItemDatabase.Create("att_comp");
        Check(gun.Attach(sup2) == sup, "같은 칸 교체");
        gun.LoadedAmmo = gun.Weapon.MagazineSize;
        int loaded = gun.LoadedAmmo;
        Check(gun.Detach(AttachmentSlot.Magazine) == mag && gun.LoadedAmmo == baseW.MagazineSize && gun.OverflowAmmo == loaded - baseW.MagazineSize, "탄창 떼면 넘친 탄");
        gun.OverflowAmmo = 0;
        gun.Attach(mag);
        int value = gun.Value;
        Check(value > gun.Def.BasePrice, "부착물 가치 포함");

        var p = PlayerProfile.CreateNew();
        g.Remove(gun);
        Check(p.Stash.TryAdd(gun), "창고에 넣기");
        gun.LoadedAmmo = 40;
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        var g2 = System.Linq.Enumerable.FirstOrDefault(r.Stash.Items, x => x.Def.Id == "wpn_ar_t2");
        Check(g2 != null && g2.GetAttachment(AttachmentSlot.Magazine) != null && g2.GetAttachment(AttachmentSlot.Muzzle)?.Def.Id == "att_comp", "부착물 저장");
        Check(g2 != null && g2.LoadedAmmo == 40 && r.Stash.CountOf("att_mag") == 0, "부착물 저장 후 탄·중복 없음");
    }

    static void OperatorTests()
    {
        var p = PlayerProfile.CreateNew();
        ItemInstance FirstGun(Loadout l) { foreach (var s in EquipSlots.Weapons) if (l.Get(s)?.Def.Weapon != null) return l.Get(s); return null; }
        var myGun = FirstGun(p.Loadout);
        int pockets = p.Loadout.Pockets.Items.Count;
        long now = 1_000_000;
        Check(OperatorRun.IsReady(p, now), "임시 대원 준비");
        var held = OperatorRun.Begin(p, new Random(3), now);
        Check(!OperatorRun.IsReady(p, now + 60) && OperatorRun.IsReady(p, now + OperatorRun.CooldownSeconds), "대기 시간");
        var temp = FirstGun(p.Loadout);
        Check(temp != null && temp != myGun && temp.LoadedAmmo > 0, "보급 장비 지급");
        // 죽으면 보급 장비만 사라지고 원래 장비는 돌아온다
        OperatorRun.Finish(p, held, false, TraderDatabase.Get("mira"));
        var back = FirstGun(p.Loadout);
        Check(back == myGun && p.Loadout.Pockets.Items.Count == pockets, "원래 장비 반환");
        // 살아 나오면 보급 장비가 창고로
        int stashBefore = p.Stash.Items.Count;
        held = OperatorRun.Begin(p, new Random(4), now);
        var t2 = FirstGun(p.Loadout);
        OperatorRun.Finish(p, held, true, TraderDatabase.Get("mira"));
        Check(t2.Owner == p.Stash && p.Stash.Items.Count > stashBefore, "생존 시 창고로");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.OperatorReadyAt == p.OperatorReadyAt, "대기 시간 저장");
    }

    static void FoodTests()
    {
        var h = new HealthModel { Metabolism = true };
        h.Tick(60f * 10f);
        Check(h.Energy < 100f && h.Hydration < h.Energy, "기력·수분 소모");
        var water = ItemDatabase.Create("drink_water");
        Check(MedicalLogic.IsUseful(h, water, out _), "물 쓸모 있음");
        float before = h.Hydration;
        Check(!MedicalLogic.Apply(h, water) && h.Hydration > before && water.UsesLeft == 1, "물 한 모금");
        h.Hydration = 0; h.Energy = 0;
        float total = h.Total;
        h.Tick(10f);
        Check(h.Total < total && !h.IsDead, "굶주림 피해");
        var e = new HealthModel();
        e.Tick(3000f);
        Check(e.Energy == 100f, "적은 배고픔 없음");
        var full = new HealthModel { Metabolism = true };
        Check(!MedicalLogic.IsUseful(full, ItemDatabase.Create("food_bar"), out _), "배부르면 거부");
    }

    static void BossTests()
    {
        var p = PlayerProfile.CreateNew();
        var qb = QuestDatabase.Get("q_boss");
        Check(qb != null && qb.Goal == QuestGoal.KillBoss, "우두머리 임무 존재");
        // 강제로 활성화해 진행을 확인
        var st = QuestLogic.StateOf(p, "q_boss");
        st.Status = QuestStatus.Active;
        QuestLogic.OnRaidEnded(p, "factory", false, 3, 1, 1);
        Check(QuestLogic.StateOf(p, "q_boss").Status == QuestStatus.ReadyToClaim, "우두머리 처치 진행");
        Check(ItemDatabase.Get("val_crown").LootWeight == 0, "왕관은 상자에서 안 나옴");
        foreach (var m in MapDatabase.All) Check(m.BossChance > 0 && m.BossChance <= 1, "우두머리 확률 " + m.Id);
    }

    static void WeightTests()
    {
        var gun = ItemDatabase.Create("wpn_ar_t2");
        float w0 = gun.Weight;
        gun.Attach(ItemDatabase.Create("att_suppressor"));
        Check(gun.Weight > w0, "부착물 무게");
        var ammo = ItemDatabase.Create("ammo_9", 50);
        Check(Math.Abs(ammo.Weight - 50 * ammo.Def.Weight) < 0.001f, "묶음 무게");
        foreach (var d in ItemDatabase.All) if (d.Weight <= 0) Check(false, "무게 없음 " + d.Id);
        var p = PlayerProfile.CreateNew();
        Check(p.Loadout.TotalWeight() < Loadout.LightLimit, "시작 장비는 가벼움");
        Check(Loadout.WeightSpeedFactor(10) == 1f && Loadout.WeightSpeedFactor(30) < 1f && Loadout.WeightSpeedFactor(60) >= 0.45f, "무게 감속");
    }

    static void SecureTests()
    {
        var p = PlayerProfile.CreateNew();
        var gold = ItemDatabase.Create("val_gold_chain");
        Check(p.Loadout.Secure.TryAdd(gold), "보안 상자에 넣기");
        Check(!p.Loadout.Secure.TryAdd(ItemDatabase.Create("bag_small")), "보안 상자에 가방 금지");
        p.Loadout.LoseOnDeath();
        Check(gold.Owner == p.Loadout.Secure && p.Loadout.Get(EquipSlot.Primary2) == null && p.Loadout.Get(EquipSlot.Melee) == null, "죽어도 보안 상자는 남음");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.Loadout.Secure.CountOf("val_gold_chain") == 1, "보안 상자 저장");
        // 임시 대원: 내 보안 상자는 맡겨 두고, 출격 중 넣은 것은 죽어도 창고로
        var held = OperatorRun.Begin(p, new Random(5), 0);
        Check(p.Loadout.Secure.Items.Count == 0, "임시 대원 보안 상자 비움");
        var loot = ItemDatabase.Create("val_gpu");
        p.Loadout.Secure.TryAdd(loot);
        OperatorRun.Finish(p, held, false, TraderDatabase.Get("mira"));
        Check(gold.Owner == p.Loadout.Secure && (loot.Owner == p.Stash || p.Money > 0), "임시 대원 보안 상자 처리");
    }

    static void AmmoTests()
    {
        var ar = ItemDatabase.Create("wpn_ar_t2");
        float basePen = ar.Weapon.Penetration;
        Check(AmmoLogic.Fits(ar.Def, ItemDatabase.Get("ammo_556_ap")) && !AmmoLogic.Fits(ar.Def, ItemDatabase.Get("ammo_9")), "구경 맞춤");
        var bag = new GridInventory(6, 4);
        bag.TryAdd(ItemDatabase.Create("ammo_556", 30));
        bag.TryAdd(ItemDatabase.Create("ammo_556_ap", 30));
        ar.LoadedAmmo = 0;
        Check(AmmoLogic.ChooseReload(ar, bag.CountOf) == "ammo_556_ap", "빈 탄창은 관통 좋은 탄");
        ar.LoadedAmmo = 10;
        Check(AmmoLogic.ChooseReload(ar, bag.CountOf) == "ammo_556", "남은 탄과 같은 종류로 채움");
        var old = AmmoLogic.SwapOut(ar, "ammo_556_ap");
        Check(old != null && old.Count == 10 && ar.LoadedAmmo == 0 && ar.Weapon.Penetration > basePen, "탄 바꿔 넣기");
        Check(AmmoLogic.NextType(ar, bag.CountOf) == "ammo_556", "다음 탄 종류");
        ar.LoadedAmmo = 5;
        var p = PlayerProfile.CreateNew();
        p.Stash.TryAdd(ar);
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        var ar2 = System.Linq.Enumerable.First(r.Stash.Items, x => x.Def.Id == "wpn_ar_t2");
        Check(ar2.LoadedAmmoId == "ammo_556_ap" && ar2.LoadedAmmo == 5, "탄 종류 저장");
        var sg = ItemDatabase.Create("wpn_sg_t2");
        AmmoLogic.SwapOut(sg, "ammo_12g_slug");
        Check(sg.Weapon.Pellets == 1 && sg.Weapon.Damage > sg.Def.Weapon.Damage, "슬러그");
        var un = AmmoLogic.Unload(ar2);
        Check(un.Def.Id == "ammo_556_ap" && un.Count == 5, "탄 빼기 종류");
    }

    static void InsuranceTests()
    {
        var p = PlayerProfile.CreateNew();
        var gun = p.Loadout.Get(EquipSlot.Primary2);
        long m = p.Money;
        int cost = Insurance.CostOf(gun);
        Check(Insurance.Insure(p, gun) && gun.Insured && p.Money == m - cost, "보험 가입");
        Check(!Insurance.CanInsure(gun) && !Insurance.CanInsure(ItemDatabase.Create("ammo_9", 10)), "중복·묶음 보험 불가");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.Loadout.Get(EquipSlot.Primary2).Insured, "보험 저장");
        // 여러 번 시도해 돌려받기 확률 확인
        int back = 0;
        for (int i = 0; i < 200; i++)
        {
            var q = PlayerProfile.CreateNew();
            var g = q.Loadout.Get(EquipSlot.Primary2);
            g.Insured = true;
            var ins = Insurance.InsuredCarried(q.Loadout);
            q.Loadout.LoseOnDeath();
            back += Insurance.ResolveDeath(q, ins, new Random(i), null).Count;
        }
        Check(back > 90 && back < 150, "보험 반환 확률 " + back + "/200");
    }

    static void SkillTests()
    {
        var p = PlayerProfile.CreateNew();
        Check(Skills.LevelOf(p, SkillType.Endurance) == 0, "능력치 0단계 시작");
        Check(Skills.Add(p, SkillType.Endurance, Skills.XpFor(2)) && Skills.LevelOf(p, SkillType.Endurance) == 2, "능력치 상승");
        Check(Skills.StaminaDrainMul(p) < 1f, "지구력 효과");
        Skills.Add(p, SkillType.Marksman, 999999);
        Check(Skills.LevelOf(p, SkillType.Marksman) == Skills.MaxLevel && Skills.Progress(p, SkillType.Marksman) == 1f, "능력치 최대");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(Skills.LevelOf(r, SkillType.Endurance) == 2 && Skills.LevelOf(r, SkillType.Marksman) == Skills.MaxLevel, "능력치 저장");
    }

    static void SortTests()
    {
        var g = new GridInventory(6, 4);
        g.TryAdd(ItemDatabase.Create("ammo_9", 20));
        g.TryAdd(ItemDatabase.Create("med_bandage"));
        g.TryAdd(ItemDatabase.Create("wpn_smg_t2"));
        var a2 = ItemDatabase.Create("ammo_9", 20);
        g.TryPlace(a2, 5, 3, false);
        int value = g.TotalValue();
        Check(g.Sort() && g.CountOf("ammo_9") == 40 && g.TotalValue() == value, "정리 후 보존·합치기");
        Check(g.Items.Count == 3, "정리 후 묶음 합침 " + g.Items.Count);
        var tight = new GridInventory(2, 1);
        tight.TryAdd(ItemDatabase.Create("wpn_hg_t1"));
        Check(tight.Sort() && tight.Items.Count == 1, "꽉 찬 격자 정리");
    }

    static void RebuyTests()
    {
        var p = PlayerProfile.CreateNew();
        var gun = p.Loadout.Get(EquipSlot.Primary2);
        gun.Attach(ItemDatabase.Create("att_comp"));
        Rebuy.Remember(p);
        Check(p.LastKit.Exists(k => k.Slot == (int)EquipSlot.Primary2) && p.LastKit.Exists(k => k.AttachTo >= 0), "장비 목록 기억");
        p.Loadout.LoseOnDeath();
        p.Experience = PlayerProfile.XpForLevel(3);
        p.Money = 1_000_000;
        var traders = Trader.CreateAll();
        var plan = Rebuy.Plan(p, traders);
        Check(plan.Total > 0 && plan.Lines.Count > 0, "다시 사기 계획");
        long before = p.Money;
        Check(Rebuy.Execute(p, plan) && p.Money == before - plan.Total, "다시 사기 실행");
        var g2 = p.Loadout.Get(EquipSlot.Primary2);
        Check(g2 != null && g2.Def.Id == gun.Def.Id && g2.GetAttachment(AttachmentSlot.Muzzle) != null, "총과 부착물 복구");
        Check(p.Loadout.CountCarried("ammo_9") >= 45, "탄 복구");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.LastKit.Count == p.LastKit.Count, "장비 목록 저장");
        p.Money = 0;
        Check(!Rebuy.Execute(p, Rebuy.Plan(p, traders)), "돈 부족 시 안 삼");
    }

    /// <summary>창고를 묶을 수 없는 1칸 물건으로 가득 채운다.</summary>
    static void FillStash(PlayerProfile p)
    {
        while (p.Stash.TryAdd(ItemDatabase.Create("med_bandage"))) { }
    }

    /// <summary>예전에 있던 버그가 되살아나지 않는지 본다 (물건 복사·사라짐, 재고 무시, 의료품 낭비).</summary>
    static void BugFixTests()
    {
        // 묶음에 일부만 합쳐지고 실패한 보상·제작·수확은 창고를 그대로 두어야 한다
        var p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        p.Stash.TryAdd(ItemDatabase.Create("thr_flash", 2));
        FillStash(p);
        var q = QuestDatabase.All.First(x => x.RewardItems.Exists(kv => kv.Key == "thr_flash" && kv.Value > 1));
        QuestLogic.StateOf(p, q.Id).Status = QuestStatus.ReadyToClaim;
        Check(!QuestLogic.Claim(p, q) && p.Stash.CountOf("thr_flash") == 2, "보상 받기 실패 시 창고 그대로 " + p.Stash.CountOf("thr_flash"));

        p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        p.StationLevels[(int)StationType.Garden] = 5;
        HideoutLogic.StartGarden(p);
        p.Stats.Raids += 1;
        p.Stash.TryAdd(ItemDatabase.Create("crop_veg", 1));
        FillStash(p);
        Check(HideoutLogic.CollectGarden(p) == 0 && p.Stash.CountOf("crop_veg") == 1 && HideoutLogic.GardenPending(p) == 1, "수확 실패 시 창고 그대로 " + p.Stash.CountOf("crop_veg"));

        p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        var rc = new Recipe { Station = StationType.Workbench, WorkbenchLevel = 0, OutputId = "ammo_9", OutputCount = 60 };
        p.Stash.TryAdd(ItemDatabase.Create("ammo_9", 50));
        FillStash(p);
        Check(HideoutLogic.Craft(p, rc) == HideoutLogic.Result.NoSpace && p.Stash.CountOf("ammo_9") == 50, "제작 실패 시 창고 그대로 " + p.Stash.CountOf("ammo_9"));

        // 한 묶음보다 큰 탄창
        var mg = ItemDatabase.Create("wpn_mg_t3");
        mg.LoadedAmmo = mg.Weapon.MagazineSize;
        int all = mg.LoadedAmmo, taken = 0;
        for (var a = AmmoLogic.Unload(mg); a != null; a = AmmoLogic.Unload(mg)) taken += a.Count;
        Check(all > 60 && taken == all, "큰 탄창의 탄 빼기 " + taken + "/" + all);

        // 자리가 모자라면 못 옮긴 탄은 총에 남는다 (늘지도 줄지도 않음)
        mg.LoadedAmmo = all;
        var small = new GridInventory(1, 1);
        string mgAmmo = AmmoLogic.LoadedId(mg);
        small.TryAdd(ItemDatabase.Create(mgAmmo, 10));
        Check(!AmmoLogic.UnloadInto(mg, small.TryAdd) && small.CountOf(mgAmmo) + mg.LoadedAmmo == all + 10, "자리 모자랄 때 탄 보존 " + mg.LoadedAmmo);
        Check(AmmoLogic.UnloadInto(mg, new GridInventory(5, 5).TryAdd) && mg.LoadedAmmo == 0, "자리가 있으면 탄을 모두 옮김");

        // 부착물을 떼려다 되돌리면 탄창의 탄도 돌아온다
        var smg = ItemDatabase.Create("wpn_smg_t2");
        smg.Attach(ItemDatabase.Create("att_mag"));
        smg.LoadedAmmo = smg.Weapon.MagazineSize;
        int full = smg.LoadedAmmo;
        var magSlot = smg.SlotOfAttachment(smg.Attachments.First(x => x != null)).Value;
        var mag = smg.Detach(magSlot);
        Check(smg.LoadedAmmo < full, "큰 탄창을 떼면 탄이 넘침");
        smg.AttachAt(mag, magSlot);
        smg.RestoreOverflow();
        Check(smg.LoadedAmmo == full && smg.OverflowAmmo == 0, "되돌리면 탄 복구");

        // 우두머리 전리품: 구석에 먼저 두어도 큰 총이 들어간다
        LootTable.GridSize(ContainerKind.EnemyBody, out int bw, out int bh);
        foreach (var wd in ItemDatabase.All.Where(d => d.Weapon != null))
        {
            var corpse = new GridInventory(bw, bh);
            bool put = LootTable.PlaceInCorner(corpse, ItemDatabase.Create("val_crown"));
            for (int i = 0; i < 2; i++) put &= LootTable.PlaceInCorner(corpse, ItemDatabase.Create("val_core"));
            Check(put && corpse.CountOf("val_core") == 2 && corpse.TryAdd(new ItemInstance(wd)), "우두머리 잔해에 왕관·동력핵·총 " + wd.Id);
        }

        // 묶음 음식은 하나씩 먹는다
        var h = new HealthModel { Energy = 10, Hydration = 10 };
        var veg = ItemDatabase.Create("crop_veg", 5);
        Check(!MedicalLogic.Apply(h, veg) && veg.Count == 4, "묶음 음식 하나만 먹음 " + veg.Count);
        for (int i = 0; i < 3; i++) MedicalLogic.Apply(h, veg);
        Check(veg.Count == 1 && MedicalLogic.Apply(h, veg), "마지막 하나를 먹으면 다 씀");

        // 파괴된 부위뿐이면 부목·구급상자는 소용없다
        h = new HealthModel();
        h[BodyPartType.LeftArm].Current = 0;
        h[BodyPartType.LeftArm].Fractured = true;
        Check(!MedicalLogic.IsUseful(h, ItemDatabase.Create("med_splint"), out _), "파괴된 팔에는 부목 불가");
        Check(!MedicalLogic.IsUseful(h, ItemDatabase.Create("med_kit"), out _), "파괴된 팔만 있으면 구급상자 불가");
        h[BodyPartType.RightArm].Fractured = true;
        h[BodyPartType.RightArm].Current -= 10;
        Check(MedicalLogic.IsUseful(h, ItemDatabase.Create("med_splint"), out _) && MedicalLogic.IsUseful(h, ItemDatabase.Create("med_kit"), out _), "성한 부위에는 부목·구급상자 사용");

        // 다시 사기: 재고를 넘지 않고, 산 만큼 재고가 준다
        p = PlayerProfile.CreateNew();
        p.Loadout.LoseOnDeath();
        p.Experience = PlayerProfile.XpForLevel(20);
        p.Money = 100_000_000;
        var shop = new Trader { Id = "test_shop" };
        shop.Offers.Add(new TraderOffer { ItemId = "med_kit", Price = 100, Stock = 2 });
        var other = new Trader { Id = "test_other" };
        other.Offers.Add(new TraderOffer { ItemId = "med_kit", Price = 300, Stock = 1 });
        var shops = new List<Trader> { shop, other };
        p.LastKit.Clear();
        p.LastKit.Add(new KitEntry { Id = "med_kit", Count = 5 });
        int kits = p.Stash.CountOf("med_kit") + p.Loadout.CountCarried("med_kit");
        var plan = Rebuy.Plan(p, shops);
        Check(plan.Total == 500 && plan.Missing.Count == 1, "다시 사기는 재고 안에서 " + plan.Total);
        Check(Rebuy.Execute(p, plan) && p.Stash.CountOf("med_kit") + p.Loadout.CountCarried("med_kit") == kits + 3, "재고만큼만 삼");
        Check(shop.StockLeft(p, shop.Offers[0]) == 0 && other.StockLeft(p, other.Offers[0]) == 0, "다시 사기도 재고를 줄임");
        Check(Rebuy.Plan(p, shops).Lines.Count == 0, "품절이면 살 수 없음");

        // 다시 사기: 둘 자리가 없으면 돈을 내지 않는다
        p = PlayerProfile.CreateNew();
        p.Loadout.LoseOnDeath();
        FillStash(p);
        while (p.Loadout.Pockets.TryAdd(ItemDatabase.Create("med_bandage"))) { }
        p.LastKit.Clear();
        p.LastKit.Add(new KitEntry { Id = "med_kit", Count = 1 });
        p.Money = 1000;
        Check(!Rebuy.Execute(p, Rebuy.Plan(p, shops)) && p.Money == 1000 && shop.StockLeft(p, shop.Offers[0]) == 2, "둘 자리가 없으면 안 삼 " + p.Money);

        // 좋아하는 선물은 가방 안이 아니라 창고에 바로 놓인 것에서 고른다
        p = PlayerProfile.CreateNew();
        p.Stash.Clear();
        var mate = CompanionDatabase.All.First(c => c.LikedGifts.Count > 0);
        var bag = ItemDatabase.Create("bag_tactical");
        bag.Contents.TryAdd(ItemDatabase.Create(mate.LikedGifts[0]));
        p.Stash.TryAdd(bag);
        Check(CompanionLogic.FindLikedGift(p, mate) == null, "가방 속 물건은 선물로 고르지 않음");
        var gift = ItemDatabase.Create(mate.LikedGifts[0]);
        p.Stash.TryAdd(gift);
        Check(CompanionLogic.FindLikedGift(p, mate) == gift, "창고에 놓인 선물을 고름");

        // 보험: 총은 안 들고 부착물만 들었어도 돌려받을 수 있다
        p = PlayerProfile.CreateNew();
        var g = p.Loadout.Get(EquipSlot.Primary2);
        var comp = ItemDatabase.Create("att_comp");
        g.Attach(comp);
        comp.Insured = true;
        Check(Insurance.InsuredCarried(p.Loadout).Contains(comp), "부착물만 든 보험");
        g.Insured = true;
        var ins = Insurance.InsuredCarried(p.Loadout);
        Check(ins.Contains(g) && !ins.Contains(comp), "총이 보험이면 부착물은 총과 함께 (두 번 돌려주지 않음)");
    }

    static void AchievementTests()
    {
        var p = PlayerProfile.CreateNew();
        Check(Achievements.Check(p).Count == 0, "새 프로필은 업적 없음");
        p.Stats.Raids = 1; p.Stats.Survived = 1; p.Stats.BossKills = 1;
        var got = Achievements.Check(p);
        Check(got.Count == 3, "업적 3개 달성");
        Check(Achievements.Check(p).Count == 0, "업적은 한 번만");
        foreach (var m in MapDatabase.All) p.Stats.EscapedMaps.Add(m.Id);
        Check(Achievements.Check(p).Exists(a => a.Id == "all_maps"), "모든 지역 업적");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.Achievements.Count == p.Achievements.Count && r.Stats.EscapedMaps.Count == p.Stats.EscapedMaps.Count && r.Stats.BossKills == 1, "업적 저장");
    }

    static void RepairTests()
    {
        var p = PlayerProfile.CreateNew();
        var gun = ItemDatabase.Create("wpn_hg_t1");
        Check(gun.Durability == Repair.GunMax && !Repair.CanRepair(gun), "새 총은 내구도 가득");
        for (int i = 0; i < 1000; i++) Repair.Wear(gun);
        Check(gun.Durability < Repair.JamBelow && Repair.JamChance(gun) > 0f, "닳은 총은 고장 확률");
        int v = gun.Value;
        p.Money = 1_000_000;
        int cost = Repair.CostOf(gun);
        Check(Repair.Fix(p, gun) && gun.Durability == Repair.GunMax && p.Money == 1_000_000 - cost && gun.Value > v, "총 수리");
        for (int i = 0; i < 5000; i++) Repair.Wear(gun);
        Check(gun.Durability >= 1f, "내구도 하한");
        var s = ProfileSerializer.ToSave(p);
        foreach (var e in s.items) if (ItemDatabase.Get(e.id).Weapon != null) e.durability = 0;
        var r = ProfileSerializer.FromSave(s);
        bool ok = true;
        foreach (var it in r.Stash.Items) if (it.Def.Weapon != null && it.Durability != Repair.GunMax) ok = false;
        Check(ok, "예전 저장의 총 내구도 복구");
    }

    static void DailyTests()
    {
        var p = PlayerProfile.CreateNew();
        long now = 20000L * 86400 + 500;
        Dailies.Refresh(p, now);
        var tasks = Dailies.TasksOf(p);
        Check(tasks.Count == 3 && tasks.Select(t => t.Goal).Distinct().Count() == 3, "일일 의뢰 3개, 서로 다름");
        Check(Dailies.Generate(p.DailyDay, 1)[0].Description == tasks[0].Description, "같은 날은 같은 의뢰");
        Dailies.OnRaidEnded(p, "factory", true, 20, 3);
        for (int i = 0; i < 3; i++)
        {
            var t = tasks[i];
            if (t.Goal == QuestGoal.Kill && t.MapId == null) Check(Dailies.IsComplete(p, i), "처치 의뢰 진행");
            if (t.Goal == QuestGoal.Deliver)
            {
                p.Stash.TryAdd(new ItemInstance(ItemDatabase.Get(t.ItemId), t.Count));
                Dailies.Deliver(p, i);
                Check(Dailies.IsComplete(p, i), "납품 의뢰");
                long m = p.Money;
                Check(Dailies.Claim(p, i) && p.Money == m + t.Money && !Dailies.Claim(p, i), "의뢰 보상 한 번");
            }
        }
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.DailyDay == p.DailyDay && r.DailyProgress.SequenceEqual(p.DailyProgress) && r.DailyClaimed.SequenceEqual(p.DailyClaimed), "의뢰 저장");
        Dailies.Refresh(p, now + 86400);
        Check(p.DailyProgress.All(x => x == 0) && !p.DailyClaimed.Any(x => x), "다음 날 새 의뢰");
    }

    static void StockTests()
    {
        var p = PlayerProfile.CreateNew();
        p.Money = 10_000_000;
        p.Experience = PlayerProfile.XpForLevel(10);
        p.TraderSpent["kasha"] = 10_000_000;
        p.ApplyStashSize();
        var t = TraderDatabase.Get("kasha");
        Trader.Restock(p, 1000);
        var o = t.Offers.First(x => x.ItemId == "wpn_mg_t2");
        Check(o.Stock == 5 && t.StockLeft(p, o) == 5, "2등급 무기 재고 5");
        bool allOk = true;
        for (int i = 0; i < o.Stock; i++) allOk &= t.Buy(p, o) == Trader.BuyResult.Ok;
        Check(allOk && t.Buy(p, o) == Trader.BuyResult.OutOfStock, "품절");
        var ammo = t.Offers.First(x => x.ItemId == "ammo_9");
        Check(t.StockLeft(p, ammo) == int.MaxValue, "탄은 무제한");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(t.StockLeft(r, o) == 0 && r.RestockAt == p.RestockAt, "재고 저장");
        Trader.Restock(p, 1000 + Trader.RestockSeconds);
        Check(t.StockLeft(p, o) == 5, "재입고");
    }

    /// <summary>전수 점검에서 찾아 고친 것들이 되돌아가지 않게.</summary>
    static void AuditFixTests()
    {
        // 발전기를 올려도 쌓여 있던 돈은 옛 단계의 벌이 그대로
        var p = PlayerProfile.CreateNew();
        p.StationLevels[(int)StationType.Generator] = 1;
        p.GeneratorSince = 1000;
        long now = 1000 + 10 * 3600;
        long before = HideoutLogic.GeneratorPending(p, now);
        var next = HideoutDatabase.Get(StationType.Generator).Levels[1];
        p.Money = next.Money;
        p.Experience = PlayerProfile.XpForLevel(next.RequiredPlayerLevel);
        foreach (var kv in next.Items)
            for (int i = 0; i < kv.Value; i++) p.Stash.TryAdd(ItemDatabase.Create(kv.Key));
        Check(HideoutLogic.Upgrade(p, StationType.Generator, now) == HideoutLogic.Result.Ok, "발전기 2단계");
        Check(System.Math.Abs(HideoutLogic.GeneratorPending(p, now) - before) <= 2, "발전기를 올려도 쌓인 돈은 그대로");
        Check(HideoutLogic.GeneratorPending(p, now + 3600) - before is >= 3998 and <= 4002, "올린 뒤로는 새 벌이");

        // 창고가 가득 차도 구호 물자를 받는다
        var full = PlayerProfile.CreateNew();
        full.Money = 0;
        full.Loadout.Clear();
        full.Stash.Clear();
        while (full.Stash.TryAdd(ItemDatabase.Create("arm_body_t1"))) { }
        while (full.Stash.TryAdd(ItemDatabase.Create("med_bandage"))) { }
        Check(full.GrantReliefIfBroke() && full.Loadout.HasAnyGun && full.Loadout.CountCarried("ammo_9") == 60, "창고가 가득 차면 구호 물자를 몸에 지님");

        // 모드가 총 정의에 적은 손맛 값도 실제 성능에 이어진다
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", From = "wpn_ar_t1", Id = "wpn_mod_zoom" }) == null
              && DataPatcher.Apply(new ModPatch { Op = "set", Table = "items", Id = "wpn_mod_zoom", Field = "Weapon.Zoom", Value = "3" }) == null
              && DataPatcher.Apply(new ModPatch { Op = "set", Table = "items", Id = "wpn_mod_zoom", Field = "Weapon.RecoilMul", Value = "0.5" }) == null, "모드 총 값 적기");
        var gun = ItemDatabase.Create("wpn_mod_zoom");
        Check(gun.Weapon.Zoom == 3f && gun.Weapon.RecoilMul == 0.5f && gun.Def.Weapon.Damage > 0f, "모드 총의 확대·반동이 실제 성능에 들어감");
        BaseContent.Register();
    }

    /// <summary>상인에게 사서 되팔거나, 산 재료로 만들어 되파는 것만으로 끝없이 돈을 벌 수 없는지 (가장 유리한 조건으로).</summary>
    static void MoneyLoopTests()
    {
        var friends = PlayerProfile.CreateNew();
        foreach (var x in CompanionDatabase.Pairs)
        {
            friends.Stats.Raids += CompanionLogic.FriendTalks;
            CompanionLogic.StateOf(friends, x.A).Joined = CompanionLogic.StateOf(friends, x.B).Joined = true;
            for (int i = 0; i < CompanionLogic.FriendTalks; i++) { friends.Stats.Raids++; CompanionLogic.HearPair(friends, x); }
        }
        foreach (var r in HideoutDatabase.Recipes)
            if (r.OutputCount == 1 && HideoutLogic.FriendlyCraft(friends, r))
                Check(HideoutLogic.OutputCount(friends, r) == 1 && HideoutLogic.InputsFor(friends, r) != r.Inputs, "친한 사이 하나짜리 협업은 재료만 아낌: " + r.Id);
        const float mul = 1.15f; // 거래소 5단계 + 아늑함 4단계 + 공동체 가지
        var traders = new System.Collections.Generic.List<Trader>(TraderDatabase.All);
        double Sell(string id) { var it = ItemDatabase.Create(id); return Trader.BestBuyer(traders, it).SellPriceOf(it) * mul; }
        double Cost(string id, int depth)
        {
            double best = double.PositiveInfinity;
            foreach (var t in traders) foreach (var o in t.Offers) if (o.ItemId == id) best = System.Math.Min(best, o.Price / (double)o.Count);
            if (depth < 3)
                foreach (var r in HideoutDatabase.Recipes) if (r.OutputId == id) best = System.Math.Min(best, Craft(r, depth));
            return best;
        }
        double Craft(Recipe r, int depth)
        {
            double c = 0;
            foreach (var kv in HideoutLogic.InputsFor(friends, r)) c += Cost(kv.Key, depth + 1) * kv.Value;
            return c / (CompanionLogic.BonusCount(r.OutputCount, 1.3f) + (r.OutputCount > 1 && !string.IsNullOrEmpty(r.Partner) ? 1 : 0));
        }
        foreach (var t in traders) foreach (var o in t.Offers)
            Check(Sell(o.ItemId) * o.Count <= o.Price, "사서 바로 되팔면 손해: " + t.Id + " " + o.ItemId);
        foreach (var r in HideoutDatabase.Recipes)
            Check(Craft(r, 0) >= Sell(r.OutputId), "산 재료로 만들어 되팔면 손해: " + r.Id);
    }

    static void GeneratorTests()
    {
        var p = PlayerProfile.CreateNew();
        Check(HideoutLogic.GeneratorPending(p, 999999) == 0, "발전기 없으면 수익 없음");
        p.StationLevels[(int)StationType.Generator] = 1;
        p.GeneratorSince = 1000;
        Check(HideoutLogic.GeneratorPending(p, 1000 + 7200) == 3000, "두 시간에 3000");
        Check(HideoutLogic.GeneratorPending(p, 1000 + 100 * 3600) == 36000, "24시간 상한");
        long m = p.Money;
        Check(HideoutLogic.CollectGenerator(p, 1000 + 3600) == 1500 && p.Money == m + 1500 && p.GeneratorSince == 4600, "거두기");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.GeneratorSince == 4600 && HideoutLogic.LevelOf(r, StationType.Generator) == 1, "발전기 저장");
    }

    static void Stock(PlayerProfile p, string id, int n)
    {
        for (int i = 0; i < n; i++) p.Stash.TryAdd(ItemDatabase.Create(id));
    }

    static void CompanionTests()
    {
        // 자료 점검: 물건 이름표가 모두 있고, 4·5단계에는 맡은 동료가 있다
        var stationsSeen = new HashSet<StationType>();
        foreach (var c in CompanionDatabase.All)
        {
            Check(stationsSeen.Add(c.Station), "동료마다 다른 시설 " + c.Id);
            foreach (var kv in c.JoinItems) Check(ItemDatabase.Get(kv.Key) != null, "합류 물건 " + c.Id + " " + kv.Key);
            foreach (var kv in c.StoryItems) Check(ItemDatabase.Get(kv.Key) != null, "의뢰 물건 " + c.Id + " " + kv.Key);
            foreach (var id in c.LikedGifts) Check(ItemDatabase.Get(id) != null, "선물 " + c.Id + " " + id);
            Check(ItemDatabase.Get(c.SupportItem) != null, "지원품 " + c.Id);
            Check(string.IsNullOrEmpty(c.RequiredMap) || MapDatabase.Find(c.RequiredMap) != null, "합류 지역 " + c.Id);
        }
        foreach (var st in HideoutDatabase.Stations)
            foreach (var lv in st.Levels)
                if (lv.Companion != CompanionNeed.None) Check(CompanionDatabase.ForStation(st.Type) != null, "동료 단계에 담당 있음 " + st.Type);
        foreach (var rc in HideoutDatabase.Recipes)
        {
            var st = HideoutDatabase.Get(rc.Station);
            Check(st != null && rc.WorkbenchLevel <= st.MaxLevel && ItemDatabase.Get(rc.OutputId) != null, "제작법 시설·결과 " + rc.Id);
        }

        var p = PlayerProfile.CreateNew();
        p.Money = 10_000_000;
        var mushoe = CompanionDatabase.Get("mushoe");
        Check(CompanionLogic.CanJoin(p, mushoe) == CompanionLogic.Result.NotMet, "생환 전에는 못 만남");
        p.Stats.Survived = 1;
        p.Stash.Consume("mat_bolts", 99);
        Check(CompanionLogic.CanJoin(p, mushoe) == CompanionLogic.Result.NoItems, "합류 물건 부족");
        Stock(p, "mat_bolts", 2);
        Check(CompanionLogic.Join(p, mushoe) == CompanionLogic.Result.Ok && CompanionLogic.IsJoined(p, "mushoe")
              && p.Stash.CountOf("mat_bolts") == 0, "무쇠 합류");
        Check(CompanionLogic.Join(p, mushoe) == CompanionLogic.Result.AlreadyJoined, "두 번 합류 안 됨");

        // 시설 4단계는 담당 동료, 5단계는 유대
        var q = PlayerProfile.CreateNew();
        q.Money = 10_000_000;
        q.Experience = PlayerProfile.XpForLevel(20);
        q.StationLevels[(int)StationType.Infirmary] = 3;
        Stock(q, "mat_chem", 6); Stock(q, "mat_battery", 1); Stock(q, "val_gpu", 1);
        Check(HideoutLogic.CanUpgrade(q, StationType.Infirmary) == HideoutLogic.Result.NoCompanion, "동료 없이 4단계 불가");
        CompanionLogic.StateOf(q, "mushoe").Joined = true;
        Check(HideoutLogic.Upgrade(q, StationType.Infirmary) == HideoutLogic.Result.Ok, "동료 합류 뒤 4단계");
        Check(HideoutLogic.CanUpgrade(q, StationType.Infirmary) == HideoutLogic.Result.NoBond, "유대 없이 5단계 불가");
        CompanionLogic.StateOf(q, "mushoe").Trust = CompanionLogic.TrustSteps[CompanionLogic.MaxTrustLevel];
        Check(HideoutLogic.CanUpgrade(q, StationType.Infirmary) == HideoutLogic.Result.NoBond, "의뢰 전에는 5단계 불가");
        Check(CompanionLogic.StoryOpen(q, mushoe), "신뢰도 최대에 의뢰 열림");
        Check(CompanionLogic.CompleteStory(q, mushoe) == CompanionLogic.Result.NoItems, "의뢰 물건 부족");
        Stock(q, "mat_battery", 2); Stock(q, "mat_joint", 3);
        Check(CompanionLogic.CompleteStory(q, mushoe) == CompanionLogic.Result.Ok && CompanionLogic.IsBonded(q, "mushoe"), "전용 의뢰 완료");
        Check(HideoutLogic.Upgrade(q, StationType.Infirmary) == HideoutLogic.Result.Ok && HideoutLogic.LevelOf(q, StationType.Infirmary) == 5, "유대 뒤 5단계");

        // 대화와 선물은 출격 한 번에 한 번
        var haedam = CompanionDatabase.Get("haedam");
        // 동료마다 모습이 다르다
        var lookA = CompanionLogic.LookOf(haedam);
        var lookB = CompanionLogic.LookOf(CompanionDatabase.Get("pureum"));
        Check(lookA.ToText() != lookB.ToText(), "동료 모습이 서로 다름");
        Check(lookA.Colors[Dollcov.Core.Appearance.BodyColors.Hair] == haedam.HairColor, "동료 머리색 적용");
        foreach (var c in CompanionDatabase.All) Check(c.HairColor != 0 && !string.IsNullOrEmpty(c.HairStyle), "동료 모습 정해짐: " + c.Name);
        var hs = CompanionLogic.StateOf(p, "haedam");
        hs.Joined = true;
        Check(CompanionLogic.Talk(p, haedam, out var line) == CompanionLogic.Result.Ok && hs.Trust == CompanionLogic.TalkTrust && line != null, "대화 신뢰도");
        Check(CompanionLogic.Talk(p, haedam, out _) == CompanionLogic.Result.AlreadyToday && hs.Trust == CompanionLogic.TalkTrust, "같은 귀환에 두 번 대화 안 오름");
        p.Stats.Raids++;
        Check(CompanionLogic.Talk(p, haedam, out _) == CompanionLogic.Result.Ok && hs.Trust == CompanionLogic.TalkTrust * 2, "다음 출격 뒤 다시 대화");
        Stock(p, "food_can", 1);
        var gift = CompanionLogic.FindLikedGift(p, haedam);
        int cans = p.Stash.CountOf("food_can");
        Check(gift != null && CompanionLogic.Gift(p, haedam, gift, out int gained) == CompanionLogic.Result.Ok
              && gained == CompanionLogic.LikedGiftTrust && p.Stash.CountOf("food_can") == cans - 1, "좋아하는 선물");
        Check(CompanionLogic.Gift(p, haedam, CompanionLogic.FindLikedGift(p, haedam), out _) != CompanionLogic.Result.Ok, "선물도 한 번만");

        // 담당 동료가 있으면 제작 수가 늘고, 제작으로 신뢰도가 조금 오른다
        var w = PlayerProfile.CreateNew();
        w.StationLevels[(int)StationType.Workbench] = 1;
        var r9 = HideoutDatabase.GetRecipe("r_ammo9");
        Check(HideoutLogic.OutputCount(w, r9) == 40, "혼자 제작 수");
        var bs = CompanionLogic.StateOf(w, "byeorim");
        bs.Joined = true;
        Check(HideoutLogic.OutputCount(w, r9) == 44, "담당 동료 제작 수 1.1배");
        Stock(w, "mat_powder", 12); Stock(w, "mat_bolts", 12);
        for (int i = 0; i < 12; i++) HideoutLogic.Craft(w, r9);
        Check(bs.Trust == CompanionLogic.CraftTrustCap, "제작 신뢰도 상한 " + bs.Trust);
        bs.Trust = CompanionLogic.TrustSteps[CompanionLogic.MaxTrustLevel]; bs.StoryDone = true;
        Check(HideoutLogic.OutputCount(w, r9) == 48, "유대 뒤 제작 수 1.2배");
        Check(HideoutLogic.OutputCount(w, HideoutDatabase.GetRecipe("r_frag")) == 1, "한 개짜리는 그대로");

        // 주방
        var k = PlayerProfile.CreateNew();
        var soup = HideoutDatabase.GetRecipe("r_soup");
        Check(HideoutLogic.CanCraft(k, soup) == HideoutLogic.Result.LowLevel, "주방 없으면 조리 불가");
        k.StationLevels[(int)StationType.Kitchen] = 1;
        Stock(k, "food_bar", 2); Stock(k, "drink_water", 1);
        Check(HideoutLogic.Craft(k, soup) == HideoutLogic.Result.Ok && k.Stash.CountOf("food_soup") == 1, "수프 조리");
        Check(HideoutLogic.CanCraft(k, HideoutDatabase.GetRecipe("r_stew")) == HideoutLogic.Result.LowLevel, "주방 2단계 요리 잠김");

        // 출격 지원: 신뢰도 2단계부터, 최대 3명
        var s = PlayerProfile.CreateNew();
        foreach (var c in CompanionDatabase.All)
        {
            var cs = CompanionLogic.StateOf(s, c.Id);
            cs.Joined = true;
            cs.Trust = CompanionLogic.TrustSteps[CompanionLogic.SupportLevel];
        }
        CompanionLogic.StateOf(s, "haedam").Trust = CompanionLogic.TrustSteps[CompanionLogic.SupportLevel] - 1;
        var sup = CompanionLogic.Supporters(s);
        Check(sup.Count == CompanionLogic.MaxSupporters && !sup.Exists(c => c.Id == "haedam"), "지원 동료 3명, 신뢰도 낮으면 빠짐");
        CompanionLogic.StateOf(s, "haedam").Trust = 1000;
        Check(CompanionLogic.Supporters(s)[0].Id == "haedam", "신뢰도 높은 동료가 먼저");
        s.Loadout.Pockets.Clear();
        var got = CompanionLogic.GiveSupport(s);
        Check(got.Contains("해담") && s.Loadout.CountCarried("food_ration") == 1, "출격 도시락 지원");

        // 재배실: 출격마다 자라고 상한까지 쌓인다
        var g = PlayerProfile.CreateNew();
        g.Money = 10_000_000; g.Experience = PlayerProfile.XpForLevel(10);
        Check(HideoutLogic.GardenPending(g) == 0, "재배실 없으면 수확 없음");
        Stock(g, "mat_bolts", 2); Stock(g, "mat_wire", 1);
        Check(HideoutLogic.Upgrade(g, StationType.Garden) == HideoutLogic.Result.Ok && g.GardenSince == g.Stats.Raids, "재배실 짓기");
        g.Stats.Raids += 2;
        Check(HideoutLogic.GardenPending(g) == 2, "출격 두 번에 수확 두 번");
        g.Stats.Raids += 10;
        Check(HideoutLogic.GardenPending(g) == HideoutLogic.GardenCap(1), "수확 상한");
        int veg = g.Stash.CountOf("crop_veg");
        Check(HideoutLogic.CollectGarden(g) == 3 && g.Stash.CountOf("crop_veg") == veg + 3 && HideoutLogic.GardenPending(g) == 0, "수확 거두기");
        CompanionLogic.StateOf(g, "pureum").Joined = true;
        Check(HideoutLogic.GardenYield(1, HideoutLogic.GardenBonus(g))[0].Value == 2, "정원사가 있으면 채소 하나 더");
        var gb = ProfileSerializer.FromSave(ProfileSerializer.ToSave(g));
        Check(gb.GardenSince == g.GardenSince, "재배실 저장");

        // 거래소: 판매가 배율
        var e = PlayerProfile.CreateNew();
        var trader = TraderDatabase.All[0];
        var gold = ItemDatabase.Create("val_gold_chain");
        e.Stash.TryAdd(gold);
        int basePrice = trader.SellPriceOf(gold);
        e.StationLevels[(int)StationType.Exchange] = 5;
        long before = e.Money;
        Check(trader.Sell(e, gold) == (int)(basePrice * 1.1f) && e.Money == before + (int)(basePrice * 1.1f), "거래소 5단계 판매가 +10%");

        // 유물 해독
        var rp = PlayerProfile.CreateNew();
        var photo = ItemDatabase.Get("rel_photo");
        var final = ItemDatabase.Get("rel_final");
        Check(photo.IsRelic && final.IsRelic && RelicLogic.TotalRelics() == 8, "유물 8개");
        Check(RelicLogic.CanDecode(rp, photo) == RelicLogic.Result.NotOwned, "없는 유물 해독 불가");
        Stock(rp, "rel_photo", 1); Stock(rp, "rel_final", 1);
        Check(RelicLogic.CanDecode(rp, photo) == RelicLogic.Result.LowLevel, "연구실 없으면 해독 불가");
        rp.StationLevels[(int)StationType.Study] = 1;
        long xp0 = rp.Experience;
        Check(RelicLogic.Decode(rp, photo) == RelicLogic.Result.Ok && RelicLogic.IsRead(rp, "rel_photo")
              && rp.Stash.CountOf("rel_photo") == 1 && rp.Experience == xp0 + RelicLogic.XpFor(photo), "흔한 유물 해독, 유물은 남음");
        Check(RelicLogic.Decode(rp, photo) == RelicLogic.Result.AlreadyRead, "두 번 해독 안 됨");
        Check(RelicLogic.CanDecode(rp, final) == RelicLogic.Result.LowLevel, "마지막 기록 유물은 4단계");
        Check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(rp)).ReadRelics.Contains("rel_photo"), "해독 기록 저장");
        foreach (var d in ItemDatabase.All)
            if (d.IsRelic) Check(d.LootWeight > 0 && d.Category == ItemCategory.Valuable, "유물은 전리품으로 나옴 " + d.Id);

        // 협업 제작과 동료 대화 사건
        var co = PlayerProfile.CreateNew();
        co.StationLevels[(int)StationType.Kitchen] = 4;
        var dish = HideoutDatabase.GetRecipe("co_garden");
        Stock(co, "crop_veg", 4); Stock(co, "crop_fruit", 2); Stock(co, "crop_herb", 2); Stock(co, "food_can", 2);
        CompanionLogic.StateOf(co, "haedam").Joined = true;
        Check(HideoutLogic.CanCraft(co, dish) == HideoutLogic.Result.NoCompanion, "협업 상대 없으면 제작 불가");
        CompanionLogic.StateOf(co, "pureum").Joined = true;
        Check(HideoutLogic.OutputCount(co, dish) == 1, "친해지기 전 협업 수");
        var pair = CompanionDatabase.GetPair("haedam_pureum");
        Check(pair != null && CompanionLogic.AvailableTalks(co).Contains(pair), "대화 사건 열림");
        int t0 = CompanionLogic.StateOf(co, "pureum").Trust;
        Check(CompanionLogic.HearPair(co, pair) == CompanionLogic.Result.Ok && CompanionLogic.StateOf(co, "pureum").Trust == t0 + CompanionLogic.PairTrust, "대화 사건 신뢰도");
        Check(CompanionLogic.HearPair(co, pair) == CompanionLogic.Result.AlreadyToday && !CompanionLogic.AvailableTalks(co).Contains(pair), "대화 사건은 귀환마다 한 번");
        for (int i = 1; i < CompanionLogic.FriendTalks; i++) { co.Stats.Raids++; CompanionLogic.HearPair(co, pair); }
        Check(CompanionLogic.PairFriends(co, "pureum", "haedam") && HideoutLogic.OutputCount(co, dish) == 1 && HideoutLogic.InputsFor(co, dish)[0].Value == 1 && dish.Inputs[0].Value == 2, "하나짜리 협업은 친한 사이면 재료를 하나 아낌");
        var cr = HideoutLogic.Craft(co, dish); Check(cr == HideoutLogic.Result.Ok && co.Stash.CountOf("food_garden") == 1 && co.Stash.CountOf("crop_veg") == 3, "협업 요리 " + cr + " " + co.Stash.CountOf("food_garden"));
        var cb = ProfileSerializer.FromSave(ProfileSerializer.ToSave(co));
        Check(CompanionLogic.PairHeard(cb, pair.Id) == CompanionLogic.FriendTalks && !CompanionLogic.AvailableTalks(cb).Contains(pair), "대화 사건 저장");
        foreach (var x in CompanionDatabase.Pairs) Check(CompanionDatabase.Get(x.A) != null && CompanionDatabase.Get(x.B) != null && x.Talks.Count > 0, "관계 자료 " + x.Id);
        foreach (var rc in HideoutDatabase.Recipes)
            if (!string.IsNullOrEmpty(rc.Partner)) Check(CompanionDatabase.Get(rc.Partner) != null && CompanionDatabase.ForStation(rc.Station)?.Id != rc.Partner, "협업 상대 " + rc.Id);

        // 지원 동료 고르기
        var pk = PlayerProfile.CreateNew();
        foreach (var c in CompanionDatabase.All) { var cs = CompanionLogic.StateOf(pk, c.Id); cs.Joined = true; cs.Trust = 300 + c.Id.Length; }
        var low = CompanionDatabase.Get("moa");
        CompanionLogic.StateOf(pk, "moa").Trust = 300;
        Check(CompanionLogic.TogglePick(pk, low) && CompanionLogic.Supporters(pk)[0].Id == "moa", "고른 동료가 먼저 지원");
        foreach (var id in new[] { "haedam", "arin", "galpi" }) CompanionLogic.TogglePick(pk, CompanionDatabase.Get(id));
        Check(pk.SupportPicks.Count == CompanionLogic.SupporterLimit(pk) && !pk.SupportPicks.Contains("moa"), "고른 수는 한도까지");
        Check(!CompanionLogic.TogglePick(pk, CompanionDatabase.Get("haedam")) && !pk.SupportPicks.Contains("haedam"), "다시 누르면 뺌");
        Check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(pk)).SupportPicks.Count == pk.SupportPicks.Count, "지원 동료 저장");
        var nogift = PlayerProfile.CreateNew();
        CompanionLogic.StateOf(nogift, "haedam").Joined = true;
        var plain = ItemDatabase.Create("mat_bolts");
        nogift.Stash.TryAdd(plain);
        Check(CompanionLogic.Gift(nogift, CompanionDatabase.Get("haedam"), plain, out int pg) == CompanionLogic.Result.Ok && pg == CompanionLogic.GiftTrust, "아무 물건 선물");

        // 출격 지역의 구조 신호
        var rs = PlayerProfile.CreateNew();
        var hd = CompanionDatabase.Get("haedam");
        Check(hd.RescueItem == "rescue_haedam" && ItemDatabase.Get(hd.RescueItem) != null && hd.JoinItems[0].Key == hd.RescueItem, "구조형 동료 핵심 장치");
        Check(!CompanionLogic.ShouldPlaceRescue(rs, hd, "residential"), "등급이 낮으면 구조 신호 없음");
        rs.Experience = PlayerProfile.XpForLevel(3);
        Check(CompanionLogic.ShouldPlaceRescue(rs, hd, "residential") && !CompanionLogic.ShouldPlaceRescue(rs, hd, "factory"), "맞는 지역에만 구조 신호");
        rs.Stash.TryAdd(ItemDatabase.Create(hd.RescueItem));
        Check(!CompanionLogic.ShouldPlaceRescue(rs, hd, "residential"), "핵심 장치를 가졌으면 다시 놓지 않음");
        // 합쳐진 지도의 옛 생환 기록은 새 이름표로 이어진다
        var oldMaps = ProfileSerializer.ToSave(rs);
        oldMaps.escapedMaps = new List<string> { "port", "hospital", "factory_night", "woods" };
        var moved = ProfileSerializer.FromSave(oldMaps).Stats.EscapedMaps;
        Check(moved.Count == 2 && moved.Contains("factory") && moved.Contains("woods"), "옛 지도 생환 기록 이어짐");
        Check(MapDatabase.Renamed.All(kv => MapDatabase.Get(kv.Value) != null && MapDatabase.Get(kv.Value).Id == kv.Value), "옛 지도 이름표가 가리키는 지도 있음");
        rs.Stats.EscapedMaps.Add("residential");
        Stock(rs, "val_eye", 1); Stock(rs, "mat_wire", 2);
        Check(CompanionLogic.Join(rs, hd) == CompanionLogic.Result.Ok && rs.Stash.CountOf(hd.RescueItem) == 0, "핵심 장치로 고쳐 데려오기");
        Check(!CompanionLogic.ShouldPlaceRescue(rs, hd, "residential"), "합류 뒤 구조 신호 없음");
        foreach (var c in CompanionDatabase.All) Check((c.Join == CompanionJoin.Rescue) == !string.IsNullOrEmpty(c.RescueItem), "구조형만 핵심 장치 " + c.Id);

        // 저장과 불러오기
        var back = ProfileSerializer.FromSave(ProfileSerializer.ToSave(q));
        Check(CompanionLogic.IsBonded(back, "mushoe") && HideoutLogic.LevelOf(back, StationType.Infirmary) == 5, "동료 상태 저장");
        var hb = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(CompanionLogic.StateOf(hb, "haedam").Trust == hs.Trust && CompanionLogic.StateOf(hb, "haedam").GiftRaid == hs.GiftRaid, "신뢰도·선물 기록 저장");
        var old = ProfileSerializer.ToSave(PlayerProfile.CreateNew());
        old.stations = new int[5];
        old.companions = null;
        var ol = ProfileSerializer.FromSave(old);
        Check(ol.StationLevels.Length == HideoutLogic.StationCount && CompanionLogic.JoinedCount(ol) == 0, "예전 저장 파일 불러오기");
    }

    static void DwellingTests()
    {
        Check(DwellingDatabase.Rooms.Count == 22 && DwellingDatabase.Themes.Count == 7, "방 22개·주제 7개");
        foreach (var th in DwellingDatabase.Themes)
            foreach (var id in th.Items) Check(ItemDatabase.Get(id)?.Decor?.Theme == th.Id, "주제 가구 " + id);
        foreach (var c in CompanionDatabase.All) Check(DwellingDatabase.GetTheme(c.LikedTheme) != null, "동료 취향 주제 " + c.Id);

        var p = PlayerProfile.CreateNew();
        p.Money = 10_000_000;
        Check(DwellingLogic.Grade(p) == 1 && DwellingLogic.RestoredCount(p) == 1, "시작은 1등급, 방 하나");
        var bed = DwellingDatabase.GetRoom("s_bed1");
        Check(DwellingLogic.CanRestore(p, bed) == DwellingLogic.Result.Locked, "2층은 3등급부터");
        var side = DwellingDatabase.GetRoom("g_side");
        Check(DwellingLogic.CanRestore(p, side) == DwellingLogic.Result.NoItems, "방 복구 재료 부족");
        Stock(p, "mat_cloth", 2); Stock(p, "mat_bolts", 2);
        long m = p.Money;
        Check(DwellingLogic.Restore(p, side) == DwellingLogic.Result.Ok && p.Money == m - side.Money && DwellingLogic.RestoredCount(p) == 2, "방 복구");

        // 아늑함: 같은 물건 반복은 줄고, 주제를 맞추면 늘어난다
        var hall = DwellingDatabase.GetRoom("g_hall");
        var g = DwellingLogic.GridOf(p, hall);
        Check(!g.TryAdd(ItemDatabase.Create("ammo_9", 10)), "방에는 가구와 유물만");
        g.TryAdd(ItemDatabase.Create("deco_home_clock"));
        Check(DwellingLogic.RoomComfort(p, hall) == 3, "가구 하나 아늑함");
        g.TryAdd(ItemDatabase.Create("deco_home_clock"));
        g.TryAdd(ItemDatabase.Create("deco_home_clock"));
        Check(DwellingLogic.RoomComfort(p, hall) == 5, "같은 가구 반복 " + DwellingLogic.RoomComfort(p, hall));
        g.TryAdd(ItemDatabase.Create("deco_home_table"));
        g.TryAdd(ItemDatabase.Create("deco_home_sofa"));
        Check(DwellingLogic.CompletedThemes(p, hall).Contains("옛 가정집") && DwellingLogic.RoomComfort(p, hall) == (int)System.Math.Round((3 + 1.5f + 6 + 8) * 1.5f), "주제 묶음 완성 1.5배 " + DwellingLogic.RoomComfort(p, hall));
        g.TryAdd(ItemDatabase.Create("rel_ring"));
        int withRelic = DwellingLogic.RoomComfort(p, hall);
        Check(withRelic > 28, "유물도 아늑함");
        Check(DwellingLogic.ComfortOf(ItemDatabase.Get("rel_ring"), RoomKind.Display) > DwellingLogic.ComfortOf(ItemDatabase.Get("rel_ring"), RoomKind.Living), "전시 방에서 유물 아늑함 증가");

        // 개인 방과 취향
        var haedam = CompanionDatabase.Get("haedam");
        Check(DwellingLogic.AssignRoom(p, hall, "haedam") == DwellingLogic.Result.NotJoined, "합류 전엔 방 못 줌");
        CompanionLogic.StateOf(p, "haedam").Joined = true;
        Check(DwellingLogic.AssignRoom(p, DwellingDatabase.GetRoom("g_work"), "haedam") == DwellingLogic.Result.NotRestored, "안 되찾은 방");
        Check(DwellingLogic.AssignRoom(p, hall, "haedam") == DwellingLogic.Result.Ok && DwellingLogic.RoomOfCompanion(p, "haedam") == hall, "개인 방 내주기");
        Check(DwellingLogic.TasteMatch(p, haedam) == 1f && DwellingLogic.RoomTrust(p, haedam) == 20, "가정집 취향 꼭 맞음");
        int t0 = CompanionLogic.StateOf(p, "haedam").Trust;
        DwellingLogic.OnRaidReturn(p);
        Check(CompanionLogic.StateOf(p, "haedam").Trust == t0 + 20, "귀환마다 개인 방 신뢰도");
        Check(DwellingLogic.AssignRoom(p, side, "haedam") == DwellingLogic.Result.Ok && DwellingLogic.OwnerOf(p, hall) == null, "방 옮기면 예전 방 비움");

        // 저장
        var back = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(DwellingLogic.RestoredCount(back) == 2 && DwellingLogic.RoomComfort(back, hall) == withRelic && DwellingLogic.OwnerOf(back, side) == "haedam", "방과 가구 저장");

        // 등급과 특화 가지
        var q = PlayerProfile.CreateNew();
        q.Money = 10_000_000;
        Check(DwellingLogic.ChooseBranch(q, Branch.Supply) == DwellingLogic.Result.LowGrade, "4등급 전엔 가지 못 고름");
        int i = 0;
        foreach (var r in DwellingDatabase.Rooms) if (i++ < 13) q.RestoredRooms.Add(r.Id);
        for (int k = 0; k < HideoutLogic.StationCount; k++) q.StationLevels[k] = 3;
        Check(DwellingLogic.Grade(q) == 1, "동료가 없으면 1등급 " + DwellingLogic.Grade(q));
        foreach (var c in new[] { "mushoe", "haedam" }) CompanionLogic.StateOf(q, c).Joined = true;
        Check(DwellingLogic.Grade(q) == 3, "동료 둘이면 3등급 " + DwellingLogic.Grade(q));
        foreach (var c in new[] { "byeorim", "bulssi", "gyeol" }) CompanionLogic.StateOf(q, c).Joined = true;
        Check(DwellingLogic.Grade(q) == 4, "4등급");
        long qm = q.Money;
        Check(DwellingLogic.ChooseBranch(q, Branch.Supply) == DwellingLogic.Result.Ok && q.Money == qm, "첫 가지는 무료");
        q.StationLevels[(int)StationType.Garden] = 1; q.GardenSince = 0;
        Check(HideoutLogic.GardenCapOf(q) == HideoutLogic.GardenCap(1) + 2, "보급 가지 재배 상한");
        var soup = HideoutDatabase.GetRecipe("r_ration");
        Check(HideoutLogic.OutputCount(q, soup) == 2, "도시락 2개는 1.2배여도 2개");
        Check(DwellingLogic.ChooseBranch(q, Branch.Recon) == DwellingLogic.Result.Ok && q.Money == qm - DwellingLogic.BranchChangeCost, "가지 바꾸기 비용");
        Check(System.Math.Abs(HideoutLogic.XpMultiplier(q) - (1.35f + 0.1f)) < 0.001f, "정찰 가지 경험치");
        Check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(q)).Branch == (int)Branch.Recon, "가지 저장");
        Check(CompanionLogic.SupporterLimit(q) == CompanionLogic.MaxSupporters, "지원 인원 기본");
    }

    static bool Overlap(RoomPlot a, RoomPlot b) =>
        a.X < b.X + b.W && b.X < a.X + a.W && a.Z < b.Z + b.D && b.Z < a.Z + a.D;

    static void LayoutTests()
    {
        var rooms = DwellingDatabase.Rooms;
        var stations = new List<StationType>();
        foreach (var s in HideoutDatabase.Stations) stations.Add(s.Type);
        var floors = HideoutLayout.Floors(rooms);
        Check(floors.Count == 5 && floors[0] == Floor.Basement && floors[1] == Floor.Ground && floors[4] == Floor.Roof, "층 순서: 지하부터 옥상까지");
        int placed = 0;
        foreach (var f in floors)
        {
            var plan = HideoutLayout.Plan(f, rooms, stations);
            int want = rooms.Count(r => r.Floor == f);
            placed += plan.Rooms.Count;
            Check(plan.Rooms.Count == want, "층 방 수 " + f);
            for (int i = 0; i < plan.Rooms.Count; i++)
                for (int j = i + 1; j < plan.Rooms.Count; j++)
                    Check(!Overlap(plan.Rooms[i], plan.Rooms[j]), $"방 겹침 없음 {plan.Rooms[i].Room.Id}·{plan.Rooms[j].Room.Id}");
            float half = HideoutLayout.CorridorWidth * 0.5f;
            foreach (var r in plan.Rooms)
            {
                // 방은 복도에 맞닿고, 계단칸과 겹치지 않는다
                Check(r.X >= HideoutLayout.StairLength && r.X + r.W <= plan.CorridorX1 + 0.001f, "방이 복도 옆에 " + r.Room.Id);
                Check(Math.Abs(r.DoorZ - (r.North ? half : -half)) < 0.001f, "문이 복도 쪽 " + r.Room.Id);
                // 가구 칸 네 귀퉁이가 모두 방 바닥 안
                HideoutLayout.CellCenter(r, 0, 0, 1, 1, out float ax, out float az);
                HideoutLayout.CellCenter(r, r.Room.Width - 1, r.Room.Height - 1, 1, 1, out float bx, out float bz);
                Check(r.Contains(ax, az) && r.Contains(bx, bz), "가구 칸이 방 안 " + r.Room.Id);
                // 첫 줄(gy = 0)은 안쪽 벽, 마지막 줄은 문 쪽
                Check(Math.Abs(bz - r.DoorZ) < Math.Abs(az - r.DoorZ), "가구 줄은 안쪽 벽부터 " + r.Room.Id);
                Check(Math.Abs(Math.Abs(bz - r.DoorZ) - (HideoutLayout.Pad + 0.5f)) < 0.001f, "문 앞 걸을 띠 " + r.Room.Id);
                for (int k = 0; k < 3; k++)
                {
                    HideoutLayout.StandSpot(r, k, out float sx, out float sz);
                    Check(r.Contains(sx, sz) && Math.Abs(sz - r.DoorZ) < HideoutLayout.Pad, "동료 자리가 방 안 띠 " + r.Room.Id);
                }
                HideoutLayout.StandSpot(r, 0, out float s0, out _);
                Check(Math.Abs(s0 - r.DoorX) > HideoutLayout.DoorWidth * 0.5f + 0.25f, "동료가 문을 막지 않음 " + r.Room.Id);
            }
            HideoutLayout.Arrival(plan, null, out float px, out float pz);
            Check(plan.RoomAt(px, pz) == null && Math.Abs(pz) < half, "처음 서는 곳은 복도");
            if (f == Floor.Ground)
            {
                Check(plan.HasHall && plan.Stations.Count == stations.Count && stations.Count == 11, "1층 작업 마당에 시설 11곳");
                foreach (var sp in plan.Stations)
                {
                    Check(sp.X > plan.HallX0 && sp.X < plan.HallX1 && Math.Abs(sp.Z) < HideoutLayout.HallDepth * 0.5f, "시설이 작업 마당 안 " + sp.Type);
                    HideoutLayout.KeeperSpot(sp, out float kx, out float kz);
                    Check(kx < plan.HallX1 && Math.Abs(kz) < HideoutLayout.HallDepth * 0.5f, "담당 동료 자리 " + sp.Type);
                }
                Check(plan.Down == Floor.Basement && plan.Up == Floor.Second, "1층 위아래");
            }
            else Check(!plan.HasHall && plan.Stations.Count == 0, "시설은 1층에만 " + f);
            if (f == Floor.Roof) Check(plan.Up == null && plan.Down == Floor.Third, "옥상은 꼭대기");
            if (f == Floor.Basement) Check(plan.Down == null, "지하는 바닥");
        }
        Check(placed == rooms.Count, "모든 방 배치");

        // 방이 늘거나 빠져도 동작한다 (모드)
        var extra = new List<RoomDefinition>(rooms);
        for (int i = 0; i < 6; i++)
            extra.Add(new RoomDefinition { Id = "mod_room" + i, Name = "모드 방", Floor = Floor.Roof, Kind = RoomKind.Living, Width = 3 + i, Height = 2 + i % 3 });
        var roof = HideoutLayout.Plan(Floor.Roof, extra, null);
        Check(roof.Rooms.Count == 7, "모드 방이 옥상에 더해짐");
        bool ok = true;
        for (int i = 0; i < roof.Rooms.Count; i++)
            for (int j = i + 1; j < roof.Rooms.Count; j++) if (Overlap(roof.Rooms[i], roof.Rooms[j])) ok = false;
        Check(ok, "모드 방도 겹치지 않음");
        var noBasement = rooms.Where(r => r.Floor != Floor.Basement).ToList();
        var g2 = HideoutLayout.Plan(Floor.Ground, noBasement, stations);
        Check(g2.Down == null && HideoutLayout.Floors(noBasement).Count == 4, "지하 방이 없으면 지하 계단도 없음");
        var empty = HideoutLayout.Plan(Floor.Ground, new List<RoomDefinition>(), stations);
        Check(empty.Rooms.Count == 0 && empty.Up == null && empty.Down == null && empty.CorridorX1 > empty.CorridorX0 && empty.HasHall, "방이 하나도 없어도 1층은 있음");
    }

    static void LootTests()
    {
        var rng = new Random(7);
        foreach (ContainerKind k in Enum.GetValues(typeof(ContainerKind)))
        {
            LootTable.GridSize(k, out int w, out int h);
            var g = new GridInventory(w, h);
            for (int i = 0; i < 20; i++) { g.Clear(); LootTable.Fill(g, k, rng); }
            Check(true, "전리품 " + k);
        }
    }

    static void ContentTests()
    {
        // 기본 자료가 모두 등록되었는지
        Check(ItemDatabase.All.Count >= 60, "물건 60개 이상 등록");
        Check(MapDatabase.All.Count == 7, "지도 7개 등록");
        Check(QuestDatabase.All.Count == 23, "임무 23개 등록");
        Check(TraderDatabase.All.Count == 2, "상인 2명 등록");
        Check(HideoutDatabase.Stations.Count == HideoutLogic.StationCount && HideoutDatabase.Recipes.Count == 62, "은신처 시설 11개·제작법 62개");
        Check(CompanionDatabase.All.Count == 11, "동료 인형 11명 등록");
        Check(EnemyDatabase.All.Count == 6, "적 6종 등록");
        Check(ContainerDatabase.All.Count == 5, "상자 5종 등록");
        Check(LookDatabase.Colors(LookSlot.Hair).Count == 7 && LookDatabase.Colors(LookSlot.Eyes).Count == 5
              && LookDatabase.Colors(LookSlot.Outfit).Count == 5, "외형 색 7·5·5");
        // 자료끼리 이어진 이름표가 모두 실제로 있는지
        foreach (var q in QuestDatabase.All)
        {
            Check(q.ItemId == null || ItemDatabase.Get(q.ItemId) != null, "임무 납품 물건 있음: " + q.Id);
            Check(q.MapId == null || MapDatabase.Find(q.MapId) != null, "임무 지도 있음: " + q.Id);
            Check(q.RequiresQuest == null || QuestDatabase.Get(q.RequiresQuest) != null, "선행 임무 있음: " + q.Id);
            foreach (var r in q.RewardItems) Check(ItemDatabase.Get(r.Key) != null, "임무 보상 물건 있음: " + r.Key);
        }
        foreach (var r in HideoutDatabase.Recipes)
        {
            Check(ItemDatabase.Get(r.OutputId) != null, "제작 결과 물건 있음: " + r.Id);
            foreach (var i in r.Inputs) Check(ItemDatabase.Get(i.Key) != null, "제작 재료 있음: " + i.Key);
        }
        foreach (var st in HideoutDatabase.Stations)
            foreach (var l in st.Levels)
                foreach (var i in l.Items) Check(ItemDatabase.Get(i.Key) != null, "시설 재료 있음: " + i.Key);
        foreach (var t in TraderDatabase.All)
        {
            Check(t.Offers.Count > 10, "상인 판매 목록: " + t.Id);
            foreach (var o in t.Offers) Check(ItemDatabase.Get(o.ItemId) != null, "판매 물건 있음: " + o.ItemId);
        }
        foreach (var e in EnemyDatabase.All)
            foreach (var w in e.Weapons) Check(ItemDatabase.Get(w.ItemId)?.Weapon != null, "적 총 있음: " + w.ItemId);
        // 적 총 고르기: 0~99 전체가 목록 안의 총을 고른다
        var soldier = EnemyDatabase.Get(EnemyKind.Soldier);
        Check(soldier.PickWeapon(0) == "wpn_hg_t1" && soldier.PickWeapon(31) == "wpn_hg_t1" && soldier.PickWeapon(32) == "wpn_hg_t2", "병사 총 고르기 경계");
        Check(soldier.PickWeapon(99) == "wpn_ar_t2", "병사 총 고르기 끝");
        Check(EnemyDatabase.Get(EnemyKind.Rusher).PickWeapon(50) == null, "가위 인형은 맨손");
        // 다시 불러도 개수가 늘지 않는다
        BaseContent.Register();
        Check(ItemDatabase.All.Count == ItemDatabase.All.Distinct().Count() && MapDatabase.All.Count == 7, "다시 등록해도 중복 없음");
    }

    static PlanPoint PlanCorner(PlanItem i, float x, float z)
    {
        double a = i.Yaw * Math.PI / 180.0;
        return new PlanPoint(i.X + (float)(x * Math.Cos(a) + z * Math.Sin(a)), i.Z + (float)(-x * Math.Sin(a) + z * Math.Cos(a)));
    }

    /// <summary>돌아간 두 상자가 겹치는지 (네 축 어느 쪽으로도 갈라지지 않으면 겹침).</summary>
    static bool PlanOverlap(PlanItem a, PlanItem b)
    {
        PlanPoint[] C(PlanItem i)
        {
            var (w, _, d) = PlanItem.SizeOf(i.Kind);
            return new[] { PlanCorner(i, -w / 2, -d / 2), PlanCorner(i, w / 2, -d / 2), PlanCorner(i, w / 2, d / 2), PlanCorner(i, -w / 2, d / 2) };
        }
        PlanPoint[] p = C(a), q = C(b);
        foreach (float yaw in new[] { a.Yaw, a.Yaw + 90f, b.Yaw, b.Yaw + 90f })
        {
            double r = yaw * Math.PI / 180.0;
            float On(PlanPoint v) => (float)(v.X * Math.Cos(r) - v.Z * Math.Sin(r));
            if (p.Max(On) <= q.Min(On) + 0.01f || q.Max(On) <= p.Min(On) + 0.01f) return false;
        }
        return true;
    }

    static float PlanReach(PlanItem i)
    {
        var (w, _, d) = PlanItem.SizeOf(i.Kind);
        return (float)Math.Sqrt(w * w + d * d) * 0.5f;
    }

    /// <summary>고정 지도 설계도: 겹친 물건, 막힌 길, 출발 자리마다 열리는 탈출구와 적 자리를 검사한다.</summary>
    static void WeatherTests()
    {
        var seen = new int[5];
        bool snowOk = true, same = true;
        for (int s = -3000; s < 3000; s++)
        {
            var w = WeatherRules.Pick(s, MapLayout.Woods);
            seen[(int)w]++;
            same &= w == WeatherRules.Pick(s, MapLayout.Woods);
            var c = WeatherRules.Pick(s, MapLayout.Snow);
            snowOk &= c == Weather.Clear || c == Weather.Blizzard;
        }
        Check(snowOk, "눈 덮인 지도에는 눈과 눈보라뿐");
        Check(same, "같은 씨앗이면 같은 날씨");
        Check(seen[4] == 0 && seen[0] > 2500 && seen[1] > 700 && seen[2] > 450 && seen[3] > 900, "날씨가 고루 나옴 " + string.Join(",", seen));
        foreach (Weather w in System.Enum.GetValues(typeof(Weather)))
            Check(WeatherRules.Sight(w) > 0.6f && WeatherRules.Sight(w) <= 1f && WeatherRules.Hearing(w) > 0.6f && WeatherRules.Hearing(w) <= 1f && WeatherRules.Name(w, false).Length > 0, "날씨 영향 범위 " + w);
    }

    static void DayClockTests()
    {
        Check(DayClock.Darkness(12f) == 0f && DayClock.Darkness(0f) == 1f && DayClock.Darkness(23.9f) == 1f, "한낮은 밝고 한밤은 어두움");
        Check(!DayClock.IsNight(DayClock.FirstHour), "첫 출격은 낮");
        // 한 바퀴를 촘촘히 돌며 밝기·노을이 튀지 않고 낮밤이 꼭 두 번 바뀌는지
        int flips = 0;
        bool smooth = true, inRange = true, sky = true;
        for (int i = 0; i < 2400; i++)
        {
            float a = i / 100f, b = (i + 1) / 100f;
            if (DayClock.IsNight(a) != DayClock.IsNight(b)) flips++;
            if (Math.Abs(DayClock.Darkness(a) - DayClock.Darkness(b)) > 0.01f || Math.Abs(DayClock.Glow(a) - DayClock.Glow(b)) > 0.02f) smooth = false;
            if (DayClock.Darkness(a) < 0f || DayClock.Darkness(a) > 1f || DayClock.Glow(a) < 0f || DayClock.Glow(a) > 1f) inRange = false;
            float p = DayClock.SkyPath(a);
            if (p < 0f || p > 1f) inRange = false;
            // 해와 달이 자리를 바꿀 때는 둘 다 빛이 거의 없어야 한다
            if (Math.Abs(p - DayClock.SkyPath(b)) > 0.5f && Math.Abs(DayClock.Darkness(b) - 0.5f) > 0.02f) sky = false;
        }
        Check(flips == 2 && smooth && inRange && sky, $"하루의 흐름 (바뀜 {flips}번, 매끄러움 {smooth}, 범위 {inRange}, 해달 교대 {sky})");
        Check(Math.Abs(DayClock.Advance(20f, DayClock.SecondsPerDay / 4f) - 2f) < 0.001f, "자정을 넘겨 흐름");
        float h = 9f;
        for (int i = 0; i < 36000; i++) h = DayClock.Advance(h, 0.1f);
        Check(Math.Abs(h - 9f) < 0.1f, "잘게 나눠 흘려도 하루에 한 바퀴 " + h);
        foreach (float at in new[] { 0f, 5f, 9f, 19f, 23f })
        {
            float s = DayClock.SecondsToChange(at);
            Check(DayClock.IsNight(DayClock.Advance(at, s - 20f)) == DayClock.IsNight(at) && DayClock.IsNight(DayClock.Advance(at, s + 20f)) != DayClock.IsNight(at), "낮밤이 바뀔 때까지 남은 시간 " + at);
        }
        foreach (var m in MapDatabase.All)
            for (float at = 0f; at < 24f; at += 1f)
                Check(DayClock.SecondsToChange(at) < m.DurationMinutes * 60f, m.Name + " 한 판 안에 낮밤이 바뀜 " + at);
        Check(DayClock.Wrap(-1f) == 23f && DayClock.Wrap(24f) == 0f && DayClock.Wrap(float.NaN) == DayClock.FirstHour, "시각 바로잡기");
        Check(DayClock.Text(20.75f) == "20:40 밤" && DayClock.Text(9f) == "09:00 아침", "시각 글 " + DayClock.Text(20.75f) + ", " + DayClock.Text(9f));
        var pr = PlayerProfile.CreateNew();
        pr.WorldHour = 21.5f;
        Check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(pr)).WorldHour == 21.5f, "시각 저장");
        Check(ProfileSerializer.FromSave(new ProfileSave()).WorldHour == DayClock.FirstHour, "시각이 없는 예전 저장은 아침");
    }

    static void PlanTests()
    {
        BigInteriorTests.Run(Check);
        LampWashTests.Run(Check);
        SmallPlaceTests.Run(Check);
        ImpactTests.Run(Check);
        FacadeTests.Run(Check);
        HouseTests.Run(Check);
        SeeThroughTests.Run(Check);
        HorizonTests.Run(Check);
        SkyPaintTests.Run(Check);
        TrackTests.Run(Check);
        EnemyOutfitTests.Run(Check);
        WornTests.Run(Check);
        GroundTests.Run(Check);
        PavingTests.Run(Check);
        EdgeTests.Run(Check);
        ScarTests.Run(Check);
        CampTests.Run(Check);
        CellSealTests.Run(Check);
        InnerWallTests.Run(Check);
        InnerLightTests.Run(Check);
        HallLightTests.Run(Check);
        RoofTopTests.Run(Check);
        HallTests.Run(Check);
        HallBugTests.Run(Check);
        FarTests.Ground(Check);
        LandmarkTests.Maps(Check);
        YardWallTests.Run(Check);
        OverheadTests.Run(Check);
        NightGlowTests.Run(Check);
        ScarLightBugTests.Run(Check);
        ExitTests.Run(Check);
        NatureTests.Run(Check);
        FoliageTests.Run(Check);
        FarTreeTests.Run(Check);
        SmallFixTests.Run(Check);
        // 큰 지도는 격자가 넓어 오래 걸리므로 지도마다 나눠 함께 돌린다
        Parallel.ForEach(MapDatabase.All.ToList(), map =>
        {
            var m = map.Plan;
            if (m == null) return;
            string N(string what, float x, float z) => $"{map.Id} {what} ({x}, {z})";
            const float Agent = 0.45f, Step = 0.25f;
            float Half = m.Half;
            Check(Half * 2f / 5.9f > 105f && Half * 2f / 5.9f < 135f, map.Id + " 끝에서 끝까지 달려서 약 2분");
            var trees = m.Trees();
            Check(trees.Count == m.Trees().Count && trees.Count > 0 && trees[0].To(m.Trees()[0]) == 0f, map.Id + " 나무 자리는 늘 같음");
            // 설계도 저장과 되읽기: 빌드가 구운 것을 게임이 그대로 쓴다
            var saved = m.Save();
            int itemsBefore = m.Items.Count;
            var broken = new byte[saved.Length - 9];
            System.Array.Copy(saved, broken, broken.Length);
            Check(!m.Restore(broken) && !m.Restored && m.Items.Count == itemsBefore, map.Id + " 깨진 설계도는 읽지 않음");
            Check(m.Restore(saved) && m.Restored && m.Items.Count == itemsBefore && m.Trees().Count == trees.Count, map.Id + " 설계도 되읽기");
            Check(System.Linq.Enumerable.SequenceEqual(m.Save(), saved), map.Id + " 되읽은 설계도가 바이트까지 같음");
            // 기계마다 달리 계산된 건물 자리도 저장한 것으로 바로잡히는지
            var far = m.Buildings[m.Buildings.Count - 1];
            m.Buildings[m.Buildings.Count - 1] = new PlanBuilding(far.Name, far.Look, far.X0 + 1, far.Z0, far.X1 + 1, far.Z1, far.Height);
            Check(m.Restore(saved) && System.Linq.Enumerable.SequenceEqual(m.Save(), saved), map.Id + " 어긋난 건물도 저장한 자리로");
            m.Buildings.RemoveAt(m.Buildings.Count - 1);
            Check(m.Restore(saved) && System.Linq.Enumerable.SequenceEqual(m.Save(), saved), map.Id + " 모자란 건물도 저장한 대로");

            // 설계도에 적은 자리가 벽·물건과 겹치지 않는지
            void Free(string what, PlanPoint p, float r) => Check(Math.Abs(p.X) < Half - r && Math.Abs(p.Z) < Half - r && !m.Hits(p.X, p.Z, r), N(what, p.X, p.Z) + " 자리가 비어 있음");
            foreach (var c in m.Crates) Free("상자", new PlanPoint(c.X, c.Z), 0.45f);
            foreach (var p in m.EnemySpots) Free("적", p, Agent);
            Check(m.EliteSpots.Count >= map.Elites && map.Elites > 0, map.Id + $" 정예 자리 수 {m.EliteSpots.Count}");
            foreach (var p in m.EliteSpots) Free("정예", p, Agent);
            // 물 찾아보기(칸)와 전부 훑기가 같은 답을 내는지
            bool wet = true;
            for (float x = -Half + 1.3f; x < Half; x += 6.7f)
                for (float z = -Half + 1.7f; z < Half; z += 6.7f)
                    foreach (float r in new[] { 0f, 0.45f, 3.9f }) wet &= m.InWater(x, z, r) == m.Waters.Exists(w => w.Contains(x, z, r));
            Check(wet, map.Id + " 물 찾아보기");
            // 오솔길: 벽·물건·물을 지나지 않고 끊기지 않으며, 나무가 길을 막지 않는다
            foreach (var l in m.Paths)
            {
                for (int i = 0; i < l.Count; i++)
                {
                    if (m.Hits(l[i].X, l[i].Z, 0.3f)) Check(false, N("오솔길이 막힘", l[i].X, l[i].Z));
                    if (i > 0 && l[i].To(l[i - 1]) > MapPlan.PathStep + 0.05f) Check(false, N("오솔길이 끊김", l[i].X, l[i].Z));
                }
                Check(l.Count > 2 && m.OnPath(l[1].X, l[1].Z, 0f), map.Id + " 오솔길 줄기");
            }
            Check(!trees.Exists(t => m.OnPath(t.X, t.Z, 0.4f)), map.Id + " 오솔길 위의 나무");
            // 건물끼리, 건물과 길·철로·물이 겹치지 않는지
            for (int i = 0; i < m.Buildings.Count; i++)
            {
                var b = m.Buildings[i];
                for (int j = i + 1; j < m.Buildings.Count; j++)
                {
                    var o = m.Buildings[j];
                    Check(b.X0 >= o.X1 || o.X0 >= b.X1 || b.Z0 >= o.Z1 || o.Z0 >= b.Z1, $"{map.Id} {b.Name}·{o.Name} 건물 겹침");
                }
                foreach (var r in m.Roads.Concat(m.Rails).Concat(m.Waters))
                    Check(b.X0 >= r.X1 - 0.6f || r.X0 >= b.X1 - 0.6f || b.Z0 >= r.Z1 - 0.6f || r.Z0 >= b.Z1 - 0.6f, $"{map.Id} {b.Name} 길·물과 겹침 ({r.X0},{r.Z0})~({r.X1},{r.Z1})");
                Check(b.X0 > -Half + 2 && b.X1 < Half - 2 && b.Z0 > -Half + 2 && b.Z1 < Half - 2, $"{map.Id} {b.Name} 담장 안");
            }
            foreach (var p in m.CacheSpots) Free("보급고", p, 1.2f);
            foreach (var p in m.RescueSpots) Free("구조", p, 1.2f);
            foreach (var p in m.Lamps) Free("가로등", p, 0.4f);
            foreach (var e in m.Exits) Free("탈출구 " + e.Id, e.At, 3.5f);
            foreach (var s in m.Spawns) Free("출발", s.At, 2f);
            foreach (var b in m.Buildings)
                foreach (var w in b.Walls)
                    foreach (var (from, to) in w.Solids()) Check(to - from > 0.1f, $"{map.Id} {b.Name} 벽 구간 길이 ({w.Line}, {from}~{to})");
            // 물건끼리 겹치거나 벽에 박히지 않는지 (깔개는 뺀다)
            var solid = m.Items.Where(i => PlanItem.SizeOf(i.Kind).h > 0f).ToList();
            for (int i = 0; i < solid.Count; i++)
            {
                var (w, _, d) = PlanItem.SizeOf(solid[i].Kind);
                bool wall = false;
                for (float u = -0.48f; u < 0.5f; u += 0.06f)
                    for (float v = -0.48f; v < 0.5f; v += 0.06f)
                    {
                        var p = PlanCorner(solid[i], u * w, v * d);
                        wall |= m.HitsWall(p.X, p.Z, 0f);
                    }
                Check(!wall, N(solid[i].Kind + " 벽에 박힘", solid[i].X, solid[i].Z));
                for (int j = i + 1; j < solid.Count; j++)
                {
                    float dx = solid[i].X - solid[j].X, dz = solid[i].Z - solid[j].Z;
                    float reach = PlanReach(solid[i]) + PlanReach(solid[j]);
                    if (dx * dx + dz * dz > reach * reach) continue;
                    Check(!PlanOverlap(solid[i], solid[j]), N($"{solid[i].Kind}·{solid[j].Kind} 겹침", solid[i].X, solid[i].Z));
                }
            }
            Check(PlanOverlap(new PlanItem(PlanProp.Bench, 0, 0), new PlanItem(PlanProp.Bench, 0, 1, 90)) && !PlanOverlap(new PlanItem(PlanProp.Bench, 0, 0), new PlanItem(PlanProp.Bench, 0, 1)), "겹침 판정");

            // 첫 출발 자리에서 걸어서 닿는 곳을 격자로 채운다
            int n = (int)(Half * 2 / Step);
            var open = new bool[n, n];
            var seen = new bool[n, n];
            float W(int i) => -Half + (i + 0.5f) * Step;
            int I(float v) => Math.Max(0, Math.Min(n - 1, (int)((v + Half) / Step)));
            for (int x = 0; x < n; x++)
                for (int z = 0; z < n; z++) open[x, z] = !m.Hits(W(x), W(z), Agent);
            foreach (var t in trees)
                for (int x = I(t.X - 1); x <= I(t.X + 1); x++)
                    for (int z = I(t.Z - 1); z <= I(t.Z + 1); z++)
                        if (t.To(new PlanPoint(W(x), W(z))) < 0.2f + Agent) open[x, z] = false;
            var q = new Queue<(int x, int z)>();
            q.Enqueue((I(m.Spawns[0].At.X), I(m.Spawns[0].At.Z)));
            seen[q.Peek().x, q.Peek().z] = true;
            while (q.Count > 0)
            {
                var (x, z) = q.Dequeue();
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int a = x + dx, b = z + dz;
                    if (a < 0 || b < 0 || a >= n || b >= n || seen[a, b] || !open[a, b]) continue;
                    seen[a, b] = true;
                    q.Enqueue((a, b));
                }
            }
            bool Reach(PlanPoint p, float r)
            {
                for (int x = I(p.X - r); x <= I(p.X + r); x++)
                    for (int z = I(p.Z - r); z <= I(p.Z + r); z++)
                        if (seen[x, z] && p.To(new PlanPoint(W(x), W(z))) <= r) return true;
                return false;
            }
            foreach (var s in m.Spawns) Check(Reach(s.At, 0.5f), N("출발 닿음", s.At.X, s.At.Z));
            foreach (var e in m.Exits) Check(Reach(e.At, 0.5f), N("탈출구 닿음", e.At.X, e.At.Z));
            foreach (var p in m.EnemySpots) Check(Reach(p, 0.5f), N("적 닿음", p.X, p.Z));
            foreach (var p in m.EliteSpots) Check(Reach(p, 0.5f), N("정예 닿음", p.X, p.Z));
            foreach (var c in m.Crates) Check(Reach(new PlanPoint(c.X, c.Z), 1f), N("상자 닿음", c.X, c.Z));
            foreach (var p in m.CacheSpots.Concat(m.RescueSpots)) Check(Reach(p, 1f), N("보급고·구조 닿음", p.X, p.Z));
            NoteTests.Places(Check, map, (x, z) => seen[I(x), I(z)]);
            // 모든 문이 막히지 않았는지
            foreach (var b in m.Buildings)
                foreach (var w in b.Walls)
                    foreach (var d in w.Doors)
                    {
                        var p = w.AlongX ? new PlanPoint(d.At, w.Line) : new PlanPoint(w.Line, d.At);
                        Check(Reach(p, 0.3f), N(b.Name + " 문", p.X, p.Z));
                    }

            // 출발 자리마다: 조건 없는 탈출구 셋과 조건부 하나가 멀리 열리고, 적을 놓을 자리가 넉넉하다
            foreach (var s in m.Spawns)
            {
                var exits = s.OpenExits.Select(m.Exit).ToList();
                Check(exits.All(e => e != null) && exits.Count(e => !e.Conditional) == 3 && exits.Count(e => e.Conditional) == 1, N("열린 탈출구 구성", s.At.X, s.At.Z));
                Check(exits.All(e => e != null && e.At.To(s.At) > 90f), N("열린 탈출구가 멂", s.At.X, s.At.Z));
                Check(m.EnemySpots.Count(p => p.To(s.At) >= 52f) >= map.Enemies + 4, N("적 자리 수", s.At.X, s.At.Z));
                Check(m.EnemySpots.Count(p => p.To(s.At) >= 70f) >= 8, N("먼 적 자리 수", s.At.X, s.At.Z));
                Check(m.EliteSpots.All(p => p.To(s.At) >= 52f), N("정예가 멂", s.At.X, s.At.Z));
            }
        });
    }

    static void WeaponClassTests()
    {
        BaseContent.Register();
        // 옛 무기는 모두 지워졌고, 옛 이름표는 같은 분류의 새 총으로 이어진다
        Check(ItemDatabase.Renamed.Count(kv => kv.Key.StartsWith("wpn_")) == 9, "옛 무기 이름표 9개를 새 이름표로 이음");
        foreach (var kv in ItemDatabase.Renamed)
        {
            if (!kv.Key.StartsWith("wpn_")) continue;
            Check(ItemDatabase.Get(kv.Key) == null, "옛 무기는 등록되지 않음: " + kv.Key);
            Check(ItemDatabase.Get(kv.Value)?.Weapon != null && ItemDatabase.Resolve(kv.Key) == kv.Value, "옛 이름표가 새 총으로: " + kv.Key);
        }
        Check(ItemDatabase.Resolve("wpn_hg_t1") == "wpn_hg_t1" && ItemDatabase.Resolve("없는물건") == "없는물건", "지금 이름표와 모르는 이름표는 그대로");
        foreach (var d in ItemDatabase.All)
        {
            Check((int)d.Tier >= 1 && d.Tier <= ItemTiers.Highest, "등급은 1~3: " + d.Id);
            if (d.Category == ItemCategory.Weapon)
                Check(d.Name.StartsWith(((int)d.Tier) + "T"), "총 등급은 이름과 같음: " + d.Id);
        }
        Check(ItemTiers.Name(ItemTier.T2) == "2등급" && ItemTiers.Index(ItemTier.T1) == 0, "등급 이름과 순번");
        Check(RelicLogic.RequiredStudyLevel(ItemDatabase.Get("rel_photo")) == 1 && RelicLogic.RequiredStudyLevel(ItemDatabase.Get("rel_toy")) == 2
              && RelicLogic.RequiredStudyLevel(ItemDatabase.Get("rel_ring")) == 3 && RelicLogic.RequiredStudyLevel(ItemDatabase.Get("rel_final")) == 4, "유물 해독 단계는 예전과 같음");
        int weapons = 0;
        foreach (var d in ItemDatabase.All) if (d.Category == ItemCategory.Weapon) weapons++;
        Check(weapons == 24, "무기는 분류별 1~3등급 24종");
        // 예전 저장 파일: 옛 이름표의 총·마지막 장비 목록·상인 재고 기록을 새 이름표로 읽음
        var old = new ProfileSave { name = "옛 저장", money = 1000 };
        int slotIdx = 0;
        foreach (var kv in ItemDatabase.Renamed)
        {
            old.items.Add(new ItemSave { uid = 900 + slotIdx, id = kv.Key, count = 1, durability = 80f, where = "stash" });
            old.kit.Add(new KitSave { slot = slotIdx, att = -1, id = kv.Key, count = 1 });
            old.stockKeys.Add("kasha:" + kv.Key + ":1"); old.stockCounts.Add(2);
            slotIdx++;
        }
        var loaded = ProfileSerializer.FromSave(old);
        foreach (var kv in ItemDatabase.Renamed)
        {
            Check(loaded.Stash.CountOf(kv.Value) >= 1 && loaded.Stash.CountOf(kv.Key) == 0, "예전 저장의 총을 새 이름표로: " + kv.Key);
            Check(loaded.LastKit.Exists(k => k.Id == kv.Value) && !loaded.LastKit.Exists(k => k.Id == kv.Key), "예전 장비 목록을 새 이름표로: " + kv.Key);
            Check(loaded.StockBought.TryGetValue("kasha:" + kv.Value + ":1", out int bought) && bought >= 2 && !loaded.StockBought.ContainsKey("kasha:" + kv.Key + ":1"),
                  "예전 상인 재고 기록을 새 이름표로: " + kv.Key);
        }
        var classes = (WeaponClass[])Enum.GetValues(typeof(WeaponClass));
        Check(classes.Length == 8, "총기 분류는 여덟 가지");
        foreach (var c in classes)
        {
            ItemDefinition prev = null;
            for (int t = 1; t <= 3; t++)
            {
                string id = "wpn_" + c.ToString().ToLowerInvariant() + "_t" + t;
                var d = ItemDatabase.Get(id);
                Check(d != null && d.Category == ItemCategory.Weapon && d.Weapon != null && d.Weapon.Class == c, "분류별 총 있음: " + id);
                if (d == null) continue;
                Check(d.Name == t + "T" + WeaponClasses.Name(c), "분류별 총 이름: " + id);
                Check(ItemDatabase.Get(d.Weapon.AmmoId)?.Ammo != null, "분류별 총 탄: " + id);
                Check(ItemDatabase.Create(id) != null, "분류별 총 만들기: " + id);
                if (prev != null)
                    Check(d.BasePrice > prev.BasePrice && d.Tier > prev.Tier && d.LootWeight < prev.LootWeight
                          && d.Weapon.Damage >= prev.Weapon.Damage && d.Weapon.Penetration > prev.Weapon.Penetration,
                          "등급이 오르면 값·등급·성능이 오르고 전리품 비중이 낮아짐: " + id);
                prev = d;
            }
        }
        // 부착물·다른 탄을 끼워도 분류는 그대로
        var gun = ItemDatabase.Create("wpn_dmr_t2");
        gun.LoadedAmmoId = "ammo_762_ap";
        Check(gun.Weapon.Class == WeaponClass.DMR, "다른 탄을 넣어도 분류 유지");
        // 모드로 분류 바꾸기
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", Id = "wpn_hg_gold", From = "wpn_smg_t2" }) == null
              && ItemDatabase.Get("wpn_hg_gold").Weapon.Class == WeaponClass.SMG, "모드: 복사한 총은 분류를 물려받음");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_hg_gold", Field = "Weapon.Class", Value = "hg" }) == null
              && ItemDatabase.Get("wpn_hg_gold").Weapon.Class == WeaponClass.HG
              && ItemDatabase.Get("wpn_smg_t2").Weapon.Class == WeaponClass.SMG, "모드: 분류 바꾸기");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_hg_gold", Field = "Weapon.Class", Value = "회전식" }) != null, "모드 오류: 없는 분류");
        BaseContent.Register();
    }

    static void ModTests()
    {
        BaseContent.Register();
        // 수치 바꾸기
        int oldDmg = ItemDatabase.Get("wpn_ar_t2").Weapon.Damage > 0 ? 1 : 0;
        Check(oldDmg == 1, "소총 위력 있음");
        Check(DataPatcher.Apply(new ModPatch { Op = "set", Table = "items", Id = "wpn_ar_t2", Field = "Weapon.Damage", Value = "99" }) == null, "모드: 소총 위력 바꾸기");
        Check(Math.Abs(ItemDatabase.Get("wpn_ar_t2").Weapon.Damage - 99) < 0.01f, "모드: 소총 위력 99");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Name", Value = "황금 소총" }) == null
              && ItemDatabase.Get("wpn_ar_t2").Name == "황금 소총", "모드: 종류를 비우면 set");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Color", Value = "#FFD700" }) == null
              && ItemDatabase.Get("wpn_ar_t2").Color == 0xFFD700, "모드: 색은 #RRGGBB");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Category", Value = "valuable" }) == null
              && ItemDatabase.Get("wpn_ar_t2").Category == ItemCategory.Valuable, "모드: 열거값은 이름으로");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Category", Value = "Weapon" }) == null, "모드: 종류 되돌리기");
        // 등급: 숫자·T숫자·○등급, 예전 희귀도 칸과 값도 읽음
        foreach (var (val, want) in new[] { ("3", ItemTier.T3), ("T1", ItemTier.T1), ("2등급", ItemTier.T2), ("t3", ItemTier.T3) })
            Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Tier", Value = val }) == null
                  && ItemDatabase.Get("wpn_ar_t2").Tier == want, "모드: 등급 " + val);
        foreach (var (val, want) in new[] { ("Common", ItemTier.T1), ("uncommon", ItemTier.T2), ("Rare", ItemTier.T3), ("LEGENDARY", ItemTier.T3) })
            Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Rarity", Value = val }) == null
                  && ItemDatabase.Get("wpn_ar_t2").Tier == want, "모드: 예전 희귀도 값 " + val);
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Tier", Value = "0" }) != null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "Tier", Value = "최고" }) != null, "모드 오류: 없는 등급");
        // 새 물건 = 복사 + 바꾸기. 원본은 그대로여야 한다
        float baseDmg = ItemDatabase.Get("wpn_smg_t2").Weapon.Damage;
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", Id = "wpn_hg_gold", From = "wpn_smg_t2" }) == null, "모드: 물건 복사");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_hg_gold", Field = "Weapon.Damage", Value = "77.5" }) == null, "모드: 복사본 수치");
        Check(ItemDatabase.Get("wpn_hg_gold")?.Weapon.Damage == 77.5f && ItemDatabase.Get("wpn_smg_t2").Weapon.Damage == baseDmg, "모드: 복사본만 바뀜");
        Check(ItemDatabase.Create("wpn_hg_gold") != null, "모드: 새 물건 만들기");
        // 상인 판매 목록에 더하기 (끝 번호 = 새 줄)
        var mira = TraderDatabase.Get("mira");
        int n = mira.Offers.Count;
        Check(DataPatcher.Apply(new ModPatch { Table = "traders", Id = "mira", Field = $"Offers[{n}].ItemId", Value = "wpn_hg_gold" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "traders", Id = "mira", Field = $"Offers[{n}].Price", Value = "12345" }) == null
              && mira.Offers.Count == n + 1 && mira.Offers[n].Price == 12345, "모드: 상인 판매 목록에 더하기");
        Check(DataPatcher.Apply(new ModPatch { Table = "traders", Id = "mira", Field = "Offers[+].ItemId", Value = "med_kit" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "traders", Id = "mira", Field = "Offers[last].Price", Value = "777" }) == null
              && mira.Offers.Count == n + 2 && mira.Offers[n + 1].ItemId == "med_kit" && mira.Offers[n + 1].Price == 777, "모드: [+] 와 [last]");
        Check(DataPatcher.Apply(new ModPatch { Table = "traders", Id = "mira", Field = "CategoryRates[Valuable]", Value = "0.8" }) == null
              && Math.Abs(mira.CategoryRates[ItemCategory.Valuable] - 0.8f) < 0.001f, "모드: 상인 매입 비율");
        // 목록 칸은 쉼표로 통째로
        Check(DataPatcher.Apply(new ModPatch { Table = "containers", Id = "safe", Field = "Categories", Value = "Valuable, Key" }) == null
              && ContainerDatabase.Get(ContainerKind.Safe).Categories.Count == 2, "모드: 상자 종류 목록");
        // 임무 보상 "이름표:개수"
        Check(DataPatcher.Apply(new ModPatch { Table = "quests", Id = "q_cull", Field = "RewardItems[0]", Value = "med_kit:2" }) == null
              && QuestDatabase.Get("q_cull").RewardItems[0].Value == 2, "모드: 임무 보상 더하기");
        // 적 수치, 외형 색 더하기
        Check(DataPatcher.Apply(new ModPatch { Table = "enemies", Id = "boss", Field = "Health", Value = "5" }) == null
              && EnemyDatabase.Get(EnemyKind.Boss).Health == 5f, "모드: 우두머리 체력");
        int hairs = LookDatabase.Colors(LookSlot.Hair).Count;
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "hair", From = "pink", Id = "mint" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "hair", Id = "mint", Field = "Rgb", Value = "#7FE0C0" }) == null
              && LookDatabase.Colors(LookSlot.Hair).Count == hairs + 1, "모드: 머리색 더하기");
        // 잘못된 줄은 이유를 알려 주고 아무것도 망가뜨리지 않는다
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "없는것", Field = "Name", Value = "x" }) != null, "모드 오류: 없는 물건");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "없는칸", Value = "x" }) != null, "모드 오류: 없는 칸");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_ar_t2", Field = "BasePrice", Value = "많이" }) != null, "모드 오류: 숫자 아님");
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "enemies", From = "boss", Id = "boss2" }) != null, "모드 오류: 적 종류는 더할 수 없음");
        Check(DataPatcher.Apply(new ModPatch { Op = "remove", Table = "quests", Id = "q_final" }) == null && QuestDatabase.Get("q_final") == null, "모드: 임무 지우기");
        // 다시 불러오면 원래대로
        BaseContent.Register();
        Check(ItemDatabase.Get("wpn_hg_gold") == null && ItemDatabase.Get("wpn_ar_t2").Name != "황금 소총" && QuestDatabase.Get("q_final") != null, "다시 불러오면 기본 자료로 돌아감");
    }

    static void BodyTests()
    {
        // 부위마다 플레이어가 고를 모양이 둘 이상, 이름표는 겹치지 않음
        var seen = new HashSet<string>();
        foreach (var s in BodyDatabase.All) Check(seen.Add(s.Id), "모양 이름표 겹침 없음: " + s.Id);
        foreach (var r in BodyRegions.All) Check(BodyDatabase.ShapesOf(r.Id, true).Count >= 2, "부위마다 모양 2개 이상: " + r.Id);
        foreach (var s in BodyDatabase.All) Check(BodyRegions.Get(s.Region) != null, "모양의 부위가 있음: " + s.Id);

        // 저장 글자 왕복
        var b = BodyPreset.PlayerDefault();
        b.SetShape(BodyRegions.Eyes, "eyes_sharp");
        b.SetParam("eyes.size", 1.1f);
        b.SetParam("eyes.size2", 3f);
        b.SetParam("body.height", 9f);
        b.Colors[BodyColors.HairTip] = 0x8CBFFA;
        var q = BodyPreset.Parse(b.ToText());
        Check(q.Shape(BodyRegions.Eyes) == "eyes_sharp", "눈 모양 보존");
        Check(Math.Abs(q.Param("eyes.size") - 1.1f) < 0.001f, "수치 보존");
        Check(Math.Abs(q.Param("body.height") - 1.05f) < 0.001f, "수치는 범위 안으로");
        Check(q.HairTipColor == 0x8CBFFA && q.HairColor == 0xFAA8C7, "머리색·끝색 보존");
        Check(q.Shape(BodyRegions.Nose) == "nose_dot", "고르지 않은 부위는 기본 모양");
        Check(BodyPreset.Parse("s.eyes=없는모양;zz=1;n99=x").Shape(BodyRegions.Eyes) == "eyes_round", "모르는 모양·칸은 기본값");

        // 오드아이
        b = BodyPreset.PlayerDefault();
        Check(!b.OddEye && b.IrisRightEffective.Color == b.IrisLeft.Color, "기본은 양쪽 같은 눈");
        b.SetIris(1, 0xF2BF40);
        Check(b.IrisLeft.Color == 0xF2BF40, "오드아이가 꺼져 있으면 양쪽이 함께 바뀜");
        b.SetOddEye(true);
        Check(b.OddEye && b.IrisRight.Color == 0xF2BF40, "켜면 오른쪽이 왼쪽을 복사");
        b.SetIris(1, 0x4CBF73, pattern: "heart");
        Check(b.IrisLeft.Color == 0xF2BF40 && b.IrisRightEffective.Color == 0x4CBF73 && b.IrisRightEffective.Pattern == "heart", "오른쪽만 바뀜");
        q = BodyPreset.Parse(b.ToText());
        Check(q.OddEye && q.IrisRightEffective.Color == 0x4CBF73 && q.IrisRightEffective.Pattern == "heart", "오드아이 저장 보존");
        b.SwapIris();
        Check(b.IrisLeft.Color == 0x4CBF73 && b.IrisLeft.Pattern == "heart" && b.IrisRightEffective.Color == 0xF2BF40, "좌우 바꾸기");
        b.SetOddEye(false);
        Check(!b.OddEye && b.IrisRight == null && b.IrisRightEffective.Color == b.IrisLeft.Color, "끄면 왼쪽으로 합쳐짐");
        Check(!BodyPreset.Parse(b.ToText()).OddEye, "끈 상태 저장");

        // 손톱
        b = BodyPreset.PlayerDefault();
        var art = new NailArt { Base = 0xE0283C, Pattern = "french", PatternColor = 0xFFFFFF, Finish = "glitter", Charm = "gem" };
        b.Nails[BodyPreset.Finger(0, 2)] = art.Clone();
        Check(b.Nails[BodyPreset.Finger(0, 1)].Base < 0, "다른 손가락은 그대로");
        b.MirrorNails(0);
        Check(b.Nails[BodyPreset.Finger(1, 2)].SameAs(art) && b.Nails[BodyPreset.Finger(1, 1)].Base < 0, "반대 손에 거울 복사");
        b.PaintHand(1, new NailArt { Base = 0x1E1E24 });
        Check(b.Nails[BodyPreset.Finger(1, 4)].Base == 0x1E1E24 && b.Nails[BodyPreset.Finger(0, 2)].SameAs(art), "한 손만 칠하기");
        q = BodyPreset.Parse(b.ToText());
        bool same = true;
        for (int i = 0; i < BodyPreset.FingerCount; i++) same &= q.Nails[i].SameAs(b.Nails[i]);
        Check(same, "열 손가락 꾸밈 저장 보존");
        b.PaintAll(art);
        same = true;
        for (int i = 0; i < BodyPreset.FingerCount; i++) same &= b.Nails[i].SameAs(art);
        Check(same, "모두 칠하기");

        // 적 식별 규칙
        b = BodyPreset.PlayerDefault();
        Check(b.PlayerViolation() == null && b.EnemyMarks == 0, "기본 몸은 괜찮음");
        b.SetShape(BodyRegions.SkinMat, "porcelain");
        Check(b.PlayerViolation() == null, "적 상징 하나는 괜찮음");
        b.SetShape(BodyRegions.Joints, "ball");
        Check(b.PlayerViolation() != null, "적 상징 둘은 안 됨");
        b = BodyPreset.PlayerDefault();
        b.SetShape(BodyRegions.Iris, "glow");
        b.Colors[BodyColors.Iris] = 0xFF2619;
        b.SetShape(BodyRegions.Knee, "knee_ball");
        Check(b.PlayerViolation() != null, "붉게 빛나는 눈 + 구체 관절 무릎도 안 됨");
        b.Colors[BodyColors.Iris] = 0x4C8CF2;
        Check(b.PlayerViolation() == null, "파랗게 빛나는 눈은 괜찮음");
        b = BodyPreset.PlayerDefault();
        b.SetOddEye(true);
        b.SetIris(1, pattern: "mech");
        Check(b.PlayerViolation() != null, "적 전용 모양(기계 눈)은 안 됨");
        Check(BodyDatabase.ShapesOf(BodyRegions.Iris, true).TrueForAll(s => s.Id != "mech"), "적 전용 모양은 목록에 없음");

        // 적 규칙
        var rng = new Random(7);
        var soldier = EnemyDatabase.Get(EnemyKind.Soldier).Body.Roll(rng);
        Check(soldier.EnemyMarks == 3, "인형 병사는 적 상징 셋");
        var sniper = EnemyDatabase.Get(EnemyKind.Sniper).Body.Roll(rng);
        Check(sniper.OddEye && sniper.IrisRightEffective.Pattern == "mech" && sniper.IrisLeft.Pattern == "glow", "저격 인형은 한쪽 기계 눈");
        var boss1 = EnemyDatabase.Get(EnemyKind.Boss).Body.Roll(new Random(1));
        var boss2 = EnemyDatabase.Get(EnemyKind.Boss).Body.Roll(new Random(2));
        Check(boss1.ToText() == boss2.ToText() && boss1.Shape(BodyRegions.HairBack) == "buns", "인형사는 모두 고정");
        Check(EnemyDatabase.Get(EnemyKind.Bomber).Body.Roll(rng).Shape(BodyRegions.SkinMat) == "cloth", "폭탄 인형은 천 피부");
        var a1 = EnemyDatabase.Get(EnemyKind.Soldier).Body.Roll(new Random(5)).ToText();
        var a2 = EnemyDatabase.Get(EnemyKind.Soldier).Body.Roll(new Random(5)).ToText();
        Check(a1 == a2, "같은 씨앗값이면 같은 모습 (협동 동기화)");

        // 예전 저장 파일
        // 완성형 외형: 저장 왕복, 자작 육체는 그대로, 모르는 이름표는 자작 캐릭터로
        Check(AvatarDatabase.All.Count == 9, "완성형 외형 9종");
        var ownBody = BodyPreset.PlayerDefault();
        Check(ownBody.Avatar == "" && !ownBody.ToText().Contains("av="), "기본은 자작 캐릭터");
        foreach (var av in AvatarDatabase.All)
        {
            var worn = ownBody.Clone(); worn.Avatar = av.Id;
            var back = BodyPreset.Parse(worn.ToText());
            Check(back.Avatar == av.Id && AvatarDatabase.Get(back.Avatar) == av && worn.Clone().Avatar == av.Id, "외형 저장 왕복: " + av.Name);
            Check(worn.Fingerprint() != ownBody.Fingerprint() && back.Fingerprint() == worn.Fingerprint(), "외형이 바뀌면 지문도 바뀜: " + av.Name);
            Check(worn.PlayerViolation() == null && av.Credit.Length > 0 && av.Resource.Length > 0, "외형 자료: " + av.Name);
            back.Avatar = "";
            Check(back.ToText() == ownBody.ToText(), "자작으로 돌아가면 꾸민 육체 그대로");
        }
        Check(AvatarDatabase.Get("없는외형") == null && AvatarDatabase.Get("") == null && AvatarDatabase.Get(BodyPreset.Parse("av=없는외형").Avatar) == null, "모르는 외형은 자작으로");

        var legacy = BodyPreset.FromLegacy(4, 3, 2);
        Check(legacy.HairColor == 0x403338 && legacy.Shape(BodyRegions.HairBack) == "long" && legacy.IrisLeft.Color == 0xE64C59, "예전 번호를 육체로 변환");
        var p = PlayerProfile.CreateNew();
        var save = ProfileSerializer.ToSave(p);
        save.body = null;
        save.hair = 1; save.hairStyle = 4; save.eyes = 4;
        var loaded = ProfileSerializer.FromSave(save);
        Check(loaded.Body.Shape(BodyRegions.HairBack) == "buns" && loaded.Body.HairColor == 0xF2E09E, "예전 저장 파일 불러오기");
        p.Body.SetShape(BodyRegions.Mouth, "mouth_fang");
        p.BodySlots[2] = p.Body.ToText();
        loaded = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(loaded.Body.Shape(BodyRegions.Mouth) == "mouth_fang" && loaded.BodySlots[2] == p.BodySlots[2] && loaded.BodySlots[0] == null, "육체와 저장 칸 보존");

        // 모드
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "body_shapes", From = "front_straight", Id = "front_hime" }) == null, "모양 복사");
        Check(DataPatcher.Apply(new ModPatch { Op = "set", Table = "body_shapes", Id = "front_hime", Field = "Name", Value = "공주 앞머리" }) == null
              && BodyDatabase.Get("front_hime").Region == BodyRegions.HairFront, "모양 이름 바꾸기");
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "nails", From = "red", Id = "wine" }) == null && LookDatabase.Get(LookSlot.Nail, "wine") != null, "매니큐어 색 더하기");
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = BodyDatabase.NailPatterns, From = "star", Id = "moon" }) == null, "손톱 무늬 더하기");
        Check(DataPatcher.Apply(new ModPatch { Op = "set", Table = "enemies", Id = "soldier", Field = "Body.Pools[hair_back]", Value = "buns:1" }) == null
              && EnemyDatabase.Get(EnemyKind.Soldier).Body.Roll(new Random(3)).Shape(BodyRegions.HairBack) == "buns", "적 몸 규칙 고치기");
        Check(DataPatcher.Apply(new ModPatch { Op = "remove", Table = "body_shapes", Id = "front_hime" }) == null, "모양 지우기");
        ContentRegistry.ClearAll();
        BaseContent.Register();
    }

    static void SkeletonTests()
    {
        var bones = Dollcov.Core.Anatomy.HumanSkeleton.Bones;
        var joints = Dollcov.Core.Anatomy.HumanSkeleton.Joints;
        Check(bones.Count == 206, "성인 뼈 206개 (지금 " + bones.Count + ")");
        var groups = Dollcov.Core.Anatomy.HumanSkeleton.CountByGroup();
        var want = new Dictionary<string, int> { ["머리뼈"] = 22, ["귓속뼈"] = 6, ["목뿔뼈"] = 1, ["척추"] = 26, ["가슴우리"] = 25, ["어깨"] = 4, ["팔"] = 6, ["손"] = 54, ["골반"] = 2, ["다리"] = 8, ["발"] = 52 };
        foreach (var kv in want) Check(groups.TryGetValue(kv.Key, out int n) && n == kv.Value, "묶음 " + kv.Key + " " + kv.Value + "개 (지금 " + (groups.TryGetValue(kv.Key, out int m) ? m : 0) + ")");
        var ids = new HashSet<string>();
        var names = new HashSet<string>();
        foreach (var b in bones) { Check(ids.Add(b.Id), "뼈 이름표 겹침 없음: " + b.Id); Check(names.Add(b.Name), "뼈 이름 겹침 없음: " + b.Name); }
        int roots = 0;
        foreach (var b in bones)
        {
            if (b.Parent == null) { roots++; continue; }
            Check(ids.Contains(b.Parent), "부모 뼈가 있음: " + b.Id);
            bool joined = false;
            foreach (var j in joints) if (j.ChildBone == b.Id && j.ParentBone == b.Parent) joined = true;
            Check(joined, "부모와 관절로 이어짐: " + b.Name);
            // 부모를 따라 올라가면 뿌리에 닿음 (고리 없음)
            var cur = b; int steps = 0;
            while (cur.Parent != null && steps < 300) { cur = Dollcov.Core.Anatomy.HumanSkeleton.Get(cur.Parent); steps++; }
            Check(cur.Id == "sacrum", "뿌리(엉치뼈)에 닿음: " + b.Name);
        }
        Check(roots == 1, "뿌리는 하나");
        foreach (var j in joints) Check(ids.Contains(j.ParentBone) && ids.Contains(j.ChildBone), "관절이 있는 뼈를 이음: " + j.Name);
        Check(joints.Count >= bones.Count - 1, "관절 수 (" + joints.Count + ")");
        var kinds = new int[8];
        foreach (var j in joints) kinds[(int)j.Kind]++;
        var sb = new System.Text.StringBuilder("뼈대: 뼈 " + bones.Count + "개, 관절 " + joints.Count + "개 (");
        for (int i = 0; i < kinds.Length; i++) sb.Append((i > 0 ? ", " : "") + Dollcov.Core.Anatomy.JointDef.KindNames[i] + " " + kinds[i]);
        Console.WriteLine(sb + ")");
        // 뼈 모양 계획: 206개 모두 있고, 해부 표지 갖춤 비율(닮음) 평균 80% 이상, 뼈마다 60% 이상
        Check(Dollcov.Core.Anatomy.BonePlans.Count == 206, "뼈 모양 계획 206개");
        float worst = 1f; string worstName = "";
        int pieces = 0, landmarks = 0, covered = 0;
        foreach (var b in bones)
        {
            var plan = Dollcov.Core.Anatomy.BonePlans.Get(b.Id);
            Check(plan != null && plan.Pieces.Count > 0, "뼈 모양 계획 있음: " + b.Name);
            if (plan == null) continue;
            pieces += plan.Pieces.Count; landmarks += plan.Reference.Length; covered += plan.Covered;
            if (plan.Score < worst) { worst = plan.Score; worstName = b.Name + " (빠짐: " + string.Join(", ", plan.Missing) + ")"; }
            Check(plan.Score >= 0.6f, "뼈마다 닮음 60% 이상: " + b.Name + " " + (plan.Score * 100).ToString("0") + "%");
        }
        float avg = Dollcov.Core.Anatomy.BonePlans.AverageScore;
        Check(avg >= 0.8f, "뼈 닮음 평균 80% 이상 (지금 " + (avg * 100).ToString("0.0") + "%)");
        Console.WriteLine("뼈 모양: 조각 " + pieces + "개, 해부 표지 " + covered + "/" + landmarks + ", 닮음 평균 " + (avg * 100).ToString("0.0") + "%, 가장 낮은 뼈 " + (worst * 100).ToString("0") + "% " + worstName);
    }
    static void TacticsTests()
    {
        // 쓰러진 적의 잔해에 남는 치료 도구: 남은 만큼, 치료하던 중이면 뜯은 하나는 빠진다
        Check(EnemyTactics.CorpseMeds(0, false) == 0, "치료 도구 없는 적은 잔해에도 없음");
        Check(EnemyTactics.CorpseMeds(1, false) == 1 && EnemyTactics.CorpseMeds(2, false) == 2, "남은 치료 도구가 잔해에 들어감");
        Check(EnemyTactics.CorpseMeds(2, true) == 1 && EnemyTactics.CorpseMeds(1, true) == 0, "치료 중에 쓰러지면 뜯은 도구는 빠짐");
        Check(EnemyTactics.CorpseMeds(-1, false) == 0 && EnemyTactics.CorpseMeds(0, true) == 0, "치료 도구 수는 0 아래로 가지 않음");
        Check(ItemDatabase.Get(EnemyTactics.MedItem) != null && ItemDatabase.Get(EnemyTactics.MedItem).Medical != null, "적의 치료 도구는 있는 치료 물건");

        // 기본: 엄폐물이 있으면 엄폐, 없으면 움직이며 싸운다
        var s = new TacticInput { Health = 1f, Ammo = 1f, CoverNear = true, TargetVisible = true, SinceHurt = 99f };
        Check(EnemyTactics.Choose(s) == Tactic.Cover, "엄폐물이 있으면 엄폐");
        s.CoverNear = false;
        Check(EnemyTactics.Choose(s) == Tactic.Fight, "엄폐물이 없으면 옆걸음 교전");
        // 탄이 떨어지면 숨어서 재장전 (숨을 데가 없으면 움직이며)
        s.CoverNear = true; s.Ammo = 0f;
        Check(EnemyTactics.Choose(s) == Tactic.Reload, "탄이 떨어지면 엄폐 뒤 재장전");
        s.CoverNear = false;
        Check(EnemyTactics.Choose(s) == Tactic.Fight, "숨을 데 없으면 움직이며 재장전");
        s.Ammo = 0.5f; s.Reloading = true; s.CoverNear = true;
        Check(EnemyTactics.Choose(s) == Tactic.Reload, "재장전 중에도 숨는다");
        // 크게 다치면 물러나고, 안전하면 치료
        s = new TacticInput { Health = 0.2f, Ammo = 1f, CoverNear = true, TargetVisible = true, Meds = 1, SinceHurt = 0.3f };
        Check(EnemyTactics.Choose(s) == Tactic.Retreat, "크게 다치면 후퇴");
        s.InCover = true; s.SinceHurt = 3f;
        Check(EnemyTactics.Choose(s) == Tactic.Heal, "숨은 뒤 치료");
        s.Meds = 0;
        Check(EnemyTactics.Choose(s) == Tactic.Retreat, "치료 도구가 없으면 계속 후퇴");
        s.RetreatedFor = 8f;
        Check(EnemyTactics.Choose(s) == Tactic.Cover, "치료할 수 없고 오래 숨었으면 엄폐 뒤에서 버틴다");
        s.SinceHurt = 0.5f;
        Check(EnemyTactics.Choose(s) == Tactic.Retreat, "막 맞았으면 다시 물러난다");
        s = new TacticInput { Health = 0.5f, Ammo = 1f, CoverNear = true, InCover = true, Meds = 1, SinceHurt = 5f };
        Check(EnemyTactics.Choose(s) == Tactic.Heal, "조금 다쳐도 안 보이는 엄폐 뒤면 치료");
        s.TargetVisible = true;
        Check(EnemyTactics.Choose(s) == Tactic.Cover, "상대가 보이면 치료보다 교전");
        // 옆으로 돌기와 근접 인형
        s = new TacticInput { Health = 1f, Ammo = 1f, CoverNear = true, Flanker = true, SinceHurt = 99f };
        Check(EnemyTactics.Choose(s) == Tactic.Flank, "옆돌기 차례면 옆으로");
        s.Melee = true; s.Health = 0.1f;
        Check(EnemyTactics.Choose(s) == Tactic.Rush, "근접 인형은 다쳐도 달려든다");

        // 분대 옆돌기: 혼자면 안 돌고, 가장 가까운 하나는 정면을 붙잡는다
        Check(EnemyTactics.FlankSide(0, 1) == 0, "혼자면 옆돌기 없음");
        Check(EnemyTactics.FlankSide(0, 3) == 0, "가장 가까운 적은 정면");
        Check(EnemyTactics.FlankSide(1, 2) != 0, "둘이면 하나가 옆돌기");
        int flank3 = 0, flank6 = 0, left = 0, right = 0;
        for (int r = 0; r < 3; r++) if (EnemyTactics.FlankSide(r, 3) != 0) flank3++;
        for (int r = 0; r < 6; r++) { int f = EnemyTactics.FlankSide(r, 6); if (f != 0) flank6++; if (f < 0) left++; if (f > 0) right++; }
        Check(flank3 == 1 && flank6 == 2, "옆돌기는 분대 일부만");
        Check(left == 1 && right == 1, "옆돌기는 좌우로 나뉜다");
        Check(EnemyTactics.FlankSide(5, 3) == 0, "순위가 분대 밖이면 돌지 않음");

        // 엄폐 자리 점수
        float near = EnemyTactics.CoverScore(3f, 15f, 15f, false, true, false, 0f);
        float far = EnemyTactics.CoverScore(9f, 15f, 15f, false, true, false, 0f);
        Check(near < far, "가까운 엄폐 자리를 고른다");
        Check(EnemyTactics.CoverScore(3f, 2f, 15f, true, true, false, 0f) == float.MaxValue, "상대 바로 앞 자리는 쓰지 않음");
        Check(EnemyTactics.CoverScore(20f, 15f, 15f, true, true, false, 0f) == float.MaxValue, "너무 먼 자리는 쓰지 않음");
        Check(EnemyTactics.CoverScore(3f, 15f, 15f, true, false, false, 0f) == float.MaxValue, "쏠 수 없는 자리는 싸울 엄폐로 쓰지 않음");
        Check(EnemyTactics.CoverScore(3f, 15f, 15f, true, false, true, 0f) < float.MaxValue, "숨기만 할 자리는 재장전용으로 쓴다");
        Check(EnemyTactics.CoverScore(4f, 15f, 15f, true, false, true, 0f) < EnemyTactics.CoverScore(4f, 15f, 15f, false, false, true, 0f), "숨을 때는 높은 엄폐가 낫다");
        Check(EnemyTactics.CoverScore(4f, 18f, 15f, true, false, true, 0f) < EnemyTactics.CoverScore(4f, 6f, 15f, true, false, true, 0f), "숨을 때는 상대에게서 먼 자리가 낫다");
        Check(EnemyTactics.CoverScore(3f, 15f, 15f, false, true, false, 1f) == float.MaxValue, "다른 적이 바로 그 자리에 있으면 쓰지 않음");
        Check(EnemyTactics.CoverScore(3f, 15f, 15f, false, true, false, 0.4f) > EnemyTactics.CoverScore(6f, 15f, 15f, false, true, false, 0f), "다른 적 곁의 자리는 피한다");

        // 반응 시간·조준 오차는 난이도와 실력을 따른다
        Check(EnemyTactics.ReactionTime(0.6f, 0.75f, 0.5f, false) < EnemyTactics.ReactionTime(0.6f, 1.5f, 0.5f, false), "어려울수록 빨리 반응");
        Check(EnemyTactics.ReactionTime(1f, 1f, 0.5f, false) < EnemyTactics.ReactionTime(0.5f, 1f, 0.5f, false), "실력이 좋을수록 빨리 반응");
        Check(EnemyTactics.ReactionTime(0.6f, 1f, 0.5f, true) < EnemyTactics.ReactionTime(0.6f, 1f, 0.5f, false), "교전 중 다시 보면 더 빨리 반응");
        Check(EnemyTactics.AimError(0f, 0.6f, false, 1f, false) > EnemyTactics.AimError(3f, 0.6f, false, 1f, false), "오래 볼수록 정확");
        Check(EnemyTactics.AimError(1f, 0.6f, false, 0.8f, false) < EnemyTactics.AimError(1f, 0.6f, false, 1.35f, false), "어려울수록 정확");
        Check(EnemyTactics.AimError(4f, 0.9f, true, 1f, false) < EnemyTactics.AimError(4f, 0.9f, false, 1f, false), "저격수는 오래 보면 더 정확");
        Check(EnemyTactics.AimError(1f, 0.6f, false, 1f, true) > EnemyTactics.AimError(1f, 0.6f, false, 1f, false), "움직이며 쏘면 덜 정확");
        // 소리: 큰 소리일수록 빨리 움직이고, 먼 소리일수록 자리를 덜 정확히 짐작한다
        Check(EnemyTactics.ListenPause(55f, 0.5f) < EnemyTactics.ListenPause(6f, 0.5f), "총소리에는 빨리 움직인다");
        Check(EnemyTactics.HearingError(30f, 40f) > EnemyTactics.HearingError(5f, 40f), "먼 소리는 자리를 덜 정확히 안다");
    }

    // 저장 파일 지키기: 잘린·빈·망가진 저장은 건너뛰고 예비본에서 되살리며, 예전 형식과 일부 망가진 목록도 읽는다
    static void SaveGuardTests()
    {
        // 끝까지 쓰였는지
        Check(SaveGuard.LooksComplete("{\"a\": 1, \"b\": [1, 2, {\"c\": \"}{\"}]}"), "온전한 글");
        Check(SaveGuard.LooksComplete("  \n{ }\n "), "앞뒤 빈칸");
        Check(!SaveGuard.LooksComplete(""), "빈 글");
        Check(!SaveGuard.LooksComplete(null), "없는 글");
        Check(!SaveGuard.LooksComplete("   "), "빈칸뿐");
        Check(!SaveGuard.LooksComplete("{\"a\": [1, 2"), "뒤가 잘린 글");
        Check(!SaveGuard.LooksComplete("{\"name\": \"대원}"), "따옴표 안에서 잘린 글");
        Check(!SaveGuard.LooksComplete("{\"a\": 1}}"), "괄호가 남는 글");
        Check(!SaveGuard.LooksComplete("{\"a\": 1} {\"b\": 2}"), "객체 뒤에 더 있는 글");
        Check(!SaveGuard.LooksComplete("{\"a\": 1}\0\0\0"), "빈 바이트로 채워진 글");
        Check(!SaveGuard.LooksComplete("\"그냥 글\""), "객체가 아닌 글");
        Check(SaveGuard.LooksComplete("{\"s\": \"따옴표 \\\" 와 \\\\\"}"), "되돌림 문자");

        // 후보 고르기 (글 → 저장 자료는 시험용 표로 흉내 낸다)
        var good = PlayerProfile.CreateNew();
        good.Money = 123456;
        good.Stash.TryAdd(ItemDatabase.Create("val_core"));
        var older = PlayerProfile.CreateNew();
        older.Money = 777;
        var table = new Dictionary<string, ProfileSave>
        {
            ["{\"k\": \"good\"}"] = ProfileSerializer.ToSave(good),
            ["{\"k\": \"older\"}"] = ProfileSerializer.ToSave(older),
        };
        Func<string, ProfileSave> parse = t =>
        {
            if (t == "{\"k\": \"throw\"}") throw new ArgumentException("JSON parse error");
            return table.TryGetValue(t, out var v) ? v : null;
        };
        var probs = new List<string>();
        var got = SaveGuard.LoadFirst(new[] { "{\"k\": \"good\"}", null, "{\"k\": \"older\"}" }, parse, out int used, probs);
        Check(got != null && used == 0 && got.Money == 123456 && got.Stash.CountOf("val_core") == 1 && probs.Count == 0, "온전한 본 파일을 먼저 씀");
        probs.Clear();
        got = SaveGuard.LoadFirst(new[] { "{\"k\": \"go", null, "{\"k\": \"older\"}" }, parse, out used, probs);
        Check(got != null && used == 2 && got.Money == 777 && probs.Count == 1, "잘린 본 파일 → 예비본에서 되살림");
        got = SaveGuard.LoadFirst(new[] { "", "{\"k\": \"good\"}", "{\"k\": \"older\"}" }, parse, out used);
        Check(got != null && used == 1 && got.Money == 123456, "빈 본 파일 → 쓰다 만 임시 파일에서 되살림");
        got = SaveGuard.LoadFirst(new[] { "{\"k\": \"throw\"}", null, "{\"k\": \"older\"}" }, parse, out used);
        Check(got != null && used == 2, "읽다 오류가 나는 본 파일 → 예비본");
        got = SaveGuard.LoadFirst(new[] { "{\"k\": \"unknown\"}", null, null }, parse, out used);
        Check(got == null && used == -1, "모두 실패하면 없음 (새로 시작)");
        got = SaveGuard.LoadFirst(new string[] { null, null, null }, parse, out used);
        Check(got == null && used == -1, "파일이 하나도 없음");
        Check(SaveGuard.TryRead("{\"k\": \"throw\"}", parse, out string why) == null && why != null, "읽기 오류는 밖으로 나가지 않음");

        // 저장 자료 자체가 일부 망가진 경우 (빈 목록·빈 칸·겹친 번호·숫자가 아닌 값)
        var src = PlayerProfile.CreateNew();
        var rifle = ItemDatabase.Create("wpn_ar_t2");
        src.Stash.TryAdd(rifle);
        var bag = ItemDatabase.Create("bag_small");
        src.Stash.TryAdd(bag);
        bag.Contents.TryAdd(ItemDatabase.Create("val_core"));
        var bad = ProfileSerializer.ToSave(src);
        int before = bad.items.Count;
        bad.items.Insert(0, null);
        bad.items.Add(new ItemSave { uid = rifle.Uid, id = "val_core", count = 1, where = "stash" });     // 번호가 겹침
        bad.items.Add(new ItemSave { uid = 0, id = "wpn_ar_t2", count = 1, durability = float.NaN, where = "stash" });
        bad.items.Add(new ItemSave { uid = 99991, id = null, where = "stash" });
        bad.items.Add(new ItemSave { uid = 99992, id = "val_core", where = null });
        bad.items.Add(new ItemSave { uid = 99993, id = "val_core", where = "in:424242" });               // 없는 배낭 안
        bad.kit.Add(null);
        bad.quests.Add(null);
        bad.companions.Add(null);
        bad.stockKeys.Add(null); bad.stockCounts.Add(3);
        bad.traderIds.Add(null); bad.traderSpent.Add(5);
        bad.escapedMaps.Add(null);
        bad.pairIds.Add(null); bad.pairCount.Add(1); bad.pairRaid.Add(1);
        PlayerProfile br = null;
        try { br = ProfileSerializer.FromSave(bad); } catch (Exception ex) { Console.WriteLine("  예외: " + ex.Message); }
        Check(br != null, "일부 망가진 저장도 읽음");
        if (br != null)
        {
            var uids = new HashSet<int>();
            bool unique = true;
            foreach (var it in br.Stash.Items) unique &= uids.Add(it.Uid);
            Check(unique, "겹친 고유 번호는 새 번호로");
            Check(br.Stash.CountOf("wpn_ar_t2") == 2, "숫자가 아닌 내구도의 총도 살림");
            foreach (var it in br.Stash.Items)
                if (it.Def.Id == "wpn_ar_t2") Check(it.Durability > 0f && !float.IsNaN(it.Durability), "총 내구도 되살림");
            var bagBack = br.Stash.Find(x => x.Def.Id == "bag_small");
            Check(bagBack != null && bagBack.Contents.CountOf("val_core") == 1, "배낭 안 물건 보존");
            Check(br.Stash.CountOf("val_core") >= 3, "자리를 잃은 물건은 창고로");
        }
        var empty = ProfileSerializer.ToSave(PlayerProfile.CreateNew());
        empty.items = null; empty.kit = null; empty.quests = null; empty.companions = null; empty.escapedMaps = null; empty.achievements = null;
        empty.stockKeys = null; empty.traderIds = null; empty.rooms = null; empty.relics = null; empty.supportPicks = null; empty.pairIds = null;
        empty.skills = null; empty.stations = null; empty.dailyProgress = null; empty.bodySlots = null; empty.roomOwnerRooms = null;
        PlayerProfile ep = null;
        try { ep = ProfileSerializer.FromSave(empty); } catch (Exception ex) { Console.WriteLine("  예외: " + ex.Message); }
        Check(ep != null && ep.Stash.Items.Count == 0 && ep.Money == empty.money, "목록이 모두 빠진 저장");

        // 예전 형식: 육체 글이 없고(머리·눈 번호만), 총 내구도·고유 번호가 없던 시절
        var legacy = new ProfileSave { name = "", money = 5000, hair = 2, hairStyle = 1, eyes = 3 };
        legacy.items.Add(new ItemSave { id = "wpn_ar_t2", count = 1, where = "slot:0" }); // 예전 주무기 칸 번호
        legacy.items.Add(new ItemSave { id = "ammo_9", count = 30, where = "stash" });
        legacy.items.Add(new ItemSave { id = "없어진_물건", count = 1, where = "stash" });
        PlayerProfile lp = null;
        try { lp = ProfileSerializer.FromSave(legacy); } catch (Exception ex) { Console.WriteLine("  예외: " + ex.Message); }
        Check(lp != null && lp.Name == "대원" && lp.Money == 5000, "예전 형식 저장 읽기");
        if (lp != null)
        {
            var gun = lp.Loadout.Get(EquipSlot.Primary1);
            Check(gun != null && gun.Def.Id == "wpn_ar_t2" && gun.Durability == Repair.GunMax, "예전 총은 내구도 가득");
            Check(lp.Stash.CountOf("ammo_9") == 30, "예전 탄 보존");
            Check(lp.Body != null, "예전 외형 옮기기");
            var back = ProfileSerializer.FromSave(ProfileSerializer.ToSave(lp));
            Check(back.Money == 5000 && back.Loadout.Get(EquipSlot.Primary1) != null && back.Stash.CountOf("ammo_9") == 30, "예전 저장을 새 형식으로 다시 저장");
        }
    }


    // 물건 이동·사고팔기·탈출 판정에서 검사가 비어 있던 곳
    static void RuleGapTests()
    {
        // 장비 칸 사이 이동: 한 물건이 두 칸에 동시에 있으면 안 된다
        var lo = new Loadout();
        var pistol = ItemDatabase.Create("wpn_hg_t1");
        if (pistol == null) foreach (var d in ItemDatabase.All) if (d.Weapon != null && d.Width <= 2) { pistol = ItemDatabase.Create(d.Id); break; }
        lo.Equip(EquipSlot.Primary1, pistol);
        lo.Equip(EquipSlot.Primary2, pistol);
        Check(lo.Get(EquipSlot.Primary2) == pistol && lo.Get(EquipSlot.Primary1) == null, "다른 칸으로 옮기면 원래 칸은 빔");
        Check(lo.Equip(EquipSlot.Primary2, pistol) == null && lo.Get(EquipSlot.Primary2) == pistol, "같은 칸에 다시 끼우기");
        var grid = new GridInventory(4, 4);
        var mk = ItemDatabase.Create("wpn_smg_t2");
        grid.TryAdd(mk);
        lo.Equip(EquipSlot.Primary1, mk);
        Check(mk.Owner == null && grid.Items.Count == 0, "격자에서 장비 칸으로 옮기면 격자에서 빠짐");
        bool threw = false;
        try { lo.Equip(EquipSlot.Helmet, ItemDatabase.Create("val_core")); } catch (InvalidOperationException) { threw = true; }
        Check(threw, "맞지 않는 칸에는 끼울 수 없음");

        // 묶음 합치기: 일부만 들어가면 남은 수가 그대로 남는다
        var tight = new GridInventory(1, 1);
        var a9 = ItemDatabase.Create("ammo_9", 50);
        tight.TryAdd(a9);
        var more = ItemDatabase.Create("ammo_9", 30);
        Check(!tight.CanFit(more), "가득 찬 격자에 통째로는 안 들어감");
        Check(!tight.TryAdd(more) && a9.Count == 60 && more.Count == 20, "일부만 합쳐지고 남은 수가 남음");
        Check(tight.CanFit(ItemDatabase.Create("ammo_9", 1)) == false, "다 찬 묶음에는 더 못 넣음");
        var roomy = new GridInventory(2, 1);
        roomy.TryAdd(ItemDatabase.Create("ammo_9", 50));
        Check(roomy.CanFit(ItemDatabase.Create("ammo_9", 30)), "합치고 남은 것은 빈 칸에");
        Check(roomy.TryAdd(ItemDatabase.Create("ammo_9", 30)) && roomy.CountOf("ammo_9") == 80, "합치고 빈 칸에 놓기");

        // 사기: 창고가 꽉 찼을 때 기존 묶음에 일부만 합쳐져 공짜로 얻는 일이 없어야 한다
        var mira = TraderDatabase.Get("mira");
        TraderOffer ammoOffer = null;
        foreach (var t in TraderDatabase.All)
            foreach (var o in t.Offers)
            {
                var d = ItemDatabase.Get(o.ItemId);
                if (ammoOffer == null && d != null && d.IsStackable && o.RequiredLevel <= 1 && o.RequiredLoyalty <= 1 && o.Count > 1) { ammoOffer = o; mira = t; }
            }
        Check(ammoOffer != null, "묶음 물건을 파는 상인");
        if (ammoOffer != null)
        {
            var bp = PlayerProfile.CreateNew();
            bp.Money = 10_000_000;
            bp.Stash.Clear();
            var def = ItemDatabase.Get(ammoOffer.ItemId);
            // 창고를 다른 물건으로 채우고, 한 칸에만 거의 찬 묶음을 둔다
            var part = ItemDatabase.Create(def.Id, def.MaxStack - 1);
            bp.Stash.TryAdd(part);
            while (bp.Stash.TryAdd(ItemDatabase.Create("val_core"))) { }
            long money = bp.Money;
            int had = bp.Stash.CountOf(def.Id);
            var res = mira.Buy(bp, ammoOffer);
            Check(res == Trader.BuyResult.NoSpace && bp.Stash.CountOf(def.Id) == had && bp.Money == money, "자리가 없으면 일부도 받지 않고 돈도 그대로");
        }
        // 판매 목록의 묶음 수는 한 묶음에 들어가야 한다 (넘치면 산 수보다 적게 받는다)
        foreach (var t in TraderDatabase.All)
            foreach (var o in t.Offers)
            {
                var d = ItemDatabase.Get(o.ItemId);
                Check(d != null && o.Count >= 1 && o.Count <= d.MaxStack, "판매 묶음 수 " + t.Id + ":" + o.ItemId);
                Check(o.Price > 0, "판매 값 " + t.Id + ":" + o.ItemId);
            }
        // 팔기: 장착한 배낭을 팔면 칸이 비고 내용물 값도 받는다
        var sp = PlayerProfile.CreateNew();
        var sbag = ItemDatabase.Create("bag_small");
        sbag.Contents.TryAdd(ItemDatabase.Create("val_core"));
        sp.Loadout.Equip(EquipSlot.Backpack, sbag);
        var kasha = TraderDatabase.Get("kasha");
        int expect = (int)(kasha.SellPriceOf(sbag) * HideoutLogic.SellMultiplier(sp));
        long m0 = sp.Money;
        int got = kasha.Sell(sp, sbag);
        Check(got == expect && sp.Money == m0 + got && sp.Loadout.Get(EquipSlot.Backpack) == null, "장착한 배낭 팔기");
        Check(kasha.SellPriceOf(sbag) > kasha.SellPriceOf(ItemDatabase.Create("bag_small")), "내용물 값이 더해짐");
        // 매입가는 사는 값보다 싸야 한다 (사서 바로 팔아 돈을 벌 수 없게)
        foreach (var t in TraderDatabase.All)
            foreach (var o in t.Offers)
            {
                var it = ItemDatabase.Create(o.ItemId, o.Count);
                if (it == null) continue;
                int best = Trader.BestBuyer(Trader.CreateAll(), it).SellPriceOf(it);
                Check(best * 1.5 < o.Price + 1, "사서 바로 팔아도 남지 않음 " + t.Id + ":" + o.ItemId);
            }

        // 죽으면 보안 상자만 남는다
        var dp = PlayerProfile.CreateNew();
        dp.Loadout.Secure.TryAdd(ItemDatabase.Create("val_core"));
        dp.Loadout.Pockets.TryAdd(ItemDatabase.Create("val_core"));
        dp.Loadout.LoseOnDeath();
        Check(dp.Loadout.Secure.CountOf("val_core") == 1 && dp.Loadout.Pockets.Items.Count == 0 && dp.Loadout.Get(EquipSlot.Primary2) == null, "죽으면 보안 상자만 남음");

        // 탈출 판정
        Check(Extraction.BlockReason(0, false, true, 0) == null, "조건 없는 탈출구");
        Check(Extraction.BlockReason(0, true, true, 0) != null && Extraction.BlockReason(0, true, false, 0) == null, "배낭 불가 탈출구");
        int toll = Extraction.TollFor(3);
        Check(toll > 0 && Extraction.BlockReason(toll, false, false, toll - 1) != null && Extraction.BlockReason(toll, false, false, toll) == null, "통행료가 모자라면 막힘");
        Check(Extraction.ConditionText(0, false) == "" && Extraction.ConditionText(toll, false).Contains("통행료") && Extraction.ConditionText(0, true) == "배낭 불가", "조건 설명");
        Check(!Extraction.Done(Extraction.Seconds - 0.01f) && Extraction.Done(Extraction.Seconds), "버틴 시간으로 탈출");
        Check(Extraction.TryPay(100000, toll, out long left) && left == 100000 - toll, "통행료 내기");
        Check(!Extraction.TryPay(toll - 1, toll, out long kept) && kept == toll - 1, "돈이 모자라면 내지 않음");
        Check(Extraction.TryPay(5, 0, out long same) && same == 5, "통행료 없는 탈출");

        // 외형 지문: 저장 글이 같으면 같고, 바뀌면 다르다 (은신처 미리보기가 매 프레임 글을 만들지 않고 비교)
        var fb = BodyPreset.PlayerDefault();
        var fc = BodyPreset.Parse(fb.ToText());
        Check(fb.Fingerprint() == fc.Fingerprint(), "같은 외형은 같은 지문");
        long f0 = fb.Fingerprint();
        string anyParam = null;
        foreach (var kv in fb.Params) { anyParam = kv.Key; break; }
        if (anyParam != null)
        {
            float pv = fb.Param(anyParam);
            fb.SetParam(anyParam, pv * 0.9f + 0.01f);
            Check(fb.ToText() != fc.ToText() ? fb.Fingerprint() != f0 : fb.Fingerprint() == f0, "수치가 바뀌면 지문도 바뀜");
        }
        var fd = BodyPreset.Parse(fc.ToText());
        fd.Nails[3].Base = 0xFF0000;
        Check(fd.Fingerprint() != fc.Fingerprint(), "손톱이 바뀌면 지문도 바뀜");
        var fe = BodyPreset.Parse(fc.ToText());
        foreach (var kv in new List<KeyValuePair<string, string>>(fe.Shapes)) { fe.Shapes[kv.Key] = kv.Value + "_x"; break; }
        Check(fe.Shapes.Count == 0 || fe.Fingerprint() != fc.Fingerprint(), "모양이 바뀌면 지문도 바뀜");
    }

    // ── 근접 무기 · 무기 칸 넷 · 근접 공격 키 · 총검 ──────────────

    static readonly (string id, string name, ItemTier tier, WeaponRole role, MeleeKind kind)[] s_Melee =
    {
        ("mel_kitchen", "식칼", ItemTier.T1, WeaponRole.Secondary, MeleeKind.Blade),
        ("mel_dagger", "단검", ItemTier.T2, WeaponRole.Secondary, MeleeKind.Blade),
        ("mel_knuckle", "너클", ItemTier.T2, WeaponRole.Secondary, MeleeKind.Fist),
        ("mel_combat", "군용대검", ItemTier.T2, WeaponRole.Secondary, MeleeKind.Blade),
        ("mel_bat", "야구방망이", ItemTier.T2, WeaponRole.Primary, MeleeKind.Blunt),
        ("mel_katana", "일본도", ItemTier.T3, WeaponRole.Primary, MeleeKind.Blade),
        ("mel_zweihander", "투핸디드소드", ItemTier.T3, WeaponRole.Primary, MeleeKind.Greatsword),
        ("mel_rose", "장미칼", ItemTier.T3, WeaponRole.Secondary, MeleeKind.Blade),
    };

    static void MeleeWeaponTests()
    {
        BaseContent.Register();
        int melee = 0;
        foreach (var d in ItemDatabase.All) if (d.Melee != null) melee++;
        Check(melee == 8, "근접 무기 8종 " + melee);
        foreach (var m in s_Melee)
        {
            var d = ItemDatabase.Get(m.id);
            Check(d != null && d.Category == ItemCategory.Melee && d.Melee != null && d.Weapon == null, "근접 무기 등록: " + m.id);
            if (d == null || d.Melee == null) continue;
            Check(d.Name == m.name && d.Tier == m.tier && d.Melee.Role == m.role && d.Melee.Kind == m.kind, "근접 무기 이름·등급·성격: " + m.name);
            Check(d.RoleOf == m.role && d.IsWeapon, "근접 무기도 무기이고 주무기·보조무기 표시가 있음: " + m.name);
            var ms = d.Melee;
            Check(ms.Damage > 0 && ms.AttackInterval > 0.1f && ms.Range >= 1f && ms.Range <= 2.5f && ms.Penetration >= 0 && ms.Penetration < 1,
                  "근접 무기 수치 범위: " + m.name);
            Check(d.BasePrice > 0 && d.LootWeight > 0 && d.Weight > 0 && !string.IsNullOrEmpty(d.Description) && d.Width >= 1 && d.Height >= 1,
                  "근접 무기 값·전리품·무게·설명: " + m.name);
            Check(ms.Bayonet == (m.id == "mel_kitchen" || m.id == "mel_combat" || m.id == "mel_rose"), "총검이 되는 것은 식칼·군용대검·장미칼뿐: " + m.name);
            Check(d.AttachSlotOf == (ms.Bayonet ? AttachmentSlot.Rail1 : (AttachmentSlot?)null), "총검 자리 표시: " + m.name);
        }
        // 성격: 칼은 출혈, 둔기는 골절, 주먹은 가장 빠르고 짧다, 대검은 가장 길고 세다
        var knuckle = ItemDatabase.Get("mel_knuckle").Melee;
        var zwei = ItemDatabase.Get("mel_zweihander").Melee;
        foreach (var m in s_Melee)
        {
            var ms = ItemDatabase.Get(m.id).Melee;
            Check(knuckle.AttackInterval <= ms.AttackInterval && knuckle.Range <= ms.Range, "너클이 가장 빠르고 짧음: " + m.name);
            Check(zwei.Damage >= ms.Damage && zwei.Range >= ms.Range && zwei.AttackInterval >= ms.AttackInterval, "투핸디드소드가 가장 세고 길고 느림: " + m.name);
            if (m.kind == MeleeKind.Blade) Check(ms.BleedChance > 0, "칼은 출혈: " + m.name);
            if (m.kind == MeleeKind.Blunt) Check(ms.FractureChance > 0 && ms.BleedChance == 0, "둔기는 골절: " + m.name);
            // 같은 성격·같은 주/보조 안에서는 등급이 높을수록 세다
            foreach (var o in s_Melee)
                if (o.kind == m.kind && o.role == m.role && o.tier > m.tier)
                    Check(ItemDatabase.Get(o.id).Melee.Damage > ms.Damage && ItemDatabase.Get(o.id).BasePrice > ItemDatabase.Get(m.id).BasePrice,
                          "등급이 높으면 세고 비쌈: " + o.name + " > " + m.name);
        }
        Check(MeleeKinds.Name(MeleeKind.Blunt) == "둔기" && WeaponRoles.Name(WeaponRole.Secondary) == "보조무기", "근접 성격·무기 성격 이름");

        // 총 24종: 주무기·보조무기는 총마다 정해져 있고 사용자 기준을 따른다
        var secondaryGuns = new HashSet<string> { "wpn_hg_t1", "wpn_hg_t2", "wpn_hg_t3", "wpn_smg_t1", "wpn_smg_t2", "wpn_sg_t1" };
        int guns = 0, smgSecondary = 0, sgSecondary = 0;
        foreach (var d in ItemDatabase.All)
        {
            if (d.Weapon == null || !d.Id.StartsWith("wpn_") || d.Id == "wpn_hg_gold") continue;
            guns++;
            Check(d.Weapon.Role.HasValue, "총마다 주무기·보조무기를 직접 정함: " + d.Id);
            var want = secondaryGuns.Contains(d.Id) ? WeaponRole.Secondary : WeaponRole.Primary;
            Check(d.Weapon.RoleOf == want, "총 성격: " + d.Id + " → " + WeaponRoles.Name(want));
            if (d.Weapon.Class == WeaponClass.HG) Check(d.Weapon.RoleOf == WeaponRole.Secondary, "권총은 모두 보조무기: " + d.Id);
            if (d.Weapon.Class == WeaponClass.SMG && d.Weapon.RoleOf == WeaponRole.Secondary) smgSecondary++;
            if (d.Weapon.Class == WeaponClass.SG && d.Weapon.RoleOf == WeaponRole.Secondary) sgSecondary++;
            if (d.Weapon.Class != WeaponClass.HG && d.Weapon.Class != WeaponClass.SMG && d.Weapon.Class != WeaponClass.SG)
                Check(d.Weapon.RoleOf == WeaponRole.Primary, "기관총·돌격소총·소총·저격·지정사수는 주무기: " + d.Id);
            // 총검 자리: 정하지 않았으면 주무기 총에만 있다
            Check(d.Weapon.HasBayonetMount == (d.Weapon.RoleOf == WeaponRole.Primary), "총검 자리 기본값: " + d.Id);
        }
        Check(guns == 24, "총 24종 " + guns);
        Check(smgSecondary == 2, "기관단총은 대부분(3종 가운데 2종) 보조무기");
        Check(sgSecondary == 1, "산탄총은 몇 개만(3종 가운데 1종) 보조무기");
        // 성격을 정하지 않은 총(모드 총)은 분류로 정한 기본값
        Check(new WeaponStats { Class = WeaponClass.HG }.RoleOf == WeaponRole.Secondary && new WeaponStats { Class = WeaponClass.AR }.RoleOf == WeaponRole.Primary
              && new WeaponStats { Class = WeaponClass.SMG }.RoleOf == WeaponRole.Secondary, "정하지 않은 총의 기본 성격");
        // 총마다 따로 켜고 끄는 총검 자리
        Check(new WeaponStats { Class = WeaponClass.HG, BayonetMount = true }.HasBayonetMount, "보조무기 총도 따로 켜면 총검 자리");
        Check(!new WeaponStats { Class = WeaponClass.AR, BayonetMount = false }.HasBayonetMount, "주무기 총도 따로 끄면 총검 자리 없음");
        Check(new WeaponStats { Class = WeaponClass.HG, Role = WeaponRole.Primary }.HasBayonetMount, "주무기로 정한 권총은 기본으로 총검 자리");

        // 상인·상자·적
        bool sold = TraderDatabase.All.Any(t => t.Offers.Any(o => o.ItemId == "mel_kitchen"));
        Check(sold && TraderDatabase.Get("kasha").Offers.Any(o => o.ItemId == "mel_combat") && TraderDatabase.Get("kasha").RateFor(ItemDatabase.Get("mel_katana")) == 0.6f,
              "상인이 근접 무기를 팔고 삼");
        foreach (var t in TraderDatabase.All)
            foreach (var o in t.Offers)
                if (ItemDatabase.Get(o.ItemId)?.Melee != null) Check(o.Price > ItemDatabase.Get(o.ItemId).BasePrice, "근접 무기 판매가: " + o.ItemId);
        Check(ContainerDatabase.Get(ContainerKind.Weapons).Allows(ItemDatabase.Get("mel_katana")) && ContainerDatabase.Get(ContainerKind.Junk).Allows(ItemDatabase.Get("mel_bat"))
              && ContainerDatabase.Get(ContainerKind.EnemyBody).Allows(ItemDatabase.Get("mel_dagger")), "상자에서 근접 무기가 나옴");
        var rng = new Random(5);
        bool rolled = false;
        for (int i = 0; i < 400 && !rolled; i++) rolled = LootTable.Pick(ContainerKind.Weapons, rng)?.Melee != null;
        Check(rolled, "무기 상자에서 근접 무기를 뽑음");
        foreach (var e in EnemyDatabase.All)
        {
            foreach (var w in e.MeleeWeapons) Check(ItemDatabase.Get(w.ItemId)?.Melee != null && w.Weight > 0, "적 근접 무기: " + e.Kind + " " + w.ItemId);
            Check(e.MeleeChance >= 0 && e.MeleeChance <= 100 && e.BayonetChance >= 0 && e.BayonetChance <= 100, "적 근접 확률: " + e.Kind);
            if (e.MeleeChance > 0) Check(ItemDatabase.Get(e.PickMelee(0))?.Melee != null && ItemDatabase.Get(e.PickMelee(99))?.Melee != null, "적 근접 무기 뽑기: " + e.Kind);
        }
        Check(EnemyDatabase.Get(EnemyKind.Boss).MeleeChance == 100 && EnemyDatabase.Get(EnemyKind.Rusher).MeleeWeapons.Count == 0, "인형사는 늘 근접 무기, 가위 인형은 가위만");

        // 모드: 총마다 성격과 총검 자리를 바꾸고, 새 근접 무기를 만든다
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", From = "wpn_ar_t1", Id = "wpn_test_short" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_test_short", Field = "Weapon.Role", Value = "보조무기" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_test_short", Field = "Weapon.BayonetMount", Value = "true" }) == null, "모드: 총 성격·총검 자리 바꾸기");
        var ts = ItemDatabase.Get("wpn_test_short");
        Check(ts.Weapon.RoleOf == WeaponRole.Secondary && ts.Weapon.HasBayonetMount && Loadout.Accepts(EquipSlot.Primary2, ts) && !Loadout.Accepts(EquipSlot.Melee, ts), "모드 총: 보조무기이고 총검 자리 있음");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_test_short", Field = "Weapon.BayonetMount", Value = "기본" }) == null && ts.Weapon.BayonetMount == null && !ts.Weapon.HasBayonetMount,
              "모드: 총검 자리를 기본값으로 되돌림");
        Check(DataPatcher.Apply(new ModPatch { Table = "items", Id = "wpn_test_short", Field = "Weapon.Role", Value = "검" }) != null, "모드 오류: 없는 무기 성격");
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", From = "mel_combat", Id = "mel_test" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "mel_test", Field = "Melee.Kind", Value = "둔기" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "mel_test", Field = "Melee.Role", Value = "Primary" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "mel_test", Field = "Melee.Bayonet", Value = "false" }) == null, "모드: 새 근접 무기");
        var mt = ItemDatabase.Get("mel_test");
        Check(mt.Melee.Kind == MeleeKind.Blunt && mt.Melee.Role == WeaponRole.Primary && !mt.Melee.Bayonet && ItemDatabase.Get("mel_combat").Melee.Bayonet
              && !MeleeLogic.IsQuickMelee(mt) && Loadout.Accepts(EquipSlot.Melee, mt), "모드 근접 무기는 원본과 따로 바뀜");
        ItemDatabase.Remove("wpn_test_short");
        ItemDatabase.Remove("mel_test");
    }

    static void WeaponSlotTests()
    {
        // 저장 번호: 예전 주무기(0)·보조무기(1) 칸은 1·2번 주무기 칸으로, 3번 근접 무기 칸은 6번
        Check((int)EquipSlot.Primary1 == 0 && (int)EquipSlot.Primary2 == 1 && (int)EquipSlot.Armor == 2 && (int)EquipSlot.Backpack == 3
              && (int)EquipSlot.Helmet == 4 && (int)EquipSlot.Boots == 5 && (int)EquipSlot.Melee == 6, "장비 칸 저장 번호");
        Check(Loadout.SlotCount == Enum.GetValues(typeof(EquipSlot)).Length && Loadout.SlotCount == 7, "장비 칸 수 7");
        Check(EquipSlots.Weapons.Length == 3 && EquipSlots.Number(EquipSlot.Primary1) == 1 && EquipSlots.Number(EquipSlot.Primary2) == 2
              && EquipSlots.Number(EquipSlot.Melee) == 3 && EquipSlots.WeaponByNumber(3) == EquipSlot.Melee && EquipSlots.WeaponByNumber(9) == EquipSlot.Melee
              && EquipSlots.Number(EquipSlot.Armor) == 0, "무기 칸 셋, 번호 1~3");
        Check(!Enum.GetNames(typeof(EquipSlot)).Contains("Sidearm"), "보조무기 칸은 없음");

        // 어느 칸에 무엇이 들어가는가: 모든 물건 × 모든 칸
        foreach (var d in ItemDatabase.All)
        {
            bool weapon = d.Weapon != null || d.Melee != null;
            Check(Loadout.Accepts(EquipSlot.Primary1, d) == weapon && Loadout.Accepts(EquipSlot.Primary2, d) == weapon, "1·2번 칸은 주무기·보조무기 모든 무기: " + d.Id);
            Check(Loadout.Accepts(EquipSlot.Melee, d) == (d.Melee != null), "3번 칸은 근접 무기만: " + d.Id);
            if (weapon)
                Check(!Loadout.Accepts(EquipSlot.Armor, d) && !Loadout.Accepts(EquipSlot.Helmet, d) && !Loadout.Accepts(EquipSlot.Boots, d) && !Loadout.Accepts(EquipSlot.Backpack, d),
                      "무기는 방어구·배낭 칸에 안 들어감: " + d.Id);
        }
        var ar = ItemDatabase.Get("wpn_ar_t2"); var hg = ItemDatabase.Get("wpn_hg_t1");
        var bat = ItemDatabase.Get("mel_bat"); var knife = ItemDatabase.Get("mel_kitchen"); var katana = ItemDatabase.Get("mel_katana");
        Check(Loadout.Accepts(EquipSlot.Primary1, ar) && Loadout.Accepts(EquipSlot.Primary2, ar) && Loadout.Accepts(EquipSlot.Primary1, hg) && Loadout.Accepts(EquipSlot.Primary2, hg),
              "주무기 총과 보조무기 총 모두 1·2번 칸");
        Check(Loadout.Accepts(EquipSlot.Primary1, bat) && Loadout.Accepts(EquipSlot.Primary2, katana) && Loadout.Accepts(EquipSlot.Melee, bat), "주무기 근접 무기는 1·2·3번 칸");
        Check(Loadout.Accepts(EquipSlot.Primary1, knife) && Loadout.Accepts(EquipSlot.Primary2, knife) && Loadout.Accepts(EquipSlot.Melee, knife), "보조무기 근접 무기는 1·2·3번 칸");
        Check(!Loadout.Accepts(EquipSlot.Melee, hg) && !Loadout.Accepts(EquipSlot.Melee, ar), "3번 칸에는 총이 못 들어감");
        Check(hg.RoleOf == WeaponRole.Secondary && knife.RoleOf == WeaponRole.Secondary && ar.RoleOf == WeaponRole.Primary, "주무기·보조무기 표시는 남아 있음");
        var lo = new Loadout();
        bool threw = false;
        try { lo.Equip(EquipSlot.Melee, ItemDatabase.Create("wpn_hg_t1")); } catch (InvalidOperationException) { threw = true; }
        Check(threw && lo.Get(EquipSlot.Melee) == null, "총을 3번 칸에 끼우면 거부");
        // 빈 칸 고르기 (빠른 이동·전리품 장착)
        Check(lo.FreeSlotFor(knife) == EquipSlot.Melee && lo.FreeSlotFor(bat) == EquipSlot.Melee && lo.FreeSlotFor(hg) == EquipSlot.Primary1 && lo.FreeSlotFor(ar) == EquipSlot.Primary1,
              "빈 칸 고르기: 근접은 3번, 총은 1번");
        lo.Equip(EquipSlot.Melee, ItemDatabase.Create("mel_kitchen"));
        lo.Equip(EquipSlot.Primary1, ItemDatabase.Create("wpn_ar_t2"));
        Check(lo.FreeSlotFor(knife) == EquipSlot.Primary2 && lo.FreeSlotFor(hg) == EquipSlot.Primary2 && lo.FreeSlotFor(ar) == EquipSlot.Primary2, "칸이 차면 남은 맞는 칸");
        lo.Equip(EquipSlot.Primary2, ItemDatabase.Create("mel_bat"));
        Check(lo.FreeSlotFor(knife) == null && lo.FreeWeaponSlotFor(ar) == null && lo.FreeSlotFor(ItemDatabase.Get("arm_body_t1")) == EquipSlot.Armor, "무기 칸이 다 차면 없음");
        Check(lo.HasAnyGun && lo.FirstWeaponSlot() == EquipSlot.Primary1, "총 있음, 처음 들 칸");
        Check(lo.PreferredSlotFor(knife) == EquipSlot.Melee && lo.PreferredSlotFor(hg) == EquipSlot.Primary1 && lo.PreferredSlotFor(ar) == EquipSlot.Primary1, "장착 메뉴의 첫 칸");
        var only = new Loadout();
        only.Equip(EquipSlot.Melee, ItemDatabase.Create("mel_bat"));
        Check(!only.HasAnyGun && only.HasAnyWeapon && only.FirstWeaponSlot() == EquipSlot.Melee, "근접 무기만 있으면 총은 없음");

        // 저장·불러오기: 세 칸 모두
        var p = PlayerProfile.CreateNew();
        p.Loadout.Equip(EquipSlot.Primary1, ItemDatabase.Create("wpn_ar_t2"));
        var save = ProfileSerializer.ToSave(p);
        Check(save.version == ProfileSerializer.CurrentVersion && save.version == 2, "새 저장은 판 2");
        var r = ProfileSerializer.FromSave(save);
        Check(r.Loadout.Get(EquipSlot.Primary1)?.Def.Id == "wpn_ar_t2" && r.Loadout.Get(EquipSlot.Primary2)?.Def.Id == "wpn_hg_t1"
              && r.Loadout.Get(EquipSlot.Melee)?.Def.Id == "mel_kitchen", "무기 칸 셋 저장");
        // 무기 칸이 둘이던 예전 저장 (0·1번)
        var old = new ProfileSave { name = "옛 저장", money = 100 };
        old.items.Add(new ItemSave { uid = 7001, id = "wpn_ar_t2", count = 1, durability = 90f, where = "slot:0" });
        old.items.Add(new ItemSave { uid = 7002, id = "wpn_hg_t1", count = 1, durability = 90f, where = "slot:1" });
        var lp = ProfileSerializer.FromSave(old);
        Check(lp.Loadout.Get(EquipSlot.Primary1)?.Def.Id == "wpn_ar_t2" && lp.Loadout.Get(EquipSlot.Primary2)?.Def.Id == "wpn_hg_t1"
              && lp.Loadout.Get(EquipSlot.Melee) == null, "예전 주무기·보조무기 칸은 1·2번 주무기 칸으로");
        // 무기 칸이 넷이던 저장 (판 1: 6번 보조무기 칸, 7번 근접 무기 칸)
        // ① 2번 칸이 비어 있으면 옛 보조무기 칸의 권총이 그리로, 옛 근접 칸의 식칼은 새 3번으로, 권총의 총검·부착물도 따라감
        var four = new ProfileSave { name = "네 칸", money = 100, version = 1 };
        four.items.Add(new ItemSave { uid = 7301, id = "wpn_ar_t2", count = 1, durability = 90f, where = "slot:0" });
        four.items.Add(new ItemSave { uid = 7302, id = "wpn_hg_t1", count = 1, durability = 90f, where = "slot:6" });
        four.items.Add(new ItemSave { uid = 7303, id = "att_comp", count = 1, where = "att:7302" });
        four.items.Add(new ItemSave { uid = 7304, id = "mel_kitchen", count = 1, where = "slot:7" });
        four.kit.Add(new KitSave { slot = 0, att = -1, id = "wpn_ar_t2", count = 1 });
        four.kit.Add(new KitSave { slot = 6, att = -1, id = "wpn_hg_t1", count = 1 });
        four.kit.Add(new KitSave { slot = -1, att = 6, id = "att_comp", count = 1 });
        four.kit.Add(new KitSave { slot = 7, att = -1, id = "mel_kitchen", count = 1 });
        var fp = ProfileSerializer.FromSave(four);
        Check(fp.Loadout.Get(EquipSlot.Primary1)?.Def.Id == "wpn_ar_t2" && fp.Loadout.Get(EquipSlot.Primary2)?.Def.Id == "wpn_hg_t1"
              && fp.Loadout.Get(EquipSlot.Primary2)?.GetAttachment(AttachmentSlot.Muzzle)?.Def.Id == "att_comp"
              && fp.Loadout.Get(EquipSlot.Melee)?.Def.Id == "mel_kitchen" && fp.Stash.Items.Count == 0, "판 1: 옛 3번은 빈 2번 칸으로, 옛 4번은 새 3번으로");
        Check(fp.LastKit.Exists(k => k.Slot == (int)EquipSlot.Primary2 && k.Id == "wpn_hg_t1") && fp.LastKit.Exists(k => k.AttachTo == (int)EquipSlot.Primary2 && k.Id == "att_comp")
              && fp.LastKit.Exists(k => k.Slot == (int)EquipSlot.Melee && k.Id == "mel_kitchen") && !fp.LastKit.Exists(k => k.Slot >= Loadout.SlotCount), "판 1: 지난 출격 장비 목록도 옮김");
        // ② 1·2번 칸이 모두 차 있으면 옛 보조무기 칸의 것은 창고로
        var full = new ProfileSave { name = "꽉 참", money = 100, version = 1 };
        full.items.Add(new ItemSave { uid = 7401, id = "wpn_ar_t2", count = 1, durability = 90f, where = "slot:0" });
        full.items.Add(new ItemSave { uid = 7402, id = "wpn_smg_t2", count = 1, durability = 90f, where = "slot:1" });
        full.items.Add(new ItemSave { uid = 7403, id = "wpn_hg_t1", count = 1, durability = 90f, where = "slot:6" });
        full.kit.Add(new KitSave { slot = 0, att = -1, id = "wpn_ar_t2", count = 1 });
        full.kit.Add(new KitSave { slot = 1, att = -1, id = "wpn_smg_t2", count = 1 });
        full.kit.Add(new KitSave { slot = 6, att = -1, id = "wpn_hg_t1", count = 1 });
        var fl = ProfileSerializer.FromSave(full);
        Check(fl.Loadout.Get(EquipSlot.Primary1)?.Def.Id == "wpn_ar_t2" && fl.Loadout.Get(EquipSlot.Primary2)?.Def.Id == "wpn_smg_t2"
              && fl.Stash.CountOf("wpn_hg_t1") == 1 && fl.Loadout.Get(EquipSlot.Melee) == null, "판 1: 1·2번이 차 있으면 옛 3번은 창고로");
        Check(fl.LastKit.Exists(k => k.Slot == -1 && k.Id == "wpn_hg_t1"), "판 1: 칸이 없는 옛 보조무기는 장비 목록에서 가방 물건으로");
        // ③ 1번 칸이 비어 있으면 1번으로 (2번보다 먼저), 근접 무기도 옛 보조무기 칸에서 1번으로
        var empty1 = new ProfileSave { name = "빈 1번", money = 100, version = 1 };
        empty1.items.Add(new ItemSave { uid = 7501, id = "mel_dagger", count = 1, where = "slot:6" });
        var e1 = ProfileSerializer.FromSave(empty1);
        Check(e1.Loadout.Get(EquipSlot.Primary1)?.Def.Id == "mel_dagger" && e1.Loadout.Get(EquipSlot.Melee) == null, "판 1: 옛 3번의 단검은 빈 1번 칸으로");
        // 판 2 저장의 6번은 근접 무기 칸 그대로
        var v2 = new ProfileSave { name = "판 2", money = 100, version = 2 };
        v2.items.Add(new ItemSave { uid = 7601, id = "mel_bat", count = 1, where = "slot:6" });
        Check(ProfileSerializer.FromSave(v2).Loadout.Get(EquipSlot.Melee)?.Def.Id == "mel_bat", "판 2: 6번은 3번 근접 무기 칸");
        // 잘못된 칸에 적힌 저장 (총이 근접 무기 칸) 은 창고로
        var bad = new ProfileSave { name = "잘못", money = 100, version = 2 };
        bad.items.Add(new ItemSave { uid = 7102, id = "wpn_hg_t1", count = 1, durability = 90f, where = "slot:" + (int)EquipSlot.Melee });
        var bp = ProfileSerializer.FromSave(bad);
        Check(bp.Loadout.Get(EquipSlot.Melee) == null && bp.Stash.CountOf("wpn_hg_t1") == 1, "맞지 않는 칸에 적힌 무기는 창고로");
        // 다시 사기: 근접 무기 칸도 기억한다
        var rb = PlayerProfile.CreateNew();
        Rebuy.Remember(rb);
        Check(rb.LastKit.Exists(k => k.Slot == (int)EquipSlot.Melee && k.Id == "mel_kitchen") && rb.LastKit.Exists(k => k.Slot == (int)EquipSlot.Primary2), "다시 사기 목록에 2·3번 칸");
        // 임시 대원: 무기 칸 규칙을 지킨다
        for (int seed = 0; seed < 30; seed++)
        {
            var op = PlayerProfile.CreateNew();
            op.Experience = PlayerProfile.XpForLevel(5);
            OperatorRun.Begin(op, new Random(seed), 1_000_000);
            bool ok = true;
            foreach (var s in EquipSlots.Weapons) { var it = op.Loadout.Get(s); if (it != null && !Loadout.Accepts(s, it.Def)) ok = false; }
            Check(ok && op.Loadout.Get(EquipSlot.Primary1)?.Def.Weapon != null, "임시 대원 무기 칸 규칙 " + seed);
        }
        // 구호 물자: 근접 무기만 있으면 총을 준다
        var broke = new PlayerProfile { Money = 0 };
        broke.Loadout.Equip(EquipSlot.Melee, ItemDatabase.Create("mel_kitchen"));
        Check(broke.GrantReliefIfBroke() && broke.Stash.CountOf("wpn_hg_t1") == 1, "근접 무기만 있고 돈이 없으면 구호 물자");
    }

    static void MeleeKeyTests()
    {
        var gun = ItemDatabase.Create("wpn_ar_t2");
        var knife = ItemDatabase.Create("mel_kitchen");
        var bat = ItemDatabase.Create("mel_bat");
        var katana = ItemDatabase.Create("mel_katana");
        // 보조무기 근접 무기를 3번 칸에 끼우면 총을 들고 있어도 근접 공격 키로 바로
        var a = MeleeLogic.ForKey(gun, knife);
        Check(a != null && a.Quick && !a.Bayonet && a.Weapon == knife && a.Damage == knife.Def.Melee.Damage && a.Range == knife.Def.Melee.Range, "3번 칸 보조무기 근접 무기로 바로 공격");
        Check(MeleeLogic.ForKey(null, knife)?.Quick == true, "맨손이어도 3번 칸 보조무기 근접 무기로 공격");
        // 주무기 근접 무기는 손에 들어야 한다
        Check(MeleeLogic.ForKey(gun, bat) == null && !MeleeLogic.CanUseKey(gun, bat), "3번 칸 주무기 근접 무기는 손에 들지 않으면 못 휘두름");
        Check(MeleeLogic.ForKey(gun, katana) == null, "3번 칸 일본도도 손에 들어야 함");
        var held = MeleeLogic.ForKey(bat, null);
        Check(held != null && !held.Quick && held.Weapon == bat && held.Range == bat.Def.Melee.Range, "주무기 근접 무기를 손에 들면 휘두름");
        Check(MeleeLogic.ForHeld(bat) != null && MeleeLogic.ForHeld(gun) == null && MeleeLogic.ForHeld(null) == null, "손에 든 것으로 하는 공격");
        // 손에 든 근접 무기가 3번 칸보다 먼저
        Check(MeleeLogic.ForKey(katana, knife)?.Weapon == katana, "손에 든 근접 무기가 먼저");
        // 아무것도 없으면 못 함
        Check(MeleeLogic.ForKey(gun, null) == null && MeleeLogic.ForKey(null, null) == null, "근접 무기도 총검도 없으면 근접 공격 없음");
        foreach (var m in s_Melee)
            Check(MeleeLogic.IsQuickMelee(ItemDatabase.Get(m.id)) == (m.role == WeaponRole.Secondary), "바로 휘두를 수 있는 것은 보조무기 근접 무기: " + m.name);
        Check(!MeleeLogic.IsQuickMelee(ItemDatabase.Get("wpn_hg_t1")) && !MeleeLogic.IsQuickMelee(null), "총은 근접 공격 키 대상 아님");

        // 맞힌 뒤 효과: 칼은 출혈, 둔기는 골절 (팔다리만)
        var h = new HealthModel();
        var r = new DamageResult();
        MeleeLogic.ApplyEffects(h, BodyPartType.Chest, ItemDatabase.Get("mel_kitchen").Melee, () => 0f, ref r);
        Check(r.CausedBleeding && h[BodyPartType.Chest].Bleeding == BleedLevel.Light && !r.CausedFracture, "칼에 베이면 출혈");
        var r2 = new DamageResult();
        MeleeLogic.ApplyEffects(h, BodyPartType.LeftLeg, ItemDatabase.Get("mel_bat").Melee, () => 0f, ref r2);
        Check(r2.CausedFracture && h[BodyPartType.LeftLeg].Fractured && !r2.CausedBleeding, "방망이에 맞으면 골절");
        var r3 = new DamageResult();
        MeleeLogic.ApplyEffects(h, BodyPartType.Head, ItemDatabase.Get("mel_bat").Melee, () => 0f, ref r3);
        Check(!r3.CausedFracture, "머리·몸통은 골절 효과 없음");
        var r4 = new DamageResult();
        var h2 = new HealthModel();
        MeleeLogic.ApplyEffects(h2, BodyPartType.Chest, ItemDatabase.Get("mel_kitchen").Melee, () => 0.99f, ref r4);
        Check(!r4.CausedBleeding && h2[BodyPartType.Chest].Bleeding == BleedLevel.None, "확률을 넘으면 효과 없음");
        var seen = new HashSet<BodyPartType>();
        for (int i = 0; i < 100; i++) seen.Add(MeleeLogic.PickPart(i / 100f));
        Check(seen.Count == 7 && MeleeLogic.PickPart(0.3f) == BodyPartType.Chest, "근접 공격은 모든 부위를 맞히고 몸통을 가장 많이");
    }

    static void AttachmentSlotTests()
    {
        // 자리 열한 개: 조준경, 개머리판, 탄창, 손잡이, 총열, 총구, 총열 덮개, 부착물 1~4
        string[] names = { "조준경", "개머리판", "탄창", "손잡이", "총열", "총구", "총열 덮개" };
        for (int i = 0; i < names.Length; i++) Check(AttachmentSlots.Name((AttachmentSlot)i) == names[i], "자리 이름: " + names[i]);
        Check(AttachmentSlots.Count == 11 && AttachmentSlot.Handguard < AttachmentSlot.Rail1, "자리 열한 개, 총열 덮개가 부착물 1~4보다 먼저");
        Check(AttachmentSlots.MountOf(AttachmentSlot.Rail1) == RailMount.Under && AttachmentSlots.MountOf(AttachmentSlot.Rail2) == RailMount.Left
              && AttachmentSlots.MountOf(AttachmentSlot.Rail3) == RailMount.Right && AttachmentSlots.MountOf(AttachmentSlot.Rail4) == RailMount.Top, "부착물 1~4 = 아래·왼쪽·오른쪽·위");

        // 모든 부착물: 등급 없음(1등급 그대로), 무게, 설명, 종류, 자리 규칙
        int count = 0;
        foreach (var d in ItemDatabase.All)
        {
            if (d.Attachment == null) continue;
            count++;
            var a = d.Attachment;
            Check(d.Category == ItemCategory.Attachment && d.Tier == ItemTier.T1 && !d.HasTier, "부착물은 등급 없음: " + d.Id);
            Check(d.Weight > 0f && !string.IsNullOrEmpty(d.Description) && a.Kind != AttachmentKind.None, "부착물 무게·설명·종류: " + d.Id);
            Check((a.Mounts != RailMount.None) == (a.Slot == AttachmentSlot.Rail1), "부착물 1~4 물건은 위치를 고름: " + d.Id);
            Check(a.Slot != AttachmentSlot.Handguard || (a.RailSlots >= 2 && a.RailSlots <= 4), "총열 덮개는 자리 2~4개: " + d.Id);
            // 장단점: 좋아지는 값과 나빠지는 값이 모두 있다 (무게는 늘 단점)
            bool good = a.AccuracyFlat > 0 || a.AccuracyBonus > 0 || a.HeatMul < 1 || a.SpreadMul < 1 || a.NoiseMul < 1 || a.DamageMul > 1 || a.RangeMul > 1 || a.MagazineMul > 1 || a.ReloadMul < 1 || a.RecoilMul < 1
                        || a.AimTimeMul < 1 || a.HipSpreadMul < 1 || a.RailSlots > 0 || a.BipodSpreadMul < 1 || a.Light || a.Under != null
                        || a.FlashMul < 1 || a.PelletSpreadH < 1 || a.PelletSpreadV < 1;
            Check(good, "부착물에 장점이 있음: " + d.Id);
        }
        Check(count >= 24, "부착물 수 " + count);
        // 명중률(고정 점수)은 총열이, 명중보정(%)은 손잡이·개머리판 등이, 조준경은 둘 다 조금
        foreach (var d in ItemDatabase.All)
        {
            var a = d.Attachment;
            if (a == null) continue;
            Check(a.SpreadMul == 1f, "기본 부착물은 퍼짐 배율 대신 명중을 씀: " + d.Id);
            if (a.Slot == AttachmentSlot.Barrel) Check(a.AccuracyFlat != 0f && a.AccuracyBonus == 0f, "총열은 명중률만: " + d.Id);
            else if (a.Slot == AttachmentSlot.Optic) Check(a.AccuracyFlat > 0f && a.AccuracyFlat <= 3f && a.AccuracyBonus > 0f && a.AccuracyBonus <= 10f, "조준경은 명중률·명중보정 둘 다 조금: " + d.Id);
            else Check(a.AccuracyFlat == 0f, "총열·조준경이 아니면 명중률을 건드리지 않음: " + d.Id);
        }
        foreach (var id in new[] { "att_stock_fixed", "att_stock_cheek", "att_grip_rubber", "att_fg_vert", "att_comp" })
            Check(ItemDatabase.Get(id).Attachment.AccuracyBonus > 0f, "명중보정이 오르는 부착물: " + id);
        foreach (var id in new[] { "att_bipod", "att_ugl", "att_ushotgun", "att_fg_vert", "att_laser", "att_light", "att_hg_short", "att_hg_std", "att_hg_long",
                                   "att_stock_fixed", "att_grip_rubber", "att_barrel_short", "att_barrel_long", "ammo_40" })
            Check(ItemDatabase.Get(id) != null, "새 물건: " + id);

        // 총열 덮개가 부착물 자리 수를 정한다 (없으면 아래 하나)
        var ar = ItemDatabase.Create("wpn_ar_t2");
        Check(WeaponRules.RailCount(ar) == 1 && WeaponRules.RailOpen(ar, AttachmentSlot.Rail1) && !WeaponRules.RailOpen(ar, AttachmentSlot.Rail2), "덮개 없으면 아래 자리만");
        var laser = ItemDatabase.Create("att_laser");
        var light = ItemDatabase.Create("att_light");
        var fg = ItemDatabase.Create("att_fg_vert");
        Check(ar.Attach(fg) == null && ar.GetAttachment(AttachmentSlot.Rail1) == fg, "앞손잡이는 아래 자리");
        Check(WeaponRules.FindSlot(ar, laser, out _) == AttachmentSlot.Rail1 && WeaponRules.CheckAt(ar, laser, AttachmentSlot.Rail2) != null, "자리가 하나뿐이면 레이저는 아래 자리를 바꿈 (왼쪽은 닫힘)");
        var hgShort = ItemDatabase.Create("att_hg_short");
        ar.Attach(hgShort);
        Check(WeaponRules.RailCount(ar) == 2, "짧은 덮개: 자리 둘");
        Check(ar.Attach(laser) == null && ar.GetAttachment(AttachmentSlot.Rail2) == laser, "레이저는 빈 왼쪽 자리로");
        Check(ar.CanAttach(light) && ar.SlotOfAttachment(laser) == AttachmentSlot.Rail2, "손전등은 다른 부착물을 바꿔야만");
        // 닫히는 자리에 부착물이 있으면 덮개를 떼거나 작은 덮개로 바꿀 수 없다
        Check(WeaponRules.CheckDetach(ar, AttachmentSlot.Handguard) != null && ar.Detach(AttachmentSlot.Handguard) == null, "왼쪽 자리에 레이저가 있으면 덮개를 못 뗌");
        var hgLong = ItemDatabase.Create("att_hg_long");
        Check(ar.Attach(hgLong) == hgShort && WeaponRules.RailCount(ar) == 4, "긴 덮개로 바꾸면 자리 넷");
        Check(ar.AttachAt(light, AttachmentSlot.Rail4) == null, "손전등을 위 자리에");
        var hgShort2 = ItemDatabase.Create("att_hg_short");
        Check(!ar.CanAttach(hgShort2) && ar.AttachProblem(hgShort2).Contains("먼저 떼야"), "작은 덮개로 바꾸려면 위 자리를 먼저 비워야");
        // 같은 종류 두 개는 안 된다
        var laser2 = ItemDatabase.Create("att_laser");
        Check(WeaponRules.CheckAt(ar, laser2, AttachmentSlot.Rail3) != null, "레이저 두 개는 안 됨");
        Check(WeaponRules.FindSlot(ar, laser2, out _) == AttachmentSlot.Rail2, "같은 종류는 그 자리를 바꿈");
        // 위치: 앞손잡이·양각대·하부 무기·총검은 아래만
        var bipod = ItemDatabase.Create("att_bipod");
        Check(WeaponRules.CheckAt(ar, bipod, AttachmentSlot.Rail3) != null && WeaponRules.FindSlot(ar, bipod, out _) == AttachmentSlot.Rail1, "양각대는 아래 자리만 (앞손잡이를 바꿈)");
        // 배율 조준경은 위 자리를 가린다
        var scope = ItemDatabase.Create("att_scope");
        Check(!ar.CanAttach(scope) && ar.AttachProblem(scope).Contains("위"), "위 자리에 부착물이 있으면 배율 조준경을 못 닮");
        ar.Detach(AttachmentSlot.Rail4);
        Check(ar.Attach(scope) == null && WeaponRules.CheckAt(ar, light, AttachmentSlot.Rail4) != null && ar.CanAttach(light), "배율 조준경이 있으면 위 자리 못 씀 (옆으로는 됨)");
        // 소음기와 총검은 함께 달 수 있다. 충돌: 짧은 총열 ↔ 하부 무기·총검·양각대
        var g = ItemDatabase.Create("wpn_ar_t1");
        var knife = ItemDatabase.Create("mel_kitchen");
        g.Attach(ItemDatabase.Create("att_suppressor"));
        Check(g.CanAttach(knife) && g.Attach(knife) == null && g.GetAttachment(AttachmentSlot.Rail1) == knife && g.GetAttachment(AttachmentSlot.Muzzle)?.Def.Id == "att_suppressor"
              && MeleeLogic.ForHeld(g)?.Bayonet == true, "소음기를 단 총에 총검을 함께 닮 (총검은 부착물 1 자리)");
        g.Detach(AttachmentSlot.Muzzle);
        Check(g.CanAttach(ItemDatabase.Create("att_suppressor")), "총검을 단 총에 소음기를 함께 닮");
        g.Detach(AttachmentSlot.Rail1);
        g.Attach(ItemDatabase.Create("att_barrel_short"));
        Check(!g.CanAttach(knife) && !g.CanAttach(ItemDatabase.Create("att_ugl")) && !g.CanAttach(ItemDatabase.Create("att_ushotgun")) && !g.CanAttach(ItemDatabase.Create("att_bipod")),
              "짧은 총열이면 총검·하부 무기·양각대 불가");
        Check(WeaponRules.ConflictOf(AttachmentKind.Bayonet, AttachmentKind.ShortBarrel) != null && WeaponRules.ConflictOf(AttachmentKind.ShortBarrel, AttachmentKind.Bayonet) != null
              && WeaponRules.ConflictOf(AttachmentKind.Bayonet, AttachmentKind.Suppressor) == null && WeaponRules.ConflictOf(AttachmentKind.Laser, AttachmentKind.Flashlight) == null, "충돌표는 양쪽으로");
        // 조준경: 무배율 셋과 2·4·8·16배, 권총·기관단총을 포함한 모든 총에
        var optics = new (string id, float zoom)[] { ("att_iron", 1f), ("att_dot", 1f), ("att_holo", 1f), ("att_scope2", 2f), ("att_scope", 4f), ("att_scope8", 8f), ("att_scope16", 16f) };
        foreach (var o in optics)
        {
            var od = ItemDatabase.Get(o.id);
            Check(od != null && od.Attachment.Slot == AttachmentSlot.Optic && WeaponRules.ZoomOf(od.Attachment) == o.zoom, "조준경 배율: " + o.id);
            foreach (var d in ItemDatabase.All)
                if (d.Weapon != null) Check(WeaponRules.CanAttach(d, od), "조준경은 모든 총에: " + o.id + " → " + d.Id);
        }
        var zg = ItemDatabase.Create("wpn_hg_t1");
        Check(zg.Weapon.Zoom == 1f, "조준경 없으면 1배");
        float aim1 = WeaponRules.AimSpreadMul(zg.Weapon);
        zg.Attach(ItemDatabase.Create("att_scope16"));
        Check(zg.Weapon.Zoom == 16f && Math.Abs(WeaponRules.AimSpreadMul(zg.Weapon) - 0.15f) < 1e-4f && Math.Abs(aim1 - 0.3f) < 1e-4f, "권총에 16배, 배율이 높을수록 정조준 퍼짐이 작음");
        Check(WeaponRules.AimSpreadMul(ItemDatabase.Create("wpn_sg_t2").Weapon) == 0.6f, "산탄은 정조준해도 흩어짐");
        Check(WeaponRules.ZoomOf(new AttachmentStats { Kind = AttachmentKind.Scope }) == 4f, "배율을 적지 않은 예전 모드 조준경은 4배");
        Check(Math.Abs(WeaponRules.ZoomedFov(55f, 1f) - 55f) < 1e-3f
              && Math.Abs(Math.Tan(WeaponRules.ZoomedFov(55f, 8f) * Math.PI / 360) * 8 - Math.Tan(55 * Math.PI / 360)) < 1e-4, "확대 시야각");
        // 총구: 소염기(권총·산탄총 빼고), 초크·덕빌(산탄총만)
        foreach (var d in ItemDatabase.All)
        {
            if (d.Weapon == null) continue;
            bool sgun = d.Weapon.Class == WeaponClass.SG;
            Check(WeaponRules.CanAttach(d, ItemDatabase.Get("att_choke")) == sgun && WeaponRules.CanAttach(d, ItemDatabase.Get("att_duckbill")) == sgun, "초크·덕빌은 산탄총에만: " + d.Id);
            Check(WeaponRules.CanAttach(d, ItemDatabase.Get("att_flash")) == (!sgun && d.Weapon.Class != WeaponClass.HG), "소염기 맞는 총: " + d.Id);
        }
        var flashGun = ItemDatabase.Create("wpn_ar_t1");
        float fNoise = flashGun.Weapon.NoiseRadius;
        flashGun.Attach(ItemDatabase.Create("att_flash"));
        Check(flashGun.Weapon.FlashMul == 0.4f && flashGun.Weapon.NoiseRadius == fNoise && flashGun.CanAttach(knife), "소염기: 불꽃만 줄고 소리는 그대로, 총검과 함께 됨");
        Check(EnemyTactics.FlashGuessMul(1f) == 1f && Math.Abs(EnemyTactics.FlashGuessMul(0.4f) - 1.6f) < 1e-4f, "불꽃이 작으면 자리 짐작 오차 1.6배");
        var shot = ItemDatabase.Create("wpn_sg_t2");
        float shotSpread = shot.Weapon.Spread;
        var choke = ItemDatabase.Create("att_choke");
        shot.Attach(choke);
        Check(shot.Weapon.PelletSpreadH == 0.7f && shot.Weapon.PelletSpreadV == 0.7f && shot.Weapon.Spread == shotSpread, "초크: 산탄이 모임");
        Check(shot.Attach(ItemDatabase.Create("att_duckbill")) == choke && shot.Weapon.PelletSpreadH > 1f && shot.Weapon.PelletSpreadV < 1f, "덕빌: 초크와 같은 자리, 좌우로 넓고 위아래로 좁음");
        AmmoLogic.SwapOut(shot, "ammo_12g_slug");
        Check(shot.Weapon.PelletSpreadH == 1f && shot.Weapon.PelletSpreadV == 1f, "슬러그탄에는 덕빌이 듣지 않음");
        // 총기 분류 제한
        var pistol = ItemDatabase.Create("wpn_hg_t1");
        Check(!pistol.CanAttach(ItemDatabase.Create("att_hg_std")) && !pistol.CanAttach(ItemDatabase.Create("att_fg_vert")) && pistol.CanAttach(ItemDatabase.Create("att_light")),
              "권총: 덮개·앞손잡이 불가, 손전등은 아래 자리에");
        Check(!ItemDatabase.Create("wpn_smg_t1").CanAttach(ItemDatabase.Create("att_ugl")) && ItemDatabase.Create("wpn_dmr_t1").CanAttach(ItemDatabase.Create("att_ugl")), "하부 유탄발사기는 돌격·소총·지정사수만");

        // 무게 합산: 부착물을 달수록 무거워지고 정조준이 느려지고 조준 중 걸음이 느려진다
        var bare = ItemDatabase.Create("wpn_ar_t2");
        var heavy = ItemDatabase.Create("wpn_ar_t2");
        heavy.Attach(ItemDatabase.Create("att_hg_std"));
        heavy.Attach(ItemDatabase.Create("att_ugl"));
        heavy.Attach(ItemDatabase.Create("att_mag_drum"));
        heavy.Attach(ItemDatabase.Create("att_stock_fixed"));
        float sum = bare.Def.Weight;
        foreach (var a in heavy.Attachments) if (a != null) sum += a.Def.Weight;
        Check(Math.Abs(heavy.Weapon.TotalWeight - sum) < 1e-3f && Math.Abs(heavy.Weight - sum) < 1e-3f, "총 무게 = 총 + 부착물 무게");
        Check(heavy.Weapon.AimTime > bare.Weapon.AimTime * 1.3f && heavy.Weapon.AimMoveMul < bare.Weapon.AimMoveMul && heavy.Weapon.MoveSpreadMax > bare.Weapon.MoveSpreadMax,
              "무거운 총: 정조준 느림, 조준 중 걸음 느림, 움직이며 쏘면 더 퍼짐");
        var w = new WeaponStats();
        WeaponRules.ApplyWeight(w, WeaponRules.ReferenceWeight, 1f);
        Check(Math.Abs(w.AimTime - 0.25f) < 1e-4f && Math.Abs(w.AimMoveMul - 0.65f) < 1e-4f && Math.Abs(w.MoveSpreadMax - 1.7f) < 1e-4f, "기준 무게에서 예전 손맛과 같음");
        var light2 = ItemDatabase.Create("wpn_ar_t2");
        light2.Attach(ItemDatabase.Create("att_stock_fold"));
        light2.Attach(ItemDatabase.Create("att_fg_angle"));
        Check(light2.Weapon.AimTime < bare.Weapon.AimTime, "가벼운 부착물은 정조준을 빠르게");
        Check(heavy.Weapon.RecoilMul < 1f && Math.Abs(heavy.Weapon.MagazineSize - Math.Round(bare.Weapon.MagazineSize * 2.2)) < 1, "반동·탄창 반영");
        // 양각대·손전등·레이저 표시
        var dmr = ItemDatabase.Create("wpn_dmr_t1");
        dmr.Attach(ItemDatabase.Create("att_hg_std"));
        dmr.Attach(ItemDatabase.Create("att_bipod"));
        dmr.Attach(ItemDatabase.Create("att_light"));
        dmr.Attach(ItemDatabase.Create("att_laser"));
        Check(dmr.Weapon.HasBipod && dmr.Weapon.BipodSpreadMul < 0.7f && dmr.Weapon.HasLight && dmr.Weapon.HasLaser && dmr.Weapon.VisibilityMul > 1f && dmr.Weapon.HipSpreadMul < 1f,
              "양각대·손전등·레이저 효과 표시");
        Check(WeaponRules.UnderOf(heavy)?.Def.Id == "att_ugl" && WeaponRules.UnderOf(dmr) == null, "하부 무기 찾기");

        // 저장: 자리 그대로 돌아온다 (총열 덮개를 먼저 붙인 뒤 부착물 1~4)
        var p = PlayerProfile.CreateNew();
        p.Loadout.Equip(EquipSlot.Primary2, dmr);
        var under = WeaponRules.UnderOf(heavy);
        under.LoadedAmmo = 1;
        p.Stash.TryAdd(heavy);
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        var rd = r.Loadout.Get(EquipSlot.Primary2);
        Check(rd != null && rd.GetAttachment(AttachmentSlot.Handguard)?.Def.Id == "att_hg_std" && rd.GetAttachment(AttachmentSlot.Rail1)?.Def.Id == "att_bipod"
              && rd.GetAttachment(AttachmentSlot.Rail2)?.Def.Id == "att_light" && rd.GetAttachment(AttachmentSlot.Rail3)?.Def.Id == "att_laser", "부착물 자리 저장");
        var rh = System.Linq.Enumerable.FirstOrDefault(r.Stash.Items, x => x.Def.Id == "wpn_ar_t2");
        Check(rh != null && WeaponRules.UnderOf(rh)?.LoadedAmmo == 1 && r.Stash.CountOf("att_ugl") == 0, "하부 유탄발사기와 넣은 유탄 저장");
        // 자리를 옮겨 둔 것도 그대로
        var sw = ItemDatabase.Create("wpn_ar_t3");
        sw.Attach(ItemDatabase.Create("att_hg_long"));
        sw.AttachAt(ItemDatabase.Create("att_light"), AttachmentSlot.Rail4);
        var p2 = PlayerProfile.CreateNew();
        p2.Loadout.Equip(EquipSlot.Primary1, sw);
        var r2 = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p2));
        Check(r2.Loadout.Get(EquipSlot.Primary1)?.GetAttachment(AttachmentSlot.Rail4)?.Def.Id == "att_light", "고른 자리(위) 저장");
        // 다시 사기도 자리 그대로
        Rebuy.Remember(p2);
        Check(p2.LastKit.Exists(k => k.Id == "att_light" && k.AttachSlot == (int)AttachmentSlot.Rail4), "다시 사기 목록에 자리");
        var save2 = ProfileSerializer.ToSave(p2);
        var r3 = ProfileSerializer.FromSave(save2);
        Check(r3.LastKit.Exists(k => k.Id == "att_light" && k.AttachSlot == (int)AttachmentSlot.Rail4), "다시 사기 자리 저장");
        // 자리를 적지 않은 예전 저장도 알맞은 자리를 찾는다
        var old = new ProfileSave { name = "옛", money = 1 };
        old.items.Add(new ItemSave { uid = 8101, id = "wpn_ar_t1", count = 1, durability = 90f, where = "stash" });
        old.items.Add(new ItemSave { uid = 8102, id = "att_dot", count = 1, where = "att:8101" });
        old.items.Add(new ItemSave { uid = 8103, id = "mel_kitchen", count = 1, where = "att:8101" });
        old.items.Add(new ItemSave { uid = 8104, id = "att_comp", count = 1, where = "att:8101" });
        var ro = ProfileSerializer.FromSave(old);
        var og = System.Linq.Enumerable.FirstOrDefault(ro.Stash.Items, x => x.Def.Id == "wpn_ar_t1");
        Check(og != null && og.GetAttachment(AttachmentSlot.Optic)?.Def.Id == "att_dot" && og.GetAttachment(AttachmentSlot.Rail1)?.Def.Id == "mel_kitchen"
              && og.GetAttachment(AttachmentSlot.Muzzle)?.Def.Id == "att_comp", "예전 저장의 부착물·총검 자리 찾기");

        // 모드: 위치(여럿은 쉼표), 맞는 총기 분류(쉼표), 종류를 글자로 고친다. 복사한 물건의 목록을 고쳐도 원본은 그대로
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", Id = "att_mod_light", From = "att_light" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "att_mod_light", Field = "Attachment.Mounts", Value = "Left, Right" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "att_mod_light", Field = "Attachment.Classes", Value = "AR, DMR" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "att_mod_light", Field = "Attachment.Kind", Value = "Laser" }) == null, "모드: 부착물 칸 고치기");
        var md = ItemDatabase.Get("att_mod_light").Attachment;
        Check(md.Mounts == (RailMount.Left | RailMount.Right) && md.Classes.Count == 2 && md.Classes.Contains(WeaponClass.DMR) && md.Kind == AttachmentKind.Laser, "모드: 부착물 값");
        Check(ItemDatabase.Get("att_light").Attachment.Mounts == RailMount.Any && ItemDatabase.Get("att_light").Attachment.Classes == null, "모드: 원본 손전등은 그대로");
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "items", Id = "att_mod_ugl", From = "att_ugl" }) == null
              && DataPatcher.Apply(new ModPatch { Table = "items", Id = "att_mod_ugl", Field = "Attachment.Classes", Value = "MG" }) == null
              && ItemDatabase.Get("att_ugl").Attachment.Classes.Count == 3, "모드: 복사한 분류 목록을 고쳐도 원본 그대로");
    }

    static void AmmoKindTests()
    {
        foreach (var cal in new[] { "9", "556", "762" })
        {
            ItemDefinition D(string suf) => ItemDatabase.Get("ammo_" + cal + suf);
            var scrap = D("_scrap"); var std = D(""); var ap = D("_ap"); var pierce = D("_pierce"); var tr = D("_tracer"); var hot = D("_hot"); var cold = D("_cold");
            Check(scrap != null && std != null && ap != null && pierce != null && tr != null && hot != null && cold != null, "구경마다 탄 일곱 종류: " + cal);
            if (scrap == null || std == null || ap == null || pierce == null || tr == null || hot == null || cold == null) continue;
            Check((int)scrap.Tier == 1 && (int)std.Tier == 2 && (int)ap.Tier == 3, "고철 1, 일반 2, 철갑 3등급: " + cal);
            Check((int)pierce.Tier == 3 && (int)tr.Tier == 3 && (int)hot.Tier == 3 && (int)cold.Tier == 3, "관통·예광·작열·냉각탄은 3등급: " + cal);
            Check(scrap.Ammo.Kind == AmmoKind.Scrap && std.Ammo.Kind == AmmoKind.Standard && ap.Ammo.Kind == AmmoKind.ArmorPiercing && pierce.Ammo.Kind == AmmoKind.Piercing
                  && tr.Ammo.Kind == AmmoKind.Tracer && hot.Ammo.Kind == AmmoKind.Incendiary && cold.Ammo.Kind == AmmoKind.Cooling, "탄 종류 표시: " + cal);
            Check(scrap.Ammo.DamageMul < 1f && scrap.Ammo.AccuracyFlat < 0f, "고철탄은 약하고 덜 맞음: " + cal);
            Check(pierce.Ammo.PenetrationAdd > 0f, "관통탄은 관통력 증가: " + cal);
            Check(tr.Ammo.Tracer && tr.Ammo.AccuracyFlat > 0f && Math.Abs(tr.Ammo.DamageMul - ap.Ammo.DamageMul) < 1e-4f, "예광탄은 명중률 증가, 위력은 철갑탄과 같음: " + cal);
            Check(!ap.Ammo.Tracer && !std.Ammo.Tracer, "예광탄만 자리를 드러냄: " + cal);
            Check(hot.Ammo.DamageMul > 1f && hot.Ammo.HeatMul > 1f, "작열탄은 위력과 과열이 큼: " + cal);
            Check(cold.Ammo.DamageMul < 1f && cold.Ammo.HeatMul < 1f, "냉각탄은 위력과 과열이 작음: " + cal);
        }
        // 실제 총에 넣으면 효과가 반영된다
        var g = ItemDatabase.Create("wpn_ar_t2");
        string cal5 = g.Def.Weapon.AmmoId;
        g.LoadedAmmoId = cal5; float baseHeat = g.Weapon.HeatMul, baseAcc = g.Weapon.AccuracyPoints, basePen = g.Weapon.Penetration;
        g.LoadedAmmoId = cal5 + "_hot";
        Check(Math.Abs(g.Weapon.HeatMul - baseHeat * 1.8f) < 1e-3f, "작열탄을 넣으면 과열 1.8배");
        g.LoadedAmmoId = cal5 + "_tracer";
        Check(g.Weapon.Tracer && g.Weapon.AccuracyPoints > baseAcc, "예광탄을 넣으면 명중률이 오르고 궤적이 남음");
        g.LoadedAmmoId = cal5 + "_pierce";
        Check(g.Weapon.Penetration > basePen && !g.Weapon.Tracer, "관통탄을 넣으면 관통력이 오름");
    }

    static void AccuracyHeatTests()
    {
        // 명중률 → 퍼짐: 15점마다 절반, 반대 계산과 맞음
        Check(Math.Abs(WeaponRules.SpreadOf(0f) - 20f) < 1e-3f && Math.Abs(WeaponRules.SpreadOf(15f) - 10f) < 1e-3f && Math.Abs(WeaponRules.SpreadOf(45f) - 2.5f) < 1e-3f, "명중률 15점마다 퍼짐 절반");
        Check(Math.Abs(WeaponRules.AccuracyOf(WeaponRules.SpreadOf(37f)) - 37f) < 1e-3f, "퍼짐 ↔ 명중률");
        Check(Math.Abs(WeaponRules.FinalAccuracy(50f, 20f) - 60f) < 1e-3f && Math.Abs(WeaponRules.FinalAccuracy(50f, -10f) - 45f) < 1e-3f && WeaponRules.FinalAccuracy(-5f, 50f) == 0f,
              "최종 명중률 = 명중률 × (1 + 명중보정%)");
        foreach (var d in ItemDatabase.All)
            if (d.Weapon != null && d.Id.StartsWith("wpn_"))
                Check(d.Weapon.Accuracy > 0f && d.Weapon.Accuracy <= 100f, "총마다 명중률: " + d.Id);
        // 총의 퍼짐은 최종 명중률로 정해진다
        var ar = ItemDatabase.Create("wpn_ar_t2");
        float baseAcc = ar.Def.Weapon.Accuracy;
        Check(Math.Abs(ar.Weapon.FinalAccuracy - baseAcc) < 1e-3f && Math.Abs(ar.Weapon.Spread - WeaponRules.SpreadOf(baseAcc)) < 1e-4f, "부착물 없으면 명중률 그대로");
        ar.Attach(ItemDatabase.Create("att_barrel_long"));
        Check(Math.Abs(ar.Weapon.AccuracyPoints - (baseAcc + 5f)) < 1e-3f && ar.Weapon.AccuracyBonus == 0f, "긴 총열: 명중률 +5");
        ar.Attach(ItemDatabase.Create("att_stock_fixed"));
        ar.Attach(ItemDatabase.Create("att_grip_rubber"));
        Check(Math.Abs(ar.Weapon.AccuracyBonus - 10f) < 1e-3f && Math.Abs(ar.Weapon.FinalAccuracy - (baseAcc + 5f) * 1.1f) < 1e-3f, "명중보정은 더해서 % 로 곱함");
        ar.Attach(ItemDatabase.Create("att_scope"));
        Check(Math.Abs(ar.Weapon.AccuracyPoints - (baseAcc + 8f)) < 1e-3f && Math.Abs(ar.Weapon.AccuracyBonus - 18f) < 1e-3f, "조준경: 명중률 +3, 명중보정 +8%");
        Check(Math.Abs(ar.Weapon.Spread - WeaponRules.SpreadOf((baseAcc + 8f) * 1.18f)) < 1e-4f, "퍼짐 = 최종 명중률로 계산");
        var shortB = ItemDatabase.Create("wpn_ar_t2");
        shortB.Attach(ItemDatabase.Create("att_barrel_short"));
        Check(shortB.Weapon.FinalAccuracy < baseAcc && shortB.Weapon.Spread > ItemDatabase.Create("wpn_ar_t2").Weapon.Spread, "짧은 총열: 명중률이 떨어져 더 퍼짐");
        // 탄 종류의 퍼짐 배율(슬러그)은 그대로
        var sg = ItemDatabase.Create("wpn_sg_t2");
        float sgSpread = sg.Weapon.Spread;
        sg.LoadedAmmoId = "ammo_12g_slug";
        Check(Math.Abs(sg.Weapon.Spread - sgSpread * 0.3f) < 1e-4f, "슬러그는 퍼짐을 줄임");
        // 예전 모드 총: 명중률 없이 퍼짐만 적으면 그 퍼짐 그대로
        var legacy = new ItemDefinition { Id = "test_legacy_gun", Name = "옛 총", Category = ItemCategory.Weapon, Width = 4, Height = 1,
            Weapon = new WeaponStats { Class = WeaponClass.AR, Damage = 30, FireInterval = 0.1f, MagazineSize = 30, ReloadTime = 2, Spread = 2.5f, AmmoId = "ammo_556" } };
        Check(Math.Abs(new ItemInstance(legacy).Weapon.Spread - 2.5f) < 1e-3f, "명중률 없는 예전 총은 퍼짐 그대로");

        // 과열: 쏠수록 오르고 쉬면 식는다
        var g = ItemDatabase.Create("wpn_ar_t1");
        float per = GunHeat.PerShot(g.Weapon);
        Check(Math.Abs(per - GunHeat.DefaultHeatPerShot(WeaponClass.AR)) < 1e-4f && GunHeat.Current(g, 0) == 0f, "새 총은 식어 있음");
        double t = 100;
        for (int i = 0; i < 10; i++) GunHeat.Shot(g, t);
        Check(Math.Abs(GunHeat.Current(g, t) - per * 10f) < 1e-3f, "열이 쌓임");
        Check(Math.Abs(GunHeat.Current(g, t + 1) - (per * 10f - GunHeat.CoolPerSecond)) < 1e-3f && GunHeat.Current(g, t + 60) == 0f, "쉬면 식음");
        for (int i = 0; i < 200; i++) GunHeat.Shot(g, t);
        Check(GunHeat.Current(g, t) == GunHeat.Max, "열은 100까지");
        // 연사 속도대로 쏘면: 돌격소총은 몇 초 만에 달아오르고, 저격총은 식는 쪽이 빠르다
        float Sustain(string id, float seconds)
        {
            var x = ItemDatabase.Create(id);
            double now = 0;
            while (now < seconds) { GunHeat.Shot(x, now); now += x.Weapon.FireInterval; }
            return GunHeat.Current(x, now);
        }
        Check(Sustain("wpn_ar_t2", 8f) >= 90f && Sustain("wpn_smg_t2", 8f) >= 90f, "자동 소총·기관단총은 8초 연사로 과열");
        Check(Sustain("wpn_mg_t2", 8f) < Sustain("wpn_ar_t2", 8f), "기관총은 돌격소총보다 천천히 달아오름");
        Check(Sustain("wpn_sr_t2", 30f) < 15f && Sustain("wpn_sg_t2", 30f) < 15f, "저격총·산탄총은 연사해도 거의 안 달아오름");
        // 총열이 과열 빠르기를 바꾼다
        var lb = ItemDatabase.Create("wpn_ar_t2"); lb.Attach(ItemDatabase.Create("att_barrel_long"));
        var sb = ItemDatabase.Create("wpn_ar_t2"); sb.Attach(ItemDatabase.Create("att_barrel_short"));
        Check(GunHeat.PerShot(lb.Weapon) < GunHeat.PerShot(ar.Def.Weapon) && GunHeat.PerShot(sb.Weapon) > GunHeat.PerShot(ar.Def.Weapon), "긴 총열은 천천히, 짧은 총열은 빨리 달아오름");
        // 효과: 명중률 감소와 내구도 소모
        Check(GunHeat.AccuracyLoss(GunHeat.AccuracyFrom) == 0f && Math.Abs(GunHeat.AccuracyLoss(100f) - 0.35f) < 1e-4f && GunHeat.AccuracyLoss(70f) > 0f, "열 40부터 명중률 감소, 100에서 -35%");
        Check(GunHeat.SpreadMul(0f, 50f) == 1f && GunHeat.SpreadMul(100f, 50f) > 2f
              && Math.Abs(GunHeat.SpreadMul(100f, 50f) - WeaponRules.SpreadOf(50f * 0.65f) / WeaponRules.SpreadOf(50f)) < 1e-4f, "과열하면 퍼짐이 넓어짐");
        Check(GunHeat.WearMul(0f) == 1f && Math.Abs(GunHeat.WearMul(100f) - 4f) < 1e-4f && GunHeat.WearMul(50f) > 1f && GunHeat.WearMul(50f) < 2f, "과열하면 내구도가 빨리 닳음 (최대 4배)");
        var wg = ItemDatabase.Create("wpn_ar_t2");
        float d0 = wg.Durability;
        Repair.Wear(wg, GunHeat.WearMul(100f));
        Check(Math.Abs((d0 - wg.Durability) - Repair.WearPerShot * 4f) < 1e-4f, "뜨거운 총은 한 발에 4배 닳음");
    }

    static void BayonetTests()
    {
        Check(AttachmentSlots.Count == Enum.GetValues(typeof(AttachmentSlot)).Length && ItemDatabase.Get("mel_kitchen").RailMountsOf == RailMount.Under,
              "총검은 부착물 1(아래) 자리에 단다");
        var ar = ItemDatabase.Create("wpn_ar_t2");
        var pistol = ItemDatabase.Create("wpn_hg_t1");
        var knife = ItemDatabase.Create("mel_kitchen");
        var dagger = ItemDatabase.Create("mel_dagger");
        Check(ar.CanAttach(knife) && !pistol.CanAttach(knife), "총검은 총검 자리가 있는 총(주무기)에만");
        Check(!ar.CanAttach(dagger) && !ar.CanAttach(ItemDatabase.Create("mel_katana")) && !ar.CanAttach(ItemDatabase.Create("mel_bat")), "총검이 안 되는 근접 무기는 못 끼움");
        Check(!knife.CanAttach(ar) && !ar.CanAttach(ar) && !ar.CanAttach(null), "총에만, 자기 자신은 안 됨");
        Check(pistol.CanAttach(ItemDatabase.Create("att_comp")) && ar.CanAttach(ItemDatabase.Create("att_dot")), "다른 부착물은 그대로");
        bool threw = false;
        try { pistol.Attach(knife); } catch (InvalidOperationException) { threw = true; }
        Check(threw && pistol.GetAttachment(AttachmentSlot.Rail1) == null, "총검 자리가 없는 총에 끼우면 거부");

        var grid = new GridInventory(6, 4);
        grid.TryAdd(ar);
        grid.TryAdd(knife);
        float w0 = ar.Weight; int v0 = ar.Value;
        var baseDamage = ar.Weapon.Damage;
        Check(ar.Attach(knife) == null && knife.Owner == null && grid.Items.Count == 1 && ar.GetAttachment(AttachmentSlot.Rail1) == knife, "식칼을 총검으로 끼움");
        Check(ar.Weapon.Damage == baseDamage && ar.Weapon.MagazineSize == ar.Def.Weapon.MagazineSize, "총검은 사격 성능을 바꾸지 않음");
        Check(ar.Weight > w0 && ar.Value > v0, "총검 무게·가치 포함");
        // 총검을 단 총을 들고 근접 공격: 피해는 그 근접 무기와 같고 사거리만 조금 더 길다
        var atk = MeleeLogic.ForKey(ar, ItemDatabase.Create("mel_dagger"));
        var km = knife.Def.Melee;
        Check(atk != null && atk.Bayonet && !atk.Quick && atk.Weapon == knife, "총검 단 총으로 근접 공격 (3번 칸보다 먼저)");
        Check(atk != null && atk.Damage == km.Damage && atk.Interval == km.AttackInterval && atk.Stats.Penetration == km.Penetration, "총검 피해는 근접 무기와 같음");
        Check(atk != null && Math.Abs(atk.Range - (km.Range + MeleeLogic.BayonetReach)) < 1e-4f && atk.Range > km.Range && MeleeLogic.BayonetReach > 0f && MeleeLogic.BayonetReach < 1f,
              "총검 사거리 = 근접 무기 사거리 + " + MeleeLogic.BayonetReach + "m");
        Check(MeleeLogic.ForHeld(ar)?.Bayonet == true && MeleeLogic.ForKey(ar, null) != null, "3번 칸이 비어도 총검으로 공격");
        foreach (var id in new[] { "mel_kitchen", "mel_combat", "mel_rose" })
        {
            var g = ItemDatabase.Create("wpn_dmr_t1");
            var b = ItemDatabase.Create(id);
            g.Attach(b);
            var a = MeleeLogic.ForHeld(g);
            Check(a != null && a.Damage == b.Def.Melee.Damage && Math.Abs(a.Range - (b.Def.Melee.Range + MeleeLogic.BayonetReach)) < 1e-4f, "총검 피해·사거리: " + id);
        }
        // 다른 총검으로 바꾸면 원래 것을 돌려받고, 떼면 근접 무기로 돌아온다
        var combat = ItemDatabase.Create("mel_combat");
        Check(ar.Attach(combat) == knife && ar.GetAttachment(AttachmentSlot.Rail1) == combat, "총검 바꾸기");
        Check(ar.Detach(AttachmentSlot.Rail1) == combat && MeleeLogic.ForHeld(ar) == null, "총검 떼기");
        ar.Attach(knife);
        // 저장·불러오기와 다시 사기
        var p = PlayerProfile.CreateNew();
        grid.Remove(ar);
        p.Loadout.Equip(EquipSlot.Primary1, ar);
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        var rg = r.Loadout.Get(EquipSlot.Primary1);
        Check(rg != null && rg.GetAttachment(AttachmentSlot.Rail1)?.Def.Id == "mel_kitchen" && r.Stash.CountOf("mel_kitchen") == 0, "총검 저장");
        Rebuy.Remember(p);
        Check(p.LastKit.Exists(k => k.AttachTo == (int)EquipSlot.Primary1 && k.Id == "mel_kitchen"), "다시 사기 목록에 총검");
        p.Loadout.LoseOnDeath();
        p.Money = 10_000_000;
        p.Experience = PlayerProfile.XpForLevel(5);
        p.TraderSpent["kasha"] = 10_000_000;
        p.TraderSpent["mira"] = 10_000_000;
        var plan = Rebuy.Plan(p, Trader.CreateAll());
        Check(Rebuy.Execute(p, plan) && p.Loadout.Get(EquipSlot.Primary1)?.GetAttachment(AttachmentSlot.Rail1)?.Def.Id == "mel_kitchen"
              && p.Loadout.Get(EquipSlot.Melee)?.Def.Id == "mel_kitchen", "다시 사면 총검과 3번 칸 식칼 복구");
        // 총검 자리가 없는 총에 적힌 총검(망가진 저장)은 창고로
        var bad = new ProfileSave { name = "총검", money = 1 };
        bad.items.Add(new ItemSave { uid = 7201, id = "wpn_hg_t1", count = 1, durability = 90f, where = "stash" });
        bad.items.Add(new ItemSave { uid = 7202, id = "mel_kitchen", count = 1, where = "att:7201" });
        var bp = ProfileSerializer.FromSave(bad);
        Check(bp.Stash.CountOf("mel_kitchen") == 1, "총검 자리가 없는 총의 총검은 창고로");
    }

    static void ArmorSlotTests()
    {
        BaseContent.Register();
        // 옛 방어구 5종은 지워졌고, 옛 이름표는 같은 자리의 새 방어구로 이어진다
        var oldArmor = new Dictionary<string, (string to, ArmorSlot slot)>
        {
            { "arm_light", ("arm_body_t1", ArmorSlot.Body) }, { "arm_tactical", ("arm_body_t2", ArmorSlot.Body) }, { "arm_heavy", ("arm_body_t3", ArmorSlot.Body) },
            { "hel_light", ("arm_head_t1", ArmorSlot.Head) }, { "hel_heavy", ("arm_head_t3", ArmorSlot.Head) },
        };
        foreach (var kv in oldArmor)
        {
            Check(ItemDatabase.Get(kv.Key) == null, "옛 방어구는 등록되지 않음: " + kv.Key);
            Check(ItemDatabase.Resolve(kv.Key) == kv.Value.to && ItemDatabase.Get(kv.Value.to)?.Armor?.Slot == kv.Value.slot, "옛 방어구가 같은 자리 새 방어구로: " + kv.Key);
        }
        // 자리마다 1~3등급 하나씩, 모두 9종
        int armorCount = 0;
        foreach (var d in ItemDatabase.All) if (d.Armor != null) armorCount++;
        Check(armorCount == 9, "방어구는 자리별 1~3등급 9종");
        var slots = new[] { (ArmorSlot.Head, "head", "머리방어구", ItemCategory.Helmet, EquipSlot.Helmet),
                            (ArmorSlot.Body, "body", "몸통방어구", ItemCategory.Armor, EquipSlot.Armor),
                            (ArmorSlot.Feet, "feet", "신발", ItemCategory.Boots, EquipSlot.Boots) };
        foreach (var (slot, key, name, cat, equip) in slots)
        {
            ItemDefinition prev = null;
            for (int t = 1; t <= 3; t++)
            {
                string id = "arm_" + key + "_t" + t;
                var d = ItemDatabase.Get(id);
                Check(d != null && d.Armor != null && d.Armor.Slot == slot && d.Category == cat && (int)d.Tier == t, "자리별 방어구 있음: " + id);
                if (d == null) continue;
                Check(d.Name == t + "T" + name, "방어구 임시 이름 (등급+자리): " + id);
                Check(Loadout.Accepts(equip, d) && Loadout.SlotFor(slot) == equip, "방어구는 자기 자리 칸에만: " + id);
                var a = d.Armor;
                // 자리가 쓰지 않는 수치는 효과 없음 그대로
                if (slot != ArmorSlot.Head) Check(a.HeadDamageMul == 1f, "머리가 아니면 머리 배율 없음: " + id);
                if (slot != ArmorSlot.Body) Check(a.ArmorClass == 0 && a.MaxDurability == 0f, "몸통이 아니면 방호 등급·내구도 없음: " + id);
                if (slot != ArmorSlot.Feet) Check(a.MoveSpeedMul == 1f && a.StepNoiseMul == 1f, "신발이 아니면 속도·발소리 없음: " + id);
                if (prev != null)
                {
                    var b = prev.Armor;
                    bool better = slot == ArmorSlot.Head ? a.HeadDamageMul < b.HeadDamageMul
                        : slot == ArmorSlot.Body ? a.ArmorClass > b.ArmorClass && a.MaxDurability > b.MaxDurability
                        : a.MoveSpeedMul / a.StepNoiseMul > b.MoveSpeedMul / b.StepNoiseMul && a.StepNoiseMul < b.StepNoiseMul;
                    Check(better && d.BasePrice > prev.BasePrice && d.LootWeight < prev.LootWeight,
                          "등급이 오르면 성능·값이 오르고 전리품 비중이 낮아짐: " + id);
                }
                prev = d;
            }
        }
        // 신발: 3등급은 2등급보다 빠르지 않지만 훨씬 조용하다 (속도와 소리의 균형)
        var f1 = ItemDatabase.Get("arm_feet_t1").Armor; var f2 = ItemDatabase.Get("arm_feet_t2").Armor; var f3 = ItemDatabase.Get("arm_feet_t3").Armor;
        Check(f1.MoveSpeedMul > 1f && f1.StepNoiseMul > 1f, "1등급 신발은 빠르지만 시끄러움");
        Check(f3.MoveSpeedMul <= f2.MoveSpeedMul && f3.StepNoiseMul < f2.StepNoiseMul, "3등급 신발은 속도보다 조용함");

        // 피해 계산
        var head = ItemDatabase.Create("arm_head_t3");
        float left = ArmorLogic.Absorb(head, BodyPartType.Head, 100f, 0.5f, out float ab);
        Check(Math.Abs(left - 55f) < 0.01f && Math.Abs(ab - 45f) < 0.01f, "머리 방어구는 머리 맞음 피해에 배율을 곱함");
        Check(ArmorLogic.Absorb(head, BodyPartType.Chest, 100f, 0f, out ab) == 100f && ab == 0f, "머리 방어구는 가슴을 막지 않음");
        var body = ItemDatabase.Create("arm_body_t1");
        float dur = body.Durability;
        left = ArmorLogic.Absorb(body, BodyPartType.Chest, 100f, 0f, out ab);
        Check(Math.Abs(ab - 32f) < 0.01f && left < 100f && body.Durability < dur, "몸통 방어구는 예전 방탄복처럼 막고 닳음");
        Check(ArmorLogic.Absorb(body, BodyPartType.Head, 100f, 0f, out ab) == 100f, "몸통 방어구는 머리를 막지 않음");
        Check(ArmorLogic.Absorb(body, BodyPartType.LeftLeg, 100f, 0f, out ab) == 100f, "팔다리는 막지 않음");
        Check(ArmorLogic.Absorb(ItemDatabase.Create("arm_feet_t3"), BodyPartType.LeftLeg, 100f, 0f, out ab) == 100f, "신발은 피해를 막지 않음");
        body.Durability = 0f;
        Check(ArmorLogic.Absorb(body, BodyPartType.Chest, 100f, 0f, out ab) == 100f, "다 닳은 몸통 방어구는 막지 못함");

        // 장비 칸: 부위별 방어구, 신발 속도·발소리
        var lo = new Loadout();
        Check(lo.MoveSpeedMul == 1f && lo.StepNoiseMul == 1f && lo.ArmorFor(BodyPartType.Head) == null, "신발이 없으면 속도·발소리 그대로");
        var boots = ItemDatabase.Create("arm_feet_t2");
        lo.Equip(EquipSlot.Boots, boots);
        lo.Equip(EquipSlot.Helmet, head);
        Check(lo.MoveSpeedMul == boots.Def.Armor.MoveSpeedMul && lo.StepNoiseMul == boots.Def.Armor.StepNoiseMul, "신발이 속도·발소리를 정함");
        Check(lo.ArmorFor(BodyPartType.Head) == head && lo.ArmorFor(BodyPartType.Chest) == null && lo.ArmorFor(BodyPartType.LeftLeg) == null, "부위별 방어구");
        bool threw = false;
        try { lo.Equip(EquipSlot.Boots, ItemDatabase.Create("arm_head_t1")); } catch (InvalidOperationException) { threw = true; }
        Check(threw && lo.Get(EquipSlot.Boots) == boots, "신발 칸에 다른 방어구는 못 넣음");

        // 저장: 신발 칸까지 저장되고, 옛 방어구를 입은 예전 저장은 새 방어구로 읽힌다
        var p = PlayerProfile.CreateNew();
        p.Loadout.Equip(EquipSlot.Boots, ItemDatabase.Create("arm_feet_t3"));
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.Loadout.Get(EquipSlot.Boots)?.Def.Id == "arm_feet_t3", "신발 칸 저장");
        Check(p.Stash.CountOf("arm_body_t1") == 1, "시작 창고의 방탄복은 1등급 몸통 방어구");
        var legacy = new ProfileSave { name = "옛 방어구", money = 10 };
        legacy.items.Add(new ItemSave { uid = 7001, id = "arm_heavy", count = 1, durability = 60f, where = "slot:" + (int)EquipSlot.Armor });
        legacy.items.Add(new ItemSave { uid = 7002, id = "hel_heavy", count = 1, durability = 30f, where = "slot:" + (int)EquipSlot.Helmet });
        legacy.items.Add(new ItemSave { uid = 7003, id = "hel_light", count = 1, durability = 20f, where = "stash" });
        legacy.kit.Add(new KitSave { slot = (int)EquipSlot.Helmet, att = -1, id = "hel_light", count = 1 });
        var lp = ProfileSerializer.FromSave(legacy);
        Check(lp.Loadout.Get(EquipSlot.Armor)?.Def.Id == "arm_body_t3" && Math.Abs(lp.Loadout.Get(EquipSlot.Armor).Durability - 60f) < 0.01f, "예전 저장: 입던 중장 방탄복 → 3등급 몸통 (내구도 유지)");
        Check(lp.Loadout.Get(EquipSlot.Helmet)?.Def.Id == "arm_head_t3" && lp.Loadout.Get(EquipSlot.Helmet).Durability == 0f, "예전 저장: 입던 중장 방탄모 → 3등급 머리");
        Check(lp.Stash.CountOf("arm_head_t1") == 1 && lp.LastKit.Exists(k => k.Id == "arm_head_t1"), "예전 저장: 창고·장비 목록의 경량 방탄모 → 1등급 머리");

        // 임시 대원: 신발 칸까지 맡겼다 돌려받음
        var op = PlayerProfile.CreateNew();
        var myBoots = ItemDatabase.Create("arm_feet_t2");
        op.Loadout.Equip(EquipSlot.Boots, myBoots);
        var held = OperatorRun.Begin(op, new Random(3), 0);
        Check(op.Loadout.Get(EquipSlot.Boots) != myBoots, "임시 대원은 내 신발을 신지 않음");
        OperatorRun.Finish(op, held, false, null);
        Check(op.Loadout.Get(EquipSlot.Boots) == myBoots, "임시 대원 출격 뒤 신발을 돌려받음");

        // 자료끼리 이어진 이름표: 옛 방어구 이름표가 자료 어디에도 남지 않음
        foreach (var t in TraderDatabase.All)
            foreach (var o in t.Offers) Check(!oldArmor.ContainsKey(o.ItemId), "상인 판매 목록에 옛 방어구 없음: " + o.ItemId);
        foreach (var rc in HideoutDatabase.Recipes) Check(!oldArmor.ContainsKey(rc.OutputId), "제작법에 옛 방어구 없음: " + rc.Id);
        foreach (var q in QuestDatabase.All)
            foreach (var ri in q.RewardItems) Check(!oldArmor.ContainsKey(ri.Key), "임무 보상에 옛 방어구 없음: " + q.Id);
    }

    static void OutfitTests()
    {
        BaseContent.Register();
        Check(OutfitSlots.Count == 10 && Enum.GetValues(typeof(OutfitSlot)).Length == 10
              && OutfitSlots.Ids.Distinct().Count() == 10 && OutfitSlots.Names.Distinct().Count() == 10, "의상 자리 10개");
        Check(string.Join(",", OutfitSlots.Names) == "머리,귀,목,상의,하의,속옷,팔,손,다리,발", "의상 자리 이름");
        foreach (OutfitSlot s in Enum.GetValues(typeof(OutfitSlot)))
            Check(OutfitDatabase.InSlot(s).Count >= 1, "자리마다 의상 조각이 하나 이상: " + OutfitSlots.Name(s));
        // 의상 조각에는 방어·성능 수치가 없다 (이름·자리·생김새·색만)
        var fields = typeof(OutfitPiece).GetFields().Select(f => f.Name).OrderBy(n => n).ToArray();
        Check(string.Join(",", fields) == "Id,Name,Rgb,Slot,Style", "의상 조각에는 겉모습 칸만 있음");
        // 기본 의상 한 벌
        var def = Outfit.Default();
        foreach (OutfitSlot s in Enum.GetValues(typeof(OutfitSlot)))
        {
            string id = def.Get(s);
            if (id != null) Check(def.Piece(s)?.Slot == s, "기본 의상 조각은 등록되어 있고 자리가 맞음: " + id);
        }
        Check(def.Has(OutfitSlot.Top) && def.Has(OutfitSlot.Bottom) && def.Has(OutfitSlot.Underwear) && def.Has(OutfitSlot.Arms)
              && def.Has(OutfitSlot.Legs) && def.Has(OutfitSlot.Feet) && def.Has(OutfitSlot.Neck) && !def.Has(OutfitSlot.Head), "기본 의상은 세일러 교복 한 벌");
        // 글로 바꾸고 되읽기, 다른 자리 조각은 거부
        var o = def.Clone();
        Check(o.Set(OutfitSlot.Hands, "hands_gloves") && !o.Set(OutfitSlot.Hands, "top_sailor") && o.Get(OutfitSlot.Hands) == "hands_gloves", "다른 자리 조각은 못 입음");
        o.Set(OutfitSlot.Arms, null);
        var back = Outfit.Parse(o.ToText());
        Check(back.Equals(o) && !back.Equals(def) && back.Get(OutfitSlot.Arms) == null, "의상 글로 저장·되읽기");
        Check(Outfit.Parse("모르는자리=x;top=feet_loafers;feet=feet_loafers").ToText() == "feet=feet_loafers", "모르는 자리·잘못된 조각은 건너뜀");
        Check(Outfit.FromLegacy(2).Get(OutfitSlot.Head) == "head_cat" && Outfit.FromLegacy(4).Get(OutfitSlot.Ear) == "ear_flower"
              && Outfit.FromLegacy(0).Equals(def), "예전 장식 번호를 의상으로");
        // 프로필 저장
        var p = PlayerProfile.CreateNew();
        Check(p.Wear.Equals(def), "새 캐릭터는 기본 의상을 입음");
        p.Wear.Set(OutfitSlot.Head, "head_ribbon");
        var r = ProfileSerializer.FromSave(ProfileSerializer.ToSave(p));
        Check(r.Wear.Get(OutfitSlot.Head) == "head_ribbon" && r.Wear.Equals(p.Wear), "의상 저장");
        var bare = PlayerProfile.CreateNew();
        bare.Wear = new Outfit();
        Check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(bare)).Wear.ToText() == "", "다 벗은 의상도 그대로 저장");
        var legacy = new ProfileSave { name = "옛 장식", accessory = 3 };
        Check(ProfileSerializer.FromSave(legacy).Wear.Get(OutfitSlot.Head) == "head_glasses", "예전 저장의 장식이 의상으로");
        // 방어구는 의상을 바꾸지 않는다
        string before = p.Wear.ToText();
        p.Loadout.Equip(EquipSlot.Helmet, ItemDatabase.Create("arm_head_t3"));
        p.Loadout.Equip(EquipSlot.Armor, ItemDatabase.Create("arm_body_t3"));
        p.Loadout.Equip(EquipSlot.Boots, ItemDatabase.Create("arm_feet_t3"));
        Check(p.Wear.ToText() == before, "방어구를 입어도 의상은 그대로");
        // 동료 인형도 의상을 입음
        foreach (var c in CompanionDatabase.All) Check(c.WearSet().Has(OutfitSlot.Top), "동료 의상: " + c.Id);
        // 모드: 의상 조각을 복사해 이름·색만 바꿔 더함
        Check(DataPatcher.Apply(new ModPatch { Op = "copy", Table = "outfit_pieces", From = "top_sailor", Id = "top_mod" }) == null
              && DataPatcher.Apply(new ModPatch { Op = "set", Table = "outfit_pieces", Id = "top_mod", Field = "Name", Value = "모드 상의" }) == null
              && OutfitDatabase.Get("top_mod")?.Name == "모드 상의" && OutfitDatabase.Get("top_mod").Slot == OutfitSlot.Top, "모드로 의상 조각 더하기");
        BaseContent.Register();
        Check(OutfitDatabase.Get("top_mod") == null, "다시 등록하면 모드 조각은 사라짐");
    }
}
