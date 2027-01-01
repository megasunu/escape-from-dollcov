using System;
using Dollcov.Core.Health;
using Dollcov.Core.Items;
using Dollcov.Core.Profile;
using Dollcov.Core.Progress;

/// <summary>길잡이: 단계를 넘기는 규칙, 저장, 예전 저장에서 나오지 않음 검사.</summary>
static class FirstStepsTests
{
    public static void Run(Action<bool, string> check)
    {
        Hideout(check);
        Saves(check);
        Heal(check);
        Raid(check);
    }

    static void Hideout(Action<bool, string> check)
    {
        var p = PlayerProfile.CreateNew();
        check(p.FirstStepsDone == 0 && FirstSteps.InHideout(p) == FirstStep.Gear && !FirstSteps.GearReady(p), "길잡이: 새 저장은 장비 갖추기부터");
        foreach (var id in new[] { "wpn_smg_t2", "arm_body_t1" })
        {
            var it = p.Stash.Find(i => i.Def.Id == id);
            p.Loadout.Equip(p.Loadout.FreeSlotFor(it.Def).Value, it);
            check(FirstSteps.GearReady(p) == (id == "arm_body_t1"), "길잡이: 총과 방탄복을 모두 갖춰야 다음으로 (" + id + ")");
        }
        check(FirstSteps.Finish(p, FirstStep.Gear) && !FirstSteps.Finish(p, FirstStep.Gear), "길잡이: 처음 마칠 때만 알림");
        check(FirstSteps.InHideout(p) == FirstStep.Deploy, "길잡이: 장비 다음은 출격");
        FirstSteps.Finish(p, FirstStep.Deploy);
        check(FirstSteps.InHideout(p) == null, "길잡이: 출격하고 나면 은신처 안내는 끝");

        var q = PlayerProfile.CreateNew();
        FirstSteps.Finish(q, FirstStep.Deploy);
        check(FirstSteps.Has(q.FirstStepsDone, FirstStep.Gear), "길잡이: 장비를 더 갖추지 않고 출격해도 막히지 않음");

        int all = 0;
        foreach (FirstStep s in Enum.GetValues(typeof(FirstStep))) all |= 1 << (int)s;
        check(all == FirstSteps.All, "길잡이: 단계 수와 번호가 맞음");
    }

    static void Saves(Action<bool, string> check)
    {
        var p = PlayerProfile.CreateNew();
        FirstSteps.Finish(p, FirstStep.Deploy);
        FirstSteps.Finish(p, FirstStep.Heal);
        check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(p)).FirstStepsDone == p.FirstStepsDone, "길잡이: 마친 단계가 저장됨");
        FirstSteps.Restart(p);
        p.Stats.Raids = 5;
        check(ProfileSerializer.FromSave(ProfileSerializer.ToSave(p)).FirstStepsDone == 0, "길잡이: 놀던 사람도 다시 보기를 고르면 처음부터");

        check(new ProfileSave().firstSteps < 0, "길잡이: 칸이 없는 저장은 음수로 읽힘");
        var old = ProfileSerializer.ToSave(p);
        old.firstSteps = -1;
        check(ProfileSerializer.FromSave(old).FirstStepsDone == FirstSteps.All, "길잡이: 이미 놀던 예전 저장에서는 나오지 않음");
        old.raids = 0;
        check(ProfileSerializer.FromSave(old).FirstStepsDone == 0, "길잡이: 한 번도 출격하지 않은 예전 저장에서는 나옴");
    }

    static void Heal(Action<bool, string> check)
    {
        var p = PlayerProfile.CreateNew();
        var h = new HealthModel();
        FirstHeal Need() => FirstSteps.HealNeed(h, p.Loadout.FindCarried);
        check(Need() == FirstHeal.None, "길잡이: 멀쩡하면 치료를 권하지 않음");
        foreach (var part in h.Parts) part.Current = part.Max * 0.95f;
        check(Need() == FirstHeal.None, "길잡이: 살짝 긁힌 정도로는 권하지 않음");
        foreach (var part in h.Parts) part.Current = part.Max * 0.6f;
        check(Need() == FirstHeal.Medkit, "길잡이: 체력이 깎이면 구급상자");
        h[BodyPartType.LeftLeg].Fractured = true;
        check(Need() == FirstHeal.Medkit, "길잡이: 부목이 없으면 부목을 권하지 않음");
        p.Loadout.TryAddCarried(ItemDatabase.Create("med_splint"));
        check(Need() == FirstHeal.Splint, "길잡이: 부목이 있으면 골절부터");
        h[BodyPartType.LeftArm].Bleeding = BleedLevel.Light;
        check(Need() == FirstHeal.Bleed, "길잡이: 피가 나면 지혈이 먼저");
        check(FirstSteps.HealNeed(h, _ => null) == FirstHeal.None, "길잡이: 쓸 물건이 없으면 권하지 않음");
    }

    static void Raid(Action<bool, string> check)
    {
        const float dt = 0.1f;
        var g = new FirstStepsGuide();
        int done = 0;
        var v = new FirstStepsView { HasGun = true };
        FirstStep? Run(float seconds) { FirstStep? s = null; for (float t = 0; t < seconds; t += dt) s = g.Tick(done, v, dt); return s; }
        void Finish(FirstStep s) => done |= 1 << (int)s;

        check(g.Tick(done, v, dt) == null, "길잡이: 들어서자마자는 잠깐 비워 둠");
        check(Run(3f) == FirstStep.Move, "길잡이: 출격하면 움직이기부터");
        foreach (var (now, next) in new[] { (FirstStep.Move, FirstStep.Aim), (FirstStep.Aim, FirstStep.Loot), (FirstStep.Loot, FirstStep.Map), (FirstStep.Map, FirstStep.Extract) })
        {
            Finish(now);
            check(g.Tick(done, v, dt) == null, "길잡이: 하면 바로 사라짐 (" + now + ")");
            check(Run(3f) == next, "길잡이: " + now + " 다음은 " + next);
        }
        v.Hidden = true;
        check(Run(1f) == null, "길잡이: 가방이나 지도를 펴면 물러남");
        v.Hidden = false;
        check(Run(1f) == FirstStep.Extract, "길잡이: 닫으면 보던 줄로 돌아옴");

        // 급한 것 먼저
        v.EnemySeen = true;
        check(Run(0.2f) == FirstStep.Shoot, "길잡이: 적이 보이면 쏘기 먼저");
        v.EnemySeen = false;
        check(Run(1f) == FirstStep.Shoot && Run(3f) == FirstStep.Extract, "길잡이: 적이 잠깐 가려져도 깜빡이지 않고, 오래 안 보이면 거둠");
        v.EnemySeen = true; v.HasGun = false;
        check(Run(0.2f) == FirstStep.Extract, "길잡이: 총이 없으면 쏘라고 하지 않음");
        v.HasGun = true;
        Run(3f); Finish(FirstStep.Shoot); Run(3f);
        check(g.Current != FirstStep.Shoot, "길잡이: 한 번 쏘아 봤으면 적이 보여도 다시 알리지 않음");
        v.CanHeal = true;
        check(Run(0.2f) == FirstStep.Heal, "길잡이: 다치면 치료를 알림");
        v.CanHeal = false;
        check(Run(0.2f) == FirstStep.Extract, "길잡이: 나으면 바로 거둠");

        // 하지 않고 두어도 막히지 않고, 끝없이 붙어 있지 않음
        check(Run(FirstStepsGuide.TurnSeconds * (FirstStepsGuide.MaxTurns + 1)) == null, "길잡이: 정해진 횟수를 보인 뒤에는 물러남");
        v.NearExit = true;
        check(Run(0.2f) == FirstStep.Extract, "길잡이: 탈출 지점에 가까워지면 다시 알림");
        v.NearExit = false; Run(0.2f); v.TimeShort = true;
        check(Run(0.2f) == FirstStep.Extract, "길잡이: 시간이 얼마 남지 않으면 다시 알림");

        g = new FirstStepsGuide(); done = 1 << (int)FirstStep.Move; v = new FirstStepsView { HasGun = true, NearExit = true };
        check(Run(3f) == FirstStep.Aim, "길잡이: 아직 아무것도 줍지 않았으면 탈출 지점 곁에서도 차례대로");
        check(Run(FirstStepsGuide.TurnSeconds) == FirstStep.Loot, "길잡이: 하지 않고 두면 다음 줄로 넘어감");
        check(Run(FirstStepsGuide.TurnSeconds * 3f) == FirstStep.Aim, "길잡이: 건너뛴 줄은 나중에 한 번 더 나옴");

        g = new FirstStepsGuide(); done = 1 << (int)FirstStep.Move; v = new FirstStepsView();
        check(Run(3f) == FirstStep.Loot, "길잡이: 총이 없으면 조준은 건너뜀");
        g = new FirstStepsGuide(); done = FirstSteps.All; v = new FirstStepsView { HasGun = true, EnemySeen = true, CanHeal = true, NearExit = true, TimeShort = true };
        check(Run(5f) == null, "길잡이: 모두 마쳤으면 아무것도 나오지 않음");
    }
}
