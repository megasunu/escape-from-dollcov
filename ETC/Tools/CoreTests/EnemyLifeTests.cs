using System;
using System.Collections.Generic;
using Dollcov.Core.Enemies;
using Dollcov.Core.Progress;

// 싸우기 전의 적이 하는 일을 고르는 규칙과, 일곱 지도에서 찾은 자리의 검사.
static class EnemyLifeTests
{
    public static void Run(Action<bool, string> check)
    {
        Choosing(check);
        Alarm(check);
        foreach (var m in MapDatabase.All) if (m.Plan != null) Spots(check, m);
    }

    static LifeInput All(EnemyKind k = EnemyKind.Soldier) => new LifeInput { Kind = k, Fire = true, LitFire = true, Seat = true, FireSeat = true, Desk = true, Crate = true, Roof = true, Mate = true };

    static Dictionary<LifeAct, float> Shares(LifeInput s)
    {
        var d = new Dictionary<LifeAct, float>();
        foreach (LifeAct a in Enum.GetValues(typeof(LifeAct))) d[a] = 0f;
        for (int i = 0; i < 2000; i++) d[EnemyLife.Choose(s, (i + 0.5f) / 2000f)] += 1f / 2000f;
        return d;
    }

    static void Choosing(Action<bool, string> check)
    {
        var day = Shares(All());
        foreach (var a in new[] { LifeAct.Roam, LifeAct.Look, LifeAct.Talk, LifeAct.Warm, LifeAct.Sit, LifeAct.Work, LifeAct.Check }) check(day[a] > 0.03f, "맑은 낮에는 여러 일을 섞어 함: " + a);
        check(day[LifeAct.None] == 0f && day[LifeAct.Shelter] == 0f, "맑으면 비를 피하지 않음");

        var s = All(); s.Night = true;
        var night = Shares(s);
        check(night[LifeAct.Warm] + night[LifeAct.Sit] > 0.5f && night[LifeAct.Warm] > day[LifeAct.Warm] * 2f, "밤에는 절반 넘게 불 곁으로 모임");
        s.LitFire = s.FireSeat = false;
        check(Shares(s)[LifeAct.Warm] < 0.15f, "꺼진 불에는 밤이라고 모이지 않음");

        s = All(); s.Wet = true;
        var rain = Shares(s);
        check(rain[LifeAct.Shelter] > 0.8f && rain[LifeAct.Sit] == 0f && rain[LifeAct.Talk] == 0f, "비를 맞으면 지붕부터 찾음");
        s.Covered = true;
        var dry = Shares(s);
        check(dry[LifeAct.Shelter] == 0f && dry[LifeAct.Roam] < 0.1f && dry[LifeAct.Talk] > 0.1f, "지붕 밑에서는 좀처럼 나가지 않고 쉼");
        s.Covered = false; s.Roof = false;
        check(Shares(s)[LifeAct.Shelter] == 0f, "가까운 지붕이 없으면 하던 대로");

        s = All(); s.Wary = true; s.Night = true; s.Wet = true;
        var wary = Shares(s);
        check(Math.Abs(wary[LifeAct.Look] + wary[LifeAct.Roam] - 1f) < 0.001f && wary[LifeAct.Look] > 0.5f, "경계하는 동안에는 둘러보고 걷기만 함");

        // 아무것도 없는 곳에서는 걷거나 둘러본다. 없는 물건은 고르지 않는다
        var bare = Shares(new LifeInput { Kind = EnemyKind.Soldier });
        check(Math.Abs(bare[LifeAct.Look] + bare[LifeAct.Roam] - 1f) < 0.001f, "빈 들판에서는 걷기와 둘러보기만");
        s = All(); s.Last = LifeAct.Sit;
        check(Shares(s)[LifeAct.Sit] < day[LifeAct.Sit] * 0.6f, "방금 한 일은 덜 고름");

        foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
            for (int mask = 0; mask < 1024; mask++)
            {
                bool B(int i) => (mask >> i & 1) != 0;
                var q = new LifeInput { Kind = k, Night = B(0), Wet = B(1), Covered = B(2), Wary = B(3), Fire = B(4), LitFire = B(4) && B(0), Seat = B(5), FireSeat = B(5) && B(4), Desk = B(6), Crate = B(7), Roof = B(8), Mate = B(9) };
                bool ok = true;
                for (int i = 0; i <= 20; i++)
                {
                    var a = EnemyLife.Choose(q, i / 20f);
                    ok &= EnemyLife.Knows(k, a) && !(a == LifeAct.Warm && !q.Fire) && !(a == LifeAct.Sit && !q.Seat) && !(a == LifeAct.Work && !q.Desk)
                        && !(a == LifeAct.Check && !q.Crate) && !(a == LifeAct.Shelter && !q.Roof) && !(a == LifeAct.Talk && !q.Mate);
                }
                if (!ok) { check(false, "할 수 없는 일을 고름: " + k + " " + mask); break; }
                if (mask == 1023) check(true, k + " 은 늘 할 수 있는 일만 고름");
            }
        check(!EnemyLife.Knows(EnemyKind.Sniper, LifeAct.Sit) && !EnemyLife.Knows(EnemyKind.Rusher, LifeAct.Work) && !EnemyLife.Knows(EnemyKind.Bomber, LifeAct.Talk), "저격수·가위·폭탄 인형은 앉거나 만지지 않음");
        foreach (LifeAct a in Enum.GetValues(typeof(LifeAct)))
            check(a == LifeAct.None || a == LifeAct.Roam || (EnemyLife.Duration(a, false, 0f) >= 4f && EnemyLife.Duration(a, true, 1f) <= 70f), "하는 시간은 4~70초: " + a);
        check(EnemyLife.Reach(EnemyKind.Elite, LifeAct.Warm, true) <= 8f && EnemyLife.Reach(EnemyKind.Soldier, LifeAct.Warm, true) > EnemyLife.Reach(EnemyKind.Soldier, LifeAct.Warm, false), "정예는 지키는 곳을 떠나지 않고, 병사는 밤의 불까지 조금 더 걸음");
    }

    static void Alarm(Action<bool, string> check)
    {
        check(!EnemyLife.AllGo(6f) && !EnemyLife.AllGo(14f) && EnemyLife.AllGo(55f), "발소리는 한 명만, 폭발은 모두");
        var d = new[] { 9f, 4f, 6f, 2f };
        var fit = new[] { true, true, true, false };
        check(EnemyLife.Scout(d, fit, 4, -1) == 1, "갈 만한 가운데 가장 가까운 하나가 보러 감");
        check(EnemyLife.Scout(d, fit, 4, 2) == 2, "이미 간 이가 있으면 더 보내지 않음");
        check(EnemyLife.Scout(d, new[] { false, false, false, false }, 4, -1) == 3, "갈 만한 이가 없으면 가장 가까운 이라도");
        check(EnemyLife.Scout(d, fit, 1, -1) == 0 && EnemyLife.Scout(d, fit, 0, -1) == -1, "혼자면 스스로 감");
        check(EnemyLife.GuardTime(1f) < EnemyLife.GuardMost && EnemyLife.WaryTime(0f) >= 20f, "지키는 시간과 경계하는 시간");
        check(EnemyLife.BodySight(1f, true) < EnemyLife.BodySight(1f, false), "밤에는 쓰러진 동료를 더 가까이에서 알아봄");
    }

    static void Spots(Action<bool, string> check, MapDefinition m)
    {
        var p = m.Plan;
        int items = p.Items.Count;
        var w = System.Diagnostics.Stopwatch.StartNew();
        var all = LifeSpots.Of(p);
        double ms = w.Elapsed.TotalMilliseconds;
        check(p.Items.Count == items, m.Id + " 자리를 찾아도 설계도는 그대로");
        int warm = 0, sit = 0, work = 0, blocked = 0, far = 0, wrong = 0, lit = 0;
        foreach (var s in all)
        {
            if (s.Act == LifeAct.Warm) { warm++; if (s.Lit) lit++; } else if (s.Act == LifeAct.Sit) sit++; else if (s.Act == LifeAct.Work) work++;
            if (p.Hits(s.X, s.Z, LifeSpots.Body)) blocked++;
            float dx = s.AtX - s.X, dz = s.AtZ - s.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > 0.8f) far++;
            double a = s.Yaw * Math.PI / 180.0;
            float fx = (float)Math.Sin(a), fz = (float)Math.Cos(a);
            // 앉는 이는 등을 돌리고 물러나 앉고, 나머지는 바로 앞에 물건이 있어야 한다
            if (s.Act == LifeAct.Sit ? dx * fx + dz * fz > -0.3f : !p.HitsItem(s.X + fx * 0.75f, s.Z + fz * 0.75f, 0.05f)) wrong++;
        }
        check(blocked == 0, m.Id + " 머물 자리는 벽·물건·물에 닿지 않음 (" + blocked + ")");
        check(far == 0 && wrong == 0, m.Id + " 앉는 자리는 바로 뒤, 만질 물건은 바로 앞 (" + far + ", " + wrong + ")");
        check(warm >= 20 && lit > 0 && sit >= 40 && work >= 40, m.Id + $" 불·의자·책상 자리가 넉넉함 (불 {warm}, 의자 {sit}, 책상 {work})");
        check(ms < 400, m.Id + " 자리 찾기가 오래 걸리지 않음");

        // 적이 서는 자리 둘레에 할 일이 얼마나 있는지, 비를 피할 자리는 정말 지붕 밑인지
        int some = 0, roofs = 0, badRoof = 0;
        var rng = new Random(3);
        foreach (var e in p.EnemySpots)
        {
            if (all.Exists(s => (s.X - e.X) * (s.X - e.X) + (s.Z - e.Z) * (s.Z - e.Z) < 14f * 14f)) some++;
            if (!LifeSpots.Shelter(p, e.X, e.Z, 24f, rng, out float x, out float z)) continue;
            roofs++;
            if (!LifeSpots.Covered(p, x, z) || p.Hits(x, z, LifeSpots.Body) || Math.Sqrt((x - e.X) * (x - e.X) + (z - e.Z) * (z - e.Z)) > 24.01) badRoof++;
        }
        check(some * 2 > p.EnemySpots.Count, m.Id + $" 적 자리의 절반 넘게 둘레에 할 일이 있음 ({some}/{p.EnemySpots.Count})");
        check(roofs > 0 && badRoof == 0, m.Id + $" 비를 피할 자리는 지붕 밑의 빈자리 ({roofs}, 어긋남 {badRoof})");
        if (Environment.GetEnvironmentVariable("LIFE_LOG") != null) Console.WriteLine($"{m.Id}: 불 {warm}(켜짐 {lit}) 의자 {sit} 책상 {work}, 적 자리 {some}/{p.EnemySpots.Count}, 지붕 {roofs}, {ms:0.0}ms");
    }
}
