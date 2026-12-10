using System;
using System.Collections.Generic;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;

// 게임 규칙 자동 검사. 유니티 없이 실행된다.
static class Program
{
    static int s_Fail, s_Pass;

    static void Check(bool cond, string name)
    {
        if (cond) s_Pass++;
        else { s_Fail++; Console.WriteLine("실패: " + name); }
    }

    static int Main()
    {
        GridTests();
        StackTests();
        HealthTests();
        ProfileTests();
        TraderTests();
        LootTests();
        MedicalTests();
        Console.WriteLine($"통과 {s_Pass}, 실패 {s_Fail}");
        return s_Fail == 0 ? 0 : 1;
    }

    static void GridTests()
    {
        var g = new GridInventory(4, 4);
        var rifle = ItemDatabase.Create("wpn_ar"); // 4x2
        Check(g.TryPlace(rifle, 0, 0, false), "소총 배치");
        var mk = ItemDatabase.Create("wpn_mk"); // 3x2
        Check(!g.CanPlace(mk, 0, 1, false), "겹침 거부");
        Check(g.TryPlace(mk, 0, 2, false), "아래 배치");
        Check(g.GetAt(3, 1) == rifle, "칸 조회");
        var bag = ItemDatabase.Create("bag_small"); // 3x3
        Check(!g.TryAdd(bag), "공간 부족");
        var sg = ItemDatabase.Create("wpn_sg"); // 4x1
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
        Check(p.Loadout.Get(EquipSlot.Secondary) != null, "시작 권총");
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
        var t = Trader.CreateDefault();
        long m = p.Money;
        var offer = t.Offers.Find(o => o.ItemId == "med_bandage");
        Check(t.Buy(p, offer) == Trader.BuyResult.Ok && p.Money == m - offer.Price, "구매");
        var item = p.Stash.Find(i => i.Def.Id == "wpn_mk");
        int price = t.Sell(p, item);
        Check(price > 0 && item.Owner == null, "판매");
        p.Money = 0;
        Check(t.Buy(p, offer) == Trader.BuyResult.NoMoney, "돈 부족");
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
}
