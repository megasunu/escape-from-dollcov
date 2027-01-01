using System;
using System.Linq;
using Dollcov.Core;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Loot;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;
using Dollcov.Data;

/// <summary>전투와 출격 흐름에서 찾은 버그가 되살아나지 않는지 본다 (연사 빠르기, 탄 빼기, 진통제, 들어가지 못한 출격, 바뀐 일일 의뢰).</summary>
static class CombatBugTests
{
    static Action<bool, string> s_Check;

    static void Check(bool ok, string name) => s_Check(ok, "전투 버그: " + name);

    public static void Run(Action<bool, string> check)
    {
        s_Check = check;
        foreach (var t in new Action[] { FireRate, FireRateRest, UnloadMissingAmmo, LootMissingItem, PainkillerKeepsLonger, CancelledRaid, DailiesAfterModChange })
        {
            try { t(); }
            catch (Exception ex) { Check(false, t.Method.Name + " 도중 오류 " + ex.GetType().Name + ": " + ex.Message); }
            BaseContent.Register(); // 모드 흉내로 바꾼 자료를 되돌린다
        }
    }

    static void Patch(string op, string table, string id, string field = null, string value = null)
    {
        string err = DataPatcher.Apply(new ModPatch { Op = op, Table = table, Id = id, Field = field, Value = value });
        Check(err == null, "모드 줄 적용 " + err);
    }

    /// <summary>방아쇠를 누른 채 seconds 초 동안 쏜 발수.</summary>
    static int Shots(float fps, float interval, float seconds)
    {
        float frame = 1f / fps, due = 0f;
        int shots = 0;
        for (int i = 1; i * frame <= seconds; i++)
        {
            float now = i * frame;
            if (now < due) continue;
            shots++;
            due = FireClock.Next(due, now, frame, interval);
        }
        return shots;
    }

    static void FireRate()
    {
        // 쏜 장면부터 간격을 다시 재어, 초당 60장면이면 간격 0.09초인 총이 0.1초에 한 발씩 나갔다
        foreach (float interval in new[] { 0.07f, 0.09f, 0.11f })
        {
            float want = 20f / interval;
            foreach (float fps in new[] { 30f, 60f, 75f, 144f })
            {
                int got = Shots(fps, interval, 20f);
                Check(Math.Abs(got - want) <= want * 0.01f + 1f, $"간격 {interval} 은 초당 {fps} 장면에서도 같은 빠르기 {got}/{want:0}");
            }
        }
        // 한 장면이 간격보다 길면 장면마다 한 발
        int slow = Shots(10f, 0.07f, 20f);
        Check(slow >= 199 && slow <= 200, "느린 화면에서는 장면마다 한 발까지만 " + slow);
    }

    static void FireRateRest()
    {
        Check(FireClock.Next(1f, 5f, 0.02f, 0.1f) == 5.1f, "쉬었다 쏘면 지금부터 (쉰 동안을 모아 쏘지 않음)");
        Check(FireClock.Next(5f, 5.01f, 0.02f, 0.1f) == 5.1f, "이어 쏘면 쏠 수 있게 된 때부터");
        Check(FireClock.Next(6f, 5f, 0.02f, 0.1f) == 5.1f, "때가 되기 전이면 지금부터");
    }

    static void UnloadMissingAmmo()
    {
        // 모드가 총의 기본 탄을 지우면 탄 빼기에서 오류가 났다
        var gun = ItemDatabase.Create("wpn_hg_t1");
        int had = gun.LoadedAmmo;
        Patch("remove", "items", gun.Def.Weapon.AmmoId);
        Check(had > 0 && AmmoLogic.Unload(gun) == null && gun.LoadedAmmo == had, "지운 탄은 빼지 못하고 총에 그대로");
        Check(!AmmoLogic.UnloadInto(gun, _ => true) && gun.LoadedAmmo == had, "모두 빼기도 오류 없이 그대로 둠");
    }

    static void LootMissingItem()
    {
        // 모드가 인형 심장이나 왕관을 지우면 정예·우두머리가 쓰러질 때 오류가 나 잔해가 비었다
        var g = new GridInventory(4, 4);
        Check(!LootTable.PlaceInCorner(g, ItemDatabase.Create("없는 물건")) && g.Items.Count == 0, "없는 전리품은 건너뜀");
        Check(LootTable.PlaceInCorner(g, ItemDatabase.Create("val_core")), "있는 전리품은 구석에");
    }

    static void PainkillerKeepsLonger()
    {
        // 오래가는 진통 효과 뒤에 짧은 것을 먹으면 남은 시간이 오히려 줄었다
        var all = ItemDatabase.All.Where(d => d.Medical != null && d.Medical.PainkillerDuration > 0f).OrderBy(d => d.Medical.PainkillerDuration).ToList();
        var weak = all.First();
        var strong = all.Last();
        Check(weak.Medical.PainkillerDuration < strong.Medical.PainkillerDuration, "진통 시간이 다른 물건");
        var h = new HealthModel();
        MedicalLogic.Apply(h, new ItemInstance(strong));
        float left = h.PainkillerTime;
        MedicalLogic.Apply(h, new ItemInstance(weak));
        Check(h.PainkillerTime == left, "짧은 것을 먹어도 남은 시간이 줄지 않음");
        h.PainkillerTime = 5f;
        MedicalLogic.Apply(h, new ItemInstance(weak));
        Check(h.PainkillerTime == weak.Medical.PainkillerDuration, "얼마 안 남았으면 새로 늘어남 (더해지지는 않음)");
    }

    static void CancelledRaid()
    {
        // 지도 짓기에 실패해 돌아와도 임시 대원 대기 시간을 물지 않았다
        var p = PlayerProfile.CreateNew();
        var gun = p.Loadout.Get(EquipSlot.Primary2);
        int stash = p.Stash.Items.Count;
        long money = p.Money;
        var held = OperatorRun.Begin(p, new Random(4), 1000);
        Check(!OperatorRun.IsReady(p, 1000), "나가면 대기 시간이 걸림");
        OperatorRun.Cancel(p, held);
        Check(OperatorRun.IsReady(p, 1000), "들어가지 못했으면 바로 다시 나갈 수 있음");
        Check(p.Loadout.Get(EquipSlot.Primary2) == gun && p.Stash.Items.Count == stash && p.Money == money, "내 장비는 돌아오고 얻는 것은 없음");
    }

    static void DailiesAfterModChange()
    {
        // 같은 날 모드를 바꿔 다른 의뢰가 되어도 앞 의뢰의 진행이 이어졌다
        var p = PlayerProfile.CreateNew();
        int slot = -1;
        for (int day = 20000; slot < 0; day++)
        {
            Dailies.Refresh(p, day * 86400L);
            slot = Dailies.TasksOf(p).FindIndex(t => t.Goal == QuestGoal.Deliver);
        }
        string item = Dailies.TasksOf(p)[slot].ItemId;
        for (int i = 0; i < Dailies.PerDay; i++) p.DailyProgress[i] = 1;
        var save = ProfileSerializer.ToSave(p);
        var same = ProfileSerializer.FromSave(save);
        Check(same.DailyProgress.All(x => x == 1), "모드가 그대로면 진행도 그대로");
        Patch("remove", "items", item);
        var changed = ProfileSerializer.FromSave(save);
        Check(Dailies.TasksOf(changed)[slot].ItemId != item && changed.DailyProgress[slot] == 0, "다른 물건을 달라는 의뢰가 되면 처음부터");
        save.dailyClaimed = 1 << slot;
        Check(ProfileSerializer.FromSave(save).DailyClaimed[slot], "이미 받은 보상은 받은 채로");
        save.dailyKeys = null;
        Check(ProfileSerializer.FromSave(save).DailyProgress[slot] == 1, "이름표가 없는 예전 저장은 그대로 읽음");
    }
}
