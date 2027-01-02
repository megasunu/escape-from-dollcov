using System;
using Dollcov.Core.Enemies;

// 코앞에서 맞설 때의 거리와 물러날 쪽 고르기 검사.
static class CloseQuartersTests
{
    /// <summary>네모 방 안에서 그쪽으로 갈 수 있는 길이.</summary>
    static float Room(Flat p, Flat dir, float halfX, float halfZ)
    {
        float t = CloseQuarters.Probe;
        if (Math.Abs(dir.X) > 1e-5f) t = Math.Min(t, ((dir.X > 0f ? halfX : -halfX) - p.X) / dir.X);
        if (Math.Abs(dir.Z) > 1e-5f) t = Math.Min(t, ((dir.Z > 0f ? halfZ : -halfZ) - p.Z) / dir.Z);
        return Math.Max(0f, t);
    }

    /// <summary>주인공(0,0 이 아닌 곳도 됨) 곁의 적이 늘 주인공 쪽으로 가려 할 때 4초 뒤의 거리, 그동안 가장 가까웠던 거리, 방향을 바꾼 횟수.</summary>
    static (float end, float min, int turns) Walk(Flat who, Flat p, float halfX, float halfZ)
    {
        const float dt = 1f / 60f, hold = CloseQuarters.GunHold;
        var room = new float[CloseQuarters.Ways];
        bool backing = false, go = false; int way = -1, turns = 0; float min = 99f, next = 0f;
        for (int f = 0; f < 240; f++)
        {
            var to = who - p; float d = to.Length; var u = to.Unit;
            min = Math.Min(min, d);
            p = p + CloseQuarters.Block(u * 3f, u, d, hold) * dt;
            backing = CloseQuarters.Backing(backing, d, hold);
            if (!backing) { way = -1; next = 0f; continue; }
            var away = u * -1f;
            if (f * dt >= next)
            {
                next = f * dt + 0.3f;
                for (int i = 0; i < room.Length; i++) room[i] = Room(p, CloseQuarters.Way(away, i), halfX, halfZ);
                int pick = CloseQuarters.PickWay(room, way);
                if (way >= 0 && pick >= 0 && pick != way) turns++;
                go = pick >= 0;
                if (go) way = pick;
            }
            if (!go) continue;
            var step = CloseQuarters.Way(away, way);
            p = p + step * Math.Min(CloseQuarters.StepSpeed * dt, Room(p, step, halfX, halfZ));
        }
        return ((who - p).Length, min, turns);
    }

    public static void Run(Action<bool, string> check)
    {
        float hold = CloseQuarters.GunHold;
        check(CloseQuarters.Hold(0f) == hold && CloseQuarters.Hold(1.6f) == 1.6f && CloseQuarters.Hold(5f) == hold, "지킬 거리: 총은 2.2m, 칼과 총검은 닿는 데까지만");

        var toward = new Flat(0f, 1f);
        var v = CloseQuarters.Block(new Flat(1f, 2f), toward, 2f, hold);
        check(v.X == 1f && Math.Abs(v.Z) < 1e-5f, "안쪽에서는 다가가는 빠르기만 없앰");
        check(CloseQuarters.Block(new Flat(1f, 2f), toward, 3f, hold).Z == 2f && CloseQuarters.Block(new Flat(1f, -2f), toward, 1f, hold).Z == -2f, "멀거나 물러나는 걸음은 그대로");
        check(!CloseQuarters.Backing(false, hold, hold) && CloseQuarters.Backing(true, hold, hold) && !CloseQuarters.Backing(true, hold + 0.2f, hold), "물러나기의 시작과 끝 거리가 달라 떨지 않음");

        bool farther = true;
        for (int i = 0; i < CloseQuarters.Ways; i++) farther &= Flat.Dot(CloseQuarters.Way(new Flat(0f, -1f), i), toward) < -0.1f;
        check(farther, "어느 쪽으로 물러나도 상대에게서 멀어짐");
        check(CloseQuarters.PickWay(new[] { 1.2f, 1.2f, 1.2f, 1.2f, 1.2f }, -1) == 0, "트인 곳에서는 곧장 뒤로");
        check(CloseQuarters.PickWay(new[] { 0.1f, 0.1f, 0.1f, 0.1f, 1.2f }, -1) == 4, "뒤가 막히면 트인 옆으로");
        check(CloseQuarters.PickWay(new float[5], -1) == -1, "갈 데가 없으면 제자리");
        check(CloseQuarters.PickWay(new[] { 0f, 0f, 0f, 0f, 1.2f }, 3) == -1, "벽을 따라 왔다 갔다 하지 않음");

        var open = Walk(new Flat(0f, 0f), new Flat(0f, 0.6f), 20f, 20f);
        check(open.end >= hold - 0.15f && open.turns == 0, $"붙은 적이 트인 곳에서 물러남 ({open.end:0.00}m)");
        var come = Walk(new Flat(0f, 0f), new Flat(0f, 6f), 20f, 20f);
        check(come.min >= hold - 0.15f, $"걸어오던 적이 거리 안으로 들어오지 않음 ({come.min:0.00}m)");
        bool near = true; int most = 0;
        for (int i = 0; i < 24; i++)
        {
            double a = i * Math.PI / 12.0;
            var r = Walk(new Flat(0.3f, -0.2f), new Flat(0.3f + 0.8f * (float)Math.Cos(a), -0.2f + 0.8f * (float)Math.Sin(a)), 1.5f, 1.5f);
            near &= r.end >= 0.79f; most = Math.Max(most, r.turns);
        }
        check(near && most <= 4, $"좁은 방에서 더 붙거나 떨지 않음 (방향 바꿈 {most}번)");
    }
}
